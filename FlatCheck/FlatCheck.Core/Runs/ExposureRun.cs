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

// ExposureRun.cs - mode 4 end to end: a raw flat -> level + verdict + text.

using System;
using System.IO;
using NLog;

namespace FlatCheck
{
    /// <summary>
    /// Mode 4, <c>--expo</c>: is a raw flat exposed right; loads one frame, measures its
    /// level per CFA position and writes the report.
    /// </summary>
    internal static class ExposureRun
    {
        /// <summary>
        /// Img.Prepare is NOT called here, and that is all that sets this mode apart from the
        /// other three: it needs the raw CFA mosaic, at the original ADU scale. A 2x2
        /// block-mean would mix the four Bayer positions and erase exactly what is measured.
        ///
        /// No branching on the format: ImageLoader has already decided. A raw carries an
        /// exact scale, a FITS carries null and then the analyzer guesses it from the maximum -
        /// but the computation after that is the same, bit for bit.
        ///
        /// It produces no map: the mode measures a level, it has nothing to draw.
        ///
        /// <paramref name="withPreview"/>: also decodes the camera's preview, if the file has
        /// one. False by default, because only the window shows it: the console has nothing to
        /// do with it, and decoding costs tens to hundreds of milliseconds. Its bytes are in
        /// LoadedFrame anyway; here only the decoding is paid for.
        /// </summary>
        /// <param name="path">A raw or a FITS flat.</param>
        /// <param name="sat">The white level in ADU given with <c>--sat</c>, or null to take
        /// it from the file or guess it.</param>
        /// <param name="black">The black level in ADU given with <c>--black</c>, or null to
        /// take it from the file (0 when the file carries none).</param>
        /// <param name="sky">True for a sky flat (<c>--sky</c>), whose acceptable bands differ
        /// from a panel's.</param>
        /// <param name="report">Where the report's text is written.</param>
        /// <param name="withPreview">True to decode the camera's preview as well.</param>
        /// <param name="load">The frame loader; null for <see cref="ImageLoader.Load(string)"/>.
        /// A test hands in a fabricated frame where a real raw would be needed.</param>
        /// <returns>The exposure result, with the decoded preview when asked for; no
        /// map.</returns>
        /// <exception cref="InvalidOperationException">The file is a raw whose sensor is not a
        /// Bayer mosaic (<see cref="RefuseUnlessBayer"/>), or its scale is impossible
        /// (<see cref="ExposureAnalyzer.Analyze"/>).</exception>
        internal static RunOutcome<ExposureResult> Execute(
            string path, double? sat, double? black, bool sky, TextWriter report,
            bool withPreview = false, Func<string, LoadedFrame> load = null)
        {
            using RunClock clock = RunClock.Start(Log, "expo", path + " sat=" + LogText.Num(sat) + " black=" + LogText.Num(black)
                                                   + " sky=" + LogText.Yes(sky) + " preview=" + LogText.Yes(withPreview));
            LoadedFrame f = load != null ? load(path) : ImageLoader.Load(path);
            clock.Lap("load");
            RefuseUnlessBayer(f, path);
            PreviewImage preview = withPreview ? PreviewReader.Decode(f.Preview) : null;
            if (withPreview) clock.Lap("preview");
            var r = ExposureAnalyzer.Analyze(f.Image, sat, black, sky, f.Scale, f.Cfa, preview);
            clock.Lap("analyze");
            if (Log.IsDebugEnabled) Log.Debug("exposure of " + path + ": " + LogText.Exposure(r));
            ExposureReport.Write(r, path, report);
            clock.Lap("report");
            clock.Done("verdict=" + r.Verdict);
            return new RunOutcome<ExposureResult>(r, null);
        }

        /// <summary>
        /// Refuses a raw whose sensor is not a 2 x 2 Bayer mosaic, before anything is measured
        /// (R-042): the analyzer splits a frame by the parity of its rows and columns, and on
        /// an X-Trans mosaic the four parts hold the same mix of colours, which the sanity gate
        /// would report as a debayered file saved from Siril. A FITS and a Bayer raw pass.
        /// </summary>
        /// <param name="f">The frame as loaded.</param>
        /// <param name="path">The file it was read from; its name goes into the sentence.</param>
        /// <exception cref="InvalidOperationException">The frame's
        /// <see cref="LoadedFrame.RawMosaic"/> is not <see cref="RawMosaic.Bayer"/>; the message
        /// is <see cref="ExposureReport.NotBayer"/>.</exception>
        internal static void RefuseUnlessBayer(LoadedFrame f, string path)
        {
            if (f.RawMosaic == RawMosaic.Bayer) return;
            Log.Info("expo refused: " + path + " is not a Bayer mosaic (" + f.RawMosaic + ")");
            throw new InvalidOperationException(ExposureReport.NotBayer(Path.GetFileName(path), f.RawMosaic));
        }

        /// <summary>The diagnostic log: the run's lines and figures (R-110).</summary>
        static readonly Logger Log = LogManager.GetLogger(nameof(ExposureRun));
    }
}
