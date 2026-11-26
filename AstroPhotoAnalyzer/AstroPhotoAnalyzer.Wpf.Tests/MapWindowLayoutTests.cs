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
    static FrameworkElement LaidOut(object map, double width, double height)
    {
        var content = (FrameworkElement)new MapWindow { DataContext = map }.Content;
        content.Measure(new Size(width, height));
        content.Arrange(new Rect(0, 0, width, height));
        content.UpdateLayout();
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
        public IReadOnlyList<ClassLayer> Layers { get; } = Array.Empty<ClassLayer>();
        public IReadOnlyList<CloudLayer> Clouds { get; init; } = Array.Empty<CloudLayer>();
        public int Width => 600;
        public int Height => 400;
        public bool HasWcs => true;
        public bool ShowClouds { get; set; } = true;
        public string Definition => "";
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
        });
}
