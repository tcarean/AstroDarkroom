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

// Version.cs - the tool's version, read from the assembly.
//
// THE SOURCE OF TRUTH is <Version> (and <Copyright>) in Directory.Build.props (ADR 0004).
// Hardcode nothing here: MSBuild turns <Version> into AssemblyInformationalVersion, and it is
// read from there. That way there is a single place to change.
//
// It is bumped BY HAND, per feature or fix.

using System.Reflection;

namespace ImageVisualCompare.Wpf;

/// <summary>
/// The program's name, version, copyright and licence page, the version and the copyright read
/// once from the assembly: what the status bar and the About window show.
/// </summary>
internal static class VersionInfo
{
    internal static string Value { get; } = Read();

    /// <summary>The program's name, the same in every language, as About shows it over the banner.</summary>
    internal static string Name => "Image Visual Compare";

    /// <summary>The name and the version, as they appear in the status bar and in About.</summary>
    internal static string Banner => Name + " " + Value;

    /// <summary>The GNU page of the GPLv3's text, which About links (GPLv3 section 5(d)).</summary>
    internal static string LicenceUrl => "https://www.gnu.org/licenses/gpl-3.0.html";

    /// <summary>
    /// The copyright notice. The program is GPLv3 (see LICENSE), and the licence wants every
    /// copy to carry it; it is shown permanently in the status bar, next to the banner. Like the
    /// version, it comes from Directory.Build.props (&lt;Copyright&gt;) - do not hardcode it here.
    /// </summary>
    internal static string Copyright { get; } = ReadCopyright();

    /// <summary>Reads the copyright notice that MSBuild wrote into the assembly.</summary>
    /// <returns>
    /// The notice from &lt;Copyright&gt;; a fixed one naming the author when the attribute is
    /// missing or blank.
    /// </returns>
    private static string ReadCopyright()
    {
        string? copyright = typeof(VersionInfo).Assembly
            .GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright;

        return string.IsNullOrWhiteSpace(copyright) ? "Copyright (C) 2026 Tudor Carean" : copyright;
    }

    /// <summary>Reads the version that MSBuild wrote into the assembly.</summary>
    /// <returns>
    /// The version from &lt;Version&gt;, such as "1.1.1", without any "+metadata" a build
    /// appends; the first three parts of the assembly version when there is none; "0.0.0" when
    /// neither can be read (<see cref="Shorten"/>).
    /// </returns>
    private static string Read()
    {
        Assembly assembly = typeof(VersionInfo).Assembly;
        return Shorten(
            assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion,
            assembly.GetName().Version);
    }

    /// <summary>
    /// Turns what the assembly says into the three-part version shown (R-070): the
    /// informational version, which comes straight from &lt;Version&gt; and keeps the "1.0.0"
    /// form, cut at any "+metadata"; failing it, the first three parts of the assembly
    /// version, which has four ("1.0.0.0").
    /// </summary>
    /// <param name="informational">The informational version; null or blank when the assembly has none.</param>
    /// <param name="assembly">The assembly version; null when there is none.</param>
    /// <returns>The version, "1.1.1"; "0.0.0" when neither gives one.</returns>
    internal static string Shorten(string? informational, Version? assembly)
    {
        if (!string.IsNullOrWhiteSpace(informational))
        {
            // Some builds append source metadata: "1.0.0+9a8b7c6". Cut at the '+'.
            int plus = informational.IndexOf('+', StringComparison.Ordinal);
            return plus >= 0 ? informational[..plus] : informational;
        }

        // A version of two parts has no build number: -1, written as 0.
        return assembly is null ? "0.0.0" : $"{assembly.Major}.{assembly.Minor}.{Math.Max(assembly.Build, 0)}";
    }
}
