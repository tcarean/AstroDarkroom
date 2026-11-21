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

using DarksCheck.Tests;

namespace DarksCheck.Wpf.Tests;

/// <summary>
/// The folder a dialog of the window starts in (R-127, CR-021): Windows' folder dialog fails,
/// and the window closes, when it is given a start folder it cannot open as written, so the
/// window hands it only an existing folder, by its full path. What the dialog itself does with
/// each spelling was measured outside the gate (ADR 0071); no dialog is shown here.
/// </summary>
public class DialogFolderTests
{
    /// <summary>
    /// An existing folder is proposed by its full path however it was typed: as it is, with
    /// forward slashes, through a `..` or a `.` part, with a doubled separator. Each of the last
    /// four exists for `Directory.Exists` and makes the dialog fail when handed over as typed.
    /// </summary>
    [Fact]
    public void R127_AnExistingFolderIsProposedByItsFullPathHoweverItWasTyped()
    {
        using TempWorkspace ws = new();
        string session = Path.Combine(ws.Dir, "session");
        Directory.CreateDirectory(Path.Combine(session, "darks"));

        Assert.Equal(session, DialogFolder.StartIn(session));
        Assert.Equal(session, DialogFolder.StartIn(session.Replace('\\', '/')));
        Assert.Equal(session, DialogFolder.StartIn(Path.Combine(session, "darks", "..")));
        Assert.Equal(session, DialogFolder.StartIn(session + @"\."));
        Assert.Equal(Path.Combine(session, "darks"), DialogFolder.StartIn(session + @"\\darks"));
    }

    /// <summary>
    /// A relative folder, which the window's command line allows (`DarksCheck.Wpf.exe .`), is
    /// proposed by its full path: the dialog fails on `.` though the folder exists.
    /// </summary>
    [Fact]
    public void R127_ARelativeFolderIsProposedByItsFullPath()
    {
        string? start = DialogFolder.StartIn(".");

        Assert.NotNull(start);
        Assert.True(Path.IsPathFullyQualified(start));
        Assert.Equal(Path.TrimEndingDirectorySeparator(Environment.CurrentDirectory), Path.TrimEndingDirectorySeparator(start));
    }

    /// <summary>
    /// No folder is proposed when there is none to open: nothing given, a folder that is gone, a
    /// file, a name Windows does not allow, a drive that is not there (a card taken out: the
    /// dialog fails on it), and a folder behind the `\\?\` or `\\.\` prefix, which exists and
    /// which the dialog cannot take.
    /// </summary>
    [Fact]
    public void R127_AFolderTheDialogCannotOpenIsNotProposed()
    {
        using TempWorkspace ws = new();
        string file = ws.WriteFile("frame.fit", [1, 2, 3]);

        Assert.Null(DialogFolder.StartIn(null));
        Assert.Null(DialogFolder.StartIn(""));
        Assert.Null(DialogFolder.StartIn("   "));
        Assert.Null(DialogFolder.StartIn(Path.Combine(ws.Dir, "gone")));
        Assert.Null(DialogFolder.StartIn(file));
        Assert.Null(DialogFolder.StartIn(ws.Dir + @"\a|b"));
        Assert.Null(DialogFolder.StartIn(ws.Dir + "\0"));
        Assert.True(Directory.Exists(@"\\?\" + ws.Dir));
        Assert.Null(DialogFolder.StartIn(@"\\?\" + ws.Dir));
        Assert.Null(DialogFolder.StartIn(@"\\.\" + ws.Dir));

        HashSet<char> taken = DriveInfo.GetDrives().Select(d => char.ToUpperInvariant(d.Name[0])).ToHashSet();
        char free = "ZYXWVUTSRQPONMLKJIHGFED".FirstOrDefault(c => !taken.Contains(c));
        if (free != default)
        {
            Assert.Null(DialogFolder.StartIn(free + @":\session"));
        }
    }
}
