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
using ImageVisualCompare.Wpf;

namespace ImageVisualCompare.Tests;

/// <summary>
/// The application's own dialog (R-062) on the WPF test thread (ADR 0032): built through its
/// private constructor and never shown, its content laid out in a host, since a window never
/// shown applies no template to what it holds.
/// </summary>
public class MessageDialogTests
{
    /// <summary>
    /// CR-018 of the review of 2026-11-13. The message sits in a <c>ScrollViewer</c> at most 440
    /// DIPs high, and the theme styled no scrollbar but the surface's two, each by its key: a
    /// longer message, a codec's error text say, scrolled behind WPF's own bar, light, 17 DIPs
    /// wide and with an arrow at each end, in the dark dialog.
    /// </summary>
    [Fact]
    public async Task R062_ALongMessage_ScrollsBehindTheThemesThinBar()
    {
        await WpfThread.RunAsync(() =>
        {
            var dialog = (MessageDialog)Activator.CreateInstance(typeof(MessageDialog), nonPublic: true)!;
            dialog.MessageText.Text = string.Join(
                Environment.NewLine, Enumerable.Range(1, 60).Select(i => $"Line {i} of a long message"));

            var content = (UIElement)dialog.Content;
            dialog.Content = null;
            var host = new Border { Child = content };
            LayOut(host, 800, 900);

            var viewer = (ScrollViewer)dialog.MessageText.Parent;
            var bar = (ScrollBar)viewer.Template.FindName("PART_VerticalScrollBar", viewer);
            Assert.True(viewer.ScrollableHeight > 0);
            Assert.Equal(Visibility.Visible, bar.Visibility);

            // The surface's thin bar: a thumb on a track and nothing else, 9 DIPs wide.
            Assert.Equal(9, bar.ActualWidth, 3);
            Assert.Empty(Descendants<RepeatButton>(bar));
            var track = (Track)bar.Template.FindName("PART_Track", bar);
            Assert.Same(host.FindResource("ThinScrollThumb"), track.Thumb.Style);
        });
    }

    /// <summary>
    /// The theme's bar for a scrollbar with no style of its own lies the way the scrollbar does:
    /// a horizontal one is 9 DIPs high, its thumb moving along its length (R-062).
    /// </summary>
    [Fact]
    public async Task R062_AHorizontalScrollBar_GetsTheThinBarLyingFlat()
    {
        await WpfThread.RunAsync(() =>
        {
            var bar = new ScrollBar { Orientation = Orientation.Horizontal, Maximum = 100, ViewportSize = 10 };
            LayOut(new Border { Child = bar }, 300, 100);

            Assert.Equal((300.0, 9.0), (bar.ActualWidth, bar.ActualHeight));
            Assert.Empty(Descendants<RepeatButton>(bar));
            var track = (Track)bar.Template.FindName("PART_Track", bar);
            Assert.Equal(Orientation.Horizontal, track.Orientation);
            Assert.Same(bar.FindResource("ThinScrollThumb"), track.Thumb.Style);
        });
    }

    /// <summary>Measures and arranges an element at a size, as a window would its content.</summary>
    private static void LayOut(FrameworkElement element, double width, double height)
    {
        element.Measure(new Size(width, height));
        element.Arrange(new Rect(0, 0, width, height));
        element.UpdateLayout();
    }

    /// <summary>Every element of a type below <paramref name="root"/> in the visual tree.</summary>
    private static List<T> Descendants<T>(DependencyObject root)
        where T : DependencyObject
    {
        var found = new List<T>();
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                found.Add(match);
            }

            found.AddRange(Descendants<T>(child));
        }

        return found;
    }
}
