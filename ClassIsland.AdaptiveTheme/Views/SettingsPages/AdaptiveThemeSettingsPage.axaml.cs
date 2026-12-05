using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using ClassIsland.AdaptiveTheme.Services;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;

namespace ClassIsland.AdaptiveTheme.Views.SettingsPages;

[SettingsPageInfo("classisland.adaptiveTheme", "主界面自适应配色")]
public partial class AdaptiveThemeSettingsPage : SettingsPageBase
{
    private readonly DispatcherTimer _statusTimer;

    public AdaptiveThemeSettingsPage()
    {
        InitializeComponent();

        LoadIntoControls();

        _statusTimer = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background,
            (_, _) => RefreshStatus());
        _statusTimer.Start();
        RefreshStatus();

        DetachedFromVisualTree += (_, _) => _statusTimer.Stop();
    }

    private void RefreshButton_OnClick(object? sender, RoutedEventArgs e) => RefreshStatus();

    private void SaveButton_OnClick(object? sender, RoutedEventArgs e)
    {
        var service = AdaptiveThemeService.Instance;
        if (service == null)
        {
            SavedText.Text = "插件服务还没起来。";
            return;
        }

        var settings = service.Settings;
        settings.IsEnabled = EnabledSwitch.IsChecked == true;

        settings.Light.Foreground = ToHex(LightForegroundPicker.Color);
        settings.Light.Background = ToHex(LightBackgroundPicker.Color);
        settings.Light.BackgroundOpacity = ToDouble(LightOpacityBox.Value, 0.75);

        settings.Dark.Foreground = ToHex(DarkForegroundPicker.Color);
        settings.Dark.Background = ToHex(DarkBackgroundPicker.Color);
        settings.Dark.BackgroundOpacity = ToDouble(DarkOpacityBox.Value, 0.65);

        settings.SampleIntervalMs = (int)ToDouble(IntervalBox.Value, 800);
        settings.Threshold = ToDouble(ThresholdBox.Value, 0.5);
        settings.Hysteresis = ToDouble(HysteresisBox.Value, 0.08);
        settings.StableSamples = (int)ToDouble(StableSamplesBox.Value, 2);
        settings.ExcludeSelfFromCapture = ExcludeSelfBox.IsChecked == true;

        service.Save();
        service.ApplyNow();
        SavedText.Text = "已保存并应用。";
        RefreshStatus();
    }

    private void LoadIntoControls()
    {
        var service = AdaptiveThemeService.Instance;
        if (service == null)
        {
            return;
        }

        var settings = service.Settings;
        EnabledSwitch.IsChecked = settings.IsEnabled;

        LightForegroundPicker.Color = settings.Light.ForegroundColor;
        LightBackgroundPicker.Color = settings.Light.BackgroundColor;
        LightOpacityBox.Value = (decimal)settings.Light.BackgroundOpacity;

        DarkForegroundPicker.Color = settings.Dark.ForegroundColor;
        DarkBackgroundPicker.Color = settings.Dark.BackgroundColor;
        DarkOpacityBox.Value = (decimal)settings.Dark.BackgroundOpacity;

        IntervalBox.Value = settings.SampleIntervalMs;
        ThresholdBox.Value = (decimal)settings.Threshold;
        HysteresisBox.Value = (decimal)settings.Hysteresis;
        StableSamplesBox.Value = settings.StableSamples;
        ExcludeSelfBox.IsChecked = settings.ExcludeSelfFromCapture;
    }

    private void RefreshStatus()
    {
        if (StatusText == null)
        {
            return;
        }

        if (!OperatingSystem.IsWindows())
        {
            StatusText.Text = "当前平台不是 Windows，采样不可用。";
            return;
        }

        var service = AdaptiveThemeService.Instance;
        if (service == null)
        {
            StatusText.Text = "插件服务未启动。";
            return;
        }

        var luminance = service.LastLuminance is { } value ? value.ToString("P1") : "还没采到";
        var mode = service.AppliedDark switch
        {
            true => "深色方案",
            false => "浅色方案",
            null => "未接管"
        };

        StatusText.Text = string.Join(Environment.NewLine,
            $"采样亮度：{luminance}",
            $"当前配色：{mode}",
            $"运行中：{(service.IsRunning ? "是" : "否")}",
            $"设置叠层：{(service.CanOverrideSettings ? "可用" : "不可用（宿主版本不匹配）")}");
    }

    private static double ToDouble(decimal? value, double fallback) => value == null ? fallback : (double)value.Value;

    private static string ToHex(Color color) => $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
}
