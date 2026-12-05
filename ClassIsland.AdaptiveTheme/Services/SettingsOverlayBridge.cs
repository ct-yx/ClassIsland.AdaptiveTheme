using System.Reflection;
using Avalonia.Media;
using ClassIsland.Shared;

namespace ClassIsland.AdaptiveTheme.Services;

/// <summary>
/// 借宿主 SettingsService.AddSettingsOverlay / RemoveSettingsOverlay 来改写应用设置。
/// 用叠层而不是直接写值，插件停用后用户原来的设置会自动还原。
/// 宿主类型不在插件可引用的程序集里，只能按类型名反射。
/// </summary>
/// <summary>宿主当前的主界面外观。</summary>
internal readonly record struct CurrentAppearance(
    bool HasCustomBackground,
    Color Background,
    double Opacity,
    bool HasCustomForeground,
    Color Foreground,
    int ThemeMode);

internal sealed class SettingsOverlayBridge
{
    private const string ServiceTypeName = "ClassIsland.Services.SettingsService";

    private static readonly Guid OverlayId = Guid.Parse("3f1a6c62-5d47-4f0e-9a3b-6c2f0d8e1a55");

    private static readonly string[] Keys =
    [
        "IsCustomBackgroundColorEnabled",
        "BackgroundColor",
        "Opacity",
        "IsCustomForegroundColorEnabled",
        "CustomForegroundColor"
    ];

    private object? _service;
    private MethodInfo? _add;
    private MethodInfo? _remove;
    private bool _resolved;

    public bool IsAvailable
    {
        get
        {
            Resolve();
            return _service != null && _add != null && _remove != null;
        }
    }

    /// <summary>
    /// 读出宿主当前的主界面外观配置，用于生成两套方案。
    /// 读不到返回 null。
    /// </summary>
    public CurrentAppearance? ReadCurrent()
    {
        if (!IsAvailable)
        {
            return null;
        }

        try
        {
            var settings = _service!.GetType()
                .GetProperty("Settings", BindingFlags.Public | BindingFlags.Instance)?
                .GetValue(_service);
            if (settings == null)
            {
                return null;
            }

            var type = settings.GetType();
            object? Get(string name) => type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance)?.GetValue(settings);

            var hasBackground = Get("IsCustomBackgroundColorEnabled") as bool? ?? false;
            var hasForeground = Get("IsCustomForegroundColorEnabled") as bool? ?? false;
            var opacity = Get("Opacity") as double? ?? 0.5;
            var themeMode = Get("Theme") as int? ?? 2;

            var background = hasBackground
                ? Get("BackgroundColor") as Color? ?? Colors.White
                : themeMode == 1
                    ? Color.FromRgb(0x1F, 0x1F, 0x1F)
                    : Colors.White;

            var foreground = hasForeground
                ? Get("CustomForegroundColor") as Color? ?? Colors.Black
                : PaletteDeriver.SuggestForeground(background);

            return new CurrentAppearance(hasBackground, background, opacity, hasForeground, foreground, themeMode);
        }
        catch
        {
            return null;
        }
    }

    public void Apply(Color foreground, Color background, double opacity)
    {
        if (!IsAvailable)
        {
            return;
        }

        Set("IsCustomBackgroundColorEnabled", true);
        Set("BackgroundColor", background);
        Set("Opacity", opacity);
        Set("IsCustomForegroundColorEnabled", true);
        Set("CustomForegroundColor", foreground);
    }

    public void Clear()
    {
        if (!IsAvailable)
        {
            return;
        }

        foreach (var key in Keys)
        {
            try
            {
                _remove!.Invoke(_service, [OverlayId, key]);
            }
            catch
            {
                // 宿主版本不同就放弃
            }
        }
    }

    private void Set(string name, object value)
    {
        try
        {
            _add!.Invoke(_service, [OverlayId, name, value]);
        }
        catch
        {
            // 属性不存在或类型不匹配，忽略
        }
    }

    private void Resolve()
    {
        if (_resolved)
        {
            return;
        }

        _resolved = true;
        try
        {
            var serviceType = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(ServiceTypeName))
                .FirstOrDefault(type => type != null);
            if (serviceType == null)
            {
                return;
            }

            _service = IAppHost.Host?.Services.GetService(serviceType);
            if (_service == null)
            {
                return;
            }

            _add = serviceType.GetMethod("AddSettingsOverlay", BindingFlags.Public | BindingFlags.Instance);
            _remove = serviceType.GetMethod("RemoveSettingsOverlay", BindingFlags.Public | BindingFlags.Instance);
        }
        catch
        {
            _service = null;
        }
    }
}
