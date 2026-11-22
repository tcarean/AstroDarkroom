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

// SeriesChart is copied from LightsCheck's Charts.cs (its DitherMap is not needed here), with
// one addition, the dashed Reference series; a fix in the shared mechanics goes there first
// (ADR 0009). The gridlines at round values (R-131) are LightsCheck's of 2026-11-21, its R-096;
// a tick label is written here as this file always wrote a number, where LightsCheck's goes
// through its own report's formatter.

using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DarksCheck.Wpf;

/// <summary>
/// A point of a chart: x, y (NaN = missing), a label, the colour it is drawn in, and an optional
/// tooltip.
/// </summary>
/// <param name="X">The position on the x axis (the frame index, or n); NaN is never
/// hovered.</param>
/// <param name="Y">The value; NaN = missing, which breaks the line and draws no bar.</param>
/// <param name="Label">The point's label (the frame's name or number).</param>
/// <param name="Colour">The colour of the dot, the bar, and the segment that ends at this
/// point.</param>
/// <param name="Tip">The tooltip shown while the mouse is over the point; null shows none.</param>
public sealed record ChartPoint(double X, double Y, string Label, Color Colour, string? Tip = null);

/// <summary>A horizontal guide line at a value, with its label.</summary>
/// <param name="Value">The y value of the line; the y axis stretches to include it, except below a
/// set Minimum or, on a bar chart, below 0, where the axis starts.</param>
/// <param name="Label">The text drawn at the right end, above the line.</param>
/// <param name="Colour">The colour of the dashed line and its label.</param>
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
    /// A frozen solid brush, so the shared static brushes can be used from any thread.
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
    /// <param name="thickness">The width in device-independent pixels.</param>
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
    /// <param name="def">The default value; the type's default when omitted.</param>
    /// <returns>The registered property.</returns>
    protected static DependencyProperty Reg<T>(string name, Type owner, T? def = default) =>
        DependencyProperty.Register(name, typeof(T), owner, new FrameworkPropertyMetadata(def, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>
    /// A text in the chart's typeface, with invariant culture, at the element's DPI.
    /// </summary>
    /// <param name="s">The text.</param>
    /// <param name="size">The font size in device-independent pixels.</param>
    /// <param name="brush">The text's brush.</param>
    /// <returns>The formatted text, ready to draw.</returns>
    protected FormattedText Text(string s, double size, Brush brush) =>
        new(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    /// <summary>
    /// A tick label with as many decimals as the tick step needs, so that a tick of
    /// <see cref="Ticks"/> reads as its own value and two ticks never read the same (R-131).
    /// </summary>
    /// <param name="v">The tick's value.</param>
    /// <param name="step">The distance between two ticks, in the same unit; above 0.</param>
    /// <returns>
    /// The value with no decimal for a step of 1 or more, else with the decimals of the step's
    /// first digit (1 from 0.1, 2 from 0.01, 4 for 0.0002; ten at most), with the invariant
    /// culture.
    /// </returns>
    protected internal static string Num(double v, double step)
    {
        // A hair is taken off before rounding up, so a step of exactly 0.1 or 0.01, whose
        // logarithm may come out a hair over the whole number, keeps 1 and 2 decimals.
        int decimals = step >= 1 ? 0 : Math.Clamp((int)Math.Ceiling(-Math.Log10(step) - 1e-9), 1, MaxTickDecimals);
        return v.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
    }

    /// <summary>The most decimals a tick label is written with.</summary>
    private const int MaxTickDecimals = 10;

    /// <summary>The most gridlines a value axis has (R-131).</summary>
    private const int MaxTicks = 6;

    /// <summary>
    /// The shortest value axis that gets gridlines: under it a step can no longer be written as
    /// a division by a power of ten, which overflows past 1e308.
    /// </summary>
    private const double MinAxisLength = 1e-300;

    /// <summary>The first digits a gridline step may have, ascending (R-131).</summary>
    private static readonly int[] StepMantissas = [1, 2, 5];

    /// <summary>
    /// Where the gridlines of a value axis stand (R-131): at the multiples of a round step that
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
/// Values over the frame index (or over n) as a line with dots or as bars, with guide lines at
/// thresholds and an optional dashed reference series (the expected curve of check 9).
/// Missing values (NaN) break the line.
/// </summary>
public sealed class SeriesChart : ChartElement
{
    public static readonly DependencyProperty PointsProperty = Reg<IReadOnlyList<ChartPoint>>("Points", typeof(SeriesChart));
    public static readonly DependencyProperty ReferenceProperty = Reg<IReadOnlyList<ChartPoint>>("Reference", typeof(SeriesChart));
    public static readonly DependencyProperty GuidesProperty = Reg<IReadOnlyList<GuideLine>>("Guides", typeof(SeriesChart));
    public static readonly DependencyProperty BarsProperty = Reg("Bars", typeof(SeriesChart), false);
    public static readonly DependencyProperty TitleProperty = Reg<string>("Title", typeof(SeriesChart));
    public static readonly DependencyProperty MinimumProperty = Reg("Minimum", typeof(SeriesChart), double.NaN);

    public IReadOnlyList<ChartPoint>? Points { get => (IReadOnlyList<ChartPoint>?)GetValue(PointsProperty); set => SetValue(PointsProperty, value); }

    /// <summary>
    /// A second series drawn as a dashed line without dots: what the points should follow.
    /// </summary>
    public IReadOnlyList<ChartPoint>? Reference { get => (IReadOnlyList<ChartPoint>?)GetValue(ReferenceProperty); set => SetValue(ReferenceProperty, value); }
    public IReadOnlyList<GuideLine>? Guides { get => (IReadOnlyList<GuideLine>?)GetValue(GuidesProperty); set => SetValue(GuidesProperty, value); }
    public bool Bars { get => (bool)GetValue(BarsProperty); set => SetValue(BarsProperty, value); }
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    /// <summary>
    /// The y axis starts here when set; otherwise at the smallest value (or 0 for bars).
    /// </summary>
    public double Minimum { get => (double)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }

    // The last layout, for the hover: which point sits under the mouse. The tooltip is one
    // owned object opened and closed by hand as the hovered point changes, since a ToolTip
    // the framework opens shows once per entry into the element and then stays shut.
    private double _xMin, _xMax = 1, _plotW;
    private IReadOnlyList<ChartPoint> _drawn = [];
    private readonly ToolTip _tip = new() { Placement = System.Windows.Controls.Primitives.PlacementMode.Mouse };
    private ChartPoint? _hover;

    /// <summary>
    /// The gridlines of the last drawing, bottom to top: each line's value, the label written
    /// beside it and where it was drawn, in device-independent pixels from the element's top.
    /// Empty before a drawing and after one too small to draw; the tests read it (R-131).
    /// </summary>
    internal IReadOnlyList<(double Value, string Label, double Y)> Gridlines { get; private set; } = [];

    /// <summary>An empty chart; its one tooltip opens at the mouse over this element.</summary>
    public SeriesChart()
    {
        _tip.PlacementTarget = this;
    }

    /// <summary>
    /// The point whose slot holds the x position, or null outside every slot; the tooltip shows its
    /// Tip.
    /// </summary>
    /// <param name="x">The horizontal position in the element, in device-independent pixels, as of
    /// the last render.</param>
    /// <returns>The nearest drawn point (not the reference) within half a slot; null when none, or
    /// before the first render.</returns>
    internal ChartPoint? PointAt(double x)
    {
        if (_drawn.Count == 0 || _plotW <= 0)
        {
            return null;
        }

        double slot = _plotW / Math.Max(1, _xMax - _xMin);
        ChartPoint? hit = null;
        double best = double.MaxValue;
        foreach (ChartPoint p in _drawn)
        {
            if (double.IsNaN(p.X))
            {
                continue;
            }

            double dx = Math.Abs(MarginLeft + (p.X - _xMin) / (_xMax - _xMin) * _plotW - x);
            if (dx < best && dx <= slot / 2)
            {
                best = dx;
                hit = p;
            }
        }

        return hit;
    }

    /// <summary>
    /// Opens the hovered point's tooltip, or closes it when the hovered point changes to one
    /// without a tip or to none.
    /// </summary>
    /// <param name="e">The mouse event; not null.</param>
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

    /// <summary>Closes the tooltip and forgets the hovered point.</summary>
    /// <param name="e">The mouse event.</param>
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = null;
        _tip.IsOpen = false;
    }

    /// <summary>
    /// Draws the chart: the axes, the gridlines at round values with their labels
    /// (<see cref="ChartElement.Ticks"/>) and the x ticks, the reference dashed, the points as a
    /// line with dots or as bars, the guides with their labels, and the title; and keeps the
    /// layout for the hover and the gridlines it drew in <see cref="Gridlines"/>. Too small an
    /// element draws only its transparent background.
    /// </summary>
    /// <param name="drawingContext">The context to draw into.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        double w = ActualWidth, h = ActualHeight;
        drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));
        Gridlines = [];
        if (w < MarginLeft + MarginRight + 20 || h < MarginTop + MarginBottom + 20)
        {
            return;
        }

        IReadOnlyList<ChartPoint> pts = Points ?? [];
        IReadOnlyList<ChartPoint> reference = Reference ?? [];
        IReadOnlyList<GuideLine> guides = Guides ?? [];
        IEnumerable<ChartPoint> all = pts.Concat(reference);
        double plotW = w - MarginLeft - MarginRight, plotH = h - MarginTop - MarginBottom;
        double xMin = all.Any() ? all.Min(p => p.X) : 0, xMax = all.Any() ? all.Max(p => p.X) : 1;
        if (xMax <= xMin)
        {
            xMax = xMin + 1;
        }

        IEnumerable<double> ys = all.Where(p => !double.IsNaN(p.Y)).Select(p => p.Y).Concat(guides.Select(g => g.Value));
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

        double X(double x) => MarginLeft + (x - xMin) / (xMax - xMin) * plotW;
        double Y(double y) => MarginTop + (yMax - y) / (yMax - yMin) * plotH;
        (_xMin, _xMax, _plotW, _drawn) = (xMin, xMax, plotW, pts);

        // Axes and ticks.
        Pen axis = FrozenPen(Color.FromArgb(0x66, 0x6E, 0x6E, 0x77), 1);
        drawingContext.DrawLine(axis, new Point(MarginLeft, MarginTop), new Point(MarginLeft, MarginTop + plotH));
        drawingContext.DrawLine(axis, new Point(MarginLeft, MarginTop + plotH), new Point(MarginLeft + plotW, MarginTop + plotH));
        // The gridlines stand at round values, so each label is its line's value (R-131).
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

        // The reference first, so the points sit over it.
        Point? previousRef = null;
        foreach (ChartPoint p in reference)
        {
            if (double.IsNaN(p.Y))
            {
                previousRef = null;
                continue;
            }

            Point here = new(X(p.X), Y(p.Y));
            if (previousRef is Point pv)
            {
                drawingContext.DrawLine(FrozenPen(p.Colour, 1.2, dashed: true), pv, here);
            }

            previousRef = here;
        }

        if (Bars)
        {
            double bw = Math.Max(2, plotW / (xMax - xMin + 1) * 0.7);
            foreach (ChartPoint p in pts)
            {
                if (double.IsNaN(p.Y))
                {
                    continue;
                }

                double top = Y(Math.Max(p.Y, yMin)), bottom = Y(yMin);
                drawingContext.DrawRectangle(Frozen(p.Colour), null, new Rect(X(p.X) - bw / 2, Math.Min(top, bottom), bw, Math.Abs(bottom - top)));
            }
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
        // under the label would otherwise swallow it.
        foreach (GuideLine g in guides)
        {
            drawingContext.DrawLine(FrozenPen(g.Colour, 1, dashed: true), new Point(MarginLeft, Y(g.Value)), new Point(MarginLeft + plotW, Y(g.Value)));
            FormattedText t = Text(g.Label, 10, Frozen(g.Colour));
            Point at = new(MarginLeft + plotW - t.Width - 4, Y(g.Value) - t.Height - 1);
            drawingContext.DrawRectangle(LabelBacking, null, new Rect(at.X - 2, at.Y, t.Width + 4, t.Height));
            drawingContext.DrawText(t, at);
        }

        if (!string.IsNullOrEmpty(Title))
        {
            FormattedText t = Text(Title, 11, LabelBrush);
            drawingContext.DrawText(t, new Point(MarginLeft + 6, MarginTop - 2));
        }
    }
}
