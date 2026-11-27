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

using System.Diagnostics;
using NLog;
using static DarksCheck.Core.Ui;

namespace DarksCheck.Core;

/// <summary>
/// One light (R-050): the sky and its sigma per plane, the detector's sigma (of the local excess)
/// per plane, the hot-pixel candidates and the isolated ones, its amplitude at the dark's hot
/// pixels relative to the master, or why it has no figures.
/// </summary>
/// <param name="Info">The light's metadata.</param>
/// <param name="Error">Why it has no figures, in the run's language; null when it decoded.</param>
/// <param name="AssumedSettings">True when the light lacks an ISO or an exposure the darks give
/// and took the darks' (ADR 0060); false for a setting the darks lack too, which
/// <see cref="LightsAnalysis.UnsaidByBoth"/> holds.</param>
/// <param name="SkyMedian">Per CFA position, the median of the plane (every 4th row and
/// column) minus the light's black, in raw ADU; empty without figures.</param>
/// <param name="SkySigma">Per CFA position, the clipped sigma of that subsample, in raw ADU;
/// empty without figures.</param>
/// <param name="LocalSigma">Per CFA position, the clipped sigma of the local excess, in raw
/// ADU; empty without figures.</param>
/// <param name="Candidates">The pixels above <see cref="Th.LightHotSigmas"/>, under
/// saturation.</param>
/// <param name="IsolatedHot">Those with no neighbour at <see cref="Th.LightIsolationSigmas"/>
/// or above.</param>
/// <param name="AmpRatioMedian">The median, over the dark's amplitude pixels, of the light's
/// local excess over the master's excess, both normalised; NaN without figures or without such
/// pixels.</param>
/// <param name="AmpRatioQ25">The 25th percentile of those ratios; NaN likewise.</param>
/// <param name="AmpRatioQ75">The 75th percentile of those ratios; NaN likewise.</param>
internal sealed record LightFigures(FrameInfo Info, string? Error, bool AssumedSettings, IReadOnlyList<double> SkyMedian, IReadOnlyList<double> SkySigma, IReadOnlyList<double> LocalSigma, int Candidates, int IsolatedHot, double AmpRatioMedian, double AmpRatioQ25, double AmpRatioQ75)
{
    /// <summary>
    /// What the light's ADU are multiplied by to stand beside the darks' ADU: the darks' factor
    /// over the light's (<see cref="LightsAnalyzer.FactorOf"/>), above 0. 1 for a light at the
    /// darks' settings, for one whose settings the darks do not give or that gives none (ADR 0053,
    /// ADR 0060) and for one without figures; 0.5 for a light at twice the darks' ISO, 2.5 for a
    /// light of 120 s against darks of 300 s.
    /// </summary>
    internal double ToDarks { get; init; } = 1;

    /// <summary>
    /// True when the light's ISO or exposure is not the darks', by the rule that decides whether
    /// a frame belongs to a stack and that check 1 applies (<see cref="FrameStack.SameSettings"/>:
    /// another ISO, or an exposure further than <see cref="Th.ExposureTolerance"/>), each setting
    /// compared when both the light and the darks give it; a setting either does not give is
    /// taken from the other and is the same (ADR 0060). The light's factor follows the same
    /// settings (<see cref="LightsAnalyzer.FactorOf"/>), so a light at other settings is one whose
    /// figures were brought. False for a light without figures. It is read from the settings,
    /// not from <see cref="ToDarks"/>: twice the ISO at half the exposure has a factor of 1 and
    /// is still another setting.
    /// </summary>
    internal bool OtherSettings { get; init; }
}

/// <summary>
/// At one level of the dark master: how many pixels the master has above it, and how many of those
/// are persistent in the lights (R-051); the persistent count itself is
/// <see cref="LightsAnalysis.Persistent"/>.
/// </summary>
/// <param name="LevelAdu">The level, in ADU equivalent (one of
/// <see cref="Th.OverlapLevelsAdu"/>).</param>
/// <param name="UsedAdu">The level the master's pixels were counted at, in ADU equivalent
/// (<see cref="DarkSeriesAnalyzer.HotLevelEq"/>): <paramref name="LevelAdu"/> unless the darks'
/// settings raise it, and then the same for every level raised. The texts name this one
/// (R-033).</param>
/// <param name="DarkCount">The master's pixels above it.</param>
/// <param name="Both">Of those, the persistent ones.</param>
internal sealed record OverlapAtLevel(double LevelAdu, double UsedAdu, int DarkCount, int Both);

/// <summary>
/// What a plain subtraction of the dark leaves at the master's hot pixels, against the noise of a
/// light (R-067, ADR 0044). The trace at a pixel is `|ratio - 1|` x its level in the master over
/// the light's noise on the pixel's colour, both in ADU equivalent, so it grows in step with
/// `|ratio - 1|`: <paramref name="PerUnit"/> is the level over the noise at a typical pixel, and
/// the band inside which the typical trace stays under <see cref="Th.TraceNoiseLimit"/> x the
/// noise follows from it. For lights at other settings than the darks the 1 is
/// <see cref="Centre"/>, the ratio at which the files' subtraction leaves nothing (ADR 0055).
/// </summary>
/// <param name="Pixels">How many amplitude pixels were read: those of a colour whose noise in
/// the lights is positive.</param>
/// <param name="PerUnit">The median over those pixels of the master's level over the light's
/// noise; NaN when no pixel was read.</param>
/// <param name="Median">The night's median trace, in times the noise: `|ratio - Centre|` x
/// <paramref name="PerUnit"/>; NaN when no pixel was read or the ratio is unmeasured.</param>
/// <param name="AboveNoise">The pixels whose trace is above 1 x the noise.</param>
/// <param name="AboveStrong">The pixels whose trace is above
/// <see cref="Th.TraceStrongFactor"/> x the noise.</param>
/// <param name="DirectLow">The lower bound of the ratio's Direct band on these lights:
/// <see cref="Th.MatchDirectLow"/> widened down to where the median trace reaches the limit,
/// never under <see cref="Th.MatchNearLow"/>.</param>
/// <param name="DirectHigh">The upper bound: <see cref="Th.MatchDirectHigh"/> widened up
/// likewise, never over <see cref="Th.MatchNearHigh"/>.</param>
/// <param name="Relaxed">True when the night's ratio is outside the plain Direct band and
/// inside the widened one: the verdict Direct stands on the traces, and its words say so.</param>
internal sealed record TraceFigures(int Pixels, double PerUnit, double Median, int AboveNoise, int AboveStrong, double DirectLow, double DirectHigh, bool Relaxed)
{
    /// <summary>No pixel read: the plain band, nothing relaxed.</summary>
    internal static readonly TraceFigures None = new(0, double.NaN, double.NaN, 0, 0, Th.MatchDirectLow, Th.MatchDirectHigh, false);

    /// <summary>
    /// True when the Direct band of these lights is wider than <see cref="Th.MatchDirectLow"/> ..
    /// <see cref="Th.MatchDirectHigh"/> on either side.
    /// </summary>
    internal bool Widened => DirectLow < Th.MatchDirectLow || DirectHigh > Th.MatchDirectHigh;

    /// <summary>
    /// The ratio at which a plain subtraction leaves nothing, the trace being
    /// `|ratio - Centre|` x <see cref="PerUnit"/>: 1 for lights at the darks' settings; for lights
    /// at other settings (<see cref="LightsAnalysis.Other"/>, ADR 0055) the lights' factor to the
    /// darks' ADU (<see cref="LightFigures.ToDarks"/>), 0.5 at twice the darks' ISO, since the
    /// subtraction works on the files and the ratio is brought to one setting.
    /// </summary>
    internal double Centre { get; init; } = 1;
}

/// <summary>
/// A set measured against a master made at other settings (R-052, R-063, ADR 0055): another ISO, or
/// an exposure further than <see cref="Th.ExposureTolerance"/>, by the rule of a stack
/// (<see cref="FrameStack.SameSettings"/>). The ratio of the two is read with both brought to one
/// setting, which says how their temperatures compare; a subtraction works on the files, where the
/// set's hot pixels are <paramref name="RatioInFiles"/> times the master's.
/// </summary>
/// <param name="Master">The settings of the master's frames: the first one stacked; for a
/// partner in the chained row, with the settings it does not give taken from the session's
/// darks (ADR 0060).</param>
/// <param name="Set">The settings of the set measured against it: for lights, the first measured
/// light at other settings than the master; in the chained row, with the settings the light does
/// not give taken from the session's darks (ADR 0060).</param>
/// <param name="RatioInFiles">The set's hot pixels over the master's as the files have them, the
/// ratio without the two factors; NaN when the ratio is unmeasured.</param>
internal sealed record SettingsMismatch(FrameInfo Master, FrameInfo Set, double RatioInFiles);

/// <summary>
/// The lights against the dark (check 2): every light's figures, the pixels persistent over
/// the lights, their overlap with the dark master at the hot levels, the ones the dark misses,
/// the amplitude ratio of the lights over the master per light and over the night, what a plain
/// subtraction leaves, and the verdict (R-050 to R-052, R-067).
/// </summary>
/// <param name="Used">How many lights decoded, at least 1.</param>
/// <param name="AssumedSettings">How many lack an ISO or an exposure the darks give and took the
/// darks'; the lights that give a setting the darks lack are <see cref="DarksSilent"/>.</param>
/// <param name="Frames">Every light, in file order.</param>
/// <param name="PersistentThreshold">The lights a pixel must be isolated-hot in to be
/// persistent: ceil(<see cref="Th.PersistentFraction"/> x used).</param>
/// <param name="Persistent">How many pixels are persistent.</param>
/// <param name="HotCountHistogram">Entry c: how many pixels are isolated-hot in exactly c
/// lights; used + 1 entries.</param>
/// <param name="Overlap">The overlap at each of <see cref="Th.OverlapLevelsAdu"/>.</param>
/// <param name="Missed">The persistent pixels the master has at or under the hot
/// threshold.</param>
/// <param name="MissedDarkExcessMedian">The median of their level in the master, in ADU
/// equivalent; NaN when none.</param>
/// <param name="AmpPixels">How many amplitude pixels of the master the ratios are read
/// on.</param>
/// <param name="LightsOverDark">The lights' ratios over the master, one per light, as a
/// match; its verdict is the ratio's with <paramref name="Traces"/>' wider Direct band
/// (R-067), and OtherSettings in place of Direct, Near or MuchWarmer for lights at other
/// settings than the darks (ADR 0055, ADR 0070).</param>
/// <param name="RatioFirst">The first measured light's ratio; NaN when none.</param>
/// <param name="RatioLast">The last measured light's ratio; NaN when none.</param>
/// <param name="Traces">What a plain subtraction leaves at the master's hot pixels.</param>
internal sealed record LightsAnalysis(
    int Used,
    int AssumedSettings,
    IReadOnlyList<LightFigures> Frames,
    int PersistentThreshold,
    int Persistent,
    IReadOnlyList<int> HotCountHistogram,
    IReadOnlyList<OverlapAtLevel> Overlap,
    int Missed,
    double MissedDarkExcessMedian,
    int AmpPixels,
    MatchFigures LightsOverDark,
    double RatioFirst,
    double RatioLast,
    TraceFigures Traces)
{
    /// <summary>
    /// The verdict of a ratio of these lights over their dark, the night's or one light's: R-062's
    /// bounds with the Direct band of <see cref="Traces"/> (R-067), and
    /// <see cref="MatchVerdict.OtherSettings"/> in place of Direct, Near or MuchWarmer for lights
    /// at other settings than the darks (<see cref="Other"/>, <see cref="AtOtherSettings"/>).
    /// </summary>
    /// <param name="ratio">The amplitude ratio; NaN for unmeasured.</param>
    /// <returns>The verdict.</returns>
    internal MatchVerdict Judge(double ratio) => AtOtherSettings(IndexAnalyzer.Judge(ratio, Traces.DirectLow, Traces.DirectHigh), Other is not null);

    /// <summary>
    /// The lights' settings against the darks', when the lights are at other settings (R-052, ADR
    /// 0055): more than half of the measured lights have another ISO or exposure than the darks
    /// (<see cref="LightFigures.OtherSettings"/>), each setting compared when both give it (ADR
    /// 0060). Null for lights at the darks' settings. With it a ratio that would be Direct, Near
    /// or MuchWarmer is <see cref="MatchVerdict.OtherSettings"/>.
    /// </summary>
    internal SettingsMismatch? Other { get; init; }

    /// <summary>
    /// A verdict as it stands for a set at other settings than its master (ADR 0055, ADR 0070):
    /// <see cref="MatchVerdict.Direct"/>, <see cref="MatchVerdict.Near"/> and
    /// <see cref="MatchVerdict.MuchWarmer"/>, which all say to subtract the master, become
    /// <see cref="MatchVerdict.OtherSettings"/>, since the master as it is does not have the
    /// set's hot pixels at their height in the files; <see cref="MatchVerdict.Unmatched"/> and
    /// <see cref="MatchVerdict.Unmeasured"/> stay.
    /// </summary>
    /// <param name="verdict">The verdict of the ratio brought to one setting.</param>
    /// <param name="otherSettings">True when the set is at other settings than the master.</param>
    /// <returns>The verdict to show.</returns>
    internal static MatchVerdict AtOtherSettings(MatchVerdict verdict, bool otherSettings) =>
        otherSettings && verdict is MatchVerdict.Direct or MatchVerdict.Near or MatchVerdict.MuchWarmer ? MatchVerdict.OtherSettings : verdict;

    /// <summary>
    /// How many decoded lights give an ISO or an exposure the darks lack (R-052, ADR 0053, ADR
    /// 0060): the darks took that setting from them, so it is the same on both and changes no
    /// factor; 0 when the darks give both settings.
    /// </summary>
    internal int DarksSilent { get; init; }

    /// <summary>
    /// The factor the lights of <see cref="AssumedSettings"/> were read with, what 1 ADU
    /// equivalent is in their ADU (R-052): the median over those lights of
    /// <see cref="LightsAnalyzer.FactorOf"/>. It is the darks' factor when such a light gives no
    /// setting, and the darks' brought to the light's own exposure or ISO when it gives one. NaN
    /// when no light took a setting from the darks.
    /// </summary>
    internal double AssumedNorm { get; init; } = double.NaN;

    /// <summary>
    /// The settings the darks do not give and no measured light gives either (R-052, ADR 0060):
    /// they were taken as the same, and a row of check 2 says so.
    /// </summary>
    internal UnsaidSettings UnsaidByBoth { get; init; }
}

/// <summary>
/// Check 2 as the prototype did it (`prototype/analyze_darks.py`, the lights loop): each
/// light is decoded on its own, never kept; a pixel more than <see cref="Th.LightHotSigmas"/>
/// above the median of its eight same-colour neighbours, under saturation, with no immediate
/// neighbour above <see cref="Th.LightIsolationSigmas"/>, is an isolated hot pixel; a pixel
/// flagged in <see cref="Th.PersistentFraction"/> of the lights is persistent. The amplitude
/// of the dark master's hot pixels in each light is the local excess at those positions.
/// </summary>
internal static class LightsAnalyzer
{
    /// <summary>
    /// The diagnostic log: each light measured, with its time, the process's working set and its
    /// figures, and each light that failed, with its exception (R-101, ADR 0025). Only the loop of
    /// <see cref="Analyze"/> writes to it; the figures stay pure.
    /// </summary>
    private static readonly Logger Log = LogManager.GetLogger(nameof(LightsAnalyzer));

    /// <summary>
    /// Reads the lights one by one against the dark master: every light, whatever the frame cap
    /// of the darks says, since each is measured and dropped (R-050, ADR 0041).
    /// </summary>
    /// <param name="paths">The lights' files, in order; not null.</param>
    /// <param name="darks">The darks' figures, with the median master; not null.</param>
    /// <param name="threads">How many lights are decoded at once; below 1 counts as 1.</param>
    /// <param name="progress">Told (done, total) after each light; null for none.</param>
    /// <param name="cancel">Stops the reading; the cancellation is thrown.</param>
    /// <returns>Check 2's figures.</returns>
    /// <exception cref="InvalidOperationException">No light decoded.</exception>
    internal static LightsAnalysis Analyze(IReadOnlyList<string> paths, DarkSeriesAnalysis darks, int threads, IProgress<(int Done, int Total)>? progress = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(darks);
        int w = darks.Width, h = darks.Height, n = paths.Count;
        float[] excess = new float[w * h];
        for (int i = 0; i < excess.Length; i++)
        {
            excess[i] = (float)(darks.MedianMaster[i] - darks.Black);
        }

        double hotT = DarkSeriesAnalyzer.HotLevel(Th.HotAdu, darks.Norm);
        double ampMax = Th.AmplitudeMaxFraction * darks.White;
        List<int> ampIdx = [];
        for (int i = 0; i < excess.Length; i++)
        {
            if (excess[i] > hotT && darks.MedianMaster[i] < ampMax)
            {
                ampIdx.Add(i);
            }
        }

        // the darks' ISO and exposure, which each light's are held against (LightFigures.OtherSettings)
        FrameInfo? darkSettings = darks.FirstStacked;
        int[] counts = new int[w * h];
        LightFigures[] frames = new LightFigures[n];
        object gate = new();
        int done = 0, used = 0;
        ParallelOptions po = new() { MaxDegreeOfParallelism = Math.Max(1, threads), CancellationToken = cancel };
        Parallel.For(0, n, po, i =>
        {
            string path = paths[i];
            Stopwatch one = Stopwatch.StartNew();
            try
            {
                (StackFrame frame, double black, double white) = FrameStack.DecodeOne(i + 1, path, w, h);
                if (frame.Pixels is null)
                {
                    frames[i] = new LightFigures(frame.Info, frame.Error, false, [], [], [], 0, 0, double.NaN, double.NaN, double.NaN);
                }
                else
                {
                    double lightBlack = double.IsNaN(black) ? darks.Black : black;
                    // a light that lacks an ISO or an exposure the darks give takes the darks',
                    // the usual case and the one check 1 verifies, and the light is marked
                    bool assumed = darkSettings is not null && Normalisation.Lacks(frame.Info, darkSettings);
                    double normL = FactorOf(frame.Info, darks);
                    (LightFigures f, List<int> isolated) = Measure(frame, w, h, lightBlack, white, normL, assumed, excess, darks.Norm, ampIdx);
                    frames[i] = f with { ToDarks = darks.Norm / normL, OtherSettings = darkSettings is not null && !FrameStack.SameSettings(frame.Info, darkSettings) };
                    lock (gate)
                    {
                        used++;
                        foreach (int k in isolated)
                        {
                            counts[k]++;
                        }
                    }
                }

                GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: false);
                if (frame.Pixels is not null && Log.IsDebugEnabled)
                {
                    Log.Debug("light " + LogText.Int(i + 1) + "/" + LogText.Int(n) + " " + path + " measured in " + LogText.Ms(one.ElapsedMilliseconds)
                        + "; working set " + LogText.WorkingSet() + "; " + LogText.Figures(frames[i], "Info", "Error"));
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                long ms = one.ElapsedMilliseconds;
                FrameInfo info = FrameInfo.Read(i + 1, path, out Exception? metadata);
                FrameStack.LogFailed(Log, i + 1, n, path, ms, e, info, metadata);
                frames[i] = new LightFigures(info, e.Message, false, [], [], [], 0, 0, double.NaN, double.NaN, double.NaN);
            }

            progress?.Report((Interlocked.Increment(ref done), n));
        });

        if (used == 0)
        {
            throw new InvalidOperationException(T("no light could be read", "niciun light nu s-a putut citi") + FirstErrors(frames));
        }

        // persistence and overlap with the dark master
        int threshold = (int)Math.Ceiling(Th.PersistentFraction * used);
        int[] hist = new int[used + 1];
        int persistent = 0;
        foreach (int c in counts)
        {
            hist[Math.Min(c, used)]++;
            if (c >= threshold)
            {
                persistent++;
            }
        }

        List<OverlapAtLevel> overlap = [];
        foreach (double level in Th.OverlapLevelsAdu)
        {
            double raw = DarkSeriesAnalyzer.HotLevel(level, darks.Norm);
            int dark = 0, both = 0;
            for (int i = 0; i < excess.Length; i++)
            {
                if (excess[i] > raw)
                {
                    dark++;
                    if (counts[i] >= threshold)
                    {
                        both++;
                    }
                }
            }

            overlap.Add(new OverlapAtLevel(level, DarkSeriesAnalyzer.HotLevelEq(level, darks.Norm), dark, both));
        }

        List<float> missedExcess = [];
        for (int i = 0; i < excess.Length; i++)
        {
            if (counts[i] >= threshold && excess[i] <= hotT)
            {
                missedExcess.Add((float)(excess[i] / darks.Norm));
            }
        }

        LightFigures[] ok = frames.Where(f => f.Error is null && !double.IsNaN(f.AmpRatioMedian)).ToArray();
        MatchFigures match = IndexAnalyzer.Match(ok.Select(f => (float)f.AmpRatioMedian).ToArray(), darks.Normalisation);
        // lights at other settings than the darks (ADR 0055): the ratio still compares the
        // temperatures, but the dark is never subtracted as it is, and what a subtraction leaves is
        // read from the files
        SettingsMismatch? other = OtherOf(frames, ok, darkSettings, used);
        double centre = other is null || ok.Length == 0 ? 1 : Planes.Median(ok.Select(f => (float)f.ToDarks).ToArray());
        // what the mismatch leaves, and the verdict it relaxes (R-067): inside the widened band a
        // ratio the plain bounds call Near is Direct
        TraceFigures traces = TracesOf(frames, darks, excess, ampIdx, w, match.Ratio, centre, other is not null);
        if (traces.Relaxed)
        {
            match = match with { Verdict = MatchVerdict.Direct };
        }

        match = match with { Verdict = LightsAnalysis.AtOtherSettings(match.Verdict, other is not null) };

        // the lights that give a setting the darks lack: the darks took it from them, and the report says so
        int darksSilent = darkSettings is null ? 0 : frames.Count(f => f.Error is null && Normalisation.Lacks(darkSettings, f.Info));
        // the settings the darks lack and no measured light gives: taken as the same, and the report says so
        UnsaidSettings unsaid = UnsaidSettings.None;
        if (darkSettings is not null)
        {
            unsaid = UnsaidSettings.Iso | UnsaidSettings.Exposure;
            foreach (LightFigures f in frames.Where(f => f.Error is null))
            {
                unsaid &= Normalisation.UnsaidBy(darkSettings, f.Info);
            }
        }

        return new LightsAnalysis(used, frames.Count(f => f.AssumedSettings), frames, threshold, persistent, hist, overlap, missedExcess.Count,
            missedExcess.Count == 0 ? double.NaN : Planes.Median([.. missedExcess]), ampIdx.Count, match,
            ok.Length == 0 ? double.NaN : ok[0].AmpRatioMedian, ok.Length == 0 ? double.NaN : ok[^1].AmpRatioMedian, traces)
        {
            DarksSilent = darksSilent,
            // the factor those lights were read with: the darks' over each light's factor to the darks' ADU
            AssumedNorm = frames.Any(f => f.Error is null && f.AssumedSettings)
                ? Planes.Median(frames.Where(f => f.Error is null && f.AssumedSettings).Select(f => (float)(darks.Norm / f.ToDarks)).ToArray())
                : double.NaN,
            UnsaidByBoth = unsaid,
            Other = other,
        };
    }

    /// <summary>
    /// Whether the lights are at other settings than the darks (R-052, ADR 0055): more than half
    /// of the measured lights are (<see cref="LightFigures.OtherSettings"/>), the rule the scale
    /// section's note follows (<see cref="StackNoise.Scaled"/>).
    /// </summary>
    /// <param name="frames">Every light's figures.</param>
    /// <param name="withRatio">The measured lights that have a ratio over the master.</param>
    /// <param name="darkSettings">The first stacked dark's metadata; null when none was stacked.</param>
    /// <param name="used">How many lights were measured.</param>
    /// <returns>The two settings and the ratio in the files (the median over the lights of each
    /// light's ratio over its factor to the darks' ADU; NaN without a ratio), or null when the
    /// lights are at the darks' settings.</returns>
    private static SettingsMismatch? OtherOf(LightFigures[] frames, LightFigures[] withRatio, FrameInfo? darkSettings, int used)
    {
        LightFigures[] others = frames.Where(f => f.Error is null && f.OtherSettings).ToArray();
        if (darkSettings is null || 2 * others.Length <= used)
        {
            return null;
        }

        double inFiles = withRatio.Length == 0 ? double.NaN : Planes.Median(withRatio.Select(f => (float)(f.AmpRatioMedian / f.ToDarks)).ToArray());
        return new SettingsMismatch(darkSettings, others[0].Info, inFiles);
    }

    /// <summary>
    /// The factor a light's ADU are divided by when it is compared with these darks (R-052, ADR
    /// 0053, ADR 0060): the light's own, from its ISO and exposure, when both the light and the
    /// darks give both settings; otherwise the darks' factor times the light's over the darks'
    /// from the settings both give (<see cref="Normalisation.Relative"/>), a setting either does
    /// not give being taken as the same. So a light without an ISO against darks of another
    /// exposure is still brought to the darks' exposure.
    /// </summary>
    /// <param name="light">The light's metadata; not null.</param>
    /// <param name="darks">The darks' figures, with their factor and settings; not null.</param>
    /// <returns>The factor, above 0.</returns>
    internal static double FactorOf(FrameInfo light, DarkSeriesAnalysis darks)
    {
        ArgumentNullException.ThrowIfNull(light);
        ArgumentNullException.ThrowIfNull(darks);
        // the first branch is the arithmetic of before, so a session that gives every setting keeps its figures to the bit
        return Normalisation.Says(light) && darks.SaysSettings
            ? darks.Normalisation.NormOf(light)
            : darks.Norm * darks.Normalisation.Relative(light, darks.FirstStacked);
    }

    /// <summary>
    /// The noise of a light on one CFA position (R-067, R-024): the median over the lights of the
    /// local sigma (how much a pixel differs from its neighbours), each light at its own settings
    /// (a setting the light or the darks do not give taken from the other, <see cref="FactorOf"/>).
    /// </summary>
    /// <param name="frames">Every light's figures; those that decoded with a positive local sigma
    /// on the position give the noise.</param>
    /// <param name="darks">The darks' figures, for the normalisation.</param>
    /// <param name="plane">The CFA position, 0..3.</param>
    /// <returns>The noise in ADU equivalent, NaN when no light gives one, and how many lights gave
    /// it.</returns>
    internal static (double Noise, int Lights) NoiseOnPlane(IReadOnlyList<LightFigures> frames, DarkSeriesAnalysis darks, int plane)
    {
        float[] sigmas = frames
            .Where(f => GivesNoise(f, plane))
            .Select(f => (float)(f.LocalSigma[plane] / FactorOf(f.Info, darks)))
            .ToArray();
        return (sigmas.Length == 0 ? double.NaN : Planes.Median(sigmas), sigmas.Length);
    }

    /// <summary>
    /// Whether a light gives a noise on a CFA position: it decoded and its local sigma there is
    /// above 0. The lights <see cref="NoiseOnPlane"/> counts, and so the lights of the stack the
    /// report describes (<see cref="StackNoise.Of"/>).
    /// </summary>
    /// <param name="light">The light's figures; not null.</param>
    /// <param name="plane">The CFA position, 0..3.</param>
    /// <returns>True when the light counts.</returns>
    internal static bool GivesNoise(LightFigures light, int plane)
    {
        ArgumentNullException.ThrowIfNull(light);
        return light.Error is null && light.LocalSigma.Count == 4 && light.LocalSigma[plane] > 0;
    }

    /// <summary>
    /// What a plain subtraction leaves at the master's amplitude pixels (R-067): each pixel's
    /// level in the master over the lights' noise on its CFA colour, both in ADU equivalent, then
    /// the night's traces and the Direct band they allow.
    /// </summary>
    /// <param name="frames">Every light's figures; those that decoded give the noise.</param>
    /// <param name="darks">The darks' figures, for the normalisation.</param>
    /// <param name="excess">The dark master minus its black, row-major, in raw ADU.</param>
    /// <param name="ampIdx">The mosaic indices of the master's amplitude pixels.</param>
    /// <param name="w">The mosaic's width, which gives a pixel's CFA position.</param>
    /// <param name="ratio">The night's ratio of the lights over the master; NaN when
    /// unmeasured.</param>
    /// <param name="centre">The ratio at which a plain subtraction leaves nothing
    /// (<see cref="TraceFigures.Centre"/>): 1 for lights at the darks' settings.</param>
    /// <param name="otherSettings">True when the lights are at other settings than the darks: the
    /// traces then relax no verdict (ADR 0055).</param>
    /// <returns>The figures; <see cref="TraceFigures.None"/> when no colour has a positive
    /// noise or the master has no amplitude pixel.</returns>
    private static TraceFigures TracesOf(LightFigures[] frames, DarkSeriesAnalysis darks, float[] excess, List<int> ampIdx, int w, double ratio, double centre, bool otherSettings)
    {
        double[] noise = new double[4];
        for (int p = 0; p < 4; p++)
        {
            noise[p] = NoiseOnPlane(frames, darks, p).Noise;
        }

        List<float> perUnit = [];
        foreach (int i in ampIdx)
        {
            int p = (((i / w) & 1) << 1) | ((i % w) & 1);
            if (noise[p] > 0)
            {
                perUnit.Add((float)(excess[i] / darks.Norm / noise[p]));
            }
        }

        if (perUnit.Count == 0)
        {
            return TraceFigures.None;
        }

        double k = Planes.Median([.. perUnit]);
        // the median trace is |ratio - 1| x k: under the limit while the ratio is within limit / k of 1
        double reach = k > 0 ? Th.TraceNoiseLimit / k : 0;
        double low = Math.Max(Th.MatchNearLow, Math.Min(Th.MatchDirectLow, 1 - reach));
        double high = Math.Min(Th.MatchNearHigh, Math.Max(Th.MatchDirectHigh, 1 + reach));
        if (double.IsNaN(ratio))
        {
            return new TraceFigures(perUnit.Count, k, double.NaN, 0, 0, low, high, false) { Centre = centre };
        }

        // the level and the noise are both brought to one setting, so the trace of the files'
        // subtraction is the distance to the centre: |ratio - centre| x k is |the files' ratio - 1|
        // x the master's level over the light's noise, both as the files have them
        double off = Math.Abs(ratio - centre);
        bool relaxed = !otherSettings && IndexAnalyzer.Judge(ratio) == MatchVerdict.Near && IndexAnalyzer.Judge(ratio, low, high) == MatchVerdict.Direct;
        return new TraceFigures(perUnit.Count, k, off * k, perUnit.Count(x => off * x > 1), perUnit.Count(x => off * x > Th.TraceStrongFactor), low, high, relaxed) { Centre = centre };
    }

    /// <summary>
    /// ": file: error; file: error" for the first three lights that failed.
    /// </summary>
    /// <param name="frames">The lights' figures.</param>
    /// <returns>The errors, with a leading ": ", or an empty string.</returns>
    private static string FirstErrors(LightFigures[] frames)
    {
        string[] errors = frames.Where(f => f.Error is not null).Take(3).Select(f => f.Info.FileName + ": " + f.Error).ToArray();
        return errors.Length == 0 ? "" : ": " + string.Join("; ", errors);
    }

    /// <summary>
    /// One light: the local excess per plane, its sigma, the candidates and the isolated hot
    /// pixels, the sky, the amplitude at the dark's hot pixels.
    /// </summary>
    /// <param name="frame">The decoded light; its mosaic not null.</param>
    /// <param name="w">The mosaic's width.</param>
    /// <param name="h">The mosaic's height.</param>
    /// <param name="black">The light's black level, in raw ADU.</param>
    /// <param name="white">The light's white level, in raw ADU.</param>
    /// <param name="normL">The factor the light's ADU are divided by (<see cref="FactorOf"/>).</param>
    /// <param name="assumed">True when the light lacks an ISO or an exposure the darks give and
    /// took the darks' (<see cref="LightFigures.AssumedSettings"/>).</param>
    /// <param name="darkExcess">The dark master minus its black, row-major, in raw ADU.</param>
    /// <param name="normD">The darks' normalisation factor.</param>
    /// <param name="ampIdx">The mosaic indices of the dark's amplitude pixels.</param>
    /// <returns>The light's figures and the mosaic indices of its isolated hot pixels.</returns>
    private static (LightFigures Figures, List<int> Isolated) Measure(StackFrame frame, int w, int h, double black, double white, double normL, bool assumed, float[] darkExcess, double normD, List<int> ampIdx)
    {
        ushort[] px = frame.Pixels!;
        float[] e = new float[w * h];
        float[] z = new float[w * h];
        double[] skyMedian = new double[4];
        double[] skySigma = new double[4];
        double[] localSigma = new double[4];
        for (int p = 0; p < 4; p++)
        {
            int pw = Planes.PlaneWidth(w, p), ph = Planes.PlaneHeight(h, p);
            float[] plane = Planes.Extract(px, w, h, p);
            (double sSigma, double sMedian) = Planes.ClippedSigma(Subsample(plane, pw, ph, 4));
            skyMedian[p] = sMedian - black;
            skySigma[p] = sSigma;
            float[] local = LocalExcess(plane, pw, ph);
            (double sigma, _) = Planes.ClippedSigma(Subsample(local, pw, ph, 4));
            localSigma[p] = sigma;
            float inv = sigma > 0 ? (float)(1 / sigma) : 0;
            int y0 = p >> 1, x0 = p & 1;
            for (int j = 0; j < ph; j++)
            {
                int row = (y0 + 2 * j) * w + x0;
                int o = j * pw;
                for (int i = 0; i < pw; i++)
                {
                    e[row + 2 * i] = local[o + i];
                    z[row + 2 * i] = local[o + i] * inv;
                }
            }
        }

        // candidates and isolation: the neighbours of a pixel are the eight around it at full
        // resolution, whatever their colour, with 0 outside the frame (as the prototype)
        float hot = (float)Th.LightHotSigmas, iso = (float)Th.LightIsolationSigmas;
        float sat = (float)(Th.LightSaturationFraction * white);
        int candidates = 0;
        List<int> isolated = [];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (z[i] <= hot || px[i] >= sat)
                {
                    continue;
                }

                candidates++;
                float max = 0;
                for (int dy = -1; dy <= 1; dy++)
                {
                    int yy = y + dy;
                    if (yy < 0 || yy >= h)
                    {
                        continue;
                    }

                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int xx = x + dx;
                        if ((dx == 0 && dy == 0) || xx < 0 || xx >= w)
                        {
                            continue;
                        }

                        float v = z[yy * w + xx];
                        if (v > max)
                        {
                            max = v;
                        }
                    }
                }

                if (max < iso)
                {
                    isolated.Add(i);
                }
            }
        }

        float[] ratio = new float[ampIdx.Count];
        for (int k = 0; k < ratio.Length; k++)
        {
            int i = ampIdx[k];
            ratio[k] = (float)((e[i] / normL) / (darkExcess[i] / normD));
        }

        bool any = ratio.Length > 0;
        LightFigures f = new(frame.Info, null, assumed, skyMedian, skySigma, localSigma, candidates, isolated.Count,
            any ? Planes.Median(ratio) : double.NaN, any ? Planes.Percentile(ratio, 25) : double.NaN, any ? Planes.Percentile(ratio, 75) : double.NaN);
        return (f, isolated);
    }

    /// <summary>Every k-th row and column of a plane, as the prototype's `e[::4, ::4]`.</summary>
    /// <param name="plane">The plane, row-major.</param>
    /// <param name="pw">The plane's width.</param>
    /// <param name="ph">The plane's height.</param>
    /// <param name="k">The step, at least 1.</param>
    /// <returns>The subsample, row-major.</returns>
    private static float[] Subsample(float[] plane, int pw, int ph, int k)
    {
        int sw = (pw + k - 1) / k, sh = (ph + k - 1) / k;
        float[] s = new float[sw * sh];
        for (int j = 0; j < sh; j++)
        {
            for (int i = 0; i < sw; i++)
            {
                s[j * sw + i] = plane[(j * k) * pw + i * k];
            }
        }

        return s;
    }

    /// <summary>
    /// Each pixel minus the median of its eight same-colour neighbours (the mean of the two middle
    /// values), the border repeated (the prototype's `mode='edge'`).
    /// </summary>
    /// <param name="plane">The plane, row-major; not null.</param>
    /// <param name="pw">The plane's width.</param>
    /// <param name="ph">The plane's height.</param>
    /// <returns>The local excess, row-major, in the plane's unit.</returns>
    internal static float[] LocalExcess(float[] plane, int pw, int ph)
    {
        ArgumentNullException.ThrowIfNull(plane);
        float[] e = new float[pw * ph];
        Span<float> nb = stackalloc float[8];
        for (int y = 0; y < ph; y++)
        {
            int ym = Math.Max(y - 1, 0), yp = Math.Min(y + 1, ph - 1);
            for (int x = 0; x < pw; x++)
            {
                int xm = Math.Max(x - 1, 0), xp = Math.Min(x + 1, pw - 1);
                nb[0] = plane[ym * pw + xm];
                nb[1] = plane[ym * pw + x];
                nb[2] = plane[ym * pw + xp];
                nb[3] = plane[y * pw + xm];
                nb[4] = plane[y * pw + xp];
                nb[5] = plane[yp * pw + xm];
                nb[6] = plane[yp * pw + x];
                nb[7] = plane[yp * pw + xp];
                InsertionSort(nb);
                e[y * pw + x] = plane[y * pw + x] - 0.5f * (nb[3] + nb[4]);
            }
        }

        return e;
    }

    /// <summary>Sorts a short span in ascending order, in place.</summary>
    /// <param name="a">The values.</param>
    private static void InsertionSort(Span<float> a)
    {
        for (int i = 1; i < a.Length; i++)
        {
            float v = a[i];
            int j = i - 1;
            while (j >= 0 && a[j] > v)
            {
                a[j + 1] = a[j];
                j--;
            }

            a[j + 1] = v;
        }
    }
}
