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

namespace FlatCheck.Tests;

/// <summary>
/// The wording pieces of the structure report that both applications show, tested as
/// values. The golden files pin the whole text; these say what each piece must contain,
/// so a rewording that drops the point fails here with a reason.
/// </summary>
public class StructureReportTests
{
    static StructureResult Result(Func<int, int, double> scene, int w = 512, int h = 512)
        => StructureAnalyzer.Analyze(TestImages.From(w, h, scene));

    // ---------------------------------------------------------------- levels

    /// <summary>
    /// Siril writes the master as float divided by 65535, so the median is ~0.014. With
    /// zero decimals the line read "0 / 0" on every real master - as if the file were
    /// empty. Measured on a real Nikkor 35 ISO800 master: median 0.0143, max 0.0190.
    /// </summary>
    [Fact]
    public void LevelsOnAFloatMasterAreNotRoundedToZero()
    {
        var r = Result(FitsTestData.Scaled(FitsTestData.Radial(512, 512), 1.0 / 65535));

        string levels = StructureReport.Levels(r);

        Assert.DoesNotContain("0 / 0", levels);
        Assert.Contains("0.4578", levels);                 // 30000 / 65535
        Assert.Contains("float normalizat", levels);
    }

    [Fact]
    public void LevelsOnAnAduMasterStayWhole()
    {
        var r = Result(FitsTestData.Radial(512, 512));

        string levels = StructureReport.Levels(r);

        Assert.Contains("/ 30000", levels);
        Assert.DoesNotContain(".", levels);
        Assert.DoesNotContain("float", levels);
    }

    [Fact]
    public void TheConsoleLineAndTheWindowShareTheLevelsText()
    {
        var r = Result(FitsTestData.Scaled(FitsTestData.Radial(512, 512), 1.0 / 65535));
        var w = new StringWriter();

        StructureReport.Write(r, "x.fit", w);

        Assert.Contains("median / max ADU   : " + StructureReport.Levels(r), w.ToString());
    }

    // ---------------------------------------------------------------- the advice

    /// <summary>
    /// The figures are an upper bound: a camera-fixed part (an axis off the sensor
    /// centre, a lens with genuinely non-radial vignetting) lands in REFA too, without
    /// being a flat error. Measured: an axis decentred by 5 % of the width gives REFA on a
    /// flat that corrects perfectly. So the advice must say so BEFORE "reshoot".
    /// </summary>
    [Fact]
    public void TheReshootAdviceSaysTheFigureIsAnUpperBoundBeforeReshooting()
    {
        string advice = StructureReport.Advice("REFA");

        // The console breaks the line after "limita".
        Assert.Contains("Cifra e o limita", advice);
        Assert.Contains("nu e eroare de flat", advice);
        Assert.True(advice.IndexOf("Cifra e o limita") < advice.IndexOf("refa flat-urile"),
            "the upper-bound caveat should come before the instruction to reshoot");
    }

    // ---------------------------------------------------------------- local spots

    [Fact]
    public void TheLocalSpotWarningIsNullWhenNothingIsFlagged()
    {
        var r = Result(FitsTestData.Radial(512, 512));

        Assert.False(r.LocalSpotFlagged);
        Assert.Null(StructureReport.LocalSpotWarning(r));
    }

    /// <summary>
    /// The warning says three things or it is useless: how deep, where, and the
    /// session-versus-library question - which is the user's own framing of why a dust
    /// shadow is not a verdict.
    /// </summary>
    [Fact]
    public void TheLocalSpotWarningSaysHowDeepWhereAndForWhatUse()
    {
        var r = new StructureResult
        {
            LocalSpotPct = -4.99,
            LocalSpotX = 441,
            LocalSpotY = 297,
            LocalSpotFlagged = true,
        };

        string warning = StructureReport.LocalSpotWarning(r)!;

        Assert.StartsWith("ATENTIE", warning);
        Assert.Contains("4.99 %", warning);
        Assert.Contains("(441, 297)", warning);
        Assert.Contains("sesiunea", warning);
        Assert.Contains("biblioteca", warning);
        Assert.Contains("Tine de aparat", warning);
    }

    /// <summary>
    /// The sign is the diagnosis, so the row says which direction in words rather than
    /// leaving it to be inferred. A minus on a row called "pete locale" reads as an
    /// arithmetic slip if you do not already know direction is the point - the first
    /// question asked once the figure existed was whether it could be negative at all.
    /// </summary>
    [Theory]
    [InlineData(-0.31, "-0.31 % (mai intunecat) la (729, 873)")]
    [InlineData(0.36, "+0.36 % (mai luminos) la (729, 873)")]
    [InlineData(0.0, "+0.00 % la (729, 873)")]     // a constant residual states no direction
    public void TheLocalSpotValueNamesTheDirectionInWords(double pct, string expected)
    {
        var r = new StructureResult { LocalSpotPct = pct, LocalSpotX = 729, LocalSpotY = 873 };

        Assert.Equal(expected, StructureReport.LocalSpotValue(r));
    }

    [Fact]
    public void TheLocalSpotNoteExplainsBothDirections()
    {
        string note = StructureReport.LocalSpotNote();

        Assert.Contains("minus", note);
        Assert.Contains("mai intunecat", note);
        Assert.Contains("praf", note);
        Assert.Contains("plus", note);
        Assert.Contains("mai luminoasa", note);
        Assert.Contains("scurgere", note);
    }

    /// <summary>
    /// The note states the warning threshold, because it is the only place the user
    /// learns from where the figure starts to matter - and it takes the number from
    /// <see cref="Th.LocalSpotWarn"/> rather than spelling it out, so a recalibration
    /// cannot leave the text quoting the old value.
    ///
    /// The assertion cannot tell a literal "2" from the formatted constant while the two
    /// agree; what it catches is the two drifting apart afterwards, which is the actual
    /// risk. Same shape as `TheFixedCapsAreTheResidualScaleBoundaries`.
    /// </summary>
    [Fact]
    public void TheLocalSpotNoteQuotesTheThresholdFromTh()
    {
        string note = StructureReport.LocalSpotNote();

        Assert.Contains($"Peste {Th.LocalSpotWarn:F0} %", note);
        Assert.Contains("atentionare", note);
        Assert.Contains("informativa", note);
    }

    /// <summary>
    /// The window's corner line and vignetting note use the console's ratios: each corner over
    /// the corners' mean, and the corners' mean over the centre. On a flat field all of them
    /// are 100 %.
    /// </summary>
    [Fact]
    public void TheWindowsCornerSharesAndVignetteNoteUseTheConsolesRatios()
    {
        StructureResult r = Result((_, _) => 1000);

        string shares = StructureReport.CornerShares(r);
        Assert.Equal(r.Corners.Count, shares.Split("100.0 %").Length - 1);
        Assert.StartsWith("coltul e 100 % din centru", StructureReport.VignetteNote(r));
    }

    /// <summary>
    /// The illumination-centre note names the vertex against the sensor's centre when the fit
    /// found one inside the frame, and says why not otherwise.
    /// </summary>
    [Fact]
    public void TheWindowsCentroidNoteNamesTheVertexOrWhyThereIsNone()
    {
        StructureResult vignetted = Result((x, y) => 1000 - 0.002 * ((x - 256.0) * (x - 256.0) + (y - 256.0) * (y - 256.0)));
        StructureResult flat = Result((_, _) => 1000);

        foreach (StructureResult r in new[] { vignetted, flat })
        {
            string note = StructureReport.CentroidNote(r);
            if (r.CentroidValid)
                Assert.StartsWith($"punctul cel mai luminos e la ({r.FitCx:F0}, {r.FitCy:F0}), centrul senzorului la", note);
            else
                Assert.Equal("punctul cel mai luminos cade in afara cadrului; nu se poate masura", note);
        }
        Assert.True(vignetted.CentroidValid);
    }

    /// <summary>
    /// The console prints the whole note under the row, indented like its neighbours.
    /// </summary>
    [Fact]
    public void TheReportPrintsTheNoteUnderTheRow()
    {
        var w = new StringWriter();

        StructureReport.Write(Result(FitsTestData.Radial(512, 512)), "x.fit", w);
        string text = w.ToString();

        foreach (string line in StructureReport.LocalSpotNote().Split('\n'))
            Assert.Contains("        " + line, text);
    }

    /// <summary>
    /// The report prints the warning under the informative rows, indented like them.
    /// </summary>
    [Fact]
    public void TheReportPrintsTheWarningWhenFlagged()
    {
        const int W = 1536, H = 1024;
        var radial = FitsTestData.Radial(W, H);
        var r = Result((x, y) =>
        {
            double dx = x - 0.3 * W, dy = y - 0.3 * H;
            return radial(x, y) * (dx * dx + dy * dy < 30 * 30 ? 0.95 : 1.0);
        }, W, H);
        var w = new StringWriter();

        StructureReport.Write(r, "x.fit", w);

        Assert.Contains("    ATENTIE: pata mica de", w.ToString());
        Assert.Contains("pete locale (praf etc.) : -", w.ToString());
    }

    // ---------------------------------------------------------------- the tests' notes

    /// <summary>
    /// Every one of the five tests explains itself. Two of them - the azimuthal
    /// asymmetry and the tilt - sat in the window with a number, a verdict and no word
    /// about what they measured, because the two notes that did exist were written
    /// inline in the view-model and nobody noticed the other three were missing.
    /// Keyed by the result field name, so reordering the rows cannot silently unpair
    /// a note from its metric.
    /// </summary>
    [Theory]
    [InlineData(nameof(StructureResult.CornerSpreadPct))]
    [InlineData(nameof(StructureResult.AzimuthalMaxPct))]
    [InlineData(nameof(StructureResult.ResidualPtpPct))]
    [InlineData(nameof(StructureResult.TiltPct))]
    [InlineData(nameof(StructureResult.MaxTilePct))]
    public void EveryTestHasANote(string metric)
    {
        string note = StructureReport.TestNote(metric);

        Assert.False(string.IsNullOrWhiteSpace(note));
        Assert.True(note!.Length > 30, "a note this short explains nothing: " + note);
    }

    [Fact]
    public void AnUnknownMetricHasNoNote()
    {
        Assert.Null(StructureReport.TestNote("VignetteStops"));
    }

    /// <summary>
    /// The two that were missing say the thing that is not visible from the number: the
    /// azimuthal test compares sectors of one ring and only inside the inscribed circle,
    /// the tilt is a peak-to-peak amplitude that also catches a decentred axis.
    /// </summary>
    [Fact]
    public void TheAzimuthalNoteSaysWhatIsComparedAndWhere()
    {
        string note = StructureReport.TestNote(nameof(StructureResult.AzimuthalMaxPct))!;

        Assert.Contains("felii", note);
        Assert.Contains("inel", note);
        Assert.Contains("cercul care incape intreg in cadru", note);
    }

    [Fact]
    public void TheTiltNoteSaysItIsAnAmplitudeAndCatchesDecentring()
    {
        string note = StructureReport.TestNote(nameof(StructureResult.TiltPct))!;

        Assert.Contains("margine", note);
        Assert.Contains("mai luminoasa", note);
        Assert.Contains("descentrata", note);
    }

    /// <summary>No diacritics, like every other string the tool shows.</summary>
    [Theory]
    [InlineData(nameof(StructureResult.CornerSpreadPct))]
    [InlineData(nameof(StructureResult.AzimuthalMaxPct))]
    [InlineData(nameof(StructureResult.ResidualPtpPct))]
    [InlineData(nameof(StructureResult.TiltPct))]
    [InlineData(nameof(StructureResult.MaxTilePct))]
    public void TheNotesUseNoDiacritics(string metric)
    {
        Assert.All(StructureReport.TestNote(metric)!, c => Assert.True(c < 128, $"non-ASCII: '{c}'"));
    }

    // ---------------------------------------------------------------- the scale

    [Fact]
    public void TheScaleHeadingCountsFiveTests()
    {
        var w = new StringWriter();

        StructureReport.Write(Result(FitsTestData.Radial(512, 512)), "x.fit", w);

        Assert.Contains("SCARA celor cinci teste", w.ToString());
        Assert.Contains("pata maxima (o dala)    :", w.ToString());
        Assert.Contains("Pata maxima", StructureReport.WhyResidualMatters());
    }

    // -------------------------------------------------------------- vignetting against the profile

    static LoadedFrame MasterFrame() => new LoadedFrame
    {
        Header = new Dictionary<string, string> { ["SIMPLE"] = "T", ["FOCALLEN"] = "20", ["INSTRUME"] = "Nikon D3300" },
        FocalMm = 20,
        Camera = "Nikon D3300",
    };

    static LoadedFrame RawFrame() => new LoadedFrame
    {
        Header = new Dictionary<string, string>(),
        FocalMm = 20,
        FNumber = 2.8,
        Camera = "NIKON D3300",
        LensId = 139,
        LensMinFocalMm = 11,
        LensMaxFocalMm = 20,
        LensMaxAperture = 2.8,
    };

    /// <summary>
    /// The fixture master (k = 0.45, 0.86 stops) against the fixture profiles, through the run's
    /// own Compare.
    /// </summary>
    static StructureOutcome Compared(TempWorkspace ws, bool withRaw = true, string? lensText = null, double? fstop = null)
    {
        var sources = LensProfileTestData.Sources(ws);
        var r = Result(FitsTestData.Radial(512, 512));
        var query = new StructureQuery
        {
            Sources = sources,
            RawPath = withRaw ? "DSC_0001.NEF" : null,
            LoadInfo = _ => RawFrame(),
            LensText = lensText,
            FStop = fstop,
        };
        return StructureRun.Compare(r, MasterFrame(), query);
    }

    [Fact]
    public void TheProfileBlockNamesTheMasterEveryProfileAndTheOneThatDecides()
    {
        using var ws = new TempWorkspace();
        StructureOutcome o = Compared(ws);
        var w = new StringWriter();

        StructureReport.Write(o, "x.fit", w);
        string text = w.ToString();

        Assert.True(o.Compared);
        Assert.Contains(StructureReport.ProfilesHeading, text);
        Assert.Contains("master                  : " + StructureReport.MasterDepth(o.Profiles), text);
        var rows = StructureReport.ProfileRows(o.Profiles);
        Assert.Equal(2, rows.Count);
        Assert.Single(rows, r => r.GivesVerdict);
        Assert.Contains("<- Adobe, da verdictul", text);                // the raw's ID found the lens (R-128)
        Assert.Contains(AgainstReport.DepthScale(), text);
        Assert.Contains("simetrica in jurul centrului", text);
        foreach (ProfileRow row in rows)
        {
            Assert.Contains(row.Lens, text);
            Assert.Contains(row.Diff, text);
            Assert.Matches(@"^[+-]\d\.\d\d stopuri$", row.Diff);
            Assert.NotEmpty(row.Note);
        }
    }

    [Fact]
    public void TheVerdictIsTheWorseOfShapeAndDepth_AndTheDetailSaysBoth()
    {
        using var ws = new TempWorkspace();
        StructureOutcome o = Compared(ws);
        var w = new StringWriter();

        StructureReport.Write(o, "x.fit", w);
        string text = w.ToString();

        Assert.Equal("PERFECT", o.Structure.Verdict);                 // the fixture is purely radial
        Assert.NotEqual("PERFECT", o.Profiles.Verdict);               // but 0.2 stops deeper than the model
        Assert.Equal(o.Profiles.Verdict, o.Verdict);
        Assert.True(o.DepthCarriesTheVerdict);
        Assert.Contains("VERDICT: " + o.Verdict, text);
        string detail = StructureReport.VerdictDetail(o);
        Assert.Contains("forma     : PERFECT", detail);
        Assert.Contains("adancimea : " + o.Profiles.Verdict, detail);
        Assert.Contains(detail.Split('\n')[0], text);
        // the advice is the depth's, with the sign read as the cause
        Assert.Equal(StructureReport.DepthAdvice(o.Profiles.Deciding.DiffStops, o.Profiles.Verdict), StructureReport.Advice(o));
        Assert.Contains(o.Profiles.Deciding.DiffStops > 0 ? "MAI MULT" : "MAI PUTIN", StructureReport.Advice(o));
    }

    /// <summary>
    /// The depth scale is the residual scale in stops - the same Th.Resid* through
    /// 2^|D| - 1: the boundaries in stops must be the ones the one-line scale prints, and the
    /// note under the window's one table (R-126) must say it is not a new threshold.
    /// </summary>
    [Fact]
    public void TheDepthScaleRowsAreTheResidualScaleInStops()
    {
        var rows = StructureReport.DepthScaleRows();

        Assert.Equal(new[] { "PERFECT", "BUN", "ACCEPTABIL", "REFA" }, rows.Select(r => r.Band));
        Assert.Contains("sub 0.03 stopuri", rows[0].Range);
        Assert.Contains("0.14 - 0.26 stopuri", rows[2].Range);
        Assert.Contains("peste 0.26 stopuri", rows[3].Range);
        foreach (string boundary in new[] { "0.03", "0.14", "0.26" })
            Assert.Contains(boundary, AgainstReport.DepthScale());
        Assert.Contains("2 / 10 / 20 %", StructureReport.DepthScaleNote());
        Assert.Contains("Nu e un prag nou", StructureReport.DepthScaleNote());
    }

    /// <summary>
    /// The depth verdict and --light judge the same number - the corner error of a
    /// calibrated light - on two scales: 10 % is BUN here and 5 % is PROBLEMA there. The
    /// depth verdict stays on the residual scale because its reference, the published
    /// profile, is uncertain by ~0.2 stops between the two databases (15 % in the corner,
    /// three times --light's PROBLEMA line), and the report says so instead of choosing
    /// for the reader: the corner error, the word --light would give it (through the same
    /// Verdict and the same Th.LightRad* as LightAnalyzer, so a recalibration cannot leave
    /// the sentence quoting old values), and the reference's own spread from Th. Decided
    /// 2026-09-23 over aligning the bands, which would have put most of the library on
    /// REFA below the reference's resolution.
    /// </summary>
    [Fact]
    public void TheDepthNoteSaysWhatTheLightScaleWouldReadAndWhyItDoesNotDecide()
    {
        string tenth = StructureReport.DepthLightScaleNote(0.10);   // 7.2 % in the corner
        Assert.Contains("7.2 %", tenth);
        Assert.Contains("i-ar spune PROBLEMA", tenth);
        Assert.Contains($"{Th.LightRadOk:F0} % OK", tenth);
        Assert.Contains($"{Th.LightRadBad:F0} % PROBLEMA", tenth);
        Assert.Contains($"{Th.ProfileDatabaseSpreadStops:F1} stopuri", tenth);
        Assert.Contains($"{Stats.DepthErrorPct(Th.ProfileDatabaseSpreadStops):F0} %", tenth);
        Assert.Contains("ramane pe scara celor cinci teste", tenth);

        Assert.Contains("i-ar spune OK", StructureReport.DepthLightScaleNote(0.02));          // 1.4 %
        Assert.Contains("i-ar spune SUSPECT", StructureReport.DepthLightScaleNote(-0.05));    // 3.5 %, sign irrelevant
        Assert.Contains("nu ar avea ce citi", StructureReport.DepthLightScaleNote(double.NaN));

        // the word is --light's own, not a copy: same function, same thresholds
        Assert.Equal(Stats.Verdict(Stats.DepthErrorPct(0.10), Th.LightRadOk, Th.LightRadBad), Stats.DepthOnLightScale(0.10));
        Assert.Equal("BUN", Stats.DepthVerdict(0.10));                                    // the verdict itself did not move
    }

    [Fact]
    public void TheDepthAdviceReadsTheSignAsTheCause()
    {
        string deeper = StructureReport.DepthAdvice(+0.5, "REFA");
        string shallower = StructureReport.DepthAdvice(-0.4, "REFA");
        string mild = StructureReport.DepthAdvice(+0.2, "ACCEPTABIL");

        Assert.Contains("MAI MULT", deeper);
        Assert.Contains("difuzor", deeper);
        Assert.Contains("Refa flat-urile", deeper);
        Assert.Contains("MAI PUTIN", shallower);
        Assert.Contains("cer", shallower);
        Assert.Contains("cele cinci teste nu o vad", mild);
        Assert.DoesNotContain("Refa flat-urile", mild);
        Assert.Contains("0.2 stopuri", mild);
    }

    [Fact]
    public void WithoutARawTheBlockExplainsAndTheVerdictStaysTheFiveTests()
    {
        using var ws = new TempWorkspace();
        StructureOutcome o = Compared(ws, withRaw: false);
        var w = new StringWriter();

        StructureReport.Write(o, "x.fit", w);
        string text = w.ToString();

        Assert.False(o.Compared);
        Assert.Equal(ComparisonGap.NoRaw, o.Profiles.Gap);
        Assert.Equal(o.Structure.Verdict, o.Verdict);
        Assert.False(o.DepthCarriesTheVerdict);
        Assert.Contains("nu se poate compara: " + StructureReport.GapText(o), text);
        Assert.Contains("niciun raw langa master", StructureReport.GapText(o));
        Assert.Contains("--lens", StructureReport.GapText(o));
        Assert.Contains("VERDICT: PERFECT", text);
        Assert.Contains(StructureReport.Advice("PERFECT"), text);     // the shape's advice, unchanged
    }

    [Fact]
    public void WithALensButNoFStopTheGapIsTheFStop()
    {
        using var ws = new TempWorkspace();
        StructureOutcome o = Compared(ws, withRaw: false, lensText: "Tokina");

        Assert.Equal(ComparisonGap.NoFStop, o.Profiles.Gap);
        Assert.Contains("diafragma nu se stie", StructureReport.GapText(o));
        Assert.Contains("--fstop", StructureReport.GapText(o));

        // the same with the f-stop given compares with every Tokina on the camera's mount
        o = Compared(ws, withRaw: false, lensText: "Tokina", fstop: 2.8);
        Assert.True(o.Compared);
        Assert.Equal(2, o.Profiles.Profiles.Count);
    }

    [Fact]
    public void ARawThatCannotBeReadIsNamedInTheGap()
    {
        using var ws = new TempWorkspace();
        var sources = LensProfileTestData.Sources(ws);
        var r = Result(FitsTestData.Radial(512, 512));
        var query = new StructureQuery { Sources = sources, RawPath = "bad.NEF", LoadInfo = _ => throw new IOException("stricat") };

        StructureOutcome o = StructureRun.Compare(r, MasterFrame(), query);

        Assert.Equal(ComparisonGap.NoRaw, o.Profiles.Gap);
        Assert.Contains("bad.NEF nu s-a putut citi", o.RawError);
        Assert.Contains("stricat", StructureReport.GapText(o));
        Assert.Equal("PERFECT", o.Verdict);
    }

    /// <summary>
    /// The console's --raw is an input the user named: when it cannot be read the run stops
    /// with an error instead of printing the report and exiting on the master's verdict (the
    /// review's CR-028: a typo after --raw left exit 0 on a good master). The master's path
    /// names no file here, so the error being the raw's shows the raw is read first, before
    /// the seconds a 24 MP master takes.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R002_ARequiredRawThatCannotBeReadStopsTheRunBeforeTheMaster(bool english)
    {
        using var ws = new TempWorkspace();
        using var language = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        var query = new StructureQuery
        {
            Sources = LensProfileTestData.Sources(ws),
            RawPath = Path.Combine("flats", "bad.NEF"),
            RawRequired = true,
            LoadInfo = _ => throw new FileNotFoundException("stricat"),
        };
        var report = new StringWriter();

        var e = Assert.Throws<IOException>(() => StructureRun.Execute(ws.PathTo("no-master.fit"), report, query));

        Assert.Equal(english ? "the raw given with --raw could not be read: bad.NEF: stricat"
                             : "raw-ul dat cu --raw nu s-a putut citi: bad.NEF: stricat", e.Message);
        Assert.IsType<FileNotFoundException>(e.InnerException);
        Assert.Equal("", report.ToString());
    }

    /// <summary>The comparison alone, on a structure already computed, refuses the same way;
    /// a required raw that reads is compared as any other.</summary>
    [Fact]
    public void R002_ARequiredRawIsAnErrorInTheComparisonAloneToo()
    {
        using var ws = new TempWorkspace();
        var sources = LensProfileTestData.Sources(ws);
        var r = Result(FitsTestData.Radial(512, 512));
        var bad = new StructureQuery { Sources = sources, RawPath = "bad.NEF", RawRequired = true, LoadInfo = _ => throw new IOException("stricat") };
        var good = new StructureQuery { Sources = sources, RawPath = "DSC_0001.NEF", RawRequired = true, LoadInfo = _ => RawFrame() };

        var e = Assert.Throws<IOException>(() => StructureRun.Compare(r, MasterFrame(), bad));
        StructureOutcome o = StructureRun.Compare(r, MasterFrame(), good);

        Assert.Contains("bad.NEF: stricat", e.Message);
        Assert.Null(o.RawError);
        Assert.NotNull(o.Profiles.Shot?.Raw);
    }

    /// <summary>
    /// The Canon EOS 40D session of 2026-10-26: the raw is there and is read, but carries no lens
    /// (focal length 0, aperture 0, lens ID 0). The gap names the file and what is missing, and
    /// asks for the lens by name plus the aperture, which the master does not carry either; the
    /// focal length is known from FOCALLEN, so it is not asked for.
    /// </summary>
    [Fact]
    public void R106_ARawThatCarriesNoLensIsSaidSoNotAsMissing()
    {
        using var ws = new TempWorkspace();
        var sources = LensProfileTestData.Sources(ws);
        var r = Result(FitsTestData.Radial(512, 512));
        var noLens = new LoadedFrame { Header = new Dictionary<string, string>(), Camera = "Canon EOS 40D" };
        var query = new StructureQuery { Sources = sources, RawPath = "IMG_7290.CR2", LoadInfo = _ => noLens };

        StructureOutcome o = StructureRun.Compare(r, MasterFrame(), query);
        var w = new StringWriter();
        StructureReport.Write(o, "x.fit", w);
        string gap = StructureReport.GapText(o);

        Assert.Equal(ComparisonGap.RawWithoutLens, o.Profiles.Gap);
        Assert.Null(o.RawError);
        Assert.StartsWith("IMG_7290.CR2 nu spune nimic despre obiectiv", gap);
        Assert.Contains("telescop", gap);
        Assert.Contains("--lens <text>", gap);
        Assert.Contains("--fstop <f>", gap);
        Assert.DoesNotContain("--focal", gap);                     // FOCALLEN 20 is in the master
        Assert.DoesNotContain("niciun raw langa master", gap);
        Assert.Contains("nu se poate compara: " + gap, w.ToString());
        Assert.Equal("PERFECT", o.Verdict);

        // Without FOCALLEN the focal length is asked for too, in one sentence with the aperture.
        var bare = new LoadedFrame { Header = new Dictionary<string, string> { ["SIMPLE"] = "T" } };
        string both = StructureReport.GapText(StructureRun.Compare(r, bare, query));
        Assert.Contains("--focal <mm> si --fstop <f>", both);

        // The raw as the reference itself (the console on a CR2): no name, so "raw-ul".
        string self = StructureReport.GapText(StructureRun.Compare(r, noLens, new StructureQuery { Sources = sources }));
        Assert.StartsWith("raw-ul nu spune nimic despre obiectiv", self);
    }

    /// <summary>
    /// CR-017: a --lens text that matches nothing is the text's doing. The report said "no raw
    /// beside the master ... Give --lens &lt;text&gt;" to someone who had just given one, or,
    /// with a raw that names its lens, that the raw's lens matched nothing.
    /// </summary>
    [Fact]
    public void R017_ALensTextThatMatchesNothingIsSaidSo_NotAsAMissingRaw()
    {
        using var ws = new TempWorkspace();
        const string ro = "niciun obiectiv din lista nu se potriveste cu --lens \"tokna\"; --lenses arata lista";

        StructureOutcome o = Compared(ws, withRaw: false, lensText: " tokna ");
        var w = new StringWriter();
        StructureReport.Write(o, "x.fit", w);

        Assert.False(o.Compared);
        Assert.Equal(ComparisonGap.LensTextNoMatch, o.Profiles.Gap);
        Assert.Equal(ro, StructureReport.GapText(o));
        Assert.Contains("nu se poate compara: " + ro, w.ToString());
        Assert.DoesNotContain("niciun raw langa master", w.ToString());
        Assert.Equal("PERFECT", o.Verdict);                          // the five tests' verdict stands

        // a raw that names its lens changes nothing: the text was asked for, and it matched nothing
        o = Compared(ws, withRaw: true, lensText: "tokna");
        Assert.True(o.Shot.RawNamesLens);
        Assert.Equal(ComparisonGap.LensTextNoMatch, o.Profiles.Gap);
        Assert.Equal(ro, StructureReport.GapText(o));
        using (Ui.Use(UiLanguage.English))
            Assert.Equal("no lens in the list matches --lens \"tokna\"; --lenses shows the list", StructureReport.GapText(o));
    }

    /// <summary>
    /// The branch review of CR-017: --source narrows the search to one source, so "no lens in
    /// the list matches" was untrue for a text that matches a lens of the other source, which
    /// --lenses shows. With a source the reason names it and says only it was searched.
    /// </summary>
    [Fact]
    public void R017_ALensTextThatMatchesNothingInTheSourceAskedForNamesThatSource()
    {
        using var ws = new TempWorkspace();
        var sources = LensProfileTestData.Sources(ws);
        var r = Result(FitsTestData.Radial(512, 512));
        Assert.NotEmpty(sources.Catalog.Search("Aspherical", null));                    // a lensfun lens only
        Assert.Empty(sources.Catalog.Search("Aspherical", ProfileSource.Adobe));
        string Gap(string text, ProfileSource? source)
            => StructureReport.GapText(StructureRun.Compare(r, MasterFrame(), new StructureQuery { Sources = sources, LensText = text, Source = source }));

        Assert.Equal("niciun obiectiv Adobe nu se potriveste cu --lens \"Aspherical\" (--source adobe cauta doar in profilele Adobe); --lenses arata lista ambelor surse",
                     Gap("Aspherical", ProfileSource.Adobe));
        Assert.Equal("niciun obiectiv lensfun nu se potriveste cu --lens \"tokna\" (--source lensfun cauta doar in profilele lensfun); --lenses arata lista ambelor surse",
                     Gap("tokna", ProfileSource.Lensfun));
        Assert.Equal("niciun obiectiv din lista nu se potriveste cu --lens \"tokna\"; --lenses arata lista", Gap("tokna", null));
        using (Ui.Use(UiLanguage.English))
        {
            Assert.Equal("no Adobe lens matches --lens \"Aspherical\" (--source adobe searches the Adobe profiles only); --lenses shows the list of both sources",
                         Gap("Aspherical", ProfileSource.Adobe));
            Assert.Equal("no lensfun lens matches --lens \"tokna\" (--source lensfun searches the lensfun profiles only); --lenses shows the list of both sources",
                         Gap("tokna", ProfileSource.Lensfun));
            Assert.Equal("no lens in the list matches --lens \"tokna\"; --lenses shows the list", Gap("tokna", null));
        }
    }

    /// <summary>The one-profile LCP of a Canon EF 50 f/1.4 whose only entry was made for
    /// rendered files, so the lens is listed and has no profile to compare with (R-134).</summary>
    static string JpegOnlyLcp(string prettyName, string lensTag)
        => LensProfileTestData.LcpOneProfile("Canon", prettyName, lensTag, "198", "1", "50")
            .Replace("stCamera:CameraRawProfile=\"True\"", "stCamera:CameraRawProfile=\"False\"");

    /// <summary>
    /// CR-024: a profile whose model gives no value at the master's corner (a profile made on
    /// APS-C, a full-frame sensor) is not a REFA of the master: nothing was compared. The gap
    /// names the lens, or how many, and how far the corner lies beyond the profile's own; the
    /// whole report holds no NaN and its verdict is the five tests'.
    /// </summary>
    [Fact]
    public void R017_AProfileWithNoValueAtTheCornerIsSaidSo_NotAsRedo()
    {
        using var ws = new TempWorkspace();
        var r = Result(FitsTestData.Radial(512, 512));

        // one lens: the lensfun Tokina measured on APS-C (1.61), on a full frame
        var sources = LensProfileTestData.Sources(ws);
        StructureOutcome one = StructureRun.Compare(r, MasterFrame(), new StructureQuery
        { Sources = sources, LensText = "Aspherical", Source = ProfileSource.Lensfun, FStop = 2.8, Crop = 1.0 });
        ProfileDepth row = Assert.Single(one.Profiles.Profiles);
        string at = row.Extrapolation.ToString("F2");

        Assert.False(one.Compared);
        Assert.Equal(ComparisonGap.NoReadableProfile, one.Profiles.Gap);
        Assert.Equal(r.Verdict, one.Verdict);
        Assert.Equal($"\"{row.Profile.Lens.Title}\" a fost gasit, dar profilul lui nu da o valoare folosibila in coltul tau: "
                     + $"coltul tau e la {at} x coltul pe care a fost masurat profilul, dincolo de ce s-a masurat. "
                     + "Ia un profil masurat pe formatul tau, sau verifica --crop", StructureReport.GapText(one));
        using (Ui.Use(UiLanguage.English))
            Assert.Equal($"\"{row.Profile.Lens.Title}\" was found, but its profile gives no usable value at your corner: "
                         + $"your corner is at {at} x the corner the profile was measured on, beyond what was measured. "
                         + "Take a profile measured on your format, or check --crop", StructureReport.GapText(one));

        // the whole report: no NaN, no verdict from the profile, no advice read from a sign
        var w = new StringWriter();
        StructureReport.Write(one, "master.fit", w);
        string text = w.ToString();
        Assert.Contains("nu se poate compara: \"" + row.Profile.Lens.Title, text);
        Assert.DoesNotContain("NaN", text);
        Assert.DoesNotContain("REFA", text);
        Assert.DoesNotContain("MAI PUTIN", text);
        Assert.Contains("VERDICT: " + VerdictWords.Of(r.Verdict), text);

        // several lenses: the same Tokina on two formats, on a sensor larger than both
        using var ws2 = new TempWorkspace();
        var two = StructureRun.Compare(r, MasterFrame(), new StructureQuery
        { Sources = LensProfileTestData.Sources(ws2, tokinaOnTwoFormats: true), LensText = "Aspherical", Source = ProfileSource.Lensfun, FStop = 2.8, Crop = 0.5 });
        Assert.Equal(2, two.Profiles.Profiles.Count);
        Assert.All(two.Profiles.Profiles, p => Assert.False(p.Readable));
        string lo = two.Profiles.Profiles.Min(p => p.Extrapolation).ToString("F2"), hi = two.Profiles.Profiles.Max(p => p.Extrapolation).ToString("F2");
        Assert.NotEqual(lo, hi);
        Assert.Equal(ComparisonGap.NoReadableProfile, two.Profiles.Gap);
        Assert.Equal("s-au gasit 2 obiective, dar niciun profil nu da o valoare folosibila in coltul tau "
                     + $"(coltul tau e la {lo} pana la {hi} x colturile pe care au fost masurate). "
                     + "Ia un profil masurat pe formatul tau, sau verifica --crop", StructureReport.GapText(two));
        using (Ui.Use(UiLanguage.English))
            Assert.Equal("2 lenses were found, but none of their profiles gives a usable value at your corner "
                         + $"(your corner is at {lo} to {hi} x the corners they were measured on). "
                         + "Take a profile measured on your format, or check --crop", StructureReport.GapText(two));
    }

    /// <summary>
    /// R-016: one profile of two cannot be read (the Tokina measured on APS-C, on a full frame,
    /// beside the same lens measured on a full frame). Its row says so in place of the figures,
    /// the other row gives the verdict, and no line counts it among the profiles that differ.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R016_ARowWithNoValueAtTheCornerSaysSoAndTheOtherRowDecides(bool english)
    {
        using var _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        using var ws = new TempWorkspace();
        // 3:2, as a sensor: on a square frame the corner lies beyond the full-frame profile's
        // own corner too, and no row could be read
        var r = Result(FitsTestData.Radial(240, 160), 240, 160);
        StructureOutcome o = StructureRun.Compare(r, MasterFrame(), new StructureQuery
        { Sources = LensProfileTestData.Sources(ws, tokinaOnTwoFormats: true), LensText = "Aspherical", Source = ProfileSource.Lensfun, FStop = 2.8, Crop = 1.0 });

        Assert.True(o.Compared, $"{o.Profiles.Gap}: " + string.Join("; ", o.Profiles.Profiles.Select(p => $"{p.Profile.Lens.Calibration} corner {p.CornerStops} at {p.Extrapolation}")));
        Assert.Equal(2, o.Profiles.Profiles.Count);
        Assert.Equal(1, o.Profiles.ReadableCount);
        var rows = StructureReport.ProfileRows(o.Profiles);
        ProfileRow dead = Assert.Single(rows, x => !x.Compared);
        ProfileRow live = Assert.Single(rows, x => x.Compared);
        Assert.Equal(english ? "no usable value at your corner" : "nicio valoare folosibila in coltul tau", dead.Depth);
        Assert.Equal(english ? "not compared" : "necomparat", dead.Diff);
        Assert.Equal("", dead.Error);
        Assert.Equal(Stats.NotApplicable, dead.Verdict);
        Assert.False(dead.GivesVerdict);
        Assert.True(live.GivesVerdict);

        var w = new StringWriter();
        StructureReport.Write(o, "master.fit", w);
        string text = w.ToString();
        Assert.Contains(english
            ? $"        profile {dead.Profile,-23}: no usable value at your corner - not compared" + Environment.NewLine
            : $"        profil {dead.Profile,-24}: nicio valoare folosibila in coltul tau - necomparat" + Environment.NewLine, text);
        Assert.DoesNotContain("NaN", text);
        Assert.DoesNotContain(english ? "the 2 profiles" : "cele 2 profile", text);
        Assert.DoesNotContain("NaN", StructureReport.ComparisonSummary(o.Profiles));
    }

    /// <summary>
    /// R-017: the part about the corner is said only when every corner lies beyond its
    /// profile's own, and beyond it as printed: a corner that prints as "1.00 x" is not
    /// "beyond what was measured" (ADR 0117). Rows built by hand, since a real profile that
    /// fails inside its own corner is a circular fisheye's.
    /// </summary>
    [Fact]
    public void R017_TheCornerPartOfTheNoValueGapIsSaidOnlyWhenTheCornerPrintsBeyond()
    {
        using var ws = new TempWorkspace();
        var r = Result(FitsTestData.Radial(240, 160), 240, 160);
        StructureOutcome read = StructureRun.Compare(r, MasterFrame(), new StructureQuery
        { Sources = LensProfileTestData.Sources(ws, tokinaOnTwoFormats: true), LensText = "Aspherical", Source = ProfileSource.Lensfun, FStop = 2.8, Crop = 1.0 });
        Assert.Equal(2, read.Profiles.Profiles.Count);
        ProfileDepth a = read.Profiles.Profiles[0], b = read.Profiles.Profiles[1];
        string Gap(params (ProfileDepth Row, double At)[] rows)
        {
            var dead = rows.Select(x => new ProfileDepth(x.Row.Profile, double.NaN, r.VignetteStops, x.Row.CameraCrop, x.At)).ToArray();
            var c = new VignettingComparison(r.VignetteStops, read.Shot, dead, ComparisonGap.None, null);
            Assert.Equal(ComparisonGap.NoReadableProfile, c.Gap);
            return StructureReport.GapText(new StructureOutcome(r, c, read.Shot, null));
        }
        const string remedy = "Ia un profil masurat pe formatul tau, sau verifica --crop";

        // one lens: inside its own corner, and beyond it by less than the two decimals show
        string plain = $"\"{a.Profile.Lens.Title}\" a fost gasit, dar profilul lui nu da o valoare folosibila in coltul tau. " + remedy;
        Assert.Equal(plain, Gap((a, 0.98)));
        Assert.Equal(plain, Gap((a, 1.0)));
        Assert.Equal(plain, Gap((a, 1.003)));
        Assert.Contains("coltul tau e la 1.01 x coltul pe care a fost masurat profilul, dincolo de ce s-a masurat.", Gap((a, 1.006)));

        // several: one corner inside is enough to drop the part; the same figure twice is said once
        string several = "s-au gasit 2 obiective, dar niciun profil nu da o valoare folosibila in coltul tau";
        Assert.Equal(several + ". " + remedy, Gap((a, 0.98), (b, 1.61)));
        Assert.Equal(several + ". " + remedy, Gap((a, 1.003), (b, 1.61)));
        Assert.Equal(several + " (coltul tau e la 1.25 x colturile pe care au fost masurate). " + remedy, Gap((a, 1.25), (b, 1.251)));
        using (Ui.Use(UiLanguage.English))
        {
            Assert.Equal($"\"{a.Profile.Lens.Title}\" was found, but its profile gives no usable value at your corner. "
                         + "Take a profile measured on your format, or check --crop", Gap((a, 0.98)));
            Assert.Equal("2 lenses were found, but none of their profiles gives a usable value at your corner "
                         + "(your corner is at 1.25 x the corners they were measured on). Take a profile measured on your format, or check --crop",
                         Gap((a, 1.25), (b, 1.251)));
        }
    }

    /// <summary>
    /// CR-017: a lens that was found but has no vignetting profile for raw files is not "no
    /// lens matches the text given": the text matched. The gap names the lens and the reason,
    /// one lens or several.
    /// </summary>
    [Fact]
    public void R017_ALensFoundWithoutAVignettingProfileIsSaidSo_NotAsNoMatch()
    {
        using var ws = new TempWorkspace();
        string dir = LensProfileTestData.ProfilesDir(ws);
        File.WriteAllText(Path.Combine(dir, "Tokina", "Canon (Canon EF 50mm f1.4 USM).lcp"), JpegOnlyLcp("Canon EF 50mm f/1.4 USM", "EF50mm f/1.4 USM"));
        File.WriteAllText(Path.Combine(dir, "Tokina", "Canon (Canon EF 50mm f1.8 STM).lcp"), JpegOnlyLcp("Canon EF 50mm f/1.8 STM", "EF50mm f/1.8 STM"));
        var sources = ProfileLocator.Locate(new[] { dir }, Path.Combine(dir, "lensfun"));
        var r = Result(FitsTestData.Radial(512, 512));

        StructureOutcome one = StructureRun.Compare(r, MasterFrame(), new StructureQuery { Sources = sources, LensText = "50mm f1.4", FStop = 4 });
        string gap = StructureReport.GapText(one);
        LensChoice lens = Assert.Single(sources.Catalog.Lenses, l => l.Name.Contains("f1.4"));

        Assert.False(one.Compared);
        Assert.Equal(ComparisonGap.NoVignettingProfile, one.Profiles.Gap);
        Assert.Equal(new[] { lens }, one.Profiles.Unprofiled);
        Assert.Equal($"\"{lens.Title}\" a fost gasit, dar nu are profil de vignetare pentru fisiere raw "
                     + "(fisierul lui descrie doar distorsiunea sau culoarea, ori e facut pentru JPEG). Da alt obiectiv cu --lens <text>", gap);
        Assert.DoesNotContain("nu se potriveste", gap);
        using (Ui.Use(UiLanguage.English))
            Assert.Equal($"\"{lens.Title}\" was found, but it has no vignetting profile for raw files "
                         + "(its file describes distortion or colour only, or was made for JPEGs). Give another lens with --lens <text>",
                         StructureReport.GapText(one));

        StructureOutcome two = StructureRun.Compare(r, MasterFrame(), new StructureQuery { Sources = sources, LensText = "Canon EF 50mm", FStop = 4 });
        Assert.False(two.Compared);
        Assert.Equal(ComparisonGap.NoVignettingProfile, two.Profiles.Gap);
        Assert.Equal("s-au gasit 2 obiective, dar niciunul nu are profil de vignetare pentru fisiere raw "
                     + "(fisierele lor descriu doar distorsiunea sau culoarea, ori sunt facute pentru JPEG). Da alt obiectiv cu --lens <text>",
                     StructureReport.GapText(two));
        using (Ui.Use(UiLanguage.English))
            Assert.Equal("2 lenses were found, but none has a vignetting profile for raw files "
                         + "(their files describe distortion or colour only, or were made for JPEGs). Give another lens with --lens <text>",
                         StructureReport.GapText(two));

        // found by the raw's own lens name, with no text given: the same gap, not "the raw's
        // lens matches nothing"
        var canon = new LoadedFrame
        {
            Header = new Dictionary<string, string>(),
            Camera = "Canon EOS 7D Mark II",
            FocalMm = 50,
            FNumber = 4,
            LensName = "EF50mm f/1.4 USM",
            LensMount = "Canon EF",
            LensMinFocalMm = 50,
            LensMaxFocalMm = 50,
            LensMaxAperture = 1.4,
        };
        StructureOutcome byName = StructureRun.Compare(r, MasterFrame(), new StructureQuery { Sources = sources, RawPath = "IMG_0001.CR2", LoadInfo = _ => canon });
        Assert.Equal(ComparisonGap.NoVignettingProfile, byName.Profiles.Gap);
        Assert.Equal(gap, StructureReport.GapText(byName));
    }

    /// <summary>
    /// CR-018: the focal and aperture gaps said "no raw" whatever had happened. With a raw that
    /// was read and gives neither (the Canon EOS 40D of R-106, here with a --lens text) the gap
    /// names the file and does not offer --raw; with a raw that could not be read it says that,
    /// with the error; only without a raw does it say there was none.
    /// </summary>
    [Fact]
    public void R106_TheFocalAndApertureGapsSayNoRawOnlyWhenThereWasNone()
    {
        using var ws = new TempWorkspace();
        var sources = LensProfileTestData.Sources(ws);
        var r = Result(FitsTestData.Radial(512, 512));
        var noLens = new LoadedFrame { Header = new Dictionary<string, string>(), Camera = "Canon EOS 40D" };
        var bare = new LoadedFrame { Header = new Dictionary<string, string> { ["SIMPLE"] = "T" } };   // no FOCALLEN
        StructureQuery WithRaw(Func<string, LoadedFrame> load)
            => new StructureQuery { Sources = sources, RawPath = "IMG_7290.CR2", LoadInfo = load, LensText = "Tokina" };
        var noRaw = new StructureQuery { Sources = sources, LensText = "Tokina" };
        string Gap(LoadedFrame master, StructureQuery query, ComparisonGap expected)
        {
            StructureOutcome o = StructureRun.Compare(r, master, query);
            Assert.Equal(expected, o.Profiles.Gap);
            return StructureReport.GapText(o);
        }

        // a raw that was read and gives neither value
        Assert.Equal("diafragma nu se stie - Siril n-o scrie in master, si nici IMG_7290.CR2 nu o da; da --fstop <f>",
                     Gap(MasterFrame(), WithRaw(_ => noLens), ComparisonGap.NoFStop));
        Assert.Equal("focala nu se stie - nici FOCALLEN in master, si nici IMG_7290.CR2 nu o da; da --focal <mm>",
                     Gap(bare, WithRaw(_ => noLens), ComparisonGap.NoFocal));

        // a raw that could not be read
        const string error = "IMG_7290.CR2 nu s-a putut citi: stricat";
        Assert.Equal($"diafragma nu se stie - Siril n-o scrie in master, iar raw-ul de langa el nu s-a putut citi ({error}); da --fstop <f>",
                     Gap(MasterFrame(), WithRaw(_ => throw new IOException("stricat")), ComparisonGap.NoFStop));
        Assert.Equal($"focala nu se stie - nici FOCALLEN in master, iar raw-ul de langa el nu s-a putut citi ({error}); da --focal <mm>",
                     Gap(bare, WithRaw(_ => throw new IOException("stricat")), ComparisonGap.NoFocal));

        // no raw at all: the texts as they were
        Assert.Equal("diafragma nu se stie - Siril n-o scrie in master, si n-a fost niciun raw langa el; da --fstop <f> sau --raw <fisier>",
                     Gap(MasterFrame(), noRaw, ComparisonGap.NoFStop));
        Assert.Equal("focala nu se stie - nici FOCALLEN in master, nici raw; da --focal <mm>",
                     Gap(bare, noRaw, ComparisonGap.NoFocal));

        using (Ui.Use(UiLanguage.English))
        {
            Assert.Equal("the aperture is not known - Siril does not write it in the master, and IMG_7290.CR2 does not give it; give --fstop <f>",
                         Gap(MasterFrame(), WithRaw(_ => noLens), ComparisonGap.NoFStop));
            Assert.Equal("the focal length is not known - no FOCALLEN in the master, and IMG_7290.CR2 does not give it; give --focal <mm>",
                         Gap(bare, WithRaw(_ => noLens), ComparisonGap.NoFocal));
            const string errorEn = "IMG_7290.CR2 could not be read: stricat";
            Assert.Equal($"the aperture is not known - Siril does not write it in the master, and the raw beside it could not be read ({errorEn}); give --fstop <f>",
                         Gap(MasterFrame(), WithRaw(_ => throw new IOException("stricat")), ComparisonGap.NoFStop));
            Assert.Equal($"the focal length is not known - no FOCALLEN in the master, and the raw beside it could not be read ({errorEn}); give --focal <mm>",
                         Gap(bare, WithRaw(_ => throw new IOException("stricat")), ComparisonGap.NoFocal));
            Assert.Equal("the aperture is not known - Siril does not write it in the master, and there was no raw beside it; give --fstop <f> or --raw <file>",
                         Gap(MasterFrame(), noRaw, ComparisonGap.NoFStop));
            Assert.Equal("the focal length is not known - no FOCALLEN in the master, and no raw; give --focal <mm>",
                         Gap(bare, noRaw, ComparisonGap.NoFocal));
        }

        // the raw as the frame itself (the console on a raw): no file name beside it, so "the raw"
        string self = Gap(noLens, new StructureQuery { Sources = sources, LensText = "Tokina" }, ComparisonGap.NoFocal);
        Assert.Equal("focala nu se stie - nici FOCALLEN in master, si nici raw-ul nu o da; da --focal <mm>", self);
    }

    /// <summary>
    /// CR-019: with lensfun profiles only and a crop nobody knows, the gap printed "(unknown -
    /// the profile's calibration sensor is taken)". Nothing is taken there: the lensfun rows
    /// were skipped. It says why the crop is not known instead: the camera is not in lensfun's
    /// table, or no file names the camera.
    /// </summary>
    [Fact]
    public void R017_TheCropGapSaysWhyTheCropIsNotKnown_AndTakesNothing()
    {
        using var ws = new TempWorkspace();
        var sources = LensProfileTestData.Sources(ws);
        var r = Result(FitsTestData.Radial(512, 512));
        LensChoice lensfun = sources.Catalog.Lenses.First(l => l.Source == ProfileSource.Lensfun);
        string Gap(string? camera)
        {
            LoadedFrame master = MasterFrame(), raw = RawFrame();
            master.Camera = raw.Camera = camera;
            ShotIdentity shot = LensIdentification.Identify(master, raw, sources, rawName: "x.NEF");
            VignettingComparison c = VignettingComparer.Analyze(r, shot, sources.Catalog, new[] { lensfun });
            Assert.Equal(ComparisonGap.NoCrop, c.Gap);
            return StructureReport.GapText(new StructureOutcome(r, c, shot, null));
        }

        Assert.Equal("doar profile lensfun, si crop-ul aparatului nu se stie (\"Pentax K-1\" nu e in baza lensfun); da --crop <factor>", Gap("Pentax K-1"));
        Assert.Equal("doar profile lensfun, si crop-ul aparatului nu se stie (fisierele nu spun ce aparat e); da --crop <factor>", Gap(null));
        using (Ui.Use(UiLanguage.English))
        {
            Assert.Equal("lensfun profiles only, and the camera's crop is not known (\"Pentax K-1\" is not in the lensfun database); give --crop <factor>", Gap("Pentax K-1"));
            Assert.Equal("lensfun profiles only, and the camera's crop is not known (the files do not say which camera it is); give --crop <factor>", Gap(null));
            Assert.DoesNotContain("is taken", Gap("Pentax K-1"));
        }
    }

    [Fact]
    public void EveryGapHasWordsAndNoneOfThemUsesDiacritics()
    {
        foreach (ComparisonGap gap in Enum.GetValues(typeof(ComparisonGap)))
        {
            if (gap == ComparisonGap.None) continue;
            var c = new VignettingComparison(0.5, LensIdentification.Identify(MasterFrame(), null, null), null, gap, null);
            string text = StructureReport.GapText(new StructureOutcome(Result(FitsTestData.Radial(256, 256)), c, c.Shot, null));
            Assert.False(string.IsNullOrWhiteSpace(text), gap.ToString());
            Assert.DoesNotMatch("[ăâîșțĂÂÎȘȚ]", text);
        }
        Assert.DoesNotMatch("[ăâîșțĂÂÎȘȚ]", StructureReport.ComparisonNote() + StructureReport.GapMeaning() + StructureReport.DepthAdvice(1, "REFA") + StructureReport.DepthAdvice(-1, "BUN"));
    }

    // ---------------------------------------------------------------- without Adobe's profiles

    /// <summary>The two Adobe folders the hand-made searches below looked in.</summary>
    static readonly string[] AdobeDirs = { @"C:\ProgramData\Adobe\CameraRaw\LensProfiles\1.0", @"D:\profiles\Adobe" };

    /// <summary>Sources found by a search of the two Adobe folders that held
    /// <paramref name="adobeFiles"/> files, beside a lensfun/ folder whose lenses were read when
    /// <paramref name="lensfun"/>, as on a computer with FlatCheck installed whole.</summary>
    static ProfileSources AdobeSearch(int adobeFiles, bool lensfun = true)
    {
        LensfunData lf = lensfun ? LensfunReader.ReadXml(LensProfileTestData.LensfunXml, "slr-tokina.xml") : LensfunData.Empty;
        return new(AdobeDirs, adobeFiles, 0, "lf", lensfun, false, null, new LensCatalog(lf.Profiles.ToList()), lf);
    }

    /// <summary>
    /// The red paragraph and the folders line belong to a search that found no Adobe file:
    /// with a single file found, or for a run that searched nothing (no raw), there is nothing
    /// to say.
    /// </summary>
    [Fact]
    public void R113_TheAdobeTextsAreEmptyWhenOneFileWasFoundOrTheRunSearchedNothing()
    {
        Assert.Empty(StructureReport.AdobeMissing(AdobeSearch(1)));
        Assert.Empty(StructureReport.AdobeSearched(AdobeSearch(1)));
        Assert.Empty(StructureReport.AdobeMissing(null));
        Assert.Empty(StructureReport.AdobeSearched(null));
    }

    /// <summary>
    /// Without an Adobe file the card says the profiles were not found and what that leaves,
    /// names the free DNG Converter and the other programs that bring them, says FlatCheck must
    /// restart, and lists the folders searched, in each language.
    /// </summary>
    [Fact]
    public void R113_WithoutAdobeFilesTheTextsSaySoNameTheConverterAndListTheFolders()
    {
        ProfileSources s = AdobeSearch(0);
        using (Ui.Use(UiLanguage.English))
        {
            string missing = StructureReport.AdobeMissing(s);
            Assert.StartsWith("Adobe's lens profiles were not found on this computer.", missing);
            Assert.Contains("lensfun alone", missing);
            Assert.Contains("focal range", missing);
            string install = StructureReport.AdobeInstall();
            Assert.Contains("free Adobe DNG Converter", install);
            Assert.Contains("Lightroom Classic", install);
            Assert.Contains("Camera Raw", install);
            Assert.Contains("restart FlatCheck", install);
            Assert.Equal(@"Searched in: C:\ProgramData\Adobe\CameraRaw\LensProfiles\1.0, D:\profiles\Adobe", StructureReport.AdobeSearched(s));
        }
        using (Ui.Use(UiLanguage.Romanian))
        {
            Assert.StartsWith("Profilele de obiectiv Adobe nu au fost gasite pe acest calculator.", StructureReport.AdobeMissing(s));
            Assert.Contains("Adobe DNG Converter, gratuit", StructureReport.AdobeInstall());
            Assert.Contains("reporneste FlatCheck", StructureReport.AdobeInstall());
            Assert.Equal(@"Cautate in: C:\ProgramData\Adobe\CameraRaw\LensProfiles\1.0, D:\profiles\Adobe", StructureReport.AdobeSearched(s));
        }
    }

    /// <summary>
    /// With neither Adobe's files nor the lensfun/ folder, the card's gap already says no
    /// profile is on the machine: the red paragraph then says only that Adobe's were not found,
    /// never that the lens is looked for in lensfun.
    /// </summary>
    [Fact]
    public void R113_WithoutLensfunEitherTheParagraphDoesNotSayLensfunIsSearched()
    {
        ProfileSources s = AdobeSearch(0, lensfun: false);
        using (Ui.Use(UiLanguage.English))
            Assert.Equal("Adobe's lens profiles were not found on this computer.", StructureReport.AdobeMissing(s));
        using (Ui.Use(UiLanguage.Romanian))
            Assert.Equal("Profilele de obiectiv Adobe nu au fost gasite pe acest calculator.", StructureReport.AdobeMissing(s));
    }

    /// <summary>
    /// A lensfun/ folder none of whose files could be read holds no lens: the card's gap then
    /// says no profile is on the machine, so the red paragraph keeps its first sentence, as
    /// without the folder.
    /// </summary>
    [Fact]
    public void R113_ALensfunFolderThatYieldsNoLensCountsAsNoLensfun()
    {
        var unreadable = new ProfileSources(AdobeDirs, 0, 0, "lf", true, false, null, LensCatalog.Empty, LensfunData.Empty);

        using (Ui.Use(UiLanguage.English))
            Assert.Equal("Adobe's lens profiles were not found on this computer.", StructureReport.AdobeMissing(unreadable));
    }

    /// <summary>Each text differs between the two languages and uses no diacritics.</summary>
    [Fact]
    public void R113_TheAdobeTextsDifferBetweenLanguagesAndUseNoDiacritics()
    {
        ProfileSources s = AdobeSearch(0);
        static string[] Texts(ProfileSources s, UiLanguage lang)
        {
            using (Ui.Use(lang))
                return new[] { StructureReport.AdobeMissing(s), StructureReport.AdobeInstall(), StructureReport.AdobeSearched(s) };
        }
        string[] en = Texts(s, UiLanguage.English), ro = Texts(s, UiLanguage.Romanian);

        for (int i = 0; i < en.Length; i++)
        {
            Assert.NotEqual(en[i], ro[i]);
            Assert.All(en[i] + ro[i], c => Assert.True(c < 128, $"non-ASCII: '{c}'"));
        }
    }

    /// <summary>The link is Adobe's own page for the DNG Converter, over https (checked in a
    /// browser on 2026-10-28, ADR 0073).</summary>
    [Fact]
    public void R113_TheConverterLinkIsAdobesHttpsPage()
    {
        var uri = new Uri(StructureReport.AdobeDngConverterUrl);

        Assert.Equal(Uri.UriSchemeHttps, uri.Scheme);
        Assert.Equal("helpx.adobe.com", uri.Host);
        Assert.EndsWith("/adobe-dng-converter.html", uri.AbsolutePath);
    }
}
