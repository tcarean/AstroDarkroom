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

namespace LightsCheck.Tests;

/// <summary>
/// A synthetic Siril session on disk: small FITS lights with the cards Siril writes on a
/// converted raw (DATE-OBS, EXPTIME, ISOSPEED, INSTRUME, FOCALLEN, XPIXSZ), and optionally
/// biases. Generated, not stored: the generator is simpler than the files would be large.
/// </summary>
/// <summary>
/// One frame of a synthetic series: the shift from the reference, the drawn elongation (1 =
/// round), the pause before it, and what varies per class: the FWHM, how many of the 40 grid
/// stars are kept, the factor on the sky background, the exposure when it is not the series',
/// whether the frame is drawn turned by 180 degrees, as after a meridian flip, and the peak
/// of a second copy of every star, 7 px below it, as a fraction of the star (0 = none): a
/// mount that was still settling when the exposure began (R-090).
/// </summary>
internal sealed record SeriesFrame(double Dx, double Dy, double Elongation, double PauseSeconds, double Fwhm = 3.0, int StarsKept = 40, double BackgroundFactor = 1.0, double? Exposure = null, bool Turned = false, double Copy = 0);

internal sealed class SessionFixture : IDisposable
{
    private readonly TempWorkspace _ws = new();

    internal string Root => _ws.Dir;

    internal string LightsDir => Path.Combine(Root, "lights");

    internal static readonly DateTime FirstStart = new(2026, 10, 6, 20, 35, 3, DateTimeKind.Utc);

    /// <summary>
    /// Writes <paramref name="lights"/> frames of <paramref name="exposure"/> seconds into
    /// lights/, one every <paramref name="cadence"/> seconds from <see cref="FirstStart"/>,
    /// and <paramref name="biases"/> frames into biases/ and <paramref name="darks"/> into
    /// darks/ when asked.
    /// </summary>
    internal SessionFixture WithLights(int lights, double exposure = 120.2, double cadence = 141, int biases = 0, bool inSubfolder = true, bool withStars = false, int darks = 0)
    {
        string dir = inSubfolder ? LightsDir : Root;
        Directory.CreateDirectory(dir);
        for (int i = 0; i < lights; i++)
        {
            DateTime t = FirstStart.AddSeconds(i * cadence);
            File.WriteAllBytes(Path.Combine(dir, $"DSC_{i + 1:0000}.fit"), withStars ? StarLight(t, exposure, i) : Light(t, exposure));
        }

        if (biases > 0)
        {
            string bdir = Path.Combine(Root, "biases");
            Directory.CreateDirectory(bdir);
            for (int i = 0; i < biases; i++)
            {
                File.WriteAllBytes(Path.Combine(bdir, $"bias_{i + 1:0000}.fit"), Light(FirstStart, 0.0002));
            }
        }

        WriteDarks(darks, exposure);
        return this;
    }

    /// <summary>Darks are only counted by the session (R-042), so the flat 32 x 24 frame of <see cref="Light"/> is enough.</summary>
    private void WriteDarks(int darks, double exposure)
    {
        if (darks <= 0)
        {
            return;
        }

        string dir = Path.Combine(Root, "darks");
        Directory.CreateDirectory(dir);
        for (int i = 0; i < darks; i++)
        {
            File.WriteAllBytes(Path.Combine(dir, $"dark_{i + 1:0000}.fit"), Light(FirstStart, exposure));
        }
    }

    /// <summary>A frame with the metadata cards and a flat 300 ADU field (no stars; the inventory reads no pixel).</summary>
    internal static byte[] Light(DateTime start, double exposure) =>
        FitsTestData.BuildFits(32, 24, (x, y) => 300, bitpix: 16, extraCards: Cards(start, exposure));

    /// <summary>
    /// A 640 x 480 RGGB frame with 40 round stars of FWHM 3.0 on a 16-bit scale, the same
    /// field in every frame (the seed varies the noise only), with the metadata cards and
    /// BAYERPAT so the analyzer knows the colour order.
    /// </summary>
    internal static byte[] StarLight(DateTime start, double exposure, int seed) => StarLight(start, exposure, seed, 0, 0, 1.0);

    /// <summary>The same field shifted by (dx, dy) pixels and, when elongation is above 1, every star trailed along the vertical axis.</summary>
    internal static byte[] StarLight(DateTime start, double exposure, int seed, double dx, double dy, double elongation) =>
        StarLight(start, exposure, new SeriesFrame(dx, dy, elongation, 0), seed);

    /// <summary>
    /// The field of <paramref name="frame"/>: the 40-star grid shifted by (Dx, Dy), the stars
    /// trailed vertically when Elongation is above 1, drawn at Fwhm, only the first StarsKept
    /// of the grid (the positions stay those of the reference, so the frame still registers),
    /// the three backgrounds scaled by BackgroundFactor. With <paramref name="scattered"/> the
    /// stars sit at scattered places instead of the grid's (<see cref="Scatter"/>).
    /// </summary>
    internal static byte[] StarLight(DateTime start, double exposure, SeriesFrame frame, int seed, bool sensorPattern = false, bool bayer = true, bool scattered = false, bool floatScale = false)
    {
        SyntheticFrame f = new SyntheticFrame
        {
            Width = 640,
            Height = 480,
            White = 65535,
            Seed = 100 + seed,
            BackgroundR = 400 * frame.BackgroundFactor,
            BackgroundG = 2000 * frame.BackgroundFactor,
            BackgroundB = 2300 * frame.BackgroundFactor,
            NoiseSigma = 40,
            HotPixels = sensorPattern ? SensorPattern : [],
            FixedPatternSigma = sensorPattern ? PatternSigmaAdu : 0,
        }.WithStarGrid(40, 3.0, 3000, 30000);
        if (scattered)
        {
            Scatter(f);
        }

        for (int i = 0; i < f.Stars.Count; i++)
        {
            SyntheticStar s = f.Stars[i];
            f.Stars[i] = frame.Elongation > 1
                ? SyntheticStar.Elongated(s.X + frame.Dx, s.Y + frame.Dy, s.Peak, frame.Fwhm, frame.Elongation, 90)
                : SyntheticStar.Round(s.X + frame.Dx, s.Y + frame.Dy, s.Peak, frame.Fwhm);
        }
        if (frame.StarsKept < f.Stars.Count)
        {
            f.Stars.RemoveRange(frame.StarsKept, f.Stars.Count - frame.StarsKept);
        }

        if (frame.Copy > 0)
        {
            for (int i = 0, n = f.Stars.Count; i < n; i++)
            {
                f.Stars.Add(SyntheticStar.Round(f.Stars[i].X, f.Stars[i].Y + 7, f.Stars[i].Peak * frame.Copy, frame.Fwhm));
            }
        }

        Func<int, int, double> px = f.Pixel();
        if (frame.Turned)
        {
            // The whole mosaic upside down: on even sides a green pixel lands on a green one, and
            // the red and the blue trade places, which the stars do not mind.
            Func<int, int, double> upright = px;
            px = (x, y) => upright(f.Width - 1 - x, f.Height - 1 - y);
        }

        // Without the Bayer cards the frame is a mosaic of unknown order: its channels are
        // named CFA[row,col] (R-028's quoting case).
        string[] cards = bayer ? [.. Cards(start, exposure), .. FitsTestData.BayerCards("RGGB")] : Cards(start, exposure);
        return floatScale ? FloatFits(f, px, cards) : FitsTestData.BuildFits(f.Width, f.Height, px, bitpix: 16, extraCards: cards);
    }

    /// <summary>
    /// The frame as a 32-bit float FITS on the scale 0..1, every pixel divided by the frame's
    /// white: what Siril writes for a calibrated light.
    /// </summary>
    private static byte[] FloatFits(SyntheticFrame f, Func<int, int, double> px, string[] cards) =>
        FitsTestData.BuildFits(f.Width, f.Height, (x, y) => px(x, y) / f.White, bitpix: -32, extraCards: cards);

    /// <summary>
    /// Moves the grid's stars to scattered places, the same in every frame and at least 20 px
    /// apart on an axis: a field that does not fall on itself when turned upside down, as the
    /// sky does not and the grid, a block of rows and columns, nearly does.
    /// </summary>
    private static void Scatter(SyntheticFrame f)
    {
        Random rng = new(4242);
        List<(double X, double Y)> placed = [];
        for (int i = 0; i < f.Stars.Count; i++)
        {
            double x, y;
            do
            {
                x = 60 + rng.NextDouble() * (f.Width - 120);
                y = 60 + rng.NextDouble() * (f.Height - 120);
            }
            while (placed.Any(p => Math.Abs(p.X - x) < 20 && Math.Abs(p.Y - y) < 20));

            placed.Add((x, y));
            f.Stars[i] = f.Stars[i] with { X = x, Y = y };
        }
    }

    /// <summary>
    /// A series with a known dither pattern: one frame per entry, shifted by (Dx, Dy) px,
    /// trailed when Elongation is above 1, started PauseSeconds after the previous frame's end.
    /// </summary>
    internal SessionFixture WithStarSeries(IReadOnlyList<(double Dx, double Dy, double Elongation, double PauseSeconds)> frames, double exposure = 120, int biases = 0, int darks = 0, bool sensorPattern = false, bool bayer = true, bool floatScale = false) =>
        WithStarSeries(frames.Select(f => new SeriesFrame(f.Dx, f.Dy, f.Elongation, f.PauseSeconds)).ToList(), exposure, biases, darks, sensorPattern, bayer, floatScale: floatScale);

    /// <summary>
    /// The same series from <see cref="SeriesFrame"/> entries, which can also vary the FWHM,
    /// the star count and the background; with <paramref name="sensorPattern"/> every light
    /// carries the same warm and hot pixels (<see cref="SensorPattern"/>), as a sensor does;
    /// without <paramref name="bayer"/> the lights carry no Bayer cards; with
    /// <paramref name="scattered"/> the stars are scattered instead of on the grid; with
    /// <paramref name="floatScale"/> the lights and the biases are float FITS on the scale
    /// 0..1, the same pixels divided by 65535.
    /// </summary>
    internal SessionFixture WithStarSeries(IReadOnlyList<SeriesFrame> frames, double exposure = 120, int biases = 0, int darks = 0, bool sensorPattern = false, bool bayer = true, bool scattered = false, bool floatScale = false)
    {
        Directory.CreateDirectory(LightsDir);
        DateTime t = FirstStart;
        for (int i = 0; i < frames.Count; i++)
        {
            if (i > 0)
            {
                t = t.AddSeconds((frames[i - 1].Exposure ?? exposure) + frames[i].PauseSeconds);
            }

            File.WriteAllBytes(Path.Combine(LightsDir, $"DSC_{i + 1:0000}.fit"), StarLight(t, frames[i].Exposure ?? exposure, frames[i], i, sensorPattern, bayer, scattered, floatScale));
        }

        if (biases > 0)
        {
            string bdir = Path.Combine(Root, "biases");
            Directory.CreateDirectory(bdir);
            for (int i = 0; i < biases; i++)
            {
                SyntheticFrame b = new() { Width = 640, Height = 480, White = 65535, Seed = 500 + i, BackgroundR = 100, BackgroundG = 100, BackgroundB = 100, NoiseSigma = 12 };
                string[] cards = [.. Cards(FirstStart, 0.0002), .. FitsTestData.BayerCards("RGGB")];
                File.WriteAllBytes(Path.Combine(bdir, $"bias_{i + 1:0000}.fit"), floatScale ? FloatFits(b, b.Pixel(), cards) : FitsTestData.BuildFits(b.Width, b.Height, b.Pixel(), bitpix: 16, extraCards: cards));
            }
        }

        WriteDarks(darks, exposure);
        return this;
    }

    /// <summary>The eight-frame pattern the series tests and the golden use: pairs at the same spot, a move every two frames, frames 3 and 6 trailed.</summary>
    internal static readonly (double Dx, double Dy, double Elongation, double PauseSeconds)[] Pattern =
    [
        (0, 0, 1.0, 0), (0.5, 0.2, 1.0, 1), (12, 0, 2.0, 30), (12.5, 0.3, 1.0, 1),
        (12, -15, 1.0, 30), (12.5, -15, 2.0, 1), (40, -15, 1.0, 30), (40.5, -15.3, 1.0, 1),
    ];

    /// <summary>
    /// The fourteen-frame pattern of the classes golden: the dither of <see cref="Pattern"/> with
    /// one frame of every class and flag, so the report's words for each are pinned: 3 a trail
    /// at the limit, 4 soft, 5 half the stars (clouds), 6 a brighter sky (jump), 7 trailed,
    /// 9 overwritten with junk by the test (unreadable), 11 a 0.2 s exposure (short, bad), 12 a
    /// 137.5 s exposure with the 14 % brighter sky it explains (noted, R-085), 13 a plain frame
    /// so that 12 has two readable neighbours to judge its sky against, 14 right after a move,
    /// every star with a second copy a third as bright beside a sharp core (a tail, R-090).
    /// </summary>
    internal static readonly SeriesFrame[] ClassesPattern =
    [
        new(0, 0, 1.0, 0), new(0.5, 0.2, 1.0, 1), new(12, 0, 1.6, 30), new(12.5, 0.3, 1.0, 1, Fwhm: 4.6),
        new(12, -15, 1.0, 30, StarsKept: 20), new(12.5, -15, 1.0, 1, BackgroundFactor: 1.3), new(40, -15, 2.0, 30), new(40.5, -15.3, 1.0, 1),
        new(41, -15, 1.0, 30), new(41.5, -15.2, 1.0, 1),
        new(80, -15, 1.0, 30, Exposure: 0.2), new(80.5, -15.2, 1.0, 1, BackgroundFactor: 1.14, Exposure: 137.5), new(81, -15, 1.0, 30),
        new(110, -15, 1.0, 30, Copy: 0.33),
    ];

    /// <summary>How many warm and hot pixels <see cref="SensorPattern"/> puts on a light, and how high above the 40 ADU noise.</summary>
    internal const int WarmPixels = 200, HotPixels = 20;
    internal const double WarmAdu = 200, HotAdu = 1600;

    /// <summary>The sigma of the synthetic sensor's bulk pattern, a fixed Gaussian field on every light: a fifth of the 40 ADU noise.</summary>
    internal const double PatternSigmaAdu = 8;

    /// <summary>
    /// The spikes of the synthetic sensor's pattern (R-046): 200 warm pixels of +200 ADU (5
    /// sigma of the 40 ADU noise) and 20 hot ones of +1600 ADU (40 sigma), at fixed positions
    /// inside the central 480 x 480 of the 640 x 480 frame, the square the pattern analyzer
    /// reads; the bulk is the field of <see cref="PatternSigmaAdu"/>.
    /// </summary>
    internal static readonly IReadOnlyList<(int X, int Y, double Adu)> SensorPattern = MakeSensorPattern();

    private static List<(int X, int Y, double Adu)> MakeSensorPattern()
    {
        Random rng = new(999);
        HashSet<(int, int)> taken = [];
        List<(int X, int Y, double Adu)> list = [];
        while (list.Count < WarmPixels + HotPixels)
        {
            (int x, int y) = (80 + rng.Next(480), rng.Next(480));
            if (taken.Add((x, y)))
            {
                list.Add((x, y, list.Count < WarmPixels ? WarmAdu : HotAdu));
            }
        }

        return list;
    }

    internal static string[] Cards(DateTime start, double exposure) =>
    [
        FitsTestData.Card("DATE-OBS", "'" + start.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture) + "'"),
        FitsTestData.Card("EXPTIME", exposure.ToString("0.####", CultureInfo.InvariantCulture)),
        FitsTestData.Card("ISOSPEED", "1600"),
        FitsTestData.Card("INSTRUME", "'NIKON D3300'"),
        FitsTestData.Card("FOCALLEN", "135"),
        FitsTestData.Card("XPIXSZ", "3.92"),
    ];

    public void Dispose() => _ws.Dispose();
}
