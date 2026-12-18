# PRO2 手柄助手 v4.5.2-mod.6 · 独立摇杆调校、ns布局mod 与 SILENT HILL f NS 布局（GitHub 发布）

发布日期：2026-12-18　·　版本：`v4.5.2-mod.6`　·　GitHub Release：`pro2-v4.5.2-mod.6`

> **已在本仓库的 GitHub 正式发布。** 这是从 `v4.4.1-stick.1` 之后累积发布的本地开发成果：新增独立「摇杆调校」与「ns布局mod」顶层页、固定 1:1 线性无滑块、左右独立曲线与自定义关键点、复用《影之刃零》引擎并接入 SILENT HILL f 的 SHf NS 布局 MOD v1.3，以及最后的界面精简。

**开发署名：本分支由 DeepSeek（ds1214 模型）开发；实机功能、轮盘修正效果由用户自行测试确认。** 下面的对比图由用户实际安装并测试后提供。

![SILENT HILL f 原版轮盘与 NS 布局修改的效果对比](images/fork/shf-ns-layout-comparison.jpg)

*左：原版轮盘；右：安装 SHf NS 布局 MOD v1.3 轮盘对齐修正版后的 NS 布局。*

本版针对两张实际界面截图做精确收尾：

- 上一版只删了摇杆调校页绿框里的文字，空框仍在；本版连同整个绿色状态框一起删除。
- ns布局mod 页头中「本页独立于……」说明连同它所在的绿色信息框整块删除，保留「ns布局mod」标题与下一行简短副说明。

## 具体变化

### 1. 摇杆调校页

- 删除标题卡内整个 `Tint` 背景的绿色状态 Border（以及其中 `StickDeadzoneStatus` 的显示控件），不是只清空文字。
- 标题卡现在只包含：**摇杆调校**标题、副说明「独立设置中心死区、反死区与左右响应曲线」、右侧「保存摇杆调校」「恢复默认调校」按钮；下方不再有空绿框。
- 保存/重置命令与视图模型状态仍照常工作，只是该状态不再在这张标题卡上显示；没有改动任何摇杆算法、数据或按钮行为。

![v4.5.2 摇杆调校标题卡：文案与空绿框均已移走](images/fork/v6/stick-tuning-tab-actions.png)

### 2. ns布局mod 页头

- 删除「本页独立于『设置』『摇杆调校』和『键位映射』。安装/卸载沿用……」整行，以及包围它的整个绿色信息 Border。
- 页头只保留 **ns布局mod** 标题和「为游戏管理独立的 Nintendo Switch 按键布局模组……」副说明。
- 游戏卡自身的「已支持」小标签、状态区、安装/卸载按钮以及页面底部「更多游戏支持 · 敬请期待」均保留，不属于被删除的页头绿框。

![v4.5.2 ns布局mod 页头：标题与副说明保留，说明句和绿色信息框整块删除](images/fork/v6/ns-layout-mod-tab.png)

![保留的页面底部「更多游戏支持 · 敬请期待」](images/fork/v6/ns-layout-mod-more-games.png)

其余功能与 `v4.5.1-mod.5` 相同：六标签导航、独立摇杆调校（左右选择在响应曲线标题下方左侧、线性固定 1:1 无滑块、预设强度与 3–9 自定义点）、ns布局mod（《影之刃零》Pro2 图标补丁与真实目标为《SILENT HILL f》的 SHf NS 布局 v1.3）。

## 代码与测试

- `StickTuningView.xaml`：删除整个状态 `Border`，包括其 `WrapPanel` 与状态绑定 `TextBlock`。
- `NsLayoutModView.xaml`：删除页头信息 `Border` 及其说明 `TextBlock`，保留其余内容。
- 新增真实 WPF 结构/文案断言：摇杆页标题卡只剩 DockPanel 且页面文本树不再出现状态条内容；ns布局mod 页头 StackPanel 恰好只有标题与副说明两个 TextBlock，说明句不再存在。测试还自适应大窗口下已经无需滚动的新页面高度。
- 版本更新为 `4.5.2-mod.6`；新截图写入 `docs/images/fork/v6/`，历史截图仍在。

## 发布附件

`PRO2ControllerAssistant-v4.5.2-mod.6-local-only-win-x64.exe`

- 89,149,986 字节；自包含 .NET 8 x64 单文件；仅本机模式；未签名。
- SHA-256：`6f2103307dffcef745329acf1ed19fe1b86a10f70093cc83911d98c28b10291d`
- 内嵌 SHf MOD 数据的来源与许可说明见 [FORK_NOTICE.md](../FORK_NOTICE.md)。发布附件名为 `PRO2ControllerAssistant-v4.5.2-mod.6-local-only-win-x64.exe`，其中 `local-only` 指软件功能仅本机模式，不是“未上传”。

## 最终验证（v4.5.2-mod.6）

| 检查 | 结果 |
| --- | --- |
| Release 应用/测试构建 | **0 警告、0 错误** |
| `--stick-tuning-only` | **PASS，10,766 条**（+1 条针对整个空绿框删除的 WPF 结构断言） |
| `--nsmod-only` | **PASS，101,149 条**（+1 条针对 ns布局mod 页头说明与绿框整块删除的 WPF 结构断言） |
| `--ui-only` | **PASS，327 条**（+1 条来自摇杆页空绿框删除检查） |
| `--glyph-only` | **PASS，101,122 条** |
| `--v28-only` | **PASS，101,109 条** |
| 框架依赖启动冒烟 | `UI_LOADED=true`、`VERSION=4.5.2-mod.6-ui-compatible`、`RUNNING=false`、`WIRELESS_RELAY_INCLUDED=false` |

离线检查表来自开发过程中的真实 WPF 测试窗口。实机功能与《SILENT HILL f》的游戏内 NS 布局、轮盘对齐效果由用户自行测试确认，并提供了本页的实机对比图。自动化的安装/卸载测试只使用一次性夹具，没有对真实游戏目录执行安装或卸载。
