namespace ClassIsland.AdaptiveTheme.Models;

public sealed record PalettePreset(string Name, PaletteSettings Light, PaletteSettings Dark)
{
    public override string ToString() => Name;
}

/// <summary>几套现成的配色，直接套到浅色/深色两个方案上。</summary>
internal static class PalettePresets
{
    public static IReadOnlyList<PalettePreset> All { get; } =
    [
        new("经典（白底黑字 / 黑底白字）",
            new PaletteSettings { Foreground = "#FF1B1B1B", Background = "#FFFFFFFF", BackgroundOpacity = 0.75 },
            new PaletteSettings { Foreground = "#FFF2F2F2", Background = "#FF1F1F1F", BackgroundOpacity = 0.65 }),

        new("柔和灰",
            new PaletteSettings { Foreground = "#FF2A2A2A", Background = "#FFF2F2F2", BackgroundOpacity = 0.80 },
            new PaletteSettings { Foreground = "#FFE6E6E6", Background = "#FF262626", BackgroundOpacity = 0.70 }),

        new("深色玻璃（更透）",
            new PaletteSettings { Foreground = "#FF1B1B1B", Background = "#FFFFFFFF", BackgroundOpacity = 0.50 },
            new PaletteSettings { Foreground = "#FFF5F5F5", Background = "#FF151515", BackgroundOpacity = 0.45 }),

        new("高对比",
            new PaletteSettings { Foreground = "#FF000000", Background = "#FFFFFFFF", BackgroundOpacity = 0.95 },
            new PaletteSettings { Foreground = "#FFFFFFFF", Background = "#FF000000", BackgroundOpacity = 0.95 }),

        new("蓝调",
            new PaletteSettings { Foreground = "#FF0B2545", Background = "#FFEAF2FB", BackgroundOpacity = 0.78 },
            new PaletteSettings { Foreground = "#FFE8F1FA", Background = "#FF10243A", BackgroundOpacity = 0.68 })
    ];
}
