# DarksCheck

A quality check for the dark frames of an astrophotography session, for a Siril workflow. Give
it a Siril session folder or a folder of darks, a library. It runs nine checks, in the order the
report shows them: the metadata and the cadence, the lights against the darks, light leaks, the
camera's warming, noise, hot pixels, fixed pattern, dead pixels, and whether there are enough
darks. Then it computes the index, a number for how warm the sensor ran, on darks, on a library
and on lights, so that a master from a library can be matched to a night. The frames are only
read: nothing in their folders is modified, moved or written.

There are two programs, and they give the same figures: the console, `darkscheck.exe`, and the
window, `DarksCheck.Wpf.exe`. Both speak English, or Romanian with `--lang ro`. The suite's wiki
has [the window's manual, tab by tab](https://github.com/tcarean/AstroDarkroom/wiki/DarksCheck).

## Getting it

The window is one of the tools of the Astro Darkroom suite, described on the front page of this
repository ([../README.md](../README.md)), whose "Download" section is where the suite's zip is
published; opened from the suite's launcher, it starts in the launcher's language. The console
is not part of the suite: build it from this folder, as "Building" says at the end.

What it needs: Windows 10 or 11, x64, and memory: a session of 20 darks, 30 biases and 32 lights
of 24 MP takes up to 6 GB. The published executables are self-contained, so there is no .NET to
install and no Siril. It reads camera raws (`.nef`, `.cr2`, `.cr3`, `.arw`, `.dng`, `.raf`,
`.pef`) through LibRaw, and FITS files. The limits come from tests with one camera. The
electrons of the ADU scale are known for the Nikon D3300 alone.

Reading camera raws needs one more thing, which most computers already have: Microsoft's Visual
C++ v14 runtime (x64), which Windows lists as "Microsoft Visual C++ v14 Redistributable (x64)" or,
for older versions, "Microsoft Visual C++ 2015-2022 Redistributable (x64)". LibRaw's DLLs use it,
and neither the program nor the suite ships it; the suite's launcher checks for it. When it is
missing, or too old (the 2015 and 2017 versions lack one of its files), every raw's row says so:

```
cannot load libraw: Microsoft's Visual C++ runtime is likely missing or too old, so camera raw files cannot be read until its latest version is installed (FITS frames are not affected): https://aka.ms/vc14/vc_redist.x64.exe
```

That link is Microsoft's own, for the latest x64 version; install it and run the program again.

## The folder you give it

A Siril session folder, the one with `darks\` and, optionally, `biases\` and `lights\`:

```
MySessionFolder\
    darks\      DSC_0034.NEF ... DSC_0053.NEF     <- required
    biases\     DSC_0042.NEF ...                  <- optional
    lights\     DSC_0002.NEF ...                  <- optional
    flats\      ...                               <- not touched
    process\    ...                               <- not touched
```

or a folder of darks, a library, with the darks in its `darks\` or directly in it:

```
MyDarkLibrary\darks\   DSC_0009.NEF ... DSC_0038.NEF
```

A session with `lights\` and no `darks\` (the darks were taken another day, or you keep a
library) is analysed against a partner whose darks stand in for its own: `--against <library>`
in the console, **Choose partner...** in the window (see "A session without darks" below).
Without a partner such a folder is refused with a message that says what to give;
`--inventory` lists it all the same, its `darks` row reading `(none)`.

The question can also be asked darks first: do the open darks fit the lights of another
session? `--lights <folder>` in the console, **Choose lights...** on the window's
**Match with lights** tab (see "The lights of another session" below).

- An empty `darks\` is an error, never a fall-back to the root of the session, where
  `result.fit` and the other results of the stacking sit. A folder with `biases\` or `flats\`
  but neither `darks\` nor a `lights\` with frames is refused with a message naming the
  subfolder it found.
- The frames of a folder are its camera raws when there are any, otherwise its FITS files
  (`.fit`, `.fits`, `.fts`); the two are never mixed. They are taken in the order of their
  file names.
- `flats\`, `process\` and every other folder are never opened.

## The console

```
darkscheck <session folder or folder of darks> [--against DIR] [--lights DIR] [--out DIR] [--threads N] [--max-frames N] [--lang en|ro]
darkscheck <folder> --inventory [--lights DIR] [--lang en|ro]
darkscheck --help [--lang en|ro]
```

- No option: decodes the frames and prints the report (below).
- `--against DIR`: another folder of darks, a library or a session, to compare the session with;
  a session without darks takes its darks as its own.
- `--lights DIR`: the lights of another folder, a session (its `lights\`) or a folder of lights,
  compared with the open darks instead of the ones in `lights\`; a folder that does not exist or
  holds no frame is refused before anything is decoded.
- `--out DIR`: also writes the report, a CSV file per group of frames and the maps into DIR.
- `--threads N`: how many frames are decoded at once; half the cores by default.
- `--max-frames N`: how many frames of a group (darks, biases) are held in memory; 60 by
  default. Every light is measured.
- `--inventory`: the metadata of the frames only, without decoding them; it does not go with
  `--out` or `--against`.
- `--lang en|ro`: the language of the texts, English by default.
- `-h`, `--help`: the usage and the licence notice.

Every run first prints `darkscheck <version>` and the copyright line. The exit code is `0` when
every frame was read and `1` on an error: a missing folder, a folder without frames, a wrong
option (`ERROR:` on stderr, naming it), or a frame that cannot be read or used (a dark, a bias, a
light or a dark of the partner), which is listed with its error while the others are still
analysed.

`--lang ro` (or `--lang=ro`), anywhere on the command line, the last one counting, gives every
text in Romanian: the usage, the progress, the report and the error messages. `--lang en`, or no
`--lang`, gives English. Another value (`--lang fr`) stops the console with
`ERROR: --lang expects en or ro, got 'fr'` and exit code `1`, in English; the window says it in a
message and goes on in English. The figures, the label and the names of the files written are
the same in both languages; the verdict words are `OK`, `WARNING`, `REDO` and `UNMEASURED` in
English, `OK`, `ATENTIE`, `REFA` and `NEMASURAT` in Romanian.

### The report

`darkscheck <folder>` reads the biases, if there are any, then the darks, `--threads N` at a
time (the progress goes to stderr: `Reading the darks: 3 / 20`), and holds them in memory as 16-bit
mosaics, 48 MB a frame at 24 MP. Above 60 frames, or the cap `--max-frames N` sets, it decodes
exactly that many, from the first file to the last at even distances, and lists the others as
`skipped`, which is not an error. Then it reads every
light, one by one, without keeping them, so the cap does not apply to them. It prints the session's lines (check 1: the frames, their
settings and whether the darks match the lights), one section per check, from check 2, how well
the dark fits the lights, to check 9, each with its figures and a `verdict` row that starts with `OK`, `WARNING`, `REDO`
(check 4: the series is to be taken again; check 2 and the partner's verdict: the darks are
made at other settings than the lights) or `UNMEASURED`, then `INDEX`, the frames
table, the lights table and `ADU SCALE EXPLAINED`.

A session of 20 darks, 30 biases and 32 lights of 24 MP takes about a minute and up to 6 GB of
memory, and a library of 30 darks about 25 seconds and 3.3 GB; a library as a partner adds about
half a minute.

The figures are in ADU above the black. When the darks are not at ISO 400 and 120 s, the
thresholds and the figures marked `ADU-eq` are divided by the factor ISO / 400 x exposure /
120 s, so that they mean the same at any setting: at ISO 1600 and 120 s, 1 ADU-eq is 4 ADU. The
`1 ADU-eq` row gives the factor. A threshold never goes below 5 raw ADU, though, so that a
short series or a low ISO does not count noise as hot pixels: on such a set the report names
each hot-pixel threshold as it was counted, for example `above 30` where 20 ADU-eq would be
under 5 ADU in the file; the dead-pixel threshold (the
black - 50 ADU) and the figures of the biases are in raw ADU, since they do not depend on the
exposure.

A frame whose size differs from the first frame's, or whose black or white is not the first
frame's (12-bit files among 14-bit ones), or whose ISO or exposure is not the one most frames
have (the exposure by more than 2 %), is left out of the figures and listed as an error
(`error: different size: ...`, `error: different black and white: ...`, `error: other settings
than most frames: ...`), so the exit code is `1`. A single dark is not a series: checks 4, 5 and 9 and the stability of check 6 stay
`UNMEASURED`.

The start of a report, on a session of 20 darks, 30 biases and 32 lights:

```
=== DARKS: frames read 20 of 20, 6016 x 4016 px, values from 150 (black) to 4095 ADU (white) read exactly from the raw, colour filters RGGB ===
    1 ADU-eq           : 0.99 ADU in the file at ISO 400, 119.2 s (ADU-eq is the ADU as it would be at ISO 400 and 120 s)
    value step         : near the black, the file's values go up 2 by 2 ADU; the first frame has 44 different values (the green pixels G1)

  2. HOW WELL THE DARK FITS THE LIGHTS
    hot pixels         : 86 hot pixels show in the lights at the same place, in at least 26 of 32 frames (single pixels, not part of a star, brighter than their surroundings by more than 6 times the noise there)
    in the dark master : above 10: 85 of 86 (99 %); above 20: 85 of 86 (99 %); above 50: 70 of 86 (81 %); above 100: 16 of 86 (19 %)  [how many of these pixels are in the dark master too, above each threshold in ADU-eq]
    master in lights   : above 10: 85 of 2283 (4 %); above 20: 85 of 443 (19 %); above 50: 70 of 111 (63 %); above 100: 16 of 24 (67 %)  [how many of the master's pixels above each threshold show in the lights too]
    not in the master  : 1 hot pixel of the lights is under 20 ADU-eq in the master (it has 3 ADU-eq there)
    lights against dark: in the lights, the hot pixels are on average 1.00 times what they are in the dark (over the 32 frames; in the first 0.72, in the last 0.94; on 443 pixels)
    what is left       : after the subtraction nothing is left to see at the hot pixels: on average 0.00 of the noise of a light
    index darks        : idx25
    index lights       : idx25 (1.00 times the dark, that is at the same temperature)
    verdict            : OK: the dark can be subtracted as it is; in the lights the hot pixels are 1.00 times what they are in the dark, between 0.9 and 1.1: the dark is at the same temperature

  3. LIGHT LEAKS AND DIFFERENCES ACROSS THE FRAME
    master dark        : centre -0.55, corners -0.44 / -0.49 / -0.10 / -0.31 (top-left / top-right / bottom-left / bottom-right), edges top -0.48 bottom -0.18 left -0.41 right -0.50  [the green pixels G1, ADU-eq above the black, mean of 20 frames, in squares of 32 px]
    master bias        : centre -0.68, ...
    dark - bias        : centre 0.13, corners 0.22 / 0.17 / 0.15 / 0.13 (top-left / top-right / bottom-left / bottom-right), ...
    light per frame    : no frame is brighter than its warming explains (threshold: above 0.1 ADU-eq and more than 5 times the average spread of the frames, 0.10 ADU-eq)
    glow / constant    : at the top-left: glow +0.05 (grows as the sensor warms), constant +0.05, of which +0.02 comes from the bias, leaving +0.04 ADU-eq (in the file: glow +0.05, constant +0.05 ADU)
    constant light     : against the centre, once the bias is taken off: top +0.04 (+/-0.05), bottom -0.01 (+/-0.02), left -0.03 (+/-0.02), right +0.08 (+/-0.03) ADU-eq; no side goes over 0.15 and over 3 times what the measurement can be off by; ...
    verdict            : OK: no edge and no corner differs from the centre by more than 1.0 ADU-eq (the most +0.09, at the top-left, on dark minus bias); no frame has more light; no side has constant light above 0.15 ADU-eq

  4. THE CAMERA'S WARMING DURING THE SERIES
    end of series      : the camera warmed during the series: the hot pixels rise from 0.83 of the master in the first frame to 1.07 at the end of the series (the average of the last 5 frames), that is 2.3 degrees in 38 min; the master is 0.6 degrees below the end of the series
    to discard         : 2 frames (1, 2) are more than 2.0 degrees from the end of the series (the hot pixels below 0.85 or above 1.35 of the master; the end of the series 1.07); without them the master would be 0.5 degrees below the end of the series, but with 5 % more noise
    verdict            : OK: the master is close to the end of the series (0.6 degrees below it, under 1.0) and no frame is too far from the master (the hot pixels of every frame are between 0.7 and 1.4 of the master's); the degrees are reckoned with the rule that the thermal signal doubles every 6 degrees; the frames to discard are in the row above
```

#### 2. How well the dark fits the lights

In every light the hot pixels are found locally: a pixel more than 6 sigma above the median of
its 8 neighbours of the same colour, under saturation, none of whose immediate neighbours passes
3 sigma (a star lights its neighbours, a hot pixel does not). A pixel found in at least 80 % of
the lights is persistent. The section says how many persistent pixels the master has above 10 /
20 / 50 / 100 ADU-eq and how many of the master's hot pixels show in the lights, both ways; how
many persistent pixels are not in the master (`not in the master`: a star that did not move
between the frames, or a pixel the dark does not have); and the amplitude (`lights against
dark`): how strong the master's hot pixels are in every light against the master, normalised for
ISO and exposure, the median over the night with the first and the last light. The first lights
of a night run cold: in the report above the first light reads 0.72, and the lights from the
13th minute on read 0.92 to 1.07.

The verdict, on the lights / dark ratio:

| Ratio | Verdict | What it means |
| --- | --- | --- |
| 0.9 to 1.1 | `OK: the dark can be subtracted as it is` | the dark is at the night's temperature |
| 0.7 to 1.4 | `WARNING: subtract the dark as it is, though it is not at the same temperature` | the dark is a few degrees off; the verdict says how many, and how much the subtraction leaves at a hot pixel |
| 0.4 to 0.7 | `WARNING: subtract the dark as it is, with the cosmetic correction on (-cc=dark: ...)` | the dark is much warmer: in one light the subtraction takes too much at the hot pixels, which does not show in a stack of dithered lights |
| other | `WARNING: they do not match` | too cold or too warm |

No verdict advises Siril's `-opt` (the option that multiplies the dark until it matches the
lights): on the frames the tests were done on, Siril chose a factor near zero for it, which
leaves the dark out.

When the lights are at another ISO or another exposure than the darks (most of them, on a
setting both sets state), the ratio still compares the two with both brought to one setting, so
it still tells the temperatures apart, but the dark is never said to be subtracted as it is: in
the files the hot pixels of the lights do not have the height they have in the dark. The
verdict then reads `REDO: do not subtract the dark as it is`, in red, whatever the ratio
(unless the lights show none of the dark's hot pixels, which keeps its own verdict):
it names both settings and how many times the dark's the hot pixels of the lights are in the
files, and advises darks made at the lights' settings. In the window every point of the
lights' chart is then red and the chart has no lines. The row `lights
against dark` gives the ratio in the files beside the one worked out, and the row `what is
left` is worked out on the files. A partner made at other settings gets the same verdict.

The same ratio does not mean the same thing on a cold dark and on a warm one: a cold master
has few hot pixels, and weak ones, so a dark that is 15 % off leaves little behind. The row
`what is left` measures it. At every hot pixel of the master, a plain subtraction leaves the
part of the pixel the ratio is off by (a hole when the dark takes too much, a rest when it
takes too little); the row gives that trace against the noise of one light on the pixel's
colour, as an average over the hot pixels, with how many pixels keep more than the noise and
how many more than 3 times the noise. While the average trace is under the noise of a light,
a ratio between 0.7 and 1.4 reads `OK: the dark can be subtracted as it is` too, and the
verdict says so (`outside 0.9 .. 1.1, but what the subtraction leaves is on average under the
noise of a light`); the traces only relax the verdict, they never make it harsher. In one test,
lights read 0.85 of darks taken right after them: on 183 hot pixels the average trace is 0.73
of the noise, 55 pixels keep more than the noise and 7 more than 3 times it, and on those lights
the dark can be taken as it is from 0.80 to 1.20. The reckoning is for one
light and for dithered lights: with dithering the traces land in a different place of the sky
in every frame, without it they stay on the same pixels of the stack.

The degrees come from the doubling rule at 6 degrees. A ratio around zero (the lights do not
show the master's hot pixels at all: in-camera noise reduction, another camera, a FITS turned
another way) is `they do not match`, with its own sentence. Frames that do not state a setting
are compared on the settings both the darks and the lights state: a setting one of the two
does not state is taken from the other, and one neither states is taken as the same, each
with a `WARNING` line that says so. Darks of 300 s with lights of 120 s, in files that state
no ISO, are thus brought to one exposure and judged as lights at another exposure than the
darks.

#### 3. Light leaks and differences across the frame

The dark master (the mean of the frames), the bias master and their difference, the dark
current, each in blocks of 32 px, read at the centre, in the four corners (TL top-left, TR
top-right, BL bottom-left, BR bottom-right) and on the four edges, on the green plane G1. The
verdict reads `dark - bias` when there are biases (an offset that is in the bias too is the
readout, not light), otherwise the dark master: `OK` when no region departs from the centre by
more than 1 ADU-eq, `WARNING` naming the region that departs most otherwise. A brighter region
gets its cause: the sensor's glow, a light leak, a readout offset, or undecided without biases;
a darker one is a readout or bias offset.

Three rows tell where light comes from, on the principle that the glow is dark current and grows
as the series warms (the hot pixels' amplitude of check 4), while light from outside does not:

- `light per frame` fits a line to every frame's mean against the warming and names
  the frames with more light than the line, over 5 times the typical deviation and over 0.1
  ADU-eq. Such frames (a lamp, the Moon, the dawn) make the verdict `WARNING`, with the advice
  to take them out of `darks\`, or to redo the series when every frame carries light too.
- `glow / constant` splits the departure of the verdict's region into the part that grows with
  the warming, the glow, and the constant part. With biases, the constant part is split again
  into what is in the bias (a readout offset) and what remains (a leak); without biases a
  constant leak and a readout offset look the same, and the row says so. When 1 ADU-eq is not
  1 ADU, the row ends with the figures in the file in brackets.
- `constant light` does the same on the four sides (an edge with its two corners), where a leak
  through the eyepiece or the mount leaves a band. With biases, what remains on a side after the
  bias, over 0.15 ADU-eq and over 3 times its error, is light in every frame, which the
  per-frame test cannot see (it sees only what changes from one frame to the next), and the
  verdict names it: `in every frame the top side has +0.20 ADU-eq (+/-0.05) of constant light
  against the centre, which does not come from the bias: light gets into the camera (through the
  eyepiece or the lens mount)`. A uniform light over the whole frame, in every frame, has no
  reference, and the row says so.

The three need at least 6 frames with hot pixels, and the split also needs a series that warmed
(an amplitude ratio that spans at least 0.1; the test series span 0.24 to 0.38);
otherwise they say why they cannot. Every light found is also given in raw ADU as a fraction of
the dark master's noise per pixel (check 9), and of the lights stack's when there are lights:
`+0.79 ADU is 0.51 times the dark master's noise per pixel (1.55 ADU)`. In the tests the glow
was at the top-left, 0.05 to 0.22 ADU-eq. A test series taken with the eyepiece uncovered and a
lamp aimed at the camera reads 5 frames at +0.17 to +0.47 ADU-eq and a top side at +0.20, which
the verdict on the master alone had read as `OK`.

#### 4. The camera's warming during the series

The amplitude of the master's hot pixels in every frame, against the master; the ratio of the
last frame to the first gives the degrees by the rule "the dark current doubles every 6
degrees". A camera warms itself as it takes frame after frame, fast at first and then ever
more slowly. In the tests a series of 20 darks warmed 2.2 degrees in 38 min, and series of 30
darks 2.8 to 3.6 degrees in 58 min, even after 20 minutes of frames thrown away first.

From 6 frames up, the series is read against its end: the average of its last 5 frames, the
temperature the camera actually reached. `end of series` says which way the camera moved, from
the hot pixels of the first frame to that end (a series that cools came in warmer than the
place it sat in), by how many degrees, and how far above or below the end the master sits (0.4
to 0.7 degrees on the measured libraries, 1.2 on the one that started coldest). `to discard`
names the frames more than 2 degrees from the end of the series (the cold start, with a dark
current more than 21 % under the end's; up to 4 of 30 on the libraries, 8 on the one that
started coldest, 2 of 20 in the report above), says where the master would be without them and
how much its noise would grow (the square root of the frames over the frames left). You move
them out of `darks\` yourself, since the program writes nothing into the folder, and you leave
them when the noise costs more than the half degree is worth.

The verdict is `REDO`, in red, when more than half the frames are more than 2 degrees from
the end of the series: the master, the median of the series, then belongs to no temperature,
and the advice is to take the series again, after the camera has sat where it shoots for three
times the series' time constant when it was cooling, or as a longer series when it was
warming. The verdict is `WARNING` when the master is more than 1 degree from the end of the
series (the frames from the start pull it: discard them, or take a longer series) or when a
frame leaves 0.7 to 1.4 of the master (too far from it: the series started cold or warm);
the warm-up at the start is only stated. A series of 30 darks taken at 2 °C, right after the
camera came out of the house, cooled 4 degrees in the hour: the master sat 1.4 degrees above
the end and the first 10 frames were to discard. Under 6 frames the end is not measured and the
verdict rests on the 0.7 to 1.4 margin alone. In the frames table the column `end` gives every
frame's degrees from the end of the series, and a frame to discard has its reason at the end of
its row.

#### Checks 5 to 9

- **5. The noise of each frame**: the sigma of the residual (frame minus master) on every plane;
  the read noise from pairs of consecutive biases, and the temporal noise above it (the dark
  current and the quantisation, from the frame-against-frame sigma of check 9); the random
  banding, the spread of the row and column means against what white noise would give.
  `WARNING` lists the frames whose noise is above 1.5 times the median.
- **6. Hot pixels**: how many pixels of the master are above 10 / 20 / 50 / 100 / 500 ADU-eq,
  per plane at 20; their amplitudes (median, p10, p90, p99); how many stay above half the
  threshold in every frame and how many flicker; the temporal sigma of the hot pixels against
  the rest; the pixels that change a lot from one frame to the next (strong hot pixels, which
  follow the temperature, and pixels bright in a single frame).
  Informative.
- **7. Fixed pattern: what is the same in every frame**: the master's structured banding (the
  row and column profiles minus their running median, rms and peak to peak, on the worst plane)
  and the glow (the part of check 3's departure that grows with the warming, or the whole
  departure when it cannot be split). `WARNING` above 2 ADU-eq peak to peak or 1 ADU-eq at the
  edges.
- **8. Dead and saturated pixels**: on the master, below the black - 50 ADU and at the white;
  any such pixel gives `WARNING`.
- **9. How many darks are enough**: first the rule, measured: the noise of the mean of n frames
  beside the noise of a single frame over sqrt(n) (the frames are independent when the two
  agree), and the predicted noise of the median master, 1.25 x the frame-against-frame noise /
  sqrt(N); that noise is read on every pair of neighbouring frames and the middle value taken,
  so one odd frame does not move it. Then the row `with n frames`: what the master would be with 5, 10, 15, ... frames, to
  two rows past the frames read: its noise, how that compares with the master of now
  and, when there are lights, how much noisier their stack comes out than with an ideal dark
  master, one made from very many frames, with no noise of its own. A master of few frames keeps some
  noise; it is subtracted from every light alike, so without dithering that noise stays whole in
  the stack while the lights' own falls with their number; with dithering the difference is
  smaller. The
  noise of a light is here how much a pixel differs from its neighbours (the `noise` column of
  the lights table, brought to the darks' ISO and exposure when the lights have others). Every
  row is rated `too few` (under 10 frames: the median needs them, so that one odd frame cannot
  pull it), `few` or `enough`, and the row `enough from` gives the
  frames needed: with lights, the fewest that keep the stack within 10 % of what an ideal dark
  master would leave, and beside them the fewest for 5 %; without lights, only the minimum of
  10, since how many are enough shows only against the lights: the rows from 10 frames up are
  then not rated, and the verdict says to open the darks together with the lights (`--lights`).
  Under the frames needed the verdict is
  `WARNING`; otherwise `OK`, and with lights it says how many frames could be left out, which
  tells whether the frames check 4 lists as `to discard` can go. With more darks than
  `--max-frames` reads, the table speaks of the frames read, not of the folder's, and the
  verdict leaves that count out. As an example of what to
  expect, 35 darks under 83 lights of two minutes gave a stack 3.0 % noisier, 11 darks were
  enough at 10 % and 22 at 5 %.

#### The index and the label

`idx<NN>` is the median amplitude, in ADU-eq, of the master's pixels ranked 5 to 20 per
megapixel (the 122nd to the 483rd strongest of 24.2 MP): one number for how warm the sensor ran.
In the tests, three libraries of 30 darks at ISO 1600 read idx67, idx47 and idx33 at 15.8, 13.3
and 9.5 °C, one halving for 6.3 degrees, the doubling rule within a degree.

`label` is the folder's name plus `-idx<NN>` (the parent folder's when the darks sit in
`darks\`). It is only shown: you rename the folder if you wish, and the program renames nothing.
A folder already renamed to a label (its name ends in `-idx` and digits, or in the `-idx-` of an
unmeasured index) keeps one suffix: the old one is dropped before the new one is added, when a
name remains in front of it, so `MyDarkLibrary-idx67` reads `MyDarkLibrary-idx67`, not
`MyDarkLibrary-idx67-idx67`, and a changed index shows as a changed number. With lights, the
`lights` row gives the night's equivalent index (the darks' index times the lights / dark ratio)
and its degrees against the dark.

The INDEX section of the same report:

```
  INDEX
    darks              : idx25 (25.2 ADU-eq: the average value of the hot pixels at places 122 .. 483, counting from the hottest, that is 5-20 per Mpx of 24.2 Mpx; worked out for ISO 400 and 120 s)
    label              : MySessionFolder-idx25
    lights             : like a dark of idx25 (1.00 times the dark, that is at the same temperature)
```

#### The tables

- **FRAMES TABLE**, one row per dark, on G1: the time, the mean above the black, `noise` (the
  frame's noise), `diff.` (how much the frame differs from the master), `bands` (how many times
  more the rows differ from one another than the noise alone would give), `hot` (the hot pixels
  against the master, 1 = the same), `end` (degrees from the end of the series), `light`
  (ADU-eq above what the warming explains; `-` under 6 frames), `side` (the side with the most constant
  light against the centre in that frame, after the bias when there are biases, glow included,
  in ADU-eq; the note names the side, and only its constant part is light), and the pixels above
  20 ADU-eq. A frame the cap skipped reads `skipped (...)`, one that could not be read
  `error: ...`.
- **LIGHTS TABLE**, one row per light, on G1: the time, `sky` (how bright the sky is above the
  black), `noise` (how much a pixel differs from its neighbours), `bright` (the pixels brighter
  than their neighbours by more than 6 times the noise: stars and hot pixels), `single` (those with
  no bright neighbour: hot pixels), `hot` (the master's hot pixels against the master, 1 = the
  same) and `low` / `high` (half of the master's hot pixels lie between the two).

```
  FRAMES TABLE
     no  file                  time        mean   noise   diff.   bands      hot     end   light    side   >20   [the green pixels G1; mean = how far the frame is above the black, ADU; ...
      1  DSC_0034.NEF          00:48:53   -0.45    1.46    1.47     4.3    0.826    -2.3   +0.02   +0.03   115   to discard: the hot pixels are at 0.826 of the master, below 0.85, that is more than 2.0 degrees below the end of the series (1.07)
      2  DSC_0035.NEF          00:50:53   -0.47    1.46    1.47     4.3    0.846    -2.1   +0.00   +0.02   110   to discard: the hot pixels are at 0.846 of the master, below 0.85, that is more than 2.0 degrees below the end of the series (1.07)
      3  DSC_0036.NEF          00:52:53   -0.41    1.48    1.49     5.0    0.900    -1.5   +0.05   -0.03   125
```

#### ADU scale explained

The last section of the report, and the window's tab of the same name: what one ADU means on the
open set, in plain words, in the file's ADU, in ADU-eq and in electrons. Its rows give the file's
range, what 1 ADU-eq is, the step of the file's values (`value step`), the electrons, the read
noise, the noise on one dark and the dark current, the noise of the masters, the set's
thresholds, what check 3 found (`what was found`), the sky of a light (with lights) and the
saturation; four paragraphs then say why a fraction of an ADU in the master matters, with the
set's own numbers. The yardstick is the noise left in the masters: the row
`master noise` gives the per-pixel noise of the dark master (check 9's) and of the lights stack,
with the mean and with the median, and every light check 3 finds is also written as a fraction
of them. In the window the masters' noise and the light found are in bold.

The electrons come from a published source, not from a measurement of the program:
photonstophotos.net (Bill Claff), from the DxOMark curves, for the Nikon D3300 (gain 2.07 e-/ADU
at ISO 400 and 0.53 at ISO 1600, full well 34446 e-, QE 56 %), with the source's warning that its
method overestimates the gain on small sensors. For another camera the row reads
`unknown for <camera>`, and the first paragraph ends by saying that the camera is not in the
application's table, so no figure of the section is in electrons and the source's full well and
read noise are missing.

### Comparing with a partner: `--against`

`--against DIR` compares the session's darks with another folder of darks, a library or another
session: its darks are decoded the same way and their median master is compared with the
session's. `INDEX` then adds:

- `partner`: the partner's folder, index, frames, settings and label;
- `darks / partner`: the ratio of the session's darks to the partner's on the pixels hot in both
  masters (above 20 ADU-eq in each), with its quartiles, the pixel count and the degrees;
- `shared pixels`: how many of the session's pixels above 50 ADU-eq the partner has above 50,
  and how many of the partner's above 50 the session has above 20;
- `lights / partner`: the lights against the partner, through the session's darks;
- `partner verdict`: check 2's thresholds on that ratio (without lights, on the darks' ratio).

Below, a session of 35 darks and 82 lights against a library of 30 darks made at the same ISO
and exposure: 0.45 on 183 pixels; the library ran 6.9 degrees warmer than the session's darks
and 6.4 warmer than its lights, so it is subtracted as it is, with the cosmetic correction on.

```
    partner            : D:\Astro\MyDarkLibrary\darks: idx33 (32.9 ADU-eq; frames read 30 of 30, ISO 1600, 120.2 s); label MyDarkLibrary-idx33
    darks / partner    : in the session's darks the hot pixels are 0.45 times what they are at the partner, at the same settings (half of them between 0.43 and 0.47; 183 pixels hot in both), that is the session's darks are 6.9 degrees colder than the partner
    shared pixels      : 32 of the session's 32 above 50 ADU-eq are above 50 at the partner too (100 %); 152 of the partner's 174 above 50 are above 20 in the session (87 %)
    lights / partner   : in the lights the hot pixels are 0.48 times what they are at the partner (worked out through the session's darks), that is the lights are 6.4 degrees colder than the partner
    partner verdict    : WARNING: subtract the partner as it is, with the cosmetic correction on (-cc=dark: Siril finds the hot pixels in it and repairs them in the lights); in the lights the hot pixels are 0.48 times what they are at the partner: the partner is warmer by 6.4 degrees. In one light the subtraction takes too much at the hot pixels; with dithering this does not show in the stack
```

A partner folder that cannot be opened is refused with `ERROR` before anything is decoded. One
whose frames have another size, or whose darks do not decode, gives a `WARNING` row and exit
code `1`, and the rest of the report stays; a dark of the partner that cannot be used is counted
in a `WARNING` line, also with exit code `1`. `--out` cannot point inside the partner's folder
either.

**A session without darks.** With a partner, the partner's darks take the place of the
session's: checks 3 to 9 run on them (so you also learn how good the library is), check 2
compares the lights with their master, and the index shown is the partner's, on the row
`darks (partner)`, with the partner's label at its end. The label on the `label` row, and the big
one on the window's Index tab, stays the session's own: its folder's name and the index its
lights ask for, the number of the `lights` row (`like a dark of idx29`), so you can name the
session's folder with it. The report says so: its `darks` row reads `(none; the darks of the
partner ... are used)` and its darks line `=== DARKS (the partner's, ...)`; the rows `partner`,
`darks / partner`, `shared pixels` and `lights / partner` are left out, since there is nothing
left to compare the partner with; and `darkscheck-darks.csv` and the maps of `--out` describe
the partner's darks. For example, a session of 87 lights and no darks, against a library of 30
darks, reads lights / dark 0.43 over its 87 lights (every light is measured): the library ran
7.2 degrees warmer than the night, to subtract as it is with the cosmetic correction on; its label reads
`MySessionFolder-idx29`.

### The lights of another session: `--lights`

The same question asked darks first: open the library (or a session with darks) and give the
lights of another session with `--lights <folder>`, or choose them with **Choose lights...** on
the window's **Match with lights** tab. The folder is a session, whose `lights\` is taken, or a
folder with the lights in it. Those lights replace the open folder's own in the whole run: the
session row `lights` names them and says they were chosen by you, check 1 compares the darks'
settings with theirs, check 2, the lights table and `darkscheck-lights.csv` describe them, and
the `lights` row of `INDEX` says what dark they are like; the darks' index and label are the
open folder's and do not change. The figures are the ones the same lights give from the
folder's own `lights\`: the library of the example above, given those 87 lights, reads the same
0.43, on the same 3933 pixels. A lights folder that does not exist or holds no frame is refused
with `ERROR` before anything is decoded, and `--out` cannot point inside it. A session whose
`lights\` holds no frame is refused too: the files beside it (a stacked `result.fit`) are never
taken as lights. A folder with
lights and no darks still needs its partner, whichever lights it is given.

### FITS frames

A FITS file does not carry the black level (a FITS converted by Siril keeps the camera's
pedestal), so for FITS frames the black is the median of the first bias when
there are biases, otherwise of the first dark; the `=== DARKS` line says where it comes from. Nor
does it carry the white: the saturation of a FITS is read at the file's own white (65535 at 16
bits), so a 12-bit camera that saturates at 4095 inside a 16-bit FITS does not show as
saturated.

### Writing the files: `--out`

`--out DIR` writes into DIR the report (`darkscheck-report.txt`), a CSV file with every figure
per frame and per plane (`darkscheck-darks.csv`, `darkscheck-biases.csv`, and
`darkscheck-lights.csv` when the session has lights) and the maps of check 3 on the G1 plane, as
PNG files (`darkscheck-map-dark.png`, `darkscheck-map-bias.png`,
`darkscheck-map-dark-minus-bias.png`; one block is a 4 x 4 square, and each map is stretched
between its own 1st and 99th percentiles). It prints `-> written: <path>` for each file. The
names are the same in both languages. When DIR still holds files of these names from an
earlier run that this run does not write (the biases' CSV after a run without biases, say),
they are removed, so that the folder holds one run's files, and each is named with `->
removed: <path>`; one that cannot be removed, because another program has it open, is named
with a `WARNING`. No other file of DIR is touched. Nothing is written into the session: a DIR that is the
session folder, or a folder inside it, is refused with `ERROR` before the analysis starts,
whichever way the folder was typed: beside the darks of a library kept as `<name>\darks`, or
through another name of the same folder (a junction, a `subst` drive).

### Only the metadata: `--inventory`

Reads the metadata without decoding the pixels: under three seconds for a session of 82 raws.

```
=== SESSION: D:\Astro\MySessionFolder ===
    darks              : darks\ (20 frames .NEF)
    biases             : biases\ (30 frames .NEF)
    lights             : lights\ (32 frames .NEF)
    camera             : Nikon D3300
    darks exposure     : 119.2 s at ISO 400 (all frames)
    biases exposure    : 0.05 s at ISO 400 (all frames)
    lights exposure    : 119.2 s at ISO 400 (all frames)
    darks interval     : 2026-08-13 00:48:53 -> 2026-08-13 01:28:52 (39 min); 20 frames every 120.0 s; no gap over 5 s
    lights interval    : 2026-08-12 23:22:25 -> 2026-08-13 00:45:41 (1 h 23 min); 32 frames every 151.0 s; 31 gaps over 5 s (the longest 125 s before frame 26)
    match              : OK: the darks have the lights' exposure (119.2 s) and ISO (400)
    bias               : OK: 0.05 s

  DARKS
     no  file                  time      exposure   ISO     gap
      1  DSC_0034.NEF          00:48:53     119.2    400       -
      2  DSC_0035.NEF          00:50:53     119.2    400     1 s
```

- `<group> exposure`: the group's most frequent exposure and ISO; when not every frame has them,
  it says how many do: `(86 of 87 frames; different exposures or ISOs)`.
- `<group> interval`: from the start of the first frame to the end of the last, how many frames
  have a time and an exposure, the median interval between two starts (the cadence), and the
  gaps over 5 s between the end of one exposure and the start of the next. Darks taken frame
  after frame have none; a gap means Live View, a menu or the camera left alone, so the sensor
  cooled.
- `WARNING` under an interval: the file names are not in the order the frames were taken (the
  camera's counter passed 9999, or the names have no leading zeros). The frames are read in
  the order of their names, so the pauses, the warming of check 4 with its frames to discard,
  and "the first" and "the last" light of check 2 may be wrong; the line names the first two
  files out of order. Rename the files so that their names sort in the order of the night.
- `match`: `OK` when the darks have the lights' exposure (within 2 %) and ISO, `WARNING` with
  both settings when they do not, `UNMEASURED` without lights. A setting both groups give and
  that differs is a `WARNING` even when the files do not state the other one; `UNMEASURED` is
  then left for files that do not state a setting, with nothing known to differ.
- `bias`: `OK` with the exposure when the biases are at most 1 s, `WARNING` above, `(none)`
  without biases. Biases at another ISO than the darks are not used: a `WARNING` line names the
  two ISOs, every figure is worked out without them, and the exit code is 1, as for biases of
  another size.
- `gap`, in the tables, is the time from the end of the previous exposure to the start of this
  one. The time comes from the EXIF of a raw (the camera's clock) and from the `DATE-OBS` of a
  FITS (UTC, as Siril writes it).

## The window

`DarksCheck.Wpf.exe [--lang en|ro] [folder]`. The language is chosen as in the console, English
by default. Without a folder it asks for one at start: a Siril session folder (the one with
`darks\`) or a library of darks. The analysis starts by itself, the same as
`darkscheck <folder>`, with a progress bar and a **Stop** button, and the result fills eight
tabs:

- **Summary**: the session's lines, then checks 2 to 9 and INDEX in the report's order, check 2,
  how well the dark fits the lights, right under them (with the darks' and the lights' indexes on
  rows of their own and the overlap at each threshold as a table); every check is a card of rows,
  its verdict a coloured chip (green `OK`, amber `WARNING`, red `REDO`, grey `UNMEASURED`) with the
  rest of the text beside it. Darks that do not have the lights' settings stand out: the
  `match` row is then drawn large and in red, and so are the verdict of check 2 and the
  partner's verdict when they say not to subtract the dark, or the partner, as it is. The verdicts of checks 3 and 4 put each statement on a line of its
  own. The hot-pixel card keeps only the stability, one statement per line, and the verdict; the
  rest is on the Hot pixels tab. Check 9 shows what the master would be with fewer or more
  frames as a table; with lights, a dropdown above it sets how much noisier the stack may be than with an ideal dark master,
  5 % or 10 %. Choosing judges check 9 again at once, without reading the frames; every
  analysis starts at 10 %.
- **Frames**: the frames table, every column header with an explanation under the mouse, and
  beside it three charts, frame by frame: the hot pixels against the master (the warming, with
  the end of the series and the two bounds of check 4), how much each frame differs from the master (with
  the line at 1.5 times the average noise) and the random banding (with the line at 1, no banding).
  A frame to discard shows its `end` value in bold and its reason on a second line, in
  yellow.
- **Maps**: the three maps of check 3 (master dark, master bias, dark minus bias), the same as the
  PNG files of `--out`, each with its row of the report under it.
- **Hot pixels**: the rows of check 6 and the chart of check 9: how much noise is left after the
  mean of more and more frames, against a dotted line of what a random noise would leave (4 times
  the frames, half the noise); hold the mouse over a point to see its figures.
- **Match with lights**: first the card **Lights from another folder**, the window's `--lights`:
  **Choose lights...** (a session, or a folder with the lights in it) and **Lights of the open
  folder**, for the question "do the open darks fit that session's lights?". A choice, or going
  back to the folder's own lights, analyses the open folder again at once; the choice holds for
  the open folder only and is dropped when you open another.
  Then the rows of check 2, the chart of every light against the dark (how hot the master's hot
  pixels are in it) with the bounds as lines (0.9 and 1.1 green, as it is; 0.7 and 1.4 amber,
  a few degrees off; 0.4 red, much warmer; no lines when the darks are made at other settings
  than the lights, where every point is red), and the lights table. When what the subtraction leaves is
  under the noise of a light further out, the two green lines stand at the ends of that wider
  band (0.80 and 1.20, say), the points inside it are green and the sentence above the chart
  says so.
- **Index**: the label in large type with **Copy label** (it goes to the clipboard, and you
  rename the folder yourself), the INDEX rows, and the partner: **Choose partner...** (a library
  or another session) and **No partner**. Choosing or dropping the partner analyses the open
  folder again at once; the partner holds for the open folder only: it is not kept when you close the
  program and is dropped when you open another folder, like the lights folder. A session
  without darks opened without a partner shows the problem
  card with **Choose partner...**: choose the library and the analysis runs again with its
  darks; the label shown is then the session's own, on its lights' index, and the text under
  it says so.
- **ADU scale explained**: the rows and the paragraphs of the report's last section.
- **Report**: the console's text, the same to the byte.

With `--lang ro` the tabs are Rezumat, Cadre, Harti, Pixeli fierbinti, Potrivire cu lights,
Index, Explicatii scara ADU and Raport. A screen reader such as Narrator reaches what each tab shows, not only the
tabs' names.

The top bar holds four settings: `THREADS`, how many frames are read at the same time (empty =
half the cores); `MAX FRAMES`, how many frames of a group are held in memory (60 by default;
every light is measured); `SIGNAL / ISO STOP`, how many times the signal grows at every ISO stop,
so that every frame is worked out at ISO 400 (2 = it doubles at every stop); and
`DEGREES / DOUBLING`, by how many degrees more the dark current doubles, from which the report's
degrees are worked out (6). The four are read when a folder is opened, and when a choice of
lights or partner analyses it again, and are remembered between starts in `%LOCALAPPDATA%\DarksCheck\settings.json` (the partner and the chosen lights are not:
they hold for the open folder), the only file the window writes outside the folder
you export to besides its log ("Logs" below); a value that is not a positive number with `.` as its decimal separator means the
default, and the field says it is invalid. The console always runs with a gain of 2 and 6 degrees
per doubling.

**Write the files...** writes the files of `--out` into a folder you choose; the dialog opens in
the folder above the one you opened. The folder you opened is refused, as are the partner's and
the chosen lights' folder, so choose a folder outside them.
**Help**, or the F1 key, opens the window's manual in the suite's wiki, in your browser, at the
section of the tab on screen; before a folder is opened, and while it is read, at the section on
opening a folder, and on the card of a folder that cannot be analysed, at "When something goes
wrong". The manual is in English.
**About** shows the version, the licence and the six third-party components the program
ships, LibRaw's three libraries listed apart from it, with where their licence texts are. On a
screen too low for it, its cards scroll and the Close button stays in view.

## Logs

Both programs keep a log of what they did, for the day something goes wrong. To report a problem,
attach the whole `log` folder: it holds what is needed to see what happened.

**Where it is.** In a folder named `log` beside the program: `log\darkscheck.log` beside
`darkscheck.exe`, `log\DarksCheck.Wpf.log` beside `DarksCheck.Wpf.exe`. When that folder cannot
be written (a program under Program Files, a read-only drive), the log goes to
`%LOCALAPPDATA%\DarksCheck\log` instead, and its first line says so. Past 1 MiB a file is left
and the next one is started (`darkscheck_01.log`, `darkscheck_02.log`, ...); the five most recent
files are kept and the older ones deleted, so the folder holds about 5 MiB per program at most:
an analysis of a session of 20 darks, 30 biases and 32 lights, against a library of 30 darks,
writes about 200 KB, so the log keeps some twenty-five of them. Two windows open at the same
time write into the same file, each line marked with its process. The analysis writes nothing
into the session folder or the library; keep the program itself outside them, since its log is
written beside it.

**What is in it.** One line per event: at the start the version, the command line, the Windows
and .NET versions and the folders; each folder opened, with its frame counts; every file read,
with what its header or the camera says; every frame decoded, with the time it took; each run's
options, outcome and the time each stage took; the figures behind every verdict; every file it
writes for you; in the window, the dialogs and the buttons pressed; every error with its
technical details; the first time LibRaw cannot be loaded, which of the Visual C++ runtime's
DLLs Windows cannot load; at the end the exit code and the time taken. The log's own words are
English whatever `--lang` says; an error's or a refusal's message appears as you saw it, so in
Romanian under `--lang ro`. It holds the paths of your files and the figures measured on them,
not their pixels.

**How much.** The environment variable `DARKSCHECK_LOG` sets the level: `off`, `fatal`, `error`,
`warn`, `info`, `debug` (the default) or `trace`, which adds every header card of each FITS frame
the analysis decodes (`--inventory` reads headers only, so it adds none); `off` writes no log and
creates no folder. In a command window, `set DARKSCHECK_LOG=trace` holds for the programs started
from that window; for the window started from a shortcut or from Astro Darkroom, set it once with
`setx DARKSCHECK_LOG trace` (or in Windows' environment variables) and start the program, or
Astro Darkroom, again.

## Licence

DarksCheck is free software, under the GNU General Public License version 3 or, at your option,
any later version: see [LICENSE](LICENSE). What the programs ship from others is listed, each
with its licence and why it is compatible, in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
The whole text of each of those licences is in the Astro Darkroom suite's notices, where About
points: `THIRD-PARTY-NOTICES.txt` in the suite's folder, beside the programs, and
[../AstroDarkroom/THIRD-PARTY-NOTICES.md](../AstroDarkroom/THIRD-PARTY-NOTICES.md) in this
repository.

## For developers

The rules of the work are in `CLAUDE.md` and `.claude/rules/kit/process.md`; the behaviour, with
IDs, in `docs/requirements.md`; the decisions in `docs/decisions/`; how the code works, area by
area, in `docs/design/`; the figures measured on the real sessions in `docs/validation.md`; the
history of the versions in `CHANGELOG.md`. The analysis the tool grew out of, its Python scripts
and their report, is in `prototype/` and `docs/validation/`. The raw and FITS readers are copied
from LightsCheck, which copied them from FlatCheck. This file is the user documentation; the
comments in the code do not repeat it.

### Building

Windows 10 or 11 (x64) and the .NET 9 SDK, 9.0.318 or a later 9.0.3xx (`global.json`); the
projects target .NET 8, which that SDK builds. From this folder:

```
dotnet build DarksCheck.sln -c Release
```

The full gate, the one every commit runs (format check, strict build, tests):

```
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1
```

The two executables, each one self-contained file with the libraw DLLs inside:

```
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/release.ps1 -Version 1.0.0 -PublishOnly
```

writes `artifacts\1.0.0\console\darkscheck.exe` (67 MB) and `artifacts\1.0.0\wpf\DarksCheck.Wpf.exe`
(141 MB) and changes no tracked file; the `.pdb` and `.xml` files beside them are not needed to
run them. `-Version` only names the folder: the version the programs print is `<Version>` in
`Directory.Build.props`.

Each file carries LibRaw's four DLLs, `raw_r.dll`, `jpeg8.dll`, `lcms2.dll` and `zlib1.dll`, and
extracts them when it starts; the Visual C++ runtime they need is not inside ("Getting it").
Published another way, without `-p:IncludeNativeLibrariesForSelfExtract=true`, the four DLLs land
beside the executable and must stay there: an executable copied alone cannot read raws. Its
error then names the runtime too, since the loader's own error never does: it names
`libraw.dll`, or says only `Dll was not found.`, whatever is missing. The log keeps that error,
and its runtime line says whether the four runtime DLLs load.
