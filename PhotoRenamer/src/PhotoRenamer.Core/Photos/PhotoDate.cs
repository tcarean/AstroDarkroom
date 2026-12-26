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

/// <summary>Where a photo's date comes from, in the order they are tried (R-003).</summary>
internal enum DateSource
{
    /// <summary>The EXIF field <c>DateTimeOriginal</c>, written by the camera when the photo was taken.</summary>
    DateTimeOriginal,

    /// <summary>The EXIF field <c>DateTimeDigitized</c>, written by the camera when the photo was taken.</summary>
    DateTimeDigitized,

    /// <summary>The EXIF field <c>DateTime</c>, which programs may change when they save.</summary>
    DateTime,

    /// <summary>The file's modified date, as Windows shows it.</summary>
    FileModified,

    /// <summary>The photo has none of the dates.</summary>
    None,
}

/// <summary>A photo's date, with where it comes from (R-003).</summary>
/// <param name="Taken">The date and time, with no time zone; null when the photo has none.</param>
/// <param name="Source">Where it comes from; <see cref="DateSource.None"/> exactly when <paramref name="Taken"/> is null.</param>
/// <param name="Why">Why a source before <paramref name="Source"/> was passed over, in English, for the log; null for a certain date.</param>
internal sealed record PhotoDate(DateTime? Taken, DateSource Source, string? Why)
{
    /// <summary>The first year a camera's date is taken for real (R-003, R-006).</summary>
    internal const int FirstYear = 1990;

    /// <summary>True when the camera wrote the date as it took the photo; false for the two dates that may be of a later save, and for none.</summary>
    internal bool IsCertain => Source is DateSource.DateTimeOriginal or DateSource.DateTimeDigitized;

    /// <summary>True for a date that may be of a later save: the photo is renamed by it, marked in the list.</summary>
    internal bool IsUncertain => Source is DateSource.DateTime or DateSource.FileModified;
}
