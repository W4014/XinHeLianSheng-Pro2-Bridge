# 摇杆调校：反死区与响应曲线

本页说明 W4014 分支 `v4.4.1-stick.1` 新增的摇杆功能。它是可选增强，默认状态与上游 v4.4.0 相同。

## 在哪里设置

打开 **键位映射 → 摇杆调校 · 死区 / 反死区 / 曲线**。面板包含：

| 控件 | 范围 | 默认 | 作用 |
| --- | --- | --- | --- |
| 左／右摇杆「中心死区（内死区）」 | 0–20%，0.5% 步进 | 4% | 上游已有的内死区：先裁掉中心附近抖动，再把剩余行程铺满 |
| 左／右摇杆「反死区」 | 0–50%，0.5% 步进 | 0% | 把通过内死区的有效小输入放大到指定的最低输出，并平滑接回满行程 |
| 响应曲线（左右共用） | 线性、精准、灵敏、自定义 | 线性 | 对反死区后的轴幅度整形；左右摇杆使用同一条曲线 |

左右摇杆的中心死区与反死区各自独立；曲线左右共用。点 **保存并应用** 后写入原有设置文件并下发到当前本机／蓝牙转发输入源，下次启动恢复。点 **恢复默认** 只恢复界面草稿（4% 内死区、0% 反死区、线性、直线自定义曲线），仍需保存才落盘。

![精准 · 缓入预设与反死区设置](images/fork/stick-tuning-preset.png)

![自定义曲线：拖动圆点或使用下方七个输出滑块](images/fork/stick-tuning-custom.png)

*截图由 `PureSoftwareCoreTest --stick-tuning-only` 在真实 WPF 可视树中生成，不是合成示意图。*

## 处理顺序与边界

处理只作用于**校准后的摇杆输出**，然后才交给原有的虚拟手柄报文映射与键位映射：

```text
原始实体报文（只读）
  → 实体中心／行程校准（沿用上游）
  → 中心死区（内死区，沿用上游）
  → 反死区（本分支）
  → 响应曲线（本分支）
  → 原有按键／输出模式映射 → 虚拟手柄
```

原始报文、按键、体感、震动、时间戳、已保存的实体中心／行程校准都不改写。反死区与曲线也不作用于扳机。左、右摇杆的 X/Y 轴各自经过同一套映射，因此某个方向上的两端点仍然可到 0 与 4095，中心保持 2048。

设 `m` 是经过内死区后的归一化轴幅度（0 为中心，1 为满行程），`a` 是该摇杆的反死区比例（0–0.5），`f` 是当前响应曲线：

```text
反死区：  m₁ = a + (1 − a) × m           （m > 0）
          m₁ = 0                         （m = 0，仅精确中心）
最终输出：m₂ = f(m₁) × sign(axis)
```

因此：

- 反死区 0% 时不做展开，退化为原来的映射。
- 反死区只改变**已经通过内死区**的非零幅度：若内死区仍为默认 4%，内死区以内的微抖动仍归零，不会被反死区“复活”。想让更小的物理输入进入反死区，可先把中心死区调低。
- 反死区在曲线之前生效。它不会改变曲线图的形状；图上的横轴是反死区之后的输入 `m₁`。
- 反死区在第一个有效输出处产生最低非零输出，这是用来穿过游戏自己的内部死区的预期跳变；仅正中心严格归零。

## 三种常用预设

曲线输入 `x` 与输出 `y` 均归一化到 `[0, 1]`，三条预设都固定 `(0,0)` 与 `(1,1)`，并在区间内连续且严格递增：

| 界面名称 | 公式 | 手感 |
| --- | --- | --- |
| **线性 · 1:1** | `y = x` | 与上游一致，不做任何响应整形 |
| **精准 · 缓入** | `y = x²` | 中心附近输出更小、更细腻，便于微调瞄准；穿过中点后逐渐追平线性 |
| **灵敏 · 快出** | `y = √x` | 小幅度输入更快变成输出，转向／起步更轻快；末段回到满行程 |

在 `0 < x < 1` 的任意位置都有 `x² < x < √x`。例如输入 50% 时，三者的理论输出依次为 25%、50%、约 70.7%。

## 自定义曲线

选择 **自定义曲线** 后，面板出现可拖动曲线和七个输出滑块：

- 输入位置固定为 0%、12.5%、25%、37.5%、50%、62.5%、75%、87.5%、100%，共 9 个控制点；首尾输出固定为 0% 和 100%。
- 可拖动图中圆点上下移动，或调整下方七个滑块（步进 1%）。每个控制点的输出被限制在前一个与后一个控制点之间，所以曲线不会折返；任一时刻都保持单调不减。
- 相邻控制点之间用直线连接（分段线性插值）。例如在 50% 输入位置设置 42%，则 `f(0.5)=0.42`；在 43.75% 输入处为 37.5% 与 42% 的中间值 39.75%。
- 初始自定义曲线是直线 `0,12.5,25,37.5,50,62.5,75,87.5,100`。自定义点以固定格式存为 `CustomCurvePoints`（九个逗号分隔的百分比，始终使用 `.` 小数点与 `InvariantCulture`）。
- 读取旧版或被手工改坏的配置时：缺少或格式错误的曲线回退为直线；越界值夹到 0–100%；逆序值被修复为非递减；首尾重新固定为 0 与 100。

修改任何摇杆设置会显示「未保存」。切换曲线预设或拖动滑块只改草稿，不会在未保存时改变正在运行的映射。

## 保存格式与兼容性

新字段加入原有的 `%LOCALAPPDATA%\PRO2WirelessReceiverControlBoard\v6_settings.json` 中的 `StickDeadzones` 对象：

```json
{
  "LeftPercent": 4,
  "RightPercent": 4,
  "LeftAntiDeadzonePercent": 0,
  "RightAntiDeadzonePercent": 0,
  "CurvePreset": 0,
  "CustomCurvePoints": "0,12.5,25,37.5,50,62.5,75,87.5,100"
}
```

`CurvePreset` 的持久化数字为 `0=Linear`、`1=Precision`、`2=Responsive`、`3=Custom`。旧版 JSON 没有这些字段时自动得到 `0%、0%、Linear、默认自定义点`，原有左右内死区数值原样保留；升级不会悄悄改变手感。`V60UserSettings` 仍然负责旧字段的加载／保存入口。

同一份摇杆配置适用于上游的四种输出模式（Steam / Pro2、Pro1、Xbox、PS5）以及 Pro2 BLE、Pro2 USB、Pro1 蓝牙、Pro1 USB 的已校准路径；未手工校准的 Pro1 工厂轴路径也走同一套新变换。日志中的 `[STICK_DEADZONE]` 遥测扩展为包含左右反死区、曲线名与自定义节点，供诊断导出保留。

## 离线验证

本分支新增的回归入口：

```powershell
dotnet build source/final-three-in-one/tools/tests/pure_software_core_test/PureSoftwareCoreTest.csproj `
  -c Release -p:PureSoftwareRelease=true -p:CompatibilityRendering=true `
  -p:EmbedUsbipInstaller=false -p:EmbedWirelessRelay=false -o artifacts/qa-bin
./artifacts/qa-bin/PureSoftwareCoreTest.exe artifacts/qa-stick --stick-tuning-only
```

`--stick-tuning-only` 覆盖：

- 三种预设的公式、端点／单调性、预设排序、自定义分段插值、越界与非单调修复；
- 旧版 JSON 默认值、完整设置往返、归一化、遥测；
- 零反死区逐位保持旧输出、左右独立、中心与端点不变、全行程单调、反死区与内死区先后顺序；
- 真实 `Pro2HidReportParser` 的 FD2 报文路径，以及 `NintendoPhysicalParser` 的未校准 Pro1 蓝牙轴路径；
- 真实 WPF `MainWindow`／`FaceMappingView`：展开面板、四个滑块、预设选择、曲线预览布局、七个自定义滑块、夹紧回写、保存／重置，以及零绑定警告。

它是离线回放与 UI 自动化检查，不打开真实蓝牙、不安装驱动。发布者在本次环境中**没有实体手柄实测**；请把游戏内手感与实机结果作为最终验收依据。完整上游回归入口和其他未改动测试仍见 [源码构建说明](../source/final-three-in-one/README.md)。

## English summary

Open **键位映射 (Button mapping) → 摇杆调校 (Stick tuning)**. The fork adds independent left/right **anti-deadzone** settings (0–50%, default 0%) and a shared response curve: **Linear** (`f(x)=x`), **Precision** (`x²`), **Responsive** (`√x`), and **Custom** (nine monotone stops, piecewise-linear, editable by dragging or sliders). The pipeline is calibration → existing inner deadzone → anti-deadzone → curve → existing output mapping. A zero anti-deadzone with the linear curve is bit-exact with upstream; old settings files load with those neutral defaults. Raw reports, buttons, motion, timestamps and calibration are untouched. The release asset is an unsigned, local-only pure-software build; no physical-controller validation was possible in the publishing environment. See [FORK_NOTICE.md](../FORK_NOTICE.md) and [the upstream build guide](../source/final-three-in-one/README.md) for licensing and full builds.
