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

using System.Globalization;

namespace PhotoRenamer.Wpf;

/// <summary>How a row's status is coloured; the theme has a brush for each.</summary>
public enum RowTone
{
    /// <summary>Nothing happens to the photo.</summary>
    Neutral,

    /// <summary>It gets a new name.</summary>
    Go,

    /// <summary>It gets a new name by a date that is not certain.</summary>
    Unsure,

    /// <summary>It keeps its name, and the user may want to know.</summary>
    Warning,

    /// <summary>It got the name it should have.</summary>
    Done,

    /// <summary>It did not.</summary>
    Failed,
}

/// <summary>One line of the list, before or after a rename: the core's words, ready to show (R-007, R-010).</summary>
public sealed class PhotoRow
{
    /// <summary>A line before the rename.</summary>
    /// <param name="row">The photo as the list has it.</param>
    internal PhotoRow(PlannedPhoto row)
        : this(row, row.Prefix, Texts.Status(row.Status), ToneOf(row.Status))
    {
    }

    /// <summary>A line after a rename, or after the old names were put back.</summary>
    /// <param name="row">What happened to the photo.</param>
    internal PhotoRow(PhotoResult row)
        : this(row.Planned, row.Changed.Count > 0 ? row.Planned.Prefix : null, Texts.Status(row), row.Outcome switch
        {
            Outcome.Untouched => ToneOf(row.Planned.Status),
            Outcome.Renamed or Outcome.PutBack => RowTone.Done,
            _ => RowTone.Failed,
        })
    {
    }

    /// <summary>A line.</summary>
    /// <param name="row">The photo.</param>
    /// <param name="prefix">The prefix of its new name; null when it has none.</param>
    /// <param name="status">What happens, or happened, to it.</param>
    /// <param name="tone">The colour of that.</param>
    private PhotoRow(PlannedPhoto row, string? prefix, string status, RowTone tone)
    {
        Name = row.Photo.Name;
        XmpMark = row.Photo.Xmp.Count > 0 ? "+ .xmp" : "";
        Prefix = prefix ?? "";
        IsRenamed = prefix is not null;
        Taken = row.Photo.Date.Taken?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "-";
        IsUncertain = !row.Photo.Date.IsCertain;
        WhereFrom = Texts.WhereFrom(row.Photo.Date.Source);
        Status = status;
        Tone = tone;
    }

    /// <summary>The photo's name before the rename.</summary>
    public string Name { get; }

    /// <summary><c>+ .xmp</c> for a photo whose edits go with it, else empty.</summary>
    public string XmpMark { get; }

    /// <summary>What goes in front of <see cref="Name"/>; empty when nothing does.</summary>
    public string Prefix { get; }

    /// <summary>True when the photo gets, or has, the new name.</summary>
    public bool IsRenamed { get; }

    /// <summary>The whole new name, for the tooltip of one that does not fit; null when there is none.</summary>
    public string? NewName => IsRenamed ? Prefix + Name : null;

    /// <summary>The date and time, or <c>-</c>.</summary>
    public string Taken { get; }

    /// <summary>True when the date may be of a later save, or there is none.</summary>
    public bool IsUncertain { get; }

    /// <summary>Where a date that is not certain comes from, for the tooltip; null for a certain one.</summary>
    public string? WhereFrom { get; }

    /// <summary>What happens, or happened, to the photo.</summary>
    public string Status { get; }

    /// <summary>The colour of <see cref="Status"/>.</summary>
    public RowTone Tone { get; }

    /// <summary>The line as a screen reader says it.</summary>
    /// <returns>The name, the new name when there is one, and the status.</returns>
    public override string ToString() => string.Join(", ", new[] { Name, NewName, Status }.Where(s => s is not null));

    /// <summary>The colour of a status of the list.</summary>
    /// <param name="status">The status.</param>
    /// <returns>Its tone.</returns>
    private static RowTone ToneOf(PlanStatus status) => status switch
    {
        PlanStatus.WillRename => RowTone.Go,
        PlanStatus.WillRenameByUncertainDate => RowTone.Unsure,
        PlanStatus.HasPrefix => RowTone.Neutral,
        _ => RowTone.Warning,
    };
}
