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
/// The passes both loaders make over samples shown as stored, once written in each loader (the
/// review of 2026-11-13, its cleanup list): which passes, on which scale, counting or rendering.
/// </summary>
public class DecodePassesTests
{
    private const long Samples = 100;

    /// <summary>Runs the passes with a pass that records its calls and returns the counts given in turn.</summary>
    private static (List<(double FullScale, bool Render)> Calls, long Above, string? Range) Run(
        DisplayMode mode, int bitPix, params long[] aboveByPass)
    {
        var renderer = new DisplayRenderer(mode, 1, 1);
        var calls = new List<(double, bool)>();
        (long above, string? range) = DecodePasses.Run(renderer, bitPix, Samples, (fullScale, render) =>
        {
            calls.Add((fullScale, render));
            if (render)
            {
                renderer.Render([1], new byte[4]);
            }

            return aboveByPass[calls.Count - 1];
        });

        return (calls, above, range);
    }

    [Fact]
    public void R016_ALinearFloatFileInZeroToOne_IsRenderedOnce()
    {
        // One sample in a hundred above 2 is not more than the 1 % that rescales.
        var (calls, above, range) = Run(DisplayMode.Linear, -32, 1);

        Assert.Equal([(1.0, true)], calls);
        Assert.Equal((1L, (string?)null), (above, range));
    }

    [Fact]
    public void R016_ALinearFloatFileInZeroTo65535_IsRenderedAgainOnThatScale()
    {
        var (calls, above, range) = Run(DisplayMode.Linear, -32, 90, 90);

        Assert.Equal([(1.0, true), (65535.0, true)], calls);
        Assert.Equal((90L, FitsScale.SixteenBitRange), (above, range));
    }

    [Fact]
    public void R016_AnIntegerFile_IsNeverRescaled_WhateverItsCount()
    {
        var (calls, _, range) = Run(DisplayMode.Linear, 16, 100);

        Assert.Equal([(65535.0, true)], calls);
        Assert.Null(range);
    }

    [Fact]
    public void R110_AnEqualisingMode_CountsThenPreparesThenRenders()
    {
        var (calls, above, range) = Run(DisplayMode.Histogram, -32, 1, 1);

        Assert.Equal([(1.0, false), (1.0, true)], calls);
        Assert.Equal((1L, (string?)null), (above, range));
    }

    [Fact]
    public void R110_AnEqualisingModeOnARescaledFile_CountsTwice_ThenRenders()
    {
        var (calls, above, range) = Run(DisplayMode.FalseColours, -32, 90, 90, 90);

        Assert.Equal([(1.0, false), (65535.0, false), (65535.0, true)], calls);
        Assert.Equal((90L, FitsScale.SixteenBitRange), (above, range));
    }

    [Fact]
    public void R016_TheSecondCountingPass_StartsFromNoCounts()
    {
        // The first pass counts the sample 1000 twice, the second 2000 once. Had the counts not
        // been cleared, 1000 would hold two of three pixels, level 170; cleared, it holds none.
        var renderer = new DisplayRenderer(DisplayMode.Histogram, 1, 1);
        var bgra = new byte[4];
        int pass = 0;
        DecodePasses.Run(renderer, -32, Samples, (_, render) =>
        {
            pass++;
            if (render)
            {
                renderer.Render([1000], bgra);
            }
            else if (pass == 1)
            {
                renderer.Count([1000]);
                renderer.Count([1000]);
            }
            else
            {
                renderer.Count([2000]);
            }

            return 90;
        });

        Assert.Equal(0, bgra[0]);
    }
}
