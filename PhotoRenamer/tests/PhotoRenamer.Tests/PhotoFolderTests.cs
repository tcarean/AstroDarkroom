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

using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using NLog;
using PhotoRenamer.Core;

namespace PhotoRenamer.Tests;

/// <summary>What a folder holds (R-002), the <c>.xmp</c> files of its photos (R-009), and the lines
/// the reading leaves in the log (R-016), on folders the tests make in temp.</summary>
public class PhotoFolderTests
{
    private static PhotoFolder Read(string path) => PhotoFolder.Read(path, null, CancellationToken.None);

    private static void Files(TempWorkspace ws, params string[] names)
    {
        foreach (string name in names)
        {
            ws.WriteFile(name, [1, 2, 3]);
        }
    }

    [Fact]
    public void R002_APhotoIsAFileWithOneOfTheExtensionsInAnyLetterCase()
    {
        string[] photos =
        [
            "a.jpg", "b.jpeg", "c.heic", "d.heif", "e.nef", "f.nrw", "g.cr2", "h.cr3", "i.arw", "j.dng", "k.raf", "l.orf",
            "m.rw2", "n.pef", "o.srw", "P.JPG", "Q.Nef", "R.cR2",
        ];
        using var ws = new TempWorkspace();
        Files(ws, photos);
        Files(ws, "film.MOV", "film.mp4", "notes.txt", "image.png", "image.tif", "jpg", "a.jpg.bak");

        PhotoFolder folder = Read(ws.Dir);

        Assert.Equal(photos, folder.Photos.Select(p => p.Name));
        Assert.Equal(7, folder.OtherFiles);
        Assert.Equal(0, folder.Folders);
        Assert.Equal(ws.Dir, folder.FullPath);
    }

    [Fact]
    public void R002_TheFoldersInsideAreCountedAndNotRead()
    {
        using var ws = new TempWorkspace();
        Files(ws, "a.jpg", "b.txt");
        Directory.CreateDirectory(ws.FilePath("RAW"));
        Directory.CreateDirectory(ws.FilePath("folder.jpg"));
        File.WriteAllBytes(Path.Combine(ws.FilePath("RAW"), "inside.NEF"), [1]);

        PhotoFolder folder = Read(ws.Dir);

        Assert.Equal(["a.jpg"], folder.Photos.Select(p => p.Name));
        Assert.Equal(1, folder.OtherFiles);
        Assert.Equal(2, folder.Folders);
        // A new name must not be that of a folder either.
        Assert.Superset(new HashSet<string> { "a.jpg", "b.txt", "RAW", "folder.jpg" }, folder.Names.ToHashSet());
        Assert.Contains("raw", folder.Names);
    }

    [Fact]
    public void R002_AFolderWithoutPhotosStillGivesItsCounts()
    {
        using var ws = new TempWorkspace();
        Files(ws, "a.txt", "b.mov", "lonely.xmp");
        Directory.CreateDirectory(ws.FilePath("DCIM"));

        PhotoFolder folder = Read(ws.Dir);

        Assert.Empty(folder.Photos);
        Assert.Equal(3, folder.OtherFiles);
        Assert.Equal(1, folder.Folders);
    }

    [Fact]
    public void R002_AFolderThatCannotBeReadThrowsWhatWindowsSays()
    {
        using var ws = new TempWorkspace();
        Assert.Throws<DirectoryNotFoundException>(() => Read(ws.FilePath("gone")));
        Assert.ThrowsAny<IOException>(() => Read(ws.WriteFile("a.jpg", [1])));
    }

    /// <summary>Each photo gets its own date, with the modified date the folder's listing gave.</summary>
    [Fact]
    public void R003_EachPhotoOfTheFolderGetsItsOwnDate()
    {
        using var ws = new TempWorkspace();
        ws.WriteFile("DSC_0160.NEF", PhotoFiles.Tiff("2026:08:12 23:50:00"));
        ws.WriteFile("DSC_0161.NEF", PhotoFiles.Tiff("2026:08:13 00:05:00"));
        File.SetLastWriteTime(ws.WriteFile("Panorama.jpg", PhotoFiles.Jpeg()), new DateTime(2026, 9, 3, 21, 14, 0));

        PhotoFolder folder = Read(ws.Dir);

        Assert.Equal(["2026-08-12 23:50:00", "2026-08-13 00:05:00", "2026-09-03 21:14:00"], folder.Photos.Select(p => LogText.Date(p.Date.Taken)));
        Assert.Equal([true, true, false], folder.Photos.Select(p => p.Date.IsCertain));
    }

    /// <summary>Sets a file's modified time as Windows counts it, past what a .NET date can hold.</summary>
    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFileTime(SafeFileHandle file, IntPtr created, IntPtr accessed, in long modified);

    /// <summary>A modified time that is no date, the year 30828 of a damaged file, is a date the photo
    /// does not have: the photo says so and the others are listed all the same.</summary>
    [Fact]
    public void R003_AModifiedTimeThatIsNoDateIsPassedOver()
    {
        using var ws = new TempWorkspace();
        ws.WriteFile("a.jpg", PhotoFiles.Jpeg("2026:08:12 23:50:00"));
        ws.WriteFile("b.jpg", PhotoFiles.Jpeg());
        ws.WriteFile("c.jpg", PhotoFiles.Jpeg("2026:08:12 23:55:00"));
        foreach (string name in new[] { "a.jpg", "b.jpg" })
        {
            using SafeFileHandle file = File.OpenHandle(ws.FilePath(name), FileMode.Open, FileAccess.Write);
            Assert.True(SetFileTime(file, IntPtr.Zero, IntPtr.Zero, long.MaxValue));
        }

        PhotoFolder folder = Read(ws.Dir);

        Assert.Equal([DateSource.DateTimeOriginal, DateSource.None, DateSource.DateTimeOriginal], folder.Photos.Select(p => p.Date.Source));
        Assert.Equal("no EXIF; the file's modified date is no date", folder.Photos[1].Date.Why);
    }

    /// <summary>The last moment a .NET date holds, which a program can write for "never": east of
    /// Greenwich it is past the year 9999 in local time. The folder is read wherever the test runs.</summary>
    [Fact]
    public void R003_TheLastMomentOfTheYear9999DoesNotStopTheReading()
    {
        using var ws = new TempWorkspace();
        ws.WriteFile("a.jpg", PhotoFiles.Jpeg("2026:08:12 23:50:00"));
        File.SetLastWriteTimeUtc(ws.FilePath("a.jpg"), DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc));

        Assert.Equal(DateSource.DateTimeOriginal, Assert.Single(Read(ws.Dir).Photos).Date.Source);
    }

    // ---------------------------------------------------------------- R-009: the .xmp files

    [Fact]
    public void R009_AnXmpFileBelongsToThePhotoItIsNamedAfter()
    {
        using var ws = new TempWorkspace();
        Files(ws, "IMG_7278.CR2", "IMG_7278.CR2.xmp", "IMG_7279.CR2", "img_7279.XMP", "IMG_7280.CR2",
              "IMG_7281.CR2", "IMG_7281.CR2.xmp", "IMG_7281.xmp", "IMG_9999.xmp", "notes.txt");

        PhotoFolder folder = Read(ws.Dir);

        Assert.Equal(["IMG_7278.CR2.xmp"], folder.Photos[0].Xmp);
        Assert.Equal(["img_7279.XMP"], folder.Photos[1].Xmp);
        Assert.Empty(folder.Photos[2].Xmp);
        Assert.Equal(["IMG_7281.CR2.xmp", "IMG_7281.xmp"], folder.Photos[3].Xmp);
        // The .xmp files of the photos are not counted among the others; the one of no photo is.
        Assert.Equal(2, folder.OtherFiles);
    }

    [Fact]
    public void R009_AnXmpFileSharedByARawAndAJpgBelongsToTheRaw()
    {
        using var ws = new TempWorkspace();
        Files(ws, "DSC_0001.JPG", "DSC_0001.NEF", "DSC_0001.xmp",       // the raw one
              "DSC_0002.JPG", "DSC_0002.NEF", "DSC_0002.JPG.xmp",       // named after the JPG itself
              "DSC_0003.JPG", "DSC_0003.xmp",                           // only a JPG
              "DSC_0004.DNG", "DSC_0004.NEF", "DSC_0004.xmp");          // two raws: the first by name

        Dictionary<string, string[]> xmp = Read(ws.Dir).Photos.ToDictionary(p => p.Name, p => p.Xmp.ToArray());

        Assert.Empty(xmp["DSC_0001.JPG"]);
        Assert.Equal(["DSC_0001.xmp"], xmp["DSC_0001.NEF"]);
        Assert.Equal(["DSC_0002.JPG.xmp"], xmp["DSC_0002.JPG"]);
        Assert.Empty(xmp["DSC_0002.NEF"]);
        Assert.Equal(["DSC_0003.xmp"], xmp["DSC_0003.JPG"]);
        Assert.Equal(["DSC_0004.xmp"], xmp["DSC_0004.DNG"]);
        Assert.Empty(xmp["DSC_0004.NEF"]);
    }

    // ---------------------------------------------------------------- the progress and the stop

    private sealed class Told(Action<PhotoProgress> told) : IProgress<PhotoProgress>
    {
        public void Report(PhotoProgress value) => told(value);
    }

    [Fact]
    public void R012_TheReadingSaysHowManyAreDone()
    {
        using var ws = new TempWorkspace();
        Files(ws, "a.jpg", "b.jpg", "c.jpg", "d.txt");
        var seen = new List<PhotoProgress>();

        PhotoFolder.Read(ws.Dir, new Told(seen.Add), CancellationToken.None);

        Assert.Equal([new(0, 3), new(1, 3), new(2, 3), new(3, 3)], seen);
    }

    [Fact]
    public void R012_AStoppedReadingStopsBetweenTwoPhotos()
    {
        using var ws = new TempWorkspace();
        Files(ws, "a.jpg", "b.jpg", "c.jpg");
        using var stop = new CancellationTokenSource();
        using var log = LogCapture.Start();

        Assert.Throws<OperationCanceledException>(() => PhotoFolder.Read(ws.Dir, new Told(p =>
        {
            if (p.Done == 1)
            {
                stop.Cancel();
            }
        }), stop.Token));

        Assert.Equal("reading stopped after 1 of 3 photos", log.Messages[^1]);
    }

    // ---------------------------------------------------------------- R-016: the lines

    [Fact]
    public void R016_TheReadingLogsTheCountsTheTimeAndEveryDateThatIsNotCertain()
    {
        using var ws = new TempWorkspace();
        ws.WriteFile("DSC_0141.NEF", PhotoFiles.Tiff("2026:08:12 19:05:00"));
        ws.WriteFile("DSC_0141.xmp", [1]);
        ws.WriteFile("export.jpg", PhotoFiles.Jpeg(dateTime: "2026:08:14 01:00:00"));
        File.SetLastWriteTime(ws.WriteFile("Panorama.jpg", PhotoFiles.Jpeg()), new DateTime(2026, 9, 3, 21, 14, 0));
        File.SetLastWriteTime(ws.WriteFile("old.jpg", PhotoFiles.Jpeg()), new DateTime(1985, 1, 1));
        ws.WriteFile("film.mov", [1]);
        Directory.CreateDirectory(ws.FilePath("sub"));
        using var log = LogCapture.Start();

        Read(ws.Dir);

        Assert.Equal(
        [
            "folder " + ws.Dir + ": 4 photos, 1 .xmp files of theirs, 1 other files, 1 folders",
            "export.jpg: date 2026-08-14 01:00:00 from DateTime (no DateTimeOriginal; no DateTimeDigitized)",
            "old.jpg: date none from None (no EXIF; the file's modified date is 1985-01-01 00:00:00)",
            "Panorama.jpg: date 2026-09-03 21:14:00 from FileModified (no EXIF)",
        ], log.Messages.Take(4));
        Assert.Matches(@"^read 4 photos in \d+ ms: 1 with a certain date, 2 with an uncertain one, 1 with none$", log.Messages[4]);
        Assert.Equal(5, log.Messages.Count);
    }

    [Fact]
    public void R016_AFolderThatCannotBeReadIsLoggedWithItsException()
    {
        using var ws = new TempWorkspace();
        using var log = LogCapture.Start();

        Assert.Throws<DirectoryNotFoundException>(() => Read(ws.FilePath("gone")));

        LogCapture.Captured line = Assert.Single(log.Events);
        Assert.Equal(LogLevel.Warn, line.Level);
        Assert.Equal("folder " + ws.FilePath("gone") + " cannot be read", line.Message);
        Assert.IsType<DirectoryNotFoundException>(line.Exception);
    }

    /// <summary>Whatever ends the reading, after the listing too, is in the log once, with its exception.</summary>
    [Fact]
    public void R016_AFailureAfterTheListingIsLoggedToo()
    {
        using var ws = new TempWorkspace();
        Files(ws, "a.jpg");
        using var log = LogCapture.Start();

        Assert.Throws<InvalidOperationException>(() => PhotoFolder.Read(ws.Dir, new Told(_ => throw new InvalidOperationException("a defect")), CancellationToken.None));

        LogCapture.Captured line = Assert.Single(log.Events, e => e.Level >= LogLevel.Warn);
        Assert.Equal("folder " + ws.Dir + " cannot be read", line.Message);
        Assert.IsType<InvalidOperationException>(line.Exception);
    }
}
