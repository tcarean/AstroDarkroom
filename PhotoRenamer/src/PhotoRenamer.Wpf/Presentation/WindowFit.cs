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

// After the CopyWcs project's Presentation/WindowFit.cs (ADR 0008), for the width as well as the
// height.

namespace PhotoRenamer.Wpf;

/// <summary>
/// Where a window goes so that it stays on its screen (R-012). Plain numbers, in the
/// device-independent pixels the window measures in; the same for the two directions.
/// </summary>
internal static class WindowFit
{
    /// <summary>
    /// The start (left or top) of a window kept inside a work area: its own when it fits there,
    /// moved just enough when it runs past one edge, and the area's start when it is as large as
    /// the area or larger, so its title bar stays on the screen.
    /// </summary>
    /// <param name="start">Where the window starts before the fit.</param>
    /// <param name="size">The window's size, frame included; not negative.</param>
    /// <param name="areaStart">Where the work area starts.</param>
    /// <param name="areaSize">The work area's size; not negative.</param>
    /// <returns>The window's start inside the area.</returns>
    internal static double Start(double start, double size, double areaStart, double areaSize)
        => size >= areaSize ? areaStart : Math.Clamp(start, areaStart, areaStart + areaSize - size);
}
