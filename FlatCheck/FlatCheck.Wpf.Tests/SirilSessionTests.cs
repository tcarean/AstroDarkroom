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

using FlatCheck.Tests;

namespace FlatCheck.Wpf.Tests;

/// <summary>
/// Deducing the folder structure. It is the only part of the WPF application that has real
/// rules - the rest is layout - so it is also the part that deserves the most tests.
/// </summary>
public class SirilSessionTests
{
    /// <summary>
    /// A session folder like the one the Siril scripts produce. The master is written in
    /// <paramref name="masterIn"/>: "process" (the scripts from the repository) or "masters"
    /// (the scripts from the 1.4 installation).
    /// </summary>
    static SirilSession Session(TempWorkspace ws, bool process = true, bool master = true,
                                bool flats = true, string masterIn = "process")
    {
        if (process) Directory.CreateDirectory(Path.Combine(ws.Dir, "process"));
        if (flats) Directory.CreateDirectory(Path.Combine(ws.Dir, "flats"));
        if (master) WriteMaster(ws, masterIn);
        return new SirilSession(ws.Dir);
    }

    static string WriteMaster(TempWorkspace ws, string folder, double k = 0.45, string name = SirilSession.FlatMasterName)
    {
        Directory.CreateDirectory(Path.Combine(ws.Dir, folder));
        string path = Path.Combine(ws.Dir, folder, name);
        File.WriteAllBytes(path, FitsTestData.BuildFits(32, 32, FitsTestData.Radial(32, 32, k: k)));
        return path;
    }

    // ------------------------------------------------------------------ validation

    [Fact]
    public void ACompleteSessionFolderPasses()
    {
        using var ws = new TempWorkspace();
        Assert.Equal(SessionProblem.None, Session(ws).Check());
    }

    [Fact]
    public void AMissingFolderIsItsOwnProblem()
    {
        var s = new SirilSession(Path.Combine(Path.GetTempPath(), "nu-exista-" + Guid.NewGuid()));
        Assert.Equal(SessionProblem.NoFolder, s.Check());
    }

    /// <summary>
    /// Without process/ no script was run. It is a different mistake from "I ran it, but the
    /// master was not produced", and that is why it is a different code.
    /// </summary>
    [Fact]
    public void AFolderWithoutProcessIsDistinctFromOneWithoutTheMaster()
    {
        using var a = new TempWorkspace();
        using var b = new TempWorkspace();

        Assert.Equal(SessionProblem.NoProcessDir, Session(a, process: false, master: false).Check());
        Assert.Equal(SessionProblem.NoFlatMaster, Session(b, master: false).Check());
    }

    /// <summary>R-080: mode 1's input is taken by convention, not searched for by
    /// content.</summary>
    [Fact]
    public void TheFlatMasterIsTakenByConventionFromProcess()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws);

        Assert.Equal(Path.Combine(ws.Dir, "process", "pp_flat_stacked.fit"), s.FlatMasterPath);
        Assert.False(s.FindFlatMaster().Ambiguous);
    }

    // ------------------------------------------------------------- masters/ or process/

    /// <summary>
    /// The second convention: Siril 1.4's OSC_Preprocessing.ssf writes the master in
    /// masters/, not in process/. The Smida session in the archive is like that, and the
    /// application used to refuse it.
    /// </summary>
    [Fact]
    public void AMasterInMastersIsFoundAndPassesTheCheck()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws, masterIn: "masters");

        Assert.Equal(SessionProblem.None, s.Check());
        Assert.Equal(Path.Combine(ws.Dir, "masters", "pp_flat_stacked.fit"), s.FlatMasterPath);
        Assert.False(s.FindFlatMaster().Ambiguous);
    }

    /// <summary>
    /// The only thing required is the master. A folder with masters/ and without process/ -
    /// the frames deleted to make room - runs the structure; the lights series is simply
    /// empty.
    /// </summary>
    [Fact]
    public void R080_ProcessIsNotRequiredWhenTheMasterIsInMasters()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws, process: false, masterIn: "masters");

        Assert.Equal(SessionProblem.None, s.Check());
        Assert.Empty(s.LightSeries());
    }

    /// <summary>
    /// In both places means two preprocessing runs. The NEWER one is taken - what the last
    /// one produced - and the other is named, so that the tab can warn.
    /// </summary>
    [Fact]
    public void R080_WithAMasterInBothPlacesTheNewerWinsAndTheOtherIsNamed()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws, masterIn: "process");
        string inProcess = s.FlatMasterPath;
        string inMasters = WriteMaster(ws, "masters", k: 0.5);

        File.SetLastWriteTimeUtc(inProcess, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        File.SetLastWriteTimeUtc(inMasters, new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc));
        var newerInMasters = s.FindFlatMaster();
        Assert.Equal(inMasters, newerInMasters.Path);
        Assert.Equal(inProcess, newerInMasters.Other);
        Assert.True(newerInMasters.Ambiguous);

        File.SetLastWriteTimeUtc(inProcess, new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc));
        var newerInProcess = s.FindFlatMaster();
        Assert.Equal(inProcess, newerInProcess.Path);
        Assert.Equal(inMasters, newerInProcess.Other);

        // and the histogram tab puts first the same master that Structura measures
        Assert.Equal(inProcess, s.HistEqCandidates()[0].Path);
    }

    [Fact]
    public void R080_WithNoMasterAnywhereThePathIsNullAndBothPlacesAreNamed()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws, master: false);

        Assert.Null(s.FlatMasterPath);
        Assert.Equal(SessionProblem.NoFlatMaster, s.Check());
        // both places, under each extension Siril can be set to write (the review's CR-034)
        Assert.Equal(new[] { Path.Combine(ws.Dir, "masters", "pp_flat_stacked.fit"),
                             Path.Combine(ws.Dir, "masters", "pp_flat_stacked.fits"),
                             Path.Combine(ws.Dir, "masters", "pp_flat_stacked.fts"),
                             Path.Combine(ws.Dir, "process", "pp_flat_stacked.fit"),
                             Path.Combine(ws.Dir, "process", "pp_flat_stacked.fits"),
                             Path.Combine(ws.Dir, "process", "pp_flat_stacked.fts") },
                     s.FlatMasterCandidates);
        Assert.Contains("masters", SessionMessages.Explain(s, SessionProblem.NoFlatMaster));
        Assert.Contains("process", SessionMessages.Explain(s, SessionProblem.NoFlatMaster));
    }

    /// <summary>
    /// R-080, the review's CR-034: a Siril whose FITS extension is set to .fits or .fts writes
    /// the master as pp_flat_stacked.fits or .fts (measured with Siril 1.4.4, ADR 0126), and the
    /// window finds it. It looked for .fit alone: after "Run in Siril" ended well, the folder
    /// reopened on the same "the flat master is missing" card.
    /// </summary>
    [Theory]
    [InlineData("process", "pp_flat_stacked.fits")]
    [InlineData("masters", "pp_flat_stacked.fits")]
    [InlineData("process", "pp_flat_stacked.fts")]
    [InlineData("process", "PP_FLAT_STACKED.FITS")]
    public void R080_AMasterWrittenWithAnotherFitsExtensionIsFound(string folder, string name)
    {
        using var ws = new TempWorkspace();
        var s = Session(ws, master: false);
        string written = WriteMaster(ws, folder, name: name);

        Assert.Equal(SessionProblem.None, s.Check());
        Assert.Equal(written, s.FlatMasterPath, ignoreCase: true);
        Assert.False(s.FindFlatMaster().Ambiguous);
        Assert.EndsWith("_synthetic" + Path.GetExtension(s.FlatMasterPath), s.SyntheticMasterPath);
    }

    /// <summary>
    /// R-080: two masters in the same folder, one per extension, are two runs like two masters
    /// in two folders: the newer is taken and the other named.
    /// </summary>
    [Fact]
    public void R080_AFitAndAFitsMasterInOneFolder_TheNewerWinsAndTheOtherIsNamed()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws);
        string fit = s.FlatMasterPath;
        string fits = WriteMaster(ws, "process", k: 0.5, name: "pp_flat_stacked.fits");

        File.SetLastWriteTimeUtc(fit, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        File.SetLastWriteTimeUtc(fits, new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc));
        var lookup = s.FindFlatMaster();

        Assert.Equal(fits, lookup.Path);
        Assert.Equal(fit, lookup.Other);
        string warning = SessionMessages.TwoFlatMasters(lookup);
        Assert.Contains("MAI MULTE", warning);
        Assert.Contains(fits, warning);
        Assert.Contains(fit, warning);
        Assert.DoesNotContain("in masters/ si in process/", warning);
        using (Ui.Use(UiLanguage.English))
            Assert.StartsWith("There is MORE THAN ONE flat master in this folder - more than one preprocessing run.",
                              SessionMessages.TwoFlatMasters(lookup));
    }

    /// <summary>R-080: the synthetic flat is never the master, under any extension: the names
    /// looked for are exact.</summary>
    [Fact]
    public void R080_ASyntheticFlatAloneIsNotAMaster_WhateverItsExtension()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws, master: false);
        WriteMaster(ws, "process", name: "pp_flat_stacked_synthetic.fits");
        WriteMaster(ws, "process", name: "pp_flat_stacked_synthetic.fit");

        Assert.Equal(SessionProblem.NoFlatMaster, s.Check());
    }

    /// <summary>R-080: the card of a folder without a master names the three endings and the
    /// two folders, in both languages.</summary>
    [Fact]
    public void R080_TheMissingMasterCardNamesTheThreeExtensionsAndTheTwoFolders()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws, master: false);

        string ro = SessionMessages.Explain(s, SessionProblem.NoFlatMaster);
        string en;
        using (Ui.Use(UiLanguage.English)) en = SessionMessages.Explain(s, SessionProblem.NoFlatMaster);

        Assert.Contains("pp_flat_stacked.fit (sau .fits / .fts, dupa extensia FITS setata in Siril)", ro);
        Assert.Contains("pp_flat_stacked.fit (or .fits / .fts, as Siril's FITS extension is set)", en);
        Assert.Contains(s.MastersDir + "\n" + s.ProcessDir + "\n", ro);
        Assert.Contains(s.MastersDir + "\n" + s.ProcessDir + "\n", en);
    }

    /// <summary>"Nothing was run" means both folders are missing, not only process/.</summary>
    [Fact]
    public void NoProcessDirMeansNeitherFolderExists()
    {
        using var a = new TempWorkspace();
        using var b = new TempWorkspace();

        Assert.Equal(SessionProblem.NoProcessDir, Session(a, process: false, master: false).Check());
        Directory.CreateDirectory(Path.Combine(b.Dir, "masters"));
        Assert.Equal(SessionProblem.NoFlatMaster, Session(b, process: false, master: false).Check());
    }

    /// <summary>The report is saved in the session folder, not in process/.</summary>
    [Fact]
    public void TheReportGoesInTheChosenFolderNotInProcess()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws);

        Assert.Equal(Path.Combine(ws.Dir, "Test result.txt"), s.ResultTextPath);
        Assert.Equal(Path.Combine(ws.Dir, "flatcheck.png"), s.ResidualPngPath);
    }

    // ------------------------------------------------------------------ the lights series

    [Fact]
    public void TheLightSeriesUsesTheSameDefaultPatternAsTheConsole()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws);
        string proc = s.ProcessDir;

        File.WriteAllText(Path.Combine(proc, "pp_light_00001.fit"), "x");
        File.WriteAllText(Path.Combine(proc, "pp_light_00002.fit"), "x");

        Assert.Equal(2, s.LightSeries().Count);
    }

    /// <summary>
    /// The registered frames are excluded because the pattern is anchored at the start. It
    /// is not a detail: registration transforms the frame geometrically, so it moves the
    /// flat error relative to the centre around which the radial model is fitted.
    /// </summary>
    [Fact]
    public void R083_RegisteredFramesAreExcludedFromTheSeries()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws);

        File.WriteAllText(Path.Combine(s.ProcessDir, "pp_light_00001.fit"), "x");
        File.WriteAllText(Path.Combine(s.ProcessDir, "r_pp_light_00001.fit"), "x");

        Assert.Equal(new[] { "pp_light_00001.fit" },
                     s.LightSeries().Select(Path.GetFileName).ToArray());
    }

    /// <summary>
    /// R-083, the review's CR-034: the lights taken are the ones with the master's extension,
    /// since one Siril run writes every file with one extension (ADR 0126). A session written
    /// as .fits gets its .fits lights, which the fixed pattern pp_light_*.fit never found; a
    /// frame left by another run under another extension stays out, and so do the registered
    /// frames.
    /// </summary>
    [Theory]
    [InlineData(".fits")]
    [InlineData(".fts")]
    public void R083_TheLightsAreTheOnesWithTheMastersExtension(string ext)
    {
        using var ws = new TempWorkspace();
        var s = Session(ws, master: false);
        WriteMaster(ws, "process", name: "pp_flat_stacked" + ext);
        foreach (string name in new[] { "pp_light_00001" + ext, "pp_light_00002" + ext, "pp_light_00003.fit", "r_pp_light_00001" + ext })
            File.WriteAllText(Path.Combine(s.ProcessDir, name), "x");

        Assert.Equal("pp_light_*" + ext, s.LightPattern);
        Assert.Equal(new[] { "pp_light_00001" + ext, "pp_light_00002" + ext },
                     s.LightSeries().Select(Path.GetFileName).ToArray());
    }

    /// <summary>R-083: without a master the pattern is the console's default, and with a .fit
    /// master it is the same one.</summary>
    [Fact]
    public void R083_TheLightPatternIsTheConsolesDefaultForAFitMasterAndWithoutOne()
    {
        using var a = new TempWorkspace();
        using var b = new TempWorkspace();

        Assert.Equal(SeriesFinder.DefaultPattern, Session(a).LightPattern);
        Assert.Equal(SeriesFinder.DefaultPattern, Session(b, master: false).LightPattern);
    }

    /// <summary>
    /// The matching is in-process, so ".fit" does not swallow ".fits" as in Win32.
    /// </summary>
    [Fact]
    public void TheSeriesDoesNotSwallowLongerExtensions()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws);

        File.WriteAllText(Path.Combine(s.ProcessDir, "pp_light_00001.fit"), "x");
        File.WriteAllText(Path.Combine(s.ProcessDir, "pp_light_00002.fits"), "x");

        Assert.Single(s.LightSeries());
    }

    [Fact]
    public void AMissingProcessFolderGivesAnEmptySeriesRatherThanThrowing()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws, process: false, master: false);

        Assert.Empty(s.LightSeries());
    }

    // ------------------------------------------------------------------ raw flats

    /// <summary>
    /// Camera raws only. A FITS in flats/ can be anything - including one already
    /// debayered, which the mode would refuse anyway - so it is not offered.
    /// </summary>
    [Fact]
    public void OnlyCameraRawFilesAreOfferedForTheExposureCheck()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws);

        foreach (string n in new[] { "a.NEF", "b.cr2", "c.dng", "d.fit", "e.jpg", "f.txt" })
            File.WriteAllText(Path.Combine(s.FlatsDir, n), "x");

        Assert.Equal(new[] { "a.NEF", "b.cr2", "c.dng" },
                     s.RawFlats().Select(Path.GetFileName).ToArray());
    }

    /// <summary>
    /// The extensions come from RawReader, not from a list written in the WPF application.
    /// The test pins exactly that: if the reader learns a new camera, the list shows it.
    /// </summary>
    [Fact]
    public void TheOfferedExtensionsAreTheOnesTheReaderAccepts()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws);

        foreach (string ext in RawReader.RawExtensions)
            File.WriteAllText(Path.Combine(s.FlatsDir, "flat" + ext), "x");

        Assert.Equal(RawReader.RawExtensions.Count, s.RawFlats().Count);
    }

    [Fact]
    public void AMissingFlatsFolderGivesAnEmptyListRatherThanThrowing()
    {
        using var ws = new TempWorkspace();
        Assert.Empty(Session(ws, flats: false).RawFlats());
    }

    [Fact]
    public void RawFlatsAreSortedOrdinallyByName()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws);

        foreach (string n in new[] { "DSC_0003.NEF", "DSC_0001.NEF", "DSC_0002.NEF" })
            File.WriteAllText(Path.Combine(s.FlatsDir, n), "x");

        Assert.Equal(new[] { "DSC_0001.NEF", "DSC_0002.NEF", "DSC_0003.NEF" },
                     s.RawFlats().Select(Path.GetFileName).ToArray());
    }

    // ------------------------------------------------------------------ the histogram tab

    /// <summary>For the equalisation a converted FITS is as good as the raw; the rest are
    /// not.</summary>
    [Fact]
    public void FlatFramesListRawAndFitsAndNothingElse_InOrdinalOrder()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws);

        foreach (string n in new[] { "b.fit", "a.NEF", "c.FITS", "d.jpg", "e.txt", "A.fts" })
            File.WriteAllText(Path.Combine(s.FlatsDir, n), "x");

        Assert.Equal(new[] { "A.fts", "a.NEF", "b.fit", "c.FITS" },
                     s.FlatFrames().Select(Path.GetFileName).ToArray());

        using var bare = new TempWorkspace();
        Assert.Empty(Session(bare, flats: false).FlatFrames());
    }

    [Fact]
    public void R085_TheHistEqCandidatesPutTheMasterFirst()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws);
        foreach (string n in new[] { "DSC_0002.NEF", "DSC_0001.NEF" })
            File.WriteAllText(Path.Combine(s.FlatsDir, n), "x");

        var c = s.HistEqCandidates();

        Assert.Equal(3, c.Count);
        Assert.Equal(HistEqKind.Master, c[0].Kind);
        Assert.Equal(s.FlatMasterPath, c[0].Path);
        Assert.Equal(new[] { "DSC_0001.NEF", "DSC_0002.NEF" }, c.Skip(1).Select(x => Path.GetFileName(x.Path)));
        Assert.All(c.Skip(1), x => Assert.Equal(HistEqKind.Frame, x.Kind));
    }

    [Fact]
    public void WithoutTheMasterFileTheCandidatesAreJustTheFrames()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws, master: false);
        File.WriteAllText(Path.Combine(s.FlatsDir, "a.NEF"), "x");

        var c = s.HistEqCandidates();

        Assert.Single(c);
        Assert.Equal(HistEqKind.Frame, c[0].Kind);
    }

    [Fact]
    public void WithNeitherMasterNorFramesTheCandidatesAreEmpty()
    {
        using var ws = new TempWorkspace();
        Assert.Empty(Session(ws, master: false, flats: false).HistEqCandidates());
    }

    /// <summary>
    /// Only the master by convention: a second stack in process/ is not the session's
    /// master, and here it would appear as "one more master", which it is not.
    /// </summary>
    [Fact]
    public void AnotherStackInProcessIsNotACandidate()
    {
        using var ws = new TempWorkspace();
        var s = Session(ws);
        File.WriteAllText(Path.Combine(s.ProcessDir, "pp_flat_stacked_0deg.fit"), "x");

        var c = s.HistEqCandidates();

        Assert.Single(c);
        Assert.Equal(s.FlatMasterPath, c[0].Path);
    }
}
