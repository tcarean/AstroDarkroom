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
/// The passes a decode of samples shown as stored makes over its rows, the same for a FITS and
/// for a float TIFF: whether a float file counts in 0 to 1 or in 0 to 65535 is known only once
/// every sample has been seen (R-016), and a mode that equalises needs every sample counted
/// before any pixel (R-110). So the rare rescaled file pays for a second pass, rather than every
/// file holding its floats, and an equalising mode counts first and renders after.
/// </summary>
public static class DecodePasses
{
    /// <summary>
    /// Runs the passes: in the linear mode one rendering pass, and a second one on the 0 to
    /// 65535 scale when the first shows the file counts so; in an equalising mode a counting
    /// pass, another on that scale after <see cref="DisplayRenderer.ClearCounts"/> when the file
    /// counts so, then <see cref="DisplayRenderer.Prepare"/> and a rendering pass.
    /// </summary>
    /// <param name="renderer">The renderer of the mode asked for, not yet used.</param>
    /// <param name="bitPix">
    /// The sample type in FITS's terms, the file's <c>BITPIX</c>, or -32 for a float TIFF: what
    /// <see cref="FitsScale.FullScale"/> and <see cref="FitsScale.IsRescaled"/> take.
    /// </param>
    /// <param name="samples">How many samples the image has, all planes.</param>
    /// <param name="pass">
    /// One pass over every row on a full scale (<see cref="FitsScale.FullScale"/>'s value that
    /// is white); <c>render</c> false counts each row into <paramref name="renderer"/>, true
    /// renders it. Returns how many samples were above <see cref="FitsScale.RescaleThreshold"/>.
    /// </param>
    /// <returns>
    /// The first pass's count above the threshold, and the range the values were read in:
    /// <see cref="FitsScale.SixteenBitRange"/> for a rescaled file, null otherwise.
    /// </returns>
    public static (long Above, string? ValueRange) Run(
        DisplayRenderer renderer, int bitPix, long samples, Func<double, bool, long> pass)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(pass);

        double fullScale = FitsScale.FullScale(bitPix);
        if (!renderer.NeedsCount)
        {
            long rendered = pass(fullScale, true);
            if (!FitsScale.IsRescaled(bitPix, rendered, samples))
            {
                return (rendered, null);
            }

            pass(FitsScale.FullScale(bitPix, rescaled: true), true);
            return (rendered, FitsScale.SixteenBitRange);
        }

        long above = pass(fullScale, false);
        string? valueRange = null;
        if (FitsScale.IsRescaled(bitPix, above, samples))
        {
            fullScale = FitsScale.FullScale(bitPix, rescaled: true);
            valueRange = FitsScale.SixteenBitRange;
            renderer.ClearCounts();
            pass(fullScale, false);
        }

        renderer.Prepare();
        pass(fullScale, true);
        return (above, valueRange);
    }
}
