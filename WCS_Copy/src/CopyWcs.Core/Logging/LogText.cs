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

// LogText.cs - how a value is written in the diagnostic log: English, invariant numbers, a
// missing value as "none", sizes in KiB and MiB, a card as its text with each byte outside
// printable ASCII and each backslash as \xNN, a path or a text the user gave with each control
// character as \xNN. The log's lines are composed
// at the seams (FitsHeader, WcsCopy, the applications) from these pieces, never through
// T(english, romanian): the log reads the same whatever --lang says (R-046). The general pieces
// are FlatCheck's (its Logging/LogText.cs); the card, the value and the keys are CopyWcs's own.
// Nothing here decides anything, and nothing here feeds the copy, which stays the raw card (R-010).

using System.Globalization;
using System.Text;

namespace CopyWcs;

/// <summary>The diagnostic log's way of writing values.</summary>
internal static class LogText
{
    /// <summary>The invariant culture, for every number in the log.</summary>
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>
    /// The header keys a read line names (R-042): what the image is, whether its data sits in the
    /// primary HDU, whether its rows were flipped, and what solve it holds.
    /// </summary>
    private static readonly string[] DecidingKeys =
        ["BITPIX", "NAXIS", "NAXIS1", "NAXIS2", "NAXIS3", "EXTEND", "CTYPE1", "CTYPE2", "ROWORDER", "A_ORDER", "PLTSOLVD"];

    /// <summary>An integer, invariant.</summary>
    /// <param name="v">The value.</param>
    /// <returns>The text: <c>2880</c>, <c>-1</c>.</returns>
    internal static string Int(long v) => v.ToString(Inv);

    /// <summary>An integer that may be unknown: <see cref="Int(long)"/>, or <c>none</c>.</summary>
    /// <param name="v">The value, or null when it cannot be known (the length of a pipe).</param>
    /// <returns>The text.</returns>
    internal static string Int(long? v) => v.HasValue ? Int(v.Value) : "none";

    /// <summary>An elapsed time in milliseconds: <c>1141 ms</c>. The log's short form; the long one is <see cref="Seconds"/>.</summary>
    /// <param name="ms">The milliseconds.</param>
    /// <returns>The text.</returns>
    internal static string Ms(long ms) => Int(ms) + " ms";

    /// <summary>An elapsed time in seconds with one decimal: <c>12.9 s</c>, never whole seconds, so <c>0.8 s</c> does not read as nothing.</summary>
    /// <param name="elapsed">The time.</param>
    /// <returns>The text.</returns>
    internal static string Seconds(TimeSpan elapsed) => elapsed.TotalSeconds.ToString("F1", Inv) + " s";

    /// <summary>A text that may be missing or empty: itself, or <c>none</c>.</summary>
    /// <param name="s">The text, or null.</param>
    /// <returns>The text.</returns>
    internal static string Str(string? s) => string.IsNullOrEmpty(s) ? "none" : s;

    /// <summary>A flag as <c>yes</c> or <c>no</c>.</summary>
    /// <param name="b">The flag.</param>
    /// <returns>The text.</returns>
    internal static string Yes(bool b) => b ? "yes" : "no";

    /// <summary>A size in kibibytes with one decimal: <c>3.2 KiB</c>.</summary>
    /// <param name="bytes">The size in bytes.</param>
    /// <returns>The text.</returns>
    internal static string KiB(long bytes) => (bytes / 1024.0).ToString("F1", Inv) + " KiB";

    /// <summary>A size in mebibytes with one decimal: <c>276.5 MiB</c>.</summary>
    /// <param name="bytes">The size in bytes.</param>
    /// <returns>The text.</returns>
    internal static string MiB(long bytes) => (bytes / (1024.0 * 1024.0)).ToString("F1", Inv) + " MiB";

    /// <summary>A file's size in the unit that reads best: <see cref="KiB"/> below 1 MiB, <see cref="MiB"/> from there.</summary>
    /// <param name="bytes">The size in bytes.</param>
    /// <returns>The text: <c>3.2 KiB</c>, <c>276.5 MiB</c>.</returns>
    internal static string Size(long bytes) => bytes < 1024 * 1024 ? KiB(bytes) : MiB(bytes);

    /// <summary>An image's size as two header integers: <c>100x80</c>; the reader's -1 for a missing key stays -1.</summary>
    /// <param name="width">The <c>NAXIS1</c> value.</param>
    /// <param name="height">The <c>NAXIS2</c> value.</param>
    /// <returns>The text.</returns>
    internal static string Dimensions(int width, int height) => Int(width) + "x" + Int(height);

    /// <summary>A number in scientific notation with its sign always written and up to four decimals: <c>-9.3025E-8</c>, <c>+2.9641E-6</c>; the determinants of R-017.</summary>
    /// <param name="value">The number, or null for none.</param>
    /// <returns>The text, invariant; <c>none</c> for null.</returns>
    internal static string Signed(double? value) => value is { } v ? v.ToString("+0.####E+0;-0.####E+0", Inv) : "none";

    /// <summary>
    /// A header card as the log writes it, which is as the header holds it: its text without the
    /// trailing spaces, each control character, each backslash and each byte above 0x7F written as
    /// <c>\xNN</c>, so a malformed header never puts a NUL byte in the log, a header holding a byte
    /// the standard forbids, which the copy keeps as it is (R-010), is logged as that byte's code
    /// with the card's text staying ASCII (ADR 0010), and every <c>\xNN</c> of it stands for one
    /// byte: a card holding the text <c>\x00</c> is logged <c>\x5Cx00</c> (R-042).
    /// </summary>
    /// <param name="card">The card, normally 80 characters.</param>
    /// <returns>The text.</returns>
    internal static string Card(string card) => CardText(card.TrimEnd(' '));

    /// <summary>
    /// A card's value as written, for the log only. A card with an <c>=</c> gives what follows its
    /// first one, wherever it stands, as the reader takes it (<see cref="FitsHeader.GetInt"/>,
    /// <see cref="FitsHeader.GetString"/>): its leading spaces trimmed, a quoted string up to and
    /// including its closing quote (a doubled quote inside is part of it), anything else up to the
    /// first <c>/</c>, trimmed; so <c>NAXIS1  =100</c> and <c>NAXIS1    = 100</c>, which the reader
    /// reads as 100, give <c>100</c> (R-042). A card with no <c>=</c>, which the reader takes for
    /// one with no value, gives its text from column 9, trimmed, so the log shows what it holds.
    /// Written as <see cref="Card"/> writes a card: control characters, backslashes and bytes above
    /// 0x7F as <c>\xNN</c>.
    /// </summary>
    /// <param name="card">The card; null when the header has none.</param>
    /// <returns>The value's text, or <c>none</c> for a missing card or an empty value.</returns>
    internal static string Value(string? card)
    {
        if (card is null)
        {
            return "none";
        }

        int eq = card.IndexOf('=', StringComparison.Ordinal);
        if (eq < 0)
        {
            return Str(CardText(card.Length > 8 ? card[8..].Trim(' ') : ""));
        }

        string rest = card[(eq + 1)..].TrimStart(' ');
        if (rest.StartsWith('\''))
        {
            for (int i = 1; i < rest.Length; i++)
            {
                if (rest[i] != '\'')
                {
                    continue;
                }

                if (i + 1 < rest.Length && rest[i + 1] == '\'')
                {
                    i++;   // a doubled quote is a quote inside the string
                    continue;
                }

                return CardText(rest[..(i + 1)]);
            }

            return CardText(rest.TrimEnd(' '));   // no closing quote: the text as written
        }

        int slash = rest.IndexOf('/', StringComparison.Ordinal);
        return Str(CardText((slash >= 0 ? rest[..slash] : rest).Trim(' ')));
    }

    /// <summary>The keys a header read names, as <c>KEY=value</c> through <see cref="Value"/>, <c>none</c> for the missing ones.</summary>
    /// <param name="header">The header read.</param>
    /// <returns>The text: <c>BITPIX=16 NAXIS=2 NAXIS1=100 ... PLTSOLVD=T</c>.</returns>
    internal static string Keys(FitsHeader header) =>
        string.Join(" ", DecidingKeys.Select(k => k + "=" + Value(header.GetCard(k))));

    /// <summary>A copy's request: the three paths, each through <see cref="Text"/>, and the three options.</summary>
    /// <param name="r">The request.</param>
    /// <returns>The text: <c>source=a.fit dest=b.fit output=in place optical=yes force=no dryRun=no</c>.</returns>
    internal static string Request(WcsCopyRequest r) =>
        "source=" + Text(r.Source) + " dest=" + Text(r.Dest) + " output=" + (r.Output is { } o ? Text(o) : "in place")
        + " optical=" + Yes(r.IncludeOptical) + " force=" + Yes(r.Force) + " dryRun=" + Yes(r.DryRun);

    /// <summary>
    /// A path or a text the user gave (an argument, an option, a <c>--lang</c> value) as the log
    /// writes it: as given, its backslashes and its letters included, save each control character
    /// (0x00 to 0x1F, 0x7F to 0x9F), written as <c>\xNN</c>, so a line break in it (<c>\x0A</c>)
    /// never splits the line (R-042; Cleanup 15 of the review of 2026-11-16).
    /// </summary>
    /// <param name="s">The text; not null.</param>
    /// <returns>The text, unchanged when it holds no control character.</returns>
    internal static string Text(string s) => Escape(s, char.IsControl);

    /// <summary>A card's text, or a piece of it, with each character <see cref="IsEscapedInCard"/> picks written as <c>\xNN</c>.</summary>
    /// <param name="s">The text, its characters the card's bytes one to one (R-010).</param>
    /// <returns>The text, unchanged when it holds no such character.</returns>
    private static string CardText(string s) => Escape(s, IsEscapedInCard);

    /// <summary>
    /// A text with each character a predicate picks written as <c>\xNN</c>, its code in two hex
    /// digits: a card's control characters and bytes above 0x7F (<see cref="CardText"/>), or a
    /// path's control characters (<see cref="Text"/>).
    /// </summary>
    /// <param name="s">The text.</param>
    /// <param name="escaped">Whether a character is written as its code; only characters up to 0xFF reach it as picked, whose code two digits hold (a card's are bytes, and <see cref="char.IsControl(char)"/> picks none above 0x9F).</param>
    /// <returns>The text, unchanged when it holds no such character.</returns>
    private static string Escape(string s, Func<char, bool> escaped)
    {
        if (!s.Any(escaped))
        {
            return s;
        }

        var sb = new StringBuilder(s.Length + 8);
        foreach (char c in s)
        {
            if (escaped(c))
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

    /// <summary>
    /// Whether a card's character is one the log writes as <c>\xNN</c>: a control character or one
    /// above 0x7F, the code of the byte the file holds (a card's characters are its bytes one to
    /// one, R-010), so a card's text in the log stays ASCII whatever a header holds; and the
    /// backslash, so that a card's own <c>\x</c> text does not read as an escape (Cleanup 16 of the
    /// review of 2026-11-16).
    /// </summary>
    /// <param name="c">The character.</param>
    /// <returns>True below 0x20, for the backslash, for 0x7F and above it.</returns>
    private static bool IsEscapedInCard(char c) => c < 0x20 || c == '\\' || c >= 0x7F;
}
