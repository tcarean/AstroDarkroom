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

using LightsCheck.Cli;

namespace LightsCheck.Tests;

/// <summary>
/// Black-box tests of the console: arguments in, text and exit code out. They know nothing
/// of the core's types, so they survive a rewrite of the implementation unchanged.
/// </summary>
public class AcceptanceTests
{
    [Fact]
    public void R004_NoArguments_PrintsUsageAndWarranty_Exit0()
    {
        (int code, string stdout, string stderr) = Cli.Run();
        Assert.Equal(0, code);
        Assert.Equal(string.Empty, stderr);
        Assert.Contains("Folosire: lightscheck <folder sesiune>", stdout, StringComparison.Ordinal);
        Assert.Contains("FARA NICIO GARANTIE", stdout, StringComparison.Ordinal);
        Assert.Contains("LICENSE", stdout, StringComparison.Ordinal);
    }

    /// <summary>
    /// The help gives the pixel size in the order it is chosen (R-066): the files' own
    /// `XPIXSZ` first, `--pixel` only without it, then the raw, then the default. Until
    /// 2026-11-26 it said `--pixel` came first (CR-031 of the review of 2026-11-13).
    /// </summary>
    [Fact]
    public void R004_TheHelpGivesThePixelSizeInTheOrderItIsChosen()
    {
        (_, string en, _) = Cli.Run("--lang", "en", "--help");
        (_, string ro, _) = Cli.Run("--lang", "ro", "--help");

        Assert.Equal(
            "--pixel UM    the pixel size in microns, used only when the files do not say it themselves (XPIXSZ); without both, "
            + "it is worked out from the raw's 35 mm-equivalent focal length, else 3.92 (Nikon D3300).",
            OptionText(en, "--pixel UM"));
        Assert.Equal(
            "--pixel UM    marimea pixelului in microni, folosita doar cand fisierele nu o spun singure (XPIXSZ); fara amandoua, "
            + "se afla din focala echivalenta 35 mm din raw, iar daca raw-ul nu o spune, 3.92 (Nikon D3300).",
            OptionText(ro, "--pixel UM"));
    }

    /// <summary>
    /// One option's text in the usage, its lines joined by a space: from the line that starts
    /// with the option to the line before the next option.
    /// </summary>
    private static string OptionText(string help, string option)
    {
        List<string> lines = help.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
        int first = lines.FindIndex(l => l.StartsWith("  " + option, StringComparison.Ordinal));
        Assert.True(first >= 0, "the usage has no line for " + option);
        int next = lines.FindIndex(first + 1, l => l.StartsWith("  -", StringComparison.Ordinal));
        return string.Join(" ", lines.Skip(first).Take(next - first).Select(l => l.Trim()));
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    public void R004_HelpFlag_PrintsUsage_Exit0(string flag)
    {
        (int code, string stdout, _) = Cli.Run(flag);
        Assert.Equal(0, code);
        Assert.Contains("Folosire:", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R004_UnknownOption_NamesIt_Exit1()
    {
        (int code, _, string stderr) = Cli.Run("--inventat");
        Assert.Equal(1, code);
        Assert.Contains("--inventat", stderr, StringComparison.Ordinal);
    }

    [Fact]
    public void R004_TwoFolders_NamesTheSecond_Exit1()
    {
        (int code, _, string stderr) = Cli.Run("unu", "doi");
        Assert.Equal(1, code);
        Assert.Contains("doi", stderr, StringComparison.Ordinal);
    }

    [Fact]
    public void R002_MissingFolder_NamesIt_Exit1()
    {
        using TempWorkspace ws = new();
        string missing = ws.PathTo("nu-exista");
        (int code, _, string stderr) = Cli.Run(missing);
        Assert.Equal(1, code);
        Assert.StartsWith("EROARE:", stderr, StringComparison.Ordinal);
        Assert.Contains("nu-exista", stderr, StringComparison.Ordinal);
    }

    [Fact]
    public void R002_FolderWithoutFrames_Exit1()
    {
        using TempWorkspace ws = new();
        File.WriteAllText(ws.PathTo("notite.txt"), "nimic");
        (int code, _, string stderr) = Cli.Run(ws.Dir);
        Assert.Equal(1, code);
        Assert.Contains("niciun cadru", stderr, StringComparison.Ordinal);
    }

    [Fact]
    public void R002_LightsSubfolderIsReadAndBiasesCounted_Exit0()
    {
        using SessionFixture s = new SessionFixture().WithLights(3, biases: 2);
        (int code, string stdout, string stderr) = Cli.Run(s.Root, "--inventory");
        Assert.Equal(0, code);
        Assert.Equal(string.Empty, stderr);
        Assert.Contains("lights             : lights\\ (3 cadre .fit)", stdout, StringComparison.Ordinal);
        Assert.Contains("biases             : biases\\ (2 cadre .fit)", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R002_FramesDirectlyInTheFolderAreTheLights()
    {
        using SessionFixture s = new SessionFixture().WithLights(2, inSubfolder: false);
        (int code, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Equal(0, code);
        Assert.Contains("lights             : . (2 cadre .fit)", stdout, StringComparison.Ordinal);
        Assert.Contains("biases             : (lipsa)", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R003_EveryFrameRowCarriesItsMetadata()
    {
        using SessionFixture s = new SessionFixture().WithLights(2);
        (_, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Contains("aparat             : NIKON D3300", stdout, StringComparison.Ordinal);
        Assert.Contains("expunere           : 120.2 s la ISO 1600 (toate cadrele)", stdout, StringComparison.Ordinal);
        Assert.Contains("  1  DSC_0001.fit          20:35:03     120.2   1600     -   135 mm       -", stdout, StringComparison.Ordinal);
        Assert.Contains("  2  DSC_0002.fit          20:37:24     120.2   1600     -   135 mm    21 s", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R003_AFrameThatCannotBeReadIsListedWithItsError_Exit1()
    {
        using SessionFixture s = new SessionFixture().WithLights(2);
        File.WriteAllBytes(Path.Combine(s.LightsDir, "DSC_0003.fit"), new byte[100]);
        (int code, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Equal(1, code);
        Assert.Contains("  3  DSC_0003.fit          eroare:", stdout, StringComparison.Ordinal);
        Assert.Contains("ATENTIE            : 1 cadru nu s-a putut citi", stdout, StringComparison.Ordinal);
    }

    /// <summary>A raw libraw cannot open is this frame's error, not the run's: libraw's own exception type is caught too.</summary>
    [Fact]
    public void R003_ACorruptRawIsListedWithItsErrorAndTheRunGoesOn_Exit1()
    {
        using SessionFixture s = new SessionFixture().WithLights(1);
        File.WriteAllBytes(Path.Combine(s.LightsDir, "DSC_0002.NEF"), new byte[4096]);
        (int code, string stdout, string stderr) = Cli.Run(s.LightsDir, "--inventory");
        Assert.Equal(1, code);
        Assert.Equal(string.Empty, stderr);
        Assert.Contains("  1  DSC_0002.NEF          eroare:", stdout, StringComparison.Ordinal);
        Assert.Contains("lights             : . (1 cadru .NEF)", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R004_AnEmptyArgument_IsAnErrorNotACrash_Exit1()
    {
        (int code, _, string stderr) = Cli.Run("");
        Assert.Equal(1, code);
        Assert.StartsWith("EROARE:", stderr, StringComparison.Ordinal);
    }

    [Fact]
    public void R017_FrameOptionMeasuresOneLight_Exit0()
    {
        using SessionFixture s = new SessionFixture().WithLights(2, withStars: true);
        (int code, string stdout, string stderr) = Cli.Run(s.Root, "--frame", "2");
        Assert.Equal(0, code);
        Assert.Equal(string.Empty, stderr);
        Assert.Contains("=== CADRU 2: DSC_0002.fit ===", stdout, StringComparison.Ordinal);
        Assert.Contains("640 x 480 px; scara 0 .. 65535 ADU (FITS (presupus din BITPIX 16))", stdout, StringComparison.Ordinal);
        Assert.Contains("nivele CFA         : R 400", stdout, StringComparison.Ordinal);
        Assert.Contains("stele              : 40 de detectate", stdout, StringComparison.Ordinal);
        Assert.Contains("inregistrare       : 40 de stele retinute", stdout, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("3")]
    [InlineData("x")]
    public void R017_FrameOutsideTheSession_Exit1(string n)
    {
        using SessionFixture s = new SessionFixture().WithLights(2);
        (int code, _, string stderr) = Cli.Run(s.Root, "--frame", n);
        Assert.Equal(1, code);
        Assert.StartsWith("EROARE:", stderr, StringComparison.Ordinal);
    }

    /// <summary>
    /// A raw libraw cannot open (a .NEF of junk bytes) ends --frame with an EROARE line naming
    /// the file and exit 1, not with libraw's own exception (R-007): the reader wraps it where
    /// it happens, so the console's filter stays as it is.
    /// </summary>
    [Fact]
    public void R007_FrameOnARawLibrawCannotOpenEndsWithAnErrorLineNotACrash()
    {
        using TempWorkspace ws = new();
        Directory.CreateDirectory(Path.Combine(ws.Dir, "lights"));
        ws.WriteFile(Path.Combine("lights", "minte.NEF"), new byte[4096]);

        (int code, _, string stderr) = Cli.Run(ws.Dir, "--frame", "1");

        Assert.Equal(1, code);
        Assert.StartsWith("EROARE: ", stderr, StringComparison.Ordinal);
        Assert.Contains("minte.NEF", stderr, StringComparison.Ordinal);
    }

    /// <summary>
    /// A FITS whose data is shorter than its header says ends --frame with the reader's
    /// EROARE line and exit 1, not with an IndexOutOfRangeException out of the sample loop.
    /// </summary>
    [Fact]
    public void R017_FrameOnAFitsWhoseDataIsCutEndsWithAnErrorLineNotACrash()
    {
        using TempWorkspace ws = new();
        Directory.CreateDirectory(Path.Combine(ws.Dir, "lights"));
        byte[] fits = FitsTestData.BuildFits(64, 64, (x, y) => 100);
        ws.WriteFile(Path.Combine("lights", "taiat.fit"), fits.Take(FitsTestData.BlockSize + 100).ToArray());

        (int code, _, string stderr) = Cli.Run(ws.Dir, "--frame", "1");

        Assert.Equal(1, code);
        Assert.StartsWith("EROARE: FITS: date trunchiate", stderr, StringComparison.Ordinal);
    }

    [Fact]
    public void R027_TheDefaultRunPrintsTheSeriesReport_Exit0()
    {
        using SessionFixture s = new SessionFixture().WithStarSeries(SessionFixture.Pattern);
        (int code, string stdout, string stderr) = Cli.Run(s.Root, "--threads", "2");
        Assert.Equal(0, code);
        Assert.Contains("cadrul 8 / 8", stderr, StringComparison.Ordinal);
        Assert.Contains("  REZUMAT", stdout, StringComparison.Ordinal);
        Assert.Contains("cadre miscate      : 2 slabe, 0 la limita, 6 bune (din 8)", stdout, StringComparison.Ordinal);
        Assert.Contains("  RESPINSE (2 cadre slabe", stdout, StringComparison.Ordinal);
        Assert.Contains("DSC_0003.fit", stdout, StringComparison.Ordinal);
        Assert.Contains("la fiecare 2 cadre: 2 ori", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R028_OutWritesTheThreeFilesAndNamesThem()
    {
        using SessionFixture s = new SessionFixture().WithStarSeries(SessionFixture.Pattern);
        using TempWorkspace outDir = new();
        (int code, string stdout, _) = Cli.Run(s.Root, "--threads", "2", "--out", outDir.Dir);
        Assert.Equal(0, code);
        Assert.Contains("-> scris: " + Path.Combine(outDir.Dir, "lightscheck-rejected.txt"), stdout, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(outDir.Dir, "lightscheck-frames.csv")));
    }

    /// <summary>
    /// <c>--out</c> into the session's <c>lights\</c> is an error at once, before any frame is
    /// measured: no progress line, no report, nothing written (R-028, ADR 0060, CR-014).
    /// </summary>
    [Fact]
    public void R028_OutIntoLightsIsRefusedBeforeAnyFrameIsMeasured()
    {
        using SessionFixture s = new SessionFixture().WithStarSeries(SessionFixture.Pattern);
        string[] before = Directory.GetFileSystemEntries(s.Root, "*", SearchOption.AllDirectories);

        (int code, string stdout, string stderr) = Cli.Run(s.Root, "--threads", "2", "--out", s.LightsDir);

        Assert.Equal(1, code);
        Assert.Equal($"EROARE: fisierele nu se scriu in {s.LightsDir}: e folderul cu cadrele lights ale sesiunii, iar LightsCheck nu scrie nimic printre cadre. Alege alt folder.", stderr.Trim());
        Assert.DoesNotContain("cadrul", stderr, StringComparison.Ordinal);
        Assert.DoesNotContain("SESIUNE", stdout, StringComparison.Ordinal);
        Assert.Equal(before, Directory.GetFileSystemEntries(s.Root, "*", SearchOption.AllDirectories));
    }

    [Theory]
    [InlineData("--threads", "0")]
    [InlineData("--pixel", "abc")]
    [InlineData("--pixel", "NaN")]
    [InlineData("--pixel", "Infinity")]
    [InlineData("--pixel", "0")]
    [InlineData("--out", "")]
    public void R004_ABadOptionValueNamesTheOption_Exit1(string option, string value)
    {
        (int code, _, string stderr) = Cli.Run("folder", option, value);
        Assert.Equal(1, code);
        Assert.Contains(option, stderr, StringComparison.Ordinal);
    }

    [Fact]
    public void R006_IntervalLineGivesSpanIntegrationAndDuty()
    {
        using SessionFixture s = new SessionFixture().WithLights(3, exposure: 120, cadence: 150);
        (_, string stdout, _) = Cli.Run(s.Root, "--inventory");
        // 3 frames: starts at 0, 150, 300 s; the last ends at 420 s; 360 s of shutter over 420 = 86 %.
        Assert.Contains("interval           : de la 2026-10-06 20:35:03 pana la 2026-10-06 20:42:03 (7 min); expunere totala 6 min, din 3 cadre (aparatul a expus 86 % din timp)", stdout, StringComparison.Ordinal);
    }

    /// <summary>
    /// Three lights whose names put the one taken first last, as when the camera's counter passes
    /// 9999 during the night: the console says so after the interval, lists the frames in the
    /// order of their names as before, wrong pause included, and exits 0 (R-089).
    /// </summary>
    [Fact]
    public void R089_TheConsoleWarnsWhenTheNamesAreNotInTheOrderTheFramesWereTaken()
    {
        using SessionFixture s = new();
        Directory.CreateDirectory(s.LightsDir);
        DateTime t = SessionFixture.FirstStart;
        File.WriteAllBytes(Path.Combine(s.LightsDir, "DSC_0001.fit"), SessionFixture.Light(t.AddSeconds(150), 120));
        File.WriteAllBytes(Path.Combine(s.LightsDir, "DSC_0002.fit"), SessionFixture.Light(t.AddSeconds(300), 120));
        File.WriteAllBytes(Path.Combine(s.LightsDir, "DSC_9999.fit"), SessionFixture.Light(t, 120));

        (int code, string ro, _) = Cli.Run(s.Root, "--inventory");
        (_, string en, _) = Cli.Run(s.Root, "--inventory", "--lang", "en");

        Assert.Equal(0, code);
        Assert.Contains("    ATENTIE            : numele fisierelor nu sunt in ordinea in care au fost facute cadrele: DSC_9999.fit e trecut dupa DSC_0002.fit, dar a fost facut inaintea lui. Pauzele si tot ce",
            ro, StringComparison.Ordinal);
        Assert.Contains("    WARNING            : the file names are not in the order the frames were taken: DSC_9999.fit is listed after DSC_0002.fit and was taken before it. The pauses and everything",
            en, StringComparison.Ordinal);
        int first = en.IndexOf("DSC_0001.fit", StringComparison.Ordinal), last = en.LastIndexOf("DSC_9999.fit", StringComparison.Ordinal);
        Assert.True(first > 0 && last > first, "the frames stay in the order of their names");
        Assert.Contains("  -420", en, StringComparison.Ordinal);
    }

    [Fact]
    public void R086_TheSessionLinesOpenWithTheTotalExposureToTheSecond()
    {
        using SessionFixture s = new SessionFixture().WithLights(3, exposure: 120.2, cadence: 150);
        (_, string ro, _) = Cli.Run(s.Root, "--inventory");
        (_, string en, _) = Cli.Run(s.Root, "--inventory", "--lang", "en");
        // 3 frames of 120.2 s: 360.6 s, rounded to 361 s; the interval line keeps its minutes.
        Assert.Equal("    expunere totala    : 6 min 1 s", FirstSessionLine(ro));
        Assert.Equal("    total exposure     : 6 min 1 s", FirstSessionLine(en));
        Assert.Contains("; expunere totala 6 min, din 3 cadre", ro, StringComparison.Ordinal);
    }

    /// <summary>The line right under the session's title line (`=== SESIUNE: ... ===`).</summary>
    private static string FirstSessionLine(string stdout)
    {
        string[] lines = stdout.Split('\n');
        int title = Array.FindIndex(lines, l => l.StartsWith("=== ", StringComparison.Ordinal));
        Assert.True(title >= 0, "no session title in:\n" + stdout);
        return lines[title + 1];
    }

    [Fact]
    public void R005_NumbersUseTheDotWhateverTheCulture()
    {
        using SessionFixture s = new SessionFixture().WithLights(1, exposure: 0.5);
        (_, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Contains("0.5 s la ISO 1600", stdout, StringComparison.Ordinal);
        Assert.DoesNotContain("0,5", stdout, StringComparison.Ordinal);
    }
}

/// <summary>Runs the console in process and captures both streams.</summary>
internal static class Cli
{
    internal static (int Code, string Stdout, string Stderr) Run(params string[] args)
    {
        using StringWriter stdout = new();
        using StringWriter stderr = new();
        int code = Program.Run(args, stdout, stderr);
        return (code, stdout.ToString().ReplaceLineEndings("\n"), stderr.ToString().ReplaceLineEndings("\n"));
    }
}
