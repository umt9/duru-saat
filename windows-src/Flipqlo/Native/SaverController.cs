using System;
using System.Threading;

namespace Flipqlo.Native;

// Only a timeout last written by this copy can be rolled back. A user changing
// the timeout in Windows takes ownership of that value again.
internal sealed record RestorePoint(SaverSelection Previous, bool WasActive,
    int OriginalSeconds, int? AppliedSeconds);

internal sealed class SaverController(IScreenSaverSystem system, IProfileStore store)
{
    internal SaverState Read() => system.Read();

    internal void Apply(SaverState before, int seconds, bool activate)
    {
        if (!activate && !before.IsEnabled) return;
        if (activate && before.IsSelectionManaged)
            throw new InvalidOperationException("Ekran koruyucu Windows ilkesiyle yönetiliyor.");
        if (seconds <= 0 || (before.IsTimeoutManaged && seconds != before.TimeoutSeconds))
            throw new InvalidOperationException("Windows bu bekleme süresine izin vermiyor.");

        string owner = before.LocalPath ?? throw new InvalidOperationException("Flipqlo.scr bulunamadı.");
        var target = before with
        {
            Selection = before.Selected ? before.Selection : new SaverSelection(owner),
            Active = true,
            TimeoutSeconds = seconds
        };
        if (target == before) return;

        using var guard = LockSettings();
        EnsureUnchanged(before);
        var old = store.ReadRestorePoint(owner);
        // Upgrades from v1.0.0 may have no known predecessor. Never restore
        // our own path or guess a different screen saver in that case.
        var point = before.Selected && old != null ? old :
            new RestorePoint(before.Selected ? new SaverSelection(null) : before.Selection,
                !before.Selected && before.Active, before.TimeoutSeconds, null);
        if (seconds != before.TimeoutSeconds)
            point = point with
            {
                OriginalSeconds = point.AppliedSeconds == before.TimeoutSeconds
                    ? point.OriginalSeconds : before.TimeoutSeconds,
                AppliedSeconds = seconds
            };

        store.SaveRestorePoint(owner, point);
        try { Commit(before, target); }
        catch (Exception error) when (SettingsErrors.Expected(error))
        {
            if (system.Read() == before) store.SaveRestorePoint(owner, old);
            throw;
        }
    }

    internal void Restore(bool uninstall = false)
    {
        using var guard = LockSettings();
        var before = system.Read();
        if (before.LocalPath is not string owner)
            throw new InvalidOperationException("Flipqlo.scr bulunamadı.");
        if (!before.Selected)
        {
            if (uninstall)
            {
                if (store.ReadRestorePoint(owner) != null) store.SaveRestorePoint(owner, null);
                return;
            }
            throw new InvalidOperationException("Windows’ta artık başka bir ekran koruyucu seçili.");
        }
        if (before.IsSelectionManaged)
            throw new InvalidOperationException("Ekran koruyucu Windows ilkesiyle yönetiliyor.");

        var point = store.ReadRestorePoint(owner);
        var previous = point?.Previous ?? new SaverSelection(null);
        if (ScreenSaverSettings.PathsMatch(owner, previous.Path))
            previous = new SaverSelection(null);
        var target = before with
        {
            Selection = previous,
            Active = before.Active && point?.WasActive == true,
            TimeoutSeconds = !before.IsTimeoutManaged && point?.AppliedSeconds == before.TimeoutSeconds
                ? point.OriginalSeconds : before.TimeoutSeconds
        };
        Commit(before, target);
        if (point != null) store.SaveRestorePoint(owner, null);
    }

    private void EnsureUnchanged(SaverState expected)
    {
        if (system.Read() != expected)
            throw new InvalidOperationException("Windows ayarları değişti. Güncel durumu kontrol edip tekrar dene.");
    }

    private void Commit(SaverState before, SaverState target)
    {
        EnsureUnchanged(before);
        string step = "Ekran koruyucu seçimi";
        try
        {
            if (before.Selection != target.Selection) system.Select(target.Selection);
            step = "Bekleme süresi";
            if (before.TimeoutSeconds != target.TimeoutSeconds) system.SetSeconds(target.TimeoutSeconds);
            step = "Ekran koruyucu durumu";
            // Broadcast the new path even if the previous saver was also active.
            if (before.Active != target.Active || before.Selection != target.Selection)
                system.SetRunning(target.Active);
            step = "Windows doğrulaması";
            EnsureUnchanged(target);
        }
        catch (Exception error) when (SettingsErrors.Expected(error))
        {
            try { RollBack(before, target); }
            catch (Exception rollback) when (SettingsErrors.Expected(rollback))
            {
                throw new InvalidOperationException($"{step} başarısız. Windows ayarlarını kontrol et.", rollback);
            }
            throw new InvalidOperationException($"{step} uygulanamadı. Windows ayarlarını kontrol et.", error);
        }
    }

    private void RollBack(SaverState before, SaverState attempted)
    {
        var current = system.Read();
        if (current == before || current.IsSelectionManaged ||
            (current.Selection != attempted.Selection && current.Selection != before.Selection)) return;

        bool resetPath = current.Selection != before.Selection;
        if (resetPath) system.Select(before.Selection);
        if (!current.IsTimeoutManaged && current.TimeoutSeconds == attempted.TimeoutSeconds
            && current.TimeoutSeconds != before.TimeoutSeconds) system.SetSeconds(before.TimeoutSeconds);
        if (resetPath || (current.Active == attempted.Active && current.Active != before.Active))
            system.SetRunning(before.Active);
    }

    private static IDisposable LockSettings()
    {
        // Serialize settings changes from portable copies and the uninstaller.
        var mutex = new Mutex(false, @"Local\DuruSaat.Settings");
        try
        {
            if (!mutex.WaitOne(TimeSpan.FromSeconds(2)))
                throw new InvalidOperationException("Ayarlar başka bir pencerede değiştiriliyor. Tekrar dene.");
        }
        catch (AbandonedMutexException) { /* We now own the mutex. */ }
        catch { mutex.Dispose(); throw; }
        return new LockScope(mutex);
    }

    private sealed class LockScope(Mutex mutex) : IDisposable
    {
        public void Dispose()
        {
            mutex.ReleaseMutex();
            mutex.Dispose();
        }
    }
}
