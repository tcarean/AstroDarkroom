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

using System.Text.Json;
using System.Text.RegularExpressions;
using PhotoRenamer.Core;

namespace PhotoRenamer.Tests;

/// <summary>
/// The list of components written by others cannot lag behind what the program ships (R-013): it
/// is held to the packages the core's lock file resolves, transitive ones included, and to
/// THIRD-PARTY-NOTICES.md, which carries each licence's whole text. After the CopyWcs project's.
/// </summary>
public partial class ThirdPartyTests
{
    /// <summary>
    /// Every package the core ships, with its version: the lock file's, so a package that another
    /// one brings in (XmpCore by MetadataExtractor) is not forgotten.
    /// </summary>
    private static Dictionary<string, string> ShippedPackages()
    {
        string path = Path.Combine(TestData.FindRepoRoot(), "src", "PhotoRenamer.Core", "packages.lock.json");
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        return doc.RootElement.GetProperty("dependencies").GetProperty("net10.0").EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value.GetProperty("resolved").GetString()!, StringComparer.Ordinal);
    }

    private static string Notices() => File.ReadAllText(Path.Combine(TestData.FindRepoRoot(), "THIRD-PARTY-NOTICES.md"));

    [Fact]
    public void R013_EveryPackageTheProgramShipsIsListedExactlyOnce()
    {
        string[] shipped = ShippedPackages().Keys.OrderBy(p => p, StringComparer.Ordinal).ToArray();
        string[] claimed = ThirdParty.Components.SelectMany(c => c.Packages).OrderBy(p => p, StringComparer.Ordinal).ToArray();

        Assert.NotEmpty(shipped);
        Assert.Equal(shipped, claimed);
    }

    [Fact]
    public void R013_TheNoticesHaveASectionForEveryComponentWithItsPackagesAndCopyright()
    {
        Dictionary<string, string> shipped = ShippedPackages();
        foreach (ThirdPartyComponent c in ThirdParty.Components)
        {
            string section = Assert.Single(Sections(Notices()), s => s.StartsWith("## " + c.Name + "\n", StringComparison.Ordinal));
            Assert.All(c.Packages, p => Assert.Contains($"`{p}` {shipped[p]}", section, StringComparison.Ordinal));
            Assert.Contains("- Licence: " + c.Licence, section, StringComparison.Ordinal);
            Assert.Contains(c.Copyright, section, StringComparison.Ordinal);
            Assert.Contains("**Compatibility.**", section, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void R013_EveryComponentSaysItsRoleInBothLanguagesItsLicenceAndItsAddress()
    {
        IReadOnlyList<ThirdPartyComponent> romanian = ThirdParty.Components;
        using IDisposable english = Ui.Use(UiLanguage.English);
        IReadOnlyList<ThirdPartyComponent> inEnglish = ThirdParty.Components;

        Assert.Equal(romanian.Count, inEnglish.Count);
        for (int i = 0; i < romanian.Count; i++)
        {
            Assert.False(string.IsNullOrWhiteSpace(romanian[i].Role));
            Assert.NotEqual(romanian[i].Role, inEnglish[i].Role);
            Assert.False(string.IsNullOrWhiteSpace(romanian[i].Licence));
            Assert.False(string.IsNullOrWhiteSpace(romanian[i].Copyright));
            Assert.StartsWith("https://", romanian[i].Url, StringComparison.Ordinal);
        }
    }

    /// <summary>The example of R-013.</summary>
    [Fact]
    public void R013_NLogIsListedAsBsd3ClauseWithItsAddress()
    {
        ThirdPartyComponent nlog = Assert.Single(ThirdParty.Components, c => c.Name == "NLog");
        Assert.Equal("BSD-3-Clause", nlog.Licence);
        Assert.Equal("https://nlog-project.org/", nlog.Url);

        // The BSD terms ask for the conditions and the disclaimer, not only the copyright line.
        string section = Assert.Single(Sections(Notices()), s => s.StartsWith("## NLog\n", StringComparison.Ordinal));
        Assert.Contains("> " + nlog.Copyright, section, StringComparison.Ordinal);
        Assert.Contains("> * Redistributions in binary form must reproduce the above copyright notice,", section, StringComparison.Ordinal);
        Assert.Contains("> THE POSSIBILITY OF SUCH DAMAGE.", section, StringComparison.Ordinal);
    }

    /// <summary>The licence's words, in both languages (GPLv3 section 5(d)).</summary>
    [Fact]
    public void R013_TheLicenceNoticeSaysNoWarrantyInBothLanguages()
    {
        Assert.Contains("FARA NICIO GARANTIE", LicenseInfo.Warranty, StringComparison.Ordinal);
        Assert.Contains("GPLv3", LicenseInfo.Warranty, StringComparison.Ordinal);
        Assert.Contains("LICENSE", LicenseInfo.Warranty, StringComparison.Ordinal);
        Assert.Equal("https://www.gnu.org/licenses/gpl-3.0.html", LicenseInfo.Url);
        using IDisposable english = Ui.Use(UiLanguage.English);
        Assert.Contains("ABSOLUTELY NO WARRANTY", LicenseInfo.Warranty, StringComparison.Ordinal);
    }

    /// <summary>The file's sections, each from its <c>## </c> heading to the next one.</summary>
    private static IEnumerable<string> Sections(string notices)
        => SectionStart().Split(notices.ReplaceLineEndings("\n")).Where(s => s.StartsWith("## ", StringComparison.Ordinal));

    [GeneratedRegex(@"^(?=## )", RegexOptions.Multiline)]
    private static partial Regex SectionStart();
}
