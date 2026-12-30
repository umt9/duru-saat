using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Flipqlo;
using Flipqlo.Engine;
using Flipqlo.Native;
using static DuruSaat.Tests.Fixture;

namespace DuruSaat.Tests;

internal static partial class Program
{
    private static void CheckScreens()
    {
        var primary = new Win32.ScreenInfo { Width = 2560, Height = 1440, IsPrimary = true };
        var left = new Win32.ScreenInfo { Left = -1920, Top = -120, Width = 1920, Height = 1080 };
        var screens = new[] { left, primary };
        Test("primary comes first regardless of enumeration order and negative origin", f =>
        {
            var all = DisplaySession.SelectScreens(screens, false, false);
            Expect(all.Count == 2 && all[0].Screen.IsPrimary && all[1].Screen.Left == -1920);
            Expect(all[1].Screen.Top == -120 && all.All(t => !t.Blank));
            Expect(DisplaySession.SelectScreens(screens, false, true).All(t => !t.Blank));
        });
        Test("primary-only leaves the other desktop usable manually and black in the saver", f =>
        {
            var manual = DisplaySession.SelectScreens(screens, true, false);
            var saver = DisplaySession.SelectScreens(screens, true, true);
            Expect(manual.Count == 1 && manual[0].Screen.IsPrimary);
            Expect(saver.Count == 2 && !saver[0].Blank && saver[1].Blank);
            var blank = new ScreensaverWindow(new(), false, null, true);
            Expect(blank.Content == null && blank.Background.ToString() == "#FF000000");
            blank.Close();
        });
        Test("monitor loss, invalid geometry and fallback to a single valid display", f =>
        {
            Expect(DisplaySession.SelectScreens([default, left], true, false).Single().Screen.Width == 1920);
            Expect(DisplaySession.SelectScreens([], false, false).Count == 0);
            Expect(DisplaySession.SelectScreens([primary], true, true).Single().Blank == false);
        });
        Test("screen selection previews without saving and persists across modes", f =>
        {
            var panel = f.Open();
            Expect(panel.ScreenChoice.SelectedIndex == 0 && panel.ShortcutChoice.SelectedIndex == 0);
            panel.ScreenChoice.SelectedIndex = 1;
            panel.ShortcutChoice.SelectedIndex = 8;
            int calls = 0;
            panel.LaunchClock = (_, settings, _, _) => { Expect(settings.PrimaryScreenOnly); calls++; };
            panel.ToggleFullScreen();
            Expect(calls == 1 && !f.Preferences.PrimaryScreenOnly);
            Click(panel.ApplySettings);
            var next = f.Open();
            Expect(next.ScreenChoice.SelectedIndex == 1 && next.ShortcutChoice.SelectedIndex == 8);
            next.LaunchClock = panel.LaunchClock;
            next.TimerMode.IsChecked = true;
            next.ToggleFullScreen();
            next.WatchMode.IsChecked = true;
            next.ToggleFullScreen();
            Expect(calls == 3 && f.Writes == 0);
        });
        Test("shortcut obeys invalid duration and blocks nested launches", f =>
        {
            var w = f.Open();
            int calls = 0, exits = 0;
            w.LaunchClock = (_, _, _, _) =>
            {
                calls++;
                w.ToggleFullScreen();
                w.ExitFullScreen = () => exits++;
                w.ToggleFullScreen();
                w.ExitFullScreen = null;
            };
            w.TimerMode.IsChecked = true;
            w.Duration.SelectedIndex = 3;
            w.CustomMinutes.Text = "0";
            w.ToggleFullScreen();
            Expect(calls == 0);
            w.CustomMinutes.Text = "10";
            w.ToggleFullScreen();
            Expect(calls == 1 && exits == 1 && w.Countdown.Running);
        });
        Test("Windows shortcut conflict, failed save, disable and release on close", f =>
        {
            var p = f.Open();
            var q = new Fixture().Open();
            var first = new WindowInteropHelper(p).EnsureHandle();
            var second = new WindowInteropHelper(q).EnsureHandle();
            using var a = new PanelShortcut(HwndSource.FromHwnd(first)!, () => { });
            using var b = new PanelShortcut(HwndSource.FromHwnd(second)!, () => { });
            try
            {
                int key = Enumerable.Range(1, PanelShortcut.Count).First(k => a.TryApply(k, () => { }));
                int other = Enumerable.Range(1, PanelShortcut.Count).First(k => k != key && b.TryApply(k, () => { }));
                Expect(!a.TryApply(other, () => throw new Exception("conflict saved")) && a.Current == key);
                p.ShortcutChoice.SelectedIndex = other;
                Click(p.ApplySettings);
                Expect(p.Feedback.Text.Contains("Kısayol") && f.Preferences.FullScreenShortcut == 0);
                Expect(b.TryApply(0, () => { }));
                try { a.TryApply(other, () => throw new IOException()); }
                catch (IOException) { }
                Expect(a.Current == key && b.TryApply(other, () => { }));
                Expect(a.TryApply(0, () => { }));
                p.ShortcutChoice.SelectedIndex = key;
                Click(p.ApplySettings);
                Expect(f.Preferences.FullScreenShortcut == key);
                p.Close();
                Expect(b.TryApply(key, () => { }));
            }
            finally { if (new WindowInteropHelper(p).Handle != IntPtr.Zero) p.Close(); q.Close(); }
        });
        Test("live WPF windows survive monitor replacement, one exit preserves the paused timer", f =>
        {
            var p = f.Open();
            p.Opacity = 0;
            p.ShowActivated = p.ShowInTaskbar = false;
            p.Show();
            var now = TimeSpan.Zero;
            var counter = new StudyCounter(1500, () => now);
            counter.Start();
            var views = new List<ScreensaverWindow>();
            var displays = screens.ToList();
            var session = new DisplaySession(new(), p, counter)
            {
                ReadScreens = () => displays,
                CreateWindow = blank =>
                {
                    var w = new ScreensaverWindow(new(), false, counter, blank) { Opacity = 0, Topmost = false };
                    views.Add(w);
                    return w;
                }
            };
            Exception? error = null;
            p.Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            {
                try
                {
                    Expect(views.Count == 2 && views.All(w => w.IsVisible));
                    now = TimeSpan.FromMinutes(10);
                    counter.Pause();
                    displays = [left with { IsPrimary = true, Left = 0 }];
                    session.UpdateLayout();
                    Expect(!views[1].IsVisible && views[0].IsVisible);
                    now += TimeSpan.FromMinutes(5);
                    displays.Add(primary with { IsPrimary = false, Left = 1920 });
                    session.UpdateLayout();
                    Expect(views.Count == 3 && views[2].IsVisible);
                    views[2].Close();
                }
                catch (Exception e) { error = e; p.ExitFullScreen?.Invoke(); }
            });
            try
            {
                session.Run();
                if (error != null) throw error;
                Expect(views.All(w => !w.IsVisible) && p.IsVisible && counter.ReadSeconds() == 900 && !counter.Running);
            }
            finally { p.Close(); }
        });
    }
}
