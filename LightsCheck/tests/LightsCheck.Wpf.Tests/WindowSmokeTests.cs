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
using LightsCheck.Tests;

namespace LightsCheck.Wpf.Tests;

/// <summary>
/// The window really loads and really draws. The view-model tests check C#; XAML is checked
/// only at run time: a misnamed resource, a missing converter or a binding to a property that
/// does not exist pass the compiler and show when the window loads. Each test builds the
/// element, lays it out, renders it to a bitmap and asserts that no binding error was traced.
/// With LIGHTSCHECK_DUMP_SCREENS=&lt;folder&gt; each render is also saved as a PNG, to look at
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

    internal static void Render(FrameworkElement el, int w = 1360, int h = 820, string? name = null)
    {
        el.Measure(new Size(w, h));
        el.Arrange(new Rect(0, 0, w, h));
        el.UpdateLayout();

        RenderTargetBitmap bmp = new(w, h, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(el);

        Assert.Equal(w, bmp.PixelWidth);
        Dump(bmp, name);
    }

    private static void Dump(RenderTargetBitmap bmp, string? name)
    {
        string? dir = Environment.GetEnvironmentVariable("LIGHTSCHECK_DUMP_SCREENS");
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
    /// The "Despre" window: its own XAML, a template of the theme, the icon through a decoder
    /// and links bound to properties, all of which compile with a wrong name.
    /// </summary>
    [Fact]
    public void TheAboutWindowLoadsAndRenders()
        => _sta.Invoke(() =>
        {
            using BindingErrors errors = new();
            AboutWindow about = new(SystemParameters.WorkArea);

            // The content, not the window: an unshown Window renders transparent, while the
            // root panel inherits the DataContext and goes through the same bindings. 1000 DIP,
            // the whole content (950 to 978 with the six components of R-075, at 600 and 584 DIP
            // wide), so the render shows no scroll bar (R-076).
            Render((FrameworkElement)about.Content, 600, 1000, "about");
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);

            BitmapSource logo = Assert.IsAssignableFrom<BitmapSource>(about.Logo.Source);
            Assert.Equal(256, logo.PixelWidth);
        });

    /// <summary>
    /// Every tab with a real result in it (R-030): an empty tab would render with half its
    /// templates wrong; only with data are all the bindings touched. The frames tab also with
    /// the star cut-outs of a selected frame (R-031).
    /// </summary>
    [Fact]
    public async Task R030_EveryTabRendersWithRealResultsAndNoBindingErrors()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern, biases: 2);
        MainViewModel vm = new();

        await _sta.InvokeAsync(async () =>
        {
            await vm.OpenAsync(f.Root);
            Assert.True(vm.HasResult);

            using BindingErrors errors = new();
            Render((FrameworkElement)new MainWindow(vm).Content, name: "window");
            Render(new SummaryView { DataContext = vm }, h: 1400, name: "tab-summary");
            Render(new FramesView { DataContext = vm }, name: "tab-frames-none");
            Render(new DitherView { DataContext = vm }, h: 1200, name: "tab-dither");
            Render(new QualityView { DataContext = vm }, h: 1200, name: "tab-quality");
            Render(new RejectedView { DataContext = vm }, name: "tab-rejected");

            vm.SelectedFrame = vm.Frames[2];
            await vm.CropsPending;
            Assert.NotEmpty(vm.Crops);
            Render(new FramesView { DataContext = vm }, name: "tab-frames");

            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
        });
    }

    /// <summary>
    /// The chart of the distances to the nearest other frame draws the 10 px line alone: its
    /// figures are not moves, so the step chart's `move >= 5 px` line has no place on it
    /// (R-030, CR-027 of the review of 2026-11-13). Read from the charts of the rendered tab,
    /// since the mistake was in the view's binding.
    /// </summary>
    [Fact]
    public async Task R030_TheNearestFrameChartDrawsThe10PxLineAlone()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern, biases: 2);
        MainViewModel vm = new();

        await _sta.InvokeAsync(async () =>
        {
            await vm.OpenAsync(f.Root);
            DitherView view = new() { DataContext = vm };
            Render(view, h: 1200);

            List<SeriesChart> charts = VisualDescendants(view).OfType<SeriesChart>().ToList();
            SeriesChart steps = Assert.Single(charts, c => ReferenceEquals(c.Points, vm.StepPoints));
            SeriesChart nearest = Assert.Single(charts, c => ReferenceEquals(c.Points, vm.NearestPoints));

            Assert.Equal([LightsCheck.Core.Th.DitherStep, LightsCheck.Core.Th.CoverageLoose], steps.Guides!.Select(g => g.Value));
            GuideLine line = Assert.Single(nearest.Guides!);
            Assert.Equal(LightsCheck.Core.Th.CoverageLoose, line.Value);
            Assert.Equal(steps.Guides![1].Label, line.Label);
        });
    }

    /// <summary>Every element under <paramref name="parent"/> in the visual tree, depth first.</summary>
    private static IEnumerable<DependencyObject> VisualDescendants(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);
            yield return child;
            foreach (DependencyObject below in VisualDescendants(child))
            {
                yield return below;
            }
        }
    }

    /// <summary>
    /// The SESSION card's first row, the total exposure, is bold and 2 px larger than the rows
    /// under it, its label and its value; the other rows stay as they were (R-086).
    /// </summary>
    [Fact]
    public async Task R086_TheTotalExposureRowIsBoldAndLarger()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern, biases: 2);
        MainViewModel vm = new();

        await _sta.InvokeAsync(async () =>
        {
            await vm.OpenAsync(f.Root);
            using BindingErrors errors = new();
            SummaryView view = new() { DataContext = vm };
            Render(view, h: 1400, name: "tab-summary-total");
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);

            List<TextBlock> texts = VisualDescendants(view).OfType<TextBlock>().ToList();
            TextBlock label = Assert.Single(texts, t => t.Text == "expunere totala");
            TextBlock value = Assert.Single(texts, t => t.Text == "16 min 0 s");
            TextBlock nextLabel = Assert.Single(texts, t => t.Text == "lights");
            TextBlock nextValue = Assert.Single(texts, t => t.Text.StartsWith("lights\\ (", StringComparison.Ordinal));
            Assert.Equal(FontWeights.Bold, label.FontWeight);
            Assert.Equal(FontWeights.Bold, value.FontWeight);
            Assert.Equal(14, label.FontSize);
            Assert.Equal(15, value.FontSize);
            Assert.Equal(FontWeights.Normal, nextLabel.FontWeight);
            Assert.Equal(FontWeights.Normal, nextValue.FontWeight);
            Assert.Equal(12, nextLabel.FontSize);
            Assert.Equal(13, nextValue.FontSize);
        });
    }

    /// <summary>The problem card, when the folder cannot be analysed (R-029).</summary>
    [Fact]
    public async Task R029_TheProblemCardRendersForAFolderThatCannotBeAnalysed()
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
    /// returned (R-097, CR-022); before the click both work.
    /// </summary>
    [Fact]
    public async Task R097_AClickOnStopShowsTheStoppingLineAndDisablesBothStopButtons()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern);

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
                List<Button> stops = VisualDescendants(content).OfType<Button>().Where(b => b.Content as string == "Opreste").ToList();
                Assert.Equal(2, stops.Count);
                Assert.All(stops, b => Assert.True(b.IsEnabled));

                stops[0].RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Render(content, name: "window-stopping");

                Assert.True(vm.IsRunning);
                Assert.All(stops, b => Assert.False(b.IsEnabled));
                Assert.Contains(VisualDescendants(content).OfType<TextBlock>(), t => t.Text == "Se opreste... Cadrele care se citesc acum se termina intai.");
            }
            finally
            {
                vm.CancelPending();
                await run;
            }

            Assert.All(VisualDescendants(content).OfType<Button>().Where(b => b.Content as string == "Opreste"), b => Assert.False(b.IsEnabled));
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
        });
    }

    /// <summary>
    /// The line of a changed pixel size shows in a band of its own under the top bar while the
    /// view-model has one, with its text, and takes no room otherwise (R-098, CR-023).
    /// </summary>
    [Fact]
    public async Task R098_TheLineOfAChangedPixelSizeShowsUnderTheTopBar()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern);
        MainViewModelTests.DropPixelSize(f);

        await _sta.InvokeAsync(async () =>
        {
            using BindingErrors errors = new();
            MainViewModel vm = new();
            MainWindow w = new(vm);
            FrameworkElement content = (FrameworkElement)w.Content;
            await vm.OpenAsync(f.Root);
            Render(content);
            Border band = Assert.IsType<Border>(w.FindName("PixelNoteBand"));
            FrameworkElement bar = (FrameworkElement)((Panel)content).Children[0];
            Assert.Equal(Visibility.Collapsed, band.Visibility);

            vm.PixelText = "4.30";
            Render(content, name: "window-pixel-changed");

            Assert.Equal(Visibility.Visible, band.Visibility);
            TextBlock line = Assert.IsType<TextBlock>(band.Child);
            Assert.NotNull(vm.PixelNote);
            Assert.Equal(vm.PixelNote, line.Text);
            Assert.True(band.ActualHeight > 0);
            Assert.Equal(bar.ActualHeight, band.TranslatePoint(new Point(0, 0), content).Y);

            vm.PixelText = "";
            Render(content);
            Assert.Equal(Visibility.Collapsed, band.Visibility);
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
        });
    }

    /// <summary>
    /// In the Frames tab the selected frame stays selected when an arrow changes (R-098): the
    /// list is handed a new table, which clears its selection, and the view-model selects the
    /// same frame's new row, whose cut-outs come back.
    /// </summary>
    [Fact]
    public async Task R098_TheFramesTabKeepsItsSelectedFrameWhenAnArrowChanges()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern);
        using TempWorkspace ws = new();
        string? previous = UserSettings.Path;
        UserSettings.Path = Path.Combine(ws.Dir, "settings.json");
        try
        {
            await _sta.InvokeAsync(async () =>
            {
                using BindingErrors errors = new();
                MainViewModel vm = new();
                await vm.OpenAsync(f.Root);
                FramesView view = new() { DataContext = vm };
                Render(view);
                ListBox list = Assert.Single(VisualDescendants(view).OfType<ListBox>());
                vm.SelectedFrame = vm.Frames[2];
                await vm.CropsPending;
                Render(view);
                Assert.Same(vm.Frames[2], list.SelectedItem);
                FrameRowVm old = vm.Frames[2];

                vm.EastArrow = "←";
                Render(view, name: "tab-frames-arrow-changed");

                Assert.NotSame(old, vm.Frames[2]);
                Assert.Same(vm.Frames[2], vm.SelectedFrame);
                Assert.Same(vm.Frames[2], list.SelectedItem);
                await vm.CropsPending;
                Assert.NotEmpty(vm.Crops);
                Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
            });
        }
        finally
        {
            UserSettings.Path = previous;
        }
    }

    /// <summary>
    /// After an arrow change the frame selected is still in sight (R-098): the Frames list is
    /// handed a new table and keeps the place it was scrolled to, so the row selected again
    /// lies where the old one did. Here the list is low enough to show four of the eight rows
    /// and is scrolled to its end, the last frame selected.
    /// </summary>
    [Fact]
    public async Task R098_TheSelectedFrameIsStillInSightAfterAnArrowChanges()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern);
        using TempWorkspace ws = new();
        string? previous = UserSettings.Path;
        UserSettings.Path = Path.Combine(ws.Dir, "settings.json");
        try
        {
            await _sta.InvokeAsync(async () =>
            {
                MainViewModel vm = new();
                await vm.OpenAsync(f.Root);
                FramesView view = new() { DataContext = vm };
                const int height = 190;
                Render(view, 1360, height);
                ListBox list = Assert.Single(VisualDescendants(view).OfType<ListBox>());
                ScrollViewer scroll = VisualDescendants(list).OfType<ScrollViewer>().First();
                Assert.True(scroll.ScrollableHeight > 0, "the list shows all its rows: nothing can go out of sight");

                // Whether the row selected lies whole inside what the list shows.
                string Sight()
                {
                    if (list.ItemContainerGenerator.ContainerFromItem(list.SelectedItem) is not FrameworkElement row)
                    {
                        return "the selected row is not drawn";
                    }

                    double top = row.TranslatePoint(new Point(0, 0), scroll).Y;
                    return top >= -0.5 && top + row.ActualHeight <= scroll.ActualHeight + 0.5 ? "in sight" : $"at {top:F0}..{top + row.ActualHeight:F0} of a list {scroll.ActualHeight:F0} high";
                }

                scroll.ScrollToVerticalOffset(scroll.ScrollableHeight);
                vm.SelectedFrame = vm.Frames[7];
                await vm.CropsPending;
                Render(view, 1360, height);
                double place = scroll.VerticalOffset;
                Assert.True(place > 0);
                Assert.Equal("in sight", Sight());

                vm.EastArrow = "←";
                Render(view, 1360, height);

                Assert.Same(vm.Frames[7], list.SelectedItem);
                Assert.Equal(place, scroll.VerticalOffset);
                Assert.Equal("in sight", Sight());
                await vm.CropsPending;
            });
        }
        finally
        {
            UserSettings.Path = previous;
        }
    }

    /// <summary>
    /// A wrong pixel size is marked in the window: a border in the theme's bad colour is drawn
    /// over the field's own and the field gets a tooltip that says what is wrong and what the
    /// run does; a blank field and a right value look as always (R-029, ADR 0063, CR-016). `4,5`
    /// is the case of a Romanian keyboard's decimal comma. The red border is an element of its
    /// own in the field's template, which no other trigger touches: WPF's stock template
    /// paints the field's border blue while the field has the keyboard or the pointer, so a red
    /// `BorderBrush` alone showed only once the user had left the field (the review of
    /// 2026-11-16). The tooltip shows while a run disables the field too. The field still
    /// hosts its text and is as high as the thread field beside it, which keeps the stock
    /// template, and the mark, when shown, lies exactly over the field, as thick as its border.
    /// A test cannot give an unshown window the keyboard or the pointer: that the mark stays
    /// under them rests on nothing else touching it.
    /// </summary>
    [Fact]
    public void R029_AWrongPixelSizeIsMarkedAndABlankOrRightOneIsNot()
        => _sta.Invoke(() =>
        {
            using BindingErrors errors = new();
            MainViewModel vm = new();
            MainWindow w = new(vm);
            FrameworkElement content = (FrameworkElement)w.Content;
            Render(content);
            TextBox field = Assert.Single(((StackPanel)w.FindName("PixelInput")).Children.OfType<TextBox>());
            static IEnumerable<Setter> Setters(TriggerBase t) => t switch
            {
                Trigger x => x.Setters.OfType<Setter>(),
                DataTrigger x => x.Setters.OfType<Setter>(),
                MultiTrigger x => x.Setters.OfType<Setter>(),
                MultiDataTrigger x => x.Setters.OfType<Setter>(),
                _ => [],
            };
            string triggers = string.Join("; ", field.Template.Triggers.Select(t => (t is Trigger p ? $"{p.Property.Name}={p.Value}" : t.GetType().Name) + " -> "
                + string.Join(", ", Setters(t).Select(s => $"{s.TargetName}.{s.Property.Name}={s.Value}"))));
            Assert.True(field.Template.FindName("wrong", field) is Border, "the field's template has no mark of its own for a wrong value; its triggers: " + triggers);
            Border mark = (Border)field.Template.FindName("wrong", field);
            Assert.Same(w.FindResource("BadBr"), mark.BorderBrush);
            Assert.False(mark.IsHitTestVisible);
            Assert.Single(field.Template.Triggers.SelectMany(Setters), s => s.TargetName == "wrong");
            Assert.True(ToolTipService.GetShowOnDisabled(field));
            Assert.IsType<ScrollViewer>(field.Template.FindName("PART_ContentHost", field));
            TextBox threads = Assert.Single(((StackPanel)w.FindName("ThreadsInput")).Children.OfType<TextBox>());
            Assert.True(field.ActualHeight > 0);
            Assert.Equal(threads.ActualHeight, field.ActualHeight);

            foreach ((string typed, bool wrong) in new[] { ("", false), ("4,5", true), ("4.5", false), ("abc", true), ("  ", false) })
            {
                vm.PixelText = typed;
                Render(content, name: typed == "4,5" ? "window-pixel-wrong" : null);

                Assert.Equal(wrong ? Visibility.Visible : Visibility.Collapsed, mark.Visibility);
                if (wrong)
                {
                    Assert.Equal(field.BorderThickness, mark.BorderThickness);
                    Assert.Equal(new Thickness(1), mark.BorderThickness);
                    Assert.Equal(field.RenderSize, mark.RenderSize);
                    Assert.Equal(new Point(0, 0), mark.TranslatePoint(new Point(0, 0), field));
                }

                Assert.Equal(wrong ? "Nu e un numar pozitiv (cu punct): marimea pixelului se ia ca si cum campul ar fi gol" : null, field.ToolTip);
            }

            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
        });

    /// <summary>
    /// The Dithering card's tables show a long cell whole and keep their columns in line
    /// (R-100, CR-025): a column is as wide as its widest cell and the 8 px after it, and
    /// never under 100 px, so the tables without a long cell stay as they were, 104 px from one
    /// column to the next, and in every table each title starts where its cells do. The first two tables are given
    /// the long cells of a real session, which the eight synthetic frames do not produce: a
    /// single move in Romanian, and an average move with its arcseconds, at 135 mm and at a
    /// long focal length. The text is measured in the cell's font and in the window's text
    /// formatting against the width of the cell's column.
    /// </summary>
    [Fact]
    public async Task R100_ADitheringTableShowsItsLongCellsWholeAndKeepsItsColumnsInLine()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern, biases: 2);

        await _sta.InvokeAsync(async () =>
        {
            MainViewModel vm = new();
            await vm.OpenAsync(f.Root);
            List<TableVm> tables = [.. vm.DitherTables];
            Assert.Equal(5, tables.Count);
            tables[0] = new TableVm(tables[0].Title, tables[0].Columns, [["o singura miscare", "-"]]);
            tables[1] = new TableVm(tables[1].Title, tables[1].Columns, [["in medie", "13.29 px = 81.2\""], ["in medie", "113.29 px = 1081.2\""], .. tables[1].Rows.Skip(1)]);
            typeof(MainViewModel).GetProperty(nameof(MainViewModel.DitherTables))!.SetValue(vm, tables);

            using BindingErrors errors = new();
            DitherView view = new() { DataContext = vm };
            TextOptions.SetTextFormattingMode(view, TextOptions.GetTextFormattingMode(new MainWindow(vm)));
            // The widths a table's cells share settle in a second layout pass, which WPF asks
            // for through the dispatcher: a shown window runs it by itself, a render in a test
            // has to let the dispatcher work and lay out again.
            Render(view, 1920, 1300);
            await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            Render(view, 1920, 1300, "tab-dither-long-cells");
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);

            FontFamily mono = (FontFamily)view.FindResource("MonoFont");
            ItemsControl host = Assert.Single(VisualDescendants(view).OfType<ItemsControl>(), ic => ReferenceEquals(ic.ItemsSource, tables));
            // The room a cell's text has: its column's width less the margin after the text
            // once the columns are sized by their cells, the cell's own fixed width before.
            static double Room(TextBlock tb) => VisualTreeHelper.GetParent(tb) is Grid g ? g.ColumnDefinitions[0].ActualWidth - tb.Margin.Right : tb.Width;
            // The first table's second column starts after the 119 px of `o singura miscare`,
            // the 8 px left after a cell's text and the 4 px between two columns.
            double[][] lefts = [[0, 131], [0, 104], [0, 104, 208, 312], [0, 104, 208, 312], [0, 104, 208, 312]];
            for (int t = 0; t < tables.Count; t++)
            {
                FrameworkElement table = (FrameworkElement)host.ItemContainerGenerator.ContainerFromIndex(t);
                double Left(TextBlock tb) => tb.TranslatePoint(new Point(0, 0), table).X;
                List<TextBlock> texts = VisualDescendants(table).OfType<TextBlock>().ToList();
                List<TextBlock> titles = texts.Where(tb => tb.FontSize == 11).ToList();
                List<TextBlock> cells = texts.Where(tb => tb.FontSize == 12 && tb.FontFamily.Equals(mono)).ToList();
                int columns = tables[t].Columns.Count;
                Assert.Equal(tables[t].Columns, titles.Select(tb => tb.Text));
                Assert.Equal(tables[t].Rows.SelectMany(r => r), cells.Select(tb => tb.Text));

                for (int i = 0; i < cells.Count; i++)
                {
                    TextBlock cell = cells[i];
                    TextBlock probe = new() { Text = cell.Text, FontFamily = cell.FontFamily, FontSize = cell.FontSize, FontWeight = cell.FontWeight, FontStyle = cell.FontStyle };
                    TextOptions.SetTextFormattingMode(probe, TextOptions.GetTextFormattingMode(cell));
                    probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    Assert.True(probe.DesiredSize.Width <= Room(cell), $"{probe.DesiredSize.Width:F0} px of text in a cell of {Room(cell):F0} px, table {t + 1}: {cell.Text}");
                    Assert.True(Math.Abs(Left(cell) - lefts[t][i % columns]) <= 0.5, $"table {t + 1}, column {i % columns + 1}: the cell '{cell.Text}' starts at {Left(cell):F1}, not at {lefts[t][i % columns]:F1}");
                }

                for (int j = 0; j < columns; j++)
                {
                    Assert.True(Math.Abs(Left(titles[j]) - lefts[t][j]) <= 0.5, $"table {t + 1}: the title '{titles[j].Text}' starts at {Left(titles[j]):F1}, not at {lefts[t][j]:F1}");
                    Assert.True(titles[j].ActualWidth <= 100.5, $"table {t + 1}: the title '{titles[j].Text}' is {titles[j].ActualWidth:F0} px wide");
                }
            }

            // The fourth table's long titles still wrap: its title row is two lines high.
            FrameworkElement fourth = (FrameworkElement)host.ItemContainerGenerator.ContainerFromIndex(3);
            List<TextBlock> wrapped = VisualDescendants(fourth).OfType<TextBlock>().Where(tb => tb.FontSize == 11).ToList();
            FrameworkElement second = (FrameworkElement)host.ItemContainerGenerator.ContainerFromIndex(1);
            TextBlock oneLine = VisualDescendants(second).OfType<TextBlock>().First(tb => tb.FontSize == 11);
            Assert.True(wrapped[1].ActualHeight > 1.5 * oneLine.ActualHeight, $"the title '{wrapped[1].Text}' is {wrapped[1].ActualHeight:F0} px high, a one-line title {oneLine.ActualHeight:F0}");
        });
    }

    /// <summary>The charts alone, with gaps (NaN) and guides: the drawing code has its own branches.</summary>
    [Fact]
    public void TheChartsRenderWithGapsAndGuides()
        => _sta.Invoke(() =>
        {
            List<ChartPoint> pts = [new(1, 2.0, "1", VerdictPalette.Good), new(2, double.NaN, "2", VerdictPalette.Neutral), new(3, 3.5, "3", VerdictPalette.Bad)];
            List<GuideLine> guides = [new(3.0, "limit", VerdictPalette.Warn)];
            Render(new SeriesChart { Points = pts, Guides = guides, Title = "px" }, 600, 200, "chart-line");
            Render(new SeriesChart { Points = pts, Guides = guides, Bars = true, Minimum = 0 }, 600, 200, "chart-bars");
            Render(new DitherMap { Points = pts, XLabel = "X", YLabel = "Y" }, 400, 400, "chart-map");
            Render(new SeriesChart(), 600, 200);
            Render(new DitherMap(), 400, 400);
        });

    /// <summary>
    /// On a bar chart every bar stands inside the plot, between the y axis and the plot's right
    /// edge (R-102, CR-035 of the review of 2026-11-13): the first and the last frame's bars were
    /// centred on the two ends, so half of each was drawn over the axis's labels and past the
    /// chart, 24 px of it with 8 frames and 95 px, half of a bar 190 px wide, with 2. The bars follow each
    /// other without touching, none is wider than 40 px, and the point under the middle of a bar
    /// is that bar's frame, the first and the last included, so each tooltip stays on its bar.
    /// With more frames than the plot has room for, the bars run into each other but still not
    /// out of the plot.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(8)]
    [InlineData(87)]
    [InlineData(600)]
    public void R102_EveryBarStandsInsideThePlot(int frames)
        => _sta.Invoke(() =>
        {
            List<ChartPoint> pts = Enumerable.Range(1, frames)
                .Select(i => new ChartPoint(i, 5 + i % 7, i.ToString(System.Globalization.CultureInfo.InvariantCulture), VerdictPalette.Warn)).ToList();
            SeriesChart chart = new() { Points = pts, Bars = true, Minimum = 0 };
            Assert.Empty(chart.BarRects);
            Render(chart, 600, 200, "chart-bars-" + frames.ToString(System.Globalization.CultureInfo.InvariantCulture));

            Rect plot = chart.PlotArea;
            Assert.Equal(new Rect(44, 10, 600 - 44 - 12, 200 - 10 - 22), plot);
            IReadOnlyList<Rect> bars = chart.BarRects;
            Assert.Equal(frames, bars.Count);
            for (int i = 0; i < bars.Count; i++)
            {
                Assert.True(bars[i].Left >= plot.Left - 1e-6 && bars[i].Right <= plot.Right + 1e-6, $"bar {i + 1} of {frames} runs from {bars[i].Left:F1} to {bars[i].Right:F1}, the plot from {plot.Left:F1} to {plot.Right:F1}");
                Assert.True(bars[i].Width > 0 && bars[i].Width <= 40 + 1e-6, $"bar {i + 1} of {frames} is {bars[i].Width:F1} px wide");
            }

            // 70 % of its slot wide, 2 px at least and 40 at most, in the middle of the slot. With
            // 600 frames a slot is under a pixel: the 2 px bars of the first and the last frame
            // are the two cut at the plot's edges.
            double slot = plot.Width / frames, width = Math.Clamp(0.7 * slot, 2, 40);
            for (int i = 0; i < bars.Count; i++)
            {
                if (frames == 600 && (i == 0 || i == bars.Count - 1))
                {
                    Assert.True(bars[i].Width < 2, $"bar {i + 1} of 600 is {bars[i].Width:F2} px wide, not cut");
                    continue;
                }

                Assert.Equal(width, bars[i].Width, 6);
                Assert.Equal(plot.Left + (i + 0.5) * slot, (bars[i].Left + bars[i].Right) / 2, 6);
            }

            if (frames <= 87)
            {
                for (int i = 1; i < bars.Count; i++)
                {
                    Assert.True(bars[i].Left > bars[i - 1].Right, $"bar {i + 1} of {frames} starts at {bars[i].Left:F1}, the one before ends at {bars[i - 1].Right:F1}");
                }

                Assert.Same(pts[0], chart.PointAt((bars[0].Left + bars[0].Right) / 2));
                Assert.Same(pts[^1], chart.PointAt((bars[^1].Left + bars[^1].Right) / 2));
                Assert.Same(pts[0], chart.PointAt(plot.Left + 0.5));
                Assert.Same(pts[^1], chart.PointAt(plot.Right - 0.5));
            }
        });

    /// <summary>
    /// A line chart is as it was (R-102): its first point on the y axis and its last on the
    /// plot's right edge, and no bar.
    /// </summary>
    [Fact]
    public void R102_ALineChartStillRunsFromTheAxisToThePlotsEdge()
        => _sta.Invoke(() =>
        {
            List<ChartPoint> pts = [new(1, 2.0, "1", VerdictPalette.Good), new(2, 2.5, "2", VerdictPalette.Good), new(3, 3.5, "3", VerdictPalette.Bad)];
            SeriesChart chart = new() { Points = pts };
            Render(chart, 600, 200);

            Assert.Empty(chart.BarRects);
            Assert.Same(pts[0], chart.PointAt(chart.PlotArea.Left));
            Assert.Same(pts[1], chart.PointAt((chart.PlotArea.Left + chart.PlotArea.Right) / 2));
            Assert.Same(pts[2], chart.PointAt(chart.PlotArea.Right));
        });

    /// <summary>
    /// Two guide labels never cover each other (R-102, CR-035): on the step chart, with a
    /// largest step of 130 px (a re-centring, a meridian flip) the 5 px and the 10 px lines are a
    /// few pixels apart and the second label was painted over the first, which could not be
    /// read; from about 58 px they touched. The second label is then written to the left of the
    /// first, still above its own line and inside the plot. With lines far enough apart both
    /// stay at the right end, as before. The middle case is 80 px, where the boxes overlap by
    /// a few pixels, not the 60 px at which they only touch and another font could part them.
    /// </summary>
    [Theory]
    [InlineData(130.0, true)]
    [InlineData(80.0, true)]
    [InlineData(22.0, false)]
    public void R102_TwoGuideLabelsNeverCoverEachOther(double largestStep, bool beside)
        => _sta.Invoke(() =>
        {
            List<GuideLine> guides = [new(5, "move >= 5 px", VerdictPalette.Warn), new(10, "10 px: another spot", VerdictPalette.Good)];
            List<ChartPoint> pts = Enumerable.Range(1, 40)
                .Select(i => new ChartPoint(i, i == 20 ? largestStep : 1.5, i.ToString(System.Globalization.CultureInfo.InvariantCulture), VerdictPalette.Neutral)).ToList();
            SeriesChart chart = new() { Points = pts, Guides = guides, Bars = true, Minimum = 0 };
            Assert.Empty(chart.GuideLabelRects);
            Render(chart, 600, 200, "chart-guides-" + largestStep.ToString("F0", System.Globalization.CultureInfo.InvariantCulture));

            Rect plot = chart.PlotArea;
            Assert.Equal(2, chart.GuideLabelRects.Count);
            Rect move = chart.GuideLabelRects[0], spot = chart.GuideLabelRects[1];
            Assert.False(move.IntersectsWith(spot), $"the label of the 10 px line ({spot}) covers the label of the 5 px line ({move})");
            Assert.True(move.Left >= plot.Left && spot.Left >= plot.Left && move.Right <= plot.Right && spot.Right <= plot.Right, "a guide label leaves the plot");
            Assert.True(spot.Bottom < move.Bottom, "each label stays above its own line, the 10 px one higher");
            Assert.Equal(plot.Right - 2, move.Right, 6);
            if (beside)
            {
                Assert.True(spot.Right < move.Left, $"the label of the 10 px line ends at {spot.Right:F1}, the other starts at {move.Left:F1}");
            }
            else
            {
                Assert.Equal(move.Right, spot.Right, 6);
            }
        });

    /// <summary>
    /// A guide label is moved beside another only while it stays inside the plot (R-102): on a
    /// chart too narrow for the two side by side, 200 px, the second label stays at the right
    /// end, over the first, rather than run out over the axis's labels.
    /// </summary>
    [Fact]
    public void R102_AGuideLabelWithNoRoomBesideAnotherStaysInsideThePlot()
        => _sta.Invoke(() =>
        {
            List<GuideLine> guides = [new(5, "move >= 5 px", VerdictPalette.Warn), new(10, "10 px: another spot", VerdictPalette.Good)];
            List<ChartPoint> pts = [new(1, 1.5, "1", VerdictPalette.Neutral), new(2, 130, "2", VerdictPalette.Neutral), new(3, 1.5, "3", VerdictPalette.Neutral)];
            SeriesChart chart = new() { Points = pts, Guides = guides, Bars = true, Minimum = 0 };
            Render(chart, 200, 200);

            Rect plot = chart.PlotArea, move = chart.GuideLabelRects[0], spot = chart.GuideLabelRects[1];
            Assert.True(move.Width + spot.Width > plot.Width, "the chart has room for both labels side by side: the case shows nothing");
            Assert.True(move.Left >= plot.Left && spot.Left >= plot.Left, $"a guide label starts at {Math.Min(move.Left, spot.Left):F1}, the plot at {plot.Left:F1}");
            Assert.Equal(move.Right, spot.Right, 6);
        });

    /// <summary>
    /// A chart's tick a hair under zero is labelled as zero, without a minus, like every other
    /// figure the user reads (R-092); a tick that keeps a digit keeps its sign.
    /// </summary>
    [Theory]
    [InlineData(-0.04, 0.5, "0.0")]
    [InlineData(-0.4, 5, "0")]
    [InlineData(-0.004, 0.05, "0.00")]
    [InlineData(-0.06, 0.5, "-0.1")]
    [InlineData(1.62, 0.16, "1.6")]
    public void R092_AChartTickThatRoundsToZeroHasNoMinus(double value, double step, string expected)
        => Assert.Equal(expected, ChartElement.Num(value, step));

    /// <summary>
    /// A chart's gridlines stand at the values their labels say (R-096, CR-026): at most six of
    /// them, inside the axis, a step of 1, 2 or 5 times a power of ten apart, each label its
    /// line's value when read back, and no two labels alike. The first three axes are the ones
    /// the review measured: an elongation chart with its 8 % of padding, whose line at 1.644
    /// read `1.6`; the steps' bar chart, whose line at 5.4 read `5`; and the background of a
    /// float FITS, where three lines read `0.010`. The last two are far from zero for their
    /// length, a million and 130 000 times: there the room the ends are given must stay under a
    /// step, or lines come out off the axis.
    /// </summary>
    [Theory]
    [InlineData(1.006, 1.644, "1.1 1.2 1.3 1.4 1.5 1.6")]
    [InlineData(0.0, 10.8, "0 2 4 6 8 10")]
    [InlineData(0.00992, 0.01108, "0.0100 0.0102 0.0104 0.0106 0.0108 0.0110")]
    [InlineData(1900.0, 2140.0, "1900 1950 2000 2050 2100")]
    [InlineData(-0.3, 0.4, "-0.2 0.0 0.2 0.4")]
    [InlineData(2.0, 3.0, "2.0 2.2 2.4 2.6 2.8 3.0")]
    [InlineData(1000000.0, 1000001.0, "1000000.0 1000000.2 1000000.4 1000000.6 1000000.8 1000001.0")]
    [InlineData(65000.0, 65000.5, "65000.0 65000.1 65000.2 65000.3 65000.4 65000.5")]
    public void R096_AChartsGridlinesStandAtTheValuesTheirLabelsSay(double min, double max, string expected)
    {
        (double step, IReadOnlyList<double> lines) = ChartElement.Ticks(min, max);
        List<string> labels = lines.Select(v => ChartElement.Num(v, step)).ToList();

        Assert.Equal(expected, string.Join(" ", labels));
        Assert.InRange(lines.Count, 2, 6);
        Assert.Equal(labels.Count, labels.Distinct().Count());
        double mantissa = step / Math.Pow(10, Math.Floor(Math.Log10(step) + 1e-9));
        Assert.True(Math.Round(mantissa, 6) is 1.0 or 2.0 or 5.0, $"the step {step:R} is not 1, 2 or 5 times a power of ten");
        for (int i = 0; i < lines.Count; i++)
        {
            Assert.InRange(lines[i], min - 1e-9, max + 1e-9);
            double read = double.Parse(labels[i], System.Globalization.CultureInfo.InvariantCulture);
            Assert.True(Math.Abs(read - lines[i]) <= 1e-9 * Math.Max(1, Math.Abs(lines[i])), $"the line at {lines[i]:R} is labelled {labels[i]}");
        }
    }

    /// <summary>
    /// An axis no round step can divide has no gridline, rather than an endless search for a
    /// step or lines off the axis (R-096): one with no length, with an end that is not a number,
    /// with a length too large for a number, a thousand million times shorter than its
    /// distance from zero, or shorter than a step can be (the last two rows: a step 300 powers
    /// of ten under 1 would come out as zero). The chart itself never asks for one: it widens a
    /// flat series first, and its values are nowhere near the others.
    /// </summary>
    [Theory]
    [InlineData(1.0, 1.0)]
    [InlineData(2.0, 1.0)]
    [InlineData(double.NaN, 1.0)]
    [InlineData(0.0, double.PositiveInfinity)]
    [InlineData(-1e308, 1e308)]
    [InlineData(1e11, 1e11 + 1)]
    [InlineData(0.0, 5e-307)]
    [InlineData(1e-307, 2e-307)]
    public void R096_AnAxisNoRoundStepCanDivideHasNoGridline(double min, double max)
        => Assert.Empty(ChartElement.Ticks(min, max).Lines);

    /// <summary>
    /// The chart itself draws the round gridlines (R-096, CR-026), not only the helper that
    /// finds them: a line chart of values from 1.05 to 1.60, the review's elongation case
    /// without the minimum and the guides the window's own chart has, keeps the lines
    /// of its last drawing, and they are `1.1` to `1.6`, each label its line's value, each line
    /// inside the plot and above the one before; the bar chart of steps up to 10 px has `0` to
    /// `10` in twos, the first on the axis's own line at the bottom.
    /// </summary>
    [Fact]
    public void R096_TheChartDrawsItsGridlinesAtRoundValues()
        => _sta.Invoke(() =>
        {
            List<ChartPoint> elongation = [new(1, 1.05, "1", VerdictPalette.Good), new(2, 1.60, "2", VerdictPalette.Bad), new(3, 1.30, "3", VerdictPalette.Good)];
            SeriesChart line = new() { Points = elongation };
            Assert.Empty(line.Gridlines);
            Render(line, 600, 200, "chart-elongation");
            Assert.Equal(["1.1", "1.2", "1.3", "1.4", "1.5", "1.6"], line.Gridlines.Select(g => g.Label));

            List<ChartPoint> steps = [new(1, 0.5, "1", VerdictPalette.Neutral), new(2, 10, "2", VerdictPalette.Warn)];
            SeriesChart bars = new() { Points = steps, Bars = true, Minimum = 0 };
            Render(bars, 600, 200, "chart-steps");
            Assert.Equal(["0", "2", "4", "6", "8", "10"], bars.Gridlines.Select(g => g.Label));
            Assert.Equal(200 - 22, bars.Gridlines[0].Y, 6);     // the bottom of the plot: the height less the bottom margin

            foreach (SeriesChart chart in new[] { line, bars })
            {
                double above = double.MaxValue;
                foreach ((double value, string label, double y) in chart.Gridlines)
                {
                    Assert.Equal(value, double.Parse(label, System.Globalization.CultureInfo.InvariantCulture), 9);
                    Assert.InRange(y, 10, 200 - 22);
                    Assert.True(y < above, $"the line {label} is drawn at {y:F1}, not above the one before it at {above:F1}");
                    above = y;
                }
            }

            // A chart too small to draw has none left from a larger drawing.
            Render(line, 40, 40);
            Assert.Empty(line.Gridlines);
        });
}
