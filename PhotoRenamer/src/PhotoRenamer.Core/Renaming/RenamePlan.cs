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

namespace PhotoRenamer.Core;

/// <summary>What would happen to a photo (R-004, R-006, R-007).</summary>
internal enum PlanStatus
{
    /// <summary>It gets the new name.</summary>
    WillRename,

    /// <summary>It gets the new name, by a date that may be of a later save.</summary>
    WillRenameByUncertainDate,

    /// <summary>It already has the prefix and keeps its name.</summary>
    HasPrefix,

    /// <summary>It has no date to make a prefix of.</summary>
    NoDate,

    /// <summary>Another file or folder already has the new name.</summary>
    NameTaken,

    /// <summary>Another file or folder already has the new name of its <c>.xmp</c> file.</summary>
    XmpNameTaken,

    /// <summary>The new name, or that of its <c>.xmp</c> file, is longer than Windows allows.</summary>
    NameTooLong,
}

/// <summary>One photo of the list, before the rename.</summary>
/// <param name="Photo">The photo.</param>
/// <param name="Prefix">What goes in front of its name; null when it keeps the name it has.</param>
/// <param name="Status">What happens to it.</param>
internal sealed record PlannedPhoto(Photo Photo, string? Prefix, PlanStatus Status)
{
    /// <summary>True when the rename would give it a new name.</summary>
    internal bool WillBeRenamed => Status is PlanStatus.WillRename or PlanStatus.WillRenameByUncertainDate;

    /// <summary>True when it should get a new name and cannot.</summary>
    internal bool CannotBeRenamed => !WillBeRenamed && Status != PlanStatus.HasPrefix;
}

/// <summary>
/// The list of R-007: what a prefix would do to each photo of a folder. Works on what the folder
/// held when it was read and touches no disk, so it can be made again at every key typed.
/// </summary>
internal sealed class RenamePlan
{
    /// <summary>The longest file name Windows allows, in characters.</summary>
    internal const int LongestName = 255;

    /// <summary>The list of one folder and one prefix.</summary>
    /// <param name="folder">The folder as read.</param>
    /// <param name="prefix">The prefix.</param>
    internal RenamePlan(PhotoFolder folder, Prefix prefix)
    {
        Folder = folder;
        Prefix = prefix;
        // The folder's photos are by name already, and the sort keeps that order inside each group.
        Rows = folder.Photos.Select(Plan).OrderBy(Group).ToArray();
    }

    /// <summary>The folder the photos are in.</summary>
    internal PhotoFolder Folder { get; }

    /// <summary>The prefix.</summary>
    internal Prefix Prefix { get; }

    /// <summary>Every photo: those that cannot be renamed, then those renamed by an uncertain date, then the others; each group by name.</summary>
    internal IReadOnlyList<PlannedPhoto> Rows { get; }

    /// <summary>How many photos get a new name.</summary>
    internal int ToRename => Rows.Count(r => r.WillBeRenamed);

    /// <summary>How many of <see cref="ToRename"/> get it by an uncertain date.</summary>
    internal int ByUncertainDate => Rows.Count(r => r.Status == PlanStatus.WillRenameByUncertainDate);

    /// <summary>How many already have the prefix.</summary>
    internal int WithPrefix => Rows.Count(r => r.Status == PlanStatus.HasPrefix);

    /// <summary>How many should get a new name and cannot.</summary>
    internal int CannotRename => Rows.Count(r => r.CannotBeRenamed);

    /// <summary>Decides what happens to one photo.</summary>
    /// <param name="photo">The photo.</param>
    /// <returns>Its row.</returns>
    private PlannedPhoto Plan(Photo photo)
    {
        if (Prefix.IsOn(photo.Name))
        {
            return new PlannedPhoto(photo, null, PlanStatus.HasPrefix);
        }

        if (Prefix.For(photo) is not { } prefix)
        {
            return new PlannedPhoto(photo, null, PlanStatus.NoDate);
        }

        PlanStatus status =
            photo.Xmp.Prepend(photo.Name).Any(n => prefix.Length + n.Length > LongestName) ? PlanStatus.NameTooLong
            : Folder.Names.Contains(prefix + photo.Name) ? PlanStatus.NameTaken
            : photo.Xmp.Any(x => Folder.Names.Contains(prefix + x)) ? PlanStatus.XmpNameTaken
            : Prefix.IsDay && photo.Date.IsUncertain ? PlanStatus.WillRenameByUncertainDate
            : PlanStatus.WillRename;
        bool renamed = status is PlanStatus.WillRename or PlanStatus.WillRenameByUncertainDate;
        return new PlannedPhoto(photo, renamed ? prefix : null, status);
    }

    /// <summary>The place of a row's group in the list.</summary>
    /// <param name="row">The row.</param>
    /// <returns>0 for the photos that cannot be renamed, 1 for an uncertain date, 2 for the others.</returns>
    private static int Group(PlannedPhoto row)
        => row.CannotBeRenamed ? 0 : row.Status == PlanStatus.WillRenameByUncertainDate ? 1 : 2;
}
