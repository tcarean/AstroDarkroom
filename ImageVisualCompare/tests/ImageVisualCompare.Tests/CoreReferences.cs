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

using ImageVisualCompare.Core;

namespace ImageVisualCompare.Tests;

/// <summary>
/// The one-call forms the tests compare against, built only on the members the application
/// itself calls. They lived in Core until the review of 2026-11-13 found the application never
/// called them (ADR 0076); here they keep the tests' checks as they were, and Core holds only
/// what runs.
/// </summary>
internal static class CoreReferences
{
    /// <summary>
    /// The level a value on a scale is shown at, in double precision: brought to 0 to 65535,
    /// rounded to a 16-bit sample by <see cref="FitsScale.SixteenBit"/>, then its high byte. The
    /// level of an integer sample; a float sample's is the high byte of
    /// <see cref="FitsScale.SixteenBitOfFloat"/>, which differs from this for 127 floats (ADR 0055).
    /// </summary>
    /// <param name="value">A sample after BZERO and BSCALE, on the file's own scale.</param>
    /// <param name="fullScale">The value that is white (<see cref="FitsScale.FullScale"/>); above 0.</param>
    /// <returns>The level, 0 to 255.</returns>
    public static byte ToByte(double value, double fullScale) =>
        (byte)(FitsScale.SixteenBit(value * FitsScale.ToSixteenBits(fullScale)) >> 8);

    /// <summary>
    /// Converts one row of float samples to Bgra32 in the linear display, as the float TIFF
    /// load does a band at a time: <see cref="FloatSamples.ToSixteenBit"/>, then a linear
    /// <see cref="DisplayRenderer"/>.
    /// </summary>
    /// <param name="samples">The row: one float a pixel when gray, four (red, green, blue, unread) when not.</param>
    /// <param name="gray">True for a single gray plane.</param>
    /// <param name="bgra">Receives the row, four bytes a pixel, alpha 255.</param>
    /// <param name="fullScale">The value that is white: 1, or 65535 for a rescaled image.</param>
    /// <returns>How many of the row's samples count towards the rescale.</returns>
    public static long ToBgra32(ReadOnlySpan<float> samples, bool gray, Span<byte> bgra, double fullScale)
    {
        int width = gray ? samples.Length : samples.Length / 4;
        int planes = gray ? 1 : 3;
        var planesRow = new ushort[width * planes];
        long above = FloatSamples.ToSixteenBit(samples, gray, planesRow, fullScale);
        new DisplayRenderer(DisplayMode.Linear, width, planes).Render(planesRow, bgra);
        return above;
    }

    /// <summary>The false colour of a level, read back from <see cref="RainbowTable.WriteBgra"/>.</summary>
    /// <param name="level">The equalised level, 0 to 255.</param>
    /// <returns>Red, green and blue, each 0 to 255.</returns>
    public static (byte R, byte G, byte B) Colour(byte level)
    {
        Span<byte> bgra = stackalloc byte[4];
        RainbowTable.WriteBgra(level, bgra);
        return (bgra[2], bgra[1], bgra[0]);
    }

    /// <summary>The level of one sixteen-bit value under a lookup.</summary>
    /// <param name="lookup">The lookup.</param>
    /// <param name="sixteenBit">The value, 0 to 65 535.</param>
    /// <returns>The level, 0 to 255.</returns>
    public static byte Level(this LevelLookup lookup, ushort sixteenBit) => lookup.Table[sixteenBit];

    /// <summary>Counts one sample, as a row of one.</summary>
    /// <param name="histogram">The histogram.</param>
    /// <param name="sixteenBit">The sample's sixteen-bit value, 0 to 65 535.</param>
    public static void Count(this SampleHistogram histogram, ushort sixteenBit) =>
        histogram.Count(new[] { sixteenBit });

    /// <summary>
    /// The viewport position the pan puts an image point at, the inverse of
    /// <see cref="Viewport.ScreenToContent"/>; at a whole scale the point is drawn up to half a
    /// physical pixel from there.
    /// </summary>
    /// <param name="viewport">The view.</param>
    /// <param name="contentX">The point, in image pixels from the image's left edge.</param>
    /// <param name="contentY">The point, in image pixels from the image's top edge.</param>
    /// <returns>The position, in physical pixels from the viewport's top-left corner.</returns>
    public static PointD ContentToScreen(this Viewport viewport, double contentX, double contentY) =>
        new((contentX - viewport.OffsetX) * viewport.Scale, (contentY - viewport.OffsetY) * viewport.Scale);

    /// <summary>
    /// Reads one row as the file numbers them into Bgra32 in the linear display:
    /// <see cref="FitsRowDecoder.ReadFileRow"/>, then a linear <see cref="DisplayRenderer"/>.
    /// </summary>
    /// <param name="decoder">The decoder.</param>
    /// <param name="fileRow">The row's place in the file.</param>
    /// <param name="bgra">Receives the row: the image's width in pixels, four bytes each.</param>
    public static void ReadFileRow(this FitsRowDecoder decoder, int fileRow, Span<byte> bgra)
    {
        int width = bgra.Length / 4;
        var planesRow = new ushort[decoder.RowSamples];
        decoder.ReadFileRow(fileRow, planesRow);
        new DisplayRenderer(DisplayMode.Linear, width, decoder.RowSamples / width).Render(planesRow, bgra);
    }
}
