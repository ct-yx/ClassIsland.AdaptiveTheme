# 主界面自适应配色

ClassIsland 插件。主界面是浮在桌面上的透明窗口，背后换成深色软件时，固定的一套配色就看不清楚了。这个插件定时采样主界面背后那块区域的平均亮度，在**浅色方案**和**深色方案**之间自动切换。

## 它改的是什么

ClassIsland 主界面外观只有三个可调项，插件接管的就是这三个：

| 设置项 | 插件行为 |
| --- | --- |
| `Settings.BackgroundColor` + `IsCustomBackgroundColorEnabled` | 写入当前方案的颜色 |
| `Settings.Opacity` | 写入当前方案的不透明度 |
| `Settings.CustomForegroundColor` + `IsCustomForegroundColorEnabled` | 写入当前方案的字体颜色 |

写入走宿主的设置叠层（`SettingsService.AddSettingsOverlay`），**不覆盖你的原值**：

```
AddSettingsOverlay(Guid, "Opacity", 0.75)   // 叠一层，原值存在 "@" 键里
RemoveSettingsOverlay(Guid, "Opacity")      // 停用插件 → 原值自动还原
```

## 怎么判断深浅

```
主界面组件区屏幕矩形 → StretchBlt 缩到 32x8 → 求平均亮度(0~1)
                                  ↓
                    亮度 < 分界点 ? 深色 : 浅色
                                  ↓
              迟滞区间 + 连续 N 帧一致 → 才真正切换
```

采样时给主界面挂上 `WDA_EXCLUDEFROMCAPTURE`，截屏里就看不到自己，采完立刻摘掉——所以屏幕录制不会受影响。

## 安装

下载 `.cipx`，在 ClassIsland「应用设置 → 插件」里导入，重启后在「应用设置 → 主界面自适应配色」里调两套配色。

## 已知限制

- 只支持 Windows（采样用 GDI）。
- 采样的是主界面**组件区**背后的区域；如果组件区背后是一块和整体反差很大的小窗口，判定的就是那块小窗口的亮度——这本来就是它要保证可读的那一块。
- 分界点、迟滞、间隔都可以在设置页里调，默认值对大多数壁纸/软件够用。
