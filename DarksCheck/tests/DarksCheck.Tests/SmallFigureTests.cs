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
/// CR-040 of the review of 2026-11-13: the factor between 1 ADU-eq and the file's ADU was printed with two
/// decimals, so on a short series it read `0.00 ADU`: darks at ISO 400 and 0.5 s have a factor of 0.0042. A factor
/// under 0.1 is written with its first two digits that count, wherever the report prints it.
/// </summary>
public class SmallFigureTests
{
    private static DarkSeriesResult Run(SessionFixture s) => DarkSeriesRun.Run(s.Root, new DarkOptions(Threads: 2));

    private static SyntheticDark Dark(int i) => new() { Seed = 100 + i, Hot = SyntheticLight.Lattice };

    [Theory]
    // from 0.1 up: the decimals asked for, as before
    [InlineData(1.0, 2, "1.00")]
    [InlineData(0.25, 2, "0.25")]
    [InlineData(0.1667, 2, "0.17")]
    [InlineData(0.1, 2, "0.10")]
    [InlineData(2.07, 1, "2.1")]
    [InlineData(0.52, 1, "0.5")]
    // under 0.1: the first two digits that count
    [InlineData(0.0999, 2, "0.100")]
    [InlineData(0.0625, 2, "0.063")]
    [InlineData(0.054, 2, "0.054")]
    [InlineData(0.05, 2, "0.050")]
    [InlineData(0.0041667, 2, "0.0042")]
    [InlineData(0.008625, 1, "0.0086")]
    [InlineData(0.00000052, 2, "0.00000052")]
    [InlineData(-0.0041667, 2, "-0.0042")]
    // never fewer decimals than asked for
    [InlineData(0.05, 3, "0.050")]
    [InlineData(0.05, 4, "0.0500")]
    // nothing to show digits of
    [InlineData(0.0, 2, "0.00")]
    [InlineData(double.NaN, 2, "-")]
    public void R080_AFigureUnderATenthKeepsItsFirstTwoDigitsThatCount(double figure, int decimals, string shown) =>
        Assert.Equal(shown, DarkReport.Small(figure, decimals));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R080_AShortSeriesShowsItsFactorNotZero(bool english)
    {
        using IDisposable language = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        // darks at ISO 400 and 0.5 s: 1 ADU-eq is 0.5 / 120 = 0.0042 ADU in the file
        using SessionFixture s = new SessionFixture().WithDarkSeries(6, Dark, exposure: 0.5);
        DarkSeriesResult r = Run(s);
        Assert.Equal(0.5 / 120, r.Darks.Norm, 9);

        string header = DarkReport.HeaderRows(r).Single(x => x.Label == "1 ADU-eq").Value;
        string scale = ScaleReport.Rows(r).Single(x => x.Label == "1 ADU-eq").Value;
        string electrons = ScaleReport.Rows(r).Single(x => x.Label == Ui.T("electrons", "electroni")).Value;
        string first = ScaleReport.Paragraphs(r)[0];

        string row = english
            ? "0.0042 ADU in the file at ISO 400, 0.5 s (ADU-eq is the ADU as it would be at ISO 400 and 120 s)"
            : "0.0042 ADU din fisier la ISO 400, 0.5 s (ADU-eq e ADU-ul recalculat ca pentru ISO 400 si 120 s)";
        Assert.Equal(row, header);
        Assert.Equal(row, scale);
        // 2.07 electrons per ADU at ISO 400: 0.0042 ADU are 0.0086 electrons
        Assert.Contains(english ? "; 1 ADU-eq = 0.0042 ADU = 0.0086 electrons; " : "; 1 ADU-eq = 0.0042 ADU = 0.0086 electroni; ", electrons, StringComparison.Ordinal);
        Assert.Contains(english ? ": on this set 1 ADU-eq = 0.0042 ADU in the file. " : ": pe acest set 1 ADU-eq = 0.0042 ADU din fisier. ", first, StringComparison.Ordinal);
        Assert.DoesNotContain("0.00 ADU", header + scale + electrons + first, StringComparison.Ordinal);
    }

    [Fact]
    public void R052_LightsThatDoNotGiveTheirSettingsAreToldTheFactorTakenNotZero()
    {
        // the lights carry no ISO card, so the darks' settings are taken for them, and the row says which factor that is
        using SessionFixture s = new SessionFixture().WithDarkSeries(6, Dark, exposure: 0.5).WithLights(3, i => new SyntheticLight { Seed = 300 + i, Hot = SyntheticLight.Lattice }, exposure: 0.5, iso: null);
        DarkSeriesResult r = Run(s);
        Assert.Equal(3, r.Lights!.AssumedSettings);
        Assert.Equal(0.5 / 120, r.Lights.AssumedNorm, 9);
        using StringWriter sw = new();
        DarkReport.Write(r, sw);
        Assert.Contains(": 3 lights nu spun ISO-ul sau expunerea; s-au luat cele ale dark-urilor (1 ADU-eq = 0.0042 ADU)", sw.ToString(), StringComparison.Ordinal);
        using (Ui.Use(UiLanguage.English))
        {
            using StringWriter en = new();
            DarkReport.Write(r, en);
            Assert.Contains(": 3 lights do not give their ISO or exposure; the darks' were taken (1 ADU-eq = 0.0042 ADU)", en.ToString(), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void R080_AFactorFromATenthUpIsPrintedAsBefore()
    {
        // ISO 400 and 30 s: a quarter, two decimals as it always had
        using SessionFixture s = new SessionFixture().WithDarkSeries(6, Dark, exposure: 30);
        DarkSeriesResult r = Run(s);
        Assert.Equal("0.25 ADU din fisier la ISO 400, 30.0 s (ADU-eq e ADU-ul recalculat ca pentru ISO 400 si 120 s)", ScaleReport.Rows(r).Single(x => x.Label == "1 ADU-eq").Value);
        Assert.Contains("; 1 ADU-eq = 0.25 ADU = 0.5 electroni; ", ScaleReport.Rows(r).Single(x => x.Label == "electroni").Value, StringComparison.Ordinal);
    }
}
