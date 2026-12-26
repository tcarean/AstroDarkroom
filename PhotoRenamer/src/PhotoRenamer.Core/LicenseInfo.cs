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

// LicenseInfo.cs - the warranty paragraph GPLv3 section 5(d) asks a program that shows legal
// notices to show, and where the licence's text is. The words are those of the CopyWcs project's
// LicenseInfo.cs (itself FlatCheck's); the copyright line is VersionInfo's.

using static PhotoRenamer.Core.Ui;

namespace PhotoRenamer.Core;

/// <summary>The licence as the About window states it (R-013).</summary>
internal static class LicenseInfo
{
    /// <summary>The address of the licence's full text, besides the LICENSE file.</summary>
    internal const string Url = "https://www.gnu.org/licenses/gpl-3.0.html";

    /// <summary>The licence's name, the text of the link to <see cref="Url"/>.</summary>
    internal const string Name = "GNU General Public License v3";

    /// <summary>The disclaimer of warranty and the terms, as one paragraph, in the window's language.</summary>
    internal static string Warranty => T(
        "This program comes with ABSOLUTELY NO WARRANTY, not even the implied warranty of "
        + "merchantability or fitness for a particular purpose. It is free software: you may "
        + "redistribute and modify it under the terms of the GPLv3 (or, at your option, any later "
        + "version). The full text is in the LICENSE file beside the program.",
        "Acest program vine FARA NICIO GARANTIE, nici macar cea implicita de vandabilitate sau "
        + "potrivire pentru un scop anume. E software liber: il poti redistribui si modifica in "
        + "termenii GPLv3 (sau, la alegerea ta, orice versiune ulterioara). Textul complet e in "
        + "fisierul LICENSE de langa program.");
}
