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
/// Phase 6: mode 3, the only mode that closes the loop.
///
/// The sign convention is the most valuable thing in this file. radPct is
/// -(d+e)/a*100, so:
///   positive -> background FALLS toward the edges -> UNDER-correction
///   negative -> background RISES toward the edges -> OVER-correction
/// Getting that backwards would send someone chasing the opposite fault, and nothing
/// else in the suite would notice.
/// </summary>
public class LightAnalyzerTests
{
    const int N = 512;

    /// <summary>
    /// A light with residual vignetting, a sky gradient and a nebulous blob gives the same radial
    /// and plane figures read the right way up, upside down and mirrored left to right (R-131):
    /// the background tiles are laid about the frame's centre and the fit is about it too. Two
    /// sizes; the analyzer prepares the frame first, so the tiles are laid on 256 x 256 (tiles
    /// of 6: 256 = 42 x 6 + 4, an even leftover) and on 263 x 259 (263 = 43 x 6 + 5, 259 = 43 x 6
    /// + 1, odd leftovers both ways, on an odd raster).
    /// </summary>
    [Theory]
    [InlineData(512, 512)]
    [InlineData(526, 518)]
    public void R131_TheLightFiguresAreTheSame_WhenTheRasterIsMirrored(int W, int H)
    {
        var radial = FitsTestData.Radial(W, H, k: 0.1);
        Func<int, int, double> scene = (x, y) =>
        {
            double dx = x - 0.62 * W, dy = y - 0.4 * H;
            double blob = 3000 * Math.Exp(-(dx * dx + dy * dy) / (2 * 0.06 * W * 0.06 * W));
            return radial(x, y) * (1 + 0.05 * x / W) + blob + 0.5 * (((x * 73856093) ^ (y * 19349663)) % 1000);
        };
        var a = LightAnalyzer.Analyze(TestImages.From(W, H, scene));
        var r = LightAnalyzer.Analyze(TestImages.From(W, H, (x, y) => scene(x, H - 1 - y)));
        var c = LightAnalyzer.Analyze(TestImages.From(W, H, (x, y) => scene(W - 1 - x, y)));

        Assert.Equal(a.RadPct, r.RadPct, 9);
        Assert.Equal(a.PlanePct, r.PlanePct, 9);
        Assert.Equal(a.RadPct, c.RadPct, 9);
        Assert.Equal(a.PlanePct, c.PlanePct, 9);
    }

    [Fact]
    public void BackgroundFallingTowardTheEdges_ReadsAsUnderCorrection()
    {
        // an uncorrected light: vignetting still present, so the background droops at the edges
        var img = TestImages.From(N, N, FitsTestData.Radial(N, N));

        var r = LightAnalyzer.Analyze(img);

        Assert.True(r.RadPct > 0, "radPct was " + r.RadPct);
        Assert.Equal("PROBLEMA", r.Verdict);
    }

    [Fact]
    public void BackgroundRisingTowardTheEdges_ReadsAsOverCorrection()
    {
        // divided by a flat that still contained an offset: the edges are lifted
        var img = TestImages.From(N, N, TestImages.InvertedRadial(N, N));

        var r = LightAnalyzer.Analyze(img);

        Assert.True(r.RadPct < 0, "radPct was " + r.RadPct);
        Assert.Equal("PROBLEMA", r.Verdict);
    }

    [Fact]
    public void AFlatBackground_HasNoRadialComponent()
    {
        var img = TestImages.From(N, N, (x, y) => 1000);

        var r = LightAnalyzer.Analyze(img);

        Assert.True(Math.Abs(r.RadPct) < Th.LightRadOk, "radPct was " + r.RadPct);
        Assert.Equal("OK", r.Verdict);
    }

    /// <summary>
    /// The claim that makes this test usable under a polluted sky: a linear sky gradient
    /// and residual vignetting have different shapes, so fitting a plane and the radial
    /// terms simultaneously separates them. A pure plane must therefore land almost
    /// entirely in planePct, leaving radPct near zero.
    ///
    /// This is the single thing most likely to regress silently - substituting
    /// percentiles on circular annuli for the plane fit would break it and still look
    /// plausible.
    /// </summary>
    [Fact]
    public void APureSkyGradient_LandsInThePlaneAndNotInTheRadialTerm()
    {
        var img = TestImages.From(N, N, (x, y) => 1000 * (1.0 + 0.30 * (x / (double)N - 0.5)));

        var r = LightAnalyzer.Analyze(img);

        Assert.True(r.PlanePct > 5, "plane was " + r.PlanePct);
        Assert.True(Math.Abs(r.RadPct) < Th.LightRadOk,
            "a pure plane leaked " + r.RadPct + "% into the radial term");
        Assert.Equal("OK", r.Verdict);
    }

    [Fact]
    public void ASkyGradientOnTopOfVignetting_StillRecoversTheVignetting()
    {
        var plain = TestImages.From(N, N, FitsTestData.Radial(N, N));
        var withSky = TestImages.From(N, N,
            (x, y) => FitsTestData.Radial(N, N)(x, y) * (1.0 + 0.30 * (x / (double)N - 0.5)));

        double clean = LightAnalyzer.Analyze(plain).RadPct;
        var r = LightAnalyzer.Analyze(withSky);

        Assert.True(r.PlanePct > 5, "plane was " + r.PlanePct);
        // the radial term should survive the added gradient largely intact
        Assert.InRange(r.RadPct, clean * 0.7, clean * 1.3);
    }

    [Fact]
    public void SigmaClippingRejectsNebulosity()
    {
        // a bright patch over one quadrant, as nebulosity would be
        var img = TestImages.From(N, N, (x, y) =>
            1000 + (x > N * 0.6 && y > N * 0.6 ? 4000 : 0));

        var r = LightAnalyzer.Analyze(img);

        Assert.True(r.KeptTiles < r.TotalTiles, "nothing was clipped");
        Assert.True(r.KeptTiles > r.TotalTiles / 2, "clipped too much: " + r.KeptTiles + "/" + r.TotalTiles);
    }

    /// <summary>
    /// R-030, the review's CR-030: the tiles reported as used are the tiles the last fit was
    /// made on, so a plain least-squares fit on exactly those tiles gives the reported
    /// coefficients. The count used to be taken from the mask made after the last fit, from
    /// its residuals, a mask no fit ever used: on a soft-edged nebulosity, where the clip is
    /// still moving in the fourth round, the two differ.
    /// </summary>
    [Fact]
    public void R030_TheTilesCountedAreTheTilesTheLastFitWasMadeOn()
    {
        const int Side = 40;
        int n = Side * Side;
        var V = new double[n]; var X = new double[n]; var Y = new double[n]; var R2 = new double[n];
        uint seed = 12345;
        for (int i = 0; i < n; i++)
        {
            X[i] = (i % Side - (Side - 1) / 2.0) / Side;
            Y[i] = (i / Side - (Side - 1) / 2.0) / Side;
            R2[i] = X[i] * X[i] + Y[i] * Y[i];
            seed = seed * 1664525 + 1013904223;
            double noise = (seed >> 8) / (double)(1 << 24) - 0.5;
            double dx = X[i] - 0.2, dy = Y[i] - 0.1;
            V[i] = 1000 * (1 - 0.1 * R2[i]) + 6 * noise + 120 * Math.Exp(-(dx * dx + dy * dy) / 0.05);
        }

        var (coef, used) = LightAnalyzer.FitBackground(V, X, Y, R2);

        var AtA = new double[5, 5]; var Atb = new double[5];
        for (int i = 0; i < n; i++)
        {
            if (!used[i]) continue;
            double[] r = { 1, X[i], Y[i], R2[i], R2[i] * R2[i] };
            for (int a = 0; a < 5; a++)
            {
                Atb[a] += r[a] * V[i];
                for (int b = 0; b < 5; b++) AtA[a, b] += r[a] * r[b];
            }
        }
        double[] refit = Stats.Solve(AtA, Atb, 5);
        Assert.InRange(used.Count(u => u), n / 2, n - 1);
        for (int a = 0; a < 5; a++) Assert.Equal(refit[a], coef[a], 9);
    }

    /// <summary>R-030: the count printed is that mask's, tile for tile.</summary>
    [Fact]
    public void R030_KeptTilesIsTheCountOfThatMask()
    {
        var img = TestImages.From(N, N, (x, y) =>
        {
            double dx = x / (double)N - 0.7, dy = y / (double)N - 0.6;
            return 1000 + 120 * Math.Exp(-(dx * dx + dy * dy) / 0.02);
        });
        Img prepared = Img.Prepare(img);
        var (bg, bx, by, _, _, _) = Metrics.TileBackground(prepared);
        double cx = Metrics.Centre(prepared.W), cy = Metrics.Centre(prepared.H), rCorner = Math.Sqrt(cx * cx + cy * cy);
        double[] X = bx.Select(v => (v - cx) / rCorner).ToArray(), Y = by.Select(v => (v - cy) / rCorner).ToArray();
        double[] R2 = X.Zip(Y, (a, b) => a * a + b * b).ToArray();

        LightResult r = LightAnalyzer.Analyze(img);
        var (_, used) = LightAnalyzer.FitBackground(bg, X, Y, R2);

        Assert.Equal(used.Count(u => u), r.KeptTiles);
        Assert.True(r.KeptTiles < r.TotalTiles, "nothing was clipped");
    }

    /// <summary>
    /// R-030, the review's CR-031: a tile whose background is not a number is left out of the
    /// fit in every round, so the fit is the one made without it. It used to enter the
    /// first round's sums, which made every residual and the clip's threshold NaN: no tile
    /// passed the clip, the second round had nothing to fit, and the light was refused as
    /// having too few usable tiles. Minus infinity is the row that needs "every round": left
    /// out of the first round alone, its residual passes any threshold and it comes back.
    /// </summary>
    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void R030_ATileWithoutAValueIsLeftOutOfTheFit(double bad)
    {
        const int Side = 20, Hole = 137;
        int n = Side * Side;
        var V = new double[n]; var X = new double[n]; var Y = new double[n]; var R2 = new double[n];
        for (int i = 0; i < n; i++)
        {
            X[i] = (i % Side - (Side - 1) / 2.0) / Side;
            Y[i] = (i / Side - (Side - 1) / 2.0) / Side;
            R2[i] = X[i] * X[i] + Y[i] * Y[i];
            V[i] = 1000 * (1 + 0.04 * X[i] - 0.02 * Y[i] - 0.1 * R2[i] + 0.03 * R2[i] * R2[i]);
        }
        var without = Enumerable.Range(0, n).Where(i => i != Hole).ToArray();
        var (clean, _) = LightAnalyzer.FitBackground(without.Select(i => V[i]).ToArray(), without.Select(i => X[i]).ToArray(),
                                                     without.Select(i => Y[i]).ToArray(), without.Select(i => R2[i]).ToArray());
        V[Hole] = bad;

        var (coef, used) = LightAnalyzer.FitBackground(V, X, Y, R2);

        Assert.NotNull(coef);
        Assert.False(used[Hole]);
        for (int a = 0; a < 5; a++) Assert.Equal(clean[a], coef[a], 6);
    }

    /// <summary>
    /// R-030, the review's CR-031, on a whole frame: a light with a patch of NaN pixels (a
    /// float frame where a processing step left no value) gets its figures from the rest of
    /// the frame, the figures of the same light without the patch, and none of the tiles the
    /// patch leaves without a value is among the tiles used. The patch touches 30 tiles of
    /// 6 x 6 prepared pixels; 28 have no value, and the two at its corner, with 2 and 4 NaN
    /// pixels of 36, keep one.
    /// </summary>
    [Fact]
    public void R030_ALightWithAPatchWithoutValues_IsMeasuredOnTheRest()
    {
        var scene = FitsTestData.Radial(N, N);
        var whole = LightAnalyzer.Analyze(TestImages.From(N, N, scene));
        Img patched = TestImages.From(N, N, (x, y) => x >= 300 && x < 360 && y >= 100 && y < 150 ? double.NaN : scene(x, y));

        var r = LightAnalyzer.Analyze(patched);

        Assert.Equal(whole.RadPct, r.RadPct, 1);
        Assert.Equal(whole.Verdict, r.Verdict);
        Assert.Equal(whole.TotalTiles, r.TotalTiles);

        // the same tiles and the same fit as Analyze makes, to see which tiles it used
        Img prepared = Img.Prepare(patched);
        var (bg, bx, by, _, _, _) = Metrics.TileBackground(prepared);
        double cx = Metrics.Centre(prepared.W), cy = Metrics.Centre(prepared.H), rCorner = Math.Sqrt(cx * cx + cy * cy);
        double[] X = bx.Select(v => (v - cx) / rCorner).ToArray(), Y = by.Select(v => (v - cy) / rCorner).ToArray();
        double[] R2 = X.Zip(Y, (a, b) => a * a + b * b).ToArray();
        var (_, used) = LightAnalyzer.FitBackground(bg, X, Y, R2);
        int[] withoutValue = Enumerable.Range(0, bg.Length).Where(i => !double.IsFinite(bg[i])).ToArray();

        Assert.Equal(28, withoutValue.Length);
        Assert.All(withoutValue, i => Assert.False(used[i]));
        Assert.Equal(used.Count(u => u), r.KeptTiles);
    }

    /// <summary>R-030: a light with no value anywhere is still refused, with the sentence
    /// about usable tiles.</summary>
    [Fact]
    public void R030_ALightWithNoValueAnywhere_IsRefusedWithTheExplanation()
    {
        var ex = Assert.Throws<Exception>(() => LightAnalyzer.Analyze(TestImages.From(N, N, (x, y) => double.NaN)));

        Assert.Contains("Fitul fondului a esuat", ex.Message);
    }

    [Fact]
    public void ClippingIsOneSided_SoDarkTilesAreNeverRejected()
    {
        // contaminants only ever ADD signal, so the clip is res < thr and a dark patch
        // must stay in the fit
        var img = TestImages.From(N, N, (x, y) =>
            1000 - (x > N * 0.6 && y > N * 0.6 ? 400 : 0));

        var r = LightAnalyzer.Analyze(img);

        Assert.Equal(r.TotalTiles, r.KeptTiles);
    }

    [Fact]
    public void TheRadialMapIsTileShapedAndCentredOnOne()
    {
        var img = TestImages.From(N, N, FitsTestData.Radial(N, N));

        var r = LightAnalyzer.Analyze(img);

        Assert.Equal(r.TileCols, r.RadialMap.W);
        Assert.Equal(r.TileRows, r.RadialMap.H);
        Assert.Equal(r.TotalTiles, r.RadialMap.D.Length);
        // 1 + radial/a, so the centre of the map sits at 1
        Assert.Equal(1.0, r.RadialMap.D.Max(), 1);
    }

    /// <summary>
    /// The fit has 5 parameters, so it needs at least 5 usable tiles. A frame this small
    /// yields fewer than that after Prepare and tiling, leaving the normal equations
    /// singular and Solve returning null on the very first iteration.
    ///
    /// Before phase 8 that path dereferenced the null and threw NullReferenceException.
    /// It now says what actually went wrong.
    /// </summary>
    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    public void ATooSmallFrame_FailsWithAnExplanationRatherThanANullReference(int n)
    {
        var img = TestImages.From(n, n, FitsTestData.Radial(n, n));

        var ex = Assert.Throws<Exception>(() => LightAnalyzer.Analyze(img));

        Assert.IsNotType<NullReferenceException>(ex);
        Assert.Contains("Fitul fondului a esuat", ex.Message);
    }

    [Fact]
    public void TheVerdictUsesTheAbsoluteRadialComponent()
    {
        // over-correction is just as bad as under-correction
        var under = LightAnalyzer.Analyze(TestImages.From(N, N, FitsTestData.Radial(N, N)));
        var over = LightAnalyzer.Analyze(TestImages.From(N, N, TestImages.InvertedRadial(N, N)));

        Assert.Equal(Stats.Verdict(Math.Abs(under.RadPct), Th.LightRadOk, Th.LightRadBad), under.Verdict);
        Assert.Equal(Stats.Verdict(Math.Abs(over.RadPct), Th.LightRadOk, Th.LightRadBad), over.Verdict);
    }
}
