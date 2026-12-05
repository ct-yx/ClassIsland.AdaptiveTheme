using Avalonia.Media;

namespace ClassIsland.AdaptiveTheme.Models;

/// <summary>背景不透明度怎么取值。</summary>
public enum OpacityMode
{
    /// <summary>两套方案各用各的不透明度。</summary>
    FollowPalette = 0,

    /// <summary>固定用开启插件时读到的那一个值，切换配色时不动。</summary>
    PinOriginal = 1
}

/// <summary>
/// 一套配色：字体颜色 + 背景颜色 + 背景不透明度。
/// 颜色用 #AARRGGBB 字符串存，避免 JSON 序列化 Avalonia 结构体。
/// </summary>
public class PaletteSettings
{
    public string Foreground { get; set; } = "#FF1B1B1B";

    public string Background { get; set; } = "#FFFFFFFF";

    public double BackgroundOpacity { get; set; } = 0.75;

    public Color ForegroundColor => ParseColor(Foreground, Color.FromRgb(0x1B, 0x1B, 0x1B));

    public Color BackgroundColor => ParseColor(Background, Colors.White);

    private static Color ParseColor(string value, Color fallback)
    {
        try
        {
            return Color.Parse(value);
        }
        catch
        {
            return fallback;
        }
    }
}

public class PluginSettings
{
    public bool IsEnabled { get; set; } = true;

    /// <summary>是否已经用宿主现有配置初始化过两套方案。</summary>
    public bool HasSeeded { get; set; }

    /// <summary>背景不透明度取值方式。</summary>
    public OpacityMode OpacityMode { get; set; } = OpacityMode.FollowPalette;

    /// <summary>PinOriginal 时使用的固定不透明度，初始化时取自宿主原值。</summary>
    public double PinnedOpacity { get; set; } = 0.75;

    public PaletteSettings Light { get; set; } = new()
    {
        Foreground = "#FF1B1B1B",
        Background = "#FFFFFFFF",
        BackgroundOpacity = 0.75
    };

    public PaletteSettings Dark { get; set; } = new()
    {
        Foreground = "#FFF2F2F2",
        Background = "#FF1F1F1F",
        BackgroundOpacity = 0.65
    };

    /// <summary>采样间隔（毫秒）。</summary>
    public int SampleIntervalMs { get; set; } = 800;

    /// <summary>亮度分界点，0 全黑 1 全白。</summary>
    public double Threshold { get; set; } = 0.5;

    /// <summary>迟滞区间：防止在分界点附近反复横跳。</summary>
    public double Hysteresis { get; set; } = 0.08;

    /// <summary>连续多少帧判定一致才切换。</summary>
    public int StableSamples { get; set; } = 2;

    /// <summary>采样时把主界面自身从截屏里排除掉。</summary>
    public bool ExcludeSelfFromCapture { get; set; } = true;
}
