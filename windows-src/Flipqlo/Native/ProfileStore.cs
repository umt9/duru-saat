using System;
using System.ComponentModel;
using System.IO;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;

namespace Flipqlo.Native;

internal static class SettingsErrors
{
    internal static bool Expected(Exception ex) => ex is Win32Exception or IOException
        or UnauthorizedAccessException or SecurityException or InvalidOperationException
        or JsonException or InvalidDataException or ArgumentException;
}

internal interface IProfileStore
{
    UserSettings Load();
    void Save(UserSettings settings);
    RestorePoint? ReadRestorePoint(string owner);
    void SaveRestorePoint(string owner, RestorePoint? point);
}

internal sealed class ProfileStore(
    string path = @"SOFTWARE\Duru Saat",
    string legacyPath = @"SOFTWARE\Flipqlo") : IProfileStore
{
    // A single registry value keeps clock options and the timeout together.
    private const string Preferences = "Preferences";

    public UserSettings Load()
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        if (key?.GetValue(Preferences) is { } data)
        {
            var value = Decode<UserSettings>(data);
            if (!Enum.IsDefined(value.DateFormat)
                || value.HorizontalScalePct is < 50 or > 200
                || value.VerticalScalePct is < 50 or > 200
                || value.OverallScalePct is < 50 or > 200
                || value.TimeoutSeconds is <= 0)
                throw new InvalidDataException("Duru Saat tercihleri geçersiz.");
            return value;
        }

        using var legacy = Registry.CurrentUser.OpenSubKey(legacyPath);
        if (legacy is null) return new UserSettings();
        var imported = UserSettings.FromLegacy(legacy);
        Save(imported);
        return imported;
    }

    public void Save(UserSettings settings)
    {
        using var key = Registry.CurrentUser.CreateSubKey(path);
        key.SetValue(Preferences, JsonSerializer.Serialize(settings), RegistryValueKind.String);
    }

    // Portable and installed copies share preferences, never each other's undo data.
    private static string BackupName(string owner) =>
        "Restore-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(owner.ToUpperInvariant())));

    public RestorePoint? ReadRestorePoint(string owner)
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        var raw = key?.GetValue(BackupName(owner));
        if (raw == null) return null;
        var saved = Decode<RestorePoint>(raw);
        if (saved.Previous is null || saved.OriginalSeconds < 0 || saved.AppliedSeconds < 0)
            throw new InvalidDataException("Önceki ekran koruyucu ayarları geçersiz.");
        return saved;
    }

    public void SaveRestorePoint(string owner, RestorePoint? point)
    {
        using var key = Registry.CurrentUser.CreateSubKey(path);
        if (point is null) key.DeleteValue(BackupName(owner), throwOnMissingValue: false);
        else key.SetValue(BackupName(owner), JsonSerializer.Serialize(point), RegistryValueKind.String);
    }

    private static T Decode<T>(object raw) where T : class =>
        raw is string json && JsonSerializer.Deserialize<T>(json) is { } value
            ? value : throw new InvalidDataException("Ayarlar okunamadı.");
}
