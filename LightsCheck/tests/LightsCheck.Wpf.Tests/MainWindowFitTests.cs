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
using System.Windows.Interop;

namespace LightsCheck.Wpf.Tests;

/// <summary>
/// The size and the place the main window takes at Restore Down lie inside the work area of its
/// screen (R-104; CR-037 of the review of 2026-11-13). No test here shows a window: the
/// arithmetic is tested apart, and the window is given a handle, which is when it fits itself,
/// and asked for its restored bounds, which a maximised window has before it is ever shown.
/// </summary>
[Collection("window")]
public class MainWindowFitTests
{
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
    /// The window, maximised as it opens, restores inside a work area lower than the 820 units
    /// it asks for: 1360 x 728 at the top of a 1366 x 728 area, where Restore Down gave 1360 x
    /// 820 from the place Windows chose, its bottom under the taskbar and off the screen
    /// (R-104). It stays maximised.
    /// </summary>
    [Fact]
    public void R104_TheWindowRestoresInsideALowWorkArea()
        => _sta.Invoke(() =>
        {
            MainWindow window = new(new MainViewModel());
            new WindowInteropHelper(window).EnsureHandle();
            try
            {
                Rect low = new(0, 0, 1366, 728);

                window.FitRestoredInto(low);

                Rect restored = window.RestoreBounds;
                Assert.Equal(WindowState.Maximized, window.WindowState);
                Assert.Equal(1360, restored.Width);
                Assert.Equal(728, restored.Height);
                Assert.Equal(0, restored.Top);
                Assert.InRange(restored.Left, 0, 6);
                Assert.True(low.Contains(restored), restored.ToString());
            }
            finally
            {
                window.Close();
            }
        });

    /// <summary>
    /// The window fits itself as soon as it has a handle, before it is shown, to the work area
    /// of its own screen: its restored bounds lie inside that area whatever place Windows gave
    /// them (R-104). On a screen where 1360 x 820 fits, its size is the one it asks for.
    /// </summary>
    [Fact]
    public void R104_TheWindowFitsItsOwnScreenOnceItHasAHandle()
        => _sta.Invoke(() =>
        {
            MainWindow window = new(new MainViewModel());
            Assert.True(window.RestoreBounds.IsEmpty);   // no handle yet
            window.FitRestoredInto(new Rect(0, 0, 1366, 728));   // and nothing to fit: no throw
            new WindowInteropHelper(window).EnsureHandle();
            try
            {
                Rect area = ScreenArea.WorkAreaOf(window), restored = window.RestoreBounds;

                Assert.True(area.Contains(restored), $"{restored} in {area}");
                if (area.Width >= 1360 && area.Height >= 820)
                {
                    Assert.Equal(new Size(1360, 820), restored.Size);
                }
            }
            finally
            {
                window.Close();
            }
        });
}
