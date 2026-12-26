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

namespace PhotoRenamer.Tests;

/// <summary>
/// When a photo was taken (R-003): the four sources in their order, the values passed over, and
/// the files whose EXIF cannot be read. Every file is made by <see cref="PhotoFiles"/> in a temp folder.
/// </summary>
public class PhotoDateReaderTests
{
    private static readonly DateTime Modified = new(2026, 9, 3, 21, 14, 0);

    private static PhotoDate Read(byte[] file, string name = "DSC_0141.NEF", DateTime? modified = null)
    {
        using var ws = new TempWorkspace();
        return PhotoDateReader.Read(ws.WriteFile(name, file), modified ?? Modified);
    }

    [Theory]
    [InlineData("2026:08:12 23:50:07", "2026:08:13 01:00:00", "2026:08:14 01:00:00", "2026-08-12 23:50:07", "DateTimeOriginal", true)]
    [InlineData(null, "2026:08:13 01:00:00", "2026:08:14 01:00:00", "2026-08-13 01:00:00", "DateTimeDigitized", true)]
    [InlineData(null, null, "2026:08:14 01:00:00", "2026-08-14 01:00:00", "DateTime", false)]
    [InlineData(null, null, null, "2026-09-03 21:14:00", "FileModified", false)]
    public void R003_TheFirstFieldThereIsGivesTheDate(string? original, string? digitized, string? dateTime, string taken, string source, bool certain)
    {
        foreach (byte[] file in new[] { PhotoFiles.Tiff(original, digitized, dateTime), PhotoFiles.Jpeg(original, digitized, dateTime) })
        {
            PhotoDate date = Read(file);

            Assert.Equal(taken, LogText.Date(date.Taken));
            Assert.Equal(source, date.Source.ToString());
            Assert.Equal(certain, date.IsCertain);
            Assert.Equal(!certain, date.IsUncertain);
            Assert.Equal(certain, date.Why == null);
        }
    }

    /// <summary>A field that is there but says nothing is passed over like one that is missing, and
    /// the reason, for the log, quotes it.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("                   ")]
    [InlineData("0000:00:00 00:00:00")]
    [InlineData("2026:13:45 10:00:00")]
    [InlineData("2025:02:29 10:00:00")]
    [InlineData("1989:12:31 23:59:59")]
    [InlineData("1970:01:01 00:00:00")]
    [InlineData("yesterday")]
    public void R003_AFieldWithNoRealDateIsPassedOver(string value)
    {
        PhotoDate next = Read(PhotoFiles.Tiff(original: value, digitized: "2026:08:12 23:50:07"));
        Assert.Equal(DateSource.DateTimeDigitized, next.Source);

        PhotoDate changeable = Read(PhotoFiles.Tiff(original: value, digitized: value, dateTime: "2026:08:14 01:00:00"));
        Assert.Equal(DateSource.DateTime, changeable.Source);

        PhotoDate last = Read(PhotoFiles.Tiff(value, value, value));
        Assert.Equal(DateSource.FileModified, last.Source);
        Assert.Equal(Modified, last.Taken);
        Assert.Contains("DateTimeOriginal is '" + value + "'", last.Why, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1990:01:01 00:00:00", "1990-01-01 00:00:00")]
    [InlineData("2024:02:29 10:00:00", "2024-02-29 10:00:00")]
    [InlineData("2026-08-12T23:50:07", "2026-08-12 23:50:07")]
    [InlineData("2026:08:12 23:50:07.123", "2026-08-12 23:50:07")]
    public void R003_AFieldIsTakenAsWritten(string value, string taken)
    {
        Assert.Equal(taken, LogText.Date(PhotoDateReader.Parse(value)));
    }

    /// <summary>No time zone is applied, whatever the field says of one: the day is the camera's.</summary>
    [Theory]
    [InlineData("2026:08:12 23:50:07+03:00")]
    [InlineData("2026:08:12 23:50:07Z")]
    public void R003_NoTimeZoneIsApplied(string value)
    {
        DateTime taken = Assert.NotNull(PhotoDateReader.Parse(value));
        Assert.Equal(new DateTime(2026, 8, 12, 23, 50, 7), taken);
        Assert.Equal(DateTimeKind.Unspecified, taken.Kind);
    }

    /// <summary>The day is what names a photo: one with a blank or impossible time still has it.</summary>
    [Theory]
    [InlineData("2026:08:12")]
    [InlineData("2026:08:12   :  :  ")]
    [InlineData("2026:08:12 25:61:00")]
    public void R003_ADayWithoutARealTimeStaysTheDay(string value)
    {
        Assert.Equal(new DateTime(2026, 8, 12), PhotoDateReader.Parse(value));
    }

    [Fact]
    public void R003_AModifiedDateBefore1990IsNoDate()
    {
        PhotoDate date = Read(PhotoFiles.Jpeg(), modified: new DateTime(1989, 12, 31, 23, 59, 59));

        Assert.Null(date.Taken);
        Assert.Equal(DateSource.None, date.Source);
        Assert.False(date.IsCertain);
        Assert.False(date.IsUncertain);
        Assert.Equal("no EXIF; the file's modified date is 1989-12-31 23:59:59", date.Why);
        Assert.Equal(DateSource.FileModified, Read(PhotoFiles.Jpeg(), modified: new DateTime(1990, 1, 1)).Source);
    }

    /// <summary>The thumbnail's own <c>DateTime</c> says when the thumbnail was made, not the photo.</summary>
    [Fact]
    public void R003_TheThumbnailsDateIsNotThePhotos()
    {
        PhotoDate date = Read(PhotoFiles.JpegAround(PhotoFiles.Tiff(thumbnail: "2020:01:01 10:00:00")));

        Assert.Equal(DateSource.FileModified, date.Source);
    }

    /// <summary>A file whose EXIF cannot be read goes on to its modified date, and says why.</summary>
    [Fact]
    public void R003_ADamagedFileGoesOnToItsModifiedDate()
    {
        byte[] good = PhotoFiles.Tiff("2026:08:12 23:50:07", "2026:08:12 23:50:07", "2026:08:12 23:50:07");
        byte[] outOfTheFile = PhotoFiles.Tiff("2026:08:12 23:50:07");
        BitConverter.TryWriteBytes(outOfTheFile.AsSpan(18), 0x7FFFFFFFu);   // the place of the EXIF directory, now past the end
        (string What, byte[] File)[] damaged =
        [
            ("empty", []),
            ("two bytes", [0x49, 0x49]),
            ("not a photo", "this is only some text, not a photo"u8.ToArray()),
            ("cut in its header", good[..6]),
            ("its EXIF directory out of the file", outOfTheFile),
            ("a JPEG around a cut EXIF", PhotoFiles.JpegAround(good[..6])),
            ("a JPEG cut in its EXIF", PhotoFiles.JpegAround(good)[..40]),
        ];

        foreach ((string what, byte[] file) in damaged)
        {
            PhotoDate date = Read(file, "a.jpg");

            Assert.True(date.Source == DateSource.FileModified, what + ": " + date);
            Assert.Equal(Modified, date.Taken);
            Assert.False(string.IsNullOrWhiteSpace(date.Why), what);
            Assert.DoesNotContain('\n', date.Why!);
        }
    }

    /// <summary>A photo another program holds with no sharing cannot be read either; it keeps its
    /// modified date and the reading goes on.</summary>
    [Fact]
    public void R003_APhotoHeldByAnotherProgramGoesOnToItsModifiedDate()
    {
        using var ws = new TempWorkspace();
        string path = ws.WriteFile("a.jpg", PhotoFiles.Jpeg("2026:08:12 23:50:07"));
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            PhotoDate held = PhotoDateReader.Read(path, Modified);
            Assert.Equal(DateSource.FileModified, held.Source);
            Assert.StartsWith("the file could not be read: IOException", held.Why, StringComparison.Ordinal);
        }

        // Open for writing in a program that shares it: read all the same.
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
        {
            Assert.Equal(DateSource.DateTimeOriginal, PhotoDateReader.Read(path, Modified).Source);
        }
    }

    /// <summary>Reading a photo writes nothing: its bytes and its modified date stay, and a file
    /// marked read-only is read like any other.</summary>
    [Fact]
    public void R003_ReadingChangesNothing()
    {
        using var ws = new TempWorkspace();
        byte[] bytes = PhotoFiles.Jpeg("2026:08:12 23:50:07");
        string path = ws.WriteFile("a.jpg", bytes);
        File.SetLastWriteTime(path, Modified);
        File.SetAttributes(path, FileAttributes.ReadOnly);
        try
        {
            Assert.Equal(DateSource.DateTimeOriginal, PhotoDateReader.Read(path, Modified).Source);
            Assert.Equal(Modified, File.GetLastWriteTime(path));
            Assert.Equal(bytes, File.ReadAllBytes(path));
        }
        finally
        {
            File.SetAttributes(path, FileAttributes.Normal);
        }
    }
}
