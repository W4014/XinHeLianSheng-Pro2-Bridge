// Fork addition (2026-12-17, DeepSeek ds1214): offline coverage for anti-deadzone and
// per-stick response curves. Revised v4.4.3-stick.3 for standalone tuning,
// fixed 1:1 linear, adjustable precision/responsive strength, 3–9 draggable
// custom points, v4.4.1 migration and split curves.
// Licensed under the repository's Apache-2.0 license.
using System.Buffers.Binary;
using System.Globalization;
using System.Text.Json;
using Y700Switch2V60Viiper;

internal static class StickResponseRegressionTests
{
    public static void Run(Action<bool, string> check)
    {
        CheckCurveMath(check);
        CheckCustomPoints(check);
        CheckSettingsAndPersistence(check);
        CheckEvaluator(check);
        CheckPro2Parser(check);
        CheckPro1PhysicalPath(check);
        CheckKeyPointEditingModel(check);
    }

    private static void CheckCurveMath(Action<bool, string> check)
    {
        var presets = Enum.GetValues<StickCurvePreset>();
        check(presets.Length == 4 &&
              presets.Contains(StickCurvePreset.Linear) &&
              presets.Contains(StickCurvePreset.Precision) &&
              presets.Contains(StickCurvePreset.Responsive) &&
              presets.Contains(StickCurvePreset.Custom),
            "stick tuning offers three common presets plus custom");
        check(new StickCurveSettings().Normalize() == new StickCurveSettings(StickCurvePreset.Linear, 50, "0,0;0.5,0.5;1,1"),
            "new per-stick curve defaults to fixed 1:1 linear");
        foreach (StickCurvePreset preset in presets)
        foreach (double strength in new[] { 0d, 25d, 50d, 75d, 100d })
        {
            string label = preset + "@" + strength;
            check(Math.Abs(StickResponseCurve.Evaluate(preset, strength, null, 0)) < 1e-12 &&
                  Math.Abs(StickResponseCurve.Evaluate(preset, strength, null, 1) - 1) < 1e-12,
                "response curve preserves both endpoints " + label);
            double previous = -1;
            for (int step = 0; step <= 100; step++)
            {
                double input = step / 100d;
                double output = StickResponseCurve.Evaluate(preset, strength, null, input);
                check(output >= previous - 1e-12 && output is >= 0 and <= 1,
                    "response curve is monotonic and bounded " + label);
                previous = output;
            }
        }

        check(StickResponseCurve.PrecisionExponent(0) == 1 &&
              StickResponseCurve.PrecisionExponent(50) == 2 &&
              StickResponseCurve.PrecisionExponent(100) == 4,
            "precision strength spans linear to x^4 with x^2 at default");
        check(StickResponseCurve.ResponsiveExponent(0) == 1 &&
              Math.Abs(StickResponseCurve.ResponsiveExponent(50) - .5) < 1e-12 &&
              Math.Abs(StickResponseCurve.ResponsiveExponent(100) - .25) < 1e-12,
            "responsive strength spans linear to fourth-root with square root at default");

        foreach (double strength in new[] { 0d, 25d, 50d, 75d, 100d, double.NaN })
        {
            for (int step = 0; step <= 20; step++)
            {
                double input = step / 20d;
                check(Math.Abs(StickResponseCurve.Evaluate(StickCurvePreset.Linear, strength, null, input) - input) < 1e-12,
                    "linear preset is always fixed 1:1 regardless of stored strength " + strength + "@" + input);
            }
        }
        check(new StickCurveSettings(StickCurvePreset.Linear, 83).Normalize() == new StickCurveSettings() &&
              new StickCurveSettings(StickCurvePreset.Custom, 77).Normalize().Strength == 50 &&
              new StickCurveSettings(StickCurvePreset.Precision, 77).Normalize().Strength == 77,
            "linear and custom canonicalize unused strength to 50; precision keeps its slider strength");
        check(Math.Abs(StickResponseCurve.Evaluate(StickCurvePreset.Precision, 50, null, .5) - .25) < 1e-12,
            "precision at default strength is x squared");
        check(Math.Abs(StickResponseCurve.Evaluate(StickCurvePreset.Responsive, 50, null, .5) - Math.Sqrt(.5)) < 1e-12,
            "responsive at default strength is square root");

        double precision0 = StickResponseCurve.Evaluate(StickCurvePreset.Precision, 0, null, .5);
        double precision50 = StickResponseCurve.Evaluate(StickCurvePreset.Precision, 50, null, .5);
        double precision100 = StickResponseCurve.Evaluate(StickCurvePreset.Precision, 100, null, .5);
        check(Math.Abs(precision0 - .5) < 1e-12 && Math.Abs(precision50 - .25) < 1e-12 && Math.Abs(precision100 - .0625) < 1e-12,
            "moving precision strength right deepens ease-in around center");
        double responsive0 = StickResponseCurve.Evaluate(StickCurvePreset.Responsive, 0, null, .5);
        double responsive50 = StickResponseCurve.Evaluate(StickCurvePreset.Responsive, 50, null, .5);
        double responsive100 = StickResponseCurve.Evaluate(StickCurvePreset.Responsive, 100, null, .5);
        check(Math.Abs(responsive0 - .5) < 1e-12 &&
              Math.Abs(responsive50 - Math.Sqrt(.5)) < 1e-12 &&
              Math.Abs(responsive100 - Math.Pow(.5, .25)) < 1e-12 &&
              responsive100 > responsive50 && responsive50 > responsive0,
            "moving responsive strength right accelerates small-input output");
        for (double input = .05; input < 1; input += .05)
        {
            double precision = StickResponseCurve.Evaluate(StickCurvePreset.Precision, 50, null, input);
            double responsive = StickResponseCurve.Evaluate(StickCurvePreset.Responsive, 50, null, input);
            check(precision < input && input < responsive, "default preset ordering matches their labels " + input);
        }
        check(StickResponseCurve.NormalizeStrength(double.NaN) == 50 &&
              StickResponseCurve.NormalizeStrength(-1) == 0 &&
              StickResponseCurve.NormalizeStrength(100.06) == 100 &&
              StickResponseCurve.NormalizeStrength(72.34) == 72.3,
            "curve strength normalization is bounded and deterministic");
    }

    private static void CheckCustomPoints(Action<bool, string> check)
    {
        StickCurvePoint[] defaults = StickResponseCurve.ParseCustomPoints(StickResponseCurve.DefaultCustomPoints);
        check(defaults.Length == 3 &&
              defaults[0] == new StickCurvePoint(0, 0) &&
              defaults[1] == new StickCurvePoint(.5, .5) &&
              defaults[2] == new StickCurvePoint(1, 1),
            "custom curve starts with three points including both fixed endpoints");
        const string custom = "0,0;0.2,0.1;0.6,0.5;1,1";
        StickCurvePoint[] parsed = StickResponseCurve.ParseCustomPoints(custom);
        check(parsed.Length == 4 && parsed[1] == new StickCurvePoint(.2, .1) && parsed[2] == new StickCurvePoint(.6, .5),
            "custom curve parses variable x/y points in normalized coordinates");
        check(Math.Abs(StickResponseCurve.EvaluateCustom(parsed, .2) - .1) < 1e-12 &&
              Math.Abs(StickResponseCurve.EvaluateCustom(parsed, .4) - .3) < 1e-12 &&
              Math.Abs(StickResponseCurve.EvaluateCustom(parsed, .8) - .75) < 1e-12,
            "custom curve interpolates piecewise-linearly between unevenly spaced points");

        string nine = "0,0;0.08,0.03;0.2,0.1;0.31,0.18;0.48,0.33;0.63,0.55;0.76,0.74;0.9,0.92;1,1";
        check(StickResponseCurve.ParseCustomPoints(nine).Length == 9 &&
              StickResponseCurve.NormalizeCustomPoints(nine) == nine,
            "custom curves allow up to nine well-ordered points");
        check(StickResponseCurve.NormalizeCustomPoints("0,0;1,1") == StickResponseCurve.DefaultCustomPoints,
            "fewer than three points falls back to neutral three-point line");
        const string ten = "0,0;0.1,0.1;0.2,0.2;0.3,0.3;0.4,0.4;0.5,0.5;0.6,0.6;0.7,0.7;0.8,0.8;1,1";
        check(StickResponseCurve.NormalizeCustomPoints(ten) == StickResponseCurve.DefaultCustomPoints,
            "more than nine points falls back to neutral three-point line");
        check(StickResponseCurve.NormalizeCustomPoints("not a curve") == StickResponseCurve.DefaultCustomPoints &&
              StickResponseCurve.NormalizeCustomPoints("0,0;0.5,NaN;1,1") == StickResponseCurve.DefaultCustomPoints,
            "malformed custom curves fall back to the documented default");

        const string messy = "0.99,0.99;0.8,0.9;0.2,0.8;0.2,0.1;0.01,0.01";
        StickCurvePoint[] repaired = StickResponseCurve.ParseCustomPoints(messy);
        check(repaired.Length == 5 &&
              repaired[0] == new StickCurvePoint(0, 0) &&
              repaired[^1] == new StickCurvePoint(1, 1),
            "custom endpoints are pinned to (0,0) and (1,1)");
        for (int index = 0; index < repaired.Length; index++)
        {
            check(repaired[index].Input is >= 0 and <= 1 && repaired[index].Output is >= 0 and <= 1,
                "repaired custom point stays normalized " + index);
            if (index > 0)
            {
                check(repaired[index].Input > repaired[index - 1].Input,
                    "repaired custom inputs are strictly increasing " + index);
                check(repaired[index].Output >= repaired[index - 1].Output,
                    "repaired custom outputs are non-decreasing " + index);
            }
        }
        check(repaired[1].Input > 0 && repaired[2].Input > repaired[1].Input && repaired[2].Output == repaired[1].Output,
            "duplicate inputs are separated and a backwards output is clamped without folding the curve");
        double previous = -1;
        for (int step = 0; step <= 100; step++)
        {
            double value = StickResponseCurve.Evaluate(StickCurvePreset.Custom, 50, nine, step / 100d);
            check(value >= previous - 1e-12, "nine-point custom curve evaluation is monotonic");
            previous = value;
        }

        string legacy = StickResponseCurve.ConvertLegacyCustomPoints("0,5,15,28,42,60,78,92,100");
        StickCurvePoint[] migrated = StickResponseCurve.ParseCustomPoints(legacy);
        check(migrated.Length == 9 &&
              migrated[4] == new StickCurvePoint(.5, .42) &&
              Math.Abs(StickResponseCurve.EvaluateCustom(migrated, .4375) - .35) < 1e-12,
            "v4.4.1 nine output stops migrate to equivalent movable points");
    }

    private static void CheckSettingsAndPersistence(Action<bool, string> check)
    {
        StickDeadzoneSettings legacyUpstream = JsonSerializer.Deserialize<StickDeadzoneSettings>(
            "{\"LeftPercent\":0,\"RightPercent\":1.5}")!;
        check(legacyUpstream == new StickDeadzoneSettings(0, 1.5) &&
              legacyUpstream.LeftAntiDeadzonePercent == 0 && legacyUpstream.RightAntiDeadzonePercent == 0 &&
              legacyUpstream.LeftStickCurve == new StickCurveSettings() &&
              legacyUpstream.RightStickCurve == new StickCurveSettings(),
            "upstream settings JSON gains neutral anti-deadzone and independent linear curves");
        StickDeadzoneSettings normalizedLegacy = legacyUpstream.Normalize();
        check(normalizedLegacy.LeftPercent == 0 && normalizedLegacy.RightPercent == 1.5 &&
              normalizedLegacy == legacyUpstream && normalizedLegacy.CurvePreset == null &&
              normalizedLegacy.CustomCurvePoints == null,
            "normalizing upstream settings preserves old deadzones and leaves no legacy curve fields");
        check(JsonSerializer.Deserialize<V60UserSettings>("{}")!.StickDeadzones == new StickDeadzoneSettings(4, 4),
            "new installs retain upstream four-percent deadzone and neutral curves");

        const string oldSharedCustom = "{\"LeftPercent\":0,\"RightPercent\":1.5,\"LeftAntiDeadzonePercent\":20," +
            "\"RightAntiDeadzonePercent\":8.5,\"CurvePreset\":3," +
            "\"CustomCurvePoints\":\"0,5,15,28,42,60,78,92,100\"}";
        StickDeadzoneSettings oldCustom = JsonSerializer.Deserialize<StickDeadzoneSettings>(oldSharedCustom)!.Normalize();
        check(oldCustom.LeftStickCurve.Preset == StickCurvePreset.Custom &&
              oldCustom.RightStickCurve.Preset == StickCurvePreset.Custom &&
              oldCustom.LeftStickCurve == oldCustom.RightStickCurve &&
              oldCustom.LeftStickCurve.Strength == 50 &&
              Math.Abs(StickResponseCurve.Evaluate(oldCustom.LeftStickCurve.Preset, oldCustom.LeftStickCurve.Strength,
                  oldCustom.LeftStickCurve.CustomPoints, .4375) - .35) < 1e-12 &&
              oldCustom.LeftAntiDeadzonePercent == 20 && oldCustom.RightAntiDeadzonePercent == 8.5,
            "v4.4.1 shared custom curve and anti-deadzones migrate to both independent sticks");
        StickDeadzoneSettings oldSharedResponsive = JsonSerializer.Deserialize<StickDeadzoneSettings>(
            "{\"CurvePreset\":2,\"CustomCurvePoints\":\"0,12.5,25,37.5,50,62.5,75,87.5,100\"}")!.Normalize();
        check(oldSharedResponsive.LeftStickCurve == new StickCurveSettings(StickCurvePreset.Responsive, 50) &&
              oldSharedResponsive.RightStickCurve == new StickCurveSettings(StickCurvePreset.Responsive, 50),
            "v4.4.1 shared preset migrates with its default x² or square-root shape");

        const string shaped = "0,0;0.2,0.08;0.45,0.3;0.72,0.78;1,1";
        StickDeadzoneSettings tuned = new StickDeadzoneSettings(1.5, 2.5)
        {
            LeftAntiDeadzonePercent = 12.5,
            RightAntiDeadzonePercent = 7.5,
            LeftStickCurve = new StickCurveSettings(StickCurvePreset.Precision, 75),
            RightStickCurve = new StickCurveSettings(StickCurvePreset.Custom, 100, shaped)
        }.Normalize();
        string json = JsonSerializer.Serialize(tuned);
        StickDeadzoneSettings roundTripped = JsonSerializer.Deserialize<StickDeadzoneSettings>(json)!.Normalize();
        check(roundTripped == tuned &&
              tuned.LeftStickCurve.Preset == StickCurvePreset.Precision && tuned.LeftStickCurve.Strength == 75 &&
              tuned.RightStickCurve.Preset == StickCurvePreset.Custom && tuned.RightStickCurve.CustomPoints == shaped &&
              tuned.LeftStickCurve.Preset != tuned.RightStickCurve.Preset,
            "inner deadzone, anti-deadzones and two independent curves survive JSON round-trip");
        check(!json.Contains("\"CurvePreset\"", StringComparison.Ordinal) &&
              !json.Contains("\"CustomCurvePoints\"", StringComparison.Ordinal) &&
              json.Contains("\"LeftStickCurve\"", StringComparison.Ordinal) &&
              json.Contains("\"RightStickCurve\"", StringComparison.Ordinal),
            "newly saved JSON contains per-stick curves and omits migrated legacy fields");
        check(!tuned.IsIdentityResponse && new StickDeadzoneSettings().IsIdentityResponse,
            "neutral tuning is an exact no-op while tuned output is active");
        check(tuned.Telemetry.Contains("left_curve_preset=precision") &&
              tuned.Telemetry.Contains("left_curve_strength=75.0") &&
              tuned.Telemetry.Contains("right_curve_preset=custom") &&
              tuned.Telemetry.Contains("right_custom_points=" + shaped) &&
              tuned.Telemetry.Contains("raw_reports_unchanged=true"),
            "telemetry records both independent curve states without changing raw data");

        StickDeadzoneSettings normalized = new StickDeadzoneSettings(double.NaN, 99)
        {
            LeftAntiDeadzonePercent = double.NaN,
            RightAntiDeadzonePercent = 999,
            CurvePreset = (StickCurvePreset)999,
            CustomCurvePoints = "bad"
        }.Normalize();
        check(normalized == new StickDeadzoneSettings(4, 20)
        {
            LeftAntiDeadzonePercent = 0,
            RightAntiDeadzonePercent = 50
        }, "invalid tuning values are safely normalized");
        check(StickDeadzoneSettings.NormalizeAntiDeadzone(-5) == 0 &&
              StickDeadzoneSettings.NormalizeAntiDeadzone(50.1) == 50 &&
              StickDeadzoneSettings.NormalizeAntiDeadzone(double.PositiveInfinity) == 0 &&
              StickDeadzoneSettings.NormalizeAntiDeadzone(12.345) == 12.3,
            "anti-deadzone bounds and rounding are deterministic");
    }

    private static void CheckEvaluator(Action<bool, string> check)
    {
        var identity = StickResponseEvaluator.Create(new StickDeadzoneSettings(0, 0));
        check(identity.IsIdentity, "fixed 1:1 linear curves with zero anti-deadzone bypass shaping");
        for (int raw = 0; raw <= 4095; raw += 37)
        {
            check(identity.ApplyAxis((ushort)raw, leftSide: true) == raw &&
                  identity.ApplyAxis((ushort)raw, leftSide: false) == raw,
                "identity response is bit-exact " + raw);
        }
        var zeroStrength = StickResponseEvaluator.Create(new StickDeadzoneSettings(0, 0)
        {
            LeftStickCurve = new StickCurveSettings(StickCurvePreset.Precision, 0),
            RightStickCurve = new StickCurveSettings(StickCurvePreset.Responsive, 0)
        });
        check(zeroStrength.IsIdentity, "both curved presets reach exact identity at strength zero");

        var independent = StickResponseEvaluator.Create(new StickDeadzoneSettings(0, 0)
        {
            LeftStickCurve = new StickCurveSettings(StickCurvePreset.Precision, 100),
            RightStickCurve = new StickCurveSettings(StickCurvePreset.Responsive, 100)
        });
        ushort linearMid = identity.ApplyAxis(3072, leftSide: true);
        ushort slowMid = independent.ApplyAxis(3072, leftSide: true);
        ushort fastMid = independent.ApplyAxis(3072, leftSide: false);
        check(slowMid < linearMid && linearMid < fastMid,
            "left precision and right responsive independently shape the same raw magnitude in opposite directions");
        var leftOnly = StickResponseEvaluator.Create(new StickDeadzoneSettings(0, 0)
        {
            LeftStickCurve = new StickCurveSettings(StickCurvePreset.Precision, 100)
        });
        var rightOnly = StickResponseEvaluator.Create(new StickDeadzoneSettings(0, 0)
        {
            RightStickCurve = new StickCurveSettings(StickCurvePreset.Responsive, 100)
        });
        for (int raw = 0; raw <= 4095; raw += 29)
        {
            check(leftOnly.ApplyAxis((ushort)raw, leftSide: false) == raw,
                "changing left curve leaves right axis bit-exact " + raw);
            check(rightOnly.ApplyAxis((ushort)raw, leftSide: true) == raw,
                "changing right curve leaves left axis bit-exact " + raw);
        }
        check(leftOnly.ApplyAxis(3072, true) == slowMid && rightOnly.ApplyAxis(3072, false) == fastMid,
            "independent per-stick evaluators match the combined evaluator");

        var linearWithStoredStrength = StickResponseEvaluator.Create(new StickDeadzoneSettings(0, 0)
        {
            LeftStickCurve = new StickCurveSettings(StickCurvePreset.Linear, 100),
            RightStickCurve = new StickCurveSettings(StickCurvePreset.Linear, 0)
        });
        check(linearWithStoredStrength.IsIdentity &&
              linearWithStoredStrength.ApplyAxis(3072, true) == linearMid &&
              linearWithStoredStrength.ApplyAxis(3072, false) == linearMid,
            "linear has no effective strength: non-default stored values canonicalize to fixed 1:1");
        foreach (var evaluator in new[] { independent, linearWithStoredStrength })
        {
            check(evaluator.ApplyAxis(2048, true) == 2048 && evaluator.ApplyAxis(4095, true) == 4095 &&
                  evaluator.ApplyAxis(0, true) == 0,
                "shaped preset keeps center and full endpoints fixed");
            int lastLeft = -1;
            int lastRight = -1;
            for (int raw = 2048; raw <= 4095; raw += 3)
            {
                int left = evaluator.ApplyAxis((ushort)raw, true);
                int right = evaluator.ApplyAxis((ushort)raw, false);
                check(left >= lastLeft && right >= lastRight, "per-stick preset outputs are monotonic " + raw);
                lastLeft = left;
                lastRight = right;
            }
        }

        StickResponseEvaluator leftAnti = StickResponseEvaluator.Create(new StickDeadzoneSettings(0, 0)
        {
            LeftAntiDeadzonePercent = 20
        });
        check(!leftAnti.IsIdentity && leftAnti.ApplyAxis(2048, true) == 2048 &&
              leftAnti.ApplyAxis(2048, false) == 2048,
            "anti-deadzone keeps the exact center fixed on both sticks");
        int firstPositive = leftAnti.ApplyAxis(2049, true);
        check(firstPositive > 2048 && firstPositive >= 2305,
            "first valid left movement immediately clears a 20% game deadzone");
        check(leftAnti.ApplyAxis(4095, true) == 4095 && leftAnti.ApplyAxis(0, true) == 0,
            "anti-deadzone keeps both endpoints reachable");
        int previous = -1;
        for (int raw = 2048; raw <= 4095; raw++)
        {
            int output = leftAnti.ApplyAxis((ushort)raw, true);
            check(output >= previous && output >= 2048, "positive anti-deadzone response is monotonic " + raw);
            if (raw > 2048) check(output > 2048, "anti-deadzone leaves no unreachable gap above raw center " + raw);
            previous = output;
        }
        previous = 0;
        for (int raw = 0; raw <= 2048; raw++)
        {
            int output = leftAnti.ApplyAxis((ushort)raw, true);
            check(output >= previous && output <= 2048, "negative anti-deadzone response is monotonic " + raw);
            previous = output;
        }
        for (int raw = 0; raw <= 4095; raw += 19)
        {
            check(leftAnti.ApplyAxis((ushort)raw, false) == raw,
                "independent right stick stays bit-exact when its anti-deadzone is zero " + raw);
        }
    }

    private static void CheckPro2Parser(Action<bool, string> check)
    {
        var parser = new Pro2HidReportParser(false);
        parser.SetStickCalibration(new Pro2StickCalibrationProfile { CenterCalibrated = true });
        byte[] payload = Payload(2048, 2048);
        check(parser.TryParseFd2Payload(payload, out var center, out _) &&
              center.Lx == 2048 && center.Rx == 2048,
            "Pro2 parser baseline without tuning is centered");

        StickDeadzoneSettings tuned = new StickDeadzoneSettings(0, 0)
        {
            LeftAntiDeadzonePercent = 20,
            RightAntiDeadzonePercent = 10,
            LeftStickCurve = new StickCurveSettings(),
            RightStickCurve = new StickCurveSettings()
        };
        parser.SetStickDeadzones(tuned);
        byte[] small = Payload(2060, 2060);
        byte[] untouched = small.ToArray();
        check(parser.TryParseFd2Payload(small, out var shaped, out _) &&
              shaped.Lx > 2060 && shaped.Rx > 2060 && shaped.Lx > shaped.Rx,
            "Pro2 output receives independent anti-deadzone and per-stick response for both sticks");
        check(small.SequenceEqual(untouched) && shaped.Buttons == center.Buttons &&
              shaped.GyroX == center.GyroX && shaped.SourceTimestampTicks == center.SourceTimestampTicks,
            "stick shaping leaves the raw FD2 payload, buttons, motion and timing untouched");
        parser.TryParseFd2Payload(Payload(2048, 2048), out var stillCenter, out _);
        check(stillCenter.Lx == 2048 && stillCenter.Rx == 2048,
            "Pro2 tuned response still reports the exact center");
        parser.TryParseFd2Payload(Payload(0, 4095), out var endpoints, out _);
        check(endpoints.Lx == 0 && endpoints.Rx == 4095,
            "Pro2 tuned response preserves full-scale endpoints");

        var reference = new Pro2HidReportParser(false);
        reference.SetStickCalibration(new Pro2StickCalibrationProfile { CenterCalibrated = true });
        reference.SetStickDeadzones(new(0, 0));
        reference.TryParseFd2Payload(Payload(3072, 3072), out var linearMid, out _);
        StickDeadzoneSettings distinctCurves = new StickDeadzoneSettings(0, 0)
        {
            LeftStickCurve = new StickCurveSettings(StickCurvePreset.Precision, 100),
            RightStickCurve = new StickCurveSettings(StickCurvePreset.Responsive, 100)
        };
        parser.SetStickDeadzones(distinctCurves);
        parser.TryParseFd2Payload(Payload(3072, 3072), out var shapedMid, out _);
        check(shapedMid.Lx < linearMid.Lx && linearMid.Lx < shapedMid.Rx,
            "Pro2 parser applies different left and right preset shapes to one report");
        foreach (StickCurvePreset preset in new[] { StickCurvePreset.Precision, StickCurvePreset.Responsive })
        {
            var perStick = new StickDeadzoneSettings(0, 0)
            {
                LeftStickCurve = new StickCurveSettings(preset, 100),
                RightStickCurve = new StickCurveSettings(preset, 100)
            };
            reference.SetStickDeadzones(perStick);
            int previousLeft = -1;
            int previousRight = -1;
            for (int raw = 2048; raw <= 4095; raw += 17)
            {
                reference.TryParseFd2Payload(Payload(raw, raw), out var point, out _);
                check(point.Lx >= previousLeft && point.Rx >= previousRight && point.Lx >= 2048 && point.Rx >= 2048,
                    "Pro2 per-stick preset monotonic " + preset + " raw=" + raw);
                previousLeft = point.Lx;
                previousRight = point.Rx;
            }
        }

        // Inner deadzone runs first: anti-deadzone must not resurrect micro-jitter
        // that the existing 4% deadzone intentionally removed.
        parser.SetStickDeadzones(new StickDeadzoneSettings()
        {
            LeftAntiDeadzonePercent = 25,
            LeftStickCurve = new StickCurveSettings(StickCurvePreset.Responsive, 50)
        });
        parser.TryParseFd2Payload(Payload(2080, 2080), out var insideDeadzone, out _);
        check(insideDeadzone.Lx == 2048 && insideDeadzone.Rx == 2048,
            "inner deadzone still gates anti-deadzone and response curve");
        parser.SetStickDeadzones(new StickDeadzoneSettings(0, 0)
        {
            LeftAntiDeadzonePercent = 25
        });
        byte[] aboveInner = Payload(2060, 2060);
        parser.TryParseFd2Payload(aboveInner, out var antiOnly, out _);
        reference.SetStickDeadzones(new(0, 0));
        reference.TryParseFd2Payload(aboveInner, out var antiReference, out _);
        check(antiOnly.Lx >= 2540 && antiOnly.Lx > antiReference.Lx && antiOnly.Rx == antiReference.Rx,
            "zero inner deadzone lets left anti-deadzone lift a small input only");
    }

    private static void CheckPro1PhysicalPath(Action<bool, string> check)
    {
        var parser = new NintendoPhysicalParser(NintendoInputKind.Pro1Bluetooth);
        parser.SetDeadzones(new StickDeadzoneSettings(0, 0)
        {
            LeftAntiDeadzonePercent = 20,
            LeftStickCurve = new StickCurveSettings(StickCurvePreset.Responsive, 50)
        });
        byte[] report = PhysicalInput(NintendoInputKind.Pro1Bluetooth);
        Pack(report, 6, 2208, 2048);
        byte[] untouched = report.ToArray();
        check(parser.TryParse(report, out var shaped) && shaped.Lx > 3000 && shaped.Rx == 2048,
            "Pro1 uncalibrated factory axis path receives left anti-deadzone and its independent curve");
        check(report.SequenceEqual(untouched), "Pro1 shaping leaves its input report untouched");
        parser.SetDeadzones(new StickDeadzoneSettings(0, 0));
        parser.TryParse(report, out var linear);
        check(shaped.Lx > linear.Lx && linear.Lx > 2048 && linear.Rx == 2048,
            "Pro1 responsive anti-deadzone output exceeds its neutral linear reference");
    }

    private static void CheckKeyPointEditingModel(Action<bool, string> check)
    {
        // The view-model editing rules are exercised without a window here; the
        // real WPF buttons, radio toggles and slider are covered in TestStickTuningUi.
        var vm = new MainViewModel(previewOnly: true);
        vm.SelectedStickCurve = StickCurvePreset.Custom;
        check(vm.IsCustomStickCurve && vm.CurveKeyPointCountText.Contains("3 / 9") &&
              !vm.CanRemoveCurveKeyPoint() && vm.CanAddCurveKeyPoint(),
            "custom mode starts at three key points and cannot remove down below the minimum");
        check(vm.AddCurveKeyPointCommand.CanExecute(null), "add key point command enabled below maximum");
        vm.AddCurveKeyPointCommand.Execute(null);
        StickCurvePoint[] four = StickResponseCurve.ParseCustomPoints(vm.StickCurvePlotState.Curve.CustomPoints);
        check(four.Length == 4 && four[1] == new StickCurvePoint(.25, .25) &&
              vm.SelectedCurveKeyPointIndex == 1 && vm.CanRemoveCurveKeyPoint(),
            "add inserts the midpoint of the longest segment, preserves shape and selects it");
        vm.RemoveCurveKeyPointCommand.Execute(null);
        check(StickResponseCurve.ParseCustomPoints(vm.StickCurvePlotState.Curve.CustomPoints).Length == 3 &&
              !vm.CanRemoveCurveKeyPoint(),
            "remove deletes only the selected interior point and respects minimum three");
        for (int index = 0; index < 6; index++) vm.AddCurveKeyPointCommand.Execute(null);
        StickCurvePoint[] nine = StickResponseCurve.ParseCustomPoints(vm.StickCurvePlotState.Curve.CustomPoints);
        check(nine.Length == 9 && !vm.CanAddCurveKeyPoint() && !vm.AddCurveKeyPointCommand.CanExecute(null) &&
              vm.CanRemoveCurveKeyPoint(),
            "adding stops at nine total points including both endpoints");
        vm.SelectCurveKeyPoint(4);
        StickCurvePoint before = nine[4];
        vm.MoveCustomCurveKeyPoint(4, 0.99, 0.99);
        StickCurvePoint[] moved = StickResponseCurve.ParseCustomPoints(vm.StickCurvePlotState.Curve.CustomPoints);
        check(moved.Length == 9 && moved[4].Input > before.Input && moved[4].Input < moved[5].Input &&
              moved[4].Output > nine[3].Output && moved[4].Output <= moved[5].Output &&
              moved[4] != before,
            "dragging an interior point updates both coordinates while clamping between neighbors");
        int beforeCount = moved.Length;
        vm.RemoveCurveKeyPointCommand.Execute(null);
        check(StickResponseCurve.ParseCustomPoints(vm.StickCurvePlotState.Curve.CustomPoints).Length == beforeCount - 1,
            "selected interior point can be removed from a nine-point curve");
    }

    private static byte[] Payload(int left, int right)
    {
        var bytes = new byte[63];
        Pack(bytes, 10, left, 2048);
        Pack(bytes, 13, right, 2048);
        return bytes;
    }

    private static byte[] PhysicalInput(NintendoInputKind kind)
    {
        byte[] report = new byte[kind == NintendoInputKind.Pro2Usb ? 64 : 49];
        report[0] = (byte)(kind == NintendoInputKind.Pro2Usb ? 5 : 0x30);
        report[1] = 1;
        Pack(report, kind == NintendoInputKind.Pro2Usb ? 11 : 6, 2048, 2048);
        Pack(report, kind == NintendoInputKind.Pro2Usb ? 14 : 9, 2048, 2048);
        int imu = kind == NintendoInputKind.Pro2Usb ? 49 : 37;
        BinaryPrimitives.WriteInt16LittleEndian(report.AsSpan(imu + 4), 4096);
        return report;
    }

    private static void Pack(byte[] bytes, int offset, int x, int y)
    {
        bytes[offset] = (byte)x;
        bytes[offset + 1] = (byte)((x >> 8) | ((y & 15) << 4));
        bytes[offset + 2] = (byte)(y >> 4);
    }
}
