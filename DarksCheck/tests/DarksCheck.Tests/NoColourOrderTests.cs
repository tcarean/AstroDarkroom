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

using DarksCheck.Core;

namespace DarksCheck.Tests;

/// <summary>
/// CR-034 of the review of 2026-11-13: frames that do not say their colour order (a mono camera's FITS, another
/// capture program's). Their four positions were named <c>CFA[0,0]</c> to <c>CFA[1,1]</c>: the comma broke the
/// CSVs' headers, and the name reached the texts, where R-082 allows no <c>CFA</c>. They are <c>P1</c> to
/// <c>P4</c> (ADR 0080). Every other fixture of the tests is RGGB.
/// </summary>
public class NoColourOrderTests
{
    /// <summary>Six darks, three biases and four lights, none with a BAYERPAT card; hot pixels on every position.</summary>
    private static SessionFixture Session() => new SessionFixture()
        .WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i, Hot = [.. SyntheticLight.Lattice, .. SyntheticDark.OnePerLevel], Bayer = null }, biases: 3, bias: i => new SyntheticDark { Seed = 500 + i, Noise = 2, Bayer = null })
        .WithLights(4, i => new SyntheticLight { Seed = 300 + i, Hot = SyntheticLight.Lattice, Bayer = null });

    private static DarkSeriesResult Run(SessionFixture s) => DarkSeriesRun.Run(s.Root, new DarkOptions(Threads: 2));

    private static string Report(DarkSeriesResult r)
    {
        using StringWriter sw = new();
        DarkReport.Write(r, sw);
        return sw.ToString().ReplaceLineEndings("\n");
    }

    [Fact]
    public void R020_WithoutAColourOrderThePositionsAreNamedP1ToP4()
    {
        using SessionFixture s = Session();
        DarkSeriesResult r = Run(s);
        Assert.Null(r.Darks.CfaLetters);
        Assert.Equal(["P1", "P2", "P3", "P4"], r.Darks.PlaneNames);
        Assert.Equal(["P1", "P2", "P3", "P4"], r.Biases!.PlaneNames);
        // the second position of the first row is the reference one, as before
        Assert.Equal(1, r.ReferencePlane);

        // with a colour order the names are the colours', as they were
        using SessionFixture rggb = new SessionFixture().WithDarkSeries(3, i => new SyntheticDark { Seed = 100 + i });
        Assert.Equal(["R", "G1", "G2", "B"], Run(rggb).Darks.PlaneNames);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R082_NoRowNamesCfaWithoutAColourOrder(bool english)
    {
        using IDisposable lang = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        using SessionFixture s = Session();
        DarkSeriesResult r = Run(s);
        string report = Report(r);

        Assert.DoesNotContain("CFA", report, StringComparison.Ordinal);
        Assert.EndsWith(
            english
                ? ", colour filter order unknown (the four pixel positions are called P1 to P4: top-left, top-right, bottom-left, bottom-right) ==="
                : ", ordinea filtrelor de culoare necunoscuta (cele patru pozitii de pixeli se numesc P1 .. P4: stanga-sus, dreapta-sus, stanga-jos, dreapta-jos) ===",
            DarkReport.HeaderLine(r),
            StringComparison.Ordinal);

        // which pixels a figure was measured on: the position, and that it is no colour
        string pixels = english ? "the pixels P2 (one in four; the file does not say the colours)" : "pixelii P2 (unul din patru; fisierul nu spune culorile)";
        Assert.Equal(pixels, ScaleReport.PlaneWords("P2"));
        Assert.EndsWith($"({pixels})", DarkReport.HeaderRows(r)[1].Value, StringComparison.Ordinal);
        Assert.StartsWith($"[{pixels}; ", DarkReport.FrameTableNote(r), StringComparison.Ordinal);
        Assert.EndsWith(pixels, DarkReport.HotColumnTip(r), StringComparison.Ordinal);
        Assert.Contains(pixels, ScaleReport.Rows(r).Single(row => row.Label == (english ? "read noise" : "zgomot de citire")).Value, StringComparison.Ordinal);

        // check 6: the four positions by name, and the pixels that change
        IReadOnlyList<ReportRow> hot = DarkReport.Sections(r).Single(x => x.Check == ReportCheck.HotPixels).Rows;
        Assert.Matches(@"^P1 \d+  P2 \d+  P3 \d+  P4 \d+$", hot[1].Value);
        Assert.Matches(english ? @"^\d+ pixels? P2 changes? a lot from one frame to the next " : @"^\d+ (de )?pixeli? P2 se schimba mult de la un cadru la altul ", hot[3].Lines![3]);

        // a colour keeps its words
        Assert.Equal(english ? "the green pixels G1" : "pixelii verzi G1", ScaleReport.PlaneWords("G1"));
        Assert.Equal(english ? "the pixels R" : "pixelii R", ScaleReport.PlaneWords("R"));
    }
}
