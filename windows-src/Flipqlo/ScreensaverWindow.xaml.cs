using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Flipqlo.Native;
using Flipqlo.Rendering;

namespace Flipqlo;

public partial class ScreensaverWindow : Window
{
    private Point? _initialMousePos;
    private const double MouseMoveThreshold = 10.0;

    public ScreensaverWindow(UserSettings settings, bool isPreview = false)
        : this(settings, isPreview, null) { }

    internal ScreensaverWindow(UserSettings settings, bool isPreview, Engine.StudyCounter? counter, bool blank = false)
    {
        InitializeComponent();

        if (!blank) Content = new FlipClockRenderer(settings, counter, fullScreen: !isPreview);

        if (!isPreview)
        {
            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            ShowInTaskbar = false;

            if (counter == null) MouseMove += OnMouseMove;
            MouseDown += OnInputExit;
            MouseWheel += OnInputExit;
            KeyDown += (_, e) =>
            {
                if (Owner != null && Keyboard.Modifiers != ModifierKeys.None && e.Key != Key.Escape) return;
                if (counter == null || e.Key == Key.Escape) CloseAll();
                else if (e.Key == Key.Space)
                {
                    e.Handled = true;
                    if (e.IsRepeat) return;
                    if (counter.Running) counter.Pause();
                    else counter.Start();
                }
            };
        }
    }

    public void SetBounds(int left, int top, int width, int height)
    {
        _initialMousePos = null;
        var handle = new WindowInteropHelper(this).EnsureHandle();
        if (!Win32.MoveWindow(handle, left, top, width, height, true))
            throw new InvalidOperationException("Saat penceresi konumlandırılamadı.");
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        var pos = e.GetPosition(this);

        if (_initialMousePos == null)
        {
            _initialMousePos = pos;
            return;
        }

        var delta = pos - _initialMousePos.Value;
        if (delta.Length > MouseMoveThreshold)
        {
            CloseAll();
        }
    }

    private void OnInputExit(object sender, EventArgs e)
    {
        CloseAll();
    }

    private void CloseAll()
    {
        if (Owner != null || ManagedSession) Close();
        else Application.Current.Shutdown();
    }

    internal bool ManagedSession { get; set; }
}
