# ImageVisualCompare

A before/after slider for two versions of the same astrophotography image: image A left of a
vertical line you drag, image B right of it, both at the same zoom and the same position, with
the RGB of the pixel under the cursor read from both. It is made for two versions of one
processing, such as before and after star removal, two background extractions or two
stretches, and to show a difference of one or two levels in a dark field, where the eye cannot
see it.

A Windows application for Windows 10 or 11 (x64). The release carries the .NET 8 runtime, so
there is nothing to install. PNG and TIFF are read by WIC, the image codecs built into Windows,
and FITS by the program's own reader. It only reads your images: it never writes, moves or
changes one; the only files it writes are its own log (see [Logs](#logs)).

Everything on screen is dark, whatever the Windows theme: the window, its title bar and its
messages, because a bright frame around an astro image spoils the judgement of what is really
dark in it. The one exception is the Windows dialog that opens the files, which follows the
system theme.

ImageVisualCompare is one of the tools of Astro Darkroom. The repository's front page, the
[`README.md`](../README.md) at its root, describes the suite and how to build it, and the
suite's launcher opens this tool in the launcher's language.
[The window's manual](https://github.com/tcarean/AstroDarkroom/wiki/ImageVisualCompare) is in
the suite's wiki. The window opens it for you: `Help` (`Ajutor`) in the toolbar, or the `F1` key,
opens it in your browser at the section of what you are looking at. The manual is in English.

---

## What files it opens

**PNG and TIFF** in any pixel format WIC reads: 8 or 16 bits per channel, RGB, RGBA, gray or
indexed, and TIFF of 32-bit float samples (see "Float TIFF" below). **FITS**, as "FITS files"
below says. Every image is converted to 8 bits per channel when it loads, the levels the screen
shows; the status bar says what each file really was, so you always know what you opened.
Transparency is not shown: every pixel is drawn solid, in the colour Windows decodes for it,
so what you see is what the status bar reads. Once loaded, a file is not kept locked: you can
export over it while it is on screen, then open it again.

The two may differ in bit depth and channels: a 16-bit PNG against an 8-bit TIFF is a normal
pair. Only their pixel dimensions are compared.

A "32-bit" export from Siril reaches the disk as a PNG of **16 bits per channel** (48 bpp),
since PNG has no 32-bit mode. The status bar says `16-bit RGB`, and Windows says "bit depth 48".

**When the pixel dimensions differ, you are asked before anything is decoded**, in the dialog
`Images have different sizes`. It names both sizes and the common canvas, the larger size on
each axis:

```
The two images have different dimensions.
A: before.png — 5938 × 3888
B: after.tif — 5554 × 3888

Both can be padded with black to 5938 × 3888,
anchored top-left, and compared on that canvas.
The image files themselves are not modified.

Continue?
```

`Yes` compares the two on that canvas, each anchored at its top-left corner, with black where an
image does not reach: the narrower one has black on its right, the shorter one below it. `No`,
`Escape` or closing the question brings the open dialogs back. The pixel readout says `—` where
an image does not reach, so the padding never passes for a black area of the picture.

**A file that cannot be read** (missing, locked, damaged, in a format no installed codec reads,
or too large to decode) gives a message with its name and the reason, such as
`Could not read broken.png.` followed by the codec's own words, in the dialog
`Cannot compare these files`; then the open dialogs come back. The application does not close.
A file saved again at another size while it was being opened, or while its pair is on screen
and it has to be read again, is refused with a message of the same kind, and a pair that was
on screen stays as it was:
`The file has changed on disk: it was 5938 × 3888, it is now 4000 × 3000. Open the pair again.`

### FITS files

FITS files (`.fit`, `.fits`, `.fts`) open as image A, as image B or as both, against each other
or against a PNG or a TIFF. Integers of 8, 16 and 32 bits and floats of 32 and 64 bits are read,
with one plane, shown gray, or three, shown as RGB. A file is known to be FITS by its first
bytes, not by its extension, and the image shown is the first one in it, in the primary unit or
in an `IMAGE` extension.

- **The values are shown as stored, with no stretch.** A processed FITS looks exactly like its
  16-bit PNG or TIFF export, level for level, so the two compare fairly. A linear stack, not
  stretched, shows almost black: that is correct, it is what the file holds. To see what is in
  it anyway, there are the two display modes below.
- **The rows are the way up Siril shows them.** The first row in the file is the bottom of the
  image, whatever `ROWORDER` in the header says: Siril reads that keyword only to debayer, never
  to display.
- **Floats in 0..1 or in 0..65535.** Siril writes floats between 0 and 1. If more than 1 % of
  the samples in the file are above 2, the file is read as 0 to 65535, and the status bar says
  so: `32-bit float RGB (0..65535)`. A few hot pixels above 2 do not change the scale. Negative
  values and NaN show black, values above the top white.
- **What is not read:** a compressed FITS (tile-compressed, `.fz`), 64-bit integers, an image
  with other than 2 or 3 axes, or a cube of other than 1 or 3 planes. The message says which, not
  a generic error; the same for a damaged header, a file cut short or an image too large to show.
  A raw frame with a Bayer matrix opens, but shows as the gray mosaic it is: it is not
  debayered.

### Histogram and false colours

For a pair whose two files are both FITS or float TIFF (the files shown "as stored"), there
are two display modes besides the linear one, both copied from Siril 1.4.4, to see in a linear
stack what the eye cannot: a one-level gradient, a patch, a band.

- **`Histogram`** (the toolbar button, `Histogramă` in Romanian, or the `H` key) is Siril's
  "Histogram" display mode: histogram equalisation, each channel on its own histogram. Every
  grey level on the screen receives the same number of pixels, so a tiny difference in the data
  becomes many grey steps on the screen. Amplitude is destroyed by construction: a 0.5 % and a
  10 % difference of the same shape look the same. Pixels at 0 stay 0.
- **`False colours`** (the button, `Culori false`, or the `F` key) is Siril's "rainbow" table
  over one layer equalised as above: the hue runs from magenta (level 0) through blue, cyan,
  green and yellow to red (level 255). The layer is the mean of the three planes of an RGB
  FITS, or the plane itself of a gray one; Siril never colours the RGB composite, and neither
  does this program.

A switch decodes both files again in the new mode (a second or two on a 23 MP stack, with no
memory kept beyond the pair) and keeps the zoom, the position and the line where they were;
press the same button or key again to go back to linear. The mode stays for the next pair when
that one allows it too. On a pair with a PNG or an integer TIFF the buttons are disabled and the
keys do nothing: 8-bit levels are not equalised.

### Float TIFF

A TIFF of 32-bit float samples, as the "32 bit" exports of GraXpert and Siril are, is read like a
FITS of the same values: the status bar says `32-bit float RGB` (or `gray`, `RGBA`), and the
values are shown as stored, with no stretch, between 0 and 1 or between 0 and 65535 by the same
rule as a FITS. Windows' own conversion would show them much brighter than stored: a float
export would look far brighter than the 16-bit stack it came from, which the data is not. Only
32-bit float samples are read this way: a TIFF of 16-bit (half) or 64-bit floats is left to
Windows' own conversion, which shows float samples brighter than stored.

## Starting it

Without arguments, it asks for the two files in two open dialogs, one after the other:
`Select image A  —  shown left of the divider`, then
`Select image B  —  shown right of the divider`. They show PNG, TIFF and FITS files; their list
of file types also offers each kind alone, and `All files`. The second dialog opens in the
folder of the first file. The first opens where Windows chooses, and at a later `Open…` in the
folder of the last image A.

Cancelling either dialog closes the application when no pair is on screen yet; with a pair on
screen, that pair stays.

To change only one of the two, there is a `Change A…` button (`Schimbă A…`) after image A's
name in the toolbar and a `Change B…` button (`Schimbă B…`) after image B's: each opens one
dialog, in the folder of the file it replaces, and the file chosen takes that image's place while
the other image stays as it is, not read again. The zoom, the position and the line stay where
they were when the new file has the same size as the one it replaces (or when the padded canvas
keeps its size), so the same place can be looked at in another variant; a canvas of another size
is shown at fit, as a new pair is. If the new file's size differs from the kept image's, the same
question as above is asked first. Cancelling the dialog, answering `No`, or a file that cannot be
read (its message is shown) leaves the pair as it was. `Open…` and `Ctrl+O` still replace both.

With two paths as arguments, it skips the dialogs:

```
ImageVisualCompare.Wpf.exe "A.png" "B.png"
```

The first path is the image shown left of the line, the second the one shown right of it. With a
single path, or a path that does not exist, it starts normally and asks through the dialogs; a
third path is ignored. The two paths are used once: `Ctrl+O` and `Open…` always go through the
dialogs.

The window starts maximised, so the first fit is worked out on the whole screen; it can be made
no narrower than 1180 pixels (at a display scale of 100 %), which keeps both `Change` buttons
and every tool of the toolbar whole in both languages, so it does not snap to half of a 1920
screen. While a pair
loads, an overlay shows the progress (`Opening…`, `Decoding <file name>…`, `Almost there…`); the
two files are decoded one after the other. Every new pair appears at fit, with the line in the
middle.

### The interface language

The interface is in English or in Romanian, chosen on the command line with `--lang`:

```
ImageVisualCompare.Wpf.exe --lang=ro "A.png" "B.png"
```

`--lang ro`, with a space, works too, and the option can stand anywhere among the arguments, in
capitals or not. Without `--lang` the interface is English. A language the application does not
have (`--lang=de`), or none (`--lang=`), shows a message first; then the interface starts in
English. `--lang` is the one option: an argument that begins with a dash and is not a file, such
as `-lang=ro` with one dash, is named in an `Unknown option` message and ignored, and the rest of
the line is read as if it were not there. `-lang=ro A.png B.png` still opens the two images;
`-lang ro A.png B.png` takes `ro` for image A, and the dialogs ask for the pair. Opened from the
Astro Darkroom launcher, the tool starts in the launcher's language.

Every text is translated: the buttons, the titles, the status bar, the messages and the
questions, the titles and the file types of the open dialogs. Numbers read the same in both
languages (`5938 × 3888`, `152%`, `560 MB`), and the reason Windows or .NET gives for a failure,
such as why a codec could not read a file, is not translated. Below, a name in parentheses is
the one the Romanian interface shows.

## Controls

| action | how |
| --- | --- |
| move the line | drag it, anywhere along its height, or drag its handle |
| move the line finely | `←` / `→` by 1 pixel, `Shift+←` / `Shift+→` by 10 |
| pan | drag anywhere off the line, or use the scrollbars |
| zoom | the mouse wheel, 15 % a notch, anchored at the cursor; `Ctrl` + wheel does the same |
| pan sideways | `Shift` + wheel |
| zoom by steps | the `+` and `-` keys, on the main keyboard or the keypad, or the toolbar's `+` and `−`; about the centre of the view |
| fit the whole image | `Ctrl+0` (Ctrl alone), or the `Fit` button (`Încadrează`) |
| actual size | `Ctrl+1` (Ctrl alone), or the `100%` button; about the centre of the view |
| jump to another area | click or drag in the minimap, bottom left |
| see the corner under the minimap | `M` hides the minimap and the zoom badge, `M` again shows them; held down, the key acts once |
| histogram (FITS, float TIFF) | `H`, or the `Histogram` button (`Histogramă`); once more goes back to linear; held down, the key switches once |
| false colours (FITS, float TIFF) | `F`, or the `False colours` button (`Culori false`); once more goes back to linear; held down, the key switches once |
| open another pair | `Ctrl+O` (Ctrl alone: not with Shift or AltGr), or the `Open…` button (`Deschide…`); not while a pair is opening |
| open the manual | `F1`, or the `Help` button (`Ajutor`), at the section of the view on screen: the window, Histogram or False colours, or opening a pair while one loads; held down, the key opens it once |
| change one image, keep the other | the `Change A…` button (`Schimbă A…`) after image A's name, or `Change B…` (`Schimbă B…`) after image B's; the view stays where it was when the size does not change; not while a pair is opening |

The keyboard shortcuts work while the comparison area has the keyboard focus. It takes the focus
when a pair loads and at any click in it, and gets it back after a click on a toolbar button, so
the keys work right after `Fit`, `100%`, `+` or `−`. `Ctrl+O`, `H`, `F`, `M` and `F1` work
wherever the focus is.

From 100 % up the image stops at the edges of the window, so its bottom-left corner ends up
under the minimap and its top-right corner under the zoom badge. `M` takes both off the image;
they stay hidden for the next pair too, until `M` is pressed again or the program is started
again. The zoom is still shown in the toolbar.
The arrows move the line in device-independent pixels, like everything about the line: at 100 %
Windows scaling that is one screen pixel, at 150 % the line moves 1.5 screen pixels, or 15 with
`Shift`.

The line belongs to the window, not to the images: zooming and panning move both images under it
and leave it where it is. When the window is resized, the line keeps its share of the width and
the point at the centre of the view stays at the centre. Every new pair puts the line back in
the middle.

**The zoom stops at the fit**, where the whole image is visible: below it you would only get a
thumbnail lost on an empty background. The exception is an image smaller than the window, which
can go down to 100 %, or you could not see it at its own resolution. The top is 1600 %. The
steps of `+` and `−` are 2, 3, 5, 8, 12.5, 17, 25, 33, 50, 67, 100, 150, 200, 300, 400, 600,
800, 1200 and 1600 %.

**`100%` puts one image pixel on one physical screen pixel**, not on one device-independent
pixel. On a screen scaled to 125 % or 150 % the difference matters, and for pixel peeping you
want the honest one. It holds on every monitor, also when the monitors are scaled differently:
the application follows the scaling of the monitor its window is on. From 400 % up the images
are drawn nearest-neighbour, so you see the real pixels as squares, not an interpolation.

## What the window shows

The toolbar names the pair, the two file names around `vs`, each followed by the button that
changes that image alone, `Change A…` and `Change B…` (`Schimbă A…`, `Schimbă B…`), disabled
until a pair is on screen. On its right, after the label `Navigation` (`Navigare`), come the
buttons `−` and `+` around the zoom in percent, then `Fit`, `100%`, `Histogram`, `False colours`,
`Open…`, `Help` (`Ajutor`, a question mark in a turquoise circle before the word) and `About`
(`Despre`). The title bar names the pair too, followed by the
program's name and version. The zoom is also shown in a badge at the top right of the comparison
area.

The minimap, bottom left, is a thumbnail of the whole canvas, drawn from image A, with a
rectangle around the part on screen; the rectangle disappears when the whole image is visible.
A scrollbar appears over the image on an axis it overflows, without taking room from it.

### The status bar

```
5794 × 3637  ·  A 16-bit RGB  ·  B 16-bit RGB    2617, 1839    A  35  35  36    B  35  35  35    managed 2 MB, process 560 MB
```

From the left: the size of the pair and the real format of each file; the coordinate of the
pixel under the cursor; **the RGB of that pixel in both images**; the memory. The pixel values
are often the only way to see a difference: on a dark background, a difference of one or two
levels out of 255 is invisible to the eye and plain in the numbers. They are the 0–255 levels on
the screen; off the image the three readouts are empty. A 16-bit file is shown, and read, at 8
bits, the high byte of each value, so a difference of less than 256 out of 65 536 may not show
in the readout at all.

For a FITS, as for a float TIFF, the format is the depth and the planes of the file, such as
`A 32-bit float RGB` or `B 16-bit gray`. The values read are still the 0–255 levels on the
screen, not the float values of the file.

In the histogram mode the first part ends with `· Histogram` (`· Histogramă`), and the values read
are the equalised levels on the screen, not the file's: press `H` again to read those. In false
colours it ends with `· False colours` (`· Culori false`), and the readout is one number per
image, `A 143`, `B 141`: the equalised level the colour under the cursor stands for, not the
colour's own RGB.

When the pair needed padding, the first part names the canvas and each image's own size:
`5938 × 3888 padded  ·  A 5938 × 3888  ·  B 5554 × 3888  ·  A 16-bit RGB  ·  B 8-bit RGB`. The
canvas alone would be half the truth, since one of the images does not have that size.

`managed` is the memory .NET manages and `process` the process's private memory, in megabytes,
read every 2 seconds. After them comes a hint,
`wheel to zoom · drag the line to move it · drag to pan · ←/→ nudge · Ctrl+O open · H histogram · F false colours · M minimap · F1 help`, cut short
when the window narrows; on the right, always, the version and the copyright (there is no
`--version` option). On a window too narrow for the whole bar the hint goes first, then the
memory, then the pair's line, each shortened with `…`; the coordinates and the two values stay
whole. `About` opens a window with the version, the licence notice and the
components written by others.

In the Romanian interface the same bar reads `A RGB pe 16 biți` (or `gri float pe 32 de biți`,
`RGB float pe 32 de biți (0..65535)`) and `memorie .NET 2 MB, proces 560 MB`, and a padded pair
starts with `completată la 5938 × 3888`.

## Memory and speed

A pair of 21 MP images takes about 170 MB once decoded: each image becomes 4 bytes a pixel, about
80 MB at 21 MP, whatever it took on disk. After several zoom levels the `process` figure of the
status bar settles at about 570 MB for such a pair; going through the zoom levels again does not
raise it, so it is not a leak. While another pair opens, the pair on screen stays, so for a
moment both are in memory; once the new pair is on screen, the old one is released, and from
then on only one is held. The same holds for a switch between linear, histogram and false
colours. An open, a change or a switch that fails after one image was already decoded gives that
image's memory back once its message is closed.

Decoding two 16-bit files of 100 to 130 MB takes a few seconds.

## Logs

The program keeps a log of what it did, for the day something goes wrong. To report a problem,
attach the whole `log` folder: it holds what is needed to see what happened.

**Where it is.** In a folder named `log` beside the program: `log\ImageVisualCompare.Wpf.log`
beside `ImageVisualCompare.Wpf.exe`. When that folder cannot be written (a program under Program
Files, a read-only drive), the log goes to `%LOCALAPPDATA%\ImageVisualCompare\log` instead, and
its first line says so. Past 1 MiB a file is left and the next one is started
(`ImageVisualCompare.Wpf_01.log`, `ImageVisualCompare.Wpf_02.log`, ...); the five most recent
files are kept and the older ones deleted, so the program keeps about 5 MiB there at most. In the
Astro Darkroom folder, a tool of the suite that keeps a log too, FlatCheck for one, keeps its own
files in the same `log` folder, under its own name. Two windows open at the same time write into
the same file, each line marked with its process.

**What is in it.** One line per event, with its time, numbers written with a point: at the start
the version, the command line, the Windows and .NET versions, how Windows draws the window, the
language and the folders; each pair asked for, how (at the start, `Open…` or `Ctrl+O`), and the
two files chosen; for each file its size, its dimensions, its depth, whether it carries a colour
profile and what the decoder made of it (WIC's pixel format, a FITS's layout, the range a float
file was found to count in); the padding question and the answer; the time each step of a load
took; each switch of display mode; the zoom `Fit`, `100%`, `+` and `−` left; the memory the
program holds; every error with its technical details, beside the message the program showed; at
the end the exit code and the time taken. The log's own words are English whatever `--lang`
says; a message the program showed appears as it was shown, so in Romanian under `--lang=ro`. It
holds the paths of your files and the figures read from them, never their pixels.

**More or less of it.** The environment variable `IMAGEVISUALCOMPARE_LOG` sets how much is
written: `off`, `fatal`, `error`, `warn`, `info`, `debug` (what is written without it) or `trace`,
which adds every card of the FITS headers, a file the program refuses included. Set in a window,
it holds for the programs started from that window. In a Command Prompt (`cmd.exe`):

```
set IMAGEVISUALCOMPARE_LOG=trace
ImageVisualCompare.Wpf.exe "A.fit" "B.fit"
```

In PowerShell, which Windows Terminal opens by default:

```
$env:IMAGEVISUALCOMPARE_LOG = "trace"
.\ImageVisualCompare.Wpf.exe "A.fit" "B.fit"
```

For every program started from now on, the Start menu's and the Astro Darkroom launcher's
included, `setx IMAGEVISUALCOMPARE_LOG trace`. A program already open keeps what it had, the
launcher too, so close it and start it again; `setx IMAGEVISUALCOMPARE_LOG debug` goes back.

At `trace` the FITS cards in the log can name the observer and the site's coordinates, as Siril
writes them: look through the log before you attach it to a public report.

## What it does not do (yet)

- No difference mode (`|A−B|` amplified).
- No key that flips the whole view between A and B.
- No drag and drop onto the window.
- The tool itself remembers nothing between runs, neither the last pair nor the language; the
  Astro Darkroom launcher remembers its own language and passes it on.

---

## Licence

Image Visual Compare, a before/after slider for two versions of the same image.

Copyright (C) 2026 Tudor Carean

This program is free software: you can redistribute it and/or modify it under the terms of the
**GNU General Public License** as published by the Free Software Foundation, either **version 3**
of the License, or (at your option) any later version.

This program is distributed in the hope that it will be useful, but **WITHOUT ANY WARRANTY**;
without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See
the GNU General Public License for more details.

The full text of the licence is in the [LICENSE](LICENSE) file, which also sits next to the
program in the folder it is built or published into, and at
<https://www.gnu.org/licenses/gpl-3.0.html>. The `About` window shows the same notice, short,
with a link to that page; the version and the copyright are always on the status bar.

The program references two packages of one project, [NLog](https://nlog-project.org/) and its
atomic file target, which write the log, under the BSD-3-Clause licence, compatible with the GPL.
The `About` window names it in a card of its own, with its licence, its copyright line and a link
to its project; the licence's whole text is in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md),
beside the source code.

---

## For developers

The project's rules are in `CLAUDE.md` and `.claude/rules/kit/process.md`; the behaviour, with
the IDs the tests carry, in `docs/requirements.md`; the decisions in `docs/decisions/`; how the
code works, area by area, in `docs/design/` (its `README.md` is the index); the figures measured
on test files in `docs/validation.md`; the changes in `CHANGELOG.md`.

### Building

On Windows, with the .NET 9 SDK, version 9.0.318 or a later 9.0.3xx patch (`global.json`); the
projects target .NET 8, and Visual Studio is not needed. From this folder:

```
dotnet build ImageVisualCompare.sln -c Release
```

```
dotnet run --project src/ImageVisualCompare.Wpf -c Release -- --lang=ro "A.png" "B.png"
```

```
dotnet test ImageVisualCompare.sln -c Release --filter "Category!=Validation"
```

A release publishes the application self-contained, with the .NET 8 runtime inside and `LICENSE`
beside `ImageVisualCompare.Wpf.exe`, into `artifacts/X.Y.Z/`. The same folder, without a release
and without changing a tracked file:

```
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/release.ps1 -Version X.Y.Z -PublishOnly
```

It empties `artifacts/X.Y.Z/` first, and writes `release.json` there beside the program, with the
version, the date and the commit it was built from. `X.Y.Z` names the folder; the version the
application shows is `<Version>` in `Directory.Build.props`, so passing that number keeps the
two the same.
