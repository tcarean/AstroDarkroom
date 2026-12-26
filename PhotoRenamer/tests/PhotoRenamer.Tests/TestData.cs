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

namespace PhotoRenamer.Tests;

/// <summary>Where the test data is at run time, and where the project and its siblings are on disk.</summary>
internal static class TestData
{
    public static string Root => Path.Combine(AppContext.BaseDirectory, "testdata");

    public static string Fixture(string name) => Path.Combine(Root, "fixtures", name);

    /// <summary>
    /// The folder the large files live in when PHOTORENAMER_TESTDATA_LARGE is unset: copies of real
    /// photos kept for the tests alone, the same folder from the main checkout and from every
    /// worktree. Absent on any other machine, where the cases report themselves not measured.
    /// </summary>
    public const string DefaultLargeDir = @"E:\Photografie\Astro\code-testdata\PhotoRenamer";

    /// <summary>The folder the large files live in; it may not exist on this machine.</summary>
    public static string LargeDir()
        => Environment.GetEnvironmentVariable("PHOTORENAMER_TESTDATA_LARGE") is { Length: > 0 } dir ? dir : DefaultLargeDir;

    /// <summary>A large file by its name in the manifest. Null when absent, so a test can return
    /// early with a clear message instead of failing on a machine without the data.</summary>
    public static string? Large(string name)
    {
        string path = Path.Combine(LargeDir(), name);
        return File.Exists(path) ? path : null;
    }

    /// <summary>The folder holding PhotoRenamer.sln; the build output folder when there is none.</summary>
    public static string FindRepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PhotoRenamer.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? AppContext.BaseDirectory;
    }
}
