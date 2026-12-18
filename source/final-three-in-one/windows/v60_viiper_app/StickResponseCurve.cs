// Fork addition (2026-12-17, DeepSeek ds1214): anti-deadzone and response curves for both sticks.
// Revised v4.4.3-stick.3: independent left/right curves, adjustable strength
// for precision/responsive presets only (linear is fixed 1:1), and a
// 3–9 point (endpoints included) custom curve.
// Licensed under the repository's Apache-2.0 license; see LICENSE and FORK_NOTICE.md.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Y700Switch2V60Viiper;

/// <summary>Shape of one axis after calibration and the inner deadzone.</summary>
public enum StickCurvePreset
{
    Linear = 0,
    Precision = 1,
    Responsive = 2,
    Custom = 3
}

public enum StickCurveSide
{
    Left = 0,
    Right = 1
}

public sealed record StickCurveOption(StickCurvePreset Preset, string Label, string Description);

/// <summary>One point of a custom response curve; both coordinates are in [0, 1].</summary>
public readonly record struct StickCurvePoint(double Input, double Output);

/// <summary>Per-stick persisted curve settings. Strength is the 0–100 slider
/// for Precision (x² default at 50) and Responsive (√x default at 50); Linear
/// is fixed 1:1 and Custom uses points, so both canonicalize strength to 50.</summary>
public sealed record StickCurveSettings(
    StickCurvePreset Preset = StickCurvePreset.Linear,
    double Strength = StickResponseCurve.DefaultPresetStrength,
    string CustomPoints = StickResponseCurve.DefaultCustomPoints)
{
    public StickCurveSettings Normalize()
    {
        StickCurvePreset preset = StickResponseCurve.NormalizePreset(Preset);
        double strength = preset is StickCurvePreset.Precision or StickCurvePreset.Responsive
            ? StickResponseCurve.NormalizeStrength(Strength)
            : StickResponseCurve.DefaultPresetStrength;
        return new(preset, strength, StickResponseCurve.NormalizeCustomPoints(CustomPoints));
    }
}

/// <summary>
/// Pure math shared by every input path. Coordinates are normalized axis values:
/// negative values use the 2048-step half of the 12-bit range and positive values
/// use the 2047-step half, so 0 is always the exact center and ±1 the endpoint.
/// </summary>
public static class StickResponseCurve
{
    public const int MinimumCustomPoints = 3;
    public const int MaximumCustomPoints = 9;
    public const double MinimumCurveGap = 0.001;
    public const double DefaultPresetStrength = 50;
    public const double MaximumAntiDeadzonePercent = 50;
    // New custom curves start with the two fixed endpoints and one movable center.
    public const string DefaultCustomPoints = "0,0;0.5,0.5;1,1";
    // v4.4.1 stored nine output percentages at fixed input positions.
    public const string LegacyDefaultCustomPoints = "0,12.5,25,37.5,50,62.5,75,87.5,100";

    public static double NormalizeAntiDeadzone(double value) =>
        double.IsFinite(value)
            ? Math.Round(Math.Clamp(value, 0, MaximumAntiDeadzonePercent), 1)
            : 0;

    public static StickCurvePreset NormalizePreset(StickCurvePreset value) =>
        Enum.IsDefined(value) ? value : StickCurvePreset.Linear;

    public static double NormalizeStrength(double value) =>
        double.IsFinite(value)
            ? Math.Round(Math.Clamp(value, 0, 100), 1)
            : DefaultPresetStrength;

    /// <summary>Exponent for the ease-in preset: 1 at strength 0, default 2 at 50, 4 at 100.</summary>
    public static double PrecisionExponent(double strength) =>
        Math.Pow(2, 1 + (NormalizeStrength(strength) - DefaultPresetStrength) / 50);

    /// <summary>Exponent for the fast-out preset: 1 at strength 0, default 0.5 at 50, 0.25 at 100.</summary>
    public static double ResponsiveExponent(double strength) =>
        Math.Pow(2, -NormalizeStrength(strength) / 50);

    /// <summary>
    /// Parses custom points formatted as x,y;x,y;... in normalized [0,1] coordinates.
    /// The first and last points are pinned to (0,0) and (1,1). Interior points are
    /// sorted, spaced strictly by x, and made non-decreasing in y. Missing, malformed
    /// or out-of-range point counts fall back to the neutral three-point line.
    /// </summary>
    public static StickCurvePoint[] ParseCustomPoints(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return ParseDefaultPoints();
        string[] pairTexts = value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (pairTexts.Length < MinimumCustomPoints || pairTexts.Length > MaximumCustomPoints)
            return ParseDefaultPoints();

        var parsed = new StickCurvePoint[pairTexts.Length];
        for (int index = 0; index < pairTexts.Length; index++)
        {
            string[] parts = pairTexts[index].Split(',', StringSplitOptions.TrimEntries);
            if (parts.Length != 2 ||
                !double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double x) ||
                !double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double y) ||
                !double.IsFinite(x) || !double.IsFinite(y))
                return ParseDefaultPoints();
            parsed[index] = new StickCurvePoint(x, y);
        }
        return RepairCustomPoints(parsed);
    }

    public static string NormalizeCustomPoints(string? value) => FormatCustomPoints(ParseCustomPoints(value));

    public static string FormatCustomPoints(IReadOnlyList<StickCurvePoint> points)
    {
        var parts = new string[points.Count];
        for (int index = 0; index < parts.Length; index++)
        {
            parts[index] = FormatCoordinate(points[index].Input) + "," + FormatCoordinate(points[index].Output);
        }
        return string.Join(";", parts);
    }

    /// <summary>Converts v4.4.1's nine fixed-x output percentages to movable points.</summary>
    public static string ConvertLegacyCustomPoints(string? legacyOutputs)
    {
        if (string.IsNullOrWhiteSpace(legacyOutputs)) return DefaultCustomPoints;
        string[] parts = legacyOutputs.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length != 9) return DefaultCustomPoints;
        var outputs = new double[9];
        for (int index = 0; index < outputs.Length; index++)
        {
            if (!double.TryParse(parts[index], NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ||
                !double.IsFinite(value))
                return DefaultCustomPoints;
            outputs[index] = value;
        }
        var points = new StickCurvePoint[9];
        points[0] = new(0, 0);
        double previous = 0;
        for (int index = 1; index < 8; index++)
        {
            previous = Math.Round(Math.Clamp(outputs[index], previous, 100), 1);
            points[index] = new(index / 8d, previous / 100);
        }
        points[8] = new(1, 1);
        return FormatCustomPoints(points);
    }

    /// <summary>Evaluates a preset/custom curve on an input in [0, 1].</summary>
    public static double Evaluate(StickCurvePreset preset, double strength, string? customPoints, double input)
    {
        StickCurvePoint[] parsed = ParseCustomPoints(customPoints);
        return EvaluatePrepared(NormalizePreset(preset), NormalizeStrength(strength), parsed, input);
    }

    /// <summary>Convenience overload using each preset's baseline strength (50).</summary>
    public static double Evaluate(StickCurvePreset preset, string? customPoints, double input) =>
        Evaluate(preset, DefaultPresetStrength, customPoints, input);

    /// <summary>Hot-path overload using already normalized strength and points.</summary>
    internal static double EvaluatePrepared(
        StickCurvePreset preset,
        double strength,
        IReadOnlyList<StickCurvePoint> customPoints,
        double input)
    {
        double x = Math.Clamp(double.IsFinite(input) ? input : 0, 0, 1);
        return NormalizePreset(preset) switch
        {
            StickCurvePreset.Precision => Math.Pow(x, PrecisionExponent(strength)),
            StickCurvePreset.Responsive => Math.Pow(x, ResponsiveExponent(strength)),
            StickCurvePreset.Custom => EvaluateCustom(customPoints, x),
            _ => x
        };
    }

    /// <summary>Piecewise-linear interpolation through 3–9 normalized points.</summary>
    public static double EvaluateCustom(IReadOnlyList<StickCurvePoint> points, double input)
    {
        if (points.Count < MinimumCustomPoints || points.Count > MaximumCustomPoints)
            points = ParseDefaultPoints();
        double x = Math.Clamp(double.IsFinite(input) ? input : 0, 0, 1);
        if (x <= points[0].Input) return Math.Clamp(points[0].Output, 0, 1);
        for (int index = 0; index < points.Count - 1; index++)
        {
            StickCurvePoint left = points[index];
            StickCurvePoint right = points[index + 1];
            if (x > right.Input) continue;
            double span = right.Input - left.Input;
            double fraction = span > 0 ? (x - left.Input) / span : 1;
            double output = left.Output + (right.Output - left.Output) * fraction;
            return Math.Clamp(output, 0, 1);
        }
        return Math.Clamp(points[points.Count - 1].Output, 0, 1);
    }

    private static StickCurvePoint[] ParseDefaultPoints()
    {
        var defaults = new StickCurvePoint[3];
        for (int index = 0; index < defaults.Length; index++)
            defaults[index] = new StickCurvePoint(index / 2d, index / 2d);
        return defaults;
    }

    private static StickCurvePoint[] RepairCustomPoints(StickCurvePoint[] raw)
    {
        int count = raw.Length;
        var result = new StickCurvePoint[count];
        result[0] = new(0, 0);
        result[count - 1] = new(1, 1);
        StickCurvePoint[] interior = raw.Skip(1).Take(count - 2).OrderBy(point => point.Input).ToArray();
        double previousInput = 0;
        double previousOutput = 0;
        for (int index = 0; index < interior.Length; index++)
        {
            int remaining = interior.Length - index;
            double minimumInput = Math.Round(previousInput + MinimumCurveGap, 3);
            double maximumInput = Math.Round(1 - MinimumCurveGap * remaining, 3);
            double input = Math.Round(Math.Clamp(interior[index].Input, minimumInput, maximumInput), 3);
            input = Math.Clamp(input, minimumInput, maximumInput);
            double output = Math.Round(Math.Clamp(interior[index].Output, previousOutput, 1), 3);
            output = Math.Clamp(output, previousOutput, 1);
            result[index + 1] = new(input, output);
            previousInput = input;
            previousOutput = output;
        }
        return result;
    }

    private static string FormatCoordinate(double value) =>
        Math.Round(value, 3).ToString("0.###", CultureInfo.InvariantCulture);
}

/// <summary>
/// Converts only the already calibrated/deadzoned 12-bit axis to its shaped
/// output. Inner deadzone handling remains separate so enabling anti-deadzone
/// can never pull the physical center off 2048.
/// </summary>
public sealed class StickResponseEvaluator
{
    private readonly SideResponse left;
    private readonly SideResponse right;

    private sealed class SideResponse
    {
        public double AntiDeadzone { get; }
        public StickCurvePreset Preset { get; }
        public double Strength { get; }
        public StickCurvePoint[] CustomPoints { get; }
        public bool IsIdentity { get; }

        public SideResponse(double antiPercent, StickCurveSettings curve)
        {
            AntiDeadzone = antiPercent / 100;
            Preset = curve.Preset;
            Strength = curve.Strength;
            CustomPoints = StickResponseCurve.ParseCustomPoints(curve.CustomPoints);
            IsIdentity = AntiDeadzone == 0 &&
                         (Preset == StickCurvePreset.Linear ||
                          (Preset is StickCurvePreset.Precision or StickCurvePreset.Responsive && Strength == 0));
        }
    }

    public bool IsIdentity { get; }

    private StickResponseEvaluator(StickDeadzoneSettings normalized)
    {
        left = new SideResponse(normalized.LeftAntiDeadzonePercent, normalized.LeftStickCurve);
        right = new SideResponse(normalized.RightAntiDeadzonePercent, normalized.RightStickCurve);
        IsIdentity = left.IsIdentity && right.IsIdentity;
    }

    public static StickResponseEvaluator Create(StickDeadzoneSettings settings) =>
        new((settings ?? new()).Normalize());

    /// <summary>Shapes a non-negative normalized magnitude (used for previews/tests).</summary>
    public double EvaluateMagnitude(double magnitude, bool leftSide)
    {
        double clamped = Math.Clamp(double.IsFinite(magnitude) ? magnitude : 0, 0, 1);
        if (clamped == 0) return 0;
        SideResponse side = leftSide ? left : right;
        double expanded = side.AntiDeadzone + (1 - side.AntiDeadzone) * clamped;
        return Math.Clamp(StickResponseCurve.EvaluatePrepared(side.Preset, side.Strength, side.CustomPoints, expanded), 0, 1);
    }

    public ushort ApplyAxis(ushort value, bool leftSide)
    {
        SideResponse side = leftSide ? left : right;
        if (side.IsIdentity) return value;
        int center = GamepadState.AxisCenter;
        int delta = value - center;
        if (delta == 0) return (ushort)center;

        int target = delta > 0 ? GamepadState.AxisMax - center : center;
        double magnitude = Math.Abs(delta) / (double)target;
        int mapped = (int)Math.Round(EvaluateMagnitude(magnitude, leftSide) * target, MidpointRounding.AwayFromZero);
        int output = delta > 0 ? center + mapped : center - mapped;
        return (ushort)Math.Clamp(output, 0, GamepadState.AxisMax);
    }

    public void Apply(GamepadState state)
    {
        if (IsIdentity) return;
        state.Lx = ApplyAxis(state.Lx, leftSide: true);
        state.Ly = ApplyAxis(state.Ly, leftSide: true);
        state.Rx = ApplyAxis(state.Rx, leftSide: false);
        state.Ry = ApplyAxis(state.Ry, leftSide: false);
    }
}
