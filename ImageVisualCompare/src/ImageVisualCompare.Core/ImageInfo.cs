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

/// <summary>How the decoder saw the source file.</summary>
public enum ColorChannels
{
    Unknown,
    Gray,

    /// <summary>
    /// Gray and alpha, two samples a pixel: a PNG or TIFF that WIC widens to RGBA, told by the
    /// file's own header (ADR 0077).
    /// </summary>
    GrayAlpha,
    Rgb,
    Rgba,
    Indexed,

    /// <summary>
    /// Red, green and blue in one 16-bit word, 5, 6 and 5 bits: no one depth names its
    /// channels, so the depth is worded by the layout and the bits are the whole pixel's.
    /// </summary>
    Rgb565,
}

/// <summary>
/// What was actually loaded from disk. No logic branches on the bit depth or channel
/// layout — everything is normalised to Bgra32 for display — so this exists purely to
/// report the truth to the user in the status bar instead of leaving them to guess.
/// </summary>
/// <param name="Path">The file, as the loader was given it.</param>
/// <param name="PixelWidth">The image's width in the file, in pixels.</param>
/// <param name="PixelHeight">The image's height in the file, in pixels.</param>
/// <param name="BitsPerChannel">
/// Bits of one channel as stored, from 1 to 64; for a WIC format this program does not
/// recognise, and for <see cref="ColorChannels.Rgb565"/>, whose channels differ, the bits of a
/// whole pixel.
/// </param>
/// <param name="Channels">
/// The channel layout as stored; <see cref="ColorChannels.Unknown"/> for a format this program
/// does not recognise.
/// </param>
/// <param name="IsFloat">
/// True when the samples are floating point, in a FITS of BITPIX -32 or -64 or in a float TIFF
/// (R-090); <see cref="FormatDescription"/> then says "float".
/// </param>
/// <param name="ValueRange">
/// The range a float file's values were read in, when it is not 0 to 1
/// (<see cref="FitsScale.SixteenBitRange"/>). Known only once the samples have been read, so
/// null after a probe, and null for every other file.
/// </param>
/// <param name="ShownAsStored">
/// True when the samples are shown as stored by the project's own level rule, a FITS (ADR
/// 0029) or a float TIFF (ADR 0035): the files whose display mode can be other than linear
/// (R-110). Known from the probe on. Not a format: what the loader does with the file.
/// </param>
public sealed record ImageInfo(
    string Path,
    int PixelWidth,
    int PixelHeight,
    int BitsPerChannel,
    ColorChannels Channels,
    bool IsFloat = false,
    string? ValueRange = null,
    bool ShownAsStored = false)
{
    public string FileName => System.IO.Path.GetFileName(Path);

    public string Dimensions => DimensionsOf(PixelWidth, PixelHeight);

    /// <summary>
    /// Words a size in pixels, the same in both languages: the image's, and the canvas of a
    /// padded pair (<see cref="PadPlan.Dimensions"/>).
    /// </summary>
    /// <param name="width">The width, in pixels.</param>
    /// <param name="height">The height, in pixels.</param>
    /// <returns>The size, <c>5938 × 3888</c>.</returns>
    public static string DimensionsOf(int width, int height) => $"{width} × {height}";

    /// <summary>
    /// The source format in words, in the interface's language (<see cref="UiText.Format"/>), for
    /// example "16-bit RGB", or "32-bit float RGB (0..65535)" for a FITS whose floats were not in
    /// 0 to 1.
    /// </summary>
    public string FormatDescription
    {
        get
        {
            string format = UiText.Current.Format(BitsPerChannel, IsFloat, Channels);
            return ValueRange is null ? format : $"{format} ({ValueRange})";
        }
    }

    /// <summary>Bytes the image occupies once converted to Bgra32.</summary>
    public long DisplayBytes => (long)PixelWidth * PixelHeight * 4;
}
