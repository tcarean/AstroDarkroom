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

using static PhotoRenamer.Core.Ui;

namespace PhotoRenamer.Wpf;

/// <summary>A third-party component as the About window lists it.</summary>
/// <param name="Name">The component's name.</param>
/// <param name="Role">What it does in the program, in the window's language.</param>
/// <param name="Licence">Its licence.</param>
/// <param name="Copyright">Its copyright line.</param>
/// <param name="Url">The address of its project.</param>
public sealed record ComponentRow(string Name, string Role, string Licence, string Copyright, string Url);

/// <summary>
/// The About window's texts (R-013): the banner, the copyright, the GPL notice and the components
/// come from the core, so the window cannot say something else.
/// </summary>
// CA1822: XAML binds these, and a binding needs instance members.
#pragma warning disable CA1822
public sealed class AboutViewModel
{
    /// <summary>The window's texts, with the components in the language of the moment it is made.</summary>
    public AboutViewModel()
    {
        Components = ThirdParty.Components.Select(c => new ComponentRow(c.Name, c.Role, c.Licence, c.Copyright, c.Url)).ToList();
    }

    public string Title => T("About PhotoRenamer", "Despre PhotoRenamer");

    public string Name => VersionInfo.Name;

    public string Tagline => T("Puts the day or a text in front of the names of the photos in a folder.",
                               "Pune ziua sau un text in fata numelor pozelor dintr-un folder.");

    public string Banner => VersionInfo.Banner;

    public string Copyright => VersionInfo.Copyright;

    public string LicenceHeading => T("LICENCE", "LICENTA");

    /// <summary>The notice GPLv3 section 5(d) asks a program that shows legal notices to show.</summary>
    public string Warranty => LicenseInfo.Warranty;

    public string LicenceUrl => LicenseInfo.Url;

    public string LicenceName => LicenseInfo.Name;

    public string ComponentsHeading => T("THIRD-PARTY COMPONENTS", "COMPONENTE TERTE");

    public string ComponentsNote => T("Each licence's whole text is in ", "Textul intreg al fiecarei licente e in ") + ThirdParty.NoticesFile
                                    + T(", beside the program.", ", langa program.");

    /// <summary>The components the program ships, one row each.</summary>
    public IReadOnlyList<ComponentRow> Components { get; }
}
#pragma warning restore CA1822
