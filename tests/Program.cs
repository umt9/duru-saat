using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Flipqlo;
using Flipqlo.Engine;
using Flipqlo.Native;
using Flipqlo.Rendering;
using Microsoft.Win32;
using static DuruSaat.Tests.Fixture;

namespace DuruSaat.Tests;

internal static class Program
{
    private static int passed, failed;

    private static void Expect(bool ok, [CallerArgumentExpression(nameof(ok))] string? condition = null)
    {
        if (!ok) throw new Exception(condition);
    }

    private static void Test(string name, Action<Fixture> run)
    {
        try
        {
            run(new Fixture());
            Console.WriteLine("PASS " + name);
            passed++;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("FAIL " + name + " " + ex);
            failed++;
        }
    }

    [STAThread]
    public static int Main(string[] args)
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        Test("5 -> 15 minutes + seconds via Enable only", f =>
        {
            var w = f.Open();
            Expect(w.IdleMinutes.Text == "5");
            w.IdleMinutes.Text = "15";
            w.ShowSeconds.IsChecked = true;
            Expect(w.Feedback.Text.Contains("Kaydedilmemiş"));
            Click(w.ToggleScreenSaver);
            Expect(f.State.IsEnabled && f.State.TimeoutSeconds == 900);
            Expect(f.Preferences.ShowSeconds && f.Preferences.TimeoutSeconds == 900);
            var reopened = f.Open();
            Expect(reopened.IdleMinutes.Text == "15" && reopened.ShowSeconds.IsChecked == true);
            Expect(w.ScreenSaverStatus.Text == "Duru Saat etkin");
            Expect(!w.Feedback.Text.Contains("Kaydedilmemiş"));
        });

        Test("inactive Apply keeps the other saver at 10 min, enable 3 min then restore", f =>
        {
            var old = f.State = new(Local, new(Other, true), true, 600);
            var w = f.Open();
            w.IdleMinutes.Text = "3";
            Click(w.ApplySettings);
            Expect(f.Writes == 0 && f.State == old && f.Backup == null);
            w = f.Open();
            Expect(w.IdleMinutes.Text == "3");
            Click(w.ToggleScreenSaver);
            Expect(f.State.IsEnabled && f.State.TimeoutSeconds == 180);
            w.IdleMinutes.Text = "12";
            Click(w.ApplySettings);
            Expect(f.State.TimeoutSeconds == 720);
            Click(w.ToggleScreenSaver);
            Expect(f.State == old && f.Backup == null);
            Expect(w.IdleMinutes.Text == "12");
        });

        foreach (string bad in new[] { "", "  ", "0", "-1", "1441", "1,5", "2.5", "abc", "9999999999999" })
            Test("invalid timeout [" + bad + "] blocks Apply and Enable", f =>
            {
                var w = f.Open();
                w.IdleMinutes.Text = bad;
                w.ShowDate.IsChecked = true;
                Click(w.ApplySettings);
                Click(w.ToggleScreenSaver);
                Expect(f.Writes == 0 && f.Preferences == new UserSettings());
                Expect(w.Feedback.Text.Contains("1440"));
            });

        foreach (var minutes in new[] { 1, 1440 })
            Test("minute boundary " + minutes, f =>
            {
                var w = f.Open();
                w.IdleMinutes.Text = minutes.ToString();
                Click(w.ToggleScreenSaver);
                Expect(f.State.TimeoutSeconds == minutes * 60 && f.State.IsEnabled);
            });

        Test("preserve 90 seconds, change date format, do not touch Windows", f =>
        {
            f.State = new(Local, new(Local), true, 90);
            var w = f.Open();
            Expect(w.IdleMinutes.Text == "1,5");
            w.ShowDate.IsChecked = true;
            w.DateFormat.SelectedIndex = 2;
            Click(w.ApplySettings);
            Expect(f.Writes == 0 && f.State.TimeoutSeconds == 90 && f.Preferences.ShowDate);
            Expect(f.Preferences.DateFormat == StudyDateFormat.Numeric);
            Expect(f.Open().IdleMinutes.Text == "1,5");
            w.IdleMinutes.Text = "2,5";
            Click(w.ApplySettings);
            Expect(f.State.TimeoutSeconds == 90 && w.Feedback.Text.Contains("1440"));
        });

        Test("startup with zero timeout, restore disabled state on uninstall", f =>
        {
            var old = f.State = new(Local, new(null), false, 0);
            var w = f.Open();
            Click(w.ToggleScreenSaver);
            Expect(f.State.IsEnabled && f.State.TimeoutSeconds == 300);
            new SaverController(f, f).Restore(uninstall: true);
            Expect(f.State == old && f.Backup == null);
        });
        Test("uninstall after user selected a third saver", f =>
        {
            var w = f.Open();
            Click(w.ToggleScreenSaver);
            var changed = f.State = new(Local, new(Other), true, 1200);
            int writes = f.Writes;
            new SaverController(f, f).Restore(uninstall: true);
            Expect(f.State == changed && f.Writes == writes && f.Backup == null);
        });
        Test("external timeout and activation flag preserved on uninstall", f =>
        {
            f.State = new(Local, new(Other), true, 600);
            var w = f.Open();
            w.IdleMinutes.Text = "8";
            Click(w.ToggleScreenSaver);
            f.State = f.State with { Active = false, TimeoutSeconds = 77 };
            new SaverController(f, f).Restore(uninstall: true);
            Expect(f.State == new SaverState(Local, new(Other), false, 77));
        });
        Test("new Windows timeout supersedes older baseline", f =>
        {
            var w = f.Open();
            w.IdleMinutes.Text = "12";
            Click(w.ToggleScreenSaver);
            f.State = f.State with { TimeoutSeconds = 90 };
            w = f.Open();
            w.IdleMinutes.Text = "4";
            Click(w.ApplySettings);
            Expect(f.State.TimeoutSeconds == 240);
            Click(w.ToggleScreenSaver);
            Expect(f.State.TimeoutSeconds == 90 && !f.State.Active);
        });
        Test("v1.0.0 upgrade, no unknown predecessor invented", f =>
        {
            f.State = new(Local, new(Local), true, 90);
            var w = f.Open();
            w.IdleMinutes.Text = "6";
            Click(w.ApplySettings);
            Expect(f.State.TimeoutSeconds == 360);
            Click(w.ToggleScreenSaver);
            Expect(!f.State.Active && f.State.Selection.Path == null && f.State.TimeoutSeconds == 90);
        });
        Test("stale panel cannot take over another saver", f =>
        {
            var w = f.Open();
            var changed = f.State = new(Local, new(Other), true, 333);
            Click(w.ToggleScreenSaver);
            Expect(f.State == changed && f.Writes == 0 && w.Feedback.Text.Contains("değişti"));
        });
        Test("policy controlled timeout is never set", f =>
        {
            f.State = f.State with { IsTimeoutManaged = true, TimeoutSeconds = 90 };
            f.Preferences = new() { TimeoutSeconds = 444 };
            var w = f.Open();
            Expect(!w.IdleMinutes.IsEnabled && w.IdleMinutes.Text == "1,5");
            Click(w.ToggleScreenSaver);
            Expect(f.State.IsEnabled && f.State.TimeoutSeconds == 90 && f.Preferences.TimeoutSeconds == 444);
            Click(w.ToggleScreenSaver);
            Expect(f.State.TimeoutSeconds == 90 && !f.State.IsEnabled);
        });
        Test("managed selection and missing binary", f =>
        {
            f.State = f.State with { IsSelectionManaged = true };
            Expect(!f.Open().ToggleScreenSaver.IsEnabled);
            f.State = f.State with { LocalPath = null, IsSelectionManaged = false };
            Expect(!f.Open().ToggleScreenSaver.IsEnabled && f.Writes == 0);
        });

        foreach (var stage in new[] { "save", "backup", "select", "seconds", "active", "ignored" })
            Test("activation failure: " + stage, f =>
            {
                var old = f.State;
                var w = f.Open();
                w.IdleMinutes.Text = "25";
                w.ShowSeconds.IsChecked = true;
                f.FailNext = stage;
                f.IgnoreTime = stage == "ignored";
                Click(w.ToggleScreenSaver);
                Expect(f.State == old && f.Backup == null);
                Expect(w.Feedback.Text.Contains(stage == "save" ? "kaydedilemedi" : "Tercihler kaydedildi"));
                Expect(f.Preferences.ShowSeconds == (stage != "save"));
                f.IgnoreTime = false;
                Click(w.ToggleScreenSaver);
                Expect(f.State.IsEnabled && f.State.TimeoutSeconds == 1500);
            });

        Test("unreadable storage blocks overwriting preferences", f =>
        {
            f.FailNext = "load";
            var w = f.Open();
            Expect(!w.ApplySettings.IsEnabled && !w.ToggleScreenSaver.IsEnabled && f.Writes == 0);
        });
        Test("failed restore retains undo data to retry", f =>
        {
            var old = f.State;
            var w = f.Open();
            w.IdleMinutes.Text = "12";
            Click(w.ToggleScreenSaver);
            var active = f.State;
            f.FailNext = "seconds";
            Click(w.ToggleScreenSaver);
            Expect(f.State == active && f.Backup != null);
            Click(w.ToggleScreenSaver);
            Expect(f.State == old && f.Backup == null);
        });
        Test("clock at midnight, then a jump to 09:37", f =>
        {
            var clock = new ClockEngine { ShowSeconds = true };
            var end = new DateTime(2026, 12, 31, 23, 59, 59);
            clock.Tick(end);
            Expect(clock.CurrentDigits.SequenceEqual(new[] {2, 3, 5, 9, 5, 9}));
            Expect(clock.Tick(end.AddSeconds(1)));
            Expect(clock.CurrentDigits.SequenceEqual(new int[6]));
            clock.ShowSeconds = false;
            clock.Tick(new DateTime(2027, 1, 1, 9, 37, 25));
            Expect(clock.CurrentDigits.SequenceEqual(new[] {0, 9, 3, 7}));
        });

        Test("stale profile cannot overwrite another panel", f =>
        {
            var first = f.Open();
            var second = f.Open();
            first.ShowDate.IsChecked = true;
            Click(first.ApplySettings);
            second.IdleMinutes.Text = "17";
            Click(second.ToggleScreenSaver);
            Expect(f.Writes == 0 && f.Preferences.ShowDate && second.Feedback.Text.Contains("başka bir pencerede"));
        });
        Test("pending changes clear when edits are reverted", f =>
        {
            var w = f.Open();
            w.IdleMinutes.Text = "6";
            Expect(w.Feedback.Text.Contains("Kaydedilmemiş"));
            w.IdleMinutes.Text = "5";
            Expect(w.Feedback.Text.Length == 0);
        });
        Test("Turkish caption formats across midnight", f =>
        {
            var day = new DateTime(2026, 12, 4);
            Expect(FlipClockRenderer.FormatDate(day, StudyDateFormat.DayAndWeekday) == "4 Aralık Cuma");
            Expect(FlipClockRenderer.FormatDate(day, StudyDateFormat.Numeric) == "04.12.2026");
            Expect(FlipClockRenderer.FormatDate(day, StudyDateFormat.LongDate) == "4 Aralık 2026");
            Expect(FlipClockRenderer.FormatDate(day.AddDays(1), StudyDateFormat.DayAndWeekday) == "5 Aralık Cumartesi");
        });
        if (args.Contains("--registry")) Test("isolated registry: migration and per-copy restore", CheckRegistry);
        if (Array.IndexOf(args, "--render") is int i && i >= 0)
            Test("render WPF panel", f => Render(f, args[i + 1]));
        Test("preview ignores wheel, full screen exits on wheel", f =>
        {
            var preview = new ScreensaverWindow(new UserSettings(), isPreview: true);
            var saver = new ScreensaverWindow(new UserSettings());
            Expect(saver.Title == "Duru Saat");
            static MouseWheelEventArgs Wheel() => new(Mouse.PrimaryDevice, Environment.TickCount, 120)
                { RoutedEvent = Mouse.MouseWheelEvent };
            int step = 0;
            app.Dispatcher.BeginInvoke(DispatcherPriority.Normal, () =>
            {
                step = 1;
                preview.RaiseEvent(Wheel());
                app.Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
                {
                    step = 2;
                    saver.RaiseEvent(Wheel());
                    app.Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
                    {
                        step = 3;
                        app.Shutdown();
                    });
                });
            });
            app.Run();
            Expect(step == 2);
        });
        Console.WriteLine($"{passed} passed, {failed} failed");
        return failed == 0 ? 0 : 1;
    }

    private static void CheckRegistry(Fixture f)
    {
        // Volatile, random test keys only. Never use Duru Saat, Flipqlo or Desktop.
        string root = @"Software\DuruSaat-Test-" + Guid.NewGuid().ToString("N");
        string legacy = root + "-legacy";
        try
        {
            using var source = Registry.CurrentUser.CreateSubKey(legacy, true, RegistryOptions.Volatile);
            using var destination = Registry.CurrentUser.CreateSubKey(root, true, RegistryOptions.Volatile);
            source.SetValue("ShowSeconds", 1);
            source.SetValue("DateFormat", 2);
            source.SetValue("OverallScalePct", 125);
            var store = new ProfileStore(root, legacy);
            var settings = store.Load();
            Expect(settings.ShowSeconds && settings.DateFormat == StudyDateFormat.Numeric && settings.OverallScalePct == 125);
            source.SetValue("ShowSeconds", 0);
            Expect(store.Load() == settings);
            store.Save(settings with { TimeoutSeconds = 90, ShowDate = true });
            Expect(store.Load().TimeoutSeconds == 90 && store.Load().ShowDate);
            Expect(source.GetValue("ShowDate") == null && source.GetValue("Preferences") == null);
            var backup = new RestorePoint(new SaverSelection(Other, true), true, 90, 600);
            store.SaveRestorePoint(Local, backup);
            Expect(store.ReadRestorePoint(Local) == backup);
            Expect(store.ReadRestorePoint(Other) == null);
            store.SaveRestorePoint(Local, null);
            Expect(store.ReadRestorePoint(Local) == null);
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKey(root, false);
            Registry.CurrentUser.DeleteSubKey(legacy, false);
        }
    }

    private static void Render(Fixture f, string filename)
    {
        var w = f.Open();
        w.IdleMinutes.Text = "15";
        w.ShowSeconds.IsChecked = true;
        Click(w.ToggleScreenSaver);
        var visual = (FrameworkElement)w.Content;
        var size = new Size(w.Width, w.Height);
        visual.Measure(size);
        visual.Arrange(new Rect(size));
        visual.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)size.Width, (int)size.Height, 96, 96, PixelFormats.Pbgra32);
        var bg = new DrawingVisual();
        using (var dc = bg.RenderOpen())
            dc.DrawRectangle(w.Background, null, new Rect(size));
        bitmap.Render(bg);
        bitmap.Render(visual);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = File.Create(filename);
        png.Save(output);
    }
}
