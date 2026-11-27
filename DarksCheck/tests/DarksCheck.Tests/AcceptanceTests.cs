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

using DarksCheck.Cli;

namespace DarksCheck.Tests;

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
        Assert.Contains("Folosire: darkscheck <folder sesiune sau folder de dark-uri>", stdout, StringComparison.Ordinal);
        Assert.Contains("FARA NICIO GARANTIE", stdout, StringComparison.Ordinal);
        Assert.Contains("LICENSE", stdout, StringComparison.Ordinal);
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
    public void R004_AnEmptyArgument_IsAnErrorNotACrash_Exit1()
    {
        (int code, _, string stderr) = Cli.Run("");
        Assert.Equal(1, code);
        Assert.StartsWith("EROARE:", stderr, StringComparison.Ordinal);
    }

    /// <summary>
    /// The help in plain words (R-088, ADR 0037): no line of <c>--help</c> names a part of the method,
    /// in either language, and a blank folder's message says that the path is blank.
    /// </summary>
    /// <param name="lang">The value of <c>--lang</c>.</param>
    [Theory]
    [InlineData("ro")]
    [InlineData("en")]
    public void R088_TheHelpIsInPlainWords(string lang)
    {
        bool english = lang == "en";
        (int code, string stdout, _) = Cli.Run("--help", "--lang", lang);
        Assert.Equal(0, code);
        Assert.Contains(english ? "reads and measures the biases, the darks and the lights" : "citeste si masoara bias-urile, dark-urile si lights-urile", stdout, StringComparison.Ordinal);
        Assert.Contains(english ? "the session's darks are warmer or colder than it" : "cate grade sunt dark-urile sesiunii mai calde sau mai reci decat el", stdout, StringComparison.Ordinal);
        Assert.Contains(english ? "only what the files say, without reading the pixels" : "doar ce scrie in fisiere, fara sa citeasca pixelii", stdout, StringComparison.Ordinal);
        System.Text.RegularExpressions.Regex method = english ? PlainWords.EnglishTabWords() : PlainWords.RomanianTabWords();
        List<string> left = stdout.Split('\n').Where(l => method.IsMatch(l)).ToList();
        Assert.True(left.Count == 0, "the method's words are left:\n" + string.Join("\n", left));

        (int blank, _, string stderr) = Cli.Run("", "--lang", lang);
        Assert.Equal(1, blank);
        Assert.Contains(english ? "the folder's path is blank; give the path" : "calea folderului e goala; da calea", stderr, StringComparison.Ordinal);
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
        (int code, _, string stderr) = Cli.Run(ws.Dir, "--inventory");
        Assert.Equal(1, code);
        Assert.Contains("niciun cadru", stderr, StringComparison.Ordinal);
    }

    [Fact]
    public void R002_ASessionWithLightsButNoDarks_Exit1()
    {
        // an empty lights folder, or biases alone: a session without darks, an error
        using TempWorkspace ws = new();
        Directory.CreateDirectory(ws.PathTo("lights"));
        File.WriteAllBytes(ws.PathTo("result.fit"), SessionFixture.Frame(SessionFixture.FirstStart, 10, 400));
        (int code, _, string stderr) = Cli.Run(ws.Dir, "--inventory");
        Assert.Equal(1, code);
        Assert.Contains("nu are darks", stderr, StringComparison.Ordinal);
        using TempWorkspace biasesOnly = new();
        Directory.CreateDirectory(biasesOnly.PathTo("biases"));
        (int code1, _, string stderr1) = Cli.Run(biasesOnly.Dir);
        Assert.Equal(1, code1);
        Assert.Contains("are biases\\ dar nu are darks\\", stderr1, StringComparison.Ordinal);

        // lights with frames: the inventory lists them, the analysis asks for a partner
        using SessionFixture s = new SessionFixture().WithLights(2, i => new SyntheticLight { Seed = 300 + i });
        (int code2, string stdout2, _) = Cli.Run(s.Root, "--inventory");
        Assert.Equal(0, code2);
        Assert.Contains("    darks              : (lipsa)", stdout2, StringComparison.Ordinal);
        Assert.Contains("    expunere darks     : (lipsa)", stdout2, StringComparison.Ordinal);
        Assert.Contains("    interval darks     : (lipsa)", stdout2, StringComparison.Ordinal);
        Assert.Contains("    potrivire          : NEMASURAT: nu exista darks", stdout2, StringComparison.Ordinal);
        Assert.Contains("\n  LIGHTS\n", stdout2, StringComparison.Ordinal);
        Assert.DoesNotContain("\n  DARKS\n", stdout2, StringComparison.Ordinal);
        (int code3, _, string stderr3) = Cli.Run(s.Root);
        Assert.Equal(1, code3);
        Assert.Contains("EROARE: sesiunea " + s.Root + " are lights\\ dar nu are darks\\; da un partener de dark-uri (o biblioteca) ca sa compari lights-urile cu el: --against DIR in consola, \"Alege partener...\" in fereastra", stderr3, StringComparison.Ordinal);
    }

    [Fact]
    public void R002_DarksSubfolderIsReadAndBiasesAndLightsCounted_Exit0()
    {
        using SessionFixture s = new SessionFixture().WithDarks(3, biases: 2, lights: 4);
        (int code, string stdout, string stderr) = Cli.Run(s.Root, "--inventory");
        Assert.Equal(0, code);
        Assert.Equal(string.Empty, stderr);
        Assert.Contains("darks              : darks\\ (3 cadre .fit)", stdout, StringComparison.Ordinal);
        Assert.Contains("biases             : biases\\ (2 cadre .fit)", stdout, StringComparison.Ordinal);
        Assert.Contains("lights             : lights\\ (4 cadre .fit)", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R002_FramesDirectlyInTheFolderAreTheDarks()
    {
        using SessionFixture s = new SessionFixture().WithDarks(2, inSubfolder: false);
        (int code, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Equal(0, code);
        Assert.Contains("darks              : . (2 cadre .fit)", stdout, StringComparison.Ordinal);
        Assert.Contains("biases             : (lipsa)", stdout, StringComparison.Ordinal);
        Assert.Contains("lights             : (lipsa)", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R003_EveryFrameRowCarriesItsMetadata()
    {
        using SessionFixture s = new SessionFixture().WithDarks(2, biases: 1, lights: 1);
        (_, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Contains("aparat             : NIKON D3300", stdout, StringComparison.Ordinal);
        Assert.Contains("expunere darks     : 119.2 s la ISO 400 (toate cadrele)", stdout, StringComparison.Ordinal);
        Assert.Contains("expunere biases    : 0.0002 s la ISO 400 (toate cadrele)", stdout, StringComparison.Ordinal);
        Assert.Contains("  DARKS\n     nr  fisier                ora       expunere   ISO   pauza\n", stdout, StringComparison.Ordinal);
        Assert.Contains("  1  DSC_0001.fit          00:48:53     119.2    400       -", stdout, StringComparison.Ordinal);
        Assert.Contains("  2  DSC_0002.fit          00:50:53     119.2    400     1 s", stdout, StringComparison.Ordinal);
        Assert.Contains("  BIASES\n     nr  fisier                ora       expunere   ISO\n", stdout, StringComparison.Ordinal);
        Assert.Contains("  1  bias_0001.fit         22:48:53    0.0002    400", stdout, StringComparison.Ordinal);
        Assert.Contains("  LIGHTS\n", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R003_AFrameThatCannotBeReadIsListedWithItsError_Exit1()
    {
        using SessionFixture s = new SessionFixture().WithDarks(2, biases: 1);
        File.WriteAllBytes(Path.Combine(s.BiasesDir, "bias_0002.fit"), new byte[100]);
        (int code, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Equal(1, code);
        Assert.Contains("  2  bias_0002.fit         eroare:", stdout, StringComparison.Ordinal);
        Assert.Contains("ATENTIE            : 1 cadru nu s-a putut citi", stdout, StringComparison.Ordinal);
    }

    /// <summary>A raw libraw cannot open is this frame's error, not the run's: libraw's own exception type is caught too.</summary>
    [Fact]
    public void R003_ACorruptRawIsListedWithItsErrorAndTheRunGoesOn_Exit1()
    {
        using SessionFixture s = new SessionFixture().WithDarks(1);
        File.WriteAllBytes(Path.Combine(s.DarksDir, "DSC_0002.NEF"), new byte[4096]);
        (int code, string stdout, string stderr) = Cli.Run(s.DarksDir, "--inventory");
        Assert.Equal(1, code);
        Assert.Equal(string.Empty, stderr);
        Assert.Contains("  1  DSC_0002.NEF          eroare:", stdout, StringComparison.Ordinal);
        Assert.Contains("darks              : . (1 cadru .NEF)", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R025_TheDefaultRunPrintsTheDarksReportWithItsSectionsAndTable_Exit0()
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(4, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticDark.OnePerLevel }, biases: 2);
        (int code, string stdout, string stderr) = Cli.Run(s.Root, "--threads", "2");
        Assert.Equal(0, code);
        Assert.Contains("Se masoara dark-urile: 4 / 4", stderr, StringComparison.Ordinal);
        Assert.Contains("=== DARK-URI: cadre citite 4 din 4, 256 x 192 px, valori de la 200 (negru) la 65535 ADU (alb) (FITS pe 16 biti, albul dedus din fisier, negrul luat din bias-uri), filtre de culoare RGGB ===", stdout, StringComparison.Ordinal);
        // the checks in the Rezumat's order, numbered as they stand (ADR 0046)
        int at = -1;
        foreach (string section in new[] { "  2. CAT DE BINE SE POTRIVESTE DARK-UL CU LIGHTS-URILE", "  3. SCURGERI DE LUMINA SI DIFERENTE PE CADRU", "  4. INCALZIREA CAMEREI IN TIMPUL SERIEI", "  5. ZGOMOTUL FIECARUI CADRU", "  6. PIXELI FIERBINTI", "  7. MODEL FIX: CE E LA FEL IN TOATE CADRELE", "  8. PIXELI MORTI SI SATURATI", "  9. CATE DARK-URI AJUNG", "  INDEX", "  TABEL PE CADRE" })
        {
            int found = stdout.IndexOf(section + "\n", StringComparison.Ordinal);
            Assert.True(found > at, $"'{section.Trim()}' is missing or out of order");
            at = found;
        }

        Assert.Contains("pixeli peste prag  : peste 10: 5; peste 20: 4; peste 50: 3; peste 100: 2; peste 500: 1  [pixeli ai masterului, ADU peste negru, toate culorile]", stdout, StringComparison.Ordinal);
        Assert.Contains("verdict            : OK: niciun pixel mort sau saturat pe master", stdout, StringComparison.Ordinal);
        Assert.Contains("  1  DSC_0001.fit          00:48:53 ", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R025_ADarkThatCannotBeDecodedIsListedAndTheRunExits1()
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(3, i => new SyntheticDark { Seed = 100 + i });
        File.WriteAllBytes(Path.Combine(s.DarksDir, "DSC_0004.fit"), new byte[100]);
        (int code, string stdout, _) = Cli.Run(s.Root, "--threads", "2");
        Assert.Equal(1, code);
        Assert.Contains("=== DARK-URI: cadre citite 3 din 4", stdout, StringComparison.Ordinal);
        Assert.Contains("  4  DSC_0004.fit          eroare:", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R026_OutWritesTheReportTheCsvFilesAndTheMaps()
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(3, i => new SyntheticDark { Seed = 100 + i }, biases: 2);
        using TempWorkspace outDir = new();
        (int code, string stdout, _) = Cli.Run(s.Root, "--threads", "2", "--out", outDir.Dir);
        Assert.Equal(0, code);
        foreach (string name in new[] { "darkscheck-report.txt", "darkscheck-darks.csv", "darkscheck-biases.csv", "darkscheck-map-dark.png", "darkscheck-map-bias.png", "darkscheck-map-dark-minus-bias.png" })
        {
            Assert.Contains("-> scris: " + Path.Combine(outDir.Dir, name), stdout, StringComparison.Ordinal);
            Assert.True(File.Exists(Path.Combine(outDir.Dir, name)), name);
        }

        string report = File.ReadAllText(Path.Combine(outDir.Dir, "darkscheck-report.txt")).ReplaceLineEndings("\n");
        Assert.Contains("  9. CATE DARK-URI AJUNG\n", report, StringComparison.Ordinal);
        string[] csv = File.ReadAllLines(Path.Combine(outDir.Dir, "darkscheck-darks.csv"));
        Assert.Equal(4, csv.Length);
        Assert.StartsWith("index,file,time,exposure_s,iso,error,skipped,mean_above_black,R_median,", csv[0], StringComparison.Ordinal);
        Assert.EndsWith(",amp_ratio_median,amp_ratio_q25,amp_ratio_q75,edge_left,edge_right,edge_top,edge_bottom,edge_top_left,edge_top_right,edge_bottom_left,edge_bottom_right,excess_light", csv[0], StringComparison.Ordinal);
        Assert.Equal(CsvFields(csv[0]), CsvFields(csv[1]));
        Assert.Equal(PngWriterSignature, File.ReadAllBytes(Path.Combine(outDir.Dir, "darkscheck-map-dark.png")).Take(8));
    }

    private static readonly byte[] PngWriterSignature = [137, 80, 78, 71, 13, 10, 26, 10];

    /// <summary>
    /// CR-033: a library written into the folder of a session's export left that session's biases CSV and two maps
    /// beside its own report, with no word. The files of the set this run does not write are removed, each one named.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R026_AnExportRemovesTheFilesOfTheSetAnEarlierRunLeftAndNamesThem(bool english)
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(3, i => new SyntheticDark { Seed = 100 + i }, biases: 2);
        using SessionFixture library = new SessionFixture().WithDarkSeries(3, i => new SyntheticDark { Seed = 200 + i }, inSubfolder: false);
        using TempWorkspace outDir = new();
        string[] lang = ["--lang", english ? "en" : "ro"];
        Assert.Equal(0, Cli.Run([s.Root, "--threads", "2", "--out", outDir.Dir, .. lang]).Code);
        Assert.Equal(6, Directory.GetFiles(outDir.Dir).Length);
        // the session's report has the biases' row of check 3, which a library's has not
        Assert.Contains("    master bias ", File.ReadAllText(Path.Combine(outDir.Dir, "darkscheck-report.txt")), StringComparison.Ordinal);

        // files that are not of the set, one of them named much like it: never touched
        string notes = Path.Combine(outDir.Dir, "notite.txt"), alike = Path.Combine(outDir.Dir, "darkscheck-report-vechi.txt");
        File.WriteAllText(notes, "ale mele");
        File.WriteAllText(alike, "alt raport");

        (int code, string stdout, _) = Cli.Run([library.Root, "--threads", "2", "--out", outDir.Dir, .. lang]);
        Assert.Equal(0, code);
        string[] kept = ["darkscheck-report.txt", "darkscheck-darks.csv", "darkscheck-map-dark.png"];
        string[] stale = ["darkscheck-biases.csv", "darkscheck-map-bias.png", "darkscheck-map-dark-minus-bias.png"];
        foreach (string name in stale)
        {
            string path = Path.Combine(outDir.Dir, name);
            Assert.Contains(
                english
                    ? $"    -> removed: {path} (left by an earlier run; this run has no such file)\n"
                    : $"    -> sters: {path} (ramas de la o rulare mai veche; rularea asta nu are un asemenea fisier)\n",
                stdout,
                StringComparison.Ordinal);
            Assert.False(File.Exists(path), name);
        }

        Assert.Equal(
            kept.Concat(["notite.txt", "darkscheck-report-vechi.txt"]).Order(StringComparer.Ordinal),
            Directory.GetFiles(outDir.Dir).Select(p => Path.GetFileName(p)!).Order(StringComparer.Ordinal));
        Assert.Equal("ale mele", File.ReadAllText(notes));
        Assert.Equal("alt raport", File.ReadAllText(alike));

        // the removed files are named after the written ones, and the report in the folder is the library's
        Assert.True(
            stdout.LastIndexOf(english ? "-> written: " : "-> scris: ", StringComparison.Ordinal) < stdout.IndexOf(english ? "-> removed: " : "-> sters: ", StringComparison.Ordinal),
            stdout);
        string report = File.ReadAllText(Path.Combine(outDir.Dir, "darkscheck-report.txt"));
        Assert.Contains("    master dark ", report, StringComparison.Ordinal);
        Assert.DoesNotContain("    master bias ", report, StringComparison.Ordinal);

        // the same run again: nothing of an earlier run is left, nothing is said
        (_, string again, _) = Cli.Run([library.Root, "--threads", "2", "--out", outDir.Dir, .. lang]);
        Assert.DoesNotContain(english ? "removed" : "sters", again, StringComparison.Ordinal);
        Assert.DoesNotContain(english ? "earlier run" : "rulare mai veche", again, StringComparison.Ordinal);
    }

    /// <summary>
    /// CR-033: a file of an earlier run that another program holds cannot be removed. The export still succeeds, and
    /// the file is named as one that is not this run's.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R026_AFileOfAnEarlierRunThatCannotBeRemovedIsNamedAndTheExportSucceeds(bool english)
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(3, i => new SyntheticDark { Seed = 100 + i }, biases: 2);
        using SessionFixture library = new SessionFixture().WithDarkSeries(3, i => new SyntheticDark { Seed = 200 + i }, inSubfolder: false);
        using TempWorkspace outDir = new();
        string[] lang = ["--lang", english ? "en" : "ro"];
        Assert.Equal(0, Cli.Run([s.Root, "--threads", "2", "--out", outDir.Dir, .. lang]).Code);
        string held = Path.Combine(outDir.Dir, "darkscheck-biases.csv");

        int code;
        string stdout;
        // open as a spreadsheet holds it: others may read, nobody may delete
        using (FileStream open = new(held, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            (code, stdout, _) = Cli.Run([library.Root, "--threads", "2", "--out", outDir.Dir, .. lang]);
        }

        Assert.Equal(0, code);
        Assert.True(File.Exists(held));
        Assert.Contains(
            english
                ? $"    -> WARNING: {held} is left by an earlier run and could not be removed (it may be open in another program); it is not this run's\n"
                : $"    -> ATENTIE: {held} e ramas de la o rulare mai veche si nu s-a putut sterge (poate e deschis in alt program); nu e al rularii asteia\n",
            stdout,
            StringComparison.Ordinal);
        // the other two were removed, and said so
        Assert.False(File.Exists(Path.Combine(outDir.Dir, "darkscheck-map-bias.png")));
        Assert.Contains((english ? "    -> removed: " : "    -> sters: ") + Path.Combine(outDir.Dir, "darkscheck-map-bias.png"), stdout, StringComparison.Ordinal);
        Assert.DoesNotContain((english ? "    -> removed: " : "    -> sters: ") + held, stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R026_OutInsideTheSessionIsRefused_Exit1()
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(2, i => new SyntheticDark { Seed = 100 + i });
        foreach (string dir in new[] { s.Root, s.DarksDir, Path.Combine(s.Root, "rapoarte") })
        {
            (int code, string stdout, string stderr) = Cli.Run(s.Root, "--threads", "2", "--out", dir);
            Assert.Equal(1, code);
            Assert.Contains("EROARE: --out nu poate fi folderul sesiunii sau unul din el", stderr, StringComparison.Ordinal);
            Assert.False(Directory.Exists(Path.Combine(s.Root, "rapoarte")));
            // refused before the analysis: no report was printed
            Assert.DoesNotContain("=== DARK-URI", stdout, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// CR-019: --out was refused by the spelling of the folder given. A library opened as name\darks is the library
    /// name (R-061), so the folder around the darks is refused too, as it is when name itself is opened.
    /// </summary>
    [Fact]
    public void R026_OutBesideTheDarksOfALibraryKeptAsNameDarksIsRefused_Exit1()
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(2, i => new SyntheticDark { Seed = 100 + i });
        using SessionFixture partner = new SessionFixture().WithDarkSeries(2, i => new SyntheticDark { Seed = 200 + i });
        foreach (string dir in new[] { s.Root, Path.Combine(s.Root, "rapoarte"), s.DarksDir })
        {
            // the darks folder itself is opened: a bare folder of darks named darks
            (int code, string stdout, string stderr) = Cli.Run(s.DarksDir, "--threads", "2", "--out", dir);
            Assert.Equal(1, code);
            Assert.Contains("EROARE: --out nu poate fi folderul sesiunii sau unul din el (", stderr, StringComparison.Ordinal);
            Assert.False(Directory.Exists(Path.Combine(s.Root, "rapoarte")));
            Assert.DoesNotContain("=== DARK-URI", stdout, StringComparison.Ordinal);
        }

        // the refusal names the folder around the darks when the output is beside them
        (_, _, string beside) = Cli.Run(s.DarksDir, "--threads", "2", "--out", Path.Combine(s.Root, "rapoarte"));
        Assert.Contains($"EROARE: --out nu poate fi folderul sesiunii sau unul din el ({s.Root}): acolo nu se scrie nimic", beside, StringComparison.Ordinal);

        // the same for a partner given as name\darks
        (int pc, _, string pe) = Cli.Run(s.Root, "--threads", "2", "--against", partner.DarksDir, "--out", Path.Combine(partner.Root, "rapoarte"));
        Assert.Equal(1, pc);
        Assert.Contains($"EROARE: --out nu poate fi folderul partenerului sau unul din el ({partner.Root})", pe, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Path.Combine(partner.Root, "rapoarte")));

        // and for lights given as name\lights
        using SessionFixture other = new SessionFixture().WithLights(2, i => new SyntheticLight { Seed = 300 + i });
        (int lc, _, string le) = Cli.Run(s.Root, "--threads", "2", "--lights", other.LightsDir, "--out", Path.Combine(other.Root, "rapoarte"));
        Assert.Equal(1, lc);
        Assert.Contains($"EROARE: --out nu poate fi folderul lights-urilor alese sau unul din el ({other.Root})", le, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Path.Combine(other.Root, "rapoarte")));

        // a folder outside all of them is still written
        using TempWorkspace outDir = new();
        (int ok, string written, _) = Cli.Run(s.DarksDir, "--threads", "2", "--out", outDir.Dir);
        Assert.Equal(0, ok);
        Assert.Contains("    -> scris: " + Path.Combine(outDir.Dir, "darkscheck-report.txt"), written, StringComparison.Ordinal);
    }

    /// <summary>CR-019: another name of the session's folder, a junction to it or the \\?\ prefix, is the session's folder.</summary>
    [Fact]
    public void R026_OutThroughAnotherNameOfTheSessionIsRefused_Exit1()
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(2, i => new SyntheticDark { Seed = 100 + i });
        using TempWorkspace ws = new();
        string link = Path.Combine(ws.Dir, "alt-nume");
        FolderIdentityTests.Junction(link, s.Root);
        try
        {
            foreach (string dir in new[] { link, Path.Combine(link, "rapoarte"), @"\\?\" + Path.Combine(s.Root, "rapoarte") })
            {
                (int code, string stdout, string stderr) = Cli.Run(s.Root, "--threads", "2", "--out", dir);
                Assert.Equal(1, code);
                Assert.Contains("EROARE: --out nu poate fi folderul sesiunii sau unul din el (", stderr, StringComparison.Ordinal);
                Assert.False(Directory.Exists(Path.Combine(s.Root, "rapoarte")));
                Assert.DoesNotContain("=== DARK-URI", stdout, StringComparison.Ordinal);
            }

            // the session opened through the link, the output by the folder's own name
            (int back, _, string backErr) = Cli.Run(link, "--threads", "2", "--out", Path.Combine(s.Root, "rapoarte"));
            Assert.Equal(1, back);
            Assert.Contains("EROARE: --out nu poate fi folderul sesiunii sau unul din el (", backErr, StringComparison.Ordinal);
            Assert.False(Directory.Exists(Path.Combine(s.Root, "rapoarte")));
        }
        finally
        {
            // the link alone, never the session it points at
            Directory.Delete(link);
        }

        Assert.Equal(2, Directory.GetFiles(s.DarksDir).Length);

        // the review of the branch: a junction that leads to a folder inside the session, the darks' own included
        string toDarks = Path.Combine(ws.Dir, "spre-darks");
        FolderIdentityTests.Junction(toDarks, s.DarksDir);
        try
        {
            foreach (string dir in new[] { toDarks, Path.Combine(toDarks, "rapoarte") })
            {
                (int code, string stdout, string stderr) = Cli.Run(s.Root, "--threads", "2", "--out", dir);
                Assert.Equal(1, code);
                Assert.Contains("EROARE: --out nu poate fi folderul sesiunii sau unul din el (", stderr, StringComparison.Ordinal);
                Assert.DoesNotContain("=== DARK-URI", stdout, StringComparison.Ordinal);
            }

            // and the library opened through another name of its darks folder: the folder around the darks is kept clear
            (int around, _, string aroundErr) = Cli.Run(toDarks, "--threads", "2", "--out", Path.Combine(s.Root, "rapoarte"));
            Assert.Equal(1, around);
            Assert.Contains("EROARE: --out nu poate fi folderul sesiunii sau unul din el (", aroundErr, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(toDarks);
        }

        Assert.Equal(2, Directory.GetFileSystemEntries(s.DarksDir).Length);
        Assert.False(Directory.Exists(Path.Combine(s.Root, "rapoarte")));
    }

    /// <summary>
    /// The second review of the branch: a link named darks or lights (a library's darks linked into another
    /// folder) stands for the folder around the link, as its name says, and for the folder around the place it
    /// leads to; taking the second in place of the first let the files into the first again.
    /// </summary>
    [Fact]
    public void R026_OutBesideALinkNamedDarksOrLightsIsRefused_Exit1()
    {
        using SessionFixture lib = new SessionFixture().WithDarkSeries(2, i => new SyntheticDark { Seed = 100 + i });
        using SessionFixture s = new SessionFixture().WithDarkSeries(2, i => new SyntheticDark { Seed = 200 + i });
        using SessionFixture other = new SessionFixture().WithLights(2, i => new SyntheticLight { Seed = 300 + i });
        using TempWorkspace y = new();
        using TempWorkspace z = new();
        string linkedDarks = Path.Combine(y.Dir, "darks"), linkedLights = Path.Combine(z.Dir, "lights");
        FolderIdentityTests.Junction(linkedDarks, lib.DarksDir);
        FolderIdentityTests.Junction(linkedLights, other.LightsDir);
        try
        {
            // opened through the link: the folder around the link, and the library around the real darks
            foreach (string dir in new[] { Path.Combine(y.Dir, "rapoarte"), Path.Combine(lib.Root, "rapoarte") })
            {
                (int code, string stdout, string stderr) = Cli.Run(linkedDarks, "--threads", "2", "--out", dir);
                Assert.Equal(1, code);
                Assert.Contains("EROARE: --out nu poate fi folderul sesiunii sau unul din el (", stderr, StringComparison.Ordinal);
                Assert.DoesNotContain("=== DARK-URI", stdout, StringComparison.Ordinal);
            }

            // the same link given as the partner
            foreach (string dir in new[] { Path.Combine(y.Dir, "rapoarte"), Path.Combine(lib.Root, "rapoarte") })
            {
                (int code, _, string stderr) = Cli.Run(s.Root, "--threads", "2", "--against", linkedDarks, "--out", dir);
                Assert.Equal(1, code);
                Assert.Contains("EROARE: --out nu poate fi folderul partenerului sau unul din el (", stderr, StringComparison.Ordinal);
            }

            // and a link named lights given as the lights
            foreach (string dir in new[] { Path.Combine(z.Dir, "rapoarte"), Path.Combine(other.Root, "rapoarte") })
            {
                (int code, _, string stderr) = Cli.Run(s.Root, "--threads", "2", "--lights", linkedLights, "--out", dir);
                Assert.Equal(1, code);
                Assert.Contains("EROARE: --out nu poate fi folderul lights-urilor alese sau unul din el (", stderr, StringComparison.Ordinal);
            }
        }
        finally
        {
            Directory.Delete(linkedDarks);
            Directory.Delete(linkedLights);
        }

        foreach (string folder in new[] { y.Dir, z.Dir, lib.Root, other.Root })
        {
            Assert.False(Directory.Exists(Path.Combine(folder, "rapoarte")));
        }
    }

    /// <summary>
    /// CR-080: the links were followed on the output's side only. A session whose darks\, biases\ or lights\ is
    /// itself a link to a folder elsewhere did not keep that folder clear, so --out into it wrote among the frames.
    /// </summary>
    [Fact]
    public void R026_OutIntoTheFolderASessionsLinkedFramesReallySitInIsRefused_Exit1()
    {
        // the frames live in three folders elsewhere; the session holds only links to them
        using SessionFixture lib = new SessionFixture().WithDarkSeries(2, i => new SyntheticDark { Seed = 100 + i }, biases: 2);
        using SessionFixture other = new SessionFixture().WithLights(2, i => new SyntheticLight { Seed = 300 + i });
        using TempWorkspace s = new();
        using TempWorkspace p = new();
        string darks = Path.Combine(s.Dir, "darks"), biases = Path.Combine(s.Dir, "biases"), lights = Path.Combine(s.Dir, "lights"), partnerDarks = Path.Combine(p.Dir, "darks");
        FolderIdentityTests.Junction(darks, lib.DarksDir);
        FolderIdentityTests.Junction(biases, lib.BiasesDir);
        FolderIdentityTests.Junction(lights, other.LightsDir);
        FolderIdentityTests.Junction(partnerDarks, lib.DarksDir);
        try
        {
            // the real folder of each group, a folder inside it, and the folder around the real darks and lights
            string[] refused =
            [
                lib.DarksDir, Path.Combine(lib.DarksDir, "rapoarte"), Path.Combine(lib.Root, "rapoarte"),
                lib.BiasesDir, Path.Combine(lib.BiasesDir, "rapoarte"),
                other.LightsDir, Path.Combine(other.LightsDir, "rapoarte"), Path.Combine(other.Root, "rapoarte"),
            ];
            foreach (string dir in refused)
            {
                (int code, string stdout, string stderr) = Cli.Run(s.Dir, "--threads", "2", "--out", dir);
                Assert.True(code == 1, "not refused: " + dir);
                Assert.Contains("EROARE: --out nu poate fi folderul sesiunii sau unul din el (", stderr, StringComparison.Ordinal);
                Assert.DoesNotContain("=== DARK-URI", stdout, StringComparison.Ordinal);
            }

            // a partner whose darks\ is a link: the folder its darks really sit in
            using SessionFixture own = new SessionFixture().WithDarkSeries(2, i => new SyntheticDark { Seed = 200 + i });
            foreach (string dir in new[] { lib.DarksDir, Path.Combine(lib.Root, "rapoarte") })
            {
                (int code, _, string stderr) = Cli.Run(own.Root, "--threads", "2", "--against", p.Dir, "--out", dir);
                Assert.True(code == 1, "not refused for the partner: " + dir);
                Assert.Contains("EROARE: --out nu poate fi folderul partenerului sau unul din el (", stderr, StringComparison.Ordinal);
            }

            // a folder that is none of these is written, the linked session read as any other
            using TempWorkspace outDir = new();
            (int ok, string written, _) = Cli.Run(s.Dir, "--threads", "2", "--out", outDir.Dir);
            Assert.Equal(0, ok);
            Assert.Contains("=== DARK-URI: cadre citite 2 din 2", written, StringComparison.Ordinal);
            Assert.Contains("    -> scris: " + Path.Combine(outDir.Dir, "darkscheck-lights.csv"), written, StringComparison.Ordinal);
        }
        finally
        {
            foreach (string link in new[] { darks, biases, lights, partnerDarks })
            {
                Directory.Delete(link);
            }
        }

        // nothing was written among the frames, and no folder was made beside them
        Assert.Equal(2, Directory.GetFileSystemEntries(lib.DarksDir).Length);
        Assert.Equal(2, Directory.GetFileSystemEntries(lib.BiasesDir).Length);
        Assert.Equal(2, Directory.GetFileSystemEntries(other.LightsDir).Length);
        Assert.False(Directory.Exists(Path.Combine(lib.Root, "rapoarte")));
        Assert.False(Directory.Exists(Path.Combine(other.Root, "rapoarte")));
    }

    /// <summary>
    /// The review of CR-080: lines of that fix no test held. The darks linked from a folder of another name (a
    /// library kept under its label), so only the folder itself can refuse; the biases linked from a folder of
    /// their own, which stands for no folder around it; and a chosen folder whose lights\ is a link, refused as
    /// the chosen lights'.
    /// </summary>
    [Fact]
    public void R026_OutIntoALinkedFolderOfAnotherNameIsRefusedForWhoseItIs_Exit1()
    {
        using SessionFixture lib = new SessionFixture().WithDarkSeries(2, i => new SyntheticDark { Seed = 100 + i }, inSubfolder: false);
        using SessionFixture cal = new SessionFixture().WithDarkSeries(2, i => new SyntheticDark { Seed = 400 + i }, biases: 2);
        using SessionFixture other = new SessionFixture().WithLights(2, i => new SyntheticLight { Seed = 300 + i });
        using TempWorkspace s = new();
        using TempWorkspace chosen = new();
        string darks = Path.Combine(s.Dir, "darks"), biases = Path.Combine(s.Dir, "biases"), chosenLights = Path.Combine(chosen.Dir, "lights");
        FolderIdentityTests.Junction(darks, lib.Root);
        FolderIdentityTests.Junction(biases, cal.BiasesDir);
        FolderIdentityTests.Junction(chosenLights, other.LightsDir);
        try
        {
            foreach (string dir in new[] { lib.Root, Path.Combine(lib.Root, "rapoarte"), cal.BiasesDir, Path.Combine(cal.BiasesDir, "rapoarte") })
            {
                (int code, string stdout, string stderr) = Cli.Run(s.Dir, "--threads", "2", "--out", dir);
                Assert.True(code == 1, "not refused: " + dir);
                Assert.Contains("EROARE: --out nu poate fi folderul sesiunii sau unul din el (", stderr, StringComparison.Ordinal);
                Assert.DoesNotContain("=== DARK-URI", stdout, StringComparison.Ordinal);
            }

            // the refusal names the folder the biases really sit in
            (_, _, string biasErr) = Cli.Run(s.Dir, "--threads", "2", "--out", cal.BiasesDir);
            Assert.Contains(Path.DirectorySeparatorChar + "biases): ", biasErr, StringComparison.Ordinal);

            foreach (string dir in new[] { other.LightsDir, Path.Combine(other.LightsDir, "rapoarte"), Path.Combine(other.Root, "rapoarte") })
            {
                (int code, _, string stderr) = Cli.Run(s.Dir, "--threads", "2", "--lights", chosen.Dir, "--out", dir);
                Assert.True(code == 1, "not refused for the chosen lights: " + dir);
                Assert.Contains("EROARE: --out nu poate fi folderul lights-urilor alese sau unul din el (", stderr, StringComparison.Ordinal);
            }
        }
        finally
        {
            foreach (string link in new[] { darks, biases, chosenLights })
            {
                Directory.Delete(link);
            }
        }

        Assert.Equal(2, Directory.GetFileSystemEntries(lib.Root).Length);
        Assert.Equal(2, Directory.GetFileSystemEntries(cal.BiasesDir).Length);
        Assert.Equal(2, Directory.GetFileSystemEntries(other.LightsDir).Length);
        Assert.False(Directory.Exists(Path.Combine(other.Root, "rapoarte")));
    }

    /// <summary>
    /// The review of CR-080: only the folders the run read frames from were followed. A session's own lights\
    /// when the lights are chosen from another folder, its flats\, a biases\ without a frame, and the same
    /// subfolders of the partner and of the chosen lights' folder are theirs all the same: a link among them
    /// keeps the folder it leads to clear.
    /// </summary>
    [Fact]
    public void R026_OutIntoTheFolderALinkedSubfolderLeadsToIsRefusedReadOrNot_Exit1()
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(2, i => new SyntheticDark { Seed = 100 + i });
        using SessionFixture mine = new SessionFixture().WithLights(2, i => new SyntheticLight { Seed = 300 + i });
        using SessionFixture taken = new SessionFixture().WithLights(2, i => new SyntheticLight { Seed = 500 + i });
        using SessionFixture partner = new SessionFixture().WithDarkSeries(2, i => new SyntheticDark { Seed = 200 + i });
        using TempWorkspace flats = new();
        using TempWorkspace noBiases = new();
        using TempWorkspace partnerFlats = new();
        using TempWorkspace takenFlats = new();
        using TempWorkspace gone = new();
        string[] links =
        [
            Path.Combine(s.Root, "lights"), Path.Combine(s.Root, "flats"), Path.Combine(s.Root, "biases"),
            Path.Combine(partner.Root, "flats"), Path.Combine(taken.Root, "flats"), Path.Combine(taken.Root, "biases"),
        ];
        FolderIdentityTests.Junction(links[0], mine.LightsDir);
        FolderIdentityTests.Junction(links[1], flats.Dir);
        FolderIdentityTests.Junction(links[2], noBiases.Dir);
        FolderIdentityTests.Junction(links[3], partnerFlats.Dir);
        FolderIdentityTests.Junction(links[4], takenFlats.Dir);

        // a link that leads nowhere any more, in a subfolder the run does not list: no folder to keep clear, and it stops nothing
        FolderIdentityTests.Junction(links[5], gone.Dir);
        Directory.Delete(gone.Dir);
        try
        {
            // the session's own lights\, not read in this run: the folder it leads to, one inside it, the one around it
            foreach (string dir in new[] { mine.LightsDir, Path.Combine(mine.LightsDir, "rapoarte"), Path.Combine(mine.Root, "rapoarte") })
            {
                (int code, string stdout, string stderr) = Cli.Run(s.Root, "--threads", "2", "--lights", taken.Root, "--out", dir);
                Assert.True(code == 1, "not refused: " + dir);
                Assert.Contains("EROARE: --out nu poate fi folderul sesiunii sau unul din el (", stderr, StringComparison.Ordinal);
                Assert.DoesNotContain("=== DARK-URI", stdout, StringComparison.Ordinal);
            }

            // its flats\, which the program never reads, and a biases\ without a frame
            foreach (string dir in new[] { flats.Dir, Path.Combine(flats.Dir, "rapoarte"), noBiases.Dir })
            {
                (int code, _, string stderr) = Cli.Run(s.Root, "--threads", "2", "--out", dir);
                Assert.True(code == 1, "not refused: " + dir);
                Assert.Contains("EROARE: --out nu poate fi folderul sesiunii sau unul din el (", stderr, StringComparison.Ordinal);
            }

            // the same subfolders of the partner and of the chosen lights' folder
            (int forPartner, _, string partnerErr) = Cli.Run(s.Root, "--threads", "2", "--against", partner.Root, "--out", partnerFlats.Dir);
            Assert.Equal(1, forPartner);
            Assert.Contains("EROARE: --out nu poate fi folderul partenerului sau unul din el (", partnerErr, StringComparison.Ordinal);
            (int forTaken, _, string takenErr) = Cli.Run(s.Root, "--threads", "2", "--lights", taken.Root, "--out", takenFlats.Dir);
            Assert.Equal(1, forTaken);
            Assert.Contains("EROARE: --out nu poate fi folderul lights-urilor alese sau unul din el (", takenErr, StringComparison.Ordinal);

            // a folder that is none of these is written, with all the links in place
            using TempWorkspace outDir = new();
            (int ok, string written, _) = Cli.Run(s.Root, "--threads", "2", "--against", partner.Root, "--lights", taken.Root, "--out", outDir.Dir);
            Assert.Equal(0, ok);
            Assert.Contains("=== DARK-URI: cadre citite 2 din 2", written, StringComparison.Ordinal);
            Assert.Contains("    -> scris: " + Path.Combine(outDir.Dir, "darkscheck-report.txt"), written, StringComparison.Ordinal);
        }
        finally
        {
            foreach (string link in links)
            {
                Directory.Delete(link);
            }
        }

        Assert.Equal(2, Directory.GetFileSystemEntries(mine.LightsDir).Length);
        Assert.False(Directory.Exists(Path.Combine(mine.Root, "rapoarte")));
        foreach (string folder in new[] { flats.Dir, noBiases.Dir, partnerFlats.Dir, takenFlats.Dir })
        {
            Assert.Empty(Directory.GetFileSystemEntries(folder));
        }
    }

    [Fact]
    public void R026_TheBiasesCsvHasOneRowPerBiasAndTheRawColumns()
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(2, i => new SyntheticDark { Seed = 100 + i }, biases: 3);
        using TempWorkspace outDir = new();
        Cli.Run(s.Root, "--threads", "2", "--out", outDir.Dir);
        string[] csv = File.ReadAllLines(Path.Combine(outDir.Dir, "darkscheck-biases.csv"));
        Assert.Equal(4, csv.Length);
        Assert.StartsWith("index,file,time,exposure_s,iso,error,skipped,R_median,R_sigma,R_mean,R_p999,R_saturated,R_low,R_min,R_max,G1_median", csv[0], StringComparison.Ordinal);
        Assert.All(csv.Skip(1), row => Assert.Equal(CsvFields(csv[0]), CsvFields(row)));
    }

    /// <summary>
    /// CR-034: frames that do not say their colour order had their positions named `CFA[0,1]`, and the comma in the
    /// name gave each header more fields than its rows: 80 more in the darks' CSV, 32 in the biases', 12 in the lights'.
    /// </summary>
    [Fact]
    public void R026_TheCsvHeadersHaveAsManyFieldsAsTheirRowsWithoutAColourOrder()
    {
        using SessionFixture s = new SessionFixture()
            .WithDarkSeries(3, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticLight.Lattice, Bayer = null }, biases: 2, bias: i => new SyntheticDark { Seed = 500 + i, Noise = 2, Bayer = null })
            .WithLights(2, i => new SyntheticLight { Seed = 300 + i, Hot = SyntheticLight.Lattice, Bayer = null });
        using TempWorkspace outDir = new();
        (int code, string stdout, _) = Cli.Run(s.Root, "--threads", "2", "--out", outDir.Dir);
        Assert.Equal(0, code);
        Assert.Contains("ordinea filtrelor de culoare necunoscuta", stdout, StringComparison.Ordinal);
        Assert.DoesNotContain("CFA", stdout, StringComparison.Ordinal);

        (string Name, int Rows, string Column)[] files = [("darkscheck-darks.csv", 3, ",P1_median,"), ("darkscheck-biases.csv", 2, ",P1_median,"), ("darkscheck-lights.csv", 2, ",P1_sky_median,")];
        foreach ((string name, int rows, string column) in files)
        {
            string[] csv = File.ReadAllLines(Path.Combine(outDir.Dir, name));
            Assert.Equal(rows + 1, csv.Length);
            Assert.Contains(column, csv[0], StringComparison.Ordinal);
            Assert.Contains(",P4_", csv[0], StringComparison.Ordinal);
            Assert.DoesNotContain("CFA", csv[0], StringComparison.Ordinal);
            Assert.DoesNotContain("[", csv[0], StringComparison.Ordinal);
            // no name of the header holds a comma: it splits as plainly as it reads
            Assert.Equal(csv[0].Split(',').Length, CsvFields(csv[0]));
            Assert.All(csv.Skip(1), row => Assert.Equal(CsvFields(csv[0]), CsvFields(row)));
        }
    }

    /// <summary>Fields of a CSV row, a quoted field (an error text with commas) counting as one.</summary>
    private static int CsvFields(string row)
    {
        int n = 1;
        bool quoted = false;
        foreach (char c in row)
        {
            if (c == '"')
            {
                quoted = !quoted;
            }
            else if (c == ',' && !quoted)
            {
                n++;
            }
        }

        return n;
    }

    [Fact]
    public void R026_SkippedAndFailedFramesFillTheirCsvRowsAndTinyFramesGetNoMap()
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(4, i => new SyntheticDark { Seed = 100 + i }, biases: 2);
        File.WriteAllBytes(Path.Combine(s.DarksDir, "DSC_0005.fit"), new byte[100]);
        using TempWorkspace outDir = new();
        (int code, _, _) = Cli.Run(s.Root, "--threads", "2", "--max-frames", "2", "--out", outDir.Dir);
        Assert.Equal(1, code);
        string[] csv = File.ReadAllLines(Path.Combine(outDir.Dir, "darkscheck-darks.csv"));
        int columns = CsvFields(csv[0]);
        Assert.All(csv.Skip(1), row => Assert.Equal(columns, CsvFields(row)));
        Assert.Contains(csv.Skip(1), row => row.Contains(",\"\",\"sarit (peste 2 cadre", StringComparison.Ordinal));

        using SessionFixture tiny = new SessionFixture().WithDarkSeries(3, i => new SyntheticDark { Seed = 100 + i, Width = 24, Height = 16 });
        using TempWorkspace outTiny = new();
        (int code2, string stdout, _) = Cli.Run(tiny.Root, "--threads", "2", "--out", outTiny.Dir);
        Assert.Equal(0, code2);
        Assert.DoesNotContain("map-dark.png", stdout, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(outTiny.Dir, "*.png"));
    }

    [Fact]
    public void R027_SkippedFramesPrintTheirReasonWithoutErrorAndTheRunExits0()
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(5, i => new SyntheticDark { Seed = 100 + i });
        (int code, string stdout, _) = Cli.Run(s.Root, "--threads", "2", "--max-frames", "2");
        Assert.Equal(0, code);
        Assert.Contains("=== DARK-URI: cadre citite 2 din 5", stdout, StringComparison.Ordinal);
        Assert.Contains("  2  DSC_0002.fit          sarit (peste 2 cadre se citesc doar 2, raspandite egal)", stdout, StringComparison.Ordinal);
        Assert.DoesNotContain("eroare:", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R020_AStrayFirstFramePrintsItsReasonAndTheSeriesIsAnalysed_Exit1()
    {
        // CR-012: the test frame of 1 s listed first is the one left out, not the six darks after it
        using SessionFixture s = new SessionFixture().WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i });
        File.WriteAllBytes(Path.Combine(s.DarksDir, "DSC_0000.fit"), new SyntheticDark { Seed = 9 }.Build(SessionFixture.FirstStart.AddSeconds(-60), 1, 400));
        (int code, string stdout, _) = Cli.Run(s.Root, "--threads", "2");
        Assert.Equal(1, code);
        Assert.Contains("=== DARK-URI: cadre citite 6 din 7", stdout, StringComparison.Ordinal);
        Assert.Contains("eroare: alte setari decat majoritatea cadrelor: ISO 400, 1 s", stdout, StringComparison.Ordinal);
        Assert.DoesNotContain("setari diferite de primul cadru", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R020_AFrameWithAnotherWhitePrintsItsReasonAndTheOthersAreAnalysed_Exit1()
    {
        // CR-016: an 8-bit file among 16-bit ones of the same size and settings is left out, not measured on their scale
        using SessionFixture s = new SessionFixture().WithDarkSeries(4, i => new SyntheticDark { Seed = 100 + i });
        string[] cards = [.. SessionFixture.Cards(SessionFixture.FirstStart.AddSeconds(480), 120, 400), .. FitsTestData.BayerCards("RGGB")];
        File.WriteAllBytes(Path.Combine(s.DarksDir, "DSC_0005.fit"), FitsTestData.BuildFits(256, 192, (x, y) => 100 + ((x + y) % 3), bitpix: 8, extraCards: cards));
        (int code, string stdout, _) = Cli.Run(s.Root, "--threads", "2");
        Assert.Equal(1, code);
        Assert.Contains("=== DARK-URI: cadre citite 4 din 5", stdout, StringComparison.Ordinal);
        Assert.Contains("eroare: alb diferit: 255 fata de 65535", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R126_TheConsoleWarnsWhenTheNamesAreNotInTheOrderTheFramesWereTaken_Exit0()
    {
        // CR-013: six darks, the last two by name taken first; the line follows the darks' interval and the run exits 0
        using SessionFixture s = new SessionFixture().WithDarkSeries(4, i => new SyntheticDark { Seed = 100 + i });
        File.WriteAllBytes(Path.Combine(s.DarksDir, "DSC_9998.fit"), new SyntheticDark { Seed = 198 }.Build(SessionFixture.FirstStart.AddSeconds(-240), 120, 400));
        File.WriteAllBytes(Path.Combine(s.DarksDir, "DSC_9999.fit"), new SyntheticDark { Seed = 199 }.Build(SessionFixture.FirstStart.AddSeconds(-120), 120, 400));
        (int code, string stdout, _) = Cli.Run(s.Root, "--threads", "2");
        Assert.Equal(0, code);
        Assert.Contains(
            "    ATENTIE            : numele fisierelor din darks nu sunt in ordinea in care au fost facute cadrele: DSC_0004.fit e trecut inaintea lui DSC_9998.fit, dar a fost facut dupa el. Pauzele,",
            stdout, StringComparison.Ordinal);
        Assert.Contains("=== DARK-URI: cadre citite 6 din 6", stdout, StringComparison.Ordinal);

        // the same darks named in the order they were taken: no such line
        using SessionFixture ok = new SessionFixture().WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i });
        (int okCode, string okOut, _) = Cli.Run(ok.Root, "--threads", "2");
        Assert.Equal(0, okCode);
        Assert.DoesNotContain("numele fisierelor", okOut, StringComparison.Ordinal);
    }

    [Fact]
    public void R041_UnusableBiasesPrintTheirAttentionLine_Exit1()
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(3, i => new SyntheticDark { Seed = 100 + i }, biases: 2, bias: i => new SyntheticDark { Seed = 500 + i, Width = 128, Height = 96 });
        (int code, string stdout, _) = Cli.Run(s.Root, "--threads", "2");
        Assert.Equal(1, code);
        Assert.Contains("ATENTIE            : bias-urile nu s-au putut folosi: bias-urile au 128 x 96 px, dark-urile 256 x 192", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R025_WhenNoDarkDecodesTheErrorNamesTheFiles_Exit1()
    {
        using TempWorkspace ws = new();
        File.WriteAllBytes(ws.PathTo("DSC_0001.fit"), new byte[100]);
        File.WriteAllBytes(ws.PathTo("DSC_0002.fit"), new byte[100]);
        (int code, _, string stderr) = Cli.Run(ws.Dir, "--threads", "2");
        Assert.Equal(1, code);
        Assert.Contains("EROARE: niciun dark nu s-a putut citi: DSC_0001.fit: FITS", stderr, StringComparison.Ordinal);
        Assert.Contains("DSC_0002.fit: FITS", stderr, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--threads", "0")]
    [InlineData("--max-frames", "0")]
    [InlineData("--out", "")]
    public void R004_ABadOptionValueNamesTheOption_Exit1(string option, string value)
    {
        (int code, _, string stderr) = Cli.Run("folder", option, value);
        Assert.Equal(1, code);
        Assert.Contains(option, stderr, StringComparison.Ordinal);
    }

    [Fact]
    public void R005_NumbersUseTheDotWhateverTheCulture()
    {
        using SessionFixture s = new SessionFixture().WithDarks(1, exposure: 0.5);
        (_, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Contains("0.5 s la ISO 400", stdout, StringComparison.Ordinal);
        Assert.DoesNotContain("0,5", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R006_IntervalLineGivesSpanCadenceAndPauses()
    {
        using SessionFixture s = new SessionFixture().WithDarks(3, exposure: 119.2, cadence: 120);
        File.WriteAllBytes(Path.Combine(s.DarksDir, "DSC_0004.fit"), SessionFixture.Frame(SessionFixture.FirstStart.AddSeconds(600), 119.2, 400));
        (_, string stdout, _) = Cli.Run(s.Root, "--inventory");
        // Starts at 0, 120, 240 and 600 s; the last ends at 719.2 s (11 whole minutes); the pause before frame 4 is 600 - 359.2 = 241 s.
        Assert.Contains("interval darks     : 2026-08-13 00:48:53 -> 2026-08-13 01:00:52 (11 min); 4 cadre, cate unul la 120.0 s; 1 pauza peste 5 s (241 s inainte de cadrul 4)", stdout, StringComparison.Ordinal);
        Assert.Contains("  4  DSC_0004.fit          00:58:53     119.2    400   241 s", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R006_BackToBackDarksHaveNoLongPause()
    {
        using SessionFixture s = new SessionFixture().WithDarks(3, lights: 2, lightsCadence: 150);
        (_, string stdout, _) = Cli.Run(s.Root, "--inventory");
        // Three darks of 119.2 s started 120 s apart span 359.2 s: 5 whole minutes.
        Assert.Contains("interval darks     : 2026-08-13 00:48:53 -> 2026-08-13 00:54:52 (5 min); 3 cadre, cate unul la 120.0 s; fara pauze peste 5 s", stdout, StringComparison.Ordinal);
        Assert.Contains("interval lights    : 2026-08-12 23:43:53 -> 2026-08-12 23:48:22 (4 min); 2 cadre, cate unul la 150.0 s; 1 pauza peste 5 s (31 s inainte de cadrul 2)", stdout, StringComparison.Ordinal);
    }

    /// <summary>EXIF times have a 1 s granularity: a 120.2 s dark started 120 s after the previous one has no pause, not a negative one.</summary>
    [Fact]
    public void R006_APauseBelowZeroFromTheTimeGranularityIsZero()
    {
        using SessionFixture s = new SessionFixture().WithDarks(2, exposure: 120.2, cadence: 120);
        (_, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Contains("  2  DSC_0002.fit          00:50:53     120.2    400     0 s", stdout, StringComparison.Ordinal);
        Assert.DoesNotContain("-0 s", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R006_SeveralLongPausesNameTheLongestOne()
    {
        using SessionFixture s = new SessionFixture().WithDarks(2, exposure: 119.2, cadence: 120);
        File.WriteAllBytes(Path.Combine(s.DarksDir, "DSC_0003.fit"), SessionFixture.Frame(SessionFixture.FirstStart.AddSeconds(300), 119.2, 400));
        File.WriteAllBytes(Path.Combine(s.DarksDir, "DSC_0004.fit"), SessionFixture.Frame(SessionFixture.FirstStart.AddSeconds(600), 119.2, 400));
        (_, string stdout, _) = Cli.Run(s.Root, "--inventory");
        // Starts at 0, 120, 300 and 600 s (median interval 180 s); pauses 0.8 s, 300 - 239.2 = 61 s, 600 - 419.2 = 181 s.
        Assert.Contains("4 cadre, cate unul la 180.0 s; 2 pauze peste 5 s (cea mai lunga 181 s inainte de cadrul 4)", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R006_FramesWithoutATimeOrAnExposureLeaveTheIntervalUnknown()
    {
        using TempWorkspace ws = new();
        File.WriteAllBytes(ws.PathTo("DSC_0001.fit"), SessionFixture.Frame(SessionFixture.FirstStart, null, 400));
        File.WriteAllBytes(ws.PathTo("DSC_0002.fit"), SessionFixture.Frame(null, 119.2, 400));
        (_, string stdout, _) = Cli.Run(ws.Dir, "--inventory");
        Assert.Contains("interval darks     : necunoscut (cadrele nu au ora sau expunerea)", stdout, StringComparison.Ordinal);
        Assert.Contains("  1  DSC_0001.fit          00:48:53         -    400       -", stdout, StringComparison.Ordinal);
        Assert.Contains("  2  DSC_0002.fit          -            119.2    400       -", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R007_WithoutExposuresOrIsoTheMatchIsUnmeasured()
    {
        using SessionFixture s = new SessionFixture().WithDarks(2, lights: 1);
        File.WriteAllBytes(Path.Combine(s.LightsDir, "light_0002.fit"), SessionFixture.Frame(SessionFixture.FirstStart, 119.2, null));
        File.Delete(Path.Combine(s.LightsDir, "light_0001.fit"));
        (_, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Contains("expunere lights    : 119.2 s (toate cadrele)", stdout, StringComparison.Ordinal);
        Assert.Contains("potrivire          : NEMASURAT: cadrele nu spun expunerea sau ISO-ul", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R007_AGroupOfUnreadableFramesHasUnknownSettingsAndTheCountIsPlural()
    {
        using SessionFixture s = new SessionFixture().WithDarks(1);
        File.WriteAllBytes(Path.Combine(s.DarksDir, "DSC_0002.fit"), new byte[100]);
        File.WriteAllBytes(Path.Combine(s.DarksDir, "DSC_0003.fit"), new byte[100]);
        (int code, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Equal(1, code);
        Assert.Contains("ATENTIE            : 2 cadre nu s-au putut citi (vezi tabelele)", stdout, StringComparison.Ordinal);
        Directory.CreateDirectory(s.BiasesDir);
        File.WriteAllBytes(Path.Combine(s.BiasesDir, "bias_0001.fit"), new byte[100]);
        (_, stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Contains("expunere biases    : necunoscuta", stdout, StringComparison.Ordinal);
        Assert.Contains("bias               : NEMASURAT: cadrele nu spun expunerea", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R007_DarksThatMatchTheLightsAreOk()
    {
        using SessionFixture s = new SessionFixture().WithDarks(2, lights: 2, biases: 1);
        (_, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Contains("potrivire          : OK: dark-urile au aceeasi expunere (119.2 s) si acelasi ISO (400) ca lights-urile", stdout, StringComparison.Ordinal);
        Assert.Contains("bias               : OK: 0.0002 s, destul de scurt pentru un bias", stdout, StringComparison.Ordinal);
    }

    /// <summary>
    /// CR-026: darks of 120.2 s against lights of 119.2 s are one setting (within 2 %), and the OK line said "the
    /// same exposure (120.2 s)" two rows under a lights exposure of 119.2 s. Exposures that print differently are
    /// both named; those that print the same keep the one figure.
    /// </summary>
    [Fact]
    public void R007_ExposuresWithinTwoPercentAreBothNamed()
    {
        using SessionFixture s = new SessionFixture().WithDarks(2, exposure: 120.2, lights: 2, lightsExposure: 119.2);
        (_, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Contains("potrivire          : OK: dark-urile au aproape aceeasi expunere ca lights-urile (120.2 s fata de 119.2 s; pana la 2 % diferenta conteaza ca aceeasi) si acelasi ISO (400)\n", stdout, StringComparison.Ordinal);
        (_, string english, _) = Cli.Run(s.Root, "--inventory", "--lang", "en");
        Assert.Contains("match              : OK: the darks have almost the same exposure as the lights (120.2 s against 119.2 s; up to 2 % apart counts as the same) and the same ISO (400)\n", english, StringComparison.Ordinal);

        using SessionFixture printedAlike = new SessionFixture().WithDarks(2, exposure: 120.04, lights: 2, lightsExposure: 119.96);
        (_, stdout, _) = Cli.Run(printedAlike.Root, "--inventory");
        Assert.Contains("potrivire          : OK: dark-urile au aceeasi expunere (120.0 s) si acelasi ISO (400) ca lights-urile", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R007_DarksAtAnotherIsoOrExposureAreAWarning()
    {
        using SessionFixture s = new SessionFixture().WithDarks(2, exposure: 120.2, iso: 1600, lights: 2, lightsExposure: 119.2, lightsIso: 400);
        (int code, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Equal(0, code);
        Assert.Contains("potrivire          : ATENTIE: dark-urile (120.2 s, ISO 1600) nu au setarile lights-urilor (119.2 s, ISO 400)", stdout, StringComparison.Ordinal);
    }

    /// <summary>
    /// CR-009: with frames that say the exposure and no ISO (a capture program that writes GAIN), darks of 300 s
    /// against lights of 120 s read UNMEASURED though the two exposures stood two rows above. A setting known on
    /// both sides that differs is a WARNING, whatever the other setting says.
    /// </summary>
    [Fact]
    public void R007_ASettingKnownToDifferIsAWarningEvenWhenTheOtherIsNotGiven()
    {
        static void Write(string dir, string name, double? exposure, double? iso) =>
            File.WriteAllBytes(Path.Combine(dir, name), SessionFixture.Frame(SessionFixture.FirstStart, exposure, iso));

        // the exposures differ, no frame gives an ISO
        using SessionFixture noIso = new SessionFixture().WithDarks(1, lights: 1);
        Write(noIso.DarksDir, "DSC_0001.fit", 300, null);
        Write(noIso.LightsDir, "light_0001.fit", 120, null);
        (int code, string stdout, _) = Cli.Run(noIso.Root, "--inventory");
        Assert.Equal(0, code);
        Assert.Contains("potrivire          : ATENTIE: dark-urile (300.0 s) nu au expunerea lights-urilor (120.0 s); cadrele nu spun ISO-ul", stdout, StringComparison.Ordinal);
        (_, string english, _) = Cli.Run(noIso.Root, "--inventory", "--lang", "en");
        Assert.Contains("match              : WARNING: the darks (300.0 s) do not have the lights' exposure (120.0 s); the frames do not state the ISO", english, StringComparison.Ordinal);

        // the same when only the lights lack the ISO
        Write(noIso.DarksDir, "DSC_0001.fit", 300, 400);
        (_, stdout, _) = Cli.Run(noIso.Root, "--inventory");
        Assert.Contains("potrivire          : ATENTIE: dark-urile (300.0 s) nu au expunerea lights-urilor (120.0 s); cadrele nu spun ISO-ul", stdout, StringComparison.Ordinal);

        // the ISOs differ, no frame gives an exposure
        using SessionFixture noExposure = new SessionFixture().WithDarks(1, lights: 1);
        Write(noExposure.DarksDir, "DSC_0001.fit", null, 1600);
        Write(noExposure.LightsDir, "light_0001.fit", null, 400);
        (_, stdout, _) = Cli.Run(noExposure.Root, "--inventory");
        Assert.Contains("potrivire          : ATENTIE: dark-urile (ISO 1600) nu au ISO-ul lights-urilor (400); cadrele nu spun expunerea", stdout, StringComparison.Ordinal);
        (_, english, _) = Cli.Run(noExposure.Root, "--inventory", "--lang", "en");
        Assert.Contains("match              : WARNING: the darks (ISO 1600) do not have the lights' ISO (400); the frames do not state the exposure", english, StringComparison.Ordinal);

        // what is known matches and the rest is not given: still unmeasured
        Write(noExposure.LightsDir, "light_0001.fit", null, 1600);
        (_, stdout, _) = Cli.Run(noExposure.Root, "--inventory");
        Assert.Contains("potrivire          : NEMASURAT: cadrele nu spun expunerea sau ISO-ul", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R007_WithoutLightsTheMatchIsUnmeasuredAndTheBiasAbsent()
    {
        using SessionFixture s = new SessionFixture().WithDarks(2);
        (_, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Contains("potrivire          : NEMASURAT: nu exista lights", stdout, StringComparison.Ordinal);
        Assert.Contains("bias               : (lipsa)", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R007_ABiasLongerThanASecondIsAWarning()
    {
        using SessionFixture s = new SessionFixture().WithDarks(1, biases: 2, biasExposure: 2);
        (_, string stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Contains("bias               : ATENTIE: 2.0 s e prea lung pentru un bias (cel mult 1 s)", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void R007_AGroupWithMixedExposuresSaysSo()
    {
        using SessionFixture s = new SessionFixture().WithDarks(3);
        File.WriteAllBytes(Path.Combine(s.DarksDir, "DSC_0004.fit"), SessionFixture.Frame(SessionFixture.FirstStart.AddSeconds(360), 60, 400));
        (_, string stdout, _) = Cli.Run(s.Root, "--inventory");
        // one frame apart is "the other one" (R-096, CR-028: this test pinned "celelalte au" for one frame until 2026-11-26)
        Assert.Contains("expunere darks     : 119.2 s la ISO 400 (3 din 4 cadre; celalalt are alta expunere sau alt ISO)", stdout, StringComparison.Ordinal);
        (_, string english, _) = Cli.Run(s.Root, "--inventory", "--lang", "en");
        Assert.Contains("(3 of 4 frames; the other one has another exposure or ISO)", english, StringComparison.Ordinal);

        // two frames apart are "the others"
        File.WriteAllBytes(Path.Combine(s.DarksDir, "DSC_0005.fit"), SessionFixture.Frame(SessionFixture.FirstStart.AddSeconds(480), 60, 400));
        (_, stdout, _) = Cli.Run(s.Root, "--inventory");
        Assert.Contains("expunere darks     : 119.2 s la ISO 400 (3 din 5 cadre; celelalte au alta expunere sau alt ISO)", stdout, StringComparison.Ordinal);
        (_, english, _) = Cli.Run(s.Root, "--inventory", "--lang", "en");
        Assert.Contains("(3 of 5 frames; the others have another exposure or ISO)", english, StringComparison.Ordinal);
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
