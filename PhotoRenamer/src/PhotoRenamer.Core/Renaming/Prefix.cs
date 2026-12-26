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

namespace PhotoRenamer.Core;

/// <summary>Why a typed text cannot be a prefix (R-005).</summary>
internal enum PrefixProblem
{
    /// <summary>Nothing is wrong with it.</summary>
    None,

    /// <summary>It is empty, or spaces and <c>_</c> only.</summary>
    Empty,

    /// <summary>It has a character Windows keeps out of file names.</summary>
    ForbiddenCharacter,

    /// <summary>It has a control character, such as a tab.</summary>
    ControlCharacter,

    /// <summary>What stands before its first dot is a name Windows keeps for a device, such as <c>nul</c>.</summary>
    DeviceName,
}

/// <summary>
/// What goes in front of a photo's name, its <c>_</c> included: the photo's own day
/// (<see cref="Day"/>, R-004) or one text for all (<see cref="FromText"/>, R-005).
/// </summary>
internal sealed class Prefix
{
    /// <summary>The characters Windows keeps out of file names, beside the control characters.</summary>
    internal const string Forbidden = "\\/:*?\"<>|";

    /// <summary>
    /// The names Windows keeps for its devices; COM1 to COM9 and LPT1 to LPT9 are added to them, a
    /// superscript 1, 2 or 3 included. Followed by a dot and anything else, each one is still the
    /// device: a photo renamed to <c>nul._a.jpg</c> goes to the device and is lost.
    /// </summary>
    private static readonly HashSet<string> Devices = new(
        new[] { "COM", "LPT" }.SelectMany(port => "123456789\u00B9\u00B2\u00B3".Select(n => port + n)).Concat(["CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$"]),
        StringComparer.OrdinalIgnoreCase);

    /// <summary>How the day is written.</summary>
    private const string DayFormat = "yyyyMMdd";

    /// <summary>The text with its <c>_</c>; null for the day.</summary>
    private readonly string? _text;

    /// <summary>A prefix.</summary>
    /// <param name="text">The text with its <c>_</c>, already checked; null for the day.</param>
    private Prefix(string? text)
    {
        _text = text;
    }

    /// <summary>The day each photo was taken, as Android phones write it: <c>20260812_</c>.</summary>
    internal static Prefix Day { get; } = new(null);

    /// <summary>The user's text with its <c>_</c>; null for <see cref="Day"/>.</summary>
    internal string? Text => _text;

    /// <summary>True for <see cref="Day"/>.</summary>
    internal bool IsDay => _text is null;

    /// <summary>
    /// The prefix a typed text gives: the text without the spaces at its ends, followed by one
    /// <c>_</c>, not doubled when the user typed it.
    /// </summary>
    /// <param name="typed">The text as typed; not null.</param>
    /// <param name="problem">Why there is no prefix; <see cref="PrefixProblem.None"/> when there is one.</param>
    /// <returns>The prefix, or null when the text cannot be one.</returns>
    internal static Prefix? FromText(string typed, out PrefixProblem problem)
    {
        string text = typed.Trim(' ');
        problem = text.TrimEnd('_').Length == 0 ? PrefixProblem.Empty
            : text.Any(char.IsControl) ? PrefixProblem.ControlCharacter
            : text.Any(Forbidden.Contains) ? PrefixProblem.ForbiddenCharacter
            : text.IndexOf('.') is > 0 and var dot && Devices.Contains(text[..dot].TrimEnd(' ')) ? PrefixProblem.DeviceName
            : PrefixProblem.None;
        return problem != PrefixProblem.None ? null
            : new Prefix(text.EndsWith('_') ? text : text + "_");
    }

    /// <summary>What goes in front of a photo's name.</summary>
    /// <param name="photo">The photo.</param>
    /// <returns>The prefix with its <c>_</c>; null when the day is asked of a photo that has no date.</returns>
    internal string? For(Photo photo)
        => _text ?? (photo.Date.Taken is { } taken ? taken.ToString(DayFormat, CultureInfo.InvariantCulture) + "_" : null);

    /// <summary>
    /// Whether a name already has the prefix (R-006, ADR 0006): with the day, any calendar date from
    /// 1990 on, whatever the photo's own; with a text, that text, letter case ignored.
    /// </summary>
    /// <param name="name">The photo's file name.</param>
    /// <returns>True when the name keeps as it is.</returns>
    internal bool IsOn(string name)
        => _text is null ? StartsWithADay(name) : name.StartsWith(_text, StringComparison.OrdinalIgnoreCase);

    /// <summary>The prefix as the log names it.</summary>
    /// <returns><c>the day</c>, or the text in quotes.</returns>
    public override string ToString() => _text is null ? "the day" : "the text '" + LogText.Text(_text) + "'";

    /// <summary>Whether a name starts with a calendar date from 1990 on, written <c>yyyyMMdd_</c>.</summary>
    /// <param name="name">The file name.</param>
    /// <returns>True when it does.</returns>
    private static bool StartsWithADay(string name)
        => name.Length > DayFormat.Length
           && name[DayFormat.Length] == '_'
           && name.AsSpan(0, DayFormat.Length).IndexOfAnyExceptInRange('0', '9') < 0
           && DateTime.TryParseExact(name.AsSpan(0, DayFormat.Length), DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime day)
           && day.Year >= PhotoDate.FirstYear;
}
