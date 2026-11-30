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

"""Generates social-preview.png, the picture GitHub shows when the repository's link is shared.

The picture is 1280 x 640, the size GitHub asks for, on a dark night sky with faint stars. On
the left: the launcher's icon and the suite's name, the front page's motto, the six tools with
their icons in two columns (the frames on the left, processing and print on the right), and
two lines on what the suite is. On the right: the wiki's screenshot of the launcher. It carries
no version of its own, so a new release does not make it stale (ADR 0031).

The launcher's screenshot is not in this repository: it is the wiki's
`img/AstroDarkRoom/main.PNG`, given as the argument. The icons are this folder's .ico files.
Pillow and the Segoe UI fonts of Windows are used only here, at generation time. The .png is
committed and uploaded by hand in the repository's settings on GitHub (Settings, General,
Social preview), so the script runs only when the drawing or the screenshot changes:

    python Icon/make_social_preview.py <wiki clone>/img/AstroDarkRoom/main.PNG
"""

import os
import random
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "social-preview.png")

W, H = 1280, 640
FONTS = os.path.join(os.environ.get("WINDIR", "C:/Windows"), "Fonts")

TEXT = (236, 238, 242)
SOFT = (170, 176, 188)
ACCENT = (232, 176, 92)

MOTTO = ["Check every step of an astrophoto,", "from the frames of the night to the print."]

# The six tools, row by row: the left column holds the frames' tools, the right column the
# processing and print tools, so each column reads in the order of a night's work.
TOOLS = [
    ("darkscheck.ico", "DarksCheck"), ("ImageVisualCompare.ico", "ImageVisualCompare"),
    ("flatcheck.ico", "FlatCheck"), ("copywcs.ico", "CopyWcs"),
    ("lightscheck.ico", "LightsCheck"), ("AstroPhotoAnalyzer.ico", "AstroPhotoAnalyzer"),
]

FACTS = ["Free and open source  ·  Windows", "Works beside Siril"]


def font(name, size):
    """Return a Windows font.

    name: the font file in the Windows font folder, such as "segoeui.ttf".
    size: the height in pixels.
    """
    return ImageFont.truetype(os.path.join(FONTS, name), size)


def icon(name, size):
    """Return the largest frame of one of this folder's .ico files, resized.

    name: the .ico file's name in this folder.
    size: the side of the square returned, in pixels.
    """
    im = Image.open(os.path.join(HERE, name))
    im.size = max(im.ico.sizes())
    return im.convert("RGBA").resize((size, size), Image.LANCZOS)


def sky():
    """Return the background: a dark gradient with two faint glows and sparse stars.

    The stars come from a fixed seed, so the picture is the same at every run.
    """
    img = Image.new("RGB", (W, H), (14, 16, 22))
    glow = Image.new("RGB", (W, H), (0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse((-300, -380, 900, 520), fill=(40, 34, 62))
    gd.ellipse((700, 260, 1500, 980), fill=(22, 40, 58))
    img = Image.blend(img, glow.filter(ImageFilter.GaussianBlur(160)), 0.85)

    stars = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sd = ImageDraw.Draw(stars)
    rnd = random.Random(7)
    for _ in range(420):
        x, y = rnd.uniform(0, W), rnd.uniform(0, H)
        alpha = int(rnd.uniform(30, 150))
        r = rnd.choice([0.6, 0.6, 0.8, 1.0, 1.4])
        tint = rnd.choice([(255, 255, 255), (210, 222, 255), (255, 228, 200)])
        sd.ellipse((x - r, y - r, x + r, y + r), fill=tint + (alpha,))
    return Image.alpha_composite(img.convert("RGBA"), stars)


def draw(screenshot):
    """Return the social preview.

    screenshot: the path of the wiki's screenshot of the launcher.
    """
    img = sky()

    # Right: the launcher, with a soft shadow, 36 px from the top and 52 from the right edge.
    shot = Image.open(screenshot).convert("RGBA")
    sh = 568
    sw = round(shot.width * sh / shot.height)
    shot = shot.resize((sw, sh), Image.LANCZOS)
    sx, sy = W - 52 - sw, (H - sh) // 2
    shadow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).rounded_rectangle(
        (sx - 4, sy + 6, sx + sw + 4, sy + sh + 14), 14, fill=(0, 0, 0, 170))
    img = Image.alpha_composite(img, shadow.filter(ImageFilter.GaussianBlur(14)))
    img.alpha_composite(shot, (sx, sy))

    d = ImageDraw.Draw(img)
    x0 = 64

    img.alpha_composite(icon("astrodarkroom.ico", 76), (x0, 58))
    d.text((x0 + 94, 52), "Astro Darkroom", font=font("segoeuib.ttf", 66), fill=TEXT)

    y = 160
    for line in MOTTO:
        d.text((x0, y), line, font=font("segoeui.ttf", 30), fill=SOFT)
        y += 40

    for i, (name, title) in enumerate(TOOLS):
        cx = x0 + (i % 2) * 318
        cy = 272 + (i // 2) * 72
        img.alpha_composite(icon(name, 50), (cx, cy))
        d.text((cx + 64, cy + 8), title, font=font("seguisb.ttf", 26), fill=TEXT)

    y = 520
    for line in FACTS:
        d.text((x0, y), line, font=font("seguisb.ttf", 26), fill=ACCENT)
        y += 38

    return img.convert("RGB")


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("usage: python Icon/make_social_preview.py <wiki clone>/img/AstroDarkRoom/main.PNG")
    draw(sys.argv[1]).save(OUT, optimize=True)
    print("wrote", OUT)
