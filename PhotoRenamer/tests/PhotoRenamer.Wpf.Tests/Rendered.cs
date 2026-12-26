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

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PhotoRenamer.Wpf.Tests;

/// <summary>
/// A window's content laid out and drawn without showing the window, and what the tests read from
/// it. With PHOTORENAMER_DUMP_SCREENS=&lt;folder&gt; each drawing is also saved as a PNG, to compare by
/// eye with the mockup. The render and the binding errors are after the CopyWcs project's (ADR 0008).
/// </summary>
internal static class Rendered
{
    /// <summary>What a window's size counts beyond its content at 96 dpi on Windows 10: the frame, 8 a side, and the title bar.</summary>
    internal const int FrameWidth = 16, FrameHeight = 39;

    /// <summary>Lays a window's content out at the size of the window, draws it and gives it back.</summary>
    /// <param name="window">The window, never shown.</param>
    /// <param name="width">The window's width, frame included.</param>
    /// <param name="height">The window's height, title bar included; null for as high as the content asks.</param>
    /// <param name="name">The PNG's name without its extension; null saves nothing.</param>
    internal static FrameworkElement Render(Window window, int width, int? height = null, string? name = null)
    {
        var content = (FrameworkElement)window.Content;
        int w = width - FrameWidth;
        // Twice: the items of a list exist only after a first pass has bound it.
        for (int pass = 0; pass < 2; pass++)
        {
            content.Measure(new Size(w, height is { } h ? h - FrameHeight : double.PositiveInfinity));
            content.Arrange(new Rect(0, 0, w, height is { } a ? a - FrameHeight : content.DesiredSize.Height));
            content.UpdateLayout();
        }

        int tall = (int)Math.Ceiling(content.ActualHeight + content.Margin.Top + content.Margin.Bottom);
        var background = new System.Windows.Shapes.Rectangle { Width = w, Height = tall, Fill = window.Background };
        background.Measure(new Size(w, tall));
        background.Arrange(new Rect(0, 0, w, tall));
        var bmp = new RenderTargetBitmap(w, tall, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(background);
        bmp.Render(content);
        if (name is not null && Environment.GetEnvironmentVariable("PHOTORENAMER_DUMP_SCREENS") is { Length: > 0 } dir)
        {
            Directory.CreateDirectory(dir);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using FileStream file = File.Create(Path.Combine(dir, name + ".png"));
            png.Save(file);
        }

        return content;
    }

    /// <summary>The elements of a rendered tree that are drawn: nothing under a collapsed one.</summary>
    internal static IEnumerable<FrameworkElement> Drawn(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(root, i);
            if (child is UIElement { Visibility: not Visibility.Visible })
            {
                continue;
            }

            if (child is FrameworkElement element)
            {
                yield return element;
            }

            foreach (FrameworkElement below in Drawn(child))
            {
                yield return below;
            }
        }
    }

    /// <summary>What a text block shows, its runs included.</summary>
    internal static string TextOf(TextBlock t) => new TextRange(t.ContentStart, t.ContentEnd).Text;

    /// <summary>Every text a rendered tree shows, the typed text and the tooltips included.</summary>
    internal static List<string> Texts(DependencyObject root)
        => Drawn(root).SelectMany(e => new[] { e is TextBlock t ? TextOf(t) : e is TextBox b ? b.Text : null, e.ToolTip as string })
                      .Where(s => !string.IsNullOrEmpty(s)).Select(s => s!).ToList();

    /// <summary>Where an element was laid out, in the coordinates of the rendered content.</summary>
    internal static Rect Box(FrameworkElement element, Visual root)
        => element.TransformToAncestor(root).TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));

    /// <summary>How wide a text is on one line, or how high when broken at a width, drawn as the block draws it.</summary>
    internal static FormattedText Measured(TextBlock t, double? wrapAt = null)
    {
        var text = new FormattedText(TextOf(t), CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(t.FontFamily, t.FontStyle, t.FontWeight, t.FontStretch), t.FontSize, Brushes.White, null,
            TextFormattingMode.Display, 1.0);
        if (wrapAt is { } width)
        {
            text.MaxTextWidth = width;
        }

        return text;
    }

    /// <summary>
    /// The texts of a rendered tree that do not fit: cut on one line, cut in height, or outside the
    /// content or a box around them.
    /// </summary>
    internal static List<string> TextsThatDoNotFit(FrameworkElement root)
    {
        var cut = new List<string>();
        foreach (TextBlock t in Drawn(root).OfType<TextBlock>().Where(t => TextOf(t).Length > 0))
        {
            bool wraps = t.TextWrapping != TextWrapping.NoWrap;
            FormattedText needs = Measured(t, wraps ? Math.Max(1, t.ActualWidth) : null);
            Rect box = Box(t, root);
            bool fits = (wraps || needs.WidthIncludingTrailingWhitespace <= t.ActualWidth + 0.6)
                        && needs.Height <= t.ActualHeight + 0.6;
            for (DependencyObject? up = VisualTreeHelper.GetParent(t); up is not null && fits; up = VisualTreeHelper.GetParent(up))
            {
                // The rows of a list may run past its lower edge: that is what scrolling is for.
                if (up is VirtualizingStackPanel or ScrollContentPresenter)
                {
                    break;
                }

                if (up is FrameworkElement around)
                {
                    Rect outer = Box(around, root);
                    outer.Inflate(0.6, 0.6);
                    fits = outer.Contains(box);
                }

                if (up == root)
                {
                    break;
                }
            }

            if (!fits)
            {
                cut.Add($"'{TextOf(t)}' needs {needs.WidthIncludingTrailingWhitespace:F0} x {needs.Height:F0}, has {t.ActualWidth:F0} x {t.ActualHeight:F0} at {box.TopLeft}");
            }
        }

        return cut;
    }

    /// <summary>Catches the binding errors WPF otherwise writes only to the debugger's output.</summary>
    internal sealed class BindingErrors : IDisposable
    {
        private readonly StringBuilder _text = new();
        private readonly TraceListener _listener;
        private readonly SourceLevels _before;

        internal BindingErrors()
        {
            PresentationTraceSources.Refresh();
            _before = PresentationTraceSources.DataBindingSource.Switch.Level;
            PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
            _listener = new TextWriterTraceListener(new StringWriter(_text));
            PresentationTraceSources.DataBindingSource.Listeners.Add(_listener);
        }

        internal string Text
        {
            get
            {
                _listener.Flush();
                return _text.ToString();
            }
        }

        public void Dispose()
        {
            PresentationTraceSources.DataBindingSource.Listeners.Remove(_listener);
            PresentationTraceSources.DataBindingSource.Switch.Level = _before;
            _listener.Dispose();
        }
    }
}
