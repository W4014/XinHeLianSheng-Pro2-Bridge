// Fork modification (2026-12-17, W4014): added independent anti-deadzones and
// a shared response curve (three presets plus a custom curve) to this settings
// record. Existing saved files keep their old deadzone values and behavior.
using System;
using System.Globalization;

namespace Y700Switch2V60Viiper;

/// <summary>Independent inner deadzones, anti-deadzones and a shared response
/// curve, applied after calibration and before virtual packet mapping. Raw
/// reports, physical calibration and IMU samples are not changed.</summary>
public sealed record StickDeadzoneSettings(double LeftPercent = 4, double RightPercent = 4)
{
    public double LeftAntiDeadzonePercent { get; init; }
    public double RightAntiDeadzonePercent { get; init; }
    public StickCurvePreset CurvePreset { get; init; } = StickCurvePreset.Linear;
    public string CustomCurvePoints { get; init; } = StickResponseCurve.DefaultCustomPoints;

    public static double Normalize(double value) => double.IsFinite(value) ? Math.Clamp(Math.Round(value, 1), 0, 20) : 4;
    public static double NormalizeAntiDeadzone(double value) => StickResponseCurve.NormalizeAntiDeadzone(value);

    public StickDeadzoneSettings Normalize() => this with
    {
        LeftPercent = Normalize(LeftPercent),
        RightPercent = Normalize(RightPercent),
        LeftAntiDeadzonePercent = NormalizeAntiDeadzone(LeftAntiDeadzonePercent),
        RightAntiDeadzonePercent = NormalizeAntiDeadzone(RightAntiDeadzonePercent),
        CurvePreset = StickResponseCurve.NormalizePreset(CurvePreset),
        CustomCurvePoints = StickResponseCurve.NormalizeCustomPoints(CustomCurvePoints)
    };

    public bool IsIdentityResponse =>
        LeftAntiDeadzonePercent == 0 &&
        RightAntiDeadzonePercent == 0 &&
        CurvePreset == StickCurvePreset.Linear;

    public string Telemetry
    {
        get
        {
            StickDeadzoneSettings normalized = Normalize();
            string preset = normalized.CurvePreset.ToString().ToLowerInvariant();
            return string.Format(
                CultureInfo.InvariantCulture,
                "left_percent={0:F1} right_percent={1:F1} left_anti_percent={2:F1} right_anti_percent={3:F1} " +
                "curve={4} custom_curve={5} scope=all_output_modes raw_reports_unchanged=true",
                normalized.LeftPercent,
                normalized.RightPercent,
                normalized.LeftAntiDeadzonePercent,
                normalized.RightAntiDeadzonePercent,
                preset,
                normalized.CustomCurvePoints);
        }
    }
}
