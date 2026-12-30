using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Interop;
using Flipqlo.Native;
using Flipqlo.Rendering;
using Flipqlo.Engine;

namespace Flipqlo;

public partial class ConfigWindow : Window
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IProfileStore _profiles;
    private readonly SaverController _controller;
    private UserSettings _saved = new();
    private PanelShortcut? _shortcut;
    private bool _launching;
    internal Action? ExitFullScreen { get; set; }
    private const string Conflict = "Kısayol kullanılamıyor. Başka bir tuş birleşimi seç.";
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
            NormalMode.IsEnabled = NightMode.IsEnabled = PixelShift.IsEnabled = false;
            ScreenChoice.IsEnabled = ShortcutChoice.IsEnabled = StartNow.IsEnabled = false;
            ToggleScreenSaver.Content = "Etkinleştir";
            return;
        }

        if (_saved.NightMode) NightMode.IsChecked = true;
        PixelShift.IsChecked = _saved.PixelShift;
        ScreenChoice.SelectedIndex = _saved.PrimaryScreenOnly ? 1 : 0;
        for (int i = 0; i <= PanelShortcut.Count; i++) ShortcutChoice.Items.Add(PanelShortcut.Label(i));
        ShortcutChoice.SelectedIndex = _saved.FullScreenShortcut is >= 0 and <= PanelShortcut.Count
            ? _saved.FullScreenShortcut : 0;
        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            _shortcut = new PanelShortcut(HwndSource.FromHwnd(handle)!, ToggleFullScreen);
            if (!_shortcut.TryApply(ShortcutChoice.SelectedIndex, () => { })) ShowFeedback(Conflict);
        };
        Closed += (_, _) => _shortcut?.Dispose();
        ShowSeconds.IsChecked = _saved.ShowSeconds;
        foreach (var label in new[] { "Küçük", "Normal", "Büyük" }) ClockSize.Items.Add(label);
        ClockSize.SelectedIndex = _saved.OverallScalePct switch { 75 => 0, 100 => 1, 125 => 2, _ => -1 };
        if (ClockSize.SelectedIndex < 0)
        {
            ClockSize.Items.Add($"Özel (%{_saved.OverallScalePct})");
            ClockSize.SelectedIndex = 3;
        }
        ShowDate.IsChecked = _saved.ShowDate;
        DateFormat.SelectedIndex = (int)_saved.DateFormat;
        _initialized = true;
        Countdown.Completed += () =>
        {
            if (Chime.IsChecked == true) System.Media.SystemSounds.Asterisk.Play();
            UpdateCounterControls();
        };
        StopwatchCounter.Completed += UpdateCounterControls;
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
        ShowFeedback(Dirty ? Pending : _shortcut != null && _shortcut.Current != ShortcutChoice.SelectedIndex
            ? Conflict : ToggleScreenSaver.ToolTip as string);

    private void RefreshPreview()
    {
        var settings = ReadClockSettings();
        DateFormat.IsEnabled = settings.ShowDate;
        PreviewHost.Child = new FlipClockRenderer(settings, _counter);
    }

    private UserSettings ReadClockSettings() => _saved with
    {
        OverallScalePct = ClockSize.SelectedIndex switch { 0 => 75, 1 => 100, 2 => 125, _ => _saved.OverallScalePct },
        ShowSeconds = ShowSeconds.IsChecked == true,
        ShowDate = ShowDate.IsChecked == true,
        NightMode = NightMode.IsChecked == true,
        PixelShift = PixelShift.IsChecked == true,
        PrimaryScreenOnly = ScreenChoice.SelectedIndex == 1,
        FullScreenShortcut = ShortcutChoice.SelectedIndex,
        DateFormat = (StudyDateFormat)DateFormat.SelectedIndex
    };

    internal StudyCounter Countdown { get; } = new(25 * 60);
    internal StudyCounter StopwatchCounter { get; } = new();
    private StudyCounter? _counter;
    internal Action<Window, UserSettings, int, StudyCounter?> LaunchClock { get; set; } = StudySession.Start;

    private void OnMode(object sender, RoutedEventArgs e)
    {
        if (!_initialized) return;
        _counter?.Pause();
        _counter = sender == TimerMode ? Countdown : sender == WatchMode ? StopwatchCounter : null;
        ClockOptions.Visibility = ToggleScreenSaver.Visibility = ApplySettings.Visibility =
            _counter == null ? Visibility.Visible : Visibility.Collapsed;
        CounterOptions.Visibility = _counter == null ? Visibility.Collapsed : Visibility.Visible;
        TimerOptions.Visibility = _counter == Countdown ? Visibility.Visible : Visibility.Collapsed;
        StartNow.IsDefault = _counter != null;
        ApplySettings.IsDefault = _counter == null;
        UpdateCounterControls();
        RefreshPreview();
        UpdateFeedback();
    }

    private int SelectedMinutes()
    {
        if (Duration.SelectedIndex != 3)
            return Duration.SelectedIndex switch { 0 => 25, 1 => 45, _ => 60 };
        return int.TryParse(CustomMinutes.Text.Trim(), NumberStyles.None, Turkish, out var value)
            && value is >= 1 and <= 1440 ? value : 0;
    }

    private void OnDuration(object sender, RoutedEventArgs e)
    {
        if (!_initialized || Countdown.Started) return;
        CustomBox.Visibility = Duration.SelectedIndex == 3 ? Visibility.Visible : Visibility.Collapsed;
        int minutes = SelectedMinutes();
        if (minutes > 0) Countdown.Reset(minutes * 60);
        UpdateCounterControls();
        RefreshPreview();
    }

    private void UpdateCounterControls()
    {
        bool invalid = _counter == Countdown && SelectedMinutes() == 0;
        PreviewHost.Visibility = invalid ? Visibility.Hidden : Visibility.Visible;
        StartNow.IsEnabled = !invalid && _counter?.Finished != true;
        StartNow.Content = _counter == null ? "Şimdi başlat" : _counter.Started ? "Tam ekran" : "Başlat";
        if (_counter == null) return;
        Duration.IsEnabled = CustomMinutes.IsEnabled = !Countdown.Started;
        PauseCounter.IsEnabled = _counter.Started && !_counter.Finished;
        ResetCounter.IsEnabled = _counter.Started;
        PauseCounter.Content = _counter.Running ? "Duraklat" : "Sürdür";
        CounterStatus.Text = invalid ? "1–1440 dakika gir." : _counter.Finished ? "Süre doldu" :
            _counter.Running ? "Çalışıyor" : _counter.Started ? "Duraklatıldı" : "Hazır";
    }

    private void OnPause(object sender, RoutedEventArgs e)
    {
        if (_counter == null) return;
        if (_counter.Running) _counter.Pause();
        else _counter.Start();
        UpdateCounterControls();
    }

    internal Func<bool>? ConfirmReset { get; set; }
    private void OnReset(object sender, RoutedEventArgs e)
    {
        if (_counter == null) return;
        bool confirmed = ConfirmReset?.Invoke() ?? (MessageBox.Show(this, "Ölçüm sıfırlansın mı?",
            "Duru Saat", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes);
        if (!confirmed) return;
        _counter.Reset(_counter == Countdown ? SelectedMinutes() * 60 : 0);
        UpdateCounterControls();
        RefreshPreview();
    }

    internal void ToggleFullScreen()
    {
        if (ExitFullScreen != null) { ExitFullScreen(); return; }
        if (!_initialized || _launching || !StartNow.IsEnabled || !IsEnabled) return;
        _launching = true;
        int minutes = StudyTime.SelectedIndex switch { 1 => 30, 2 => 60, 3 => 90, 4 => -1, _ => 0 };
        bool fresh = _counter is { Started: false };
        // The modal window owns the live clock until it returns to this panel.
        var preview = PreviewHost.Child as FlipClockRenderer;
        preview?.SetSuspended(true);
        try
        {
            if (fresh) _counter!.Start();
            LaunchClock(this, ReadClockSettings(), minutes, _counter);
        }
        catch (Exception ex) when (SettingsErrors.Expected(ex))
        {
            if (fresh) _counter!.Reset(_counter == Countdown ? SelectedMinutes() * 60 : 0);
            ShowFeedback("Saat başlatılamadı. Ders modunu kapatıp tekrar dene.");
        }
        finally
        {
            preview?.SetSuspended(false);
            UpdateCounterControls();
            _launching = false;
        }
    }

    private void OnStartNow(object sender, RoutedEventArgs e) => ToggleFullScreen();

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
            if (_shortcut == null) _profiles.Save(options);
            else if (!_shortcut.TryApply(options.FullScreenShortcut, () => _profiles.Save(options)))
            {
                ShowFeedback(Conflict);
                return;
            }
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
