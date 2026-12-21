# Changelog

All notable changes to this project. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/);
versions follow [SemVer](https://semver.org/). The version number itself lives in
`Directory.Build.props`; the owner bumps it.

## [Unreleased]

### Changed

- The programs run on .NET 10, supported until November 2028, instead of .NET 8, whose support ended on
  2026-11-10 (the kit's ADR 0040).

## [2.0.0] - 2026-11-29

### Added

- A **Help** (`Ajutor`) button, with an icon, between `Save the report...` and `About`; it and
  the F1 key open the manual in the browser at the section of the tab on screen, of the opening
  of an image when no tab shows, or of the table of what to do on the card "The analysis
  failed". F1 in the Dust / sky map, Preview, Curve and full-screen Soft proof windows opens
  their own section (R-186, ADR 0102).

- **Put dust on paper black**, a box on the Curves Editing tab, ticked at start (R-184, R-185,
  ADR 0101): for print, every suggested curve also puts the dust on the black of the paper,
  lowered from a bright stretch or lifted from under it, with the dark part of the sky held in
  place, so the dust stands out from the sky as much as the paper allows; the same move in
  every strength. The evidence says where the dust went and, in percent, what it gains on paper
  and what it costs in the dust. The box is unticked and greyed, with the reason beside it, for
  the screen, on an image without enough dust and when the sky itself is too close to the
  paper's black.

- A ninth tab, **Crop with aspect ratio** (`Decupare cu raport de aspect`), for a frame you
  already have: type its width and height and a rectangle of those proportions appears over
  the image, moved by dragging inside it and resized from its corners; **Save as...** writes
  what it keeps as a new file of the input's own kind and depth, proposed as
  `<name>_cropped_<width>x<height>` (R-180 to R-183, ADR 0098). A FITS crop holds the input's
  own bytes at its own BITPIX and keeps the header, with the plate solution's reference pixel
  moved; a 16-bit TIFF or PNG stays 16-bit with its ICC profile; a JPEG becomes an 8-bit TIFF,
  since a JPEG saved again is compressed again.
- **Show intervals**, a list above the background simulation of the Tones tab (R-046, R-047,
  ADR 0100): **The middle half** or **Without 10 % at each end** puts in brackets, beside the
  dust's and the sky's L\* on every row, the range the zone's patches lie in, with a note under
  the table; **None**, the choice at every start, leaves the table as it was. The ranges change
  no figure, verdict or recommendation, and the console and the saved report do not show them.
  The tab's guide has two new paragraphs, on what the two figures are and on the intervals.

### Changed

- The **Colours for paper** and **Soft proof** tabs work on the whole image instead of a
  reduced copy, so their zoom, up to 8:1, shows the image's real pixels (R-188, ADR 0118). The
  fit is computed once per image, in the background, after the proof and no longer beside it,
  and never again when the window grows: on a 23 MP image the proof is shown about 3 s after
  the analysis and the fit about 16 s after it. The two tabs hold about 0.65 GB for such an
  image, and about 2.6 GB are needed while they are computed. An image over 64 MP is still
  shown as a reduced copy, and the texts under it say so. V-015 was recorded again on the
  whole image (`docs/validation.md`).
- The fit of the **Colours for paper** tab stops a little inside the paper's limit (at 3.5,
  where the warning starts at 4), so that the gamut warning of other programs has almost nothing
  left to mark in the saved file: on two papers Lightroom Classic still marked the pixels a fit
  to the limit had landed just under it (R-187, ADR 0109). More pixels change than the warning
  marks, and each variant's evidence says so; the warning itself, in Soft proof and in Curves
  Editing, is where it was.
- F1 opens the manual instead of `About`, which now opens from its button alone (R-119, R-186,
  ADR 0102).
- Under a suggested curve, the noise of the sky is given in percent (`the noise in the sky grows
  by 26 %`) instead of a factor and a figure on the level scale (R-143, ADR 0101).
- The warning under a suggested curve that the noise passes the print target appears only when
  the curve is what takes it past: an image whose noise is over the target before any curve no
  longer gets it on every curve, against what the report says of the same noise (R-143, ADR 0101).
- In the curve window, chart labels that would run over each other start one under the other
  (R-147).

### Internal

- The validation records were made exact: 191 of the 1448 recorded figures, on eleven cases, had
  drifted by up to 0.0097 inside the tolerance of 0.01 through earlier changes and are recorded
  again as measured, so that a case sees a change under the tolerance too
  (`docs/validation.md`, History, 2026-11-16).
- A patch lighter than the average sky is no longer counted as dust, however bright its
  surroundings (R-044, ADR 0099): the faint edge of a nebula, or a lane of the Milky Way band
  lighter than the sky outside it, goes back to nebula, band or sky. The Dust / sky map, the
  dust's share of the frame and the dust's definition in the report follow. On a Milky Way
  frame the dust reads a few tenths of an L\* darker, since its light patches no longer
  count (7.7 against 8.1 on a test image, the recommended background unchanged); on a nebula
  frame the dust class shrinks (1.3 % of the frame against 6.7 % on a test image).
- In Romanian the buttons that move through the Curves Editing and Colours for paper galleries
  are `Precedenta` and `Urmatoarea` (were `Inapoi` and `Inainte`), so that `Inainte` names one
  thing on the screen, the Before side of the comparison (ADR 0090).
- Two figures that are averages are called averages (R-091, ADR 0087): the width of the flat
  areas on the 8-bit sky, which the Format recommendation, Appendix C and the Export tab called
  what a flat area "usually" measures, and the level of the values JPEG changes, which they
  said most of those values lie around.
- With a WCS, the dust and the bright clouds of the Milky Way band are no longer a fixed 5 and
  10 L\* from the band around them but 4 and 8 times the sky's own unevenness, the same figure
  the path without a WCS uses (R-044, ADR 0086): on the reference frame the dust class is the
  same share of the frame at a background of 0.10 as at 0.17 (10 %), where the fixed depth found
  half of the Great Rift on the darker stretch; at 0.17 the figures barely move (dust L\* 7.9
  to 8.1). The report and the map say the depth in L\* and the factor.

- Without a WCS, the Great Rift and the Pipe count as dust (R-044, ADR 0085): the sky is now
  modelled as the middle of each zone instead of its lower quarter, and a patch is dust when
  3 times the sky's own unevenness under that model instead of 4. On the Smida Milky Way frame
  the dust reads L\* 4.9 without the WCS against 4.85 with it (3.5 before); on deep-sky frames
  the dust verdict does not move, the nebula class is smaller and the curve anchors a few L\*
  higher.
- The Curves Editing and Colours for paper tabs have no Calculate button any more (ADR 0084):
  their previews are made at least the size the tab shows them at (never over 8 MP) and shrunk
  to fit it, so the image fills the area, and when the area allows finer previews the gallery is
  computed again by itself.

### Added

- The Soft proof tab compares the proof with another image's (R-165, R-166, ADR 0091):
  `Compare with another image...` puts a second file of the same size through the same paper
  profile with the same settings and shows the two across a dragged line, as the Colours for
  paper tab compares its variants; every control acts on both sides, each file has its own
  share of colours the paper cannot reproduce, `Change the image...` and `Stop comparing`
  replace the second image or leave the comparison, and the full-screen window does the same.
- A Colours for paper tab in the window (R-175 to R-178, ADR 0083): the colours the paper cannot
  reproduce, the ones the Soft proof tab paints in red, have their saturation lowered, each along
  its own hue and at its own tone, to the most the paper holds there, in three variants (Exact,
  Soft, Softer), with the share outside before and after, the pixels changed and what they lose,
  and the recipe for doing it by hand in another program. Save as... writes the variant applied
  to the whole image as a new FITS, or as a 16-bit uncompressed TIFF with the input's ICC profile
  (the standard sRGB when it had none), written by the tool's own writer; the input is never
  modified.
- In the Colours for paper tab each variant is compared with the original across a vertical
  line you drag, labelled Before and After (R-179, ADR 0090): the buttons change the After side
  only, the original is no longer a position of the list (1 / 3), and the red warning is painted
  on both sides, each its own. The image zooms with the mouse wheel around the cursor and moves
  by dragging, as in the Soft proof tab, the two sides together.

- A diagnostic log, for bug reports (R-170 to R-173, ADR 0069): each application writes
  `log\AstroPhotoAnalyzer.log` or `log\AstroPhotoAnalyzer.Wpf.log` beside its executable (or
  under `%LOCALAPPDATA%\AstroPhotoAnalyzer\log` when that folder cannot be written), at most 5
  files of 1 MiB each, rolled by NLog, two windows writing into one file without losing a line.
  It holds the arguments, the machine and the runtime, every image and ICC profile read, each
  analysis's parameters, figures, recommendations and stage times, the curves and the soft
  proof, every file written, the window's runs, dialogs and buttons, every error with its stack,
  those worked around included, and the exit code. The log's own words are English whatever
  `--lang` says, an error's, a refusal's or a recommendation's text as the user saw it; nothing
  more on stdout or stderr. `APA_LOG=off|fatal|error|warn|info|debug|trace` sets the level, Debug
  by default.

- A **Soft proof** tab, the last, modelled on Lightroom Classic's soft proofing and for
  looking only: the image through the ICC printer profile chosen for the Dmax, with the intent
  (**Perceptual**, **Relative** with black point compensation, and **Relative, no black point
  compensation**, the Tones tab's own model), the paper's white and black shown as they are, a paper gamut warning
  (the Curves Editing figure, in red), the original for comparison, a margin that is the paper's white by default or a fixed grey, wheel
  zoom and drag pan on the image, and a true full-screen window with keys: no title bar, the
  controls and a **Close** button in a panel that appears while the mouse is at the top of the
  screen. Without a profile the tab shows only a sentence saying so
  (R-160 to R-164; ADR 0066, ADR 0068).

- The window shows the ICC profile in use in its top bar, under the image's name, with a
  **Clear** button beside it; choosing a profile or clearing it runs the analysis again by
  itself, and the chosen profile is remembered in `%LOCALAPPDATA%\AstroPhotoAnalyzer\settings.json`
  and still in use at the next start (a profile whose file has gone is shown in red and not
  used). A Dmax typed over the profile's, or a medium chosen, now drops the profile at once
  rather than at the next run (R-155, R-156; ADR 0053).

- The interface speaks English as well as Romanian, in the console and in the window: every
  text, the report, `--help` and the errors included, is chosen by `--lang en|ro` (also
  `--lang=ro`), **English when it is not given**; an unknown value is an error in the console
  (exit 1) and a message in the window, which then opens in English. The figures and the exit
  codes are the same in both languages; the Romanian texts are unchanged, with `--lang ro`
  (R-150 to R-154; ADR 0048).

### Changed

- The preview window of a simulation row colours the 32 px patches under paper black and
  under L* 15, the ones the simulation table counts, not single pixels (R-045, R-131, ADR
  0082): the red legend's share is the row's "pure black" figure, and the sprinkle of
  stray dark pixels, which read as large zones, is gone. The note under the boxes says so.

- The paper-gamut figure of the Curves Editing tab and the Soft proof tab's warning count the
  whole colour difference, lightness included, after the round trip with black point
  compensation, over 4 (before: the hue and saturation alone, over 3, without the
  compensation): the dark saturated dust the paper prints lighter is now marked, as Lightroom
  Classic's destination gamut warning marks it, and the brighter saturated clouds the
  compensation keeps are not (ADR 0081).

- On the Tones, Export, Resolution and Colour tabs the explanation under each figure runs to just
  before the table's widest figure instead of stopping at the middle of the card, so it takes
  fewer lines: on the reference image 892 to 920 px wide instead of about 510, two lines where it
  took three to five (R-174, ADR 0080).
- The parameter card explains itself in plain words (R-026, ADR 0079), and so does Appendix F of the
  report: "Pe ce printezi" instead of "Mediu de print", "Latimile de incercat", "Proportia
  printului", "Coordonate pe cer (WCS) din FITS"; the help texts without the median or the gamma's
  formula, their numbers taken from the program's thresholds; "trebuie sa fie mai mare decat 0 si
  mai mic decat 1" instead of "strict intre 0 si 1"; Appendix F reads "printat pe baryta", "(dat)"
  instead of "(explicit)", "1.5 x diagonala fiecarei marimi" instead of "naturala" and names the
  seed. The figures are unchanged.
- The map and preview windows explain themselves in plain words (R-130, R-131, ADR 0078): the map's
  legends say "valoarea din mijloc" and "pragul sub care stau 25 % din ele" instead of median and
  percentile, "mai luminoase decat cerul" instead of "peste cerul modelat", no `|b|`, no Otsu or
  sigma; "norii de praf din catalog", with a sentence saying what a cloud's target is; the preview's
  caption, second box and note in everyday words. The figures are unchanged.
- The Soft proof tab and its full-screen window explain themselves in plain words (R-163, ADR 0077):
  "Mod de redare (intent)", the box "Culorile pe care hartia nu le poate reda" instead of
  "Avertisment gamut hartie", the paper's white and black "din 100", the three modes' help without
  the profile's table names, plainer reasons for a profile that cannot be used; the margin is no
  longer called a background. The figures are unchanged.
- The Editare Curbe tab and the curve window explain themselves in plain words (R-146, ADR 0076):
  "Punctele curbei vin din felurile de dale ale tabului Tonuri" instead of "Ancorele vin din
  clasele", "cat de tare urca curba in dreptul cerului" for the curve's slope, the noise in levels,
  "culorile pe care le poate reda hartia (gamutul)", "imaginea e deja cat de luminoasa poate fi";
  the saved FITS's `HISTORY` lines are reworded the same way. The curves and the figures are
  unchanged.
- The Culoare tab explains itself in plain words (R-116, ADR 0075), and so does Appendix E of the
  report: "Cat de departe e de un gri (croma; a*, b*)", "Verde fata de rosu si albastru", the zones'
  differences "fata de cer", "(doar 14 % cer: masurat pe toti pixelii)"; two texts that sent the
  reader to a "Fundal" tab, which does not exist, name the Tonuri tab. The figures are unchanged.
- The Export tab explains itself in plain words (R-114, ADR 0074), and so does Appendix C of the
  report: "Zone plate pe cerul trecut pe 8 biti" instead of "Palier pe cerul cuantizat", the noise in
  levels, "pastreaza originalul pe 16 biti", "calitate 100" for q100; the JPEG table's figures and
  columns are unchanged.
- The report's recommendations, the Raport tab and the console alike, are in plain words (R-112,
  ADR 0073): "Refa stretch-ul din datele liniare pana la fundalul ..." instead of "Re-stretch din
  liniar la fundal ...", the noise in levels instead of LSB, the stars' width named "latimea
  stelelor (FWHM)", and every "fiindca" line saying what each figure is, with the same figures
  and thresholds as before. Section 3 is now "Culoarea fundalului si marginile cadrului". The text
  report's header and appendices A, B and D follow: "felurile de dale", "latimea stelelor pe zone",
  "fara profil de culoare (ICC)".
- The Tonuri tab explains itself in plain words (R-113, ADR 0072): what each row means for the print, the
  histogram's two lines, the ladder's landmarks, the guide's six paragraphs and the simulation's
  legend and exact-target line. The definition of the dust and the sky, which the console report
  and the Raport tab's reasons print too, now reads "cele mai intunecate zone intinse din norii de
  praf (...)" and "cerul din afara benzii Caii Lactee (...)" instead of percentiles and medians;
  every figure in it is unchanged.
- The Rezolutie tab explains itself in plain words (R-115, ADR 0071): what each figure means
  for the print, the stars' width named "latimea stelelor (FWHM)", no median, quartile,
  interpolation or pixel grid in the rows' descriptions, the notes under the tables or the dpi
  scale. The size table's legend, which the console report prints too, says that without a
  given distance a larger print is viewed from farther away, so every size looks the same, and
  that without stars only the pixels' visibility is checked; its figures are unchanged.
- "About", which lists four components where 1.0.0 listed one, is no taller than the screen the
  main window is on (R-158, ADR 0070). On a screen lower than the window, such as a 1080-line
  screen at 125 % or 150 % scaling or a 1366x768 laptop, its cards scroll with the mouse wheel
  and with the arrow, page, Home and End keys, and the Close button stays in view.
- The banding verdict of section 1 is the share of the frame in clean sky tiles whose 8-bit
  plateau is longer than 1 mm at the reference row's dpi, a risk over 0.1 %; the mean plateau
  stays in the line as the typical step, for information. The plateau's tiles are now looked
  for at every one of 5000 random positions, not up to 120 tiles, so the share has the same
  precision on every image. On a core denoised by Syqon at 0.5, 0.75 and 1 the share grows
  with the denoise (0.18, 0.24, 0.44 % of the frame) while the mean plateau shrank and would
  have cleared the strongest one (R-080, R-091; ADR 0060). In the window's Raport tab the
  share and the threshold are in bold; the text report shows the same figures without the
  marks (R-112).
- "Do not go below q100" and "Keep the 16-bit master" are no longer warnings of the report:
  they are facts of the Export tab, which names the highest JPEG quality under 100 that fails
  with its maximum error and marks the stress test's 8-bit row; the report's sections 1 and 6 are Ok
  when nothing else is wrong (R-091, R-096, R-114; ADR 0061).
- The stars are too few for a FWHM under 10 per megapixel as well as under 20 in all, so a
  starless frame on which a strong denoise leaves a few dozen soft blobs (48 on 22.6 MP, 2.1
  per megapixel) is judged by the pixel grid, not by a "real detail" computed on the blobs;
  real star fields sit at 76 to 332 per megapixel (R-070; ADR 0062).
- The background colour of section 3, the reference of the cast and of the eight edge regions,
  is the colour of the sky patches above the bottom band (the class the background section
  calls sky), no longer the darkest quarter of the frame: on a Milky Way core the darkest
  quarter is the Great Rift's dust, brown, and every sky edge came out "cool" against it, six
  false gradients on a GraXpert-flattened frame. Appendix E and the Colour tab say which pixels
  gave the colour (R-060, R-061; ADR 0055).
- Each edge region is measured on its own sky pixels, so that the Milky Way or a dust lane
  entering a corner no longer passes for a coloured gradient; a region with under 25 % of sky
  is measured on every pixel, and its row and its "because" say so (R-061; ADR 0056).
- A cast is a sky colour whose chroma in CIE L*a*b*, sqrt(a*^2 + b*^2), passes 3, the size of
  the cast in the unit the eye works in, instead of an excess of one level of green or of red
  over blue, which flagged four of the five real images, a photometrically calibrated frame
  neutral to the eye among them; the two level figures stay and name the cast's direction. The
  "because", Appendix E and the Colour tab give L*, a*, b* and the chroma (R-060, R-093; ADR
  0057).
- The Curbe tab is called Editare Curbe (`Curves Editing` in English), and its gallery of
  suggested curves is computed right after the analysis, without pressing `Calculeaza`, so it
  is there when the tab is opened; the button computes it again at the tab's current size
  (R-110, R-111, R-146; ADR 0051).
- `README.md`, the user documentation, and `THIRD-PARTY-NOTICES.md` are in English, the language
  the interface starts in, both checked against the current behaviour. The README quotes the
  window's English labels and `Report.txt`, gives every console option with its default and how
  the background is judged, and keeps the developer notes to pointers into `CLAUDE.md` and
  `docs/`; the notices name the gamut figure among Unicolour's uses and list
  `xunit.runner.visualstudio` among the test packages (ADR 0050). The About window's list of
  components names them too: Unicolour's gamut figure and ImageSharp's 8-bit TIFF.
- The preview window of a simulation row opens with its two check boxes unchecked: the image
  lifted to the row's target is seen alone first, and the pixels under paper black and those
  under L\* 15 are coloured only once their box is ticked; the legends keep their shares either
  way (R-131; ADR 0064).

### Removed

- The **Preview** tab of the window (the centre at 100 % and 200 %, the four corners, the
  whole frame, the print simulation, the crop, and the screen-versus-paper step-back rule): the
  **Soft proof** tab shows the whole image through the paper's profile, full screen, with zoom
  and pan, and supersedes it. With it go the step-back figures and the monitor pixel pitch
  (`ScreenPixelMm`), which nothing else read. The report's two edge-region sentences that sent
  the reader to the Preview now say to look at the edges before correcting anything. The
  Preview window of a simulation row on the Tones tab stays (R-117 dropped; ADR 0067).

- The table of catalogued clouds under the Tonuri tab's simulation. The map window's list, one
  row per cloud with its name, L\*, target and patch count, is the one place the window lists
  them; the report keeps its table (R-113, R-130; ADR 0052).

### Fixed

- A black-and-white image saved as a TIFF from the Colours for paper tab no longer carries an
  RGB profile: with no profile in the input it got the standard sRGB one beside its single
  channel, which a program that manages colour refuses or ignores. It now carries the input's
  profile when that is a grey one and none otherwise; a colour image is written as before
  (CR-037 of the code review of 2026-11-13, R-177, ADR 0134).
- The console writes its report and its errors in UTF-8, the encoding of the `-o` file: in a
  console at code page 850 a redirected report named the file `poză_é_ș.fit` as `poza_é_?.fit`,
  and on the screen a letter the page lacks was a `?`. The console window's code page is
  switched for the run and put back after it. In Windows PowerShell 5.1, which decodes a
  program's output itself, a report sent through `>` or a pipe now shows such a letter as two
  or three wrong characters: use `-o` there (CR-036 of the code review of 2026-11-13, R-191,
  ADR 0133).
- The window is now per-monitor DPI aware: on a second screen with another scaling than the
  main one Windows stretched it as a picture, with soft text. The csproj asked for it with a
  line only Windows Forms reads; the executable now carries a manifest that says it, and the
  curves gallery and the crop image ask for their pictures again when the window comes onto a
  screen with another scaling. With every screen at the same scaling nothing changes (CR-035
  of the code review of 2026-11-13, R-190, ADR 0132).
- The dust / sky map's left column no longer hides the list of clouds on a low screen: the
  legends took their 640 to 690 px or so first and the list got what was left, 68 px on a Full HD
  screen at 125 % scaling and nothing at 150 % or on a 768-line laptop. Now, when the list
  would be left with less than 150 px (or with less than its own rows, when they are fewer),
  the whole column scrolls and the list keeps that height; on a higher screen nothing changes
  (CR-034 of the code review of 2026-11-13, R-130, ADR 0131).
- On the dust / sky map a cloud's name is drawn whole, centred over its circle: it was cut to
  the circle's width, so on the reference frame 10 of the 15 names lost their ends (`DN 6`,
  `(B77`, `1769 (B275, B`) (CR-033 of the code review of 2026-11-13, R-130).
- Three tables keep their figures under their titles: the report's cloud table with a cloud
  that has a long name (`LDN 1495 (B7, B10, ...)`, 54 characters, stood 26 columns right of
  its header), the size table with a dpi of four digits (a 6000 px frame at 13 cm), and the
  dpi scale of the Resolution tab, whose titles after `pixel mm` were shifted, by another
  amount in each language (CR-030 of the code review of 2026-11-13, R-100, R-115, ADR 0130).
- On a black-and-white image the texts no longer speak of colour or of three channels: the
  note on the edges that differ from the sky said `but without a colour of their own` and
  `most likely it is the object itself`, and now says that it may be the object or a
  difference in the background, which an image without colour cannot tell apart; Appendix E
  and the Colour tab label their one value `background colour, one channel` instead of the
  bare `the background`; on the Tones tab the mean is `Mean brightness`, without `each channel
  (red, green, blue)`, and the landmarks are shares of the pixels, not of `the green
  channel's pixels` (CR-028 of the code review of 2026-11-13, R-093, R-113, R-116, ADR 0129).
- An edge darker than the sky by the same amount on every channel is no longer explained as
  `the object itself (the Milky Way entering a corner, say)`: the note says it may be dust at
  the edge of the frame or a difference in brightness left over (vignetting, the edge of the
  background correction); with brighter and darker edges together it gives both explanations,
  and the guide of the Colour tab says the same of the two. The note stays at OK level (CR-029
  of the code review of 2026-11-13, R-093, R-116, ADR 0128).
- The size of the framed print names only what the print gets: with `--passepartout 0
  --frame 2` the report said `~64 x 44 cm with the passepartout and the frame`; it now says `with the frame`
  (or `with the passepartout` when the frame is 0), and with both at 0 it no longer gives the
  image's own size a second time (CR-027 of the code review of 2026-11-13, R-094, ADR 0127).
- On the Tones tab, the note under the histogram is true on every paper too: it said that
  left of the yellow line the paper still tells the tones apart, false on canvas, where all
  of that is under paper black; it says what the eye does there, in the words of the row
  `Under L* 15`; the guide's paragraph on the verdict no longer says `the paper tells tones
  apart even lower` either (CR-085 of the code review of 2026-11-13, R-113, ADR 0124).
- Widths over 100 cm no longer get texts that contradict the size table: a row over the limit
  is never recommended (with `--sizes 120,150 --distance 5` the report said `Recommended: a
  120 x 80 cm image` on a row marked `(over the limit)`; it now says no size is recommended and to add
  widths up to 100 cm); without stars, `the file can be printed up to ...` names the widest
  width of the list whose pixels do not show, and the note on the sizes over 100 cm says they
  have enough pixels, not enough detail (CR-026 of the code review of 2026-11-13, R-073,
  R-074, R-094, ADR 0126).
- Without a viewing distance and with every width of the list over 100 cm, section 4 no
  longer says `up to 120 cm ... it looks equally sharp` of the smallest width: it says that
  every width of the list is over 100 cm and that the image looks equally sharp at any size,
  and asks for the distance and for widths up to 100 cm, as the line under the table then does
  (the second text of CR-084 of the code review of 2026-11-13, R-073, ADR 0126).
- A viewing distance, a width, a passepartout or a frame given with decimals is printed as
  given: `--distance 1.25` read `1.3 m` beside a threshold computed at 1.25, `--sizes
  60.2,60.4` gave two rows `60`, and `--passepartout 7.5 --frame 2.5` read `8 cm` and `3 cm`
  among the parameters as used; the refusal of a narrow passepartout names both lengths as
  given too (CR-025 of the code review of 2026-11-13, R-101, ADR 0125).
- On the Tones tab, the description of `Under L* 15` is true on every paper: it said the paper
  still tells those tones apart and that the share includes the pixels under paper black,
  both false on canvas, whose black is L\* 20.7 (CR-024 of the code review of 2026-11-13,
  R-113, ADR 0124).
- A FITS is no longer cautioned for having no colour profile: section 6 gives it a note at OK
  level, `The FITS has no colour profile (ICC), which is normal for a FITS; ... When you export
  the file for the lab, include the sRGB profile in it.`, so the missing profile alone no longer
  makes the verdict of a FITS a CAUTION; a TIFF, a PNG or a JPEG without one keeps the caution.
  And the profile Siril writes into a FITS (an extension named `ICCProfile`) is now read: it
  is named in the report, judged as any file's is, and embedded in the TIFF of the Colours
  for paper tab, which carried the standard sRGB profile instead (CR-023 of the code review of
  2026-11-13, R-011, R-096, ADR 0123).
- On the Soft proof tab, the tooltip of `Original` says `In full screen: key O.`, as the box
  beside it says of G; it said `Key O.`, a key the tab itself does not take (CR-021 of the
  code review of 2026-11-13, R-163).
- A section heading of the Report tab reads `1. The format to send` and a component in About
  `Name - role`; they read `1 .  The format to send`, with a space before the full stop and
  two after it, and `Name  -  role` (CR-020 of the code review of 2026-11-13, R-112, R-119).
- On the Resolution tab, `Real detail across the width` shows a count of stars, `~1500 stars`,
  as its description and the report say; it showed the same figure with `px` (CR-019 of the
  code review of 2026-11-13, R-115, ADR 0122).
- The first screen no longer says the tool "writes no file to send to the lab", which dated
  from before the files of the Curves Editing, Colours for paper and Crop with aspect ratio
  tabs: it says `it writes a new file only when you ask for one, and never changes the image
  you open`. In About, in the README and in the notices, the role of Wacton.Unicolour names
  the Colours for paper tab too (CR-018 of the code review of 2026-11-13, R-110, R-122, ADR
  0121).
- In section 5 of the report, how the noise changes after the recommended re-stretch is given
  in percent, `the noise drops by 18 %` or `grows by 36 %`, as under a suggested curve. It was
  a factor in both directions, and `shrinks by ~0.82 times` (`scade de ~0.82 ori`) read as a
  division by 0.82, so as more noise (CR-017 of the code review of 2026-11-13, R-095, ADR
  0120).
- One of something is written in the singular, in both languages: `only 1 star measured`
  (`doar 1 stea masurata`) on a starless frame that measured one, `only 1 small area of smooth
  sky`, `in the only small area of smooth sky`, `1 value no longer fits`, and the FITS
  reader's `1 value outside [0, 1] was clipped on reading`, where each said `1 stars`, `1
  small areas`, `1 values`. In Romanian the Resolution tab's zones show `1 stea` and `64 de
  stele`, as the report does, where they showed `1 stele` and `64 stele`; the note of a TIFF
  read through a conversion says `32 de biti pe esantion` and the map window's list of clouds
  `(50 de dale)`, each without its `de` before (CR-016 of the code review of 2026-11-13, R-189,
  ADR 0119).
- One report no longer says "no visible steps appear in the sky" in section 1 and warns of
  banding in section 5. When section 1 measured the flat areas and found no visible steps,
  section 5 now says `Denoise is stronger than print needs: the noise left is under the
  target. Section 1 found no visible steps in the sky, so there is no banding to fear; ...`,
  still a caution, with the same figures. When section 1 found steps, or could not measure
  them, the sentence is the one it was (R-095, ADR 0117).

- **Save the report...** becomes enabled when an analysis ends. The button stayed grey after
  every analysis, so the report could not be saved from the window at all (R-110, R-111, ADR
  0116).

- The window starts whatever its settings file holds. One damaged shape of the file (a text
  with a broken `\ud800` escape) stopped the window at every start, before anything showed,
  until the file was deleted by hand; it now means "no profile remembered", like every other
  damaged file (R-156, ADR 0115).

- A FITS whose header holds an impossible size is refused with a sentence that names it,
  instead of being followed. A negative axis length in a part of the file that is skipped
  made the tool read the same header for ever (the console never returned, the window's run
  never ended, and saving a crop or a curve hung the same way); other values looped for
  minutes, overflowed, or took gigabytes of memory for an image that was not in the file. Such
  a header comes from a damaged file, not from Siril (R-011, ADR 0114).

- An image with a side over 65535 px (a wide panorama) is analysed to the end. A JPEG cannot
  hold such an image, and the measurement of the JPEG qualities stopped the whole analysis
  with `Image is too large to encode ... for JPEG format`, after everything else was measured.
  The JPEG rows are now left out: section 1 says `A JPEG cannot hold this image: send the
  TIFF.`, and Appendix C and the Export tab have one line in place of the table (R-083, R-091,
  R-114, ADR 0113).

- A TIFF exported from Lightroom Classic with Content Credentials opens. Lightroom adds them
  after the image as a second "page" that holds no image, and the tool refused the whole file
  with `The number of samples in the TIFF BitsPerSample entry is not supported`. It now reads
  the image and steps over the rest. Of any file with several pages only the first is decoded,
  so a TIFF whose pages differ in size (an image with its preview), refused until now, opens
  too, with the note that the first page was read (R-012, ADR 0112).

- A real 16-bit image with large clipped areas is no longer called "only 8 bits of
  information": pure black and pure white, which every file can hold and which clipping fills,
  are left out of the share of values that look copied from 8 bits, and the caution's evidence
  says so. On the reference image that share reads 0.39 % for 0.42 % (CR-078 of the code review
  of 2026-11-13, ADR 0111).
- Two texts say what the figures beside them show. On the Resolution tab, the zones' description
  now names both reasons a zone reads `n/a`: under 5 stars in the zone, or too few stars in the
  whole frame. And a 16-bit file caught as 8 bits by its 256 levels alone is told that the 16
  bits bring nothing more than 8 would, no longer that nothing is lost at 8 bits, which holds
  only for a level copied as x 257 (CR-075 and CR-076 of the code review of 2026-11-13, ADR
  0108).
- The console no longer replaces a file it reads with the report: `-o` naming the image, the
  `--wcs` file or the `--icc` profile (`AstroPhotoAnalyzer m31.tif -o m31.tif`) is an error
  before the analysis starts, and the file is untouched (CR-010 of the code review of
  2026-11-13, ADR 0107).
- A second image can no longer be chosen while an analysis runs: the "Open image..." button of
  the first screen stayed enabled then and answered Space or Enter, and the running image's
  result came up under the second image's name, which was never analysed. Both buttons are
  disabled until the run ends (CR-009 of the code review of 2026-11-13, ADR 0106).
- An 8-bit image saved as 16 bits by moving each byte into the upper byte (the value = the level
  x 256) no longer passes as real 16 bits: a file in which no channel uses more than 256
  different levels gets the "only 8 bits of information" caution, whatever the conversion was,
  with the levels it uses as the evidence (CR-008 of the code review of 2026-11-13, ADR 0105).
- A FITS whose header writes a number with a `D` exponent (`BZERO = 3.2768D+04`), as the standard
  allows, is read right: the number used to be taken as its default, so a 16-bit image was read
  with half of its tones cut, and a complete plate solution as none. A size, a `BZERO` or a
  `BSCALE` that is not a number at all now refuses the file with the keyword and its value, and
  such a number in the plate solution means no plate solution, never one somewhere else in the
  sky (CR-007 of the code review of 2026-11-13, ADR 0104).
- A frame with too few stars to measure is no longer told that its corners are soft, and shows
  no star width for a zone either: the zones read `n/a`, as the width over the whole frame
  already did, and the corner / centre figure is left out (CR-006 of the code review of
  2026-11-13, ADR 0103).
- The ICC profile's line in the top bar ends in `...` when the window is too narrow for it,
  with **Clear** right after it, instead of running on under the buttons (R-155, ADR 0102).
- A disabled check box is dimmed, as the disabled buttons are: it used to keep the brightness of
  its text and read as one that can be ticked (CR-022 of the code review of 2026-11-13; the
  labels box of the Dust / sky map of an image without a WCS, the map's boxes of the single
  clouds while the clouds are hidden, and the new box of the Curves Editing tab).
- The red sentence of the Curves Editing and Colours for paper tabs, and the reason beside the
  box, wrap inside the tab instead of running past its right edge (R-146, R-178; CR-031).
- **Save as...** on the Curves Editing tab writes the curve that was on screen when it was
  pressed. A recompute landing under the dialog used to send the gallery back to the original,
  and the save then wrote nothing and showed an internal error (R-146; CR-050).

- The Colours for paper tab asks the Soft proof tab's own judge about every pixel, not only
  about the ones it moved (R-175, ADR 0093; CR-001 of the code review of 2026-11-13). A few
  hundred pixels of a 1.4 million sample were rejected by that judge and never moved, so the
  saved file still showed them in red while the tab said next to none were left: 0.042 % left
  against 0.0005 % reported on the plate-solved FITS through the baryta profile, 0.056 % against
  0.0001 % through the canvas. The share outside as is now equals the Soft proof tab's, and a
  pixel that judge keeps is no longer cut. The validation case V-016 is re-recorded with the
  judge's figures (1.94 % of the reference FITS outside as is, for 1.91 %).

- The Colours for paper tab counts a grey pixel whose tone the paper cannot make (R-175, ADR
  0094; CR-002): it stays as it is, as before, and is now in the share outside, in the share
  left and in "tone the paper cannot make", as the Soft proof tab shows it. On `de_printat.png`
  through the canvas profile these are 334 pixels of 1.4 million. A mono image still has
  nothing outside, which `docs/design/known-limitations.md` now says.

- On an 8-bit image three verdicts no longer depend on how dark the sky is (R-080, R-061,
  R-083, ADR 0095; CR-003): a flat area that spans exactly 6 levels is not counted as smooth
  sky, an edge exactly 3 levels from the sky is not flagged, and a JPEG error of exactly 2
  levels is not counted as over 2 (one of exactly 10 no longer rejects a quality). Before, each
  fell one way at some sky levels and the other way at others. In the report of an 8-bit image
  the share of values JPEG changes by more than 2 levels can read a little lower.

- A FITS whose values are not between 0 and 1, such as a 32-bit file on a 0 to 65535 scale, is
  refused with a message that says what was found and how to save the file (R-013, ADR 0096;
  CR-004): `ERROR: the file's values are not between 0 and 1: ...`, exit code 1, and the same
  sentence in the window. Before, every value was cut to white and the report described a
  white image. A file with up to half of its values over 1 is read as before, the values cut
  and counted in a note.

- Opening another image while a field holds a mistyped value no longer leaves the previous
  image's tabs under the new image's name (R-111, ADR 0097; CR-005): the previous result is
  dropped at once, the field's message shows, and `Analyse` runs the new image once the field
  is mended. Before, the old figures stayed on screen and the old report would have been saved
  beside the new image.

- Clearing the window's tabs before a run emptied only the Report and Tones tabs' rows; the
  Export, Resolution and Colour tabs kept theirs behind a hidden view until the next result
  replaced them. All three now empty their rows (R-111).

- The content of the window's tabs is in the UI Automation tree: a screen reader such as
  Narrator, or a UI Automation tool, now reaches the controls inside a tab, where it found only
  the seven tab headers before (R-157; ADR 0065).
- An edge region darker than the sky on every channel was called "warm (horizon glow / light
  pollution)"; it is now named a darkening, browner or bluer by the channel missing most, read
  as dust at the frame's edge or a gradient left over, to look at by eye; on the bottom row,
  where the horizon sits, red over blue keeps the horizon's name, and elsewhere a brightening
  that is red over blue is "warm (reddish)" (R-093).
- An edge flagged with the colour of the corner beside it, and less than it, is no longer a
  line of its own: the corner's line says the glow reaches along that edge, with the edge's
  figures in its "because"; an edge without such a corner keeps its line (R-093; ADR 0058).
- The banding line of section 1 says where the 8-bit plateau was measured: on how many clean
  tiles, what share of the frame they are and what noise the denoise left on them; Appendix C
  and the Export tab's plateau row carry the same figures. On an AI-denoised frame those tiles
  can be a few patches the denoiser wiped while the denoise section's median is in target, and
  the two no longer read as a contradiction (R-080, R-091; ADR 0059).
- The denoise line's "because" always gives the share of the smooth tiles under 0.5 LSB, not
  only when the median is under it (R-095).
- A starless image no longer reports thousands of stars and a false resolution: a star must
  stand 12 times the local noise over its surroundings (`StarMinSnr`), so the grain of the
  stretched sky, which the absolute floor let through (6297 "stars" at 2.38 px on the starless
  reference FITS, 22 485 on a starless Veil), is not counted, and such a frame takes the dpi rule
  it was promised; faint stars under that noise go with the grain, and the FWHM is the bright
  stars' (ADR 0054).
- A FITS is read the way up Siril shows it, whatever its `ROWORDER` says: the file's first row
  is the bottom of the image, keyword or not, and a `TOP-DOWN` keyword is noted as ignored in
  the report; before, a file without the keyword, or one saying `TOP-DOWN` over bottom-up
  data (a SyQon step in Siril writes such a file), was analysed upside down, so the report
  named the wrong corner and the dark nebulae were looked for in the wrong place. The FITS
  saved from a PNG or TIFF is now written bottom-up under `ROWORDER = 'BOTTOM-UP'`, so Siril
  shows it the way up it was analysed; a WCS lent through `--wcs` follows the same rule
  (R-011, R-018, R-145; ADR 0049).
- The paper-black line of the Tonuri histogram stood half a bin (about 5 px) left of its value:
  the bins are centred on whole L\* values, and the line now falls at the centre of its bin,
  as does the new threshold line (R-113; the code review of ADR 0046's task).
- "NaN" and "Infinity" typed in a number parameter no longer reach the analysis: the core's
  `Parameters.Validate` refuses them in both applications, one Romanian message per parameter
  (`Dmax trebuie sa fie un numar; a primit NaN, care nu e un numar`), the console with exit 1
  before reading, the window in its error card; the aspect ratio must also be positive, since
  `1:Infinity` arrived as 0. Until now `--dmax NaN` printed a report of `n/a` figures and exited
  2, and the window ran with NaN in its parameters (R-024; ADR 0045; the backfill's area 4 and
  area 5 questions).
- "Salveaza raportul..." no longer closes the window when the file cannot be written (held open
  by another program, a folder that refuses writing): the reason shows in red under the top
  bar's buttons, and a save that works says `raport salvat: <path>` there (R-110, R-111; the
  backfill's area 5 review, question 1).
- The report file, the console's `-o` and the window's `Raport.txt` alike, is written whole or
  not at all: into a temporary file beside the target, moved over it at the end, so that a
  write that fails midway (a full disk) leaves the old file or none instead of a truncated
  report (R-005, R-111; this branch's code review).
- `--aspect` with a side that reads as NaN or infinity (`1:Infinity`) is refused by the
  console's and the window's own aspect message, which quotes the text typed, instead of the
  core's message on the ratio it would give (`a primit 0`) (R-024; ADR 0045; this branch's code
  review).
- The gamut figure of the Curbe tab no longer undercounts near the paper's gamut edge: a pixel
  whose interpolated displacement lies within 1.0 of the threshold takes the exact round trip of
  its 8-bit colour, once per colour, the rows measured in parallel (R-144; ADR 0042). The grid
  alone read the dust class of `de_printat.png` on baryta at 0.0 % where the exact figure is
  2.4 %, and the plate-solved FITS at 1.02 % against 1.35 %; the hybrid is within 0.2 points of
  the exact figure on every class (the code review of area 2, item 9).
- `Maxima` no longer rises over white: its slope factor is capped at the largest value whose
  spline stays monotone and within 0..1, and every suggestion is judged on the unclamped spline,
  as R-140 and R-142 always said (ADR 0039). On `de_printat.png`, Rosetta and the Veil the
  uncapped Maxima mapped 21 to 41 % of the input range to white; capped, its peaks land at 0.892,
  0.899 and 0.828 instead of 0.92 (the code review of area 2, item 2).
- `Pastreaza master-ul de 16 biti` is advised when the 8-bit path of the shadow-lift stress test
  misses more than 20 levels over the 16-bit one, not over 20 in all: an 8-bit file saved as 16
  bits, which misses the same levels either way, now gets the upscale warning alone (R-082,
  R-096; ADR 0043; item 4).
- A crop is reported only when the target aspect removes at least one pixel (4961 x 3508 at
  297:210 no longer gets an Attention that cuts 0 px), and the two sides are named when they
  differ (`0 px la stanga si 1 px la dreapta din latime`), in the report and in the Preview tile
  (R-032; ADR 0043; item 5).
- The target background (`--target-bg`, the window's "Fundal-tinta") is rounded to the three
  decimals the report prints and refused, with one message from the core in both applications,
  when it is NaN, infinite or not strictly inside (0, 1) once rounded: no more run that ends in an
  error without a report at 1 or at a value that rounds to 0, and a target typed with more
  decimals keeps its `(dat)` row and the Preview tile (R-023; ADR 0040; items 6 and 8).
- The exact targets of Anexa B (the dust's, its two Dmax neighbours, the visibility target,
  each cloud's) are read on the regular ladder 0.05..0.60 alone: a `--target-bg` above 0.60 no
  longer extends it, so a crossing the ladder does not reach prints `> 0.60` instead of a value
  interpolated across the gap (R-043; ADR 0040; item 7).
- `Sub nivelul 32` and `sub 64` in Anexa A and the Tonuri tab count the samples whose 8-bit
  level, the one an export writes, is under 32 or 64, on every format: on an 8-bit TIFF, PNG or
  JPEG the level 32 itself no longer counts (it added 2 points on the reference image's 8-bit
  version), and on 16-bit and float sources the shares move by tenths (R-040; ADR 0043; item 3).
- The catalogued clouds are found by angular distance alone: every patch centre is tested
  against every cloud, after a pre-filter on the frame's centre, instead of inside a pixel box
  of the cloud's radius at the central plate scale, which far from the tangent point lost the
  outer patches of a disc, or the whole cloud (R-044; ADR 0044; item 10).
- A flat two-pixel star peak is measured once, at its first pixel in scan order, not twice
  (R-070; ADR 0041; item 14); the star figures move a little where such peaks occur.
- The Dmax figure of the background section and of Anexa B is named for what it measures: the
  Dmax from which the as-is dust reaches paper black (`praful ajunge pe negrul hartiei de la Dmax
  2.28`), no longer `trece asa cum e`, which was false whenever the as-is sky was under L\* 15;
  there the sentence now adds that as it is no paper makes the image print-safe and that the fix
  is lifting the background at the stretch (R-043, R-092; ADR 0043; the code review of area 2,
  items 1 and 13).

### Added

- The Tonuri histogram also marks the visibility threshold L\* 15, an amber dashed line beside
  the red paper-black line, the colours the preview window gives the same two classes; the
  heading and the note under the chart name both lines and hold on canvas too, where paper
  black is right of the threshold (R-113; ADR 0046).
- No curve is suggested when the peaks are already at or over the target of 0.92 (R-142; ADR
  0033): the Curbe tab shows the reason in red, instead of four curves that change nothing.
- The Curbe tab (R-140 to R-147; ADR 0032): contrast curves suggested for a finished image,
  `Blanda`, `Medie`, `Puternica` and, when the peaks have room left, `Maxima`, built on five
  anchors (the dust and the sky of the Tonuri tab; the band and the bright clouds from the upper
  part of their classes and the peaks from the median of theirs, on either path of the classes,
  ADR 0033). A gallery
  of previews with `Inapoi` / `Inainte` and the arrow keys; each curve with its evidence (the
  five L\* before and after, the noise gain at the sky, the clipped share, and for print the
  paper checks and the share outside the paper's gamut when the Dmax came from an ICC profile);
  a window with the control points and two charts, to redo the curve in Siril's Curves tool;
  and `Salveaza ca...`, which writes a new FITS with the curve applied, keeping every header
  card of a FITS input. The first image the tool writes; the input is never modified.

### Internal

- The twelve large test files (the reference images and the lab's two profiles, 1.4 GB) moved
  out of the repository's git-ignored `AstroPhotoAnalyzer.Tests/testdata/large/` to
  `E:\Photografie\Astro\code-testdata\AstroPhotoAnalyzer`, where the validation tests now look
  by default, from every worktree, so no task copies them any more (ADR 0088).
- NLog 6.2.2 is the fourth third-party component, with its `NLog.Targets.AtomicFile` package so
  two windows writing one log lose no line (BSD-3-Clause, R-173, ADR 0069), at the version every
  tool of the suite ships. The core logs in `Runs/` and in the four files of `Input/` that read
  a file, never in `Analysis/` or `Report/`; `GamutTable` and `ProofProfile` keep the exception
  behind their problem as `Cause`, and an exception the core rewords for the user without
  keeping it is logged with its stack where it is caught; every test runs every log line on its
  path.
- The rule "Languages" in `CLAUDE.md` says what holds after the documentation backfill: every
  comment in the code's C# files is English (the kit's ADR 0035); the tests' Romanian comments
  stay until a task of their own, the csproj, `Directory.Build.props` and XAML comments stay
  Romanian; ADR 0005's Status and a dated note say the same.
- The map legend takes each class's share from the core (`DustMap.FractionOf`, the figure of
  the report's class fractions) instead of counting the patches in the window: the same figure,
  and `MapViewModel`'s "it computes nothing" is true (R-130; the backfill's area 5 review,
  question 2).
- `StarAnalyzer` reads its window from `Thresholds.StarWindow` instead of a literal 12 (item 12).
- The medians and percentiles of unsorted vectors are found by selection on one copy
  (`Stats.Percentile`, `Stats.Percentiles`, `Stats.Median`), not by sorting the whole vector: the
  same values to the bit (R-017; the 1689 validation figures identical), about 0.5 s less per
  run on the reference images (the code review of area 2, item 15).
- The print simulation's ladder stops once every series it reads (the dust at the three paper
  blacks, the sky at L\* 15, every row cloud) has crossed its level and every table row is
  built, instead of lifting all 56 steps: the same figures to the bit (R-043; the 1689
  validation figures identical), about 1 s less per run on the reference images (item 15).
- The build writes the XML documentation file (ADR 0038), so the gate now fails a malformed
  doc comment, a `<param>` or `<paramref>` naming no parameter, a parameter left untagged beside
  tagged ones, a `cref` that does not resolve or is ambiguous, and a `///` on something that is
  not a member; CS1591 stays muted, and no publish ships the XML files.
- The code's comments are English and every type and method is documented, done one area at a
  time (the kit's ADR 0035; the plan in
  `docs/plans/2026-10-22-document-every-type-and-method-and-translate-the-comments.md`): the
  core, the console and the window, all 71 files, the 126 of their 159 types and the 398 of
  their 419 methods that lacked a full comment, and the comments that said what the code does
  not do, found in the translation, in probes on the build and in the reviews of areas 1 to 4.
  No code changed.
- NuGet's audit advisories (NU1902, NU1903) stay warnings under the gate's `-warnaserror`, and
  each one is judged in `docs/design/dependencies.md` (ADR 0036): the five published against
  ImageSharp 3.1.11 on 2026-10-07 are patched in 4.1.2 only, the line ADR 0009 rejects, and none
  applies to a tool that reads the owner's own files.

### Changed

- The print-background simulation is about six times faster, with every figure unchanged (ADR
  0035): each lift of the ladder is linearised through one 16-bit table instead of a lifted
  raster and a power function per sample, and a grid row no longer sorts the L\* plane for a
  median it does not show. On the plate-solved FITS the simulation takes 2.6 s instead of 17 s
  and the console run 15 s instead of 27 s; the window leaves the "praf" stage as fast as the
  others.
- Every frame gets the five classes of the Tonuri tab (R-044, R-113, R-130; ADR 0033). With a
  WCS and the Milky Way band in the frame they are the band's, as before; otherwise they are
  relative to a sky modelled from the whole frame, with the thresholds taken from the image
  (the sky's own patch noise for the nebula, the Otsu split for the bright nebula), named
  `praf, cer, nebuloasa, nebuloasa stralucitoare, varfuri`, and the map shows all five with
  the image's thresholds in its legend. The verdict measures the same way on both paths: the
  sky is the median of the sky class, the dust the darkest extended area, the dust class's
  25 % percentile when the class is at least 5 % of the frame or else the darkest 1 % of the
  sky; the report says which. The whole-frame rule (the darkest 1 % of all patches, the median
  of all patches) is gone. On `de_printat.png` the sky moves from L\* 9.4 to 8.9 and the
  recommended row from 0.17 to 0.16.
- The simulation grid starts at 0.05 instead of 0.10 (R-023, R-043; ADR 0034): on baryta the
  dust reaches paper black under 0.10, and those rows were missing from the table.
- The curves' anchors come from the classes on either path (R-141, R-146, R-147; ADR 0033), the
  points carry the classes' names, and the sentence under the gallery names the path; the
  histogram percentiles of a frame without a WCS are gone.

- Baryta's Dmax is 2.4, not 2.0 (R-016, R-020; ADR 0028): measured, 2.41 relative to paper white,
  on the ICC profile of the lab Chromatone for Hahnemühle Photo Rag Baryta on a Canon iPF8300.
  Paper black on baryta is L\* 3.6 instead of 9.0, so a sky at 0.08 to 0.10 is no longer under
  it; canvas (1.5) and acrylic (2.2) keep their values, each with its source recorded.
- The background verdict asks a second question (R-043, R-092; ADR 0029): a sky under L\* 15, the
  visibility threshold, is an Attention even when the dust is above paper black, and the
  recommended row is the lowest that has the dust on paper black and the sky at L\* 15 or above.
  On baryta at Dmax 2.4 the reference image is told to re-stretch to 0.15 instead of "print-safe
  as it is; you can go down to 0.10". Anexa B gives the level at which the sky reaches L\* 15.
- The window's Dmax field shows the Dmax in use: choosing a medium writes its Dmax into the
  field, and a Dmax equal to the medium's is no longer reported as `(explicit)`.
- The print-background verdict (R-041, R-043, R-044, R-092; ADR 0025). The image is no longer
  judged by the share of pixels under paper black: the tool measures the *dust*, the darkest
  extended structure, on 32 px patches, and recommends the lowest background of the grid
  0.10..0.20, the as-is level included, at which the dust lands on paper black, downwards as
  readily as upwards. On a plate-solved FITS (`CTYPE RA---TAN`, `CD`, `PC` + `CDELT` or
  `CDELT` + `CROTA2`; SIP ignored) the patches are classed relative to the galactic band
  (ADR 0026): band (|b| < 10°), sky (modelled from outside the band), dust (5 L\* under the
  band's local level or under the sky model), bright clouds, peaks; the dust's L\* is the 25 %
  percentile of the dust patches, the sky's the median of the sky patches, and the embedded
  Lynds catalogue of dark nebulae names the clouds in the frame, every cloud with 9 or more
  patches getting a row with its L\* and the target that puts it on black. Without a WCS, or on
  a frame without the band or without sky outside it, the dust is the darkest 1 % of the frame's
  patches and the sky the median, and the report says why. Anexa B lists the grid, the
  exact target (also at Dmax -0.1 and +0.1), the Dmax from which the image passes as is, and
  the darkest 15 clouds by name; the `Because` of the background recommendation names them.
- `--target-bg` is optional and only adds a row (marked `(dat)`) to the simulation; the Preview
  tab's print tile follows the recommended row when none is given.
- The Tonuri tab shows the simulation as rows with a `Preview` button each, the definition of
  the dust and the sky in use, a red sentence when the file has no WCS, and the cloud table.

### Added

- The Dmax of the paper can be read from its ICC printer profile (R-028, R-132; ADR 0030):
  `--icc <file>` in the console, and in the window the button `Din profil ICC...` beside the Dmax
  field, which lists the printer profiles installed in Windows with the Dmax of each and takes
  a file from anywhere. The Dmax is the device black through the relative colorimetric table,
  relative to paper white; Anexa F names the profile. Wacton.Unicolour (MIT) evaluates the
  tables, with its notice in `THIRD-PARTY-NOTICES.md` and in "Despre".
- `--wcs <file.fit>` (the window: `WCS din FITS`): a TIFF or PNG borrows the WCS of a
  plate-solved FITS of the same size, since the export carries no header (R-027).
- The map window (`Harta praf / cer`): the image with the five classes of patches coloured and
  the catalogued clouds circled and named, each layer, the clouds and each cloud behind a check
  box, with `Toti` / `Niciunul` (R-130).
- The preview window of a simulation row: the image lifted to that row's target with the pixels
  under paper black and under L\* 15 coloured, each behind a check box (R-131).
- The Lynds catalogue (`VII/7A`, 1787 clouds) as an embedded resource, with its notice in
  `THIRD-PARTY-NOTICES.md` and in "Despre" (R-019, R-122).
- A second validation image, the plate-solved FITS, as case V-004.

### Fixed

- A deep-sky frame inside the galactic band (the Veil at a 10 degree field) is no longer classed
  on the band path, with a band map over the nebula and the curves anchored on a "banda" that
  was plain sky: the band classes now also need the frame to span at least 20 degrees of
  galactic latitude, the band's width, and a narrower frame takes the sky-relative classes with
  the reason named in the report (R-044; ADR 0037).
- The level-L\* ladder of the Tonuri tab marks the paper in use: an explicit Dmax that is another
  medium's (canvas with Dmax 2.2) no longer marks that other medium as the chosen one (R-042).
- The report's header line and Anexa F print a Dmax with its second decimal: `--dmax 2.35` read
  `Dmax 2.4`, the Dmax of another paper (R-101).
- A target at the ends of the simulation's ladder is written as a bound: `<= 0.05` when even the
  lowest step already puts the dust or a cloud on paper black (it read `0.05`, as if measured),
  `> 0.60` when no step does, in the cloud table, the exact-target line and the map (R-043).
- A NaN sample in a float FITS is clipped to 0 and counted like an out-of-range value (R-013);
  it used to reach the raster and, with the simulation's lookup table, would have stopped the
  run.

### Internal

- `Directory.Build.props` declares the `win-x64` runtime the release publishes for, on every
  project but the two test projects, and turns off the single-file analyzer, so a release's
  publish no longer rewrites the lock files and stops the release on them (ADR 0031).
- The golden console texts are re-approved after the assistant has read their whole diff and
  tied every changed line to the change the task meant to make; a line the task did not mean to
  change, even with a known cause, is a finding that stops the task (the kit's ADR 0033, which
  supersedes ADR 0027).
- The project follows the ClaudeCodeStarterKit process (ADR 0001 to 0006): `scripts/verify.ps1`
  is the gate (the kit's scripts, skills, agent and rules synced, `kit.json`, the test data
  manifest, `dotnet format`, warnings as errors, the tests), package versions live once in
  `Directory.Packages.props` with lock files, and the reference image is a git-ignored copy in
  `AstroPhotoAnalyzer.Tests/testdata/large/`. `docs/specification.md` was split into
  `docs/requirements.md` (65 rows with IDs), `docs/decisions/` (24 ADRs, 18 of them retroactive)
  and `docs/design/` (12 notes, moved unchanged); the acceptance record became
  `docs/validation.md`, and `CLAUDE.md` holds only the project's rules. `RepoInvariantTests`
  ties `implemented` rows to tests named `R###_...` (82 tests renamed for 28 rows), and
  `ValidationTests` checks three cases on the reference image outside the gate. No behaviour
  changed; one `dotnet format` pass over 10 files.

## [1.0.0] - 2026-09-21

The state of the tool when the changelog was started, built on 2026-09-20 and 2026-09-21 in
seven phases (`docs/plans/2026-09-20-implementation-plan.md`):

- The core: readers (hand-written FITS; TIFF, PNG and JPEG through ImageSharp 3.1.11), the
  raster, colour maths, eleven analyzers (file facts, bit depth, crop, tonal distribution, the
  print-background simulation, noise, background colour and edge regions, stars, print size,
  quantization, JPEG), the recommendations in decision order with their evidence, the report.
- The console `AstroPhotoAnalyzer.exe`: options, exit codes 0/1/2/3, `-o`, golden tests on
  synthetic scenes.
- The window `AstroPhotoAnalyzer.Wpf.exe`: parameters with help tooltips, six tabs (Raport,
  Tonuri, Export, Rezolutie, Culoare, Preview) with a description under every number,
  `Raport.txt` byte-identical to the console's output, "Despre".
- The acceptance run on `de_printat.png` against the hand-made numbers; the "Fundal" naming
  pass (the tab became Culoare).

No earlier version was released; the eleven commits are in `git log`.
