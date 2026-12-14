using System.IO;
using System.Windows;
using System.Windows.Controls;
using Flipqlo;
using Flipqlo.Native;

namespace DuruSaat.Tests;

// Only the OS boundary and storage are replaced. Tests raise the production
// panel's routed events without displaying a window or changing the desktop.
internal sealed class Fixture : IScreenSaverSystem, IProfileStore
{
    internal const string Local = @"C:\Apps\Duru Saat\Flipqlo.scr";
    internal const string Other = @"%SystemRoot%\System32\Bubbles.scr";
    internal SaverState State = new(Local, new SaverSelection(null), false, 300);
    internal RestorePoint? Backup;
    internal UserSettings Preferences = new();
    internal int Writes;
    internal string? FailNext;
    internal bool IgnoreTime;

    internal ConfigWindow Open() => new(this, this);
    internal static void Click(Button b)
    {
        if (!b.IsEnabled) throw new InvalidOperationException(b.Name + " disabled");
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    private void Check(string step)
    {
        if (FailNext != step) return;
        FailNext = null;
        throw new IOException(step);
    }

    public SaverState Read() { Check("read"); return State; }
    public void Select(SaverSelection value)
    {
        Check("select");
        Writes++;
        State = State with { Selection = value };
    }
    public void SetSeconds(int seconds)
    {
        Check("seconds");
        Writes++;
        if (!IgnoreTime) State = State with { TimeoutSeconds = seconds };
    }
    public void SetRunning(bool active)
    {
        Check("active");
        Writes++;
        State = State with { Active = active };
    }
    public UserSettings Load() { Check("load"); return Preferences; }
    public void Save(UserSettings value) { Check("save"); Preferences = value; }
    public RestorePoint? ReadRestorePoint(string owner) => Backup;
    public void SaveRestorePoint(string owner, RestorePoint? value)
    {
        Check("backup");
        Backup = value;
    }
}
