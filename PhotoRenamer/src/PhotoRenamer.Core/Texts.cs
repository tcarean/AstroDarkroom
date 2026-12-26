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

    /// <summary>What happens to a photo, as the list says it before the rename (R-007).</summary>
    /// <param name="status">The photo's status.</param>
    /// <returns>A few words, without a full stop.</returns>
    internal static string Status(PlanStatus status) => status switch
    {
        PlanStatus.WillRename => T("Will be renamed", "Se redenumeste"),
        PlanStatus.WillRenameByUncertainDate => T("Will be renamed, the date is not certain", "Se redenumeste, data nu e sigura"),
        PlanStatus.HasPrefix => T("Already has the prefix", "Are deja prefixul"),
        PlanStatus.NoDate => T("Has no date", "Nu are nicio data"),
        PlanStatus.NameTaken => T("The new name is already taken", "Numele nou exista deja"),
        PlanStatus.XmpNameTaken => T("The new .xmp name is already taken", "Numele nou al .xmp exista deja"),
        PlanStatus.NameTooLong => T("The new name is too long", "Numele nou e prea lung"),
        _ => throw new ArgumentOutOfRangeException(nameof(status)),
    };

    /// <summary>Where a photo's date comes from, for the tooltip of one that is not certain (R-004).</summary>
    /// <param name="source">The date's source.</param>
    /// <returns>Two sentences, or null for a date the camera wrote.</returns>
    internal static string? WhereFrom(DateSource source) => source switch
    {
        DateSource.DateTime => T(
            "The photo does not say when it was taken. This is the date written in it when it was last saved.",
            "Poza nu spune cand a fost facuta. Asta e data scrisa in ea la ultima salvare."),
        DateSource.FileModified => T(
            "The photo does not say when it was taken. This is when the file was last modified.",
            "Poza nu spune cand a fost facuta. Asta e data la care s-a modificat fisierul."),
        DateSource.None => T(
            "The photo does not say when it was taken, and the file has no date that can be used.",
            "Poza nu spune cand a fost facuta, iar fisierul nu are o data buna de folosit."),
        _ => null,
    };

    /// <summary>The counts under the list, before the rename (R-007).</summary>
    /// <param name="plan">The list.</param>
    /// <returns>Two sentences.</returns>
    internal static string Summary(RenamePlan plan)
    {
        int go = plan.ToRename, uncertain = plan.ByUncertainDate, has = plan.WithPrefix, cannot = plan.CannotRename;
        var parts = new List<string>
        {
            T(Int(go) + " will be renamed", Int(go) + (go == 1 ? " se redenumeste" : " se redenumesc"))
            + (uncertain == 0 ? "" : T(" (" + Int(uncertain) + " by an uncertain date)", " (" + Int(uncertain) + " cu data nesigura)")),
        };
        if (has > 0)
        {
            parts.Add(T(Int(has) + (has == 1 ? " already has the prefix" : " already have the prefix"),
                        Int(has) + (has == 1 ? " are deja prefixul" : " au deja prefixul")));
        }

        if (cannot > 0)
        {
            parts.Add(T(Int(cannot) + " cannot be renamed, first in the list",
                        Int(cannot) + (cannot == 1 ? " nu se poate redenumi, prima in lista" : " nu se pot redenumi, primele in lista")));
        }

        return T("In the folder: ", "In folder: ") + Photos(plan.Rows.Count) + ". " + string.Join(", ", parts) + ".";
    }

    /// <summary>How many files are not photos and keep their names (R-002).</summary>
    /// <param name="n">The count; 0 or more.</param>
    /// <returns>One sentence, or an empty text when there is none.</returns>
    internal static string OtherFiles(int n) => n switch
    {
        0 => "",
        1 => T("1 file that is not a photo is left alone.", "1 fisier care nu e poza ramane neatins."),
        _ => T(Int(n) + " files that are not photos are left alone.", RoCount(n) + " fisiere care nu sunt poze raman neatinse."),
    };

    /// <summary>The rename button (R-007).</summary>
    /// <param name="n">The photos it will rename; 0 or more.</param>
    /// <returns>The button's text, with the count when there is one.</returns>
    internal static string RenameButton(int n) => T("Rename", "Redenumeste") + (n == 0 ? "" : " " + Photos(n));

    /// <summary>Why a typed text cannot be a prefix (R-005).</summary>
    /// <param name="problem">What is wrong with it.</param>
    /// <returns>The reason, or an empty text for none.</returns>
    internal static string Problem(PrefixProblem problem) => problem switch
    {
        PrefixProblem.Empty => T("Type a text.", "Scrie un text."),
        PrefixProblem.ForbiddenCharacter => T("A file name cannot hold any of ", "Un nume de fisier nu poate avea ")
                                            + string.Join(' ', Prefix.Forbidden.AsEnumerable()),
        PrefixProblem.ControlCharacter => T("A file name cannot hold a control character, such as a tab",
                                            "Un nume de fisier nu poate avea un caracter de control, cum e tab"),
        _ => "",
    };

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
