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

using PhotoRenamer.Core;

namespace PhotoRenamer.Tests;

/// <summary>The prefix (R-004, R-005), the photos that already have it (R-006) and the list before
/// the rename (R-007), all in memory.</summary>
public class RenamePlanTests
{
    private static readonly PhotoDate Certain = new(new DateTime(2026, 8, 12, 23, 50, 0), DateSource.DateTimeOriginal, null);

    private static Photo A(string name, PhotoDate? date = null, params string[] xmp) => new(name, date ?? Certain, xmp);

    /// <summary>A folder with the photos given and, beside them, the other names given.</summary>
    private static PhotoFolder Folder(Photo[] photos, params string[] others)
        => new(@"E:\Poze", photos.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToArray(),
               photos.SelectMany(p => p.Xmp.Prepend(p.Name)).Concat(others).ToHashSet(StringComparer.OrdinalIgnoreCase), others.Length, 0);

    private static Prefix Text(string typed) => Assert.IsType<Prefix>(Prefix.FromText(typed, out _));

    private static PlannedPhoto Only(Photo photo, Prefix prefix, params string[] others) => Assert.Single(new RenamePlan(Folder([photo], others), prefix).Rows);

    private static string? NewName(PlannedPhoto row) => row.Prefix is null ? null : row.Prefix + row.Photo.Name;

    // ---------------------------------------------------------------- R-004: the day

    [Fact]
    public void R004_APhotoTakenAfterMidnightGetsTheNextDay()
    {
        var before = new PhotoDate(new DateTime(2026, 8, 12, 23, 50, 0), DateSource.DateTimeOriginal, null);
        var after = new PhotoDate(new DateTime(2026, 8, 13, 0, 5, 0), DateSource.DateTimeOriginal, null);

        var plan = new RenamePlan(Folder([A("DSC_0160.NEF", before), A("DSC_0161.NEF", after)]), Prefix.Day);

        Assert.Equal(["20260812_DSC_0160.NEF", "20260813_DSC_0161.NEF"], plan.Rows.Select(NewName));
        Assert.All(plan.Rows, r => Assert.Equal(PlanStatus.WillRename, r.Status));
    }

    [Theory]
    [InlineData("DateTime", "Poza nu spune cand a fost facuta. Asta e data scrisa in ea la ultima salvare.")]
    [InlineData("FileModified", "Poza nu spune cand a fost facuta. Asta e data la care s-a modificat fisierul.")]
    public void R004_AnUncertainDateRenamesThePhotoAndSaysSo(string source, string tip)
    {
        var date = new PhotoDate(new DateTime(2026, 9, 3, 21, 14, 0), Enum.Parse<DateSource>(source), "no EXIF");

        PlannedPhoto row = Only(A("Panorama.jpg", date), Prefix.Day);

        Assert.Equal("20260903_Panorama.jpg", NewName(row));
        Assert.Equal("Se redenumeste, data nu e sigura", Texts.Status(row.Status));
        Assert.Equal(tip, Texts.WhereFrom(date.Source));
        Assert.Null(Texts.WhereFrom(DateSource.DateTimeOriginal));
        Assert.Null(Texts.WhereFrom(DateSource.DateTimeDigitized));
    }

    [Fact]
    public void R004_OnlyAPhotoWithNoDateAtAllIsNotRenamed()
    {
        PlannedPhoto row = Only(A("a.jpg", new PhotoDate(null, DateSource.None, "no EXIF")), Prefix.Day);

        Assert.Null(NewName(row));
        Assert.True(row.CannotBeRenamed);
        Assert.Equal("Nu are nicio data", Texts.Status(row.Status));
    }

    // ---------------------------------------------------------------- R-005: a text

    [Theory]
    [InlineData("sesiunea1")]
    [InlineData("sesiunea1_")]
    [InlineData("  sesiunea1  ")]
    [InlineData(" sesiunea1_ ")]
    public void R005_TheTextGetsOneUnderscoreAndLosesTheSpacesAtItsEnds(string typed)
    {
        Assert.Equal("sesiunea1_DSC_0141.NEF", NewName(Only(A("DSC_0141.NEF"), Text(typed))));
    }

    [Fact]
    public void R005_TheTextAppliesToEveryPhotoWhateverItsDate()
    {
        Photo[] photos =
        [
            A("a.jpg"),
            A("b.jpg", new PhotoDate(new DateTime(2026, 9, 3), DateSource.FileModified, "no EXIF")),
            A("c.jpg", new PhotoDate(null, DateSource.None, "no EXIF")),
        ];

        var plan = new RenamePlan(Folder(photos), Text("vara la mare"));

        Assert.Equal(["vara la mare_a.jpg", "vara la mare_b.jpg", "vara la mare_c.jpg"], plan.Rows.Select(NewName));
        Assert.All(plan.Rows, r => Assert.Equal(PlanStatus.WillRename, r.Status));
        Assert.Equal(0, plan.ByUncertainDate);
    }

    [Theory]
    [InlineData("", "Empty", "Scrie un text.")]
    [InlineData("   ", "Empty", "Scrie un text.")]
    [InlineData("_", "Empty", "Scrie un text.")]
    [InlineData(" __ ", "Empty", "Scrie un text.")]
    [InlineData("tabara/2026", "ForbiddenCharacter", "Un nume de fisier nu poate avea \\ / : * ? \" < > |")]
    [InlineData("a\tb", "ControlCharacter", "Un nume de fisier nu poate avea un caracter de control, cum e tab")]
    public void R005_ATextThatCannotBeInANameIsRefusedWithTheReason(string typed, string problem, string words)
    {
        Assert.Null(Prefix.FromText(typed, out PrefixProblem found));
        Assert.Equal(problem, found.ToString());
        Assert.Equal(words, Texts.Problem(found));
    }

    /// <summary>What Windows reads as a device, whatever follows the first dot: a photo renamed so would
    /// go to the device and be lost.</summary>
    [Theory]
    [InlineData("nul.")]
    [InlineData("nul. camp")]
    [InlineData("  NUL .x")]
    [InlineData("nul._")]
    [InlineData("con.a.b")]
    [InlineData("Prn.")]
    [InlineData("aux.1")]
    [InlineData("com1.")]
    [InlineData("LPT9.")]
    [InlineData("com\u00B9.")]
    [InlineData("lpt\u00B3.")]
    [InlineData("conin$.")]
    [InlineData("conout$.")]
    public void R005_ATextThatNamesADeviceIsRefused(string typed)
    {
        Assert.Null(Prefix.FromText(typed, out PrefixProblem problem));
        Assert.Equal("DeviceName", problem.ToString());
        Assert.Equal("Windows pastreaza numele dinaintea punctului pentru un dispozitiv", Texts.Problem(problem));
    }

    /// <summary>A device's name without a dot after it, or as a part of a word, is a text like any other.</summary>
    [Theory]
    [InlineData("nul")]
    [InlineData("con_")]
    [InlineData("null.")]
    [InlineData("a.nul.b")]
    [InlineData("com10.")]
    [InlineData("com0.")]
    [InlineData("aux-1.2")]
    [InlineData(".nul")]
    [InlineData("com.")]
    public void R005_ATextThatOnlyLooksLikeADeviceIsTaken(string typed)
    {
        Prefix prefix = Text(typed);
        // Windows agrees: the new name stays in the folder.
        string path = Path.Combine(@"E:\Poze", prefix.Text + "DSC_0141.NEF");
        Assert.Equal(path, Path.GetFullPath(path));
    }

    /// <summary>Each character the message names is refused, and they are all of those Windows itself refuses.</summary>
    [Fact]
    public void R005_EveryCharacterWindowsRefusesIsRefused()
    {
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            Assert.Null(Prefix.FromText("a" + c + "b", out PrefixProblem problem));
            Assert.Equal(char.IsControl(c) ? PrefixProblem.ControlCharacter : PrefixProblem.ForbiddenCharacter, problem);
        }

        Assert.Equal(Path.GetInvalidFileNameChars().Where(c => !char.IsControl(c)).Order(), Prefix.Forbidden.Order());
        Assert.NotNull(Prefix.FromText("tab\u0103ra 2026, ziua 1 (a)", out _));
    }

    // ---------------------------------------------------------------- R-006: the prefix is already there

    [Theory]
    [InlineData("20260812_DSC_0139.NEF", true)]
    [InlineData("19900101_a.jpg", true)]             // any date from 1990 on, not only the photo's own day
    [InlineData("20240229_a.jpg", true)]
    [InlineData("20260404_191314.jpg", true)]        // an Android phone's own name
    [InlineData("20261345_a.jpg", false)]            // no month 13
    [InlineData("20250229_a.jpg", false)]
    [InlineData("19891231_a.jpg", false)]
    [InlineData("20260812DSC_0139.NEF", false)]
    [InlineData("20260812-DSC_0139.NEF", false)]
    [InlineData("2026081_a.jpg", false)]
    [InlineData("20260812.jpg", false)]
    [InlineData("DSC_0139.NEF", false)]
    [InlineData("\u0662\u0660\u0662\u0666\u0660\u0668\u0661\u0662_a.jpg", false)]   // digits of another script
    public void R006_WithTheDayAnyDateAtTheStartIsThePrefix(string name, bool has)
    {
        PlannedPhoto row = Only(A(name), Prefix.Day);

        Assert.Equal(has ? PlanStatus.HasPrefix : PlanStatus.WillRename, row.Status);
        Assert.Equal(has ? null : "20260812_" + name, NewName(row));
    }

    [Fact]
    public void R006_WithATextTheNameMustStartWithItLetterCaseIgnored()
    {
        Assert.Equal("sesiunea1_20260812_DSC_0139.NEF", NewName(Only(A("20260812_DSC_0139.NEF"), Text("sesiunea1"))));
        Assert.Equal(PlanStatus.HasPrefix, Only(A("SESIUNEA1_a.jpg"), Text("sesiunea1")).Status);
        Assert.Equal(PlanStatus.WillRename, Only(A("sesiunea10_a.jpg"), Text("sesiunea1")).Status);
        Assert.Equal("Are deja prefixul", Texts.Status(PlanStatus.HasPrefix));
    }

    /// <summary>A photo that has the prefix keeps its name even when it has no date.</summary>
    [Fact]
    public void R006_APhotoWithThePrefixNeedsNoDate()
    {
        Assert.Equal(PlanStatus.HasPrefix, Only(A("20260812_a.jpg", new PhotoDate(null, DateSource.None, "no EXIF")), Prefix.Day).Status);
    }

    // ---------------------------------------------------------------- R-007: the list

    /// <summary>The example of R-007, the mockup's folder.</summary>
    [Fact]
    public void R007_TheMockupsFolderGivesItsListItsCountsAndItsButton()
    {
        var plan = new RenamePlan(MockupFolder.InMemory(), Prefix.Day);

        Assert.Equal(31, plan.Rows.Count);
        Assert.Equal("In folder: 31 de poze. 27 se redenumesc (1 cu data nesigura), 3 au deja prefixul, 1 nu se poate redenumi, prima in lista.",
                     Texts.Summary(plan));
        Assert.Equal("Redenumeste 27 de poze", Texts.RenameButton(plan.ToRename));
        Assert.Equal("2 fisiere care nu sunt poze raman neatinse.", Texts.OtherFiles(plan.Folder.OtherFiles));

        Assert.Equal(("DSC_0143.JPG", PlanStatus.NameTaken), (plan.Rows[0].Photo.Name, plan.Rows[0].Status));
        Assert.Equal(("Panorama.jpg", PlanStatus.WillRenameByUncertainDate), (plan.Rows[1].Photo.Name, plan.Rows[1].Status));
        string[] rest = plan.Rows.Skip(2).Select(r => r.Photo.Name).ToArray();
        Assert.Equal(rest.Order(StringComparer.OrdinalIgnoreCase), rest);
        Assert.Equal("20260812_DSC_0160.NEF", NewName(plan.Rows.Single(r => r.Photo.Name == "DSC_0160.NEF")));
        Assert.Equal("20260813_DSC_0161.NEF", NewName(plan.Rows.Single(r => r.Photo.Name == "DSC_0161.NEF")));

        using IDisposable english = Ui.Use(UiLanguage.English);
        Assert.Equal("In the folder: 31 photos. 27 will be renamed (1 by an uncertain date), 3 already have the prefix, 1 cannot be renamed, first in the list.",
                     Texts.Summary(plan));
        Assert.Equal("Rename 27 photos", Texts.RenameButton(plan.ToRename));
        Assert.Equal("2 files that are not photos are left alone.", Texts.OtherFiles(plan.Folder.OtherFiles));
    }

    /// <summary>The photos that cannot be renamed come first, whatever the reason, then the uncertain
    /// dates, then the others, each group by name.</summary>
    [Fact]
    public void R007_ThePhotosThatCannotBeRenamedComeFirst()
    {
        var none = new PhotoDate(null, DateSource.None, "no EXIF");
        var file = new PhotoDate(new DateTime(2026, 9, 3), DateSource.FileModified, "no EXIF");
        string tooLong = new string('y', 243) + ".jpg";   // 247 and the 9 of the prefix: 256
        Photo[] photos =
        [
            A("a.jpg"), A("20260812_b.jpg"), A("b.jpg"), A("c.jpg", file), A("B2.jpg", file), A("x.jpg", none), A(tooLong), A("20200101_z.jpg", none), A("m.jpg"),
        ];

        var plan = new RenamePlan(Folder(photos), Prefix.Day);

        Assert.Equal(
        [
            ("b.jpg", PlanStatus.NameTaken), ("x.jpg", PlanStatus.NoDate), (tooLong, PlanStatus.NameTooLong),
            ("B2.jpg", PlanStatus.WillRenameByUncertainDate), ("c.jpg", PlanStatus.WillRenameByUncertainDate),
            ("20200101_z.jpg", PlanStatus.HasPrefix), ("20260812_b.jpg", PlanStatus.HasPrefix), ("a.jpg", PlanStatus.WillRename), ("m.jpg", PlanStatus.WillRename),
        ], plan.Rows.Select(r => (r.Photo.Name, r.Status)));
        Assert.Equal((4, 2, 2, 3), (plan.ToRename, plan.ByUncertainDate, plan.WithPrefix, plan.CannotRename));
        Assert.Equal("In folder: 9 poze. 4 se redenumesc (2 cu data nesigura), 2 au deja prefixul, 3 nu se pot redenumi, primele in lista.", Texts.Summary(plan));
    }

    [Theory]
    [InlineData(246, false)]   // 9 + 246 = 255
    [InlineData(247, true)]
    public void R007_ANewNameOver255CharactersIsTooLong(int length, bool tooLong)
    {
        string name = new string('y', length - 4) + ".jpg";

        PlannedPhoto row = Only(A(name), Prefix.Day);

        Assert.Equal(tooLong ? PlanStatus.NameTooLong : PlanStatus.WillRename, row.Status);
        Assert.Equal(tooLong, NewName(row) is null);
        // The .xmp file's name is longer by four.
        Assert.Equal(length > 242 ? PlanStatus.NameTooLong : PlanStatus.WillRename, Only(A(name, null, name + ".xmp"), Prefix.Day).Status);
        Assert.Equal("Numele nou e prea lung", Texts.Status(PlanStatus.NameTooLong));
    }

    /// <summary>Letter case is ignored, and a folder of that name is in the way too.</summary>
    [Fact]
    public void R008_ANameTakenAtTheTimeOfTheListIsSaid()
    {
        PlannedPhoto row = Only(A("DSC_0143.JPG"), Prefix.Day, "20260812_dsc_0143.jpg");

        Assert.Equal(PlanStatus.NameTaken, row.Status);
        Assert.Null(NewName(row));
        Assert.Equal("Numele nou exista deja", Texts.Status(row.Status));
    }

    [Fact]
    public void R009_ATakenXmpNameKeepsThePhotosNameToo()
    {
        PlannedPhoto row = Only(A("IMG_7278.CR2", null, "IMG_7278.CR2.xmp"), Prefix.Day, "20260812_IMG_7278.CR2.xmp");

        Assert.Equal(PlanStatus.XmpNameTaken, row.Status);
        Assert.True(row.CannotBeRenamed);
        Assert.Equal("Numele nou al .xmp exista deja", Texts.Status(row.Status));
    }

    [Fact]
    public void R007_TheCountsReadWellForOneAndForNone()
    {
        var one = new RenamePlan(Folder([A("a.jpg"), A("20260812_b.jpg")], "x.txt"), Prefix.Day);
        var none = new RenamePlan(Folder([A("20260812_b.jpg")]), Prefix.Day);

        Assert.Equal("In folder: 2 poze. 1 se redenumeste, 1 are deja prefixul.", Texts.Summary(one));
        Assert.Equal("Redenumeste 1 poza", Texts.RenameButton(one.ToRename));
        Assert.Equal("1 fisier care nu e poza ramane neatins.", Texts.OtherFiles(1));
        Assert.Equal("20 de fisiere care nu sunt poze raman neatinse.", Texts.OtherFiles(20));
        Assert.Equal("", Texts.OtherFiles(0));
        Assert.Equal("In folder: 1 poza. 0 se redenumesc, 1 are deja prefixul.", Texts.Summary(none));
        Assert.Equal("Redenumeste", Texts.RenameButton(none.ToRename));
        using IDisposable english = Ui.Use(UiLanguage.English);
        Assert.Equal("In the folder: 2 photos. 1 will be renamed, 1 already has the prefix.", Texts.Summary(one));
        Assert.Equal("1 file that is not a photo is left alone.", Texts.OtherFiles(1));
        Assert.Equal("Rename", Texts.RenameButton(0));
    }

    /// <summary>Every status has words in both languages, and no two share them.</summary>
    [Fact]
    public void R007_EveryStatusHasItsOwnWordsInBothLanguages()
    {
        PlanStatus[] all = Enum.GetValues<PlanStatus>();
        string[] romanian = all.Select(Texts.Status).ToArray();
        using IDisposable english = Ui.Use(UiLanguage.English);
        string[] inEnglish = all.Select(Texts.Status).ToArray();

        Assert.Equal(all.Length * 2, romanian.Concat(inEnglish).Distinct().Count());
    }
}
