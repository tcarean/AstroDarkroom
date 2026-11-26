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

namespace AstroPhotoAnalyzer.Tests;

public class RecommendationsTests
{
    static AnalysisResult Run(Raster r, Parameters? p = null)
        => AnalysisRun.Execute(r, "memorie", Scenes.OnBuiltForPaper(p));

    static IEnumerable<Recommendation> Of(AnalysisResult a, Topic t) => a.Recommendations.Where(x => x.Topic == t);

    [Fact]
    public void R090_ACleanImageGetsAnOverallOk()
    {
        // A 512 px scene has ~170 px of real detail: it is sharp for print only at
        // 10 cm viewed from 3 m. The test is about the other rules, not about the size.
        var a = Run(Scenes.CleanSky(), new Parameters { ViewingDistanceM = 3.0, CandidateWidthsCm = new double[] { 10 } });

        Assert.Equal(Verdict.Ok, a.Overall);
        Assert.All(a.Recommendations, r => Assert.Equal(Verdict.Ok, r.Verdict));
        Assert.Contains(Of(a, Topic.Background), r => r.Text.Contains("print-safe"));
        Assert.Contains(Of(a, Topic.Denoise), r => r.Text.Contains("exact cat trebuie"));
    }

    [Fact]
    public void R092_TheDarkSkyRaisesEveryFlagTheRealImageDid()
    {
        var a = Run(Scenes.DarkSky(), new Parameters { TargetAspect = 50.0 / 35.0, ViewingDistanceM = 1.5 });

        Assert.Equal(Verdict.Problem, a.Overall);
        Assert.Contains(Of(a, Topic.Background), r => r.Verdict == Verdict.Problem && r.Text.Contains("Refa stretch-ul"));
        // The scene's two levels of green are a chroma of 1.7, no cast since ADR 0057, as on
        // the real image (1.0); the cast itself is tested on R093_AFiveLevelGreenSkyIsACast.
        Assert.Contains(Of(a, Topic.Colour), r => r.Verdict == Verdict.Ok && r.Text.Contains("Fundalul e neutru") && r.Because.Contains("(croma): 1."));
        Assert.Contains(Of(a, Topic.Colour), r => r.Verdict == Verdict.Attention && r.Text.StartsWith("Colt dreapta-jos"));
        Assert.Contains(Of(a, Topic.Size), r => r.Verdict == Verdict.Attention && r.Text.Contains("decupaj"));
        Assert.Contains(Of(a, Topic.Denoise), r => r.Verdict == Verdict.Attention && r.Text.Contains("prea puternic"));
        // The 16-bit master and the q100 floor are facts of the Export tab since ADR 0061, not
        // warnings: neither line is in the report, though the scene raises both measurements.
        Assert.True(a.Quantization.Keep16BitMaster);
        Assert.DoesNotContain(Of(a, Topic.Warnings), r => r.Text.Contains("originalul pe 16 biti"));
        Assert.DoesNotContain(Of(a, Topic.Format), r => r.Text.StartsWith("Nu cobori"));
    }

    [Fact]
    public void R090_EveryRecommendationCarriesItsEvidenceAndTopicsAreInDecisionOrder()
    {
        var a = Run(Scenes.DarkSky());

        Assert.All(a.Recommendations, r => Assert.False(string.IsNullOrWhiteSpace(r.Because)));
        Assert.Equal(a.Recommendations.Select(r => r.Topic).OrderBy(t => t), a.Recommendations.Select(r => r.Topic));
        Assert.Throws<ArgumentException>(() => new Recommendation(Topic.Format, Verdict.Ok, "x", ""));
    }

    /// <summary>
    /// CR-008: an 8-bit image shifted into 16 bits gets the warning, and its evidence is the
    /// levels it uses, not the x 257 form it does not have.
    /// </summary>
    [Fact]
    public void R096_AShiftedEightBitFileIsWarnedOfByItsLevels()
    {
        Raster src = Scenes.CleanSky();
        Raster r = SyntheticRasters.From(src.H, src.W, src.Planes.Length, (x, y, p) => (RasterOps.Level8(src.At(p, y, x)) << 8) / 65535f);
        r.Source = new SourceInfo { Format = "memorie", BitDepth = 16, IsFloat = false, PlanesInFile = 3 };

        var a = Run(r);

        Recommendation w = Assert.Single(Of(a, Topic.Warnings), x => x.Text.Contains("8 biti de informatie, salvati ca 16 biti"));
        Assert.Contains("cel mult cele 256 pe care le pot tine 8 biti, din cele 65536 ale unui fisier pe 16 biti", w.Because);
        Assert.StartsWith("niveluri diferite folosite pe fiecare canal: ", w.Because);
        Assert.DoesNotContain("257", w.Because);
    }

    /// <summary>
    /// CR-076: "you lose nothing going to 8 bits" is exact for the form level x 257 only; a file
    /// caught by its levels alone (ADR 0105) can merge neighbouring levels in an 8-bit copy, so
    /// its sentence says only that the 16 bits bring nothing more. The x 257 form keeps its own
    /// (the owner's yes of 2026-11-16).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R096_AFileCaughtByItsLevelsAloneIsNotToldItLosesNothingAtEightBits(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        Raster src = Scenes.CleanSky();
        Raster shifted = SyntheticRasters.From(src.H, src.W, src.Planes.Length, (x, y, p) => (RasterOps.Level8(src.At(p, y, x)) << 8) / 65535f);
        shifted.Source = new SourceInfo { Format = "memorie", BitDepth = 16, IsFloat = false, PlanesInFile = 3 };
        Raster copied = SyntheticRasters.Upscaled8(Scenes.CleanSky());
        copied.Source = new SourceInfo { Format = "memorie", BitDepth = 16, IsFloat = false, PlanesInFile = 3 };
        string eightBits = Tr.Pick("The file holds only 8 bits of information, saved as 16 bits: ", "Fisierul are doar 8 biti de informatie, salvati ca 16 biti: ");

        string byLevels = Assert.Single(Of(Run(shifted), Topic.Warnings), x => x.Text.StartsWith(eightBits)).Text;
        string byForm = Assert.Single(Of(Run(copied), Topic.Warnings), x => x.Text.StartsWith(eightBits)).Text;

        Assert.Equal(eightBits + Tr.Pick("the 16 bits bring nothing more than 8 would.", "cei 16 biti nu aduc nimic in plus fata de 8."), byLevels);
        Assert.Equal(eightBits + Tr.Pick("you lose nothing going to 8 bits, but you gain nothing from the 16 either.", "nu pierzi nimic la trecerea pe 8 biti, dar nici nu castigi ceva din cei 16."), byForm);
    }

    /// <summary>
    /// CR-078, through the whole run: a real 16-bit scene with 40 % of every plane clipped to
    /// pure black and 15 % to pure white (under half black, so the image is not refused as
    /// linear) gets no "only 8 bits of information" warning.
    /// </summary>
    [Fact]
    public void R096_AClippedSixteenBitFrameIsNotWarnedOfAsEightBits()
    {
        Raster r = Scenes.CleanSky();
        foreach (float[] plane in r.Planes)
        {
            int b = (int)(plane.Length * 0.40), w = (int)(plane.Length * 0.15);
            for (int i = 0; i < b; i++) plane[i] = 0f;
            for (int i = b; i < b + w; i++) plane[i] = 1f;
        }
        r.Source = new SourceInfo { Format = "memorie", BitDepth = 16, IsFloat = false, PlanesInFile = 3 };

        var a = Run(r);

        Assert.All(a.BitDepth.DistinctLevels, n => Assert.True(n > 256, "distinct levels: " + n));
        Assert.DoesNotContain(Of(a, Topic.Warnings), x => x.Text.Contains("8 biti de informatie"));
    }

    /// <summary>
    /// CR-078 (ADR 0111): the share of x 257 samples is counted without pure black and pure
    /// white, and the evidence says so, in both languages (the owner's yes of 2026-11-17).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R096_TheShareOfCopiedLevelsSaysWhatItLeavesOut(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        Raster r = SyntheticRasters.Upscaled8(Scenes.CleanSky());
        r.Source = new SourceInfo { Format = "memorie", BitDepth = 16, IsFloat = false, PlanesInFile = 3 };

        Recommendation w = Assert.Single(Of(Run(r), Topic.Warnings), x => x.Text.Contains(Tr.Pick("8 bits of information", "8 biti de informatie")));

        Assert.StartsWith(Tr.Pick(
            $"{Fmt.Pct(100)} of the values, pure black and pure white left out, are an 8-bit level copied into 16 bits (the value = the level x 257; threshold 50 %); different levels used on each channel: ",
            $"{Fmt.Pct(100)} din valori, fara negrul pur si albul pur, sunt un nivel de 8 biti copiat in 16 biti (valoarea = nivelul x 257; prag 50 %); niveluri diferite folosite pe fiecare canal: "), w.Because);
    }

    /// <summary>
    /// CR-026: with every width of the list over the limit and the stars points at the given
    /// distance, section 4 said "Recommended: a 120 x 120 cm image" and, a line on, "the sizes
    /// over 100 cm ... are not recommended". No size is recommended, at Ok level (ADR 0126).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R073_WhenEveryWidthIsOverTheLimitNoSizeIsRecommended(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        // The 512 px scene's stars are points at 120 cm only from 24 m.
        var a = Run(Scenes.CleanSky(), new Parameters { ViewingDistanceM = 40, CandidateWidthsCm = new double[] { 120, 150 } });

        Assert.True(a.Size.ReferenceRow.PointAtViewingDistance);
        var size = Of(a, Topic.Size).ToList();
        Assert.DoesNotContain(size, r => r.Text.StartsWith(Tr.Pick("Recommended", "Recomandat")));
        Recommendation none = size[0];
        Assert.Equal(Verdict.Ok, none.Verdict);
        Assert.Equal(english
            ? "No size is recommended: every width of the list is over 100 cm. From 40.0 m the stars look like points even at 120 x 120 cm; add widths up to 100 cm to get a recommendation."
            : "Nu se recomanda o marime: toate latimile din lista trec de 100 cm. De la 40.0 m stelele se vad ca puncte si la 120 x 120 cm; adauga latimi pana la 100 cm ca sa primesti o recomandare.",
            none.Text);
        Assert.EndsWith(english ? "; the given distance 40.0 m" : "; distanta data 40.0 m", none.Because);
        // With stars the note on the sizes over the limit still speaks of detail.
        Assert.Contains(size, r => r.Because == Tr.Pick("the sizes over 100 cm have enough detail, but are not recommended", "marimile peste 100 cm au destul detaliu, dar nu se recomanda"));

        // A width under the limit is recommended as before.
        var mixed = Run(Scenes.CleanSky(), new Parameters { ViewingDistanceM = 40, CandidateWidthsCm = new double[] { 10, 120 } });
        Assert.StartsWith(Tr.Pick("Recommended: a 10 x 10 cm image", "Recomandat: imaginea de 10 x 10 cm"), Of(mixed, Topic.Size).First().Text);
    }

    /// <summary>
    /// CR-026: on a frame without stars, section 4 said "it cannot be measured how much detail
    /// the image holds" and then "the sizes over 100 cm have enough detail", and gave as the
    /// file's limit the reference row, 100 cm, though the 120 cm row passed the same test of
    /// the pixels. The reach is the widest width that passes, and the note speaks of pixels
    /// (ADR 0126).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R074_WithoutStarsTheReachIsTheWidestWidthThatPassesAndTheNoteSpeaksOfPixels(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        // 300 px: from 20 m the pixels no longer show from 4.4 dpi up; 120 cm is 6.4 dpi and
        // passes, 200 cm is 3.8 dpi and does not.
        var a = Run(Scenes.MonoSky(), new Parameters { ViewingDistanceM = 20, CandidateWidthsCm = new double[] { 80, 100, 120, 200 } });

        Assert.True(a.Stars.Insufficient);
        Assert.Equal(100, a.Size.ReferenceRow.WidthCm);
        var size = Of(a, Topic.Size).ToList();
        Recommendation reach = size[0];
        Assert.Contains(Tr.Pick("the file can be printed up to 120 x 120 cm (6 dpi)", "fisierul poate fi tiparit pana la 120 x 120 cm (6 dpi)"), reach.Text);
        Assert.Contains(Tr.Pick("; at 120 cm a pixel is ", "; la 120 cm un pixel are "), reach.Because);
        Assert.Contains(size, r => r.Verdict == Verdict.Ok
            && r.Because == Tr.Pick("the sizes over 100 cm have enough pixels, but are not recommended", "marimile peste 100 cm au destui pixeli, dar nu se recomanda"));
        Assert.DoesNotContain(size, r => r.Because.Contains(Tr.Pick("enough detail", "destul detaliu")));

        // Without a width over the limit that passes, the reach is the reference row, as before.
        var plain = Run(Scenes.MonoSky(), new Parameters { ViewingDistanceM = 20, CandidateWidthsCm = new double[] { 80, 100, 200 } });
        Assert.Contains(Tr.Pick("the file can be printed up to 100 x 100 cm (8 dpi)", "fisierul poate fi tiparit pana la 100 x 100 cm (8 dpi)"), Of(plain, Topic.Size).First().Text);
        // And when nothing passes, the smallest width is the one named.
        var none = Run(Scenes.MonoSky(), new Parameters { ViewingDistanceM = 1, CandidateWidthsCm = new double[] { 120, 150 } });
        Assert.Contains(Tr.Pick("not even the smallest width of the list (120 x 120 cm, 6 dpi)", "nici cea mai mica latime din lista (120 x 120 cm, 6 dpi)"), Of(none, Topic.Size).First().Text);
    }

    /// <summary>
    /// CR-084, its second text: without a distance and with every width of the list over the
    /// limit, section 4 said "up to 120 cm ... it looks equally sharp" of the smallest width,
    /// though the wider ones pass the same test. No width is named there (ADR 0126).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R073_WithoutADistanceAndEveryWidthOverTheLimitNoWidthIsNamed(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        // The scene's stars (3 px wide) on a frame of 6000 x 4000 px: points from the usual
        // distance, at every size (the ratio of the two distances is 0.97).
        static AnalysisResult Sharp(Parameters p)
        {
            AnalysisResult a = Run(Scenes.CleanSky(), p);
            a.Size = PrintSizeAnalyzer.Analyze(6000, 4000, a.Stars.FwhmMedian, a.Parameters);
            return a;
        }

        AnalysisResult over = Sharp(new Parameters { CandidateWidthsCm = new double[] { 120, 150 } });
        Assert.InRange(over.Size.NaturalRatio, 0.965, 0.975);
        Assert.True(over.Size.ReferenceRow.Oversize);
        Assert.True(over.Size.ReferenceRow.PointAtViewingDistance);
        Assert.All(over.Size.Rows, row => Assert.True(row.PointAtViewingDistance));
        var size = Recommendations.Build(over).Where(x => x.Topic == Topic.Size).ToList();
        Assert.Equal(Verdict.Ok, size[0].Verdict);
        Assert.Equal(english
            ? "Without a viewing distance no size is recommended, and every width of the list is over 100 cm. The image looks equally sharp at any size, because a larger print is viewed from farther away; choose the size by the wall. If it will be seen from close up (a hallway, an office), give the distance and add widths up to 100 cm: then the program can choose a size."
            : "Fara distanta de privire nu se recomanda o marime, iar toate latimile din lista trec de 100 cm. Imaginea arata la fel de clara la orice marime, fiindca un print mai mare se priveste de mai departe; alege marimea dupa perete. Daca va fi privita de aproape (hol, birou), da distanta si adauga latimi pana la 100 cm: atunci programul poate alege o marime.",
            size[0].Text);
        // The evidence still gives the stars at the list's first width, and the note on the
        // sizes over the limit follows.
        Assert.Contains(Tr.Pick("at 120 cm a star is", "la 120 cm o stea are"), size[0].Because);
        Assert.Contains(size, x => x.Because == Tr.Pick("the sizes over 100 cm have enough detail, but are not recommended", "marimile peste 100 cm au destul detaliu, dar nu se recomanda"));

        // A distance alone would not get a size chosen from such a list (no width over the limit
        // is ever recommended), so the legend under the table asks for widths too.
        Assert.Equal(
            Tr.Pick("  the wall chooses the size; give a viewing distance and widths up to 100 cm so that the program can choose one",
                    "  marimea o alege peretele; da o distanta de privire si latimi pana la 100 cm ca programul sa poata alege una"),
            ReportWriter.SizeTableFooter(over.Size).Last());

        // The legend asks for both whenever every width is over the limit, the stars points or
        // not: the scene on its own 512 px is soft at every size, and a distance alone would
        // get no size chosen from this list there either.
        AnalysisResult soft = Run(Scenes.CleanSky(), new Parameters { CandidateWidthsCm = new double[] { 120, 150 } });
        Assert.False(soft.Size.ReferenceRow.PointAtViewingDistance);
        Assert.True(soft.Size.ReferenceRow.Oversize);
        Assert.Equal(
            Tr.Pick("  the wall chooses the size; give a viewing distance and widths up to 100 cm so that the program can choose one",
                    "  marimea o alege peretele; da o distanta de privire si latimi pana la 100 cm ca programul sa poata alege una"),
            ReportWriter.SizeTableFooter(soft.Size).Last());

        // With a width under the limit the sentence names the largest of them, as before, and
        // the legend asks for the distance alone.
        AnalysisResult usual = Sharp(new Parameters());
        Assert.Equal(
            Tr.Pick("  the wall chooses the size; give a viewing distance so that the program can choose one",
                    "  marimea o alege peretele; da o distanta de privire ca programul sa poata alege una"),
            ReportWriter.SizeTableFooter(usual.Size).Last());
        Assert.StartsWith(
            Tr.Pick("Without a viewing distance no size is recommended: up to 100 cm (a 100 x 67 cm image, ~120 x 87 cm with the passepartout and the frame) it looks equally sharp,",
                    "Fara distanta de privire nu se recomanda o marime: pana la 100 cm (imaginea de 100 x 67 cm, ~120 x 87 cm cu passepartout si rama) arata la fel de clara,"),
            Recommendations.Build(usual).First(x => x.Topic == Topic.Size).Text);
    }

    /// <summary>
    /// CR-027: section 4 gave the outer size as "with the passepartout and the frame" whatever
    /// the two were, so with <c>--passepartout 0</c> it named a passepartout the print does not
    /// have, and with both at 0 it gave the image's own size twice. The clause names only what
    /// is there, and is left out when there is neither (ADR 0127), in the recommended size and
    /// in the sentence without a distance.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R094_TheOuterSizeNamesOnlyThePassepartoutAndTheFrameThatAreThere(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        // The 512 px scene's stars are points at 10 cm from 40 m, so 10 cm is recommended.
        static string Recommended(double passepartout, double frame)
            => Of(Run(Scenes.CleanSky(), new Parameters { ViewingDistanceM = 40, CandidateWidthsCm = new double[] { 10 }, PassepartoutCm = passepartout, FrameCm = frame }), Topic.Size).First().Text;
        // Without a distance, on a frame of 6000 x 4000 px whose stars are points at every size.
        static string UpTo(double passepartout, double frame)
        {
            AnalysisResult a = Run(Scenes.CleanSky(), new Parameters { PassepartoutCm = passepartout, FrameCm = frame });
            a.Size = PrintSizeAnalyzer.Analyze(6000, 4000, a.Stars.FwhmMedian, a.Parameters);
            return Recommendations.Build(a).First(x => x.Topic == Topic.Size).Text;
        }

        Assert.Equal(Tr.Pick("Recommended: a 10 x 10 cm image, ~30 x 30 cm with the passepartout and the frame.", "Recomandat: imaginea de 10 x 10 cm, ~30 x 30 cm cu passepartout si rama."), Recommended(7, 3));
        Assert.Equal(Tr.Pick("Recommended: a 10 x 10 cm image, ~14 x 14 cm with the frame.", "Recomandat: imaginea de 10 x 10 cm, ~14 x 14 cm cu rama."), Recommended(0, 2));
        Assert.Equal(Tr.Pick("Recommended: a 10 x 10 cm image, ~24 x 24 cm with the passepartout.", "Recomandat: imaginea de 10 x 10 cm, ~24 x 24 cm cu passepartout."), Recommended(7, 0));
        Assert.Equal(Tr.Pick("Recommended: a 10 x 10 cm image.", "Recomandat: imaginea de 10 x 10 cm."), Recommended(0, 0));

        Assert.StartsWith(Tr.Pick("Without a viewing distance no size is recommended: up to 100 cm (a 100 x 67 cm image, ~104 x 71 cm with the frame) it looks equally sharp,",
                                  "Fara distanta de privire nu se recomanda o marime: pana la 100 cm (imaginea de 100 x 67 cm, ~104 x 71 cm cu rama) arata la fel de clara,"), UpTo(0, 2));
        Assert.StartsWith(Tr.Pick("Without a viewing distance no size is recommended: up to 100 cm (a 100 x 67 cm image, ~114 x 81 cm with the passepartout) it looks equally sharp,",
                                  "Fara distanta de privire nu se recomanda o marime: pana la 100 cm (imaginea de 100 x 67 cm, ~114 x 81 cm cu passepartout) arata la fel de clara,"), UpTo(7, 0));
        Assert.StartsWith(Tr.Pick("Without a viewing distance no size is recommended: up to 100 cm (a 100 x 67 cm image) it looks equally sharp,",
                                  "Fara distanta de privire nu se recomanda o marime: pana la 100 cm (imaginea de 100 x 67 cm) arata la fel de clara,"), UpTo(0, 0));
    }

    [Fact]
    public void R096_AnUpscaledFileAndAMissingProfileAreWarnings()
    {
        Raster r = SyntheticRasters.Upscaled8(Scenes.CleanSky());
        r.Source = new SourceInfo { Format = "memorie", BitDepth = 16, IsFloat = false, PlanesInFile = 3 };

        var a = Run(r);

        Assert.Contains(Of(a, Topic.Warnings), x => x.Text.Contains("8 biti de informatie, salvati ca 16 biti"));
        Assert.Contains(Of(a, Topic.Warnings), x => x.Text.Contains("Fisierul nu are profil de culoare (ICC)"));
        Assert.Equal(Verdict.Attention, Of(a, Topic.Warnings).Max(x => x.Verdict));
    }

    [Fact]
    public void R096_ANonSrgbProfileIsNamedInTheWarning()
    {
        Raster r = Scenes.CleanSky();
        r.Source = r.Source! with { IccDescription = "ProPhoto RGB" };

        var a = Run(r);

        Assert.Contains(Of(a, Topic.Warnings), x => x.Text.Contains("ProPhoto RGB"));
    }

    /// <summary>
    /// CR-023: every FITS was told "the file has no colour profile: the lab will assume sRGB"
    /// as an Attention, though a FITS is not what the lab gets and most carry no profile. A
    /// FITS without one gets a note at Ok level; a FITS with one (Siril writes it as an
    /// extension, read since ADR 0123) is judged as any file is, and a TIFF without one keeps
    /// the caution.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R096_AFitsWithoutAProfileGetsANoteNotACaution(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        static Raster As(string format, byte[]? icc, string? description)
        {
            Raster r = Scenes.CleanSky();
            r.Source = r.Source! with { Format = format, Icc = icc, IccDescription = description };
            return r;
        }

        Recommendation note = Assert.Single(Of(Run(As("FITS", null, null)), Topic.Warnings));
        Assert.Equal(Verdict.Ok, note.Verdict);
        Assert.Equal(english
            ? "The FITS has no colour profile (ICC), which is normal for a FITS; the program measured it as sRGB. When you export the file for the lab, include the sRGB profile in it."
            : "FITS-ul nu are profil de culoare (ICC), ceea ce e normal la un FITS; programul l-a masurat ca sRGB. Cand exporti fisierul pentru laborator, include in el profilul sRGB.",
            note.Text);
        Assert.Equal(english ? "the file has no profile; the program measured assuming sRGB" : "fisierul nu are niciun profil; programul a masurat presupunand sRGB", note.Because);

        Recommendation caution = Assert.Single(Of(Run(As("TIFF", null, null)), Topic.Warnings));
        Assert.Equal(Verdict.Attention, caution.Verdict);
        Assert.StartsWith(english ? "The file has no colour profile (ICC): the lab will assume sRGB." : "Fisierul nu are profil de culoare (ICC): laboratorul va presupune sRGB.", caution.Text);

        Assert.Empty(Of(Run(As("FITS", new byte[1], "sRGB-elle-V4-srgbtrc.icc")), Topic.Warnings));
        Recommendation wide = Assert.Single(Of(Run(As("FITS", new byte[1], "ProPhoto RGB")), Topic.Warnings));
        Assert.Equal(Verdict.Attention, wide.Verdict);
        Assert.Contains("(ProPhoto RGB)", wide.Text);
    }

    [Fact]
    public void R093_AFiveLevelGreenSkyIsACastNamedByItsDirection()
    {
        // A flat sky at 0.14 with five levels of green: a* -3.5, b* +2.5, chroma 4.3, so an
        // Attention named green by the larger of the two level figures (ADR 0057).
        var a = Run(SyntheticRasters.Flat(256, 256, 0.14f, 0.14f + 5f / 255, 0.14f));

        Recommendation cast = Assert.Single(Of(a, Topic.Colour), r => r.Verdict == Verdict.Attention);
        Assert.StartsWith("Fundalul are o tenta verde", cast.Text);
        Assert.Contains("cat de departe e de un gri (croma): 4.3, prag 3.0, depasit (a* -3.5, b* +2.5)", cast.Because);
        Assert.Contains("verdele iese peste rosu si albastru cu +5.0 niveluri", cast.Because);
    }

    [Fact]
    public void R093_ACornerDarkerThanTheSkyIsNamedADarkeningNotAGlow()
    {
        // The upper-left corner of the 2026-08-12 core, in miniature: brown, under the sky on
        // every channel, the blue missing most. Its patches are dust, so the region is measured
        // on every pixel; the departure is coloured, and the words must say "darker", not
        // "horizon glow".
        const float sky = 0.14f;
        Raster r = SyntheticRasters.From(320, 320, 3, (x, y, p) =>
            y < 48 && x < 64 ? (p == 0 ? sky - 8f / 255 : p == 1 ? sky - 7f / 255 : sky - 12f / 255) : sky);
        var a = Run(r);

        Recommendation corner = Assert.Single(Of(a, Topic.Colour), x => x.Verdict == Verdict.Attention);
        Assert.StartsWith("Colt stanga-sus: mai intunecat si mai brun decat cerul (albastrul lipseste cel mai mult). Poate fi praf la marginea cadrului", corner.Text);
        Assert.DoesNotContain("orizont", corner.Text);
        Assert.Contains("R -8.0, G -7.0, B -12.0", corner.Because);
    }

    [Fact]
    public void R093_TheBottomEdgeUnderTheSkyWithTheBlueMissingIsStillTheHorizon()
    {
        // The bottom edge of the 2026-08-12 core: under the sky on every channel (-0.6 / -2.2 /
        // -4.5), the blue missing most. On the bottom row that is the horizon's signature, so
        // it keeps its name; the same colours in a top corner would be a darkening.
        const float sky = 0.14f;
        Raster r = SyntheticRasters.From(320, 320, 3, (x, y, p) =>
            y >= 272 && x >= 64 && x < 256 ? (p == 0 ? sky - 1f / 255 : p == 1 ? sky - 2f / 255 : sky - 5f / 255) : sky);
        var a = Run(r);

        Recommendation edge = Assert.Single(Of(a, Topic.Colour), x => x.Verdict == Verdict.Attention);
        Assert.StartsWith("Latura de jos: mai cald decat restul cerului (lumina de la orizont sau poluare luminoasa). Corecteaz-o pe datele liniare", edge.Text);
    }

    [Fact]
    public void R093_AnEdgeWithTheCornersColourAndLessOfItIsTheCornersExtension()
    {
        // The horizon of the 2026-08-12 core: the bottom-right corner warm (R +10, B -8), the
        // bottom edge warm but less (R +4, B -3). One line, the corner's, naming the edge as its
        // reach, with the edge's figures in the because (ADR 0058).
        const float sky = 0.14f;
        Raster r = SyntheticRasters.From(320, 320, 3, (x, y, p) =>
            y >= 272 && x >= 256 ? (p == 0 ? sky + 10f / 255 : p == 2 ? sky - 8f / 255 : sky)
            : y >= 272 && x >= 64 ? (p == 0 ? sky + 4f / 255 : p == 2 ? sky - 3f / 255 : sky) : sky);
        var a = Run(r);

        Recommendation corner = Assert.Single(Of(a, Topic.Colour), x => x.Verdict == Verdict.Attention);
        Assert.StartsWith("Colt dreapta-jos: mai cald decat restul cerului (lumina de la orizont sau poluare luminoasa), intins si pe latura de jos. Corecteaz-o", corner.Text);
        Assert.Contains("; latura de jos: R +4.0, G 0.0, B -3.0", corner.Because);
    }

    [Fact]
    public void R093_AnEdgeThatDepartsMoreThanItsCornerKeepsItsOwnLine()
    {
        // The same colours the other way round: the edge departs more than the corner, so it
        // is not the corner's reach, and both have their line.
        const float sky = 0.14f;
        Raster r = SyntheticRasters.From(320, 320, 3, (x, y, p) =>
            y >= 272 && x >= 256 ? (p == 0 ? sky + 4f / 255 : p == 2 ? sky - 3f / 255 : sky)
            : y >= 272 && x >= 64 ? (p == 0 ? sky + 10f / 255 : p == 2 ? sky - 8f / 255 : sky) : sky);
        var a = Run(r);

        var lines = Of(a, Topic.Colour).Where(x => x.Verdict == Verdict.Attention).Select(x => x.Text).ToList();
        Assert.Equal(2, lines.Count);
        Assert.Contains(lines, t => t.StartsWith("Colt dreapta-jos: mai cald decat restul cerului (lumina de la orizont sau poluare luminoasa). "));
        Assert.Contains(lines, t => t.StartsWith("Latura de jos: mai cald decat restul cerului (lumina de la orizont sau poluare luminoasa). "));
    }

    /// <summary>
    /// CR-029: the one note for the flagged neutral edges explained every one of them as "the
    /// object itself (the Milky Way entering a corner, say)", also an edge darker than the sky,
    /// which the Milky Way does not make. A darker edge gets the darkening's explanation, dust
    /// or a difference in brightness left over, and a mix of the two gets both; the note stays
    /// at Ok level and the brighter edges keep their text (ADR 0128).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R093_ANeutralEdgeDarkerThanTheSkyGetsTheDarkeningsExplanation(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        // The two top corners, 48 x 64 px of 320 x 320, each moved by the same number of levels
        // on every channel: a departure without a colour.
        static Recommendation Note(float left, float right)
        {
            const float sky = 0.14f;
            Raster r = SyntheticRasters.From(320, 320, 3, (x, y, p) => y < 48 && x < 64 ? sky + left / 255 : y < 48 && x >= 256 ? sky + right / 255 : sky);
            return Assert.Single(Of(Run(r), Topic.Colour), x => x.Text.StartsWith(Tr.Pick("Some edges", "Unele margini")));
        }

        Recommendation brighter = Note(6, 0), darker = Note(-6, 0), mixed = Note(6, -6);

        Assert.Equal(Tr.Pick(
            "Some edges are brighter than the rest of the sky, but without a colour of their own: most likely it is the object itself (the Milky Way entering a corner, say), not a difference in the background; look at the edges before you correct anything.",
            "Unele margini sunt mai luminoase decat restul cerului, dar fara o culoare a lor: cel mai probabil e chiar obiectul (de exemplu Calea Lactee intrand in colt), nu o diferenta de fundal; uita-te la margini inainte sa corectezi ceva."),
            brighter.Text);
        Assert.Equal(Tr.Pick(
            "Some edges are darker than the rest of the sky, but without a colour of their own: it may be dust at the edge of the frame, which is part of the object, or a difference in brightness left over (vignetting, the edge of the background correction), which is corrected on the linear data (GraXpert); look at the edges before you correct anything.",
            "Unele margini sunt mai intunecate decat restul cerului, dar fara o culoare a lor: poate fi praf la marginea cadrului, care face parte din obiect, sau o diferenta de luminozitate ramasa (vinietare, marginea corectiei de fundal), care se corecteaza pe datele liniare (GraXpert); uita-te la margini inainte sa corectezi ceva."),
            darker.Text);
        Assert.Equal(Tr.Pick(
            "Some edges differ from the rest of the sky, but without a colour of their own: a brighter one is most likely the object itself (the Milky Way entering a corner, say); a darker one may be dust at the edge of the frame or a difference in brightness left over (vignetting, the edge of the background correction); look at the edges before you correct anything.",
            "Unele margini difera de restul cerului, dar fara o culoare a lor: una mai luminoasa e cel mai probabil chiar obiectul (de exemplu Calea Lactee intrand in colt); una mai intunecata poate fi praf la marginea cadrului sau o diferenta de luminozitate ramasa (vinietare, marginea corectiei de fundal); uita-te la margini inainte sa corectezi ceva."),
            mixed.Text);

        Assert.All(new[] { brighter, darker, mixed }, n => Assert.Equal(Verdict.Ok, n.Verdict));
        Assert.Contains(Tr.Pick("upper-left corner -6.0/-6.0/-6.0", "colt stanga-sus -6.0/-6.0/-6.0"), darker.Because);
        Assert.Contains(Tr.Pick("upper-left corner +6.0/+6.0/+6.0; upper-right corner -6.0/-6.0/-6.0", "colt stanga-sus +6.0/+6.0/+6.0; colt dreapta-sus -6.0/-6.0/-6.0"), mixed.Because);
        Assert.All(new[] { brighter, darker, mixed }, n => Assert.EndsWith(Tr.Pick("all the channels change alike, so it is not a colour", "toate canalele se schimba la fel, deci nu e o culoare"), n.Because));
    }

    /// <summary>
    /// CR-028: on a black-and-white image the note on the flagged edges said "but without a
    /// colour of their own", with the evidence "all the channels change alike, so it is not a
    /// colour", of an image with one channel; and it called a brighter edge "most likely the
    /// object", which on colour rests on a glow having a colour. On mono the note says that it
    /// may be either and that no colour can tell them apart, the darker edges take CR-029's
    /// explanation without the words on colour, and Appendix E's first line names the
    /// measurement, the background's colour, instead of the bare "the background" (ADR 0129).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R093_OnAMonoImageTheNoteOnTheEdgesDoesNotSpeakOfColour(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        // The two top corners of a 320 x 320 px frame with one channel, moved by six levels.
        static AnalysisResult Mono(float left, float right)
        {
            const float sky = 0.14f;
            return Run(SyntheticRasters.From(320, 320, 1, (x, y, p) => y < 48 && x < 64 ? sky + left / 255 : y < 48 && x >= 256 ? sky + right / 255 : sky));
        }
        static Recommendation Note(AnalysisResult a)
            => Assert.Single(Of(a, Topic.Colour), x => x.Text.StartsWith(Tr.Pick("Some edges", "Unele margini")));

        AnalysisResult bright = Mono(6, 0);
        Recommendation brighter = Note(bright), darker = Note(Mono(-6, 0)), mixed = Note(Mono(6, -6));

        Assert.Equal(Tr.Pick(
            "Some edges are brighter than the rest of the sky: it may be the object itself (the Milky Way entering a corner, say) or a difference in the background, and a black-and-white image has no colour to tell the two apart; look at the edges before you correct anything.",
            "Unele margini sunt mai luminoase decat restul cerului: poate fi chiar obiectul (de exemplu Calea Lactee intrand in colt) sau o diferenta de fundal, iar o imagine alb-negru nu are culoare dupa care sa le deosebesti; uita-te la margini inainte sa corectezi ceva."),
            brighter.Text);
        Assert.Equal(Tr.Pick(
            "Some edges are darker than the rest of the sky: it may be dust at the edge of the frame, which is part of the object, or a difference in brightness left over (vignetting, the edge of the background correction), which is corrected on the linear data (GraXpert); look at the edges before you correct anything.",
            "Unele margini sunt mai intunecate decat restul cerului: poate fi praf la marginea cadrului, care face parte din obiect, sau o diferenta de luminozitate ramasa (vinietare, marginea corectiei de fundal), care se corecteaza pe datele liniare (GraXpert); uita-te la margini inainte sa corectezi ceva."),
            darker.Text);
        Assert.Equal(Tr.Pick(
            "Some edges differ from the rest of the sky: a brighter one may be the object itself (the Milky Way entering a corner, say) or a difference in the background, and a black-and-white image has no colour to tell the two apart; a darker one may be dust at the edge of the frame or a difference in brightness left over (vignetting, the edge of the background correction); look at the edges before you correct anything.",
            "Unele margini difera de restul cerului: una mai luminoasa poate fi chiar obiectul (de exemplu Calea Lactee intrand in colt) sau o diferenta de fundal, iar o imagine alb-negru nu are culoare dupa care sa le deosebesti; una mai intunecata poate fi praf la marginea cadrului sau o diferenta de luminozitate ramasa (vinietare, marginea corectiei de fundal); uita-te la margini inainte sa corectezi ceva."),
            mixed.Text);

        Assert.All(new[] { brighter, darker, mixed }, n => Assert.Equal(Verdict.Ok, n.Verdict));
        Assert.Equal(Tr.Pick(
            "against the rest of the sky, in levels: upper-left corner +6.0 (threshold 3.0); a single channel, so it cannot be said whether it is a colour",
            "fata de restul cerului, in niveluri: colt stanga-sus +6.0 (prag 3.0); un singur canal, deci nu se poate spune daca e o culoare"),
            brighter.Because);
        Assert.All(new[] { darker, mixed }, n => Assert.EndsWith(Tr.Pick("a single channel, so it cannot be said whether it is a colour", "un singur canal, deci nu se poate spune daca e o culoare"), n.Because));

        // Appendix E's first line says which of the background's two measurements it shows.
        Assert.Contains(Tr.Pick("  background colour, one channel (0..255): ", "  culoarea fundalului, un singur canal (0..255): "), bright.ReportBody);
        Assert.DoesNotContain(Tr.Pick("the background, one channel", "fundalul, un singur canal"), bright.ReportBody);
    }

    /// <summary>
    /// CR-030: the cloud table gave a name 28 columns, and three catalogue names are longer (the
    /// longest has 54 characters), so such a row stood right of its header; the size table gave
    /// the dpi 3 columns, and a 6000 px frame at 13 cm has 1172. Both columns are as wide as
    /// the widest value shown, never narrower than before, and the header moves with them
    /// (ADR 0130).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R100_TheCloudAndSizeTablesKeepTheirColumnsWithALongNameOrFourDigitsOfDpi(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);

        // The cloud table: a short name and the catalogue's longest, 54 characters.
        string longName = "LDN 1495 (B7, B10, B211, B209, B216, B213, B218, B217)";
        Assert.Equal(54, longName.Length);
        var clouds = new[]
        {
            new CloudRow { Name = "LDN 42 (B78)", Patches = 12, Lstar = 38.5, ExactTarget = 0.187 },
            new CloudRow { Name = longName, Patches = 250, Lstar = 7.1, ExactTarget = 0.104 },
        };
        int nameWidth = ReportWriter.CloudNameWidth(clouds);
        Assert.Equal(54, nameWidth);
        string cloudHeader = ReportWriter.CloudHeaderFor(nameWidth);
        string patchesTitle = Tr.Pick("patches", "dale"), targetTitle = Tr.Pick("target", "tinta");
        int patchesEnd = cloudHeader.IndexOf(patchesTitle, StringComparison.Ordinal) + patchesTitle.Length;
        int lstarEnd = cloudHeader.IndexOf("L*", StringComparison.Ordinal) + 2;
        int targetStart = cloudHeader.IndexOf(targetTitle, StringComparison.Ordinal);
        Assert.Equal(54 + 1 + 4, patchesEnd);
        foreach (CloudRow c in clouds)
        {
            string line = ReportWriter.CloudLine(c, nameWidth);
            Assert.StartsWith(c.Name, line);
            Assert.Equal(Fmt.Int(c.Patches), line[..patchesEnd].Substring(nameWidth + 1).Trim());
            Assert.Equal(Fmt.F1(c.Lstar), line[patchesEnd..(lstarEnd + 2)].Trim());
            Assert.Equal(ReportWriter.TargetText(c.ExactTarget), line[targetStart..]);
        }
        // With no name over 28 characters the table is as it was.
        Assert.Equal(28, ReportWriter.CloudNameWidth(clouds.Take(1)));
        Assert.Equal(Tr.Pick("cloud                     patches   L*     target", "nor                          dale   L*     tinta"), ReportWriter.CloudHeaderFor(28));
        Assert.Equal("LDN 42 (B78)                   12   38.5   0.187", ReportWriter.CloudLine(clouds[0], 28));

        // The size table: 6000 x 4000 px at 13, 15 and 20 cm is 1172, 1016 and 762 dpi.
        PrintSizeResult wide = PrintSizeAnalyzer.Analyze(6000, 4000, 3.0, new Parameters { CandidateWidthsCm = new double[] { 13, 15, 20 } });
        var table = ReportWriter.SizeTable(wide).ToList();
        Assert.Equal(1 + 3, table.Count);
        Assert.Equal(Tr.Pick(" width cm     height    dpi   star mm    point from       dist. used   outer frame cm",
                             "latime cm   inaltime    dpi   stea mm   punct de la   dist. folosita   rama ext. cm"), table[0]);
        int dpiEnd = table[0].IndexOf("dpi", StringComparison.Ordinal) + 3;
        string starTitle = Tr.Pick("star mm", "stea mm");
        int starEnd = table[0].IndexOf(starTitle, StringComparison.Ordinal) + starTitle.Length;
        Assert.Equal(new[] { "1172", "1016", "762" }, table.Skip(1).Select(row => row[(dpiEnd - 4)..dpiEnd].Trim()));
        Assert.All(table.Skip(1), row =>
        {
            Assert.Equal("   ", row[(dpiEnd - 7)..(dpiEnd - 4)]);
            Assert.Equal("   ", row[dpiEnd..(dpiEnd + 3)]);
            Assert.True(char.IsDigit(row[starEnd - 1]) && row[starEnd] == ' ', row);
        });

        // With three digits at most the table is as it was.
        PrintSizeResult usual = PrintSizeAnalyzer.Analyze(6000, 4000, 3.0, new Parameters());
        Assert.Equal(Tr.Pick(" width cm     height   dpi   star mm    point from       dist. used   outer frame cm",
                             "latime cm   inaltime   dpi   stea mm   punct de la   dist. folosita   rama ext. cm"), ReportWriter.SizeTable(usual).First());
        Assert.Equal(ReportWriter.SizeTableRow(usual.Rows.First()), ReportWriter.SizeTable(usual).Skip(1).First());

        // The report prints the two tables with those columns.
        AnalysisResult a = Run(Scenes.CleanSky());
        a.Size = wide;
        a.Simulation = a.Simulation with { Clouds = clouds };
        var body = new StringWriter();
        ReportWriter.WriteBody(a, body);
        string text = body.ToString();
        Assert.Contains("  " + cloudHeader + Environment.NewLine + "  " + ReportWriter.CloudLine(clouds[0], nameWidth) + Environment.NewLine + "  " + ReportWriter.CloudLine(clouds[1], nameWidth) + Environment.NewLine, text);
        Assert.Contains("  " + string.Join(Environment.NewLine + "  ", table) + Environment.NewLine, text);
    }

    [Fact]
    public void R091_TheBandingLineSaysWhereThePlateauWasMeasured()
    {
        // The dark scene's plateau is measured on every clean tile among the 5000 positions (419
        // of them): the because gives the share of the frame with a visible step and the
        // threshold, then the average plateau, named as an average (ADR 0087), with the tiles,
        // their share of the frame and the noise left on them, so that the reader can tell it
        // apart from the denoise section's median, taken on other tiles.
        var a = Run(Scenes.DarkSky(), new Parameters { TargetAspect = 50.0 / 35.0, ViewingDistanceM = 1.5 });

        Recommendation banding = Assert.Single(Of(a, Topic.Format), r => r.Text.StartsWith("Pe 8 biti pot aparea trepte vizibile in cer (banding)"));
        // The share and the threshold carry Fmt.Strong's marks, bold in the window's Raport tab
        // and stripped from the text report (R-112).
        Assert.Matches(@"^la \d+ dpi, zonele plate, fara nicio trecere de ton, mai late de 1\.0 mm acopera \*\*\d+\.\d\d %\*\* din cadru \(prag \*\*0\.10 %\*\*\); in cele \d+ (de )?zone mici de cer neted \(\d+\.\d % din cadru\), o zona plata are in medie \d+\.\d px = \d+\.\d\d mm, iar zgomotul ramas acolo e de \d+\.\d\d niveluri$", banding.Because);
        Assert.DoesNotContain("**", a.ReportBody);
    }

    [Fact]
    public void R091_TheJpegBecauseNamesTheAverageLevelOfTheChangedValues()
    {
        // The level of the values JPEG changes by over 2 levels is their mean, so it is said as
        // an average, not as the level "most" of them sit around (ADR 0087); on the dark scene
        // it is under 64, in the dark sky.
        var a = Run(Scenes.DarkSky(), new Parameters { TargetAspect = 50.0 / 35.0, ViewingDistanceM = 1.5 });

        Recommendation jpeg = Assert.Single(Of(a, Topic.Format), r => r.Text.StartsWith("Daca laboratorul primeste doar JPEG"));
        Assert.Matches(@"; \d+\.\d % din valori se schimba cu mai mult de 2 niveluri, la un nivel mediu de \d+ \(in cerul intunecat, unde JPEG-ul se descurca cel mai prost\)$", jpeg.Because);
        Assert.DoesNotContain("mai ales", jpeg.Because);
    }

    /// <summary>
    /// CR-011: an image with a side over 65 535 px ended the whole analysis in the JPEG stage
    /// (the encoder refuses it). It is analysed to the end; section 1 says a JPEG cannot hold
    /// it, with the size and the format's limit, and Appendix C has one line for the table.
    /// </summary>
    [Fact]
    public void R091_AnImageAJpegCannotHoldIsAnalysedAndToldToSendTheTiff()
    {
        Raster wide = SyntheticRasters.AddNoise(SyntheticRasters.Flat(128, 65536, 0.25f, planes: 1), 1.0 / 255, 24);

        var a = Run(wide);

        Assert.True(a.Jpeg.TooLarge);
        Recommendation jpeg = Assert.Single(Of(a, Topic.Format), r => r.Text.Contains("JPEG"));
        Assert.Equal(Verdict.Ok, jpeg.Verdict);
        Assert.Equal("Un JPEG nu poate tine imaginea asta: trimite TIFF-ul.", jpeg.Text);
        Assert.Equal("imaginea are 65536 x 128 px, iar un JPEG tine cel mult 65535 px pe o latura", jpeg.Because);
        Assert.Contains(Of(a, Topic.Format), r => r.Text.StartsWith("Trimite laboratorului un TIFF pe 8 biti"));
        Assert.Contains("  JPEG: nemasurat (imaginea are 65536 x 128 px; un JPEG tine cel mult 65535 px pe o latura)", a.ReportBody);
        Assert.DoesNotContain("JPEG 4:4:4", a.ReportBody);

        using (Tr.Use(UiLanguage.English))
        {
            var e = Run(wide);
            jpeg = Assert.Single(Of(e, Topic.Format), r => r.Text.Contains("JPEG"));
            Assert.Equal("A JPEG cannot hold this image: send the TIFF.", jpeg.Text);
            Assert.Equal("the image is 65536 x 128 px, and a JPEG holds at most 65535 px on a side", jpeg.Because);
            Assert.Contains("  JPEG: not measured (the image is 65536 x 128 px; a JPEG holds at most 65535 px on a side)", e.ReportBody);
        }
    }

    [Fact]
    public void R095_TheDenoiseBecauseAlwaysTellsTheShareOfTilesUnderTheBandingSigma()
    {
        // On a clean sky no tile is under 0.5 LSB, and the because says so all the same.
        var a = Run(Scenes.CleanSky());

        Recommendation denoise = Assert.Single(Of(a, Topic.Denoise));
        Assert.Equal(Verdict.Ok, denoise.Verdict);
        Assert.Contains("); 0.0 % din zone sunt sub 0.5 niveluri, unde zgomotul nu mai ascunde treptele; ", denoise.Because);
    }

    /// <summary>
    /// CR-015: one report said "no visible steps" in section 1 and warned of banding in section
    /// 5, each on its own measurement (the reference image, V-001). Where section 1 measured the
    /// flat areas and found no visible steps, section 5 says so and keeps its Attention for the
    /// noise under the target; where section 1 found steps, or could not measure them, the
    /// sentence is the one it was. The dark scene has a banding risk by its noise and visible
    /// steps; the other two cases are the same analysis with the flat areas changed.
    /// </summary>
    [Fact]
    public void R095_TheDenoiseLineDoesNotWarnOfBandingThatSectionOneMeasuredAndDidNotFind()
    {
        const string banding = "Denoise-ul e prea puternic pentru print: a ramas prea putin zgomot ca sa ascunda treptele dintre niveluri (banding). Pentru versiunea de print, un denoise mai slab pastreaza textura cerului si stelele slabe.";
        const string noBanding = "Denoise-ul e mai puternic decat cere printul: zgomotul ramas e sub tinta. Sectiunea 1 n-a gasit trepte vizibile in cer, deci nu e risc de banding; totusi, pentru versiunea de print, un denoise mai slab pastreaza textura cerului si stelele slabe.";
        var a = Run(Scenes.DarkSky(), new Parameters { TargetAspect = 50.0 / 35.0, ViewingDistanceM = 1.5 });
        Assert.True(a.Noise.BandingRisk);
        QuantizationResult measured = a.Quantization;
        static Recommendation Denoise(AnalysisResult r) => Assert.Single(Recommendations.Build(r), x => x.Topic == Topic.Denoise);
        static bool Has(AnalysisResult r, string start) => Recommendations.Build(r).Any(x => x.Topic == Topic.Format && x.Text.StartsWith(start));

        // Section 1 found visible steps: both sections warn, as before.
        Assert.True(Has(a, "Pe 8 biti pot aparea trepte vizibile in cer (banding)"));
        Recommendation visible = Denoise(a);
        Assert.Equal(banding, visible.Text);
        Assert.Equal(Verdict.Attention, visible.Verdict);

        // Section 1 measured the flat areas and none is wide enough to show.
        a.Quantization = measured with { PlateauTilePx = measured.PlateauTilePx.Select(_ => 1.0).ToArray() };
        Assert.True(Has(a, "Pe 8 biti nu apar trepte vizibile in cer"));
        Recommendation clear = Denoise(a);
        Assert.Equal(noBanding, clear.Text);
        Assert.Equal(Verdict.Attention, clear.Verdict);
        Assert.Equal(visible.Because, clear.Because);
        using (Tr.Use(UiLanguage.English))
            Assert.Equal("Denoise is stronger than print needs: the noise left is under the target. Section 1 found no visible steps in the sky, so there is no banding to fear; still, for the print version a weaker denoise keeps the sky's texture and the faint stars.", Denoise(a).Text);

        // Section 1 could not measure the flat areas: the noise is all there is to go by.
        a.Quantization = measured with { PlateauPx = double.NaN, PlateauTilePx = Array.Empty<double>() };
        Assert.True(Has(a, "Pe 8 biti pot aparea trepte in cer (banding), desi zonele plate nu s-au putut masura"));
        Assert.Equal(banding, Denoise(a).Text);
        Assert.Equal(Verdict.Attention, Denoise(a).Verdict);
    }

    [Fact]
    public void R093_MonoHasNoColourToJudge()
    {
        var a = Run(Scenes.MonoSky());

        var colour = Assert.Single(Of(a, Topic.Colour));
        Assert.Contains("alb-negru", colour.Text);
        Assert.Equal(Verdict.Ok, colour.Verdict);
    }

    [Fact]
    public void R015_ALinearImageIsRefusedWithAMessage()
    {
        var e = Assert.Throws<RefusedImageException>(() => Run(SyntheticRasters.Flat(64, 64, 0.005f)));

        Assert.Contains("LINIARA", e.Message);
        Assert.Contains("0.0050", e.Message);
    }

    [Fact]
    public void R100_TheReportBodyCarriesTheVerdictAndEverySection()
    {
        var a = Run(Scenes.DarkSky());

        Assert.Contains("VERDICT: PROBLEMA", a.ReportBody);
        foreach (Topic t in Enum.GetValues(typeof(Topic)))
            Assert.Contains($"{(int)t}. {VerdictText.Title(t)}", a.ReportBody);
        Assert.Contains("Anexa F. Parametri", a.ReportBody);
        Assert.DoesNotContain(VersionInfo.Banner, a.ReportBody);
    }

    /// <summary>
    /// R-112 (ADR 0073): every text the Raport tab shows - the section titles and every
    /// recommendation with its "because" - is in plain words, in both languages, on scenes that
    /// raise most of the branches: the dark sky with and without a given distance (a problem, a
    /// coloured corner, banding, a crop), the clean sky, the mono sky without enough stars, a
    /// sky under L* 15, a green cast, a darkened corner, the band, and a dust no target lifts.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R112_TheReportTextsAreInPlainWords(bool english)
    {
        using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        const float sky = 0.14f;
        var results = new[]
        {
            Run(Scenes.DarkSky(), new Parameters { TargetAspect = 50.0 / 35.0, ViewingDistanceM = 1.5 }),
            Run(Scenes.DarkSky()),
            Run(Scenes.CleanSky()),
            Run(Scenes.MonoSky()),
            Run(SyntheticRasters.Flat(64, 64, 0.08f)),
            Run(SyntheticRasters.Flat(256, 256, sky, sky + 5f / 255, sky)),
            Run(SyntheticRasters.From(320, 320, 3, (x, y, p) =>
                y < 48 && x < 64 ? (p == 0 ? sky - 8f / 255 : p == 1 ? sky - 7f / 255 : sky - 12f / 255) : sky)),
            Run(WcsFixtures.BandScene()),
            Run(SyntheticRasters.From(512, 512, 3, (x, y, p) => (x - 255.5) * (x - 255.5) + (y - 255.5) * (y - 255.5) <= 70 * 70 ? 0.001f : 0.25f)),
        };

        var texts = results.SelectMany(a => a.Recommendations.SelectMany(r => new[] { r.Text, r.Because }))
            .Concat(Enum.GetValues(typeof(Topic)).Cast<Topic>().Select(VerdictText.Title))
            .ToList();
        var methodWords = new System.Text.RegularExpressions.Regex(
            @"\b(median\w*|percentil\w*|LSB|Q1|Q3|esantion\w*|samples?|re-stretch\w*|grila|grid|deghizat|disguised|octet_inalt|high_byte|palier\w*|plateau\w*|cuantiz\w*|quantiz\w*|gradient\w*|rezidual|residual|aplatiz\w*|flattening|vizibilitate|visibility|modelat|modelled|tiles?|dale (netede|curate))\b",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.All(texts, t => Assert.False(methodWords.IsMatch(t), t));
        Assert.Equal(Tr.Pick("The background colour and the frame's edges", "Culoarea fundalului si marginile cadrului"), VerdictText.Title(Topic.Colour));
        Assert.Contains(results[0].Recommendations, r => r.Text.Contains(Tr.Pick("Redo the stretch from the linear data up to a background of ", "Refa stretch-ul din datele liniare pana la fundalul ")));
        Assert.Contains(results[1].Recommendations, r => r.Because.StartsWith(Tr.Pick("the stars' width (FWHM) is ", "latimea stelelor (FWHM) e ")));
    }

    /// <summary>
    /// The Romanian counts take "de" before their noun from 20 on, and again at every hundred,
    /// but not for the numbers ending in 01 to 19: "64 de stele", "16 stele", "101 stele".
    /// </summary>
    [Theory]
    [InlineData("0", "0 ")]
    [InlineData("16", "16 ")]
    [InlineData("19", "19 ")]
    [InlineData("20", "20 de ")]
    [InlineData("64", "64 de ")]
    [InlineData("100", "100 de ")]
    [InlineData("101", "101 ")]
    [InlineData("119", "119 ")]
    [InlineData("167", "167 de ")]
    [InlineData("1000", "1000 de ")]
    public void RomanianCountsTakeDeWhereTheLanguageDoes(string shown, string expected)
        => Assert.Equal(expected, Fmt.RoCount(shown));

    /// <summary>
    /// CR-016: a count stood before a fixed plural ("only 1 stars measured", "doar 1 stele
    /// masurate"). The words for one and for more come with the count, the Romanian "de" where
    /// the language wants it, so a participle beside the noun agrees too.
    /// </summary>
    [Theory]
    [InlineData(0, "0 stars measured", "0 stele masurate")]
    [InlineData(1, "1 star measured", "1 stea masurata")]
    [InlineData(5, "5 stars measured", "5 stele masurate")]
    [InlineData(20, "20 stars measured", "20 de stele masurate")]
    [InlineData(101, "101 stars measured", "101 stele masurate")]
    [InlineData(1000, "1000 stars measured", "1000 de stele masurate")]
    public void R189_ACountTakesTheWordsForOneOrForMore(long n, string english, string romanian)
    {
        static string Stars(long n) => Fmt.Count(n, "star measured", "stars measured", "stea masurata", "stele masurate");

        Assert.Equal(romanian, Stars(n));
        using (Tr.Use(UiLanguage.English))
            Assert.Equal(english, Stars(n));
    }

    /// <summary>
    /// CR-016: the report's sentences that can meet a count of one: the stars of a starless
    /// frame (the two starless validation images measure exactly one), the smooth sky of the
    /// noise and of the flat areas, and the appendices that repeat them.
    /// </summary>
    [Fact]
    public void R189_OneOfSomethingIsWrittenInTheSingularInTheReport()
    {
        var a = Run(Scenes.DarkSky(), new Parameters { TargetAspect = 50.0 / 35.0, ViewingDistanceM = 1.5 });
        Assert.True(a.Quantization.PlateauKnown);
        IReadOnlyList<Star> stars = a.Stars.Stars;
        Assert.True(stars.Count >= 5);
        a.Stars = a.Stars with { Stars = stars.Take(1).ToList() };
        a.Noise = a.Noise with { SmoothTiles = 1 };
        a.Quantization = a.Quantization with { PlateauTiles = 1 };
        static string Evidence(AnalysisResult r) => string.Join("\n", Recommendations.Build(r).Select(x => x.Because));
        static string Body(AnalysisResult r)
        {
            var w = new StringWriter();
            ReportWriter.WriteBody(r, w);
            return w.ToString();
        }

        string evidence = Evidence(a), body = Body(a);
        Assert.Contains("doar 1 stea masurata, ", evidence);
        Assert.Contains("; in singura zona mica de cer neted (", evidence);
        Assert.Contains("doar 1 zona mica de cer neted din ", evidence);
        Assert.Contains("  stele: 1 masurata, ", body);
        Assert.Contains(", in 1 zona mica de cer neted din ", body);
        using (Tr.Use(UiLanguage.English))
        {
            evidence = Evidence(a);
            body = Body(a);
            Assert.Contains("only 1 star measured, ", evidence);
            Assert.Contains("; in the only small area of smooth sky (", evidence);
            Assert.Contains("only 1 small area of smooth sky of ", evidence);
            Assert.Contains("  stars: 1 measured, ", body);
            Assert.Contains(", in 1 small area of smooth sky of ", body);
        }

        // More than one keeps the plural, with its article in section 1.
        a.Stars = a.Stars with { Stars = stars.Take(5).ToList() };
        a.Noise = a.Noise with { SmoothTiles = 2 };
        a.Quantization = a.Quantization with { PlateauTiles = 2 };
        evidence = Evidence(a);
        body = Body(a);
        Assert.Contains("doar 5 stele masurate, ", evidence);
        Assert.Contains("; in cele 2 zone mici de cer neted (", evidence);
        Assert.Contains("doar 2 zone mici de cer neted din ", evidence);
        Assert.Contains("  stele: 5 masurate, ", body);
        Assert.Contains(", in 2 zone mici de cer neted din ", body);
        using (Tr.Use(UiLanguage.English))
        {
            Assert.Contains("only 5 stars measured, ", Evidence(a));
            Assert.Contains("; in the 2 small areas of smooth sky (", Evidence(a));
        }
    }

    /// <summary>
    /// CR-016: the refusal of a curve's save counts the values the source FITS cannot hold; one
    /// value takes its own verb and its own pronoun.
    /// </summary>
    [Fact]
    public void R189_TheSaveRefusalOfOneValueIsInTheSingular()
    {
        Assert.StartsWith("1 valoare nu mai incape in formatul FITS-ului sursa (BITPIX 16, BZERO 32768): curba o ridica peste valoarea maxima pe care o poate tine. ", CurveTexts.ValuesDoNotFit(1, 16, 32768));
        Assert.StartsWith("25 de valori nu mai incap in formatul FITS-ului sursa (BITPIX 16, BZERO 32768): curba le ridica peste valoarea maxima pe care o poate tine. ", CurveTexts.ValuesDoNotFit(25, 16, 32768));
        using (Tr.Use(UiLanguage.English))
        {
            Assert.StartsWith("1 value no longer fits the format of the source FITS (BITPIX 16, BZERO 32768): the curve lifts it over the largest value it can hold. ", CurveTexts.ValuesDoNotFit(1, 16, 32768));
            Assert.StartsWith("25 values no longer fit the format of the source FITS (BITPIX 16, BZERO 32768): the curve lifts them over the largest value it can hold. ", CurveTexts.ValuesDoNotFit(25, 16, 32768));
        }
    }

    [Fact]
    public void R002_TheExitCodeFollowsTheVerdict()
    {
        Assert.Equal(0, AnalyzerCli.ExitFor(Verdict.Ok));
        Assert.Equal(2, AnalyzerCli.ExitFor(Verdict.Attention));
        Assert.Equal(3, AnalyzerCli.ExitFor(Verdict.Problem));
    }
}
