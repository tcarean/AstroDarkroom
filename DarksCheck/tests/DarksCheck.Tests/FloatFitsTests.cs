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
/// CR-035 of the review of 2026-11-13: a FITS with decimals was described as `values from 0 to 65535 ADU (16
/// bits)`. Its white is 65535 whichever way it is read (R-020), and the float wording of R-080 waited for a white
/// under 255, which no file gives. The scale section now says which of the two ways the file was read.
/// </summary>
public class FloatFitsTests
{
    /// <summary>
    /// A library of three float darks, 64 x 48, RGGB, ISO 400 and 120 s: a ripple of 200 to 204 ADU, written
    /// on 0 .. 1 (over 65535) or as it is.
    /// </summary>
    private static TempWorkspace Library(bool unit)
    {
        TempWorkspace ws = new();
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            string[] cards = [.. SessionFixture.Cards(SessionFixture.FirstStart.AddSeconds(i * 120), 120, 400), .. FitsTestData.BayerCards("RGGB")];
            double Pixel(int x, int y) => (200 + ((x + (2 * y) + k) % 5)) / (unit ? 65535.0 : 1.0);
            File.WriteAllBytes(Path.Combine(ws.Dir, $"DSC_{i + 1:0000}.fit"), FitsTestData.BuildFits(64, 48, Pixel, bitpix: -32, extraCards: cards));
        }

        return ws;
    }

    private static DarkSeriesResult Run(TempWorkspace ws) => DarkSeriesRun.Run(ws.Dir, new DarkOptions(Threads: 2));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R080_AFloatFitsOnZeroToOneSaysItIsMultiplied(bool english)
    {
        using IDisposable lang = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        using TempWorkspace ws = Library(unit: true);
        DarkSeriesResult r = Run(ws);
        DarkSeriesAnalysis d = r.Darks;
        Assert.Equal(3, d.Used);
        Assert.Equal(FloatScale.Unit, d.FloatScale);
        Assert.Equal(65535, d.White);
        string black = DarkReport.F(d.Black, 0), left = DarkReport.F(d.White - d.Black, 0);
        Assert.InRange(d.Black, 200, 204);

        string file = ScaleReport.Rows(r)[0].Value;
        Assert.Equal(
            english
                ? $"values with decimals (floating point), from 0 to 1 in the file; here they are multiplied by 65535, so they read as ADU from 0 to 65535; the black is at {black} and the white at 65535, so 0 .. {left} ADU are left for light"
                : $"valori cu zecimale (virgula mobila), de la 0 la 1 in fisier; aici sunt inmultite cu 65535, deci se citesc ca ADU de la 0 la 65535; negrul e la {black} si albul la 65535, deci pentru lumina raman 0 .. {left} ADU",
            file);
        string first = ScaleReport.Paragraphs(r)[0];
        Assert.Contains(
            english
                ? $": here values with decimals (floating point) from 0 to 1, which the program multiplies by 65535 to read them as ADU, with the black at {black}. ADU-eq is "
                : $": aici valori cu zecimale (virgula mobila) de la 0 la 1, pe care programul le inmulteste cu 65535 ca sa le citeasca in ADU, cu negrul la {black}. ADU-eq e ",
            first,
            StringComparison.Ordinal);
        foreach (string text in new[] { file, first })
        {
            Assert.DoesNotContain(english ? "16 bits" : "16 biti", text, StringComparison.Ordinal);
            Assert.DoesNotContain(english ? "whole numbers" : "numere intregi", text, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R080_AFloatFitsInAduSaysTheWhiteIsTaken(bool english)
    {
        using IDisposable lang = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        using TempWorkspace ws = Library(unit: false);
        DarkSeriesResult r = Run(ws);
        DarkSeriesAnalysis d = r.Darks;
        Assert.Equal(3, d.Used);
        Assert.Equal(FloatScale.Adu, d.FloatScale);
        string black = DarkReport.F(d.Black, 0), left = DarkReport.F(d.White - d.Black, 0);

        string file = ScaleReport.Rows(r)[0].Value;
        Assert.Equal(
            english
                ? $"values with decimals (floating point), already in ADU; the file gives no white, so 65535 is taken; the black is at {black}, so 0 .. {left} ADU are left for light"
                : $"valori cu zecimale (virgula mobila), deja in ADU; fisierul nu spune albul, asa ca se ia 65535; negrul e la {black}, deci pentru lumina raman 0 .. {left} ADU",
            file);
        string first = ScaleReport.Paragraphs(r)[0];
        Assert.Contains(
            english
                ? $": here values with decimals (floating point), already in ADU, with the black at {black} and the white taken as 65535. ADU-eq is "
                : $": aici valori cu zecimale (virgula mobila), deja in ADU, cu negrul la {black} si albul luat 65535. ADU-eq e ",
            first,
            StringComparison.Ordinal);
        Assert.DoesNotContain(english ? "16 bits" : "16 biti", file + first, StringComparison.Ordinal);
    }

    /// <summary>
    /// A session whose darks and biases are float FITS: the darks' black comes from the biases (R-041), another
    /// way through the stack's making, and the row still says how the files were read.
    /// </summary>
    [Fact]
    public void R080_AFloatSessionWithBiasesStillSaysHowItWasRead()
    {
        using TempWorkspace ws = new();
        foreach ((string folder, int frames, double exposure) in new[] { ("darks", 3, 120.0), ("biases", 2, 0.0002) })
        {
            Directory.CreateDirectory(Path.Combine(ws.Dir, folder));
            for (int i = 0; i < frames; i++)
            {
                int k = i;
                string[] cards = [.. SessionFixture.Cards(SessionFixture.FirstStart.AddSeconds((folder == "darks" ? 0 : -3600) + (i * 120)), exposure, 400), .. FitsTestData.BayerCards("RGGB")];
                File.WriteAllBytes(
                    Path.Combine(ws.Dir, folder, $"DSC_{i + 1:0000}.fit"),
                    FitsTestData.BuildFits(64, 48, (x, y) => (200 + ((x + (2 * y) + k) % 5)) / 65535.0, bitpix: -32, extraCards: cards));
            }
        }

        DarkSeriesResult r = Run(ws);
        Assert.NotNull(r.Biases);
        Assert.Contains("negrul luat din bias-uri", r.Darks.ScaleSource, StringComparison.Ordinal);
        Assert.Equal(FloatScale.Unit, r.Darks.FloatScale);
        Assert.StartsWith("valori cu zecimale (virgula mobila), de la 0 la 1 in fisier; ", ScaleReport.Rows(r)[0].Value, StringComparison.Ordinal);
    }

    /// <summary>A FITS of whole numbers and a raw are no float files: their row keeps its bits.</summary>
    [Fact]
    public void R080_AFitsOfWholeNumbersKeepsItsBits()
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(3, i => new SyntheticDark { Seed = 100 + i });
        DarkSeriesResult r = DarkSeriesRun.Run(s.Root, new DarkOptions(Threads: 2));
        Assert.Equal(FloatScale.None, r.Darks.FloatScale);
        Assert.StartsWith("valori de la 0 la 65535 ADU (16 biti); negrul camerei e la 200 si albul la 65535, ", ScaleReport.Rows(r)[0].Value, StringComparison.Ordinal);
        Assert.Contains(": aici numere intregi de la 0 la 65535 (16 biti), cu negrul camerei la 200. ", ScaleReport.Paragraphs(r)[0], StringComparison.Ordinal);
    }
}
