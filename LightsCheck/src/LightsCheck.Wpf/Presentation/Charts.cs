// SPDX-License-Identifier: GPL-3.0-or-later
//
// Copyright (C) 2026 Tudor Carean
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.

using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using LightsCheck.Core;

namespace LightsCheck.Wpf;

/// <summary>
/// A point of a chart: x, y (NaN = missing), a label, the colour it is drawn in, and whether the
/// map draws it as a ring (a frame of a run at 10 px, R-035).
/// </summary>
/// <param name="X">
/// The frame index on the series charts, the position in pixels on the map; NaN = missing.
/// </param>
/// <param name="Y">
/// The value on the series charts, the position in pixels on the map; NaN = missing.
/// </param>
/// <param name="Label">The frame's number, drawn beside the point on the map.</param>
/// <param name="Colour">The colour the point (and the line or bar to it) is drawn in.</param>
/// <param name="Ring">True for a hollow ring on the map instead of a filled dot.</param>
/// <param name="Tip">
/// The tooltip the series chart shows when the mouse is over the point; null = none.
/// </param>
public sealed record ChartPoint(double X, double Y, string Label, Color Colour, bool Ring = false, string? Tip = null);

/// <summary>A horizontal guide line at a value, with its label.</summary>
/// <param name="Value">The value on the y axis the line is drawn at, in the chart's unit.</param>
/// <param name="Label">
/// The text drawn above the line's right end, or to the left of another guide's label it would
/// cover there (R-102).
/// </param>
/// <param name="Colour">The colour of the dashed line and of its label.</param>
public sealed record GuideLine(double Value, string Label, Color Colour);

/// <summary>
/// What every chart shares: the palette, the typeface, the margins, the axis mapping.
/// </summary>
public abstract class ChartElement : FrameworkElement
{
    protected static readonly Brush TickBrush = Frozen(Color.FromRgb(0x9A, 0x9A, 0xA3));
    protected static readonly Brush LabelBrush = Frozen(Color.FromRgb(0xE4, 0xE4, 0xE7));
    protected static readonly Brush LabelBacking = Frozen(Color.FromArgb(0xD0, 0x1E, 0x1E, 0x22));
    protected static readonly Typeface Face = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    protected const double MarginLeft = 44, MarginRight = 12, MarginTop = 10, MarginBottom = 22;

    /// <summary>
    /// A solid brush of one colour, frozen so rendering never tracks it for changes.
    /// </summary>
    /// <param name="c">The colour.</param>
    /// <returns>The frozen brush.</returns>
    protected static Brush Frozen(Color c)
    {
        SolidColorBrush b = new(c);
        b.Freeze();
        return b;
    }

    /// <summary>A frozen pen of one colour.</summary>
    /// <param name="c">The colour.</param>
    /// <param name="thickness">The line width, in device-independent pixels.</param>
    /// <param name="dashed">True for a dashed line, false for a solid one.</param>
    /// <returns>The frozen pen.</returns>
    protected static Pen FrozenPen(Color c, double thickness, bool dashed = false)
    {
        Pen p = new(Frozen(c), thickness);
        if (dashed)
        {
            p.DashStyle = DashStyles.Dash;
        }

        p.Freeze();
        return p;
    }

    /// <summary>Registers a dependency property whose change redraws the chart.</summary>
    /// <typeparam name="T">The property's type.</typeparam>
    /// <param name="name">The property's name.</param>
    /// <param name="owner">The chart type that owns it.</param>
    /// <param name="def">The default value; the type's default when left out.</param>
    /// <returns>The registered property, with metadata that affects the render.</returns>
    protected static DependencyProperty Reg<T>(string name, Type owner, T? def = default) =>
        DependencyProperty.Register(name, typeof(T), owner, new FrameworkPropertyMetadata(def, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>
    /// A text laid out in the charts' typeface at this element's DPI, culture-invariant.
    /// </summary>
    /// <param name="s">The text.</param>
    /// <param name="size">The font size, in device-independent pixels.</param>
    /// <param name="brush">The brush it is drawn with.</param>
    /// <returns>The formatted text, ready to measure and draw.</returns>
    protected FormattedText Text(string s, double size, Brush brush) =>
        new(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    /// <summary>
    /// A tick label with as many decimals as the tick step needs, so that a tick of
    /// <see cref="Ticks"/> reads as its own value and two ticks never read the same (R-096).
    /// </summary>
    /// <param name="v">The tick's value.</param>
    /// <param name="step">The distance between two ticks, in the same unit; above 0.</param>
    /// <returns>
    /// The value with no decimal for a step of 1 or more, else with the decimals of the step's
    /// first digit (1 from 0.1, 2 from 0.01, 4 for 0.0002; ten at most), as the reports write a
    /// figure: invariant culture, and no minus on a value that rounds to zero (R-092).
    /// </returns>
    protected internal static string Num(double v, double step)
    {
        // A hair is taken off before rounding up, so a step of exactly 0.1 or 0.01, whose
        // logarithm may come out a hair over the whole number, keeps 1 and 2 decimals.
        int decimals = step >= 1 ? 0 : Math.Clamp((int)Math.Ceiling(-Math.Log10(step) - 1e-9), 1, MaxTickDecimals);
        return RunReport.F(v, decimals);
    }

    /// <summary>The most decimals a tick label is written with.</summary>
    private const int MaxTickDecimals = 10;

    /// <summary>The most gridlines a value axis has (R-096).</summary>
    private const int MaxTicks = 6;

    /// <summary>
    /// The shortest value axis that gets gridlines: under it a step can no longer be written as
    /// a division by a power of ten, which overflows past 1e308.
    /// </summary>
    private const double MinAxisLength = 1e-300;

    /// <summary>The first digits a gridline step may have, ascending (R-096).</summary>
    private static readonly int[] StepMantissas = [1, 2, 5];

    /// <summary>
    /// Where the gridlines of a value axis stand (R-096): at the multiples of a round step that
    /// lie on the axis, so each line has a value its label can say exactly. The step is 1, 2 or
    /// 5 times a power of ten, the smallest one that leaves at most six lines.
    /// </summary>
    /// <param name="min">The axis's lower end, in the chart's unit.</param>
    /// <param name="max">The axis's upper end, in the same unit; above <paramref name="min"/>.</param>
    /// <returns>
    /// The step and the lines' values, ascending, between two and six of them; no line, with a
    /// step of 1, when the axis has no length, one under 1e-300 or one that is not a finite
    /// number, has an end that is not a finite number, or is a thousand million times shorter
    /// than its distance from zero.
    /// </returns>
    protected internal static (double Step, IReadOnlyList<double> Lines) Ticks(double min, double max)
    {
        double range = max - min, reach = Math.Max(Math.Abs(min), Math.Abs(max));
        // Two axes are left without a line though their ends are numbers. One a thousand
        // million times shorter than its distance from zero: the room the ends are given below
        // grows with that distance and has reached its most there, a thousandth of a step,
        // still a thousand times what the division's rounding needs. And one shorter than
        // 1e-300, whose steps, hundreds of powers of ten under 1, would come out as zero.
        if (!double.IsFinite(min) || !double.IsFinite(max) || !double.IsFinite(range) || range < MinAxisLength || reach > 1e9 * range)
        {
            return (1, []);
        }

        // Start two powers of ten under the axis's length, where the lines are far too many,
        // and take the round steps in turn, each larger than the one before, until they fit.
        int exponent = (int)Math.Floor(Math.Log10(range)) - 2;
        while (true)
        {
            foreach (int mantissa in StepMantissas)
            {
                // The step is written as a division for a negative power, so that 2 / 10000 is
                // the double nearest 0.0002, which twice 1e-4 need not be.
                double step = exponent >= 0 ? mantissa * Math.Pow(10, exponent) : mantissa / Math.Pow(10, -exponent);
                // An end that is itself a multiple, give or take the rounding of the division,
                // keeps its line. The room is counted in steps and grows with how far the axis
                // is from zero, as that rounding does, but never past a thousandth of a step, so
                // no line stands outside the axis by more than that.
                double slack = Math.Min(1e-3, 1e-12 * Math.Max(1, reach / step));
                long first = (long)Math.Ceiling(min / step - slack), last = (long)Math.Floor(max / step + slack);
                if (last - first + 1 <= MaxTicks)
                {
                    List<double> lines = [];
                    for (long k = first; k <= last; k++)
                    {
                        lines.Add(exponent >= 0 ? k * step : k * mantissa / Math.Pow(10, -exponent));
                    }

                    return (step, lines);
                }
            }

            exponent++;
        }
    }
}

/// <summary>
/// Values over the frame index as a line with dots (the trend charts) or as bars (the step
/// chart), with guide lines at thresholds. Missing values (NaN) break the line.
/// </summary>
public sealed class SeriesChart : ChartElement
{
    public static readonly DependencyProperty PointsProperty = Reg<IReadOnlyList<ChartPoint>>("Points", typeof(SeriesChart));
    public static readonly DependencyProperty GuidesProperty = Reg<IReadOnlyList<GuideLine>>("Guides", typeof(SeriesChart));
    public static readonly DependencyProperty BarsProperty = Reg("Bars", typeof(SeriesChart), false);
    public static readonly DependencyProperty TitleProperty = Reg<string>("Title", typeof(SeriesChart));
    public static readonly DependencyProperty MinimumProperty = Reg("Minimum", typeof(SeriesChart), double.NaN);

    public IReadOnlyList<ChartPoint>? Points { get => (IReadOnlyList<ChartPoint>?)GetValue(PointsProperty); set => SetValue(PointsProperty, value); }
    public IReadOnlyList<GuideLine>? Guides { get => (IReadOnlyList<GuideLine>?)GetValue(GuidesProperty); set => SetValue(GuidesProperty, value); }
    public bool Bars { get => (bool)GetValue(BarsProperty); set => SetValue(BarsProperty, value); }
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    /// <summary>
    /// The y axis starts here when set; otherwise 8 % of the range under the smallest value or
    /// guide (or at 0 for bars).
    /// </summary>
    public double Minimum { get => (double)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }

    // The last layout, for the hover: which point sits under the mouse (R-039). The tooltip
    // is one owned object opened and closed by hand as the hovered point changes, since a
    // ToolTip the framework opens shows once per entry into the element and then stays shut.
    private double _xMin, _xMax = 1, _plotW;
    private bool _bars;
    private IReadOnlyList<ChartPoint> _drawn = [];
    private readonly ToolTip _tip = new() { Placement = System.Windows.Controls.Primitives.PlacementMode.Mouse };
    private ChartPoint? _hover;

    /// <summary>
    /// The gridlines of the last drawing, bottom to top: each line's value, the label written
    /// beside it and where it was drawn, in device-independent pixels from the element's top.
    /// Empty before a drawing and after one too small to draw; the tests read it (R-096).
    /// </summary>
    internal IReadOnlyList<(double Value, string Label, double Y)> Gridlines { get; private set; } = [];

    /// <summary>
    /// The plot of the last drawing, the area between the axes, in device-independent pixels;
    /// empty before a drawing and after one too small to draw. The tests read it (R-102).
    /// </summary>
    internal Rect PlotArea { get; private set; } = Rect.Empty;

    /// <summary>
    /// The bars of the last drawing, one per point with a value, in the points' order; none on
    /// a line chart. The tests read it (R-102).
    /// </summary>
    internal IReadOnlyList<Rect> BarRects { get; private set; } = [];

    /// <summary>
    /// The boxes of the guides' labels in the last drawing, in the guides' order. The tests
    /// read it (R-102).
    /// </summary>
    internal IReadOnlyList<Rect> GuideLabelRects { get; private set; } = [];

    /// <summary>The share of its slot a bar fills (R-102).</summary>
    private const double BarShare = 0.7;

    /// <summary>The narrowest a bar is drawn, in device-independent pixels.</summary>
    private const double MinBarWidth = 2;

    /// <summary>
    /// The widest a bar is drawn, in device-independent pixels (R-102): on a session of a few
    /// frames a bar 70 % of its slot wide would be a block, a third of the chart with two frames.
    /// </summary>
    private const double MaxBarWidth = 40;

    /// <summary>
    /// The room left between two guide labels written side by side, in device-independent
    /// pixels (R-102).
    /// </summary>
    private const double GuideLabelGap = 4;

    /// <summary>
    /// Where a frame stands along the x axis. On a line chart the first frame is on the y axis
    /// and the last on the plot's right edge. On a bar chart every frame has a slot of its own,
    /// the first starting at the y axis and the last ending at the right edge, and stands in
    /// the middle of it, so that no bar leaves the plot (R-102).
    /// </summary>
    /// <param name="x">The frame's x value, its index.</param>
    /// <param name="xMin">The smallest x of the chart.</param>
    /// <param name="xMax">
    /// The largest x of the chart; above <paramref name="xMin"/> on a line chart, at least
    /// <paramref name="xMin"/> on a bar chart.
    /// </param>
    /// <param name="plotW">The plot's width, in device-independent pixels.</param>
    /// <param name="bars">True on a bar chart.</param>
    /// <returns>The horizontal position in the element, in device-independent pixels.</returns>
    private static double XOf(double x, double xMin, double xMax, double plotW, bool bars)
        => bars ? MarginLeft + (x - xMin + 0.5) / (xMax - xMin + 1) * plotW : MarginLeft + (x - xMin) / (xMax - xMin) * plotW;

    /// <summary>An empty chart whose one tooltip is placed at the mouse over it.</summary>
    public SeriesChart()
    {
        _tip.PlacementTarget = this;
    }

    /// <summary>
    /// The point whose slot holds the x position, or null outside every slot; the tooltip shows its
    /// Tip.
    /// </summary>
    /// <param name="x">
    /// The horizontal position in the element, in device-independent pixels.
    /// </param>
    /// <returns>
    /// The point of the last render nearest to <paramref name="x"/> within half a slot (one frame's
    /// width; on a bar chart the slot its bar stands in, R-102), points without an x skipped; null
    /// before a render or outside every slot.
    /// </returns>
    internal ChartPoint? PointAt(double x)
    {
        if (_drawn.Count == 0 || _plotW <= 0)
        {
            return null;
        }

        double slot = _bars ? _plotW / (_xMax - _xMin + 1) : _plotW / Math.Max(1, _xMax - _xMin);
        ChartPoint? hit = null;
        double best = double.MaxValue;
        foreach (ChartPoint p in _drawn)
        {
            if (double.IsNaN(p.X))
            {
                continue;
            }

            double dx = Math.Abs(XOf(p.X, _xMin, _xMax, _plotW, _bars) - x);
            if (dx < best && dx <= slot / 2)
            {
                best = dx;
                hit = p;
            }
        }

        return hit;
    }

    /// <summary>
    /// Follows the mouse: when the point under it changes, closes the tooltip and opens it again
    /// with the new point's Tip, if it has one.
    /// </summary>
    /// <param name="e">The mouse's arguments; its position over this element is read.</param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        ArgumentNullException.ThrowIfNull(e);
        ChartPoint? hit = PointAt(e.GetPosition(this).X);
        if (ReferenceEquals(hit, _hover))
        {
            return;
        }

        _hover = hit;
        _tip.IsOpen = false;
        if (hit?.Tip is string tip)
        {
            _tip.Content = tip;
            _tip.IsOpen = true;
        }
    }

    /// <summary>
    /// Closes the tooltip and forgets the hovered point when the mouse leaves the chart.
    /// </summary>
    /// <param name="e">The mouse's arguments, not used.</param>
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = null;
        _tip.IsOpen = false;
    }

    /// <summary>
    /// Draws the axes, the gridlines at round values with their labels
    /// (<see cref="ChartElement.Ticks"/>), the frame numbers along the bottom, the points as
    /// bars or as a line broken at each NaN, the guide lines with their labels over the data,
    /// and the title; nothing but the hit area under a minimum size. A bar stands in its frame's
    /// slot (<see cref="XOf"/>), 70 % of it wide and 40 px at most, and a guide's label that would
    /// cover one already written is written to its left (R-102). Keeps the layout for
    /// <see cref="PointAt"/>, the gridlines it drew in <see cref="Gridlines"/>, and the plot, the
    /// bars and the labels' boxes in <see cref="PlotArea"/>, <see cref="BarRects"/> and
    /// <see cref="GuideLabelRects"/>.
    /// </summary>
    /// <param name="drawingContext">The context the chart is drawn into.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        double w = ActualWidth, h = ActualHeight;
        drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));
        Gridlines = [];
        PlotArea = Rect.Empty;
        BarRects = [];
        GuideLabelRects = [];
        if (w < MarginLeft + MarginRight + 20 || h < MarginTop + MarginBottom + 20)
        {
            return;
        }

        IReadOnlyList<ChartPoint> pts = Points ?? [];
        IReadOnlyList<GuideLine> guides = Guides ?? [];
        double plotW = w - MarginLeft - MarginRight, plotH = h - MarginTop - MarginBottom;
        PlotArea = new Rect(MarginLeft, MarginTop, plotW, plotH);
        double xMin = pts.Count > 0 ? pts.Min(p => p.X) : 0, xMax = pts.Count > 0 ? pts.Max(p => p.X) : 1;
        bool asBars = Bars;
        // A line needs two ends; a single bar has its one slot, the whole plot.
        if (xMax <= xMin && !(asBars && pts.Count > 0))
        {
            xMax = xMin + 1;
        }

        IEnumerable<double> ys = pts.Where(p => !double.IsNaN(p.Y)).Select(p => p.Y).Concat(guides.Select(g => g.Value));
        double yMin = double.IsNaN(Minimum) ? (Bars ? 0 : (ys.Any() ? ys.Min() : 0)) : Minimum;
        double yMax = ys.Any() ? ys.Max() : 1;
        if (yMax <= yMin)
        {
            yMax = yMin + 1;
        }

        double pad = (yMax - yMin) * 0.08;
        yMax += pad;
        if (double.IsNaN(Minimum) && !Bars)
        {
            yMin -= pad;
        }

        double X(double x) => XOf(x, xMin, xMax, plotW, asBars);
        double Y(double y) => MarginTop + (yMax - y) / (yMax - yMin) * plotH;
        (_xMin, _xMax, _plotW, _bars, _drawn) = (xMin, xMax, plotW, asBars, pts);

        // Axes and ticks.
        Pen axis = FrozenPen(Color.FromArgb(0x66, 0x6E, 0x6E, 0x77), 1);
        drawingContext.DrawLine(axis, new Point(MarginLeft, MarginTop), new Point(MarginLeft, MarginTop + plotH));
        drawingContext.DrawLine(axis, new Point(MarginLeft, MarginTop + plotH), new Point(MarginLeft + plotW, MarginTop + plotH));
        // The gridlines stand at round values, so each label is its line's value (R-096).
        (double tickStep, IReadOnlyList<double> ticks) = Ticks(yMin, yMax);
        Pen grid = FrozenPen(Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF), 1);
        List<(double Value, string Label, double Y)> drawn = [];
        foreach (double yv in ticks)
        {
            string label = Num(yv, tickStep);
            FormattedText t = Text(label, 10, TickBrush);
            drawingContext.DrawText(t, new Point(MarginLeft - 6 - t.Width, Y(yv) - t.Height / 2));
            drawingContext.DrawLine(grid, new Point(MarginLeft, Y(yv)), new Point(MarginLeft + plotW, Y(yv)));
            drawn.Add((yv, label, Y(yv)));
        }

        Gridlines = drawn;

        int step = Math.Max(1, (int)Math.Ceiling((xMax - xMin) / Math.Max(1, plotW / 40)));
        for (double xv = Math.Ceiling(xMin); xv <= xMax; xv += step)
        {
            FormattedText t = Text(xv.ToString("F0", CultureInfo.InvariantCulture), 10, TickBrush);
            drawingContext.DrawText(t, new Point(X(xv) - t.Width / 2, MarginTop + plotH + 4));
        }

        if (asBars)
        {
            double bw = Math.Clamp(plotW / (xMax - xMin + 1) * BarShare, MinBarWidth, MaxBarWidth);
            List<Rect> bars = [];
            foreach (ChartPoint p in pts)
            {
                if (double.IsNaN(p.Y))
                {
                    continue;
                }

                double top = Y(Math.Max(p.Y, yMin)), bottom = Y(yMin);
                // With more frames than pixels a bar of the least width is wider than its slot:
                // the first and the last are cut at the plot's edges.
                double left = Math.Max(MarginLeft, X(p.X) - bw / 2), right = Math.Min(MarginLeft + plotW, X(p.X) + bw / 2);
                Rect bar = new(left, Math.Min(top, bottom), Math.Max(0, right - left), Math.Abs(bottom - top));
                drawingContext.DrawRectangle(Frozen(p.Colour), null, bar);
                bars.Add(bar);
            }

            BarRects = bars;
        }
        else
        {
            Point? previous = null;
            foreach (ChartPoint p in pts)
            {
                if (double.IsNaN(p.Y))
                {
                    previous = null;
                    continue;
                }

                Point here = new(X(p.X), Y(p.Y));
                if (previous is Point pv)
                {
                    drawingContext.DrawLine(FrozenPen(p.Colour, 1.5), pv, here);
                }

                drawingContext.DrawEllipse(Frozen(p.Colour), null, here, 2.5, 2.5);
                previous = here;
            }
        }

        // Guides over the data, each label on a dark backing: a bar of the guide's own colour
        // under the label would otherwise swallow it. A label above the right end of its line
        // would cover the label of a line a few pixels away: it goes to the left of every label
        // it would meet, as long as it stays inside the plot (R-102).
        List<Rect> labels = [];
        foreach (GuideLine g in guides)
        {
            drawingContext.DrawLine(FrozenPen(g.Colour, 1, dashed: true), new Point(MarginLeft, Y(g.Value)), new Point(MarginLeft + plotW, Y(g.Value)));
            FormattedText t = Text(g.Label, 10, Frozen(g.Colour));
            Rect box = new(MarginLeft + plotW - t.Width - 6, Y(g.Value) - t.Height - 1, t.Width + 4, t.Height);
            for (bool moved = true; moved;)
            {
                moved = false;
                foreach (Rect other in labels)
                {
                    double beside = other.X - GuideLabelGap - box.Width;
                    if (box.IntersectsWith(other) && beside >= MarginLeft)
                    {
                        box.X = beside;
                        moved = true;
                    }
                }
            }

            drawingContext.DrawRectangle(LabelBacking, null, box);
            drawingContext.DrawText(t, new Point(box.X + 2, box.Y));
            labels.Add(box);
        }

        GuideLabelRects = labels;

        if (!string.IsNullOrEmpty(Title))
        {
            FormattedText t = Text(Title, 11, LabelBrush);
            drawingContext.DrawText(t, new Point(MarginLeft + 6, MarginTop - 2));
        }
    }
}

/// <summary>
/// The dither map: every frame's position relative to the first, joined in order, numbered,
/// coloured by the frame's class; equal scales on both axes, y downward like the image.
/// </summary>
public sealed class DitherMap : ChartElement
{
    public static readonly DependencyProperty PointsProperty = Reg<IReadOnlyList<ChartPoint>>("Points", typeof(DitherMap));
    public static readonly DependencyProperty XLabelProperty = Reg<string>("XLabel", typeof(DitherMap));
    public static readonly DependencyProperty YLabelProperty = Reg<string>("YLabel", typeof(DitherMap));

    public IReadOnlyList<ChartPoint>? Points { get => (IReadOnlyList<ChartPoint>?)GetValue(PointsProperty); set => SetValue(PointsProperty, value); }
    public string? XLabel { get => (string?)GetValue(XLabelProperty); set => SetValue(XLabelProperty, value); }
    public string? YLabel { get => (string?)GetValue(YLabelProperty); set => SetValue(YLabelProperty, value); }

    /// <summary>
    /// Draws the grid, the path joining the frames in order, each point as a dot or a ring with
    /// its number, and the two axis labels; the points without both coordinates are left out, and
    /// nothing is drawn under 80 x 80 or without a point.
    /// </summary>
    /// <param name="drawingContext">The context the map is drawn into.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        double w = ActualWidth, h = ActualHeight;
        drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));
        List<ChartPoint> pts = (Points ?? []).Where(p => !double.IsNaN(p.X) && !double.IsNaN(p.Y)).ToList();
        if (w < 80 || h < 80 || pts.Count == 0)
        {
            return;
        }

        double plotW = w - MarginLeft - MarginRight, plotH = h - MarginTop - MarginBottom;
        double xMin = pts.Min(p => p.X), xMax = pts.Max(p => p.X), yMin = pts.Min(p => p.Y), yMax = pts.Max(p => p.Y);
        double span = Math.Max(Math.Max(xMax - xMin, yMax - yMin), 10) * 1.15;
        double cx = (xMin + xMax) / 2, cy = (yMin + yMax) / 2;
        double scale = Math.Min(plotW, plotH) / span;
        double X(double x) => MarginLeft + plotW / 2 + (x - cx) * scale;
        double Y(double y) => MarginTop + plotH / 2 + (y - cy) * scale;

        // A grid every 10 px of the image: the walking-noise distance (every 50 px once the
        // span passes 400 px).
        Pen grid = FrozenPen(Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF), 1);
        double gridStep = span > 400 ? 50 : 10;
        for (double gx = Math.Floor((cx - span / 2) / gridStep) * gridStep; gx <= cx + span / 2; gx += gridStep)
        {
            if (X(gx) >= MarginLeft && X(gx) <= MarginLeft + plotW)
            {
                drawingContext.DrawLine(grid, new Point(X(gx), MarginTop), new Point(X(gx), MarginTop + plotH));
            }
        }

        for (double gy = Math.Floor((cy - span / 2) / gridStep) * gridStep; gy <= cy + span / 2; gy += gridStep)
        {
            if (Y(gy) >= MarginTop && Y(gy) <= MarginTop + plotH)
            {
                drawingContext.DrawLine(grid, new Point(MarginLeft, Y(gy)), new Point(MarginLeft + plotW, Y(gy)));
            }
        }

        Pen path = FrozenPen(Color.FromArgb(0x80, 0x9A, 0x9A, 0xA3), 1);
        for (int i = 1; i < pts.Count; i++)
        {
            drawingContext.DrawLine(path, new Point(X(pts[i - 1].X), Y(pts[i - 1].Y)), new Point(X(pts[i].X), Y(pts[i].Y)));
        }

        foreach (ChartPoint p in pts)
        {
            Point here = new(X(p.X), Y(p.Y));
            if (p.Ring)
            {
                drawingContext.DrawEllipse(null, FrozenPen(p.Colour, 1.5), here, 4, 4);
            }
            else
            {
                drawingContext.DrawEllipse(Frozen(p.Colour), null, here, 4, 4);
            }

            FormattedText t = Text(p.Label, 9, TickBrush);
            drawingContext.DrawText(t, new Point(here.X + 5, here.Y - t.Height / 2));
        }

        FormattedText xl = Text($"{XLabel} (px); {WindowTexts.GridNote(gridStep.ToString("F0", CultureInfo.InvariantCulture))}", 10, TickBrush);
        drawingContext.DrawText(xl, new Point(MarginLeft + plotW - xl.Width, MarginTop + plotH + 4));
        FormattedText yl = Text($"{YLabel} (px)", 10, TickBrush);
        drawingContext.DrawText(yl, new Point(4, MarginTop));
    }
}
