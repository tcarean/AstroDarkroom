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

// Renamer.cs - the only file of the program that changes anything in the user's folder, by one call
// of File.Move that never overwrites. RenamerTests holds both to the source.

using System.Diagnostics;
using NLog;

namespace PhotoRenamer.Core;

/// <summary>Carries out a list, and puts the old names back (R-008 to R-010).</summary>
internal static class Renamer
{
    private static readonly Logger Log = LogManager.GetLogger("Renamer");

    /// <summary>The HRESULT of ERROR_INVALID_NAME, 123.</summary>
    private const int InvalidName = unchecked((int)0x8007007B);

    /// <summary>How the full path of a device starts.</summary>
    private const string DevicePath = @"\\.\";

    /// <summary>
    /// Renames the photos of a list in their folder, each with its <c>.xmp</c> files or not at all,
    /// those written since the list was made included (ADR 0010). A photo that cannot be renamed
    /// keeps its name, and the others go on; when the folder cannot be listed first, none is renamed.
    /// Throws nothing for a file; the log has a line for each name changed, written as it happens.
    /// </summary>
    /// <param name="plan">The list.</param>
    /// <param name="progress">Told after each photo; null for nobody.</param>
    /// <param name="stop">Stops the run between two photos: the one in hand is finished, the rest keep their names.</param>
    /// <returns>What happened to each photo of the list.</returns>
    internal static RenameResult Rename(RenamePlan plan, IProgress<PhotoProgress>? progress, CancellationToken stop)
    {
        Log.Info("rename start in " + LogText.Text(plan.Folder.FullPath) + ", prefix " + plan.Prefix + ": " + string.Join(", ",
                 plan.Rows.GroupBy(r => r.Status).OrderBy(g => g.Key).Select(g => g.Key + " " + LogText.Int(g.Count()))));
        foreach (PlannedPhoto row in plan.Rows.Where(r => r.CannotBeRenamed))
        {
            Log.Debug(LogText.Text(row.Photo.Name) + " keeps its name: " + row.Status);
        }

        IReadOnlySet<string>? files = FilesOf(plan.Folder, out Exception? unlisted);
        PhotoFolder folder = files is null ? plan.Folder : plan.Folder.WithNewXmp(files);
        Dictionary<string, Photo> photos = folder.Photos.ToDictionary(p => p.Name, StringComparer.Ordinal);
        Work[] work = plan.Rows.Select(row => row with { Photo = photos[row.Photo.Name] }).Select(row => new Work(
            new PhotoResult(row, Outcome.Untouched, []),
            row.WillBeRenamed ? row.Photo.Xmp.Prepend(row.Photo.Name).Select(n => new NameChange(n, row.Prefix + n)).ToArray() : [])).ToArray();
        return Run(folder, work, putBack: false, unlisted, progress, stop);
    }

    /// <summary>
    /// Gives every file a rename changed its old name back, under the same rules: a photo and its
    /// <c>.xmp</c> files together or not at all, nothing overwritten, a failure said and passed. An
    /// <c>.xmp</c> file written since for the photo's new name gets the old one too, and one deleted
    /// since does not hold its photo; when the folder cannot be listed first, no name is changed (ADR 0010).
    /// </summary>
    /// <param name="result">What a rename left, or an earlier try at putting the names back.</param>
    /// <param name="progress">Told after each photo; null for nobody.</param>
    /// <param name="stop">Stops the run between two photos.</param>
    /// <returns>What happened to each photo; <see cref="RenameResult.CanPutBack"/> says whether there is something left to try.</returns>
    internal static RenameResult PutBack(RenameResult result, IProgress<PhotoProgress>? progress, CancellationToken stop)
    {
        Log.Info("putting back the old names of " + LogText.Int(result.Rows.Count(r => r.Changed.Count > 0)) + " photos in "
                 + LogText.Text(result.Folder.FullPath));
        PhotoFolder folder = result.Folder;
        IEnumerable<PhotoResult> rows = result.Rows;
        IReadOnlySet<string>? files = FilesOf(folder, out Exception? unlisted);
        if (files is not null)
        {
            string[] gone = result.Rows.SelectMany(r => r.Changed).Select(c => c.To).Where(n => PhotoFolder.IsXmp(n) && !files.Contains(n)).ToArray();
            folder = folder.WithNewXmp(files).WithoutXmp(gone);
            Dictionary<string, Photo> photos = folder.Photos.ToDictionary(p => p.Name, StringComparer.Ordinal);
            rows = result.Rows.Select(row => WithNewXmp(WithoutXmp(row, gone), photos, result.Folder.Names));
        }

        Work[] work = rows.Select(row => new Work(row, row.Changed.Select(c => new NameChange(c.To, c.From)).ToArray())).ToArray();
        RenameResult back = Run(folder, work, putBack: true, unlisted, progress, stop);
        if (back.CanPutBack || files is null)
        {
            return back;
        }

        // Every change was made, so these are the names on the disk, and the list that comes back is made of them.
        // Letter case is ignored, as Windows does: another program may have changed only that.
        ILookup<string, string> old = work.SelectMany(w => w.Changes).ToLookup(c => c.From, c => c.To, StringComparer.OrdinalIgnoreCase);
        return new RenameResult(back.Folder.TiedAgain(files.Select(n => old[n].FirstOrDefault(n))), back.Rows, putBack: true);
    }

    /// <summary>
    /// The names of the files in a folder now, before any of them is changed. Throws nothing: what
    /// Windows says instead is in the log and in <paramref name="unlisted"/>.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <param name="unlisted">Why the folder cannot be listed; null when it can.</param>
    /// <returns>The names, or null.</returns>
    private static IReadOnlySet<string>? FilesOf(PhotoFolder folder, out Exception? unlisted)
    {
        unlisted = null;
        try
        {
            return folder.FilesNow();
        }
        catch (Exception e)
        {
            Log.Warn(e, "folder " + LogText.Text(folder.FullPath) + " cannot be listed again, so no name is changed");
            unlisted = e;
            return null;
        }
    }

    /// <summary>A photo without its <c>.xmp</c> files deleted since the rename: there is nothing left to give a name back to.</summary>
    /// <param name="row">What the rename left of the photo.</param>
    /// <param name="gone">The names of the files deleted since, those the rename gave them.</param>
    /// <returns>The row; one that has its old name back when nothing else was left to do.</returns>
    private static PhotoResult WithoutXmp(PhotoResult row, string[] gone)
    {
        NameChange[] left = row.Changed.Where(c => !gone.Contains(c.To)).ToArray();
        if (left.Length == row.Changed.Count)
        {
            return row;
        }

        string[] old = row.Changed.Except(left).Select(c => c.From).ToArray();
        PlannedPhoto planned = row.Planned with { Photo = row.Planned.Photo with { Xmp = row.Planned.Photo.Xmp.Except(old).ToArray() } };
        return left.Length == 0 ? new PhotoResult(planned, Outcome.PutBack, []) : row with { Planned = planned, Changed = left };
    }

    /// <summary>
    /// A renamed photo with the <c>.xmp</c> files written since for its new name, as if the rename had
    /// changed them too: their old names are those without the photo's prefix.
    /// </summary>
    /// <param name="row">What the rename left of the photo.</param>
    /// <param name="photos">The folder's photos by the names they have now, the new files among their <c>.xmp</c> files.</param>
    /// <param name="before">The names the folder had after the rename.</param>
    /// <returns>The same row when there is no such file, or when the photo has its old name.</returns>
    private static PhotoResult WithNewXmp(PhotoResult row, Dictionary<string, Photo> photos, IReadOnlySet<string> before)
    {
        if (row.Changed.FirstOrDefault(c => c.From == row.Planned.Photo.Name) is not { } photo || !photos.TryGetValue(photo.To, out Photo? now))
        {
            return row;
        }

        NameChange[] written = now.Xmp.Where(x => !before.Contains(x)).Select(x => new NameChange(x[(photo.To.Length - photo.From.Length)..], x)).ToArray();
        return written.Length == 0 ? row : row with
        {
            Planned = row.Planned with { Photo = row.Planned.Photo with { Xmp = [.. row.Planned.Photo.Xmp, .. written.Select(c => c.From)] } },
            Changed = [.. row.Changed, .. written],
        };
    }

    /// <summary>One photo of a run.</summary>
    /// <param name="Before">What is known of it before the run.</param>
    /// <param name="Changes">The names to change, the photo's first; none for a photo to leave alone.</param>
    private sealed record Work(PhotoResult Before, NameChange[] Changes);

    /// <summary>What a try at changing the names of one photo's files left.</summary>
    /// <param name="InEffect">The changes in effect: all of them, or none; a part of them only when a name could not be given back either.</param>
    /// <param name="Failed">The change that failed; null when none did.</param>
    /// <param name="Error">Why it failed; null when none did.</param>
    private sealed record Attempt(IReadOnlyList<NameChange> InEffect, NameChange? Failed, Exception? Error);

    /// <summary>The run itself, the same for both directions.</summary>
    /// <param name="folder">The folder with the names its files have before the run.</param>
    /// <param name="work">Every photo of the list.</param>
    /// <param name="putBack">True to put old names back.</param>
    /// <param name="unlisted">Why the folder could not be listed just before: no name is changed, and each photo has this reason. Null when it was.</param>
    /// <param name="progress">Told after each photo; null for nobody.</param>
    /// <param name="stop">Stops the run between two photos.</param>
    /// <returns>What happened.</returns>
    private static RenameResult Run(PhotoFolder folder, Work[] work, bool putBack, Exception? unlisted, IProgress<PhotoProgress>? progress, CancellationToken stop)
    {
        var clock = Stopwatch.StartNew();
        var rows = new List<PhotoResult>();
        var changed = new List<NameChange>();
        int done = 0, succeeded = 0, total = work.Count(w => w.Changes.Length > 0);
        bool stopped = false;
        progress?.Report(new PhotoProgress(0, total));
        foreach (Work photo in work)
        {
            if (photo.Changes.Length == 0)
            {
                rows.Add(photo.Before);
                continue;
            }

            if (stopped || stop.IsCancellationRequested)
            {
                stopped = true;
                rows.Add(photo.Before with { Outcome = putBack ? Outcome.NotPutBack : Outcome.NotRenamed, Failure = RenameFailure.Stopped });
                continue;
            }

            Attempt attempt = unlisted is null ? ChangeTogether(folder.FullPath, photo.Changes, putBack) : new Attempt([], photo.Changes[0], unlisted);
            changed.AddRange(attempt.InEffect);
            succeeded += attempt.Error is null ? 1 : 0;
            rows.Add(ResultOf(photo, attempt, putBack));
            progress?.Report(new PhotoProgress(++done, total));
        }

        Log.Info((putBack ? "putting back" : "rename") + (stopped ? " stopped by the user: " : " done: ")
                 + LogText.Int(succeeded) + (putBack ? " put back, " : " renamed, ")
                 + LogText.Int(total - succeeded) + " not, in " + LogText.Ms(clock.ElapsedMilliseconds));
        return new RenameResult(folder.WithNames(changed), rows, putBack);
    }

    /// <summary>What a run did to one photo.</summary>
    /// <param name="photo">The photo.</param>
    /// <param name="attempt">What the run left of its names.</param>
    /// <param name="putBack">True for a run that puts old names back.</param>
    /// <returns>The photo's row.</returns>
    private static PhotoResult ResultOf(Work photo, Attempt attempt, bool putBack)
    {
        bool failed = attempt.Error is not null;
        Outcome outcome = putBack ? (failed ? Outcome.NotPutBack : Outcome.PutBack)
            : !failed ? Outcome.Renamed
            : attempt.InEffect.Count > 0 ? Outcome.HalfRenamed : Outcome.NotRenamed;
        IReadOnlyList<NameChange> left = putBack
            ? photo.Before.Changed.Where(c => !attempt.InEffect.Any(b => b.From == c.To)).ToArray()
            : attempt.InEffect;
        RenameFailure failure = failed ? FailureOf(attempt.Error!) : RenameFailure.None;
        return new PhotoResult(photo.Before.Planned, outcome, left, failure,
                               OnXmp: failed && PhotoFolder.IsXmp(attempt.Failed!.From),
                               WindowsError: failure == RenameFailure.Other ? attempt.Error!.HResult : 0);
    }

    /// <summary>
    /// Changes the names of a photo's files, all or none: when one cannot be changed, those before it
    /// get their names back.
    /// </summary>
    /// <param name="folder">The folder's full path.</param>
    /// <param name="changes">The names, the photo's first.</param>
    /// <param name="putBack">True when the new names are the old ones, for the words of the log.</param>
    /// <returns>What is in effect after it, and why it failed when it did.</returns>
    private static Attempt ChangeTogether(string folder, NameChange[] changes, bool putBack)
    {
        var inEffect = new List<NameChange>();
        foreach (NameChange c in changes)
        {
            try
            {
                Change(folder, c);
                inEffect.Add(c);
                Log.Info((putBack ? "put back " : "renamed ") + Both(c));
            }
            catch (Exception e)
            {
                Log.Warn(e, "not " + (putBack ? "put back " : "renamed ") + Both(c) + " (" + FailureOf(e) + ")");
                TakeBack(folder, inEffect);
                return new Attempt(inEffect, c, e);
            }
        }

        return new Attempt(inEffect, null, null);
    }

    /// <summary>Gives the files of a photo that already changed their names back, the last first.</summary>
    /// <param name="folder">The folder's full path.</param>
    /// <param name="inEffect">The changes in effect; each one taken back leaves the list.</param>
    private static void TakeBack(string folder, List<NameChange> inEffect)
    {
        for (int i = inEffect.Count - 1; i >= 0; i--)
        {
            var back = new NameChange(inEffect[i].To, inEffect[i].From);
            try
            {
                Change(folder, back);
                inEffect.RemoveAt(i);
                Log.Info("taken back, since a file of the same photo kept its name: " + Both(back));
            }
            catch (Exception e)
            {
                Log.Error(e, "not taken back " + Both(back) + " (" + FailureOf(e) + "), though a file of the same photo kept its name");
            }
        }
    }

    /// <summary>
    /// Changes the name of one file in its folder. Windows refuses it when the new name exists,
    /// whatever the list said a moment earlier, so nothing is ever overwritten.
    /// </summary>
    /// <param name="folder">The folder's full path.</param>
    /// <param name="change">The two names.</param>
    private static void Change(string folder, NameChange change)
        => File.Move(FileOf(folder, change.From), FileOf(folder, change.To), overwrite: false);

    /// <summary>
    /// The full path of a file of the folder. Throws for a name that Windows reads as a device, such
    /// as <c>nul.jpg</c>: to such a name <c>File.Move</c> copies the photo and then deletes it. The
    /// prefix refuses it before (R-005); this holds whatever name comes. In a folder that is itself
    /// given as a device path, <c>\\.\E:\Poze</c>, every name is a file's.
    /// </summary>
    /// <param name="folder">The folder's full path.</param>
    /// <param name="name">The file's name.</param>
    /// <returns>The path.</returns>
    private static string FileOf(string folder, string name)
    {
        string path = Path.Combine(folder, name);
        return Path.GetFullPath(path).StartsWith(DevicePath, StringComparison.Ordinal) && !folder.StartsWith(DevicePath, StringComparison.Ordinal)
            ? throw new IOException("Windows reads " + LogText.Text(name) + " as a device, not as a file of the folder", InvalidName)
            : path;
    }

    /// <summary>What Windows' refusal means.</summary>
    /// <param name="e">What the change of name threw.</param>
    /// <returns>The reason.</returns>
    private static RenameFailure FailureOf(Exception e)
    {
        // The low half of an 0x8007.... HRESULT is the Windows error; .NET keeps it on what it throws.
        int code = (uint)e.HResult >> 16 == 0x8007 ? e.HResult & 0xFFFF : 0;
        return code switch
        {
            2 or 3 => RenameFailure.Gone,                 // ERROR_FILE_NOT_FOUND, ERROR_PATH_NOT_FOUND
            5 => RenameFailure.AccessDenied,              // ERROR_ACCESS_DENIED
            19 => RenameFailure.WriteProtected,           // ERROR_WRITE_PROTECT
            32 or 33 => RenameFailure.OpenElsewhere,      // ERROR_SHARING_VIOLATION, ERROR_LOCK_VIOLATION
            80 or 183 => RenameFailure.NameTaken,         // ERROR_FILE_EXISTS, ERROR_ALREADY_EXISTS
            _ => RenameFailure.Other,
        };
    }

    /// <summary>The two names, as the log writes them: <c>DSC_0141.NEF -> 20260812_DSC_0141.NEF</c>.</summary>
    /// <param name="c">The change.</param>
    /// <returns>The text.</returns>
    private static string Both(NameChange c) => LogText.Text(c.From) + " -> " + LogText.Text(c.To);
}
