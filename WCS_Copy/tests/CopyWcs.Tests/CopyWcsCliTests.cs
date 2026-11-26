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

using System.Text;

namespace CopyWcs.Tests;

public class CopyWcsCliTests
{
    private static (int ExitCode, string Stdout, string Stderr) Run(params string[] args)
    {
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var code = CopyWcsCli.Run(args, stdout, stderr);
        return (code, stdout.ToString(), stderr.ToString());
    }

    [Fact]
    public void R012_Run_SuccessfulInPlaceCopy_UpdatesDestReturnsZeroPreservesPixelData()
    {
        using var ws = new TempWorkspace();
        var data = FitsTestData.DeterministicData(400);
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards(), data));
        var destPath = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(), data));

        var result = Run(sourcePath, destPath);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("", result.Stderr);

        var rewritten = FitsHeader.ReadPrimary(destPath);
        Assert.True(rewritten.Contains("CTYPE1"));
        Assert.True(rewritten.Contains("CRVAL1"));

        var bytes = File.ReadAllBytes(destPath);
        Assert.Equal(data, bytes[^data.Length..]);
    }

    [Fact]
    public void R012_Run_SuccessfulCopyViaOutputOption_WritesNewFileLeavesOriginalDestUntouched()
    {
        using var ws = new TempWorkspace();
        var data = FitsTestData.DeterministicData(400);
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards(), data));
        var destBytesOriginal = FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(), data);
        var destPath = ws.WriteFile("dest.fit", destBytesOriginal);
        var outputPath = ws.FilePath("out.fit");

        var result = Run(sourcePath, destPath, "-o", outputPath);

        Assert.Equal(0, result.ExitCode);
        Assert.True(File.Exists(outputPath));
        Assert.Equal(destBytesOriginal, File.ReadAllBytes(destPath));

        var written = FitsHeader.ReadPrimary(outputPath);
        Assert.True(written.Contains("CTYPE1"));
    }

    [Fact]
    public void R010_Run_CopiedCards_AreByteIdenticalToSourceNotJustValueEqual()
    {
        using var ws = new TempWorkspace();
        var data = FitsTestData.DeterministicData(100);
        var sourceCards = FitsTestData.PlateSolvedCards();
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(sourceCards, data));
        var destPath = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(), data));

        Run(sourcePath, destPath);

        var expectedCtype1Card = sourceCards.Single(c => c.StartsWith("CTYPE1"));
        var rewritten = FitsHeader.ReadPrimary(destPath);
        Assert.Equal(expectedCtype1Card, rewritten.GetCard("CTYPE1"));
    }

    /// <summary>
    /// The header is read and written byte for byte: a byte above 0x7F in a copied card, which a
    /// valid header never holds, reaches the destination as it is, the rest of the card verbatim
    /// (ADR 0010; until then the ASCII reader and writer turned 0xC5 into <c>?</c>).
    /// </summary>
    [Fact]
    public void R010_Run_AByteAboveAsciiInACopiedCard_IsCopiedAsItIs()
    {
        using var ws = new TempWorkspace();
        var data = FitsTestData.DeterministicData(100);
        var sourceCards = FitsTestData.PlateSolvedCards();
        var obj = sourceCards.FindIndex(c => c.StartsWith("OBJECT", StringComparison.Ordinal));
        sourceCards[obj] = FitsTestData.Card("OBJECT", "'M42'", "Orion #");
        var source = FitsTestData.MinimalFitsFile(sourceCards, data);
        // The marker's byte becomes 0xC5 (A-ring in Latin-1), which no ASCII string holds.
        WithByte(source, "Orion #", 0xC5);
        var sourcePath = ws.WriteFile("source.fit", source);
        var destPath = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(), data));

        Assert.Equal(0, Run(sourcePath, destPath).ExitCode);

        var written = Encoding.Latin1.GetString(File.ReadAllBytes(destPath));
        Assert.Contains(FitsTestData.Card("OBJECT", "'M42'", "Orion " + (char)0xC5), written, StringComparison.Ordinal);
        // No question mark in the header; the data area holds the byte 0x3F by construction.
        Assert.DoesNotContain('?', written[..^data.Length]);
    }

    /// <summary>
    /// The whole header is rewritten, so a card of the destination the copy never touches goes
    /// through the reader and the writer too: a byte above 0x7F in it stays as it is (ADR 0010).
    /// </summary>
    [Fact]
    public void R010_Run_AByteAboveAsciiInADestinationCardNotCopied_StaysAsItIs()
    {
        using var ws = new TempWorkspace();
        var data = FitsTestData.DeterministicData(100);
        var destCards = FitsTestData.ProcessedCards();
        destCards.Add(FitsTestData.Pad("COMMENT Stacked in Ume#"));
        var dest = FitsTestData.MinimalFitsFile(destCards, data);
        WithByte(dest, "Ume#", 0xC5);
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards(), data));
        var destPath = ws.WriteFile("dest.fit", dest);

        Assert.Equal(0, Run(sourcePath, destPath).ExitCode);

        var written = Encoding.Latin1.GetString(File.ReadAllBytes(destPath));
        Assert.Contains(FitsTestData.Pad("COMMENT Stacked in Ume" + (char)0xC5), written, StringComparison.Ordinal);
        // No question mark in the header; the data area holds the byte 0x3F by construction.
        Assert.DoesNotContain('?', written[..^data.Length]);
    }

    /// <summary>
    /// A destination card whose keyword field is <c>OBJECT</c> followed by two bytes 0xA0 is not
    /// the <c>OBJECT</c> card: the copy appends the source's and leaves it as it was, bytes
    /// included (the review of 2026-10-31: Latin-1 reads 0xA0 as a no-break space, which
    /// <c>string.Trim()</c> would strip from the keyword).
    /// </summary>
    [Fact]
    public void R010_Run_ADestinationKeywordPaddedWithTheByte0xA0_IsNotReplaced()
    {
        using var ws = new TempWorkspace();
        var data = FitsTestData.DeterministicData(100);
        var destCards = FitsTestData.ProcessedCards();
        destCards.RemoveAll(c => c.StartsWith("OBJECT", StringComparison.Ordinal));
        destCards.Add(FitsTestData.Pad("OBJECT##= 'M43'"));
        var dest = FitsTestData.MinimalFitsFile(destCards, data);
        WithByte(dest, "OBJECT#", 0xA0);
        WithByte(dest, "OBJECT" + (char)0xA0 + "#", 0xA0);
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards(), data));
        var destPath = ws.WriteFile("dest.fit", dest);

        Assert.Equal(0, Run(sourcePath, destPath).ExitCode);

        var written = Encoding.Latin1.GetString(File.ReadAllBytes(destPath));
        Assert.Contains(FitsTestData.Pad("OBJECT" + (char)0xA0 + (char)0xA0 + "= 'M43'"), written, StringComparison.Ordinal);
        Assert.Contains(FitsTestData.Card("OBJECT", "'M42'"), written, StringComparison.Ordinal);
    }

    /// <summary>
    /// The HISTORY card is ASCII whatever the source's name holds: a source named with a letter
    /// with a diacritic (a with breve, by its code point so this file stays ASCII) is named in
    /// the card with the base letter (ADR 0010).
    /// </summary>
    [Fact]
    public void R011_Run_ASourceNamedWithADiacritic_WritesTheBaseLetterInHistory()
    {
        using var ws = new TempWorkspace();
        var data = FitsTestData.DeterministicData(100);
        var sourcePath = ws.WriteFile("Nebul" + (char)0x0103 + ".fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards(), data));
        var destPath = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(), data));

        Assert.Equal(0, Run(sourcePath, destPath).ExitCode);

        var written = File.ReadAllBytes(destPath);
        Assert.Contains("HISTORY WCS copied from Nebula.fit".PadRight(80), Encoding.Latin1.GetString(written), StringComparison.Ordinal);
        // Over the whole file: its data is the 100 bytes 0 to 99, all below 0x80.
        Assert.DoesNotContain(written, b => b > 0x7F);
    }

    /// <summary>
    /// A source named with the character 0x7F, which Windows allows in a file name, is named in
    /// the HISTORY card with a <c>?</c> there: a header holds the bytes 0x20 to 0x7E only (R-011,
    /// ADR 0034; CR-022 of the review of 2026-11-16: the byte 0x7F reached the card).
    /// </summary>
    [Fact]
    public void R011_Run_ASourceNamedWith0x7F_WritesAQuestionMarkInHistory()
    {
        using var ws = new TempWorkspace();
        var sourcePath = ws.WriteFile("Veil" + (char)0x7F + "1.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards()));
        var destPath = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards()));

        Assert.Equal(0, Run(sourcePath, destPath).ExitCode);

        var header = Encoding.Latin1.GetString(File.ReadAllBytes(destPath));
        Assert.Contains("HISTORY WCS copied from Veil?1.fit".PadRight(80), header, StringComparison.Ordinal);
        Assert.DoesNotContain('\u007F', header);
    }

    /// <summary>Puts a byte into a file's bytes where a marker's last character is: the one way a test file gets a byte above 0x7F.</summary>
    /// <param name="file">The file's bytes, changed in place.</param>
    /// <param name="marker">An ASCII text the file holds once, whose last character is replaced.</param>
    /// <param name="value">The byte to put there.</param>
    private static void WithByte(byte[] file, string marker, byte value)
    {
        var at = Encoding.Latin1.GetString(file).IndexOf(marker, StringComparison.Ordinal);
        Assert.True(at >= 0, "the marker is in the file");
        file[at + marker.Length - 1] = value;
    }

    [Fact]
    public void R005_Run_DimensionMismatchWithoutForce_ReturnsOneWritesNothing()
    {
        using var ws = new TempWorkspace();
        var sourcePath = ws.WriteFile("source.fit",
            FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards(naxis1: 100, naxis2: 80)));
        var destBytesOriginal = FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(naxis1: 50, naxis2: 50));
        var destPath = ws.WriteFile("dest.fit", destBytesOriginal);

        var result = Run(sourcePath, destPath);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Dimensiuni diferite", result.Stderr);
        Assert.Equal(destBytesOriginal, File.ReadAllBytes(destPath));
    }

    /// <summary>
    /// A difference in `NAXIS2` alone, through the console: exit 1, both sizes named, the
    /// destination untouched (R-005; CR-029 of the review of 2026-11-16).
    /// </summary>
    [Fact]
    public void R005_Run_HeightMismatchAloneWithoutForce_ReturnsOneWritesNothing()
    {
        using var ws = new TempWorkspace();
        var sourcePath = ws.WriteFile("source.fit",
            FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards(naxis1: 100, naxis2: 80)));
        var destBytesOriginal = FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(naxis1: 100, naxis2: 60));
        var destPath = ws.WriteFile("dest.fit", destBytesOriginal);

        var result = Run(sourcePath, destPath);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Dimensiuni diferite: sursa (100, 80) vs destinatie (100, 60).", result.Stderr);
        Assert.Equal(destBytesOriginal, File.ReadAllBytes(destPath));
    }

    [Fact]
    public void R005_Run_DimensionMismatchWithForce_WarnsButSucceeds()
    {
        using var ws = new TempWorkspace();
        var sourcePath = ws.WriteFile("source.fit",
            FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards(naxis1: 100, naxis2: 80)));
        var destPath = ws.WriteFile("dest.fit",
            FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(naxis1: 50, naxis2: 50)));

        var result = Run(sourcePath, destPath, "--force");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("ATENTIE", result.Stdout);
        Assert.Contains("Continui oricum", result.Stdout);
    }

    /// <summary>
    /// `-o --dry-run`, the file name forgotten (R-002): the line on stderr in English, the usage,
    /// exit 2, and no copy, neither into the destination nor into a file named `--dry-run`.
    /// </summary>
    [Fact]
    public void R002_Run_OutputFollowedByAFlag_IsAUsageErrorAndWritesNothing()
    {
        using var ws = new TempWorkspace();
        using IDisposable _ = Ui.Use(UiLanguage.English);
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards()));
        var destBytesOriginal = FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards());
        var destPath = ws.WriteFile("dest.fit", destBytesOriginal);

        var result = Run(sourcePath, destPath, "-o", "--dry-run");

        Assert.Equal(2, result.ExitCode);
        Assert.Equal("--output needs a file name.", result.Stderr.Trim());
        Assert.Contains("Options:", result.Stdout);
        Assert.Equal(destBytesOriginal, File.ReadAllBytes(destPath));
        Assert.False(File.Exists("--dry-run"));
        Assert.False(File.Exists(Path.Combine(ws.Dir, "--dry-run")));
    }

    /// <summary>
    /// `-o ""`, as cmd passes it (R-002, ADR 0036; CR-025 of the review of 2026-11-16): the usage
    /// error and exit 2, where the copy ran and ended in a write error on an empty path; the
    /// destination untouched.
    /// </summary>
    [Fact]
    public void R002_Run_OutputFollowedByAnEmptyValue_IsAUsageErrorAndWritesNothing()
    {
        using var ws = new TempWorkspace();
        using IDisposable _ = Ui.Use(UiLanguage.English);
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards()));
        var destBytesOriginal = FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards());
        var destPath = ws.WriteFile("dest.fit", destBytesOriginal);

        var result = Run(sourcePath, destPath, "-o", "");

        Assert.Equal(2, result.ExitCode);
        Assert.Equal("--output needs a file name.", result.Stderr.Trim());
        Assert.Contains("Options:", result.Stdout);
        Assert.Equal(destBytesOriginal, File.ReadAllBytes(destPath));
        Assert.Equal(["dest.fit", "source.fit"], Directory.GetFiles(ws.Dir).Select(f => Path.GetFileName(f)).Order());
    }

    /// <summary>
    /// A source whose name starts with a dash, given as it is, is an unknown option: the line on
    /// stderr, the usage, exit 2, nothing written; given with its folder in front, here the
    /// workspace's whole path and `.\` (the test has no working folder of its own), it is
    /// previewed (R-002, ADR 0037; CR-026 of the review of 2026-11-16). `.\-stack.fit` typed
    /// relative is the parse's to see, in `OptionsTests`.
    /// </summary>
    [Fact]
    public void R002_Run_APathThatStartsWithADash_IsAnUnknownOptionUnlessItsFolderComesFirst()
    {
        using var ws = new TempWorkspace();
        using IDisposable _ = Ui.Use(UiLanguage.English);
        ws.WriteFile("-stack.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards()));
        var destBytesOriginal = FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards());
        var destPath = ws.WriteFile("dest.fit", destBytesOriginal);

        var refused = Run("-stack.fit", destPath, "--dry-run");

        Assert.Equal(2, refused.ExitCode);
        Assert.Equal("Unknown option: -stack.fit", refused.Stderr.Trim());
        Assert.Contains("Options:", refused.Stdout);
        Assert.Equal(destBytesOriginal, File.ReadAllBytes(destPath));

        var previewed = Run(Path.Combine(ws.Dir, ".", "-stack.fit"), destPath, "--dry-run");

        Assert.Equal(0, previewed.ExitCode);
        Assert.Equal("", previewed.Stderr);
        Assert.Contains("CTYPE1", previewed.Stdout);
    }

    /// <summary>A forced copy from a source with no NAXIS1 (R-060): the line on stderr, exit 1, the destination unchanged.</summary>
    [Fact]
    public void R060_Run_ASourceWithNoImageSize_ReturnsOneWithTheLineOnStderr()
    {
        using var ws = new TempWorkspace();
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(
            FitsTestData.PlateSolvedCards().Where(c => !c.StartsWith("NAXIS1  ", StringComparison.Ordinal))));
        var destBytesOriginal = FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards());
        var destPath = ws.WriteFile("dest.fit", destBytesOriginal);

        var result = Run(sourcePath, destPath, "--force");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Sursa nu are dimensiunea imaginii in header-ul principal", result.Stderr);
        Assert.DoesNotContain("-1", result.Stderr);
        Assert.Equal(destBytesOriginal, File.ReadAllBytes(destPath));
    }

    [Fact]
    public void R006_Run_SourceMissingCtype1_PrintsWarningButContinues()
    {
        using var ws = new TempWorkspace();
        var sourceCards = new List<string>
        {
            FitsTestData.Card("SIMPLE", "T"),
            FitsTestData.Card("NAXIS1", "100"),
            FitsTestData.Card("NAXIS2", "80"),
            FitsTestData.Card("OBJECT", "'M42'"),
        };
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(sourceCards));
        var destPath = ws.WriteFile("dest.fit",
            FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(naxis1: 100, naxis2: 80)));

        var result = Run(sourcePath, destPath);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("nu pare plate-solved", result.Stdout);
    }

    [Fact]
    public void R009_Run_DryRun_ListsCardsAndLeavesDestByteForByteUnchanged()
    {
        using var ws = new TempWorkspace();
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards()));
        var destBytesOriginal = FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards());
        var destPath = ws.WriteFile("dest.fit", destBytesOriginal);

        var result = Run(sourcePath, destPath, "--dry-run");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Chei care ar fi copiate", result.Stdout);
        Assert.Contains("CTYPE1", result.Stdout);
        Assert.Equal(destBytesOriginal, File.ReadAllBytes(destPath));
    }

    private static string[] Lines(string stdout) => stdout.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');

    [Fact]
    public void R016_Run_DryRun_PrintsTheDropLineAfterTheCards()
    {
        using var ws = new TempWorkspace();
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards()));
        var destBytes = FitsTestData.MinimalFitsFile(FitsTestData.OldSolveCards());
        var destPath = ws.WriteFile("dest.fit", destBytes);

        var result = Run(sourcePath, destPath, "--dry-run");

        Assert.Equal(0, result.ExitCode);
        string[] lines = Lines(result.Stdout);
        Assert.Equal("Chei care ar fi copiate (15):", lines[2]);
        Assert.All(lines[3..^1], l => Assert.StartsWith("  ", l, StringComparison.Ordinal));
        Assert.Equal(15, lines[3..^1].Length);
        Assert.Equal("Chei vechi de plate solve ale destinatiei care ar fi eliminate (6): CD1_1, CD1_2, CD2_1, CD2_2, CROTA2, A_3_0", lines[^1]);
        Assert.Equal(destBytes, File.ReadAllBytes(destPath));
    }

    [Fact]
    public void R016_Run_Copy_PrintsTheDropLineBeforeTheLastTwoLines()
    {
        using var ws = new TempWorkspace();
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards()));
        var destPath = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.OldSolveCards()));

        var result = Run(sourcePath, destPath);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("", result.Stderr);
        string[] lines = Lines(result.Stdout);
        Assert.Equal(5, lines.Length);
        Assert.Equal("Eliminate 6 chei vechi de plate solve ale destinatiei: CD1_1, CD1_2, CD2_1, CD2_2, CROTA2, A_3_0.", lines[2]);
        Assert.Equal($"Copiate 15 chei in {destPath}.", lines[3]);
        Assert.StartsWith("Verifica vizual", lines[4], StringComparison.Ordinal);
        Assert.False(FitsHeader.ReadPrimary(destPath).Contains("CD1_1"));
    }

    [Fact]
    public void R016_Run_InEnglish_TheDropLinesReadAsTheRequirementSays()
    {
        using var ws = new TempWorkspace();
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards()));
        var destPath = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.OldSolveCards()));

        using (Ui.Use(UiLanguage.English))
        {
            string[] preview = Lines(Run(sourcePath, destPath, "--dry-run").Stdout);
            string[] copy = Lines(Run(sourcePath, destPath, "-o", ws.FilePath("out.fit")).Stdout);

            Assert.Equal("Old plate-solve keys of the destination that would be dropped (6): CD1_1, CD1_2, CD2_1, CD2_2, CROTA2, A_3_0", preview[^1]);
            Assert.Equal("Dropped 6 old plate-solve keys of the destination: CD1_1, CD1_2, CD2_1, CD2_2, CROTA2, A_3_0.", copy[^3]);
        }
    }

    [Fact]
    public void R017_Run_AMirroredDestination_IsRefusedWithExitOne_AndForceWarnsFirst()
    {
        using var ws = new TempWorkspace();
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards()));
        var destBytes = FitsTestData.MinimalFitsFile(FitsTestData.MirroredSolveCards());
        var destPath = ws.WriteFile("dest.fit", destBytes);

        var refused = Run(sourcePath, destPath, "--dry-run");
        var forced = Run(sourcePath, destPath, "--force", "-o", ws.FilePath("out.fit"));

        Assert.Equal(1, refused.ExitCode);
        Assert.StartsWith("Plate solve-ul destinatiei e in oglinda fata de cel al sursei: ", refused.Stderr, StringComparison.Ordinal);
        Assert.Equal(2, Lines(refused.Stdout).Length);
        Assert.Equal(destBytes, File.ReadAllBytes(destPath));
        Assert.Equal(0, forced.ExitCode);
        Assert.Equal("ATENTIE: plate solve-ul destinatiei e in oglinda fata de cel al sursei. Continui oricum (--force).", Lines(forced.Stdout)[2]);
        Assert.True(File.Exists(ws.FilePath("out.fit")));
    }

    [Fact]
    public void R016_Run_NothingToDrop_PrintsNoDropLine()
    {
        using var ws = new TempWorkspace();
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards()));
        var destPath = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards()));

        string[] preview = Lines(Run(sourcePath, destPath, "--dry-run").Stdout);
        string[] copy = Lines(Run(sourcePath, destPath).Stdout);

        Assert.StartsWith("  ", preview[^1], StringComparison.Ordinal);
        Assert.Equal(4, copy.Length);
    }

    [Fact]
    public void R007_Run_NoOpticalFlag_OmitsOpticalKeysKeepsWcsKeys()
    {
        using var ws = new TempWorkspace();
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards()));
        var destPath = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards()));

        var result = Run(sourcePath, destPath, "--no-optical");

        Assert.Equal(0, result.ExitCode);
        var rewritten = FitsHeader.ReadPrimary(destPath);
        Assert.True(rewritten.Contains("CTYPE1"));
        Assert.False(rewritten.Contains("TELESCOP"));
    }

    [Fact]
    public void R007_Run_WithoutNoOpticalFlag_IncludesOpticalKeys()
    {
        using var ws = new TempWorkspace();
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards()));
        var destPath = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards()));

        var result = Run(sourcePath, destPath);

        Assert.Equal(0, result.ExitCode);
        var rewritten = FitsHeader.ReadPrimary(destPath);
        Assert.True(rewritten.Contains("TELESCOP"));
    }

    [Fact]
    public void R004_Run_SourceFileMissing_ReturnsOneWithReadErrorOnStderr()
    {
        using var ws = new TempWorkspace();
        var destPath = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards()));
        var missingSource = ws.FilePath("does-not-exist.fit");

        var result = Run(missingSource, destPath);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Nu pot citi sursa", result.Stderr);
    }

    /// <summary>
    /// A large source picked by mistake that is not FITS, here 10 MB of text, is refused in the
    /// reader's words for it (R-004, R-015; CR-007 of the review of 2026-11-16, where it was read
    /// whole and then called truncated).
    /// </summary>
    [Fact]
    public void R015_Run_ALargeSourceThatIsNotFits_IsRefusedAsNotFits()
    {
        using var ws = new TempWorkspace();
        var notes = ws.WriteFile("notes.fit", Encoding.ASCII.GetBytes(string.Concat(Enumerable.Repeat("A text file picked by mistake, not a FITS file.\n", 220_000))));
        var destPath = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards()));

        var result = Run(notes, destPath);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal("Nu pot citi sursa '" + notes + "': Fisierul nu incepe cu SIMPLE - nu pare FITS.", result.Stderr.Trim());
    }

    [Fact]
    public void R004_Run_DestFileMissing_ReturnsOneWithReadErrorOnStderr()
    {
        using var ws = new TempWorkspace();
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards()));
        var missingDest = ws.FilePath("does-not-exist.fit");

        var result = Run(sourcePath, missingDest);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Nu pot citi destinatia", result.Stderr);
    }

    [Fact]
    public void R008_Run_NoRelevantKeysInSource_ReturnsOneWritesNothing()
    {
        using var ws = new TempWorkspace();
        var minimalCards = new List<string>
        {
            FitsTestData.Card("SIMPLE", "T"),
            FitsTestData.Card("NAXIS1", "100"),
            FitsTestData.Card("NAXIS2", "80"),
        };
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(minimalCards));
        var destBytesOriginal = FitsTestData.MinimalFitsFile(minimalCards);
        var destPath = ws.WriteFile("dest.fit", destBytesOriginal);

        var result = Run(sourcePath, destPath);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Nicio cheie relevanta", result.Stderr);
        Assert.Equal(destBytesOriginal, File.ReadAllBytes(destPath));
    }

    [Fact]
    public void R014_Run_WriteTargetInNonExistentDirectory_ReturnsOneWithWriteErrorOnStderr()
    {
        using var ws = new TempWorkspace();
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards()));
        var destPath = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards()));
        var badOutput = ws.FilePath(Path.Combine("no-such-subfolder", "out.fit"));

        var result = Run(sourcePath, destPath, "-o", badOutput);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Eroare la scriere", result.Stderr);
    }

    [Fact]
    public void R002_Run_BadArguments_ReturnsTwoUsageOnStdoutErrorOnStderr()
    {
        var result = Run("only-one-arg");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("Sunt necesare exact doua fisiere", result.Stderr);
        Assert.Contains("copywcs <sursa.fit>", result.Stdout);
    }

    /// <summary>
    /// The Romanian usage error for a count of paths other than two names the source and the
    /// destination as the English one does (R-002, R-021, ADR 0047; Cleanup 10 of the review of
    /// 2026-11-16: it read "sursa si destinatie").
    /// </summary>
    [Fact]
    public void R002_TheRomanianTwoFilesErrorNamesTheSourceAndTheDestination()
    {
        var result = Run("only-one-arg");

        Assert.Equal("Sunt necesare exact doua fisiere: sursa si destinatia.",
            result.Stderr.Replace("\r\n", "\n").TrimEnd('\n'));
    }

    /// <summary>
    /// `--help` is taken once the parser reaches it (R-003; CR-029 of the review of 2026-11-16):
    /// an unknown option before it is still the usage error, exit 2, and one after it is never
    /// read, the help shown with exit 0.
    /// </summary>
    [Fact]
    public void R003_Run_AnUnknownOptionBeforeHelpIsAUsageError_OneAfterItIsNotRead()
    {
        using IDisposable _ = Ui.Use(UiLanguage.English);

        var before = Run("--bogus", "--help");
        var after = Run("--help", "--bogus");

        Assert.Equal(2, before.ExitCode);
        Assert.Equal("Unknown option: --bogus", before.Stderr.Trim());
        Assert.Contains("Options:", before.Stdout);
        Assert.Equal(0, after.ExitCode);
        Assert.Equal("", after.Stderr);
        Assert.Contains("Options:", after.Stdout);
    }

    [Fact]
    public void R003_Run_HelpFlag_ReturnsZeroUsageOnStdoutNoStderrContent()
    {
        var result = Run("-h");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("copywcs <sursa.fit>", result.Stdout);
        Assert.Equal("", result.Stderr);
    }

    /// <summary>
    /// Every line the console writes ends in its output's line end, the usage's too, in both
    /// languages and after a usage error: a writer whose line end is CR LF, the console's on
    /// Windows, gets no bare LF (R-003; CR-023 of the review of 2026-11-16: the usage, one raw
    /// string, kept the LF line ends of the source file inside the CRLF output, 10 lines of 19).
    /// </summary>
    /// <param name="commandLine">The arguments, separated by spaces.</param>
    [Theory]
    [InlineData("--help")]
    [InlineData("--help --lang en")]
    [InlineData("only-one-path")]
    public void R003_EveryLineOfTheUsageEndsInTheConsolesLineEnd(string commandLine)
    {
        var stdout = new StringWriter { NewLine = "\r\n" };

        CopyWcsCli.Run(commandLine.Split(' '), stdout, new StringWriter());

        string text = stdout.ToString();
        string rest = text.Replace("\r\n", "", StringComparison.Ordinal);
        Assert.EndsWith("\r\n", text, StringComparison.Ordinal);
        Assert.DoesNotContain('\n', rest);
        Assert.DoesNotContain('\r', rest);
    }

    /// <summary>A new file that is the source is one line on stderr and exit 1, and the source keeps every byte (R-019; CR-001).</summary>
    [Fact]
    public void R019_Run_ANewFileThatIsTheSource_ReturnsOneWithTheLineOnStderr()
    {
        using var ws = new TempWorkspace();
        var sourceBytes = FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards(), FitsTestData.DeterministicData(400));
        var sourcePath = ws.WriteFile("source.fit", sourceBytes);
        var destPath = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards()));

        var result = Run(sourcePath, destPath, "-o", sourcePath);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal($"Fisierul nou '{sourcePath}' este chiar sursa: scrierea lui ar suprascrie sursa plate-solved. "
                     + "Alege alt nume pentru fisierul nou.", result.Stderr.TrimEnd());
        Assert.Equal(sourceBytes, File.ReadAllBytes(sourcePath));
    }

    /// <summary>The dry run prints a long string's CONTINUE card on the line under the card it continues, indented like it (R-009, R-010; CR-005).</summary>
    [Fact]
    public void R009_Run_DryRun_PrintsAContinueCardUnderTheCardItContinues()
    {
        using var ws = new TempWorkspace();
        var cards = FitsTestData.PlateSolvedCards();
        int at = cards.FindIndex(c => c.StartsWith("OBJECT", StringComparison.Ordinal));
        cards[at] = FitsTestData.Card("OBJECT", "'NGC 6960, the Western Veil Nebula, with 52 Cygni in front &'");
        cards.Insert(at + 1, FitsTestData.Continue("'of the filaments'"));
        var sourcePath = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(cards));
        var destPath = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards()));

        var result = Run(sourcePath, destPath, "--dry-run");

        Assert.Equal(0, result.ExitCode);
        string[] lines = result.Stdout.ReplaceLineEndings("\n").Split('\n');
        int obj = Array.FindIndex(lines, l => l.StartsWith("  OBJECT", StringComparison.Ordinal));
        Assert.Equal("  OBJECT  = 'NGC 6960, the Western Veil Nebula, with 52 Cygni in front &'", lines[obj]);
        Assert.Equal("  CONTINUE  'of the filaments'", lines[obj + 1]);
        Assert.Contains("Chei care ar fi copiate (15):", lines);
    }
}
