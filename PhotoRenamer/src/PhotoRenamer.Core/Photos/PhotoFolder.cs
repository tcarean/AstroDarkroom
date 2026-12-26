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

namespace PhotoRenamer.Core;

/// <summary>One photo of the folder.</summary>
/// <param name="Name">Its file name, extension included.</param>
/// <param name="Date">When it was taken, and where that comes from.</param>
/// <param name="Xmp">The names of the <c>.xmp</c> files that hold its edits (R-009); usually none.</param>
internal sealed record Photo(string Name, PhotoDate Date, IReadOnlyList<string> Xmp);

/// <summary>How far the reading of a folder, or a rename, has come.</summary>
/// <param name="Done">The photos done.</param>
/// <param name="Total">All the photos to do.</param>
internal readonly record struct PhotoProgress(int Done, int Total);

/// <summary>What a folder held when it was read: its photos, and the counts of the rest (R-002, R-009).</summary>
/// <param name="FullPath">The folder's full path.</param>
/// <param name="Photos">The photos, by name, letter case ignored.</param>
/// <param name="Names">The name of every file and folder in it, letter case ignored: a new name must not be one of them.</param>
/// <param name="OtherFiles">The files that are neither photos nor the <c>.xmp</c> files of one.</param>
/// <param name="Folders">The folders in it, which are not looked into.</param>
internal sealed record PhotoFolder(
    string FullPath,
    IReadOnlyList<Photo> Photos,
    IReadOnlySet<string> Names,
    int OtherFiles,
    int Folders)
{
    private static readonly Logger Log = LogManager.GetLogger("PhotoFolder");

    /// <summary>The extensions of the photos that cameras and phones write already developed.</summary>
    private static readonly HashSet<string> Developed = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".heic", ".heif" };

    /// <summary>The extensions of the raw photos.</summary>
    private static readonly HashSet<string> Raw = new(StringComparer.OrdinalIgnoreCase)
    {
        ".nef", ".nrw", ".cr2", ".cr3", ".arw", ".dng", ".raf", ".orf", ".rw2", ".pef", ".srw",
    };

    /// <summary>Whether a file is a photo, by its extension alone (R-002).</summary>
    /// <param name="name">The file's name.</param>
    /// <returns>True for the extensions of R-002, in any letter case.</returns>
    internal static bool IsPhoto(string name) => Path.GetExtension(name) is var e && (Developed.Contains(e) || Raw.Contains(e));

    /// <summary>Whether a file has the extension of a photo's edits (R-009).</summary>
    /// <param name="name">The file's name.</param>
    /// <returns>True for <c>.xmp</c>, in any letter case.</returns>
    internal static bool IsXmp(string name) => Path.GetExtension(name).Equals(".xmp", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Reads a folder: lists it once, ties the <c>.xmp</c> files to their photos and reads each
    /// photo's date. Changes nothing in it. Throws what Windows says when the folder itself cannot
    /// be read (<see cref="IOException"/>, <see cref="UnauthorizedAccessException"/> and the like);
    /// a photo that cannot be read throws nothing (<see cref="PhotoDateReader.Read"/>).
    /// </summary>
    /// <param name="path">The folder.</param>
    /// <param name="progress">Told after each photo; null for nobody.</param>
    /// <param name="cancel">Stops the reading between two photos, with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>What the folder holds.</returns>
    internal static PhotoFolder Read(string path, IProgress<PhotoProgress>? progress, CancellationToken cancel)
    {
        string full = Path.GetFullPath(path);
        try
        {
            return ReadAll(full, progress, cancel);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            Log.Warn(e, "folder " + LogText.Text(full) + " cannot be read");
            throw;
        }
    }

    /// <summary>The reading itself, without the line of its failure.</summary>
    /// <param name="full">The folder's full path.</param>
    /// <param name="progress">Told after each photo; null for nobody.</param>
    /// <param name="cancel">Stops the reading between two photos, with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>What the folder holds.</returns>
    private static PhotoFolder ReadAll(string full, IProgress<PhotoProgress>? progress, CancellationToken cancel)
    {
        var clock = Stopwatch.StartNew();
        FileSystemInfo[] entries = new DirectoryInfo(full).GetFileSystemInfos();
        FileInfo[] files = entries.OfType<FileInfo>().OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        FileInfo[] photoFiles = files.Where(f => IsPhoto(f.Name)).ToArray();
        ILookup<string, string> xmp = TieXmp(photoFiles.Select(f => f.Name).ToArray(), files.Select(f => f.Name));
        int tied = xmp.Sum(g => g.Count());
        int others = files.Length - photoFiles.Length - tied;
        Log.Info("folder " + LogText.Text(full) + ": " + LogText.Int(photoFiles.Length) + " photos, "
                 + LogText.Int(tied) + " .xmp files of theirs, " + LogText.Int(others) + " other files, "
                 + LogText.Int(entries.Length - files.Length) + " folders");

        var photos = new List<Photo>(photoFiles.Length);
        progress?.Report(new PhotoProgress(0, photoFiles.Length));
        foreach (FileInfo f in photoFiles)
        {
            if (cancel.IsCancellationRequested)
            {
                Log.Info("reading stopped after " + LogText.Int(photos.Count) + " of " + LogText.Int(photoFiles.Length) + " photos");
                cancel.ThrowIfCancellationRequested();
            }

            PhotoDate date = PhotoDateReader.Read(f.FullName, ModifiedOf(f));
            photos.Add(new Photo(f.Name, date, xmp[f.Name].ToArray()));
            if (!date.IsCertain)
            {
                Log.Info(LogText.Text(f.Name) + ": date " + LogText.Date(date.Taken) + " from " + date.Source + " (" + date.Why + ")");
            }

            progress?.Report(new PhotoProgress(photos.Count, photoFiles.Length));
        }

        Log.Info("read " + LogText.Int(photos.Count) + " photos in " + LogText.Ms(clock.ElapsedMilliseconds) + ": "
                 + LogText.Int(photos.Count(p => p.Date.IsCertain)) + " with a certain date, "
                 + LogText.Int(photos.Count(p => p.Date.IsUncertain)) + " with an uncertain one, "
                 + LogText.Int(photos.Count(p => p.Date.Source == DateSource.None)) + " with none");
        return new PhotoFolder(full, photos, entries.Select(e => e.Name).ToHashSet(StringComparer.OrdinalIgnoreCase),
                               others, entries.Length - files.Length);
    }

    /// <summary>When a file was last modified.</summary>
    /// <param name="file">The file, as the folder's listing gave it.</param>
    /// <returns>The local time; null when it is past the year 9999, which .NET cannot give.</returns>
    private static DateTime? ModifiedOf(FileInfo file)
    {
        try
        {
            return file.LastWriteTime;
        }
        catch (ArgumentException)
        {
            // ArgumentOutOfRangeException for the time on the disk, its base for one that only the time zone takes past the end.
            return null;
        }
    }

    /// <summary>
    /// The names of the files that are in the folder now. Throws what Windows says when the folder
    /// cannot be listed.
    /// </summary>
    /// <returns>The names, letter case ignored.</returns>
    internal IReadOnlySet<string> FilesNow()
        => new DirectoryInfo(FullPath).GetFiles().Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The same folder with the <c>.xmp</c> files that were written in it since, each tied to its
    /// photo (ADR 0010). What else is new in it is left out.
    /// </summary>
    /// <param name="now">What <see cref="FilesNow"/> gave.</param>
    /// <returns>The folder, the new files among its names and after the other <c>.xmp</c> files of their photos.</returns>
    internal PhotoFolder WithNewXmp(IReadOnlySet<string> now)
    {
        string[] files = now.Order(StringComparer.OrdinalIgnoreCase).ToArray();
        ILookup<string, string> written = TieXmp(files.Where(IsPhoto).ToArray(), files.Where(f => !Names.Contains(f)));
        string[] added = Photos.SelectMany(p => written[p.Name]).ToArray();
        if (added.Length == 0)
        {
            return this;
        }

        Log.Info("written since the folder was read: " + string.Join(", ", added.Select(LogText.Text)));
        return this with
        {
            Photos = Photos.Select(p => p with { Xmp = [.. p.Xmp, .. written[p.Name]] }).ToArray(),
            Names = Names.Concat(added).ToHashSet(StringComparer.OrdinalIgnoreCase),
        };
    }

    /// <summary>The same folder without some <c>.xmp</c> files, deleted since it was read (ADR 0010).</summary>
    /// <param name="gone">Their names; none gives the same folder.</param>
    /// <returns>The folder, those files neither among its names nor with their photos.</returns>
    internal PhotoFolder WithoutXmp(IReadOnlyCollection<string> gone)
    {
        if (gone.Count == 0)
        {
            return this;
        }

        Log.Info("deleted since the folder was read: " + string.Join(", ", gone.Select(LogText.Text)));
        return this with
        {
            Photos = Photos.Select(p => p with { Xmp = p.Xmp.Except(gone).ToArray() }).ToArray(),
            Names = Names.Except(gone).ToHashSet(StringComparer.OrdinalIgnoreCase),
        };
    }

    /// <summary>
    /// The same folder with its <c>.xmp</c> files tied to its photos anew, as a reading would tie them:
    /// which photo owns one depends on the names of all (R-009).
    /// </summary>
    /// <param name="files">The names of the files in the folder; one given twice counts once.</param>
    /// <returns>The folder, with these <c>.xmp</c> names in place of those it had.</returns>
    internal PhotoFolder TiedAgain(IEnumerable<string> files)
    {
        string[] all = files.Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToArray();
        ILookup<string, string> xmp = TieXmp(all.Where(IsPhoto).ToArray(), all);
        return this with
        {
            Photos = Photos.Select(p => p with { Xmp = xmp[p.Name].ToArray() }).ToArray(),
            Names = Names.Where(n => !IsXmp(n)).Concat(all.Where(IsXmp)).ToHashSet(StringComparer.OrdinalIgnoreCase),
        };
    }

    /// <summary>The same folder after some of its files changed their names; nothing is read again.</summary>
    /// <param name="changes">The names that changed, by their exact old names.</param>
    /// <returns>The folder with the names its files have now.</returns>
    internal PhotoFolder WithNames(IReadOnlyCollection<NameChange> changes)
    {
        Dictionary<string, string> now = changes.ToDictionary(c => c.From, c => c.To, StringComparer.Ordinal);
        string Now(string name) => now.GetValueOrDefault(name, name);
        return this with
        {
            Photos = Photos.Select(p => p with { Name = Now(p.Name), Xmp = p.Xmp.Select(Now).ToArray() })
                           .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToArray(),
            Names = Names.Select(Now).ToHashSet(StringComparer.OrdinalIgnoreCase),
        };
    }

    /// <summary>
    /// Finds the photo each <c>.xmp</c> file belongs to (R-009): the photo whose full name stands
    /// before <c>.xmp</c>; else the one whose name without its extension does, the raw one when a
    /// raw and a developed photo share it. Between two photos of a kind it is the first by name.
    /// </summary>
    /// <param name="photos">The photos' names, by name.</param>
    /// <param name="files">Every file's name.</param>
    /// <returns>The <c>.xmp</c> files of each photo, by the photo's name, letter case ignored; an <c>.xmp</c> file of no photo is in none.</returns>
    private static ILookup<string, string> TieXmp(string[] photos, IEnumerable<string> files)
    {
        ILookup<string, string> byName = photos.ToLookup(p => p, StringComparer.OrdinalIgnoreCase);
        ILookup<string, string> byStem = photos.OrderBy(p => Raw.Contains(Path.GetExtension(p)) ? 0 : 1)
            .ToLookup(p => Path.GetFileNameWithoutExtension(p), StringComparer.OrdinalIgnoreCase);
        return files.Where(IsXmp)
            .Select(f => (Xmp: f, Of: Path.GetFileNameWithoutExtension(f)))
            .Select(f => (f.Xmp, Photo: byName[f.Of].Concat(byStem[f.Of]).FirstOrDefault()))
            .Where(f => f.Photo is not null)
            .ToLookup(f => f.Photo!, f => f.Xmp, StringComparer.OrdinalIgnoreCase);
    }
}
