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

// VersionInfo.cs - the tool's version, read from the assembly.
//
// THE SOURCE OF TRUTH is <Version> in Directory.Build.props (ADR 0003). Hardcode nothing
// here: MSBuild turns <Version> into AssemblyInformationalVersion, and that is read back. So
// there is one place to change.
//
// It changes only at the owner's word: by hand, at any time, or through scripts/release.ps1
// -Version X.Y.Z, which writes it (ADR 0003; the kit's rule "Version and year are the owner's",
// the kit's ADR 0029).

using System.Reflection;

namespace CopyWcs;

/// <summary>The version and the banner, both read out of the assembly.</summary>
internal static class VersionInfo
{
    /// <summary>
    /// The version as <c>Directory.Build.props</c> states it, "1.0.0"; for an assembly built
    /// without the informational version, its assembly version in four parts, "1.0.0.0", or
    /// "0.0.0.0" when it was built without that too; "0.0.0" when the informational version is
    /// blank or the name has no version, which no build here makes.
    /// </summary>
    internal static string Value { get; } = Read();

    /// <summary>The name and the version, exactly as they appear on the first line of every run (R-001).</summary>
    internal static string Banner => "copywcs " + Value;

    /// <summary>Reads the version from the assembly's attributes.</summary>
    /// <returns>The informational version without any source suffix; when it is missing, the assembly version ("1.0.0.0", or "0.0.0.0" for an assembly built without one); "0.0.0" when it is blank or nothing was read.</returns>
    private static string Read()
    {
        var asm = typeof(VersionInfo).Assembly;

        // InformationalVersion comes straight from <Version> and keeps the form "1.0.0".
        // AssemblyVersion, "1.0.0.0", is only the fallback for an assembly built without it
        // (measured on 2026-11-25 with GenerateAssemblyInformationalVersionAttribute false: the
        // banner read "copywcs 1.0.0.0"). "0.0.0" is for a blank informational version, which `??`
        // does not pass over, or a name with no version.
        var v = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                ?? asm.GetName().Version?.ToString();
        if (string.IsNullOrWhiteSpace(v))
        {
            return "0.0.0";
        }

        // Some builds append the source metadata: "1.0.0+9a8b7c6". Cut at the '+'.
        var plus = v.IndexOf('+');
        return plus >= 0 ? v[..plus] : v;
    }
}
