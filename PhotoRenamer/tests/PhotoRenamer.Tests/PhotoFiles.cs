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

using System.Globalization;
using System.Text;

namespace PhotoRenamer.Tests;

/// <summary>
/// The photos the tests work on, made here byte by byte: a TIFF body, which is what a raw file
/// starts with, and a JPEG that carries one as its EXIF. Linked into PhotoRenamer.Wpf.Tests too.
/// No test reads or changes a photo of the owner's.
/// </summary>
internal static class PhotoFiles
{
    private const ushort DateTimeTag = 0x0132;
    private const ushort ExifPointerTag = 0x8769;
    private const ushort OriginalTag = 0x9003;
    private const ushort DigitizedTag = 0x9004;

    /// <summary>A little-endian TIFF body with the EXIF dates given; a null field is left out.</summary>
    /// <param name="original">The text of <c>DateTimeOriginal</c>.</param>
    /// <param name="digitized">The text of <c>DateTimeDigitized</c>.</param>
    /// <param name="dateTime">The text of <c>DateTime</c>, in the first directory.</param>
    /// <param name="thumbnail">The text of the thumbnail directory's own <c>DateTime</c>.</param>
    internal static byte[] Tiff(string? original = null, string? digitized = null, string? dateTime = null, string? thumbnail = null)
    {
        (ushort, string?)[] exif = [(OriginalTag, original), (DigitizedTag, digitized)];
        bool hasExif = original != null || digitized != null;
        var body = new List<byte>(Encoding.ASCII.GetBytes("II")) { 42, 0, 8, 0, 0, 0 };

        // The first directory is written with the places of the others, which its size fixes.
        int firstSize = Directory(8, [(DateTimeTag, dateTime)], hasExif ? 0u : null, 0).Length;
        byte[] exifBytes = hasExif ? Directory(8 + firstSize, exif, null, 0) : [];
        int thumbnailAt = 8 + firstSize + exifBytes.Length;
        body.AddRange(Directory(8, [(DateTimeTag, dateTime)], hasExif ? (uint)(8 + firstSize) : null, thumbnail == null ? 0 : (uint)thumbnailAt));
        body.AddRange(exifBytes);
        if (thumbnail != null)
        {
            body.AddRange(Directory(thumbnailAt, [(DateTimeTag, thumbnail)], null, 0));
        }

        return [.. body];
    }

    /// <summary>A JPEG with the EXIF dates given, or with no EXIF at all when none is.</summary>
    internal static byte[] Jpeg(string? original = null, string? digitized = null, string? dateTime = null)
        => original == null && digitized == null && dateTime == null ? JpegAround(null) : JpegAround(Tiff(original, digitized, dateTime));

    /// <summary>A JPEG whose EXIF segment holds the bytes given, whatever they are; null for no such segment.</summary>
    internal static byte[] JpegAround(byte[]? exif)
    {
        List<byte> jpeg = [0xFF, 0xD8];
        if (exif != null)
        {
            int length = 2 + 6 + exif.Length;
            jpeg.AddRange([0xFF, 0xE1, (byte)(length >> 8), (byte)length]);
            jpeg.AddRange(Encoding.ASCII.GetBytes("Exif\0\0"));
            jpeg.AddRange(exif);
        }

        jpeg.AddRange([0xFF, 0xD9]);
        return [.. jpeg];
    }

    /// <summary>A date as EXIF writes it.</summary>
    internal static string Exif(DateTime t) => t.ToString("yyyy:MM:dd HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary>One directory of a TIFF body, its texts right after it.</summary>
    /// <param name="at">Where in the body it will stand.</param>
    /// <param name="texts">Its text fields, by tag; a null text is left out.</param>
    /// <param name="exifAt">Where the EXIF directory stands, for the first directory; null for no pointer to it.</param>
    /// <param name="next">Where the next directory stands; 0 for none.</param>
    private static byte[] Directory(int at, (ushort Tag, string? Text)[] texts, uint? exifAt, uint next)
    {
        (ushort Tag, string Text)[] present = texts.Where(t => t.Text != null).Select(t => (t.Tag, t.Text!)).ToArray();
        int count = present.Length + (exifAt == null ? 0 : 1);
        int dataAt = at + 2 + 12 * count + 4;
        var entries = new MemoryStream();
        var data = new MemoryStream();
        using var w = new BinaryWriter(entries);
        w.Write((ushort)count);
        foreach ((ushort tag, string text) in present)
        {
            byte[] value = Encoding.ASCII.GetBytes(text + "\0");
            w.Write(tag);
            w.Write((ushort)2);   // ASCII
            w.Write((uint)value.Length);
            if (value.Length <= 4)
            {
                w.Write([.. value, .. new byte[4 - value.Length]]);
            }
            else
            {
                w.Write((uint)(dataAt + data.Length));
                data.Write(value);
            }
        }

        if (exifAt is { } pointer)
        {
            w.Write(ExifPointerTag);
            w.Write((ushort)4);   // LONG
            w.Write(1u);
            w.Write(pointer);
        }

        w.Write(next);
        w.Flush();
        return [.. entries.ToArray(), .. data.ToArray()];
    }
}
