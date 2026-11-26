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
/// What is left of the noise in a stack of the session's lights (R-080, ADR 0016): the sky's level
/// and the noise of one light on the reference plane, the count of the lights that gave them, and
/// the per-pixel noise of a mean stack and of a median stack: the lights' share, the noise of one
/// light / sqrt(N) (x <see cref="Th.MedianNoiseFactor"/> for the median), plus the dark master's
/// own noise in quadrature, since the master is subtracted identically from every light and does
/// not average out. The reference an offset in the master is read against: the offset stays whole
/// in the stack, the noise falls to these. The noise of one light is the noise against the
/// neighbours, the figure check 9 judges the darks by (<see cref="StackLimit.LightNoise"/>, ADR
/// 0075), not the spread of the whole plane, which counts vignetting and nebulosity as noise.
/// Every figure is in the darks' raw ADU: a light at other settings than the darks is brought to
/// theirs first, so the two noises add in one unit.
/// </summary>
/// <param name="SkyAdu">The median of the lights' sky medians on the reference plane, above
/// black, in raw ADU of the darks; NaN when none of the lights counted has a sky level.</param>
/// <param name="LightNoiseAdu">The noise of one light: the median over the lights of the noise
/// against the neighbours on the reference plane, in raw ADU of the darks; above 0.</param>
/// <param name="Lights">How many lights gave the noise, at least 1; the sky's level is taken over
/// those of them that have one, which for a real light is all of them.</param>
/// <param name="MasterNoiseAdu">The dark master's per-pixel noise, in raw ADU of the darks; 0
/// when unmeasured.</param>
internal sealed record StackNoise(double SkyAdu, double LightNoiseAdu, int Lights, double MasterNoiseAdu)
{
    /// <summary>
    /// True when the lights are at other settings than the darks: more than half of those that
    /// gave the figures are (<see cref="LightFigures.OtherSettings"/>), so the medians are those
    /// of lights brought from another ISO or exposure, and the report says so. Every light's
    /// figures are brought to the darks' settings, also one a hair off their exposure and a stray
    /// frame among lights at the darks' settings; those change no median worth a word.
    /// </summary>
    internal bool Scaled { get; init; }

    /// <summary>The lights' share of the mean stack's per-pixel noise, the noise of one light / sqrt(N).</summary>
    internal double LightsShareAdu => LightNoiseAdu / Math.Sqrt(Lights);

    /// <summary>
    /// The per-pixel noise of the mean of the calibrated lights: the lights' share and the master's
    /// noise in quadrature.
    /// </summary>
    internal double MeanStackAdu => Math.Sqrt(LightsShareAdu * LightsShareAdu + MasterNoiseAdu * MasterNoiseAdu);

    /// <summary>The per-pixel noise of the median of the calibrated lights.</summary>
    internal double MedianStackAdu => Math.Sqrt(Math.Pow(Th.MedianNoiseFactor * LightsShareAdu, 2) + MasterNoiseAdu * MasterNoiseAdu);

    /// <summary>
    /// The figures of a session's lights on the reference plane, with the dark master's noise (0
    /// when unmeasured); null without lights or without a light that gives a noise.
    /// </summary>
    /// <param name="lights">The lights' analysis; null when the session has no lights.</param>
    /// <param name="darks">The darks' figures, for the lights' settings against theirs; not
    /// null.</param>
    /// <param name="referencePlane">The CFA position (0..3) the figures are read on.</param>
    /// <param name="masterNoiseAdu">The dark master's per-pixel noise in raw ADU; NaN counts as
    /// 0.</param>
    /// <returns>The stack's figures, or null.</returns>
    internal static StackNoise? Of(LightsAnalysis? lights, DarkSeriesAnalysis darks, int referencePlane, double masterNoiseAdu)
    {
        ArgumentNullException.ThrowIfNull(darks);
        if (lights is null)
        {
            return null;
        }

        // the noise of one light and the lights that give it are check 9's, from the one function
        // and by the one expression (DarkVerdictAnalyzer.EnoughOf), so a report holds one figure
        (double noiseEq, int count) = LightsAnalyzer.NoiseOnPlane(lights.Frames, darks, referencePlane);
        if (count == 0)
        {
            return null;
        }

        List<double> sky = [];
        int other = 0;
        foreach (LightFigures f in lights.Frames)
        {
            if (LightsAnalyzer.GivesNoise(f, referencePlane))
            {
                other += f.OtherSettings ? 1 : 0;
                if (referencePlane < f.SkyMedian.Count && !double.IsNaN(f.SkyMedian[referencePlane]))
                {
                    // each light's ADU at the darks' settings (R-024): the master's noise is in the
                    // darks' ADU, and the two add in one unit
                    sky.Add(f.SkyMedian[referencePlane] * f.ToDarks);
                }
            }
        }

        double skyAdu = sky.Count == 0 ? double.NaN : Planes.Median(sky);
        return new StackNoise(skyAdu, noiseEq * darks.Norm, count, double.IsNaN(masterNoiseAdu) ? 0 : masterNoiseAdu) { Scaled = 2 * other > count };
    }
}
