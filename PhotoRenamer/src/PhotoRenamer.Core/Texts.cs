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
using static PhotoRenamer.Core.Ui;

namespace PhotoRenamer.Core;

/// <summary>
/// The sentences the window shows that carry a count, a status or a reason, each in English and
/// in Romanian without diacritics (R-011). The window's fixed labels are in its XAML.
/// </summary>
internal static class Texts
{
    /// <summary>A count of photos: <c>1 photo</c>, <c>20 photos</c>; <c>1 poza</c>, <c>19 poze</c>, <c>20 de poze</c>.</summary>
    /// <param name="n">The count; 0 or more.</param>
    /// <returns>The count with its noun.</returns>
    internal static string Photos(int n) => Count(n, "photo", "photos", "poza", "poze");

    /// <summary>A count with its noun, as each language writes it.</summary>
    /// <param name="n">The count; 0 or more.</param>
    /// <param name="enOne">The English noun for one.</param>
    /// <param name="enMany">The English noun for any other count.</param>
    /// <param name="roOne">The Romanian noun for one.</param>
    /// <param name="roMany">The Romanian noun for any other count, <c>de</c> added before it from 20 on (<see cref="RoCount"/>).</param>
    /// <returns>The count with its noun.</returns>
    private static string Count(int n, string enOne, string enMany, string roOne, string roMany)
        => T(Int(n) + " " + (n == 1 ? enOne : enMany),
             n == 1 ? "1 " + roOne : RoCount(n) + " " + roMany);

    /// <summary>A whole number, invariant.</summary>
    /// <param name="n">The number.</param>
    /// <returns>The digits.</returns>
    private static string Int(int n) => n.ToString(CultureInfo.InvariantCulture);
}
