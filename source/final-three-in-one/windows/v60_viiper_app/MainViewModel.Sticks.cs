// Fork modification (2026-12-17, W4014): host the new anti-deadzone controls,
// curve preset selector, custom curve drafts and the shared save/reset flow.
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows.Input;

namespace Y700Switch2V60Viiper;

/// <summary>Immutable state consumed by the rendered curve preview.</summary>
public sealed record StickCurvePlotState(StickCurvePreset Preset, string CustomPoints);

/// <summary>Editable output stop for the shared custom curve.</summary>
public sealed class StickCurveKnotEditor : INotifyPropertyChanged
{
    private readonly Action<int, double> update;
    private double outputPercent;

    public int KnotIndex { get; }
    public double InputPercent { get; }
    public string InputLabel => InputPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%";
    public string OutputLabel => outputPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%";
    public string AccessibleName => $"输入 {InputLabel} 时的自定义曲线输出";

    public double OutputPercent
    {
        get => outputPercent;
        set => update(KnotIndex, value);
    }

    internal StickCurveKnotEditor(int knotIndex, double inputPercent, double outputPercent, Action<int, double> update)
    {
        KnotIndex = knotIndex;
        InputPercent = inputPercent;
        this.outputPercent = outputPercent;
        this.update = update;
    }

    internal void Sync(double value)
    {
        value = Math.Round(Math.Clamp(value, 0, 100), 1);
        if (outputPercent == value) return;
        outputPercent = value;
        PropertyChanged?.Invoke(this, new(nameof(OutputPercent)));
        PropertyChanged?.Invoke(this, new(nameof(OutputLabel)));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed partial class MainViewModel
{
    private double leftStickDeadzone, rightStickDeadzone;
    private double leftStickAntiDeadzone, rightStickAntiDeadzone;
    private StickCurvePreset selectedStickCurve = StickCurvePreset.Linear;
    private string customStickCurve = StickResponseCurve.DefaultCustomPoints;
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

    public string LeftStickDeadzoneText => leftStickDeadzone.ToString("0.0") + "%";
    public string RightStickDeadzoneText => rightStickDeadzone.ToString("0.0") + "%";
    public string LeftStickAntiDeadzoneText => leftStickAntiDeadzone.ToString("0.0") + "%";
    public string RightStickAntiDeadzoneText => rightStickAntiDeadzone.ToString("0.0") + "%";
    public string StickDeadzoneStatus
    {
        get => stickDeadzoneStatus;
        private set { stickDeadzoneStatus = value; OnPropertyChanged(); }
    }

    public IReadOnlyList<StickCurveOption> StickCurveOptions { get; } =
    [
        new(StickCurvePreset.Linear, "线性 · 1:1", "输入与输出等比例，不改变原始手感。"),
        new(StickCurvePreset.Precision, "精准 · 缓入", "近中心输出更细腻，便于微调；过半行程后逐渐追平线性。"),
        new(StickCurvePreset.Responsive, "灵敏 · 快出", "小幅度输入更快响应，转向更轻快；行程末段趋于线性。"),
        new(StickCurvePreset.Custom, "自定义曲线", "拖动曲线节点，或调整下方各输入位置的输出；控制点始终单调递增。")
    ];

    public StickCurvePreset SelectedStickCurve
    {
        get => selectedStickCurve;
        set
        {
            StickCurvePreset next = StickResponseCurve.NormalizePreset(value);
            if (selectedStickCurve == next) return;
            selectedStickCurve = next;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsCustomStickCurve));
            OnPropertyChanged(nameof(SelectedStickCurveDescription));
            OnPropertyChanged(nameof(StickCurvePlotState));
            MarkStickTuningDirty();
        }
    }

    public bool IsCustomStickCurve => selectedStickCurve == StickCurvePreset.Custom;
    public string SelectedStickCurveDescription =>
        StickCurveOptions.First(option => option.Preset == selectedStickCurve).Description;
    public StickCurvePlotState StickCurvePlotState => new(selectedStickCurve, customStickCurve);
    public ObservableCollection<StickCurveKnotEditor> StickCurveKnots { get; } = new();

    public ICommand SaveStickDeadzonesCommand { get; private set; } = null!;
    public ICommand ResetStickDeadzonesCommand { get; private set; } = null!;

    private void InitializeStickDeadzones()
    {
        StickDeadzoneSettings settings = (userSettings.StickDeadzones ?? new()).Normalize();
        leftStickDeadzone = settings.LeftPercent;
        rightStickDeadzone = settings.RightPercent;
        leftStickAntiDeadzone = settings.LeftAntiDeadzonePercent;
        rightStickAntiDeadzone = settings.RightAntiDeadzonePercent;
        selectedStickCurve = settings.CurvePreset;
        customStickCurve = settings.CustomCurvePoints;
        StickCurveKnots.Clear();
        double[] outputs = StickResponseCurve.ParseCustomPoints(customStickCurve);
        for (int index = 1; index < StickResponseCurve.KnotCount - 1; index++)
        {
            double inputPercent = index * 100d / (StickResponseCurve.KnotCount - 1);
            StickCurveKnots.Add(new StickCurveKnotEditor(
                index, inputPercent, outputs[index], UpdateCustomCurveKnot));
        }
        foreach (var slot in pro2Slots) slot.InputSource.SetStickDeadzones(settings);
        SaveStickDeadzonesCommand = new RelayCommand(_ => SaveStickDeadzones());
        ResetStickDeadzonesCommand = new RelayCommand(_ => ResetStickTuning());
    }

    private void MarkStickTuningDirty()
    {
        StickDeadzoneStatus = "未保存";
    }

    /// <summary>
    /// Updates one interior stop of the shared custom curve (indices 1..7).
    /// A stop is clamped between its neighbors so the curve can never fold back.
    /// </summary>
    public void UpdateCustomCurveKnot(int knotIndex, double outputPercent)
    {
        if (knotIndex <= 0 || knotIndex >= StickResponseCurve.KnotCount - 1) return;
        double[] outputs = StickResponseCurve.ParseCustomPoints(customStickCurve);
        double value = double.IsFinite(outputPercent)
            ? Math.Round(Math.Clamp(outputPercent, outputs[knotIndex - 1], outputs[knotIndex + 1]), 1)
            : outputs[knotIndex];
        if (value == outputs[knotIndex]) return;
        outputs[knotIndex] = value;
        customStickCurve = StickResponseCurve.Format(outputs);
        SyncCustomCurveEditors();
        OnPropertyChanged(nameof(StickCurvePlotState));
        MarkStickTuningDirty();
    }

    private void SyncCustomCurveEditors()
    {
        double[] outputs = StickResponseCurve.ParseCustomPoints(customStickCurve);
        foreach (StickCurveKnotEditor editor in StickCurveKnots)
        {
            editor.Sync(outputs[editor.KnotIndex]);
        }
    }

    private void ResetStickTuning()
    {
        StickDeadzoneSettings defaults = new StickDeadzoneSettings().Normalize();
        leftStickDeadzone = defaults.LeftPercent;
        rightStickDeadzone = defaults.RightPercent;
        leftStickAntiDeadzone = defaults.LeftAntiDeadzonePercent;
        rightStickAntiDeadzone = defaults.RightAntiDeadzonePercent;
        selectedStickCurve = defaults.CurvePreset;
        customStickCurve = defaults.CustomCurvePoints;
        SyncCustomCurveEditors();
        foreach (string name in new[]
        {
            nameof(LeftStickDeadzone), nameof(RightStickDeadzone),
            nameof(LeftStickAntiDeadzone), nameof(RightStickAntiDeadzone),
            nameof(LeftStickDeadzoneText), nameof(RightStickDeadzoneText),
            nameof(LeftStickAntiDeadzoneText), nameof(RightStickAntiDeadzoneText),
            nameof(SelectedStickCurve), nameof(IsCustomStickCurve),
            nameof(SelectedStickCurveDescription), nameof(StickCurvePlotState)
        })
        {
            OnPropertyChanged(name);
        }
        MarkStickTuningDirty();
    }

    private void SaveStickDeadzones()
    {
        StickDeadzoneSettings next = new StickDeadzoneSettings(leftStickDeadzone, rightStickDeadzone)
        {
            LeftAntiDeadzonePercent = leftStickAntiDeadzone,
            RightAntiDeadzonePercent = rightStickAntiDeadzone,
            CurvePreset = selectedStickCurve,
            CustomCurvePoints = customStickCurve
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

        customStickCurve = next.CustomCurvePoints;
        SyncCustomCurveEditors();
        OnPropertyChanged(nameof(StickCurvePlotState));
        foreach (var slot in pro2Slots)
        {
            slot.InputSource.SetStickDeadzones(next);
            slot.PhysicalInput?.SetDeadzones(next);
        }
        wirelessOutput?.ApplyDeadzones(next);
        StickDeadzoneStatus = "已保存并应用 · 四种模式共用";
        AppendLog("[STICK_DEADZONE] " + next.Telemetry);
    }
}
