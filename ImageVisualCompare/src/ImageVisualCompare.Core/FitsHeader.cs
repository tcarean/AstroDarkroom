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
using System.Text;

namespace ImageVisualCompare.Core;

/// <summary>
/// Where the image of a FITS file is and how its samples are stored: everything the header
/// says that the decoder needs, and nothing else of it.
/// </summary>
/// <param name="Width">Pixels in a row: NAXIS1.</param>
/// <param name="Height">Rows in the image: NAXIS2.</param>
/// <param name="Planes">1, shown gray, or 3: red, green, blue, one whole plane after another.</param>
/// <param name="BitPix">The FITS sample type: 8, 16, 32 for integers, -32, -64 for floats.</param>
/// <param name="BZero">
/// Added to every stored sample once BSCALE has multiplied it: BZERO, 0 when the header has none.
/// </param>
/// <param name="BScale">
/// What every stored sample is multiplied by: BSCALE, 1 when the header has none.
/// </param>
/// <param name="DataOffset">Where the first sample is, in bytes from the start of the file.</param>
public sealed record FitsImageLayout(
    int Width,
    int Height,
    int Planes,
    int BitPix,
    double BZero,
    double BScale,
    long DataOffset)
{
    public bool IsFloat => BitPix < 0;

    public int BitsPerChannel => Math.Abs(BitPix);

    public int BytesPerSample => BitsPerChannel / 8;

    public long PlaneBytes => (long)Width * Height * BytesPerSample;

    public long DataBytes => PlaneBytes * Planes;

    /// <summary>Maps a row as the file orders them to the row it is in the image.</summary>
    /// <param name="fileRow">The row's place in the file, 0 for the first one stored.</param>
    /// <returns>
    /// The image row, 0 at the top, that a row of the file is: counted from the bottom, as
    /// Siril shows every FITS, whatever the header's ROWORDER says (ADR 0039).
    /// </returns>
    public int DisplayRow(int fileRow) => Height - 1 - fileRow;

    /// <summary>Says what the file is, for the status bar and for the pair's canvas.</summary>
    /// <param name="path">The file this layout was read from.</param>
    /// <param name="valueRange">
    /// Set only once the samples have been seen, for a float file that was not in 0 to 1.
    /// </param>
    /// <returns>
    /// The image's size, |BITPIX| as its bits, gray for one plane or RGB for three, whether it
    /// is float, and that it is shown as stored.
    /// </returns>
    public ImageInfo Describe(string path, string? valueRange = null) => new(
        path,
        Width,
        Height,
        BitsPerChannel,
        Planes == 3 ? ColorChannels.Rgb : ColorChannels.Gray,
        IsFloat,
        valueRange,
        ShownAsStored: true);
}

/// <summary>
/// Reads the header of a FITS file: 80-byte cards in blocks of 2880 bytes, one header and one
/// data block per unit, the units one after another. Started from the reader of
/// AstroPhotoAnalyzer; what differs is in ADR 0029.
/// </summary>
public static class FitsHeader
{
    public const int BlockSize = 2880;

    /// <summary>The size of one card, in bytes; 36 cards make a <see cref="BlockSize"/>.</summary>
    public const int CardSize = 80;

    /// <summary>The bytes of a card's keyword field, its columns 1 to 8.</summary>
    private const int KeywordSize = 8;

    /// <summary>The most axes the standard allows a unit.</summary>
    private const int MaxAxes = 999;

    /// <summary>
    /// The widest row whose samples, at 8 bytes each, still fit one array: 268 435 448.
    /// <see cref="int.MaxValue"/> / 8 let seven wider rows through whose bytes fit an
    /// <see cref="int"/> but not <see cref="Array.MaxLength"/> (ADR 0071).
    /// </summary>
    private static readonly int MaxWidth = Array.MaxLength / 8;

    private static readonly byte[] Signature = "SIMPLE  ="u8.ToArray();

    /// <summary>
    /// Looks at the first bytes of a stream for the signature every FITS file starts with. The
    /// extension is not asked: a FITS picked under "All files" is still one, and a PNG named
    /// .fit is still not.
    /// </summary>
    /// <param name="stream">
    /// Read from its current position, the start of the file; left where the read stopped.
    /// </param>
    /// <returns>Whether the stream starts as every FITS file does, with <c>SIMPLE  =</c>.</returns>
    public static bool IsFits(Stream stream)
    {
        Span<byte> start = stackalloc byte[Signature.Length];
        return stream.ReadAtLeast(start, start.Length, throwOnEndOfStream: false) == start.Length
            && start.SequenceEqual(Signature);
    }

    /// <summary>
    /// The first unit that holds an image: the primary, or an IMAGE extension. An empty primary
    /// and a table are stepped over. Reads headers only, and checks against the length of the
    /// stream that the data is all there. The header is not trusted: a size that is negative,
    /// or that no file could hold, is refused before anything is computed from it.
    /// </summary>
    /// <param name="stream">
    /// Seekable, at the start of the file; left at the image's first sample.
    /// </param>
    /// <returns>Where the image's samples are and how they are stored.</returns>
    /// <exception cref="NotSupportedException">The file has no image this program can show.</exception>
    /// <exception cref="EndOfStreamException">
    /// The file is cut short inside a header or in the image data, or a header's card has a
    /// keyword that is not printable ASCII, which ends a header that lost its <c>END</c> card.
    /// An extension cut inside its first block reads as no image instead
    /// (<see cref="NotSupportedException"/>).
    /// </exception>
    public static FitsImageLayout ReadLayout(Stream stream)
    {
        bool primary = true;
        while (true)
        {
            Dictionary<string, string>? cards = ReadCards(stream, primary);
            if (cards is null)
            {
                throw NoImage();
            }

            if (IsTrue(cards, "ZIMAGE"))
            {
                throw new NotSupportedException(UiText.Current.FitsTileCompressed);
            }

            long axes = Count(cards, "NAXIS", 0);
            if (axes > MaxAxes)
            {
                throw InvalidHeader();
            }

            long width = Count(cards, "NAXIS1", 0);
            long height = Count(cards, "NAXIS2", 0);
            bool holdsImages = primary || Text(cards, "XTENSION") == "IMAGE";

            if (holdsImages && axes >= 2 && width > 0 && height > 0)
            {
                return Layout(cards, (int)axes, width, height, stream);
            }

            long next = stream.Position + DataBlockBytes(cards, (int)axes);
            if (next > stream.Length || next < 0)
            {
                throw NoImage();
            }

            stream.Position = next;
            primary = false;
        }
    }

    /// <summary>
    /// The bytes a unit's data takes in the file, to the end of its last block: the standard's
    /// |BITPIX| / 8 x GCOUNT x (PCOUNT + NAXIS1 x ... x NAXISn). Random groups, whose first
    /// axis is 0, leave that axis out of the product.
    /// </summary>
    /// <param name="cards">The unit's header, keyword to value.</param>
    /// <param name="axes">NAXIS of the unit, 0 to 999.</param>
    /// <returns>
    /// The bytes, rounded up to whole 2880-byte blocks; 0 for a unit with no axes, which the
    /// standard gives no data at all, whatever its PCOUNT.
    /// </returns>
    /// <exception cref="NotSupportedException">
    /// The header is not valid: a count that is not a whole number, a negative one, or a product
    /// that overflows; a unit with no axes is checked the same way.
    /// </exception>
    private static long DataBlockBytes(Dictionary<string, string> cards, int axes)
    {
        try
        {
            checked
            {
                // Read, and so checked, for every unit: a header that cannot be trusted is refused
                // whether or not its data would be counted.
                long bytesPerSample = Math.Abs(Count(cards, "BITPIX", 0, signed: true)) / 8;
                long groupCount = Count(cards, "GCOUNT", 1);
                long parameterCount = Count(cards, "PCOUNT", 0);

                // NAXIS = 0 means no data follow the header. The empty product would be one
                // sample, and a PCOUNT left in such a header would be counted too; either way the
                // next header would be looked for a block too far, and the image behind it never
                // found.
                if (axes == 0)
                {
                    return 0;
                }

                long samples = 1;
                bool groups = IsTrue(cards, "GROUPS") && Count(cards, "NAXIS1", 1) == 0;
                for (int axis = groups ? 2 : 1; axis <= axes; axis++)
                {
                    samples *= Count(cards, "NAXIS" + axis.ToString(CultureInfo.InvariantCulture), 1);
                }

                long dataBytes = bytesPerSample * groupCount * (parameterCount + samples);
                return (dataBytes + BlockSize - 1) / BlockSize * BlockSize;
            }
        }
        catch (OverflowException)
        {
            throw InvalidHeader();
        }
    }

    /// <summary>
    /// Checks the image unit whose header was just read against what this program can show and
    /// against the length of the stream, and lays it out.
    /// </summary>
    /// <param name="cards">The unit's header, keyword to value.</param>
    /// <param name="axes">NAXIS, 2 or more.</param>
    /// <param name="width">NAXIS1, above 0.</param>
    /// <param name="height">NAXIS2, above 0.</param>
    /// <param name="stream">Right after the header, where the samples start.</param>
    /// <returns>Where the image's samples are and how they are stored.</returns>
    /// <exception cref="NotSupportedException">
    /// More than three axes, a third axis of other than 1 or 3 planes, a BITPIX outside the
    /// five, an image too large to show, or a header that is not valid.
    /// </exception>
    /// <exception cref="EndOfStreamException">The file ends before the image data does.</exception>
    private static FitsImageLayout Layout(
        Dictionary<string, string> cards, int axes, long width, long height, Stream stream)
    {
        if (axes > 3)
        {
            throw new NotSupportedException(UiText.Current.FitsAxes(axes));
        }

        long planes = axes == 3 ? Count(cards, "NAXIS3", 1) : 1;
        if (planes is not (1 or 3))
        {
            throw new NotSupportedException(UiText.Current.FitsPlanes(planes));
        }

        long bitPix = Count(cards, "BITPIX", 0, signed: true);
        if (bitPix is not (8 or 16 or 32 or -32 or -64))
        {
            throw new NotSupportedException(UiText.Current.FitsBitPix(bitPix));
        }

        // A row of samples and a row of Bgra32 are each one array, so a width past this cannot
        // be decoded whatever the machine; the height only has to be a row number.
        if (width > MaxWidth || height > int.MaxValue)
        {
            throw TooLarge(width, height);
        }

        // ROWORDER is not read: Siril shows every FITS bottom-up and uses the keyword only for
        // the Bayer pattern, and a file saying TOP-DOWN over bottom-up data exists (ADR 0039).
        var layout = new FitsImageLayout(
            (int)width,
            (int)height,
            (int)planes,
            (int)bitPix,
            Number(cards, "BZERO", 0),
            Number(cards, "BSCALE", 1),
            stream.Position);

        // 2^31 x 2^31 doubles would not fit a 64-bit count, and a count that wrapped to a
        // negative number would pass the comparison below.
        if (width * height > long.MaxValue / (layout.BytesPerSample * planes) - layout.DataOffset)
        {
            throw TooLarge(width, height);
        }

        if (layout.DataOffset + layout.DataBytes > stream.Length)
        {
            throw new EndOfStreamException(UiText.Current.FitsDataEndsEarly);
        }

        return layout;
    }

    /// <summary>Makes the refusal for a file in which no unit holds an image.</summary>
    /// <returns>The exception to throw; its message is what the user reads.</returns>
    private static NotSupportedException NoImage() => new(UiText.Current.FitsNoImage);

    /// <summary>Makes the refusal for a header that cannot be trusted.</summary>
    /// <returns>The exception to throw; its message is what the user reads.</returns>
    private static NotSupportedException InvalidHeader() => new(UiText.Current.FitsInvalidHeader);

    /// <summary>Makes the refusal for an image too large to decode.</summary>
    /// <param name="width">The image's width, as its header gives it.</param>
    /// <param name="height">The image's height, as its header gives it.</param>
    /// <returns>
    /// The exception to throw; its message, naming the size, is what the user reads.
    /// </returns>
    private static NotSupportedException TooLarge(long width, long height) =>
        new(UiText.Current.FitsImageTooLarge(width, height));

    /// <summary>Reads one header, a block at a time, up to its END card.</summary>
    /// <param name="stream">At the start of a header; left after the header's last block.</param>
    /// <param name="primary">
    /// True for the file's first header, which needs no XTENSION keyword.
    /// </param>
    /// <returns>
    /// The cards of one header up to END, keyword to value without its comment (a card has a
    /// value when its ninth character is <c>=</c>, and the value starts right after it), or
    /// null when no header starts here: at the end of the stream, or, after the primary, at a
    /// block that is cut short or does not start with XTENSION (some programs leave padding or
    /// their own data after the last unit).
    /// </returns>
    /// <exception cref="EndOfStreamException">
    /// The header's cards end before END: the stream ends inside the primary header, or inside
    /// any header after its first block, or a card's keyword holds a byte that is not printable
    /// ASCII.
    /// </exception>
    private static Dictionary<string, string>? ReadCards(Stream stream, bool primary)
    {
        var cards = new Dictionary<string, string>(StringComparer.Ordinal);
        byte[] block = new byte[BlockSize];
        bool first = true;

        while (true)
        {
            int read = stream.ReadAtLeast(block, BlockSize, throwOnEndOfStream: false);
            if (first && !primary && (read < BlockSize || !block.AsSpan().StartsWith("XTENSION"u8)))
            {
                return null;
            }

            if (read == 0 && first)
            {
                return null;
            }

            if (read < BlockSize)
            {
                throw new EndOfStreamException(UiText.Current.FitsHeaderEndsEarly);
            }

            first = false;
            for (int offset = 0; offset < BlockSize; offset += CardSize)
            {
                // A keyword is printable ASCII; a byte outside it says the header is over and what
                // follows is data, a header that lost its END. cfitsio stops there too, with "this
                // may indicate a missing END keyword", and so binary data ends the read within its
                // first block instead of the whole file being taken for cards (ADR 0073). Read on
                // the bytes: Encoding.ASCII would turn one over 127 into a printable '?'.
                if (!IsKeyword(block.AsSpan(offset, KeywordSize)))
                {
                    throw new EndOfStreamException(UiText.Current.FitsHeaderEndsEarly);
                }

                string card = Encoding.ASCII.GetString(block, offset, CardSize);
                string key = card[..8].TrimEnd();
                if (key == "END")
                {
                    return cards;
                }

                // The value from right after the "=", not from the column after it: the standard
                // puts a space there, but a card written without one is read by cfitsio, and so
                // by Siril, from the "=" on, and skipping a character unseen would cut the first
                // digit of such a value (ADR 0057).
                if (key.Length > 0 && card[8] == '=')
                {
                    cards[key] = Value(card[9..]);
                }
            }
        }
    }

    /// <summary>
    /// Tells whether the keyword field of a card holds only printable ASCII, 32 to 126, as the
    /// standard asks of every byte of a header; the value and the comment are not looked at,
    /// as cfitsio does not look at them while it searches for END.
    /// </summary>
    /// <param name="keyword">The card's first <see cref="KeywordSize"/> bytes.</param>
    /// <returns>True when every byte is printable ASCII.</returns>
    private static bool IsKeyword(ReadOnlySpan<byte> keyword)
    {
        foreach (byte b in keyword)
        {
            if (b is < 32 or > 126)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Takes the value of a card without its comment. A string comes without its quotes and
    /// without the spaces FITS pads it with, and a quote written twice inside it is one quote,
    /// as the standard writes one (<c>'O''HARA'</c> is <c>O'HARA</c>); a slash inside the quotes
    /// is not a comment.
    /// </summary>
    /// <param name="field">
    /// The card from column 10 on, right after its <c>=</c>: the space the standard puts
    /// there, if the file has it, then the value, then any comment after a slash.
    /// </param>
    /// <returns>The value, trimmed; a string that is never closed runs to the card's end.</returns>
    private static string Value(string field)
    {
        string trimmed = field.TrimStart();
        if (trimmed.StartsWith('\''))
        {
            var text = new StringBuilder(trimmed.Length);
            for (int i = 1; i < trimmed.Length; i++)
            {
                if (trimmed[i] == '\'')
                {
                    if (i + 1 < trimmed.Length && trimmed[i + 1] == '\'')
                    {
                        text.Append('\'');
                        i++;
                        continue;
                    }

                    break;
                }

                text.Append(trimmed[i]);
            }

            return text.ToString().TrimEnd();
        }

        int slash = field.IndexOf('/', StringComparison.Ordinal);
        return (slash >= 0 ? field[..slash] : field).Trim();
    }

    /// <summary>Looks up a keyword's value as text.</summary>
    /// <param name="cards">The header, keyword to value.</param>
    /// <param name="key">The keyword, in capitals.</param>
    /// <returns>The value, or an empty string when the header has no such keyword.</returns>
    private static string Text(Dictionary<string, string> cards, string key) =>
        cards.TryGetValue(key, out string? value) ? value : string.Empty;

    /// <summary>Reads a logical keyword.</summary>
    /// <param name="cards">The header, keyword to value.</param>
    /// <param name="key">The keyword, in capitals.</param>
    /// <returns>
    /// True only when the value is <c>T</c>; false when it is anything else or missing.
    /// </returns>
    private static bool IsTrue(Dictionary<string, string> cards, string key) => Text(cards, key) == "T";

    /// <summary>
    /// Reads a keyword the layout is computed from: an integer, and except for BITPIX not a
    /// negative one. A value that is neither makes the header invalid; it is never read as its
    /// default, which would step over a heap of 3 000 000 000 bytes as if it were empty.
    /// </summary>
    /// <param name="cards">The header, keyword to value.</param>
    /// <param name="key">The keyword, in capitals.</param>
    /// <param name="fallback">The value when the header has no such keyword.</param>
    /// <param name="signed">True for BITPIX, whose float types are negative.</param>
    /// <returns>The integer.</returns>
    /// <exception cref="NotSupportedException">
    /// The value is not an integer, or is negative where <paramref name="signed"/> is false.
    /// </exception>
    private static long Count(Dictionary<string, string> cards, string key, long fallback, bool signed = false)
    {
        if (!cards.TryGetValue(key, out string? value))
        {
            return fallback;
        }

        if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed)
            || (parsed < 0 && !signed))
        {
            throw InvalidHeader();
        }

        return parsed;
    }

    /// <summary>
    /// Reads a real-valued keyword, BZERO or BSCALE. Like <see cref="Count"/>, it never reads a
    /// value it cannot make out as the default: a BZERO of 32768 taken for 0 would show the
    /// image 32,768 too low, with nothing to say why (ADR 0058).
    /// </summary>
    /// <param name="cards">The header, keyword to value.</param>
    /// <param name="key">The keyword, in capitals.</param>
    /// <param name="fallback">The value when the header has no such keyword.</param>
    /// <returns>
    /// The number, read with an E or, as FITS also writes one, a capital D exponent; always
    /// finite.
    /// </returns>
    /// <exception cref="NotSupportedException">
    /// The header is not valid: the value is not a number (text, an empty value, a lower-case
    /// <c>d</c> as the exponent letter, a decimal comma), or it parses to NaN or an infinity, as
    /// "NaN", "Infinity" and an exponent too large (1D999) do.
    /// </exception>
    private static double Number(Dictionary<string, string> cards, string key, double fallback)
    {
        if (!cards.TryGetValue(key, out string? value))
        {
            return fallback;
        }

        // FITS allows a Fortran exponent, 1.0D3. A scale or an offset that is not finite would
        // make every level black or white; it is refused like text that is no number at all.
        return double.TryParse(value.Replace('D', 'E'), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed)
            && double.IsFinite(parsed)
            ? parsed
            : throw InvalidHeader();
    }
}
