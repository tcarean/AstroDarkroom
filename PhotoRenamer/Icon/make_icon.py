# SPDX-License-Identifier: GPL-3.0-or-later
#
# Copyright (C) 2026 Tudor Carean
#
# This program is free software: you can redistribute it and/or modify
# it under the terms of the GNU General Public License as published by
# the Free Software Foundation, either version 3 of the License, or
# (at your option) any later version.
#
# This program is distributed in the hope that it will be useful,
# but WITHOUT ANY WARRANTY; without even the implied warranty of
# MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
# GNU General Public License for more details.
#
# You should have received a copy of the GNU General Public License
# along with this program.  If not, see <https://www.gnu.org/licenses/>.

"""Generates photorenamer.ico, the icon of PhotoRenamer.exe and of its windows (R-012, R-013).

The drawing is the sketch of docs/mockups/window.html: a photo, a hill under a yellow sun in a
grey frame, with a blue label over its upper left corner, where the prefix goes. On the label
a dark line stands for the text. The sizes up to 24 px leave the hill's two peaks out and draw
the label larger: at 16 px they would be smudges.

Every size in the .ico is drawn on its own, not shrunk from the large one, as in the other tools
of this repository. Pillow is used only here, at generation time; nothing in the program touches
it. The .ico is committed, so the script runs only when the drawing changes:

    python Icon/make_icon.py
"""

import os

from PIL import Image, ImageDraw

# The sizes in the .ico. 20 and 40 are the title bar at 125 % and 250 % DPI, where Windows
# would otherwise scale 16 or 32 and blur.
SIZES = [16, 20, 24, 32, 40, 48, 64, 256]

# The drawing is described on the sketch's grid of 72 units and scaled to every size.
GRID = 72
SUPERSAMPLE = 8

PHOTO = (43, 43, 47, 255)
FRAME = (154, 154, 163, 255)
HILL = (110, 110, 119, 255)
SUN = (227, 179, 65, 255)
LABEL = (78, 168, 222, 255)
INK = (27, 27, 29, 255)

# The hill's outline, inside the frame.
PEAKS = [(12, 57), (28, 38), (39, 50), (47, 41), (60, 57)]
ONE_PEAK = [(11, 58), (31, 36), (61, 58)]


def draw(size):
    """One size of the icon, drawn large and reduced."""
    small = size <= 24
    px = size * SUPERSAMPLE
    s = px / GRID
    img = Image.new("RGBA", (px, px), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    def box(left, top, right, bottom):
        return [left * s, top * s, right * s - 1, bottom * s - 1]

    edge = 5 if small else 3
    d.rounded_rectangle(box(3, 17, 69, 66), radius=7 * s, fill=PHOTO, outline=FRAME, width=round(edge * s))
    d.polygon([(x * s, y * s) for x, y in (ONE_PEAK if small else PEAKS)], fill=HILL)
    if small:
        d.ellipse(box(46, 25, 60, 39), fill=SUN)
        d.rounded_rectangle(box(0, 3, 46, 27), radius=4 * s, fill=LABEL)
        d.line([(9 * s, 20 * s), (37 * s, 20 * s)], fill=INK, width=round(5 * s))
    else:
        d.ellipse(box(45, 27, 55, 37), fill=SUN)
        d.rounded_rectangle(box(1, 5, 45, 26), radius=4 * s, fill=LABEL)
        d.line([(9 * s, 20 * s), (37 * s, 20 * s)], fill=INK, width=round(3.5 * s))

    return img.resize((size, size), Image.LANCZOS)


def main():
    """Writes the .ico beside this script."""
    here = os.path.dirname(os.path.abspath(__file__))
    frames = [draw(n) for n in SIZES]
    out = os.path.join(here, "photorenamer.ico")
    # The largest frame is the base image: Pillow drops every size above it.
    frames[-1].save(out, format="ICO", sizes=[(n, n) for n in SIZES], append_images=frames[:-1])
    print("wrote", out)


if __name__ == "__main__":
    main()
