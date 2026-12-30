using System;

namespace Flipqlo.Engine;

internal static class DisplayTiming
{
    private const long ShiftTicks = 5 * TimeSpan.TicksPerMinute;
    // Absolute physical-pixel offsets from the centre, including the wrap to zero.
    private static readonly (int X, int Y)[] Offsets =
    [
        (0, 0), (1, -1), (2, 0), (1, 1), (0, 2),
        (-1, 1), (-2, 0), (-1, -1), (0, -2)
    ];

    internal static TimeSpan UntilClockChange(DateTime now, bool showSeconds)
    {
        long period = showSeconds ? TimeSpan.TicksPerSecond : TimeSpan.TicksPerMinute;
        return TimeSpan.FromTicks(period - now.Ticks % period);
    }

    internal static bool IsNextUnit(DateTime from, DateTime to, bool showSeconds)
    {
        long period = showSeconds ? TimeSpan.TicksPerSecond : TimeSpan.TicksPerMinute;
        return to.Ticks / period - from.Ticks / period == 1;
    }

    internal static (int X, int Y) ShiftAt(TimeSpan elapsed) =>
        Offsets[elapsed.Ticks / ShiftTicks % Offsets.Length];

    internal static TimeSpan UntilShift(TimeSpan elapsed) =>
        TimeSpan.FromTicks(ShiftTicks - elapsed.Ticks % ShiftTicks);
}
