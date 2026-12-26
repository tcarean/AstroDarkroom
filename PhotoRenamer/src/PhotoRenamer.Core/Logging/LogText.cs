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

// LogText.cs - how a value is written in the diagnostic log: English, invariant numbers, a missing
// value as "none", a path or a text the user gave with each control character as its code. The
// log's lines are composed where things happen from these pieces, never through
// T(english, romanian): the log reads the same whatever --lang says (R-016). The general half of
// the CopyWcs project's Logging/LogText.cs (itself FlatCheck's).

using System.Globalization;
using System.Text;

namespace PhotoRenamer.Core;

/// <summary>The diagnostic log's way of writing values.</summary>
internal static class LogText
{
    /// <summary>The invariant culture, for every number in the log.</summary>
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>An integer, invariant.</summary>
    /// <param name="v">The value.</param>
    /// <returns>The text: <c>430</c>, <c>-1</c>.</returns>
    internal static string Int(long v) => v.ToString(Inv);

    /// <summary>An elapsed time in milliseconds: <c>1141 ms</c>. The log's short form; the long one is <see cref="Seconds"/>.</summary>
    /// <param name="ms">The milliseconds.</param>
    /// <returns>The text.</returns>
    internal static string Ms(long ms) => Int(ms) + " ms";

    /// <summary>An elapsed time in seconds with one decimal: <c>12.9 s</c>, never whole seconds, so <c>0.8 s</c> does not read as nothing.</summary>
    /// <param name="elapsed">The time.</param>
    /// <returns>The text.</returns>
    internal static string Seconds(TimeSpan elapsed) => elapsed.TotalSeconds.ToString("F1", Inv) + " s";

    /// <summary>A date and time as the log writes it: <c>2026-08-12 23:50:07</c>, or <c>none</c>.</summary>
    /// <param name="t">The date, or null for none.</param>
    /// <returns>The text.</returns>
    internal static string Date(DateTime? t) => t is { } d ? d.ToString("yyyy-MM-dd HH:mm:ss", Inv) : "none";

    /// <summary>
    /// A path, a file name or a text the user gave (an argument, a prefix, a <c>--lang</c> value)
    /// as the log writes it: as given, its backslashes and its letters included, save each control
    /// character (0x00 to 0x1F, 0x7F to 0x9F), written as <c>\xNN</c>, so a line break in it
    /// (<c>\x0A</c>) never splits the line (R-016).
    /// </summary>
    /// <param name="s">The text; not null.</param>
    /// <returns>The text, unchanged when it holds no control character.</returns>
    internal static string Text(string s)
    {
        if (!s.Any(char.IsControl))
        {
            return s;
        }

        var sb = new StringBuilder(s.Length + 8);
        foreach (char c in s)
        {
            if (char.IsControl(c))
            {
                sb.Append("\\x").Append(((int)c).ToString("X2", Inv));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }
}
