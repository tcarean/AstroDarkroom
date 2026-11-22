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
/// The text of the series report.
///
/// Two things matter here and are not covered by the analyzer's tests. The first: when
/// the verdict is NEDETERMINAT, the report must say WHICH condition failed - "I do not
/// know" without a reason is worse than a wrong number, because it leaves the user
/// nothing to do. The second: the report must not let slip a quality verdict when it is
/// not allowed to give one, nor refuse when the series is clean.
/// </summary>
public class LightSeriesReportTests
{
    static (string, LightResult) Frame(string name, double rad, double plane) =>
        (name, new LightResult
        {
            RadPct = rad,
            PlanePct = plane,
            KeptTiles = 984,
            TotalTiles = 1080,
            RadialMap = TestImages.From(4, 4, (x, y) => 1.0),
            Verdict = Stats.Verdict(Math.Abs(rad), Th.LightRadOk, Th.LightRadBad),
        });

    static string Summary(List<(string, LightResult)> frames)
    {
        var w = new StringWriter();
        LightSeriesReport.WriteSummary(LightSeriesAnalyzer.Combine(frames), w);
        return w.ToString();
    }

    static List<(string, LightResult)> Steady(int n, double mean, double jitter = 0.1)
        => Enumerable.Range(0, n)
            .Select(i => Frame($"f{i:00}.fit", mean + (i % 2 == 0 ? jitter : -jitter), 10.0))
            .ToList();

    // ------------------------------------------------------------ header and rows

    [Fact]
    public void TheHeaderNamesTheFolderThePatternAndTheCount()
    {
        var w = new StringWriter();

        LightSeriesReport.WriteHeader(
            "process", "pp_light_*.fit", 32,
            new SuitabilityResult { Level = FovLevel.Ok, FovDeg = 12.0, Source = "WCS" }, w);
        string text = w.ToString();

        Assert.Contains("=== TEST END-TO-END (SERIE): process ===", text);
        Assert.Contains("cadre gasite            : 32  (tipar pp_light_*.fit)", text);
        Assert.Contains("camp diagonal           :  12.0 grade  (WCS)", text);
        // the input requirement differs from a single frame's: also UNREGISTERED
        Assert.Contains("NEREGISTRATE", text);
    }

    [Fact]
    public void EachRowCarriesTheRadialTheSkyGradientAndTheTileCount()
    {
        var w = new StringWriter();

        LightSeriesReport.WriteRow("pp_light_00001.fit", Frame("x", 3.13, 77.01).Item2, w);

        Assert.Contains("pp_light_00001.fit", w.ToString());
        Assert.Contains("+3.13 %", w.ToString());
        Assert.Contains("77.01 %", w.ToString());
        Assert.Contains("984/1080", w.ToString());
    }

    /// <summary>A long name is shortened from the left, so that the frame number stays
    /// visible.</summary>
    [Fact]
    public void ALongFileNameIsTrimmedFromTheLeft()
    {
        var w = new StringWriter();

        LightSeriesReport.WriteRow(
            "un_nume_absurd_de_lung_pentru_o_singura_coloana_00042.fit",
            Frame("x", 1.0, 10).Item2, w);

        Assert.Contains("_00042.fit", w.ToString());
        Assert.Contains("...", w.ToString());
    }

    // ------------------------------------------------------------ conclusive

    [Fact]
    public void AConclusiveSeriesReportsTheVerdictAndTheDiagnosis()
    {
        string text = Summary(Steady(10, mean: 0.4));

        Assert.Contains("VERDICT: OK", text);
        Assert.Contains("Fondul cerului a ramas la fel de luminos din centru pana in colturi", text);
        Assert.Contains("Media pe 10 cadre e estimarea erorii de flat", text);
        Assert.DoesNotContain("NEDETERMINAT", text);
    }

    /// <summary>The sign of the mean is the diagnosis, just as for a single frame.</summary>
    [Fact]
    public void TheSignOfTheMeanIsReadAsTheDiagnosis()
    {
        Assert.Contains("flat-ul nu a scos toata vignetarea", Summary(Steady(10, mean: 3.5)));
        Assert.Contains("flat-ul a corectat prea mult", Summary(Steady(10, mean: -3.5)));
    }

    // ------------------------------------------------------------ inconclusive

    /// <summary>
    /// The real figures of the session that motivated the mode: the mean is +0.23, that is
    /// it would have passed as OK, but both conditions fail. The report must say both.
    /// </summary>
    [Fact]
    public void BothFailedConditionsAreSpelledOut()
    {
        double[] rad = { 3.13, -8.0, -19.20, -4.0, 12.70, 24.18, 35.73, -14.86 };
        double[] plane = { 77.0, 82.0, 80.0, 79.0, 70.0, 61.0, 51.0, 80.0 };
        string text = Summary(rad.Select((v, i) => Frame($"f{i}.fit", v, plane[i])).ToList());

        Assert.Contains("VERDICT: NEDETERMINAT", text);
        Assert.Contains("Media NU se poate citi ca eroare de flat", text);
        Assert.Contains("eroarea mediei", text);
        // On these figures the radial component rises while the sky gradient falls, a negative
        // correlation: until CR-022 (the review of 2026-11-13) the reason said "se misca odata
        // cu cerul" whatever the sign, and this line pinned those words.
        Assert.Contains("se misca invers fata de cer", text);
        // and says what is left to judge the flat on, on such data
        Assert.Contains("testele de structura", text);
    }

    /// <summary>
    /// The underlying explanation: the flat is constant by construction, so what moves is
    /// the sky. Without this sentence, "nedeterminat" stays an unfounded claim.
    /// </summary>
    [Fact]
    public void TheRefusalExplainsWhyMovementMeansSky()
    {
        string text = Summary(Steady(10, mean: 0.0, jitter: 30.0));

        Assert.Contains("Acelasi flat s-a aplicat pe fiecare cadru", text);
        Assert.Contains("ce se schimba de la un cadru la altul vine din cer", text);
    }

    [Fact]
    public void TooFewFramesIsReportedAsItsOwnReason()
    {
        string text = Summary(Steady(Th.LightSeriesMinFrames - 1, mean: 0.4));

        Assert.Contains("VERDICT: NEDETERMINAT", text);
        Assert.Contains("prea putine cadre", text);
    }

    /// <summary>
    /// One frame has no error of the mean: the analyzer gives NaN on purpose, and the report
    /// used to print it as a figure "above the threshold" with the reason "the frames differ
    /// too much from each other" (the review of 2026-11-13, CR-021). It says what is true:
    /// the error cannot be computed from one frame.
    /// </summary>
    [Theory]
    [InlineData(true, "error of the mean         : cannot be computed from one frame",
        "the error of the mean cannot be computed from one frame, so nothing says how sure the figure is.",
        "too few frames (1, minimum 5)", "above the threshold", "differ too much")]
    [InlineData(false, "eroarea mediei            : nu se poate calcula dintr-un singur cadru",
        "eroarea mediei nu se poate calcula dintr-un singur cadru, deci nimic nu spune cat de sigura e cifra.",
        "prea putine cadre (1, minim 5)", "peste pragul", "difera prea mult")]
    public void R032_ASeriesOfOneFrameSaysItsErrorCannotBeComputed(
        bool english, string line, string reason, string tooFew, string mark, string oldReason)
    {
        using var _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        var one = new List<(string, LightResult)> { Frame("f00.fit", 0.4, 10.0) };

        string text = Summary(one);
        LightSeriesResult r = LightSeriesAnalyzer.Combine(one);

        Assert.Contains(line + Environment.NewLine, text);
        Assert.Contains(reason, text);
        Assert.DoesNotContain("NaN", text);
        Assert.DoesNotContain(mark, text);
        Assert.DoesNotContain(oldReason, text);
        // the count stays the first reason, the error the second
        Assert.True(text.IndexOf(tooFew, StringComparison.Ordinal) < text.IndexOf(reason, StringComparison.Ordinal));
        // the window's figure and reasons are the same words
        Assert.Equal(line.Substring(line.IndexOf(": ", StringComparison.Ordinal) + 2), LightSeriesReport.SemValue(r));
        Assert.DoesNotContain("NaN", LightSeriesReport.ReasonsText(r));
        Assert.Contains(char.ToUpperInvariant(reason[0]) + reason.Substring(1), LightSeriesReport.ReasonsText(r));
    }

    /// <summary>With an error that is a number the window's figure is the console's.</summary>
    [Fact]
    public void R032_TheWindowsErrorOfTheMeanIsTheConsolesFigure()
    {
        LightSeriesResult r = LightSeriesAnalyzer.Combine(Steady(10, mean: 0.4));

        Assert.Equal($"{r.Sem:F2} puncte", LightSeriesReport.SemValue(r));
        Assert.Contains($"eroarea mediei            : {r.Sem,7:F2} puncte", Summary(Steady(10, mean: 0.4)));
    }

    // ------------------------------------------------------------ the correlation

    /// <summary>
    /// When the sky gradient does not vary, the line says the test was NOT applied, instead
    /// of printing a meaningless correlation. Otherwise it would look like a measurement.
    /// </summary>
    [Fact]
    public void AConstantSkyGradientSaysTheTestDidNotApply()
    {
        string text = Summary(Steady(10, mean: 0.4));

        Assert.Contains("corelatie cu grad. de cer : nu se aplica", text);
        Assert.Contains("gradientul variaza doar", text);
    }

    /// <summary>
    /// The correlation fails on its absolute value, and the words used to be those of the
    /// positive side whatever the sign: -0.94 "above the threshold of 0.70", a figure that
    /// "moves together with the sky" (the review of 2026-11-13, CR-022).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R032_ANegativeSkyCorrelationIsSaidAsNegative(bool english)
    {
        using var _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        // the radial figure falls while the sky gradient rises, in steps small enough for the
        // error of the mean to pass
        var frames = Enumerable.Range(0, 10)
            .Select(i => Frame($"f{i}.fit", 0.5 - i * 0.01, 10.0 + i * 5.0)).ToList();
        LightSeriesResult r = LightSeriesAnalyzer.Combine(frames);
        string low = (-Th.LightSeriesSkyCorr).ToString("F2");
        string high = Th.LightSeriesSkyCorr.ToString("F2");

        string text = Summary(frames);

        Assert.True(r.SkyCorr < -0.9, $"the fixture's correlation is {r.SkyCorr}");
        Assert.Equal(new[] { "corelatie" }, r.Reasons);
        Assert.Contains(english ? $"{r.SkyCorr,7:F2}          <- below the threshold of {low}" + Environment.NewLine
                                : $"{r.SkyCorr,7:F2}          <- sub pragul de {low}" + Environment.NewLine, text);
        Assert.DoesNotContain(english ? $"above the threshold of {high}" : $"peste pragul de {high}", text);
        string reason = english
            ? $"the radial figure moves opposite to the sky (correlation {r.SkyCorr:F2}, on a sky"
            : $"cifra radiala se misca invers fata de cer (corelatie {r.SkyCorr:F2}, pe un cer care";
        Assert.Contains(reason, text);
        Assert.DoesNotContain(english ? "moves together" : "odata cu cerul", text);
        // the window's reasons are the same words
        Assert.StartsWith(char.ToUpperInvariant(reason[0]) + reason.Substring(1), LightSeriesReport.ReasonsText(r));
    }

    /// <summary>The positive side keeps its words, the ones the goldens print.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R032_APositiveSkyCorrelationKeepsItsWords(bool english)
    {
        using var _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        var frames = Enumerable.Range(0, 10)
            .Select(i => Frame($"f{i}.fit", 0.5 + i * 0.01, 10.0 + i * 5.0)).ToList();
        LightSeriesResult r = LightSeriesAnalyzer.Combine(frames);
        string high = Th.LightSeriesSkyCorr.ToString("F2");

        string text = Summary(frames);

        Assert.True(r.SkyCorr > 0.9, $"the fixture's correlation is {r.SkyCorr}");
        Assert.Contains(english ? $"{r.SkyCorr,7:F2}          <- above the threshold of {high}" + Environment.NewLine
                                : $"{r.SkyCorr,7:F2}          <- peste pragul de {high}" + Environment.NewLine, text);
        Assert.Contains(english ? "the radial figure moves together with the sky (correlation"
                                : "cifra radiala se misca odata cu cerul (corelatie", text);
        Assert.DoesNotContain(english ? "opposite" : "invers", text);
    }

    /// <summary>A series that failed its conditions, with the figures given by hand: the
    /// boundaries cannot be dialled in through frames.</summary>
    static LightSeriesResult Failed(double sem, double corr, params string[] reasons) => new LightSeriesResult
    {
        Names = Enumerable.Range(0, 10).Select(i => $"f{i}.fit").ToArray(),
        Frames = new LightResult[10],
        MeanRad = 0.4,
        MinRad = -3.0,
        MaxRad = 4.0,
        StdDev = sem * Math.Sqrt(10),
        Sem = sem,
        SkyCorr = corr,
        SkySpan = 23,
        CorrApplies = true,
        Reasons = reasons,
        Verdict = LightSeriesAnalyzer.Undetermined,
    };

    static string Summary(LightSeriesResult r)
    {
        var w = new StringWriter();
        LightSeriesReport.WriteSummary(r, w);
        return w.ToString();
    }

    /// <summary>
    /// An error of 2.003 fails its condition and prints as 2.00: "above the threshold of 2.00"
    /// beside it contradicted the digits (the review of 2026-11-13, CR-025). The words follow
    /// the figure as printed; the condition stays on the exact value (ADR 0117).
    /// </summary>
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void R032_AnErrorThatPrintsAsItsThresholdIsAtItNotAboveIt(bool english, bool rounds)
    {
        using var _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        double sem = Th.LightSeriesSemMax + (rounds ? 0.003 : 0.006);
        string shown = sem.ToString("F2"), limit = Th.LightSeriesSemMax.ToString("F2");
        Assert.Equal(rounds, shown == limit);
        LightSeriesResult r = Failed(sem, 0.1, "sem");

        string text = Summary(r);

        string mark = rounds ? (english ? $"<- at the threshold of {limit}" : $"<- la pragul de {limit}")
                             : (english ? $"<- above the threshold of {limit}" : $"<- peste pragul de {limit}");
        Assert.Contains($"{sem,7:F2} {(english ? "points" : "puncte")}   {mark}" + Environment.NewLine, text);
        string reason = english
            ? $"its error ({shown}) {(rounds ? "is as large as" : "is larger even than")} the OK threshold ({Th.LightRadOk:F2}),"
            : $"eroarea ei ({shown}) {(rounds ? "e cat" : "e mai mare chiar decat")} pragul de OK ({Th.LightRadOk:F2}),";
        Assert.Contains(reason, text);
        Assert.Contains(reason, LightSeriesReport.ReasonsText(r));
    }

    /// <summary>
    /// R-032: an error of the mean that is not a number on several frames (a frame whose own
    /// figure is not a number) gets the words without "from one frame", and no mark.
    /// </summary>
    [Theory]
    [InlineData(true, "error of the mean         : cannot be computed", "the error of the mean cannot be computed, so nothing says how sure the figure is.")]
    [InlineData(false, "eroarea mediei            : nu se poate calcula", "eroarea mediei nu se poate calcula, deci nimic nu spune cat de sigura e cifra.")]
    public void R032_AnErrorThatIsNotANumberOnSeveralFramesSaysSoWithoutOneFrame(bool english, string line, string reason)
    {
        using var _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        LightSeriesResult r = Failed(double.NaN, 0.1, "sem");

        string text = Summary(r);

        Assert.Contains(line + Environment.NewLine, text);
        Assert.Contains(reason, text);
        Assert.DoesNotContain("NaN", text);
        Assert.Equal(line.Substring(line.IndexOf(": ", StringComparison.Ordinal) + 2), LightSeriesReport.SemValue(r));
    }

    /// <summary>The same for the correlation, on either side: 0.7004 prints as 0.70 and is at
    /// the threshold, -0.7004 at -0.70; a step further the old words are back.</summary>
    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, true, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    public void R032_ACorrelationThatPrintsAsItsThresholdIsAtIt(bool english, bool negative, bool rounds)
    {
        using var _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        double limit = negative ? -Th.LightSeriesSkyCorr : Th.LightSeriesSkyCorr;
        double corr = limit + (negative ? -1 : 1) * (rounds ? 0.0004 : 0.006);
        Assert.Equal(rounds, corr.ToString("F2") == limit.ToString("F2"));

        string text = Summary(Failed(0.5, corr, "corelatie"));

        string mark = rounds ? (english ? $"<- at the threshold of {limit:F2}" : $"<- la pragul de {limit:F2}")
                    : negative ? (english ? $"<- below the threshold of {limit:F2}" : $"<- sub pragul de {limit:F2}")
                    : (english ? $"<- above the threshold of {limit:F2}" : $"<- peste pragul de {limit:F2}");
        Assert.Contains($"{corr,7:F2}          {mark}" + Environment.NewLine, text);
    }

    [Fact]
    public void TheFailingThresholdIsPrintedNextToTheNumberThatFailedIt()
    {
        string text = Summary(Steady(10, mean: 0.0, jitter: 30.0));

        Assert.Contains($"<- peste pragul de {Th.LightSeriesSemMax:F2}", text);
    }

    /// <summary>
    /// The window's reasons are the console's, joined into paragraphs and capitalised, and close
    /// on the Structure tab where the console names the structure tests; its correlation figure is the
    /// console's "nu se aplica" when the sky gradient does not vary.
    /// </summary>
    [Fact]
    public void TheWindowsReasonsAndCorrelationAreTheConsolesWords()
    {
        LightSeriesResult r = LightSeriesAnalyzer.Combine(Steady(10, mean: 0.0, jitter: 30.0));
        string reasons = LightSeriesReport.ReasonsText(r);

        Assert.StartsWith($"Media e prea nesigura: eroarea ei ({r.Sem:F2}) e mai mare chiar decat pragul de OK ({Th.LightRadOk:F2}), ", reasons);
        Assert.Contains("Acelasi flat s-a aplicat pe fiecare cadru, deci greseala lui e aceeasi in toate;", reasons);
        Assert.Contains("tabul Structura", reasons);
        Assert.StartsWith("nu se aplica (gradientul variaza doar", LightSeriesReport.CorrelationValue(r));
    }
}
