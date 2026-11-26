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

// UnclippedTextBlock.cs - a text that is drawn whole where its place is narrower than it is: a
// cloud's name over its circle on the map (R-130). WPF cuts an element to the slot its panel
// gives it; the name's slot is the circle, and on a real frame most circles are narrower than
// their names.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AstroPhotoAnalyzer.Wpf
{
    /// <summary>
    /// A <see cref="TextBlock"/> that is never cut to its layout slot: wider than the slot, it
    /// runs past it on the sides its alignment leaves free (both, when centred).
    /// </summary>
    public sealed class UnclippedTextBlock : TextBlock
    {
        /// <summary>No clip, whatever the slot: the text is drawn at its own size.</summary>
        /// <param name="layoutSlotSize">The slot the parent gave the text; not read.</param>
        /// <returns>Always null, which WPF reads as "do not clip".</returns>
        protected override Geometry GetLayoutClip(Size layoutSlotSize) => null;
    }
}
