// Fork modification (2026-12-17, DeepSeek ds1214): host anti-deadzone controls and
// independent left/right curve drafts. Revised v4.4.3-stick.3: standalone tab,
// fixed 1:1 linear preset, adjustable precision/responsive strength and
// 3–9 draggable custom key points.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Input;

namespace Y700Switch2V60Viiper;

/// <summary>Immutable state consumed by the square rendered curve preview.</summary>
public sealed record StickCurvePlotState(StickCurveSettings Curve, int SelectedKeyPointIndex);

public sealed partial class MainViewModel
{
    private const double EditableCurveGap = 0.005;

    private double leftStickDeadzone, rightStickDeadzone;
    private double leftStickAntiDeadzone, rightStickAntiDeadzone;
    private StickCurveSettings leftStickCurve = new();
    private StickCurveSettings rightStickCurve = new();
    private StickCurveSide curveEditingSide = StickCurveSide.Left;
    private int selectedCurveKeyPointIndex = -1;
    private string stickDeadzoneStatus = "";

    public double LeftStickDeadzone
    {
        get => leftStickDeadzone;
        set
        {
            double next = StickDeadzoneSettings.Normalize(value);
            if (leftStickDeadzone == next) return;
            leftStickDeadzone = next;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LeftStickDeadzoneText));
            MarkStickTuningDirty();
        }
    }

    public double RightStickDeadzone
    {
        get => rightStickDeadzone;
        set
        {
            double next = StickDeadzoneSettings.Normalize(value);
            if (rightStickDeadzone == next) return;
            rightStickDeadzone = next;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RightStickDeadzoneText));
            MarkStickTuningDirty();
        }
    }

    public double LeftStickAntiDeadzone
    {
        get => leftStickAntiDeadzone;
        set
        {
            double next = StickDeadzoneSettings.NormalizeAntiDeadzone(value);
            if (leftStickAntiDeadzone == next) return;
            leftStickAntiDeadzone = next;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LeftStickAntiDeadzoneText));
            MarkStickTuningDirty();
        }
    }

    public double RightStickAntiDeadzone
    {
        get => rightStickAntiDeadzone;
        set
        {
            double next = StickDeadzoneSettings.NormalizeAntiDeadzone(value);
            if (rightStickAntiDeadzone == next) return;
            rightStickAntiDeadzone = next;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RightStickAntiDeadzoneText));
            MarkStickTuningDirty();
        }
    }

    public string LeftStickDeadzoneText => leftStickDeadzone.ToString("0.0", CultureInfo.InvariantCulture) + "%";
    public string RightStickDeadzoneText => rightStickDeadzone.ToString("0.0", CultureInfo.InvariantCulture) + "%";
    public string LeftStickAntiDeadzoneText => leftStickAntiDeadzone.ToString("0.0", CultureInfo.InvariantCulture) + "%";
    public string RightStickAntiDeadzoneText => rightStickAntiDeadzone.ToString("0.0", CultureInfo.InvariantCulture) + "%";
    public string StickDeadzoneStatus
    {
        get => stickDeadzoneStatus;
        private set { stickDeadzoneStatus = value; OnPropertyChanged(); }
    }

    public IReadOnlyList<StickCurveOption> StickCurveOptions { get; } =
    [
        new(StickCurvePreset.Linear, "线性 · 1:1",
            "固定等比例响应：输入多少，输出多少。线性模式没有强度／斜率滑块；如需调节手感，请选「精准 · 缓入」或「灵敏 · 快出」。"),
        new(StickCurvePreset.Precision, "精准 · 缓入",
            "力度 50 为平方缓入（x²）。向右增强缓入，中心更细腻；0 退化为 1:1。"),
        new(StickCurvePreset.Responsive, "灵敏 · 快出",
            "力度 50 为平方根快出（√x）。向右增强快出，轻推更灵敏；0 退化为 1:1。"),
        new(StickCurvePreset.Custom, "自定义曲线",
            "在正方形图上直接拖动内部关键点；右侧可添加或删除关键点，共 3–9 个（含固定端点）。")
    ];

    private StickCurveSettings ActiveCurve => curveEditingSide == StickCurveSide.Left ? leftStickCurve : rightStickCurve;

    public StickCurvePreset SelectedStickCurve
    {
        get => ActiveCurve.Preset;
        set
        {
            StickCurvePreset next = StickResponseCurve.NormalizePreset(value);
            if (ActiveCurve.Preset == next) return;
            SetActiveCurve(ActiveCurve with { Preset = next });
        }
    }

    public double CurvePresetStrength
    {
        get => ActiveCurve.Strength;
        set
        {
            if (!IsAdjustableStickCurve) return;
            double next = StickResponseCurve.NormalizeStrength(value);
            if (ActiveCurve.Strength == next) return;
            SetActiveCurve(ActiveCurve with { Strength = next });
        }
    }

    public bool IsCustomStickCurve => ActiveCurve.Preset == StickCurvePreset.Custom;
    public bool IsPresetStickCurve => !IsCustomStickCurve;
    public bool IsLinearStickCurve => ActiveCurve.Preset == StickCurvePreset.Linear;
    public bool IsAdjustableStickCurve => ActiveCurve.Preset is StickCurvePreset.Precision or StickCurvePreset.Responsive;
    public StickCurvePlotState StickCurvePlotState => new(ActiveCurve, selectedCurveKeyPointIndex);
    public string SelectedStickCurveDescription =>
        StickCurveOptions.First(option => option.Preset == ActiveCurve.Preset).Description;

    public string CurveStrengthLabel => ActiveCurve.Preset switch
    {
        StickCurvePreset.Linear => "固定比例",
        StickCurvePreset.Precision => "缓入程度",
        StickCurvePreset.Responsive => "快出程度",
        _ => ""
    };

    public string CurvePresetStrengthText
    {
        get
        {
            double strength = ActiveCurve.Strength;
            return ActiveCurve.Preset switch
            {
                StickCurvePreset.Linear => "1:1 固定",
                StickCurvePreset.Precision => string.Create(CultureInfo.InvariantCulture,
                    $"指数 p = {StickResponseCurve.PrecisionExponent(strength):0.00}"),
                StickCurvePreset.Responsive => string.Create(CultureInfo.InvariantCulture,
                    $"指数 p = {StickResponseCurve.ResponsiveExponent(strength):0.00}"),
                _ => ""
            };
        }
    }

    public string CurveStrengthHint => ActiveCurve.Preset switch
    {
        StickCurvePreset.Linear => "输入与输出始终等比例。若要更细腻或更快的响应，请选择精准或灵敏预设。",
        StickCurvePreset.Precision => "0–100：50 为默认平方缓入；向右更缓，0 为 1:1。",
        StickCurvePreset.Responsive => "0–100：50 为默认平方根快出；向右更快，0 为 1:1。",
        _ => ""
    };

    public string LeftCurveButtonLabel => "左摇杆 · " + CurveShortLabel(leftStickCurve.Preset);
    public string RightCurveButtonLabel => "右摇杆 · " + CurveShortLabel(rightStickCurve.Preset);

    public bool IsEditingLeftCurve
    {
        get => curveEditingSide == StickCurveSide.Left;
        set { if (value) SwitchCurveSide(StickCurveSide.Left); }
    }

    public bool IsEditingRightCurve
    {
        get => curveEditingSide == StickCurveSide.Right;
        set { if (value) SwitchCurveSide(StickCurveSide.Right); }
    }

    public int SelectedCurveKeyPointIndex => selectedCurveKeyPointIndex;

    public string CurveKeyPointCountText
    {
        get
        {
            int count = StickResponseCurve.ParseCustomPoints(ActiveCurve.CustomPoints).Length;
            return $"关键点 {count} / {StickResponseCurve.MaximumCustomPoints} · 含 2 个固定端点";
        }
    }

    public string SelectedCurveKeyPointText
    {
        get
        {
            StickCurvePoint[] points = StickResponseCurve.ParseCustomPoints(ActiveCurve.CustomPoints);
            if (selectedCurveKeyPointIndex > 0 && selectedCurveKeyPointIndex < points.Length - 1)
            {
                StickCurvePoint point = points[selectedCurveKeyPointIndex];
                return string.Create(CultureInfo.InvariantCulture,
                    $"已选内部点 {selectedCurveKeyPointIndex}：输入 {point.Input * 100:0.#}% → 输出 {point.Output * 100:0.#}%");
            }
            return "点击图中内部圆点即可选中并拖动；两个端点固定在 (0%, 0%) 与 (100%, 100%)，不能移动或删除。";
        }
    }

    public ICommand SaveStickDeadzonesCommand { get; private set; } = null!;
    public ICommand ResetStickDeadzonesCommand { get; private set; } = null!;
    public ICommand AddCurveKeyPointCommand { get; private set; } = null!;
    public ICommand RemoveCurveKeyPointCommand { get; private set; } = null!;

    private static string CurveShortLabel(StickCurvePreset preset) => preset switch
    {
        StickCurvePreset.Linear => "线性",
        StickCurvePreset.Precision => "精准",
        StickCurvePreset.Responsive => "灵敏",
        _ => "自定义"
    };

    private void InitializeStickDeadzones()
    {
        StickDeadzoneSettings settings = (userSettings.StickDeadzones ?? new()).Normalize();
        leftStickDeadzone = settings.LeftPercent;
        rightStickDeadzone = settings.RightPercent;
        leftStickAntiDeadzone = settings.LeftAntiDeadzonePercent;
        rightStickAntiDeadzone = settings.RightAntiDeadzonePercent;
        leftStickCurve = settings.LeftStickCurve;
        rightStickCurve = settings.RightStickCurve;
        curveEditingSide = StickCurveSide.Left;
        selectedCurveKeyPointIndex = leftStickCurve.Preset == StickCurvePreset.Custom ? 1 : -1;
        foreach (var slot in pro2Slots) slot.InputSource.SetStickDeadzones(settings);
        SaveStickDeadzonesCommand = new RelayCommand(_ => SaveStickDeadzones());
        ResetStickDeadzonesCommand = new RelayCommand(_ => ResetStickTuning());
        AddCurveKeyPointCommand = new RelayCommand(_ => AddCurveKeyPoint(), _ => CanAddCurveKeyPoint());
        RemoveCurveKeyPointCommand = new RelayCommand(_ => RemoveCurveKeyPoint(), _ => CanRemoveCurveKeyPoint());
    }

    private void MarkStickTuningDirty()
    {
        StickDeadzoneStatus = "未保存";
    }

    private void RefreshCurveValueProperties()
    {
        foreach (string name in new[]
        {
            nameof(SelectedStickCurve), nameof(CurvePresetStrength), nameof(CurvePresetStrengthText),
            nameof(CurveStrengthLabel), nameof(CurveStrengthHint), nameof(IsCustomStickCurve),
            nameof(IsPresetStickCurve), nameof(IsLinearStickCurve), nameof(IsAdjustableStickCurve),
            nameof(SelectedStickCurveDescription), nameof(StickCurvePlotState),
            nameof(SelectedCurveKeyPointIndex), nameof(SelectedCurveKeyPointText), nameof(CurveKeyPointCountText),
            nameof(LeftCurveButtonLabel), nameof(RightCurveButtonLabel), nameof(IsEditingLeftCurve),
            nameof(IsEditingRightCurve)
        })
        {
            OnPropertyChanged(name);
        }
        if (AddCurveKeyPointCommand is RelayCommand add) add.RefreshCanExecute();
        if (RemoveCurveKeyPointCommand is RelayCommand remove) remove.RefreshCanExecute();
    }

    private void SetActiveCurve(StickCurveSettings next)
    {
        next = next.Normalize();
        if (curveEditingSide == StickCurveSide.Left) leftStickCurve = next;
        else rightStickCurve = next;
        StickCurvePoint[] points = StickResponseCurve.ParseCustomPoints(next.CustomPoints);
        if (next.Preset == StickCurvePreset.Custom)
        {
            if (selectedCurveKeyPointIndex < 1 || selectedCurveKeyPointIndex > points.Length - 2)
                selectedCurveKeyPointIndex = 1;
        }
        else
        {
            selectedCurveKeyPointIndex = -1;
        }
        RefreshCurveValueProperties();
        MarkStickTuningDirty();
    }

    private void SwitchCurveSide(StickCurveSide side)
    {
        if (curveEditingSide == side) return;
        curveEditingSide = side;
        selectedCurveKeyPointIndex = ActiveCurve.Preset == StickCurvePreset.Custom ? 1 : -1;
        RefreshCurveValueProperties();
    }

    public void SelectCurveKeyPoint(int index)
    {
        if (!IsCustomStickCurve) return;
        StickCurvePoint[] points = StickResponseCurve.ParseCustomPoints(ActiveCurve.CustomPoints);
        if (index <= 0 || index >= points.Length - 1 || selectedCurveKeyPointIndex == index) return;
        selectedCurveKeyPointIndex = index;
        OnPropertyChanged(nameof(SelectedCurveKeyPointIndex));
        OnPropertyChanged(nameof(SelectedCurveKeyPointText));
        OnPropertyChanged(nameof(StickCurvePlotState));
        if (RemoveCurveKeyPointCommand is RelayCommand remove) remove.RefreshCanExecute();
    }

    /// <summary>Moves one interior custom point in both coordinates. Its input stays
    /// strictly between its neighbors and output stays between their outputs.</summary>
    public void MoveCustomCurveKeyPoint(int index, double input, double output)
    {
        if (!IsCustomStickCurve) return;
        StickCurvePoint[] points = StickResponseCurve.ParseCustomPoints(ActiveCurve.CustomPoints);
        if (index <= 0 || index >= points.Length - 1) return;
        StickCurvePoint previous = points[index - 1];
        StickCurvePoint next = points[index + 1];
        double gap = Math.Min(EditableCurveGap, (next.Input - previous.Input) / 4);
        if (gap <= 0) return;
        double minInput = previous.Input + gap;
        double maxInput = next.Input - gap;
        if (minInput > maxInput) return;
        double x = double.IsFinite(input) ? Math.Round(Math.Clamp(input, minInput, maxInput), 3) : points[index].Input;
        double y = double.IsFinite(output) ? Math.Round(Math.Clamp(output, previous.Output, next.Output), 3) : points[index].Output;
        if (x == points[index].Input && y == points[index].Output) return;
        points[index] = new StickCurvePoint(x, y);
        SetActiveCurve(ActiveCurve with { CustomPoints = StickResponseCurve.FormatCustomPoints(points) });
        OnPropertyChanged(nameof(StickCurvePlotState));
    }

    private static int WidestSegmentIndex(StickCurvePoint[] points)
    {
        int bestIndex = -1;
        double bestGap = EditableCurveGap * 2 - 1e-9;
        for (int index = 0; index < points.Length - 1; index++)
        {
            double gap = points[index + 1].Input - points[index].Input;
            if (gap > bestGap)
            {
                bestGap = gap;
                bestIndex = index;
            }
        }
        return bestIndex;
    }

    public bool CanAddCurveKeyPoint()
    {
        if (!IsCustomStickCurve) return false;
        StickCurvePoint[] points = StickResponseCurve.ParseCustomPoints(ActiveCurve.CustomPoints);
        return points.Length < StickResponseCurve.MaximumCustomPoints && WidestSegmentIndex(points) >= 0;
    }

    public bool CanRemoveCurveKeyPoint()
    {
        if (!IsCustomStickCurve) return false;
        StickCurvePoint[] points = StickResponseCurve.ParseCustomPoints(ActiveCurve.CustomPoints);
        return points.Length > StickResponseCurve.MinimumCustomPoints &&
               selectedCurveKeyPointIndex > 0 &&
               selectedCurveKeyPointIndex < points.Length - 1;
    }

    private void AddCurveKeyPoint()
    {
        if (!CanAddCurveKeyPoint()) return;
        StickCurvePoint[] points = StickResponseCurve.ParseCustomPoints(ActiveCurve.CustomPoints);
        int segment = WidestSegmentIndex(points);
        if (segment < 0) return;
        StickCurvePoint left = points[segment];
        StickCurvePoint right = points[segment + 1];
        var inserted = new StickCurvePoint(
            Math.Round((left.Input + right.Input) / 2, 3),
            Math.Round((left.Output + right.Output) / 2, 3));
        var expanded = new StickCurvePoint[points.Length + 1];
        Array.Copy(points, 0, expanded, 0, segment + 1);
        expanded[segment + 1] = inserted;
        Array.Copy(points, segment + 1, expanded, segment + 2, points.Length - segment - 1);
        selectedCurveKeyPointIndex = segment + 1;
        SetActiveCurve(ActiveCurve with { CustomPoints = StickResponseCurve.FormatCustomPoints(expanded) });
    }

    private void RemoveCurveKeyPoint()
    {
        if (!CanRemoveCurveKeyPoint()) return;
        StickCurvePoint[] points = StickResponseCurve.ParseCustomPoints(ActiveCurve.CustomPoints);
        var reduced = points.Where((_, index) => index != selectedCurveKeyPointIndex).ToArray();
        selectedCurveKeyPointIndex = Math.Min(selectedCurveKeyPointIndex, reduced.Length - 2);
        SetActiveCurve(ActiveCurve with { CustomPoints = StickResponseCurve.FormatCustomPoints(reduced) });
    }

    private void ResetStickTuning()
    {
        StickDeadzoneSettings defaults = new StickDeadzoneSettings().Normalize();
        leftStickDeadzone = defaults.LeftPercent;
        rightStickDeadzone = defaults.RightPercent;
        leftStickAntiDeadzone = defaults.LeftAntiDeadzonePercent;
        rightStickAntiDeadzone = defaults.RightAntiDeadzonePercent;
        leftStickCurve = defaults.LeftStickCurve;
        rightStickCurve = defaults.RightStickCurve;
        curveEditingSide = StickCurveSide.Left;
        selectedCurveKeyPointIndex = -1;
        foreach (string name in new[]
        {
            nameof(LeftStickDeadzone), nameof(RightStickDeadzone),
            nameof(LeftStickAntiDeadzone), nameof(RightStickAntiDeadzone),
            nameof(LeftStickDeadzoneText), nameof(RightStickDeadzoneText),
            nameof(LeftStickAntiDeadzoneText), nameof(RightStickAntiDeadzoneText)
        })
        {
            OnPropertyChanged(name);
        }
        RefreshCurveValueProperties();
        MarkStickTuningDirty();
    }

    private void SaveStickDeadzones()
    {
        StickDeadzoneSettings next = new StickDeadzoneSettings(leftStickDeadzone, rightStickDeadzone)
        {
            LeftAntiDeadzonePercent = leftStickAntiDeadzone,
            RightAntiDeadzonePercent = rightStickAntiDeadzone,
            LeftStickCurve = leftStickCurve,
            RightStickCurve = rightStickCurve
        }.Normalize();
        StickDeadzoneSettings previous = userSettings.StickDeadzones;
        try
        {
            userSettings.StickDeadzones = next;
            if (!previewOnly) userSettings.Save();
        }
        catch (Exception ex)
        {
            userSettings.StickDeadzones = previous;
            StickDeadzoneStatus = "保存失败：" + FirstLine(ex.Message);
            return;
        }

        leftStickCurve = next.LeftStickCurve;
        rightStickCurve = next.RightStickCurve;
        RefreshCurveValueProperties();
        foreach (var slot in pro2Slots)
        {
            slot.InputSource.SetStickDeadzones(next);
            slot.PhysicalInput?.SetDeadzones(next);
        }
        wirelessOutput?.ApplyDeadzones(next);
        StickDeadzoneStatus = "已保存并应用 · 左右独立 · 四种模式共用";
        AppendLog("[STICK_DEADZONE] " + next.Telemetry);
    }
}
