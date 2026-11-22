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
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DarksCheck.Core;
using DarksCheck.Tests;

namespace DarksCheck.Wpf.Tests;

/// <summary>
/// The window really loads and really draws. The view-model tests check C#; XAML is checked
/// only at run time: a misnamed resource, a missing converter or a binding to a property that
/// does not exist pass the compiler and show when the window loads. Each test builds the
/// element, lays it out, renders it to a bitmap and asserts that no binding error was traced.
/// With DARKSCHECK_DUMP_SCREENS=&lt;folder&gt; each render is also saved as a PNG, to look at
/// the window without starting it; it is not a comparison against a reference.
/// </summary>
[Collection("window")]
public class WindowSmokeTests
{
    private readonly StaFixture _sta;

    public WindowSmokeTests(StaFixture sta) => _sta = sta;

    /// <summary>Catches the binding errors WPF otherwise writes only to the debugger's output.</summary>
    private sealed class BindingErrors : IDisposable
    {
        private readonly StringBuilder _sb = new();
        private readonly TraceListener _listener;
        private readonly SourceLevels _before;

        internal BindingErrors()
        {
            PresentationTraceSources.Refresh();
            _before = PresentationTraceSources.DataBindingSource.Switch.Level;
            PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
            _listener = new TextWriterTraceListener(new StringWriter(_sb));
            PresentationTraceSources.DataBindingSource.Listeners.Add(_listener);
        }

        internal string Text
        {
            get
            {
                _listener.Flush();
                return _sb.ToString();
            }
        }

        public void Dispose()
        {
            PresentationTraceSources.DataBindingSource.Listeners.Remove(_listener);
            PresentationTraceSources.DataBindingSource.Switch.Level = _before;
            _listener.Dispose();
        }
    }

    /// <summary>
    /// Lays an element out at a size, renders it to a bitmap and, with DARKSCHECK_DUMP_SCREENS
    /// set, saves it under <paramref name="name"/>; About's fit tests lay out the same way.
    /// </summary>
    internal static void Render(FrameworkElement el, int w = 1360, int h = 820, string? name = null)
    {
        el.Measure(new Size(w, h));
        el.Arrange(new Rect(0, 0, w, h));
        el.UpdateLayout();
        if (name is not null && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DARKSCHECK_DUMP_SCREENS")))
        {
            // the rows' runs are rebuilt at DataBind priority (Emphasis): a PNG for the eye waits for them
            el.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
        }

        RenderTargetBitmap bmp = new(w, h, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(el);

        Assert.Equal(w, bmp.PixelWidth);
        Dump(bmp, name);
    }

    private static void Dump(RenderTargetBitmap bmp, string? name)
    {
        string? dir = Environment.GetEnvironmentVariable("DARKSCHECK_DUMP_SCREENS");
        if (string.IsNullOrEmpty(dir) || name is null)
        {
            return;
        }

        Directory.CreateDirectory(dir);
        PngBitmapEncoder enc = new();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using FileStream fs = File.Create(Path.Combine(dir, name + ".png"));
        enc.Save(fs);
    }

    /// <summary>The window before any folder: the empty state, nothing else.</summary>
    [Fact]
    public void TheMainWindowLoadsAndRendersEmpty()
        => _sta.Invoke(() =>
        {
            using BindingErrors errors = new();
            MainWindow w = new();
            Render((FrameworkElement)w.Content, name: "window-empty");
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
        });

    /// <summary>
    /// Check 9's card with lights: the dropdown of the stack's limit above the five-column table,
    /// and a pick made on the rendered ComboBox itself.
    /// </summary>
    [Fact]
    public async Task R123_TheDropdownOfCheckNineStandsInItsCardAndJudgesAgain()
    {
        // twenty darks of noise 4 with five lights of noise 6: enough at 10 %, few at 5 % (R-024)
        using TestSettings.Own _ = new();
        using SessionFixture f = new SessionFixture()
            .WithDarkSeries(20, i => new SyntheticDark { Seed = 100 + i, Noise = 4, Hot = SyntheticLight.Lattice })
            .WithLights(5, i => new SyntheticLight { Seed = 300 + i, Hot = SyntheticLight.Lattice, Stars = SyntheticLight.ThreeStars });
        await _sta.InvokeAsync(async () =>
        {
            MainViewModel vm = new();
            await vm.OpenAsync(f.Root);
            using BindingErrors errors = new();
            SummaryView view = new() { DataContext = vm };
            Render(view, h: 2600, name: "tab-summary-stack-limit-10");

            // one dropdown on the whole tab, with the core's two limits and 10 % selected; the table under it has its five columns
            ComboBox box = Descendants(view).OfType<ComboBox>().Single(c => c.DataContext is RowVm { HasChoice: true });
            Assert.Equal(["5 %", "10 %"], box.Items.Cast<string>());
            Assert.Equal(1, box.SelectedIndex);
            Assert.Equal("fata de un master dark ideal, stack-ul poate fi mai zgomotos cu cel mult:", System.Windows.Automation.AutomationProperties.GetName(box));
            Assert.Contains(Descendants(view).OfType<TextBlock>(), t => t.Text == "stack mai zgomotos cu");
            Assert.Contains(Descendants(view).OfType<TextBlock>(), t => t.Text == "20 (acum)");

            // picking 5 % in the dropdown itself: the card is drawn again with the new verdict and the option kept
            box.SelectedIndex = 0;
            Assert.Equal(0.05, vm.Result!.Verdicts.Enough.Stack!.Limit);
            Render(view, h: 2600, name: "tab-summary-stack-limit-5");
            // the rows' runs are rebuilt at DataBind priority (Emphasis): the new verdict's text waits for them
            view.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
            ComboBox again = Descendants(view).OfType<ComboBox>().Single(c => c.DataContext is RowVm { HasChoice: true });
            Assert.Equal(0, again.SelectedIndex);
            Assert.Contains(Descendants(view).OfType<TextBlock>(), t => t.Text.Contains("peste limita de 5 %", StringComparison.Ordinal));
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
        });
    }

    /// <summary>
    /// Darks at ISO 400 with lights at ISO 800 (CR-006): check 1's match and check 2's verdict are the
    /// core's alert rows, and the window draws them large and in the theme's red; the other rows stay as they were.
    /// </summary>
    [Fact]
    public async Task R124_DarksThatDoNotHaveTheLightsSettingsStandOutLargeAndRed()
    {
        using TestSettings.Own _ = new();
        using SessionFixture f = new SessionFixture()
            .WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticLight.Lattice })
            .WithLights(3, i => new SyntheticLight { Seed = 300 + i, Hot = SyntheticLight.Lattice, HotFactor = 2, Stars = SyntheticLight.ThreeStars }, iso: 800);
        await _sta.InvokeAsync(async () =>
        {
            MainViewModel vm = new();
            await vm.OpenAsync(f.Root);
            Assert.Equal(["potrivire"], vm.SessionRows.Where(r => r.Alert).Select(r => r.Label));
            RowVm verdict = Assert.Single(vm.LightRows, r => r.Alert);
            Assert.Equal("verdict", verdict.Label);
            Assert.StartsWith("nu scadea dark-ul asa cum e", verdict.Rest, StringComparison.Ordinal);

            using BindingErrors errors = new();
            SummaryView view = new() { DataContext = vm };
            Render(view, h: 2600, name: "tab-summary-other-settings");
            // the rows' runs are built at DataBind priority (Emphasis)
            view.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
            Color bad = ((SolidColorBrush)view.FindResource("BadBr")).Color;
            List<TextBlock> texts = Descendants(view).OfType<TextBlock>().ToList();
            string match = "dark-urile (120.0 s, ISO 400) nu au setarile lights-urilor (120.0 s, ISO 800)", advice = "nu scadea dark-ul asa cum e";
            foreach (string start in (string[])[match, advice])
            {
                TextBlock alert = texts.First(t => t.Text.StartsWith(start, StringComparison.Ordinal));
                Assert.Equal(bad, ((SolidColorBrush)alert.Foreground).Color);
                Assert.Equal(16, alert.FontSize);
                Assert.Equal(FontWeights.SemiBold, alert.FontWeight);
            }

            // the verdict word of an alert row sits on the red chip, 14 px
            TextBlock chip = texts.First(t => t.Text == "ATENTIE" && t.FontSize == 14);
            Assert.Equal(bad, ((SolidColorBrush)((Border)VisualTreeHelper.GetParent(chip)).Background).Color);
            // check 2's verdict at other settings opens with REFA, on the same red chip (ADR 0070)
            TextBlock redo = texts.First(t => t.Text == "REFA" && t.FontSize == 14);
            Assert.Equal(bad, ((SolidColorBrush)((Border)VisualTreeHelper.GetParent(redo)).Background).Color);

            // an ordinary row keeps the theme's text
            RowVm plain = vm.SessionRows.First(r => !r.Alert && !r.HasVerdict);
            TextBlock ordinary = texts.First(t => t.Text == plain.Rest);
            Assert.NotEqual(bad, ((SolidColorBrush)ordinary.Foreground).Color);
            Assert.True(ordinary.FontSize < 16, $"font size {ordinary.FontSize}");
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
        });
    }

    [Fact]
    public async Task R071_EveryColumnHeaderOfTheTablesHasAHint()
    {
        // with a result, as the tabs are seen: the hints of zgomot and >20 name the series' pixels (R-083)
        using TestSettings.Own _ = new();
        using SessionFixture f = WindowFixture.Session();
        await _sta.InvokeAsync(async () =>
        {
            MainViewModel vm = new();
            await vm.OpenAsync(f.Root);
            Assert.True(vm.HasResult);
            foreach (FrameworkElement view in new FrameworkElement[] { new FramesView { DataContext = vm }, new LightsView { DataContext = vm } })
            {
                Render(view);
                Style head = (Style)view.FindResource("Head"), leftHead = (Style)view.FindResource("LeftHead");
                // the header TextBlocks: the two header styles, with a text
                List<TextBlock> headers = Descendants(view).OfType<TextBlock>().Where(t => (t.Style == head || t.Style == leftHead) && !string.IsNullOrEmpty(t.Text)).ToList();
                Assert.True(headers.Count >= 10, $"{view.GetType().Name}: {headers.Count} headers");
                Assert.All(headers, t => Assert.False(string.IsNullOrWhiteSpace(t.ToolTip as string), $"{view.GetType().Name}: column '{t.Text}' has no hint"));
            }
        });
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject d)
    {
        int n = VisualTreeHelper.GetChildrenCount(d);
        for (int i = 0; i < n; i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(d, i);
            yield return child;
            foreach (DependencyObject grandchild in Descendants(child))
            {
                yield return grandchild;
            }
        }
    }

    [Fact]
    public void TheAboutWindowLoadsAndRenders()
        => _sta.Invoke(() =>
        {
            using BindingErrors errors = new();
            AboutWindow about = new(new Rect(0, 0, 1920, 1040));

            // The content, not the window: an unshown Window renders transparent, while the
            // root panel inherits the DataContext and goes through the same bindings. Tall
            // enough for all six components without scrolling, so the dump shows them all.
            Render((FrameworkElement)about.Content, 600, 1100, "about");
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);

            BitmapSource logo = Assert.IsAssignableFrom<BitmapSource>(about.Logo.Source);
            Assert.Equal(256, logo.PixelWidth);
        });

    /// <summary>
    /// Every tab with a real result in it (R-071): an empty tab would render with half its
    /// templates wrong; only with data are all the bindings touched. The session has biases,
    /// lights and a partner, so every card and every chart has something to draw.
    /// </summary>
    [Fact]
    public async Task R071_EveryTabRendersWithRealResultsAndNoBindingErrors()
    {
        using TestSettings.Own _ = new();
        using SessionFixture f = WindowFixture.Session();
        using SessionFixture p = WindowFixture.Partner();
        MainViewModel vm = new() { Partner = p.Root };

        await _sta.InvokeAsync(async () =>
        {
            await vm.OpenAsync(f.Root);
            Assert.True(vm.HasResult);
            Assert.NotNull(vm.Result!.Partner);

            using BindingErrors errors = new();
            Render((FrameworkElement)new MainWindow(vm).Content, name: "window");
            Render(new SummaryView { DataContext = vm }, h: 1800, name: "tab-summary");
            Render(new FramesView { DataContext = vm }, name: "tab-frames");
            Render(new MapsView { DataContext = vm }, name: "tab-maps");
            Render(new HotPixelsView { DataContext = vm }, name: "tab-hot");
            Render(new LightsView { DataContext = vm }, h: 1000, name: "tab-lights");
            Render(new IndexView { DataContext = vm }, name: "tab-index");
            Render(new ScaleView { DataContext = vm }, h: 1400, name: "tab-scale");

            // the emphasis draws a row's bold parts as bold runs (R-071, ADR 0016)
            TextBlock block = new();
            List<string> boldParts = ["1.43 ADU"];
            Emphasis.SetBold(block, boldParts);
            Emphasis.SetText(block, "30 cadre -> 1.43 ADU zgomot");
            // the rebuild is deferred to the end of the binding pass, so the two properties cost one rebuild
            block.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
            Assert.Equal(3, block.Inlines.Count);
            Assert.Equal(FontWeights.Bold, ((System.Windows.Documents.Run)block.Inlines.ElementAt(1)).FontWeight);
            Assert.Equal("1.43 ADU", ((System.Windows.Documents.Run)block.Inlines.ElementAt(1)).Text);

            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
        });
    }

    /// <summary>A library without biases or lights: the maps say why, the lights tab has one row (R-071).</summary>
    [Fact]
    public async Task R071_ALibraryRendersWithTheEmptyMapsAndTheLightsNote()
    {
        using TestSettings.Own _ = new();
        using SessionFixture f = new SessionFixture().WithDarkSeries(4, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticLight.Lattice }, inSubfolder: false);
        MainViewModel vm = new();

        await _sta.InvokeAsync(async () =>
        {
            await vm.OpenAsync(f.Root);
            Assert.True(vm.HasResult);

            using BindingErrors errors = new();
            Render(new MapsView { DataContext = vm }, name: "tab-maps-library");
            Render(new LightsView { DataContext = vm }, name: "tab-lights-library");
            Render(new IndexView { DataContext = vm }, name: "tab-index-library");
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
        });
    }

    /// <summary>A library given another session's lights: the Lights tab draws its card with the chosen folder, check 2 and the table (R-122, R-055).</summary>
    [Fact]
    public async Task R122_ALibraryWithChosenLightsRendersTheLightsTab()
    {
        using TestSettings.Own _ = new();
        using SessionFixture f = new SessionFixture().WithDarkSeries(4, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticLight.Lattice }, inSubfolder: false);
        using SessionFixture s = WindowFixture.Session(lights: 3);
        MainViewModel vm = new();

        await _sta.InvokeAsync(async () =>
        {
            vm.LightsFrom = s.LightsDir;
            await vm.OpenAsync(f.Root);
            Assert.True(vm.HasResult);
            Assert.Equal(3, vm.Lights.Count);

            using BindingErrors errors = new();
            Render(new LightsView { DataContext = vm }, h: 1000, name: "tab-lights-from");
            Render(new IndexView { DataContext = vm }, name: "tab-index-lights-from");
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
        });
    }

    /// <summary>A series with frames off its end: the tinted rows, the bold `sfarsit` cells and the notes under them render without a binding error (R-071, R-023).</summary>
    [Fact]
    public async Task R071_TheFramesOffTheEndOfTheSeriesRenderWithTheirNotes()
    {
        using TestSettings.Own _ = new();
        (int X, int Y, double Adu)[] hot = Enumerable.Range(0, 10).Select(k => (60 + 7 * k, 100 + 5 * k, 300.0)).ToArray();
        using SessionFixture f = new SessionFixture().WithDarkSeries(12, i => new SyntheticDark { Seed = 100 + i, Hot = hot, HotFactor = 1.2 - 0.4 * Math.Exp(-i / 3.0) });
        MainViewModel vm = new();

        await _sta.InvokeAsync(async () =>
        {
            await vm.OpenAsync(f.Root);
            Assert.True(vm.HasResult);
            Assert.Equal(2, vm.Frames.Count(r => r.Off));

            using BindingErrors errors = new();
            FramesView view = new() { DataContext = vm };
            Render(view, name: "tab-frames-off");
            TextBlock[] notes = Descendants<TextBlock>(view).Where(t => t.Text.StartsWith("de aruncat: pixelii fierbinti", StringComparison.Ordinal) && t.Visibility == Visibility.Visible).ToArray();
            Assert.Equal(2, notes.Length);
            Grid row = (Grid)notes[0].Parent;
            Assert.Equal(vm.Frames[0].Note, row.ToolTip);
            Assert.Equal(DarkReport.EndColumnTip, vm.EndHeaderTip);
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
        });
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        int n = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < n; i++)
        {
            DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (child is T t)
            {
                yield return t;
            }

            foreach (T d in Descendants<T>(child))
            {
                yield return d;
            }
        }
    }

    /// <summary>
    /// The Lights tab scrolls as one page to every row of check 2 and of the lights table
    /// (R-129, CR-023), at the size the tab has in a window of 1360 x 820 (1344 x 673) and in one
    /// of the minimum size, 1180 x 560 (1164 x 408), in both languages. Until 2026-11-22 the tab
    /// had no scroll: at the first size check 2's rows from `what is left` down, the verdict
    /// included, were cut off, and the lights table had no height at either. Here the page is
    /// longer than the view, holds every row whole, shows the first at the top and, scrolled to
    /// its end, the table's last.
    /// </summary>
    [Theory]
    [InlineData(true, 1344, 673)]
    [InlineData(false, 1344, 673)]
    [InlineData(true, 1164, 408)]
    [InlineData(false, 1164, 408)]
    public async Task R129_TheLightsTabScrollsToEveryRowOfCheckTwoAndOfTheLightsTable(bool english, int width, int height)
    {
        using TestSettings.Own _ = new();
        using SessionFixture f = WindowFixture.Session();

        await _sta.InvokeAsync(async () =>
        {
            using (Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian))
            {
                MainViewModel vm = new();
                await vm.OpenAsync(f.Root);
                Assert.True(vm.HasLights);

                using BindingErrors errors = new();
                LightsView view = new() { DataContext = vm };
                Render(view, width, height, "tab-lights-" + (english ? "en" : "ro") + "-" + width);
                ScrollViewer page = Assert.IsType<ScrollViewer>(view.Content);
                FrameworkElement content = (FrameworkElement)page.Content;
                List<ContentPresenter> rows = Descendants<ContentPresenter>(view).Where(p => p.Content is RowVm or LightRowVm).ToList();
                Assert.Equal(vm.LightRows.Count + vm.Lights.Count, rows.Count);
                Assert.Equal(9, vm.LightRows.Count);
                Assert.Equal(4, vm.Lights.Count);

                Assert.True(page.ScrollableHeight > 0, "the page is not longer than the view");
                Assert.Single(Descendants<ScrollViewer>(view));
                double above = 0;
                foreach (ContentPresenter row in rows)
                {
                    Assert.True(row.ActualHeight > 0, "a row has no height");
                    double top = row.TranslatePoint(new Point(0, 0), content).Y;
                    Assert.True(top >= above - 0.5, $"a row starts at {top:F2}, above the end of the one before it at {above:F2}");
                    above = top + row.ActualHeight;
                    Assert.True(above <= page.ExtentHeight, "a row ends outside the page");
                }

                // at the top the first row of check 2 is in view; the table's last row is not yet
                Assert.InRange(rows[0].TranslatePoint(new Point(0, rows[0].ActualHeight), view).Y, 0, height);
                Assert.True(rows[^1].TranslatePoint(new Point(0, rows[^1].ActualHeight), view).Y > height);

                page.ScrollToVerticalOffset(page.ScrollableHeight);
                view.UpdateLayout();
                Assert.Equal(page.ScrollableHeight, page.VerticalOffset, 3);
                Assert.InRange(rows[^1].TranslatePoint(new Point(0, rows[^1].ActualHeight), view).Y, 0, height);
                Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
            }
        });
    }

    /// <summary>
    /// The frames table shows every column, the reason of a frame that was skipped or could not
    /// be read, and its note (R-130, CR-024), at the width the tab has in a window 1360 wide
    /// (1344) and in one of the minimum width, 1180 (1164), in both languages, and low enough
    /// for the rows to need their scroll bar, which takes 17 px of the width. Until 2026-11-22
    /// the columns needed 796 px of the 752 the table had at 1360: `>20` was cut off, and the
    /// note and the reasons, in a thirteenth column that took what was left, had no width at all.
    /// Here each of the twelve headers ends inside the card, each row's cells stand under their
    /// headers and end inside the rows' view, the reasons and the note are whole on lines of
    /// their own, and the charts' column is still inside the tab.
    /// </summary>
    [Theory]
    [InlineData(true, 1344)]
    [InlineData(false, 1344)]
    [InlineData(true, 1164)]
    [InlineData(false, 1164)]
    public async Task R130_TheFramesTableShowsEveryColumnTheReasonsAndItsNote(bool english, int width)
    {
        using TestSettings.Own _ = new();
        using SessionFixture f = WindowFixture.Session();
        // a seventh dark, first by name, that cannot be read
        File.WriteAllBytes(Path.Combine(f.DarksDir, "DSC_0000.fit"), new byte[100]);

        await _sta.InvokeAsync(async () =>
        {
            using (Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian))
            {
                // four frames kept in memory at most: some of the seven are skipped
                MainViewModel vm = new() { MaxFramesText = "4" };
                await vm.OpenAsync(f.Root);
                Assert.True(vm.HasResult);
                List<string> reasons = vm.Frames.Select(r => r.Error ?? r.Skipped).OfType<string>().ToList();
                Assert.Contains(vm.Frames, r => r.Error is not null);
                Assert.Contains(vm.Frames, r => r.Skipped is not null);
                Assert.False(string.IsNullOrWhiteSpace(vm.FrameTableNote));

                using BindingErrors errors = new();
                FramesView view = new() { DataContext = vm };
                Render(view, width, 260, "tab-frames-" + (english ? "en" : "ro") + "-" + width);
                Grid tab = (Grid)view.Content;
                Border card = (Border)tab.Children[0];
                double inside = card.ActualWidth - card.Padding.Right - card.BorderThickness.Right;

                // the two columns of the tab lie inside it: the charts are not pushed out
                Assert.True(tab.ColumnDefinitions.Sum(c => c.ActualWidth) <= tab.ActualWidth + 0.5, "the tab's columns are wider than the tab");
                Assert.True(tab.ColumnDefinitions[1].ActualWidth >= 318);

                // every header ends inside the card
                Style head = (Style)view.FindResource("Head"), leftHead = (Style)view.FindResource("LeftHead");
                List<TextBlock> headers = Descendants<TextBlock>(card).Where(t => (t.Style == head || t.Style == leftHead) && !string.IsNullOrEmpty(t.Text)).ToList();
                Assert.Equal(12, headers.Count);
                Grid headGrid = (Grid)headers[0].Parent;
                Assert.Equal(12, headGrid.ColumnDefinitions.Count);
                double headLeft = headGrid.TranslatePoint(new Point(0, 0), card).X;
                double columns = headGrid.ColumnDefinitions.Sum(c => c.ActualWidth);
                Assert.True(headLeft + columns <= inside + 0.5, $"the headers end at {headLeft + columns:F1}, the card's inside at {inside:F1}");

                // the rows need their scroll bar here, and still every cell stands under its header and in view
                ScrollViewer rowsView = Descendants<ScrollViewer>(card).Single();
                Assert.Equal(Visibility.Visible, rowsView.ComputedVerticalScrollBarVisibility);
                double viewRight = rowsView.TranslatePoint(new Point(rowsView.ViewportWidth, 0), card).X;
                List<Grid> rows = Descendants<ContentPresenter>(rowsView).Where(p => p.Content is FrameRowVm).Select(p => Descendants<Grid>(p).First()).ToList();
                Assert.Equal(vm.Frames.Count, rows.Count);
                foreach (Grid row in rows)
                {
                    double left = row.TranslatePoint(new Point(0, 0), card).X;
                    Assert.Equal(headLeft, left, 1.0);
                    Assert.Equal(headGrid.ColumnDefinitions.Select(c => c.ActualWidth), row.ColumnDefinitions.Select(c => c.ActualWidth));
                    Assert.True(left + columns <= viewRight + 0.5, $"a row's cells end at {left + columns:F1}, the rows' view at {viewRight:F1}");
                }

                // each reason is whole, on a line under its frame's cells, inside the rows' view
                foreach (string reason in reasons.Distinct())
                {
                    List<TextBlock> shown = Descendants<TextBlock>(rowsView).Where(t => t.Text == reason && t.Visibility == Visibility.Visible).ToList();
                    Assert.Equal(reasons.Count(r => r == reason), shown.Count);
                    foreach (TextBlock t in shown)
                    {
                        Assert.Equal(TextWrapping.Wrap, t.TextWrapping);
                        Assert.Equal(TextTrimming.None, t.TextTrimming);
                        Assert.True(t.ActualWidth > 0 && t.ActualHeight > 0, "a reason has no room");
                        Assert.Equal(2, Grid.GetRow(t));
                        Assert.True(t.TranslatePoint(new Point(t.ActualWidth, 0), card).X <= viewRight + 0.5, "a reason ends outside the rows' view");
                    }
                }

                // the note is whole, under the title, inside the card
                TextBlock note = Descendants<TextBlock>(card).Single(t => t.Text == vm.FrameTableNote);
                Assert.Equal(TextWrapping.Wrap, note.TextWrapping);
                Assert.Equal(TextTrimming.None, note.TextTrimming);
                Assert.True(note.ActualWidth > 0 && note.ActualHeight > 0, "the note has no room");
                Assert.True(note.TranslatePoint(new Point(note.ActualWidth, 0), card).X <= inside + 0.5, "the note ends outside the card");
                Assert.True(note.TranslatePoint(new Point(0, 0), card).Y < headGrid.TranslatePoint(new Point(0, 0), card).Y, "the note is not above the headers");
                Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
            }
        });
    }

    /// <summary>The problem card, when the folder cannot be analysed (R-070).</summary>
    [Fact]
    public async Task R070_TheProblemCardRendersForAFolderThatCannotBeAnalysed()
    {
        using TempWorkspace ws = new();
        MainViewModel vm = new();

        await _sta.InvokeAsync(async () =>
        {
            await vm.OpenAsync(Path.Combine(ws.Dir, "missing"));
            Assert.True(vm.HasProblem);

            using BindingErrors errors = new();
            Render((FrameworkElement)new MainWindow(vm).Content, name: "window-problem");
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
        });
    }

    /// <summary>
    /// In the window, a click on Stop during a run puts the stopping line on the wait screen and
    /// disables both Stop buttons, the top bar's and the wait screen's, until the run has
    /// returned (R-128, CR-022); before the click both work.
    /// </summary>
    [Fact]
    public async Task R128_AClickOnStopShowsTheStoppingLineAndDisablesBothStopButtons()
    {
        using TestSettings.Own _ = new();
        using SessionFixture f = WindowFixture.Session();

        await _sta.InvokeAsync(async () =>
        {
            using BindingErrors errors = new();
            MainViewModel vm = new();
            MainWindow w = new(vm);
            FrameworkElement content = (FrameworkElement)w.Content;
            Task run = vm.OpenAsync(f.Root);
            try
            {
                Render(content, name: "window-running");
                List<Button> stops = Descendants<Button>(content).Where(b => b.Content as string == "Opreste").ToList();
                Assert.Equal(2, stops.Count);
                Assert.All(stops, b => Assert.True(b.IsEnabled));

                stops[0].RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Render(content, name: "window-stopping");

                Assert.True(vm.IsRunning);
                Assert.All(stops, b => Assert.False(b.IsEnabled));
                Assert.Contains(Descendants<TextBlock>(content), t => t.Text == "Se opreste... Cadrele la care se lucreaza acum se termina intai.");
            }
            finally
            {
                vm.CancelPending();
                await run;
            }

            Assert.All(Descendants<Button>(content).Where(b => b.Content as string == "Opreste"), b => Assert.False(b.IsEnabled));
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
        });
    }

    /// <summary>The chart alone, with gaps (NaN), guides and a reference series: the drawing code has its own branches.</summary>
    [Fact]
    public void TheChartRendersWithGapsGuidesAndAReference()
        => _sta.Invoke(() =>
        {
            List<ChartPoint> pts = [new(1, 2.0, "1", VerdictPalette.Good), new(2, double.NaN, "2", VerdictPalette.Neutral), new(3, 3.5, "3", VerdictPalette.Bad, "tip")];
            List<ChartPoint> reference = [new(1, 2.2, "1", VerdictPalette.Neutral), new(3, 3.0, "3", VerdictPalette.Neutral)];
            List<GuideLine> guides = [new(3.0, "limit", VerdictPalette.Warn)];
            Render(new SeriesChart { Points = pts, Guides = guides, Reference = reference, Title = "ADU" }, 600, 200, "chart-line");
            Render(new SeriesChart { Points = pts, Guides = guides, Bars = true, Minimum = 0 }, 600, 200, "chart-bars");
            Render(new SeriesChart(), 600, 200);
            SeriesChart chart = new() { Points = pts };
            Render(chart, 600, 200);
            Assert.NotNull(chart.PointAt(44 + 2));
        });
}
