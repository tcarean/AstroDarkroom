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

using System.Text.Json;
using PhotoRenamer.Core;
using Xunit.Abstractions;

namespace PhotoRenamer.Tests;

/// <summary>
/// The cases of docs/validation.json, on copies of real photos kept outside the repository
/// (<see cref="TestData.LargeDir"/>). The tests only read them. On a machine without the files a
/// case reports itself not measured.
/// </summary>
[Trait("Category", "Validation")]
public class ValidationTests(ITestOutputHelper output)
{
    private sealed record Expected(string Name, string? Taken, string Source, string[] Xmp);

    /// <summary>V-001: the date, its source and the <c>.xmp</c> file of each real photo, by type.</summary>
    [Fact]
    public void V001_EveryRealPhotoGivesTheDateItsBytesHold()
    {
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "docs", "validation.json")));
        JsonElement expected = doc.RootElement.GetProperty("cases").EnumerateArray()
            .Single(c => c.GetProperty("id").GetString() == "V-001").GetProperty("expected");
        Expected[] photos = expected.GetProperty("photos").Deserialize<Expected[]>(JsonSerializerOptions.Web)!;

        string[] absent = photos.SelectMany(p => p.Xmp.Prepend(p.Name)).Where(n => TestData.Large(n) == null).ToArray();
        if (absent.Length > 0)
        {
            output.WriteLine("V-001 not measured: absent from " + TestData.LargeDir() + ": " + string.Join(", ", absent));
            return;
        }

        PhotoFolder folder = PhotoFolder.Read(TestData.LargeDir(), null, CancellationToken.None);

        Assert.Equal(photos.Select(p => p.Name), folder.Photos.Select(p => p.Name));
        Assert.Equal(expected.GetProperty("otherFiles").GetInt32(), folder.OtherFiles);
        foreach ((Expected want, Photo got) in photos.Zip(folder.Photos))
        {
            // A null date in the case is the file's own modified date, which a copy may change.
            string taken = want.Taken ?? LogText.Date(File.GetLastWriteTime(TestData.Large(want.Name)!));
            output.WriteLine($"{got.Name}: {LogText.Date(got.Date.Taken)} from {got.Date.Source}; expected {taken} from {want.Source}");
            Assert.Equal((taken, want.Source), (LogText.Date(got.Date.Taken), got.Date.Source.ToString()));
            Assert.Equal(want.Xmp, got.Xmp);
        }
    }
}
