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

using LightsCheck.Core;

namespace LightsCheck.Tests;

/// <summary>
/// What the series report says when a piece it needs is not there: which biases are missing,
/// that there are too few good frames to compare the sky's two ends (R-024; CR-038 of the
/// review of 2026-11-13), and that too few frames have a position, or none stays (R-103;
/// CR-041).
/// </summary>
public class SeriesMissingPiecesTests
{
    /// <summary>The one row with the given label, English or Romanian by the language of the moment.</summary>
    private static ReportRow Row(IReadOnlyList<ReportRow> rows, bool english, string en, string ro)
        => Assert.Single(rows, x => x.Label == (english ? en : ro));

    /// <summary>A series run on the fixture's folder, on two threads.</summary>
    private static SeriesResult Run(SessionFixture f) => SeriesRun.Run(f.Root, new SeriesOptions(Threads: 2));

    /// <summary>
    /// Without a bias the two rows say what they said: the biases are missing, and at least two
    /// are needed (R-024).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R024_WithoutABiasTheRowsSayTheBiasesAreMissing(bool english)
    {
        using IDisposable _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern);

        SeriesResult r = Run(f);

        ReportRow exposure = Row(SeriesReport.SummaryRows(r), english, "exposure", "expunere");
        Assert.Equal(english ? "NOT MEASURED" : "NEMASURAT", exposure.Verdict);
        Assert.EndsWith(
            english ? "; the read noise could not be measured (the biases are missing)" : "; zgomotul de citire nu s-a putut masura (lipsesc bias-urile)",
            exposure.Value, StringComparison.Ordinal);
        Assert.Equal(
            english ? "could not be measured (at least two biases are needed in biases\\)" : "nu s-a putut masura (trebuie cel putin doua bias-uri in biases\\)",
            Row(SeriesReport.NoiseRows(r), english, "read noise", "zgomot de citire").Value);
    }

    /// <summary>
    /// One bias is there, so `the biases are missing` is false: the exposure row says there is
    /// only one and two are needed; the `read noise` row already said it (R-024, CR-038).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R024_WithOneBiasTheExposureRowSaysThereIsOnlyOne(bool english)
    {
        using IDisposable _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern, biases: 1);

        SeriesResult r = Run(f);

        ReportRow exposure = Row(SeriesReport.SummaryRows(r), english, "exposure", "expunere");
        Assert.Equal(english ? "NOT MEASURED" : "NEMASURAT", exposure.Verdict);
        Assert.EndsWith(
            english
                ? "; the read noise could not be measured (there is only one bias, and two are needed)"
                : "; zgomotul de citire nu s-a putut masura (e un singur bias, si trebuie doua)",
            exposure.Value, StringComparison.Ordinal);
        Assert.Equal(
            english ? "could not be measured (at least two biases are needed in biases\\)" : "nu s-a putut masura (trebuie cel putin doua bias-uri in biases\\)",
            Row(SeriesReport.NoiseRows(r), english, "read noise", "zgomot de citire").Value);
    }

    /// <summary>
    /// Three biases whose first is junk, or of another size than the second: there are biases
    /// and more than two, so neither `the biases are missing` nor `at least two biases are
    /// needed` is true. Both rows name the two files that were read (R-024, CR-038).
    /// </summary>
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void R024_TwoBiasesThatDoNotGiveTheReadNoiseAreNamed(bool english, bool anotherSize)
    {
        using IDisposable _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern, biases: 3);
        File.WriteAllBytes(
            Path.Combine(f.Root, "biases", "bias_0001.fit"),
            anotherSize ? FitsTestData.BuildFits(320, 240, (_, _) => 100, bitpix: 16, extraCards: FitsTestData.BayerCards("RGGB")) : new byte[100]);

        SeriesResult r = Run(f);

        string why = english
            ? "the first two biases, bias_0001.fit and bias_0002.fit, could not be read or are not the same size"
            : "primele doua bias-uri, bias_0001.fit si bias_0002.fit, nu s-au putut citi sau nu au aceeasi marime";
        Assert.Null(r.Series.ReadNoise);
        ReportRow exposure = Row(SeriesReport.SummaryRows(r), english, "exposure", "expunere");
        Assert.Equal(english ? "NOT MEASURED" : "NEMASURAT", exposure.Verdict);
        Assert.EndsWith(
            (english ? "; the read noise could not be measured (" : "; zgomotul de citire nu s-a putut masura (") + why + ")",
            exposure.Value, StringComparison.Ordinal);
        Assert.Equal(
            (english ? "could not be measured (" : "nu s-a putut masura (") + why + ")",
            Row(SeriesReport.NoiseRows(r), english, "read noise", "zgomot de citire").Value);
    }

    /// <summary>
    /// Three frames of which two are trailed leave one good frame: the sky's two ends cannot be
    /// compared, and the rows say that, not that the sky could not be measured, every frame's
    /// sky being in the table. The exposure verdict, read from the biases and the sampled
    /// frames, is still given (R-024, CR-038).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R024_WithUnderTwoGoodFramesTheSkyRowsSayThereAreTooFew(bool english)
    {
        using IDisposable _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        (double Dx, double Dy, double Elongation, double PauseSeconds)[] frames = [(0, 0, 1.0, 0), (0.5, 0.2, 2.0, 1), (12, 0, 2.0, 30)];
        using SessionFixture f = new SessionFixture().WithStarSeries(frames, biases: 2);

        SeriesResult r = Run(f);

        Assert.Equal(1, r.Series.GoodCount);
        Assert.All(r.Frames, x => Assert.NotNull(x.Measurement));   // every frame's sky was measured
        ReportRow exposure = Row(SeriesReport.SummaryRows(r), english, "exposure", "expunere");
        Assert.True(exposure.Verdict is "GOOD" or "MARGINAL" or "BUNA" or "LA LIMITA", exposure.Verdict);
        Assert.StartsWith(
            english
                ? "too few good frames to compare the sky at the start and at the end; the weakest is channel "
                : "prea putine cadre bune ca sa se compare cerul de la inceput cu cel de la sfarsit; cel mai slab e canalul ",
            exposure.Value, StringComparison.Ordinal);
        ReportRow sky = SeriesReport.NoiseRows(r)[0];
        Assert.StartsWith(english ? "sky background" : "fondul cerului", sky.Label, StringComparison.Ordinal);
        Assert.Equal(
            english
                ? "- (too few good frames to compare the start with the end)"
                : "- (prea putine cadre bune ca sa se compare inceputul cu sfarsitul)",
            sky.Value);
    }

    /// <summary>
    /// Biases that give a read noise and no light measured: the sample is empty, and the
    /// exposure row says no frame was read, in the words of the `fixed pattern` row, not that
    /// the biases are missing (R-024, CR-038).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R024_WithBiasesAndNoFrameReadTheExposureRowSaysSo(bool english)
    {
        using IDisposable _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern.Take(2).ToList(), biases: 2);
        foreach (string light in Directory.GetFiles(f.LightsDir))
        {
            File.WriteAllBytes(light, new byte[100]);
        }

        SeriesResult r = Run(f);

        Assert.NotNull(r.Series.ReadNoise);
        ReportRow exposure = Row(SeriesReport.SummaryRows(r), english, "exposure", "expunere");
        Assert.Equal(english ? "NOT MEASURED" : "NEMASURAT", exposure.Verdict);
        Assert.EndsWith(
            english
                ? "; the shot/read ratio could not be measured (no frame read)"
                : "; raportul shot/citire nu s-a putut masura (niciun cadru citit)",
            exposure.Value, StringComparison.Ordinal);
    }

    /// <summary>
    /// A session of one frame: its rows say a single frame has nothing to be aligned with,
    /// where they said `the frames are aligned on frame 1` and then `the frames could not be
    /// aligned` (R-103, CR-041). `frames aligned: 1 of 1` is true and stays.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R103_ASessionOfOneFrameSaysItHasNothingToBeAlignedWith(bool english)
    {
        using IDisposable _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern.Take(1).ToList());

        SeriesResult r = Run(f);

        string why = english ? "a single frame has nothing to be aligned with" : "un singur cadru nu are cu ce sa fie aliniat";
        Assert.Equal(1, r.Dither.Registered);
        Assert.EndsWith("); " + why, SeriesReport.ScaleLine(r), StringComparison.Ordinal);
        AssertTooFewAligned(r, english, why);
        Assert.Contains(english ? "frames aligned: 1 of 1" : "cadre aliniate: 1 din 1", SeriesReport.DitherRows(r)[0].Value, StringComparison.Ordinal);
    }

    /// <summary>
    /// Six frames of which only the first has a position, the others having three stars each:
    /// the rows say no other frame could be aligned with it, where `how often` read `no move`
    /// and the longest stretch `frames 1-6`, as if the mount had stood still (R-103, CR-041).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R103_WhenOnlyTheReferenceHasAPositionTheRowsSaySo(bool english)
    {
        using IDisposable _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        SeriesFrame[] frames =
        [
            new(0, 0, 1.0, 0), new(0.5, 0.2, 1.0, 1, StarsKept: 3), new(12, 0, 1.0, 30, StarsKept: 3), new(12.5, 0.3, 1.0, 1, StarsKept: 3),
            new(12, -15, 1.0, 30, StarsKept: 3), new(12.5, -15, 1.0, 1, StarsKept: 3),
        ];
        using SessionFixture f = new SessionFixture().WithStarSeries(frames);

        SeriesResult r = Run(f);

        string why = english ? "no other frame could be aligned with frame 1" : "niciun alt cadru nu s-a putut alinia cu cadrul 1";
        Assert.Equal(1, r.Dither.Registered);
        Assert.EndsWith(english ? "; the frames are aligned on frame 1" : "; cadrele sunt aliniate dupa cadrul 1", SeriesReport.ScaleLine(r), StringComparison.Ordinal);
        AssertTooFewAligned(r, english, why);
    }

    /// <summary>
    /// Three frames with three stars each: the first measured frame is the reference, and not
    /// even it has a position, too few stars to align anything on. The `scale` line then says
    /// the frames were not aligned, as it does without a reference, not `the frames are aligned
    /// on frame 1` above rows that say no frame could be aligned (R-103; the review of the
    /// branch, 2026-11-27).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R103_WhenNotEvenTheReferenceHasAPositionTheScaleLineSaysSo(bool english)
    {
        using IDisposable _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        SeriesFrame[] frames = [new(0, 0, 1.0, 0, StarsKept: 3), new(0.5, 0.2, 1.0, 1, StarsKept: 3), new(12, 0, 1.0, 30, StarsKept: 3)];
        using SessionFixture f = new SessionFixture().WithStarSeries(frames);

        SeriesResult r = Run(f);

        Assert.Equal(1, r.ReferenceIndex);
        Assert.Equal(0, r.Dither.Registered);
        Assert.EndsWith(english ? "; the frames were not aligned" : "; cadrele nu s-au aliniat", SeriesReport.ScaleLine(r), StringComparison.Ordinal);
        AssertTooFewAligned(r, english, english ? "no frame could be aligned" : "niciun cadru nu s-a putut alinia", patternStatus: false);
    }

    /// <summary>
    /// Two frames that cannot be read: no frame has a position and none stays. The rows say
    /// no frame could be aligned, and the `leave out of stack` row says no frame stays, where
    /// it read `0 frames stay, that is 0 s of exposure` (R-103, CR-041).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R103_WhenNoFrameHasAPositionAndNoneStaysTheRowsSaySo(bool english)
    {
        using IDisposable _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        using SessionFixture f = new SessionFixture().WithStarSeries(SessionFixture.Pattern.Take(2).ToList());
        foreach (string light in Directory.GetFiles(f.LightsDir))
        {
            File.WriteAllBytes(light, new byte[100]);
        }

        SeriesResult r = Run(f);

        string why = english ? "no frame could be aligned" : "niciun cadru nu s-a putut alinia";
        Assert.Equal(0, r.Dither.Registered);
        IReadOnlyList<ReportRow> summary = SeriesReport.SummaryRows(r);
        ReportRow dithering = Row(summary, english, "dithering", "dithering");
        Assert.Equal(english ? "UNDETERMINED" : "NEDETERMINAT", dithering.Verdict);
        Assert.Equal(why, dithering.Value);
        Assert.Equal("- (" + why + ")", Row(summary, english, "polar alignment", "aliniere polara").Value);
        IReadOnlyList<ReportRow> rows = SeriesReport.DitherRows(r);
        Assert.Equal("- (" + why + ")", Row(rows, english, "how often", "cat de des").Value);
        Assert.Equal("- (" + why + ")", Row(rows, english, "longest stretch without a move", "cel mai lung sir fara miscare").Value);
        Assert.Equal("- (" + why + ")", Row(rows, english, "pattern in the stack", "pattern in stiva").Value);
        Assert.Equal(
            english ? "2 frames (the list is under REJECTED); no frame stays" : "2 cadre (lista e la RESPINSE); nu ramane niciun cadru",
            Row(summary, english, "leave out of stack", "de scos din stiva").Value);
    }

    /// <summary>
    /// Six frames whose third and fourth have no position, three stars each: the longest
    /// stretch without a move is frames 1-2, not the frames 1-5 it was while a frame without a
    /// position counted as one that did not move (R-019, CR-041).
    /// </summary>
    [Fact]
    public void R019_TheLongestStretchRowStopsAtAFrameWithoutAPosition()
    {
        using IDisposable _ = Ui.Use(UiLanguage.English);
        SeriesFrame[] frames =
        [
            new(0, 0, 1.0, 0), new(0.5, 0.2, 1.0, 1), new(0.6, 0.2, 1.0, 1, StarsKept: 3), new(0.7, 0.3, 1.0, 1, StarsKept: 3),
            new(0.8, 0.3, 1.0, 1), new(12.5, -15, 1.0, 30),
        ];
        using SessionFixture f = new SessionFixture().WithStarSeries(frames);

        SeriesResult r = Run(f);

        Assert.Equal([true, true, false, false, true, true], r.Frames.Select(x => x.Registration!.Ok));
        Assert.Equal("frames 1-2 (2 frames in a row, 4 min)", Row(SeriesReport.DitherRows(r), true, "longest stretch without a move", "").Value);
    }

    /// <summary>
    /// The rows that say why the frames' positions are not known (R-103): the summary's
    /// dithering and polar alignment, `how often` in the console's row and in the window's
    /// table, the longest stretch, the section's verdict, and the fixed pattern unless
    /// <paramref name="patternStatus"/> is false, for a session whose pattern is refused for
    /// another reason first.
    /// </summary>
    private static void AssertTooFewAligned(SeriesResult r, bool english, string why, bool patternStatus = true)
    {
        IReadOnlyList<ReportRow> summary = SeriesReport.SummaryRows(r);
        ReportRow dithering = Row(summary, english, "dithering", "dithering");
        Assert.Equal(english ? "UNDETERMINED" : "NEDETERMINAT", dithering.Verdict);
        Assert.Equal(why, dithering.Value);
        Assert.Equal("- (" + why + ")", Row(summary, english, "polar alignment", "aliniere polara").Value);
        IReadOnlyList<ReportRow> rows = SeriesReport.DitherRows(r);
        Assert.Equal("- (" + why + ")", Row(rows, english, "how often", "cat de des").Value);
        Assert.Equal("- (" + why + ")", Row(rows, english, "longest stretch without a move", "cel mai lung sir fara miscare").Value);
        if (patternStatus)
        {
            Assert.StartsWith(
                (english ? "cannot be measured (" : "nu se poate masura (") + why + "); ",
                Row(rows, english, "fixed pattern", "pattern fix").Value, StringComparison.Ordinal);
        }

        Assert.Equal(why, Row(rows, english, "verdict", "verdict").Value);
        Assert.Equal(["- (" + why + ")", "-"], SeriesReport.DitherTables(r)[0].Rows[0]);
        Assert.Equal("- (" + why + ")", Row(SeriesReport.DitherScalarRows(r), english, "longest stretch without a move", "cel mai lung sir fara miscare").Value);
    }
}
