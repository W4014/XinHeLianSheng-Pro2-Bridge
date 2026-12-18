// Fork addition (2026-12-17, DeepSeek ds1214): lightweight square WPF curve preview.
// Revised v4.4.3-stick.3: standalone tuning page; precision/responsive strength
// visualization and direct two-axis dragging of 3–9 custom key points.
// Licensed under the repository's Apache-2.0 license; see LICENSE and FORK_NOTICE.md.
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using Colors = System.Windows.Media.Colors;
using Cursors = System.Windows.Input.Cursors;
using FontFamily = System.Windows.Media.FontFamily;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace Y700Switch2V60Viiper;

public sealed class StickCurvePlot : FrameworkElement
{
    private const int Samples = 96;
    private const int LeftMargin = 38;
    private const int TopMargin = 12;
    private const int RightMargin = 12;
    private const int BottomMargin = 24;
    private int draggingKeyPoint = -1;
    private Vector dragOffset;

    private static readonly Brush AccentBrush = Frozen(new SolidColorBrush(Color.FromRgb(0x12, 0x6B, 0x55)));
    private static readonly Brush MutedBrush = Frozen(new SolidColorBrush(Color.FromRgb(0x51, 0x6B, 0x63)));
    private static readonly Brush CanvasBrush = Frozen(new SolidColorBrush(Color.FromRgb(0xF3, 0xF7, 0xF5)));
    private static readonly Brush WhiteBrush = Frozen(new SolidColorBrush(Colors.White));
    private static readonly Brush AreaBrush = Frozen(new SolidColorBrush(Color.FromArgb(28, 0x12, 0x6B, 0x55)));
    private static readonly Brush HaloBrush = Frozen(new SolidColorBrush(Color.FromArgb(44, 0x12, 0x6B, 0x55)));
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
    private static readonly Pen SelectedHandlePen = Frozen(new Pen(WhiteBrush, 2.2));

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
        double width = double.IsInfinity(availableSize.Width) ? 360 : availableSize.Width;
        double height = double.IsInfinity(availableSize.Height) ? 360 : availableSize.Height;
        return new Size(Math.Max(240, width), Math.Max(240, height));
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (ActualWidth <= 1 || ActualHeight <= 1) return;

        var surface = new Rect(0.5, 0.5, Math.Max(0, ActualWidth - 1), Math.Max(0, ActualHeight - 1));
        drawingContext.DrawRoundedRectangle(CanvasBrush, BorderPen, surface, 10, 10);

        Rect plot = GetPlotArea();
        StickCurvePlotState state = PlotState ?? new StickCurvePlotState(new StickCurveSettings(), -1);
        StickCurveSettings curve = state.Curve.Normalize();
        StickCurvePoint[] custom = StickResponseCurve.ParseCustomPoints(curve.CustomPoints);

        double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var typeface = new Typeface(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        for (int tick = 0; tick <= 4; tick++)
        {
            double fraction = tick / 4d;
            double x = plot.Left + fraction * plot.Width;
            double y = plot.Top + (1 - fraction) * plot.Height;
            drawingContext.DrawLine(GridPen, new Point(x, plot.Top), new Point(x, plot.Bottom));
            drawingContext.DrawLine(GridPen, new Point(plot.Left, y), new Point(plot.Right, y));

            string label = (tick * 25).ToString(CultureInfo.InvariantCulture);
            var xText = new FormattedText(label, CultureInfo.InvariantCulture, System.Windows.FlowDirection.LeftToRight,
                typeface, 10, MutedBrush, pixelsPerDip);
            drawingContext.DrawText(xText, new Point(x - xText.Width / 2, plot.Bottom + 5));
            var yText = new FormattedText(label, CultureInfo.InvariantCulture, System.Windows.FlowDirection.LeftToRight,
                typeface, 10, MutedBrush, pixelsPerDip);
            drawingContext.DrawText(yText, new Point(plot.Left - yText.Width - 7, y - yText.Height / 2));
        }

        drawingContext.DrawLine(GuidePen, new Point(plot.Left, plot.Bottom), new Point(plot.Right, plot.Top));

        Point Map(double input, double output) =>
            new(plot.Left + input * plot.Width, plot.Top + (1 - output) * plot.Height);

        var area = new StreamGeometry();
        using (StreamGeometryContext context = area.Open())
        {
            context.BeginFigure(new Point(plot.Left, plot.Bottom), true, true);
            for (int sample = 0; sample <= Samples; sample++)
            {
                double input = sample / (double)Samples;
                double output = StickResponseCurve.EvaluatePrepared(curve.Preset, curve.Strength, custom, input);
                context.LineTo(Map(input, output), true, false);
            }
            context.LineTo(new Point(plot.Right, plot.Bottom), true, false);
        }
        area.Freeze();
        drawingContext.DrawGeometry(AreaBrush, null, area);

        var line = new StreamGeometry();
        using (StreamGeometryContext context = line.Open())
        {
            context.BeginFigure(Map(0, StickResponseCurve.EvaluatePrepared(curve.Preset, curve.Strength, custom, 0)), false, false);
            for (int sample = 1; sample <= Samples; sample++)
            {
                double input = sample / (double)Samples;
                double output = StickResponseCurve.EvaluatePrepared(curve.Preset, curve.Strength, custom, input);
                context.LineTo(Map(input, output), true, false);
            }
        }
        line.Freeze();
        drawingContext.DrawGeometry(null, CurvePen, line);

        if (curve.Preset == StickCurvePreset.Custom)
        {
            for (int index = 0; index < custom.Length; index++)
            {
                Point handle = Map(custom[index].Input, custom[index].Output);
                bool interior = index > 0 && index < custom.Length - 1;
                if (!interior)
                {
                    drawingContext.DrawEllipse(AccentBrush, null, handle, 3.6, 3.6);
                    continue;
                }
                bool selected = index == state.SelectedKeyPointIndex || index == draggingKeyPoint;
                if (selected) drawingContext.DrawEllipse(HaloBrush, null, handle, 11, 11);
                drawingContext.DrawEllipse(selected ? AccentBrush : WhiteBrush,
                    selected ? SelectedHandlePen : HandlePen, handle, selected ? 7.2 : 5.8, selected ? 7.2 : 5.8);
            }
        }
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (DataContext is not MainViewModel viewModel || !viewModel.IsCustomStickCurve) return;
        Point position = e.GetPosition(this);
        int hit = FindInteriorPoint(position);
        if (hit < 1) return;
        draggingKeyPoint = hit;
        Point handle = MapPoint(GetCustomPoints()[hit]);
        dragOffset = handle - position;
        viewModel.SelectCurveKeyPoint(hit);
        CaptureMouse();
        e.Handled = true;
        InvalidateVisual();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (DataContext is not MainViewModel viewModel || !viewModel.IsCustomStickCurve)
        {
            Cursor = Cursors.Arrow;
            return;
        }
        Point position = e.GetPosition(this);
        if (draggingKeyPoint < 1 || !IsMouseCaptured)
        {
            Cursor = FindInteriorPoint(position) >= 1 ? Cursors.SizeAll : Cursors.Arrow;
            return;
        }
        Rect plot = GetPlotArea();
        double pointerX = position.X + dragOffset.X;
        double pointerY = position.Y + dragOffset.Y;
        double input = (pointerX - plot.Left) / plot.Width;
        double output = 1 - (pointerY - plot.Top) / plot.Height;
        viewModel.MoveCustomCurveKeyPoint(draggingKeyPoint, input, output);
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
        if (draggingKeyPoint >= 0)
        {
            draggingKeyPoint = -1;
            InvalidateVisual();
        }
    }

    private void EndDrag()
    {
        if (draggingKeyPoint < 0) return;
        draggingKeyPoint = -1;
        if (IsMouseCaptured) ReleaseMouseCapture();
        InvalidateVisual();
    }

    private Rect GetPlotArea()
    {
        double availableWidth = Math.Max(1, ActualWidth - LeftMargin - RightMargin);
        double availableHeight = Math.Max(1, ActualHeight - TopMargin - BottomMargin);
        double side = Math.Min(availableWidth, availableHeight);
        double left = LeftMargin + (availableWidth - side) / 2;
        double top = TopMargin + (availableHeight - side) / 2;
        return new Rect(left, top, side, side);
    }

    private StickCurvePoint[] GetCustomPoints()
    {
        StickCurvePlotState state = PlotState ?? new StickCurvePlotState(new StickCurveSettings(), -1);
        return StickResponseCurve.ParseCustomPoints(state.Curve.Normalize().CustomPoints);
    }

    private Point MapPoint(StickCurvePoint point)
    {
        Rect plot = GetPlotArea();
        return new Point(plot.Left + point.Input * plot.Width, plot.Top + (1 - point.Output) * plot.Height);
    }

    private int FindInteriorPoint(Point position)
    {
        StickCurvePlotState state = PlotState ?? new StickCurvePlotState(new StickCurveSettings(), -1);
        if (state.Curve.Normalize().Preset != StickCurvePreset.Custom) return -1;
        StickCurvePoint[] points = GetCustomPoints();
        int nearest = -1;
        double best = 15 * 15;
        for (int index = 1; index < points.Length - 1; index++)
        {
            Point handle = MapPoint(points[index]);
            double distance = (position.X - handle.X) * (position.X - handle.X) +
                              (position.Y - handle.Y) * (position.Y - handle.Y);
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
