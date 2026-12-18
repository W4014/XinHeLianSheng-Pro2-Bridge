# 摇杆调校：独立顶层标签页、左右独立曲线与自定义关键点

本页说明由 DeepSeek（ds1214 模型）开发、经用户实机测试确认的 **`v4.5.2-mod.6` 已发布分支** 的摇杆功能。根据实机界面反馈，从 v4.4.3 起把摇杆调校从「键位映射」里完全独立出来，并与「震动」等并列在主导航；同时删除线性 1:1 模式的斜率调节滑块。v4.5.0 继续保留全部摇杆行为，并在导航中加入独立的「ns布局mod」。

默认手感仍与上游 v4.4.0 相同（左右内死区 4%、反死区 0%、线性固定 1:1）。上游配置和 `v4.4.1-stick.1` 分支配置可迁移。

## 1. 独立顶层标签页，自带保存动作

主导航现在为：**手柄｜震动｜摇杆调校｜ns布局mod｜键位映射｜设置**。

- **摇杆调校**是独立标签页，不再折叠在键位映射页底部，也不再需要展开 Expander。
- 调校页顶部标题区直接显示 **保存摇杆调校**、**恢复默认调校** 与调校状态；按钮位于所有调校控件之前，打开标签页即可看到。
- 「摇杆中心死区」控件也从「键位映射」页移出；「键位映射」页只保留常规键、背键、C 键和它原有的「保存并应用」按钮。两个页面没有共享的可见保存入口，不会再把键位保存当作曲线保存。
- 两个草稿和命令仍相互独立：切去键位页保存按键不会顺带改动尚未保存的摇杆草稿，反之亦然；点对应页的保存按钮才提交各自设置。
- **v4.5.1–v4.5.2 界面精简**：标题下只保留「独立设置中心死区、反死区与左右响应曲线」；删除对键位映射页的指引和保存范围说明，随后删除整个已空的状态绿框，标题卡只留标题、副说明与保存/恢复动作（状态值仍由视图模型维护，只是不在该卡片显示）。曲线区标题只写「响应曲线」，删除「左右独立」括注和下方说明句；左右摇杆选择按钮移到标题正下方左侧、曲线预设上方。

![摇杆调校是独立顶层标签页，标题区自带保存摇杆调校](images/fork/v6/stick-tuning-tab-actions.png)

## 2. 参数与处理顺序

| 控件 | 范围／默认 | 说明 |
| --- | --- | --- |
| 左／右中心死区（内死区） | 0–20%，默认 4% | 先裁掉中心附近抖动，再把剩余行程铺满 |
| 左／右反死区 | 0–50%，默认 0% | 把通过内死区的有效输入放大到指定最低输出并平滑接回满行程；仅正中心归零 |
| 左摇杆曲线 | 每根摇杆独立保存 | 线性（固定 1:1）／精准 · 缓入／灵敏 · 快出／自定义 |
| 右摇杆曲线 | 每根摇杆独立保存 | 与左摇杆独立，可选不同预设、强度和自定义点 |

只在**校准后的摇杆轴**上生效，随后进入原有按键／虚拟手柄映射：

```text
原始实体报文（只读）
  → 中心／行程校准（上游）
  → 中心死区（上游）
  → 反死区
  → 当前摇杆自己的响应曲线
  → 原有按键、输出模式映射 → 虚拟手柄
```

设 `m` 是内死区后的归一化幅度，`a` 是该摇杆反死区比例，`f` 是该摇杆的曲线：

```text
反死区：  m₁ = a + (1 − a) × m     （m > 0）
          m₁ = 0                   （m = 0）
最终输出：m₂ = f(m₁)
```

X/Y 轴分别计算，保留精确中心 2048 与两端 0／4095。反死区只作用于通过内死区的非零幅度，不复活被内死区滤除的微抖动；原始报文、按键、体感、震动、时间戳与实体校准不改写。

## 3. 左右摇杆曲线完全独立

曲线区右上角有 **左摇杆**、**右摇杆** 两个切换按钮，并显示各摇杆当前预设（如「左摇杆 · 精准」「右摇杆 · 自定义」）。

- 只编辑当前选中的摇杆；另一根摇杆的预设、强度、自定义关键点保持不动。
- 左右可任意组合，例如左侧精准缓入强度 75，右侧自定义五点曲线。
- 点页面顶部的 **保存摇杆调校** 一次提交左右两边的曲线、反死区与内死区，下次启动恢复各自配置。

## 4. 三种预设：线性固定 1:1，只有缓入／快出有强度滑块

曲线图为 **360×360 正方形**，右边是控制卡片。**线性 1:1 没有任何斜率或强度滑块**，固定等比例输出；选择精准或灵敏时，右侧才出现强度滑块（0–100，默认 50）。选择自定义时右侧换成关键点增删。

| 预设 | 右侧控件 | 公式 | 行为 |
| --- | --- | --- | --- |
| **线性 · 1:1** | 仅固定说明，**无滑块** | `y = x` | 输入输出完全等比例；不保存也不使用强度值 |
| **精准 · 缓入** | 缓入程度滑块；显示指数 `p` | `y = x^p`，`p = 2^(1+(S−50)/50)` | 0 为 1:1；50 为 `x²`；100 为 `x⁴`；向右加深缓入 |
| **灵敏 · 快出** | 快出程度滑块；显示指数 `p` | `y = x^p`，`p = 2^(−S/50)` | 0 为 1:1；50 为 `√x`；100 为 `x^0.25`；向右增强快出 |

`S` 是 0–100 的强度，保存到一位小数。精准／灵敏的强度按摇杆独立保存；**线性与自定义不使用强度，归一化时固定为 50**，因此从带强度的预设切到线性或自定义后，再切回缓入／快出会从默认 50 开始，需要时重新拖动滑块。

- 精准／灵敏的滑块**向右统一表示增强当前预设**。端点始终固定 `(0,0)`、`(1,1)`。
- 精准默认平方缓入：50% 输入 → 25% 输出；强度 75 时指数约 2.83。
- 灵敏默认平方根快出：50% 输入 → 约 70.7% 输出；强度 80 时指数约 0.33。
- 强度 0 的精准／灵敏精确退化为 1:1，并与线性一样可免整形直通。

![线性 1:1：右侧仅固定说明，没有任何斜率／强度滑块](images/fork/v6/stick-tuning-linear.png)

![左摇杆精准缓入强度 75，右侧有指数读数与强度滑块；右摇杆独立标为自定义](images/fork/v6/stick-tuning-preset.png)

## 5. 自定义曲线：直接拖动 3–9 个关键点

当前摇杆选 **自定义曲线** 时，右侧预设强度滑块隐藏，改为关键点控制区；没有固定位置的输出滑块。

- **关键点总数包括两个端点**：最小 **3**（两端点＋至少 1 个内部点），最大 **9**（两端点＋最多 7 个内部点）。
- 两个端点固定 `(0%, 0%)`、`(100%, 100%)`，计入总数，不可拖动或删除。
- **直接拖动内部圆点**：上下改输出 `y`，左右改该点输入位置 `x`。归一化坐标 `[0,1]`，界面显示百分比。当前选中点深色高亮并显示读数，例如「输入 45% → 输出 30%」。
- 拖动时 `x` 限制在相邻两点之间（保留小间距），`y` 限制在前一点与后一点之间；点不会越过邻居、曲线不会折返，始终非递减。相邻点间为直线（分段线性插值）。
- **＋ 添加关键点**：在当前最长线段的中点插入落在原曲线上的点，保持曲线形状并选中新点。总数到 9 后按钮禁用。
- **－ 删除选中点**：删除当前高亮内部点，使相邻点直接相连；只有选中内部点且总数大于 3 时可删除，到 3 个后禁用。端点不会被删除。
- 每个摇杆各有一套独立关键点，可各自有不同的点数和位置，数量限制各自计算。

九点格式示例（`x,y`，分号分隔，小数点 `.`，`InvariantCulture`）：

```text
0,0;0.08,0.03;0.2,0.1;0.31,0.18;0.48,0.33;0.63,0.55;0.76,0.74;0.9,0.92;1,1
```

读取旧版或损坏配置：缺少、格式错误或点数不在 3–9 的曲线回退默认三点直线；越界坐标夹到 `[0,1]`；端点强制 `(0,0)`、`(1,1)`；内部点按输入排序、保证输入间距与输出不回退；统一舍入三位小数并规范保存。

![右摇杆自定义五个关键点：正方形图直接拖动，右侧添加／删除并显示选中点](images/fork/v6/stick-tuning-custom.png)

## 6. 保存格式、兼容与迁移

仍写入 `%LOCALAPPDATA%\PRO2WirelessReceiverControlBoard\v6_settings.json` 的 `StickDeadzones`：

```json
{
  "LeftPercent": 4,
  "RightPercent": 4,
  "LeftAntiDeadzonePercent": 0,
  "RightAntiDeadzonePercent": 0,
  "LeftStickCurve": {
    "Preset": 0,
    "Strength": 50,
    "CustomPoints": "0,0;0.5,0.5;1,1"
  },
  "RightStickCurve": {
    "Preset": 3,
    "Strength": 50,
    "CustomPoints": "0,0;0.2,0.08;0.45,0.3;0.72,0.78;1,1"
  }
}
```

`Preset`：`0=Linear`（固定 1:1）、`1=Precision`、`2=Responsive`、`3=Custom`。`Strength` 只有 1／2 参与计算（归一到 0–100），0／3 规范化为 50；`CustomPoints` 只有预设 3 参与计算，但可保留字段。

- **上游 v4.4.0 配置**：无新字段 → 左右 Linear、反死区 0%，原内死区保留，旧手感不变。
- **`v4.4.1-stick.1` 的共享曲线**：旧 `CurvePreset`、`CustomCurvePoints` 仍可读。旧单曲线应用到左右两边（相同预设，Strength 50）；旧九项固定输入输出百分比转为九个等价可拖动点。迁移后旧字段清空，新文件只写左右独立曲线。
- **非法值**：NaN／无穷强度回落到默认 50；越界强度夹 0–100；非法预设回落 Linear；非法自定义点回落默认三点；反死区夹 0–50% 一位小数。

同一配置适用于 Steam / Pro2、Pro1、Xbox、PS5 四种输出模式和 Pro2 BLE、Pro2 USB、Pro1 蓝牙、Pro1 USB 已校准路径，未手工校准的 Pro1 工厂轴也共用同一变换。`[STICK_DEADZONE]` 遥测记录左右各自预设、强度、自定义点串与反死区。

## 7. 离线验证

```powershell
dotnet build source/final-three-in-one/tools/tests/pure_software_core_test/PureSoftwareCoreTest.csproj `
  -c Release -p:PureSoftwareRelease=true -p:CompatibilityRendering=true `
  -p:EmbedUsbipInstaller=false -p:EmbedWirelessRelay=false -o artifacts/qa-bin
./artifacts/qa-bin/PureSoftwareCoreTest.exe artifacts/qa-stick --stick-tuning-only
```

`--stick-tuning-only` 覆盖预设数学（线性固定 1:1 且忽略存储强度、精准与灵敏的方向）、自定义点解析／修复／增删／二维拖动夹紧、v4.4.1 迁移、独立左右评估器、Pro2／Pro1 路径，以及真实 WPF 可视树：五个顶层标签顺序为 手柄／震动／摇杆调校／键位映射／设置；新页独立可选中且不在键位视图里；顶部保存按钮独立可见；线性模式无滑块；精准／灵敏滑块出现并生效；左右独立；360×360 正方形实际布局；自定义 3–9 边界；实际保存与重置；零绑定警告。

这是离线回放与 WPF 预览自动化，不打开真实蓝牙、不装驱动。发布环境无实体手柄，最终手感需用户实测。其他上游构建与回归入口见 [源码构建说明](../source/final-three-in-one/README.md)。

## English summary

**v4.5.2-mod.6** keeps Stick tuning as a standalone top-level tab: **Controller | Vibration | Stick tuning | ns布局mod | Key mapping | Settings**. Developed by DeepSeek (ds1214 model) and confirmed in real use by the user, its save/reset actions sit at the top of that page, independent of key mapping, whose original Save behaviour is unchanged; the empty green status box is removed. **Linear is fixed 1:1 with no slope slider**; only Precision (`x^p` with `x²` at 50) and Responsive (`x^p` with `√x` at 50) have right-side strength sliders. Strength is canonical 50 for Linear and Custom. Left/right curves remain independent; the preview is 360×360; Custom still supports 3–9 total points including fixed endpoints, dragged directly in x/y with right-side add/remove. The explanatory copy was trimmed and the left/right selector is directly below the Response curve heading on the left. Apache-2.0 and third-party terms are unchanged. See [ns布局mod](NS-LAYOUT-MOD.md) and [FORK_NOTICE.md](../FORK_NOTICE.md).
