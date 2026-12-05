using System.Text.Json;
using Avalonia.Threading;
using ClassIsland.AdaptiveTheme.Models;

namespace ClassIsland.AdaptiveTheme.Services;

/// <summary>
/// 主循环：定时采样主界面背后的亮度 → 判定该用浅色还是深色 → 把对应配色写进应用设置叠层。
/// </summary>
public sealed class AdaptiveThemeService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly SettingsOverlayBridge _bridge = new();
    private DispatcherTimer? _timer;
    private readonly string _settingsPath;

    private bool? _appliedDark;
    private bool? _candidateDark;
    private int _candidateCount;

    public static AdaptiveThemeService? Instance { get; set; }

    public PluginSettings Settings { get; private set; }

    /// <summary>最近一次采样到的亮度，null 表示还没采到。</summary>
    public double? LastLuminance { get; private set; }

    public bool? AppliedDark => _appliedDark;

    public bool IsRunning => _timer?.IsEnabled ?? false;

    /// <summary>宿主是否提供了可用的设置叠层接口。</summary>
    public bool CanOverrideSettings => _bridge.IsAvailable;

    public event EventHandler? StateChanged;

    public AdaptiveThemeService(string configFolder)
    {
        _settingsPath = Path.Combine(configFolder, "Settings.json");
        Settings = Load();
    }

    public void Start()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        // 第一次启用：先读宿主现有配置，据此生成两套方案
        if (!Settings.HasSeeded)
        {
            SeedFromCurrent();
        }

        // 定时器必须在 UI 线程上创建，所以放到 Start 里
        _timer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(ClampInterval(Settings.SampleIntervalMs)),
            DispatcherPriority.Background, OnTick);

        _timer.Interval = TimeSpan.FromMilliseconds(ClampInterval(Settings.SampleIntervalMs));
        if (!_timer.IsEnabled)
        {
            _timer.Start();
        }

        OnTick(null, EventArgs.Empty);
    }

    public void Stop()
    {
        _timer?.Stop();
        _bridge.Clear();
        _appliedDark = null;
        _candidateDark = null;
        _candidateCount = 0;
        Raise();
    }

    /// <summary>
    /// 读取宿主当前的外观配置，生成两套方案，并把当前不透明度记下来备用于「固定为原值」。
    /// </summary>
    public bool SeedFromCurrent()
    {
        var current = _bridge.ReadCurrent();
        if (current == null)
        {
            return false;
        }

        var (light, dark) = PaletteDeriver.FromCurrent(current.Value);
        Settings.Light = light;
        Settings.Dark = dark;
        Settings.PinnedOpacity = current.Value.Opacity;
        Settings.HasSeeded = true;
        Save();
        Raise();
        return true;
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(_settingsPath, JsonSerializer.Serialize(Settings, JsonOptions));
        }
        catch
        {
            // 写不进去就算了，功能还能跑
        }
    }

    /// <summary>设置页改完参数后调用：重设间隔并立刻按新配色重新判定。</summary>
    public void ApplyNow()
    {
        if (_timer != null)
        {
            _timer.Interval = TimeSpan.FromMilliseconds(ClampInterval(Settings.SampleIntervalMs));
        }

        _appliedDark = null;
        _candidateDark = null;
        _candidateCount = 0;
        OnTick(null, EventArgs.Empty);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        if (!Settings.IsEnabled)
        {
            if (_appliedDark != null)
            {
                _bridge.Clear();
                _appliedDark = null;
                Raise();
            }

            return;
        }

        var window = MainWindowBridge.MainWindow;
        if (window is not { IsVisible: true })
        {
            return;
        }

        var rect = MainWindowBridge.GetSampleRect();
        if (rect is not { Width: > 0, Height: > 0 } area)
        {
            return;
        }

        var luminance = ScreenSampler.SampleLuminance(area.X, area.Y, area.Width, area.Height,
            MainWindowBridge.GetHandle(), Settings.ExcludeSelfFromCapture);
        if (luminance == null)
        {
            return;
        }

        LastLuminance = luminance;
        var target = DecideIsDark(luminance.Value, _appliedDark);
        if (target == _appliedDark)
        {
            _candidateCount = 0;
            Raise();
            return;
        }

        if (_candidateDark != target)
        {
            _candidateDark = target;
            _candidateCount = 0;
        }

        _candidateCount++;
        if (_candidateCount < Math.Max(1, Settings.StableSamples))
        {
            Raise();
            return;
        }

        Apply(target);
        Raise();
    }

    private bool DecideIsDark(double luminance, bool? current)
    {
        if (current == null)
        {
            return luminance < Settings.Threshold;
        }

        // 迟滞：进入深色要更暗，退出深色要更亮，避免在分界点抖动
        return current.Value
            ? luminance <= Settings.Threshold + Settings.Hysteresis
            : luminance < Settings.Threshold - Settings.Hysteresis;
    }

    private void Apply(bool isDark)
    {
        var palette = isDark ? Settings.Dark : Settings.Light;
        var opacity = Settings.OpacityMode == OpacityMode.PinOriginal
            ? Settings.PinnedOpacity
            : palette.BackgroundOpacity;
        _bridge.Apply(palette.ForegroundColor, palette.BackgroundColor, opacity);
        _appliedDark = isDark;
        _candidateDark = null;
        _candidateCount = 0;
    }

    private PluginSettings Load()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                return JsonSerializer.Deserialize<PluginSettings>(File.ReadAllText(_settingsPath)) ??
                       new PluginSettings();
            }
        }
        catch
        {
            // 配置损坏就用默认值
        }

        return new PluginSettings();
    }

    private static int ClampInterval(int value) => Math.Clamp(value, 200, 5000);

    private void Raise() => StateChanged?.Invoke(this, EventArgs.Empty);
}
