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
using PhotoRenamer.Core;

namespace PhotoRenamer.Tests;

/// <summary>
/// The made-up folder of docs/mockups/window.html, <c>E:\Poze\Vacanta august</c>: 31 photos of one
/// night that passes midnight at DSC_0161, one of them with only the file's date, and 2 other
/// files. In memory, or as files in a temp folder. Linked into PhotoRenamer.Wpf.Tests too.
/// </summary>
internal static class MockupFolder
{
    private const string FullPath = @"E:\Poze\Vacanta august";

    /// <summary>The photos as the mockup lists them: name, date, whether it is the file's, whether there is an <c>.xmp</c>.</summary>
    private static IEnumerable<(string Name, DateTime Taken, bool FromFile, bool Xmp)> Photos()
    {
        yield return ("20260812_DSC_0139.NEF", At("2026-08-12 18:52"), false, false);
        yield return ("20260812_DSC_0140.NEF", At("2026-08-12 18:52"), false, false);
        yield return ("20260812_DSC_0143.JPG", At("2026-08-12 19:35"), false, false);
        yield return ("DSC_0143.JPG", At("2026-08-12 19:35"), false, false);
        yield return ("Panorama.jpg", At("2026-09-03 21:14"), true, false);
        for (int i = 141; i <= 166; i++)
        {
            yield return ($"DSC_0{i}.NEF", At("2026-08-12 19:05").AddMinutes((i - 141) * 15), false, i == 150);
        }
    }

    /// <summary>The folder as if it had been read, without a disk.</summary>
    internal static PhotoFolder InMemory()
    {
        Photo[] photos = Photos()
            .Select(p => new Photo(p.Name, p.FromFile ? new PhotoDate(p.Taken, DateSource.FileModified, "no EXIF") : new PhotoDate(p.Taken, DateSource.DateTimeOriginal, null),
                                   p.Xmp ? [p.Name + ".xmp"] : []))
            .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        string[] others = ["MVI_0001.MOV", "note.txt"];
        return new PhotoFolder(FullPath, photos, photos.SelectMany(p => p.Xmp.Prepend(p.Name)).Concat(others).ToHashSet(StringComparer.OrdinalIgnoreCase),
                               others.Length, 0);
    }

    /// <summary>Writes the folder's files, small ones, into an empty temp folder.</summary>
    internal static void WriteTo(TempWorkspace ws)
    {
        foreach ((string name, DateTime taken, bool fromFile, bool xmp) in Photos())
        {
            string? exif = fromFile ? null : PhotoFiles.Exif(taken);
            byte[] file = name.EndsWith(".NEF", StringComparison.Ordinal) ? PhotoFiles.Tiff(exif) : PhotoFiles.Jpeg(exif);
            // The name's own bytes at the end, so that no two photos hold the same.
            File.SetLastWriteTime(ws.WriteFile(name, [.. file, .. System.Text.Encoding.UTF8.GetBytes(name)]), taken);
            if (xmp)
            {
                ws.WriteFile(name + ".xmp", System.Text.Encoding.UTF8.GetBytes("<x:xmpmeta/>"));
            }
        }

        ws.WriteFile("MVI_0001.MOV", [1, 2, 3]);
        ws.WriteFile("note.txt", [1, 2]);
    }

    private static DateTime At(string t) => DateTime.ParseExact(t, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}
