using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using Flipqlo.Native;
using Flipqlo.Rendering;

namespace Flipqlo;

public partial class ConfigWindow : Window
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IProfileStore _profiles;
    private readonly SaverController _controller;
    private UserSettings _saved = new();
    private SaverState? _state;
    private bool _initialized;
    private string _loadedIdleMinutes = "";
    private int _loadedSeconds;
    private const string Pending = "Kaydedilmemiş değişiklikler var.";
    private const string RangeHint = "1 ile 1440 arasında tam dakika gir.";

    public ConfigWindow() : this(new ProfileStore(), new ScreenSaverSettings()) { }

    internal ConfigWindow(IProfileStore profiles, IScreenSaverSystem system)
    {
        _profiles = profiles;
        _controller = new SaverController(system, profiles);
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width - 16);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height - 16);
        DateFormat.Items.Add("4 Aralık 2026");
        DateFormat.Items.Add("4 Aralık Cuma");
        DateFormat.Items.Add("04.12.2026");

        try { _saved = profiles.Load(); }
        catch (Exception error) when (SettingsErrors.Expected(error))
        {
            ShowFeedback("Kayıtlı tercihler okunamadı. Mevcut ayarlar korunuyor.");
            ApplySettings.IsEnabled = ToggleScreenSaver.IsEnabled = IdleMinutes.IsEnabled = false;
            ShowSeconds.IsEnabled = ShowDate.IsEnabled = DateFormat.IsEnabled = false;
            ToggleScreenSaver.Content = "Etkinleştir";
            return;
        }

        ShowSeconds.IsChecked = _saved.ShowSeconds;
        ShowDate.IsChecked = _saved.ShowDate;
        DateFormat.SelectedIndex = (int)_saved.DateFormat;
        _initialized = true;
        RefreshPreview();
        RefreshWindowsState(reset: true);
    }

    private void OnMinimizePanel(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void OnClosePanel(object sender, RoutedEventArgs e) => Close();

    private void OnActivated(object sender, EventArgs e)
    {
        if (_initialized) RefreshWindowsState();
    }

    private void OnOptionChanged(object sender, RoutedEventArgs e)
    {
        if (!_initialized) return;
        RefreshPreview();
        UpdateFeedback();
    }

    private void OnMinutesChanged(object sender, RoutedEventArgs e)
    {
        if (_initialized) UpdateFeedback();
    }

    private bool TimeEdited => IdleMinutes.IsEnabled && IdleMinutes.Text.Trim() != _loadedIdleMinutes;
    private bool Dirty => TimeEdited || ReadClockSettings() != _saved;

    private void UpdateFeedback() =>
        ShowFeedback(Dirty ? Pending : ToggleScreenSaver.ToolTip as string);

    private void RefreshPreview()
    {
        var settings = ReadClockSettings();
        DateFormat.IsEnabled = settings.ShowDate;
        PreviewHost.Child = new FlipClockRenderer(settings);
    }

    private UserSettings ReadClockSettings() => _saved with
    {
        ShowSeconds = ShowSeconds.IsChecked == true,
        ShowDate = ShowDate.IsChecked == true,
        DateFormat = (StudyDateFormat)DateFormat.SelectedIndex
    };

    private void OnApply(object sender, RoutedEventArgs e) => Save(activate: false);

    private void OnToggleScreenSaver(object sender, RoutedEventArgs e)
    {
        if (_state?.IsEnabled != true)
        {
            Save(activate: true);
            return;
        }

        try
        {
            _controller.Restore();
            if (RefreshWindowsState())
                ShowFeedback(Dirty ? Pending : "Duru Saat devre dışı bırakıldı.");
        }
        catch (Exception error) when (SettingsErrors.Expected(error))
        {
            RefreshWindowsState();
            ShowFeedback(error is InvalidOperationException ? error.Message :
                "Önceki ayarlar geri yüklenemedi. Windows ayarlarını kontrol et.");
        }
    }

    private void Save(bool activate)
    {
        if (_state is not { } state) return;
        // Preserve exact seconds (e.g. 90) unless the displayed field was edited.
        int seconds = _loadedSeconds;
        if (TimeEdited)
        {
            if (!int.TryParse(IdleMinutes.Text.Trim(), NumberStyles.None, Turkish, out int minutes) ||
                minutes < 1 || minutes > ScreenSaverSettings.MaxTimeoutMinutes)
            {
                ShowFeedback(RangeHint);
                IdleMinutes.Focus();
                IdleMinutes.SelectAll();
                return;
            }
            seconds = minutes * 60;
        }

        bool saved = false;
        try
        {
            if (_profiles.Load() != _saved)
            {
                ShowFeedback("Tercihler başka bir pencerede değişti. Paneli kapatıp yeniden aç.");
                return;
            }
            if (_controller.Read() != state)
            {
                RefreshWindowsState();
                ShowFeedback("Windows ayarları değişti. Süreyi kontrol edip tekrar dene.");
                return;
            }

            var options = ReadClockSettings() with
            {
                TimeoutSeconds = state.IsTimeoutManaged ? _saved.TimeoutSeconds : seconds
            };
            _profiles.Save(options);
            _saved = options;
            saved = true;
            _controller.Apply(state, seconds, activate);
            if (!RefreshWindowsState(reset: true))
            {
                ShowFeedback("Tercihler kaydedildi. Windows ayarları doğrulanamadı.");
                return;
            }
            if ((activate || state.IsEnabled) && (_state?.IsEnabled != true || _state.TimeoutSeconds != seconds))
            {
                ShowFeedback("Tercihler kaydedildi. Windows farklı ayarlar kullanıyor.");
                return;
            }
            ShowFeedback(activate ? "Ayarlar kaydedildi. Duru Saat etkin." :
                state.IsEnabled ? "Ayarlar uygulandı." : "Tercihler kaydedildi. Windows ayarları değişmedi.");
        }
        catch (Exception error) when (SettingsErrors.Expected(error))
        {
            RefreshWindowsState(reset: saved);
            ShowFeedback(saved
                ? "Tercihler kaydedildi. " + (error is InvalidOperationException ? error.Message :
                    "Windows ayarları uygulanamadı. Ekran koruyucuyu kontrol et.")
                : "Ayarlar kaydedilemedi. Windows ayarları değişmedi.");
        }
    }

    private bool RefreshWindowsState(bool reset = false)
    {
        try
        {
            var state = _controller.Read();
            bool useCurrent = reset || !TimeEdited || state.IsTimeoutManaged;
            _state = state;
            ScreenSaverStatus.Text = state.IsEnabled ? "Duru Saat etkin" : "Duru Saat devre dışı";
            RaiseLiveChange(ScreenSaverStatus);
            ToggleScreenSaver.Content = state.IsEnabled ? "Devre dışı bırak" : "Etkinleştir";
            ToggleScreenSaver.IsEnabled = state.LocalPath != null && !state.IsSelectionManaged;
            ToggleScreenSaver.ToolTip = state.IsSelectionManaged
                ? "Ekran koruyucu Windows ilkesiyle yönetiliyor."
                : state.LocalPath is null ? "Flipqlo.scr dosyası bulunamadı." : null;
            ApplySettings.IsEnabled = true;
            IdleMinutes.IsEnabled = !state.IsTimeoutManaged;
            IdleMinutes.ToolTip = state.IsTimeoutManaged ? "Bekleme süresi Windows ilkesiyle yönetiliyor." : RangeHint;

            if (useCurrent)
            {
                _loadedSeconds = state.IsEnabled || state.IsTimeoutManaged ? state.TimeoutSeconds :
                    _saved.TimeoutSeconds ?? (state.TimeoutSeconds > 0 ? state.TimeoutSeconds :
                        ScreenSaverSettings.DefaultTimeoutSeconds);
                _loadedIdleMinutes = (_loadedSeconds / 60m).ToString("0.##", Turkish);
                IdleMinutes.Text = _loadedIdleMinutes;
            }
            UpdateFeedback();
            return true;
        }
        catch (Exception error) when (SettingsErrors.Expected(error))
        {
            _state = null;
            ScreenSaverStatus.Text = "Durum okunamadı";
            ToggleScreenSaver.Content = "Etkinleştir";
            ToggleScreenSaver.IsEnabled = ApplySettings.IsEnabled = IdleMinutes.IsEnabled = false;
            ShowFeedback("Windows ekran koruyucu ayarları okunamadı.");
            return false;
        }
    }

    private void ShowFeedback(string? message)
    {
        Feedback.Text = message ?? "";
        RaiseLiveChange(Feedback);
    }

    private static void RaiseLiveChange(UIElement element)
    {
        if (AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged))
            UIElementAutomationPeer.CreatePeerForElement(element)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }
}
