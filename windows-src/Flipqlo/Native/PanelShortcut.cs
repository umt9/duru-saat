using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Flipqlo.Native;

// Each choice has its own ID. Keep the previous binding until both the
// registration and the profile write have succeeded.
internal sealed class PanelShortcut : IDisposable
{
    internal const int Count = 22;
    private const int BaseId = 0x5300;
    private const uint Alt = 1, Control = 2, Shift = 4, NoRepeat = 0x4000;
    private const uint F1 = 0x70;
    private readonly HwndSource source;
    private readonly Action toggle;
    internal int Current { get; private set; }

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr window, int id);

    internal PanelShortcut(HwndSource source, Action toggle)
    {
        this.source = source;
        this.toggle = toggle;
        source.AddHook(Handle);
    }

    internal static string Label(int index) => index == 0 ? "Kapalı" :
        $"Ctrl + {(index <= 11 ? "Shift" : "Alt")} + F{(index - 1) % 11 + 1}";

    internal bool TryApply(int choice, Action save)
    {
        if (choice is < 0 or > Count) return false;
        if (choice == Current) { save(); return true; }
        if (choice != 0 && !RegisterHotKey(source.Handle, BaseId + choice,
            NoRepeat | Control | (choice <= 11 ? Shift : Alt), F1 + (uint)((choice - 1) % 11)))
            return false;
        try { save(); }
        catch
        {
            Release(choice);
            throw;
        }
        Release(Current);
        Current = choice;
        return true;
    }

    private IntPtr Handle(IntPtr hwnd, int message, IntPtr id, IntPtr data, ref bool handled)
    {
        if (message == 0x0312 && Current != 0 && id == BaseId + Current)
        {
            handled = true;
            int choice = Current;
            source.Dispatcher.InvokeAsync(() => { if (Current == choice) toggle(); });
        }
        return IntPtr.Zero;
    }

    private void Release(int choice)
    {
        if (choice != 0 && !source.IsDisposed) UnregisterHotKey(source.Handle, BaseId + choice);
    }

    public void Dispose()
    {
        Release(Current);
        Current = 0;
        if (!source.IsDisposed) source.RemoveHook(Handle);
    }
}
