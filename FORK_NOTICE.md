# 分支声明 · Fork notice

本仓库是 GitHub 用户 **W4014** 维护的非官方分支，不是 LeonChrome 的官方版本，也不代表上游作者背书。
This is an unofficial fork maintained by GitHub user **W4014**. It is not an official LeonChrome release and is not endorsed by the upstream author.

## 基线与版本 / Baseline and version

- 上游 / Upstream: [LeonChrome/XinHeLianSheng-Pro2-Bridge](https://github.com/LeonChrome/XinHeLianSheng-Pro2-Bridge)
- 分支基线 / Base commit: `dd2e34280fafcf9c094629e494ed55473ec9838f` (`main`, upstream v4.4.0, 2026-12-14)
- 分支版本 / Fork version: `4.4.1-stick.1`
- 分支发布 / Fork release: [pro2-v4.4.1-stick.1](https://github.com/W4014/XinHeLianSheng-Pro2-Bridge/releases/tag/pro2-v4.4.1-stick.1)

创建分支时，上游 `main` 已包含 v4.4.0 Ultra（v4.0 之后仍有更新）。本分支从该最新主线提交分出，以保留最新上游修复；它不是在 4.0 源码上另起的不相关快照。

## 许可与署名 / License and attribution

- 上游自有源码与本分支的修改、新增源码继续按 **Apache License 2.0** 提供。原始 [LICENSE](LICENSE)、[NOTICE.md](NOTICE.md)、[ACKNOWLEDGEMENTS.md](ACKNOWLEDGEMENTS.md) 及源代码中的版权/归属声明均原样保留，未重新许可第三方组件。
- 完整上游构建包含的 BTstack、btkeyLib 等第三方许可限制不因本分支而改变。[NOTICE.md](NOTICE.md) 中的个人、非商业、非营利限制仍然适用；商用需自行取得相应上游许可。
- 本分支的发布附件是**仅本机模式的纯软件构建**（`PureSoftwareRelease=true`、`EmbedWirelessRelay=false`）。仍包含并遵循其内嵌的 VIIPER／USBIP 等第三方原许可与声明。
- 本项目及分支与 Nintendo、Sony、Microsoft、Valve 或蓝牙硬件厂商无隶属或背书关系。

## 修改与新增文件 / Changed and added files

依据 Apache-2.0 第 4(b) 条，本分支在修改的源文件顶部均加入了醒目的分支修改说明。

新增：

- `source/final-three-in-one/windows/v60_viiper_app/StickResponseCurve.cs` — 三种预设、自定义分段线性曲线、单调性修复、反死区分级与 12 位轴量化。
- `source/final-three-in-one/windows/v60_viiper_app/StickCurvePlot.cs` — WPF 曲线预览和自定义控制点拖动。
- `source/final-three-in-one/tools/tests/pure_software_core_test/StickResponseRegressionTests.cs` — 离线数学、持久化、Pro2/Pro1 路径回归。
- `docs/STICK-TUNING.md`、`docs/RELEASE-FORK-v4.4.1-stick.1.md`、`docs/images/fork/*.png`、`FORK_NOTICE.md` — 分支说明、截图与发布记录。

修改：

- `StickDeadzoneSettings.cs` — 向后兼容地扩展反死区、曲线预设和自定义曲线字段，并更新遥测。
- `Pro2HidReportParser.cs` — 在既有的校准和内死区之后应用新响应；保留原始报文、体感、按键和时序。
- `NintendoPhysicalProtocol.cs` — 让未手工校准的 Pro1 工厂轴路径与校准后的 Pro2/Pro1 路径一致。
- `MainViewModel.Sticks.cs` — 草稿、绑定、自定义节点、保存、重置与下发逻辑。
- `FaceMappingView.xaml` — 将死区、反死区和曲线整合到「键位映射 → 摇杆调校」面板。
- `Y700Switch2V60Viiper.csproj` — 分支版本号 `4.4.1-stick.1`。
- `tools/tests/pure_software_core_test/Program.cs` — 注册新回归和真实 WPF 测试，更新版本与界面断言。
- `README.md` — 顶部加入分支版本、下载和许可提示；上游正文与第三方归属保留。

上游原有且未改动的文件继续保留上游提交的版权、许可与归属。本分支不对任何上游商标主张权利。
