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
using static LightsCheck.Core.Ui;

namespace LightsCheck.Core;

/// <summary>
/// The lines every run shares: the banner, the copyright, the warranty of --help (R-001, R-004).
/// </summary>
internal static class RunReport
{
    /// <summary>
    /// Writes the first two lines of every run, the banner and the copyright, before anything
    /// else, including errors and --help.
    /// </summary>
    /// <param name="w">Where the lines go; not null.</param>
    internal static void WriteBanner(TextWriter w)
    {
        ArgumentNullException.ThrowIfNull(w);
        w.WriteLine(VersionInfo.Banner);
        w.WriteLine(VersionInfo.Copyright);
    }

    internal const string LicenseUrl = "https://www.gnu.org/licenses/gpl-3.0.html";

    /// <summary>
    /// The one line both applications print or show for an error that stops a run: the prefix
    /// `ERROR: ` (`EROARE: ` in Romanian) and the message as the core worded it (ADR 0020).
    /// </summary>
    /// <param name="message">The error's message, in the run's language, as thrown or as parsed.</param>
    /// <returns>The prefix followed by the message.</returns>
    internal static string Error(string message) => T("ERROR: ", "EROARE: ") + message;

    /// <summary>
    /// GPLv3 §5(d): a program that shows legal notices shows the warranty disclaimer too; here, in
    /// --help. A property, so it is worded in the language of the moment it is read.
    /// </summary>
    internal static IReadOnlyList<string> WarrantyLines => IsRomanian
        ?
        [
            "Acest program vine FARA NICIO GARANTIE, nici macar cea implicita de",
            "vandabilitate sau potrivire pentru un scop anume. E software liber:",
            "il poti redistribui si modifica in termenii GPLv3 (sau, la alegerea",
            "ta, orice versiune ulterioara). Textul complet e in fisierul LICENSE,",
            "sau la <" + LicenseUrl + ">.",
        ]
        :
        [
            "This program comes with ABSOLUTELY NO WARRANTY, not even the implied",
            "warranty of merchantability or fitness for a particular purpose. It is",
            "free software: you can redistribute and modify it under the terms of",
            "the GPLv3 (or, at your option, any later version). The full text is in",
            "the LICENSE file, or at <" + LicenseUrl + ">.",
        ];

    /// <summary>
    /// A number with the invariant culture and a fixed number of decimals, the one formatter of
    /// the figures the user reads; a number that rounds to zero at those decimals has no minus
    /// (R-092).
    /// </summary>
    /// <param name="v">The number.</param>
    /// <param name="decimals">How many decimals to write; 0 or more.</param>
    /// <returns>
    /// The number with a point as the decimal separator and no group separator: `-0.1`, and
    /// `0.0` for -0.04.
    /// </returns>
    internal static string F(double v, int decimals)
    {
        string text = v.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        // .NET keeps the minus of a negative number whose every written digit is 0. The sign is
        // dropped by the digits as written, so it cannot disagree with them (ADR 0066).
        return text.StartsWith('-') && text.AsSpan(1).IndexOfAnyExcept('0', '.') < 0 ? text[1..] : text;
    }

    /// <summary>
    /// A number with its sign always written, as <see cref="F"/> formats it; one that rounds to
    /// zero reads `+0`, whichever its sign was (R-092).
    /// </summary>
    /// <param name="v">The number.</param>
    /// <param name="decimals">How many decimals to write; 0 or more.</param>
    /// <returns>`+1.25`, `-1.25`, `+0.00`; NaN is written as it is, without a sign.</returns>
    internal static string Signed(double v, int decimals)
    {
        string text = F(v, decimals);
        return text.StartsWith('-') || double.IsNaN(v) ? text : "+" + text;
    }

    /// <summary>
    /// A figure as the user reads it: the digits <see cref="F"/> writes, read back. A word
    /// decided on it, a verdict beside the figure, cannot stand against those digits (ADR 0067).
    /// </summary>
    /// <param name="v">The figure as measured; a number.</param>
    /// <param name="decimals">How many decimals the text shows; 0 or more.</param>
    /// <returns>The value of the written text: 10.0 for 9.96 at one decimal.</returns>
    internal static double Shown(double v, int decimals) => double.Parse(F(v, decimals), NumberStyles.Float, CultureInfo.InvariantCulture);

    /// <summary>
    /// Whether a figure reaches its limit as the user reads the two: both written with the
    /// same decimals and read back (<see cref="Shown"/>), so the word decided here cannot stand
    /// against the figure written beside its limit (ADR 0074).
    /// </summary>
    /// <param name="v">The figure as measured; a number.</param>
    /// <param name="limit">The limit it is judged against; a number.</param>
    /// <param name="decimals">How many decimals the text writes the figure with; 0 or more.</param>
    /// <returns>
    /// True when the written figure is the written limit or more: 1.726 reaches 1.73 at two
    /// decimals, 1.7249 does not. False when either is not a number.
    /// </returns>
    internal static bool ShownAtLeast(double v, double limit, int decimals) => Shown(v, decimals) >= Shown(limit, decimals);

    /// <summary>
    /// Whether a figure is above its limit as the user reads the two: both written with the
    /// same decimals and read back (<see cref="Shown"/>) (ADR 0074).
    /// </summary>
    /// <param name="v">The figure as measured; a number.</param>
    /// <param name="limit">The limit it is judged against; a number.</param>
    /// <param name="decimals">How many decimals the text writes the two with; 0 or more.</param>
    /// <returns>
    /// True when the written figure is more than the written limit: 1.78 is above 1.72 at one
    /// decimal, 1.73 is not, both reading `1.7`. False when either is not a number.
    /// </returns>
    internal static bool ShownAbove(double v, double limit, int decimals) => Shown(v, decimals) > Shown(limit, decimals);

    /// <summary>
    /// The length of scale, white less black in ADU, under which a level is written with
    /// decimals: every integer scale a camera or a FITS gives is far above it (255 for 8
    /// bits), the 0..1 of a float FITS under it.
    /// </summary>
    private const double ShortScaleAdu = 10;

    /// <summary>
    /// The decimals of a level on a short scale: 0.00001 is about one step of a 16-bit file
    /// spread over 0..1 (1/65535 = 0.000015).
    /// </summary>
    private const int ShortScaleDecimals = 5;

    /// <summary>
    /// How many decimals a level in ADU is written with on a frame's scale (R-101, ADR 0071):
    /// none on a scale of 10 ADU or more, where a level is a count as a camera gives it; five
    /// on a shorter one, the 0..1 of a float FITS, where a level written whole reads `0`. A
    /// noise is written with one decimal more than a level, on either kind of scale.
    /// </summary>
    /// <param name="scale">The frame's scale, white and black in ADU; not null.</param>
    /// <returns>0 or 5.</returns>
    internal static int LevelDecimals(AduScale scale)
    {
        ArgumentNullException.ThrowIfNull(scale);
        return scale.White - scale.Black >= ShortScaleAdu ? 0 : ShortScaleDecimals;
    }

    /// <summary>A duration as "3 h 22 min", "54 min" or "48 s".</summary>
    /// <param name="seconds">The duration in seconds; rounded to the whole second first.</param>
    /// <returns>
    /// Seconds under a minute, whole minutes under an hour, else hours and minutes.
    /// </returns>
    internal static string Duration(double seconds)
    {
        int s = (int)Math.Round(seconds);
        if (s < 60)
        {
            return s.ToString(CultureInfo.InvariantCulture) + " s";
        }

        int minutes = s / 60;
        return minutes < 60
            ? minutes.ToString(CultureInfo.InvariantCulture) + " min"
            : (minutes / 60).ToString(CultureInfo.InvariantCulture) + " h " + (minutes % 60).ToString(CultureInfo.InvariantCulture) + " min";
    }

    /// <summary>
    /// A duration to the second, as "2 h 54 min 30 s", "45 min 12 s" or "38 s" (R-086): the
    /// hours only from one hour up, the minutes only from one minute up.
    /// </summary>
    /// <param name="seconds">
    /// The duration in seconds, 0 or more; rounded to the whole second first, as
    /// <see cref="Duration"/> rounds it.
    /// </param>
    /// <returns>
    /// Whole hours, minutes and seconds; the units are the same in both languages.
    /// </returns>
    internal static string DurationToTheSecond(double seconds)
    {
        int s = (int)Math.Round(seconds);
        string sec = (s % 60).ToString(CultureInfo.InvariantCulture) + " s";
        if (s < 60)
        {
            return sec;
        }

        int minutes = s / 60;
        string min = (minutes % 60).ToString(CultureInfo.InvariantCulture) + " min " + sec;
        return minutes < 60 ? min : (minutes / 60).ToString(CultureInfo.InvariantCulture) + " h " + min;
    }
}
