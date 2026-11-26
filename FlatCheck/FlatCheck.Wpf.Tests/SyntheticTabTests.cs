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
/// The synthetic tab, driven without a window and without anything installed: the profile
/// sources are hand-made (LensProfileTestData), the session is the usual fixture. What is
/// pinned: the target path beside the master, the prefill from the header, the search, the
/// button writing the file exactly once with the Saved event, the overwrite question, and
/// the comparison against the file just written.
/// </summary>
public class SyntheticTabTests
{
    static (SyntheticTabViewModel Vm, TempWorkspace Ws) Attached(SessionFixture f, Func<string, bool>? confirm = null, bool tokinaOnTwoFormats = false)
    {
        var ws = new TempWorkspace();
        var sources = LensProfileTestData.Sources(ws, tokinaOnTwoFormats);
        var vm = new SyntheticTabViewModel(confirm, () => sources);
        vm.Attach(f.Session, CancellationToken.None);
        return (vm, ws);
    }

    static IEnumerable<string> MasterCards => new[]
    {
        FitsTestData.Card("FOCALLEN", "20.0"),
        FitsTestData.Card("INSTRUME", "'Nikon D3300'"),
    };

    static SessionFixture Fixture()
    {
        var f = new SessionFixture().WithProcess();
        string path = Path.Combine(f.ProcessDir, SirilSession.FlatMasterName);
        File.WriteAllBytes(path, FitsTestData.BuildFits(128, 128,
            FitsTestData.Radial(128, 128), extraCards: MasterCards));
        return f;
    }

    [Fact]
    public async Task AttachNamesTheTargetBesideTheMaster_AndPrefillsFromTheHeader()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f);
        using (ws)
        {
            await vm.Pending;

            Assert.True(vm.CanRun);
            Assert.False(vm.HasResult);
            Assert.False(vm.Guide.IsExpanded);                       // documentation, collapsed
            Assert.Equal(Path.Combine(f.ProcessDir, "pp_flat_stacked_synthetic.fit"), vm.Target);
            Assert.False(vm.CanCompare);                             // nothing written yet
            Assert.Equal("20", vm.FocalText);
            Assert.Equal("1.523", vm.CropText);                      // Nikon D3300 from the lensfun cameras
            Assert.Equal("", vm.FStopText);                          // no raw in flats/: nobody knows the f-stop
            Assert.Contains("FOCALLEN", vm.PrefillNote);
            Assert.Equal(3, vm.Lenses.Count);
            Assert.NotEmpty(vm.AdobeWhere);
            Assert.Contains("lensfun", vm.LensfunWhere);
        }
    }

    /// <summary>
    /// A raw in flats/ that carries no lens (a Canon on a telescope) leaves the aperture empty,
    /// offers no candidate, and the note under the fields says why (R-106): before, the fields
    /// stayed empty without a word.
    /// </summary>
    /// <summary>R-071: a lens whose Adobe file carries no vignetting model is in the list and
    /// is refused when chosen, with the reason on the tab, not "The analysis failed"
    /// (ADR 0071).</summary>
    [Fact]
    public async Task ALensWhoseFileHasNoVignettingModelIsRefusedOnTheTab()
    {
        using var f = Fixture();
        using var ws = new TempWorkspace();
        string dir = LensProfileTestData.ProfilesDir(ws);
        const string Name = "Canon RF 100-400mm F5.6-8 IS USM + EXTENDER RF2x";
        File.WriteAllText(Path.Combine(dir, "Tokina", $"Canon ({Name}) - RAW.lcp"),
            LensProfileTestData.LcpWithoutVignette("Canon", Name, "RF100-400mm F5.6-8 IS USM + RF2x", "61182", "1", "200"));
        var sources = ProfileLocator.Locate(new[] { dir }, Path.Combine(dir, "lensfun"));
        var vm = new SyntheticTabViewModel(null, () => sources, ImageLoader.LoadInfo);
        vm.Attach(f.Session, CancellationToken.None);
        await vm.Pending;
        vm.Search = "EXTENDER";
        vm.SelectedLens = vm.Lenses.Single();
        vm.FStopText = "8";

        await vm.RunAsync();

        Assert.True(vm.HasError);
        Assert.False(vm.HasResult);
        Assert.Equal(SessionMessages.SyntheticRefusedTitle(), vm.ErrorTitle);
        Assert.Contains("nu are profil de vignetare", vm.ErrorText);
        Assert.False(File.Exists(vm.Target));
    }

    [Fact]
    public async Task ARawThatCarriesNoLensLeavesTheFStopEmptyAndSaysWhy()
    {
        using var f = Fixture().WithRawFlats("IMG_7290.CR2");
        using var ws = new TempWorkspace();
        var sources = LensProfileTestData.Sources(ws);
        var noLens = new LoadedFrame { Header = new Dictionary<string, string>(), Camera = "Canon EOS 40D" };
        var vm = new SyntheticTabViewModel(null, () => sources, path => RawReader.IsRawPath(path) ? noLens : ImageLoader.LoadInfo(path));
        vm.Attach(f.Session, CancellationToken.None);
        await vm.Pending;

        Assert.Equal("20", vm.FocalText);                            // FOCALLEN, as before
        Assert.Equal("", vm.FStopText);
        Assert.Null(vm.SelectedLens);
        Assert.Contains("IMG_7290.CR2 nu spune nimic despre obiectiv", vm.PrefillNote);
        Assert.Contains("telescop", vm.PrefillNote);
    }

    [Fact]
    public async Task SearchFiltersTheListOnEveryWord_AndKeepsTheSelectionWhenItSurvives()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f);
        using (ws)
        {
            await vm.Pending;
            vm.Search = "nikon corporation";
            Assert.Single(vm.Lenses);
            vm.SelectedLens = vm.Lenses[0];
            vm.Search = "tokina";
            Assert.Equal(3, vm.Lenses.Count);
            Assert.NotNull(vm.SelectedLens);
            vm.Search = "zeiss";
            Assert.Empty(vm.Lenses);
            Assert.Null(vm.SelectedLens);
        }
    }

    [Fact]
    public async Task TheButtonWritesTheFileOnce_AndTheComparisonFollowsByItself()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f);
        using (ws)
        {
            await vm.Pending;
            var saved = new List<string>();
            vm.Saved += saved.Add;
            vm.Search = "nikon corporation";
            vm.SelectedLens = vm.Lenses[0];
            vm.FStopText = "2.8";

            await vm.RunAsync();

            Assert.True(vm.HasResult, vm.ErrorText);
            Assert.False(vm.HasError);
            Assert.Equal(vm.Target, vm.SavedTo);
            Assert.Equal(new[] { vm.Target }, saved);
            Assert.True(File.Exists(vm.Target));
            Assert.Equal(4, vm.Depth.Count);
            Assert.Contains("20 mm, f/2.8", vm.ProfileLine);
            Assert.Contains("Adobe", vm.ProfileLine);
            Assert.True(vm.CanCompare);
            Assert.Equal(4, vm.Depth.Count);
            Assert.All(vm.Depth, d => Assert.True(d.HasNote, d.Label));   // each depth point says what it is

            // the write is followed by the comparison, with no second click: the screen after
            // "Scrie" without the table and the map was reported as a bug
            AssertComparison(vm);
            Assert.StartsWith("flatcheck ", vm.Report);
            Assert.Contains("FLAT SINTETIC", vm.Report);
            Assert.Contains("flat sintetic scris", vm.Report);
            Assert.True(vm.Report.IndexOf("FLAT SINTETIC") < vm.Report.IndexOf("COMPARATIE"));
            Assert.Equal(1, vm.Report.Split("flatcheck ").Length - 1);      // one banner, not two
        }
    }

    /// <summary>
    /// R-133: the note under the crop field names the table's model, the entry the crop was
    /// taken from, not the header's spelling of the camera.
    /// </summary>
    [Fact]
    public async Task R133_TheCropNoteNamesTheTablesModel_NotTheHeadersSpelling()
    {
        using var f = new SessionFixture().WithProcess();
        File.WriteAllBytes(Path.Combine(f.ProcessDir, SirilSession.FlatMasterName),
            FitsTestData.BuildFits(128, 128, FitsTestData.Radial(128, 128),
                extraCards: new[] { FitsTestData.Card("FOCALLEN", "20.0"), FitsTestData.Card("INSTRUME", "'Nikon Corporation NIKON D3300'") }));
        var (vm, ws) = Attached(f);
        using (ws)
        {
            await vm.Pending;
            Assert.Equal("1.523", vm.CropText);
            Assert.Equal("crop 1.523 din baza lensfun (Nikon D3300) - format APS-C", vm.CropNote);
        }
    }

    [Fact]
    public async Task ASensorFormatChipFillsTheCrop_AndTypingReleasesIt()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f);
        using (ws)
        {
            await vm.Pending;
            Assert.Equal("1.523", vm.CropText);                  // from the table: the APS-C chip shows it, the note says where from
            Assert.Equal("APS-C 1.5", vm.SensorFormat.Selected?.Label);
            Assert.Equal("crop 1.523 din baza lensfun (Nikon D3300) - format APS-C", vm.CropNote);
            Assert.Equal(6, vm.SensorFormat.Options.Count);

            vm.SensorFormat.Options.Single(o => o.Label.StartsWith("APS-C Canon")).IsSelected = true;

            Assert.Equal("1.6", vm.CropText);
            Assert.Contains("aproximativ, dupa tipul de senzor APS-C Canon", vm.CropNote);
            Assert.Equal("APS-C Canon 1.6", vm.SensorFormat.Selected!.Label);

            vm.CropText = "1.15";                                // no format within 5 %: every chip off, the note says so

            Assert.Null(vm.SensorFormat.Selected);
            Assert.All(vm.SensorFormat.Options, o => Assert.False(o.IsSelected));
            Assert.Equal("crop 1.15 tastat - format neobisnuit, niciun chip nu i se potriveste", vm.CropNote);

            vm.CropText = "1.0";                                 // typing lights the chip it means

            Assert.Equal("full frame 1.0", vm.SensorFormat.Selected?.Label);
            Assert.Equal("crop 1.0 tastat - format full frame", vm.CropNote);

            vm.CropText = "";
            Assert.Null(vm.SensorFormat.Selected);
            Assert.Equal("", vm.CropNote);
        }
    }

    /// <summary>
    /// Choosing a lens says at once what it was calibrated on and whether that is the user's
    /// sensor.
    /// </summary>
    [Fact]
    public async Task ChoosingALensSaysWhetherItsProfileFitsTheSensor()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f);
        using (ws)
        {
            await vm.Pending;
            Assert.Equal("", vm.FormatNote);

            vm.Search = "nikon corporation";
            vm.SelectedLens = vm.Lenses[0];
            await vm.FormatPending;
            Assert.StartsWith("Tokina AT-X 11-20mm F2.8 PRO DX: profil calibrat pe APS-C (crop 1.5); senzorul tau APS-C (1.523): acelasi format", vm.FormatNote);

            vm.Search = "Aspherical";
            vm.SelectedLens = vm.Lenses.Single();
            await vm.FormatPending;
            Assert.Contains("profil calibrat pe APS-C Canon (crop 1.61); senzorul tau APS-C (1.523): alt format", vm.FormatNote);
            Assert.Contains("dincolo de ce s-a masurat", vm.FormatNote);      // the fixture master is square, so the corner sits further out than on 3:2

            vm.CropText = "1.0";                                 // a full frame on the same profile: the note follows the crop
            await vm.FormatPending;
            Assert.Contains("senzorul tau full frame (1): alt format", vm.FormatNote);
            Assert.Contains("MULT dincolo de ce s-a masurat", vm.FormatNote);
            Assert.True(vm.FormatWarning);                       // coloured, unlike the same-format line

            vm.CropText = "2.0";                                 // a smaller sensor sits inside the profile: no warning colour
            await vm.FormatPending;
            Assert.Contains("in interiorul lui", vm.FormatNote);
            Assert.False(vm.FormatWarning);

            vm.SelectedLens = null;
            Assert.Equal("", vm.FormatNote);
        }
    }

    [Fact]
    public async Task TheCompareButtonReadsAFileWrittenEarlier()
    {
        using var f = Fixture();
        var (first, ws1) = Attached(f);
        using (ws1)
        {
            await first.Pending;
            first.Search = "nikon corporation";
            first.SelectedLens = first.Lenses[0];
            first.FStopText = "2.8";
            await first.RunAsync();
            Assert.True(first.HasCompare, first.ErrorText);
        }

        var (vm, ws) = Attached(f);
        using (ws)
        {
            await vm.Pending;
            Assert.True(vm.CanCompare);
            Assert.False(vm.HasCompare);

            await vm.CompareAsync();

            AssertComparison(vm);
            Assert.StartsWith("flatcheck ", vm.Report);
            Assert.DoesNotContain("FLAT SINTETIC", vm.Report);
        }
    }

    static void AssertComparison(SyntheticTabViewModel vm)
    {
        Assert.True(vm.HasCompare, vm.ErrorText);
        Assert.False(vm.HasError);
        Assert.Equal(8, vm.CompareTable.Count);                 // three informative rows + five tests
        Assert.All(vm.CompareTable, r => { Assert.NotEmpty(r.A); Assert.NotEmpty(r.B); Assert.NotEmpty(r.Diff); Assert.True(r.HasNote); });
        Assert.Single(vm.CompareTable, r => r.HasDiffVerdict);          // only the depth row grades the difference
        Assert.True(vm.CompareTable[0].HasDiffVerdict);
        Assert.Equal(5, vm.CompareTable.Count(r => r.HasAVerdict));
        Assert.Single(vm.CompareTable, r => r.IsKey);
        Assert.NotEmpty(vm.CompareVerdict);
        Assert.Contains("forma: ", vm.CompareVerdictDetail);
        Assert.Contains("Adancimea: ", vm.CompareVerdictDetail);
        Assert.NotNull(vm.CompareMap);
        Assert.NotEmpty(vm.MapLegend);
        Assert.Contains("COMPARATIE", vm.Report);
    }

    /// <summary>
    /// The list shows, beside the mount, the format a lensfun profile was calibrated on, and a
    /// lens calibrated on two formats is two rows with the same label; the search finds one of
    /// them by the format word. Adobe rows show the mount alone.
    /// </summary>
    [Fact]
    public async Task ALensCalibratedOnTwoFormatsIsTwoRows_ToldApartByTheCalibration()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f, tokinaOnTwoFormats: true);
        using (ws)
        {
            await vm.Pending;
            Assert.Equal(4, vm.Lenses.Count);                                // two Adobe mounts, two lensfun calibrations
            var lensfun = vm.Lenses.Where(r => r.SourceLabel == "lensfun").ToList();
            Assert.Equal(2, lensfun.Count);
            Assert.Equal(lensfun[0].Label, lensfun[1].Label);
            Assert.Equal(new[] { "Canon EF / Nikon F AF, calibrat pe APS-C Canon 1.61", "Canon EF / Nikon F AF, calibrat pe full frame 1" },
                         lensfun.Select(r => r.Where).OrderBy(w => w));
            Assert.All(vm.Lenses.Where(r => r.SourceLabel == "Adobe"), r => Assert.DoesNotContain("calibrat", r.Where));

            vm.Search = "aspherical full";
            var ff = Assert.Single(vm.Lenses);
            Assert.Equal("full frame 1", ff.Choice.Calibration);
            vm.SelectedLens = ff;
            await vm.FormatPending;
            Assert.Contains("profil calibrat pe full frame (crop 1)", vm.FormatNote);           // the profile's format, from the chosen calibration
        }
    }

    /// <summary>
    /// Each row's second line carries the lens's focals, apertures and distances - the
    /// console's --lenses details, in the console's words - but only while the list is at
    /// most ListDetailsMax long, because an Adobe row's details cost parsing its file. On a
    /// longer list the rows stay bare and a note under the list says why; a search that
    /// shortens it brings the details back, and a stale search cannot fill a newer list.
    /// </summary>
    [Fact]
    public async Task RowsCarryFocalsAperturesAndDistances_OnlyWhileTheListIsShort()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f);
        using (ws)
        {
            await vm.Pending;
            await vm.DetailsPending;
            Assert.Equal(3, vm.Lenses.Count);
            Assert.Empty(vm.ListNote);
            Assert.False(vm.HasListNote);
            var lensfun = vm.Lenses.Single(r => r.SourceLabel == "lensfun");
            Assert.Equal("focale: 18, 20 mm; diafragme: f/2.8, f/4.0; distante: 10 m, infinit, nespecificata; 4 profile", lensfun.Details);
            Assert.True(lensfun.HasDetails);
            Assert.All(vm.Lenses.Where(r => r.SourceLabel == "Adobe"),
                r => Assert.Equal("focale: 18, 20 mm; diafragme: f/2.8, f/4.0; distante: infinit; 3 profile", r.Details));

            // a long list: 41 more Adobe stubs (never parsed - the names alone make the list)
            string dir = Path.Combine(ws.Dir, "profiles", "Many");
            Directory.CreateDirectory(dir);
            for (int i = 0; i < SyntheticReport.ListDetailsMax + 1; i++)
                File.WriteAllText(Path.Combine(dir, $"NIKON CORPORATION (Many Lens {i:00}) - RAW.lcp"), "not parsed");
            var many = ProfileLocator.Locate(new[] { Path.Combine(ws.Dir, "profiles") }, Path.Combine(ws.Dir, "profiles", "lensfun"));
            var wide = new SyntheticTabViewModel(_ => true, () => many);
            wide.Attach(f.Session, CancellationToken.None);
            await wide.Pending;
            await wide.DetailsPending;
            Assert.True(wide.Lenses.Count > SyntheticReport.ListDetailsMax);
            Assert.All(wide.Lenses, r => Assert.False(r.HasDetails));
            Assert.True(wide.HasListNote);
            Assert.StartsWith(SyntheticReport.ListDetailsHidden(wide.Lenses.Count), wide.ListNote);

            wide.Search = "tokina";
            await wide.DetailsPending;
            Assert.Equal(3, wide.Lenses.Count);
            Assert.All(wide.Lenses, r => Assert.True(r.HasDetails));
            Assert.False(wide.HasListNote);
        }
    }

    /// <summary>
    /// Typing a focal or f-stop the chosen lens has no profile for shows the warning under
    /// the fields at once (recomputed with FormatNote); a value inside the tolerance clears
    /// it; and the flat written with such a request carries the same sentence under
    /// "profil folosit". Nothing is refused: the nearest profile is used, as the console does.
    /// </summary>
    [Fact]
    public async Task AFocalOrFStopFarFromEveryProfileWarns_WhileTypingAndAfterWriting()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f, confirm: _ => true);
        using (ws)
        {
            await vm.Pending;
            vm.SelectedLens = vm.Lenses.First(r => r.SourceLabel == "Adobe" && r.Where == "NIKON CORPORATION");
            vm.FStopText = "2.8";
            await vm.FormatPending;
            Assert.False(vm.HasRequestNote);                                  // 20 mm from the header, f/2.8: a profile exists

            vm.FocalText = "500";
            vm.FStopText = "1";
            await vm.FormatPending;
            Assert.True(vm.HasRequestNote);
            Assert.StartsWith("focala ceruta 500 mm n-are profil: s-a luat 20 mm", vm.RequestNote);
            Assert.Contains("diafragma ceruta f/1.0", vm.RequestNote);

            vm.FocalText = "20";
            vm.FStopText = "3.5";
            await vm.FormatPending;
            Assert.False(vm.HasRequestNote);                                  // 0.39 stops from f/4: inside the tolerance

            vm.FStopText = "1";
            await vm.FormatPending;
            await vm.RunAsync();
            Assert.True(vm.HasResult, vm.ErrorText);
            Assert.True(vm.HasWrittenRequestNote);
            Assert.StartsWith("diafragma ceruta f/1.0 e la 3.0 stopuri", vm.WrittenRequestNote);
            Assert.Contains("ATENTIE: diafragma ceruta f/1.0", vm.Report);
            Assert.NotEmpty(vm.SavedTo);
        }
    }

    [Fact]
    public async Task ALensIdSharedBySeveralLensesNarrowsTheListInsteadOfPickingTheFirst()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f);
        using (ws)
        {
            await vm.Pending;
            int all = vm.Lenses.Count;
            var both = vm.Lenses.Where(r => r.Label.Contains("11-20mm F2.8")).Select(r => r.Choice).ToList();
            Assert.Equal(2, both.Count);

            string note = vm.OfferCandidates(both, "ID-ul obiectivului 139 din raw (11-20 mm f/2.8)");

            Assert.Null(vm.SelectedLens);
            Assert.Equal(2, vm.Lenses.Count);
            Assert.Contains("2 obiective", note);
            Assert.Contains("ID-ul obiectivului 139", note);

            // typing brings the whole list back
            vm.Search = "tokina";
            Assert.True(vm.Lenses.Count >= 2);
            vm.Search = "";
            Assert.Equal(all, vm.Lenses.Count);

            // one candidate is simply selected
            note = vm.OfferCandidates(new[] { both[0] }, "ID-ul obiectivului 139 din raw (11-20 mm f/2.8)");
            Assert.Equal(both[0], vm.SelectedLens?.Choice);
            Assert.StartsWith("ales: ID-ul obiectivului 139", note);
            Assert.Null(vm.OfferCandidates(Array.Empty<LensChoice>(), "x"));
        }
    }

    [Fact]
    public async Task ANoToTheOverwriteQuestionKeepsTheOldFile_AndTheResultStays()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f, confirm: _ => false);
        using (ws)
        {
            await vm.Pending;
            File.WriteAllText(vm.Target, "vechi");
            vm.Search = "nikon corporation";
            vm.SelectedLens = vm.Lenses[0];
            vm.FStopText = "2.8";

            await vm.RunAsync();

            Assert.True(vm.HasResult);
            Assert.Equal("", vm.SavedTo);
            Assert.Contains(vm.Target, vm.SaveError);
            Assert.Equal("vechi", File.ReadAllText(vm.Target));
        }
    }

    /// <summary>
    /// R-138: the flat is written beside the earlier one and then replaces it, so a write cut
    /// half way leaves the earlier flat whole. The earlier file's second name keeps its bytes;
    /// until 2026-11-13 the new flat was streamed into the earlier file, and the second name
    /// showed the new bytes.
    /// </summary>
    [Fact]
    public async Task R138_TheWrittenFlatReplacesTheEarlierFileAndNeverWritesIntoIt()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f, confirm: _ => true);
        using (ws)
        {
            await vm.Pending;
            byte[] old = Enumerable.Repeat((byte)0x55, 5000).ToArray();
            File.WriteAllBytes(vm.Target, old);
            string oldFile = SecondName.Of(vm.Target);
            vm.Search = "nikon corporation";
            vm.SelectedLens = vm.Lenses[0];
            vm.FStopText = "2.8";

            await vm.RunAsync();

            Assert.Equal(vm.Target, vm.SavedTo);
            Assert.Equal(old, File.ReadAllBytes(oldFile));
            Assert.Equal(-32, FitsReader.LoadFull(File.ReadAllBytes(vm.Target)).Bitpix);
            Assert.False(File.Exists(vm.Target + OutputFile.TemporarySuffix));
        }
    }

    /// <summary>
    /// R-135: a comparison on screen belongs to the figures above it. Lens X is written and
    /// compared; lens Y is selected, Write is pressed and the overwrite refused. Before, the
    /// tab showed Y's profile line and depth rows over X's verdict, table and map.
    /// </summary>
    [Fact]
    public async Task R135_ANoToTheOverwriteLeavesNoComparisonOfTheLensBefore()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f, confirm: _ => false);     // asked only when the file exists: the second write
        using (ws)
        {
            await vm.Pending;
            vm.Search = "nikon corporation";
            vm.SelectedLens = vm.Lenses[0];
            vm.FStopText = "2.8";
            await vm.RunAsync();
            AssertComparison(vm);                             // X written and compared
            string profileOfX = vm.ProfileLine;
            byte[] written = File.ReadAllBytes(vm.Target);

            vm.Search = "";
            vm.SelectedLens = vm.Lenses.First(l => l.Choice.Source == ProfileSource.Lensfun);
            await vm.RunAsync();

            Assert.True(vm.HasResult, vm.ErrorText);
            Assert.NotEqual(profileOfX, vm.ProfileLine);      // Y's figures
            Assert.Contains("lensfun", vm.ProfileLine);
            Assert.Contains(vm.Target, vm.SaveError);         // nothing written
            Assert.Equal(written, File.ReadAllBytes(vm.Target));
            Assert.False(vm.HasCompare);                      // and nothing of X's comparison
            Assert.Empty(vm.CompareVerdict);
            Assert.Empty(vm.CompareVerdictDetail);
            Assert.Empty(vm.CompareTable);
            Assert.Null(vm.CompareMap);
            Assert.Empty(vm.MapLegend);
        }
    }

    /// <summary>
    /// R-135: a comparison that fails after the write does not take the write with it. The
    /// file is spoiled between the write and the comparison (the Saved event fires there).
    /// Before, the tab showed "The analysis failed", lost the saved line and kept the
    /// comparison of the lens written before.
    /// </summary>
    [Fact]
    public async Task R135_AComparisonThatFailsAfterTheWriteKeepsTheWrittenFlatOnScreen()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f, confirm: _ => true);
        using (ws)
        {
            await vm.Pending;
            vm.Search = "nikon corporation";
            vm.SelectedLens = vm.Lenses[0];
            vm.FStopText = "2.8";
            await vm.RunAsync();
            AssertComparison(vm);

            vm.Saved += path => File.WriteAllText(path, "not a FITS any more");
            await vm.RunAsync();

            Assert.False(vm.HasError, vm.ErrorText);          // not the "analysis failed" screen
            Assert.True(vm.HasResult);
            Assert.Equal(vm.Target, vm.SavedTo);
            Assert.NotEmpty(vm.ProfileLine);
            Assert.StartsWith("Flatul a fost scris, dar comparatia cu masterul a esuat:", vm.CompareError);
            Assert.False(vm.HasCompare);
            Assert.Empty(vm.CompareTable);
            Assert.Null(vm.CompareMap);

            // the button alone, on the same spoiled file: its own sentence, still no stale table
            await vm.CompareAsync();
            Assert.False(vm.HasError, vm.ErrorText);
            Assert.StartsWith("Comparatia cu masterul a esuat:", vm.CompareError);
            Assert.False(vm.HasCompare);
            Assert.Equal(vm.Target, vm.SavedTo);              // the write of before still stands
            Assert.DoesNotContain("COMPARATIE", vm.Report);   // and the report panel holds no earlier comparison
        }
    }

    /// <summary>
    /// R-135: the button's main use, a file written in an earlier session, with nothing written
    /// in this one. Its failure is said in the comparison's own line, with no written flat on
    /// screen and without the tab's failure screen, and leaves the report panel empty.
    /// </summary>
    [Fact]
    public async Task R135_AComparisonThatFailsWithNothingWrittenInThisSessionSaysSo()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f);
        using (ws)
        {
            await vm.Pending;
            File.WriteAllText(vm.Target, "left by an earlier session, and not a FITS");
            Assert.True(vm.CanCompare);

            await vm.CompareAsync();

            Assert.False(vm.HasResult);                       // nothing was written here
            Assert.False(vm.HasError, vm.ErrorText);
            Assert.StartsWith("Comparatia cu masterul a esuat:", vm.CompareError);
            Assert.False(vm.HasCompare);
            Assert.Empty(vm.Report);
        }
    }

    /// <summary>
    /// R-135: the button after a "No". The figures on screen are lens Y's and were never
    /// written; the file on disk is lens X's. The button compares the file, so it takes the
    /// unwritten figures off: the comparison stands alone, never under another lens's figures
    /// (the branch review of 2026-11-13: one click brought the screen of CR-006 back).
    /// </summary>
    [Fact]
    public async Task R135_TheButtonAfterANoShowsTheKeptFilesComparisonAlone()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f, confirm: _ => false);
        using (ws)
        {
            await vm.Pending;
            vm.Search = "nikon corporation";
            vm.SelectedLens = vm.Lenses[0];
            vm.FStopText = "2.8";
            await vm.RunAsync();                              // X written and compared
            string verdictOfX = vm.CompareVerdict;

            // the button with the written flat's own figures above it: they stay
            await vm.CompareAsync();
            Assert.True(vm.HasResult);
            Assert.NotEmpty(vm.ProfileLine);
            Assert.Equal(vm.Target, vm.SavedTo);
            AssertComparison(vm);

            vm.Search = "";
            vm.SelectedLens = vm.Lenses.First(l => l.Choice.Source == ProfileSource.Lensfun);
            await vm.RunAsync();                              // Y shown, not written
            Assert.True(vm.HasResult);
            Assert.False(vm.HasCompare);

            await vm.CompareAsync();

            AssertComparison(vm);                             // the kept file, X's
            Assert.Equal(verdictOfX, vm.CompareVerdict);
            Assert.False(vm.HasResult);                       // and Y's unwritten figures are gone
            Assert.Empty(vm.ProfileLine);
            Assert.Empty(vm.ModelLine);
            Assert.Empty(vm.Depth);
            Assert.Empty(vm.SaveError);
            Assert.Empty(vm.SavedTo);
        }
    }

    /// <summary>
    /// R-135: the report panel after the button fails over a flat written and compared in this
    /// session. The earlier comparison's text goes (it is no longer the file's), and the write's
    /// own report stays with the figures and the "saved" line it belongs to.
    /// </summary>
    [Fact]
    public async Task R135_AFailedButtonComparisonDropsTheOldComparisonFromTheReportAndKeepsTheWrites()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f, confirm: _ => true);
        using (ws)
        {
            await vm.Pending;
            vm.Search = "nikon corporation";
            vm.SelectedLens = vm.Lenses[0];
            vm.FStopText = "2.8";
            await vm.RunAsync();
            AssertComparison(vm);
            Assert.Contains("COMPARATIE", vm.Report);         // the write's report, then the comparison's
            Assert.Contains("flat sintetic scris", vm.Report);

            File.WriteAllText(vm.Target, "spoiled after the comparison");
            await vm.CompareAsync();

            Assert.NotEmpty(vm.CompareError);
            Assert.False(vm.HasCompare);
            Assert.True(vm.HasResult);                        // the flat written here is still what the figures say
            Assert.Equal(vm.Target, vm.SavedTo);
            Assert.DoesNotContain("COMPARATIE", vm.Report);
            Assert.Contains("flat sintetic scris", vm.Report);
        }
    }

    /// <summary>
    /// R-135: a Write that is refused after a comparison failed does not leave that
    /// comparison's failure line under the refusal.
    /// </summary>
    [Fact]
    public async Task R135_ARefusedWriteTakesTheOldFailureLineOff()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f, confirm: _ => true);
        using (ws)
        {
            await vm.Pending;
            vm.Search = "nikon corporation";
            vm.SelectedLens = vm.Lenses[0];
            vm.FStopText = "2.8";
            bool spoil = true;
            vm.Saved += path => { if (spoil) File.WriteAllText(path, "not a FITS any more"); };
            await vm.RunAsync();
            Assert.NotEmpty(vm.CompareError);

            vm.FStopText = "";                                // the master's header gives no aperture: refused
            await vm.RunAsync();

            Assert.True(vm.HasError);
            Assert.Empty(vm.CompareError);
        }
    }

    /// <summary>R-135: the failure line goes when the next write and comparison succeed.</summary>
    [Fact]
    public async Task R135_TheFailureLineGoesWithTheNextGoodComparison()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f, confirm: _ => true);
        using (ws)
        {
            await vm.Pending;
            vm.Search = "nikon corporation";
            vm.SelectedLens = vm.Lenses[0];
            vm.FStopText = "2.8";
            bool spoil = true;
            vm.Saved += path => { if (spoil) File.WriteAllText(path, "not a FITS any more"); };
            await vm.RunAsync();
            Assert.NotEmpty(vm.CompareError);

            spoil = false;
            await vm.RunAsync();

            Assert.Empty(vm.CompareError);
            AssertComparison(vm);
        }
    }

    /// <summary>
    /// CR-061 on the tab: the lensfun profile made on APS-C, with a full-frame crop typed. The
    /// button used to write a flat with values below zero in the corners; it shows the core's
    /// refusal and writes nothing (R-071, ADR 0118).
    /// </summary>
    [Fact]
    public async Task R071_AProfileBelowZeroOnTheFrameIsRefusedOnTheTab_AndNothingIsWritten()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f);
        using (ws)
        {
            await vm.Pending;
            vm.Search = "Aspherical";
            vm.SelectedLens = vm.Lenses.Single();
            vm.FStopText = "2.8";
            vm.CropText = "1.0";

            await vm.RunAsync();

            Assert.True(vm.HasError);
            Assert.False(vm.HasResult);
            Assert.Equal(SessionMessages.SyntheticRefusedTitle(), vm.ErrorTitle);
            Assert.StartsWith("FLAT SINTETIC: nescris - profilul \"Tokina AT-X 11-20 F2.8 PRO DX Aspherical", vm.ErrorText);
            Assert.Contains("e zero sau sub zero pe", vm.ErrorText);
            Assert.Contains("dincolo de ce s-a masurat: ia un profil masurat pe formatul tau, sau verifica --crop.", vm.ErrorText);
            Assert.DoesNotContain("NaN", vm.Report);
            Assert.False(File.Exists(vm.Target));
        }
    }

    [Fact]
    public async Task WithoutALensOrAnFStopTheButtonRefusesWithTheReason()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f);
        using (ws)
        {
            await vm.Pending;
            await vm.RunAsync();
            Assert.True(vm.HasError);
            Assert.Equal(SessionMessages.SyntheticNoLensSelected(), vm.ErrorText);

            vm.Search = "nikon corporation";
            vm.SelectedLens = vm.Lenses[0];
            await vm.RunAsync();
            Assert.True(vm.HasError);
            Assert.Contains("--fstop", vm.ErrorText);
            Assert.False(File.Exists(vm.Target));
        }
    }

    [Fact]
    public async Task ResetForgetsTheSessionAndTheResult()
    {
        using var f = Fixture();
        var (vm, ws) = Attached(f);
        using (ws)
        {
            await vm.Pending;
            vm.Search = "nikon corporation";
            vm.SelectedLens = vm.Lenses[0];
            vm.FStopText = "2.8";
            await vm.RunAsync();

            vm.Reset();

            Assert.False(vm.CanRun);
            Assert.False(vm.HasResult);
            Assert.Equal("", vm.Target);
            Assert.Null(vm.SelectedLens);
            Assert.Equal("", vm.FocalText);
        }
    }
}
