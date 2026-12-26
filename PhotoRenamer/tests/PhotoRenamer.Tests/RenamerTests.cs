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

using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.RegularExpressions;
using NLog;
using PhotoRenamer.Core;

namespace PhotoRenamer.Tests;

/// <summary>
/// The rename (R-008), the <c>.xmp</c> files that go with their photos (R-009), the old names put
/// back (R-010) and the lines of both in the log (R-016). Every file is made by the tests in a temp
/// folder; after each run the contents and the modified dates are compared with those before it.
/// </summary>
public class RenamerTests
{
    /// <summary>Every file of a folder: its name, its contents' hash and its modified date.</summary>
    private static Dictionary<string, (string Hash, DateTime Modified)> Snapshot(TempWorkspace ws)
        => new DirectoryInfo(ws.Dir).GetFiles().ToDictionary(f => f.Name, f => (Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f.FullName))), f.LastWriteTimeUtc));

    /// <summary>Asserts that a folder holds what it held before, under the names expected and no other.</summary>
    /// <param name="before">The folder before.</param>
    /// <param name="ws">The folder now.</param>
    /// <param name="renamed">The old and the new name of each file that should have changed its name.</param>
    private static void AssertOnlyTheNamesChanged(Dictionary<string, (string Hash, DateTime Modified)> before, TempWorkspace ws, params (string From, string To)[] renamed)
    {
        Dictionary<string, string> to = renamed.ToDictionary(r => r.From, r => r.To);
        Dictionary<string, (string, DateTime)> expected = before.ToDictionary(f => to.GetValueOrDefault(f.Key, f.Key), f => f.Value);
        Dictionary<string, (string Hash, DateTime Modified)> now = Snapshot(ws);
        Assert.Equal(expected.OrderBy(f => f.Key, StringComparer.Ordinal), now.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => KeyValuePair.Create(f.Key, (f.Value.Hash, f.Value.Modified))));
    }

    /// <summary>Writes photos with a capture date of 2026-08-12, each with contents and a modified date of its own.</summary>
    private static void Photos(TempWorkspace ws, params string[] names)
    {
        for (int i = 0; i < names.Length; i++)
        {
            byte[] file = [.. PhotoFiles.Jpeg("2026:08:12 23:50:00"), .. System.Text.Encoding.UTF8.GetBytes(names[i])];
            File.SetLastWriteTime(ws.WriteFile(names[i], file), new DateTime(2026, 9, 3, 10, i, 0));
        }
    }

    private static RenamePlan Plan(TempWorkspace ws, string? text = null)
        => new(PhotoFolder.Read(ws.Dir, null, CancellationToken.None), text == null ? Prefix.Day : Assert.IsType<Prefix>(Prefix.FromText(text, out _)));

    private static RenameResult Rename(RenamePlan plan) => Renamer.Rename(plan, null, CancellationToken.None);

    private static RenameResult PutBack(RenameResult result) => Renamer.PutBack(result, null, CancellationToken.None);

    private static FileStream HoldOpen(string path) => new(path, FileMode.Open, FileAccess.Read, FileShare.Read);

    private static string[] Said(RenameResult result) => result.Rows.Select(r => r.Planned.Photo.Name + ": " + Texts.Status(r)).ToArray();

    private sealed class Told(Action<PhotoProgress> told) : IProgress<PhotoProgress>
    {
        public void Report(PhotoProgress value) => told(value);
    }

    // ---------------------------------------------------------------- R-008: the rename

    [Fact]
    public void R008_TheListedPhotosGetTheirNewNamesAndNothingElseChanges()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "DSC_0141.JPG", "DSC_0142.JPG", "20260812_DSC_0139.JPG");
        ws.WriteFile("note.txt", [1]);
        var before = Snapshot(ws);

        RenameResult result = Rename(Plan(ws));

        AssertOnlyTheNamesChanged(before, ws, ("DSC_0141.JPG", "20260812_DSC_0141.JPG"), ("DSC_0142.JPG", "20260812_DSC_0142.JPG"));
        Assert.Equal((2, 0), (result.Succeeded, result.Failed));
        Assert.Equal("2 poze redenumite", Texts.Headline(result));
        Assert.Equal(["20260812_DSC_0139.JPG: Are deja prefixul", "DSC_0141.JPG: Redenumita", "DSC_0142.JPG: Redenumita"], Said(result));
    }

    /// <summary>The whole folder of the mockup, on files: 27 photos renamed, the <c>.xmp</c> of one with it.</summary>
    [Fact]
    public void R008_TheMockupsFolderIsRenamedAndPutBack()
    {
        using var ws = new TempWorkspace();
        MockupFolder.WriteTo(ws);
        var before = Snapshot(ws);
        RenamePlan plan = Plan(ws);
        Assert.Equal("In folder: 31 de poze. 27 se redenumesc (1 cu data nesigura), 3 au deja prefixul, 1 nu se poate redenumi, prima in lista.", Texts.Summary(plan));

        RenameResult result = Rename(plan);

        Assert.Equal((27, 0), (result.Succeeded, result.Failed));
        (string, string)[] renamed = plan.Rows.Where(r => r.WillBeRenamed).SelectMany(r => r.Photo.Xmp.Prepend(r.Photo.Name).Select(n => (n, r.Prefix + n))).ToArray();
        Assert.Equal(28, renamed.Length);
        AssertOnlyTheNamesChanged(before, ws, renamed);
        // Run again on the renamed folder: nothing left to rename (ADR 0006).
        Assert.Equal(0, Plan(ws).ToRename);

        RenameResult back = PutBack(result);
        Assert.Equal((27, 0), (back.Succeeded, back.Failed));
        AssertOnlyTheNamesChanged(before, ws);
    }

    /// <summary>The example of R-008: taken at the time of the list, so it is not even tried.</summary>
    [Fact]
    public void R008_APhotoWhoseNewNameIsTakenKeepsItsName()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "DSC_0143.JPG", "20260812_DSC_0143.JPG");
        var before = Snapshot(ws);

        RenameResult result = Rename(Plan(ws));

        AssertOnlyTheNamesChanged(before, ws);
        Assert.Equal("DSC_0143.JPG: Numele nou exista deja", Said(result)[0]);
    }

    /// <summary>The name is taken after the list was made, in another letter case and by a folder too:
    /// Windows refuses the change, nothing is overwritten, the others are renamed all the same.</summary>
    [Fact]
    public void R008_ANameTakenAfterTheListIsNeverOverwritten()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg", "c.jpg");
        RenamePlan plan = Plan(ws);
        ws.WriteFile("20260812_A.JPG", [7, 7, 7]);
        Directory.CreateDirectory(ws.FilePath("20260812_b.jpg"));
        var before = Snapshot(ws);

        RenameResult result = Rename(plan);

        AssertOnlyTheNamesChanged(before, ws, ("c.jpg", "20260812_c.jpg"));
        Assert.Equal(["a.jpg: Numele nou exista deja", "b.jpg: Numele nou exista deja", "c.jpg: Redenumita"], Said(result));
        Assert.Equal("1 poza redenumita, 2 nu s-au putut", Texts.Headline(result));
    }

    [Fact]
    public void R008_APhotoOpenInAnotherProgramKeepsItsNameAndSaysWhy()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg", "c.jpg");
        var before = Snapshot(ws);
        RenamePlan plan = Plan(ws);

        RenameResult result;
        using (HoldOpen(ws.FilePath("b.jpg")))
        {
            result = Rename(plan);
        }

        AssertOnlyTheNamesChanged(before, ws, ("a.jpg", "20260812_a.jpg"), ("c.jpg", "20260812_c.jpg"));
        Assert.Equal(["b.jpg: Neredenumita: e deschisa in alt program", "a.jpg: Redenumita", "c.jpg: Redenumita"], Said(result));
        Assert.Equal("2 poze redenumite, 1 nu s-a putut", Texts.Headline(result));
        using IDisposable english = Ui.Use(UiLanguage.English);
        Assert.Equal("b.jpg: Not renamed: open in another program", Said(result)[0]);
        Assert.Equal("2 photos renamed, 1 could not be", Texts.Headline(result));
    }

    [Fact]
    public void R008_APhotoThatIsGoneSaysSo()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg");
        RenamePlan plan = Plan(ws);
        File.Delete(ws.FilePath("a.jpg"));

        RenameResult result = Rename(plan);

        Assert.Equal(["a.jpg: Neredenumita: nu mai e in folder", "b.jpg: Redenumita"], Said(result));
        Assert.Equal(["20260812_b.jpg"], Snapshot(ws).Keys);
    }

    /// <summary>The whole folder is gone, a card pulled out: every photo says so and nothing is thrown.</summary>
    [Fact]
    public void R008_AFolderThatIsGoneThrowsNothing()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg");
        RenamePlan plan = Plan(ws);
        Directory.Delete(ws.Dir, recursive: true);

        RenameResult result = Rename(plan);

        Assert.Equal((0, 2), (result.Succeeded, result.Failed));
        Assert.All(result.Rows, r => Assert.Equal(RenameFailure.Gone, r.Failure));
        Assert.Equal("0 poze redenumite, 2 nu s-au putut", Texts.Headline(result));
        Assert.False(result.CanPutBack);
    }

    /// <summary>A photo marked read-only is renamed like any other: its contents are not touched.</summary>
    [Fact]
    public void R008_AReadOnlyPhotoIsRenamed()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg");
        File.SetAttributes(ws.FilePath("a.jpg"), FileAttributes.ReadOnly);

        Assert.Equal(1, Rename(Plan(ws)).Succeeded);

        Assert.True(File.GetAttributes(ws.FilePath("20260812_a.jpg")).HasFlag(FileAttributes.ReadOnly));
        File.SetAttributes(ws.FilePath("20260812_a.jpg"), FileAttributes.Normal);
    }

    /// <summary>A stop, from the window's close, lets the photo in hand finish, its <c>.xmp</c> file
    /// included, and leaves the rest.</summary>
    [Fact]
    public void R008_AStopFinishesThePhotoInHandAndLeavesTheRest()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg", "c.jpg", "d.jpg");
        ws.WriteFile("b.jpg.xmp", [1]);
        var before = Snapshot(ws);
        RenamePlan plan = Plan(ws);
        using var stop = new CancellationTokenSource();
        using var log = LogCapture.Start();
        log.At("renamed b.jpg ", stop.Cancel);   // in the middle of the second photo

        RenameResult result = Renamer.Rename(plan, null, stop.Token);

        AssertOnlyTheNamesChanged(before, ws, ("a.jpg", "20260812_a.jpg"), ("b.jpg", "20260812_b.jpg"), ("b.jpg.xmp", "20260812_b.jpg.xmp"));
        Assert.Equal((2, 2), (result.Succeeded, result.Failed));
        Assert.Matches(@"^rename stopped by the user: 2 renamed, 2 not, in \d+ ms$", log.Messages[^1]);
    }

    /// <summary>A name that Windows reads as a device, <c>nul</c> here, never reaches it, whoever asks for
    /// it: <c>File.Move</c> would copy the photo into the device and delete the photo.</summary>
    [Fact]
    public void R008_ANameThatIsADeviceLosesNoPhoto()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg");
        var before = Snapshot(ws);
        PhotoFolder folder = PhotoFolder.Read(ws.Dir, null, CancellationToken.None);
        // Windows 11 reads nul._a.jpg as the file it says it is.
        bool device = !Path.GetFullPath(ws.FilePath("nul._a.jpg")).Equals(ws.FilePath("nul._a.jpg"), StringComparison.OrdinalIgnoreCase);
        // The prefix refuses such a text (R-005), so the change of name is given to the way back.
        PhotoResult[] rows = folder.Photos.Select(p => new PhotoResult(new PlannedPhoto(p, "x_", PlanStatus.WillRename), Outcome.Renamed,
            [new NameChange(p.Name == "a.jpg" ? "nul._a.jpg" : "c.jpg", p.Name)])).ToArray();

        RenameResult result = PutBack(new RenameResult(folder, rows, putBack: false));

        AssertOnlyTheNamesChanged(before, ws, ("a.jpg", device ? "a.jpg" : "nul._a.jpg"), ("b.jpg", "c.jpg"));
        Assert.Equal(device ? (1, 1) : (2, 0), (result.Succeeded, result.Failed));
        Assert.Equal(device ? "Nu s-a putut: eroarea Windows 123" : "Are din nou numele vechi", Texts.Status(result.Rows[0]));
    }

    /// <summary>A folder given as a device path, <c>\\.\C:\...</c>, holds files like any other.</summary>
    [Fact]
    public void R008_AFolderGivenAsADevicePathIsRenamedToo()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg");
        var before = Snapshot(ws);

        RenameResult result = Rename(new RenamePlan(PhotoFolder.Read(@"\\.\" + ws.Dir, null, CancellationToken.None), Prefix.Day));

        Assert.Equal((1, 0), (result.Succeeded, result.Failed));
        AssertOnlyTheNamesChanged(before, ws, ("a.jpg", "20260812_a.jpg"));
    }

    /// <summary>
    /// The folder can no longer be listed, so nobody knows whether an <c>.xmp</c> file was written since:
    /// no name is changed, in either direction, and every photo says why (ADR 0010).
    /// </summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public void R009_WhenTheFolderCannotBeListedAgainNoNameIsChanged()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg");
        RenamePlan plan = Plan(ws);
        RenameResult renamed = Rename(plan);
        PutBack(renamed);
        ws.WriteFile("a.jpg.xmp", [1]);
        var before = Snapshot(ws);
        var folder = new DirectoryInfo(ws.Dir);
        var noList = new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.ListDirectory, AccessControlType.Deny);
        DirectorySecurity rights = folder.GetAccessControl(AccessControlSections.Access);
        rights.AddAccessRule(noList);
        folder.SetAccessControl(rights);
        RenameResult result, back;
        try
        {
            using var log = LogCapture.Start();
            result = Rename(plan);
            back = PutBack(renamed);
            Assert.Equal(2, log.Events.Count(e => e.Level == LogLevel.Warn && e.Exception is UnauthorizedAccessException));
        }
        finally
        {
            rights.RemoveAccessRule(noList);
            folder.SetAccessControl(rights);
        }

        AssertOnlyTheNamesChanged(before, ws);
        Assert.Equal(["a.jpg: Neredenumita: Windows nu da voie", "b.jpg: Neredenumita: Windows nu da voie"], Said(result));
        Assert.Equal((0, 2, true), (back.Succeeded, back.Failed, back.CanPutBack));
    }

    [Fact]
    public void R012_TheRenameSaysHowManyAreDone()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg", "20260812_c.jpg");
        var seen = new List<PhotoProgress>();

        Renamer.Rename(Plan(ws), new Told(seen.Add), CancellationToken.None);

        Assert.Equal([new(0, 2), new(1, 2), new(2, 2)], seen);
    }

    // ---------------------------------------------------------------- R-009: both or neither

    /// <summary>The example of R-009, with a second <c>.xmp</c> file of the other form.</summary>
    [Fact]
    public void R009_TheXmpFilesGetTheSamePrefix()
    {
        using var ws = new TempWorkspace();
        ws.WriteFile("IMG_7278.CR2", PhotoFiles.Tiff("2026:08:12 19:00:00"));
        ws.WriteFile("IMG_7278.CR2.xmp", [1]);
        ws.WriteFile("IMG_7278.xmp", [2]);
        ws.WriteFile("IMG_9999.xmp", [3]);   // of no photo
        var before = Snapshot(ws);

        RenameResult result = Rename(Plan(ws));

        AssertOnlyTheNamesChanged(before, ws, ("IMG_7278.CR2", "20260812_IMG_7278.CR2"),
            ("IMG_7278.CR2.xmp", "20260812_IMG_7278.CR2.xmp"), ("IMG_7278.xmp", "20260812_IMG_7278.xmp"));
        PutBack(result);
        AssertOnlyTheNamesChanged(before, ws);
    }

    [Theory]
    [InlineData("open", "Neredenumita: .xmp e deschis in alt program")]
    [InlineData("gone", "Neredenumita: .xmp nu mai e in folder")]
    [InlineData("taken", "Numele nou al .xmp exista deja")]
    public void R009_WhenTheXmpFileCannotBeRenamedThePhotoKeepsItsName(string trouble, string said)
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg");
        ws.WriteFile("a.jpg.xmp", [1]);
        ws.WriteFile("a.xmp", [2]);
        RenamePlan plan = Plan(ws);
        if (trouble == "gone")
        {
            File.Delete(ws.FilePath("a.xmp"));
        }
        else if (trouble == "taken")
        {
            ws.WriteFile("20260812_a.xmp", [9]);
        }

        var before = Snapshot(ws);
        using FileStream? held = trouble == "open" ? HoldOpen(ws.FilePath("a.xmp")) : null;

        RenameResult result = Rename(plan);

        AssertOnlyTheNamesChanged(before, ws, ("b.jpg", "20260812_b.jpg"));
        Assert.Equal(["a.jpg: " + said, "b.jpg: Redenumita"], Said(result));
        Assert.Empty(result.Rows[0].Changed);
    }

    /// <summary>The photo's old name cannot be given back either, held open the moment it changed:
    /// the window says what is on the disk, and putting the names back later still works.</summary>
    [Fact]
    public void R009_APhotoThatCannotBeTakenBackIsSaidAsItIs()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg");
        ws.WriteFile("a.jpg.xmp", [1]);
        var before = Snapshot(ws);
        RenamePlan plan = Plan(ws);
        FileStream? photo = null;
        RenameResult result;
        using (HoldOpen(ws.FilePath("a.jpg.xmp")))
        using (var log = LogCapture.Start())
        {
            log.At("renamed a.jpg ", () => photo = HoldOpen(ws.FilePath("20260812_a.jpg")));
            result = Rename(plan);
            Assert.Contains(log.Events, e => e.Level == LogLevel.Error && e.Message.StartsWith("not taken back 20260812_a.jpg -> a.jpg (OpenElsewhere)", StringComparison.Ordinal));
        }

        Assert.NotNull(photo);
        photo.Dispose();
        AssertOnlyTheNamesChanged(before, ws, ("a.jpg", "20260812_a.jpg"));
        Assert.Equal(["a.jpg: Redenumita, dar fisierul .xmp nu"], Said(result));
        Assert.Equal((0, 1, true), (result.Succeeded, result.Failed, result.CanPutBack));

        PutBack(result);
        AssertOnlyTheNamesChanged(before, ws);
    }

    /// <summary>The other half: the photo is given its old name back, and an <c>.xmp</c> file that had
    /// changed cannot be. The row says what is on the disk.</summary>
    [Fact]
    public void R009_AnXmpFileThatCannotBeTakenBackIsSaidAsItIs()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg");
        ws.WriteFile("a.jpg.xmp", [1]);
        ws.WriteFile("a.xmp", [2]);
        var before = Snapshot(ws);
        RenamePlan plan = Plan(ws);
        FileStream? xmp = null;
        RenameResult result;
        using (HoldOpen(ws.FilePath("a.xmp")))
        using (var log = LogCapture.Start())
        {
            log.At("renamed a.jpg.xmp ", () => xmp = HoldOpen(ws.FilePath("20260812_a.jpg.xmp")));
            result = Rename(plan);
        }

        Assert.NotNull(xmp);
        xmp.Dispose();
        AssertOnlyTheNamesChanged(before, ws, ("a.jpg.xmp", "20260812_a.jpg.xmp"));
        Assert.Equal(["a.jpg: Neredenumita, dar fisierul .xmp da"], Said(result));
        Assert.False(result.Rows[0].HasNewName);

        PutBack(result);
        AssertOnlyTheNamesChanged(before, ws);
    }

    /// <summary>A photo editor writes an <c>.xmp</c> file while the list is on the screen: it goes with its
    /// photo (ADR 0010), the one of a photo that keeps its name stays, and the way back takes it along.</summary>
    [Fact]
    public void R009_AnXmpFileWrittenAfterTheListGoesWithItsPhoto()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.CR2", "a.JPG", "b.jpg", "20260812_c.jpg");
        ws.WriteFile("b.jpg.xmp", [1]);
        RenamePlan plan = Plan(ws);
        ws.WriteFile("a.CR2.xmp", [2]);
        ws.WriteFile("a.xmp", [3]);            // of the raw photo, not of the JPG
        ws.WriteFile("b.xmp", [4]);            // a second one
        ws.WriteFile("20260812_c.jpg.xmp", [5]);
        ws.WriteFile("d.xmp", [6]);            // of no photo
        var before = Snapshot(ws);

        RenameResult result = Rename(plan);

        AssertOnlyTheNamesChanged(before, ws, ("a.CR2", "20260812_a.CR2"), ("a.CR2.xmp", "20260812_a.CR2.xmp"), ("a.xmp", "20260812_a.xmp"),
            ("a.JPG", "20260812_a.JPG"), ("b.jpg", "20260812_b.jpg"), ("b.jpg.xmp", "20260812_b.jpg.xmp"), ("b.xmp", "20260812_b.xmp"));
        Assert.Equal((3, 0), (result.Succeeded, result.Failed));
        Assert.Equal(2, result.Rows.Single(r => r.Planned.Photo.Name == "a.CR2").Planned.Photo.Xmp.Count);

        RenameResult back = PutBack(result);

        AssertOnlyTheNamesChanged(before, ws);
        Assert.Equal(["a.CR2.xmp", "a.xmp"], back.Folder.Photos.Single(p => p.Name == "a.CR2").Xmp);
        Assert.Contains("a.xmp", back.Folder.Names);
    }

    /// <summary>Both or neither holds for it too: open in the editor that wrote it, it keeps the photo's name.</summary>
    [Fact]
    public void R009_AnXmpFileWrittenAfterTheListKeepsThePhotosNameWhenItCannotBeRenamed()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg");
        RenamePlan plan = Plan(ws);
        ws.WriteFile("a.jpg.xmp", [1]);
        var before = Snapshot(ws);

        RenameResult result;
        using (HoldOpen(ws.FilePath("a.jpg.xmp")))
        {
            result = Rename(plan);
        }

        AssertOnlyTheNamesChanged(before, ws);
        Assert.Equal(["a.jpg: Neredenumita: .xmp e deschis in alt program"], Said(result));
    }

    // ---------------------------------------------------------------- R-010: the old names back

    /// <summary>The editor opened the renamed photo and wrote an <c>.xmp</c> file by its new name: the way
    /// back gives it the photo's old name too, at the second try when the first one fails (ADR 0010).</summary>
    [Fact]
    public void R010_AnXmpFileWrittenAfterTheRenameGoesBackWithItsPhoto()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg");
        ws.WriteFile("b.jpg.xmp", [1]);
        RenameResult renamed = Rename(Plan(ws));
        ws.WriteFile("20260812_a.jpg.xmp", [2]);
        ws.WriteFile("20260812_b.xmp", [3]);
        var before = Snapshot(ws);

        RenameResult back;
        using (HoldOpen(ws.FilePath("20260812_a.jpg.xmp")))
        {
            back = PutBack(renamed);
        }

        AssertOnlyTheNamesChanged(before, ws, ("20260812_b.jpg", "b.jpg"), ("20260812_b.jpg.xmp", "b.jpg.xmp"), ("20260812_b.xmp", "b.xmp"));
        Assert.Equal(["a.jpg: Nu s-a putut: .xmp e deschis in alt program", "b.jpg: Are din nou numele vechi"], Said(back));

        RenameResult again = PutBack(back);
        Assert.Equal(["a.jpg", "a.jpg.xmp", "b.jpg", "b.jpg.xmp", "b.xmp"], Snapshot(ws).Keys.Order(StringComparer.Ordinal));
        Assert.False(again.CanPutBack);
        Assert.Equal(["a.jpg.xmp"], again.Folder.Photos[0].Xmp);
    }

    [Fact]
    public void R010_EveryOldNameComesBackAndTheListIsTheOneBefore()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "DSC_0141.JPG", "DSC_0142.JPG", "20260812_DSC_0139.JPG");
        ws.WriteFile("DSC_0141.JPG.xmp", [1]);
        var before = Snapshot(ws);
        RenamePlan plan = Plan(ws, "sesinuea1");
        RenameResult renamed = Rename(plan);
        Assert.True(renamed.CanPutBack);
        Assert.Contains("sesinuea1_DSC_0141.JPG", renamed.Folder.Photos.Select(p => p.Name));
        Assert.Contains("SESINUEA1_dsc_0141.jpg.xmp", renamed.Folder.Names);
        Assert.DoesNotContain("DSC_0141.JPG", renamed.Folder.Names);

        RenameResult back = PutBack(renamed);

        AssertOnlyTheNamesChanged(before, ws);
        Assert.Equal((3, 0, false), (back.Succeeded, back.Failed, back.CanPutBack));
        // The list of R-007 again, made without reading the photos a second time.
        Assert.Equal(plan.Rows.Select(r => (r.Photo.Name, r.Status, r.Prefix)),
                     new RenamePlan(back.Folder, plan.Prefix).Rows.Select(r => (r.Photo.Name, r.Status, r.Prefix)));
        Assert.Equal("3 poze au din nou numele vechi", Texts.Headline(back));
    }

    /// <summary>A photo that the rename could not change has its own name: it is no failure of the
    /// way back.</summary>
    [Fact]
    public void R010_APhotoThatWasNotRenamedIsLeftAlone()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg");
        var before = Snapshot(ws);
        RenamePlan plan = Plan(ws);
        RenameResult renamed;
        using (HoldOpen(ws.FilePath("a.jpg")))
        {
            renamed = Rename(plan);
        }

        RenameResult back = PutBack(renamed);

        AssertOnlyTheNamesChanged(before, ws);
        Assert.Equal((1, 0, false), (back.Succeeded, back.Failed, back.CanPutBack));
    }

    /// <summary>Under the rules of R-008: an old name taken meanwhile is not overwritten, the photo
    /// says so and comes first, and what is left can be tried again.</summary>
    [Fact]
    public void R010_AnOldNameTakenMeanwhileIsNotOverwritten()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg", "c.jpg");
        RenameResult renamed = Rename(Plan(ws));
        ws.WriteFile("b.jpg", [7, 7, 7]);
        var before = Snapshot(ws);

        RenameResult back = PutBack(renamed);

        AssertOnlyTheNamesChanged(before, ws, ("20260812_a.jpg", "a.jpg"), ("20260812_c.jpg", "c.jpg"));
        Assert.Equal(["b.jpg: Numele vechi exista deja", "a.jpg: Are din nou numele vechi", "c.jpg: Are din nou numele vechi"], Said(back));
        Assert.Equal("2 poze au din nou numele vechi, 1 nu s-a putut", Texts.Headline(back));
        using (Ui.Use(UiLanguage.English))
        {
            Assert.Equal("2 photos have their old names back, 1 does not", Texts.Headline(back));
        }

        Assert.True(back.CanPutBack);

        File.Delete(ws.FilePath("b.jpg"));
        RenameResult again = PutBack(back);
        Assert.Equal((3, 0, false), (again.Succeeded, again.Failed, again.CanPutBack));
        Assert.Equal(["a.jpg", "b.jpg", "c.jpg"], Snapshot(ws).Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void R010_AnOpenPhotoKeepsItsNewNameWithItsXmp()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg");
        ws.WriteFile("a.jpg.xmp", [1]);
        RenameResult renamed = Rename(Plan(ws));
        var before = Snapshot(ws);

        RenameResult back;
        using (HoldOpen(ws.FilePath("20260812_a.jpg.xmp")))
        {
            back = PutBack(renamed);
        }

        AssertOnlyTheNamesChanged(before, ws, ("20260812_b.jpg", "b.jpg"));
        Assert.Equal("a.jpg: Nu s-a putut: .xmp e deschis in alt program", Said(back)[0]);
        Assert.Equal(2, back.Rows[0].Changed.Count);
        PutBack(back);
        Assert.Equal(["a.jpg", "a.jpg.xmp", "b.jpg"], Snapshot(ws).Keys.Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// An <c>.xmp</c> file deleted since does not hold its photo: there is nothing to keep together any
    /// more. True of one the rename changed and of one that came later; neither is in the list again.
    /// </summary>
    [Fact]
    public void R010_AnXmpFileDeletedSinceDoesNotHoldItsPhoto()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg");
        ws.WriteFile("a.jpg.xmp", [1]);
        var before = Snapshot(ws);
        RenameResult renamed = Rename(Plan(ws));
        ws.WriteFile("20260812_b.jpg.xmp", [2]);
        using (HoldOpen(ws.FilePath("20260812_b.jpg.xmp")))
        using (HoldOpen(ws.FilePath("20260812_a.jpg")))
        {
            renamed = PutBack(renamed);
            Assert.Equal(0, renamed.Succeeded);
        }

        File.Delete(ws.FilePath("20260812_a.jpg.xmp"));
        File.Delete(ws.FilePath("20260812_b.jpg.xmp"));
        before.Remove("a.jpg.xmp");

        RenameResult back = PutBack(renamed);

        AssertOnlyTheNamesChanged(before, ws);
        Assert.Equal((2, 0, false), (back.Succeeded, back.Failed, back.CanPutBack));
        Assert.All(back.Folder.Photos, p => Assert.Empty(p.Xmp));
        Assert.DoesNotContain(back.Folder.Names, n => n.EndsWith(".xmp", StringComparison.Ordinal));
        // The list that comes back can be renamed again.
        Assert.Equal(2, Rename(new RenamePlan(back.Folder, Prefix.Day)).Succeeded);
    }

    /// <summary>The photo has its old name already and only its <c>.xmp</c> file was left behind; that one is
    /// deleted: every name is back, with nothing to do.</summary>
    [Fact]
    public void R010_WhenOnlyADeletedXmpFileWasLeftEveryNameIsBack()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg");
        PhotoFolder folder = PhotoFolder.Read(ws.Dir, null, CancellationToken.None);
        var planned = new PlannedPhoto(folder.Photos[0] with { Xmp = ["a.jpg.xmp"] }, "x_", PlanStatus.WillRename);
        var left = new PhotoResult(planned, Outcome.NotPutBack, [new NameChange("a.jpg.xmp", "x_a.jpg.xmp")], RenameFailure.OpenElsewhere, OnXmp: true);

        RenameResult back = PutBack(new RenameResult(folder, [left], putBack: true));

        Assert.Equal((1, 0, false), (back.Succeeded, back.Failed, back.CanPutBack));
        Assert.Equal(["a.jpg: Are din nou numele vechi"], Said(back));
    }

    /// <summary>Two files hold the edits of one photo, one by each name: nothing is overwritten and none
    /// is left behind, so the photo keeps its new name and says why, until one of the two is gone (ADR 0010).</summary>
    [Fact]
    public void R010_AnXmpFileWhoseOldNameIsTakenHoldsItsPhotoUntilOneIsGone()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg");
        RenameResult renamed = Rename(Plan(ws));
        ws.WriteFile("20260812_a.jpg.xmp", [1]);
        ws.WriteFile("a.jpg.xmp", [2]);
        var before = Snapshot(ws);

        RenameResult back = PutBack(renamed);

        AssertOnlyTheNamesChanged(before, ws);
        Assert.Equal(["a.jpg: Numele vechi al .xmp exista deja"], Said(back));

        File.Delete(ws.FilePath("20260812_a.jpg.xmp"));
        Assert.False(PutBack(back).CanPutBack);
        Assert.Equal(["a.jpg", "a.jpg.xmp"], Snapshot(ws).Keys.Order(StringComparer.Ordinal));
    }

    /// <summary>The list that comes back ties the <c>.xmp</c> files by the names of that moment, as a fresh
    /// reading does: what a photo had before the way back, or while others had their new names, no longer counts.</summary>
    private static void AssertTheFolderIsAsReadNow(TempWorkspace ws, RenameResult back)
    {
        Assert.False(back.CanPutBack);
        PhotoFolder read = PhotoFolder.Read(ws.Dir, null, CancellationToken.None);
        Assert.Equal(read.Photos.Select(p => p.Name + ": " + string.Join(", ", p.Xmp)), back.Folder.Photos.Select(p => p.Name + ": " + string.Join(", ", p.Xmp)));
        Assert.Equal(read.Names.Order(StringComparer.Ordinal), back.Folder.Names.Order(StringComparer.Ordinal));
    }

    /// <summary>A raw photo beside its JPG, which was not renamed. The editor writes the raw's <c>.xmp</c> file by
    /// its old name while only the JPG has that name; once the raw is back, the file is the raw's again and
    /// goes with it at the next rename.</summary>
    [Fact]
    public void R010_TheXmpFileOfARawIsItsOwnAgainOnceTheRawIsBack()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "DSC_0143.NEF", "DSC_0143.JPG", "20260812_DSC_0143.JPG");
        ws.WriteFile("DSC_0143.xmp", [1]);
        RenameResult back = Rename(Plan(ws));
        ws.WriteFile("DSC_0143.xmp", [2]);
        back = PutBack(back);
        Assert.Equal("DSC_0143.NEF: Numele vechi al .xmp exista deja", Said(back)[0]);
        File.Delete(ws.FilePath("20260812_DSC_0143.xmp"));

        back = PutBack(back);

        AssertTheFolderIsAsReadNow(ws, back);
        Assert.Equal(1, Rename(new RenamePlan(back.Folder, Prefix.Day)).Succeeded);
        Assert.Equal(["20260812_DSC_0143.JPG", "20260812_DSC_0143.NEF", "20260812_DSC_0143.xmp", "DSC_0143.JPG"], Snapshot(ws).Keys.Order(StringComparer.Ordinal));
    }

    /// <summary>A photo that got its name back at the first try loses its <c>.xmp</c> file before the second one,
    /// which another photo needs: the list no longer shows that file, and the photo can be renamed again.</summary>
    [Fact]
    public void R010_AnXmpFileDeletedBetweenTwoTriesIsNotInTheListThatComesBack()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg");
        ws.WriteFile("a.jpg.xmp", [1]);
        RenameResult back = Rename(Plan(ws));
        using (HoldOpen(ws.FilePath("20260812_b.jpg")))
        {
            back = PutBack(back);
        }

        File.Delete(ws.FilePath("a.jpg.xmp"));

        back = PutBack(back);

        AssertTheFolderIsAsReadNow(ws, back);
        Assert.Equal(2, Rename(new RenamePlan(back.Folder, Prefix.Day)).Succeeded);
    }

    /// <summary>Half renamed, the photo has its new name and its <c>.xmp</c> file the old one; the editor writes a
    /// second one and the first is deleted. The one that is left is in the list once.</summary>
    [Fact]
    public void R010_AHalfRenamedPhotoComesBackWithTheOneXmpFileThatIsLeft()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg");
        ws.WriteFile("a.jpg.xmp", [1]);
        RenamePlan plan = Plan(ws);
        FileStream? photo = null;
        RenameResult back;
        using (HoldOpen(ws.FilePath("a.jpg.xmp")))
        using (var log = LogCapture.Start())
        {
            log.At("renamed a.jpg ", () => photo = HoldOpen(ws.FilePath("20260812_a.jpg")));
            back = Rename(plan);
        }

        photo!.Dispose();
        Assert.Equal(Outcome.HalfRenamed, back.Rows[0].Outcome);
        ws.WriteFile("20260812_a.jpg.xmp", [2]);
        File.Delete(ws.FilePath("a.jpg.xmp"));

        back = PutBack(back);

        AssertTheFolderIsAsReadNow(ws, back);
        Assert.Equal(1, Rename(new RenamePlan(back.Folder, Prefix.Day)).Succeeded);
    }

    /// <summary>Another program changes only the letter case of an extension, which is the same name to Windows: of
    /// a photo that was renamed and of one that was left alone. Each still has its <c>.xmp</c> file in the list.</summary>
    [Fact]
    public void R010_AnExtensionInAnotherLetterCaseLeavesTheXmpFileWithItsPhoto()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.NEF", "20260812_b.JPG");
        ws.WriteFile("a.xmp", [1]);
        ws.WriteFile("20260812_b.JPG.xmp", [2]);
        RenameResult renamed = Rename(Plan(ws));
        File.Move(ws.FilePath("20260812_a.NEF"), ws.FilePath("20260812_a.nef"));
        File.Move(ws.FilePath("20260812_b.JPG"), ws.FilePath("20260812_b.jpg"));

        RenameResult back = PutBack(renamed);

        Assert.Equal(["20260812_b.JPG: 20260812_b.JPG.xmp", "a.NEF: a.xmp"], back.Folder.Photos.Select(p => p.Name + ": " + string.Join(", ", p.Xmp)));
        Rename(new RenamePlan(back.Folder, Assert.IsType<Prefix>(Prefix.FromText("s", out _))));
        Assert.Equal(["s_20260812_b.JPG", "s_20260812_b.JPG.xmp", "s_a.NEF", "s_a.xmp"], Snapshot(ws).Keys.Order(StringComparer.Ordinal));
    }

    /// <summary>The same before the rename: an <c>.xmp</c> file written since goes with a photo whose extension
    /// is in another letter case by then.</summary>
    [Fact]
    public void R009_AnXmpFileWrittenAfterTheListFindsItsPhotoInAnyLetterCase()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.NEF");
        RenamePlan plan = Plan(ws);
        File.Move(ws.FilePath("a.NEF"), ws.FilePath("a.nef"));
        ws.WriteFile("a.xmp", [1]);

        Rename(plan);

        Assert.Equal(["20260812_a.NEF", "20260812_a.xmp"], Snapshot(ws).Keys.Order(StringComparer.Ordinal));
    }

    /// <summary>Two files for one photo when the folder is listed, and the one with the old name is deleted before the
    /// photo's turn: the one that is left is in the list once, and the photo can be renamed again.</summary>
    [Fact]
    public void R010_AnXmpFileDeletedDuringTheWayBackIsNotInTheListTwice()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg");
        RenameResult renamed = Rename(Plan(ws));
        ws.WriteFile("20260812_b.jpg.xmp", [1]);
        ws.WriteFile("b.jpg.xmp", [2]);
        RenameResult back;
        using (var log = LogCapture.Start())
        {
            log.At("put back 20260812_a.jpg ", () => File.Delete(ws.FilePath("b.jpg.xmp")));
            back = PutBack(renamed);
        }

        AssertTheFolderIsAsReadNow(ws, back);
        Assert.Equal(2, Rename(new RenamePlan(back.Folder, Prefix.Day)).Succeeded);
    }

    // ---------------------------------------------------------------- the words

    /// <summary>Each reason a photo keeps its name has words of its own, in both languages.</summary>
    [Fact]
    public void R008_EveryReasonHasItsOwnWordsInBothLanguages()
    {
        var planned = new PlannedPhoto(new Photo("a.jpg", new PhotoDate(null, DateSource.None, null), []), "x_", PlanStatus.WillRename);
        RenameFailure[] failures = Enum.GetValues<RenameFailure>().Where(f => f != RenameFailure.None).ToArray();
        foreach (Outcome outcome in new[] { Outcome.NotRenamed, Outcome.NotPutBack })
        {
            string[] romanian = failures.Select(f => Texts.Status(new PhotoResult(planned, outcome, [], f, WindowsError: 0x1F))).ToArray();
            using IDisposable english = Ui.Use(UiLanguage.English);
            string[] inEnglish = failures.Select(f => Texts.Status(new PhotoResult(planned, outcome, [], f, WindowsError: 0x1F))).ToArray();
            Assert.Equal(failures.Length * 2, romanian.Concat(inEnglish).Distinct().Count());
        }

        Assert.Equal("Neredenumita: cardul e protejat la scriere", Texts.Status(new PhotoResult(planned, Outcome.NotRenamed, [], RenameFailure.WriteProtected)));
        Assert.Equal("Neredenumita: eroarea Windows 31", Texts.Status(new PhotoResult(planned, Outcome.NotRenamed, [], RenameFailure.Other, WindowsError: unchecked((int)0x8007001F))));
        Assert.Equal("Neredenumita: eroarea Windows 0x80131620", Texts.Status(new PhotoResult(planned, Outcome.NotRenamed, [], RenameFailure.Other, WindowsError: unchecked((int)0x80131620))));
    }

    // ---------------------------------------------------------------- R-016: the lines

    [Fact]
    public void R016_EveryRenameEveryFailureAndEveryNamePutBackIsALine()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "DSC_0141.JPG", "DSC_0142.JPG", "DSC_0143.JPG", "20260812_DSC_0143.JPG");
        ws.WriteFile("DSC_0141.JPG.xmp", [1]);
        RenamePlan plan = Plan(ws);
        using var log = LogCapture.Start();

        RenameResult result;
        using (HoldOpen(ws.FilePath("DSC_0142.JPG")))
        {
            result = Rename(plan);
        }

        PutBack(result);

        string[] lines = log.Messages.Select(m => Regex.Replace(m, @"\d+ ms", "N ms")).ToArray();
        Assert.Equal(
        [
            "rename start in " + ws.Dir + ", prefix the day: WillRename 2, HasPrefix 1, NameTaken 1",
            "DSC_0143.JPG keeps its name: NameTaken",
            "renamed DSC_0141.JPG -> 20260812_DSC_0141.JPG",
            "renamed DSC_0141.JPG.xmp -> 20260812_DSC_0141.JPG.xmp",
            "not renamed DSC_0142.JPG -> 20260812_DSC_0142.JPG (OpenElsewhere)",
            "rename done: 1 renamed, 1 not, in N ms",
            "putting back the old names of 1 photos in " + ws.Dir,
            "put back 20260812_DSC_0141.JPG -> DSC_0141.JPG",
            "put back 20260812_DSC_0141.JPG.xmp -> DSC_0141.JPG.xmp",
            "putting back done: 1 put back, 0 not, in N ms",
        ], lines);
        LogCapture.Captured failure = Assert.Single(log.Events, e => e.Level == LogLevel.Warn);
        Assert.IsType<IOException>(failure.Exception);
        // The names are Info lines: a log at Info still holds the way back (ADR 0003).
        Assert.All(log.Events.Where(e => e.Message.Contains(" -> ", StringComparison.Ordinal) && e != failure), e => Assert.Equal(LogLevel.Info, e.Level));
    }

    /// <summary>The counts of a second try at the way back are its own, not those of the first one too.</summary>
    [Fact]
    public void R016_ASecondTryCountsItsOwnPhotos()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg", "b.jpg", "c.jpg");
        RenameResult back = Rename(Plan(ws));
        using (HoldOpen(ws.FilePath("20260812_a.jpg")))
        {
            back = PutBack(back);   // b and c are back
        }

        using var log = LogCapture.Start();
        PutBack(back);

        Assert.Equal("putting back the old names of 1 photos in " + ws.Dir, log.Messages[0]);
        Assert.Matches(@"^putting back done: 1 put back, 0 not, in \d+ ms$", log.Messages[^1]);
    }

    /// <summary>The <c>.xmp</c> files that go along though the list did not have them are named (ADR 0010).</summary>
    [Fact]
    public void R016_AnXmpFileWrittenAfterTheListIsALine()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg");
        RenamePlan plan = Plan(ws);
        ws.WriteFile("a.jpg.xmp", [1]);
        using var log = LogCapture.Start();

        Rename(plan);

        Assert.Contains("written since the folder was read: a.jpg.xmp", log.Messages);
    }

    [Fact]
    public void R016_TheTextOfThePrefixIsInTheLog()
    {
        using var ws = new TempWorkspace();
        Photos(ws, "a.jpg");
        RenamePlan plan = Plan(ws, "sesiunea1");
        using var log = LogCapture.Start();

        Rename(plan);

        Assert.Equal("rename start in " + ws.Dir + ", prefix the text 'sesiunea1_': WillRename 1", log.Messages[0]);
    }

    // ---------------------------------------------------------------- the rule "never at risk"

    /// <summary>
    /// The rule "The user's photos are never at risk", held to the source: one call of the program
    /// changes a name, without overwriting, and none deletes, copies or opens for writing a file; the
    /// log's own probe files are the one exception.
    /// </summary>
    [Fact]
    public void OnlyTheRenamerChangesAFileAndItNeverOverwrites()
    {
        string root = Path.Combine(TestData.FindRepoRoot(), "src");
        var changes = new Regex(@"\b(File|FileInfo|Directory|DirectoryInfo|FileSystem)\.(Move|Delete|Copy|Replace|Create\w*|Write\w*|Append\w*|OpenWrite|Open|Set\w+|Encrypt)\(|\.(MoveTo|CopyTo|Delete|OpenWrite)\(|FileAccess\.(Write|ReadWrite)|FileMode\.(Create\w*|Append|Truncate|OpenOrCreate)");
        string[] found = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !Regex.IsMatch(f, @"[\\/](bin|obj)[\\/]") && Path.GetFileName(f) != "LogSetup.cs")
            .SelectMany(f => changes.Matches(File.ReadAllText(f)).Select(m => Path.GetFileName(f) + ": " + m.Value))
            .ToArray();

        Assert.Equal(["Renamer.cs: File.Move("], found);
        Assert.Contains("overwrite: false);", File.ReadAllText(Path.Combine(root, "PhotoRenamer.Core", "Renaming", "Renamer.cs")), StringComparison.Ordinal);
    }
}
