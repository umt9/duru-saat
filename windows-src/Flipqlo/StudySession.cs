using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

namespace Flipqlo;

internal sealed class StudySession : IDisposable
{
    private const uint Continuous = 0x80000000;
    private const uint DisplayAndSystem = 0x00000003;
    private readonly Func<uint, uint> setState;
    private readonly DispatcherTimer timer = new();
    private uint previous;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint SetThreadExecutionState(uint flags);

    // Windows associates this request with the calling thread. The dispatcher
    // also releases it on that thread on timeout and on early exit.
    internal StudySession(int minutes, Func<uint, uint> setState)
    {
        this.setState = setState;
        if (minutes == 0) return;
        if (minutes > 0)
        {
            timer.Interval = TimeSpan.FromMinutes(minutes);
            timer.Tick += (_, _) => Dispose();
        }
        previous = setState(Continuous | DisplayAndSystem);
        if (previous == 0) throw new Win32Exception(Marshal.GetLastWin32Error());
        if (minutes > 0) timer.Start();
    }

    public void Dispose()
    {
        timer.Stop();
        if (previous == 0) return;
        if (setState(previous | Continuous) != 0) previous = 0;
    }

    internal static void Start(Window panel, UserSettings settings, int minutes, Engine.StudyCounter? counter)
    {
        using var session = new StudySession(minutes, SetThreadExecutionState);
        new DisplaySession(settings, (ConfigWindow)panel, counter).Run();
    }
}
