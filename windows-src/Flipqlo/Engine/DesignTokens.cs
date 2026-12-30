using System.Windows;
using System.Windows.Media;

namespace Flipqlo.Engine;

internal static class DesignTokens
{
    public static readonly Brush Background = Brushes.Black;
    public static readonly Brush TopFace = Gradient(0x292929, 0x232323);
    public static readonly Brush BottomFace = Gradient(0x212121, 0x1A1A1A);
    public static readonly Brush CardShadow = Solid(0x0C0C0C);
    public static readonly Brush Digit = Solid(0xF0F0F0);
    public static readonly Brush MutedText = Solid(0xB5B5B5);
    public static readonly Brush NightDigit = Solid(0x999999);
    public static readonly Brush NightText = Solid(0x858585);
    public static readonly Pen CardRim = Freeze(new Pen(Solid(0x333333), 1));
    public static readonly Pen Seam = Freeze(new Pen(Solid(0x080808), 1));

    public const double FlipDurationMs = 520;
    public const double FlapShadowMaxAlpha = 0.34;

    private static Brush Gradient(uint top, uint bottom) =>
        Freeze(new LinearGradientBrush(ColorFrom(top), ColorFrom(bottom), 90));

    private static Brush Solid(uint rgb) => Freeze(new SolidColorBrush(ColorFrom(rgb)));

    private static Color ColorFrom(uint rgb) =>
        Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);

    private static T Freeze<T>(T resource) where T : Freezable
    {
        resource.Freeze();
        return resource;
    }
}
