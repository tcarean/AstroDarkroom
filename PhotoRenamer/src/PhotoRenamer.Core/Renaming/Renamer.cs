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

    /// <summary>
    /// Renames the photos of a list in their folder, each with its <c>.xmp</c> files or not at all.
    /// A photo that cannot be renamed keeps its name, and the others go on. Throws nothing for a
    /// file; the log has a line for each name changed, written as it happens.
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

        Work[] work = plan.Rows.Select(row => new Work(
            new PhotoResult(row, Outcome.Untouched, []),
            row.WillBeRenamed ? row.Photo.Xmp.Prepend(row.Photo.Name).Select(n => new NameChange(n, row.Prefix + n)).ToArray() : [])).ToArray();
        return Run(plan.Folder, work, putBack: false, progress, stop);
    }

    /// <summary>
    /// Gives every file a rename changed its old name back, under the same rules: a photo and its
    /// <c>.xmp</c> files together or not at all, nothing overwritten, a failure said and passed.
    /// </summary>
    /// <param name="result">What a rename left, or an earlier try at putting the names back.</param>
    /// <param name="progress">Told after each photo; null for nobody.</param>
    /// <param name="stop">Stops the run between two photos.</param>
    /// <returns>What happened to each photo; <see cref="RenameResult.CanPutBack"/> says whether there is something left to try.</returns>
    internal static RenameResult PutBack(RenameResult result, IProgress<PhotoProgress>? progress, CancellationToken stop)
    {
        Work[] work = result.Rows.Select(row => new Work(row, row.Changed.Select(c => new NameChange(c.To, c.From)).ToArray())).ToArray();
        Log.Info("putting back the old names of " + LogText.Int(work.Count(w => w.Changes.Length > 0)) + " photos in "
                 + LogText.Text(result.Folder.FullPath));
        return Run(result.Folder, work, putBack: true, progress, stop);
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
    /// <param name="progress">Told after each photo; null for nobody.</param>
    /// <param name="stop">Stops the run between two photos.</param>
    /// <returns>What happened.</returns>
    private static RenameResult Run(PhotoFolder folder, Work[] work, bool putBack, IProgress<PhotoProgress>? progress, CancellationToken stop)
    {
        var clock = Stopwatch.StartNew();
        var rows = new List<PhotoResult>();
        var changed = new List<NameChange>();
        int done = 0, total = work.Count(w => w.Changes.Length > 0);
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

            Attempt attempt = ChangeTogether(folder.FullPath, photo.Changes, putBack);
            changed.AddRange(attempt.InEffect);
            rows.Add(ResultOf(photo, attempt, putBack));
            progress?.Report(new PhotoProgress(++done, total));
        }

        var result = new RenameResult(folder.WithNames(changed), rows, putBack);
        Log.Info((putBack ? "putting back" : "rename") + (stopped ? " stopped by the user: " : " done: ")
                 + LogText.Int(result.Succeeded) + (putBack ? " put back, " : " renamed, ")
                 + LogText.Int(result.Failed) + " not, in " + LogText.Ms(clock.ElapsedMilliseconds));
        return result;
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
                               OnXmp: failed && Path.GetExtension(attempt.Failed!.From).Equals(".xmp", StringComparison.OrdinalIgnoreCase),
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
        => File.Move(Path.Combine(folder, change.From), Path.Combine(folder, change.To), overwrite: false);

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
