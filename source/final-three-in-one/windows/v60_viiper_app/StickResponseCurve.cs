// Fork addition (2026-12-17, W4014): anti-deadzone and response curves for both sticks.
// Licensed under the repository's Apache-2.0 license; see LICENSE and FORK_NOTICE.md.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Y700Switch2V60Viiper;

/// <summary>Shape of one axis after calibration and the inner deadzone.</summary>
public enum StickCurvePreset
{
    Linear = 0,
    Precision = 1,
    Responsive = 2,
    Custom = 3
}

public sealed record StickCurveOption(StickCurvePreset Preset, string Label, string Description);

/// <summary>
/// Pure math shared by every input path. Coordinates are normalized axis values:
/// negative values use the 2048-step half of the 12-bit range and positive values
/// use the 2047-step half, so 0 is always the exact center and ±1 the endpoint.
/// </summary>
public static class StickResponseCurve
{
    public const int KnotCount = 9;
    public const double MaximumAntiDeadzonePercent = 50;
    // Nine evenly spaced stops: 0%, 12.5%, ..., 100%. Selecting Custom starts
    // from a straight line; the editable interior stops are 12.5% through 87.5%.
    public const string DefaultCustomPoints =
        "0,12.5,25,37.5,50,62.5,75,87.5,100";

    public static double NormalizeAntiDeadzone(double value) =>
        double.IsFinite(value)
            ? Math.Round(Math.Clamp(value, 0, MaximumAntiDeadzonePercent), 1)
            : 0;

    public static StickCurvePreset NormalizePreset(StickCurvePreset value) =>
        Enum.IsDefined(value) ? value : StickCurvePreset.Linear;

    /// <summary>
    /// Parses a comma-separated list of nine output percentages. Missing,
    /// non-finite or non-monotonic input is repaired into a safe ascending curve.
    /// </summary>
    public static double[] ParseCustomPoints(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return ParseDefault();
        }

        string[] parts = value.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length != KnotCount)
        {
            return ParseDefault();
        }

        var outputs = new double[KnotCount];
        for (int index = 0; index < KnotCount; index++)
        {
            if (!double.TryParse(parts[index], NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ||
                !double.IsFinite(parsed))
            {
                return ParseDefault();
            }
            outputs[index] = parsed;
        }
        return Repair(outputs);
    }

    public static string NormalizeCustomPoints(string? value) => Format(ParseCustomPoints(value));

    public static string Format(IReadOnlyList<double> outputs)
    {
        var parts = new string[outputs.Count];
        for (int index = 0; index < outputs.Count; index++)
        {
            parts[index] = outputs[index].ToString("0.#", CultureInfo.InvariantCulture);
        }
        return string.Join(",", parts);
    }

    /// <summary>Evaluates the selected response curve on an input in [0, 1].</summary>
    public static double Evaluate(StickCurvePreset preset, string? customPoints, double input)
    {
        double clamped = Math.Clamp(double.IsFinite(input) ? input : 0, 0, 1);
        return NormalizePreset(preset) switch
        {
            StickCurvePreset.Precision => clamped * clamped,
            StickCurvePreset.Responsive => Math.Sqrt(clamped),
            StickCurvePreset.Custom => EvaluateCustom(ParseCustomPoints(customPoints), clamped),
            _ => clamped
        };
    }

    /// <summary>Hot-path overload using outputs already normalized by an evaluator.</summary>
    internal static double EvaluatePrepared(StickCurvePreset preset, double[] customOutputs, double input)
    {
        double clamped = Math.Clamp(double.IsFinite(input) ? input : 0, 0, 1);
        return NormalizePreset(preset) switch
        {
            StickCurvePreset.Precision => clamped * clamped,
            StickCurvePreset.Responsive => Math.Sqrt(clamped),
            StickCurvePreset.Custom => EvaluateCustom(customOutputs, clamped),
            _ => clamped
        };
    }

    /// <summary>Piecewise-linear interpolation through the nine custom stops.</summary>
    public static double EvaluateCustom(IReadOnlyList<double> outputs, double input)
    {
        if (outputs.Count != KnotCount)
        {
            outputs = ParseDefault();
        }

        double clamped = Math.Clamp(double.IsFinite(input) ? input : 0, 0, 1);
        double position = clamped * (KnotCount - 1);
        int left = Math.Min((int)Math.Floor(position), KnotCount - 2);
        double fraction = position - left;
        double percentage = outputs[left] + (outputs[left + 1] - outputs[left]) * fraction;
        return Math.Clamp(percentage / 100, 0, 1);
    }

    private static double[] ParseDefault()
    {
        var defaults = new double[KnotCount];
        for (int index = 0; index < KnotCount; index++)
        {
            defaults[index] = index * 100d / (KnotCount - 1);
        }
        return defaults;
    }

    private static double[] Repair(double[] raw)
    {
        var outputs = new double[KnotCount];
        outputs[0] = 0;
        double previous = 0;
        for (int index = 1; index < KnotCount - 1; index++)
        {
            double value = double.IsFinite(raw[index]) ? raw[index] : previous;
            value = Math.Clamp(Math.Round(value, 1), previous, 100);
            outputs[index] = value;
            previous = value;
        }
        outputs[KnotCount - 1] = 100;
        return outputs;
    }
}

/// <summary>
/// Converts only the already calibrated/deadzoned 12-bit axis to its shaped
/// output. The inner deadzone is handled separately so enabling anti-deadzone
/// can never pull the physical center off 2048.
/// </summary>
public sealed class StickResponseEvaluator
{
    private readonly double leftAntiDeadzone;
    private readonly double rightAntiDeadzone;
    private readonly StickCurvePreset preset;
    private readonly double[] customOutputs;

    public bool IsIdentity { get; }

    private StickResponseEvaluator(StickDeadzoneSettings normalized)
    {
        leftAntiDeadzone = normalized.LeftAntiDeadzonePercent / 100;
        rightAntiDeadzone = normalized.RightAntiDeadzonePercent / 100;
        preset = normalized.CurvePreset;
        customOutputs = StickResponseCurve.ParseCustomPoints(normalized.CustomCurvePoints);
        IsIdentity = leftAntiDeadzone == 0 && rightAntiDeadzone == 0 && preset == StickCurvePreset.Linear;
    }

    public static StickResponseEvaluator Create(StickDeadzoneSettings settings) =>
        new((settings ?? new()).Normalize());

    /// <summary>Shapes a non-negative normalized magnitude (used for previews/tests).</summary>
    public double EvaluateMagnitude(double magnitude, bool left)
    {
        double clamped = Math.Clamp(double.IsFinite(magnitude) ? magnitude : 0, 0, 1);
        if (clamped == 0)
        {
            return 0;
        }

        double anti = left ? leftAntiDeadzone : rightAntiDeadzone;
        double expanded = anti + (1 - anti) * clamped;
        return Math.Clamp(StickResponseCurve.EvaluatePrepared(preset, customOutputs, expanded), 0, 1);
    }

    public ushort ApplyAxis(ushort value, bool left)
    {
        if (IsIdentity)
        {
            return value;
        }

        int center = GamepadState.AxisCenter;
        int delta = value - center;
        if (delta == 0)
        {
            return (ushort)center;
        }

        int target = delta > 0 ? GamepadState.AxisMax - center : center;
        double magnitude = Math.Abs(delta) / (double)target;
        double shaped = EvaluateMagnitude(magnitude, left);
        int mapped = (int)Math.Round(shaped * target, MidpointRounding.AwayFromZero);
        int output = delta > 0 ? center + mapped : center - mapped;
        return (ushort)Math.Clamp(output, 0, GamepadState.AxisMax);
    }

    public void Apply(GamepadState state)
    {
        if (IsIdentity)
        {
            return;
        }

        state.Lx = ApplyAxis(state.Lx, left: true);
        state.Ly = ApplyAxis(state.Ly, left: true);
        state.Rx = ApplyAxis(state.Rx, left: false);
        state.Ry = ApplyAxis(state.Ry, left: false);
    }
}
