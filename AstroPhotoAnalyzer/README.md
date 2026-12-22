# AstroPhotoAnalyzer

A print-readiness check for a finished astrophoto. Open the stretched image you would send to
print, a TIFF, PNG or FITS, for example as it comes out of Siril, and it tells you, in the order
the decisions are made, how to send it: the file format, whether the background survives the
paper's black, the colour cast and the gradients, the largest print size the real detail supports
from the distance it will be seen at, and how much denoise the print version needs. Every
recommendation comes with the figure it measured and the threshold it judged it by.

It measures and recommends; the export itself is made cleanly from Siril. Besides its report and
its log (see "Logs") it writes a file only when you ask for it: from the window's **Curves
Editing** tab, a new FITS with a suggested contrast curve applied; from its **Colours for paper**
tab, a new FITS or 16-bit TIFF with the colours the paper cannot reproduce fitted to it; from
its **Crop with aspect ratio** tab, the part of the image that goes on a frame you already
have, as a new file of the same kind as the image. The image you open is never modified.

There are two applications, and both give the same figures: the window,
`AstroPhotoAnalyzer.Wpf.exe`, with a dark theme, and the console, `AstroPhotoAnalyzer.exe`, which
prints the report as text. Both speak English, or Romanian with `--lang ro`; the words change,
the figures do not.

## What it needs

- **A finished, stretched image**: a TIFF, PNG or FITS (`.fit`, `.fits`, `.fts`), or a JPEG; the
  extension decides how the file is read. A linear image, a stack before its stretch, is refused
  with a message instead of being measured wrong: the median of a stretched image sits around
  0.08 to 0.25, that of a linear stack around 0.001 to 0.01, and under 0.02 the tool stops. A
  FITS whose values are not between 0 and 1 (a 32-bit file on a 0 to 65535 scale, as some
  stacking programs write) is refused the same way when more than half of its values are over
  1: save it from Siril as 32-bit on a 0 to 1 scale, or as 16-bit, and analyse that file. The
  pixels are measured as sRGB; an embedded ICC profile is named in the report, not applied. A
  file without one gets a caution, since the lab will assume sRGB; a FITS, which Siril mostly
  writes without a profile, gets only a note to include sRGB in the file you export for the lab.
- **The paper's Dmax**, the depth of its black, which decides how dark a tone can be and still
  print apart from black. It comes from the print medium, baryta (Dmax 2.4), canvas (1.5) or a
  C-print under acrylic (`acrilic`, 2.2); or from your paper's own Dmax; or, best, from the ICC
  profile of the paper on the printer that will print it, which a lab usually publishes. The same
  paper on another printer has another black, so the profile of the pair is the one that counts.
- **Optionally, a plate-solved FITS**, so that the dark nebulae in the frame are found by name.
  Siril writes the result of plate solving, the WCS, into the FITS header. A TIFF or PNG exported
  from Siril carries no header, but the stack it came from does: give that FITS with `--wcs`, or
  in the window's "Sky coordinates (WCS) from a FITS" field. It must have exactly the image's
  size.

## Getting the programs

The window comes with Astro Darkroom, the suite this repository publishes, one zip with the .NET
runtime inside; the repository's front page, [`../README.md`](../README.md), says where to
download it and how to build it from a checkout. The console is not in the suite; build it from
this folder, as "Building" below shows.

## The window

```bash
AstroPhotoAnalyzer.Wpf.exe "D:\Astro\MyImage.tif"
```

```bash
AstroPhotoAnalyzer.Wpf.exe --lang ro "D:\Astro\MyImage.tif"
```

The window opens maximized. An image given on the command line is analysed at once; without
one, the dialog to open one comes up. The interface is in English without `--lang`; `--lang ro`
(or `--lang=ro`), anywhere among the arguments, puts it in Romanian, and `--lang en` in English.
An unknown value is said in a message, and the window opens in English. Started from the Astro
Darkroom launcher, it speaks the launcher's language.

**On the left, the parameters**, then **Analyse**:

- **What you print on** and **Dmax**. The Dmax field shows the value the analysis will use: choosing
  a medium writes that medium's Dmax into it, and you can type your paper's over it (emptied, it
  means the medium's again). **From ICC profile...**, beside it, lists the printer profiles
  installed in Windows, each with its Dmax, and **Choose file...** adds a `.icc` or `.icm` file
  from anywhere; **Use** writes the chosen profile's Dmax into the field and, with an image
  open, runs the analysis again at once. The profile in use is shown in the top bar, under the
  image's name, with its Dmax; **Clear** beside it drops it, puts the medium's Dmax back and runs
  the analysis again. Typing another Dmax over the profile's, or choosing a medium, drops it
  too (the bar says so; those apply at the next **Analyse**). The medium keeps its name, and
  Appendix F of the report names the profile the Dmax came from. The chosen profile is
  remembered in `%LOCALAPPDATA%\AstroPhotoAnalyzer\settings.json` and is still in use when the
  window is next opened; if its file has gone meanwhile, the bar says so in red and the medium's
  Dmax is used until you choose another or press **Clear**.
- **Viewing distance** (empty: 1.5 x the diagonal of each print size), **widths to try**,
  **print proportions** (empty: the image's own, no crop), **extra target background to try**
  (one more row in the background simulation), **sky coordinates (WCS) from a FITS**,
  **passepartout** and **frame**. Hover over the distance, the proportions, the target
  background, the WCS, the passepartout or the frame to read what it means, where its default
  comes from and when to change it.
- Numbers take a decimal point, whatever the language of Windows. The parameters apply to the
  next analysis.

Give the viewing distance when you know it. Left empty, it is 1.5 x the diagonal of each size,
and no size is recommended: a star's size on paper and that distance both grow with the print, so
the test answers the same at every size, and the report only says up to which width the image is
equally sharp from its natural distance (no width when every one of the list is over 100 cm).
A starless image has no stars to measure: its sizes are
judged by the dpi alone (180 dpi without a distance). An image counts as starless with fewer than
20 stars, or fewer than 10 per megapixel: a strong denoise can leave a few dozen soft blobs on a
starless frame, too few to judge the detail by. A star must stand 12 times the local noise
over its surroundings, so the grain of a stretched sky is not counted as one; faint stars are
left out with it, and the resolution is the bright stars'.

**On the right, nine tabs.** Most figures have a line under them saying what they measure and,
where one applies, the threshold they are judged by. A screen reader such as Narrator reads what
each tab shows.

| Tab | What it shows |
| --- | --- |
| **Report** | The decisions, in the report's order, each with its verdict chip and its "because:" line; the whole text report behind a check box. |
| **Tones** | The L\* histogram, with paper black as a red line and the visibility threshold L\* 15 as a dashed yellow one; the tonal figures, the background level among them; the background simulation, with a **Preview** button on every row and, above it, a **Show intervals** list that puts beside the dust's and the sky's L\* the range their patches lie in (the middle half, or all but 10 % at each end; the figures and the verdict stay the same); under it, the definition of the dust and the sky used on this file, a red line when the file has no WCS and the **Dust / sky map** button; the tab's landmarks in level and in L\*; how to read the tab. |
| **Export** | The JPEG table, with what its columns mean and, when a quality under 100 spoils the stars and the edges, which one and by how much; the size of the 8-bit TIFF; the 16 to 8 bit rounding; the test that lifts the shadows, marked when the 16-bit original is worth keeping; the flat areas, how wide the flat steps of the 8-bit sky would print and on what share of the frame, which decides the banding risk. |
| **Resolution** | The stars' FWHM, in the centre and in the four corners, and the real detail it leaves; the table of print sizes; the scale of dpi against viewing distance. |
| **Colour** | The background colour, R / G / B, taken on the sky patches, with its chroma in L\*a\*b\*, which decides the cast, and the two level figures that name its direction; the four corners and the four edges against it, each on its own sky pixels, a flagged one marked "! coloured" or "! neutral"; how to read them. |
| **Curves Editing** | Suggested contrast curves, computed with the analysis: see below. |
| **Colours for paper** | The image with the colours the paper cannot reproduce fitted to it, in three variants, each compared with the original across a line you drag, to save as a new FITS or 16-bit TIFF: see below. |
| **Soft proof** | What the paper would do to the image, through its ICC profile, the way Lightroom soft-proofs: see below. |
| **Crop with aspect ratio** | The image with a rectangle of your frame's proportions over it, to choose what is left out and save the rest: see below. |

**Save the report...** writes `Report.txt` beside the image by default (`Raport.txt` in
Romanian), byte for byte what the console writes with `-o`, and says under the buttons where it
wrote it, or, in red, why it could not (a file another program holds open, a folder that refuses
writing). **Help**, or the F1 key, opens the manual,
<https://github.com/tcarean/AstroDarkroom/wiki/AstroPhotoAnalyzer>, in your browser at the
section of the tab you are on: before an image is analysed and while it is being analysed, at
the section on opening an image; on the red "The analysis failed" card, at the table of what to
do. The manual is in English. **About**, beside it, shows the version, the licence and the
components the tool uses.

Two windows open from the **Tones** tab, both maximized and both for looking only: they compute
nothing and show what the analysis decided. Esc closes them; F1 opens their section of the
manual.

- **Dust / sky map** paints the five classes of 32 px patches over the whole image, each in its
  colour, with its share of the patches and its definition in the legend, the image's own
  thresholds and, for the dust and the sky, the L\* the verdict took; the classes are those of
  "How the background is judged" below. With a WCS it circles the catalogued clouds and writes
  the names of the darkest 15 on the image; the list beside it names them all, each with its L\*,
  its target and its patch count, the one place the window lists the clouds. Every layer has
  its check box, so do the clouds (disabled without a WCS), and the list of clouds has **All** /
  **None** and a check box per cloud. It is made for checking the classes by eye on your own
  images.
- **Preview**, on a row of the simulation, shows the image lifted to that row's background level
  (the "as is" row included). Its two check boxes colour the 32 px patches under paper black and
  those under L\* 15, the patches the simulation table counts, not single pixels: a stray darker
  pixel does not show on paper. Both start unchecked, so the window opens on the image alone,
  and each box's label gives the share of the patches in its class either way; the first is the
  row's "pure black" figure.

### Suggested contrast curves

The **Curves Editing** tab is filled right after the analysis, so it is ready when you open it:
a gallery of the original, then three or four suggestions, **Gentle**, **Moderate**, **Strong**
and, when the peaks still have room under 0.92 of the scale, **Maximum**, each at the size that
fits the window, filling the tab's area; when the area grows (a larger screen, a resized
window) the gallery is computed again by itself. Choose **Print** or **Screen** for the evidence
under them. Browse them with **< Back** and **Next >**, or with the Left and Right arrow keys.

The curves are contrast curves: they do not move the sky, they spread the classes above it,
taking the peaks towards 0.92 of the scale. Their points come from the classes of the
**Tones** tab: the dust and the sky, then the brighter classes above them; each point carries its
class's name, the same as on the map. A sky too dark for paper is not lifted with a curve: lift it
at the stretch, as the **Tones** tab recommends, then come back.

**Put dust on paper black**, ticked when the window starts, also moves the dust, for **Print**:
every curve puts the dust on the black of your paper (the Dmax field), lowering it when the
stretch left it above, which is where a bright stretch gains contrast between the dust and the
sky, or lifting it when it would have printed as solid black. The dark part of the sky is held
in place, so the sky stays as it is, and the move is the same in **Gentle**, **Moderate** and
**Strong**: those differ above the sky only. The curve then has one or two more points, **dark
sky** and sometimes **under the dust**, listed with the others. Untick the box for the curves
that leave the dust where it is. The box is unticked and greyed, with the reason beside it,
where it can do nothing: with **Screen** chosen, on an image without enough dust (the darkest
part of the sky then stands in for it), and when the sky itself is too close to the paper's
black. The first time you untick it, or choose **Screen**, the other set of curves is computed;
after that, going back and forth is immediate. When the peaks are already at or
over 0.92 of the scale, no curve is suggested, since these curves lower no point and the image is
already at the ceiling; the tab says so in red, as it does when a class the curves need is empty.

Under the image, each suggestion shows its evidence: the curve's points, the L\* of the five
classes before and after, by how many percent the noise of the sky grows or drops, and how many
pixels end up clipped. A curve that moved the dust adds where the dust went, by how many percent
its difference from the sky changes on paper, by how many percent the noise in the dust grows
(lowered) or drops (lifted), and how much of the image ends under the paper's black. Without the dust moved, **Print** and
**Screen** give the same curves; **Print** adds the paper's checks: a
background too low, the noise taken over the print target by the curve (an image whose noise is
already over it before the curve gets no warning here) and, when the Dmax came from an ICC profile,
how much of the image the paper cannot hold, in tone or in colour (a figure only: what
the paper cannot hold is corrected locally, in the editor with the soft proof on, not with the
curve).

Two buttons under the image:

- **Curve...** opens the table of the points (input and output, to three decimals) and two
  charts: the whole curve, and the shadows enlarged, where the dust and the sky sit. The table is
  made for redoing the curve by hand in Siril: *Curves Transformation*, *cubic spline* mode, the
  same points on R, G and B. F1 there opens the manual at that window's section.
- **Save as...** writes a new `.fit` file with the curve applied to the whole image, whatever the
  input's format. From a FITS it keeps every card of the header (WCS, exposure, instrument) and the
  data's encoding, and adds `HISTORY` lines with the suggestion and its points; from a PNG, TIFF or
  JPEG it writes a 32-bit float FITS, without the source's ICC profile. A WCS given in the "Sky
  coordinates (WCS) from a FITS" field serves the analysis only and is not written. The new file
  shows in Siril the same way up as the image you analysed. The input image is never modified, and
  saving over it is refused.

### Colours for paper

The **Colours for paper** tab needs the ICC printer profile chosen for the Dmax (**From ICC
profile...**); without one it shows only a sentence saying so. It takes the pixels the **Soft
proof** tab paints in red, the colours the paper cannot reproduce, and lowers their saturation,
each along its own hue and at its own tone, to the most the paper holds there: the tone and the
hue of every pixel stay what they were. The fit stops a little inside the paper's limit, so the
colours just under the limit are eased too: that way the gamut warning of other programs,
Lightroom's for one, has almost nothing left to mark in the saved file. It is computed after
the analysis without a press, once the soft proof is ready.

- The image is a comparison: left of a vertical line is the image as it is, labelled
  **Before**, right of it the fitted one, labelled **After**. Drag the line, or the handle in
  its middle, to move it across the image; at the left edge only the fitted image is left, at
  the right edge only the original.
- The mouse wheel zooms around the cursor, up to 8:1 on the image itself, so you see its real
  pixels; hold the left button and drag to move the image; a double click fits it again. The two
  sides zoom and move together, and the line stays where you put it. The tab works on the whole
  image, which takes some seconds after the analysis (about 16 on a 23 MP image, the tab saying
  so meanwhile); only an image over 64 MP is shown as a reduced copy.
- There are three variants: **Exact** changes only the colours the paper cannot hold, or holds
  just barely, each losing just enough saturation to sit a little inside the paper's limit;
  **Soft** and **Softer** ease the colours near the
  paper's limit too, from 90 % and 80 % of it, so that a run of growing saturation keeps its
  steps instead of ending flat. **Back**, **Next** and the arrow keys move between them: only
  the After side changes, Before is always the original.
- **Show what does not fit**, on by default, paints in red the pixels whose colour the paper
  cannot reproduce: on the Before side those of the original, the Soft proof tab's warning, and
  on the After side those still left after the fit.
- Under each variant: the share of colours the paper cannot reproduce before and after, how many
  pixels changed and how much saturation they lose (more pixels than the warning marks, since
  the fit stops a little inside the limit), how many of the colours outside are dark
  tones, and the recipe for doing it by hand in another program (a mask on the tones under a
  given L\* with the saturation at a given percentage, and what it would leave). A tone too dark
  for the paper, which no loss of saturation can bring in, stays as it is and is counted: lift
  the background when you redo the stretch (the **Tones** tab).
- **Save as...** writes a new file with the variant applied to the whole image, a FITS or a
  16-bit TIFF, chosen in the dialog with the input's kind proposed. The FITS is written as the
  curves' is (a FITS input's header and encoding kept, `HISTORY` lines added, a 32-bit float
  FITS from any other input). The TIFF is 16-bit, uncompressed (about 135 MB for a 23 MP image),
  with the input's ICC profile embedded, or the standard sRGB profile when the input had none
  (a black-and-white image carries a profile only when the input's own is a grey one),
  and the variant named in its description. The save takes 10 to 30 s for a 23 MP image, under a
  wait cursor: every colour that lands on the paper's limit is checked through the profile. The
  input image is never modified, and saving over it is refused.

### Soft proofing

The **Soft proof** tab shows what the paper would do to the image, through the ICC printer
profile chosen for the Dmax (**From ICC profile...**); without one it shows only a sentence
saying so. It is modelled on Lightroom Classic's soft proofing and, like it, is for looking only:
nothing is edited, nothing is written. The proof is computed right after the analysis.

- **Rendering (intent)**: **Perceptual** (the profile's own perceptual table, Lightroom's default),
  **Relative** (the colorimetric table with black point compensation, so the image's black lands
  on the paper's black, as Lightroom's Relative), and a third Lightroom does not have,
  **Relative, no black point compensation**: every tone darker than the paper's black prints as
  that black, which is what the **Tones** tab counts as "under paper black".
- The paper's white shows as its own colour and its black as its own grey, always: the print
  as it will look beside a white. The margin around the image is that white by default, so the
  eye has it to adapt to.
- **Colours the paper cannot reproduce** paints in red the pixels whose colour the paper does
  not reproduce, by the rule of the **Curves Editing** tab, so its share, in the legend under
  the image, is the same figure.
- **Original** shows the image as it is inside the same margin, for comparison.
- **Compare with another image...** asks for a second image file and puts it through the same
  profile with the same settings, then shows the two across a vertical line you drag: this
  image left of it, the other one right of it, each labelled with its file name, zoomed and
  moved together. It is meant for two versions of one picture (before and after a curve, the
  file saved from **Colours for paper**, another stretch), so the second image must have the
  same size in pixels; one that does not, or that is still linear, is refused with a sentence.
  Every control acts on both sides, and the legend under the image gives each file's share of
  colours the paper cannot reproduce. **Change the image...** replaces the second image,
  **Stop comparing** goes back to one. Opening another image ends the comparison; analysing
  the same one again keeps it.
- **Margin**: **Paper white** by default; the others are fixed greys, white to black.
- In the tab and in the window, the mouse wheel zooms around the cursor, up to 8:1 at 100 % display scaling, dragging
  with the left button pans, and a double click fits the image again.
- **Full screen** opens the same proof over the whole screen, a comparison included, nothing else: no title bar, the
  margin filling the screen. The controls, with a **Close** button, appear while the mouse is
  over the band they occupy at the top of the screen and hide when it leaves; the keys G and O
  toggle the two boxes, I moves to the next intent, Esc or **Close** leaves the full screen, F1
  opens the manual at the Soft proof section.

Under the image: the profile's name, its paper white in L\*a\*b\* (what the image's white
becomes), its paper black in L\* and Dmax, and the warning's share.
The pixels and the screen are assumed sRGB, as everywhere in the tool; the proof is made on
the whole image, so a zoom shows its real pixels (only an image over 64 MP is shown as a reduced
copy). The controls keep their state from one image to the next and start afresh with the window.

### Crop for a frame

The **Crop with aspect ratio** tab is for a frame you already have: the image must come out in
exactly its proportions, and you choose which part is left out.

- Type the frame's **width** and **height**, in cm, with a point: `70` and `54.62`. They are
  taken as typed: 70 by 54.62 gives a rectangle wider than tall, 54.62 by 70 one taller than
  wide. A field that is not a number above 0 is named in red.
- The image fills the tab, and the rectangle appears over it, as large as fits, in the middle;
  what is outside it is darkened. Drag inside the rectangle to move it; drag one of its four
  corners to make it smaller or larger. Its proportions stay the frame's, and it cannot leave
  the image. **Largest** puts it back. It stays where you put it when the analysis runs again
  on the same image, after a changed parameter or profile.
- Under the image: the size that stays, in pixels, its share of the image, the pixels cut on
  each side, and how fine the print would be on that frame, in pixels per inch (ppi).
- **Save as...** writes a new file with the part inside the rectangle, proposed as the image's
  name followed by `_cropped_` and the two sizes: `M31_cropped_70x54.62.fit`. The file is of
  the same kind and depth as the image, and no pixel is changed:

  | The image | The saved file |
  | --- | --- |
  | FITS, 8, 16 or 32-bit integers, 32 or 64-bit reals | a FITS of the same kind, with the same header; a plate solution still points at the same sky |
  | TIFF, 8 or 16 bits | a TIFF of the same depth, uncompressed, with the image's ICC profile |
  | PNG | a PNG, 16 bits if the image has 16, with the image's ICC profile |
  | JPEG | an 8-bit TIFF with the JPEG's pixels: a JPEG saved again would be compressed again and lose detail |

  A large PNG takes ten to twenty seconds to write; the tab says so meanwhile, and a window
  closed in that time closes once the file is whole. The input image is never modified, and
  saving over it is refused.

The two sizes stay as typed when you open another image. The image in the tab is a reduced
copy, without zoom; the saved file is cut from the full image.

## The console

```bash
AstroPhotoAnalyzer image.tif
```

```bash
AstroPhotoAnalyzer image.tif --medium baryta --distance 1.5 --sizes 60,70,80 --aspect 50:35 -o report.txt
```

```bash
AstroPhotoAnalyzer image.tif --lang ro
```

The report goes to the screen, and with `-o` to a file as well. The options may come before or
after the image; `--help` lists them with their defaults, which are the window's too.

| Option | What it sets | Default |
| --- | --- | --- |
| `--medium <name>` | the print medium, which gives the paper's Dmax: `baryta` 2.4, `canvas` 1.5, `acrilic` 2.2 | `baryta` |
| `--dmax <n>` | your paper's Dmax instead of the medium's, over 0 and up to 4 | the medium's |
| `--icc <profile.icc>` | the ICC profile of the paper on its printer, whose Dmax replaces the medium's; not together with `--dmax` | none |
| `--distance <m>` | the viewing distance, in metres | 1.5 x the diagonal of each size, and no size recommended |
| `--sizes <cm,cm,...>` | the candidate print widths, in cm | 50,60,70,80,90,100 |
| `--aspect <w:h>` | the target aspect ratio, such as `50:35` (or `50x35`) | the image's own, no crop |
| `--target-bg <x>` | one more target in the background simulation, besides the 0.05..0.20 grid: strictly between 0 and 1, rounded to 3 decimals | none |
| `--passepartout <cm>` | the width of the passepartout: at least twice the frame, 0 = none | 7 |
| `--frame <cm>` | the width of the frame | 3 |
| `--wcs <file.fit>` | a plate-solved FITS of the same size, whose WCS is used to find the dark nebulae | a FITS image's own |
| `--lang en`, `--lang ro` | the language of every text | `en` |
| `-o <file>`, `--out <file>` | also writes the report to this file, which may not be the image, the `--wcs` file or the `--icc` profile | none |
| `-h`, `--help` | the help | |

The exit code follows the overall verdict, the most severe one in the report: `0` OK, `2`
caution, `3` problem, so any code but `0` means "look". `1` is an error: a bad argument or a
bad combination (a passepartout under twice the frame), a missing or unreadable file, an ICC
profile or a WCS file it cannot use, a linear image, a FITS whose values are not between 0 and
1, a report `-o` cannot write or aims at a file the analysis reads. An error prints
`ERROR: ` and its reason; the codes are the same in both languages.

The console writes UTF-8, as the `-o` file does, so a report redirected in `cmd`
(`> report.txt`) keeps every letter of a path or of a profile's name. Windows PowerShell 5.1
reads a program's output in its own code page: there a report sent through `>` or `|` shows an
accented letter as two or three wrong characters, so use `-o` for the file.

The report starts with the file and its facts (format, bit depth, pixels, compression, file
size, ICC profile), the medium with its paper black, the viewing distance and the overall
verdict. Six sections follow, in the order the decisions are made: 1. the format to send, 2. the
background and the paper, 3. the background colour and the frame's edges, 4. the size of the print,
5. denoise for the print version, 6. warnings. Each section has its verdict, and each
recommendation a mark, `-` for OK, `!` for a caution, `!!` for a problem, with a `because:` line
under it that gives the figure and the threshold. The appendices A to F follow, with the tables
behind the decisions: tones, the background simulation, export, resolution and size, the
background colour, and the parameters as used. The verdict and the first section on a test
image, a 23 MP Milky Way frame analysed with the defaults (exit code 2):

```
VERDICT: CAUTION

1. The format to send  [OK]
   - Send the lab an 8-bit TIFF with LZW compression, which loses nothing (20.7 MB). Going from 16 to 8 bits only rounds the values; nothing is lost.
     because: in the rounding a pixel moves by 0.25 of a level on average and by 0.50 at most (a rounding cannot move it by more than half a level)
   - If the lab takes only JPEG: quality 100, with the colour kept at full resolution (the 4:4:4 setting) (12.5 MB).
     because: against the original, the JPEG changes a pixel by 0.60 levels on average and by 4.5 at most; 1.2 % of the values change by more than 2 levels, at an average level of 31 (in the dark sky, where JPEG does worst)
   - At 8 bits no visible steps appear in the sky: the flat areas cover too little of the frame to show.
     because: at 151 dpi, flat areas, with no change of tone, wider than 1.0 mm cover 0.00 % of the frame (threshold 0.10 %); in the 20 small areas of smooth sky (0.4 % of the frame) a flat area is on average 2.7 px = 0.45 mm, and the noise left there is 0.32 levels
```

## How the background is judged

The second decision, the background and the paper, asks whether the darkest parts of the image
keep their tones on paper. The tool looks for the **dust**, the darkest extended structure of the
image, and the **sky**, and recommends the **lowest** background level at which the dust sits on
the paper's black without going under it and the sky reaches the visibility threshold, L\* 15; on
an image brighter than it needs to be, it says how low you can go. Levels run from 0 to 1, as
Siril shows them; L\* is the CIE 1976 lightness, 0 for black and 100 for white.

It measures on patches of 32 x 32 pixels, each read as the L\* of its mean luminance so that noise
and single pixels do not count, and sorts them into five classes on the image as it is, on one of
two paths. The report says which path it took and why, and gives each class's share.

- **The band path**, on a plate-solved FITS (a WCS with a TAN projection, in any of the usual
  FITS forms; its distortion terms, SIP, are ignored) or with `--wcs`. The band of the
  Milky Way is galactic latitude |b| under 10 degrees, and the sky is modelled from the patches
  outside it. A patch is **dust** when it lies under the band's local level (a median over
  about 480 px) or under the modelled sky by 4 times the sky's noise, that is, darker than the
  band would be there; a **bright cloud** when it lies 8 times the noise over the band's local
  level; a **peak** when it is among the brightest 0.1 % of the patches; **band** for the rest
  of the band, and outside it for a patch 8 times the noise over the modelled sky; **sky** for
  the rest outside the band. The sky's noise is the same figure on both paths, measured on the
  32 px patches, so the depth follows the stretch (about 4.5 L\* on a test image at a
  background of 0.17, 3 L\* at 0.10). The path needs the
  band and the sky outside it to hold at least 10 % of the patches each, and a frame spanning at
  least 20 degrees of galactic latitude, the band's width: it is made for wide Milky Way frames,
  where the band is a strip with sky beside it.
- **The sky path**, without a WCS, or on a frame without the band, wholly inside it, or too
  narrow for the band to be more than a gradient (a deep-sky frame spanning under 20 degrees of
  galactic latitude). The classes are relative to the sky modelled from all the patches (the
  median of each cell), with thresholds taken from the image: **nebula** more than 3 times the
  sky's noise over the model, **dust** as much under it, **bright nebula** over the level that
  best splits the nebula's tones in two, **peaks** as above. The sky's noise is measured on the
  32 px patches, so it follows the stretch, not the denoising. On a Milky Way test image without
  a WCS, this path found the dark clouds to within a few tenths of an L\* of the band path. The
  report gives the thresholds in L\*.

On either path a patch lighter than the average sky (the median of the sky patches) is never
dust, however bright its surroundings: the faint edge of a nebula, or a lane of the band lighter
than the sky, stays nebula, band or sky.

On either path the verdict measures the same way. The **sky** is the median of the sky patches.
The **dust** is the darkest extended area: the 25th percentile of the dust patches when the dust
class holds at least 5 % of the patches (fewer are cores or artefacts), or the darkest 1 % of the
sky patches, whichever is darker; the report says which one decided. When the dust class
decides and the dust sits on paper black, three quarters of the dust patches keep tones above
black, and the darkest quarter, cores that look black on screen too, prints flat black.

With a WCS, Lynds' catalogue of dark nebulae, which ships inside the tool, says which clouds are
in the frame and where. Every cloud covering at least 9 patches gets a row with its L\* (the 10th
percentile of its patches) and the background level at which it reaches paper black, darkest
first, so that you can read which clouds stay black at the recommended level.

Besides paper black there is a second question, the viewer's: a sky under L\* 15 (a grey of
level 0.148) prints apart from black, but in ordinary room light it looks almost black, however
deep the paper's black. The report gives it as a caution, and the recommended row has the dust on
paper black and the sky at L\* 15 or above. The threshold is a rule of thumb, not a measurement:
a test strip seen in the light of the room where the print will hang says more.

The section's verdict is a problem when the sky as it is lies under paper black (the sky and the
dust would print as the same black), a caution when only the dust does or when the sky is under
L\* 15, and OK otherwise. Appendix B gives the whole simulation, the grid 0.05 to 0.20 with the
image as it is among its rows; the exact level that puts the dust on paper black, also at a Dmax
0.1 lower and 0.1 higher, since a paper's Dmax on your printer is rarely known better than that;
the Dmax from which the dust as it is reaches paper black (the dust's figure alone: with the sky
under L\* 15 no paper makes the image print-safe as it is, and the report says so beside it); the
level at which the sky reaches L\* 15; and the darkest clouds.

Two cautions on reading it:

- The simulation is a gamma curve on the stretched image. A real stretch to the same background
  level (Siril, VeraLux) keeps the shadows lower, so the exact level is the curve's: read it as a
  lower bound on what the stretch will need.
- Paper black is taken as a clip: everything under it prints as one black. A lab that converts
  with black point compensation squeezes the shadows onto paper black instead, so "prints pure
  black" is then the pessimistic reading.

## How the colour is judged

The third decision, the background colour and the frame's edges, compares the colour of the sky with
a neutral grey, and the edges of the frame with the sky.

The **sky's colour** is the median, on each channel, of the patches the background section calls
sky (the band, the dust and the nebulae left out), without the bottom quarter of the frame, where
the horizon and its glow sit. Its **cast** is its distance from a grey of the same lightness in
CIE L\*a\*b\*, the chroma: over 3 it is a cast to neutralise before printing, under 3 the
background is neutral. About 2 is the smallest difference an eye sees beside a grey; on a print,
with no grey beside the sky, a cast begins to read at 3 to 5. The two level figures, G - (R+B)/2
and R - B, name the cast green, magenta, warm or cool. A colour calibration on the stars leaves
the sky its own colour, green from airglow, yellow from light pollution, so a faint green after
it is expected and not an error.

The **edges** are four corners, 15 % of the height by 20 % of the width, and the four bands
between them. Each is measured on its own sky pixels, so that the Milky Way or a dust lane
entering a corner does not pass for a gradient; a region with under a quarter of sky is measured
on every pixel, and its row says so. A region more than 3 levels from the sky on some channel is
flagged:

- **Neutral**, its channels moving together: brighter than the sky, it is most likely the
  object; darker, it may be dust at the edge of the frame or a difference in brightness left
  over (vignetting, the edge of the background correction). One note asks you to look at the
  edges before you correct anything.
- **Coloured**, its channels moving differently: a caution. Darker than the sky on every
  channel, it is a **darkening**: dust at the edge of the frame or a gradient left over, to look
  at by eye; on the bottom row, where the horizon sits, a region leaning red over blue keeps
  the horizon's name instead. Any other coloured region is named warm (on the bottom row,
  horizon glow or light pollution), cool, greenish or another colour, to correct on the linear
  data or keep as part of the composition.
- An edge flagged with the colour of the corner beside it, and less than it, is that corner's
  glow reaching along the edge: one line, the corner's, with the edge's figures under it.

On a mono image there is no cast, and no region is coloured: a flagged edge brighter than the
sky is noted as what may be the object or a difference in the background alike. Appendix E gives the sky's colour
with its L\*, a\*, b\* and chroma, and the eight regions with their deltas.

## Known limits

Some limits you may meet on your own images:

- A corner where the horizon is darker than the modelled sky counts as dust, on either path.
  Without a WCS, a dark foreground or silhouette that covers more than 5 % of the frame becomes
  the dust the verdict measures.
- An object that fills the frame is taken as the sky: the verdict's sky is then the object's own
  level. The report still says what it measured.
- On the sky path, a patch that holds a bright star reads as nebula or bright nebula, so a frame
  with stars shows speckles on the **Dust / sky map**. On a test image this moved the points of
  the suggested curves by less than 1 L\*.
- The JPEG figures are those of the tool's own JPEG encoder: another program's JPEG at quality
  100 differs by tenths of a level.
- A JPEG cannot hold an image with a side over 65535 px (a wide panorama). The tool analyses
  such an image all the same; the JPEG table is left out, with a line that says why, and the
  report recommends the TIFF.
- On an 8-bit file the sky's colour is measured in whole levels, so its chroma can differ by up
  to about 0.7 from that of the 16-bit version of the same image, and a cast near the threshold
  of 3 can fall on either side of it.

- The crop of a TIFF or a PNG keeps the pixels and the ICC profile, nothing else: a
  transparency channel, a second page and the other notes of the file are not carried, and a
  compressed TIFF comes out uncompressed. A TIFF of 32 bits per sample is not cropped: save it
  from Siril at 16 bits first.
- The crop's rectangle is placed on a reduced copy of the image: on a 23 MP image on a Full HD
  screen it moves in steps of about four pixels of the image.

## Logs

Both programs keep a log of what they did, for the day something goes wrong. To report a problem,
attach the whole `log` folder: it holds what is needed to see what happened.

**Where it is.** In a folder named `log` beside the program: `log\AstroPhotoAnalyzer.log` beside
`AstroPhotoAnalyzer.exe`, `log\AstroPhotoAnalyzer.Wpf.log` beside `AstroPhotoAnalyzer.Wpf.exe`.
When that folder cannot be written (a program under Program Files, a read-only drive), the log
goes to `%LOCALAPPDATA%\AstroPhotoAnalyzer\log` instead, beside the window's settings, and its
first line says so. Past 1 MiB a file is left and the next one is started
(`AstroPhotoAnalyzer_01.log`, `AstroPhotoAnalyzer_02.log`, ...); the five most recent files are
kept and the older ones deleted, so the folder holds about 5 MiB per program at most, some two
hundred analyses of a 23 MP image. Two windows open at the same time write into the same file,
each line marked with its process. The log is written beside the program, wherever that is: keep
the program outside your image folders.

**What is in it.** One line per event: at the start the version, the command line and the Windows
and .NET versions; every image and ICC profile read; each analysis with its parameters, its
figures, its recommendations and how long each stage took; every file written for you; in the
window, the dialogs and the buttons pressed; every error, and every problem the programs work
around without a word; at the end the exit code. The log's own words are English whatever `--lang`
says; an error's message, a refusal and a recommendation appear as you saw them, so in Romanian
under `--lang ro`. It holds the paths of your files and the figures measured on them, not their
pixels.

**How much.** The environment variable `APA_LOG` sets the level: `off`, `fatal`, `error`, `warn`,
`info`, `debug` (the default) or `trace`, which adds every header card of each FITS read; `off`
writes no log and creates no folder. In a command window, `set APA_LOG=trace` holds for the
programs started from that window; for the window started from a shortcut or from Astro
Darkroom, set it once with `setx APA_LOG trace` (or in Windows' environment variables) and start
the program, or Astro Darkroom, again.

## Building

The solution needs Windows, because of the window; the console's project builds alone on any
system the .NET SDK runs on. The SDK is .NET 10, version 10.0.405 or a later 10.0.4xx patch
(`global.json`); the programs target .NET 10.

```bash
dotnet build AstroPhotoAnalyzer.sln -c Release
```

```bash
dotnet build AstroPhotoAnalyzer/AstroPhotoAnalyzer.csproj -c Release
```

Self-contained programs for Windows x64, the console as one file you can copy anywhere and the
window as a folder:

```bash
dotnet publish AstroPhotoAnalyzer/AstroPhotoAnalyzer.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

```bash
dotnet publish AstroPhotoAnalyzer.Wpf/AstroPhotoAnalyzer.Wpf.csproj -c Release -r win-x64 --self-contained
```

## For developers

AstroPhotoAnalyzer follows the process of `ClaudeCodeStarterKit`, the folder beside it in this
repository, and is developed with Claude Code. What is where:

- `CLAUDE.md`: the project's rules and commands; `.claude/rules/kit/process.md`: the kit's
  process rules, the same in every project made from the kit. `GHID.md`, in the kit, gives the
  reasons behind them, in Romanian.
- `docs/requirements.md`: the behaviour, with IDs that the tests carry in their names.
- `docs/decisions/`: the decisions, one ADR each, with the alternatives rejected.
- `docs/design/`: how the code works, area by area; the index is `docs/design/README.md`.
- `docs/validation.md` and `docs/validation.json`: the figures measured on the reference images,
  which stay out of git; the validation tests read them from the folder that the environment
  variable `APA_TESTDATA_LARGE` names, and `AstroPhotoAnalyzer.Tests/testdata/manifest.json` holds
  their hashes.
- `CHANGELOG.md`: the changes, version by version.

The gate runs before every commit, through the git hooks and Claude Code's: the kit's shared
files, the test data's hashes, the ADR headers, the design notes, a format check, a build with
every warning as an error, and the tests except the validation ones, in about half a minute.

```bash
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1
```

The tests alone, without the validation ones:

```bash
dotnet test AstroPhotoAnalyzer.sln -c Release --filter "Category!=Validation"
```

`scripts/`, `.claude/skills/`, `.claude/agents/` and `.claude/rules/kit/` are the kit's, the same
bytes in every project, and change in the kit only. A release is cut on `main` with
`scripts/release.ps1 -Version X.Y.Z` and tagged `astrophotoanalyzer-vX.Y.Z`; `CLAUDE.md` lists
the rest. The script publishes both programs at once, into `artifacts/X.Y.Z/console/` and
`artifacts/X.Y.Z/wpf/`; with `-PublishOnly` it runs no check and changes no tracked file. The
version passed names the folder and goes into its `release.json`; the version the programs show
is `<Version>` in `Directory.Build.props`.

```bash
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/release.ps1 -Version 1.0.0 -PublishOnly
```

## Licence

AstroPhotoAnalyzer is free software, under the GNU General Public License version 3 or (at your
option) any later version: see [LICENSE](LICENSE). The components it ships from others are listed
in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md), each with its licence and why it is
compatible with the GPL:

| Component | What it does here | Licence |
| --- | --- | --- |
| SixLabors.ImageSharp | reads TIFF, PNG and JPEG, and encodes the JPEGs and the 8-bit TIFF of the compression table | Six Labors Split License 1.0 (the Apache 2.0 terms for open-source software) |
| Wacton.Unicolour | evaluates the tables of a printer ICC profile, for the paper's Dmax, for the out-of-gamut figure of the Curves Editing tab, for the Colours for paper tab and for the Soft proof tab | MIT |
| NLog and NLog.Targets.AtomicFile | writing the diagnostic log (see "Logs") | BSD-3-Clause |
| Lynds' Catalogue of Dark Nebulae (data, not code) | the catalogue of dust clouds (LDN, 1962) by which the clouds of a plate-solved FITS are recognized | published data (Lynds 1962, ApJS 7, 1), the ADC/NASA version of 1979 distributed by CDS/VizieR as VII/7A; citing the source is the only condition |
