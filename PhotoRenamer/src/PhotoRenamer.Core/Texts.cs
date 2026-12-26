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

    /// <summary>What a folder without photos holds, and where the photos may be (R-002).</summary>
    /// <param name="files">The files in it; 0 or more.</param>
    /// <param name="folders">The folders in it; 0 or more.</param>
    /// <returns>One sentence, and a second one when there are folders to look into.</returns>
    internal static string WithoutPhotos(int files, int folders)
    {
        if (files == 0 && folders == 0)
        {
            return T("The folder is empty.", "Folderul e gol.");
        }

        string inFolders = folders == 0 ? "" : Count(folders, "folder", "folders", "folder", "foldere") + T(" and ", " si ");
        string holds = T("It holds ", "Are ") + inFolders + (files == 0
            ? T("no file.", "niciun fisier.")
            : Count(files, "file", "files", "fisier", "fisiere")
              + (files == 1 ? T(", which is not a photo.", ", dar nu e poza.") : T(", none of them a photo.", ", dar niciunul nu e poza.")));
        return folders == 0 ? holds : holds + " " + T(
            "PhotoRenamer does not look inside the folders of the one you choose: choose the one that holds the photos themselves.",
            "PhotoRenamer nu se uita in folderele din cel ales: alege-l pe cel in care sunt chiar pozele.");
    }

    /// <summary>Why a folder could not be read (R-002).</summary>
    /// <param name="error">What reading it threw.</param>
    /// <returns>One sentence.</returns>
    internal static string Unreadable(Exception error) => error switch
    {
        DirectoryNotFoundException => T("It is no longer there.", "Nu mai exista."),
        UnauthorizedAccessException => T("Windows does not let you look into it.", "Windows nu te lasa sa te uiti in el."),
        _ => T("Windows says: ", "Windows spune: ") + error.Message,
    };

    /// <summary>How many photos of all are done: <c>212 of 430</c> (R-012).</summary>
    /// <param name="progress">The two counts.</param>
    /// <returns>The text.</returns>
    internal static string Progress(PhotoProgress progress) => Int(progress.Done) + T(" of ", " din ") + Int(progress.Total);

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
        PrefixProblem.DeviceName => T("Windows keeps the name before the dot for a device",
                                      "Windows pastreaza numele dinaintea punctului pentru un dispozitiv"),
        _ => "",
    };

    /// <summary>How many photos got the name they should have, and how many did not (R-010).</summary>
    /// <param name="result">What a rename, or putting the old names back, left.</param>
    /// <returns>A few words, without a full stop.</returns>
    internal static string Headline(RenameResult result)
    {
        int ok = result.Succeeded, bad = result.Failed;
        string done = result.IsPutBack
            ? Photos(ok) + T(ok == 1 ? " has its old name back" : " have their old names back", ok == 1 ? " are din nou numele vechi" : " au din nou numele vechi")
            : Photos(ok) + T(" renamed", ok == 1 ? " redenumita" : " redenumite");
        string english = !result.IsPutBack ? " could not be" : bad == 1 ? " does not" : " do not";
        return bad == 0 ? done
            : done + T(", " + Int(bad) + english, ", " + Int(bad) + (bad == 1 ? " nu s-a putut" : " nu s-au putut"));
    }

    /// <summary>What happened to a photo, as the list says it after the rename (R-010).</summary>
    /// <param name="result">The photo's row.</param>
    /// <returns>A few words, without a full stop; with the reason for a photo that kept its name.</returns>
    internal static string Status(PhotoResult result) => result.Outcome switch
    {
        Outcome.Untouched => Status(result.Planned.Status),
        Outcome.Renamed => T("Renamed", "Redenumita"),
        Outcome.HalfRenamed => result.HasNewName
            ? T("Renamed, but its .xmp file was not", "Redenumita, dar fisierul .xmp nu")
            : T("Not renamed, but its .xmp file was", "Neredenumita, dar fisierul .xmp da"),
        Outcome.PutBack => T("Has its old name back", "Are din nou numele vechi"),
        // The reason that R-008 words as a sentence of its own.
        Outcome.NotRenamed when result.Failure == RenameFailure.NameTaken => Status(result.OnXmp ? PlanStatus.XmpNameTaken : PlanStatus.NameTaken),
        Outcome.NotPutBack when result.Failure == RenameFailure.NameTaken => result.OnXmp
            ? T("The old .xmp name is already taken", "Numele vechi al .xmp exista deja")
            : T("The old name is already taken", "Numele vechi exista deja"),
        Outcome.NotRenamed => T("Not renamed: ", "Neredenumita: ") + Reason(result),
        Outcome.NotPutBack => T("Not put back: ", "Nu s-a putut: ") + Reason(result),
        _ => throw new ArgumentOutOfRangeException(nameof(result)),
    };

    /// <summary>Why a photo kept its name (R-008).</summary>
    /// <param name="result">The photo's row, with a failure.</param>
    /// <returns>The end of a sentence, without a full stop.</returns>
    private static string Reason(PhotoResult result) => result.Failure switch
    {
        RenameFailure.OpenElsewhere => result.OnXmp
            ? T(".xmp open in another program", ".xmp e deschis in alt program")
            : T("open in another program", "e deschisa in alt program"),
        RenameFailure.Gone => result.OnXmp
            ? T(".xmp no longer in the folder", ".xmp nu mai e in folder")
            : T("no longer in the folder", "nu mai e in folder"),
        RenameFailure.WriteProtected => T("the card is read-only", "cardul e protejat la scriere"),
        RenameFailure.AccessDenied => T("Windows does not allow it", "Windows nu da voie"),
        RenameFailure.Stopped => T("stopped", "oprita"),
        _ => T("Windows error ", "eroarea Windows ") + WindowsError(result.WindowsError),
    };

    /// <summary>A Windows error as people look it up: <c>31</c>, or <c>0x80131620</c> for one that has no such number.</summary>
    /// <param name="hresult">The HRESULT of the exception.</param>
    /// <returns>The number.</returns>
    private static string WindowsError(int hresult)
        => (uint)hresult >> 16 == 0x8007 ? Int(hresult & 0xFFFF) : "0x" + hresult.ToString("X8", CultureInfo.InvariantCulture);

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
