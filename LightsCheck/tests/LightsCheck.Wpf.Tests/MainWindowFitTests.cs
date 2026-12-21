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

using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;

namespace LightsCheck.Wpf.Tests;

/// <summary>
/// The size and the place the main window takes at Restore Down lie inside the work area of its
/// screen (R-104; CR-037 of the review of 2026-11-13). No test here shows a window: the
/// arithmetic is tested apart, and the window is given a handle, which is when it fits itself,
/// and asked for its restored bounds, which a maximised window has before it is ever shown. The
/// window tests give a work area through the window's own seam, so they do not rest on the
/// screen they run on, but for the last, which asks Windows for it.
/// </summary>
[Collection("window")]
public class MainWindowFitTests
{
    /// <summary>The work area of a 1366 x 768 screen with a taskbar of 40 units at its bottom.</summary>
    private static readonly Rect Low = new(0, 0, 1366, 728);

    private readonly StaFixture _sta;

    public MainWindowFitTests(StaFixture sta) => _sta = sta;

    /// <summary>
    /// A rectangle fitted into an area: no larger than it, moved the least that puts it inside,
    /// and at the area's top left on an axis where it is as large as the area (R-104).
    /// </summary>
    [Theory]
    [InlineData(280.0, 110.0, 1360.0, 820.0, 0.0, 0.0, 1920.0, 1040.0, 280.0, 110.0, 1360.0, 820.0)]        // it fits: unchanged
    [InlineData(130.0, 130.0, 1360.0, 820.0, 0.0, 0.0, 1366.0, 728.0, 6.0, 0.0, 1360.0, 728.0)]             // a 1366 x 768 screen: cut to the area's height, moved in (R-104's example)
    [InlineData(3.0, -46.0, 1360.0, 820.0, 0.0, 0.0, 1366.0, 728.0, 3.0, 0.0, 1360.0, 728.0)]               // centred, its top above the screen: down to the area's top
    [InlineData(130.0, 130.0, 1360.0, 820.0, 0.0, 0.0, 1280.0, 680.0, 0.0, 0.0, 1280.0, 680.0)]             // 1920 x 1080 at 150 %: wider and taller than the area
    [InlineData(130.0, 130.0, 1360.0, 820.0, 0.0, 0.0, 1000.0, 500.0, 0.0, 0.0, 1000.0, 500.0)]             // an area under the window's least size: the area itself
    [InlineData(130.0, 300.0, 1360.0, 820.0, 0.0, 0.0, 1920.0, 1040.0, 130.0, 220.0, 1360.0, 820.0)]        // past the bottom: up until its bottom is the area's
    [InlineData(700.0, 100.0, 1360.0, 820.0, 0.0, 0.0, 1920.0, 1040.0, 560.0, 100.0, 1360.0, 820.0)]        // past the right edge: left until its right is the area's
    [InlineData(-1790.0, 130.0, 1360.0, 820.0, -1920.0, 0.0, 1920.0, 1040.0, -1790.0, 130.0, 1360.0, 820.0)] // on a screen left of the primary, at negative coordinates: unchanged
    [InlineData(-2000.0, 130.0, 1360.0, 820.0, -1920.0, 40.0, 1920.0, 1040.0, -1920.0, 130.0, 1360.0, 820.0)] // left of that screen: in to its left edge
    public void R104_ARectangleIsFittedInsideAnArea(
        double left, double top, double width, double height, double areaLeft, double areaTop, double areaWidth, double areaHeight,
        double expectedLeft, double expectedTop, double expectedWidth, double expectedHeight)
        => Assert.Equal(
            new Rect(expectedLeft, expectedTop, expectedWidth, expectedHeight),
            ScreenArea.FitInside(new Rect(left, top, width, height), new Rect(areaLeft, areaTop, areaWidth, areaHeight)));

    /// <summary>
    /// The window fits itself as soon as it has a handle, before it is shown: on a screen whose
    /// work area is lower than the 820 units it asks for, here 1366 x 728, it restores 728
    /// high at the area's top, inside the area, where Restore Down gave 1360 x 820 from the
    /// place Windows chose, its bottom under the taskbar and off the screen (R-104). It stays
    /// maximised. The edges are compared within one unit: Windows keeps them in whole pixels,
    /// which are not whole units on a screen scaled to 125 %.
    /// </summary>
    [Fact]
    public void R104_TheWindowRestoresInsideALowWorkAreaOnceItHasAHandle()
        => _sta.Invoke(() =>
        {
            MainWindow window = new(new MainViewModel()) { WorkArea = _ => Low };
            Assert.True(window.RestoreBounds.IsEmpty);   // no handle yet: nothing to fit

            new WindowInteropHelper(window).EnsureHandle();
            try
            {
                Rect restored = window.RestoreBounds;
                Assert.Equal(WindowState.Maximized, window.WindowState);
                Assert.Equal(1360, restored.Width, 1.0);
                Assert.Equal(728, restored.Height, 1.0);
                Assert.Equal(0, restored.Top, 1.0);
                Assert.InRange(restored.Left, -1, 7);
                Assert.InRange(restored.Right, 1359, 1367);
            }
            finally
            {
                window.Close();
            }
        });

    /// <summary>
    /// The fit moves the restored bounds also on an axis where the window's Left or Top already
    /// reads the place they are moved to (R-104). WPF passes on to Windows only a property that
    /// changes, so such an axis kept the place Windows chose: a maximised window at the top of
    /// its screen reads a Top of 0, the very place the fit asks for on a low screen. The state is
    /// made here, whatever the screen (<see cref="WithItsBoundsApart"/>). The window stays
    /// maximised and hidden.
    /// </summary>
    /// <param name="left">The area's left: 40 is what the window's Left already reads.</param>
    /// <param name="top">The area's top: 30 is what the window's Top already reads.</param>
    [Theory]
    [InlineData(40.0, 60.0)]
    [InlineData(70.0, 30.0)]
    [InlineData(40.0, 30.0)]
    public void R104_TheFitMovesTheBoundsWhereThePropertyAlreadyReadsTheirNewPlace(double left, double top)
        => _sta.Invoke(() =>
        {
            MainWindow window = WithItsBoundsApart();
            try
            {
                Rect area = new(left, top, 1300, 700);   // smaller than the window: the bounds become the area
                window.FitRestoredInto(area);

                AssertWithinOne(area, window.RestoreBounds);
                Assert.Equal(WindowState.Maximized, window.WindowState);
                Assert.False(ScreenArea.IsWindowVisible(new WindowInteropHelper(window).Handle));
            }
            finally
            {
                window.Close();
            }
        });

    /// <summary>
    /// The fit gives Windows the bounds last, once the window's own properties are set (R-104).
    /// On a scaled screen with its taskbar at the top or at the left WPF, passing on a Left or a
    /// Top that changes, puts the bounds outside the work area, so what is set last must be what
    /// <see cref="ScreenArea.SetRestored"/> sets. That screen is not needed to see the order: on
    /// the axis where the property already reads its new place nothing but that call moves the
    /// bounds, and while the other three properties change they still stand there where they were.
    /// </summary>
    /// <param name="left">The area's left: 40 is what the window's Left already reads.</param>
    /// <param name="top">The area's top: 30 is what the window's Top already reads.</param>
    /// <param name="topStays">Whether Top is the property that does not change; else Left is.</param>
    [Theory]
    [InlineData(70.0, 30.0, true)]
    [InlineData(40.0, 60.0, false)]
    public void R104_TheFitGivesWindowsTheBoundsAfterTheWindowsOwnPropertiesAreSet(double left, double top, bool topStays)
        => _sta.Invoke(() =>
        {
            MainWindow window = WithItsBoundsApart();
            List<double> places = [];
            EventHandler note = (_, _) => places.Add(topStays ? window.RestoreBounds.Top : window.RestoreBounds.Left);
            DependencyPropertyDescriptor[] others =
            [
                .. new[] { topStays ? Window.LeftProperty : Window.TopProperty, FrameworkElement.WidthProperty, FrameworkElement.HeightProperty }
                    .Select(p => DependencyPropertyDescriptor.FromProperty(p, typeof(MainWindow))),
            ];
            foreach (DependencyPropertyDescriptor property in others)
            {
                property.AddValueChanged(window, note);
            }

            try
            {
                Rect area = new(left, top, 1300, 700);
                window.FitRestoredInto(area);

                Assert.Equal(3, places.Count);
                Assert.All(places, place => Assert.Equal(topStays ? 230 : 240, place, 1.0));
                AssertWithinOne(area, window.RestoreBounds);
            }
            finally
            {
                foreach (DependencyPropertyDescriptor property in others)
                {
                    property.RemoveValueChanged(window, note);   // it would keep the window alive
                }

                window.Close();
            }
        });

    /// <summary>
    /// The bounds land on the same pixels wherever they stood before, also when an edge falls
    /// between two pixels, here at half a pixel on an unscaled screen (R-104). Rounded by the
    /// distance moved, such an edge went to one side or the other, and a second fit could move
    /// the bounds again: on a screen scaled to 125 % the low work area of these tests has such
    /// edges. A real work area is in whole pixels.
    /// </summary>
    [Fact]
    public void R104_TheBoundsLandOnTheSamePixelsWhereverTheyStoodBefore()
        => _sta.Invoke(() =>
        {
            MainWindow window = WithItsBoundsApart();
            try
            {
                Rect place = new(40.5, 30.5, 1300, 700);
                ScreenArea.SetRestored(window, place);
                Rect first = window.RestoreBounds;

                ScreenArea.SetRestored(window, new Rect(239, 229, 1360, 820));
                ScreenArea.SetRestored(window, place);

                AssertWithinOne(place, first);
                Assert.Equal(first, window.RestoreBounds);
            }
            finally
            {
                window.Close();
            }
        });

    /// <summary>
    /// A window with a handle whose own properties and restored bounds stand apart, whatever the
    /// screen: Left and Top read 40 and 30, the bounds are 1360 x 820 at (240, 230).
    /// </summary>
    /// <returns>The window, maximised and hidden; the caller closes it.</returns>
    private static MainWindow WithItsBoundsApart()
    {
        Rect everywhere = new(-100000, -100000, 200000, 200000);   // the window's own fit changes nothing
        MainWindow window = new(new MainViewModel()) { WorkArea = _ => everywhere };
        new WindowInteropHelper(window).EnsureHandle();
        window.Left = 40;
        window.Top = 30;
        ScreenArea.SetRestored(window, new Rect(240, 230, 1360, 820));
        Assert.Equal(40, window.Left);
        Assert.Equal(30, window.Top);
        AssertWithinOne(new Rect(240, 230, 1360, 820), window.RestoreBounds);
        return window;
    }

    /// <summary>
    /// Two rectangles are the same within one unit on each edge: Windows keeps whole pixels,
    /// which are not whole units on a scaled screen.
    /// </summary>
    /// <param name="expected">The rectangle asked for.</param>
    /// <param name="actual">The one Windows gives.</param>
    private static void AssertWithinOne(Rect expected, Rect actual)
        => Assert.True(
            Math.Abs(expected.Left - actual.Left) <= 1 && Math.Abs(expected.Top - actual.Top) <= 1
                && Math.Abs(expected.Right - actual.Right) <= 1 && Math.Abs(expected.Bottom - actual.Bottom) <= 1,
            $"expected {expected}, got {actual}");

    /// <summary>
    /// Without a handle the window has no restored bounds, and the fit leaves it as it is,
    /// without throwing; with one, a second fit into the same area changes nothing (R-104).
    /// </summary>
    [Fact]
    public void R104_TheFitNeedsAHandleAndASecondFitChangesNothing()
        => _sta.Invoke(() =>
        {
            MainWindow window = new(new MainViewModel()) { WorkArea = _ => Low };
            window.FitRestoredInto(Low);
            Assert.True(window.RestoreBounds.IsEmpty);

            new WindowInteropHelper(window).EnsureHandle();
            try
            {
                Rect fitted = window.RestoreBounds;

                window.FitRestoredInto(Low);

                Assert.Equal(fitted, window.RestoreBounds);
            }
            finally
            {
                window.Close();
            }
        });

    /// <summary>
    /// Left to itself the window asks Windows for the work area of its own screen: its restored
    /// bounds lie inside that area (R-104). On a screen where 1360 x 820 fits wherever Windows
    /// puts it, this holds without the fit too; the test above is the one that needs it.
    /// </summary>
    [Fact]
    public void R104_TheWindowFitsItsOwnScreen()
        => _sta.Invoke(() =>
        {
            MainWindow window = new(new MainViewModel());
            new WindowInteropHelper(window).EnsureHandle();
            try
            {
                Rect area = ScreenArea.WorkAreaOf(window), restored = window.RestoreBounds;
                area.Inflate(1, 1);   // whole pixels against units, as above

                Assert.True(area.Contains(restored), $"{restored} in {area}");
            }
            finally
            {
                window.Close();
            }
        });
}
