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

// PhotoDateReader.cs - the only file that names a MetadataExtractor type (ADR 0005). The library
// finds the EXIF fields in every file type; which field counts, and what its text must look like,
// is decided here (R-003).

using System.Globalization;
using System.Text.RegularExpressions;
using MetadataExtractor;
using MetadataExtractor.Formats.Exif;

namespace PhotoRenamer.Core;

/// <summary>Reads when a photo was taken, from its EXIF fields, else from the file's modified date (R-003).</summary>
internal static partial class PhotoDateReader
{
    /// <summary>The EXIF fields that hold a date, in the order they are tried, with the number each has in the file.</summary>
    private static readonly (DateSource Source, int Tag)[] Fields =
    [
        (DateSource.DateTimeOriginal, ExifDirectoryBase.TagDateTimeOriginal),
        (DateSource.DateTimeDigitized, ExifDirectoryBase.TagDateTimeDigitized),
        (DateSource.DateTime, ExifDirectoryBase.TagDateTime),
    ];

    /// <summary>
    /// Reads a photo's date. The file is opened for reading only, and another program may go on
    /// reading, writing, renaming or deleting it meanwhile. A file that cannot be read at all, or
    /// whose EXIF is damaged, throws nothing: its modified date is taken and <see cref="PhotoDate.Why"/>
    /// says what went wrong.
    /// </summary>
    /// <param name="path">The photo's full path.</param>
    /// <param name="modified">The file's modified date, local time, as the folder's listing gave it; null when what it gave is no date.</param>
    /// <returns>The date and where it comes from.</returns>
    internal static PhotoDate Read(string path, DateTime? modified)
    {
        List<string> passedOver = [];
        IReadOnlyList<MetadataExtractor.Directory> directories = [];
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            directories = ImageMetadataReader.ReadMetadata(stream);
        }
        catch (Exception e)
        {
            // Whatever a damaged file makes the library throw, the photo still has its modified date.
            passedOver.Add("the file could not be read: " + e.GetType().Name + ": " + OneLine(e.Message));
        }

        // The thumbnail's directory is left out: its DateTime says when the thumbnail was made.
        ExifDirectoryBase[] exif = directories.OfType<ExifDirectoryBase>().Where(d => d is not ExifThumbnailDirectory).ToArray();
        if (exif.Length == 0 && passedOver.Count == 0)
        {
            passedOver.Add("no EXIF");
        }

        foreach ((DateSource source, int tag) in exif.Length == 0 ? [] : Fields)
        {
            string[] values = exif.Select(d => d.GetString(tag)).OfType<string>().ToArray();
            if (values.Select(Parse).FirstOrDefault(d => d is not null) is { } taken)
            {
                return new PhotoDate(taken, source, source == DateSource.DateTime ? Join(passedOver) : null);
            }

            passedOver.Add(values.Length == 0 ? "no " + source : source + " is '" + OneLine(values[0]) + "'");
        }

        // What the library found damaged, beside the fields it could still read.
        passedOver.AddRange(directories.SelectMany(d => d.Errors.Select(e => d.Name + ": " + OneLine(e))));
        if (modified is { Year: >= PhotoDate.FirstYear })
        {
            return new PhotoDate(modified, DateSource.FileModified, Join(passedOver));
        }

        passedOver.Add("the file's modified date is " + (modified is null ? "no date" : LogText.Date(modified)));
        return new PhotoDate(null, DateSource.None, Join(passedOver));
    }

    /// <summary>
    /// Reads an EXIF date as written, with no time zone applied: <c>2026:08:12 23:50:07</c>, and the
    /// same with <c>-</c> between the day's parts or <c>T</c> before the time, as some programs
    /// write it. What follows the seconds is ignored. A time that is blank or no time of day gives
    /// midnight, since the day is what names a photo.
    /// </summary>
    /// <param name="value">The field's text.</param>
    /// <returns>The date and time, or null when the field is blank or holds zeros, no calendar date or one before 1990.</returns>
    internal static DateTime? Parse(string value)
    {
        Match m = ExifDate().Match(value);
        if (!m.Success)
        {
            return null;
        }

        if (!DateTime.TryParseExact(m.Groups["y"].Value + m.Groups["m"].Value + m.Groups["d"].Value, "yyyyMMdd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime day)
            || day.Year < PhotoDate.FirstYear)
        {
            return null;
        }

        return TimeSpan.TryParseExact(m.Groups["t"].Value, @"hh\:mm\:ss", CultureInfo.InvariantCulture, out TimeSpan time)
            ? day + time
            : day;
    }

    /// <summary>The reasons a source was passed over, as one text for the log.</summary>
    /// <param name="reasons">The reasons, in the order the sources were tried.</param>
    /// <returns>The text.</returns>
    private static string Join(List<string> reasons) => string.Join("; ", reasons);

    /// <summary>A text from a file as the log holds it: one line, at most 100 characters.</summary>
    /// <param name="s">The text.</param>
    /// <returns>The text, cut when longer.</returns>
    private static string OneLine(string s) => LogText.Text(s.Length <= 100 ? s : s[..100] + "...");

    /// <summary>An EXIF date: the day, then the time when there is one.</summary>
    /// <returns>The expression, with the groups y, m, d and t.</returns>
    [GeneratedRegex(@"^\s*(?<y>[0-9]{4})[:\-](?<m>[0-9]{2})[:\-](?<d>[0-9]{2})(?:[ T](?<t>[0-9]{2}:[0-9]{2}:[0-9]{2}))?", RegexOptions.CultureInvariant)]
    private static partial Regex ExifDate();
}
