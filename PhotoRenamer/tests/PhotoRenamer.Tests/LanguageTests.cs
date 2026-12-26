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

/// <summary>
/// The interface language (R-011): how <c>--lang</c> is read, English when it is absent, the
/// message for a value not understood, and the counts as each language writes them.
/// </summary>
public class LanguageTests
{
    [Theory]
    [InlineData("--lang", "ro")]
    [InlineData("--lang=ro")]
    [InlineData("--LANG", "RO")]
    [InlineData("--lang=Ro")]
    public void R011_BothFormsInAnyCaseNameRomanian_BeforeAndAfterTheFolder(params string[] form)
    {
        foreach (string[] args in new[] { [@"E:\Poze", .. form], (string[])[.. form, @"E:\Poze"] })
        {
            LanguageArgument lang = LanguageArgument.Extract(args);

            Assert.Equal(UiLanguage.Romanian, lang.Language);
            Assert.Null(lang.BadValue);
            Assert.Equal([@"E:\Poze"], lang.Rest);
        }
    }

    [Fact]
    public void R011_TheLastLangCounts_AndItsValueIsNeverTheFolder()
    {
        LanguageArgument lang = LanguageArgument.Extract(["--lang", "ro", @"E:\Poze", "--lang=en"]);
        Assert.Equal(UiLanguage.English, lang.Language);
        Assert.Equal([@"E:\Poze"], lang.Rest);

        // The last one counts even when it is the one not understood.
        LanguageArgument badLast = LanguageArgument.Extract(["--lang", "ro", "--lang", "fr"]);
        Assert.Null(badLast.Language);
        Assert.Equal("fr", badLast.BadValue);

        // The spaced form takes the next argument as its value, whatever it is.
        LanguageArgument swallowed = LanguageArgument.Extract(["--lang", @"E:\Poze"]);
        Assert.Null(swallowed.Language);
        Assert.Equal(@"E:\Poze", swallowed.BadValue);
        Assert.Empty(swallowed.Rest);
    }

    [Fact]
    public void R011_WithoutLangTheWindowIsEnglish()
    {
        LanguageArgument lang = LanguageArgument.Extract([@"E:\Poze"]);
        Assert.Null(lang.Language);
        Assert.Null(lang.BadValue);
        Assert.Equal([@"E:\Poze"], lang.Rest);

        // The program's default; the test assembly itself runs in Romanian (RomanianByDefault).
        Assert.Equal(UiLanguage.English, Ui.StartupDefault);
    }

    [Fact]
    public void R011_AValueNotUnderstoodIsSaidInEnglish()
    {
        Assert.Equal("--lang expects en or ro, got 'fr'", LanguageArgument.BadValueMessage("fr"));

        LanguageArgument none = LanguageArgument.Extract(["--lang"]);
        Assert.Equal("", none.BadValue);
        Assert.Equal("--lang expects a language, en or ro, and got nothing", LanguageArgument.BadValueMessage(none.BadValue!));
    }

    [Theory]
    [InlineData(0, "0 poze", "0 photos")]
    [InlineData(1, "1 poza", "1 photo")]
    [InlineData(2, "2 poze", "2 photos")]
    [InlineData(19, "19 poze", "19 photos")]
    [InlineData(20, "20 de poze", "20 photos")]
    [InlineData(31, "31 de poze", "31 photos")]
    [InlineData(100, "100 de poze", "100 photos")]
    [InlineData(101, "101 poze", "101 photos")]
    [InlineData(119, "119 poze", "119 photos")]
    [InlineData(120, "120 de poze", "120 photos")]
    [InlineData(1000, "1000 de poze", "1000 photos")]
    public void R011_ARomanianCountTakesDeFrom20OnByItsLastTwoDigits(int n, string romanian, string english)
    {
        Assert.Equal(romanian, Texts.Photos(n));
        using (Ui.Use(UiLanguage.English))
        {
            Assert.Equal(english, Texts.Photos(n));
        }

        Assert.Equal(romanian, Texts.Photos(n));   // the scope is closed
    }
}
