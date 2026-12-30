using System;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Flipqlo.Engine;

namespace Flipqlo.Rendering;

public sealed class FlipClockRenderer : FrameworkElement
{
    private static readonly CultureInfo DateCulture = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly Typeface DigitTypeface = new(
        new FontFamily("Bahnschrift, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Typeface DateTypeface = new(
        new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

    private readonly ClockEngine _clock;
    private readonly UserSettings _settings;
    private readonly DispatcherTimer _timer;
    private readonly long[] _flipStarted = new long[6];
    private readonly int[] _outgoingDigits = new int[6];
    private DateTime _displayTime;
    private bool _animating;

    private readonly StudyCounter? _counter;
    private readonly TimeProvider _time;
    private readonly bool _shiftEnabled;
    private readonly Brush _digitBrush;
    private readonly Brush _captionBrush;
    private long _loadedAt;
    private (int X, int Y) _shift;
    private int _lastSeconds;
    private HwndSource? _source;
    private bool _attached, _suspended;
    internal TimeSpan? NextUpdate => _timer.IsEnabled ? _timer.Interval : null;

    public FlipClockRenderer(UserSettings settings) : this(settings, null) { }

    internal FlipClockRenderer(UserSettings settings, StudyCounter? counter, bool fullScreen = false,
        TimeProvider? timeProvider = null)
    {
        _counter = counter;
        _time = timeProvider ?? TimeProvider.System;
        _settings = settings;
        _shiftEnabled = fullScreen && settings.PixelShift;
        _digitBrush = settings.NightMode ? DesignTokens.NightDigit : DesignTokens.Digit;
        _captionBrush = settings.NightMode ? DesignTokens.NightText : DesignTokens.MutedText;
        _clock = new ClockEngine { Use24Hour = settings.Use24Hour, ShowSeconds = settings.ShowSeconds };
        _timer = new DispatcherTimer(DispatcherPriority.Normal);
        _timer.Tick += OnTimerTick;
        Refresh(animate: false);
        Loaded += (_, _) =>
        {
            if (_attached) return;
            _attached = true;
            _loadedAt = _time.GetTimestamp();
            _source = PresentationSource.FromVisual(this) as HwndSource;
            _source?.AddHook(OnWindowMessage);
            if (_counter != null) _counter.StateChanged += Resync;
            Resync();
        };
        Unloaded += (_, _) =>
        {
            _attached = false;
            if (_counter != null) _counter.StateChanged -= Resync;
            if (_source is { IsDisposed: false }) _source.RemoveHook(OnWindowMessage);
            _source = null;
            StopUpdates();
        };
    }

    internal void SetSuspended(bool suspended)
    {
        _suspended = suspended;
        if (suspended) StopUpdates();
        else Resync();
    }

    private void StopUpdates()
    {
        _timer.Stop();
        Array.Clear(_flipStarted);
        StopAnimation();
    }

    private IntPtr OnWindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int TimeChange = 0x001E, SettingChange = 0x001A, PowerBroadcast = 0x0218;
        const int ResumeSuspend = 7, ResumeAutomatic = 18;
        if (message is TimeChange or SettingChange ||
            (message == PowerBroadcast && (int)wParam is ResumeSuspend or ResumeAutomatic))
            Resync();
        return IntPtr.Zero;
    }

    private void Resync()
    {
        if (_attached && !_suspended) Refresh(animate: false);
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (_attached && !_suspended) Refresh(animate: true);
    }

    private void Schedule(TimeSpan? delay)
    {
        if (!_attached || _suspended) return;
        if (_shiftEnabled)
        {
            var elapsed = _time.GetElapsedTime(_loadedAt);
            var position = DisplayTiming.ShiftAt(elapsed);
            if (position != _shift) InvalidateVisual();
            _shift = position;
            var nextShift = DisplayTiming.UntilShift(elapsed);
            if (delay == null || nextShift < delay) delay = nextShift;
        }
        if (delay == null) return;
        // The dispatcher can wake a few milliseconds before the digit changes.
        // Allow one timer quantum. Recomputing each boundary prevents accumulated drift.
        const int marginMs = 16;
        _timer.Interval = TimeSpan.FromMilliseconds(Math.Ceiling(delay.Value.TotalMilliseconds) + marginMs);
        _timer.Start();
    }

    private void Refresh(bool animate)
    {
        _timer.Stop();
        int oldCount = _clock.DigitCount;
        bool changed;
        TimeSpan? delay;
        if (_counter == null)
        {
            DateTime now = _time.GetLocalNow().DateTime;
            animate &= DisplayTiming.IsNextUnit(_displayTime, now, _settings.ShowSeconds);
            changed = _clock.Tick(now);
            delay = DisplayTiming.UntilClockChange(now, _settings.ShowSeconds);
            _displayTime = now;
        }
        else
        {
            int seconds = _counter.ReadSeconds(out delay);
            animate &= Math.Abs(_lastSeconds - seconds) == 1;
            changed = _clock.TickDuration(seconds);
            _lastSeconds = seconds;
        }
        Schedule(delay);

        if (!animate || oldCount != _clock.DigitCount)
        {
            Array.Clear(_flipStarted);
            StopAnimation();
            InvalidateVisual();
        }
        else if (changed)
        {
            long started = Stopwatch.GetTimestamp();
            for (int index = 0; index < _clock.DigitCount; index++)
            {
                if (_clock.DigitChanged(index))
                {
                    _flipStarted[index] = started;
                    _outgoingDigits[index] = _clock.PreviousDigits[index];
                }
            }

            if (!_animating)
            {
                _animating = true;
                CompositionTarget.Rendering += OnFrame;
            }
        }
    }

    private void StopAnimation()
    {
        if (!_animating) return;
        CompositionTarget.Rendering -= OnFrame;
        _animating = false;
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        bool active = false;
        for (int index = 0; index < _clock.DigitCount; index++)
        {
            long started = _flipStarted[index];
            if (started == 0)
                continue;

            if (Stopwatch.GetElapsedTime(started).TotalMilliseconds >= DesignTokens.FlipDurationMs)
                _flipStarted[index] = 0;
            else
                active = true;
        }

        InvalidateVisual();
        if (!active)
            StopAnimation();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double width = ActualWidth;
        double height = ActualHeight;
        if (width <= 0 || height <= 0)
            return;

        dc.DrawRectangle(DesignTokens.Background, null, new Rect(0, 0, width, height));

        double baseHeight = height * 0.40 * _settings.OverallScale;
        double cardHeight = baseHeight * _settings.VerticalScale;
        double cardWidth = baseHeight * 0.70 * _settings.HorizontalScale;
        double digitGap = cardHeight * 0.045;
        double separatorWidth = cardHeight * 0.26;
        int groups = _clock.DigitCount / 2;
        double clockWidth = groups * (2 * cardWidth + digitGap) + (groups - 1) * separatorWidth;
        double widthLimit = _settings.OverallScalePct > 100 ? 0.96 : 0.88;
        double fit = Math.Min(1, Math.Min(width * widthLimit / clockWidth, height * 0.64 / cardHeight));
        cardHeight *= fit;
        cardWidth *= fit;
        digitGap *= fit;
        separatorWidth *= fit;
        clockWidth *= fit;

        double x = (width - clockWidth) / 2;
        double y = (height - cardHeight) / 2;
        var scale = VisualTreeHelper.GetDpi(this);
        double dpi = scale.PixelsPerDip;
        bool translate = _shift != default && width >= 320 && height >= 240;
        if (translate)
            dc.PushTransform(new TranslateTransform(_shift.X / scale.DpiScaleX, _shift.Y / scale.DpiScaleY));
        for (int group = 0; group < groups; group++)
        {
            DrawCard(dc, new Rect(x, y, cardWidth, cardHeight), group * 2, dpi);
            x += cardWidth + digitGap;
            DrawCard(dc, new Rect(x, y, cardWidth, cardHeight), group * 2 + 1, dpi);
            x += cardWidth;
            if (group < groups - 1)
            {
                double cx = x + separatorWidth / 2;
                double radius = Math.Min(cardHeight * 0.023, separatorWidth * 0.17);
                dc.DrawEllipse(_digitBrush, null, new Point(cx, y + cardHeight * 0.39), radius, radius);
                dc.DrawEllipse(_digitBrush, null, new Point(cx, y + cardHeight * 0.61), radius, radius);
                x += separatorWidth;
            }
        }

        if (_counter == null && (_settings.ShowDate || !_settings.Use24Hour))
            DrawCaption(dc, width, y + cardHeight + Math.Max(6, cardHeight * 0.14), cardHeight, dpi);
        if (translate) dc.Pop();
    }

    internal static string FormatDate(DateTime time, StudyDateFormat style) =>
        time.ToString(style switch
        {
            StudyDateFormat.DayAndWeekday => "d MMMM dddd",
            StudyDateFormat.Numeric => "dd.MM.yyyy",
            _ => "d MMMM yyyy"
        }, DateCulture);

    private void DrawCaption(DrawingContext dc, double width, double y, double cardHeight, double dpi)
    {
        double size = Math.Min(30, Math.Min(width * 0.03, Math.Max(10, cardHeight * 0.084)));
        if (size < 8)
            return;

        string caption = _settings.ShowDate ? FormatDate(_displayTime, _settings.DateFormat) : string.Empty;

        if (!_settings.Use24Hour)
        {
            string period = _displayTime.ToString("tt", CultureInfo.CurrentCulture);
            if (!string.IsNullOrWhiteSpace(period))
                caption = _settings.ShowDate ? $"{caption}   ·   {period}" : period;
        }

        var text = new FormattedText(caption, DateCulture, FlowDirection.LeftToRight,
            DateTypeface, size, _captionBrush, dpi)
        {
            MaxTextWidth = width * 0.9,
            MaxLineCount = 1,
            Trimming = TextTrimming.CharacterEllipsis
        };
        dc.DrawText(text, new Point((width - text.Width) / 2, y));
    }

    private void DrawCard(DrawingContext dc, Rect bounds, int index, double dpi)
    {
        double radius = Math.Min(bounds.Height * 0.055, bounds.Width * 0.15);
        var shadow = bounds;
        shadow.Offset(0, bounds.Height * 0.025);
        dc.DrawRoundedRectangle(DesignTokens.CardShadow, null, shadow, radius, radius);

        double half = bounds.Height / 2;
        double hinge = bounds.Y + half;
        var top = new Rect(bounds.X, bounds.Y, bounds.Width, half);
        var bottom = new Rect(bounds.X, hinge, bounds.Width, half);
        double size = Math.Min(bounds.Height * 0.79, bounds.Width * 1.37);
        FormattedText current = CreateDigit(_clock.CurrentDigits[index], size, dpi);

        dc.PushClip(new RectangleGeometry(bounds, radius, radius));
        long started = _flipStarted[index];
        if (started == 0)
        {
            DrawHalf(dc, bounds, top, DesignTokens.TopFace, current);
            DrawHalf(dc, bounds, bottom, DesignTokens.BottomFace, current);
        }
        else
        {
            FormattedText outgoing = CreateDigit(_outgoingDigits[index], size, dpi);
            double progress = Math.Min(1, Stopwatch.GetElapsedTime(started).TotalMilliseconds / DesignTokens.FlipDurationMs);
            DrawHalf(dc, bounds, top, DesignTokens.TopFace, current);
            DrawHalf(dc, bounds, bottom, DesignTokens.BottomFace, outgoing);
            if (progress < 0.5)
            {
                double phase = 2 * progress;
                DrawFlap(dc, bounds, top, DesignTokens.TopFace, outgoing, hinge, 1 - phase * phase);
            }
            else
            {
                double phase = 2 * (1 - progress);
                DrawFlap(dc, bounds, bottom, DesignTokens.BottomFace, current, hinge, 1 - phase * phase);
            }
        }

        dc.DrawLine(DesignTokens.Seam, new Point(bounds.Left, hinge), new Point(bounds.Right, hinge));
        dc.Pop();
        dc.DrawRoundedRectangle(null, DesignTokens.CardRim, bounds, radius, radius);
    }

    private FormattedText CreateDigit(int digit, double size, double dpi) =>
        new(digit.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, DigitTypeface, size, _digitBrush, dpi);

    private static void DrawHalf(DrawingContext dc, Rect bounds, Rect half, Brush face, FormattedText digit)
    {
        dc.PushClip(new RectangleGeometry(half));
        dc.DrawRectangle(face, null, half);
        double x = bounds.X + (bounds.Width - digit.Width) / 2;
        double y = bounds.Y + (bounds.Height + digit.Extent) / 2 - digit.Height - digit.OverhangAfter;
        dc.DrawText(digit, new Point(x, y));
        dc.Pop();
    }

    private static void DrawFlap(DrawingContext dc, Rect bounds, Rect half, Brush face,
        FormattedText digit, double hinge, double scale)
    {
        dc.PushTransform(new ScaleTransform(1, scale, bounds.X, hinge));
        DrawHalf(dc, bounds, half, face, digit);
        var shade = new SolidColorBrush(Color.FromScRgb((float)((1 - scale) * DesignTokens.FlapShadowMaxAlpha), 0, 0, 0));
        shade.Freeze();
        dc.DrawRectangle(shade, null, half);
        dc.Pop();
    }
}
