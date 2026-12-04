using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Flipqlo.Native;

internal static class ScreenSaverSettings
{
    internal const int DefaultTimeoutSeconds = 300;
    internal const int MaxTimeoutMinutes = 1440;

    private const string DesktopKey = @"Control Panel\Desktop";
    private const string DesktopPolicyKey = @"Software\Policies\Microsoft\Windows\Control Panel\Desktop";
    private const string DisplayPolicyKey = @"Software\Microsoft\Windows\CurrentVersion\Policies\System";
    private const string Executable = "SCRNSAVE.EXE";
    private const string Active = "ScreenSaveActive";
    private const string Timeout = "ScreenSaveTimeOut";

    private const uint GetTimeout = 0x000E;
    private const uint SetTimeout = 0x000F;
    private const uint GetActive = 0x0010;
    private const uint SetActive = 0x0011;
    private const uint SaveAndNotify = 0x0003;

    internal sealed record State(
        string? LocalPath, bool IsEnabled, int TimeoutSeconds, bool IsTimeoutManaged, bool IsSelectionManaged);

    internal static State Read()
    {
        using var desktop = Registry.CurrentUser.OpenSubKey(DesktopKey);
        using var policy = Registry.CurrentUser.OpenSubKey(DesktopPolicyKey);
        using var displayPolicy = Registry.CurrentUser.OpenSubKey(DisplayPolicyKey);

        string? localPath = FindLocalScreenSaver();
        object? policyExecutable = policy?.GetValue(Executable);
        object? policyActive = policy?.GetValue(Active);
        object? policyTimeout = policy?.GetValue(Timeout);
        bool displayLocked = ReadInteger(displayPolicy?.GetValue("NoDispScrSavPage")) == 1;
        string? selectedPath = policyExecutable as string ?? desktop?.GetValue(Executable) as string;

        bool active = policyActive is null ? ReadParameter(GetActive) != 0 : ReadInteger(policyActive) == 1;
        int seconds = policyTimeout is null ? ReadParameter(GetTimeout) : ReadInteger(policyTimeout);
        bool selected = localPath is not null && PathsMatch(localPath, selectedPath);
        return new State(
            localPath, selected && active && seconds > 0, seconds,
            displayLocked || policyTimeout is not null,
            displayLocked || policyExecutable is not null || policyActive is not null || (policyTimeout is not null && seconds <= 0));
    }

    internal static void SaveTimeout(int seconds)
    {
        if (seconds < 60 || seconds > MaxTimeoutMinutes * 60)
            throw new ArgumentOutOfRangeException(nameof(seconds));
        if (Read().IsTimeoutManaged)
            throw new InvalidOperationException("Bekleme süresi Windows ilkesiyle yönetiliyor.");

        WriteParameter(SetTimeout, seconds);
    }

    internal static void SetEnabled(bool enabled)
    {
        var state = Read();
        if (state.IsSelectionManaged)
            throw new InvalidOperationException("Ekran koruyucu Windows ilkesiyle yönetiliyor.");
        if (state.LocalPath is null)
            throw new InvalidOperationException("Flipqlo.scr dosyası bulunamadı.");

        using var desktop = Registry.CurrentUser.CreateSubKey(DesktopKey);
        object? oldSelection = desktop.GetValue(Executable, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (!enabled)
        {
            if (!PathsMatch(state.LocalPath, oldSelection as string))
                throw new InvalidOperationException("Windows’ta başka bir ekran koruyucu seçili.");

            WriteParameter(SetActive, 0);
            return;
        }

        RegistryValueKind oldKind = oldSelection is null ? RegistryValueKind.Unknown : desktop.GetValueKind(Executable);
        desktop.SetValue(Executable, state.LocalPath, RegistryValueKind.String);
        bool initializedTimeout = false;
        try
        {
            if (state.TimeoutSeconds <= 0)
            {
                WriteParameter(SetTimeout, DefaultTimeoutSeconds);
                initializedTimeout = true;
            }

            WriteParameter(SetActive, 1);
        }
        catch (Win32Exception)
        {
            if (PathsMatch(state.LocalPath, desktop.GetValue(Executable) as string))
            {
                if (oldSelection is null)
                    desktop.DeleteValue(Executable, throwOnMissingValue: false);
                else
                    desktop.SetValue(Executable, oldSelection, oldKind);
            }

            if (initializedTimeout && SystemParametersInfo(GetTimeout, 0, out int currentTimeout, 0)
                && currentTimeout == DefaultTimeoutSeconds)
                SystemParametersInfo(SetTimeout, state.TimeoutSeconds, IntPtr.Zero, SaveAndNotify);
            throw;
        }
    }

    private static string? FindLocalScreenSaver()
    {
        string? process = Environment.ProcessPath;
        if (process is null)
            return null;

        if (Path.GetExtension(process).Equals(".scr", StringComparison.OrdinalIgnoreCase))
            return File.Exists(process) ? process : null;

        string? directory = Path.GetDirectoryName(process);
        if (directory is null)
            return null;

        string sibling = Path.Combine(directory, "Flipqlo.scr");
        return File.Exists(sibling) ? sibling : null;
    }

    private static bool PathsMatch(string localPath, string? candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate))
            return false;

        string expanded = Environment.ExpandEnvironmentVariables(candidate.Trim().Trim('"'));
        if (!Path.IsPathFullyQualified(expanded))
            return false;

        try
        {
            return string.Equals(localPath, Path.GetFullPath(expanded), StringComparison.OrdinalIgnoreCase);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static int ReadInteger(object? value)
    {
        return value switch
        {
            int number => number,
            string text when int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) => number,
            _ => 0
        };
    }

    private static int ReadParameter(uint action)
    {
        if (!SystemParametersInfo(action, 0, out int value, 0))
            throw new Win32Exception(Marshal.GetLastWin32Error());

        return value;
    }

    private static void WriteParameter(uint action, int value)
    {
        if (!SystemParametersInfo(action, value, IntPtr.Zero, SaveAndNotify))
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, int param, out int data, uint flags);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, int param, IntPtr data, uint flags);
}
