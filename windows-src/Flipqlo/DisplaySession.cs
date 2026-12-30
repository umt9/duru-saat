using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Flipqlo.Engine;
using Flipqlo.Native;

namespace Flipqlo;

// Keep the primary window at slot zero. A topology change moves that window
// rather than closing the session or starting a second measurement.
internal sealed class DisplaySession(UserSettings settings, ConfigWindow? panel, StudyCounter? counter)
{
    internal readonly record struct Target(Win32.ScreenInfo Screen, bool Blank);
    private readonly List<ScreensaverWindow> windows = new();
    private readonly DispatcherFrame frame = new();
    private readonly DispatcherTimer refresh = new() { Interval = TimeSpan.FromMilliseconds(150) };
    internal Func<List<Win32.ScreenInfo>> ReadScreens { get; init; } = Win32.GetAllScreens;
    internal Func<bool, ScreensaverWindow> CreateWindow { get; init; } =
        blank => new ScreensaverWindow(settings, false, counter, blank);

    internal static List<Target> SelectScreens(IEnumerable<Win32.ScreenInfo> screens, bool primaryOnly, bool automatic)
    {
        var sorted = screens.Where(s => s.Width > 0 && s.Height > 0)
            .OrderByDescending(s => s.IsPrimary).ThenBy(s => s.Left).ThenBy(s => s.Top);
        var result = new List<Target>();
        foreach (var screen in sorted)
        {
            bool blank = primaryOnly && result.Count > 0;
            if (blank && !automatic) break;
            result.Add(new Target(screen, blank));
        }
        return result;
    }

    private void Exit() => frame.Continue = false;
    private void WindowClosed(object? sender, EventArgs e) => Exit();

    private IntPtr DisplayChanged(IntPtr handle, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int DisplayChange = 0x007E, DpiChange = 0x02E0;
        if (message is DisplayChange or DpiChange && frame.Continue)
        {
            refresh.Stop();
            refresh.Start();
        }
        return IntPtr.Zero;
    }

    private void RemoveLast()
    {
        var window = windows[^1];
        windows.RemoveAt(windows.Count - 1);
        window.Closed -= WindowClosed;
        if (PresentationSource.FromVisual(window) is HwndSource source && !source.IsDisposed)
            source.RemoveHook(DisplayChanged);
        if (window.IsVisible) window.Close();
    }

    internal void UpdateLayout()
    {
        var targets = SelectScreens(ReadScreens(), settings.PrimaryScreenOnly, panel == null);
        if (targets.Count == 0)
        {
            Exit();
            return;
        }

        for (int i = 0; i < targets.Count && frame.Continue; i++)
        {
            var target = targets[i];
            bool create = i >= windows.Count;
            if (create)
            {
                var window = CreateWindow(target.Blank);
                window.ManagedSession = true;
                window.ShowActivated = i == 0 && panel?.ShowActivated != false;
                if (panel != null) window.Owner = panel;
                windows.Add(window);
                window.Closed += WindowClosed;
            }
            var screen = target.Screen;
            windows[i].SetBounds(screen.Left, screen.Top, screen.Width, screen.Height);
            if (create)
            {
                windows[i].Show();
                (PresentationSource.FromVisual(windows[i]) as HwndSource)?.AddHook(DisplayChanged);
            }
        }
        while (windows.Count > targets.Count) RemoveLast();
    }

    internal void Run()
    {
        refresh.Tick += (_, _) =>
        {
            refresh.Stop();
            if (!frame.Continue) return;
            try { UpdateLayout(); }
            catch (Exception error) when (SettingsErrors.Expected(error)) { Exit(); }
        };
        try
        {
            if (panel != null)
            {
                panel.ExitFullScreen = Exit;
                panel.Hide();
                panel.WindowState = WindowState.Normal;
            }
            UpdateLayout();
            if (frame.Continue) Dispatcher.PushFrame(frame);
        }
        finally
        {
            Exit();
            refresh.Stop();
            while (windows.Count != 0) RemoveLast();
            if (panel != null)
            {
                panel.ExitFullScreen = null;
                if (!panel.Dispatcher.HasShutdownStarted && new WindowInteropHelper(panel).Handle != IntPtr.Zero)
                {
                    panel.Show();
                    if (panel.ShowActivated) panel.Activate();
                }
            }
        }
    }
}
