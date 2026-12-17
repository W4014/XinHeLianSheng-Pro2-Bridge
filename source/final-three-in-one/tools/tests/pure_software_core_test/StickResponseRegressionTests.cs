// Fork addition (2026-12-17, W4014): offline coverage for anti-deadzone,
// response presets, custom curves, persistence and the Pro2/Pro1 axis paths.
// Licensed under the repository's Apache-2.0 license.
using System.Buffers.Binary;
using System.Text.Json;
using Y700Switch2V60Viiper;

internal static class StickResponseRegressionTests
{
    public static void Run(Action<bool, string> check)
    {
        CheckCurveMath(check);
        CheckSettingsAndPersistence(check);
        CheckEvaluator(check);
        CheckPro2Parser(check);
        CheckPro1PhysicalPath(check);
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
        foreach (StickCurvePreset preset in presets)
        {
            check(Math.Abs(StickResponseCurve.Evaluate(preset, StickResponseCurve.DefaultCustomPoints, 0)) < 1e-12 &&
                  Math.Abs(StickResponseCurve.Evaluate(preset, StickResponseCurve.DefaultCustomPoints, 1) - 1) < 1e-12,
                "response curve preserves both endpoints " + preset);
            double previous = -1;
            for (int step = 0; step <= 100; step++)
            {
                double input = step / 100d;
                double output = StickResponseCurve.Evaluate(preset, StickResponseCurve.DefaultCustomPoints, input);
                check(output >= previous - 1e-12 && output is >= 0 and <= 1,
                    "response curve is monotonic and bounded " + preset);
                previous = output;
            }
        }
        check(Math.Abs(StickResponseCurve.Evaluate(StickCurvePreset.Linear, null, .37) - .37) < 1e-12,
            "linear preset is one-to-one");
        check(Math.Abs(StickResponseCurve.Evaluate(StickCurvePreset.Precision, null, .5) - .25) < 1e-12,
            "precision preset eases in near center");
        check(Math.Abs(StickResponseCurve.Evaluate(StickCurvePreset.Responsive, null, .5) - Math.Sqrt(.5)) < 1e-12,
            "responsive preset accelerates small input");
        for (double input = .05; input < 1; input += .05)
        {
            double precision = StickResponseCurve.Evaluate(StickCurvePreset.Precision, null, input);
            double responsive = StickResponseCurve.Evaluate(StickCurvePreset.Responsive, null, input);
            check(precision < input && input < responsive, "preset ordering matches their labels " + input);
            check(Math.Abs(precision - input * input) < 1e-12 && Math.Abs(responsive * responsive - input) < 1e-12,
                "precision and responsive are inverse curve families " + input);
        }

        const string custom = "0,5,15,28,42,60,78,92,100";
        double[] outputs = StickResponseCurve.ParseCustomPoints(custom);
        check(outputs.Length == StickResponseCurve.KnotCount && outputs[4] == 42,
            "custom curve reads nine editable output percentages");
        check(Math.Abs(StickResponseCurve.Evaluate(StickCurvePreset.Custom, custom, .5) - .42) < 1e-12,
            "custom curve hits the 50% stop");
        check(Math.Abs(StickResponseCurve.Evaluate(StickCurvePreset.Custom, custom, .4375) - .35) < 1e-12,
            "custom curve linearly interpolates between stops");
        check(Math.Abs(StickResponseCurve.Evaluate(StickCurvePreset.Custom, custom, .0625) - .025) < 1e-12,
            "custom curve interpolates its first segment");
        double[] repaired = StickResponseCurve.ParseCustomPoints("10,80,30,20,70,50,90,60,40");
        check(repaired.SequenceEqual(new[] { 0d, 80, 80, 80, 80, 80, 90, 90, 100 }),
            "non-monotonic custom stops are repaired into a non-decreasing curve");
        double[] clamped = StickResponseCurve.ParseCustomPoints("-9,150,25,30,40,50,60,70,200");
        check(clamped.SequenceEqual(new[] { 0d, 100, 100, 100, 100, 100, 100, 100, 100 }),
            "out-of-range custom stops are clamped and endpoints pinned");
        check(StickResponseCurve.NormalizeCustomPoints("not a curve") == StickResponseCurve.DefaultCustomPoints &&
              StickResponseCurve.NormalizeCustomPoints("0,NaN,20,30,40,50,60,70,100") == StickResponseCurve.DefaultCustomPoints,
            "malformed custom curves fall back to the documented default");
        check(StickResponseCurve.NormalizeCustomPoints("0,10.04,20,30,40,50,60,70,100") == "0,10,20,30,40,50,60,70,100",
            "custom stops use a canonical culture-independent representation");
    }

    private static void CheckSettingsAndPersistence(Action<bool, string> check)
    {
        StickDeadzoneSettings legacy = JsonSerializer.Deserialize<StickDeadzoneSettings>(
            "{\"LeftPercent\":0,\"RightPercent\":1.5}")!;
        check(legacy == new StickDeadzoneSettings(0, 1.5) &&
              legacy.LeftAntiDeadzonePercent == 0 && legacy.RightAntiDeadzonePercent == 0 &&
              legacy.CurvePreset == StickCurvePreset.Linear &&
              legacy.CustomCurvePoints == StickResponseCurve.DefaultCustomPoints,
            "old settings JSON gains neutral anti-deadzone and linear-curve defaults");
        StickDeadzoneSettings normalizedLegacy = legacy.Normalize();
        check(normalizedLegacy.LeftPercent == 0 && normalizedLegacy.RightPercent == 1.5 &&
              normalizedLegacy == legacy,
            "normalizing legacy settings preserves prior inner deadzones");
        check(JsonSerializer.Deserialize<V60UserSettings>("{}")!.StickDeadzones == new StickDeadzoneSettings(4, 4),
            "new installs retain upstream four-percent deadzone");

        StickDeadzoneSettings tuned = new StickDeadzoneSettings(1.5, 2.5)
        {
            LeftAntiDeadzonePercent = 12.5,
            RightAntiDeadzonePercent = 7.5,
            CurvePreset = StickCurvePreset.Custom,
            CustomCurvePoints = "0,5,15,28,42,60,78,92,100"
        };
        StickDeadzoneSettings roundTripped = JsonSerializer.Deserialize<StickDeadzoneSettings>(
            JsonSerializer.Serialize(tuned))!.Normalize();
        check(roundTripped == tuned.Normalize() &&
              roundTripped.CurvePreset == StickCurvePreset.Custom &&
              roundTripped.LeftAntiDeadzonePercent == 12.5 &&
              roundTripped.RightAntiDeadzonePercent == 7.5,
            "inner deadzone, both anti-deadzones, preset and custom points survive JSON round-trip");
        check(!roundTripped.IsIdentityResponse && new StickDeadzoneSettings().IsIdentityResponse,
            "neutral tuning stays an exact no-op while tuned output is active");
        check(tuned.Telemetry.Contains("left_anti_percent=12.5") &&
              tuned.Telemetry.Contains("right_anti_percent=7.5") &&
              tuned.Telemetry.Contains("curve=custom") &&
              tuned.Telemetry.Contains("custom_curve=0,5,15,28,42,60,78,92,100") &&
              tuned.Telemetry.Contains("raw_reports_unchanged=true"),
            "telemetry records the full tuning state without changing raw data");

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
            RightAntiDeadzonePercent = 50,
            CurvePreset = StickCurvePreset.Linear,
            CustomCurvePoints = StickResponseCurve.DefaultCustomPoints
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
        check(identity.IsIdentity, "linear curve with zero anti-deadzone bypasses shaping");
        for (int raw = 0; raw <= 4095; raw += 37)
        {
            check(identity.ApplyAxis((ushort)raw, left: true) == raw &&
                  identity.ApplyAxis((ushort)raw, left: false) == raw,
                "identity response is bit-exact " + raw);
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

        StickResponseEvaluator precision = StickResponseEvaluator.Create(new StickDeadzoneSettings(0, 0)
        {
            CurvePreset = StickCurvePreset.Precision
        });
        StickResponseEvaluator responsive = StickResponseEvaluator.Create(new StickDeadzoneSettings(0, 0)
        {
            CurvePreset = StickCurvePreset.Responsive
        });
        ushort rawMid = 3072;
        ushort linearMid = identity.ApplyAxis(rawMid, true);
        ushort precisionMid = precision.ApplyAxis(rawMid, true);
        ushort responsiveMid = responsive.ApplyAxis(rawMid, true);
        check(precisionMid < linearMid && linearMid < responsiveMid,
            "precision and responsive presets shape the parsed midpoint in opposite directions");
        foreach (var evaluator in new[] { precision, responsive })
        {
            check(evaluator.ApplyAxis(2048, true) == 2048 &&
                  evaluator.ApplyAxis(4095, true) == 4095 &&
                  evaluator.ApplyAxis(0, true) == 0,
                "preset keeps center and endpoints fixed");
            int last = -1;
            for (int raw = 2048; raw <= 4095; raw += 3)
            {
                int output = evaluator.ApplyAxis((ushort)raw, true);
                check(output >= last, "preset output monotonic " + raw);
                last = output;
            }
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
            CurvePreset = StickCurvePreset.Responsive
        };
        parser.SetStickDeadzones(tuned);
        byte[] small = Payload(2060, 2060);
        byte[] untouched = small.ToArray();
        check(parser.TryParseFd2Payload(small, out var shaped, out _) &&
              shaped.Lx > 2060 && shaped.Rx > 2060 && shaped.Lx > shaped.Rx,
            "Pro2 output receives independent anti-deadzone and responsive curve for both sticks");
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
        int precisionMid = 0, responsiveMid = 0;
        foreach (StickCurvePreset preset in new[] { StickCurvePreset.Precision, StickCurvePreset.Responsive })
        {
            reference.SetStickDeadzones(new StickDeadzoneSettings(0, 0) { CurvePreset = preset });
            reference.TryParseFd2Payload(Payload(3072, 3072), out var sample, out _);
            if (preset == StickCurvePreset.Precision) precisionMid = sample.Lx;
            else responsiveMid = sample.Lx;
            int previous = -1;
            for (int raw = 2048; raw <= 4095; raw += 17)
            {
                reference.TryParseFd2Payload(Payload(raw, raw), out var point, out _);
                check(point.Lx >= previous && point.Lx == point.Rx && point.Lx >= 2048,
                    "Pro2 preset monotonic and symmetric " + preset + " raw=" + raw);
                previous = point.Lx;
            }
        }
        check(precisionMid < linearMid.Lx && linearMid.Lx < responsiveMid,
            "Pro2 parser exposes distinct precision, linear and responsive curves");

        // Inner deadzone runs first: anti-deadzone must not resurrect micro-jitter
        // that the existing 4% deadzone intentionally removed.
        parser.SetStickDeadzones(new StickDeadzoneSettings()
        {
            LeftAntiDeadzonePercent = 25,
            CurvePreset = StickCurvePreset.Responsive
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
            "zero inner deadzone lets anti-deadzone lift a small left input only");
    }

    private static void CheckPro1PhysicalPath(Action<bool, string> check)
    {
        var parser = new NintendoPhysicalParser(NintendoInputKind.Pro1Bluetooth);
        parser.SetDeadzones(new StickDeadzoneSettings(0, 0)
        {
            LeftAntiDeadzonePercent = 20,
            CurvePreset = StickCurvePreset.Responsive
        });
        byte[] report = PhysicalInput(NintendoInputKind.Pro1Bluetooth);
        Pack(report, 6, 2208, 2048);
        byte[] untouched = report.ToArray();
        check(parser.TryParse(report, out var shaped) && shaped.Lx > 3000 && shaped.Rx == 2048,
            "Pro1 uncalibrated factory axis path receives the same anti-deadzone and curve");
        check(report.SequenceEqual(untouched), "Pro1 shaping leaves its input report untouched");
        parser.SetDeadzones(new StickDeadzoneSettings(0, 0));
        parser.TryParse(report, out var linear);
        check(shaped.Lx > linear.Lx && linear.Lx > 2048 && linear.Rx == 2048,
            "Pro1 responsive anti-deadzone output exceeds its linear reference");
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
