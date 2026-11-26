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
using System.Text.RegularExpressions;
using LightsCheck.Core;

namespace LightsCheck.Tests;

/// <summary>
/// The levels of a frame on the scale 0..1, as Siril writes a calibrated light, are written
/// with decimals (R-101; CR-030 of the review of 2026-11-13): until 2026-11-26 every level of
/// such a frame read `0` and every noise `0.0`, the measurement right and the text empty. A
/// frame on an integer scale reads as it always did, which the golden texts hold.
/// </summary>
public partial class LevelDecimalsTests
{
    /// <summary>A level of 0.03052 as the report writes it on the scale 0..1: five decimals.</summary>
    [GeneratedRegex(@"^0\.\d{5}$")]
    private static partial Regex Level();

    /// <summary>
    /// The same series as the pattern session, its lights and biases float FITS on 0..1; with
    /// <paramref name="sensorPattern"/> every light carries the fixture's warm and hot pixels
    /// and its fixed pattern of 8 ADU of 65535.
    /// </summary>
    private static SeriesResult RunFloatPattern(bool sensorPattern = false)
    {
        using SessionFixture s = new SessionFixture().WithStarSeries(SessionFixture.Pattern, biases: 2, sensorPattern: sensorPattern, floatScale: true);
        return SeriesRun.Run(s.Root, new SeriesOptions(Threads: 2));
    }

    /// <summary>A written level read back as a number.</summary>
    private static double Value(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);

    [Theory]
    [InlineData(255.0, 0.0, 0)]            // an 8-bit FITS
    [InlineData(3945.0, 150.0, 0)]         // a 12-bit raw with its black
    [InlineData(16383.0, 600.0, 0)]        // a 14-bit raw
    [InlineData(65535.0, 0.0, 0)]          // a 16-bit FITS
    [InlineData(4294967295.0, 0.0, 0)]     // a 32-bit FITS
    [InlineData(1.0, 0.0, 5)]              // a float FITS, 0..1
    [InlineData(10.0, 0.0, 0)]             // the limit itself: 10 ADU from black to white
    [InlineData(9.5, 0.0, 5)]              // just under it
    [InlineData(12.0, 3.0, 5)]             // white less black, 9 ADU, not the white alone
    public void R101_ALevelHasDecimalsOnlyOnAScaleShorterThanTenAdu(double white, double black, int decimals)
        => Assert.Equal(decimals, RunReport.LevelDecimals(new AduScale(white, black, "test")));

    /// <summary>
    /// `--frame` on a float light: the CFA levels, the background and the noise carry the
    /// frame's own figures, the green sky near the 2000 of 65535 the fixture draws.
    /// </summary>
    [Fact]
    public void R101_TheFrameBlockOfAFloatLightShowsItsLevels()
    {
        using IDisposable _ = Ui.Use(UiLanguage.English);
        using SessionFixture s = new SessionFixture().WithStarSeries(SessionFixture.Pattern, floatScale: true);
        StringWriter w = new();

        FrameReport.Write(FrameRun.Run(s.Root, 1), w);

        string[] lines = w.ToString().Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
        Assert.Contains(lines, l => l.Contains("scale 0 .. 1 ADU", StringComparison.Ordinal));
        string levels = Assert.Single(lines, l => l.Contains("CFA levels", StringComparison.Ordinal));
        Match r = Regex.Match(levels, @"R (0\.\d{5}) \(saturated \d+, min (-?0\.\d{5})\)  G1 (0\.\d{5}) ");
        Assert.True(r.Success, levels);
        Assert.InRange(Value(r.Groups[1].Value), 0.9 * 400 / 65535, 1.1 * 400 / 65535);
        Assert.InRange(Value(r.Groups[3].Value), 0.97 * 2000 / 65535, 1.03 * 2000 / 65535);

        string background = Assert.Single(lines, l => l.Contains("green background", StringComparison.Ordinal));
        Match b = Regex.Match(background, @"median (0\.\d{5}), centre 0\.\d{5}, corners 0\.\d{5} \.\. 0\.\d{5} \(tiles 0\.\d{5} \.\. 0\.\d{5}\); noise sigma (0\.\d{6})$");
        Assert.True(b.Success, background);
        Assert.InRange(Value(b.Groups[1].Value), 0.97 * 2000 / 65535, 1.03 * 2000 / 65535);
        Assert.InRange(Value(b.Groups[2].Value), 0.5 * 40 / 65535, 2.0 * 40 / 65535);
    }

    /// <summary>
    /// The series of float lights: the `bg` cell of every frame (the console's table and the
    /// window's Frames tab read the same cell), the sky row, the read noise, the sky of each
    /// sampled channel and the summary's exposure row all carry figures, none a bare 0.
    /// </summary>
    [Fact]
    public void R101_TheSeriesOfFloatLightsShowsItsLevels()
    {
        using IDisposable _ = Ui.Use(UiLanguage.English);
        SeriesResult r = RunFloatPattern();

        Assert.All(SeriesReport.FrameRows(r), row =>
        {
            Assert.Matches(Level(), row.Background);
            Assert.InRange(Value(row.Background), 0.97 * 2000 / 65535, 1.03 * 2000 / 65535);
        });

        IReadOnlyList<ReportRow> noise = SeriesReport.NoiseRows(r);
        Assert.Matches(@"^0\.\d{5} -> 0\.\d{5} ADU on green", noise[0].Value);
        // The biases' noise is 12 of 65535, 0.000183: six decimals, one more than a level.
        Match read = Regex.Match(noise[1].Value, @"^R (0\.\d{6})  G1 (0\.\d{6})  G2 (0\.\d{6})  B (0\.\d{6}) ADU ");
        Assert.True(read.Success, noise[1].Value);
        Assert.InRange(Value(read.Groups[1].Value), 0.8 * 12 / 65535, 1.2 * 12 / 65535);
        Assert.Matches(@"^R: sky 0\.\d{5}, shot/read ", noise[2].Value);
        Assert.Matches(@"  G1: sky 0\.\d{5}, shot/read ", noise[2].Value);

        ReportRow exposure = Assert.Single(SeriesReport.SummaryRows(r), x => x.Label == "exposure");
        Assert.Matches(@"^the sky on green: 0\.\d{5} -> 0\.\d{5} ADU; ", exposure.Value);
    }

    /// <summary>
    /// The whole report of the float series: no level written as a bare `0`, in the table or
    /// in the rows, and the pattern's strength, a noise, with six decimals and near the 8 of
    /// 65535 the fixture draws.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R101_NoLineOfTheFloatSeriesReportHasALevelOfZero(bool english)
    {
        using IDisposable _ = Ui.Use(english ? UiLanguage.English : UiLanguage.Romanian);
        SeriesResult r = RunFloatPattern(sensorPattern: true);
        StringWriter w = new();

        SeriesReport.Write(r, w);

        string text = w.ToString();
        Assert.DoesNotContain("0 -> 0 ADU", text, StringComparison.Ordinal);
        Assert.DoesNotContain(english ? "sky 0," : "cer 0,", text, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"\b0\.0 ADU", text);
        Match strength = Regex.Match(text, english ? @"strength (0\.\d{6}) ADU on R " : @"tarie (0\.\d{6}) ADU pe R ");
        Assert.True(strength.Success, text);
        Assert.InRange(Value(strength.Groups[1].Value), 0.5 * SessionFixture.PatternSigmaAdu / 65535, 2.0 * SessionFixture.PatternSigmaAdu / 65535);
    }
}
