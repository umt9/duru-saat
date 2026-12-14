using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Flipqlo.Native;

internal sealed record SaverSelection(string? Path, bool Expandable = false);

internal sealed record SaverState(string? LocalPath, SaverSelection Selection, bool Active,
    int TimeoutSeconds, bool IsTimeoutManaged = false, bool IsSelectionManaged = false)
{
    internal bool Selected => LocalPath != null && ScreenSaverSettings.PathsMatch(LocalPath, Selection.Path);
    internal bool IsEnabled => Selected && Active && TimeoutSeconds > 0;
}

internal interface IScreenSaverSystem
{
    SaverState Read();
    void Select(SaverSelection selection);
    void SetSeconds(int seconds);
    void SetRunning(bool active);
}

internal sealed class ScreenSaverSettings : IScreenSaverSystem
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

    public SaverState Read()
    {
        using var desktop = Registry.CurrentUser.OpenSubKey(DesktopKey);
        using var policy = Registry.CurrentUser.OpenSubKey(DesktopPolicyKey);
        using var displayPolicy = Registry.CurrentUser.OpenSubKey(DisplayPolicyKey);

        string? localPath = FindLocalScreenSaver();
        object? policyExecutable = policy?.GetValue(Executable);
        object? policyActive = policy?.GetValue(Active);
        object? policyTimeout = policy?.GetValue(Timeout);
        bool displayLocked = ReadInteger(displayPolicy?.GetValue("NoDispScrSavPage")) == 1;
        object? raw = policyExecutable ?? desktop?.GetValue(Executable, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (raw is not null and not string)
            throw new InvalidOperationException("Windows ekran koruyucu yolu okunamadı.");
        bool expandable = policyExecutable is null && raw != null && desktop!.GetValueKind(Executable) == RegistryValueKind.ExpandString;
        bool active = policyActive is null ? ReadParameter(GetActive) != 0 : ReadInteger(policyActive) == 1;
        int seconds = policyTimeout is null ? ReadParameter(GetTimeout) : ReadInteger(policyTimeout);
        return new SaverState(localPath, new SaverSelection(raw as string, expandable), active, seconds,
            displayLocked || policyTimeout is not null,
            displayLocked || policyExecutable is not null || policyActive is not null || (policyTimeout is not null && seconds <= 0));
    }

    public void Select(SaverSelection selection)
    {
        using var desktop = Registry.CurrentUser.CreateSubKey(DesktopKey);
        if (selection.Path == null)
            desktop.DeleteValue(Executable, throwOnMissingValue: false);
        else
            desktop.SetValue(Executable, selection.Path,
                selection.Expandable ? RegistryValueKind.ExpandString : RegistryValueKind.String);
    }

    public void SetSeconds(int seconds) => WriteParameter(SetTimeout, seconds);
    public void SetRunning(bool active) => WriteParameter(SetActive, active ? 1 : 0);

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

    internal static bool PathsMatch(string localPath, string? candidate)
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
