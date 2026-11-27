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

namespace LightsCheck.Core;

/// <summary>
/// Every threshold and tuning constant of the analysis, in one place, with the value the
/// Python prototype used on the Veil session (ADR 0006). The meaning of each is in
/// docs/requirements.md; the reasons in docs/design/frame-analysis.md.
/// </summary>
internal static class Th
{
    // ---- background and noise (R-013)

    /// <summary>Side of the tiles whose medians make the background grid, in pixels.</summary>
    internal const int BackgroundTile = 128;

    /// <summary>
    /// Every n-th pixel of a tile enters its median: the 128 x 128 tile is read at 32 x 32.
    /// </summary>
    internal const int BackgroundSampleStep = 4;

    /// <summary>
    /// Half-side of the central window the noise is read in, in pixels (2000 x 2000 on a 24 MP
    /// frame).
    /// </summary>
    internal const int NoiseWindowHalf = 1000;

    /// <summary>
    /// Every n-th pixel of the noise window enters the median absolute deviation.
    /// </summary>
    internal const int NoiseSampleStep = 3;

    /// <summary>Sigma of the Gaussian the detection image is smoothed with, in pixels.</summary>
    internal const double DetectionSmoothSigma = 1.0;

    // ---- detection (R-014)

    /// <summary>Detection threshold on the smoothed image, in sigmas of that image.</summary>
    internal const double DetectionSigmas = 5.0;

    /// <summary>
    /// A component is a star from this area, in pixels: under it a hot pixel or a speck of
    /// noise, which are pixels at any scale.
    /// </summary>
    internal const int MinStarArea = 5;

    /// <summary>
    /// ... and up to this many times the square of the frame's first width (ADR 0059): above the
    /// detection threshold a star covers 3 to 13 of its widths squared at every width, a
    /// saturated one more. It is what 400 px are to stars 4.5 px wide.
    /// </summary>
    internal const double MaxStarAreaWidths = 20.0;

    /// <summary>
    /// ... and never under this area, in pixels: the limit of the first versions, which stays
    /// that of every frame whose stars are under 4.5 px wide, and of a frame without a width.
    /// </summary>
    internal const int MaxStarAreaFloor = 400;

    /// <summary>A "bright" star peaks above this many sigmas of the frame's noise.</summary>
    internal const double BrightPeakSigmas = 50.0;

    /// <summary>A star measured for shape peaks above this many sigmas ...</summary>
    internal const double ShapePeakSigmas = 20.0;

    /// <summary>
    /// ... and below this fraction of the scale, the peak taken above the sky. A saturated star
    /// does not vote on shape whatever the sky: the analyzer also leaves out a star with a raw
    /// pixel within <see cref="SaturationMargin"/> of the top.
    /// </summary>
    internal const double ShapePeakMaxFraction = 0.8;

    /// <summary>How many stars, the brightest unsaturated, are measured for shape.</summary>
    internal const int ShapeStars = 400;

    // The star's core, by adaptive moments (R-014, ADR 0056): the weight takes the star's own
    // size and shape, so none of these is a size the star must have.

    /// <summary>
    /// The core's first sigma is the radius of a disc of the component's area over this; the
    /// result does not depend on it, only how many rounds it takes.
    /// </summary>
    internal const double CoreStartDivisor = 2.2;

    /// <summary>The bounds of the FWHM the core's first sigma stands for, in pixels.</summary>
    internal const double CoreStartMinFwhm = 1.5;
    internal const double CoreStartMaxFwhm = 40.0;

    /// <summary>How many rounds the core's weight may take to agree with the star.</summary>
    internal const int CoreIterations = 60;

    /// <summary>
    /// The weight agrees with the star when a round changes its second moments by less than this
    /// fraction of their sum ...
    /// </summary>
    internal const double CoreTolerance = 1e-4;

    /// <summary>... and moves its centre by less than this many pixels, both axes summed.</summary>
    internal const double CoreCentreTolerance = 1e-3;

    /// <summary>The weight is summed out to this many of its sigmas along each axis.</summary>
    internal const double CoreWeightReach = 4.0;

    /// <summary>A round may grow the weight's second moments by at most this factor.</summary>
    internal const double CoreGrowthLimit = 4.0;

    /// <summary>
    /// A core whose weight grows past this FWHM, in pixels, has run away into the sky and is
    /// not measured.
    /// </summary>
    internal const double CoreDivergedFwhm = 60.0;

    /// <summary>
    /// A core whose centre leaves the component's centroid by more than its first FWHM, and
    /// at least this many pixels, on an axis has slid onto a neighbour and is not measured.
    /// </summary>
    internal const double CoreCentreDriftMin = 4.0;

    // The whole star, tails and second copies included (R-014, ADR 0056).

    /// <summary>
    /// The whole star is read inside a circle of this many core FWHMs: what the 6 px window of
    /// the first versions was to the 2.5 px stars it was written on.
    /// </summary>
    internal const double WholeStarRadiusWidths = 2.4;

    /// <summary>... and never under this radius, in pixels.</summary>
    internal const double WholeStarMinRadius = 3.0;

    /// <summary>
    /// A pixel belongs to the whole star when it stands this many local sigmas above the local
    /// sky, both read in a ring around the circle.
    /// </summary>
    internal const double WholeStarSigmas = 3.0;

    /// <summary>How many times the whole star's centre is refined before its moments.</summary>
    internal const int WholeStarCentreIterations = 3;

    /// <summary>The local ring starts this many pixels outside the circle ...</summary>
    internal const double LocalRingGap = 2.0;

    /// <summary>... and is this fraction of the circle's radius wide, at least so many pixels.</summary>
    internal const double LocalRingWidthFraction = 0.5;
    internal const double LocalRingMinWidth = 4.0;

    /// <summary>A shape measurement is kept when its FWHM is at least this, in pixels ...</summary>
    internal const double MinFwhm = 1.0;

    /// <summary>
    /// ... and at most this many times the frame's first width (ADR 0059): a core that settled
    /// on something three times as wide as the frame's stars is no star.
    /// </summary>
    internal const double MaxFwhmWidths = 3.0;

    /// <summary>
    /// ... and never under this FWHM, in pixels: the limit of the first versions, which stays
    /// that of every frame whose stars are under 5 px wide, and of a frame without a width.
    /// </summary>
    internal const double MaxFwhmFloor = 15.0;

    /// <summary>
    /// A star counts as elongated above this ratio when the fraction of elongated stars is
    /// reported.
    /// </summary>
    internal const double ElongatedRatio = 1.3;

    /// <summary>Stars above this ratio vote on the elongation angle.</summary>
    internal const double AngleVoteRatio = 1.2;

    /// <summary>At least this many stars must vote for an angle to be reported.</summary>
    internal const int AngleVoteMin = 6;

    /// <summary>
    /// Zones for the FWHM by radius, as fractions of the half-diagonal (1000 and 2200 px on a 6016
    /// x 4016 frame).
    /// </summary>
    internal const double CentreZoneFraction = 0.2765;
    internal const double MidZoneFraction = 0.6082;

    /// <summary>At least this many stars in a zone for its median to be reported.</summary>
    internal const int ZoneStarsMin = 5;

    /// <summary>The halo ratio is read on this many of the brightest measured stars.</summary>
    internal const int HaloStars = 40;

    /// <summary>
    /// Halo: the flux in the annulus (HaloInnerWidths, HaloOuterWidths] over the flux within
    /// HaloCoreWidths, each a multiple of the star's own core FWHM (ADR 0059). They are what
    /// the 3, 5 and 10 px of the first versions were to a star 2.5 px wide.
    /// </summary>
    internal const double HaloCoreWidths = 1.2;
    internal const double HaloInnerWidths = 2.0;
    internal const double HaloOuterWidths = 4.0;

    /// <summary>
    /// A pixel within this many ADU of the top of the scale is saturated: 1 ADU on an integer
    /// scale (a raw, a 16-bit FITS), the same fraction of the scale (1/4096, the 12-bit raw's
    /// one count) on a float frame whose scale is 0..1, where a 1 ADU margin would cover it all.
    /// </summary>
    /// <param name="top">
    /// The top of the frame's scale above black, in ADU (or 1.0 on a 0..1 float frame).
    /// </param>
    /// <returns>
    /// The margin in the scale's units: 1, or <paramref name="top"/>/4096 when the top is 2 or
    /// less.
    /// </returns>
    internal static double SaturationMargin(double top) => top > 2 ? 1.0 : top / 4096.0;

    // ---- trails (R-015)

    /// <summary>A trail is a component of more than this many pixels ...</summary>
    internal const int TrailMinArea = 250;

    /// <summary>... whose bounding-box diagonal is longer than this, in pixels ...</summary>
    internal const double TrailMinLength = 80.0;

    /// <summary>
    /// ... and that fills less than TrailMaxFill of its bounding box plus TrailFillSlack pixels (a
    /// line, not a blob).
    /// </summary>
    internal const double TrailMaxFill = 0.25;
    internal const int TrailFillSlack = 60;

    // ---- registration (R-016, R-018)

    /// <summary>
    /// How many stars, the brightest, saturated included, are kept for registering the frame.
    /// </summary>
    internal const int RegistrationStars = 600;

    /// <summary>The brightest stars of each list that vote on the coarse shift.</summary>
    internal const int VoteStars = 300;

    /// <summary>The vote histogram covers +-VoteRange px in bins of VoteBin px.</summary>
    internal const int VoteRange = 2000;
    internal const int VoteBin = 8;

    /// <summary>
    /// Match tolerance of the first iteration and of the following ones, in pixels; how many
    /// iterations.
    /// </summary>
    internal const double MatchToleranceCoarse = 8.0;
    internal const double MatchToleranceFine = 3.0;
    internal const int MatchIterations = 4;

    /// <summary>Fewer matched stars than this and the registration failed.</summary>
    internal const int MinMatches = 10;

    /// <summary>
    /// ... and so did one whose last round matched under this fraction of the shorter of the two
    /// star lists. Measured on 2026-11-13 (ADR 0049): a wrong fit, of a field turned by 0.7 or
    /// 1.0 degrees, held on 10 and 11 stars of 576 and 580 (2 %); a right one matched 92 % or
    /// more on the synthetic fields and at least 62 %, 84 % and 90 % on the three recorded
    /// sessions.
    /// </summary>
    internal const double MinMatchFraction = 0.2;

    // ---- dithering (R-019 to R-021)

    /// <summary>
    /// A step between consecutive frames at or above this many pixels is a dither move. Not
    /// 3 px: on the Veil session the frames shot back to back, with no move at all, drifted
    /// 1 to 7 px in two minutes (tracking and backlash), and 3 px counted 15 of those as moves.
    /// </summary>
    internal const double DitherStep = 5.0;

    /// <summary>
    /// A pause longer than this many seconds before a frame is a deliberate pause (a manual
    /// dither).
    /// </summary>
    internal const double DitherPause = 5.0;

    /// <summary>The size classes of the moves: [5, 10), [10, 20), [20, ...) px.</summary>
    internal static readonly double[] DitherSizeBounds = [10.0, 20.0];

    /// <summary>A move counts on an axis when its component is at least this many pixels.</summary>
    internal const double AxisStep = 3.0;

    /// <summary>
    /// Coverage radii: another frame within these many pixels is the same spot, nearly, or close.
    /// </summary>
    internal const double CoverageTight = 3.0;
    internal const double CoverageMid = 5.0;
    internal const double CoverageLoose = 10.0;

    /// <summary>
    /// A run is this many consecutive frames or more within a radius of its first.
    /// </summary>
    internal const int RunMinFrames = 3;

    /// <summary>
    /// Hot pixels: fine while no more than this many consecutive frames sit within CoverageTight of
    /// the first of them.
    /// </summary>
    internal const int HotPixelRunMax = 3;

    // ---- walking noise against the drift, and the sensor's pattern (R-043, R-046, R-084)

    /// <summary>
    /// The dash the drift draws inside the longest run at CoverageLoose (the drift per exposure
    /// times the run's frames minus one) under which nothing walks, whatever the dithering: a
    /// rule of thumb placed between the 1.9 px of the Smida session (20 mm, a clean stack) and
    /// the 11 px of Veil (135 mm, worms), measured on 2026-10-10 (ADR 0015); to tune on more
    /// sessions.
    /// </summary>
    internal const double WalkingStreakVisible = 3.0;

    /// <summary>
    /// Walking noise: from this fraction of the registered frames up, the frames inside the
    /// stretches whose dash reaches WalkingStreakVisible are too many for the stacking's
    /// rejection to drop their streak (R-084): a rule of thumb placed between the 8 % of the
    /// Veil session of 2026-11-06 (a clean stack) and the 61 % of the Veil session of
    /// 2026-10-06 (worms), measured on 2026-11-07 (ADR 0039); to tune on more sessions.
    /// </summary>
    internal const double WalkingSharedFraction = 0.25;

    /// <summary>
    /// The pattern piles in place when the fraction of one frame's pattern the stack keeps
    /// (PatternSurviving, R-048) is above this factor times the ideal 1 / n (R-084): placed
    /// between the 1.37 of the Veil session of 2026-10-06 and the 7.5 of Smida, measured on
    /// 2026-11-07 (ADR 0039).
    /// </summary>
    internal const double PatternPilingFactor = 1.5;

    // ---- the drift pairs and the polar alignment (R-049, R-050, ADR 0016)

    /// <summary>
    /// The drift is read over the pairs of consecutive frames with no pause above DitherPause
    /// between them, where nothing was pressed; with fewer than this many such pairs it falls
    /// back to the pairs that were not a move, approximate (on Veil nine presses of 3 to 5 px
    /// halved the RA drift that way, measured on 2026-10-24).
    /// </summary>
    internal const int DriftMinPairs = 3;

    /// <summary>
    /// The drift the polar alignment can cause in one exposure, as a fraction of the session
    /// FWHM, under which it costs nothing: a smear of a third of the FWHM adds under 1.03 of
    /// elongation (a Gaussian of sigma s smeared over L reads sqrt(s^2 + L^2 / 12) / s).
    /// </summary>
    internal const double PolarDriftFwhmFraction = 1.0 / 3;

    /// <summary>
    /// The registered span, in hours, under which the field rotation is not read for the polar
    /// error's upper bound: the per-frame rotation scatters by about 10" once the dithers'
    /// projection is taken out (Veil, 2026-10-24), so an hour at 1'/h is six times the noise
    /// and a ten-minute run would read noise as arcminutes per hour.
    /// </summary>
    internal const double PolarRotationMinHours = 1.0;

    /// <summary>
    /// The side of the central square of the raw mosaic kept from every light for the sensor's
    /// pattern (R-046); the whole frame when it is smaller.
    /// </summary>
    internal const int PatternCrop = 512;

    /// <summary>
    /// A pixel of the pattern above this many sigmas of one frame's high-pass noise is hot:
    /// sigma clipping rejects it when the frames moved. The pattern below that is reported as
    /// a sigma, not a count: a count at 3 sigma sat on the steep tail of the Veil pattern, where
    /// a 20 % change of the noise estimate moved it four times (ADR 0015).
    /// </summary>
    internal const double PatternHotSigma = 10.0;

    /// <summary>
    /// Two frames closer than this share the sensor's pattern pixel for pixel: their pattern adds
    /// up instead of averaging out (R-048).
    /// </summary>
    internal const double PatternSharePx = 1.5;

    /// <summary>
    /// The per-pixel median across fewer frames than this still carries too much of the frames' own
    /// noise to read the pattern.
    /// </summary>
    internal const int PatternMinFrames = 7;

    /// <summary>
    /// The median is clean of stars while the largest group of frames within
    /// <see cref="PatternClusterWidths"/> star widths holds under this fraction of the registered
    /// frames.
    /// </summary>
    internal const double PatternClusterFraction = 0.5;

    /// <summary>
    /// The distance that group is judged at, in widths (FWHM) of the session's stars, never under
    /// <see cref="CoverageTight"/>: a bright star's core is wider than its FWHM, and two groups of
    /// frames closer than this put it on the same pixels. Measured on 2026-11-13 (ADR 0050): at
    /// three widths the Smida session's largest group is 20 frames of 32 (13 of its 14 hot
    /// pixels were two stars) and the Veil sessions' 12 of 87 and 9 of 82; synthetic frames
    /// drifting 0.17 to 0.5 px a frame are refused, and those moving 1 px or more a frame, which
    /// read no false hot pixel, are measured.
    /// </summary>
    internal const double PatternClusterWidths = 3.0;

    // ---- frame classes (R-022)

    /// <summary>
    /// Median elongation of the whole star at or above which a frame is bad, and at or above
    /// which it is marginal. On the Veil session of 2026-10-06 they give the classes the limits
    /// 1.6 and 1.35 gave with the first versions' moments, frame for frame (ADR 0057).
    /// </summary>
    internal const double ElongationBad = 1.73;
    internal const double ElongationMarginal = 1.45;

    /// <summary>
    /// A frame's elongation comes from a tail or a second copy beside a sharp core when the
    /// whole star reads at least this many times as elongated as its core, and the core alone
    /// stays under <see cref="ElongationBad"/>; such a frame is marginal whatever its elongation
    /// (R-090, ADR 0057).
    /// </summary>
    internal const double TailCoreRatio = 1.2;

    /// <summary>
    /// A frame whose median FWHM exceeds this factor of the session's median of the good frames is
    /// soft.
    /// </summary>
    internal const double SoftFwhmFactor = 1.3;

    /// <summary>
    /// A frame with fewer detected stars than this fraction of the session's median has clouds or
    /// haze.
    /// </summary>
    internal const double CloudStarFraction = 0.6;

    /// <summary>
    /// A frame exposed under this fraction of the session's usual exposure is bad (R-085): it
    /// brings almost no signal, and Siril's normalisation would stretch its noise up to the
    /// others' level. Half, from the owner's call on the Veil session of 2026-11-06, where a
    /// 34.9 s frame among 120 s ones (29 %) leaves and a 137.5 s one stays (ADR 0040).
    /// </summary>
    internal const double ExposureShortFraction = 0.5;

    /// <summary>
    /// An exposure within this many percent of the session's usual one counts as the usual one
    /// (R-085): the raws write the shutter time with small differences a camera does not mean.
    /// </summary>
    internal const double ExposureSamePct = 2.0;

    /// <summary>
    /// A frame whose green background differs from the median of its neighbours by more than this
    /// percentage has a background jump.
    /// </summary>
    internal const double BackgroundJumpPct = 8.0;

    /// <summary>
    /// How many frames on each side make the neighbourhood of the background jump test.
    /// </summary>
    internal const int BackgroundNeighbours = 2;

    // ---- trends (R-023)

    /// <summary>
    /// How many good frames at each end of the night make the first/last comparison.
    /// </summary>
    internal const int TrendFrames = 10;

    /// <summary>
    /// Dew: the median FWHM of the last good frames exceeds the first by this fraction ...
    /// </summary>
    internal const double DewFwhmRise = 0.15;

    /// <summary>... and the halo ratio rose by this much.</summary>
    internal const double DewHaloRise = 0.02;

    /// <summary>
    /// Focus held when the median FWHM moved by less than this fraction between the ends. A
    /// steady drift of this size stacks 7 % wider than its sharp end; the Smida session, good
    /// in print, moved by 10.4 % (ADR 0058).
    /// </summary>
    internal const double FocusHeldFraction = 0.15;

    /// <summary>
    /// The read-noise swamping ratio (shot variance over read variance) under which a channel is
    /// read-noise limited.
    /// </summary>
    internal const double SwampingRatioOk = 10.0;

    // ---- the RA axis (R-025)

    /// <summary>
    /// At least this many bad frames with a coherent trail direction (coherence above
    /// TrailAxisCoherence) vote on the RA axis ...
    /// </summary>
    internal const int TrailAxisMinFrames = 2;
    internal const double TrailAxisCoherence = 0.8;

    /// <summary>
    /// ... and their mean direction must be within this many degrees of an image axis. Also how
    /// far a trail may lie from the direction RA runs along, or from the one across it, to be
    /// read as on RA or on DEC (R-033).
    /// </summary>
    internal const double TrailAxisTolerance = 25.0;
}
