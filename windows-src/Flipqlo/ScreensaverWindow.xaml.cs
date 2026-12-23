using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Flipqlo.Rendering;

namespace Flipqlo;

public partial class ScreensaverWindow : Window
{
    private Point? _initialMousePos;
    private const double MouseMoveThreshold = 10.0;

    public ScreensaverWindow(UserSettings settings, bool isPreview = false)
        : this(settings, isPreview, null) { }

    internal ScreensaverWindow(UserSettings settings, bool isPreview, Engine.StudyCounter? counter)
    {
        InitializeComponent();

        Content = new FlipClockRenderer(settings, counter);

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
        new WindowInteropHelper(this).EnsureHandle();
        DpiScale dpi = VisualTreeHelper.GetDpi(this);
        Left = left / dpi.DpiScaleX;
        Top = top / dpi.DpiScaleY;
        Width = width / dpi.DpiScaleX;
        Height = height / dpi.DpiScaleY;
        WindowState = WindowState.Normal;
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
        if (Owner != null) Close();
        else Application.Current.Shutdown();
    }
}
