# PRO2 手柄助手 v4.4.1-stick.1 · 摇杆调校分支版

发布日期：2026-12-17　·　发布账号：[W4014](https://github.com/W4014)　·　标签：`pro2-v4.4.1-stick.1`

这是基于上游当前 `main`（v4.4.0，提交 `dd2e34280fafcf9c094629e494ed55473ec9838f`）的非官方分支，新增 **反死区（anti-deadzone）** 与 **摇杆响应曲线**。上游在本分支创建时仍更新到了 v4.4.0，并非停在 v4.0；因此本分支从最新主线分出，保留其本机输出、Xbox／PS5 兼容模式与已有修复。

## 新增功能

- **左右独立的摇杆反死区**：0–50%，默认 0%，0.5% 步进。让通过中心死区的有效小输入立刻达到指定的最低输出，并平滑接回满行程，用来对抗游戏自己的内部死区；仅正中心保持归零，不复活已被内死区滤除的微抖动。
- **三种常见响应曲线预设**：**线性 · 1:1**（一阶）、**精准 · 缓入**（平方，中心更细腻）、**灵敏 · 快出**（平方根，轻推更敏捷）；左右摇杆共用当前曲线。
- **自定义曲线**：九个固定输入位置（0%、12.5% … 100%），七个可编辑输出滑块，也可直接在实时预览图上上下拖动控制点。端点固定 0／100%，控制点保持单调；相邻点分段线性插值。
- **真实曲线预览与统一草稿**：内死区、反死区与曲线在同一「键位映射 → 摇杆调校」面板；更改先保留为草稿，点「保存并应用」后写入原设置 JSON 并下发。点「恢复默认」恢复上游手感（4% 内死区、0% 反死区、线性、直线自定义曲线）。
- **向后兼容**：旧配置加载后两个反死区为 0%、曲线为线性；零反死区 + 线性输出与上游逐位一致。原始报文、按键、体感、震动、时间戳与实体校准均不改写。

| 精准 · 缓入及左右独立反死区 | 自定义曲线与七个输出滑块 |
| --- | --- |
| ![精准预设](images/fork/stick-tuning-preset.png) | ![自定义曲线](images/fork/stick-tuning-custom.png) |

完整操作、公式与数据结构见 [摇杆调校说明](STICK-TUNING.md)。

## 发布附件

`PRO2ControllerAssistant-v4.4.1-stick.1-local-only-win-x64.exe`

- 131,154,815 字节，自包含 .NET 8 x64 单文件；由分支源码以 `PureSoftwareRelease=true`、`CompatibilityRendering=true` 发布。
- **仅本机模式**：此附件不嵌入可选的蓝牙转发运行包（`EmbedWirelessRelay=false`）；上游完整转发模式及源码依赖构建仍见 [源码构建说明](../source/final-three-in-one/README.md)。
- SHA-256：`9e11515a12696889c4c4cfaa3b44b5158e35b16205bb86333bf9d05826ca7e6d`
- 该分支构建**未做代码签名**。Windows SmartScreen 可能显示“未知发布者”；发布者没有绕过系统安全提示。请在确认来源后按需运行，或自行从源码构建。上游原版同样不因本分支获得任何新的担保。

## 本次验证

| 检查 | 结果 |
| --- | --- |
| Release 构建应用（0 警告 / 0 错误） | 通过 |
| 新增 `--stick-tuning-only`：数学、JSON、遥测、Pro2 FD2 与 Pro1 轴路径、真实 WPF 控件／绑定 | 通过，8,575 条断言 |
| 既有 `--ui-only`：真实 WPF 界面、预览模式、零绑定警告等 | 通过，285 条检查 |
| 既有 `--v28-only`：旧版兼容、解码、实体输入回放、虚拟输出往返等 | 通过，98,951 条断言 |
| 从分支源码构建的框架依赖应用启动冒烟（`V60_UI_SMOKE=1`） | `UI_LOADED=true`，`VERSION=4.4.1-stick.1-ui-compatible`，`RUNNING=False`，`WIRELESS_RELAY_INCLUDED=false` |

验证均为离线自动回放和 WPF 预览模式，没有打开真实蓝牙、没有安装或修改 USBIP 驱动，也没有连接实体手柄。发布者未进行实机手感验证；直接启动单文件 EXE 时触发了 Windows 安全提示，因此没有绕过该提示，单文件 EXE 的最终启动请在有交互桌面时由用户确认。上述启动冒烟来自同一份源码构建的托管应用入口。

## 许可与来源

- 本分支没有更改或重新许可上游许可证：[LICENSE](../LICENSE) 为 Apache-2.0，[NOTICE.md](../NOTICE.md) 与 [ACKNOWLEDGEMENTS.md](../ACKNOWLEDGEMENTS.md) 保留。完整构建涉及的第三方限制（BTstack／btkeyLib 等个人非商业条款）继续适用。
- 本次仅发布本机模式的纯软件构建；其中内嵌的 VIIPER（GPL-3.0）对应修改源码位于本仓库 `source/final-three-in-one/tools/viiper/haptic-src`，USBIP 安装器保留其原许可。详见 [NOTICE.md](../NOTICE.md) 与 [FORK_NOTICE.md](../FORK_NOTICE.md)。
- 本分支为 W4014 非官方维护，与 LeonChrome、Nintendo、Sony、Microsoft、Valve 或硬件厂商无隶属或背书关系。
