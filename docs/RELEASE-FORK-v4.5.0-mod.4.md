# PRO2 手柄助手 v4.5.0-mod.4 · 独立 ns布局mod 与 SILENT HILL f NS 布局（本地候选）

候选日期：2026-12-17　·　目标账号：[W4014](https://github.com/W4014)　·　本地版本：`4.5.0-mod.4`

> **状态：仅本地候选，未推送、未创建远端 Release。** 本轮用户再次明确不更新分支。远端分支与最新 Release 仍为 `v4.4.1-stick.1`。未执行 GitHub 登录、push、tag 或 Release 操作。

本版在上一版 `v4.4.3-stick.3` 基础上，将原来位于「设置」的「游戏按键图标」独立为顶层 **ns布局mod**，复用《影之刃零》补丁的事务引擎并接入本机提供的 SHf NS 布局 MOD v1.3。摇杆调校、固定 1:1 线性与左右独立曲线全部保留。

## 重要：所提供 MOD 的目标是 SILENT HILL f，不是《寂静岭 2》重制版

用户本轮描述为「寂静岭2重制版支持」，但本机提供的目录 `SHf_NS布局_v1.3_轮盘对齐修正版` 内：

- `使用说明.txt` 和 `Install.ps1` 反复写明游戏为 **SILENT HILL f**；检查 `SHf.exe`，进程 `SHf-Win64-Shipping`，路径 `SHf\Content\Paks\~mods`。
- 三份文件是 `SHf-NSLayout_P.pak/.ucas/.utoc`；Steam 本机清单 `appmanifest_2947440.acf` 的名称是 **SILENT HILL f**。
- 本机的 **SILENT HILL 2** 是另一个游戏：Steam AppID `2124490`、`SHProto.exe`、`SHProto\Content\Paks`，与这个包不匹配。

因此本版按包的实际目标接入 **《SILENT HILL f》**，游戏卡名称与说明均为真实游戏，**没有把 SHf 包错标或错装成《寂静岭 2》重制版**。若要支持《寂静岭 2》重制版，需要提供对应游戏的那份 MOD；当前没有这样的包，不虚构支持。

## 1. 「ns布局mod」成为独立顶层页

顶部导航现有六个标签：

**手柄｜震动｜摇杆调校｜ns布局mod｜键位映射｜设置**

- 新页直接位于顶层，与「摇杆调校」同样独立管理，不再从设置里弹出一个单独窗口。
- 「设置」中的「游戏按键图标」卡片和「管理游戏图标…」按钮已删除。
- 新页以独立卡片展示多个游戏。每张卡有名称、内置模组版本、说明、Steam 目录自动检测/手选、状态、重新检测以及安装/卸载按钮。
- 新页底部明确显示 **「更多游戏支持 · 敬请期待」**，正文写道 **「更多游戏支持敬请期待。」**

![独立 ns布局mod 页：现有影之刃零支持与新增 SILENT HILL f v1.3](images/fork/v4/ns-layout-mod-tab.png)

![页面下方明确写明更多游戏支持敬请期待](images/fork/v4/ns-layout-mod-more-games.png)

## 2. 新增的 SILENT HILL f 支持

模组：**SHf NS 布局 MOD v1.3 · 轮盘对齐修正版**，来自用户提供的 `C:\Users\ASUS\Downloads\SHf_NS布局_v1.3_轮盘对齐修正版`。

| 内置文件（与提供的文件逐字节相同） | 字节数 | SHA-256 |
| --- | ---: | --- |
| `SHf-NSLayout_P.pak` | 347 | `75e7144577253917f6da7312ef5e585b12fb728226a22b0938323751a6b555cd` |
| `SHf-NSLayout_P.ucas` | 685,188 | `193d164535d9d14f554e2ba58d04255bbddebc698cbac57a6f199a02945c5c26` |
| `SHf-NSLayout_P.utoc` | 974 | `1526f2644ada504be71ac8bda658eb39c274f750e040ee71d73eada00c440820` |

- 游戏卡显示上 X、右 A、下 B、左 Y，以及 v1.3 的喝药轮盘对齐修正、菜单/战斗 A/B 与 X/Y 说明。
- **安装**只写入 `<游戏根目录>\SHf\Content\Paks\~mods\SHf-NSLayout_P.pak/.ucas/.utoc`；目录不存在时按需创建。原始 `SHf\Content\Paks` 里的 `global.*`、`SHf-Windows.*` 不改写。
- **卸载**只删除这三个受管理文件。若 `~mods` 为空才删除目录；其他模组文件存在时保留目录及其他文件。
- 自动查找用 Steam AppID `2947440`／SILENT HILL f 清单，也可手动选择根目录或 `SHf.exe`；本机测试反例确认不会把《SILENT HILL 2》识别成这个模组目标。
- 运行中的 `SHf-Win64-Shipping` 或 `SHf` 会阻止安装/卸载。遇到其他同名文件、修改过的内容、目录或链接占用时，拒绝覆盖/删除。
- 游戏文件身份固定为本次核验的本机版本：`SHf.exe` SHA-256 `f9b9ba65be6599d636ddaeeb7f4e27af1cd3f7531925336b9a3858584bd6d177`，`SHf-Windows.utoc` SHA-256 `2bae2c13f696df7a804da397a93f29dc8a7628f6d697f7bb3868c2def1136ccb`。完全匹配显示「已验证的游戏版本」；游戏更新后回退到原引擎的资源标识只读检查，当前实机探测该 MOD 导出的资源标识匹配 **4/4**。检查通过不等于实机显示已复验，更新后首次使用应确认显示效果，异常可卸载。

本机只读实测：真实《SILENT HILL f》目录已存在用户之前安装的这三个同哈希 MOD 文件；新服务检查报告 `Installed`、`VersionMatches=true`、`CanRestore=true`、兼容信息「已验证的游戏版本。」，**本轮没有安装、修复、覆盖或卸载用户真实游戏目录中的任何文件**。

## 3. 复用《影之刃零》的安装/卸载逻辑

不是为 SHf 重造一个无保护的复制按钮。原有 `GameGlyphPatchService`／`GameGlyphPatchCommand` 被泛化为按 `GameModProfile` 工作，两张游戏卡共用同一引擎：

- **哈希固定**：内嵌清单校验文件名、长度、SHA-256；加载时对三份 SHf 文件逐字节验证。
- **目录边界**：profile 给出可执行标记、Paks 相对路径、文件名和目标子目录；SHf 的 `~mods` 是同一引擎的受管目标。
- **事务**：操作前检查并备份已存在的受管理旧文件，临时文件写完先校验，再提交并复核；带 LocalAppData 与游戏目标目录锁。
- **回滚**：临时文件、提交或校验异常时恢复改动前的受管理文件并清理临时内容；不碰原始游戏文件和无关模组。
- **状态与日志**：沿用原引擎的 LocalAppData 状态、备份、`operations.log`、陈旧文件/部分安装/冲突识别。
- **提权**：需要管理员权限时仍通过原命令的 `runas` 辅助进程与操作号结果文件；新增可选 `--profile SHf`。用户取消 UAC 或超时不自动重试。
- **兼容性**：同一 `GameGlyphCompatibility` IOStore 资源标识实现；profile 提供 SHf 的原始容器名与 overlay。

原《影之刃零》Pro2 按键图标 v0.3.0 仍是第一张游戏卡，使用默认 PBZ profile。原图标包、旧版本集识别、版本/资源校验与恢复行为由其原回归套件再次验证。

## 4. 保留的摇杆与其他内容

摇杆调校仍独立位于顶层：左右独立反死区/曲线、固定 1:1 线性无滑块（Strength 规范 50、数学忽略）、精准/灵敏才显示强度滑块、自定义 3–9 点直接二维拖动与右侧增删。详细说明见 [STICK-TUNING.md](STICK-TUNING.md)，截图更新到六标签布局。

## 5. 本地附件

`PRO2ControllerAssistant-v4.5.0-mod.4-local-only-win-x64.exe`

- 89,150,833 字节；自包含 .NET 8 x64 单文件；`PureSoftwareRelease=true`、`CompatibilityRendering=true`、`EmbedWirelessRelay=false`，仅本机模式。
- SHA-256：`fa434ee63da3736ed5597f34e43c497f7264f2fba1acff737dd4a52a73da05c3`
- 未签名，Windows SmartScreen 可能提示未知发布者；未绕过系统安全提示。候选已本地生成，未上传。
- 内含用户提供的 SHf 模组数据。随包没有看到独立授权文件；本分支没有为这些第三方数据重新许可，对外分发前请确认原作者授权。见 [FORK_NOTICE.md](../FORK_NOTICE.md)。

## 6. 最终本地验证（v4.5.0-mod.4）

| 检查 | 结果 |
| --- | --- |
| 应用及测试 Release 构建 | **0 警告、0 错误** |
| `--nsmod-only`（新服务/WPF 套件及既有基础） | **PASS，101,148 条**；较基础新增 39 条 |
| `--glyph-only`（原影之刃零补丁回归） | **PASS，101,122 条** |
| `--stick-tuning-only`（摇杆回归） | **PASS，10,763 条** |
| `--v28-only`（既有兼容/协议基线） | **PASS，101,109 条** |
| `--ui-only`（真实 WPF 可视树检查） | **PASS，324 条** |
| 框架依赖应用启动冒烟 | `UI_LOADED=true`、`VERSION=4.5.0-mod.4-ui-compatible`、`RUNNING=false`、`WIRELESS_RELAY_INCLUDED=false` |
| 真实 SHf 目录只读检测 | `Installed`、`VersionMatches=true`、`CanRestore=true`；原有三文件哈希保持一致 |

新 `--nsmod-only` 的专项验证包括：嵌入包与提供文件哈希/长度一致、错误目标不误识别、真实 Steam fixture 按 AppID/名称发现 SILENT HILL f 且拒绝 SILENT HILL 2 混淆、初始未安装、实际 WPF 安装按钮走事务、三个文件逐字节一致、原 Paks 不变、幂等更新、卸载清空 `~mods`、保留其他模组、同名冲突不覆盖不删除、部分安装修复、运行中阻止且不创建目录；WPF 实际卡片的状态/按钮从「可安装」→「已安装，可卸载」→「已卸载，可重装」，零绑定警告。安装与卸载断言只使用临时一次性夹具，从未对真实游戏写入。

### 限制

- 自动化未对真实游戏执行安装/卸载写入，未启动游戏做本轮游戏内按键显示实测；随包说明的轮盘修正属于原 MOD 作者说明。
- 真实目录只读检查确认应用能识别已安装的 v1.3 与可卸载状态；是否卸载/重装真实 MOD 由用户在关闭游戏后决定。
- 无新增实体手柄测试（摇杆/协议为离线回归）。
- 不将 SHf 包宣传为《寂静岭 2》重制版；该游戏仍需自己的对应模组。

## 7. 许可与归属

上游 [Apache-2.0 LICENSE](../LICENSE)、[NOTICE.md](../NOTICE.md)、[ACKNOWLEDGEMENTS.md](../ACKNOWLEDGEMENTS.md) 及原第三方限制不变。SHf MOD 是用户提供的外部数据，源码资源目录保存原始使用说明、校验及原安装/卸载脚本以便溯源；程序本身不执行这些外部脚本，也未为 MOD 数据重新许可。本项目与游戏厂商、发行商、原 MOD 作者无隶属或背书关系。详见 [NS-LAYOUT-MOD.md](NS-LAYOUT-MOD.md) 和 [FORK_NOTICE.md](../FORK_NOTICE.md)。
