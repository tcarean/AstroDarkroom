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
/// One decoded frame of a stack: its metadata and its mosaic as 16-bit values, or why it has none:
/// an error, or skipped by the frame cap (not an error).
/// </summary>
/// <param name="Info">The frame's metadata.</param>
/// <param name="Pixels">The mosaic, row-major, in ADU on the stack's scale; null when the frame
/// failed or was skipped.</param>
/// <param name="Error">Why the frame has no mosaic, in the run's language, for the report; null
/// when it decoded.</param>
/// <param name="Skipped">True when the frame cap left the frame out; its
/// <paramref name="Error"/> then says so.</param>
internal sealed record StackFrame(FrameInfo Info, ushort[]? Pixels, string? Error, bool Skipped = false);

/// <summary>
/// The black level a group read before (the biases) established for a FITS, with the size of the
/// frames it was read on: a stack takes it only when its own frames have that size, since biases
/// of another size are left out of every figure (R-041).
/// </summary>
/// <param name="Black">The black level, in ADU.</param>
/// <param name="Width">The width of the frames it was read on, in pixels.</param>
/// <param name="Height">The height of the frames it was read on, in pixels.</param>
internal sealed record FitsBlack(double Black, int Width, int Height);

/// <summary>
/// How the values of a FITS with decimals were read into ADU (R-020, ADR 0066), which the scale
/// section says in words (R-080).
/// </summary>
internal enum FloatScale
{
    /// <summary>No float file: a raw, or a FITS of whole numbers, read as it is.</summary>
    None,

    /// <summary>A float FITS on 0 .. 1, multiplied by 65535.</summary>
    Unit,

    /// <summary>A float FITS already in ADU, kept as it is, with 65535 taken as its white.</summary>
    Adu,
}

/// <summary>
/// A group of frames decoded into memory as 16-bit mosaics (24 MP = 48 MB each; ADR 0007),
/// with the settings, the geometry and the scale they share: every frame must have the setting
/// most of the group's frames have (the dominant one, which check 1 names) and the size, the
/// black and the white of the first decoded frame that has it (<see cref="SameScale"/>), or it is
/// listed with an error and left out. The scale is the file's
/// (libraw's exact black and white for a raw; BITPIX's range for an integer FITS; a float
/// FITS on 0..1 is brought to 0..65535). A FITS carries no black level, and a FITS Siril
/// converted from a raw keeps the camera's pedestal (150 on the D3300), so for a FITS the
/// black is the median of the first decoded frame's reference plane: on a dark that is the
/// pedestal to within the dark current (ADR 0007). The normalisation factor turns ADU into
/// ADU equivalent at ISO 400 and 120 s (ADR 0004): 1 when the files do not say ISO or exposure.
/// </summary>
internal sealed class FrameStack
{
    /// <summary>
    /// The diagnostic log: each frame decoded with its time and the process's working set, each
    /// frame left out or failed with its exception, and the stack as it came out (R-101, ADR 0025).
    /// The figures stay pure: nothing else in this file writes to the log.
    /// </summary>
    private static readonly Logger Log = LogManager.GetLogger(nameof(FrameStack));

    internal IReadOnlyList<StackFrame> Frames { get; }
    internal int Width { get; }
    internal int Height { get; }
    internal double Black { get; }
    internal double White { get; }
    internal CfaPattern? Cfa { get; }
    internal string ScaleSource { get; }
    internal double Norm { get; }

    /// <summary>
    /// The settings the normalisation was read with (R-076); the lights and the partner take the
    /// same.
    /// </summary>
    internal Normalisation Normalisation { get; }

    /// <summary>
    /// True when the files carry no black level of their own (a FITS), so the stack's black is an
    /// estimate or a value handed in.
    /// </summary>
    internal bool BlackEstimated { get; }

    /// <summary>
    /// How the frame that set the stack's scale was read when it is a FITS with decimals;
    /// <see cref="FloatScale.None"/> for whole numbers and for a stack with no frame.
    /// </summary>
    internal FloatScale FloatScale { get; }

    /// <summary>
    /// A stack with its frames, geometry and scale, as <see cref="Load"/> found them.
    /// </summary>
    /// <param name="frames">Every file of the group, in file order, decoded or not.</param>
    /// <param name="w">The mosaic's width, in pixels; 0 when nothing decoded.</param>
    /// <param name="h">The mosaic's height, in pixels; 0 when nothing decoded.</param>
    /// <param name="black">The black level, in ADU; NaN while a FITS's black is not yet
    /// set.</param>
    /// <param name="white">The white level, in ADU.</param>
    /// <param name="cfa">The colour order; null when the file does not say it.</param>
    /// <param name="scaleSource">Where the black and the white come from, in the run's language,
    /// for the report.</param>
    /// <param name="norm">The first decoded frame's normalisation factor, above 0.</param>
    /// <param name="normalisation">The settings the factor was read with.</param>
    /// <param name="blackEstimated">True when the black is an estimate or a value handed in
    /// (a FITS).</param>
    /// <param name="floatScale">How the frame that set the scale was read when it is a FITS with
    /// decimals.</param>
    private FrameStack(IReadOnlyList<StackFrame> frames, int w, int h, double black, double white, CfaPattern? cfa, string scaleSource, double norm, Normalisation normalisation, bool blackEstimated = false, FloatScale floatScale = FloatScale.None)
    {
        FloatScale = floatScale;
        Frames = frames;
        Width = w;
        Height = h;
        Black = black;
        White = white;
        Cfa = cfa;
        ScaleSource = scaleSource;
        Norm = norm;
        Normalisation = normalisation;
        BlackEstimated = blackEstimated;
    }

    /// <summary>The frames that decoded, in file order.</summary>
    internal IReadOnlyList<StackFrame> Decoded => Frames.Where(f => f.Pixels is not null).ToList();

    /// <summary>
    /// The name of CFA position p (R, G1, G2, B) from the file's colour order, or
    /// <see cref="PositionName"/> when the file gives none.
    /// </summary>
    /// <param name="p">The CFA position, 0..3.</param>
    /// <returns>The position's name, for the report and the CSVs' column names.</returns>
    internal string PlaneName(int p) => Cfa is null ? PositionName(p) : Mosaic.Label(Cfa, p);

    /// <summary>What the name of a position without a colour starts with.</summary>
    private const string PositionPrefix = "P";

    /// <summary>
    /// The name of a position of the 2 x 2 square when the file does not say which colour it is
    /// (a mono camera's FITS, another capture program's): <c>P1</c> to <c>P4</c>, top-left,
    /// top-right, bottom-left, bottom-right (R-020, ADR 0080). The copied reader's own name for
    /// it, <c>CFA[row,col]</c>, holds a comma, which broke the CSVs' headers, and reached the
    /// texts.
    /// </summary>
    /// <param name="p">The position, 0..3, as <see cref="Mosaic.PositionOf"/> numbers it.</param>
    /// <returns>The name, the same in both languages.</returns>
    internal static string PositionName(int p) => PositionPrefix + (p + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// Whether a plane's name is a position's (<see cref="PositionName"/>) and not a colour's:
    /// the frames did not say their colour order.
    /// </summary>
    /// <param name="name">The plane's name; not null.</param>
    /// <returns>True for <c>P1</c> to <c>P4</c>.</returns>
    internal static bool IsPositionName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return name.Length == 2 && name.StartsWith(PositionPrefix, StringComparison.Ordinal) && name[1] is >= '1' and <= '4';
    }

    /// <summary>
    /// The position named G1 when the colour order is known, else position 1 (the second of the
    /// first row).
    /// </summary>
    internal int ReferencePlane
    {
        get
        {
            for (int p = 0; p < 4; p++)
            {
                if (PlaneName(p) == "G1")
                {
                    return p;
                }
            }

            return 1;
        }
    }

    /// <summary>
    /// Decodes the files, <paramref name="threads"/> at a time, with the decoder's double raster
    /// converted to 16-bit as soon as it lands (a 24 MP raster of doubles is 194 MB,
    /// <paramref name="threads"/> of them in flight at most). The metadata of every file is read
    /// first and gives the group's dominant setting (<see cref="Reference"/>); the first file in
    /// order that decodes with that setting sets the geometry and the scale, the others must match
    /// both (a frame of another size, or of another black or white, is left out with its error),
    /// and a frame at another setting is left out wherever it stands. Above <paramref name="maxFrames"/> frames
    /// exactly that many files are decoded, from the first to the last at even distances
    /// (<see cref="Chosen"/>), so the memory stays bounded; the others are listed as skipped.
    /// <paramref name="fitsBlack"/> is the black level to use for a FITS, when a group
    /// read before (the biases) already established it on frames of this stack's size; null, or a
    /// black read on another size, estimates it from the first frame.
    /// <paramref name="normalisation"/> is the settings the ADU-eq factor is read with
    /// (<see cref="Normalisation.Default"/> when null).
    /// </summary>
    /// <param name="paths">The group's files, in order; not null.</param>
    /// <param name="threads">How many files are decoded at once; below 1 counts as 1.</param>
    /// <param name="maxFrames">The frame cap, at least 1: above it exactly that many files are
    /// decoded (R-027, ADR 0057).</param>
    /// <param name="progress">Told (done, total) after each file; null for none.</param>
    /// <param name="fitsBlack">The black level for a FITS with the size it was read on; null to
    /// estimate it. Taken only by a stack of that size.</param>
    /// <param name="normalisation">The normalisation settings; null for the defaults.</param>
    /// <param name="cancel">Stops the decoding before the next file, the files tried one at a time
    /// at the start included (R-128); the cancellation is thrown, not recorded as a frame's error,
    /// and no stack is returned once it was asked.</param>
    /// <returns>The stack: every file listed, the decoded ones with their mosaic; a stack of
    /// size 0 when no file decoded.</returns>
    internal static FrameStack Load(IReadOnlyList<string> paths, int threads, int maxFrames, IProgress<(int Done, int Total)>? progress = null, FitsBlack? fitsBlack = null, Normalisation? normalisation = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(paths);
        Stopwatch total = Stopwatch.StartNew();
        Normalisation nz = normalisation ?? Normalisation.Default;
        int n = paths.Count;
        bool[] chosen = Chosen(n, maxFrames);
        StackFrame[] frames = new StackFrame[n];
        (int W, int H, double Black, double White, CfaPattern? Cfa, string Source, double Norm, FloatScale Float)? geometry = null;

        // The setting the group's frames must have is the one most of them have, read from every
        // file's metadata before a pixel is decoded, the files the cap skips included: the one
        // check 1 names (R-007, ADR 0062). The first file's own would let a stray test frame listed
        // first leave the whole series out.
        FrameInfo[] infos = new FrameInfo[n];
        for (int i = 0; i < n; i++)
        {
            cancel.ThrowIfCancellationRequested();
            infos[i] = FrameInfo.Read(i + 1, paths[i]);
        }

        FrameInfo? settings = Reference(infos);
        object gate = new();
        int done = 0;
        ParallelOptions po = new() { MaxDegreeOfParallelism = Math.Max(1, threads), CancellationToken = cancel };

        // One file at a time until one sets the geometry, so the geometry does not depend on the
        // thread timing; then the rest in parallel.
        void Decode(int i)
        {
            string path = paths[i];
            if (!chosen[i])
            {
                frames[i] = new StackFrame(infos[i], null, SkippedReason(maxFrames), Skipped: true);
                progress?.Report((Interlocked.Increment(ref done), n));
                return;
            }

            Stopwatch one = Stopwatch.StartNew();
            try
            {
                LoadedFrame f = ImageLoader.Load(path);
                FrameInfo info = FrameInfo.From(i + 1, path, f);
                (ushort[] px, double black, double white, string source, FloatScale floats) = ToUshort(f);
                // The frame's settings as the metadata read gave them, the reading the group's
                // setting came from and check 1 judged, so like is compared with like (the two
                // readers of a FITS header can part on an odd card); the decoder's when that
                // read failed.
                FrameInfo own = infos[i].Error is null ? infos[i] : info;
                bool sameSettings;
                FrameInfo against;
                lock (gate)
                {
                    // no file's metadata could be read: the first decoded frame's settings decide
                    settings ??= own;
                    against = settings;
                    sameSettings = SameSettings(own, against);
                    if (sameSettings)
                    {
                        // a frame at another setting sets nothing: neither the size nor the scale
                        geometry ??= (f.Image.W, f.Image.H, black, white, f.Cfa, source, nz.NormOf(info), floats);
                    }
                }

                // the stack's size and scale, or the frame's own for a frame left out for its settings
                int fw = f.Image.W, fh = f.Image.H;
                (int w, int h, double stackBlack, double stackWhite) = sameSettings ? (geometry!.Value.W, geometry.Value.H, geometry.Value.Black, geometry.Value.White) : (fw, fh, black, white);

                // why the frame is left out, the first reason that holds: its settings, its size,
                // then its black and white (R-020, ADR 0066)
                LeftOut why = !sameSettings ? LeftOut.Settings
                    : fw != w || fh != h ? LeftOut.Size
                    : !SameScale(black, white, stackBlack, stackWhite) ? LeftOut.Scale
                    : LeftOut.None;
                frames[i] = why switch
                {
                    LeftOut.Settings => new StackFrame(info, null, T($"other settings than most frames: ISO {Fmt(own.Iso)}, {Fmt(own.ExposureSeconds)} s", $"alte setari decat majoritatea cadrelor: ISO {Fmt(own.Iso)}, {Fmt(own.ExposureSeconds)} s")),
                    LeftOut.Size => new StackFrame(info, null, T($"different size: {fw} x {fh} instead of {w} x {h}", $"dimensiune diferita: {fw} x {fh} fata de {w} x {h}")),
                    LeftOut.Scale => new StackFrame(info, null, ScaleError(black, white, stackBlack, stackWhite)),
                    _ => new StackFrame(info, px, null),
                };
                f = null!;

                // The decoder's raster (194 MB of doubles at 24 MP) is garbage now, but on a
                // machine with memory to spare the collector lets such rasters pile up for
                // gigabytes before it runs: measured at 14 GB of working set for 50 frames
                // (ADR 0007). One collection per decoded frame costs milliseconds against a
                // second of decoding and keeps the peak at the frames kept plus those in flight.
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: false);
                LogDecoded(i + 1, n, frames[i], why, against, fw, fh, w, h, black, white, stackBlack, stackWhite, nz, one.ElapsedMilliseconds);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                long ms = one.ElapsedMilliseconds;
                FrameInfo info = FrameInfo.Read(i + 1, path, out Exception? metadata);
                LogFailed(Log, i + 1, n, path, ms, e, info, metadata);
                frames[i] = new StackFrame(info, null, e.Message);
            }

            progress?.Report((Interlocked.Increment(ref done), n));
        }

        // One file at a time until one decodes with the group's setting and sets the geometry (the
        // first file may be corrupt, or a stray frame at another setting); the rest in parallel.
        int next = 0;
        while (next < n && geometry is null)
        {
            // one file at a time is still under the stop (R-128): files that cannot be read, or
            // stray ones at another setting, may fill this loop to its end
            cancel.ThrowIfCancellationRequested();
            Decode(next++);
        }

        Parallel.For(next, n, po, Decode);

        // A group asked to stop gives no stack: the loop above may have tried the last file as
        // the stop came, and the parallel loop, left with nothing, does not look.
        cancel.ThrowIfCancellationRequested();

        if (geometry is null)
        {
            Log.Warn("stack of " + LogText.Int(n) + " files: none decoded; " + Counts(frames) + " in " + LogText.Ms(total.ElapsedMilliseconds));
            return new FrameStack(frames, 0, 0, 0, 0, null, T("no frame decoded", "niciun cadru decodat"), 1, nz);
        }

        (int gw, int gh, double gb, double gwhite, CfaPattern? gcfa, string gsource, double gnorm, FloatScale gfloat) = geometry.Value;
        FrameStack stack = new(frames, gw, gh, gb, gwhite, gcfa, gsource, gnorm, nz, floatScale: gfloat);

        // A black read on frames of another size is not this stack's: such biases are left out of
        // every figure, the black included (R-041).
        FitsBlack? known = fitsBlack is not null && fitsBlack.Width == gw && fitsBlack.Height == gh ? fitsBlack : null;
        if (double.IsNaN(gb))
        {
            if (known is not null)
            {
                stack = new FrameStack(frames, gw, gh, known.Black, gwhite, gcfa, gsource + T(", the black taken from the biases", ", negrul luat din bias-uri"), gnorm, nz, blackEstimated: true, floatScale: gfloat);
            }
            else
            {
                // no black level in the file: the median of the first decoded frame's reference
                // plane
                StackFrame first = frames.First(f => f.Pixels is not null);
                double black = Planes.Median(Planes.Extract(first.Pixels!, gw, gh, stack.ReferencePlane));
                stack = new FrameStack(frames, gw, gh, black, gwhite, gcfa, gsource + T($", the black taken from the average value of frame {first.Info.Index}", $", negrul luat din valoarea medie a cadrului {first.Info.Index}"), gnorm, nz, blackEstimated: true, floatScale: gfloat);
            }
        }

        // The scale's origin in the log's own words: the report's source is in the run's language.
        string blackFrom = !double.IsNaN(gb) ? "the file's"
            : known is not null ? "the biases'"
            : "the median of frame " + LogText.Int(frames.First(f => f.Pixels is not null).Info.Index);
        Log.Info("stack of " + LogText.Int(n) + " files: " + Counts(frames) + "; " + LogText.Int(gw) + "x" + LogText.Int(gh)
            + " black=" + LogText.Num(stack.Black) + " (" + blackFrom + ") white=" + LogText.Num(gwhite) + (double.IsNaN(gb) ? " (from BITPIX)" : " (the file's)")
            + " cfa=" + (gcfa?.Letters ?? "none") + " norm=" + LogText.Num(gnorm) + " in " + LogText.Ms(total.ElapsedMilliseconds));
        return stack;
    }

    /// <summary>Why the decoding loop left a decoded frame out of its stack.</summary>
    private enum LeftOut
    {
        /// <summary>The frame is kept.</summary>
        None,

        /// <summary>Another ISO or exposure than the group's dominant setting.</summary>
        Settings,

        /// <summary>Another size than the stack's.</summary>
        Size,

        /// <summary>Another black or white than the stack's.</summary>
        Scale,
    }

    /// <summary>
    /// Writes a frame the decoding loop kept or left out: at Debug, a decoded frame's size, scale,
    /// normalisation, time and the process's working set after the collection that follows it (the
    /// figure ADR 0007's memory trap needed); at Warn, a frame left out for its settings, its size
    /// or its black and white, in the log's words, the row keeping the report's.
    /// </summary>
    /// <param name="index">The frame's 1-based position in its group.</param>
    /// <param name="count">The group's number of files.</param>
    /// <param name="frame">The frame as the stack keeps it; not null.</param>
    /// <param name="why">Why the frame was left out, or that it was kept.</param>
    /// <param name="settings">The frame whose settings the group's frames must have; not null.</param>
    /// <param name="fw">The frame's width, in pixels.</param>
    /// <param name="fh">The frame's height, in pixels.</param>
    /// <param name="w">The stack's width, in pixels; the frame's own for a frame left out for its settings.</param>
    /// <param name="h">The stack's height, in pixels; the frame's own for a frame left out for its settings.</param>
    /// <param name="black">The file's black level, in ADU; NaN for a FITS, which carries none.</param>
    /// <param name="white">The white level the frame was read with, in ADU.</param>
    /// <param name="stackBlack">The black of the frame that set the stack's scale, in ADU; NaN for
    /// a FITS; the frame's own for a frame left out for its settings.</param>
    /// <param name="stackWhite">The white of that frame, in ADU; the frame's own for a frame left
    /// out for its settings.</param>
    /// <param name="nz">The normalisation settings.</param>
    /// <param name="ms">The milliseconds the frame took, its read, conversion and collection.</param>
    private static void LogDecoded(int index, int count, StackFrame frame, LeftOut why, FrameInfo settings, int fw, int fh, int w, int h, double black, double white, double stackBlack, double stackWhite, Normalisation nz, long ms)
    {
        string what = "frame " + LogText.Int(index) + "/" + LogText.Int(count) + " " + frame.Info.Path;
        if (why == LeftOut.Size)
        {
            Log.Warn(what + " left out: " + LogText.Int(fw) + "x" + LogText.Int(fh) + " instead of " + LogText.Int(w) + "x" + LogText.Int(h) + "; its row says so");
        }
        else if (why == LeftOut.Settings)
        {
            Log.Warn(what + " left out: ISO " + LogText.Num(frame.Info.Iso) + " and " + LogText.Num(frame.Info.ExposureSeconds) + " s, most frames ISO "
                + LogText.Num(settings.Iso) + " and " + LogText.Num(settings.ExposureSeconds) + " s; its row says so");
        }
        else if (why == LeftOut.Scale)
        {
            Log.Warn(what + " left out: black=" + LogText.Num(double.IsNaN(black) ? null : black) + " white=" + LogText.Num(white) + ", the stack's black="
                + LogText.Num(double.IsNaN(stackBlack) ? null : stackBlack) + " white=" + LogText.Num(stackWhite) + "; its row says so");
        }
        else if (Log.IsDebugEnabled)
        {
            Log.Debug("decoded " + what + ": " + LogText.Int(fw) + "x" + LogText.Int(fh) + " black=" + LogText.Num(double.IsNaN(black) ? null : black)
                + " white=" + LogText.Num(white) + " norm=" + LogText.Num(nz.NormOf(frame.Info)) + " in " + LogText.Ms(ms) + "; working set " + LogText.WorkingSet());
        }
    }

    /// <summary>
    /// Writes a frame a decoding loop could not decode, at Warn with the decode's exception, in one
    /// line that also says whether its metadata could then be read; the metadata read's exception
    /// follows on a line of its own when it is another error than the decode's (another type or
    /// message), so each exception is written once with its stack (R-101; LightsCheck's
    /// LogFailedFrame). Both loops call it, the darks' here and the lights'.
    /// </summary>
    /// <param name="log">The loop's logger; not null.</param>
    /// <param name="index">The frame's 1-based position in its group.</param>
    /// <param name="count">The group's number of files.</param>
    /// <param name="path">The frame's file.</param>
    /// <param name="ms">The milliseconds the decode ran before it failed.</param>
    /// <param name="decoding">The decode's exception; not null.</param>
    /// <param name="info">The metadata read after it; not null.</param>
    /// <param name="metadata">The metadata read's exception, or null when the metadata was read.</param>
    internal static void LogFailed(Logger log, int index, int count, string path, long ms, Exception decoding, FrameInfo info, Exception? metadata)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(decoding);
        ArgumentNullException.ThrowIfNull(info);
        string frame = "frame " + LogText.Int(index) + "/" + LogText.Int(count) + " " + path;
        bool another = metadata is not null && (metadata.GetType() != decoding.GetType() || metadata.Message != decoding.Message);
        string outcome = metadata is null ? info.Error is null ? "was read" : "says it is no FITS file"
            : another ? "could not be read either, with another error, on its own line"
            : "could not be read either, with the same error";
        log.Warn(decoding, frame + " could not be decoded after " + LogText.Ms(ms) + "; its metadata " + outcome + "; its row carries the error");
        if (another)
        {
            log.Warn(metadata, frame + ": its metadata could not be read");
        }
    }

    /// <summary>A stack's frames counted: <c>28 decoded, 1 failed, 1 skipped</c>; a frame left out for its size, its settings or its scale counts as failed.</summary>
    /// <param name="frames">The frames.</param>
    /// <returns>The text.</returns>
    private static string Counts(IReadOnlyList<StackFrame> frames) =>
        LogText.Int(frames.Count(f => f.Pixels is not null)) + " decoded, "
        + LogText.Int(frames.Count(f => f.Pixels is null && !f.Skipped)) + " failed, "
        + LogText.Int(frames.Count(f => f.Skipped)) + " skipped";

    /// <summary>
    /// One file decoded on its own, for a group that is never stacked (the lights): the frame
    /// with its 16-bit mosaic, or with the error when its size is not <paramref name="w"/> x
    /// <paramref name="h"/>; the file's black (NaN for a FITS) and white. Throws what the
    /// readers throw.
    /// </summary>
    /// <param name="index">The frame's 1-based index in its group.</param>
    /// <param name="path">The file.</param>
    /// <param name="w">The width the frame must have, in pixels.</param>
    /// <param name="h">The height the frame must have, in pixels.</param>
    /// <returns>The frame, the file's black level in ADU (NaN for a FITS) and its white
    /// level.</returns>
    internal static (StackFrame Frame, double Black, double White) DecodeOne(int index, string path, int w, int h)
    {
        LoadedFrame f = ImageLoader.Load(path);
        FrameInfo info = FrameInfo.From(index, path, f);
        (ushort[] px, double black, double white, _, _) = ToUshort(f);
        if (f.Image.W == w && f.Image.H == h)
        {
            return (new StackFrame(info, px, null), black, white);
        }

        Log.Warn("frame " + LogText.Int(index) + " " + path + " left out: " + LogText.Int(f.Image.W) + "x" + LogText.Int(f.Image.H)
            + " instead of " + LogText.Int(w) + "x" + LogText.Int(h) + "; its row says so");
        return (new StackFrame(info, null, T($"different size: {f.Image.W} x {f.Image.H} instead of {w} x {h}", $"dimensiune diferita: {f.Image.W} x {f.Image.H} fata de {w} x {h}")), black, white);
    }

    /// <summary>
    /// The frame whose settings a group's frames must have: the first readable frame of the
    /// group's dominant setting, the one check 1 names (<see cref="MatchAnalyzer.Settings"/>: the
    /// largest cluster by ISO and exposure within the tolerance, the first one on a tie).
    /// </summary>
    /// <param name="infos">The metadata of every file of the group, in order; not null.</param>
    /// <returns>That frame's metadata; null when the group is empty or no file's metadata could be
    /// read.</returns>
    internal static FrameInfo? Reference(IReadOnlyList<FrameInfo> infos)
    {
        ArgumentNullException.ThrowIfNull(infos);
        GroupSettings? dominant = MatchAnalyzer.Settings(infos);
        return dominant is null || dominant.Readable == 0
            ? null
            : infos.FirstOrDefault(f => f.Error is null && f.Iso == dominant.Iso && f.ExposureSeconds == dominant.ExposureSeconds);
    }

    /// <summary>A setting for an error message: up to three decimals, invariant culture.</summary>
    /// <param name="v">The value; null when unknown.</param>
    /// <returns>The value as text, or "?" when null.</returns>
    private static string Fmt(double? v) => v is double d ? d.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) : "?";

    /// <summary>
    /// The same ISO (when both say it) and an exposure within <see cref="Th.ExposureTolerance"/> of
    /// the other frame's (when both say it): each setting on its own, so ISO 800 at 60 s is not ISO
    /// 400 at 120 s.
    /// </summary>
    /// <param name="a">The frame to compare; not null.</param>
    /// <param name="first">The frame it is compared with: the one that carries a group's setting,
    /// or another set's first stacked frame; not null.</param>
    /// <returns>True when neither setting known on both sides differs.</returns>
    internal static bool SameSettings(FrameInfo a, FrameInfo first)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(first);
        bool sameIso = a.Iso is not double ia || first.Iso is not double ib || ia == ib;
        bool sameExposure = a.ExposureSeconds is not double ea || first.ExposureSeconds is not double eb || MatchAnalyzer.SameExposure(ea, eb);
        return sameIso && sameExposure;
    }

    /// <summary>
    /// Whether a frame's black and white are the stack's (R-020, ADR 0066): the white, and the
    /// black when both have one, within <see cref="Th.ScaleTolerance"/> of the stack's white. A
    /// black the camera measures in each frame moves by a few ADU and stays the same scale; files
    /// of another bit depth do not.
    /// </summary>
    /// <param name="black">The frame's black level, in ADU; NaN when its file carries none (a
    /// FITS).</param>
    /// <param name="white">The frame's white level, in ADU.</param>
    /// <param name="stackBlack">The black of the frame that set the stack's scale, in ADU; NaN
    /// when its file carries none.</param>
    /// <param name="stackWhite">The white of that frame, in ADU, above 0.</param>
    /// <returns>True when the frame can be measured on the stack's scale.</returns>
    internal static bool SameScale(double black, double white, double stackBlack, double stackWhite)
    {
        double limit = Th.ScaleTolerance * stackWhite;
        bool sameWhite = Math.Abs(white - stackWhite) <= limit;
        // a black only one side gives cannot be compared: the white decides alone
        bool sameBlack = double.IsNaN(black) || double.IsNaN(stackBlack) || Math.Abs(black - stackBlack) <= limit;
        return sameWhite && sameBlack;
    }

    /// <summary>
    /// The error of a frame left out for its scale (R-020): its black and white against the
    /// stack's, or the two whites alone when the files carry no black (a FITS).
    /// </summary>
    /// <param name="black">The frame's black level, in ADU; NaN when its file carries none.</param>
    /// <param name="white">The frame's white level, in ADU.</param>
    /// <param name="stackBlack">The stack's black level as its first frame's file gave it, in ADU;
    /// NaN when that file carries none.</param>
    /// <param name="stackWhite">The stack's white level, in ADU.</param>
    /// <returns>The error, in the run's language, for the frame's row.</returns>
    internal static string ScaleError(double black, double white, double stackBlack, double stackWhite) =>
        double.IsNaN(black) || double.IsNaN(stackBlack)
            ? T($"different white: {Fmt(white)} instead of {Fmt(stackWhite)}", $"alb diferit: {Fmt(white)} fata de {Fmt(stackWhite)}")
            : T(
                $"different black and white: {Fmt(black)} and {Fmt(white)} instead of {Fmt(stackBlack)} and {Fmt(stackWhite)}",
                $"negru si alb diferite: {Fmt(black)} si {Fmt(white)} fata de {Fmt(stackBlack)} si {Fmt(stackWhite)}");

    /// <summary>
    /// Which files of a group are decoded under the frame cap (R-027, ADR 0057): all of them up to
    /// the cap; above it exactly <paramref name="maxFrames"/>, the first, the last and those at
    /// even distances between them, file `round(j x (count - 1) / (maxFrames - 1))` for j = 0 ..
    /// maxFrames - 1 (distinct, the distance being over 1), or the first alone for a cap of 1.
    /// </summary>
    /// <param name="count">How many files the group has, 0 or more.</param>
    /// <param name="maxFrames">The cap; below 1 counts as 1.</param>
    /// <returns>One flag per file, in order: true for a file to decode.</returns>
    internal static bool[] Chosen(int count, int maxFrames)
    {
        bool[] chosen = new bool[count];
        int cap = Math.Max(1, maxFrames);
        if (count <= cap)
        {
            Array.Fill(chosen, true);
            return chosen;
        }

        if (cap == 1)
        {
            chosen[0] = true;
            return chosen;
        }

        for (int j = 0; j < cap; j++)
        {
            chosen[(int)Math.Round(j * (double)(count - 1) / (cap - 1), MidpointRounding.AwayFromZero)] = true;
        }

        return chosen;
    }

    /// <summary>
    /// The reason a frame the cap skipped gives, the same for the darks and the biases: only
    /// <paramref name="maxFrames"/> files are read when there are more.
    /// </summary>
    /// <param name="maxFrames">The cap, at least 1.</param>
    /// <returns>The reason, in the run's language.</returns>
    internal static string SkippedReason(int maxFrames) => maxFrames == 1
        ? T("skipped (over 1 frame only the first is read)", "sarit (peste 1 cadru se citeste doar primul)")
        : T($"skipped (over {maxFrames} frames only {maxFrames} are read, evenly spread)", $"sarit (peste {RoCount(maxFrames)}cadre se citesc doar {maxFrames}, raspandite egal)");

    /// <summary>
    /// ": file: error; file: error" for the first three frames that failed (not the skipped ones),
    /// or "" when none did.
    /// </summary>
    /// <param name="stack">The stack; not null.</param>
    /// <returns>The errors, with a leading ": ", or an empty string.</returns>
    internal static string FirstErrors(FrameStack stack)
    {
        ArgumentNullException.ThrowIfNull(stack);
        string[] errors = stack.Frames.Where(f => f.Error is not null && !f.Skipped).Take(3).Select(f => f.Info.FileName + ": " + f.Error).ToArray();
        return errors.Length == 0 ? "" : ": " + string.Join("; ", errors);
    }

    /// <summary>
    /// ISO / 400 times exposure / 120 s with the default settings, or 1 when either is unknown
    /// (ADR 0004); <see cref="Normalisation.NormOf"/> takes the settings.
    /// </summary>
    /// <param name="info">The frame's metadata; not null.</param>
    /// <returns>The factor, above 0.</returns>
    internal static double NormOf(FrameInfo info) => Normalisation.Default.NormOf(info);

    /// <summary>
    /// The raw reader's label of where the scale came from, in the run's words: the copied
    /// reader's "libraw (exact)" reads as values read exactly from the raw; any other label stands
    /// as it is.
    /// </summary>
    /// <param name="source">The reader's label; not null.</param>
    /// <returns>The words for the header line of the report.</returns>
    private static string RawSource(string source) =>
        source == "libraw (exact)" ? T("read exactly from the raw", "citite exact din raw") : source;

    /// <summary>
    /// A decoded frame's raster as 16-bit values, rounded and clamped to 0..65535, with its
    /// scale: the file's black and white, or for a FITS a NaN black and the white BITPIX
    /// allows; a float FITS on 0..1 is multiplied by 65535, one already in ADU is kept, both
    /// with 65535 as the white. A float frame is in ADU when more than
    /// <see cref="Th.FloatAduMinShare"/> of its values are over 1 (ADR 0066).
    /// </summary>
    /// <param name="f">The decoded frame.</param>
    /// <returns>The mosaic, the black (NaN when the file has none), the white, the scale's source
    /// in the run's language, for the report, and which way a float FITS was read.</returns>
    private static (ushort[] Pixels, double Black, double White, string Source, FloatScale Float) ToUshort(LoadedFrame f)
    {
        FloatScale floats = FloatScale.None;
        Img img = f.Image;
        // NaN marks a missing black level; Load replaces it with the first frame's median
        double black = f.Scale?.Black ?? double.NaN;
        double white = f.Scale?.White ?? (f.Bitpix < 0 ? 1.0 : (1 << Math.Min(f.Bitpix, 16)) - 1);
        string source = f.Scale?.Source is string given ? RawSource(given) : f.Bitpix < 0
            ? T($"FITS of {-f.Bitpix} bits with decimals", $"FITS pe {-f.Bitpix} biti cu zecimale")
            : T($"FITS of {f.Bitpix} bits, the white deduced from the file", $"FITS pe {f.Bitpix} biti, albul dedus din fisier");
        double factor = 1;
        if (f.Scale is null && f.Bitpix < 0)
        {
            // a float frame: on 0..1 it is brought to the 16-bit range so the stack stays
            // integer; already in ADU it is kept, with 65535 as the presumed white. A frame in ADU
            // has nearly every value over 1; a frame on 0..1 at most a few, which clip at the
            // white. The largest value alone let one such value turn a whole frame to zeros
            // (R-020, ADR 0066).
            long over = 0;
            foreach (double v in img.D)
            {
                if (v > 1.0)
                {
                    over++;
                }
            }

            if (over <= Th.FloatAduMinShare * img.D.Length)
            {
                factor = 65535;
                white = 65535;
                floats = FloatScale.Unit;
                source += T(", scaled to 0 .. 65535", ", adus la 0 .. 65535");
            }
            else
            {
                white = 65535;
                floats = FloatScale.Adu;
                source += T(", values in ADU, the white assumed 65535", ", valori in ADU, albul presupus 65535");
            }
        }

        ushort[] px = new ushort[img.D.Length];
        for (int i = 0; i < px.Length; i++)
        {
            double v = Math.Round(img.D[i] * factor);
            px[i] = (ushort)Math.Clamp(v, 0, 65535);
        }

        return (px, black, white, source, floats);
    }
}
