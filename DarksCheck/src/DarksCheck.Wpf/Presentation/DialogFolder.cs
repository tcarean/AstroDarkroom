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

// DialogFolder.cs - the folder a folder dialog of the main window starts in (R-127, ADR 0071).

namespace DarksCheck.Wpf;

/// <summary>
/// Decides the folder a folder dialog starts in (R-127). WPF's dialog does not ignore a start
/// folder it cannot open as written: it throws, from the click that opened it, and the window
/// closes (measured on 2026-11-22, ADR 0071).
/// </summary>
internal static class DialogFolder
{
    /// <summary>The prefixes of a path handed to Windows as it is, which the dialog refuses.</summary>
    private static readonly string[] DevicePrefixes = [@"\\?\", @"\\.\"];

    /// <summary>
    /// The folder to give a dialog as its start folder: the folder's full path when it exists,
    /// so a relative one, one with forward slashes and one with a `.` or `..` part reach the
    /// dialog in the one spelling it takes.
    /// </summary>
    /// <param name="path">The folder to propose, as the window holds it (typed on the command
    /// line or picked in a dialog); null, empty or blank for none.</param>
    /// <returns>
    /// The full path; null when there is no folder to propose: none given, a text that is no
    /// path, a folder that does not exist (gone, or on a drive or a share that is not there),
    /// or one behind a `\\?\` or `\\.\` prefix. The dialog then opens where Windows puts it.
    /// </returns>
    internal static string? StartIn(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        string full;
        try
        {
            full = Path.GetFullPath(path);
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or IOException or System.Security.SecurityException)
        {
            return null;
        }

        // GetFullPath leaves a path behind a device prefix as it is, and the dialog throws on it.
        if (DevicePrefixes.Any(p => full.StartsWith(p, StringComparison.Ordinal)))
        {
            return null;
        }

        return Directory.Exists(full) ? full : null;
    }
}
