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

using PhotoRenamer.Core;
using PhotoRenamer.Tests;

namespace PhotoRenamer.Wpf.Tests;

/// <summary>What the window does between its views: the choice of the prefix (R-004, R-005, R-007),
/// the rename and the way back (R-008, R-010), the folders without a list (R-002).</summary>
[Collection("window")]
public class MainViewModelTests
{
    private readonly StaFixture _sta;

    public MainViewModelTests(StaFixture sta) => _sta = sta;

    private static async Task<MainViewModel> Opened()
    {
        var vm = new MainViewModel { ReadFolder = (_, _, _) => MockupFolder.InMemory() };
        await vm.Open(@"E:\Poze\Vacanta august");
        return vm;
    }

    [Fact]
    public Task R004_TheDayIsTheChoiceAtStart()
        => _sta.InvokeAsync(async () =>
        {
            MainViewModel vm = await Opened();

            Assert.Equal((true, false, false), (vm.ByDay, vm.ByText, vm.HasTextProblem));
            Assert.Equal("Redenumeste 27 de poze", vm.RenameText);
            Assert.True(vm.CanRename);
            PhotoRow unsure = vm.Rows[1];
            Assert.Equal(("Panorama.jpg", "20260903_Panorama.jpg", RowTone.Unsure, true), (unsure.Name, unsure.NewName, unsure.Tone, unsure.IsUncertain));
            Assert.Equal("Poza nu spune cand a fost facuta. Asta e data la care s-a modificat fisierul.", unsure.WhereFrom);
            Assert.Equal("Panorama.jpg, 20260903_Panorama.jpg, Se redenumeste, data nu e sigura", unsure.ToString());
            Assert.Null(vm.Rows[2].WhereFrom);
        });

    [Fact]
    public Task R005_TypingInTheFieldSelectsTheText()
        => _sta.InvokeAsync(async () =>
        {
            MainViewModel vm = await Opened();

            vm.OwnText = "tabara";

            Assert.Equal((false, true), (vm.ByDay, vm.ByText));
            Assert.Equal("Redenumeste 31 de poze", vm.RenameText);
            Assert.All(vm.Rows, r => Assert.StartsWith("tabara_", r.NewName, StringComparison.Ordinal));
        });

    /// <summary>The reason beside the field, an empty list, the button off; and back again.</summary>
    [Theory]
    [InlineData("", "Scrie un text.")]
    [InlineData("tabara/2026", "Un nume de fisier nu poate avea \\ / : * ? \" < > |")]
    [InlineData("nul. tabara", "Windows pastreaza numele dinaintea punctului pentru un dispozitiv")]
    public Task R005_ABadTextEmptiesTheListAndTurnsTheButtonOff(string typed, string reason)
        => _sta.InvokeAsync(async () =>
        {
            MainViewModel vm = await Opened();

            vm.OwnText = typed;

            Assert.Equal((reason, true, "", false, "Redenumeste"), (vm.TextProblem, vm.HasTextProblem, vm.ExamplePrefix, vm.CanRename, vm.RenameText));
            Assert.Empty(vm.Rows);
            Assert.Equal("", vm.Summary);

            vm.ByDay = true;
            Assert.Equal(("", false, 31, true), (vm.TextProblem, vm.HasTextProblem, vm.Rows.Count, vm.CanRename));
        });

    /// <summary>Changing the choice or the text makes the list again without reading the photos.</summary>
    [Fact]
    public Task R007_TheListFollowsTheChoiceWithoutReadingThePhotosAgain()
        => _sta.InvokeAsync(async () =>
        {
            int read = 0;
            var vm = new MainViewModel
            {
                ReadFolder = (_, _, _) =>
                {
                    read++;
                    return MockupFolder.InMemory();
                },
            };
            await vm.Open(@"E:\Poze");
            var raised = new List<string?>();
            vm.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

            foreach (string typed in "s se ses".Split(' '))
            {
                vm.OwnText = typed;
                Assert.Equal(typed + "_DSC_0141.NEF", vm.Rows.First(r => r.Name == "DSC_0141.NEF").NewName);
            }

            vm.ByDay = true;
            Assert.Equal(27, vm.Rows.Count(r => r.IsRenamed));
            Assert.Equal(1, read);
            Assert.Superset(new HashSet<string?> { "Rows", "Summary", "RenameText", "CanRename", "ExamplePrefix" }, raised.ToHashSet());
        });

    /// <summary>The way through: the list, the rename with one photo open elsewhere, the old names back,
    /// and the list again with the choice as it was.</summary>
    [Fact]
    public Task R010_ARenameAndItsWayBack()
        => _sta.InvokeAsync(async () =>
        {
            using var ws = new TempWorkspace();
            MockupFolder.WriteTo(ws);
            string[] before = Directory.GetFiles(ws.Dir);
            var vm = new MainViewModel();
            await vm.Open(ws.Dir);
            vm.OwnText = "sesinuea1";

            using (new FileStream(ws.FilePath("DSC_0152.NEF"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                await vm.Rename();
            }

            Assert.Equal((Screen.Done, "30 de poze redenumite, 1 nu s-a putut", true), (vm.Screen, vm.Headline, vm.CanPutBack));
            Assert.Equal(("DSC_0152.NEF", RowTone.Failed, false), (vm.Rows[0].Name, vm.Rows[0].Tone, vm.Rows[0].IsRenamed));
            Assert.Contains(ws.FilePath("sesinuea1_DSC_0150.NEF.xmp"), Directory.GetFiles(ws.Dir));
            // There is nothing to rename from here: the list is behind.
            await vm.Rename();
            Assert.Equal(Screen.Done, vm.Screen);

            await vm.PutBack();

            Assert.Equal((Screen.List, true, "sesinuea1", "Redenumeste 31 de poze"), (vm.Screen, vm.ByText, vm.OwnText, vm.RenameText));
            Assert.False(vm.CanPutBack);
            Assert.Equal(before, Directory.GetFiles(ws.Dir));

            // And the typing mistake can be put right.
            vm.OwnText = "sesiunea1";
            await vm.Rename();
            Assert.Equal("31 de poze redenumite", vm.Headline);
        });

    /// <summary>What could not be put back is said, and the button stays for another try.</summary>
    [Fact]
    public Task R010_AWayBackThatFailsForAPhotoKeepsTheButton()
        => _sta.InvokeAsync(async () =>
        {
            using var ws = new TempWorkspace();
            MockupFolder.WriteTo(ws);
            var vm = new MainViewModel();
            await vm.Open(ws.Dir);
            await vm.Rename();
            ws.WriteFile("Panorama.jpg", [1]);

            await vm.PutBack();
            Assert.Equal((Screen.Done, "26 de poze au din nou numele vechi, 1 nu s-a putut", true), (vm.Screen, vm.Headline, vm.CanPutBack));
            Assert.Equal("Numele vechi exista deja", vm.Rows[0].Status);

            File.Delete(ws.FilePath("Panorama.jpg"));
            await vm.PutBack();
            Assert.Equal((Screen.List, false), (vm.Screen, vm.CanPutBack));
        });

    /// <summary>The new name is shown for a photo that has it on the disk, whatever happened to its <c>.xmp</c> file.</summary>
    [Fact]
    public void R010_ARowShowsTheNewNameOnlyOfAPhotoThatHasIt()
    {
        var planned = new PlannedPhoto(new Photo("a.jpg", new PhotoDate(null, DateSource.None, null), ["a.jpg.xmp"]), "x_", PlanStatus.WillRename);
        var photo = new NameChange("a.jpg", "x_a.jpg");
        var xmp = new NameChange("a.jpg.xmp", "x_a.jpg.xmp");

        Assert.Equal("x_a.jpg", new PhotoRow(new PhotoResult(planned, Outcome.HalfRenamed, [photo], RenameFailure.OpenElsewhere, OnXmp: true)).NewName);
        Assert.Null(new PhotoRow(new PhotoResult(planned, Outcome.HalfRenamed, [xmp], RenameFailure.OpenElsewhere, OnXmp: true)).NewName);
        Assert.Null(new PhotoRow(new PhotoResult(planned, Outcome.NotPutBack, [xmp], RenameFailure.OpenElsewhere, OnXmp: true)).NewName);
    }

    /// <summary>Nothing renamed, nothing to put back: no button.</summary>
    [Fact]
    public Task R010_WhenNoPhotoWasRenamedThereIsNothingToPutBack()
        => _sta.InvokeAsync(async () =>
        {
            using var ws = new TempWorkspace();
            ws.WriteFile("a.jpg", PhotoFiles.Jpeg("2026:08:12 19:00:00"));
            var vm = new MainViewModel();
            await vm.Open(ws.Dir);
            File.Delete(ws.FilePath("a.jpg"));

            await vm.Rename();

            Assert.Equal(("0 poze redenumite, 1 nu s-a putut", false, "Pozele in sine nu s-au schimbat."), (vm.Headline, vm.CanPutBack, vm.DoneNote));
        });

    [Theory]
    [InlineData(0, 0, "Folderul e gol.", "The folder is empty.")]
    [InlineData(1, 0, "Are 1 fisier, dar nu e poza.", "It holds 1 file, which is not a photo.")]
    [InlineData(20, 0, "Are 20 de fisiere, dar niciunul nu e poza.", "It holds 20 files, none of them a photo.")]
    [InlineData(0, 1, "Are 1 folder si niciun fisier. PhotoRenamer nu se uita", "It holds 1 folder and no file. PhotoRenamer does not look")]
    [InlineData(12, 3, "Are 3 foldere si 12 fisiere, dar niciunul nu e poza. PhotoRenamer nu se uita", "It holds 3 folders and 12 files, none of them a photo. PhotoRenamer does not look")]
    public Task R002_AFolderWithoutPhotosSaysWhatItHolds(int files, int folders, string romanian, string english)
        => _sta.InvokeAsync(async () =>
        {
            var vm = new MainViewModel { ReadFolder = (path, _, _) => new PhotoFolder(path, [], new HashSet<string>(), files, folders) };

            await vm.Open(@"E:\Poze");

            Assert.Equal((Screen.Problem, "In folderul asta nu sunt poze"), (vm.Screen, vm.ProblemTitle));
            Assert.StartsWith(romanian, vm.ProblemText, StringComparison.Ordinal);
            using IDisposable _ = Ui.Use(UiLanguage.English);
            Assert.StartsWith(english, Texts.WithoutPhotos(files, folders), StringComparison.Ordinal);
        });

    /// <summary>A folder that cannot be read says why, and another one can be chosen.</summary>
    [Fact]
    public Task R002_AFolderThatCannotBeReadSaysWhy()
        => _sta.InvokeAsync(async () =>
        {
            using var ws = new TempWorkspace();
            var vm = new MainViewModel();

            await vm.Open(ws.FilePath("gone"));
            Assert.Equal((Screen.Problem, "Folderul asta nu se poate citi", "Nu mai exista."), (vm.Screen, vm.ProblemTitle, vm.ProblemText));

            await vm.Open(ws.WriteFile("a.jpg", [1]));
            Assert.StartsWith("Windows spune: ", vm.ProblemText, StringComparison.Ordinal);

            MockupFolder.WriteTo(ws);
            await vm.Open(ws.Dir);
            Assert.Equal(Screen.List, vm.Screen);
        });

    /// <summary>The window's thread stays free while the photos are read, and the counts reach it.</summary>
    [Fact]
    public Task R012_TheReadingRunsOffTheWindowsThreadAndShowsItsCounts()
        => _sta.InvokeAsync(async () =>
        {
            int window = Environment.CurrentManagedThreadId, reader = 0;
            using var go = new ManualResetEventSlim();
            var vm = new MainViewModel
            {
                ShowProgressAfter = TimeSpan.Zero,
                ReadFolder = (_, progress, _) =>
                {
                    reader = Environment.CurrentManagedThreadId;
                    progress.Report(new PhotoProgress(212, 430));
                    go.Wait(TimeSpan.FromSeconds(20), CancellationToken.None);
                    return MockupFolder.InMemory();
                },
            };

            Task opening = vm.Open(@"E:\Poze");
            for (int i = 0; i < 500 && vm.ProgressDone != 212; i++)
            {
                await Task.Delay(10);   // the window's thread goes on meanwhile
            }

            Assert.Equal((Screen.Busy, 212, 430, "212 din 430"), (vm.Screen, vm.ProgressDone, vm.ProgressTotal, vm.ProgressText));
            Assert.NotEqual(window, reader);
            go.Set();
            await opening;
            Assert.Equal(Screen.List, vm.Screen);
        });

    /// <summary>A run that ends at once goes from one view to the next without the progress between them.</summary>
    [Fact]
    public Task R012_AShortRunDoesNotFlashItsProgress()
        => _sta.InvokeAsync(async () =>
        {
            var vm = new MainViewModel { ReadFolder = (_, _, _) => MockupFolder.InMemory(), ShowProgressAfter = TimeSpan.FromSeconds(20) };
            var seen = new List<Screen>();
            vm.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.Screen))
                {
                    seen.Add(vm.Screen);
                }
            };

            await vm.Open(@"E:\Poze");

            Assert.Equal([Screen.List], seen);
        });
}
