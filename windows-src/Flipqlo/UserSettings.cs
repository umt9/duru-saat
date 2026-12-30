using System;
using System.Text.Json.Serialization;
using Microsoft.Win32;
using Flipqlo.Native;

namespace Flipqlo;

public enum StudyDateFormat
{
    LongDate,
    DayAndWeekday,
    Numeric
}

public sealed record UserSettings
{
    public int? TimeoutSeconds { get; init; }

    public bool Use24Hour { get; init; } = true;
    public bool ShowSeconds { get; init; } = false;
    public bool ShowDate { get; init; } = false;
    public bool NightMode { get; init; }
    public bool PixelShift { get; init; }
    public StudyDateFormat DateFormat { get; init; } = StudyDateFormat.LongDate;
    public bool PrimaryScreenOnly { get; init; } = false;
    public int FullScreenShortcut { get; init; }

    // Scale factors: 50–200 stored as int (percent), exposed as double 0.5–2.0
    public int HorizontalScalePct { get; init; } = 100;
    public int VerticalScalePct { get; init; } = 100;
    public int OverallScalePct { get; init; } = 100;

    [JsonIgnore] public double HorizontalScale => HorizontalScalePct / 100.0;
    [JsonIgnore] public double VerticalScale => VerticalScalePct / 100.0;
    [JsonIgnore] public double OverallScale => OverallScalePct / 100.0;

    // Rendering should remain available even when the user's profile cannot be read.
    public static UserSettings Load()
    {
        try { return new ProfileStore().Load(); }
        catch (Exception ex) when (SettingsErrors.Expected(ex)) { return new(); }
    }

    internal static UserSettings FromLegacy(RegistryKey key)
    {
        int Read(string name, int fallback) => key.GetValue(name) is int n ? n : fallback;
        var format = (StudyDateFormat)Read("DateFormat", 0);
        return new UserSettings
        {
            Use24Hour = Read("Use24Hour", 1) != 0,
            ShowSeconds = Read("ShowSeconds", 0) != 0,
            ShowDate = Read("ShowDate", 0) != 0,
            DateFormat = Enum.IsDefined(format) ? format : StudyDateFormat.LongDate,
            PrimaryScreenOnly = Read("PrimaryScreenOnly", 0) != 0,
            HorizontalScalePct = Math.Clamp(Read("HorizontalScalePct", 100), 50, 200),
            VerticalScalePct = Math.Clamp(Read("VerticalScalePct", 100), 50, 200),
            OverallScalePct = Math.Clamp(Read("OverallScalePct", 100), 50, 200)
        };
    }
}
