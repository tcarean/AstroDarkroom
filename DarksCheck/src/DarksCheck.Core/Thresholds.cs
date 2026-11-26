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

namespace DarksCheck.Core;

/// <summary>
/// Every constant a verdict depends on, in one place, so a change is one edit and the design
/// notes can point at it. Each constant carries the one-line fact that set its value; the
/// measurements behind the facts are in <c>docs/validation/</c> and the ADRs.
/// </summary>
internal static class Th
{
    /// <summary>
    /// A pause between the end of one exposure and the start of the next longer than this is
    /// a gap in the series (R-006): back-to-back frames on a DSLR pause under a second; a
    /// longer one means Live View, a menu, or the camera left alone, and the sensor cooled.
    /// </summary>
    internal const double PauseSeconds = 5;

    /// <summary>
    /// Two exposures within this fraction of each other count as the same (R-007): the
    /// D3300 writes 119.2 s for a 120 s setting and 118.5 s once in a while.
    /// </summary>
    internal const double ExposureTolerance = 0.02;

    /// <summary>
    /// A bias longer than this is not a bias (R-007); the dark current in it would show.
    /// </summary>
    internal const double BiasMaxExposureSeconds = 1.0;

    // --- normalisation (ADR 0004) ---

    /// <summary>
    /// ADU are normalised to this ISO and this exposure: the Smida darks' settings, so their
    /// figures stay the raw ones.
    /// </summary>
    internal const double NormIso = 400;

    internal const double NormExposureSeconds = 120;

    /// <summary>
    /// Dark current doubles about every 6 °C: the rule that turns an amplitude ratio into a
    /// temperature offset (ADR 0004).
    /// </summary>
    internal const double DoublingCelsius = 6;

    // --- the stack (ADR 0007) ---

    /// <summary>
    /// Frames held in memory for the median master, 48 MB each at 24 MP: 60 is 2.9 GB, a
    /// tenth of the owner's 32 GB. Above it exactly so many frames are decoded, evenly spread (ADR 0057).
    /// </summary>
    internal const int MaxFramesInMemory = 60;

    /// <summary>
    /// A frame's white, and its black, may differ from the stack's by this fraction of the stack's
    /// white and still be the same scale (R-020, ADR 0066). Some cameras write a black measured
    /// in each frame, which moves by a few ADU; files of another bit depth differ by far more
    /// (12-bit against 14-bit: 450 ADU in black, four times in white).
    /// </summary>
    internal const double ScaleTolerance = 0.01;

    /// <summary>
    /// A float FITS is taken as already in ADU when more than this share of its values are over 1
    /// (R-020, ADR 0066): a frame on 0 .. 1 has at most a few values over 1, a frame in ADU nearly
    /// all of them.
    /// </summary>
    internal const double FloatAduMinShare = 0.001;

    // --- hot pixels (R-030) ---

    /// <summary>
    /// The levels, in ADU equivalent above black, at which pixels are counted: 10 is five
    /// quantisation steps of the D3300, 500 the strongest on the Smida master.
    /// </summary>
    internal static readonly IReadOnlyList<double> HotLevelsAdu = [10, 20, 50, 100, 500];

    /// <summary>
    /// A pixel above this, in ADU equivalent, on the median master is a hot pixel: 13 sigma of the
    /// Smida master, 443 pixels in 24 MP (above 19.9 ADU at 119.2 s).
    /// </summary>
    internal const double HotAdu = 20;

    /// <summary>
    /// The position of <see cref="HotAdu"/> in <see cref="HotLevelsAdu"/>, so the report's
    /// per-plane counts follow the threshold.
    /// </summary>
    internal static int HotLevelIndex => Enumerable.Range(0, HotLevelsAdu.Count).First(i => HotLevelsAdu[i] == HotAdu);

    /// <summary>
    /// A level in raw ADU never goes under this, whatever the normalisation: at ISO 100 and
    /// 30 s the factor is 1/16 and 20 ADU-eq would be 1.25 ADU, under one quantisation step
    /// of the D3300 (2) and its 1.5 ADU read noise; 5 ADU is above both.
    /// </summary>
    internal const double MinHotAdu = 5;

    /// <summary>
    /// A hot pixel still above half its threshold in a frame counts as hot there (the stability
    /// histogram).
    /// </summary>
    internal const double HotKeepFraction = 0.5;

    /// <summary>
    /// A pixel whose value over the frames varies by more than this many times the noise of one
    /// frame is counted as changing much from frame to frame (R-031). The hand analysis called
    /// these random-telegraph (RTS) candidates, whence the name; measured, nearly all are strong
    /// hot pixels that follow the warming or pixels bright in one frame (ADR 0076).
    /// </summary>
    internal const double RtsSigmaFactor = 6;

    /// <summary>
    /// A hot pixel above this fraction of the white level is too close to saturation to measure an
    /// amplitude ratio (3000 of 4095 on the D3300).
    /// </summary>
    internal const double AmplitudeMaxFraction = 0.73;

    /// <summary>
    /// A pixel below black minus this, in raw ADU on the master, is dead (the D3300's black is 150;
    /// nothing honest sits 50 under it). Raw, not equivalent: a dead pixel does not respond, so it
    /// does not scale with exposure or ISO.
    /// </summary>
    internal const double DeadBelowAdu = 50;

    // --- maps and banding (R-020, R-040) ---

    /// <summary>
    /// Block side, in plane pixels, of the binned maps: 16 (32 full-resolution pixels) gives 125 x
    /// 188 blocks on a 24 MP sensor.
    /// </summary>
    internal const int BinPx = 16;

    /// <summary>
    /// The running median that separates structured banding from the profile's slow curve: 101 rows
    /// or columns of the plane.
    /// </summary>
    internal const int BandingWindow = 101;

    /// <summary>
    /// The central crop, full-resolution pixels, on which the noise of the mean of n frames is
    /// measured.
    /// </summary>
    internal const int NoiseCropPx = 2048;

    /// <summary>
    /// How many frames are averaged for each point of the noise curve; each needs twice as many
    /// frames.
    /// </summary>
    internal static readonly IReadOnlyList<int> NoiseCurveCounts = [1, 2, 4, 5, 10];

    // --- verdicts (R-020..R-049, ADR 0007) ---

    /// <summary>
    /// An edge or corner that departs from the centre by more than this, in ADU equivalent on the
    /// dark-minus-bias map, is a leak or a glow when brighter and a readout or bias offset when
    /// darker; the Smida map departs by 0.09 and the library's edges by 0.22.
    /// </summary>
    internal const double LeakAdu = 1.0;

    /// <summary>
    /// The fits of R-028 and R-029 (the frame mean and the edges against the warming) need at least
    /// this many frames with an amplitude ratio; under it the rows read NEMASURAT (the golden
    /// four-dark session does).
    /// </summary>
    internal const int LeakFitMinFrames = 6;

    /// <summary>
    /// The split of R-029 extrapolates the per-frame line to ratio 0, so it needs the series to
    /// have warmed: the amplitude ratio of the frames not lit must span at least this much, else
    /// the split is unmeasured. The measured series span 0.24 (Smida), 0.35 (the library), 0.31 and
    /// 0.30 (the other two), 0.38 (the leak set); at 0.35 the library's left-edge slope is known to
    /// ±0.04 raw ADU, and under a third of that span the extrapolation is noise.
    /// </summary>
    internal const double LeakFitMinSpan = 0.1;

    /// <summary>
    /// Constant light on a side (the mean over an edge and its two corners of what remains of the
    /// constant part after the bias, R-029) above this, in ADU equivalent, is a leak present in
    /// every frame (ADR 0014). Measured: Smida's largest side 0.08, the leak set's top side 0.19
    /// (the eyepiece band of frames 1 to 25); a margin of about two each way, to be re-read on a
    /// third session with biases.
    /// </summary>
    internal const double LeakConstantAdu = 0.15;

    /// <summary>
    /// ... and above this many times its own error (the side's per-frame scatter around its
    /// line and the error of the line's slope, carried to ratio 0; ADR 0065), so a short or noisy
    /// series, or one whose warming rests on one frame, cannot name a leak it cannot resolve.
    /// </summary>
    internal const double LeakConstantSigmas = 3.0;

    /// <summary>
    /// The sides of R-029 need at least this many frames left after the lit ones: the error of a
    /// two-parameter line read from three residuals is near zero by construction, so three frames
    /// could pass the sigma condition on noise; the split itself stands on three.
    /// </summary>
    internal const int LeakSidesMinFrames = 5;

    /// <summary>
    /// The passes of the Theil-Sen fit of R-028: each leaves out the frames over the limit and
    /// refits on the rest (the clipped sigma's three passes).
    /// </summary>
    internal const int LeakFitPasses = 3;

    /// <summary>
    /// The second fit of R-028 replaces the first only when it names more than this share of the
    /// fitted frames as lit (and more frames than the first, with a smaller scale): up to about a
    /// quarter of the frames the median of the pairwise slopes holds on its own, and under it the
    /// second fit's line, read from half of the frames, would only add false alarms on short clean
    /// series (ADR 0064: 6.5 % against 5.8 % at eight frames with this bound, 14.9 % without it).
    /// </summary>
    internal const double LeakBlockMinFraction = 0.25;

    /// <summary>
    /// ... and fewer than this share: with half of the frames or more above the line, which half
    /// carries the light cannot be told.
    /// </summary>
    internal const double LeakBlockMaxFraction = 0.5;

    /// <summary>
    /// The first line of R-028's second fit is read again, by Theil-Sen, over the frames within
    /// this many scales of the line found through two frames: the cut of a reweighted fit, wide
    /// enough to keep the frames without light (98.8 % of them for a Gaussian scatter).
    /// </summary>
    internal const double LeakBlockInlierSigmas = 2.5;

    /// <summary>
    /// A frame whose mean exceeds the warming fit by more than this many scales (1.4826 x the
    /// median absolute residual) carries light; the clean residuals of the three measured series
    /// stay under 2.2 scales (the Smida, library and 2026-10-20 leak series, ADR 0012).
    /// </summary>
    internal const double LeakFrameSigmas = 5.0;

    /// <summary>
    /// ... and by more than this, in ADU equivalent: the floor under which a bump is quantisation,
    /// not light. The library's scale is 0.017 ADU-eq and Smida's 0.10; on the leak series of
    /// 2026-10-20 the lamp's weak positions at 0.06 stay out, 0.17 and 0.45 come in.
    /// </summary>
    internal const double LeakFrameAdu = 0.1;

    /// <summary>
    /// The end of the series of R-023, and the fit that gives the REFA advice its minutes, need at
    /// least this many frames with a ratio; under it the end rows read NEMASURAT and the verdict
    /// rests on the span alone (the same count as LeakFitMinFrames, a limit of its own).
    /// </summary>
    internal const int WarmingFitMinFrames = 6;

    /// <summary>
    /// The end of the series is the median ratio of this many last frames (ADR 0043): ten minutes
    /// of 120 s frames, a median that one odd frame cannot move. Measured 2026-11-10 on the eleven
    /// real series: within 0.01 of the fitted curve's last value on ten of them (0.1 °C), and 0.05
    /// under it on the one the exponential does not fit (the 4.4 .. 2.7 °C series).
    /// </summary>
    internal const int SeriesEndFrames = 5;

    /// <summary>
    /// A frame whose hot pixels sit more than this many degrees from the end of the series (under
    /// it in a warm-up, over it in a cool-down) is one to discard: at two degrees its dark current
    /// is 21 % off the series'. The value was chosen against the plateau (ADR 0017: at 1 °C the band
    /// named half the frames of every library); against the end, measured 2026-11-10, it names
    /// 0 .. 4 of 30 on the libraries, 8 on the 9.2 °C one, 6 on the leak set, 2 of 20 at Smida
    /// (ADR 0043).
    /// </summary>
    internal const double OffEndCelsius = 2.0;

    /// <summary>
    /// When more than this fraction of the frames with a ratio are off the end of the series, the
    /// median master belongs to no temperature and check 4 reads REFA: the series is taken again
    /// (ADR 0038, the owner's limit of 2026-11-07, read against the end since ADR 0043). Measured
    /// 2026-11-10 on the eleven real series: the most is 10 of 30 (0.33, the owner's darks of
    /// 2026-11-07, which the plateau rule read at 21 of 30), then 8 of 30 (the 9.2 °C library).
    /// </summary>
    internal const double RedoOffEndFraction = 0.5;

    /// <summary>
    /// A master more than this many degrees from the end of its series is pulled by the frames of
    /// the start: check 4 reads ATENTIE (ADR 0043). Measured 2026-11-10: 0.4 .. 0.7 °C on nine of
    /// the eleven real series, 1.0 on the leak set, 1.2 on the 9.2 °C library and 1.4 on the darks
    /// of 2026-11-07, the two series that started farthest from where they ended.
    /// </summary>
    internal const double MasterNearEndCelsius = 1.0;

    /// <summary>
    /// A frame whose residual noise exceeds the series' median by this factor is an outlier (the
    /// Smida frames span 1.17).
    /// </summary>
    internal const double NoiseOutlierFactor = 1.5;

    /// <summary>
    /// Structured banding (row or column profile minus its running median) above this peak to peak,
    /// in ADU equivalent, is a pattern worth a word; the Smida master has 0.39 on the rows and 0.17
    /// on the columns.
    /// </summary>
    internal const double BandingAdu = 2.0;

    /// <summary>
    /// Fewer darks than this make a poor median whatever the noise figure says: with 10 the median
    /// is within 25 % of a mean's efficiency and one odd frame cannot tilt it.
    /// </summary>
    internal const int MinDarks = 10;

    /// <summary>
    /// The noise of a median over many frames against the mean's: sqrt(pi / 2), the asymptotic
    /// value for Gaussian noise (measured 1.40 at 10 frames on Smida, quantisation included).
    /// </summary>
    internal const double MedianNoiseFactor = 1.2533;

    /// <summary>
    /// With lights, the darks are enough when the master's noise makes the lights' stack at most
    /// this much noisier (0.10 = 10 %), the stack counted without dithering. The owner's choice of
    /// 2026-11-13 (ADR 0051), measured that day with the noise of a light against its neighbours:
    /// 11 darks at Smida (20 darks, 32 lights) and for the -2 °C darks with the Veil lights of
    /// 2026-11-08 (35 darks, 83 lights), 39 for the 15.8 °C library with the Veil lights of
    /// 2026-10-06 (30 darks, 87 lights).
    /// </summary>
    internal const double StackNoiseLimit = 0.10;

    /// <summary>
    /// The limits the window offers for <see cref="StackNoiseLimit"/>, in rising order: 5 % asks
    /// for 22, 22 and 80 darks on the three pairs measured on 2026-11-13 (ADR 0051).
    /// </summary>
    internal static readonly IReadOnlyList<double> StackNoiseLimits = [0.05, 0.10];

    /// <summary>
    /// The step of check 9's table of frame counts: a row every this many frames, the counts the
    /// owner asked for (5, 10, 15, ...).
    /// </summary>
    internal const int FramesTableStep = 5;

    /// <summary>
    /// How many rows of <see cref="FramesTableStep"/> the table goes past the frames stacked, to
    /// show what more darks would bring; past them only the row of the frames needed is added.
    /// </summary>
    internal const int FramesTablePast = 2;

    // --- the lights against the dark (R-050, check 2) ---

    /// <summary>
    /// A light's pixel this many sigmas above the median of its eight same-colour neighbours is a
    /// hot-pixel candidate; 6 keeps the sky's noise out on the Smida lights (sigma 6 ADU).
    /// </summary>
    internal const double LightHotSigmas = 6;

    /// <summary>
    /// A candidate whose eight immediate neighbours all stay under this many sigmas is isolated, a
    /// hot pixel; a star lights its neighbours too.
    /// </summary>
    internal const double LightIsolationSigmas = 3;

    /// <summary>
    /// A light's pixel above this fraction of white is too close to saturation to be a hot pixel or
    /// to carry an amplitude (4000 of 4095 on the D3300).
    /// </summary>
    internal const double LightSaturationFraction = 0.977;

    /// <summary>
    /// A pixel flagged in at least this fraction of the lights is persistent, a hot pixel of the
    /// sensor rather than a star that stayed put.
    /// </summary>
    internal const double PersistentFraction = 0.8;

    // --- the index and the matching (R-060, ADR 0004) ---

    /// <summary>
    /// The index reads the median amplitude of the pixels ranked from here per megapixel, by
    /// descending excess on the median master.
    /// </summary>
    internal const double IndexRankLowPerMpx = 5;

    /// <summary>
    /// ... to here per megapixel: on the D3300's 24.2 Mpx the 122nd to the 483rd strongest pixel,
    /// 25.2 ADU-eq on Smida, 67.4 on the library.
    /// </summary>
    internal const double IndexRankHighPerMpx = 20;

    /// <summary>
    /// The overlap of the lights' persistent pixels with the master is read at these levels of the
    /// master, in ADU equivalent (the first four hot levels).
    /// </summary>
    internal static readonly double[] OverlapLevelsAdu = [10, 20, 50, 100];

    /// <summary>
    /// Under this many degrees either way, two sets are said to be at the same temperature.
    /// </summary>
    internal const double SameTemperatureCelsius = 0.05;

    /// <summary>
    /// The overlap of two sets of darks is read at this level, in ADU equivalent: how many of the
    /// session's pixels above it the partner has above it too, and how many of the partner's above
    /// it the session has above <see cref="HotAdu"/> (the hand analysis of 2026-10-11).
    /// </summary>
    internal const double PartnerOverlapAdu = 50;

    /// <summary>
    /// Two masters are matched on the pixels both have above this, in ADU equivalent (the hot
    /// threshold; ADR 0008); a set of lights is matched on the dark master's pixels above it.
    /// </summary>
    internal const double MatchMinAdu = 20;

    /// <summary>
    /// Lights-over-master amplitude ratio within these bounds: the dark can be subtracted as it is.
    /// </summary>
    internal const double MatchDirectLow = 0.9, MatchDirectHigh = 1.1;

    /// <summary>
    /// Within these bounds the dark is a few degrees off the lights: about 3 °C either way by
    /// <see cref="DoublingCelsius"/> (-3.1 and +2.9; until 2026-11-20 this comment said ±5 °C). It
    /// is subtracted as it is, with a warning: Siril's -opt, which the verdict named until then,
    /// could not be carried out on the owner's frames (ADR 0070).
    /// </summary>
    internal const double MatchNearLow = 0.7, MatchNearHigh = 1.4;

    /// <summary>
    /// Down to here a dark much warmer than the lights is still subtracted as it is, with the
    /// cosmetic correction on (-cc=dark sees every hot pixel; ADR 0070); under it, or above
    /// MatchNearHigh, the dark is unmatched.
    /// </summary>
    internal const double MatchWarmLow = 0.4;

    // --- what the mismatch leaves (R-067, ADR 0044) ---

    /// <summary>
    /// A set of lights takes its dark as it is, whatever the ratio inside MatchNearLow ..
    /// MatchNearHigh, while the median trace a plain subtraction leaves at the master's hot pixels
    /// does not pass this many times the noise of a light: under the noise of one frame, a trace
    /// is not told from it. Measured 2026-11-10: 0.73 for the Veil lights of 2026-11-08 against the
    /// -2 °C darks (ratio 0.85), 0.49 for a pair inside 0.9 .. 1.1 (Veil 2026-10-06, ratio 0.94),
    /// 1.06 and 1.16 for two pairs at 0.77 and 0.79 reckoned from the indexes.
    /// </summary>
    internal const double TraceNoiseLimit = 1.0;

    /// <summary>
    /// A trace above this many times the noise of a light is a strong one, counted on its own row
    /// figure: at three times the noise a single pixel stands out of a frame's sky.
    /// </summary>
    internal const double TraceStrongFactor = 3.0;
}
