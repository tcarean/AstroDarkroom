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

namespace FlatCheck.Tests;

/// <summary>
/// The mosaic order is read from the file and never guessed, so what is pinned here is
/// the decoding: the dcraw FC macro, the crop offsets, and the one trap that a plausible
/// implementation falls into - libraw's second green can sit at cdesc index 3, not 1.
/// </summary>
public class CfaPatternTests
{
    // ---------------------------------------------------------------- libraw masks

    /// <summary>The four textbook Bayer masks, as dcraw and libraw define them.</summary>
    [Theory]
    [InlineData(0x94949494u, "RGGB")]
    [InlineData(0x16161616u, "BGGR")]
    [InlineData(0x61616161u, "GRBG")]
    [InlineData(0x49494949u, "GBRG")]
    public void DecodesTheTextbookMasks(uint filters, string expected)
        => Assert.Equal(expected, CfaPattern.FromLibRaw(filters, "RGBG").Letters);

    /// <summary>
    /// The case this decoder exists for. Measured on a real Nikon D3300 NEF: libraw
    /// reports filters=0xB4B4B4B4 with cdesc="RGBG", and FC gives 0, 1, *3*, 2 - the
    /// second green is index 3. A decoder that assumes 1 = G reads that position as
    /// something else and mislabels half the mosaic, confidently.
    /// </summary>
    [Fact]
    public void DecodesTheNikonMaskWhoseSecondGreenIsCdescIndexThree()
    {
        var p = CfaPattern.FromLibRaw(0xB4B4B4B4u, "RGBG");

        Assert.Equal("RGGB", p.Letters);
        Assert.Equal("libraw", p.Source);
        Assert.Equal(new[] { "R", "G1", "G2", "B" }, new[] { p.Name(0), p.Name(1), p.Name(2), p.Name(3) });
    }

    /// <summary>
    /// R-044, the review's CR-032: libraw's mask describes the visible area from its own first
    /// pixel, so it is read as given, whatever margins the file has. The rows are what libraw
    /// 0.21.1 reports for real files (ADR 0123): three Canon bodies whose masked margins are
    /// 52 rows and 142 or 158 columns, and the D3300. Until 2026-11-27 the margins were added
    /// to the mask's rows and columns, and an odd one would have named a red position green.
    /// </summary>
    [Theory]
    [InlineData(0x4B4B4B4Bu, "GBRG")]   // Canon EOS 7D, EOS 600D, EOS 5D Mark II
    [InlineData(0xB4B4B4B4u, "RGGB")]   // Nikon D3300, Canon EOS 6D, Sony ILCE-7M3, Pentax K-70
    public void R044_TheLibRawMaskIsReadAtTheVisibleOrigin(uint filters, string expected)
        => Assert.Equal(expected, CfaPattern.FromLibRaw(filters, "RGBG").Letters);

    /// <summary>
    /// Masks that mean "not a 2x2 Bayer mosaic" are refused, not decoded into nonsense.
    /// </summary>
    [Theory]
    [InlineData(0u)]    // no CFA at all: mono, Foveon
    [InlineData(1u)]    // Leaf Catchlight
    [InlineData(9u)]    // X-Trans, a 6x6 mosaic
    public void RefusesTheNonBayerMasks(uint filters)
        => Assert.Null(CfaPattern.FromLibRaw(filters, "RGBG"));

    [Theory]
    [InlineData("RGB")]
    [InlineData("")]
    [InlineData(null)]
    public void RefusesAnUnusableCdesc(string cdesc)
        => Assert.Null(CfaPattern.FromLibRaw(0x94949494u, cdesc));

    // ---------------------------------------------------------------- Parse

    [Theory]
    [InlineData("RGGB")]
    [InlineData("BGGR")]
    [InlineData("GRBG")]
    [InlineData("GBRG")]
    public void ParsesTheFourBayerOrders(string letters)
        => Assert.Equal(letters, CfaPattern.Parse(letters, "BAYERPAT").Letters);

    /// <summary>Siril writes it upper case, but a lenient read costs nothing.</summary>
    [Fact]
    public void ParseIsCaseInsensitiveAndTrims()
    {
        Assert.Equal("RGGB", CfaPattern.Parse("rggb", "BAYERPAT").Letters);
        Assert.Equal("RGGB", CfaPattern.Parse(" RGGB ", "BAYERPAT").Letters);
    }

    /// <summary>
    /// Anything that is not a Bayer mosaic with exactly two greens is "unknown", which is
    /// the honest answer. A CFA with a white filter, or a truncated card, must not be
    /// bent into something that looks measured.
    /// </summary>
    [Theory]
    [InlineData("RGGG")]
    [InlineData("RGB")]
    [InlineData("RGBW")]
    [InlineData("RGGBG")]
    [InlineData("")]
    [InlineData(null)]
    public void RefusesAnythingThatIsNotABayerOrder(string letters)
        => Assert.Null(CfaPattern.Parse(letters, "BAYERPAT"));

    [Fact]
    public void ParseKeepsTheSourceForTheReport()
        => Assert.Equal("BAYERPAT", CfaPattern.Parse("RGGB", "BAYERPAT").Source);

    // ---------------------------------------------------------------- Shift

    [Theory]
    [InlineData(1, 0, "GBRG")]
    [InlineData(0, 1, "GRBG")]
    [InlineData(1, 1, "BGGR")]
    [InlineData(2, 2, "RGGB")]
    [InlineData(0, 0, "RGGB")]
    public void ShiftMovesThePhase(int dy, int dx, string expected)
        => Assert.Equal(expected, CfaPattern.Parse("RGGB", "BAYERPAT").Shift(dy, dx).Letters);

    [Fact]
    public void ShiftKeepsTheSource()
        => Assert.Equal("BAYERPAT", CfaPattern.Parse("RGGB", "BAYERPAT").Shift(1, 1).Source);

    // ---------------------------------------------------------------- ROWORDER

    /// <summary>
    /// BAYERPAT describes the sensor's top-left corner seen top-down. The reader puts the
    /// file's first row last (R-130), so a BOTTOM-UP file, Siril's, comes out as the sensor
    /// seen top-down and the pattern applies as written at any height. A TOP-DOWN or silent
    /// file comes out upside down against its pattern: on an even height raster row 0 is an
    /// odd sensor row and the phase moves by one row; on an odd height the last row has the
    /// first row's parity and nothing moves (R-044). Measured on a real Siril master
    /// (6016x4016): read in file order and unshifted, the position labelled G2 sat at a third
    /// of the green level - it was the red channel of a blue sky.
    /// </summary>
    [Theory]
    [InlineData("BOTTOM-UP", 4016, "RGGB")]
    [InlineData("BOTTOM-UP", 4015, "RGGB")]
    [InlineData("bottom-up", 16, "RGGB")]
    [InlineData("TOP-DOWN", 4016, "GBRG")]
    [InlineData("TOP-DOWN", 4015, "RGGB")]
    [InlineData("", 4016, "GBRG")]
    [InlineData(null, 4016, "GBRG")]
    [InlineData(null, 4015, "RGGB")]
    public void R044_ForRowOrderMovesThePhaseOnlyForAFileNotWrittenBottomUpOfEvenHeight(string rowOrder, int height, string expected)
        => Assert.Equal(expected, CfaPattern.Parse("RGGB", "BAYERPAT").ForRowOrder(rowOrder, height).Letters);

    [Fact]
    public void ForRowOrderKeepsTheSource()
        => Assert.Equal("BAYERPAT", CfaPattern.Parse("RGGB", "BAYERPAT").ForRowOrder("BOTTOM-UP", 16).Source);

    // ---------------------------------------------------------------- names

    /// <summary>
    /// The two greens have to be told apart on screen: on a correct mosaic they sit at
    /// almost the same level, and "almost" is exactly what the histogram shows.
    /// </summary>
    [Theory]
    [InlineData("RGGB", "R", "G1", "G2", "B")]
    [InlineData("GRBG", "G1", "R", "B", "G2")]
    [InlineData("BGGR", "B", "G1", "G2", "R")]
    [InlineData("GBRG", "G1", "B", "R", "G2")]
    public void NamesTheFourPositions(string letters, string n0, string n1, string n2, string n3)
    {
        var p = CfaPattern.Parse(letters, "BAYERPAT");

        Assert.Equal(new[] { n0, n1, n2, n3 }, new[] { p.Name(0), p.Name(1), p.Name(2), p.Name(3) });
    }
}
