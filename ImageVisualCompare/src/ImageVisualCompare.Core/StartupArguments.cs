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

namespace ImageVisualCompare.Core;

/// <summary>
/// The command line, read once at start-up: the interface language, the paths of a pair, and
/// the arguments that look like an option this program does not have (R-100, R-102, R-103,
/// R-002).
/// </summary>
/// <param name="Language">
/// The language to show the interface in: that of the last <c>--lang</c> when its value is
/// known, English otherwise.
/// </param>
/// <param name="UnknownLanguage">
/// The value of the last <c>--lang</c> when it names no language this program has, an empty
/// string when that <c>--lang</c> has no value, and null when it was valid or there was none.
/// </param>
/// <param name="Paths">Every other argument, in its order: the candidates for the pair.</param>
/// <param name="UnknownOptions">
/// The arguments that begin with a dash, are not <c>--lang</c> or its value and name no file,
/// in their order, as typed; empty when there is none (R-103).
/// </param>
public sealed record StartupArguments(
    UiLanguage Language, string? UnknownLanguage, IReadOnlyList<string> Paths, IReadOnlyList<string> UnknownOptions)
{
    private const string Option = "--lang";

    /// <summary>
    /// The characters an option may be typed with in place of <c>-</c>: the hyphens and dashes
    /// a word processor puts there (U+2010 to U+2015), and the minus sign (U+2212).
    /// </summary>
    private const string Dashes = "-\u2010\u2011\u2012\u2013\u2014\u2015\u2212";

    /// <summary>
    /// Reads the arguments: <c>--lang=&lt;code&gt;</c>, or <c>--lang &lt;code&gt;</c> with the
    /// next argument as its value whatever it is, anywhere and case-insensitive, the last one
    /// counting; <c>en</c> is English and <c>ro</c> Romanian. A <c>--lang</c> and its value are
    /// never taken for a path, and neither is an argument that begins with a dash and names no
    /// file: it is an unknown option, kept to be reported (R-103).
    /// </summary>
    /// <param name="args">The arguments as the process received them; not null.</param>
    /// <param name="isFile">
    /// Says whether an argument names an existing file, so that a file whose name begins with a
    /// dash stays a path; null when none does, as in a test. Asked only of the arguments that
    /// begin with a dash; Core reads no file itself.
    /// </param>
    /// <returns>
    /// The language, the value to report if it was not understood, the paths, and the unknown
    /// options.
    /// </returns>
    public static StartupArguments Parse(IReadOnlyList<string> args, Func<string, bool>? isFile = null)
    {
        ArgumentNullException.ThrowIfNull(args);

        var paths = new List<string>();
        var unknownOptions = new List<string>();
        string? value = null;

        for (int i = 0; i < args.Count; i++)
        {
            string arg = args[i];
            if (arg.Equals(Option, StringComparison.OrdinalIgnoreCase))
            {
                // The last argument has nothing after it to be its value.
                value = i + 1 < args.Count ? args[++i] : string.Empty;
            }
            else if (arg.StartsWith(Option + "=", StringComparison.OrdinalIgnoreCase))
            {
                value = arg[(Option.Length + 1)..];
            }
            else if (BeginsWithADash(arg) && !(isFile?.Invoke(arg) ?? false))
            {
                unknownOptions.Add(arg);
            }
            else
            {
                paths.Add(arg);
            }
        }

        UiLanguage? language = value?.ToLowerInvariant() switch
        {
            null or "en" => UiLanguage.English,
            "ro" => UiLanguage.Romanian,
            _ => null,
        };

        return language is { } known
            ? new StartupArguments(known, null, paths, unknownOptions)
            : new StartupArguments(UiLanguage.English, value, paths, unknownOptions);
    }

    /// <summary>
    /// Says whether an argument begins as an option does, with <c>-</c> or a dash a document may
    /// have put in its place; no path of a pair does in practice.
    /// </summary>
    /// <param name="arg">The argument; not null.</param>
    /// <returns>True when its first character is one of <see cref="Dashes"/>.</returns>
    private static bool BeginsWithADash(string arg) => arg.Length > 0 && Dashes.Contains(arg[0], StringComparison.Ordinal);
}
