# 主界面自适应配色

ClassIsland 插件。主界面是浮在桌面上的透明窗口，背后换成深色软件时，固定的一套配色就看不清楚了。这个插件定时采样主界面背后那块区域的平均亮度，在**浅色方案**和**深色方案**之间自动切换。

## 它改的是什么

ClassIsland 主界面外观只有三个可调项，插件接管的就是这三个：

| 设置项 | 插件行为 |
| --- | --- |
| `Settings.BackgroundColor` + `IsCustomBackgroundColorEnabled` | 写入当前方案的颜色 |
| `Settings.Opacity` | 按「取值方式」写入 |
| `Settings.CustomForegroundColor` + `IsCustomForegroundColorEnabled` | 写入当前方案的字体颜色 |

写入走宿主的设置叠层（`SettingsService.AddSettingsOverlay`），**不覆盖你的原值**：

```
AddSettingsOverlay(Guid, "Opacity", 0.75)   // 叠一层，原值存在 "@" 键里
RemoveSettingsOverlay(Guid, "Opacity")      // 停用插件 → 原值自动还原
```

## 怎么判断深浅

```
主界面组件区屏幕矩形 → StretchBlt 缩到 32x8 → 平均亮度(0~1)
                                  ↓
                    亮度 < 分界点 ? 深色 : 浅色
                                  ↓
              迟滞区间 + 连续 N 帧一致 → 才真正切换
```

采样时给主界面挂上 `WDA_EXCLUDEFROMCAPTURE`，截屏里就看不到自己，采完立刻摘掉——所以屏幕录制不会受影响。

## 起始配置联动

第一次启用时会读一遍宿主现有配置，直接拿来当起点，不用从零调：

```
ReadCurrent()  →  BackgroundColor / Opacity / CustomForegroundColor / Theme
                        ↓
        当前背景亮 → 当前这套存为「浅色方案」
                     另一套 = 保持色相、明度翻转 →「深色方案」
                        ↓
        当前 Opacity 同时记进 PinnedOpacity（给「固定为原值」用）
```

之后可以：

- 点「从当前配置重新生成」随时重来；
- 从预设里挑一套（经典 / 柔和灰 / 深色玻璃 / 高对比 / 蓝调）直接套用；
- 不透明度选「跟随各方案」或「固定为原值」——后者切换配色时不动不透明度。

## 安装

下载 `.cipx`，在 ClassIsland「应用设置 → 插件」里导入，重启后在「应用设置 → 主界面自适应配色」里调。

## 已知限制

- 采样用 GDI，只有 Windows 有实现；macOS/Linux 上插件会加载但采样不工作。
- 只适配 Fluent 主题（经典主题本身不读 `BackgroundOpacity`）。
- 采样的是主界面**组件区**背后的区域；如果那块背后正好是一个反差很大的小窗口，判定的就是那块小窗口——这正是要保证可读的那一块。
