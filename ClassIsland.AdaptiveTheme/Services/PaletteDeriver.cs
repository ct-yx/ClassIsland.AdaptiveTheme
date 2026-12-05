using Avalonia.Media;
using ClassIsland.AdaptiveTheme.Models;

namespace ClassIsland.AdaptiveTheme.Services;

/// <summary>
/// 从宿主现有配置推导两套方案：当前这一套原样保留，另一套按亮度翻转。
/// </summary>
internal static class PaletteDeriver
{
    public static double Luminance(Color color) =>
        (0.2126 * color.R + 0.7152 * color.G + 0.0722 * color.B) / 255.0;

    /// <summary>给某个背景色配一个能看清的字色。</summary>
    public static Color SuggestForeground(Color background) =>
        Luminance(background) < 0.5
            ? Color.FromRgb(0xF2, 0xF2, 0xF2)
            : Color.FromRgb(0x1B, 0x1B, 0x1B);

    /// <summary>
    /// 把明度翻过来（夹在 0.06~0.94，避免纯黑纯白太硬）。
    /// 亮度是通道的线性组合，所以朝黑/白线性插值就能精确落到目标亮度，还顺带保住了色相。
    /// </summary>
    public static Color FlipLightness(Color color)
    {
        var r = color.R / 255.0;
        var g = color.G / 255.0;
        var b = color.B / 255.0;

        var current = Luminance(color);
        var target = Math.Clamp(1 - current, 0.06, 0.94);
        var towardsWhite = target > current;
        var end = towardsWhite ? 1.0 : 0.0;
        var span = towardsWhite ? 1 - current : current;
        var t = span <= 1e-6 ? 0 : Math.Abs(target - current) / span;

        double Mix(double channel) => channel + (end - channel) * t;

        return Color.FromRgb(
            (byte)Math.Round(Math.Clamp(Mix(r), 0, 1) * 255),
            (byte)Math.Round(Math.Clamp(Mix(g), 0, 1) * 255),
            (byte)Math.Round(Math.Clamp(Mix(b), 0, 1) * 255));
    }

    public static (PaletteSettings Light, PaletteSettings Dark) FromCurrent(CurrentAppearance current)
    {
        var backgroundIsDark = Luminance(current.Background) < 0.5;

        var currentPalette = new PaletteSettings
        {
            Background = ToHex(current.Background),
            BackgroundOpacity = current.Opacity,
            Foreground = ToHex(current.Foreground)
        };

        var oppositePalette = new PaletteSettings
        {
            Background = ToHex(FlipLightness(current.Background)),
            BackgroundOpacity = current.Opacity,
            Foreground = ToHex(FlipLightness(current.Foreground))
        };

        return backgroundIsDark ? (oppositePalette, currentPalette) : (currentPalette, oppositePalette);
    }

    public static string ToHex(Color color) => $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
}
