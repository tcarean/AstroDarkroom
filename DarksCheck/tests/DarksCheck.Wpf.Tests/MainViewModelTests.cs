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

using System.Globalization;
using DarksCheck.Core;
using DarksCheck.Tests;

namespace DarksCheck.Wpf.Tests;

/// <summary>
/// Opening a folder end to end (R-070), what the tabs hold (R-071), the report text (R-072),
/// the partner (R-073), the export (R-074), the settings remembered (R-075) and reaching the
/// core (R-076), without a window.
/// </summary>
public class MainViewModelTests
{
    [Fact]
    public async Task R071_ARefaVerdictOfCheck4IsARedChip()
    {
        // twelve darks cooling steeply: seven are more than two degrees above where the series ended, check 4 reads REFA
        // (ADR 0038's limit against the end of the series, ADR 0043)
        (int X, int Y, double Adu)[] hot = Enumerable.Range(0, 10).Select(k => (60 + 7 * k, 100 + 5 * k, 300.0)).ToArray();
        using SessionFixture f = new SessionFixture().WithDarkSeries(12, i => new SyntheticDark { Seed = 100 + i, Hot = hot, HotFactor = 0.35 + 1.45 * Math.Exp(-i / 6.0) });
        MainViewModel vm = new();
        await vm.OpenAsync(f.Root);
        Assert.Equal(Verdict.Redo, vm.Result!.Verdicts.Drift.Verdict);

        RowVm verdict = vm.Sections.Single(s => s.Title.StartsWith("4.", StringComparison.Ordinal)).Rows[^1];
        Assert.Equal("verdict", verdict.Label);
        Assert.True(verdict.HasVerdict);
        Assert.Equal("REFA", verdict.Verdict);
        Assert.StartsWith("7 din 12 cadre sunt la peste 2.0 grade de sfarsitul seriei, deci masterul nu apartine niciunei temperaturi; ", verdict.Rest, StringComparison.Ordinal);
        // one statement per line, the chip beside the first (ADR 0047): the words are the console's, cut at its "; "
        Assert.Equal("7 din 12 cadre sunt la peste 2.0 grade de sfarsitul seriei, deci masterul nu apartine niciunei temperaturi", verdict.Lines[0]);
        Assert.True(verdict.Lines.Count >= 2, "the REFA verdict has more than one statement");
        Assert.Equal(verdict.Rest, string.Join("; ", verdict.Lines));
        Assert.Equal(VerdictPalette.Bad, VerdictPalette.For(verdict.Verdict));
        Assert.Equal(VerdictPalette.For("EROARE"), VerdictPalette.For(verdict.Verdict));
    }

    [Fact]
    public async Task R071_TheFramesOffTheEndOfTheSeriesAreMarkedInTheTableAndTheChart()
    {
        // twelve darks climbing to where the series ends: the first two are more than two degrees under it (R-023)
        (int X, int Y, double Adu)[] hot = Enumerable.Range(0, 10).Select(k => (60 + 7 * k, 100 + 5 * k, 300.0)).ToArray();
        using SessionFixture f = new SessionFixture().WithDarkSeries(12, i => new SyntheticDark { Seed = 100 + i, Hot = hot, HotFactor = 1.2 - 0.4 * Math.Exp(-i / 3.0) });
        MainViewModel vm = new();
        await vm.OpenAsync(f.Root);
        DarkSeriesResult r = vm.Result!;
        Warming w = r.Darks.Warming;
        Assert.Equal([1, 2], w.OffEndFrames);

        // the table: the core's cells, the flag and the note on the frames off the end of the series
        IReadOnlyList<DarkTableRow> rows = DarkReport.FrameRows(r);
        Assert.Equal(rows.Select(FrameRowVm.From), vm.Frames);
        Assert.True(vm.Frames[0].Off);
        Assert.Equal(rows[0].End, vm.Frames[0].End);
        Assert.Equal(rows[0].Note, vm.Frames[0].Note);
        Assert.StartsWith("de aruncat: pixelii fierbinti sunt la ", vm.Frames[0].Note, StringComparison.Ordinal);
        Assert.False(vm.Frames[11].Off);
        Assert.Null(vm.Frames[11].Note);

        // the chart: the frames off the end in the attention colour, guides at 1, the end of the series and its two bounds
        Assert.Equal(VerdictPalette.Warn, vm.WarmingPoints[0].Colour);
        Assert.Equal(VerdictPalette.Accent, vm.WarmingPoints[11].Colour);
        Assert.Equal([1.0, w.EndRatio, w.OffEndLow, w.OffEndHigh], vm.WarmingGuides.Select(g => g.Value));
        Assert.Equal("sfarsitul seriei " + RunReport.F(w.EndRatio, 2), vm.WarmingGuides[1].Label);
        Assert.Equal(VerdictPalette.Warn, vm.WarmingGuides[2].Colour);
        Assert.Equal(DarkReport.WarmingChartNote(r), vm.WarmingNote);
        Assert.Contains("Sfarsitul seriei (media ultimelor 5 cadre) e la ", vm.WarmingNote, StringComparison.Ordinal);
        Assert.DoesNotContain("plato", vm.WarmingNote, StringComparison.Ordinal);
    }

    /// <summary>
    /// ADR 0070: for lights at another ISO than the darks the verdict is REFA and says not to subtract the dark as it
    /// is; every point of the chart is red, no line is drawn, and the sentence above the chart says the same.
    /// </summary>
    [Fact]
    public async Task R086_TheChartSentenceForLightsAtOtherSettingsSaysWhatTheVerdictSays()
    {
        using SessionFixture f = new SessionFixture()
            .WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticLight.Lattice })
            .WithLights(3, i => new SyntheticLight { Seed = 300 + i, Hot = SyntheticLight.Lattice, HotFactor = 2 }, iso: 800);
        MainViewModel vm = new();
        await vm.OpenAsync(f.Root);
        LightsAnalysis l = vm.Result!.Lights!;
        Assert.NotNull(l.Other);
        // at the same temperature, and still every point is red and no line says what to do with the dark
        Assert.All(vm.LightPoints, p => Assert.Equal(VerdictPalette.Bad, p.Colour));
        Assert.Empty(vm.LightGuides);
        Assert.Equal("REFA", vm.LightRows[^1].Verdict);
        Assert.StartsWith("nu scadea dark-ul asa cum e", vm.LightRows[^1].Rest, StringComparison.Ordinal);
        Assert.Contains("Dark-urile sunt facute la alte setari decat lights-urile, asa ca toate punctele sunt rosii: dark-ul nu se scade asa cum e. Fa dark-uri la setarile lights-urilor. Primele lights", vm.LightsChartLead, StringComparison.Ordinal);
        Assert.DoesNotContain("scade-l", vm.LightsChartLead, StringComparison.Ordinal);
        Assert.DoesNotMatch(PlainWords.RomanianTabWords(), vm.LightsChartLead);
        using (Ui.Use(UiLanguage.English))
        {
            string english = WindowTexts.LightsChartLead(l.Traces, otherSettings: true);
            Assert.Contains("The darks are made at other settings than the lights, so every point is red: the dark is not subtracted as it is. Make darks at the lights' settings. The first lights", english, StringComparison.Ordinal);
            Assert.DoesNotContain("subtract it as it is", english, StringComparison.Ordinal);
            Assert.DoesNotMatch(PlainWords.EnglishTabWords(), english);
        }

        // the same lights at the darks' ISO keep the plain sentence
        Assert.DoesNotContain("toate punctele sunt rosii", WindowTexts.LightsChartLead(l.Traces), StringComparison.Ordinal);
    }

    [Fact]
    public async Task R067_TheLightsChartFollowsTheBandTheTracesAllow()
    {
        // a hundred hot pixels of 30 ADU, lights at 0.85 of the dark with a noise of 6: what a plain subtraction leaves is
        // under the noise of a light, so the core widens the green band and the chart follows it (R-067, ADR 0044)
        (int X, int Y, double Adu)[] weak = Enumerable.Range(0, 100).Select(k => (20 + 22 * (k % 10), 20 + 16 * (k / 10), 30.0)).ToArray();
        using SessionFixture f = new SessionFixture()
            .WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i, Hot = weak })
            .WithLights(5, i => new SyntheticLight { Seed = 300 + i, Hot = weak, HotFactor = 0.85 });
        MainViewModel vm = new();
        await vm.OpenAsync(f.Root);
        LightsAnalysis l = vm.Result!.Lights!;
        TraceFigures t = l.Traces;
        Assert.True(t.Relaxed);
        Assert.True(t.Widened);

        // each point takes the colour of the core's verdict for its own ratio, and the green lines the band's ends
        Assert.Equal(l.Frames.Select(x => VerdictPalette.For(l.Judge(x.AmpRatioMedian))), vm.LightPoints.Select(p => p.Colour));
        Assert.Contains(VerdictPalette.Good, vm.LightPoints.Select(p => p.Colour));
        Assert.Equal([t.DirectLow, t.DirectHigh, Th.MatchNearLow, Th.MatchNearHigh, Th.MatchWarmLow], vm.LightGuides.Select(g => g.Value));
        Assert.Equal(RunReport.F(t.DirectLow, 2) + " asa cum e", vm.LightGuides[0].Label);
        Assert.Equal(RunReport.F(t.DirectHigh, 2) + " asa cum e", vm.LightGuides[1].Label);
        // the other three say how far the dark is, never what Siril could do with it (R-086, ADR 0070)
        Assert.Equal(["0.7 la cateva grade", "1.4 la cateva grade", "0.4 mult mai cald"], vm.LightGuides.Skip(2).Select(g => g.Label));
        Assert.Equal(WindowTexts.LightsChartLead(t), vm.LightsChartLead);
        Assert.Contains($"Verde intre {RunReport.F(t.DirectLow, 2)} si {RunReport.F(t.DirectHigh, 2)}: dark-ul se poate scadea asa cum e (0.9 .. 1.1, largit pana unde ce ramane dupa scadere ajunge cat zgomotul unui light). Galben de acolo pana la 0.7 si 1.4: dark-ul e la cateva grade de lights, scade-l tot asa cum e; tot galben intre 0.4 si 0.7: dark-ul e mult mai cald, scade-l asa cum e, cu corectia cosmetica pornita. Rosu mai departe: nu se potrivesc.", vm.LightsChartLead, StringComparison.Ordinal);

        Assert.DoesNotMatch(PlainWords.RomanianTabWords(), vm.LightsChartLead);
        // the verdict's chip is green and the new row is on the Lights tab
        RowVm verdict = vm.LightRows[^1];
        Assert.Equal("OK", verdict.Verdict);
        Assert.Contains("ce ramane", vm.LightRows.Select(r => r.Label));

        // a plain result keeps the plain band and its words
        Assert.DoesNotContain("largit", WindowTexts.LightsChartLead(TraceFigures.None), StringComparison.Ordinal);
        Assert.Contains("Verde intre 0.9 si 1.1: dark-ul se poate scadea asa cum e. Galben intre 0.7 si 1.4: dark-ul e la cateva grade de lights, scade-l tot asa cum e; tot galben intre 0.4 si 0.7: dark-ul e mult mai cald, scade-l asa cum e, cu corectia cosmetica pornita. Rosu mai departe: nu se potrivesc.", WindowTexts.LightsChartLead(TraceFigures.None), StringComparison.Ordinal);
        using (Ui.Use(UiLanguage.English))
        {
            Assert.Contains($"Green between {RunReport.F(t.DirectLow, 2)} and {RunReport.F(t.DirectHigh, 2)}: the dark can be subtracted as it is (0.9 .. 1.1, widened to where what the subtraction leaves reaches the noise of a light). Yellow from there to 0.7 and 1.4: the dark is a few degrees off, subtract it as it is all the same; yellow too between 0.4 and 0.7: the dark is much warmer, subtract it as it is, with the cosmetic correction on. Red beyond: they do not match.", WindowTexts.LightsChartLead(t), StringComparison.Ordinal);
            Assert.DoesNotMatch(PlainWords.EnglishTabWords(), WindowTexts.LightsChartLead(t));
        }
    }

    [Fact]
    public async Task R123_ChoosingTheStackLimitJudgesCheckNineAgainWithoutReadingAFrame()
    {
        // twenty darks of noise 4 with five lights of noise 6: enough at 10 %, few at 5 % (R-024)
        using SessionFixture f = new SessionFixture()
            .WithDarkSeries(20, i => new SyntheticDark { Seed = 100 + i, Noise = 4, Hot = SyntheticLight.Lattice })
            .WithLights(5, i => new SyntheticLight { Seed = 300 + i, Hot = SyntheticLight.Lattice, Stars = SyntheticLight.ThreeStars });
        MainViewModel vm = new();
        await vm.OpenAsync(f.Root);
        DarkSeriesResult first = vm.Result!;
        RowVm Nine(string label) => vm.Sections.Single(s => s.Title.StartsWith("9.", StringComparison.Ordinal)).Rows.Single(row => row.Label == label);

        // the core's label and options, 10 % selected after the analysis; no other row offers a choice
        ChoiceVm choice = Nine("cu n cadre").Choice!;
        Assert.Equal("fata de un master dark ideal, stack-ul poate fi mai zgomotos cu cel mult:", choice.Label);
        Assert.Equal(["5 %", "10 %"], choice.Options);
        Assert.Equal(1, choice.SelectedIndex);
        Assert.Single(vm.Sections.SelectMany(s => s.Rows), row => row.HasChoice);
        Assert.Equal("OK", Nine("verdict").Verdict);
        string leaks = vm.Sections[1].Rows[^1].Value;

        // 5 %: the verdict, the frames needed, the ratings and the report's text follow; the figures are the same objects
        using (LogCapture capture = LogCapture.Start())
        {
            choice.SelectedIndex = 0;
            // the pick has its line in the log, with what check 9 then reads (R-101)
            Assert.Contains("check 9 judged again: the stack may be 5 % noisier; enough=Warning framesNeeded=" + vm.Result!.Verdicts.Enough.FramesNeeded.ToString(CultureInfo.InvariantCulture), capture.Messages);
        }

        Assert.Same(first.Darks, vm.Result!.Darks);
        Assert.Same(first.Lights, vm.Result.Lights);
        Assert.Equal(0.05, vm.Result.Verdicts.Enough.Stack!.Limit);
        Assert.Equal("ATENTIE", Nine("verdict").Verdict);
        Assert.Contains("peste limita de 5 %", Nine("verdict").Rest, StringComparison.Ordinal);
        Assert.StartsWith(RunReport.Frames(vm.Result.Verdicts.Enough.FramesNeeded) + " pentru un stack cu cel mult 5 % mai zgomotos decat cu un master dark ideal; ", Nine("ajung de la").Value, StringComparison.Ordinal);
        Assert.Equal("putine", Nine("cu n cadre").Table!.Rows.Single(row => row[0] == "20 (acum)")[4]);
        Assert.Equal(0, Nine("cu n cadre").Choice!.SelectedIndex);
        Assert.Contains("peste limita de 5 %", vm.Report, StringComparison.Ordinal);
        Assert.Equal(leaks, vm.Sections[1].Rows[^1].Value);

        // the same option again does nothing; an index outside the options neither
        DarkSeriesResult strict = vm.Result;
        Nine("cu n cadre").Choice!.SelectedIndex = 0;
        Nine("cu n cadre").Choice!.SelectedIndex = 7;
        vm.ChooseStackLimit(-1);
        Assert.Same(strict, vm.Result);

        // back at 10 %: the first verdict
        Nine("cu n cadre").Choice!.SelectedIndex = 1;
        Assert.Equal("OK", Nine("verdict").Verdict);
        Assert.Equal(first.Verdicts.Enough.FramesNeeded, vm.Result.Verdicts.Enough.FramesNeeded);

        // the choice is not kept: after 5 %, a new analysis of the folder starts at 10 % again
        Nine("cu n cadre").Choice!.SelectedIndex = 0;
        await vm.OpenAsync(f.Root);
        Assert.Equal(1, Nine("cu n cadre").Choice!.SelectedIndex);
        Assert.Equal("OK", Nine("verdict").Verdict);

        // without lights there is no stack to limit: no choice
        using SessionFixture alone = new SessionFixture().WithDarkSeries(10, i => new SyntheticDark { Seed = 100 + i, Noise = 2 });
        MainViewModel plain = new();
        await plain.OpenAsync(alone.Root);
        Assert.DoesNotContain(plain.Sections.SelectMany(s => s.Rows), row => row.HasChoice);
        Assert.Equal(["cadre", "zgomotul masterului", "fata de masterul de acum", "cum e"], plain.Sections.Single(s => s.Title.StartsWith("9.", StringComparison.Ordinal)).Rows.Single(row => row.Label == "cu n cadre").Table!.Header);
    }

    [Fact]
    public async Task R071_WithoutAnEndTheWarmingChartKeepsTheOneGuide()
    {
        // five darks: under the six the end of the series of R-023 needs
        using SessionFixture f = new SessionFixture().WithDarkSeries(5, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticLight.Lattice });
        MainViewModel vm = new();
        await vm.OpenAsync(f.Root);
        Assert.Equal([1.0], vm.WarmingGuides.Select(g => g.Value));
        Assert.All(vm.Frames, row => Assert.False(row.Off));
        Assert.Equal(DarkReport.WarmingChartNote(vm.Result!), vm.WarmingNote);
    }

    [Fact]
    public async Task R070_OpeningAFolderRunsTheWholeAnalysisByItself()
    {
        using SessionFixture f = WindowFixture.Session();
        MainViewModel vm = new();

        await vm.OpenAsync(f.Root);

        Assert.True(vm.HasResult);
        Assert.False(vm.IsRunning);
        Assert.True(vm.IsIdle);
        Assert.False(vm.HasProblem);
        Assert.Equal(f.Root, vm.Folder);
        Assert.Equal(6, vm.Frames.Count);
        Assert.Equal(4, vm.Lights.Count);
        Assert.StartsWith("darkscheck ", vm.Report, StringComparison.Ordinal);
        Assert.Null(vm.Status);
        // without a dispatcher the progress callbacks land on pool threads in any order, so only the range is pinned
        Assert.InRange(vm.Progress, 0, 1);
    }

    [Fact]
    public async Task R070_AFolderThatCannotBeAnalysedBecomesTheProblemCard()
    {
        using TempWorkspace ws = new();
        MainViewModel vm = new();

        await vm.OpenAsync(Path.Combine(ws.Dir, "missing"));

        Assert.True(vm.HasProblem);
        Assert.False(vm.HasResult);
        Assert.False(vm.IsRunning);
        Assert.True(vm.HasFolder);
        Assert.Contains("missing", vm.ProblemText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task R070_StoppingTheRunLeavesNoResultAndSaysSo()
    {
        using SessionFixture f = WindowFixture.Session();
        MainViewModel vm = new();

        Task run = vm.OpenAsync(f.Root);
        vm.CancelPending();
        await run;

        Assert.False(vm.HasResult);
        Assert.False(vm.IsRunning);
        Assert.False(vm.HasProblem);
        Assert.Equal(WindowTexts.Cancelled, vm.Status);
    }

    /// <summary>The wait screen's line once Stop is pressed, as the tests' Romanian writes it (R-128).</summary>
    private const string StoppingLine = "Se opreste... Cadrele la care se lucreaza acum se termina intai.";

    /// <summary>
    /// Stop says so at once (R-128, CR-022): with the press the wait line becomes the stopping
    /// line and the Stop buttons' switch goes off, and the reports of the frames that were in
    /// work, delivered after the press, change neither the line nor the bar. The posts are held
    /// back by a queued context, so at least one report of the run is delivered only after the
    /// press, as on the window's dispatcher when frames finish after it.
    /// </summary>
    [Fact]
    public void R128_StopSaysSoAtOnceAndNoLaterReportWritesOverIt()
    {
        using SessionFixture f = WindowFixture.Session();
        MainViewModel vm = new();
        using QueuedContext ctx = new();

        Task run = vm.OpenAsync(f.Root);
        Assert.True(vm.CanStop);
        ctx.WaitForAPost();   // at least one report of the run is queued, undelivered
        List<string> lines = [];
        List<double> bars = [];
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.BusyMessage))
            {
                lines.Add(vm.BusyMessage);
            }
            else if (e.PropertyName == nameof(vm.Progress))
            {
                bars.Add(vm.Progress);
            }
        };
        vm.Stop();

        Assert.Equal(StoppingLine, vm.BusyMessage);
        Assert.True(vm.IsRunning);
        Assert.False(vm.CanStop);
        ctx.RunUntil(run);

        Assert.True(run.IsCompletedSuccessfully);
        Assert.Equal([StoppingLine], lines);
        Assert.Empty(bars);
        Assert.False(vm.IsRunning);
        Assert.False(vm.CanStop);
        Assert.False(vm.HasResult);
        Assert.False(vm.HasProblem);
        Assert.Equal("Analiza a fost oprita.", vm.Status);
    }

    /// <summary>
    /// A run that fails after Stop was pressed on it is a stopped run, not a problem (R-128): the
    /// window says the analysis was stopped and shows no problem card beside it. The folder here
    /// does not exist, so the run has failed by the time its outcome is queued; Stop is pressed
    /// before the outcome is delivered. The log keeps the failure, on a line of its own, and has
    /// no line that says a problem card shows.
    /// </summary>
    [Fact]
    public void R128_AFailureOfARunThatWasStoppedIsNotShownAsAProblem()
    {
        using TempWorkspace ws = new();
        MainViewModel vm = new();
        using LogCapture log = LogCapture.Start();
        using QueuedContext ctx = new();

        Task run = vm.OpenAsync(Path.Combine(ws.Dir, "missing"));
        ctx.WaitForAPost();   // the failed run's outcome is queued, undelivered
        vm.Stop();
        ctx.RunUntil(run);

        Assert.True(run.IsCompletedSuccessfully);
        Assert.False(vm.HasProblem);
        Assert.False(vm.HasResult);
        Assert.False(vm.IsRunning);
        Assert.Equal("Analiza a fost oprita.", vm.Status);
        LogCapture.Captured line = Assert.Single(log.Events, e => e.Message.EndsWith(", once it was asked to stop; the window says it was stopped", StringComparison.Ordinal));
        Assert.StartsWith("run 1 failed after ", line.Message, StringComparison.Ordinal);
        Assert.IsAssignableFrom<IOException>(line.Exception);
        Assert.DoesNotContain(log.Messages, m => m.Contains("the problem card shows", StringComparison.Ordinal));
    }

    /// <summary>
    /// The run after a stopped one starts with its own wait line and a Stop that works, and
    /// ends with a result (R-128); Stop without a run, or pressed again, changes nothing. Which
    /// of its own lines the new run shows is not asked: its counts are delivered on other
    /// threads here and may already have replaced the opening line.
    /// </summary>
    [Fact]
    public async Task R128_ARunAfterAStoppedOneStartsWithAWorkingStop()
    {
        using SessionFixture f = WindowFixture.Session();
        MainViewModel vm = new();
        vm.Stop();
        Assert.Equal("", vm.BusyMessage);
        Assert.False(vm.CanStop);

        Task first = vm.OpenAsync(f.Root);
        vm.Stop();
        vm.Stop();
        await first;
        Assert.False(vm.CanStop);
        Assert.False(vm.HasResult);

        Task second = vm.OpenAsync(f.Root);
        Assert.True(vm.CanStop);
        Assert.NotEqual(StoppingLine, vm.BusyMessage);
        Assert.NotEqual("", vm.BusyMessage);
        await second;

        Assert.True(vm.HasResult);
        Assert.False(vm.CanStop);
        Assert.Null(vm.Status);
    }

    /// <summary>The stopping line in both languages, in plain words (R-128).</summary>
    [Fact]
    public void R128_TheStoppingLineIsInBothLanguages()
    {
        Assert.Equal(StoppingLine, WindowTexts.Stopping);
        Assert.DoesNotMatch(PlainWords.RomanianTabWords(), WindowTexts.Stopping);
        using IDisposable english = Ui.Use(UiLanguage.English);
        Assert.Equal("Stopping... The frames being worked on now are finished first.", WindowTexts.Stopping);
        Assert.DoesNotMatch(PlainWords.EnglishTabWords(), WindowTexts.Stopping);
    }

    [Fact]
    public async Task R070_OpeningAnotherFolderDropsTheFirstResult()
    {
        using SessionFixture a = WindowFixture.Session();
        using SessionFixture b = new SessionFixture().WithDarkSeries(4, i => new SyntheticDark { Seed = 900 + i, Hot = SyntheticLight.Lattice }, inSubfolder: false);
        MainViewModel vm = new();

        await vm.OpenAsync(a.Root);
        Assert.Equal(4, vm.Lights.Count);
        await vm.OpenAsync(b.Root);

        Assert.Equal(b.Root, vm.Folder);
        Assert.Equal(4, vm.Frames.Count);
        Assert.Empty(vm.Lights);
        Assert.False(vm.HasLights);
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("3", 3)]
    [InlineData("0", 0)]
    [InlineData("abc", 0)]
    public void R070_TheThreadsInputIsAPositiveCountOrTheDefault(string typed, int expected)
    {
        using TestSettings.Own _ = new();
        MainViewModel vm = new() { ThreadsText = typed };
        Assert.Equal(expected, vm.Options.Threads);
    }

    [Fact]
    public async Task R078_TheScaleTabIsEmptyBeforeAResultAndFilledAfter()
    {
        using TestSettings.Own _ = new();
        using SessionFixture f = WindowFixture.Session();
        MainViewModel vm = new();
        Assert.Empty(vm.ScaleRows);
        Assert.Empty(vm.ScaleParagraphs);
        await vm.OpenAsync(f.Root);
        Assert.True(vm.HasResult);
        Assert.Equal(11, vm.ScaleRows.Count);
        Assert.Equal(4, vm.ScaleParagraphs.Count);
        Assert.Equal("fisier", vm.ScaleRows[0].Label);
    }

    [Fact]
    public async Task R126_TheSessionCardWarnsWhenTheNamesAreNotInTheOrderTheFramesWereTaken()
    {
        // CR-013: the card is fed by the console's session rows, the line about the names with them
        using SessionFixture f = WindowFixture.Session();
        File.WriteAllBytes(Path.Combine(f.DarksDir, "DSC_9999.fit"), new SyntheticDark { Seed = 199 }.Build(SessionFixture.FirstStart.AddSeconds(-120), 120, 400));
        MainViewModel vm = new();

        await vm.OpenAsync(f.Root);

        RowVm row = Assert.Single(vm.SessionRows, r => r.Value.StartsWith("numele fisierelor din darks nu sunt in ordinea", StringComparison.Ordinal));
        Assert.Equal("ATENTIE", row.Label);
        Assert.Contains("DSC_9999.fit, dar a fost facut dupa el", row.Value, StringComparison.Ordinal);
    }

    [Fact]
    public async Task R071_TheTabsHoldTheSectionsTheTablesTheMapsAndTheCharts()
    {
        using SessionFixture f = WindowFixture.Session();
        MainViewModel vm = new();

        await vm.OpenAsync(f.Root);
        DarkSeriesResult r = vm.Result!;

        // the session card: the inventory lines and the darks' header rows, as the console prints them
        Assert.Contains(vm.SessionRows, row => row.Label == "darks" && row.Value.Contains("6 cadre", StringComparison.Ordinal));
        Assert.Contains(vm.SessionRows, row => row.Label == "1 ADU-eq");
        Assert.StartsWith("=== DARK-URI: cadre citite 6 din 6", vm.HeaderLine, StringComparison.Ordinal);
        Assert.Equal(InventoryReport.HeaderRows(r.Inventory).Select(row => row.Label), vm.SessionRows.Take(InventoryReport.HeaderRows(r.Inventory).Count).Select(row => row.Label));

        // one card per check, the rows the core wrote, the verdict as a chip with the rest beside it; the cards in the
        // console's order, numbered as they stand, check 2 right under the session card (ADR 0041, ADR 0046)
        Assert.Equal(["2. CAT DE BINE SE POTRIVESTE DARK-UL CU LIGHTS-URILE", "3. SCURGERI DE LUMINA SI DIFERENTE PE CADRU", "4. INCALZIREA CAMEREI IN TIMPUL SERIEI", "5. ZGOMOTUL FIECARUI CADRU", "6. PIXELI FIERBINTI", "7. MODEL FIX: CE E LA FEL IN TOATE CADRELE", "8. PIXELI MORTI SI SATURATI", "9. CATE DARK-URI AJUNG", "INDEX"], vm.Sections.Select(s => s.Title));
        Assert.Equal(DarkReport.Sections(r).Select(s => s.Title), vm.Sections.Select(s => s.Title));
        RowVm verdict = vm.Sections[1].Rows[^1];
        Assert.Equal("verdict", verdict.Label);
        Assert.True(verdict.HasVerdict);
        Assert.Equal("OK", verdict.Verdict);
        Assert.StartsWith("nicio margine", verdict.Rest, StringComparison.Ordinal);
        Assert.Equal("OK: " + verdict.Rest, verdict.Value);
        // the verdicts of checks 3 and 4 one statement per line, the console's words cut at its "; " (ADR 0047)
        Assert.StartsWith("nicio margine", verdict.Lines[0], StringComparison.Ordinal);
        Assert.DoesNotContain("; ", verdict.Lines[0], StringComparison.Ordinal);
        Assert.True(verdict.Lines.Count >= 2, "the leak verdict has more than one statement");
        Assert.Equal(verdict.Rest, string.Join("; ", verdict.Lines));
        RowVm warming = vm.Sections[2].Rows[^1];
        Assert.Equal("verdict", warming.Label);
        Assert.True(warming.Lines.Count >= 2, "the warming verdict has more than one statement");
        Assert.Equal(warming.Rest, string.Join("; ", warming.Lines));
        RowVm label = vm.Sections[^1].Rows.Single(row => row.Label == "eticheta");
        Assert.False(label.HasVerdict);
        Assert.Equal(label.Value, label.Rest);

        // the tables are the console's rows, cell for cell
        Assert.Equal(DarkReport.FrameRows(r).Select(FrameRowVm.From), vm.Frames);
        Assert.Equal(DarkReport.LightRows(r).Select(LightRowVm.From), vm.Lights);
        Assert.Equal(DarkReport.FrameRows(r)[1].Residual, vm.Frames[1].Residual);
        Assert.Equal(DarkReport.FrameRows(r)[1].Light, vm.Frames[1].Light);
        Assert.StartsWith("[pixelii verzi G1;", vm.FrameTableNote, StringComparison.Ordinal);
        Assert.StartsWith("[pixelii verzi G1;", vm.LightTableNote, StringComparison.Ordinal);

        // the three maps, with the report's row under each
        Assert.Equal(["MASTER DARK", "MASTER BIAS", "DARK MINUS BIAS"], vm.Maps.Select(m => m.Title));
        Assert.All(vm.Maps, m => Assert.True(m.HasImage));
        Assert.Equal(DarkOutputs.MapRaster(r.Darks.MeanMaps[r.ReferencePlane])!.Value.W, vm.Maps[0].Image!.PixelWidth);
        Assert.StartsWith("centru ", vm.Maps[2].Note, StringComparison.Ordinal);

        // the charts: one point per frame, the figures of the records, the guides from Th
        Assert.Equal(6, vm.WarmingPoints.Count);
        Assert.Equal(r.Darks.Frames[2].AmpRatioMedian, vm.WarmingPoints[2].Y);
        Assert.Equal(r.Darks.Frames[2].Residuals[r.ReferencePlane].Sigma, vm.ResidualPoints[2].Y);
        Assert.Equal(r.Verdicts.Noise.OutlierLimitAdu, Assert.Single(vm.ResidualGuides).Value);
        Assert.Equal(r.Darks.Frames[2].Residuals[r.ReferencePlane].RowBandingRatio, vm.BandingPoints[2].Y);
        Assert.Equal(r.Darks.Noise.Curve.Select(p => p.Measured), vm.NoisePoints.Select(p => p.Y));
        Assert.Equal(r.Darks.Noise.Curve.Select(p => p.Expected), vm.NoiseExpected.Select(p => p.Y));
        Assert.Equal(4, vm.LightPoints.Count);
        Assert.Equal(r.Lights!.Frames[1].AmpRatioMedian, vm.LightPoints[1].Y);
        Assert.Equal([Th.MatchDirectLow, Th.MatchDirectHigh, Th.MatchNearLow, Th.MatchNearHigh, Th.MatchWarmLow], vm.LightGuides.Select(g => g.Value));
        Assert.Equal(VerdictPalette.Warn, vm.LightPoints[1].Colour);

        // the hot-pixel, lights and index rows are the sections' rows; the Rezumat's check 6 card keeps only the
        // stability and the verdict, the Pixeli fierbinti tab all five (R-071, ADR 0041)
        Assert.Equal(["pixeli peste prag", "pe culori, peste 20", "cat de fierbinti", "stabilitate", "verdict"], vm.HotRows.Select(row => row.Label));
        Assert.Equal(["stabilitate", "verdict"], vm.Sections[4].Rows.Select(row => row.Label));
        Assert.Equal(vm.HotRows.TakeLast(2).Select(row => row.Value), vm.Sections[4].Rows.Select(row => row.Value));
        Assert.Equal(vm.LightRows.Select(row => row.Value), vm.Sections[0].Rows.Select(row => row.Value));
        Assert.Equal(vm.IndexRows.Select(row => row.Value), vm.Sections[^1].Rows.Select(row => row.Value));

        // a row's lines and table reach the view as the core gave them (R-031, R-024, R-051, R-063)
        RowVm stability = vm.HotRows.Single(row => row.Label == "stabilitate");
        Assert.Equal(4, stability.Lines.Count);
        Assert.Equal(string.Join("; ", stability.Lines), stability.Rest);
        Assert.Null(stability.Table);
        RowVm hotVerdict = vm.HotRows.Single(row => row.Label == "verdict");
        Assert.Equal([hotVerdict.Rest], hotVerdict.Lines);
        RowVm curve = vm.Sections.Single(s => s.Title.StartsWith("9.", StringComparison.Ordinal)).Rows.Single(row => row.Label == "cu n cadre");
        Assert.Equal(["cadre", "zgomotul masterului", "fata de masterul de acum", "stack mai zgomotos cu", "cum e"], curve.Table!.Header);
        Assert.Equal(r.Verdicts.Enough.Points.Count, curve.Table.Rows.Count);
        Assert.All(curve.Table.RowCells, cells => Assert.Equal(TableVm.Columns, cells.Count));
        RowVm overlap = vm.LightRows.Single(row => row.Label == "in masterul dark");
        Assert.Equal(["prag", "pixeli", "procent"], overlap.Table!.Header);
        Assert.Equal(4, overlap.Table.Rows.Count);
        Assert.StartsWith("cati dintre acesti pixeli", overlap.Table.Note, StringComparison.Ordinal);
        Assert.Empty(overlap.Lines);
        Assert.Empty(curve.Lines);
        Assert.Contains(vm.LightRows, row => row.Label == "index dark-uri" && row.Value == r.Index.Tag);
        Assert.Contains(vm.LightRows, row => row.Label == "index lights");

        // R-078: the tab "Explicatii scara ADU" shows the core's scale rows and paragraphs, nothing reworded
        Assert.Equal(ScaleReport.Rows(r).Select(row => row.Label), vm.ScaleRows.Select(row => row.Label));
        Assert.Equal(ScaleReport.Rows(r).Select(row => row.Value), vm.ScaleRows.Select(row => row.Value));
        Assert.Equal(ScaleReport.Paragraphs(r), vm.ScaleParagraphs);
        Assert.Equal("EXPLICATII SCARA ADU", vm.ScaleTitle);

        // R-071 / ADR 0016: every row carries the core's bold parts, and the emphasis splits the text where they are
        foreach (SectionVm card in vm.Sections)
        {
            Assert.Equal(DarkReport.Sections(r).Single(s => s.Title == card.Title).Rows.Where(row => row.Summary).Select(row => row.BoldParts), card.Rows.Select(row => row.Bold));
        }

        Assert.Equal(ScaleReport.Rows(r).Select(row => row.BoldParts), vm.ScaleRows.Select(row => row.Bold));
        RowVm master = vm.Sections.Single(s => s.Title.StartsWith("9.", StringComparison.Ordinal)).Rows.Single(row => row.Label == "master");
        Assert.Single(master.Bold);
        Assert.Equal([("30 cadre -> ", false), (master.Bold[0], true), (" zgomot", false)], Emphasis.Segments("30 cadre -> " + master.Bold[0] + " zgomot", master.Bold).Select(p => (p.Text, p.Bold)).Take(3).ToList()[..3]);
        Assert.Equal([("a ", false), ("1.43 ADU", true), (" b ", false), ("1.43 ADU", true)], Emphasis.Segments("a 1.43 ADU b 1.43 ADU", ["1.43 ADU"]));
        Assert.Equal([("plain", false)], Emphasis.Segments("plain", []));
        // a mark is a figure of its own: not the tail of a longer number, not glued to a sign or a point
        Assert.Equal([("11.43 ADU si ", false), ("1.43 ADU", true)], Emphasis.Segments("11.43 ADU si 1.43 ADU", ["1.43 ADU"]));
        Assert.Equal([("+0.47 ADU-eq2 ", false), ("+0.47 ADU-eq", true)], Emphasis.Segments("+0.47 ADU-eq2 +0.47 ADU-eq", ["+0.47 ADU-eq"]));
        Assert.Empty(Emphasis.Segments("", ["x"]));
        Assert.Equal(r.Label, vm.Label);
        Assert.Equal(r.Index.Tag, vm.Tag);
        Assert.EndsWith("-" + vm.Tag, vm.Label, StringComparison.Ordinal);
    }

    [Fact]
    public async Task R071_WithoutBiasesOrLightsTheMapsAndTheLightsTabSayWhy()
    {
        using SessionFixture f = new SessionFixture().WithDarkSeries(4, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticLight.Lattice });
        MainViewModel vm = new();

        await vm.OpenAsync(f.Root);

        Assert.True(vm.Maps[0].HasImage);
        Assert.False(vm.Maps[1].HasImage);
        Assert.False(vm.Maps[2].HasImage);
        Assert.Empty(vm.Lights);
        Assert.Empty(vm.LightPoints);
        Assert.Equal("", vm.LightTableNote);
        RowVm lights = Assert.Single(vm.LightRows);
        Assert.Equal("NEMASURAT", lights.Verdict);
        Assert.Equal("sesiunea nu are lights", lights.Rest);
    }

    [Fact]
    public async Task R072_TheReportTabIsTheConsoleText()
    {
        using TestSettings.Own _ = new();
        using SessionFixture f = WindowFixture.Session();
        MainViewModel vm = new() { ThreadsText = "2" };

        await vm.OpenAsync(f.Root);

        using StringWriter stdout = new();
        using StringWriter stderr = new();
        int code = DarksCheck.Cli.Program.Run([f.Root, "--threads", "2"], stdout, stderr);
        Assert.Equal(0, code);
        Assert.Equal(stdout.ToString().ReplaceLineEndings("\n"), vm.Report.ReplaceLineEndings("\n"));
    }

    [Fact]
    public async Task R073_ThePartnerReachesTheRunAndIsNeitherRememberedNorKeptForAnotherFolder()
    {
        using TestSettings.Own own = new();
        using SessionFixture f = WindowFixture.Session();
        using SessionFixture p = WindowFixture.Partner();
        MainViewModel vm = new();
        Assert.False(vm.HasPartner);
        Assert.Equal(WindowTexts.NoPartner, vm.PartnerText);

        // chosen before any folder: nothing to run yet
        await vm.ChoosePartnerAsync(p.Root);
        Assert.True(vm.HasPartner);
        Assert.Equal(p.Root, vm.PartnerText);
        Assert.False(vm.HasResult);
        // not stored (R-075, ADR 0041): a new window starts without it, and the settings file never names it
        vm.ThreadsText = "2";
        Assert.False(new MainViewModel().HasPartner);
        Assert.DoesNotContain(Path.GetFileName(p.Root), File.ReadAllText(own.FilePath), StringComparison.Ordinal);

        await vm.OpenAsync(f.Root);
        Assert.NotNull(vm.Result!.Partner);
        Assert.Equal(p.Root, vm.Result.Partner!.Folder);
        Assert.Contains(vm.IndexRows, row => row.Label == "dark-uri / partener" && row.Value.StartsWith("pixelii fierbinti sunt in dark-urile sesiunii de 0.5", StringComparison.Ordinal));
        // lights at 1.3 of darks that are 0.5 of the partner: 0.65, a much warmer partner
        Assert.Contains(vm.IndexRows, row => row.Label == "lights / partener" && row.Value.StartsWith("pixelii fierbinti sunt in lights de 0.6", StringComparison.Ordinal));
        Assert.Contains(vm.IndexRows, row => row.Label == "verdict partener" && row.Verdict == "ATENTIE" && row.Rest.StartsWith("scade partenerul asa cum e, cu corectia cosmetica pornita", StringComparison.Ordinal));

        // a choice after a run runs the folder again at once, no button to press (ADR 0048): clearing takes the
        // partner's rows away
        await vm.ChoosePartnerAsync(null);
        Assert.False(vm.HasPartner);
        Assert.Null(vm.Status);
        Assert.True(vm.HasResult);
        Assert.Null(vm.Result!.Partner);
        Assert.DoesNotContain(vm.IndexRows, row => row.Label == "dark-uri / partener");

        // choosing it brings them back, and the same folder chosen again runs again too
        await vm.ChoosePartnerAsync(p.Root);
        Assert.True(vm.HasPartner);
        DarkSeriesResult before = vm.Result!;
        Assert.NotNull(before.Partner);
        Assert.Contains(vm.IndexRows, row => row.Label == "dark-uri / partener");
        await vm.ChoosePartnerAsync(p.Root);
        Assert.NotSame(before, vm.Result);
        Assert.NotNull(vm.Result!.Partner);

        // a partner is kept for a rerun of the same folder and dropped when another folder is opened, like the lights folder (R-122)
        await vm.RerunAsync();
        Assert.True(vm.HasPartner);
        Assert.NotNull(vm.Result!.Partner);
        using SessionFixture other = WindowFixture.Session(lights: 2);
        await vm.OpenAsync(other.Root);
        Assert.False(vm.HasPartner);
        Assert.Equal(WindowTexts.NoPartner, vm.PartnerText);
        Assert.Null(vm.Result!.Partner);
    }

    [Fact]
    public async Task R074_ExportWritesTheFilesIntoTheChosenFolderOnly()
    {
        using SessionFixture f = WindowFixture.Session();
        using TempWorkspace outDir = new();
        MainViewModel vm = new();
        await vm.OpenAsync(f.Root);

        vm.Export(outDir.Dir);

        Assert.StartsWith("Scris:", vm.Status, StringComparison.Ordinal);
        string[] files = Directory.GetFiles(outDir.Dir).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToArray()!;
        Assert.Equal(["darkscheck-biases.csv", "darkscheck-darks.csv", "darkscheck-lights.csv", "darkscheck-map-bias.png", "darkscheck-map-dark-minus-bias.png", "darkscheck-map-dark.png", "darkscheck-report.txt"], files);
        Assert.Equal(vm.Report.ReplaceLineEndings("\n"), File.ReadAllText(Path.Combine(outDir.Dir, "darkscheck-report.txt")).ReplaceLineEndings("\n"));
        Assert.DoesNotContain(Directory.GetFiles(f.DarksDir), p => Path.GetFileName(p).StartsWith("darkscheck", StringComparison.Ordinal));

        // inside the session: refused, as --out is, and nothing written there
        vm.Export(Path.Combine(f.Root, "rapoarte"));
        Assert.StartsWith("EROARE: fisierele nu se pot scrie in folderul sesiunii sau intr-unul din el (", vm.Status, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Path.Combine(f.Root, "rapoarte")));
    }

    /// <summary>
    /// CR-031: the dialog of `Write the files...` started in the open folder, which the export refuses, and the
    /// refusal was the console's, naming `--out`. The window proposes the folder above and refuses in its own words.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task R074_TheWindowProposesAFolderTheExportAcceptsAndRefusesInItsOwnWords(bool english)
    {
        using IDisposable lang = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        using SessionFixture f = WindowFixture.Session();
        using SessionFixture other = WindowFixture.Session(lights: 2);
        using SessionFixture p = WindowFixture.Partner();
        MainViewModel vm = new();

        // nothing to propose before a result
        Assert.Null(vm.ExportStart);

        await vm.OpenAsync(f.Root);
        await vm.ChooseLightsFromAsync(other.LightsDir);
        await vm.ChoosePartnerAsync(p.Root);

        // the folder that holds the session, which the export takes; the session's own folder it refuses
        Assert.Equal(Path.GetDirectoryName(f.Root), vm.ExportStart, StringComparer.OrdinalIgnoreCase);
        (string Dir, string En, string Ro)[] refused =
        [
            (f.Root, "the session's folder", "folderul sesiunii"),
            (Path.Combine(p.Root, "rapoarte"), "the partner's folder", "folderul partenerului"),
            (other.LightsDir, "the chosen lights' folder", "folderul lights-urilor alese"),
        ];
        foreach ((string dir, string en, string ro) in refused)
        {
            vm.Export(dir);
            Assert.StartsWith(
                english ? $"ERROR: the files cannot be written into {en} or one inside it (" : $"EROARE: fisierele nu se pot scrie in {ro} sau intr-unul din el (",
                vm.Status,
                StringComparison.Ordinal);
            Assert.EndsWith(
                english ? "): nothing is written there. Choose a folder outside it." : "): acolo nu se scrie nimic. Alege un folder din afara lui.",
                vm.Status,
                StringComparison.Ordinal);
            Assert.DoesNotContain("--out", vm.Status, StringComparison.Ordinal);
        }

        Assert.DoesNotContain(Directory.GetFiles(f.Root), x => Path.GetFileName(x).StartsWith("darkscheck", StringComparison.Ordinal));
    }

    /// <summary>
    /// CR-033: an export into the folder of an earlier one left that run's files beside the new ones. The window
    /// removes the files of the set the new run does not write and names them under the written ones; one that
    /// another program holds is named as left.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task R074_AnExportOverAnEarlierOneNamesTheFilesItRemovedAndTheOnesItCouldNot(bool english)
    {
        using IDisposable lang = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        using SessionFixture f = WindowFixture.Session();
        using SessionFixture library = WindowFixture.Partner();
        using TempWorkspace outDir = new();
        MainViewModel vm = new();
        await vm.OpenAsync(f.Root);
        vm.Export(outDir.Dir);
        Assert.Equal(7, Directory.GetFiles(outDir.Dir).Length);
        Assert.DoesNotContain(english ? "earlier run" : "rulare mai veche", vm.Status, StringComparison.Ordinal);

        await vm.OpenAsync(library.Root);
        string held = Path.Combine(outDir.Dir, "darkscheck-lights.csv");
        using (FileStream open = new(held, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            vm.Export(outDir.Dir);
        }

        string[] written = [Path.Combine(outDir.Dir, "darkscheck-report.txt"), Path.Combine(outDir.Dir, "darkscheck-darks.csv"), Path.Combine(outDir.Dir, "darkscheck-map-dark.png")];
        string[] removed = [Path.Combine(outDir.Dir, "darkscheck-biases.csv"), Path.Combine(outDir.Dir, "darkscheck-map-bias.png"), Path.Combine(outDir.Dir, "darkscheck-map-dark-minus-bias.png")];
        Assert.Equal(
            (english ? "Written:\n" : "Scris:\n") + string.Join("\n", written)
            + (english ? "\nRemoved, left by an earlier run:\n" : "\nSters, ramas de la o rulare mai veche:\n") + string.Join("\n", removed)
            + (english
                ? "\nLeft by an earlier run and could not be removed (it may be open in another program); not this run's:\n"
                : "\nRamas de la o rulare mai veche si nu s-a putut sterge (poate e deschis in alt program); nu e al rularii asteia:\n") + held,
            vm.Status);
        Assert.Equal(written.Append(held).Order(StringComparer.Ordinal), Directory.GetFiles(outDir.Dir).Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// CR-032: the frames table's last column was named `>20` whatever limit the frames were counted at. On a short
    /// series the limit is raised, and the column and its hint name the one used; the sentence on the Hot pixels
    /// tab, under its rows, shown for every set, names no fixed limit for "hot".
    /// </summary>
    [Fact]
    public async Task R033_TheWindowNamesTheHotLimitTheSetWasCountedAt()
    {
        MainViewModel vm = new();
        Assert.Equal(">20", vm.HotHeader);

        // ISO 400 and 20 s: 20 ADU-eq would be 3 ADU in the file, so 5 ADU is used, which is 30 ADU-eq
        using SessionFixture brief = new SessionFixture().WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i, Noise = 0.5, Hot = [(21, 20, 7), (41, 41, 40)] }, exposure: 20);
        await vm.OpenAsync(brief.Root);
        Assert.Equal(">30", vm.HotHeader);
        Assert.Equal(DarkReport.HotColumnHeader(vm.Result!), vm.HotHeader);
        Assert.Equal("cati pixeli din cadru trec de 30 ADU-eq, pe pixelii verzi G1", vm.HotHeaderTip);
        Assert.Equal("pe culori, peste 30", vm.HotRows[1].Label);

        // a folder that cannot be opened after it: the result is forgotten, and the column is `>20` again
        await vm.OpenAsync(Path.Combine(brief.Root, "lipsa"));
        Assert.True(vm.HasProblem);
        Assert.Null(vm.Result);
        Assert.Equal(">20", vm.HotHeader);
        await vm.OpenAsync(brief.Root);
        Assert.Equal(">30", vm.HotHeader);

        // a set at the reference settings after it: the column is `>20` again
        using SessionFixture usual = WindowFixture.Session();
        await vm.OpenAsync(usual.Root);
        Assert.Equal(">20", vm.HotHeader);
        Assert.Equal("pe culori, peste 20", vm.HotRows[1].Label);

        Assert.Contains("cati sunt peste fiecare prag (cinci, de la 10 la 500 ADU-eq; la o serie scurta sau la ISO mic cele mai mici sunt ridicate, iar randurile spun la cat), cati sunt fierbinti pe fiecare culoare, ", vm.HotTabLead, StringComparison.Ordinal);
        using (Ui.Use(UiLanguage.English))
        {
            Assert.Contains("how many are above each threshold (five, from 10 to 500 ADU-eq; on a short or low-ISO series the lowest ones are raised, and the rows say to what), how many of each colour are hot, ", vm.HotTabLead, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// CR-020: after a partner that failed, the result holds no partner, and the export wrote its files into the
    /// partner's folder when that one was picked.
    /// </summary>
    [Fact]
    public async Task R074_ExportIntoTheFolderOfAPartnerThatFailedIsRefused()
    {
        using SessionFixture f = WindowFixture.Session();
        // darks of another size than the session's: the run ends with the partner's error
        using SessionFixture p = new SessionFixture().WithDarkSeries(3, i => new SyntheticDark { Seed = 900 + i, Width = 128, Height = 96 }, inSubfolder: false);
        MainViewModel vm = new();
        await vm.OpenAsync(f.Root);
        await vm.ChoosePartnerAsync(p.Root);
        Assert.Null(vm.Result!.Partner);
        Assert.NotNull(vm.Result.PartnerError);

        foreach (string dir in new[] { p.Root, Path.Combine(p.Root, "rapoarte") })
        {
            vm.Export(dir);
            Assert.StartsWith("EROARE: fisierele nu se pot scrie in folderul partenerului sau intr-unul din el", vm.Status, StringComparison.Ordinal);
        }

        Assert.False(Directory.Exists(Path.Combine(p.Root, "rapoarte")));
        Assert.DoesNotContain(Directory.GetFiles(p.Root), x => Path.GetFileName(x).StartsWith("darkscheck", StringComparison.Ordinal));

        // elsewhere the files are written, the partner's error in the report
        using TempWorkspace outDir = new();
        vm.Export(outDir.Dir);
        Assert.StartsWith("Scris:", vm.Status, StringComparison.Ordinal);
    }

    [Fact]
    public void R074_ExportWithoutAResultDoesNothing()
    {
        using TempWorkspace outDir = new();
        MainViewModel vm = new();

        vm.Export(outDir.Dir);

        Assert.Null(vm.Status);
        Assert.Empty(Directory.GetFiles(outDir.Dir));
    }

    [Fact]
    public void R075_TheSettingsAreRememberedBetweenRunsAndFallBackWhenInvalid()
    {
        using TestSettings.Own own = new();
        MainViewModel first = new();
        Assert.Equal("", first.ThreadsText);
        Assert.Equal("60", first.MaxFramesText);
        Assert.Equal("2", first.IsoFactorText);
        Assert.Equal("6", first.DoublingText);

        first.ThreadsText = "3";
        first.MaxFramesText = "20";
        first.IsoFactorText = "1.8";
        first.DoublingText = "7";
        Assert.True(File.Exists(own.FilePath));

        MainViewModel second = new();
        Assert.Equal("3", second.ThreadsText);
        Assert.Equal("20", second.MaxFramesText);
        Assert.Equal("1.8", second.IsoFactorText);
        Assert.Equal("7", second.DoublingText);
        DarkOptions o = second.Options;
        Assert.Equal((3, 20, 1.8, 7.0), (o.Threads, o.MaxFrames, o.IsoFactorPerStop, o.DoublingCelsius));

        // not a number, a comma, zero: the core's defaults, and the field says so
        second.MaxFramesText = "x";
        second.IsoFactorText = "1,5";
        second.DoublingText = "0";
        Assert.False(second.MaxFramesIsValid);
        Assert.False(second.IsoFactorIsValid);
        Assert.False(second.DoublingIsValid);
        o = second.Options;
        Assert.Equal((Th.MaxFramesInMemory, 2.0, Th.DoublingCelsius), (o.MaxFrames, o.IsoFactorPerStop, o.DoublingCelsius));

        // an unreadable file means the defaults, not a crash
        File.WriteAllText(own.FilePath, "{ not json");
        MainViewModel third = new();
        Assert.Equal("60", third.MaxFramesText);
    }

    [Fact]
    public async Task R076_TheDoublingAndTheIsoFactorReachTheDegreesAndTheNormalisation()
    {
        using TestSettings.Own _ = new();
        using SessionFixture f = WindowFixture.Session();
        MainViewModel vm = new() { DoublingText = "12" };
        await vm.OpenAsync(f.Root);
        double ratio = vm.Result!.Lights!.LightsOverDark.Ratio;
        Assert.InRange(ratio, 1.25, 1.35);
        Assert.Equal(12 * Math.Log2(ratio), vm.Result.Lights.LightsOverDark.DeltaCelsius, 1e-9);
        Assert.Equal(12.0, vm.Result.Darks.Normalisation.DoublingCelsius);
        Assert.Contains("semnalul termic se dubleaza la fiecare 12 grade", vm.Report, StringComparison.Ordinal);

        // a gain of 1 per stop: ISO changes nothing, so lights at ISO 800 read their raw ratio
        using SessionFixture iso = new SessionFixture().WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticLight.Lattice })
            .WithLights(3, i => new SyntheticLight { Seed = 300 + i, Hot = SyntheticLight.Lattice, HotFactor = 2 }, iso: 800);
        MainViewModel linear = new() { IsoFactorText = "2" };
        await linear.OpenAsync(iso.Root);
        Assert.InRange(linear.Result!.Lights!.LightsOverDark.Ratio, 0.95, 1.05);
        MainViewModel flat = new() { IsoFactorText = "1" };
        await flat.OpenAsync(iso.Root);
        Assert.InRange(flat.Result!.Lights!.LightsOverDark.Ratio, 1.9, 2.1);
        Assert.Contains("o treapta de ISO inmulteste semnalul cu 1.00 (setarea ta)", flat.Report, StringComparison.Ordinal);
    }

    [Fact]
    public async Task R077_ASessionWithoutDarksIsAProblemUntilAPartnerIsChosenThenRunsWithIt()
    {
        using TestSettings.Own _ = new();
        using SessionFixture s = new SessionFixture().WithLights(3, i => new SyntheticLight { Seed = 300 + i, Hot = SyntheticLight.Lattice, HotFactor = 1.3, Stars = SyntheticLight.ThreeStars });
        using SessionFixture p = WindowFixture.Partner();
        MainViewModel vm = new();

        await vm.OpenAsync(s.Root);
        Assert.True(vm.HasProblem);
        Assert.False(vm.HasResult);
        Assert.Contains("\"Alege partener...\" in fereastra", vm.ProblemText, StringComparison.Ordinal);

        // the problem card's button: the choice runs the folder again with it
        await vm.ChoosePartnerAsync(p.Root);

        Assert.Null(vm.Status);
        Assert.True(vm.HasResult);
        Assert.False(vm.HasProblem);
        Assert.Equal(p.Root, vm.Result!.DarksFromPartner);
        Assert.Contains(vm.IndexRows, row => row.Label == "dark-uri (partener)");
        Assert.DoesNotContain(vm.IndexRows, row => row.Label == "partener");
        Assert.Contains(vm.SessionRows, row => row.Label == "darks" && row.Value.StartsWith("(lipsa; se folosesc dark-urile partenerului", StringComparison.Ordinal));
        Assert.StartsWith("=== DARK-URI (ale partenerului", vm.HeaderLine, StringComparison.Ordinal);
        Assert.Equal(3, vm.Lights.Count);
        Assert.Equal(3, vm.Frames.Count);
        Assert.Contains(vm.SessionRows, row => row.Label == "aparat" && row.Value == "NIKON D3300");

        // the export never writes into the partner whose darks the run took (R-074)
        vm.Export(Path.Combine(p.Root, "rapoarte"));
        Assert.StartsWith("EROARE: fisierele nu se pot scrie in folderul partenerului sau intr-unul din el (", vm.Status, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Path.Combine(p.Root, "rapoarte")));

        // a partner that does not open says so on the card
        await vm.ChoosePartnerAsync(Path.Combine(p.Root, "nu-exista"));
        Assert.True(vm.HasProblem);
        Assert.StartsWith("partenerul: nu gasesc folderul", vm.ProblemText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task R122_TheLightsFolderReachesTheRunAndIsNeitherRememberedNorKeptForAnotherFolder()
    {
        using TestSettings.Own _ = new();
        using SessionFixture library = WindowFixture.Partner();
        using SessionFixture s = WindowFixture.Session();
        MainViewModel vm = new();
        Assert.False(vm.HasLightsFrom);
        Assert.Equal(WindowTexts.NoLightsFrom, vm.LightsFromText);

        // chosen before any folder: nothing to run yet
        await vm.ChooseLightsFromAsync(s.LightsDir);
        Assert.True(vm.HasLightsFrom);
        Assert.Equal(s.LightsDir, vm.LightsFromText);
        Assert.Null(vm.Status);
        Assert.False(vm.HasResult);
        Assert.False(new MainViewModel().HasLightsFrom);

        await vm.OpenAsync(library.Root);
        Assert.True(vm.HasResult);
        Assert.True(vm.HasLights);
        Assert.Equal(4, vm.Lights.Count);
        Assert.Equal(s.LightsDir, vm.Result!.Inventory.Session.LightsDir);
        Assert.Contains(vm.SessionRows, row => row.Label == "lights" && row.Value == s.LightsDir + " (4 cadre .fit; alese de tine)");
        // lights at 1.3 of darks that are 0.5 of the library: 0.65, a much warmer dark
        Assert.Contains(vm.LightRows, row => row.Label == "verdict" && row.Verdict == "ATENTIE" && row.Rest.StartsWith("scade dark-ul asa cum e, cu corectia cosmetica pornita", StringComparison.Ordinal));
        Assert.Equal(Path.GetFileName(library.Root) + "-" + vm.Result.Index.Tag, vm.Label);

        // the export never writes into the folder the lights were chosen from (R-055, the rule "Read-only input")
        vm.Export(Path.Combine(s.LightsDir, "rapoarte"));
        Assert.StartsWith("EROARE: fisierele nu se pot scrie in folderul lights-urilor alese sau intr-unul din el (", vm.Status, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Path.Combine(s.LightsDir, "rapoarte")));

        // choosing or clearing after a run runs the folder again at once, no button to press (ADR 0048): the
        // session's folder gives its lights\, and clearing leaves the library without lights
        DarkSeriesResult before = vm.Result!;
        await vm.ChooseLightsFromAsync(s.Root);
        Assert.Null(vm.Status);
        Assert.NotSame(before, vm.Result);
        Assert.Equal(s.LightsDir, vm.Result!.Inventory.Session.LightsDir);
        Assert.True(vm.HasLights);
        await vm.ChooseLightsFromAsync(null);
        Assert.False(vm.HasLightsFrom);
        Assert.True(vm.HasResult);
        Assert.False(vm.HasLights);

        // the same lights chosen again run again too; a choice is kept for a rerun of the same folder and
        // dropped when another folder is opened
        await vm.ChooseLightsFromAsync(s.LightsDir);
        Assert.True(vm.HasLights);
        DarkSeriesResult first = vm.Result!;
        await vm.ChooseLightsFromAsync(s.LightsDir);
        Assert.NotSame(first, vm.Result);
        Assert.True(vm.HasLights);
        await vm.RerunAsync();
        Assert.True(vm.HasLightsFrom);
        Assert.True(vm.HasLights);
        await vm.OpenAsync(s.Root);
        Assert.False(vm.HasLightsFrom);
        Assert.Equal(WindowTexts.NoLightsFrom, vm.LightsFromText);
        Assert.Contains(vm.SessionRows, row => row.Label == "lights" && row.Value == "lights\\ (4 cadre .fit)");

        // a lights folder that does not open says so on the card
        await vm.ChooseLightsFromAsync(Path.Combine(s.Root, "nu-exista"));
        Assert.True(vm.HasProblem);
        Assert.StartsWith("lights-urile alese: nu gasesc folderul", vm.ProblemText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task R066_ASessionWithoutDarksShowsItsOwnLabelAndSaysItIsTheLights()
    {
        using TestSettings.Own _ = new();
        using SessionFixture s = new SessionFixture().WithLights(3, i => new SyntheticLight { Seed = 300 + i, Hot = SyntheticLight.Lattice, HotFactor = 1.3, Stars = SyntheticLight.ThreeStars });
        using SessionFixture p = WindowFixture.Partner();
        MainViewModel vm = new();
        vm.Partner = p.Root;

        await vm.OpenAsync(s.Root);
        Assert.True(vm.HasResult);
        string like = Math.Round(vm.Result!.LightsIndex, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture);
        Assert.Equal(Path.GetFileName(s.Root) + "-idx" + like, vm.Label);
        Assert.Equal("idx" + like, vm.Tag);
        Assert.Equal(WindowTexts.IndexLeadLights, vm.IndexLead);
        Assert.Contains("dark-urile partenerului", vm.IndexLead, StringComparison.Ordinal);
        Assert.Contains(vm.IndexRows, row => row.Label == "dark-uri (partener)" && row.Value.EndsWith("; eticheta " + Path.GetFileName(p.Root) + "-" + vm.Result.Index.Tag, StringComparison.Ordinal));
        Assert.Contains(vm.IndexRows, row => row.Label == "eticheta" && row.Value == vm.Label);

        // a session with darks keeps the darks' label and the usual text
        using SessionFixture with = WindowFixture.Session();
        await vm.OpenAsync(with.Root);
        Assert.Equal(Path.GetFileName(with.Root) + "-" + vm.Result!.Index.Tag, vm.Label);
        Assert.Equal(WindowTexts.IndexLead, vm.IndexLead);
    }

    /// <summary>
    /// The text under the label said the index is worked out for ISO 400 and 120 s also for darks that do not
    /// say their ISO, above an INDEX row that says it is in the file's ADU.
    /// </summary>
    [Fact]
    public async Task R087_TheTextUnderTheLabelSaysWhenTheFilesDoNotGiveTheSettings()
    {
        using TestSettings.Own _ = new();
        using SessionFixture silent = new SessionFixture().WithDarkSeries(5, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticLight.Lattice }, iso: null);
        using SessionFixture known = new SessionFixture().WithDarkSeries(5, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticLight.Lattice });
        MainViewModel vm = new();

        await vm.OpenAsync(silent.Root);
        Assert.True(vm.HasResult);
        Assert.False(vm.Result!.Darks.SaysSettings);
        Assert.Equal(WindowTexts.IndexLeadNoSettings, vm.IndexLead);
        Assert.StartsWith(
            "Indexul e un numar pentru cat de cald a fost senzorul: valoarea medie a pixelilor fierbinti din master de pe locurile 5-20 pe fiecare megapixel, numarand de la cel mai fierbinte. "
            + "Fisierele acestui set nu spun ISO-ul sau expunerea, asa ca indexul e in ADU din fisier si se compara doar cu seturi facute la aceleasi setari. "
            + "Cu cat senzorul a fost mai cald, cu atat indexul e mai mare. Eticheta e numele folderului plus idx si indexul rotunjit",
            vm.IndexLead,
            StringComparison.Ordinal);
        Assert.DoesNotContain("socotita pentru ISO", vm.IndexLead, StringComparison.Ordinal);

        // darks that say their settings keep the usual text
        await vm.OpenAsync(known.Root);
        Assert.True(vm.Result!.Darks.SaysSettings);
        Assert.Equal(WindowTexts.IndexLead, vm.IndexLead);
        Assert.Contains("numarand de la cel mai fierbinte, socotita pentru ISO 400 si 120 s. Cu cat senzorul", vm.IndexLead, StringComparison.Ordinal);

        using (Ui.Use(UiLanguage.English))
        {
            Assert.StartsWith(
                "The index is a number for how warm the sensor was: the average value of the master's hot pixels at places 5-20 per megapixel, counting from the hottest. "
                + "This set's files do not give the ISO or the exposure, so the index is in ADU of the file and compares only with sets made at the same settings. "
                + "The warmer the sensor, the higher the index. The label is the folder's name plus idx and the rounded index",
                WindowTexts.IndexLeadNoSettings,
                StringComparison.Ordinal);
            Assert.Contains("counting from the hottest, worked out for ISO 400 and 120 s. The warmer the sensor", WindowTexts.IndexLead, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheNumbersAreParsedWithTheInvariantCulture()
    {
        using TestSettings.Own _ = new();
        MainViewModel vm = new() { IsoFactorText = "1.5", DoublingText = "5.5" };
        Assert.Equal(1.5, vm.Options.IsoFactorPerStop);
        Assert.Equal(5.5, vm.Options.DoublingCelsius);
        Assert.Equal("1.5", 1.5.ToString(CultureInfo.InvariantCulture));
    }
}
