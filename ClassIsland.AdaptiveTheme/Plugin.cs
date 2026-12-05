using Avalonia;
using Avalonia.Threading;
using ClassIsland.AdaptiveTheme.Services;
using ClassIsland.AdaptiveTheme.Views.SettingsPages;
using ClassIsland.Core;
using ClassIsland.Core.Abstractions;
using ClassIsland.Core.Attributes;
using ClassIsland.Core.Extensions.Registry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ClassIsland.AdaptiveTheme;

/// <summary>
/// 插件入口：注册设置页，等宿主启动完成后拉起自适应配色服务。
/// </summary>
[PluginEntrance]
public class Plugin : PluginBase
{
    public override void Initialize(HostBuilderContext context, IServiceCollection services)
    {
        services.AddSettingsPage<AdaptiveThemeSettingsPage>();

        var service = new AdaptiveThemeService(PluginConfigFolder);
        AdaptiveThemeService.Instance = service;

        var app = Application.Current as AppBase ?? AppBase.Current;
        if (app == null)
        {
            return;
        }

        app.AppStarted += (_, _) =>
        {
            // AppStarted 时主界面还不一定建好，等一轮消息循环
            Dispatcher.UIThread.Post(service.Start, DispatcherPriority.Background);
        };
        app.AppStopping += (_, _) => service.Stop();
    }
}
