// Fork modification (2026-12-17, DeepSeek ds1214): independent anti-deadzones and separate
// left/right response curves. Revised v4.4.3-stick.3: each curve has its own
// adjustable precision/responsive strength or variable 3–9 point custom curve
// (linear is fixed 1:1); v4.4.1 settings
// migrate by applying the former shared curve to both sticks.
using System;
using System.Globalization;
using System.Text.Json.Serialization;

namespace Y700Switch2V60Viiper;

/// <summary>Independent inner deadzones, anti-deadzones and per-stick response
/// curves, applied after calibration and before virtual packet mapping. Raw
/// reports, physical calibration and IMU samples are not changed.</summary>
public sealed record StickDeadzoneSettings(double LeftPercent = 4, double RightPercent = 4)
{
    public double LeftAntiDeadzonePercent { get; init; }
    public double RightAntiDeadzonePercent { get; init; }
    public StickCurveSettings LeftStickCurve { get; init; } = new();
    public StickCurveSettings RightStickCurve { get; init; } = new();

    // Legacy v4.4.1 fields. They are read for migration and omitted again after
    // Normalize() so newly saved files contain only the two independent curves.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public StickCurvePreset? CurvePreset { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public string? CustomCurvePoints { get; init; }

    public static double Normalize(double value) => double.IsFinite(value) ? Math.Clamp(Math.Round(value, 1), 0, 20) : 4;
    public static double NormalizeAntiDeadzone(double value) => StickResponseCurve.NormalizeAntiDeadzone(value);

    public StickDeadzoneSettings Normalize()
    {
        StickCurveSettings left = (LeftStickCurve ?? new()).Normalize();
        StickCurveSettings right = (RightStickCurve ?? new()).Normalize();
        var pristine = new StickCurveSettings();
        bool legacyPresent = CurvePreset.HasValue || CustomCurvePoints is not null;
        if (legacyPresent && (LeftStickCurve ?? pristine) == pristine && (RightStickCurve ?? pristine) == pristine)
        {
            StickCurvePreset legacyPreset = StickResponseCurve.NormalizePreset(CurvePreset ?? StickCurvePreset.Linear);
            string legacyPoints = legacyPreset == StickCurvePreset.Custom
                ? StickResponseCurve.ConvertLegacyCustomPoints(CustomCurvePoints)
                : StickResponseCurve.DefaultCustomPoints;
            var migrated = new StickCurveSettings(legacyPreset, StickResponseCurve.DefaultPresetStrength, legacyPoints).Normalize();
            left = migrated;
            right = migrated;
        }
        return this with
        {
            LeftPercent = Normalize(LeftPercent),
            RightPercent = Normalize(RightPercent),
            LeftAntiDeadzonePercent = NormalizeAntiDeadzone(LeftAntiDeadzonePercent),
            RightAntiDeadzonePercent = NormalizeAntiDeadzone(RightAntiDeadzonePercent),
            LeftStickCurve = left,
            RightStickCurve = right,
            CurvePreset = null,
            CustomCurvePoints = null
        };
    }

    public bool IsIdentityResponse
    {
        get
        {
            StickDeadzoneSettings normalized = Normalize();
            return normalized.LeftAntiDeadzonePercent == 0 &&
                   normalized.RightAntiDeadzonePercent == 0 &&
                   IsBaseline(normalized.LeftStickCurve) &&
                   IsBaseline(normalized.RightStickCurve);
        }
    }

    private static bool IsBaseline(StickCurveSettings curve) =>
        curve.Preset == StickCurvePreset.Linear;

    public string Telemetry
    {
        get
        {
            StickDeadzoneSettings normalized = Normalize();
            return string.Format(
                CultureInfo.InvariantCulture,
                "left_percent={0:F1} right_percent={1:F1} left_anti_percent={2:F1} right_anti_percent={3:F1} " +
                "left_curve_preset={4} left_curve_strength={5:F1} left_custom_points={6} " +
                "right_curve_preset={7} right_curve_strength={8:F1} right_custom_points={9} " +
                "scope=all_output_modes raw_reports_unchanged=true",
                normalized.LeftPercent,
                normalized.RightPercent,
                normalized.LeftAntiDeadzonePercent,
                normalized.RightAntiDeadzonePercent,
                normalized.LeftStickCurve.Preset.ToString().ToLowerInvariant(),
                normalized.LeftStickCurve.Strength,
                normalized.LeftStickCurve.CustomPoints,
                normalized.RightStickCurve.Preset.ToString().ToLowerInvariant(),
                normalized.RightStickCurve.Strength,
                normalized.RightStickCurve.CustomPoints);
        }
    }
}
