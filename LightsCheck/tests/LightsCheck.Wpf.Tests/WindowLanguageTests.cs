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
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LightsCheck.Core;
using LightsCheck.Tests;

namespace LightsCheck.Wpf.Tests;

/// <summary>
/// The window in English (R-063): the start-up reads <c>--lang</c>, every screen built with real
/// results shows no Romanian word, and a verdict colours its chip the same in both languages.
/// The assembly runs its tests one at a time, so a test may set <see cref="Ui.Default"/>; each
/// puts back the assembly's Romanian when it ends.
/// </summary>
[Collection("window")]
public class WindowLanguageTests
{
    private readonly StaFixture _sta;

    public WindowLanguageTests(StaFixture sta) => _sta = sta;

    [Fact]
    public void R063_TheStartUpReadsLangAndNeverTakesItsValueForTheFolder()
    {
        using TempWorkspace ws = new();
        try
        {
            (string[] args, string? bad) = App.ApplyCommandLine(["--lang", "en", ws.Dir]);
            Assert.Equal(UiLanguage.English, Ui.Default);
            Assert.Null(bad);
            Assert.Equal(ws.Dir, App.FolderFromArgs(args));

            App.ApplyCommandLine([ws.Dir, "--lang=RO"]);
            Assert.Equal(UiLanguage.Romanian, Ui.Default);

            // The spaced form takes the next argument whatever it is: an existing folder there is
            // a language not understood, said in a message, and the window goes on in English.
            (args, bad) = App.ApplyCommandLine(["--lang", ws.Dir]);
            Assert.Equal(ws.Dir, bad);
            Assert.Null(App.FolderFromArgs(args));
            Assert.Equal(UiLanguage.English, Ui.Default);

            App.ApplyCommandLine([ws.Dir]);
            Assert.Equal(Ui.StartupDefault, Ui.Default);
        }
        finally
        {
            Ui.Default = UiLanguage.Romanian;
        }
    }

    [Fact]
    public async Task R063_EveryScreenIsInEnglishWithLangEn()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.ClassesPattern, biases: 2);
        File.WriteAllBytes(Path.Combine(f.LightsDir, "DSC_0009.fit"), new byte[100]);
        using TempWorkspace ws = new();
        Ui.Default = UiLanguage.English;
        try
        {
            await _sta.InvokeAsync(async () =>
            {
                MainViewModel vm = new();
                await vm.OpenAsync(f.Root);
                Assert.True(vm.HasResult);

                List<string> texts = [];
                texts.AddRange(Texts(Render((FrameworkElement)new MainWindow(vm).Content, "en-window")));
                texts.AddRange(Texts(Render(new SummaryView { DataContext = vm }, "en-tab-summary", h: 1400)));
                texts.AddRange(Texts(Render(new DitherView { DataContext = vm }, "en-tab-dither", h: 1200)));
                texts.AddRange(Texts(Render(new QualityView { DataContext = vm }, "en-tab-quality", h: 1200)));
                texts.AddRange(Texts(Render(new RejectedView { DataContext = vm }, "en-tab-rejected")));
                vm.SelectedFrame = vm.Frames[2];
                await vm.CropsPending;
                Assert.NotEmpty(vm.Crops);
                texts.AddRange(Texts(Render(new FramesView { DataContext = vm }, "en-tab-frames")));
                texts.AddRange(Texts(Render((FrameworkElement)new AboutWindow(SystemParameters.WorkArea).Content, "en-about", 600, 1000)));

                // What the charts draw themselves, outside the visual tree.
                texts.AddRange(vm.StepGuides.Concat(vm.NearestGuides).Concat(vm.ElongationGuides).Select(g => g.Label));
                texts.AddRange([vm.MapXLabel, vm.MapYLabel, vm.Report, WindowTexts.GridNote("10"), WindowTexts.Busy(0, 8), WindowTexts.Busy(3, 8), WindowTexts.BusyRegistering, WindowTexts.Stopping, WindowTexts.PixelChanged("3.92", "4.30"), WindowTexts.Cancelled, WindowTexts.ChooseTitle, WindowTexts.ExportTitle, WindowTexts.CropsBusy, WindowTexts.NoCrops]);
                texts.AddRange(vm.StepPoints.Select(p => p.Tip ?? ""));

                vm.Export(ws.Dir);
                texts.Add(vm.Status ?? "");

                MainViewModel problem = new();
                await problem.OpenAsync(Path.Combine(ws.Dir, "missing"));
                Assert.True(problem.HasProblem);
                texts.AddRange(Texts(Render((FrameworkElement)new MainWindow(problem).Content, "en-window-problem")));

                MainViewModel empty = new();
                texts.AddRange(Texts(Render((FrameworkElement)new MainWindow(empty).Content, "en-window-empty")));

                AssertNoRomanian(string.Join("\n", texts).Replace(f.Root, "", StringComparison.Ordinal).Replace(ws.Dir, "", StringComparison.Ordinal));
                Assert.Contains(texts, t => t == "Summary");
            });
        }
        finally
        {
            Ui.Default = UiLanguage.Romanian;
        }
    }

    /// <summary>
    /// The rendered Dithering tab, its captions, rows, tables and paragraphs, and what its charts
    /// draw themselves (the guide lines, the map's labels and grid note, the bars' tips), names
    /// none of the method's words, in either language (R-077).
    /// </summary>
    [Fact]
    public async Task R077_TheDitheringTabUsesNoneOfTheMethodsWords()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern, biases: 2);
        try
        {
            foreach (UiLanguage language in new[] { UiLanguage.Romanian, UiLanguage.English })
            {
                Ui.Default = language;
                await _sta.InvokeAsync(async () =>
                {
                    MainViewModel vm = new();
                    await vm.OpenAsync(f.Root);
                    Assert.True(vm.HasResult);

                    List<string> texts = [.. Texts(Render(new DitherView { DataContext = vm }, null, h: 1200))];
                    texts.AddRange(vm.StepGuides.Concat(vm.NearestGuides).Select(g => g.Label));
                    texts.AddRange([vm.MapXLabel, vm.MapYLabel, WindowTexts.GridNote("10")]);
                    texts.AddRange(vm.StepPoints.Select(p => p.Tip ?? ""));
                    foreach (string text in texts)
                    {
                        PlainWords.AssertPlain(text, $"the Dithering tab ({language})");
                    }
                });
            }
        }
        finally
        {
            Ui.Default = UiLanguage.Romanian;
        }
    }

    /// <summary>
    /// The rendered Summary tab, its cards' titles, labels and rows, on a session with an unread
    /// frame and no RA axis, names none of the method's words, in either language (R-078).
    /// </summary>
    [Fact]
    public async Task R078_TheSummaryTabUsesNoneOfTheMethodsWords()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.ClassesPattern, biases: 2);
        File.WriteAllBytes(Path.Combine(f.LightsDir, "DSC_0009.fit"), new byte[100]);
        try
        {
            foreach (UiLanguage language in new[] { UiLanguage.Romanian, UiLanguage.English })
            {
                Ui.Default = language;
                await _sta.InvokeAsync(async () =>
                {
                    MainViewModel vm = new();
                    await vm.OpenAsync(f.Root);
                    Assert.True(vm.HasResult);
                    foreach (string text in Texts(Render(new SummaryView { DataContext = vm }, null, h: 1400)))
                    {
                        PlainWords.AssertPlain(text.Replace(f.Root, "", StringComparison.Ordinal), $"the Summary tab ({language})");
                    }
                });
            }
        }
        finally
        {
            Ui.Default = UiLanguage.Romanian;
        }
    }

    /// <summary>
    /// The rendered Frames tab, its column titles and tooltips, the reasons and a frame's star
    /// cut-outs with their caption, and the cut-outs' wait note name none of the method's words,
    /// in either language (R-079).
    /// </summary>
    [Fact]
    public async Task R079_TheFramesTabUsesNoneOfTheMethodsWords()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.ClassesPattern, biases: 2);
        File.WriteAllBytes(Path.Combine(f.LightsDir, "DSC_0009.fit"), new byte[100]);
        try
        {
            foreach (UiLanguage language in new[] { UiLanguage.Romanian, UiLanguage.English })
            {
                Ui.Default = language;
                await _sta.InvokeAsync(async () =>
                {
                    MainViewModel vm = new();
                    await vm.OpenAsync(f.Root);
                    Assert.True(vm.HasResult);
                    vm.SelectedFrame = vm.Frames[2];
                    await vm.CropsPending;
                    Assert.NotEmpty(vm.Crops);

                    List<string> texts = [.. Texts(Render(new FramesView { DataContext = vm }, null))];
                    texts.Add(WindowTexts.CropsBusy);
                    foreach (string text in texts)
                    {
                        PlainWords.AssertPlain(text.Replace(f.Root, "", StringComparison.Ordinal), $"the Frames tab ({language})");
                    }
                });
            }
        }
        finally
        {
            Ui.Default = UiLanguage.Romanian;
        }
    }

    /// <summary>
    /// Every reason a trailed frame can get, bad or marginal, on RA, on DEC, oblique or with its
    /// angle alone, fits whole in the Frames table's reasons cell, in either language (R-079):
    /// measured in the cell's font and in the window's text formatting, whose whole-pixel letters
    /// are the widest at 100 % scaling, against the cell as the tab lays it out.
    /// </summary>
    [Fact]
    public async Task R079_EveryTrailReasonFitsTheReasonsColumn()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern, biases: 2);
        await _sta.InvokeAsync(async () =>
        {
            MainViewModel vm = new();
            await vm.OpenAsync(f.Root);
            FramesView view = new() { DataContext = vm };
            TextOptions.SetTextFormattingMode(view, TextOptions.GetTextFormattingMode(new MainWindow(vm)));
            string reasons = vm.Frames[2].Reasons;
            TextBlock cell = TextBlocks(Render(view, null)).First(tb => tb.Text == reasons);

            foreach (UiLanguage language in new[] { UiLanguage.Romanian, UiLanguage.English })
            {
                using IDisposable _ = Ui.Use(language);
                foreach (FlagKind kind in new[] { FlagKind.Trailed, FlagKind.MarginalTrail })
                {
                    foreach (TrailAxis on in new[] { TrailAxis.Ra, TrailAxis.Dec, TrailAxis.Oblique, TrailAxis.Unknown })
                    {
                        FrameFlag flag = kind == FlagKind.Trailed
                            ? new(kind, 2.45, Th.ElongationBad, "-65", on)
                            : new(kind, 1.59, Th.ElongationMarginal, "-65", on);
                        string reason = SeriesReport.Reason(flag);
                        TextBlock probe = new() { Text = reason, FontFamily = cell.FontFamily, FontSize = cell.FontSize, FontWeight = cell.FontWeight, FontStyle = cell.FontStyle };
                        TextOptions.SetTextFormattingMode(probe, TextOptions.GetTextFormattingMode(cell));
                        probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                        Assert.True(probe.DesiredSize.Width <= cell.ActualWidth, $"{probe.DesiredSize.Width:F0} px of text in a cell of {cell.ActualWidth:F0} px ({language}): {reason}");
                    }
                }
            }
        });
    }

    /// <summary>
    /// The Frames table shows the `bg` cell of a float light whole (R-101, CR-030): a level on
    /// the scale 0..1 has five decimals, seven letters where a camera's count has five at
    /// most, measured in the cell's font and in the window's text formatting against the room
    /// the table gives the cell. The title stands over its cells, and so does the title of the
    /// column after it; a cell longer still is set to be cut with an ellipsis and has its text
    /// as a tooltip (the two properties are read, no cut cell is drawn).
    /// </summary>
    [Fact]
    public async Task R101_TheFramesTabShowsTheLevelOfAFloatLightWhole()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern, floatScale: true);
        await _sta.InvokeAsync(async () =>
        {
            MainViewModel vm = new();
            await vm.OpenAsync(f.Root);
            FramesView view = new() { DataContext = vm };
            TextOptions.SetTextFormattingMode(view, TextOptions.GetTextFormattingMode(new MainWindow(vm)));
            Render(view, null);
            static string? Bound(TextBlock tb, DependencyProperty p) => System.Windows.Data.BindingOperations.GetBinding(tb, p)?.Path.Path;
            static double Room(TextBlock tb) => System.Windows.Controls.Primitives.LayoutInformation.GetLayoutSlot(tb).Width - tb.Margin.Left - tb.Margin.Right;
            double Left(TextBlock tb) => tb.TranslatePoint(new Point(0, 0), view).X;
            List<TextBlock> all = TextBlocks(view).ToList();
            List<TextBlock> cells = all.Where(tb => Bound(tb, TextBlock.TextProperty) == nameof(FrameRowVm.Background)).ToList();
            Assert.Equal(vm.Frames.Count, cells.Count);

            Assert.All(cells, cell =>
            {
                Assert.Matches(@"^0\.\d{5}$", cell.Text);
                TextBlock probe = new() { Text = cell.Text, FontFamily = cell.FontFamily, FontSize = cell.FontSize, FontWeight = cell.FontWeight, FontStyle = cell.FontStyle };
                TextOptions.SetTextFormattingMode(probe, TextOptions.GetTextFormattingMode(cell));
                probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Assert.True(probe.DesiredSize.Width <= Room(cell), $"{probe.DesiredSize.Width:F0} px of text in a cell of {Room(cell):F0} px: {cell.Text}");
            });

            // As in R-099's test: the rows start a pixel right of the title row, every column alike.
            TextBlock firstTitle = Assert.Single(all, tb => tb.Text == "nr");
            TextBlock firstCell = all.First(tb => Bound(tb, TextBlock.TextProperty) == nameof(FrameRowVm.Index));
            double shift = Left(firstCell) - Left(firstTitle);
            TextBlock title = Assert.Single(all, tb => tb.Text == "fond");
            Assert.Equal(Room(cells[0]), Room(title));
            Assert.Equal(Left(title) + shift, Left(cells[0]), 0.5);
            TextBlock pauseTitle = Assert.Single(all, tb => tb.Text == "pauza");
            TextBlock pauseCell = all.First(tb => Bound(tb, TextBlock.TextProperty) == nameof(FrameRowVm.Pause));
            Assert.Equal(Left(pauseTitle) + shift, Left(pauseCell), 0.5);

            // A level longer than the cell (a level under zero; a float file whose pixels are
            // not on 0..1 and so read `2000.12345`) is cut with a mark and whole in its tip.
            Assert.All(cells, cell =>
            {
                Assert.Equal(TextTrimming.CharacterEllipsis, cell.TextTrimming);
                Assert.Equal(nameof(FrameRowVm.Background), Bound(cell, FrameworkElement.ToolTipProperty));
            });
        });
    }

    /// <summary>
    /// The Frames table shows the `same spot` cell of a run whole, in either language (R-099,
    /// CR-024): R-034's own example, a run that starts at frame 100, and a run of 100 frames
    /// that starts at frame 1000, measured in the cell's font and in the window's text
    /// formatting against the room the table gives the cell. The title stands over its cells,
    /// and so does the title of the column after it; a cell longer still is cut with an
    /// ellipsis and has its text as a tooltip.
    /// </summary>
    [Fact]
    public async Task R099_TheSameSpotCellIsShownWhole()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern, biases: 2);
        await _sta.InvokeAsync(async () =>
        {
            MainViewModel vm = new();
            await vm.OpenAsync(f.Root);
            FramesView view = new() { DataContext = vm };
            TextOptions.SetTextFormattingMode(view, TextOptions.GetTextFormattingMode(new MainWindow(vm)));
            Render(view, null);
            static string? Bound(TextBlock tb, DependencyProperty p) => System.Windows.Data.BindingOperations.GetBinding(tb, p)?.Path.Path;
            static double Room(TextBlock tb) => System.Windows.Controls.Primitives.LayoutInformation.GetLayoutSlot(tb).Width - tb.Margin.Left - tb.Margin.Right;
            double Left(TextBlock tb) => tb.TranslatePoint(new Point(0, 0), view).X;
            List<TextBlock> all = TextBlocks(view).ToList();
            List<TextBlock> cells = all.Where(tb => Bound(tb, TextBlock.TextProperty) == nameof(FrameRowVm.Spot)).ToList();
            Assert.Equal(vm.Frames.Count, cells.Count);
            TextBlock cell = cells[0];

            foreach (UiLanguage language in new[] { UiLanguage.Romanian, UiLanguage.English })
            {
                using IDisposable _ = Ui.Use(language);
                foreach (SpotRun run in new SpotRun[] { new(10, 10, 61), new(10, 10, 100), new(100, 100, 1000) })
                {
                    string text = SeriesReport.SpotCell(run);
                    TextBlock probe = new() { Text = text, FontFamily = cell.FontFamily, FontSize = cell.FontSize, FontWeight = cell.FontWeight, FontStyle = cell.FontStyle };
                    TextOptions.SetTextFormattingMode(probe, TextOptions.GetTextFormattingMode(cell));
                    probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    Assert.True(probe.DesiredSize.Width <= Room(cell), $"{probe.DesiredSize.Width:F0} px of text in a cell of {Room(cell):F0} px ({language}): {text}");
                }
            }

            // The rows start a pixel right of the title row, every column alike (the list's own
            // border): a title stands over its cells when it is as far from them as the first
            // column's title is from its own.
            TextBlock firstTitle = Assert.Single(all, tb => tb.Text == "nr");
            TextBlock firstCell = all.First(tb => Bound(tb, TextBlock.TextProperty) == nameof(FrameRowVm.Index));
            double shift = Left(firstCell) - Left(firstTitle);
            Assert.InRange(shift, 0, 2);
            TextBlock title = Assert.Single(all, tb => tb.Text == "acelasi loc");
            Assert.Equal(Room(cell), Room(title));
            Assert.Equal(Left(title) + shift, Left(cell), 0.5);
            TextBlock reasonsTitle = Assert.Single(all, tb => tb.Text == "motive");
            TextBlock reasonsCell = all.First(tb => Bound(tb, TextBlock.TextProperty) == nameof(FrameRowVm.Reasons));
            Assert.Equal(Left(reasonsTitle) + shift, Left(reasonsCell), 0.5);

            Assert.Equal(TextTrimming.CharacterEllipsis, cell.TextTrimming);
            Assert.Equal(nameof(FrameRowVm.Spot), Bound(cell, FrameworkElement.ToolTipProperty));
        });
    }

    /// <summary>
    /// The rendered Quality tab, its headings, notes and the line above its charts, and the
    /// elongation chart's guide labels name none of the method's words, in either language, and
    /// the tab opens with the line that says what a point and its colour are (R-080).
    /// </summary>
    [Fact]
    public async Task R080_TheQualityTabUsesNoneOfTheMethodsWords()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern, biases: 2);
        try
        {
            foreach (UiLanguage language in new[] { UiLanguage.Romanian, UiLanguage.English })
            {
                Ui.Default = language;
                await _sta.InvokeAsync(async () =>
                {
                    MainViewModel vm = new();
                    await vm.OpenAsync(f.Root);
                    Assert.True(vm.HasResult);

                    List<string> texts = [.. Texts(Render(new QualityView { DataContext = vm }, null, h: 1200))];
                    texts.AddRange(vm.ElongationGuides.Select(g => g.Label));
                    foreach (string text in texts)
                    {
                        PlainWords.AssertPlain(text, $"the Quality tab ({language})");
                    }

                    // The whole first sentence: the points are in the order of the file names, which is the
                    // order the frames are read in and not always the order they were shot in (R-089).
                    string opening = language == UiLanguage.Romanian
                        ? "Fiecare punct e un cadru, in ordinea numelor de fisier (numerele de jos)."
                        : "Each point is a frame, in the order of the file names (the numbers along the bottom).";
                    Assert.Contains(texts, t => t.StartsWith(opening, StringComparison.Ordinal));
                });
            }
        }
        finally
        {
            Ui.Default = UiLanguage.Romanian;
        }
    }

    /// <summary>
    /// The rendered Rejected tab, its heading line, paragraphs, button note and the frames'
    /// reasons, on a session with an unread frame, names none of the method's words, in either
    /// language (R-081).
    /// </summary>
    [Fact]
    public async Task R081_TheRejectedTabUsesNoneOfTheMethodsWords()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.ClassesPattern, biases: 2);
        File.WriteAllBytes(Path.Combine(f.LightsDir, "DSC_0009.fit"), new byte[100]);
        try
        {
            foreach (UiLanguage language in new[] { UiLanguage.Romanian, UiLanguage.English })
            {
                Ui.Default = language;
                await _sta.InvokeAsync(async () =>
                {
                    MainViewModel vm = new();
                    await vm.OpenAsync(f.Root);
                    Assert.True(vm.HasResult);
                    foreach (string text in Texts(Render(new RejectedView { DataContext = vm }, null)))
                    {
                        PlainWords.AssertPlain(text.Replace(f.Root, "", StringComparison.Ordinal), $"the Rejected tab ({language})");
                    }
                });
            }
        }
        finally
        {
            Ui.Default = UiLanguage.Romanian;
        }
    }

    /// <summary>
    /// Each of the top bar's four inputs carries a tooltip on its whole group, shown also while a
    /// run disables it, that names its default as the core gives it, in plain words, in either
    /// language (R-083).
    /// </summary>
    [Fact]
    public async Task R083_TheTopBarInputsSayWhatToTypeAndTheirDefaults()
    {
        try
        {
            foreach (UiLanguage language in new[] { UiLanguage.Romanian, UiLanguage.English })
            {
                Ui.Default = language;
                await _sta.InvokeAsync(() =>
                {
                    MainWindow window = new(new MainViewModel());
                    Assert.Contains(language == UiLanguage.Romanian ? "THREADURI" : "THREADS", Texts(Render((FrameworkElement)window.Content, null)));
                    string threads = SeriesOptions.DefaultThreads.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    (string Name, string Default)[] inputs =
                    [
                        ("PixelInput", "3.92"),
                        ("ThreadsInput", language == UiLanguage.Romanian ? $"Gol: {threads}" : $"Blank: {threads}"),
                        ("EastInput", language == UiLanguage.Romanian ? "Implicit: → est, ca pe un Star Adventurer GTi cu aplicatia SynScan Pro." : "Default: → east, as on a Star Adventurer GTi with the SynScan Pro app."),
                        ("NorthInput", language == UiLanguage.Romanian ? "Implicit: ↓ nord, ca pe un Star Adventurer GTi cu aplicatia SynScan Pro." : "Default: ↓ north, as on a Star Adventurer GTi with the SynScan Pro app."),
                    ];
                    foreach ((string name, string expected) in inputs)
                    {
                        FrameworkElement group = Assert.IsAssignableFrom<FrameworkElement>(window.FindName(name));
                        string tip = Assert.IsType<string>(group.ToolTip);
                        Assert.Contains(expected, tip, StringComparison.Ordinal);
                        Assert.True(ToolTipService.GetShowOnDisabled(group), $"{name}'s tip hides during a run");
                        PlainWords.AssertPlain(tip, $"the {name} tip ({language})");
                    }

                    return Task.CompletedTask;
                });
            }
        }
        finally
        {
            Ui.Default = UiLanguage.Romanian;
        }
    }

    [Fact]
    public async Task R063_TheSameWindowInRomanianStillShowsRezumat()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern, biases: 2);
        await _sta.InvokeAsync(async () =>
        {
            MainViewModel vm = new();
            await vm.OpenAsync(f.Root);
            List<string> texts = Texts(Render((FrameworkElement)new MainWindow(vm).Content, null)).ToList();
            Assert.Contains("Rezumat", texts);
            Assert.DoesNotContain("Summary", texts);
        });
    }

    [Fact]
    public void R063_AVerdictColoursTheSameInBothLanguages()
    {
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.ClassesPattern, biases: 2);
        SeriesResult r = SeriesRun.Run(f.Root, new SeriesOptions(Threads: 2));

        static List<string?> Words(SeriesResult r, UiLanguage lang)
        {
            using IDisposable _ = Ui.Use(lang);
            return [.. SeriesReport.SummaryRows(r).Concat(SeriesReport.FocusRows(r)).Concat(SeriesReport.DewRows(r)).Concat(SeriesReport.DitherRows(r)).Select(row => row.Verdict),
                    .. SeriesReport.FrameRows(r).Select(row => row.Class)];
        }

        List<string?> en = Words(r, UiLanguage.English), ro = Words(r, UiLanguage.Romanian);
        Assert.Equal(ro.Count, en.Count);
        for (int i = 0; i < en.Count; i++)
        {
            Assert.True(VerdictPalette.Severity(en[i]) == VerdictPalette.Severity(ro[i]), $"'{en[i]}' and '{ro[i]}' colour differently");
        }

        // The words the fixture does not reach, written as the core writes them.
        (string En, string Ro)[] pairs =
        [
            ("GOOD", "BUN"), ("GOOD", "BUNA"), ("NO", "NU"), ("POSSIBLE", "POSIBIL"), ("MARGINAL", "LA LIMITA"),
            ("WARNING", "ATENTIE"), ("UNDETERMINED", "NEDETERMINAT"), ("NOT MEASURED", "NEMASURAT"), ("unread", "necitit"),
            ("BAD", "SLAB"), ("ERROR: x", "EROARE: x"), ("NO walking noise, WARNING on hot pixels", "FARA walking noise, ATENTIE la pixeli calzi"),
            ("INSUFFICIENT for walking noise, OK for hot pixels", "INSUFICIENT pentru walking noise, OK pentru pixeli calzi"),
            ("WARNING on hot pixels, OK for walking noise", "ATENTIE la pixeli calzi, OK pentru walking noise"),
        ];
        foreach ((string e, string o) in pairs)
        {
            Assert.True(VerdictPalette.Severity(e) == VerdictPalette.Severity(o), $"'{e}' and '{o}' colour differently");
        }
    }

    /// <summary>Lays an element out and renders it, saving a PNG when asked to (as the smoke tests).</summary>
    private static FrameworkElement Render(FrameworkElement el, string? name, int w = 1360, int h = 820)
    {
        el.Measure(new Size(w, h));
        el.Arrange(new Rect(0, 0, w, h));
        el.UpdateLayout();
        RenderTargetBitmap bmp = new(w, h, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(el);

        string? dir = Environment.GetEnvironmentVariable("LIGHTSCHECK_DUMP_SCREENS");
        if (!string.IsNullOrEmpty(dir) && name is not null)
        {
            Directory.CreateDirectory(dir);
            PngBitmapEncoder enc = new();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            using FileStream fs = File.Create(Path.Combine(dir, name + ".png"));
            enc.Save(fs);
        }

        return el;
    }

    /// <summary>Every text of the visual tree under an element: text blocks with their runs, text boxes, string contents and headers, tooltips.</summary>
    private static IEnumerable<string> Texts(DependencyObject root)
    {
        Stack<DependencyObject> todo = new([root]);
        while (todo.Count > 0)
        {
            DependencyObject d = todo.Pop();
            switch (d)
            {
                case TextBlock tb:
                    yield return tb.Text;
                    foreach (Run run in tb.Inlines.OfType<Hyperlink>().SelectMany(h => h.Inlines.OfType<Run>()))
                    {
                        yield return run.Text;
                    }

                    break;
                case TextBox box:
                    yield return box.Text;
                    break;
                case HeaderedContentControl { Header: string header }:
                    yield return header;
                    break;
                case ContentControl { Content: string content }:
                    yield return content;
                    break;
            }

            if (d is FrameworkElement { ToolTip: string tip })
            {
                yield return tip;
            }

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++)
            {
                todo.Push(VisualTreeHelper.GetChild(d, i));
            }
        }
    }

    /// <summary>Every text block of the visual tree under an element.</summary>
    private static IEnumerable<TextBlock> TextBlocks(DependencyObject root)
    {
        Stack<DependencyObject> todo = new([root]);
        while (todo.Count > 0)
        {
            DependencyObject d = todo.Pop();
            if (d is TextBlock tb)
            {
                yield return tb;
            }

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++)
            {
                todo.Push(VisualTreeHelper.GetChild(d, i));
            }
        }
    }

    // Romanian words and stems that English never holds.
    private static readonly string[] RomanianWords =
    [
        " si ", " sau ", " nu ", " din ", " cu ", " pe ", " de ", " la ", " fara ", " sub ", " mai ",
        "cadru", "cadre", "Cadre", "fisier", "eroare", "EROARE", "ATENTIE", "alungire", "ALUNGIRE", "dara", "roua", "ROUA",
        "miscar", "stele", "STELE", "fond", "FOND", "zgomot", "ZGOMOT", "necunoscut", "niciun", "SESIUNE", "REZUMAT", "Rezumat",
        "RESPINSE", "Respinse", "nedeterminat", "NEDETERMINAT", "pauz", "expunere", "EXPUNERE", "obiectiv", "aparat", "grade",
        "Alege", "Opreste", "Despre", "Scrie", "Calitate", "Raport", "THREADURI", "NORD", "HARTA", "PASUL", "DISTANTA", "DECUPAJE",
        "Inchide", "LICENTA", "TERTE", "nimic", "decupaj", "pozitii", "acoperire", "intindere", "aliniere", "perechi", "scara",
        "verde", "BUN", "LA LIMITA", "SLAB", "necitit", "inregistr", "Acest program", "grila", "Scris", "Unealta", "Verificare",
        "Folderul", "Analiza", "sesiun", "centru", "stanga", "dreapta",
        "MUTAT", "DINAINTE", "aliniat", "singure", "locuri", "pozitiilor", "tarie", "apropier", "obicei", "medie", "niciodata", "alunec",
        "dunga", "dungi", "Bara ", "latimea", "montura", "fotografiere", "totala", "nivelul", "inseamna", "rotit", "deviata",
        "gasite", "lumina", "ramane",
        "alinia", "comune", "obisnuit", "semnaleaza", "vecine", "putine", "stivuire", "satelit", "referinta", "adica", "ceata", "scoate",
        "citeste", "marite", "rotunde", "alungite", "sfarsitul", "paranteza", "sageata", "incotro", "grupul", "negru", "imaginii", "catelea",
        "intinse", "galbena", "rosie", "rasare", "poluar", "trecatoare", "punctata", "numerele", "culoarea",
        "hotarasti", "angrenaj", "gresita", "acestor", "lovitur", "in stiva",
    ];

    /// <summary>The English texts hold none of the Romanian words.</summary>
    private static void AssertNoRomanian(string english)
    {
        foreach (string word in RomanianWords)
        {
            int at = english.IndexOf(word, StringComparison.Ordinal);
            Assert.True(at < 0, $"Romanian '{word.Trim()}' on an English screen: ...{english[Math.Max(0, at - 60)..Math.Min(english.Length, at + 60)]}...");
        }
    }
}
