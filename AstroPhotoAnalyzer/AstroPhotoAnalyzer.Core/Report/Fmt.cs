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

// Fmt.cs - the formatting of the report's numbers, with the invariant culture EXPLICIT.
//
// The console has InvariantGlobalization; the window cannot (WPF crashes without culture data)
// and sets the culture at start-up. If any number went through the current culture, "0.24" could
// become "0,24" on a Romanian Windows and Raport.txt would no longer be identical to the
// console's output. Every number with decimals in the report goes through here; some integers
// (counts, thresholds in levels or pixels, the seed) are interpolated as they are, which prints
// the same digits in both applications, since both run in the invariant culture.

using System.Globalization;
using System.Linq;

namespace AstroPhotoAnalyzer
{
    /// <summary>
    /// Formats the numbers of the report and of the window's texts in the invariant culture; NaN
    /// prints as "n/a" (except in <see cref="Int"/>, which takes no NaN).
    /// </summary>
    internal static class Fmt
    {
        static readonly CultureInfo I = CultureInfo.InvariantCulture;

        /// <summary>A number rounded to an integer: "12".</summary>
        /// <param name="v">The number; NaN allowed.</param>
        /// <returns>The number without decimals, or "n/a" for NaN.</returns>
        internal static string F0(double v) => double.IsNaN(v) ? "n/a" : v.ToString("0", I);

        /// <summary>A number with one decimal: "12.3".</summary>
        /// <param name="v">The number; NaN allowed.</param>
        /// <returns>The number with one decimal, or "n/a" for NaN.</returns>
        internal static string F1(double v) => double.IsNaN(v) ? "n/a" : v.ToString("0.0", I);

        /// <summary>A number with two decimals: "1.23".</summary>
        /// <param name="v">The number; NaN allowed.</param>
        /// <returns>The number with two decimals, or "n/a" for NaN.</returns>
        internal static string F2(double v) => double.IsNaN(v) ? "n/a" : v.ToString("0.00", I);

        /// <summary>A number with three decimals: "0.123".</summary>
        /// <param name="v">The number; NaN allowed.</param>
        /// <returns>The number with three decimals, or "n/a" for NaN.</returns>
        internal static string F3(double v) => double.IsNaN(v) ? "n/a" : v.ToString("0.000", I);

        /// <summary>A number with four decimals: "0.0123".</summary>
        /// <param name="v">The number; NaN allowed.</param>
        /// <returns>The number with four decimals, or "n/a" for NaN.</returns>
        internal static string F4(double v) => double.IsNaN(v) ? "n/a" : v.ToString("0.0000", I);

        /// <summary>With a sign: "+1.6", "-9.9", "0.0".</summary>
        /// <param name="v">The number, for example a difference in levels; NaN allowed.</param>
        /// <returns>
        /// The number with one decimal and its sign ("0.0" for what rounds to zero), or "n/a"
        /// for NaN.
        /// </returns>
        internal static string S1(double v) => double.IsNaN(v) ? "n/a" : v.ToString("+0.0;-0.0;0.0", I);

        /// <summary>
        /// A background level (0..1): two decimals on the grid ("0.17"), three when it has them
        /// ("0.162", the exact target; "0.172", the measured level). With F2 the exact target and
        /// the grid's row would have looked like the same number.
        /// </summary>
        /// <param name="v">The level, 0..1; NaN allowed.</param>
        /// <returns>The level with two or three decimals, or "n/a" for NaN.</returns>
        internal static string Level(double v) => double.IsNaN(v) ? "n/a" : v.ToString("0.00#", I);

        /// <summary>
        /// A Dmax: two decimals when it has them, at least one - "2.0", "1.5", "2.35". With F1,
        /// --dmax 2.35 showed as "Dmax 2.4" and the report seemed to have measured another paper.
        /// </summary>
        /// <param name="v">The Dmax, an optical density; NaN allowed.</param>
        /// <returns>The Dmax with one or two decimals, or "n/a" for NaN.</returns>
        internal static string Dmax(double v) => double.IsNaN(v) ? "n/a" : v.ToString("0.0#", I);

        /// <summary>
        /// A length the user gave, with every decimal it was given and no trailing zero: "60",
        /// "59.4", "7.5" - a print width, the passepartout, the frame (R-101, ADR 0125). The
        /// shortest text that reads back as the same number, so what was typed comes back.
        /// With <see cref="F0"/>, --sizes 60.2,60.4 gave two rows "60" and --passepartout 7.5
        /// read "8 cm" among the parameters "as used".
        /// </summary>
        /// <param name="v">The value as given; NaN allowed.</param>
        /// <returns>The value, or "n/a" for NaN.</returns>
        internal static string Given(double v) => double.IsNaN(v) ? "n/a" : v.ToString(I);

        /// <summary>
        /// A value the user gave, as <see cref="Given"/> writes it but never without a decimal:
        /// "2.0", "1.5", "1.25" - the viewing distance, which the report always wrote with one
        /// (R-101, ADR 0125). With <see cref="F1"/>, --distance 1.25 read "1.3 m" beside a
        /// threshold computed at 1.25.
        /// </summary>
        /// <param name="v">The value as given; NaN allowed.</param>
        /// <returns>The value with at least one decimal, or "n/a" for NaN.</returns>
        internal static string Given1(double v)
        {
            string s = Given(v);
            // Whole and finite: digits alone, with a sign at most. An exponent ("1E+20") or
            // "Infinity" is left as it is.
            return s.TrimStart('-').All(char.IsDigit) ? s + ".0" : s;
        }

        /// <summary>
        /// A value of any size with at most two decimals and no trailing zeros: "65535", "1.5",
        /// "1.14". For a figure whose size is not known beforehand, such as the largest sample
        /// of a file on another scale (R-013).
        /// </summary>
        /// <param name="v">The value; NaN allowed.</param>
        /// <returns>The value, or "n/a" for NaN.</returns>
        internal static string Short(double v) => double.IsNaN(v) ? "n/a" : v.ToString("0.##", I);

        /// <summary>A percentage with one decimal: "12.3 %".</summary>
        /// <param name="v">The percentage, 0..100 (not a fraction); NaN allowed.</param>
        /// <returns>The percentage followed by " %", or "n/a %" for NaN.</returns>
        internal static string Pct(double v) => F1(v) + " %";

        /// <summary>
        /// The core's one piece of markup: a part of a "because" that must catch the eye, between
        /// <c>**</c> marks. The window's Raport tab shows it in bold; the text report and the curves
        /// tab's evidence rows strip the marks with <see cref="Plain"/>.
        /// </summary>
        /// <param name="s">The part to emphasise, without marks of its own.</param>
        /// <returns>The part between <c>**</c> marks.</returns>
        internal static string Strong(string s) => "**" + s + "**";

        /// <summary>The text without the <c>**</c> marks of <see cref="Strong"/>.</summary>
        /// <param name="s">A text, possibly marked; null gives null.</param>
        /// <returns>The same text with every <c>**</c> removed.</returns>
        internal static string Plain(string s) => s?.Replace("**", "");

        /// <summary>A size in megabytes with one decimal: "45.6 MB".</summary>
        /// <param name="v">The size, in MB; NaN allowed.</param>
        /// <returns>The size followed by " MB", or "n/a MB" for NaN.</returns>
        internal static string Mb(double v) => F1(v) + " MB";

        /// <summary>An integer without group separators: "4078".</summary>
        /// <param name="v">The integer.</param>
        /// <returns>Its digits, with a leading '-' when negative.</returns>
        internal static string Int(long v) => v.ToString(I);

        /// <summary>"5938 x 3888".</summary>
        /// <param name="w">The width, in pixels.</param>
        /// <param name="h">The height, in pixels.</param>
        /// <returns>The width and the height joined by " x ".</returns>
        internal static string Dim(int w, int h) => Int(w) + " x " + Int(h);

        /// <summary>
        /// A Romanian count ready for its noun: the figure as shown, a space, and "de " where
        /// Romanian wants it ("64 de stele", "16 stele", "120 de stele", "101 stele"), that is
        /// when the last two digits of the whole number are 00 or 20 to 99, zero excepted.
        /// English needs no such word; its texts never call this.
        /// </summary>
        /// <param name="shown">
        /// The figure exactly as the text shows it ("64", "167", "1.5"): its whole part decides;
        /// a leading "~" or sign is ignored. Null or a text without digits gives the text and a
        /// space.
        /// </param>
        /// <returns>The figure, a space, and "de " when the count takes one.</returns>
        internal static string RoCount(string shown)
        {
            string digits = new string((shown ?? "").TrimStart('~', '+', '-').TakeWhile(char.IsDigit).ToArray());
            if (!long.TryParse(digits, NumberStyles.None, I, out long n))
                return shown + " ";
            long lastTwo = n % 100;
            return shown + (n != 0 && (lastTwo == 0 || lastTwo >= 20) ? " de " : " ");
        }

        /// <summary>
        /// A count with its noun in the language in use, singular for one (R-189): "1 star
        /// measured", "5 stars measured"; "1 stea masurata", "5 stele masurate", "64 de stele
        /// masurate". The words that must agree with the noun (a participle, a verb) are given
        /// with it, in both forms.
        /// </summary>
        /// <param name="n">The count, zero or more.</param>
        /// <param name="one">The English words after the figure 1: "star measured".</param>
        /// <param name="many">The English words after zero or a figure over 1: "stars measured".</param>
        /// <param name="roOne">The Romanian words after the figure 1: "stea masurata".</param>
        /// <param name="roMany">
        /// The Romanian words after zero or a figure over 1, without the "de" that
        /// <see cref="RoCount"/> adds where the count takes it: "stele masurate".
        /// </param>
        /// <returns>The figure, a space and the words for that count.</returns>
        internal static string Count(long n, string one, string many, string roOne, string roMany)
            => Tr.Pick(Int(n) + " " + (n == 1 ? one : many), n == 1 ? Int(n) + " " + roOne : RoCount(Int(n)) + roMany);
    }
}
