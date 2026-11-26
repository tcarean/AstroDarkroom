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

// FitsReader.cs - our own FITS reader (no dependencies).
// Header of 80-byte cards in 2880-byte blocks, then big-endian binary data.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NLog;
using static FlatCheck.Ui;

namespace FlatCheck
{
    /// <summary>
    /// Reads a FITS file: the first HDU with a 2D image (the primary one or an IMAGE extension,
    /// never a table, R-136), its planes averaged into one raster
    /// whose row 0 is the file's LAST row (the frame as Siril shows it, R-130), the header's
    /// cards as a dictionary and as they stand, and the CFA order from BAYERPAT.
    /// </summary>
    internal sealed class FitsReader : IFrameReader
    {
        /// <summary>
        /// Claims only the FITS extensions. The files NO ONE claims still end up here, but that
        /// decision is ImageLoader's and is written there - it does not hide in a "Handles that
        /// always returns true".
        /// </summary>
        /// <param name="path">The file's path; only its extension is looked at.</param>
        /// <returns>True for .fit, .fits or .fts, any case.</returns>
        public bool Handles(string path) => IsFitsPath(path);

        static readonly string[] Extensions = { ".fit", ".fits", ".fts" };

        /// <summary>
        /// The FITS extensions, exposed for the same reason as RawReader.RawExtensions: the WPF
        /// application lists the frames of flats/ by them for the histogram tab, and a second
        /// list would have diverged from this one.
        /// </summary>
        internal static IReadOnlyList<string> FitsExtensions => Extensions;

        /// <summary>
        /// The extension only, as for raws. It is a LISTING rule, not a dispatch rule: what no
        /// one claims still ends up here, by ImageLoader's decision.
        /// </summary>
        /// <param name="path">The file's path; null or empty allowed.</param>
        /// <returns>True when the extension is a FITS one.</returns>
        internal static bool IsFitsPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string ext = Path.GetExtension(path).ToLowerInvariant();
            return Array.IndexOf(Extensions, ext) >= 0;
        }

        static string NotSimple => T("FITS: the file does not begin with SIMPLE.", "FITS: fisierul nu incepe cu SIMPLE.");
        static string HeaderIncomplete => T("FITS: incomplete header.", "FITS: header incomplet.");

        /// <summary>The refusal of a file whose image is stored as a tile-compressed table
        /// (R-136, ADR 0105): it says what the file is and what to do, since the pixels are
        /// there and only this reader cannot take them.</summary>
        static string CompressedImage => T(
            "FITS: the image is stored compressed (tile compression, as Siril's FITS compression or fpack write it), "
          + "which FlatCheck does not read. Save the file without compression.",
            "FITS: imaginea e stocata comprimat (compresie pe dale, cum o scriu compresia FITS din Siril sau fpack), "
          + "iar FlatCheck nu o citeste. Salveaza fisierul fara compresie.");

        /// <summary>
        /// The refusal of a data area shorter than its header declares, a copy cut
        /// mid-transfer (R-009). Both counts are in the message so the reader of the error sees
        /// how much is missing.
        /// </summary>
        /// <param name="announced">The bytes of pixels the header's NAXISn and BITPIX promise.</param>
        /// <param name="held">The bytes the file holds after that header, fewer than announced.</param>
        /// <returns>The message, in the current language.</returns>
        static string DataCut(long announced, long held)
        {
            string n = announced.ToString(CultureInfo.InvariantCulture);
            string m = held.ToString(CultureInfo.InvariantCulture);
            return T(
                "FITS: data cut short: the header announces " + n + " bytes of pixels, the file holds only " + m + ".",
                // a label form, so the Romanian numeral needs no "de" agreement for any count
                "FITS: date trunchiate: octeti de pixeli anuntati de header: " + n + ", in fisier doar " + m + ".");
        }

        /// <summary>
        /// A card's keyword: the first 8 bytes, without blanks. One definition for both reads,
        /// which share the whole card loop (<see cref="AddCards"/>).
        /// </summary>
        /// <param name="card">The card's text, normally 80 characters.</param>
        /// <returns>The keyword; empty for a card shorter than 8 characters.</returns>
        static string KeyOf(string card) => card.Length >= 8 ? card.Substring(0, 8).Trim() : "";

        /// <summary>
        /// The file's magic: the first card of the primary HDU is SIMPLE, otherwise it is not a
        /// FITS and both reads refuse the file with the same message (ADR 0057).
        /// <paramref name="length"/> is how much was actually read into
        /// <paramref name="bytes"/>: a file that is empty or shorter than a keyword is refused
        /// the same way. Throws InvalidDataException.
        /// </summary>
        /// <param name="bytes">The start of the file.</param>
        /// <param name="length">How many of <paramref name="bytes"/> hold file data.</param>
        static void RequireSimple(byte[] bytes, int length)
        {
            if (length < 8 || KeyOf(Encoding.ASCII.GetString(bytes, 0, Math.Min(length, 80))) != "SIMPLE")
                throw new InvalidDataException(NotSimple);
        }

        /// <summary>
        /// The header of the HDU that holds the image, without its pixels: the HDU the full
        /// load reads, found by the same walk (<see cref="Classify"/>), with the data areas on
        /// the way stepped over by a seek. For whoever wants FOCALLEN, INSTRUME or the size from
        /// a 96 MB master without reading it (the Synthetic tab when the session opens, the
        /// Split tab, the Structure tab's recompare). It refuses what the full load refuses
        /// because of a header, with the same exception and message (R-008): a file that does
        /// not begin with SIMPLE, a header cut before END, a tile-compressed image (R-136), a
        /// header that cannot be right (R-139), a file with no image, a table cut short before
        /// the image. The one refusal it does not share is the image's own pixels cut short
        /// (R-009): it never reads them, the header of such a file is whole, and this read
        /// answers it. It never answers with an empty header (ADR 0057).
        /// </summary>
        /// <param name="path">The FITS file to read.</param>
        /// <returns>The keywords and values of the image's HDU, as <see cref="ValueOf"/> reads
        /// them.</returns>
        internal static IReadOnlyDictionary<string, string> LoadHeader(string path)
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            var block = new byte[2880];
            bool first = true;
            do
            {
                var hdr = new Dictionary<string, string>();
                bool end = false;
                while (!end)
                {
                    int got = 0;
                    while (got < block.Length)
                    {
                        int n = fs.Read(block, got, block.Length - got);
                        if (n <= 0) break;
                        got += n;
                    }
                    if (first) RequireSimple(block, got);
                    first = false;
                    if (got < block.Length) throw new InvalidDataException(HeaderIncomplete);
                    end = AddCards(block, 0, hdr, null);
                }

                Hdu hdu = Classify(hdr, fs.Length - fs.Position, dataRequired: false);
                if (hdu.IsImage) return hdr;
                fs.Position = NextHdu(fs.Position, hdu.DataBytes, fs.Length);
            }
            while (fs.Position < fs.Length);
            throw new Exception(NoImage);
        }

        /// <summary>
        /// Reads the whole file: the first HDU with a 2D image (never a table, and a compressed
        /// image is refused, R-136), its planes averaged, its rows
        /// with the file's first row last (R-130), the header as a dictionary and as raw cards,
        /// the CFA order from BAYERPAT for that row order, and the focal length
        /// and camera. The ADU scale stays null: a FITS does not carry it. Throws
        /// InvalidDataException on a file that is not a FITS, whose header is cut or whose data
        /// area is shorter than the header declares (R-009), and an Exception when no HDU holds
        /// a 2D image or BITPIX is not one of the five (as <see cref="LoadFull"/>).
        /// </summary>
        /// <param name="path">The FITS file to read.</param>
        /// <returns>The frame, its image filled.</returns>
        public LoadedFrame Load(string path)
        {
            var (img, hdr, cards, planes, bitpix) = LoadFull(File.ReadAllBytes(path));

            // The colour order, if the file carries it. Siril writes BAYERPAT on a frame passed
            // through the Conversion tab, and does NOT write it on a debayered one - which is
            // exactly right: there is no mosaic left to name there. The offsets come in through
            // Shift, because an odd crop relative to the sensor shifts the mosaic's phase. And
            // ROWORDER comes in through ForRowOrder: the rows are read with the file's first row
            // last (R-130), so a BOTTOM-UP file is the sensor seen top-down and keeps its pattern,
            // and a file not written bottom-up, of even height, moves the phase by one row.
            CfaPattern cfa = CfaPattern.Parse(HStr(hdr, "BAYERPAT", ""), "BAYERPAT")
                ?.Shift(HInt(hdr, "YBAYROFF", 0), HInt(hdr, "XBAYROFF", 0))
                ?.ForRowOrder(HStr(hdr, "ROWORDER", ""), img.H);

            // A null scale, not an invented one: a FITS really does not carry the ADU levels,
            // and ExposureAnalyzer has to fall back on AutoWhite, not believe a false number.
            var f = new LoadedFrame
            {
                Image = img,
                Header = hdr,
                Scale = null,
                Cfa = cfa,
                Cards = cards,
                Planes = planes,
                Bitpix = bitpix,
            };
            FillShootingInfo(f, hdr);
            // The keywords that decide the reading are ImageLoader's Debug line (one per file,
            // or one per series); every card is here, at Trace.
            if (Log.IsTraceEnabled)
                foreach (string card in cards) Log.Trace("card " + card.TrimEnd());
            return f;
        }

        /// <summary>The diagnostic log: the keywords that decide the reading at <c>Debug</c>,
        /// every card at <c>Trace</c> (R-111).</summary>
        static readonly Logger Log = LogManager.GetLogger(nameof(FitsReader));

        /// <summary>
        /// Only what the header of the image's HDU says: focal length, camera, planes, BITPIX,
        /// CFA order. No pixels and no raw cards (LoadHeader does not keep them; whoever writes
        /// a file back loads everything anyway). What <see cref="LoadHeader"/> refuses throws
        /// here with the same exception and message as Load on the same file (R-008).
        /// </summary>
        /// <param name="path">The FITS file to read.</param>
        /// <returns>The frame's metadata, its image null.</returns>
        public LoadedFrame LoadInfo(string path)
        {
            IReadOnlyDictionary<string, string> hdr = LoadHeader(path);
            int h = HInt(hdr, "NAXIS2", 0);
            var f = new LoadedFrame
            {
                Image = null,
                Header = hdr,
                Scale = null,
                Cfa = CfaPattern.Parse(HStr(hdr, "BAYERPAT", ""), "BAYERPAT")
                    ?.Shift(HInt(hdr, "YBAYROFF", 0), HInt(hdr, "XBAYROFF", 0))
                    ?.ForRowOrder(HStr(hdr, "ROWORDER", ""), h),
                Planes = HInt(hdr, "NAXIS", 2) >= 3 ? Math.Max(1, HInt(hdr, "NAXIS3", 1)) : 1,
                Bitpix = HInt(hdr, "BITPIX", 0),
            };
            FillShootingInfo(f, hdr);
            if (Log.IsDebugEnabled) Log.Debug("header of " + path + ": " + LogText.FitsKeys(hdr));
            return f;
        }

        /// <summary>
        /// What a FITS header knows about the shot: FOCALLEN and INSTRUME. No f-number - Siril
        /// does not write it - and no lens. One place for Load and LoadInfo, so that the two
        /// cannot read the header differently.
        /// </summary>
        /// <param name="f">The frame to fill; its FocalMm and Camera are set.</param>
        /// <param name="hdr">The header's keywords.</param>
        static void FillShootingInfo(LoadedFrame f, IReadOnlyDictionary<string, string> hdr)
        {
            double focal = HDbl(hdr, "FOCALLEN", 0.0);
            string camera = HStr(hdr, "INSTRUME", null);
            f.FocalMm = focal > 0 ? focal : null;
            f.Camera = string.IsNullOrWhiteSpace(camera) ? null : camera.Trim();
        }

        // ========================================================= FITS I/O
        // FITS: a header of 80-byte cards, in 2880-byte blocks. Then the binary data,
        // big-endian. BITPIX: 16=short, 32=int, -32=float, -64=double. Physical value =
        // BZERO + BSCALE * stored_value. Takes the first image HDU with data (NAXIS>=2); a table
        // extension is stepped over (R-136).
        /// <summary>
        /// The image of a FITS already in memory, as <see cref="LoadFull"/> reads it.
        /// </summary>
        /// <param name="raw">The whole file's bytes.</param>
        /// <returns>The image, its planes averaged.</returns>
        internal static Img Load(byte[] raw) => LoadWithHeader(raw).Image;

        /// <summary>
        /// Like <see cref="Load(byte[])"/>, but also returns the cards of the HDU the image came
        /// from. The header used to be parsed and thrown away; <c>--light</c> needs it to find
        /// the focal length and the scale, so that it can refuse a frame with too wide a field
        /// for the test (see LightSuitability). A value is read by <see cref="ValueOf"/>, as
        /// the metadata read reads it.
        /// </summary>
        /// <param name="raw">The whole file's bytes.</param>
        /// <returns>The image and the keywords of its HDU.</returns>
        internal static (Img Image, IReadOnlyDictionary<string, string> Header) LoadWithHeader(byte[] raw)
        {
            var (img, hdr, _, _, _) = LoadFull(raw);
            return (img, hdr);
        }

        /// <summary>
        /// Like <see cref="LoadWithHeader"/>, plus the raw cards of the HDU the image came from
        /// (without END), its number of planes and its BITPIX. The raw cards are what FitsWriter
        /// copies into a file written back; the dictionary cannot be the source, because it
        /// loses the comments. Throws
        /// InvalidDataException on a file that is not a FITS, whose header is cut, whose data
        /// area is shorter than the header declares (R-009, checked for every HDU before a
        /// sample is read), whose image is stored as a tile-compressed table (R-136) or whose
        /// header cannot be right (NAXIS outside 0 to 999, a NAXISn below 0, no BITPIX in an
        /// HDU with data: R-139, checked before a size is computed or a pixel allocated), and
        /// an Exception when no HDU holds a 2D image (a table is none, nor is an HDU with one
        /// axis or with an empty one) or BITPIX is not one of the five.
        /// </summary>
        /// <param name="raw">The whole file's bytes.</param>
        /// <returns>
        /// The image (planes averaged, values BZERO + BSCALE * stored, the file's first row
        /// last, R-130), the keywords, the raw cards, NAXIS3 (1 for a 2D image) and BITPIX.
        /// </returns>
        internal static (Img Image, IReadOnlyDictionary<string, string> Header, IReadOnlyList<string> Cards, int Planes, int Bitpix)
            LoadFull(byte[] raw)
        {
            RequireSimple(raw, raw.Length);
            int pos = 0;
            while (pos < raw.Length)
            {
                var hdr = new Dictionary<string, string>();
                var cards = new List<string>();
                bool end = false;
                while (!end)
                {
                    if (pos + 2880 > raw.Length) throw new InvalidDataException(HeaderIncomplete);
                    end = AddCards(raw, pos, hdr, cards);
                    pos += 2880;
                }

                // What the HDU is, and every refusal a header can earn, are decided in one
                // place for this read and for the metadata read (R-008).
                Hdu hdu = Classify(hdr, raw.Length - pos, dataRequired: true);
                if (hdu.IsImage)
                {
                    int bitpix = HInt(hdr, "BITPIX", 0);
                    int n1 = HInt(hdr, "NAXIS1", 0);
                    int n2 = HInt(hdr, "NAXIS2", 0);
                    int n3 = HInt(hdr, "NAXIS", 0) >= 3 ? HInt(hdr, "NAXIS3", 1) : 1;
                    double bzero = HDbl(hdr, "BZERO", 0.0);
                    double bscale = HDbl(hdr, "BSCALE", 1.0);
                    int bytesPer = Math.Abs(bitpix) / 8;
                    long npix = hdu.Samples;
                    var vals = new double[npix];
                    int p = pos;
                    for (long i = 0; i < npix; i++)
                    {
                        double v = ReadSample(raw, p, bitpix);
                        vals[i] = bzero + bscale * v;
                        p += bytesPer;
                    }
                    // colour (n3 planes, Siril = plane-sequential) -> the mean over the planes.
                    // The file's first row lands on the raster's LAST row, whatever ROWORDER
                    // says: Siril shows every FITS that way up and uses the card only for the
                    // Bayer phase (R-130, ADR 0094), so row 0 of the raster is the top of the
                    // frame as Siril shows it, as it is for a raw read through libraw.
                    var img = new Img(n2, n1);
                    long plane = (long)n1 * n2;
                    for (int y = 0; y < n2; y++)
                    {
                        long src = (long)y * n1, dst = (long)(n2 - 1 - y) * n1;
                        if (n3 <= 1)
                            Array.Copy(vals, src, img.D, dst, n1);
                        else
                            for (int x = 0; x < n1; x++)
                            {
                                double s = 0;
                                for (int c = 0; c < n3; c++) s += vals[c * plane + src + x];
                                img.D[dst + x] = s / n3;
                            }
                    }
                    return (img, hdr, cards, n3, bitpix);
                }
                // an HDU without a usable 2D image: skip its data blocks and go on
                pos = (int)NextHdu(pos, hdu.DataBytes, raw.Length);
            }
            throw new Exception(NoImage);
        }

        /// <summary>The refusal of a file none of whose HDUs holds a 2D image.</summary>
        static string NoImage => T("FITS: no HDU with a 2D image found.", "FITS: niciun HDU cu imagine 2D gasit.");

        /// <summary>
        /// The value of a card, the one reading both reads share (R-008, ADR 0121). The value
        /// starts after the '=' of column 9. One that begins with a quote is a text: it ends at
        /// its closing quote, a doubled quote inside it being one quote, so a slash in a text
        /// stays in it ('A/B cam'). Any other value ends at the '/' of the comment. A text
        /// whose quote never closes is not one by the standard and is read as before: cut at
        /// the first '/', the quotes trimmed.
        /// </summary>
        /// <param name="card">The card's 80 characters, with '=' in column 9.</param>
        /// <returns>The value, without the quotes of a text, the comment and the blanks around
        /// it; empty for a card with nothing after the '='.</returns>
        internal static string ValueOf(string card)
        {
            string rest = card.Substring(9);
            string text = rest.TrimStart();
            if (text.StartsWith("'"))
            {
                var value = new StringBuilder();
                for (int i = 1; i < text.Length; i++)
                {
                    if (text[i] != '\'') { value.Append(text[i]); continue; }
                    if (i + 1 < text.Length && text[i + 1] == '\'') { value.Append('\''); i++; continue; }
                    return value.ToString().Trim();
                }
            }
            int slash = rest.IndexOf('/');
            if (slash >= 0) rest = rest.Substring(0, slash);
            return rest.Trim().Trim('\'').Trim();
        }

        /// <summary>
        /// Reads one 2880-byte header block: every card up to END goes into the dictionary by
        /// its keyword (the last card of a keyword wins) when it has a keyword and '=' in
        /// column 9, its value read by <see cref="ValueOf"/>. The one card loop of both reads.
        /// </summary>
        /// <param name="buffer">The bytes that hold the block.</param>
        /// <param name="offset">Where the block starts in <paramref name="buffer"/>; 2880 bytes
        /// follow it.</param>
        /// <param name="hdr">The keywords and values read so far; added to.</param>
        /// <param name="cards">The cards as they stand, END left out, for a file written back;
        /// added to. Null when the caller does not keep them.</param>
        /// <returns>True when the block holds END, the header's last card; nothing after it is
        /// read.</returns>
        static bool AddCards(byte[] buffer, int offset, Dictionary<string, string> hdr, List<string> cards)
        {
            for (int c = 0; c < 36; c++)
            {
                string card = Encoding.ASCII.GetString(buffer, offset + c * 80, 80);
                string key = KeyOf(card);
                if (key == "END") return true;   // nothing after END matters
                cards?.Add(card);
                if (key.Length > 0 && card[8] == '=') hdr[key] = ValueOf(card);
            }
            return false;
        }

        /// <summary>What an HDU is, as <see cref="Classify"/> reads it from the header.</summary>
        /// <param name="IsImage">True for the HDU that holds the image: two axes or more, none
        /// of them empty, and not a table.</param>
        /// <param name="DataBytes">The length of its data area in bytes, without the padding to
        /// 2880; for a table, its rows and its heap.</param>
        /// <param name="Samples">The product of its axes, the samples of an image; 0 for a
        /// table and for an HDU without data.</param>
        readonly record struct Hdu(bool IsImage, long DataBytes, long Samples);

        /// <summary>
        /// Decides from an HDU's header what the HDU is, and makes every refusal a header can
        /// earn, for both reads (R-008): an axis count outside the standard, a tile-compressed
        /// image (R-136), a BITPIX that is missing or not one of the standard's six in an HDU
        /// with data, an axis below 0 (R-139), a data area the file does not hold (R-009), and
        /// a BITPIX of 64 in the HDU of the image, which this reader does not read.
        /// </summary>
        /// <param name="hdr">The HDU's keywords.</param>
        /// <param name="bytesLeft">The bytes the file holds after this header.</param>
        /// <param name="dataRequired">True when the caller will read the image's pixels (the
        /// full load): the image's own data area must then be whole. False (the metadata read):
        /// only the data areas that must be stepped over are checked, and that of an image
        /// refused for its BITPIX, so that the two reads refuse such a file for the same
        /// reason.</param>
        /// <returns>Whether the HDU is the image, and the length of its data area.</returns>
        /// <exception cref="InvalidDataException">The header cannot be right, the image is
        /// stored compressed, or the data area is cut short.</exception>
        /// <exception cref="Exception">BITPIX is a value this reader does not read.</exception>
        static Hdu Classify(IReadOnlyDictionary<string, string> hdr, long bytesLeft, bool dataRequired)
        {
            int bitpix = HInt(hdr, "BITPIX", 0);
            int naxis = HInt(hdr, "NAXIS", 0);

            // The count of axes first, for a table too (R-139): everything below walks
            // the axes one by one, and a count of two thousand million was as many header
            // lookups before anything was refused.
            if (naxis < 0 || naxis > MaxAxes) throw new InvalidDataException(BadAxisCount(naxis));

            // An extension is an image only when it says so. A table's NAXIS1 x NAXIS2 are
            // its row length and row count, with BITPIX 8, so it would pass for a 2D image
            // of bytes: a tile-compressed image (one 8-byte descriptor per tile) came out as
            // a frame 8 pixels wide and was measured (R-136).
            if (hdr.TryGetValue("XTENSION", out string xtension) && !xtension.StartsWith("IMAGE", StringComparison.OrdinalIgnoreCase))
            {
                if (hdr.TryGetValue("ZIMAGE", out string zimage) && zimage == "T")
                    throw new InvalidDataException(CompressedImage);
                // Any other table: its rows and its heap (PCOUNT bytes after the rows, which
                // NAXISn do not count) are stepped over. The walk only ever moves forward,
                // whatever the header says: a count below zero is a broken header and is taken
                // as zero, and a product that does not fit 64 bits is more bytes than any file
                // holds, so it ends in the cut-data refusal instead of wrapping to a negative
                // step back onto this very header.
                long tableBytes;
                try
                {
                    checked
                    {
                        long rowBytes = naxis > 0 ? 1 : 0;
                        for (int ax = 1; ax <= naxis; ax++) rowBytes *= Math.Max(0, HInt(hdr, "NAXIS" + ax, 1));
                        tableBytes = Math.Abs(bitpix) / 8 * (long)Math.Max(0, HInt(hdr, "GCOUNT", 1)) * (Math.Max(0, HInt(hdr, "PCOUNT", 0)) + rowBytes);
                    }
                }
                catch (OverflowException) { tableBytes = long.MaxValue; }
                if (tableBytes > bytesLeft)
                    throw new InvalidDataException(DataCut(tableBytes, bytesLeft));
                return new Hdu(false, tableBytes, 0);
            }

            // A header that cannot be right is refused before a size is computed from it,
            // a pixel allocated or a step taken (R-139): each of these used to go on, to a
            // walk that stepped back onto this very header, to an allocation the file's
            // length did not bound, or to an exception out of the row copy.
            // an HDU without data (e.g. an empty primary): nothing to step over
            if (naxis == 0) return new Hdu(false, 0, 0);

            // Without a sample size there is no data size: the cut-data bound below saw 0
            // bytes for any NAXIS1 x NAXIS2. The standard's six give a size; 64 is refused
            // further down, only in the HDU that would be read.
            if (HInt(hdr, "BITPIX", int.MinValue) == int.MinValue) throw new InvalidDataException(NoBitpix);
            if (!(bitpix is 8 or 16 or 32 or 64 or -32 or -64)) throw new Exception(UnsupportedBitpix(bitpix));

            // The product of ALL the axes. It used to be n1*n2*max(1,n3), which for a 1-D
            // HDU gave 0 -> pos did not advance, and the data area was parsed as a header,
            // failing with "header incomplet" instead of "niciun HDU cu imagine 2D". An
            // axis of length 0 makes it 0, whatever the others say; a product that does
            // not fit 64 bits is more bytes than any file holds, so it ends in the
            // cut-data refusal below, as for a table.
            int bytesPer = Math.Abs(bitpix) / 8;
            long npix = 1;
            bool empty = false, tooLarge = false;
            for (int ax = 1; ax <= naxis; ax++)
            {
                int length = HInt(hdr, "NAXIS" + ax, 1);
                if (length < 0) throw new InvalidDataException(BadAxis(ax, length));
                if (length == 0) empty = true;
                else if (!tooLarge)
                {
                    try { npix = checked(npix * length); }
                    catch (OverflowException) { tooLarge = true; }
                }
            }
            if (empty) npix = 0;
            long dataBytes;
            try { dataBytes = empty ? 0 : tooLarge ? long.MaxValue : checked(npix * bytesPer); }
            catch (OverflowException) { dataBytes = long.MaxValue; }

            // An image has two axes or more, none of them empty: a header that declares one
            // axis and still carries a NAXIS2 card, or a cube of no planes, has no pixels.
            bool isImage = naxis >= 2 && HInt(hdr, "NAXIS1", 0) > 0 && HInt(hdr, "NAXIS2", 0) > 0 && npix > 0;

            // A file cut mid-transfer: the header promises more bytes than the file holds.
            // Checked for every HDU whose data will be read or stepped over, before a sample
            // is read, so ReadSample never indexes past the end (it used to throw
            // IndexOutOfRangeException). The data alone counts, not the padding to 2880
            // bytes, which a last HDU may lack. The metadata read does not ask it of the
            // image itself, whose pixels it never reads (R-009), unless the image is one this
            // reader refuses anyway (BITPIX 64): then both reads give the full load's reason,
            // the cut first.
            if (dataBytes > bytesLeft && (dataRequired || !isImage || bitpix == 64))
                throw new InvalidDataException(DataCut(dataBytes, bytesLeft));

            if (isImage && bitpix == 64) throw new Exception(UnsupportedBitpix(bitpix));
            return new Hdu(isImage, dataBytes, npix);
        }

        /// <summary>The most axes the standard allows an HDU (<c>NAXIS</c> is 0 to 999).</summary>
        const int MaxAxes = 999;

        /// <summary>
        /// Where the HDU after a data area starts: past the data, padded to whole blocks, and
        /// never past the end of the file (a last HDU may lack its padding) nor before
        /// <paramref name="pos"/>.
        /// </summary>
        /// <param name="pos">Where the data area starts, in bytes from the start of the
        /// file.</param>
        /// <param name="dataBytes">The data area's length in bytes, 0 or more and no more than
        /// the file holds after <paramref name="pos"/>.</param>
        /// <param name="fileLength">The file's length in bytes.</param>
        /// <returns>The next header's offset, at most <paramref name="fileLength"/>.</returns>
        static long NextHdu(long pos, long dataBytes, long fileLength)
            => Math.Min(fileLength, pos + (dataBytes + 2879) / 2880 * 2880);

        /// <summary>The refusal of an axis count the standard does not allow (R-139).</summary>
        /// <param name="naxis">The header's <c>NAXIS</c>.</param>
        /// <returns>The message, in the current language.</returns>
        static string BadAxisCount(int naxis)
        {
            string n = naxis.ToString(CultureInfo.InvariantCulture);
            return T("FITS: invalid header: NAXIS = " + n + "; the standard allows 0 to 999 axes.",
                     "FITS: header invalid: NAXIS = " + n + "; standardul permite intre 0 si 999 de axe.");
        }

        /// <summary>The refusal of an axis shorter than nothing (R-139).</summary>
        /// <param name="axis">Which axis, from 1.</param>
        /// <param name="length">The header's <c>NAXISn</c>, below 0.</param>
        /// <returns>The message, in the current language.</returns>
        static string BadAxis(int axis, int length)
        {
            string card = "NAXIS" + axis.ToString(CultureInfo.InvariantCulture) + " = " + length.ToString(CultureInfo.InvariantCulture);
            return T("FITS: invalid header: " + card + "; an axis cannot be shorter than 0.",
                     "FITS: header invalid: " + card + "; o axa nu poate fi mai scurta de 0.");
        }

        /// <summary>The refusal of an HDU with data and no sample size (R-139).</summary>
        static string NoBitpix => T(
            "FITS: invalid header: BITPIX is missing or not a number.",
            "FITS: header invalid: BITPIX lipseste sau nu e un numar.");

        /// <summary>The refusal of a sample type the reader does not read.</summary>
        /// <param name="bitpix">The header's <c>BITPIX</c>.</param>
        /// <returns>The message, in the current language.</returns>
        static string UnsupportedBitpix(int bitpix)
            => T("unsupported BITPIX: ", "BITPIX neacceptat: ") + bitpix.ToString(CultureInfo.InvariantCulture);

        /// <summary>One big-endian sample, as stored (before BZERO and BSCALE).</summary>
        /// <param name="b">The file's bytes.</param>
        /// <param name="p">The sample's first byte.</param>
        /// <param name="bitpix">8, 16, 32, -32 or -64; anything else throws an Exception.</param>
        /// <returns>The stored value.</returns>
        internal static double ReadSample(byte[] b, int p, int bitpix)
        {
            switch (bitpix)
            {
                case 8: return b[p];
                case 16: return (short)((b[p] << 8) | b[p + 1]);
                case 32: return (int)((b[p] << 24) | (b[p + 1] << 16) | (b[p + 2] << 8) | b[p + 3]);
                case -32:
                    {
                        int bits = (b[p] << 24) | (b[p + 1] << 16) | (b[p + 2] << 8) | b[p + 3];
                        return BitConverter.Int32BitsToSingle(bits);
                    }
                case -64:
                    {
                        long bits = 0;
                        for (int k = 0; k < 8; k++) bits = (bits << 8) | b[p + k];
                        return BitConverter.Int64BitsToDouble(bits);
                    }
                default: throw new Exception(UnsupportedBitpix(bitpix));
            }
        }

        /// <summary>A header value as an integer.</summary>
        /// <param name="h">The header's keywords.</param>
        /// <param name="k">The keyword.</param>
        /// <param name="def">What to return when the keyword is missing or not an integer.</param>
        /// <returns>The value, or <paramref name="def"/>.</returns>
        internal static int HInt(IReadOnlyDictionary<string, string> h, string k, int def)
            => h.TryGetValue(k, out var v) && int.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out var r) ? r : def;
        /// <summary>A header value as a number, read with the invariant culture.</summary>
        /// <param name="h">The header's keywords.</param>
        /// <param name="k">The keyword.</param>
        /// <param name="def">What to return when the keyword is missing or not a number.</param>
        /// <returns>The value, or <paramref name="def"/>.</returns>
        internal static double HDbl(IReadOnlyDictionary<string, string> h, string k, double def)
            => h.TryGetValue(k, out var v) && double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out var r) ? r : def;

        /// <summary>
        /// The raw value of a card, without the quotes around FITS strings. Used for BAYERPAT and
        /// ROWORDER here, for INSTRUME, and for DATE-OBS in the attribution mode, where the date
        /// is not interpreted, only shown to the person.
        /// </summary>
        /// <param name="h">The header's keywords.</param>
        /// <param name="k">The keyword.</param>
        /// <param name="def">What to return when the keyword is missing; null allowed.</param>
        /// <returns>The value, trimmed and unquoted, or <paramref name="def"/>.</returns>
        internal static string HStr(IReadOnlyDictionary<string, string> h, string k, string def)
            => h.TryGetValue(k, out var v) ? v.Trim().Trim('\'').Trim() : def;
    }
}
