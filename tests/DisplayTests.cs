using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Flipqlo;
using Flipqlo.Engine;
using Flipqlo.Rendering;
using static DuruSaat.Tests.Fixture;

namespace DuruSaat.Tests;

internal static partial class Program
{
    private sealed class Clock : TimeProvider
    {
        public TimeSpan Elapsed;
        public DateTimeOffset Wall = new(2026, 9, 30, 23, 59, 59, 750, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => Elapsed.Ticks;
        public override DateTimeOffset GetUtcNow() => Wall;
    }

    private static void Attach(FrameworkElement view) =>
        view.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
    private static void Detach(FrameworkElement view) =>
        view.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));

    private static bool ScheduledNear(FlipClockRenderer view, TimeSpan boundary) =>
        view.NextUpdate is { } delay && delay >= boundary && delay <= boundary + TimeSpan.FromMilliseconds(17);

    private static void CheckDisplay()
    {
        Test("appearance preview, persistence and old defaults without Windows writes", f =>
        {
            var w = f.Open();
            Expect(w.NormalMode.IsChecked == true && w.NightMode.IsChecked == false && w.PixelShift.IsChecked == false);
            var old = w.PreviewHost.Child;
            w.NightMode.IsChecked = true;
            w.PixelShift.IsChecked = true;
            Expect(old != w.PreviewHost.Child && !f.Preferences.NightMode && !f.Preferences.PixelShift);
            Click(w.ApplySettings);
            var next = f.Open();
            Expect(next.NightMode.IsChecked == true && next.NormalMode.IsChecked == false && next.PixelShift.IsChecked == true);
            next.NormalMode.IsChecked = true;
            next.PixelShift.IsChecked = false;
            Click(next.ApplySettings);
            Expect(!f.Preferences.NightMode && !f.Preferences.PixelShift && f.Writes == 0);
        });
        Test("clock, countdown and stopwatch share night mode and keep paused measurements", f =>
        {
            var w = f.Open();
            w.NightMode.IsChecked = w.PixelShift.IsChecked = true;
            int calls = 0;
            w.LaunchClock = (_, settings, _, _) =>
            {
                Expect(settings.NightMode && settings.PixelShift);
                calls++;
            };
            Click(w.StartNow);
            w.TimerMode.IsChecked = true;
            Click(w.StartNow);
            w.WatchMode.IsChecked = true;
            Click(w.StartNow);
            w.ClockMode.IsChecked = true;
            w.NormalMode.IsChecked = true;
            Expect(w.StopwatchCounter.Started && w.Countdown.Started);
            Expect(!w.StopwatchCounter.Running && !w.Countdown.Running && calls == 3);
        });
        Test("next change aligns with minute, second and midnight, skips stale flips", f =>
        {
            DateTime now = new(2026, 12, 31, 23, 59, 59, 999);
            Expect(DisplayTiming.UntilClockChange(now, false) == TimeSpan.FromMilliseconds(1));
            Expect(DisplayTiming.UntilClockChange(now, true) == TimeSpan.FromMilliseconds(1));
            var midnight = now.AddMilliseconds(1);
            Expect(DisplayTiming.UntilClockChange(midnight, false) == TimeSpan.FromMinutes(1));
            Expect(DisplayTiming.UntilClockChange(midnight, true) == TimeSpan.FromSeconds(1));
            Expect(DisplayTiming.IsNextUnit(now, midnight, false) && DisplayTiming.IsNextUnit(now, midnight, true));
            Expect(!DisplayTiming.IsNextUnit(now, midnight.AddMinutes(10), false));
            Expect(!DisplayTiming.IsNextUnit(midnight, now, true));
        });
        Test("counter uses its own fractional second, pauses, resumes and notifies once", f =>
        {
            TimeSpan now = TimeSpan.Zero;
            var timer = new StudyCounter(2, () => now);
            int alerts = 0;
            timer.Completed += () => alerts++;
            Expect(timer.ReadSeconds(out var delay) == 2 && delay == null);
            timer.Start();
            now += TimeSpan.FromMilliseconds(875);
            Expect(timer.ReadSeconds(out delay) == 2 && delay == TimeSpan.FromMilliseconds(125));
            timer.Pause();
            now += TimeSpan.FromMinutes(15);
            Expect(timer.ReadSeconds(out delay) == 2 && delay == null);
            timer.Start();
            now += TimeSpan.FromMilliseconds(125);
            Expect(timer.ReadSeconds(out delay) == 1 && delay == TimeSpan.FromSeconds(1));
            now += TimeSpan.FromMinutes(2);
            Expect(timer.ReadSeconds(out delay) == 0 && delay == null && timer.ReadSeconds() == 0 && alerts == 1);
        });
        Test("renderer stops during pause and after completion on multiple displays", f =>
        {
            var now = TimeSpan.Zero;
            var timer = new StudyCounter(2, () => now);
            int alerts = 0;
            timer.Completed += () => alerts++;
            var views = new[] { new FlipClockRenderer(new(), timer), new FlipClockRenderer(new(), timer, true) };
            foreach (var view in views) Attach(view);
            Expect(views.All(v => v.NextUpdate == null));
            timer.Start();
            Expect(views.All(v => ScheduledNear(v, TimeSpan.FromSeconds(1))));
            now += TimeSpan.FromMilliseconds(350);
            timer.Pause();
            Expect(views.All(v => v.NextUpdate == null));
            timer.Start();
            Expect(views.All(v => ScheduledNear(v, TimeSpan.FromMilliseconds(650))));
            now += TimeSpan.FromSeconds(3);
            foreach (var view in views) view.SetSuspended(false);
            Expect(views.All(v => v.NextUpdate == null) && alerts == 1);
            foreach (var view in views) Detach(view);
            timer.Reset(60);
            timer.Start();
            Expect(views.All(v => v.NextUpdate == null));
        });
        Test("real WPF dispatcher completes a one-second timer once with two views", f =>
        {
            var frame = new DispatcherFrame();
            var limit = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
            limit.Tick += (_, _) => frame.Continue = false;
            var timer = new StudyCounter(1);
            var panel = new FlipClockRenderer(new(), timer);
            var screen = new FlipClockRenderer(new(), timer, true);
            int alerts = 0;
            timer.Completed += () =>
            {
                alerts++;
                Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,
                    () => frame.Continue = false);
            };
            Attach(panel);
            Attach(screen);
            try
            {
                limit.Start();
                timer.Start();
                Dispatcher.PushFrame(frame);
                Expect(alerts == 1 && timer.Finished && !timer.Running && timer.ReadSeconds() == 0);
            }
            finally
            {
                limit.Stop();
                Detach(panel);
                Detach(screen);
            }
        });
        Test("panel yields its clock in fullscreen and resumes even after launch failure", f =>
        {
            var w = f.Open();
            var preview = (FlipClockRenderer)w.PreviewHost.Child;
            Attach(preview);
            Expect(preview.NextUpdate != null);
            w.LaunchClock = (_, _, _, _) =>
            {
                Expect(preview.NextUpdate == null);
                throw new System.IO.IOException();
            };
            Click(w.StartNow);
            Expect(preview.NextUpdate != null);
            Detach(preview);
            Expect(preview.NextUpdate == null);
        });
        Test("OLED offsets stay bounded and never accumulate", f =>
        {
            var previous = (X: 0, Y: 0);
            for (int minute = 0; minute < 1440; minute++)
            {
                var span = TimeSpan.FromMinutes(minute);
                var pos = DisplayTiming.ShiftAt(span);
                Expect(pos.X * pos.X + pos.Y * pos.Y <= 4);
                int dx = pos.X - previous.X, dy = pos.Y - previous.Y;
                Expect(dx * dx + dy * dy <= 4);
                Expect((pos != previous) == (minute > 0 && minute % 5 == 0));
                Expect(DisplayTiming.UntilShift(span) == TimeSpan.FromMinutes(5 - minute % 5));
                previous = pos;
            }
        });
        Test("OLED only schedules on full screens, independent of a stopped counter", f =>
        {
            var settings = new UserSettings { PixelShift = true };
            var clock = new Clock();
            var watch = new StudyCounter();
            var preview = new FlipClockRenderer(settings, watch, false, clock);
            var screen = new FlipClockRenderer(settings, watch, true, clock);
            Attach(preview);
            Attach(screen);
            Expect(preview.NextUpdate == null && ScheduledNear(screen, TimeSpan.FromMinutes(5)));
            clock.Elapsed = TimeSpan.FromMinutes(5) - TimeSpan.FromTicks(1);
            screen.SetSuspended(false);
            Expect(ScheduledNear(screen, TimeSpan.FromTicks(1)));
            clock.Elapsed = TimeSpan.FromMinutes(5);
            screen.SetSuspended(false);
            Expect(ScheduledNear(screen, TimeSpan.FromMinutes(5)));
            Detach(screen);
            Detach(preview);
        });
        Test("clock resynchronizes after sleep and manual time changes", f =>
        {
            var clock = new Clock();
            var view = new FlipClockRenderer(new(), null, false, clock);
            Attach(view);
            Expect(ScheduledNear(view, TimeSpan.FromMilliseconds(250)));
            view.SetSuspended(true);
            clock.Wall = clock.Wall.AddMinutes(38).AddMilliseconds(250);
            view.SetSuspended(false);
            Expect(ScheduledNear(view, TimeSpan.FromMinutes(1)));
            clock.Wall = clock.Wall.AddSeconds(-4);
            view.SetSuspended(false);
            Expect(ScheduledNear(view, TimeSpan.FromSeconds(4)));
            Detach(view);
        });
        Test("night mode dims digits, separators and date but keeps the black canvas", f =>
        {
            var opts = new UserSettings { ShowDate = true, ShowSeconds = true, DateFormat = StudyDateFormat.DayAndWeekday };
            var clock = new Clock();
            var normal = Pixels(new FlipClockRenderer(opts, null, false, clock));
            var night = Pixels(new FlipClockRenderer(opts with { NightMode = true }, null, false, clock));
            Expect(normal.Max() == 240 && night.Max() == 153);
            int caption = CaptionStart(normal, 640);
            Expect(normal.Skip(caption).Max() > night.Skip(caption).Max());
            Expect(night.Skip(caption).Max() > 70);
            Expect(normal[0] == 0 && night[0] == 0);
            for (int i = 0; i < normal.Length; i++) Expect(night[i] <= normal[i]);
        });
        Test("full screen: three sizes at 100/125/150% DPI, time and date move together", f =>
        {
            foreach (int size in new[] {75, 100, 125})
            foreach (double scale in new[] {1.0, 1.25, 1.5})
            {
                var clock = new Clock();
                var opts = new UserSettings
                {
                    PixelShift = true, OverallScalePct = size, ShowDate = true, ShowSeconds = true,
                    DateFormat = StudyDateFormat.DayAndWeekday
                };
                var screen = new FlipClockRenderer(opts, null, true, clock);
                VisualTreeHelper.SetRootDpi(screen, new DpiScale(scale, scale));
                Attach(screen);
                var original = Pixels(screen, scale);
                clock.Elapsed = TimeSpan.FromMinutes(10);
                screen.SetSuspended(false);
                var moved = Pixels(screen, scale);
                int width = (int)(640 * scale);
                int split = CaptionStart(original, width);
                Expect(LeftEdge(moved, width, 0, split) - LeftEdge(original, width, 0, split) == 2);
                Expect(LeftEdge(moved, width, split, moved.Length) - LeftEdge(original, width, split, original.Length) == 2);
                Expect(!moved.Take(width).Any(b => b != 0) && !moved.TakeLast(width).Any(b => b != 0));
                for (int row = 0; row < moved.Length; row += width)
                    Expect(moved[row] == 0 && moved[row + width - 1] == 0);
                Detach(screen);
            }
        });
    }

    private static byte[] Pixels(FlipClockRenderer view, double scale = 1)
    {
        var size = new Size(640, 360);
        view.Measure(size);
        view.Arrange(new Rect(size));
        view.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)(size.Width * scale), (int)(size.Height * scale),
            scale * 96, scale * 96, PixelFormats.Pbgra32);
        bitmap.Render(view);
        var colors = new int[bitmap.PixelWidth * bitmap.PixelHeight];
        bitmap.CopyPixels(colors, bitmap.PixelWidth * 4, 0);
        return Array.ConvertAll(colors, value => (byte)(value & 255));
    }

    // Find the empty band between the last line of text and the card shadows.
    // The width limit changes the caption position even at the same resolution.
    private static int CaptionStart(byte[] pixels, int width)
    {
        int last = Array.FindLastIndex(pixels, value => value > 60);
        Expect(last > 0);
        int row = last / width;
        while (row > 0 && pixels.AsSpan(row * width, width).ContainsAnyExcept((byte)0)) row--;
        Expect(row > 0 && last / width - row < 40);
        return row * width;
    }

    private static int LeftEdge(byte[] pixels, int width, int start, int end)
    {
        int x = width;
        for (int i = start; i < end; i++)
            if (pixels[i] > 60) x = Math.Min(x, i % width);
        return x;
    }
}
