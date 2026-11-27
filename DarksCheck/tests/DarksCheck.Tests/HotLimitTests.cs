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

using DarksCheck.Core;

namespace DarksCheck.Tests;

/// <summary>
/// R-033 (CR-032 of the review of 2026-11-13): a text that names a hot-pixel limit names the limit the pixels were
/// counted at. A limit is never under 5 ADU in the file, so a short series has its limits in ADU-eq raised, and the
/// texts named 10, 20 and 50 ADU-eq all the same.
/// </summary>
public class HotLimitTests
{
    /// <summary>Pixels of 4, 7, 12, 40 and 200 ADU in the file, one per colour position and one more.</summary>
    private static readonly IReadOnlyList<(int X, int Y, double Adu)> Five = [(10, 10, 4), (21, 20, 7), (30, 31, 12), (41, 41, 40), (50, 50, 200)];

    private static DarkSeriesResult Run(SessionFixture s, string? against = null) => DarkSeriesRun.Run(s.Root, new DarkOptions(Threads: 2, Against: against));

    /// <summary>Six quiet darks (noise 0.5 ADU, so no pixel passes 5 ADU by chance) with <see cref="Five"/>.</summary>
    private static SessionFixture Short(double exposure, double iso = 400, IReadOnlyList<(int X, int Y, double Adu)>? hot = null) =>
        new SessionFixture().WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i, Noise = 0.5, Hot = hot ?? Five }, exposure: exposure, iso: iso);

    /// <summary>
    /// <see cref="Five"/> with 11 ADU for 12: around 30 s the limit of 50 ADU-eq is 12.4 to 12.7 ADU in the file, and
    /// a pixel of 12 would sit within the noise of it.
    /// </summary>
    private static readonly IReadOnlyList<(int X, int Y, double Adu)> ClearOfFifty = [(10, 10, 4), (21, 20, 7), (30, 31, 11), (41, 41, 40), (50, 50, 200)];

    private static string RowOf(IReadOnlyList<ReportRow> rows, string label) => rows.Single(r => r.Label == label).Value;

    private static IReadOnlyList<ReportRow> Check(DarkSeriesResult r, ReportCheck check) => DarkReport.Sections(r).Single(s => s.Check == check).Rows;

    [Fact]
    public void R033_TheLimitUsedInAduEqIsTheLevelUnlessFiveAduInTheFileIsMore()
    {
        // at the reference settings and above, a level is itself, to the last digit
        Assert.Equal(20, DarkSeriesAnalyzer.HotLevelEq(20, 1));
        Assert.Equal(20, DarkSeriesAnalyzer.HotLevelEq(20, 0.9933333333333333));
        Assert.Equal(10, DarkSeriesAnalyzer.HotLevelEq(10, 4));
        Assert.False(DarkSeriesAnalyzer.HotLifted(20, 1));

        // ISO 400 and 20 s: 20 ADU-eq would be 3.3 ADU in the file, so 5 ADU is used, which is 30 ADU-eq
        Assert.Equal(30, DarkSeriesAnalyzer.HotLevelEq(20, 1.0 / 6), 1e-9);
        Assert.True(DarkSeriesAnalyzer.HotLifted(20, 1.0 / 6));
        Assert.Equal(DarkSeriesAnalyzer.HotLevel(20, 1.0 / 6), DarkSeriesAnalyzer.HotLevelEq(20, 1.0 / 6) / 6, 1e-9);

        // ISO 400 and 30 s: 20 ADU-eq is exactly 5 ADU, not raised; 10 is raised to it
        Assert.False(DarkSeriesAnalyzer.HotLifted(20, 0.25));
        Assert.Equal(20, DarkSeriesAnalyzer.HotLevelEq(20, 0.25));
        Assert.True(DarkSeriesAnalyzer.HotLifted(10, 0.25));
        Assert.Equal(20, DarkSeriesAnalyzer.HotLevelEq(10, 0.25));
    }

    [Fact]
    public void R033_ALimitIsPrintedSoThatItIsNotTakenForAnotherThreshold()
    {
        // not raised: the level
        Assert.Equal("20", DarkReport.LimitText(20, 20));
        Assert.Equal("500", DarkReport.LimitText(500, 500));
        // raised to a figure that is no threshold's: whole
        Assert.Equal("30", DarkReport.LimitText(30, 20));
        Assert.Equal("17", DarkReport.LimitText(16.67, 10));
        Assert.Equal("80", DarkReport.LimitText(80, 50));
        // raised to a figure that rounds onto a threshold's number: the decimals that tell it apart
        Assert.Equal("19.7", DarkReport.LimitText(19.672, 10));
        Assert.Equal("20.1", DarkReport.LimitText(20.134, 20));
        Assert.Equal("49.6", DarkReport.LimitText(49.6, 20));
        Assert.Equal("20.04", DarkReport.LimitText(20.04, 20));
        Assert.Equal("100.3", DarkReport.LimitText(100.3, 50));
        // raised exactly onto a threshold: it is that threshold's limit
        Assert.Equal("20", DarkReport.LimitText(20, 10));
        Assert.Equal("50", DarkReport.LimitText(5 / 0.1, 20));
        // and so is one that two decimals cannot tell from a threshold: no `20.00` beside `20`
        Assert.Equal("20", DarkReport.LimitText(19.9967, 10));
        Assert.Equal("20", DarkReport.LimitText(20.0033, 20));
        Assert.Equal("10", DarkReport.LimitText(10.0033, 10));
        Assert.Equal("20", DarkReport.LimitText(Math.BitIncrement(20.0), 20));
        Assert.Equal("19.99", DarkReport.LimitText(19.99, 10));
    }

    /// <summary>
    /// The second review: a limit raised to within 0.005 of a threshold printed `20.00` beside `20`. Two decimals
    /// cannot tell it from the threshold, so it is that threshold's: the entries stand once, and a level is said to
    /// be raised only when its limit prints as another number than its own.
    /// </summary>
    [Fact]
    public void R033_ALimitTwoDecimalsCannotTellFromAThresholdIsThatThreshold()
    {
        // ISO 400 and 30.005 s: 10 ADU-eq is raised to 19.997, 20 is not raised
        using SessionFixture over = Short(exposure: 30.005, hot: ClearOfFifty);
        DarkSeriesResult o = Run(over);
        Assert.True(DarkSeriesAnalyzer.HotLifted(10, o.Darks.Norm));
        Assert.False(DarkSeriesAnalyzer.HotLifted(20, o.Darks.Norm));
        Assert.Equal(
            "peste 20: 4; peste 50: 2; peste 100: 2; peste 500: 1  [pixeli ai masterului, ADU-eq peste negru, toate culorile; pe acest set niciun prag nu coboara sub 20 ADU-eq (5 ADU in fisier), ca zgomotul sa nu fie numarat: 10 se numara ca 20]",
            Check(o, ReportCheck.HotPixels)[0].Value);

        // ISO 400 and 29.995 s: 20 ADU-eq is raised to 20.003, which no text can show as other than 20
        using SessionFixture under = Short(exposure: 29.995, hot: ClearOfFifty);
        DarkSeriesResult u = Run(under);
        Assert.True(DarkSeriesAnalyzer.HotLifted(20, u.Darks.Norm));
        IReadOnlyList<ReportRow> hot = Check(u, ReportCheck.HotPixels);
        Assert.Equal(
            "peste 20: 4; peste 50: 2; peste 100: 2; peste 500: 1  [pixeli ai masterului, ADU-eq peste negru, toate culorile; pe acest set niciun prag nu coboara sub 20 ADU-eq (5 ADU in fisier), ca zgomotul sa nu fie numarat: 10 se numara ca 20]",
            hot[0].Value);
        Assert.Equal("pe culori, peste 20", hot[1].Label);
        Assert.Equal(">20", DarkReport.HotColumnHeader(u));
        // no raise from 20 to 20 is explained
        Assert.StartsWith("pixel fierbinte: peste 20 ADU-eq (5 ADU in fisier); ", RowOf(ScaleReport.Rows(u), "praguri pe set"), StringComparison.Ordinal);
        Assert.StartsWith("Pragurile: un pixel e fierbinte peste 20 ADU-eq. Pe harti ", ScaleReport.Paragraphs(u)[3], StringComparison.Ordinal);
    }

    /// <summary>
    /// The second review: the decimals of a raised limit in check 2's tables, which the tests saw only as `30`.
    /// At ISO 400 and 30.5 s the master's 10 ADU-eq is counted at 19.7 and its 20 at 20: two rows, two names.
    /// </summary>
    [Fact]
    public void R033_Check2KeepsTheDecimalOfARaisedLimitBesideAThreshold()
    {
        using SessionFixture s = new SessionFixture()
            .WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i, Noise = 0.5, Hot = SyntheticLight.Lattice }, exposure: 30.5)
            .WithLights(4, i => new SyntheticLight { Seed = 300 + i, Hot = SyntheticLight.Lattice }, exposure: 30.5);
        DarkSeriesResult r = Run(s);
        foreach (string label in new[] { "in masterul dark", "masterul in lights" })
        {
            Assert.Equal(["peste 19.7", "peste 20", "peste 50", "peste 100"], Check(r, ReportCheck.Lights).Single(x => x.Label == label).Table!.Rows.Select(c => c[0]));
        }
    }

    [Fact]
    public void R033_Check6NamesEachLimitOnceAsItWasCounted()
    {
        using SessionFixture s = Short(exposure: 20);
        DarkSeriesResult r = Run(s);
        DarkSeriesAnalysis d = r.Darks;
        Assert.Equal(1.0 / 6, d.Norm, 1e-9);
        // the pixel of 4 ADU is 24 ADU-eq, over the 20 the texts named, and under the 5 ADU counted at
        Assert.Equal([4, 4, 3, 2, 1], Enumerable.Range(0, 5).Select(k => d.Master.Sum(m => m.Above[k])));
        Assert.Equal(5, d.Hot.ThresholdAdu, 1e-9);
        Assert.Equal(4, d.Hot.Hot);

        IReadOnlyList<ReportRow> hot = Check(r, ReportCheck.HotPixels);
        Assert.Equal(["pixeli peste prag", "pe culori, peste 30", "cat de fierbinti", "stabilitate", "verdict"], hot.Select(row => row.Label));
        Assert.Equal(
            "peste 30: 4; peste 50: 3; peste 100: 2; peste 500: 1  [pixeli ai masterului, ADU-eq peste negru, toate culorile; pe acest set niciun prag nu coboara sub 30 ADU-eq (5 ADU in fisier), ca zgomotul sa nu fie numarat: 10 si 20 se numara ca 30]",
            hot[0].Value);
        Assert.StartsWith("OK (informativ): 4 pixeli peste 30 ADU-eq in ", hot[^1].Value, StringComparison.Ordinal);

        using (Ui.Use(UiLanguage.English))
        {
            IReadOnlyList<ReportRow> en = Check(r, ReportCheck.HotPixels);
            Assert.Equal(["above the threshold", "by colour, above 30", "how hot", "stability", "verdict"], en.Select(row => row.Label));
            Assert.Equal(
                "above 30: 4; above 50: 3; above 100: 2; above 500: 1  [the master's pixels, ADU-eq above the black, all colours; on this set no threshold goes under 30 ADU-eq (5 ADU in the file), so that noise is not counted: 10 and 20 are counted as 30]",
                en[0].Value);
            Assert.StartsWith("OK (informative): 4 pixels above 30 ADU-eq in ", en[^1].Value, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The entry's own case: at ISO 400 and 30 s 10 ADU-eq is raised to 5 ADU in the file, which is the 20 ADU-eq
    /// of the next threshold, and the row gave one count twice, `above 10: N; above 20: N`.
    /// </summary>
    [Fact]
    public void R033_ThresholdsCountedAtOneLimitStandOnce()
    {
        using SessionFixture s = Short(exposure: 30);
        DarkSeriesResult r = Run(s);
        Assert.Equal(0.25, r.Darks.Norm, 1e-9);
        Assert.Equal([4, 4, 2, 2, 1], Enumerable.Range(0, 5).Select(k => r.Darks.Master.Sum(m => m.Above[k])));

        IReadOnlyList<ReportRow> hot = Check(r, ReportCheck.HotPixels);
        Assert.Equal(
            "peste 20: 4; peste 50: 2; peste 100: 2; peste 500: 1  [pixeli ai masterului, ADU-eq peste negru, toate culorile; pe acest set niciun prag nu coboara sub 20 ADU-eq (5 ADU in fisier), ca zgomotul sa nu fie numarat: 10 se numara ca 20]",
            hot[0].Value);
        // the hot limit itself is not raised: every text that names it stays
        Assert.Equal("pe culori, peste 20", hot[1].Label);
        Assert.StartsWith("OK (informativ): 4 pixeli peste 20 ADU-eq in ", hot[^1].Value, StringComparison.Ordinal);
        Assert.StartsWith("pixel fierbinte: peste 20 ADU-eq (5 ADU in fisier); scurgere de lumina pe harta: ", RowOf(ScaleReport.Rows(r), "praguri pe set"), StringComparison.Ordinal);
        Assert.StartsWith("Pragurile: un pixel e fierbinte peste 20 ADU-eq. Pe harti ", ScaleReport.Paragraphs(r)[3], StringComparison.Ordinal);

        using (Ui.Use(UiLanguage.English))
        {
            Assert.EndsWith("so that noise is not counted: 10 is counted as 20]", Check(r, ReportCheck.HotPixels)[0].Value, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The review of the branch: a raised limit was printed without decimals, so one that rounds onto a
    /// threshold's own number read as that threshold. At ISO 400 and 30.5 s, 10 ADU-eq is raised to 19.7, which
    /// printed `20` beside the real 20: `above 20: ...; above 20: ...`, the duplicate the entry was about. At 29.8
    /// s, 20 ADU-eq is raised to 20.1, and the texts explained a raise from 20 to `20`.
    /// </summary>
    [Fact]
    public void R033_ARaisedLimitThatRoundsOntoAThresholdKeepsADecimal()
    {
        using SessionFixture above = Short(exposure: 30.5, hot: ClearOfFifty);
        DarkSeriesResult a = Run(above);
        Assert.Equal(
            "peste 19.7: 4; peste 20: 4; peste 50: 2; peste 100: 2; peste 500: 1  [pixeli ai masterului, ADU-eq peste negru, toate culorile; pe acest set niciun prag nu coboara sub 19.7 ADU-eq (5 ADU in fisier), ca zgomotul sa nu fie numarat: 10 se numara ca 19.7]",
            Check(a, ReportCheck.HotPixels)[0].Value);
        // 20 itself is not raised there
        Assert.Equal("pe culori, peste 20", Check(a, ReportCheck.HotPixels)[1].Label);
        Assert.Equal(">20", DarkReport.HotColumnHeader(a));
        // 20 ADU-eq is 5.08 ADU in the file there, not the 5 ADU of the floor that the row above names
        Assert.StartsWith("pixel fierbinte: peste 20 ADU-eq (5.1 ADU in fisier); ", RowOf(ScaleReport.Rows(a), "praguri pe set"), StringComparison.Ordinal);

        using SessionFixture under = Short(exposure: 29.8, hot: ClearOfFifty);
        DarkSeriesResult u = Run(under);
        IReadOnlyList<ReportRow> hot = Check(u, ReportCheck.HotPixels);
        Assert.Equal(
            "peste 20.1: 4; peste 50: 2; peste 100: 2; peste 500: 1  [pixeli ai masterului, ADU-eq peste negru, toate culorile; pe acest set niciun prag nu coboara sub 20.1 ADU-eq (5 ADU in fisier), ca zgomotul sa nu fie numarat: 10 si 20 se numara ca 20.1]",
            hot[0].Value);
        Assert.Equal("pe culori, peste 20.1", hot[1].Label);
        Assert.StartsWith("OK (informativ): 4 pixeli peste 20.1 ADU-eq in ", hot[^1].Value, StringComparison.Ordinal);
        Assert.Equal(">20.1", DarkReport.HotColumnHeader(u));
        Assert.EndsWith("  latura >20.1   " + DarkReport.FrameTableNote(u), DarkReport.FrameTableHeader(u), StringComparison.Ordinal);
        Assert.StartsWith("cati pixeli din cadru trec de 20.1 ADU-eq, ", DarkReport.HotColumnTip(u), StringComparison.Ordinal);
        Assert.StartsWith(
            "pixel fierbinte: peste 20.1 ADU-eq (5 ADU in fisier: pragul e 20 ADU-eq, dar niciodata sub 5 ADU in fisier, ca zgomotul sa nu fie numarat ca pixeli fierbinti); ",
            RowOf(ScaleReport.Rows(u), "praguri pe set"),
            StringComparison.Ordinal);
        Assert.StartsWith(
            "Pragurile: un pixel e fierbinte peste 20 ADU-eq, dar niciodata sub 5 ADU in fisier, ca zgomotul sa nu fie numarat: pe acest set asta inseamna 20.1 ADU-eq. Pe harti ",
            ScaleReport.Paragraphs(u)[3],
            StringComparison.Ordinal);
    }

    [Fact]
    public void R033_AtTheReferenceSettingsEveryTextIsAsItWas()
    {
        using SessionFixture s = Short(exposure: 120);
        DarkSeriesResult r = Run(s);
        IReadOnlyList<ReportRow> hot = Check(r, ReportCheck.HotPixels);
        Assert.Equal("peste 10: 3; peste 20: 2; peste 50: 1; peste 100: 1; peste 500: 0  [pixeli ai masterului, ADU peste negru, toate culorile]", hot[0].Value);
        Assert.Equal("pe culori, peste 20", hot[1].Label);
        Assert.StartsWith("pixel fierbinte: peste 20 ADU-eq (20 ADU in fisier); ", RowOf(ScaleReport.Rows(r), "praguri pe set"), StringComparison.Ordinal);
        Assert.EndsWith("  >20   " + DarkReport.FrameTableNote(r), DarkReport.FrameTableHeader(r), StringComparison.Ordinal);
        Assert.Equal(">20", DarkReport.HotColumnHeader(r));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R033_TheScaleSectionNamesTheHotLimitTheSetWasCountedAt(bool english)
    {
        using IDisposable lang = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        using SessionFixture s = Short(exposure: 20);
        DarkSeriesResult r = Run(s);

        string limits = RowOf(ScaleReport.Rows(r), english ? "this set's limits" : "praguri pe set");
        Assert.StartsWith(
            english
                ? "hot pixel: above 30 ADU-eq (5 ADU in the file: the limit is 20 ADU-eq, but never under 5 ADU in the file, so that noise is not counted as hot pixels); light leak on the map: above 1.0 ADU-eq (0.2 ADU); "
                : "pixel fierbinte: peste 30 ADU-eq (5 ADU in fisier: pragul e 20 ADU-eq, dar niciodata sub 5 ADU in fisier, ca zgomotul sa nu fie numarat ca pixeli fierbinti); scurgere de lumina pe harta: peste 1.0 ADU-eq (0.2 ADU); ",
            limits,
            StringComparison.Ordinal);
        Assert.DoesNotContain(english ? "(3 ADU in the file)" : "(3 ADU in fisier)", limits, StringComparison.Ordinal);

        Assert.StartsWith(
            english
                ? "The thresholds: a pixel is hot above 20 ADU-eq, but never under 5 ADU in the file, so that noise is not counted: on this set that makes 30 ADU-eq. On the maps "
                : "Pragurile: un pixel e fierbinte peste 20 ADU-eq, dar niciodata sub 5 ADU in fisier, ca zgomotul sa nu fie numarat: pe acest set asta inseamna 30 ADU-eq. Pe harti ",
            ScaleReport.Paragraphs(r)[3],
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R033_TheFramesTablesLastColumnIsNamedByTheLimitUsed(bool english)
    {
        using IDisposable lang = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        using SessionFixture s = Short(exposure: 20);
        DarkSeriesResult r = Run(s);

        Assert.Equal(">30", DarkReport.HotColumnHeader(r));
        string header = DarkReport.FrameTableHeader(r);
        Assert.EndsWith((english ? "    side   >30   " : "  latura   >30   ") + DarkReport.FrameTableNote(r), header, StringComparison.Ordinal);
        // the column name still ends where the figures under it end
        string line = DarkReport.FrameLine(DarkReport.FrameRows(r)[0]);
        Assert.Equal(line.Length, header.IndexOf(">30", StringComparison.Ordinal) + 3);
        Assert.Equal(
            english ? "how many pixels of the frame go over 30 ADU-eq, on the green pixels G1" : "cati pixeli din cadru trec de 30 ADU-eq, pe pixelii verzi G1",
            DarkReport.HotColumnTip(r));
    }

    [Fact]
    public void R033_Check2NamesTheLimitsTheMasterWasCountedAt()
    {
        // lights at the darks' own short exposure, with the darks' twenty hot pixels and one more of their own
        using SessionFixture s = new SessionFixture()
            .WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i, Noise = 0.5, Hot = SyntheticLight.Lattice }, exposure: 20)
            .WithLights(4, i => new SyntheticLight { Seed = 300 + i, Hot = SyntheticLight.Lattice, Rogue = [(150, 100, 400)] }, exposure: 20);
        DarkSeriesResult r = Run(s);
        Assert.Equal(1, r.Lights!.Missed);
        Assert.Equal([30.0, 30.0, 50.0, 100.0], r.Lights.Overlap.Select(o => Math.Round(o.UsedAdu, 6)));

        IReadOnlyList<ReportRow> rows = Check(r, ReportCheck.Lights);
        foreach (string label in new[] { "in masterul dark", "masterul in lights" })
        {
            ReportRow row = rows.Single(x => x.Label == label);
            Assert.Equal(["peste 30", "peste 50", "peste 100"], row.Table!.Rows.Select(c => c[0]));
            Assert.StartsWith("peste 30: ", row.Value, StringComparison.Ordinal);
            Assert.DoesNotContain("peste 10:", row.Value, StringComparison.Ordinal);
            Assert.DoesNotContain("peste 20:", row.Value, StringComparison.Ordinal);
        }

        Assert.StartsWith("1 pixel fierbinte din lights e sub 30 ADU-eq in master ", RowOf(rows, "lipsesc din master"), StringComparison.Ordinal);
        using (Ui.Use(UiLanguage.English))
        {
            IReadOnlyList<ReportRow> en = Check(r, ReportCheck.Lights);
            Assert.StartsWith("1 hot pixel of the lights is under 30 ADU-eq in the master ", RowOf(en, "not in the master"), StringComparison.Ordinal);
            Assert.Equal(["above 30", "above 50", "above 100"], en.Single(x => x.Label == "in the dark master").Table!.Rows.Select(c => c[0]));
        }
    }

    [Fact]
    public void R033_ThePartnersSharedPixelsAreNamedByTheLimitOfEachSet()
    {
        // the session at ISO 100 and 30 s: no limit under 5 ADU in the file, which is 80 ADU-eq there; the partner at the reference settings
        using SessionFixture s = new SessionFixture().WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i, Noise = 0.5, Hot = SyntheticLight.Lattice }, exposure: 30, iso: 100);
        using SessionFixture p = new SessionFixture().WithDarkSeries(6, i => new SyntheticDark { Seed = 700 + i, Hot = SyntheticLight.Lattice }, inSubfolder: false);
        DarkSeriesResult r = Run(s, against: p.Root);
        PartnerAnalysis partner = r.Partner!;
        Assert.Equal(1.0 / 16, r.Darks.Norm, 1e-9);
        Assert.Equal(80, partner.OwnOverlapEq, 1e-9);
        Assert.Equal(80, partner.OwnHotEq, 1e-9);
        Assert.Equal(50, partner.PartnerOverlapEq, 1e-9);

        ReportRow shared = Check(r, ReportCheck.Index).Single(x => x.Label == "pixeli comuni");
        Assert.Equal(
            ["20 din 20 ai sesiunii peste 80 ADU-eq sunt peste 50 si la partener (100 %)", "20 din 20 ai partenerului peste 50 sunt peste 80 in sesiune (100 %)"],
            shared.Lines);
        using (Ui.Use(UiLanguage.English))
        {
            Assert.Equal(
                ["20 of the session's 20 above 80 ADU-eq are above 50 at the partner too (100 %)", "20 of the partner's 20 above 50 are above 80 in the session (100 %)"],
                Check(r, ReportCheck.Index).Single(x => x.Label == "shared pixels").Lines);
        }

        // two sets at the reference settings: the row as it always was
        using SessionFixture a = new SessionFixture().WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticLight.Lattice });
        ReportRow usual = Check(Run(a, against: p.Root), ReportCheck.Index).Single(x => x.Label == "pixeli comuni");
        Assert.Equal(
            ["20 din 20 ai sesiunii peste 50 ADU-eq sunt peste 50 si la partener (100 %)", "20 din 20 ai partenerului peste 50 sunt peste 20 in sesiune (100 %)"],
            usual.Lines);
    }
}
