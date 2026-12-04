using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Security;
using System.Windows;
using System.Windows.Automation.Peers;
using Flipqlo.Native;
using Flipqlo.Rendering;

namespace Flipqlo;

public partial class ConfigWindow : Window
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private bool _initialized;
    private bool _screenSaverEnabled;
    private string _loadedIdleMinutes = "";

    public ConfigWindow()
    {
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width - 16);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height - 16);

        var settings = UserSettings.Load();
        ShowSeconds.IsChecked = settings.ShowSeconds;
        ShowDate.IsChecked = settings.ShowDate;
        DateFormat.Items.Add("4 Aralık 2026");
        DateFormat.Items.Add("4 Aralık Cuma");
        DateFormat.Items.Add("04.12.2026");
        DateFormat.SelectedIndex = (int)settings.DateFormat;

        _initialized = true;
        RefreshPreview();
        RefreshWindowsState(forceTimeoutRefresh: true);
    }

    private void OnMinimizePanel(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnClosePanel(object sender, RoutedEventArgs e) => Close();

    private void OnActivated(object sender, EventArgs e)
    {
        if (_initialized)
            RefreshWindowsState();
    }

    private void OnOptionChanged(object sender, RoutedEventArgs e)
    {
        if (_initialized)
            RefreshPreview();
    }

    private void RefreshPreview()
    {
        var settings = ReadClockSettings();
        DateFormat.IsEnabled = settings.ShowDate;
        PreviewHost.Child = new FlipClockRenderer(settings);
    }

    private UserSettings ReadClockSettings()
    {
        var settings = UserSettings.Load();
        settings.ShowSeconds = ShowSeconds.IsChecked == true;
        settings.ShowDate = ShowDate.IsChecked == true;
        settings.DateFormat = (StudyDateFormat)DateFormat.SelectedIndex;
        return settings;
    }

    private void OnApply(object sender, RoutedEventArgs e)
    {
        int? newTimeout = null;
        if (IdleMinutes.IsEnabled && IdleMinutes.Text.Trim() != _loadedIdleMinutes)
        {
            if (!int.TryParse(IdleMinutes.Text.Trim(), NumberStyles.None, Turkish, out int minutes)
                || minutes < 1 || minutes > ScreenSaverSettings.MaxTimeoutMinutes)
            {
                ShowFeedback($"Bekleme süresi 1 ile {ScreenSaverSettings.MaxTimeoutMinutes} dakika arasında bir tam sayı olmalı.");
                IdleMinutes.Focus();
                IdleMinutes.SelectAll();
                return;
            }

            newTimeout = minutes * 60;
        }

        bool clockSettingsSaved = false;
        try
        {
            ReadClockSettings().Save();
            clockSettingsSaved = true;
            if (newTimeout is int seconds)
                ScreenSaverSettings.SaveTimeout(seconds);

            if (RefreshWindowsState(forceTimeoutRefresh: true))
                ShowFeedback("Ayarlar uygulandı.");
        }
        catch (Exception error) when (IsSettingsError(error))
        {
            RefreshWindowsState();
            ShowFeedback(clockSettingsSaved
                ? "Saat ayarları kaydedildi. Bekleme süresi değiştirilemedi."
                : "Saat ayarları kaydedilemedi.");
        }
    }

    private void OnToggleScreenSaver(object sender, RoutedEventArgs e)
    {
        bool enable = !_screenSaverEnabled;
        try
        {
            ScreenSaverSettings.SetEnabled(enable);
            if (RefreshWindowsState())
            {
                ShowFeedback(_screenSaverEnabled == enable
                    ? null
                    : "Windows ekran koruyucu durumunu değiştirmedi.");
            }
        }
        catch (Exception error) when (IsSettingsError(error))
        {
            RefreshWindowsState();
            ShowFeedback(error is InvalidOperationException
                ? error.Message
                : "Windows ekran koruyucu ayarı değiştirilemedi.");
        }
    }

    private bool RefreshWindowsState(bool forceTimeoutRefresh = false)
    {
        try
        {
            var state = ScreenSaverSettings.Read();
            _screenSaverEnabled = state.IsEnabled;
            ScreenSaverStatus.Text = state.IsEnabled ? "Ekran koruyucu etkin" : "Ekran koruyucu devre dışı";
            RaiseLiveChange(ScreenSaverStatus);
            ToggleScreenSaver.Content = state.IsEnabled ? "Devre dışı bırak" : "Etkinleştir";
            ToggleScreenSaver.IsEnabled = state.LocalPath is not null && !state.IsSelectionManaged;
            ToggleScreenSaver.ToolTip = state.IsSelectionManaged
                ? "Ekran koruyucu Windows ilkesiyle yönetiliyor."
                : state.LocalPath is null ? "Flipqlo.scr dosyası bulunamadı." : null;
            IdleMinutes.IsEnabled = !state.IsTimeoutManaged;
            IdleMinutes.ToolTip = state.IsTimeoutManaged ? "Bekleme süresi Windows ilkesiyle yönetiliyor." : null;

            if (forceTimeoutRefresh || state.IsTimeoutManaged || IdleMinutes.Text.Trim() == _loadedIdleMinutes)
            {
                int seconds = state.TimeoutSeconds > 0 || state.IsTimeoutManaged
                    ? Math.Max(0, state.TimeoutSeconds)
                    : ScreenSaverSettings.DefaultTimeoutSeconds;
                _loadedIdleMinutes = (seconds / 60m).ToString("0.##", Turkish);
                IdleMinutes.Text = _loadedIdleMinutes;
            }

            if (ToggleScreenSaver.ToolTip is string message)
                ShowFeedback(message);
            else if (IdleMinutes.ToolTip is string timeoutMessage)
                ShowFeedback(timeoutMessage);

            return true;
        }
        catch (Exception error) when (IsSettingsError(error))
        {
            _screenSaverEnabled = false;
            ScreenSaverStatus.Text = "Ekran koruyucu durumu okunamadı";
            ToggleScreenSaver.Content = "Etkinleştir";
            ToggleScreenSaver.IsEnabled = false;
            IdleMinutes.IsEnabled = false;
            ShowFeedback("Windows ekran koruyucu ayarları okunamadı.");
            return false;
        }
    }

    private void ShowFeedback(string? message)
    {
        Feedback.Text = message ?? "";
        Feedback.Visibility = message is null ? Visibility.Collapsed : Visibility.Visible;
        RaiseLiveChange(Feedback);
    }

    private static void RaiseLiveChange(UIElement element)
    {
        if (AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged))
            UIElementAutomationPeer.CreatePeerForElement(element)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    private static bool IsSettingsError(Exception error) =>
        error is Win32Exception or IOException or UnauthorizedAccessException or SecurityException or InvalidOperationException;
}
