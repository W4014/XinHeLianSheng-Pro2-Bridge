# 分支声明 · Fork notice

本仓库是托管于 GitHub 账号 **W4014** 的非官方分支。**本分支由 DeepSeek（ds1214 模型）开发；实机功能、游戏内模组效果由用户自行测试确认。** 这不是 LeonChrome 的官方版本，也不代表上游作者背书。
This is an unofficial fork hosted under GitHub account **W4014**. **The fork was developed by DeepSeek (ds1214 model); real-device functionality and in-game mod results were tested and confirmed by the user.** It is not an official LeonChrome release and is not endorsed by the upstream author.

## 基线与版本 / Baseline and version

- 上游 / Upstream: [LeonChrome/XinHeLianSheng-Pro2-Bridge](https://github.com/LeonChrome/XinHeLianSheng-Pro2-Bridge)
- 分支基线 / Base commit: `dd2e34280fafcf9c094629e494ed55473ec9838f` (`main`, upstream v4.4.0, 2026-12-14)
- 当前发布版本 / Current fork release: [`v4.5.2-mod.6`](https://github.com/W4014/XinHeLianSheng-Pro2-Bridge/releases/tag/pro2-v4.5.2-mod.6)
- 上一版发布 / Previous fork release: [v4.4.1-stick.1](https://github.com/W4014/XinHeLianSheng-Pro2-Bridge/releases/tag/pro2-v4.4.1-stick.1)

创建分支时，上游 `main` 已包含 v4.4.0 Ultra（v4.0 之后仍有更新）。本分支从该最新主线提交分出，以保留最新上游修复；它不是在 4.0 源码上另起的不相关快照。

## 许可与署名 / License and attribution

- 上游自有源码与本分支的修改、新增源码继续按 **Apache License 2.0** 提供。原始 [LICENSE](LICENSE)、[NOTICE.md](NOTICE.md)、[ACKNOWLEDGEMENTS.md](ACKNOWLEDGEMENTS.md) 及源代码中的版权/归属声明均原样保留，未重新许可第三方组件。
- 分支开发署名为 **DeepSeek（ds1214 模型）**；用户负责实机测试、效果确认以及通过其 GitHub 账号 W4014 发布。代码注释中的分支署名为 `DeepSeek ds1214`，不将模型名 ds1214 误作 GitHub 用户名。
- 完整上游构建包含的 BTstack、btkeyLib 等第三方许可限制不因本分支而改变。[NOTICE.md](NOTICE.md) 中的个人、非商业、非营利限制仍然适用；商用需自行取得相应上游许可。
- 本分支的发布附件是**仅本机模式的纯软件构建**（`PureSoftwareRelease=true`、`EmbedWirelessRelay=false`）。仍包含并遵循其内嵌的 VIIPER／USBIP 等第三方原许可与声明。
- 本项目及分支与 Nintendo、Sony、Microsoft、Valve 或蓝牙硬件厂商无隶属或背书关系。

## 修改与新增文件 / Changed and added files

依据 Apache-2.0 第 4(b) 条，本分支在修改的源文件顶部均加入了醒目的分支修改说明。

新增：

- `source/final-three-in-one/windows/v60_viiper_app/StickResponseCurve.cs` — 左右独立曲线设置、固定 1:1 线性、可调缓入／快出强度、3–9 点自定义曲线、单调性修复、旧版共享曲线迁移、反死区与 12 位轴量化。
- `source/final-three-in-one/windows/v60_viiper_app/StickCurvePlot.cs` — 正方形 WPF 曲线预览和自定义关键点二维直接拖动。
- `source/final-three-in-one/windows/v60_viiper_app/StickTuningView.xaml`／`.xaml.cs` — 新增独立「摇杆调校」顶层页，包含自己的顶部保存动作、左右独立曲线、固定 1:1 说明、预设强度滑块与自定义关键点控件；v4.5.1 按反馈精简说明文案，将左右摇杆选择移到「响应曲线」标题下方左侧；v4.5.2 删除标题卡中已空的状态绿框。
- `source/final-three-in-one/windows/v60_viiper_app/GameModProfile.cs` — 游戏模组 profile 注册表（原《影之刃零》图标补丁与 SHf NS 布局）、Silent Hill f 内嵌包加载器。
- `source/final-three-in-one/windows/v60_viiper_app/NsLayoutModView.xaml`／`.xaml.cs`、`GameModCardView.xaml`／`.xaml.cs` — 新增独立「ns布局mod」顶层页、每游戏独立卡片、检测与安装/卸载 WPF 交互、更多游戏支持敬请期待；v4.5.2 删除页头说明句及其绿框，保留标题与副说明。
- `source/final-three-in-one/windows/v60_viiper_app/Assets/NsLayoutMod/SHf/**` — 用户提供的 SHf NS 布局 v1.3 三份模组数据、原清单与原始安装/卸载脚本/说明（仅作溯源，程序不执行外部脚本）。模组数据未重新许可。
- `source/final-three-in-one/tools/tests/pure_software_core_test/StickResponseRegressionTests.cs` — 离线数学、持久化、Pro2/Pro1 路径回归。
- `source/final-three-in-one/tools/tests/pure_software_core_test/NsLayoutModRegressionTests.cs` — ns布局mod 包完整性、原 PBZ 通用引擎回归、SHf 安装/卸载/冲突/修复/运行中/Steam 发现等离线断言。
- `docs/STICK-TUNING.md`、`docs/NS-LAYOUT-MOD.md`、`docs/RELEASE-FORK-v4.4.1-stick.1.md`、`docs/RELEASE-FORK-v4.4.3-stick.3.md`、`docs/RELEASE-FORK-v4.5.0-mod.4.md`、`docs/RELEASE-FORK-v4.5.1-mod.5.md`、`docs/RELEASE-FORK-v4.5.2-mod.6.md`、`docs/images/fork/**`、`FORK_NOTICE.md` — 分支说明、截图与发布记录。

修改：

- `StickDeadzoneSettings.cs` — 向后兼容地扩展反死区、左右独立曲线、预设强度与自定义点串，并迁移 v4.4.1 共享曲线、更新遥测。
- `Pro2HidReportParser.cs` — 在既有的校准和内死区之后应用新响应；保留原始报文、体感、按键和时序。
- `NintendoPhysicalProtocol.cs` — 让未手工校准的 Pro1 工厂轴路径与校准后的 Pro2/Pro1 路径一致。
- `MainViewModel.Sticks.cs` — 草稿、左右曲线编辑切换、固定线性无强度、缓入／快出强度、自定义关键点增删与拖动约束、保存、重置与下发逻辑。
- `FaceMappingView.xaml` — 移除摇杆调校与内死区块，仅保留键位映射；避免在键位页出现摇杆保存按钮。
- `MainWindow.xaml` — 新增「摇杆调校」和「ns布局mod」独立顶层标签页；删除设置里的「游戏按键图标」入口；映射顶部保存按钮保持上游的「保存并应用」。
- `MainWindow.xaml.cs` — 保留及扩展退出时等待模组事务的保护，覆盖新的 ns布局mod 页。
- `GameGlyphPatchService.cs` — 把原《影之刃零》图标补丁引擎泛化为按 profile 工作：包内允许文件列表、安装目标、锁名、进程名、消息与 Steam 发现均参数化；保持 PBZ 默认行为；SHf 复用同一事务、哈希、备份、回滚、兼容性检查。
- `GameGlyphPatchCommand.cs` — 原管理员辅助命令支持可选 `--profile SHf`，仍复用同一提权与结果校验协议。
- `Y700Switch2V60Viiper.csproj` — 分支版本号 `4.5.2-mod.6`，内嵌用户提供的 SHf 模组数据与原清单。
- `tools/tests/pure_software_core_test/Program.cs` — 注册新回归和真实 WPF 测试，更新六标签顺序、版本与界面断言，新增真实游戏只读探测入口。
- `README.md` — 顶部加入分支版本、下载和许可提示；上游正文与第三方归属保留。

上游原有且未改动的文件继续保留上游提交的版权、许可与归属。本分支不对任何上游商标主张权利。
