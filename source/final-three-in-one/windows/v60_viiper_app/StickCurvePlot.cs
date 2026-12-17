// Fork addition (2026-12-17, W4014): lightweight WPF curve preview with
// draggable custom-curve stops. No external chart/control dependency is added.
// Licensed under the repository's Apache-2.0 license; see LICENSE and FORK_NOTICE.md.
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using Colors = System.Windows.Media.Colors;
using FontFamily = System.Windows.Media.FontFamily;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace Y700Switch2V60Viiper;

public sealed class StickCurvePlot : FrameworkElement
{
    private const int Samples = 96;
    private const int LeftMargin = 42;
    private const int TopMargin = 14;
    private const int RightMargin = 14;
    private const int BottomMargin = 24;
    private int draggingKnot = -1;

    private static readonly Brush AccentBrush = Frozen(new SolidColorBrush(Color.FromRgb(0x12, 0x6B, 0x55)));
    private static readonly Brush InkBrush = Frozen(new SolidColorBrush(Color.FromRgb(0x12, 0x3E, 0x35)));
    private static readonly Brush MutedBrush = Frozen(new SolidColorBrush(Color.FromRgb(0x51, 0x6B, 0x63)));
    private static readonly Brush CanvasBrush = Frozen(new SolidColorBrush(Color.FromRgb(0xF3, 0xF7, 0xF5)));
    private static readonly Brush WhiteBrush = Frozen(new SolidColorBrush(Colors.White));
    private static readonly Brush AreaBrush = Frozen(new SolidColorBrush(Color.FromArgb(28, 0x12, 0x6B, 0x55)));
    private static readonly Pen BorderPen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0xDC, 0xE7, 0xE2))), 1));
    private static readonly Pen GridPen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromArgb(150, 0xDC, 0xE7, 0xE2))), 1));
    private static readonly Pen GuidePen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0xB5, 0xCC, 0xC2))), 1)
    {
        DashStyle = Frozen(new DashStyle([3, 4], 0))
    });
    private static readonly Pen CurvePen = Frozen(new Pen(AccentBrush, 2.6)
    {
        LineJoin = PenLineJoin.Round,
        StartLineCap = PenLineCap.Round,
        EndLineCap = PenLineCap.Round
    });
    private static readonly Pen HandlePen = Frozen(new Pen(AccentBrush, 2.2));
    private static readonly Pen ActiveHandlePen = Frozen(new Pen(AccentBrush, 3.2));

    public static readonly DependencyProperty PlotStateProperty = DependencyProperty.Register(
        nameof(PlotState),
        typeof(StickCurvePlotState),
        typeof(StickCurvePlot),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public StickCurvePlotState? PlotState
    {
        get => (StickCurvePlotState?)GetValue(PlotStateProperty);
        set => SetValue(PlotStateProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double width = double.IsInfinity(availableSize.Width) ? 640 : availableSize.Width;
        double height = double.IsInfinity(availableSize.Height)
            ? (double.IsNaN(Height) ? 210 : Height)
            : availableSize.Height;
        return new Size(Math.Max(200, width), Math.Max(140, height));
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (ActualWidth <= 1 || ActualHeight <= 1) return;

        var surface = new Rect(0.5, 0.5, Math.Max(0, ActualWidth - 1), Math.Max(0, ActualHeight - 1));
        drawingContext.DrawRoundedRectangle(CanvasBrush, BorderPen, surface, 10, 10);

        double plotLeft = LeftMargin;
        double plotTop = TopMargin;
        double plotWidth = Math.Max(1, ActualWidth - LeftMargin - RightMargin);
        double plotHeight = Math.Max(1, ActualHeight - TopMargin - BottomMargin);
        var plot = new Rect(plotLeft, plotTop, plotWidth, plotHeight);
        StickCurvePlotState state = PlotState ?? new StickCurvePlotState(StickCurvePreset.Linear, StickResponseCurve.DefaultCustomPoints);
        double[] custom = StickResponseCurve.ParseCustomPoints(state.CustomPoints);

        double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var typeface = new Typeface(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        for (int tick = 0; tick <= 4; tick++)
        {
            double fraction = tick / 4d;
            double x = plotLeft + fraction * plotWidth;
            double y = plotTop + (1 - fraction) * plotHeight;
            drawingContext.DrawLine(GridPen, new Point(x, plotTop), new Point(x, plotTop + plotHeight));
            drawingContext.DrawLine(GridPen, new Point(plotLeft, y), new Point(plotLeft + plotWidth, y));

            string label = (tick * 25).ToString(CultureInfo.InvariantCulture);
            var xText = new FormattedText(label, CultureInfo.InvariantCulture, System.Windows.FlowDirection.LeftToRight,
                typeface, 10, MutedBrush, pixelsPerDip);
            drawingContext.DrawText(xText, new Point(x - xText.Width / 2, plotTop + plotHeight + 6));
            var yText = new FormattedText(label, CultureInfo.InvariantCulture, System.Windows.FlowDirection.LeftToRight,
                typeface, 10, MutedBrush, pixelsPerDip);
            drawingContext.DrawText(yText, new Point(plotLeft - yText.Width - 7, y - yText.Height / 2));
        }

        drawingContext.DrawLine(GuidePen,
            new Point(plotLeft, plotTop + plotHeight),
            new Point(plotLeft + plotWidth, plotTop));

        Point Map(double input, double output)
        {
            return new Point(plotLeft + input * plotWidth, plotTop + (1 - output) * plotHeight);
        }

        var area = new StreamGeometry();
        using (StreamGeometryContext context = area.Open())
        {
            context.BeginFigure(new Point(plotLeft, plotTop + plotHeight), true, true);
            for (int sample = 0; sample <= Samples; sample++)
            {
                double input = sample / (double)Samples;
                context.LineTo(Map(input, StickResponseCurve.EvaluatePrepared(state.Preset, custom, input)), true, false);
            }
            context.LineTo(new Point(plotLeft + plotWidth, plotTop + plotHeight), true, false);
        }
        area.Freeze();
        drawingContext.DrawGeometry(AreaBrush, null, area);

        var curve = new StreamGeometry();
        using (StreamGeometryContext context = curve.Open())
        {
            context.BeginFigure(Map(0, StickResponseCurve.EvaluatePrepared(state.Preset, custom, 0)), false, false);
            for (int sample = 1; sample <= Samples; sample++)
            {
                double input = sample / (double)Samples;
                context.LineTo(Map(input, StickResponseCurve.EvaluatePrepared(state.Preset, custom, input)), true, false);
            }
        }
        curve.Freeze();
        drawingContext.DrawGeometry(null, CurvePen, curve);

        if (state.Preset == StickCurvePreset.Custom)
        {
            for (int index = 0; index < StickResponseCurve.KnotCount; index++)
            {
                Point handle = Map(index / (double)(StickResponseCurve.KnotCount - 1), custom[index] / 100d);
                bool interior = index > 0 && index < StickResponseCurve.KnotCount - 1;
                double radius = interior ? (index == draggingKnot ? 7.5 : 5.8) : 3.6;
                drawingContext.DrawEllipse(interior && index == draggingKnot ? AccentBrush : WhiteBrush,
                    interior ? (index == draggingKnot ? ActiveHandlePen : HandlePen) : HandlePen, handle, radius, radius);
            }
        }
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (DataContext is not MainViewModel viewModel || !viewModel.IsCustomStickCurve) return;
        int hit = FindHandle(e.GetPosition(this));
        if (hit < 1) return;
        draggingKnot = hit;
        CaptureMouse();
        e.Handled = true;
        InvalidateVisual();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (draggingKnot < 1 || !IsMouseCaptured) return;
        if (DataContext is not MainViewModel viewModel) return;
        Point position = e.GetPosition(this);
        double plotTop = TopMargin;
        double plotHeight = Math.Max(1, ActualHeight - TopMargin - BottomMargin);
        double output = 100 * (1 - (position.Y - plotTop) / plotHeight);
        viewModel.UpdateCustomCurveKnot(draggingKnot, Math.Round(output));
        e.Handled = true;
        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        EndDrag();
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (draggingKnot >= 0)
        {
            draggingKnot = -1;
            InvalidateVisual();
        }
    }

    private void EndDrag()
    {
        if (draggingKnot < 0) return;
        draggingKnot = -1;
        if (IsMouseCaptured) ReleaseMouseCapture();
        InvalidateVisual();
    }

    private int FindHandle(Point position)
    {
        StickCurvePlotState state = PlotState ?? new StickCurvePlotState(StickCurvePreset.Custom, StickResponseCurve.DefaultCustomPoints);
        if (state.Preset != StickCurvePreset.Custom) return -1;
        double[] outputs = StickResponseCurve.ParseCustomPoints(state.CustomPoints);
        double plotLeft = LeftMargin;
        double plotTop = TopMargin;
        double plotWidth = Math.Max(1, ActualWidth - LeftMargin - RightMargin);
        double plotHeight = Math.Max(1, ActualHeight - TopMargin - BottomMargin);
        int nearest = -1;
        double best = 15 * 15;
        for (int index = 1; index < StickResponseCurve.KnotCount - 1; index++)
        {
            double x = plotLeft + index * plotWidth / (StickResponseCurve.KnotCount - 1);
            double y = plotTop + (1 - outputs[index] / 100d) * plotHeight;
            double distance = (position.X - x) * (position.X - x) + (position.Y - y) * (position.Y - y);
            if (distance <= best)
            {
                best = distance;
                nearest = index;
            }
        }
        return nearest;
    }

    private static T Frozen<T>(T freezable) where T : Freezable
    {
        if (freezable.CanFreeze) freezable.Freeze();
        return freezable;
    }
}
