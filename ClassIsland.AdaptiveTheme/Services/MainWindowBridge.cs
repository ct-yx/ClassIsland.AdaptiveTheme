using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using ClassIsland.Core;

namespace ClassIsland.AdaptiveTheme.Services;

/// <summary>
/// 通过反射读取宿主主界面信息，避免引用 ClassIsland 主程序集导致版本绑定。
/// </summary>
internal static class MainWindowBridge
{
    private const BindingFlags AnyInstance =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    public static Window? MainWindow => AppBase.Current?.MainWindow;

    public static IntPtr GetHandle() => MainWindow?.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;

    /// <summary>
    /// 主界面组件区的屏幕矩形（物理像素）。拿不到时退化为整个主界面窗口。
    /// </summary>
    public static PixelRect? GetSampleRect()
    {
        var window = MainWindow;
        if (window == null)
        {
            return null;
        }

        var container = window.GetType()
            .GetField("StackPanelRootContainer", AnyInstance)?
            .GetValue(window) as Control;

        if (container is { IsVisible: true } && container.Bounds.Width > 0 && container.Bounds.Height > 0)
        {
            try
            {
                var topLeft = container.PointToScreen(new Point(0, 0));
                var bottomRight = container.PointToScreen(new Point(container.Bounds.Width, container.Bounds.Height));
                return new PixelRect(topLeft, bottomRight);
            }
            catch
            {
                // 落到下面的整窗兜底
            }
        }

        try
        {
            var windowTopLeft = window.PointToScreen(new Point(0, 0));
            var windowBottomRight =
                window.PointToScreen(new Point(window.Bounds.Width, window.Bounds.Height));
            return new PixelRect(windowTopLeft, windowBottomRight);
        }
        catch
        {
            return null;
        }
    }
}
