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

using AstroPhotoAnalyzer.Tests;
using System.Windows.Media;

namespace AstroPhotoAnalyzer.Wpf.Tests;

public class ViewModelTests
{
    static AnalysisResult Result(Raster r, Parameters? p = null) => AnalysisRun.Execute(r, "memorie", Scenes.OnBuiltForPaper(p));

    [Fact]
    public void R112_TheReportTabHasOneSectionPerTopicInDecisionOrder()
    {
        var vm = new ReportTabViewModel();
        vm.Populate(Result(Scenes.DarkSky(), new Parameters { TargetAspect = 50.0 / 35.0 }));

        Assert.True(vm.HasResult);
        Assert.Equal("PROBLEMA", vm.VerdictLabel);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, vm.Sections.Select(s => s.Number));
        Assert.Equal("PROBLEMA", vm.Sections[1].VerdictLabel);
        Assert.All(vm.Sections.SelectMany(s => s.Recommendations), r => Assert.False(string.IsNullOrEmpty(r.Because)));
        Assert.StartsWith(VersionInfo.Banner, vm.Text);
    }

    [Fact]
    public void R111_ClearEmptiesEveryTab()
    {
        var vm = new MainViewModel();
        var result = Result(Scenes.CleanSky());
        vm.Report.Populate(result);
        vm.Tones.Populate(result);
        vm.Export.Populate(result);
        vm.Resolution.Populate(result);
        vm.Background.Populate(result);

        vm.Report.Clear();
        vm.Tones.Clear();
        vm.Export.Clear();
        vm.Resolution.Clear();
        vm.Background.Clear();

        Assert.False(vm.Report.HasResult);
        Assert.Empty(vm.Report.Sections);
        Assert.False(vm.Tones.HasResult);
        Assert.Empty(vm.Tones.Rows);
        Assert.Empty(vm.Tones.SimulationRows);
        Assert.Empty(vm.Tones.Histogram);
        Assert.Empty(vm.Tones.LadderRows);
        Assert.Empty(vm.Tones.Guide);
        Assert.True(double.IsNaN(vm.Tones.PaperBlack));
        // Until 2026-10-30 these three tabs cleared only HasResult and kept their rows.
        Assert.False(vm.Export.HasResult);
        Assert.Empty(vm.Export.Rows);
        Assert.Empty(vm.Export.JpegRows);
        Assert.Empty(vm.Export.JpegGuide);
        Assert.False(vm.Resolution.HasResult);
        Assert.Empty(vm.Resolution.Rows);
        Assert.Empty(vm.Resolution.SizeRows);
        Assert.Empty(vm.Resolution.DpiRows);
        Assert.False(vm.Background.HasResult);
        Assert.Empty(vm.Background.Rows);
        Assert.Empty(vm.Background.RegionRows);
        Assert.Empty(vm.Background.Guide);
    }

    [Fact]
    public void TonesExportResolutionAndBackgroundCarryTheirRows()
    {
        var result = Result(Scenes.DarkSky());
        var tones = new TonesTabViewModel(); tones.Populate(result);
        var export = new ExportTabViewModel(); export.Populate(result);
        var res = new ResolutionTabViewModel(); res.Populate(result);
        var bg = new BackgroundTabViewModel(); bg.Populate(result);

        Assert.Equal(101, tones.Histogram.Count);
        Assert.InRange(tones.PaperBlack, 8.9, 9.1);
        Assert.Equal(Thresholds.LowSeparationLstar, tones.LowSeparation);
        Assert.Contains($"linia rosie = negrul hartiei, linia galbena intrerupta = L* {Thresholds.LowSeparationLstar:0}, sub care ochiul abia mai deosebeste tonurile", tones.HistogramHeading);
        Assert.Contains($"La stanga liniei galbene intrerupte (sub L* {Thresholds.LowSeparationLstar:0})", tones.HistogramNote);
        Assert.Equal(1 + 17 + 1, tones.SimulationRows.Count);   // header + "asa cum e" + grid 0.05..0.20 + note
        Assert.Null(tones.SimulationRows[0].Preview);
        Assert.All(tones.SimulationRows.Skip(1).Take(17), row => Assert.NotNull(row.Preview));
        Assert.Contains(tones.SimulationRows, row => row.Target == "asa cum e");
        Assert.All(tones.Rows, row => Assert.False(string.IsNullOrWhiteSpace(row.Description), row.Label));
        // Rezolutie: a description on every row, except the corners (the centre covers them).
        Assert.Contains(res.Rows, row => row.Label == "Latimea stelelor (FWHM) in centru" && row.Description != null);
        Assert.All(res.Rows, row => Assert.Equal(row.Label.Contains("coltul "), string.IsNullOrWhiteSpace(row.Description)));
        // header + 3 blacks + the scene's paper black (explicit Dmax 2.0, no medium's), 32/64,
        // L* 15/50, the recommended background
        Assert.Equal(1 + 9, tones.LadderRows.Count);
        Assert.Contains(tones.LadderRows, s => s.Contains("fundalul recomandat 0.1"));
        Assert.Single(tones.LadderRows, s => s.EndsWith("<- mediul ales") && s.Contains("Dmax explicit 2.0"));
        Assert.Equal(8, tones.Guide.Count);
        string guide = string.Join(" ", tones.Guide.Select(g => g.Lead + " " + g.Text));
        Assert.Contains($"pragul sub care stau {Thresholds.DustClassFraction * 100:0} % din dalele de praf", guide);
        Assert.Contains($"cel mai intunecat {Thresholds.SkyDarkestFraction * 100:0} % din dalele de cer", guide);
        Assert.Contains($"de {Thresholds.SkyNoiseK:0} ori zgomotul cerului", guide);
        Assert.Contains($"cel putin {Thresholds.DustClassMinFraction * 100:0} % din dale", guide);
        Assert.Contains("o dala mai deschisa decat cerul mediu nu e praf", guide);
        Assert.Contains("nivelul MINIM", guide);
        Assert.Contains("nivelul 13 e L* 4 (negrul baryta)", guide);
        Assert.Contains("canvas 1.5 -> L* 20.7", guide);
        Assert.Equal(4, export.JpegRows.Count);
        Assert.Equal(5, export.JpegGuide.Count);
        Assert.Contains(export.Rows, r => r.Label.StartsWith("Zone plate"));
        Assert.All(export.Rows, row => Assert.False(string.IsNullOrWhiteSpace(row.Description), row.Label));
        Assert.Contains(res.Rows, r => r.Label == "Stele masurate");
        Assert.Equal(2 + 6 + 2, res.SizeRows.Count);   // 2 headers + 6 sizes + a 2-row note: no distance, no recommended row
        Assert.DoesNotContain(res.SizeRows, s => s.Contains(" *"));
        Assert.Contains(res.SizeRows, s => s.StartsWith("fara rand recomandat"));
        Assert.Equal(1 + 5, res.DpiRows.Count);        // header + the reference ladder; no given distance, no row of its own
        Assert.Contains(res.DpiRows, s => s.Contains("180") && s.Contains("0.49 m"));
        Assert.Equal(8, bg.RegionRows.Count);
        Assert.Contains(bg.RegionRows, r => r.EndsWith("! colorat") || r.EndsWith("! neutru"));
        Assert.All(bg.Rows, row => Assert.False(string.IsNullOrWhiteSpace(row.Description), row.Label));
        Assert.Equal(5, bg.Guide.Count);
    }

    /// <summary>
    /// CR-075: since ADR 0103 a frame with too few stars has no width in any zone, however many
    /// detections the zone holds, and the zones' description named the zone's own count as the
    /// only reason for n/a. It names both, in both languages (the owner's yes of 2026-11-16).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R115_TheZonesDescriptionNamesBothReasonsForNoWidth(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        var vm = new ResolutionTabViewModel(); vm.Populate(Result(Scenes.DarkSky()));

        string description = Assert.Single(vm.Rows, r => r.Description != null
            && r.Description.StartsWith(Tr.Pick("The stars' width (FWHM) in five zones", "Latimea stelelor (FWHM) in cinci zone"))).Description;

        Assert.Contains(Tr.Pick(
            $"A zone is shown only when it has at least {Thresholds.RegionMinStars} stars and the frame has enough stars to be measured, otherwise n/a.",
            $"O zona se arata doar daca are cel putin {Thresholds.RegionMinStars} stele si cadrul are destule stele ca sa fie masurat, altfel n/a."), description);
    }

    /// <summary>
    /// CR-019: the row "Real detail across the width" showed "~167 px" over a description that
    /// says it is how many stars fit side by side; the report gives the same figure as stars.
    /// The row shows the report's own words.
    /// </summary>
    [Theory]
    [InlineData(false, @"^~\d+ (de )?stele$")]
    [InlineData(true, @"^~\d+ stars$")]
    public void R115_TheRealDetailRowCountsStarsNotPixels(bool english, string shape)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        AnalysisResult result = Result(Scenes.DarkSky());
        Assert.True(result.Size.FwhmKnown);
        var vm = new ResolutionTabViewModel(); vm.Populate(result);

        string value = Assert.Single(vm.Rows, r => r.Label == Tr.Pick("Real detail across the width", "Detaliu real pe latime")).Value;

        Assert.Matches(shape, value);
        Assert.Equal(ReportWriter.StarsAcross(result.Size), value);
        var report = new System.IO.StringWriter();
        ReportWriter.WriteBody(result, report);
        Assert.Contains(Tr.Pick(value + " fit side by side across the width", "pe latime incap " + value + " una langa alta"), report.ToString());
    }

    /// <summary>
    /// CR-016: the Rezolutie tab wrote a zone's stars itself, "1 stele" and "64 stele" where the
    /// report behind the same tab says "1 stea" and "64 de stele", and the Export tab's row said
    /// "in 1 small areas". Both take the core's count with its noun, singular for one.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R189_TheTabsCountOneInTheSingularAsTheReportDoes(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        AnalysisResult result = Result(Scenes.DarkSky());
        StarRegion[] regions = result.Stars.Regions.ToArray();
        regions[1] = regions[1] with { Count = 1 };
        regions[2] = regions[2] with { Count = 64 };
        result.Stars = result.Stars with { Regions = regions };
        Assert.True(result.Quantization.PlateauKnown);
        result.Quantization = result.Quantization with { PlateauTiles = 1 };
        var res = new ResolutionTabViewModel(); res.Populate(result);
        var export = new ExportTabViewModel(); export.Populate(result);

        Assert.Equal(Tr.Pick("1 star", "1 stea"),
            Assert.Single(res.Rows, r => r.Label == Tr.Pick("Star width (FWHM) in the upper-left corner", "Latimea stelelor (FWHM) in coltul stanga-sus")).Note);
        Assert.Equal(Tr.Pick("64 stars", "64 de stele"),
            Assert.Single(res.Rows, r => r.Label == Tr.Pick("Star width (FWHM) in the upper-right corner", "Latimea stelelor (FWHM) in coltul dreapta-sus")).Note);
        Assert.Contains(res.Rows, r => r.Label == Tr.Pick("Star width (FWHM) in the centre", "Latimea stelelor (FWHM) in centru"));
        Assert.Contains(export.Rows, r => r.Note != null && r.Note.StartsWith(Tr.Pick("in 1 small area of smooth sky, ", "in 1 zona mica de cer neted, ")));
    }

    /// <summary>
    /// R-115 (ADR 0071): the Rezolutie tab's texts are in plain words, in both languages. The
    /// rows' names, notes and descriptions, the size table's legend (with and without stars)
    /// and the dpi scale name the stars' width as "latimea stelelor (FWHM)" and use none of the
    /// method's words.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R115_TheResolutionTextsAreInPlainWords(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        var withStars = new ResolutionTabViewModel(); withStars.Populate(Result(Scenes.DarkSky()));
        var withoutStars = new ResolutionTabViewModel(); withoutStars.Populate(Result(SyntheticRasters.AddNoise(SyntheticRasters.Flat(300, 300, 0.25f, planes: 1), 1.0 / 255, 23)));

        var texts = new[] { withStars, withoutStars }
            .SelectMany(vm => vm.Rows.SelectMany(r => new[] { r.Label, r.Note, r.Description }).Concat(vm.SizeRows).Concat(vm.DpiRows))
            .Where(t => t != null)
            .ToList();
        var methodWords = new System.Text.RegularExpressions.Regex(
            @"\b(median[a]?|Q1|Q3|interpol\w*|amplitud\w*|nesaturat\w*|unsaturated|grila|grid|percentil\w*)\b",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.All(texts, t => Assert.False(methodWords.IsMatch(t), t));
        string fwhm = Tr.Pick("Star width (FWHM)", "Latimea stelelor (FWHM)");
        Assert.Contains(withStars.Rows, r => r.Label == fwhm);
        Assert.Contains(withStars.Rows, r => r.Label.StartsWith(fwhm + Tr.Pick(" in the ", " in ")));
        Assert.Contains(withoutStars.Rows, r => r.Note != null && r.Note.Contains("FWHM"));
        Assert.Contains(withStars.SizeRows, s => s.StartsWith(Tr.Pick("no recommended row", "fara rand recomandat")));
        Assert.Contains(withoutStars.SizeRows, s => s.StartsWith(Tr.Pick("no recommended row", "fara rand recomandat")));
    }

    /// <summary>
    /// R-113 (ADR 0072): the Tonuri tab's texts are in plain words, in both languages: the
    /// rows' names and descriptions, the histogram's heading and note, the simulation table's
    /// legend, the exact-target line and the definition of the dust and the sky (the console's
    /// too), the ladder, the preview tooltip, the no-WCS sentence and the guide use none of the
    /// method's words, on a scene without a WCS and on the band scene.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R113_TheTonesTextsAreInPlainWords(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        var noWcs = new TonesTabViewModel(); noWcs.Populate(Result(Scenes.DarkSky()));
        var band = new TonesTabViewModel(); band.Populate(Result(WcsFixtures.BandScene()));

        var texts = new[] { noWcs, band }
            .SelectMany(vm => vm.Rows.SelectMany(r => new[] { r.Label, r.Note, r.Description })
                .Concat(vm.SimulationRows.Select(r => r.Text))
                .Concat(vm.LadderRows)
                .Concat(vm.Guide.SelectMany(g => new[] { g.Lead, g.Text }))
                .Append(vm.HistogramHeading).Append(vm.HistogramNote).Append(vm.PreviewTooltip)
                .Append(vm.Definition).Append(vm.ExactLine).Append(vm.NoWcsWarning))
            .Where(t => t != null)
            .ToList();
        var methodWords = new System.Text.RegularExpressions.Regex(
            @"\b(mediana|percentil\w*|interpol\w*|Otsu|modelat|modelled|astrometric\w*|vizibilitate|visibility|separare slaba|weak separation|subesantion|subsample)\b",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.All(texts, t => Assert.False(methodWords.IsMatch(t), t));
        Assert.Contains(noWcs.Rows, r => r.Label == Tr.Pick("Background level (green channel)", "Nivelul fundalului (canalul verde)"));
        Assert.Contains(Tr.Pick(" (no WCS); sky = the middle value of the sky patches", " (fara WCS); cerul = valoarea din mijloc a dalelor de cer"), noWcs.Definition);
        Assert.StartsWith(Tr.Pick("dust = the darkest extended areas of the dust clouds (", "praful = cele mai intunecate zone intinse din norii de praf ("), band.Definition);
        Assert.StartsWith(Tr.Pick("the background at which the dust reaches exactly paper black:", "fundalul la care praful ajunge exact pe negrul hartiei:"), noWcs.ExactLine);
        // The second condition of the dust (ADR 0099) is in the guide in both languages.
        Assert.Contains(
            Tr.Pick("a patch lighter than the average sky is not dust", "o dala mai deschisa decat cerul mediu nu e praf"),
            string.Join(" ", noWcs.Guide.Select(g => g.Text)));

        // A mono image has no green channel: the two labels that name it say "the only channel".
        var mono = new TonesTabViewModel(); mono.Populate(Result(Scenes.MonoSky()));
        Assert.Contains(mono.Rows, r => r.Label == Tr.Pick("Background level (the only channel)", "Nivelul fundalului (singurul canal)"));
        Assert.Contains(mono.Rows, r => r.Label == Tr.Pick("Landmarks on the only channel (0..255)", "Repere pe singurul canal (0..255)"));
        Assert.DoesNotContain(mono.Rows, r => r.Label.Contains(Tr.Pick("green", "verde")));
    }

    /// <summary>
    /// CR-028: on a black-and-white image the Tones tab explained its one mean as "each channel
    /// (red, green, blue)" with a tint to judge "when the three differ", and the landmarks of
    /// the only channel as shares "of the green channel's pixels"; the Colour tab's first row
    /// was labelled with the bare "Background". On mono the three say what is there; a colour
    /// image keeps its texts (ADR 0129).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R113_OnAMonoImageTheTonesAndColourRowsSpeakOfOneChannel(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        AnalysisResult mono = Result(Scenes.MonoSky());
        var tones = new TonesTabViewModel(); tones.Populate(mono);
        var background = new BackgroundTabViewModel(); background.Populate(mono);

        MetricRow mean = Assert.Single(tones.Rows, r => r.Label == Tr.Pick("Mean brightness (0..255)", "Luminozitatea medie (0..255)"));
        Assert.Equal(Tr.Pick(
            "How bright the image is on average, on the 0..255 scale of Siril's histogram. The sky fills almost the whole frame, so the mean really says how high the sky sits.",
            "Cat de luminoasa e imaginea in medie, pe scara 0..255 a histogramei din Siril. Cerul ocupa aproape tot cadrul, asa ca media spune de fapt cat de sus sta cerul."),
            mean.Description);
        MetricRow landmarks = Assert.Single(tones.Rows, r => r.Label == Tr.Pick("Landmarks on the only channel (0..255)", "Repere pe singurul canal (0..255)"));
        Assert.StartsWith(Tr.Pick("The level under which a given share of the pixels lies: p50 = half the pixels are under it, ",
                                  "Nivelul sub care se afla un anumit procent din pixeli: p50 = jumatate din pixeli sunt sub el, "), landmarks.Description);
        Assert.Equal(Tr.Pick("Background colour, one channel (0..255)", "Culoarea fundalului, un singur canal (0..255)"), background.Rows[0].Label);

        // A colour image keeps the texts that name its three channels and the green one.
        AnalysisResult colour = Result(Scenes.CleanSky());
        var colourTones = new TonesTabViewModel(); colourTones.Populate(colour);
        var colourBackground = new BackgroundTabViewModel(); colourBackground.Populate(colour);
        Assert.Contains(colourTones.Rows, r => r.Label == Tr.Pick("Channel means (0..255)", "Medii pe canal (0..255)")
            && r.Description.Contains(Tr.Pick("each channel (red, green, blue)", "fiecare canal (rosu, verde, albastru)")));
        Assert.Contains(colourTones.Rows, r => r.Description.StartsWith(Tr.Pick("The level under which a given share of the green channel's pixels lies: ", "Nivelul sub care se afla un anumit procent din pixelii canalului verde: ")));
        Assert.Equal(Tr.Pick("Background colour, R / G / B (0..255)", "Culoarea fundalului, R / G / B (0..255)"), colourBackground.Rows[0].Label);
    }

    /// <summary>
    /// CR-030: in the Resolution tab the dpi ladder's title "pixel mm", eight characters, stood
    /// over a column six wide, so every title after it was shifted, by another amount in each
    /// language; and the size table's header was the tab's own copy of the report's. Each title
    /// of the ladder ends over its figures in both languages, and the size table is the
    /// report's, header included (ADR 0130).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R115_TheDpiLadderAndTheSizeTableKeepTheirColumns(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        AnalysisResult a = Result(Scenes.CleanSky(), new Parameters { ViewingDistanceM = 2.0 });
        a.Size = PrintSizeAnalyzer.Analyze(6000, 4000, a.Stars.FwhmMedian, a.Parameters with { CandidateWidthsCm = new double[] { 13, 15, 20 } });
        var tab = new ResolutionTabViewModel();
        tab.Populate(a);

        // The ladder: dpi, the pixel in mm, the distance, each ending where its title ends.
        Assert.Equal(Tr.Pick("dpi   pixel mm     pixels vanish from   that is", "dpi   pixel mm   pixelii dispar de la   adica"), tab.DpiRows[0]);
        Assert.Equal(1 + 6, tab.DpiRows.Count);
        Assert.StartsWith("300       0.08                 0.29 m   ", tab.DpiRows[1]);
        Assert.All(tab.DpiRows, row =>
        {
            foreach (int end in new[] { 3, 14, 37 })
            {
                Assert.True(row[end - 1] != ' ', row);
                Assert.Equal("   ", row[end..(end + 3)]);
            }
            Assert.True(row[40] != ' ', row);
        });

        // The size table: the report's lines, with the dpi column wide enough for 1172.
        Assert.Equal(ReportWriter.SizeTable(a.Size), tab.SizeRows.Skip(1).Take(1 + 3));
        Assert.Contains(tab.SizeRows, row => row.Contains("   1172   "));
    }

    /// <summary>
    /// CR-029, in the Colour tab's guide: the paragraph "Coloured or neutral" said of every edge
    /// whose three differences go together that it "is most likely the object itself (the Milky
    /// Way entering the corner)", which section 3 no longer says of an edge darker than the sky.
    /// The guide gives both directions, in the words of the note (ADR 0128).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R116_TheGuideSaysWhatANeutralEdgeIsBrighterAndDarkerThanTheSky(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        var tab = new BackgroundTabViewModel();
        tab.Populate(Result(Scenes.CleanSky()));

        GuideParagraph neutral = Assert.Single(tab.Guide, g => g.Lead == Tr.Pick("Coloured or neutral.", "Colorat sau neutru."));
        Assert.StartsWith(Tr.Pick(
            "When the three differences go together, the edge has no colour of its own and stays OK, with the advice to look at the edges before you correct anything: "
            + "brighter than the sky, it is most likely the object itself (the Milky Way entering the corner); darker, it may be dust at the edge of the frame "
            + "or a difference in brightness left over (vignetting). When they go apart (the channels differ from each other by over 3 levels",
            "Daca cele trei diferente merg impreuna, marginea nu are o culoare a ei si ramane OK, cu sfatul sa te uiti la margini inainte sa corectezi ceva: "
            + "mai luminoasa decat cerul, e cel mai probabil chiar obiectul (Calea Lactee care intra in colt); mai intunecata, poate fi praf la marginea cadrului "
            + "sau o diferenta de luminozitate ramasa (vinietare). Daca merg diferit (canalele difera intre ele cu peste 3 niveluri"),
            neutral.Text);
    }

    /// <summary>
    /// CR-024: the description of "Under L* 15" said "The paper still tells these tones apart"
    /// and "The share includes the pixels under paper black". On canvas paper black is L* 20.7,
    /// above 15: the paper tells none of them apart, and the share holds only a part of the
    /// pixels under paper black. One text, true on every paper (ADR 0124).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R113_TheUnderLowSeparationDescriptionHoldsOnCanvas(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        var canvas = new TonesTabViewModel();
        canvas.Populate(AnalysisRun.Execute(Scenes.DarkSky(), "memorie", new Parameters { Medium = PrintMedium.Canvas }));
        var baryta = new TonesTabViewModel();
        baryta.Populate(AnalysisRun.Execute(Scenes.DarkSky(), "memorie", new Parameters()));
        // The premise: on canvas paper black is above the threshold, on baryta under it.
        Assert.Contains(canvas.Rows, r => r.Label.StartsWith(Tr.Pick("Under paper black (L* 20.7,", "Sub negrul hartiei (L* 20.7,")));
        Assert.Contains(baryta.Rows, r => r.Label.StartsWith(Tr.Pick("Under paper black (L* 3.6,", "Sub negrul hartiei (L* 3.6,")));

        string label = Tr.Pick("Under L* 15 (the eye barely tells apart)", "Sub L* 15 (ochiul abia deosebeste)");
        string onCanvas = canvas.Rows.Single(r => r.Label == label).Description;
        Assert.Equal(
            Tr.Pick("How many of the pixels, in percent, are under L* 15. Tones this dark the eye, in ordinary room light, almost cannot tell apart, "
                + "even where the paper still prints them differently. This row and the one above can count the same pixel. "
                + "A large share means a sky that will look like a uniform patch.",
                "Cat la suta din pixeli sunt sub L* 15. Tonuri atat de inchise ochiul, in lumina obisnuita de camera, aproape ca nu le deosebeste, "
                + "chiar si acolo unde hartia inca le tipareste diferit. Randul acesta si cel de deasupra pot numara acelasi pixel. "
                + "Un procent mare inseamna un cer care va parea o pata uniforma."),
            onCanvas);
        Assert.Equal(onCanvas, baryta.Rows.Single(r => r.Label == label).Description);
        // The row above the one described is the paper-black row, as the text says.
        var labels = canvas.Rows.Select(r => r.Label).ToList();
        Assert.StartsWith(Tr.Pick("Under paper black", "Sub negrul hartiei"), labels[labels.IndexOf(label) - 1]);
    }

    /// <summary>
    /// CR-085: the note under the histogram said "Left of the dashed yellow line (under L* 15)
    /// the paper still tells the tones apart". On canvas paper black is L* 20.7, right of that
    /// line: everything left of it prints as the same black. The sentence says what the eye
    /// does there, in the words of the row beside it, and the guide's sentence on the verdict,
    /// which made the same claim, is asked for here too (ADR 0124).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R113_TheHistogramNoteHoldsOnCanvas(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        var canvas = new TonesTabViewModel();
        canvas.Populate(AnalysisRun.Execute(Scenes.DarkSky(), "memorie", new Parameters { Medium = PrintMedium.Canvas }));
        Assert.True(canvas.PaperBlack > canvas.LowSeparation, $"canvas {canvas.PaperBlack}");

        Assert.Equal(
            Tr.Pick("Left of the red line everything comes out on paper as the same black. "
                + "Left of the dashed yellow line (under L* 15) the eye, in ordinary room light, almost cannot tell the tones apart, "
                + "even where the paper still prints them differently. The histogram shows percentages of the pixels, counted on a reduced copy of the image.",
                "La stanga liniei rosii totul iese pe hartie cu acelasi negru. "
                + "La stanga liniei galbene intrerupte (sub L* 15) ochiul, in lumina obisnuita de camera, aproape ca nu mai deosebeste tonurile, "
                + "chiar si acolo unde hartia inca le tipareste diferit. Histograma arata procente din pixeli, numarati pe o copie redusa a imaginii."),
            canvas.HistogramNote);
        Assert.DoesNotContain(Tr.Pick("the paper still tells the tones apart", "hartia inca deosebeste tonurile"), canvas.HistogramNote);

        // The guide's paragraph on the verdict said the same of every paper, "the paper tells
        // tones apart even lower"; it says what the eye sees (the review of CR-085's fix).
        string verdict = canvas.Guide.Single(g => g.Lead == Tr.Pick("The verdict.", "Verdictul.")).Text;
        Assert.Contains(
            Tr.Pick("Then the viewing matters: a sky under L* 15 looks almost black in room light, even on a paper that prints darker tones apart, so it too is a caution, however deep the paper black. ",
                    "Apoi conteaza privitul: un cer sub L* 15 se vede aproape negru in lumina de camera, chiar si pe o hartie care tipareste diferit tonuri si mai inchise, deci si el e atentie, oricat de adanc ar fi negrul hartiei. "),
            verdict);
        Assert.DoesNotContain(Tr.Pick("the paper tells tones apart", "hartia deosebeste tonuri"), verdict);
    }

    /// <summary>
    /// R-146: the curves follow the analysis without a press, so the gallery is there when the
    /// tab is opened; the run itself does not wait for them, and a run that fails starts none.
    /// </summary>
    [Fact]
    public async Task R146_TheCurvesAreComputedWithTheAnalysisWithoutAPress()
    {
        using var ws = new TempWorkspace();
        // Vertical stripes with five increasing levels, so that the frame has its five anchors
        // and the core suggests curves (the fixture of CurvesTabTests' save test).
        string tif = ws.WriteFile("calea-lactee.tif", TiffTestData.Build16Rgb(512, 512,
            (x, y, c) => (int)(65535 * (x >= 448 && x < 480 && y >= 224 && y < 256 ? 0.7 : x < 32 ? 0.05 : x < 416 ? 0.15 : x < 480 ? 0.3 : 0.5)), IccTestData.V2("sRGB test")));
        var vm = new MainViewModel();
        Assert.True(vm.CurvesComputation.IsCompleted);

        await vm.OpenAsync(tif);

        Assert.True(vm.HasResult, vm.Error);
        Assert.False(vm.IsBusy);
        await vm.CurvesComputation;
        Assert.True(vm.Curves.HasGallery, vm.Curves.Message);
        Assert.False(vm.Curves.IsBusy);
        Assert.Equal("Originalul", vm.Curves.Current.Name);
        Assert.True(vm.Curves.Items.Count > 1);

        // The size is the default of a screen never reported, and the 512 px image is smaller
        // than it: the preview is the whole image, not enlarged (ADR 0084).
        Assert.Equal(512, vm.Curves.Current.Image.PixelWidth);
        Assert.False(vm.Curves.PreviewCapped);
        Assert.InRange(vm.Curves.Current.Image.PixelHeight, 1, Thresholds.CurvePreviewDefaultHeight);

        // A run a bad field stops keeps the tabs, the gallery with them, and starts nothing.
        Task done = vm.CurvesComputation;
        vm.Parameters.Distance = "1,5";
        await vm.RunAsync();
        Assert.True(vm.HasError);
        Assert.True(vm.Curves.HasGallery);
        Assert.Same(done, vm.CurvesComputation);

        // A run that fails in the core clears the tabs and starts no computation.
        vm.Parameters.Distance = "";
        await vm.OpenAsync(ws.PathTo("nu-exista.tif"));
        Assert.True(vm.HasError);
        Assert.False(vm.Curves.HasGallery);
        Assert.Same(done, vm.CurvesComputation);
    }

    [Fact]
    public async Task RunningOnAFileAndSavingGivesTheConsolesReport()
    {
        using var ws = new TempWorkspace();
        Raster r = Scenes.CleanSky();
        string tif = ws.WriteFile("curat.tif", TiffTestData.Build16Rgb(r.W, r.H, (x, y, c) => RasterOps.Level16(r.At(c, y, x)), IccTestData.V4("sRGB IEC61966-2.1")));
        var vm = new MainViewModel();

        await vm.OpenAsync(tif);

        Assert.True(vm.HasResult, vm.Error);
        Assert.False(vm.IsBusy);
        Assert.True(vm.CanSave);
        Assert.Equal(Path.Combine(ws.Dir, "Raport.txt"), vm.DefaultReportPath);

        string saved = ws.PathTo("r.txt");
        vm.SaveReport(saved);
        var expected = new StringWriter();
        ReportWriter.WriteFull(AnalysisRun.Execute(tif, new Parameters()), expected);
        Assert.Equal(expected.ToString(), File.ReadAllText(saved));
    }

    /// <summary>
    /// CR-014: CanSave is computed from HasResult and IsBusy, and only HasResult announced it,
    /// while the run was still busy; whoever listens (the button) heard false last. The end of
    /// the run announces it, and so does the start of the next one.
    /// </summary>
    [Fact]
    public async Task R111_ThatTheReportCanBeSavedIsAnnouncedWhenTheRunEnds()
    {
        using var ws = new TempWorkspace();
        Raster r = Scenes.CleanSky();
        string tif = ws.WriteFile("curat.tif", TiffTestData.Build16Rgb(r.W, r.H, (x, y, c) => RasterOps.Level16(r.At(c, y, x)), IccTestData.V4("sRGB IEC61966-2.1")));
        var vm = new MainViewModel();
        var heard = new List<bool>();
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(MainViewModel.CanSave)) heard.Add(vm.CanSave); };

        await vm.OpenAsync(tif);

        Assert.True(vm.HasResult, vm.Error);
        Assert.True(vm.CanSave);
        Assert.NotEmpty(heard);
        Assert.True(heard[^1], "the last thing a listener heard of CanSave was false, though the report can be saved");

        heard.Clear();
        Task again = vm.RunAsync();
        Assert.True(vm.IsBusy);
        Assert.False(vm.CanSave);
        Assert.NotEmpty(heard);
        Assert.False(heard[^1]);
        await again;
        Assert.True(heard[^1]);
        await vm.CurvesComputation;
    }

    /// <summary>
    /// A report that cannot be written is told under the buttons, not thrown (R-111): the
    /// result and the tabs stay; a save that works says where it went; the next run clears both.
    /// </summary>
    [Fact]
    public async Task R111_ASaveThatCannotWriteIsToldNotThrown()
    {
        using var ws = new TempWorkspace();
        Raster r = Scenes.CleanSky();
        string tif = ws.WriteFile("curat.tif", TiffTestData.Build16Rgb(r.W, r.H, (x, y, c) => RasterOps.Level16(r.At(c, y, x)), IccTestData.V4("sRGB IEC61966-2.1")));
        var vm = new MainViewModel();
        await vm.OpenAsync(tif);
        Assert.True(vm.HasResult, vm.Error);
        Assert.Null(vm.SaveMessage);
        Assert.Null(vm.SaveError);

        // Held open by another program: a sharing violation; the old file stays whole, and no
        // temporary file stays beside it (R-005).
        string held = ws.PathTo("Raport.txt");
        File.WriteAllText(held, "vechi");
        using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.None))
            vm.SaveReport(held);
        Assert.NotNull(vm.SaveError);
        Assert.Null(vm.SaveMessage);
        Assert.True(vm.HasResult);
        Assert.False(vm.HasError);
        Assert.Equal("vechi", File.ReadAllText(held));
        Assert.Equal(2, Directory.GetFiles(ws.Dir).Length);

        // A folder that does not exist.
        vm.SaveReport(ws.PathTo(Path.Combine("nu-exista", "r.txt")));
        Assert.NotNull(vm.SaveError);
        Assert.Null(vm.SaveMessage);

        // A save that works says where, and the file is the console's.
        string saved = ws.PathTo("r.txt");
        vm.SaveReport(saved);
        Assert.Null(vm.SaveError);
        Assert.Equal("raport salvat: " + saved, vm.SaveMessage);
        var expected = new StringWriter();
        ReportWriter.WriteFull(AnalysisRun.Execute(tif, new Parameters()), expected);
        Assert.Equal(expected.ToString(), File.ReadAllText(saved));

        // The next run clears both, even one a bad field stops: the text was the old report's.
        vm.Parameters.Distance = "1,5";
        await vm.RunAsync();
        Assert.True(vm.HasError);
        Assert.Null(vm.SaveMessage);
        Assert.Null(vm.SaveError);
        vm.Parameters.Distance = "";
        vm.SaveReport(saved);
        Assert.NotNull(vm.SaveMessage);
        await vm.RunAsync();
        Assert.False(vm.HasError);
        Assert.Null(vm.SaveMessage);
        Assert.Null(vm.SaveError);
    }

    /// <summary>
    /// CR-005: the path was replaced before the fields were checked, and a bad field returned
    /// before anything was cleared, so the bar showed the new image over the old image's tabs
    /// and the old report would have been saved beside the new image.
    /// </summary>
    [Fact]
    public async Task R111_OpeningAnotherImageWhileAFieldIsWrongDropsThePreviousResult()
    {
        using var ws = new TempWorkspace();
        Raster r = Scenes.CleanSky();
        byte[] bytes = TiffTestData.Build16Rgb(r.W, r.H, (x, y, c) => RasterOps.Level16(r.At(c, y, x)), IccTestData.V4("sRGB IEC61966-2.1"));
        string a = ws.WriteFile("a.tif", bytes);
        Directory.CreateDirectory(Path.Combine(ws.Dir, "alta"));
        string b = ws.WriteFile(Path.Combine("alta", "b.tif"), bytes);
        var vm = new MainViewModel();
        await vm.OpenAsync(a);
        Assert.True(vm.HasResult, vm.Error);
        Assert.NotEmpty(vm.Report.Sections);

        vm.Parameters.Distance = "1,5";
        await vm.OpenAsync(b);

        // B is chosen, the field's message shows, and nothing of A is left to read or to save.
        Assert.Equal(b, vm.Path);
        Assert.True(vm.HasError);
        Assert.Contains("punctul", vm.Error);
        Assert.False(vm.HasResult);
        Assert.False(vm.CanSave);
        Assert.False(vm.Report.HasResult);
        Assert.Empty(vm.Report.Sections);
        Assert.False(vm.Tones.HasResult);
        Assert.Empty(vm.Tones.Rows);
        string saved = ws.PathTo("r.txt");
        vm.SaveReport(saved);
        Assert.False(File.Exists(saved));
        Assert.Null(vm.SaveMessage);

        // The field mended, "Analizeaza" runs B.
        vm.Parameters.Distance = "1.5";
        await vm.RunAsync();
        Assert.True(vm.HasResult, vm.Error);
        Assert.False(vm.HasError);
        Assert.Equal(Path.Combine(ws.Dir, "alta", "Raport.txt"), vm.DefaultReportPath);
    }

    /// <summary>
    /// CR-009: a second image chosen while a run lasted (a key on the placeholder's button,
    /// which the busy overlay does not stop) replaced the path and started nothing, so the first
    /// image's result came up under the second's path. While a run lasts no image is taken
    /// (ADR 0106). This test replaces the one of 2026-11-14 that reached "A's result under B's
    /// path" through this defect, at the owner's word of 2026-11-16.
    /// </summary>
    [Fact]
    public async Task R111_ASecondImageChosenDuringARunChangesNothing()
    {
        using var ws = new TempWorkspace();
        Raster r = Scenes.CleanSky();
        byte[] bytes = TiffTestData.Build16Rgb(r.W, r.H, (x, y, c) => RasterOps.Level16(r.At(c, y, x)), IccTestData.V4("sRGB IEC61966-2.1"));
        string a = ws.WriteFile("a.tif", bytes);
        Directory.CreateDirectory(Path.Combine(ws.Dir, "alta"));
        string b = ws.WriteFile(Path.Combine("alta", "b.tif"), bytes);
        var vm = new MainViewModel();
        Task first = vm.OpenAsync(a);
        Assert.True(vm.IsBusy);

        Task second = vm.OpenAsync(b);  // during A's run
        Assert.True(second.IsCompleted);
        Assert.Equal(a, vm.Path);

        await first;
        Assert.True(vm.HasResult, vm.Error);
        Assert.Equal(a, vm.Path);
        Assert.Equal(Path.Combine(ws.Dir, "Raport.txt"), vm.DefaultReportPath);

        // The run over, B is taken and analysed.
        await vm.OpenAsync(b);
        Assert.Equal(b, vm.Path);
        Assert.True(vm.HasResult, vm.Error);
        Assert.Equal(Path.Combine(ws.Dir, "alta", "Raport.txt"), vm.DefaultReportPath);
    }

    /// <summary>
    /// R-111: the same image opened again with a bad field keeps its result, which is still that
    /// image's; only another image drops it.
    /// </summary>
    [Fact]
    public async Task R111_OpeningTheSameImageAgainWhileAFieldIsWrongKeepsItsResult()
    {
        using var ws = new TempWorkspace();
        Raster r = Scenes.CleanSky();
        string a = ws.WriteFile("a.tif", TiffTestData.Build16Rgb(r.W, r.H, (x, y, c) => RasterOps.Level16(r.At(c, y, x)), IccTestData.V4("sRGB IEC61966-2.1")));
        var vm = new MainViewModel();
        await vm.OpenAsync(a);
        Assert.True(vm.HasResult, vm.Error);

        vm.Parameters.Distance = "1,5";
        await vm.OpenAsync(a);

        Assert.True(vm.HasError);
        Assert.True(vm.HasResult);
        Assert.NotEmpty(vm.Report.Sections);
    }

    [Fact]
    public async Task ABadParameterStopsTheRunWithAMessage()
    {
        var vm = new MainViewModel();
        vm.Parameters.Distance = "1,5";

        await vm.OpenAsync("nu-conteaza.tif");

        Assert.True(vm.HasError);
        Assert.Contains("punctul", vm.Error);
        Assert.False(vm.HasResult);
    }

    [Fact]
    public void VerdictColoursFollowTheLabelsAndUnknownIsNeutral()
    {
        Assert.Equal(VerdictPalette.Good, VerdictPalette.For("OK"));
        Assert.Equal(VerdictPalette.Warn, VerdictPalette.For("ATENTIE"));
        Assert.Equal(VerdictPalette.Bad, VerdictPalette.For("PROBLEMA"));
        Assert.Equal(VerdictPalette.Neutral, VerdictPalette.For("altceva"));
        Assert.Equal(VerdictPalette.Neutral, VerdictPalette.For(null));
        Assert.IsType<SolidColorBrush>(VerdictPalette.BrushFor("OK"));
    }

    [Fact]
    public void RasterBitmapsGiveThePixelsAskedFor()
    {
        var r = SyntheticRasters.From(10, 10, 3, (x, y, p) => p == 0 ? x / 10f : p == 1 ? y / 10f : 0.5f);

        var bmp = RasterBitmaps.Region(r, 2, 3, 4, 2);
        Assert.Equal(4, bmp.PixelWidth);
        Assert.Equal(2, bmp.PixelHeight);

        // The map's reduction: every second pixel on both axes.
        var reduced = RasterBitmaps.Region(r, 0, 0, 10, 10, stride: 2);
        Assert.Equal(5, reduced.PixelWidth);
        Assert.Equal(5, reduced.PixelHeight);
    }

    /// <summary>
    /// R-116 (ADR 0075): the Culoare tab's texts and Appendix E of the text report are in plain
    /// words, in both languages, on the dark scene (the tint's figures, a coloured corner measured
    /// on every pixel) and on the mono sky: the rows' names, notes and descriptions, the zones'
    /// rows, the guide and the appendix's lines use none of the method's words, and none sends the
    /// reader to a tab called Fundal, which does not exist (ADR 0013).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R116_TheColourTextsAreInPlainWords(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        var texts = new List<string>();
        foreach (Raster raster in new[] { Scenes.DarkSky(), Scenes.MonoSky() })
        {
            AnalysisResult result = Result(raster);
            var colour = new BackgroundTabViewModel();
            colour.Populate(result);
            texts.AddRange(colour.Rows.SelectMany(r => new[] { r.Label, r.Note, r.Description }).Where(t => t != null));
            texts.AddRange(colour.RegionRows);
            texts.AddRange(colour.Guide.SelectMany(g => new[] { g.Lead, g.Text }));
            var report = new System.IO.StringWriter();
            ReportWriter.WriteFull(result, report);
            string[] lines = report.ToString().Split('\n');
            int e = Array.FindIndex(lines, l => l.StartsWith(Tr.Pick("Appendix E.", "Anexa E.")));
            int f = Array.FindIndex(lines, l => l.StartsWith(Tr.Pick("Appendix F.", "Anexa F.")));
            Assert.True(e > 0 && f > e, "the report has Appendix E before Appendix F");
            texts.AddRange(lines.Skip(e + 1).Take(f - e - 1));
        }

        var methodWords = new System.Text.RegularExpressions.Regex(
            @"\b(median\w*|delta|sqrt|abatere\w*|departure\w*|regiun\w*|regions?|gradient\w*|mono|stretch-uit\w*|tabul Fundal|Background tab)\b",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.All(texts, t => Assert.False(methodWords.IsMatch(t), t));
        Assert.Contains(texts, t => t == Tr.Pick("How far from a grey (chroma; a*, b*)", "Cat de departe e de un gri (croma; a*, b*)"));
        Assert.Contains(texts, t => t.Contains(Tr.Pick("against the sky", "fata de cer")));
        Assert.Contains(texts, t => t.Contains(Tr.Pick("% sky: measured on every pixel)", "% cer: masurat pe toti pixelii)")));
    }
}
