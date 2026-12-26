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

/// <summary>One file whose name changed.</summary>
/// <param name="From">The name it had.</param>
/// <param name="To">The name it has now.</param>
internal sealed record NameChange(string From, string To);

/// <summary>What happened to a photo of the list (R-008 to R-010).</summary>
internal enum Outcome
{
    /// <summary>Nothing was tried: the list said beforehand that it keeps its name.</summary>
    Untouched,

    /// <summary>It has its new name, and its <c>.xmp</c> files too.</summary>
    Renamed,

    /// <summary>It should have got a new name and kept the old one.</summary>
    NotRenamed,

    /// <summary>One of its files could not be renamed, and another could not be given its old name back.</summary>
    HalfRenamed,

    /// <summary>It has its old name back, and its <c>.xmp</c> files too.</summary>
    PutBack,

    /// <summary>It should have got its old name back and kept the new one.</summary>
    NotPutBack,
}

/// <summary>Why a file kept its name.</summary>
internal enum RenameFailure
{
    /// <summary>It did not.</summary>
    None,

    /// <summary>Another file or folder has the name.</summary>
    NameTaken,

    /// <summary>Another program holds it open.</summary>
    OpenElsewhere,

    /// <summary>It is no longer in the folder.</summary>
    Gone,

    /// <summary>The disk or the card is write-protected.</summary>
    WriteProtected,

    /// <summary>Windows does not let this user change it.</summary>
    AccessDenied,

    /// <summary>The user closed the window before its turn.</summary>
    Stopped,

    /// <summary>Something else; the number is <see cref="PhotoResult.WindowsError"/>.</summary>
    Other,
}

/// <summary>One photo of the list, after a rename or after the old names were put back.</summary>
/// <param name="Planned">Its row before the rename, with the <c>.xmp</c> files written since the list was made; a way back takes out those it found deleted before it could give them their names back (ADR 0010).</param>
/// <param name="Outcome">What happened to it.</param>
/// <param name="Changed">Its files that have a new name now, the photo first; what putting back the old names would undo.</param>
/// <param name="Failure">Why it kept the name it had; <see cref="RenameFailure.None"/> when nothing failed.</param>
/// <param name="OnXmp">True when the file that kept its name is an <c>.xmp</c> file of the photo, not the photo itself.</param>
/// <param name="WindowsError">The HRESULT of the error for <see cref="RenameFailure.Other"/>; 0 otherwise.</param>
internal sealed record PhotoResult(
    PlannedPhoto Planned,
    Outcome Outcome,
    IReadOnlyList<NameChange> Changed,
    RenameFailure Failure = RenameFailure.None,
    bool OnXmp = false,
    int WindowsError = 0)
{
    /// <summary>True when the photo itself has its new name now, whatever its <c>.xmp</c> files have.</summary>
    internal bool HasNewName => Changed.Any(c => c.From == Planned.Photo.Name);
}

/// <summary>What a rename, or putting the old names back, left (R-010).</summary>
internal sealed class RenameResult
{
    /// <summary>The result of one run.</summary>
    /// <param name="folder">The folder with the names its files have now.</param>
    /// <param name="rows">Every photo of the list.</param>
    /// <param name="putBack">True for a run that put old names back.</param>
    internal RenameResult(PhotoFolder folder, IEnumerable<PhotoResult> rows, bool putBack)
    {
        Folder = folder;
        IsPutBack = putBack;
        // The sort keeps the order of the list inside each half.
        Rows = rows.OrderBy(r => HasFailed(r) ? 0 : 1).ToArray();
    }

    /// <summary>The folder with the names its files have now.</summary>
    internal PhotoFolder Folder { get; }

    /// <summary>Every photo of the list, those that did not get the name they should have first.</summary>
    internal IReadOnlyList<PhotoResult> Rows { get; }

    /// <summary>True for a run that put old names back.</summary>
    internal bool IsPutBack { get; }

    /// <summary>How many photos got the name they should have.</summary>
    internal int Succeeded => Rows.Count(r => r.Outcome == (IsPutBack ? Outcome.PutBack : Outcome.Renamed));

    /// <summary>How many did not.</summary>
    internal int Failed => Rows.Count(HasFailed);

    /// <summary>True while a file has a new name that can be undone.</summary>
    internal bool CanPutBack => Rows.Any(r => r.Changed.Count > 0);

    /// <summary>Whether a photo did not get the name this run should have given it. A photo that the
    /// rename could not change is no failure of putting the old names back: it has its own.</summary>
    /// <param name="row">The photo's row.</param>
    /// <returns>True for the rows shown first.</returns>
    internal bool HasFailed(PhotoResult row)
        => IsPutBack ? row.Outcome == Outcome.NotPutBack : row.Outcome is Outcome.NotRenamed or Outcome.HalfRenamed;
}
