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

using NLog;
using static LightsCheck.Core.Ui;

namespace LightsCheck.Core;

/// <summary>
/// A Siril session folder as LightsCheck reads it (R-002, ADR 0004): the lights in
/// <c>lights/</c>, or in the folder itself when it holds frames directly, a stacked result
/// beside them left out by its header (ADR 0048); the biases in <c>biases/</c>, optional; the darks in <c>darks/</c>, optional and only counted, never read
/// (R-042). Nothing is ever written into it.
/// </summary>
internal sealed class SessionFolder
{
    internal const string LightsName = "lights";
    internal const string BiasesName = "biases";
    internal const string DarksName = "darks";

    internal string Root { get; }
    internal string LightsDir { get; }
    internal string? BiasesDir { get; }
    internal string? DarksDir { get; }
    internal IReadOnlyList<string> Lights { get; }
    internal IReadOnlyList<string> Biases { get; }

    /// <summary>
    /// Whether the lights are camera raws, read top-down, as against FITS files, read in the
    /// order Siril stores them; <see cref="FramesIn"/> never mixes the two (R-038, ADR 0023).
    /// </summary>
    internal bool LightsAreRaws => Lights.Count > 0 && RawReader.IsRawPath(Lights[0]);

    /// <summary>
    /// The frames of darks/, listed so the report can say whether Siril will subtract the sensor's
    /// pattern; none is ever read.
    /// </summary>
    internal IReadOnlyList<string> Darks { get; }

    /// <summary>Holds what <see cref="Open"/> found; only <see cref="Open"/> builds one.</summary>
    /// <param name="root">The session folder, as a full path.</param>
    /// <param name="lightsDir">
    /// The folder the lights were taken from: <c>lights/</c>, or the root.
    /// </param>
    /// <param name="biasesDir">
    /// The <c>biases/</c> folder; null when it is missing or holds no frame.
    /// </param>
    /// <param name="darksDir">
    /// The <c>darks/</c> folder; null when it is missing or holds no frame.
    /// </param>
    /// <param name="lights">The lights, full paths sorted by file name; never empty.</param>
    /// <param name="biases">
    /// The biases, full paths sorted by file name; empty when there are none.
    /// </param>
    /// <param name="darks">
    /// The darks, full paths sorted by file name; empty when there are none.
    /// </param>
    private SessionFolder(string root, string lightsDir, string? biasesDir, string? darksDir, IReadOnlyList<string> lights, IReadOnlyList<string> biases, IReadOnlyList<string> darks)
    {
        Root = root;
        LightsDir = lightsDir;
        BiasesDir = biasesDir;
        DarksDir = darksDir;
        Lights = lights;
        Biases = biases;
        Darks = darks;
    }

    /// <summary>
    /// Opens the folder. When <c>lights/</c> exists it is the lights folder, empty or not: a
    /// session root also holds the stacked results (<c>result.fit</c>), which must never pass
    /// for lights. Without <c>lights/</c> the folder itself must hold the frames, and a FITS
    /// among them whose header counts more than one stacked frame is left out
    /// (<see cref="StackedFrames"/>). A missing folder throws <see cref="DirectoryNotFoundException"/>, a folder without frames
    /// <see cref="InvalidOperationException"/>, both with the path in the message.
    /// </summary>
    /// <param name="path">
    /// The session folder, absolute or relative to the current directory; not blank.
    /// </param>
    /// <returns>The session's folders and frame lists.</returns>
    internal static SessionFolder Open(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        string root = Path.GetFullPath(path);
        if (!Directory.Exists(root))
        {
            throw new DirectoryNotFoundException(T($"cannot find the folder {root}", $"nu gasesc folderul {root}"));
        }

        string lightsDir = Path.Combine(root, LightsName);
        if (!Directory.Exists(lightsDir))
        {
            lightsDir = root;
        }

        IReadOnlyList<string> lights = FramesIn(lightsDir);
        if (lightsDir == root)
        {
            lights = WithoutStacks(lights);
        }

        if (lights.Count == 0)
        {
            throw new InvalidOperationException(
                T($"no frame in {lightsDir} (raw: ", $"niciun cadru in {lightsDir} (raw: ") + string.Join(", ", RawReader.RawExtensions)
                + "; FITS: .fit, .fits, .fts)");
        }

        string biasesDir = Path.Combine(root, BiasesName);
        IReadOnlyList<string> biases = Directory.Exists(biasesDir) ? FramesIn(biasesDir) : [];
        string darksDir = Path.Combine(root, DarksName);
        IReadOnlyList<string> darks = Directory.Exists(darksDir) ? FramesIn(darksDir) : [];
        SessionFolder session = new(root, lightsDir, biases.Count > 0 ? biasesDir : null, darks.Count > 0 ? darksDir : null, lights, biases, darks);
        Log.Info("session " + LogText.Session(session));
        return session;
    }

    /// <summary>
    /// The diagnostic log: the session as it was found (R-071); a refused folder writes nothing
    /// here, its exception is the caller's line.
    /// </summary>
    private static readonly Logger Log = LogManager.GetLogger(nameof(SessionFolder));

    /// <summary>
    /// The frames of a folder that holds its lights directly, without the stacked results that
    /// sit beside them when the lights are FITS files (R-002, ADR 0048); each file left out is
    /// named in the log. Raws are returned as they are: a stack is never a raw.
    /// </summary>
    /// <param name="frames">The folder's frames, as <see cref="FramesIn"/> lists them.</param>
    /// <returns>The same list without the FITS files that are stacks, in the same order.</returns>
    private static IReadOnlyList<string> WithoutStacks(IReadOnlyList<string> frames)
    {
        if (frames.Count == 0 || !FitsReader.IsFitsPath(frames[0]))
        {
            return frames;
        }

        List<string> lights = new(frames.Count);
        foreach (string frame in frames)
        {
            int stacked = StackedFrames(frame);
            if (stacked > 1)
            {
                Log.Info(frame + " left out of the lights: its header says it is a stack of " + LogText.Int(stacked) + " frames");
            }
            else
            {
                lights.Add(frame);
            }
        }

        return lights;
    }

    /// <summary>
    /// How many frames a FITS file says were stacked into it: the larger of <c>STACKCNT</c>,
    /// which Siril writes in a stack, and <c>NCOMBINE</c>, the keyword other programs use.
    /// </summary>
    /// <param name="path">The FITS file; only its header is read.</param>
    /// <returns>
    /// The count; 0 when the header carries neither keyword or cannot be read, so such a file
    /// stays a light and its own row says the error.
    /// </returns>
    internal static int StackedFrames(string path)
    {
        try
        {
            IReadOnlyDictionary<string, string> header = FitsReader.LoadHeader(path);
            double count = Math.Max(FitsReader.HDbl(header, "STACKCNT", 0), FitsReader.HDbl(header, "NCOMBINE", 0));
            return count >= int.MaxValue ? int.MaxValue : (int)count;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return 0;
        }
    }

    /// <summary>
    /// The frames of one folder, sorted by file name (ordinal, case-insensitive, so DSC_0010
    /// follows DSC_0009). Camera raws when there are any; otherwise FITS files. The two are
    /// not mixed: a folder with both holds converted copies beside the originals. A hidden file
    /// and one whose name starts with a dot are no frames, whatever their extension
    /// (<see cref="IsHidden"/>, ADR 0072); each is named in the log.
    /// </summary>
    /// <param name="dir">An existing folder; its subfolders are not searched.</param>
    /// <returns>
    /// The frames' paths, each <paramref name="dir"/> joined with a file name; possibly none.
    /// </returns>
    internal static IReadOnlyList<string> FramesIn(string dir)
    {
        List<string> raws = [], fits = [];
        int hidden = 0;
        string? firstHidden = null;
        foreach (FileInfo file in new DirectoryInfo(dir).EnumerateFiles())
        {
            bool raw = RawReader.IsRawPath(file.Name);
            if (!raw && !FitsReader.IsFitsPath(file.Name))
            {
                continue;
            }

            if (IsHidden(file))
            {
                hidden++;
                firstHidden ??= file.Name;
                Log.Debug(Path.Combine(dir, file.Name) + " left out of the frames: a hidden file, or its name starts with a dot");
                continue;
            }

            (raw ? raws : fits).Add(Path.Combine(dir, file.Name));
        }

        if (hidden > 0)
        {
            Log.Info(dir + ": " + LogText.Int(hidden) + (hidden == 1 ? " file" : " files") + " left out of the frames as hidden or named with a leading dot, the first " + firstHidden);
        }

        List<string> chosen = raws.Count > 0 ? raws : fits;
        chosen.Sort((a, b) => string.Compare(Path.GetFileName(a), Path.GetFileName(b), StringComparison.OrdinalIgnoreCase));
        return chosen;
    }

    /// <summary>
    /// Whether a file is one a folder's listing does not show: its name starts with a dot (the
    /// `._DSC_0001.NEF` macOS writes beside each file on a card or disk that is not its own, and
    /// any other dot file), or it carries Windows' Hidden attribute. Such a file is no frame
    /// (R-002, ADR 0072).
    /// </summary>
    /// <param name="file">The file, as the folder's listing gave it; nothing is opened.</param>
    /// <returns>True for a hidden file.</returns>
    internal static bool IsHidden(FileInfo file)
        => file.Name.StartsWith('.') || (file.Attributes & FileAttributes.Hidden) != 0;
}
