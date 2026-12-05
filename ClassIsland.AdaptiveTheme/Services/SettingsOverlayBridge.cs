using System.Reflection;
using Avalonia.Media;
using ClassIsland.Shared;

namespace ClassIsland.AdaptiveTheme.Services;

/// <summary>
/// 借宿主 SettingsService.AddSettingsOverlay / RemoveSettingsOverlay 来改写应用设置。
/// 用叠层而不是直接写值，插件停用后用户原来的设置会自动还原。
/// 宿主类型不在插件可引用的程序集里，只能按类型名反射。
/// </summary>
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
