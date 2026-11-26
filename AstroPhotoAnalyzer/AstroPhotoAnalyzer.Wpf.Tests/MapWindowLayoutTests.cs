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

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using AstroPhotoAnalyzer.Tests;

namespace AstroPhotoAnalyzer.Wpf.Tests;

/// <summary>
/// R-130: how the map window lays its parts out, read from the window's content laid out off
/// screen at a given size: a cloud's name against its circle, and the left column against the
/// height it is given. Nothing is shown.
/// </summary>
[Collection("fereastra")]
public class MapWindowLayoutTests
{
    readonly StaFixture _sta;

    public MapWindowLayoutTests(StaFixture sta) => _sta = sta;

    static IEnumerable<T> Descendants<T>(DependencyObject d) where T : DependencyObject
    {
        int n = VisualTreeHelper.GetChildrenCount(d);
        for (int i = 0; i < n; i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(d, i);
            if (child is T t) yield return t;
            foreach (T deeper in Descendants<T>(child)) yield return deeper;
        }
    }

    /// <summary>The window's content laid out at a client size, as a maximised window gives it.</summary>
    static FrameworkElement LaidOut(object map, double width, double height) => LaidOut(new MapWindow { DataContext = map }, width, height);

    /// <summary>The content of a window laid out at a client size; twice, so that what a size change moved is laid out too.</summary>
    static FrameworkElement LaidOut(MapWindow window, double width, double height)
    {
        var content = (FrameworkElement)window.Content;
        for (int pass = 0; pass < 2; pass++)
        {
            content.Measure(new Size(width, height));
            content.Arrange(new Rect(0, 0, width, height));
            content.UpdateLayout();
        }
        return content;
    }

    /// <summary>
    /// What the window binds, with clouds of the test's choosing: a real map's clouds are as
    /// large as the patches that give them a row, so on the tests' 512 px scenes, shown at their
    /// own size, every circle is wider than its name; on a real frame the image is reduced and
    /// the circles with it.
    /// </summary>
    sealed class MapOf
    {
        public string Title => "map";
        public System.Windows.Media.Imaging.BitmapSource? Image => null;
        public IReadOnlyList<ClassLayer> Layers { get; init; } = Array.Empty<ClassLayer>();
        public IReadOnlyList<CloudLayer> Clouds { get; init; } = Array.Empty<CloudLayer>();
        public int Width => 600;
        public int Height => 400;
        public bool HasWcs => true;
        public bool ShowClouds { get; set; } = true;
        public string Definition { get; init; } = "";
        public string? NoWcsWarning => null;
        public System.Windows.Input.ICommand? SelectAllClouds => null;
        public System.Windows.Input.ICommand? DeselectAllClouds => null;
    }

    /// <summary>
    /// A name wider than its circle is drawn whole and centred over it (CR-033): the circles
    /// are in the reduced image's pixels, so a small cloud's is narrower than its name, and the
    /// name was cut to the circle's width (`DN 6`, `(B77` on the reference frame, 10 names of
    /// 15). The figures are that frame's: `LDN 42 (B78)` in a circle of 29 px, `LDN 1769 (B275,
    /// B278)` in one of 86 px, and `LDN 621`, which fitted, in one of 163 px.
    /// </summary>
    [Fact]
    public void R130_ACloudsNameIsDrawnWholeAndCentredOverItsCircle()
        => _sta.Invoke(() =>
        {
            var map = new MapOf
            {
                Clouds = new[]
                {
                    new CloudLayer { Name = "LDN 42 (B78)", Caption = "LDN 42 (B78)", CentreX = 300, CentreY = 300, Radius = 14.65, Labelled = true },
                    new CloudLayer { Name = "LDN 1769 (B275, B278)", Caption = "LDN 1769 (B275, B278)", CentreX = 200, CentreY = 200, Radius = 43.05, Labelled = true },
                    new CloudLayer { Name = "LDN 621", Caption = "LDN 621", CentreX = 400, CentreY = 150, Radius = 81.7, Labelled = true },
                },
            };
            FrameworkElement content = LaidOut(map, 1400, 860);

            var names = Descendants<TextBlock>(content)
                .Where(t => t.DataContext is CloudLayer c && t.Text == c.Name && t.FontSize == 14)
                .ToList();
            Assert.Equal(3, names.Count);

            int narrower = 0;
            foreach (TextBlock name in names)
            {
                var cloud = (CloudLayer)name.DataContext;
                var alone = new TextBlock { Text = name.Text, FontSize = name.FontSize, FontWeight = name.FontWeight, FontFamily = name.FontFamily };
                TextOptions.SetTextFormattingMode(alone, TextOptions.GetTextFormattingMode(name));
                alone.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                double own = alone.DesiredSize.Width;
                if (own > cloud.Diameter) narrower++;

                Assert.True(LayoutInformation.GetLayoutClip(name) == null, $"{cloud.Name}: cut to {LayoutInformation.GetLayoutClip(name)?.Bounds.Width:F1} of {own:F1} px in a circle of {cloud.Diameter:F1}");
                Assert.InRange(name.ActualWidth, own - 0.5, own + 0.5);
                var circle = (FrameworkElement)VisualTreeHelper.GetParent(name);
                Assert.InRange(circle.ActualWidth, cloud.Diameter - 0.5, cloud.Diameter + 0.5);
                double middle = name.TranslatePoint(new Point(name.ActualWidth / 2, 0), circle).X;
                Assert.InRange(middle, cloud.Diameter / 2 - 0.5, cloud.Diameter / 2 + 0.5);
            }
            // Two of the three names are wider than their circles, the third is not.
            Assert.Equal(2, narrower);
            // A name is a label, not a control: running past its circle, it must not take the
            // clicks meant for what lies under it.
            Assert.All(names, name => Assert.False(name.IsHitTestVisible, name.Text));
        });
    /// <summary>A real map's legends and definition (the band scene's), with as many clouds as asked.</summary>
    static MapOf WithClouds(int count)
    {
        MapViewModel real = MapViewModel.From(AnalysisRun.Execute(WcsFixtures.BandScene(), "memorie", Scenes.OnBuiltForPaper()));
        return new MapOf
        {
            Layers = real.Layers,
            Definition = real.Definition,
            Clouds = Enumerable.Range(0, count)
                .Select(i => new CloudLayer { Name = $"LDN {i}", Caption = $"LDN {i}  L* 4.6  target 0.151  (109 patches)", CentreX = 100, CentreY = 100, Radius = 40 })
                .ToList(),
        };
    }

    /// <summary>
    /// The left column against the height the window gives it (CR-034). Everything above the
    /// cloud list was docked to the top with no scroll bar, about 650 px of it, and the list got
    /// what was left: 68 px on a Full HD screen at 125 % and nothing at 150 % or on a 768-line
    /// laptop, on the reference frame's 114 clouds. The client sizes are those of a maximised
    /// window: Full HD at 100 %, 125 % and 150 %, and 1366 x 768 at 100 %.
    /// </summary>
    [Theory]
    [InlineData(114, 1920, 1009)]
    [InlineData(114, 1536, 793)]
    [InlineData(114, 1280, 649)]
    [InlineData(114, 1366, 697)]
    [InlineData(2, 1920, 1009)]
    [InlineData(2, 1280, 649)]
    [InlineData(0, 1280, 649)]
    public void R130_TheColumnScrollsWhenTheCloudListWouldHaveNoRoom(int clouds, int width, int height)
        => _sta.Invoke(() =>
        {
            var window = new MapWindow { DataContext = WithClouds(clouds) };
            LaidOut(window, width, height);
            ScrollViewer column = window.ColumnScroller, list = window.CloudList;
            FrameworkElement top = window.ColumnTop, rows = window.CloudRows;

            // What the list must keep: its minimum, or all of it when it is shorter (the rows'
            // own height is what they ask for; shown in a taller list they are stretched to it).
            double keeps = Math.Min(MapWindow.CloudListMinHeight, rows.DesiredSize.Height);
            double needed = top.ActualHeight + keeps;
            bool fits = needed <= column.ActualHeight + 0.5;
            string where = $"{clouds} clouds at {width} x {height}: column {column.ActualHeight:F0}, top {top.ActualHeight:F0}, list {list.ActualHeight:F0}, rows {rows.DesiredSize.Height:F0}, scrollable {column.ScrollableHeight:F0}";

            // The panel is given the height of the legends whole plus what the list must keep.
            // Alone this shows only that the height was set (an element's own height is the full
            // one even where its place is smaller and the rest is clipped); that the rest can be
            // reached is the scroll bar's assertion below.
            Assert.True(window.ColumnPanel.ActualHeight >= needed - 0.5, where + $", panel {window.ColumnPanel.ActualHeight:F0}");
            Assert.True(list.ActualHeight >= keeps - 0.5, where);
            if (fits)
            {
                Assert.True(column.ScrollableHeight < 0.5, where);
                Assert.Equal(Visibility.Collapsed, column.ComputedVerticalScrollBarVisibility);
            }
            else
            {
                Assert.True(column.ScrollableHeight >= needed - column.ActualHeight - 0.5, where);
                Assert.Equal(Visibility.Visible, column.ComputedVerticalScrollBarVisibility);
                Assert.InRange(list.ActualHeight, keeps - 0.5, keeps + 1);   // the panel's height is rounded up to a whole pixel
            }

            // The texts are as wide with the bar as without it: nothing is wrapped again or cut.
            // A window high enough for everything never scrolls: its width is the one to keep.
            var high = new MapWindow { DataContext = WithClouds(clouds) };
            LaidOut(high, width, 3000);
            Assert.True(high.ColumnScroller.ScrollableHeight < 0.5);
            Assert.InRange(top.ActualWidth, high.ColumnTop.ActualWidth - 0.01, high.ColumnTop.ActualWidth + 0.01);
        });

    /// <summary>The sizes the case rests on: with 114 clouds the column fits at 100 % and not at 150 %.</summary>
    [Fact]
    public void R130_TheColumnsCaseIsInTheFixture()
        => _sta.Invoke(() =>
        {
            var high = new MapWindow { DataContext = WithClouds(114) };
            LaidOut(high, 1920, 1009);
            Assert.True(high.ColumnScroller.ScrollableHeight < 0.5);
            Assert.True(high.CloudList.ActualHeight > MapWindow.CloudListMinHeight);
            Assert.True(high.CloudList.ScrollableHeight > 0);

            var low = new MapWindow { DataContext = WithClouds(114) };
            LaidOut(low, 1280, 649);
            Assert.True(low.ColumnScroller.ScrollableHeight > 0);
        });
    /// <summary>
    /// The wheel over a cloud list that has nothing to scroll moves the column (R-130): WPF's
    /// list takes the wheel also when it cannot move, so on a low screen, where the whole column
    /// scrolls and a short list sits inside it, the wheel over the list did nothing. A list
    /// that can scroll keeps the wheel.
    /// </summary>
    [Fact]
    public void R130_TheWheelOverAListWithNothingToScrollMovesTheColumn()
        => _sta.Invoke(() =>
        {
            static System.Windows.Input.MouseWheelEventArgs Down()
                => new(System.Windows.Input.Mouse.PrimaryDevice, 0, -120) { RoutedEvent = UIElement.PreviewMouseWheelEvent };

            var few = new MapWindow { DataContext = WithClouds(2) };
            FrameworkElement content = LaidOut(few, 1280, 649);
            Assert.True(few.ColumnScroller.ScrollableHeight > 0);
            Assert.InRange(few.CloudList.ScrollableHeight, 0, 0.5);
            few.CloudList.RaiseEvent(Down());
            content.UpdateLayout();
            Assert.True(few.ColumnScroller.VerticalOffset > 0, "the column did not move");

            var many = new MapWindow { DataContext = WithClouds(114) };
            content = LaidOut(many, 1280, 649);
            Assert.True(many.CloudList.ScrollableHeight > 0);
            var wheel = Down();
            many.CloudList.RaiseEvent(wheel);
            content.UpdateLayout();
            // Not taken from the list: the wheel goes on to the list's own handling (which a
            // preview event raised by hand does not reach, so the rows' move is not seen here).
            Assert.False(wheel.Handled);
            Assert.Equal(0, many.ColumnScroller.VerticalOffset);
        });
}
