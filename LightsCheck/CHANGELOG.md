# Changelog

All notable changes to this project. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/);
versions follow [SemVer](https://semver.org/). The version number itself lives in
`Directory.Build.props`; the owner bumps it.

## [Unreleased]

### Changed

- The programs run on .NET 10, supported until November 2028, instead of .NET 8, whose support ended on
  2026-11-10 (the kit's ADR 0040).

### Fixed

- On a low screen the window could still restore (Restore Down) with its bottom under the taskbar
  or off the screen: its size was cut to the screen, but it kept the place Windows had chosen
  when the maximised window's own left or top was already the one asked for (R-104). On a scaled
  screen with the taskbar at the top or at the left it could restore partly under the taskbar.

## [1.1.0] - 2026-11-29

### Changed

- F1 opens the manual, no longer About, which opens from its button (R-091, ADR 0064). The
  window is at least 1040 px wide, up from 960, so that the top bar fits with Help during an
  analysis; the folder's label and `(none chosen)` in the bar stay on one line, cut with `…` as
  the folder's name already was, instead of making the bar taller.
- The stars' width (FWHM), elongation and angle are measured in a way that follows the star, so
  they hold at any focal length and pixel size (R-014, ADR 0056, which supersedes ADR 0052 in
  part). The width is that of the star's core, read by adaptive moments; the elongation and the
  angle are those of the whole star, tails and second copies included. Until now they came from
  a fixed circle of 6 px, which read a star of 7 px as 5.9 and of 10 px as 6.5, and read the
  same star wider when it was fainter (a 3 px star 30 % wide at a peak of 25 sigma). Every width
  and elongation the program prints moves: the clean frames of a 135 mm session read about
  2.5 px where they read 3.06. The figures of `docs/validation.json` that hold a width, an
  elongation or a class count were measured again on the three recorded sessions and recorded
  at the owner's word (`docs/validation.md`, 2026-11-15).
- A frame is bad from an elongation of 1.73 and marginal from 1.45, in place of 1.60 and 1.35
  (R-022, ADR 0057): with the new measurement those limits give the session they were chosen on
  the classes it had, frame for frame.
- A frame whose stars have a tail or a second copy beside a sharp core is marginal whatever its
  elongation, with a reason that says so, a `tail or double` row in TRAILED FRAMES and a
  paragraph on the Rejected tab (R-090, ADR 0057): a stack with rejection removes such a tail on
  most stars, and leaving the frames out costs more than it gains. When the frame comes right
  after a move of the mount the reason says that the mount was probably still settling when the
  exposure began. Frames with stars doubled by a jump of the mount, bad until now, are marginal.
- What counts as a star follows the stars' width (R-014, ADR 0059): a spot is a star up to 20
  times the square of its frame's star width, never under the 400 px it was, and a star's shape
  is kept up to three times that width, never under the 15 px it was. With 400 px and 15 px
  alone the brightest stars of a session wider than about 7 px were left out, and a frame of
  stars 15 px wide had no width at all; stars drawn 3 to 30 px wide are now counted and
  measured alike (from about 20 px a star with wings adds specks of its skirt to the count). The `wide stars` row of FOCUS, which said that the brightest stars were left
  out, is gone (R-088 dropped). A session whose stars are under 4.5 px wide reads as it did.
- The halo is read in rings that follow each star's own width, from 2 to 4 widths against the
  light within 1.2 widths, in place of rings of 3, 5 and 10 px (R-014, ADR 0059). On stars wider
  than about 3 px the rings in pixels read the width over again, so a change of focus could pass
  for dew; a plain star now reads about 0 at any width. Every halo figure moves: a 135 mm
  session that read 0.025 at its start reads 0.020, one at 4.7 px reads 0.031 where it read
  0.135. The frame report's `halo` line names the rings in star widths. The halo of three
  frame cases of `docs/validation.json` was measured again on its session and recorded at the
  owner's word (`docs/validation.md`, 2026-11-15).
- FOCUS says the focus changed from a change of 15 % of the stars' width between the start and
  the end of the session, in place of 10 % (R-023, ADR 0058): the old widths read a change
  smaller than it was, and a session that moved by 10 % stacks under 5 % wider than its
  sharpest frames.

### Added

- The window has a **Help** button, a question mark on a blue disc, also on the F1 key: it opens
  the manual in the wiki, in the browser, at the section of the tab on screen, or at "Opening a
  session" before the tabs show (R-091, ADR 0064).
- A diagnostic log, for bug reports (R-070 to R-073, ADR 0029): each application writes
  `log\lightscheck.log` or `log\LightsCheck.Wpf.log` beside its executable (or under
  `%LOCALAPPDATA%\LightsCheck\log` when that folder cannot be written), at most 5 files of 1 MiB
  each, rolled by NLog, two windows writing into one file without losing a line. It holds the
  arguments, the machine and the runtime, the session's folders, every file read, each run's
  options, stages and times, each frame's figures, the figures and thresholds behind every
  verdict, every file written, the window's runs and buttons, and every error with its stack,
  those the program works around included (not a stop you asked for, nor what the window drops
  while it closes). The log's own words are English whatever `--lang` says; an error's or a
  refusal's message appears as it was shown. `LIGHTSCHECK_LOG=off|fatal|error|warn|info|debug|trace`
  sets the level, Debug by default. Nothing changes on stdout, on stderr or on screen.

- The interface speaks English or Romanian: `--lang en` or `--lang ro` (also `--lang=ro`), in the
  console and in the window, English when it is missing; a value it does not know stops the
  console with an English `ERROR:` and exit 1, and the window says it and goes on in English
  (R-060 to R-063, ADR 0022).
- `--east left|right` and `--north up|down`, the English forms of `--est stanga|dreapta` and
  `--nord sus|jos`; both forms work in both languages (R-064).
- `.pef` (Pentax) is a raw extension, and the lens of a raw of any make is read as FlatCheck
  reads it since its ADR 0068 (R-065, ADR 0025): the maker's lens ID by mount (Nikon's own field
  on a Nikon body, the MakerNote's on Canon, Sony, Pentax and the rest), the mount's name, the
  lens's name as the camera wrote it and its range. The inventory's `lens` line names it:
  `"EF50mm f/1.4 USM" (ID 198, Canon EF)`, `ID 2263 (Pentax K)`.

### Added

- The frame table shows each frame's exposure, after `time`, in the console and in the window
  (R-085, ADR 0040). A frame exposed under half the session's usual exposure is bad and leaves
  the stack, with the reason `exposure 0.2 s, under half the usual 120.2 s: too short to be
  worth stacking`; its few stars and dark sky no longer read as clouds or as a jump. A frame
  with another exposure stays in with a note, and a background jump its exposure predicts says
  so. On the Veil session of 2026-11-06, where the intervalometer misfired, the two 0.2 s frames
  and the 34.9 s one leave and the 137.5 s one stays.
- The session lines open with the total exposure to the second, in the console and in the
  window, where the Summary tab's SESSION card shows it first, in bold and a little larger
  (R-086, ADR 0042): `total exposure : 2 h 54 min 30 s` on the Veil session of 2026-10-06, whose
  interval line gives the same total in minutes.

### Changed

- The default SynScan arrows are those of a Star Adventurer GTi driven by the SynScan Pro app,
  as tested on that pair with a target west of the meridian: `→` east and `↓` north, so `←` west
  and `↑` south (R-040, ADR 0041). East of the meridian the DEC arrows may swap; not tested yet.
  Until now `↑` was north, so a DEC move named with the default arrows now shows the other
  arrow; the sense on the sky (N or S) and every figure stay. `--help` and the EAST and NORTH
  tips say whose defaults they are. A window that has stored its arrows keeps both, since it
  saves the two together whenever either changes: check NORTH once after the update.
- The walking-noise verdict reads what reaches the stack, not how spread out the dither map
  looks (R-084, ADR 0039): `INSUFFICIENT` when the frames inside runs at one spot whose streak
  reaches 3 px are 25 % or more of the aligned frames, `NO walking noise` when they are fewer
  but the stack keeps over one and a half times the ideal share of one frame's pattern, `OK`
  otherwise. Until now it wanted half the frames in different spots, 30 % alone and a quarter of
  the moves on each axis, which a random dither inside a small area cannot give: a session of
  85 frames dithered after 77 of them read `INSUFFICIENT` with a nearly ideal pattern figure.
  The verdict's text now says in how many frames the streak would show and what the stack
  keeps of the pattern. The different spots, frames alone and two-axis counts stay as
  information.
- The window's four top-bar inputs, PIXEL, THREADS, EAST and NORTH, explain themselves in plain
  words (R-083, ADR 0038): a tooltip on the label and the field, shown also during a run, says
  what to type and what is used when the field is left as it is, the threads count of this
  computer included. The pixel tip now says that a size written in the files wins over one typed.
  The threads field starts with that count written in it (it runs as the blank field did), and its
  Romanian label reads `THREADURI` instead of `FIRE`.
- The Rejected tab and the console's REJECTED line speak in plain words (R-081, ADR 0036): the
  line under the heading counts each kind of frame in the singular for one (`1 cadru slab si 1
  cadru necitit` in Romanian, which read `1 cadre slabe, 1 necitite`) and says that the marginal
  frames stay in the stack; the four paragraphs say what the elongation is (how many times
  longer than wide the stars are), where the marginal frames are listed, what a trail and its
  angle are and what a trail on each axis comes from, and the button note says the file holds
  these frames' names. Every figure is unchanged.
- The Quality tab speaks in plain words (R-080, ADR 0035): its four charts are headed `the stars'
  width (FWHM)`, `how elongated the stars are`, `stars found` and `the sky background, on green
  (ADU above the black level)`, each note says what the figure is in each frame and what moves
  it, and a new line above the charts says that each point is a frame, in the order they were
  shot, and what the colours of the first two charts mean.
- The Frames tab and the reasons a frame is flagged speak in plain words (R-079, ADRs 0034 and
  0043), wherever the reasons are printed: on the Frames and Rejected tabs and in the console's
  REJECTED section and frame table. A reason names the class its figure gives (`elongation 1.76
  (from 1.60 the frame is bad)`), compares the stars' width and count with the session's average
  ones (`wide stars: ...`, `too few stars: ...`), says the sky background jumps against the
  neighbouring frames, that Siril takes a satellite or plane trail out when stacking, and that a
  frame could not be aligned. The column tooltips, the cut-outs' caption and wait note, and the line
  under each cut-out (`width (FWHM)`, the angle in degrees) are rewritten the same way; the Romanian
  plural of trails reads `3 dare`. The Frames table's reasons column widens from 280 to 560 px, so
  the reason of a trailed frame, bad or marginal, shows whole in either language; a longer one is
  still whole in its tooltip and on the Rejected tab. Every figure is unchanged.
- The Summary tab, the console's session lines (`--inventory` too) and its sections SUMMARY, FOCUS,
  EXPOSURE AND NOISE, DEW, TRAILED FRAMES and DRIFT AND ROTATION speak in plain words (R-078, ADRs
  0033 and 0043): `the stars' width (FWHM)` and `on average` for the median, `total exposure` for
  the integration, `extra noise` for the penalty, `the light around the stars (halo)`, the polar
  error as how far the mount's axis is off the pole and its cost as how far it moves the stars,
  angles in `'`, `(when shot)` and the lens's mount named as one, and a legend under the noise rows
  labelled `what it means`. Every figure is unchanged.
- The Dithering tab and the console's DITHERING section speak in plain words (R-077, ADRs 0032 and
  0043): `frames aligned` for registered, `how close the frames are` for coverage, `different
  spots`, `frames alone`, `area of the positions`, `hot pixels per million pixels`, `on average` for
  the median move, and no sigma or Mpx; the captions under the map and the charts and the five
  paragraphs under the card are rewritten the same way, and the Summary rows that share a piece
  (`trailed frames`, `trail direction`, `drift over one exposure`, `dithering`) follow. The
  explanation no longer says a 3"/min drift stays under a pixel for a whole session at 20 mm: it is
  0.15 px per 2-minute exposure there, against about 1 px at 135 mm. Every figure is unchanged; the
  validation case V-010 records the tables' new words, its figures kept.
- When libraw cannot be loaded, the error names Microsoft's Visual C++ runtime, missing or too
  old, as the likely cause, with Microsoft's link to its latest version,
  `https://aka.ms/vc14/vc_redist.x64.exe`, instead of advice on where the DLLs sit and how to
  publish, which held in neither the single-file programs nor the suite folder; the log adds,
  once, which of the runtime's four DLLs Windows cannot load (R-074, ADR 0030).
- About lists the six components the tool ships: libjpeg-turbo, Little CMS and zlib, the
  libraries inside libraw's DLLs, joined Sdcb.LibRaw, LibRaw and NLog. The line above the list
  counts them right (it said two, with three listed) and points to the licence texts in the
  suite's `THIRD-PARTY-NOTICES.txt`, in the source `AstroDarkroom/THIRD-PARTY-NOTICES.md`
  (R-075).
- Without `--lang`, the console and the window now speak English; `--lang ro` gives the
  Romanian output as it was.
- The inventory's `lens` line reads `ID 74 (Nikon F)` where it read `Nikon ID 74`: the ID is
  no longer Nikon's alone, so the mount says whose number it is (R-065).
- The pixel size, when no file carries `XPIXSZ` and none is typed, comes from the raw itself:
  the 35 mm-equivalent focal length the camera writes, over the shot's focal length, over the
  mosaic's diagonal (4.00 um on the D3300 at 135 mm, 3.99 at 20 mm); the D3300's 3.92 is used
  only when the raw gives no such figure. `--pixel` and the window's field, blank by default,
  still override it; the `scale` line names the source (R-066, ADR 0026). On the Veil session the
  scale reads 6.11 "/px instead of 5.99, so every arcsecond figure grows by 1.9 %.
- The files of `--out` and of "Write the files..." are named in English in both languages:
  `lightscheck-report.txt`, `lightscheck-frames.csv`, `lightscheck-rejected.txt` (they were
  `lightscheck-raport.txt`, `lightscheck-cadre.csv`, `lightscheck-respinse.txt`); the CSV's text
  cells follow the run's language (R-028, ADR 0022).
- The Frames tab's `dithering` tooltip named the old default arrows (left = east); it now points
  at the EAST and NORTH selectors.
- `README.md`, the user guide, is in English: it quotes the English output, the default, and is
  brought up to date with the program, its examples run again on the Veil session (ADR 0024).

### Fixed

- Romanian counts of 20 and up take `de` before the word they count, as Romanian writes them
  (R-082, ADR 0037): `lights\ (87 de cadre .NEF)`, `din 87 de cadre`, `22 de cadre slabe`, `din 39
  de perechi de cadre`, `22 de ori` in the dithering table, `dara pe RA (-90 de grade)`, and in
  `--frame` `40 de stele retinute`. Counts under 20 or ending in 01 to 19, figures with decimals
  and units are written as before, and so is the English; the validation case V-010 records
  `22 de ori`, its figure unchanged.
- About fits the screen it opens on: never taller than the screen's work area, its cards
  scrolling with the wheel and the keys when they are taller, the Close button always in view.
  It overflowed a 1366x768 laptop and a 1080p screen at 150 %, and with this version's six
  components a 1080p screen at 125 % too (R-076, ADR 0031).
- The content of the window's tabs is in the UI Automation tree: a screen reader such as
  Narrator, or a UI Automation tool, now reaches what each tab shows, where it found only the six
  tab headers before (R-067, ADR 0028).
- A `.fit` whose header begins with `SIMPLE` but ends before `END` was read as a FITS with the
  cards found so far; it is now refused with `FITS: incomplete header.`, by the inventory's
  metadata read and the full load alike, and a file that does not begin with `SIMPLE` is
  refused by both with `FITS: the file does not begin with SIMPLE.` (FlatCheck's check, R-008,
  ADR 0027). The inventory's row for such a file reads that message where it read `not a FITS
  file (it does not begin with SIMPLE)`.
- A session read from FITS lights (a folder with no raws, for example Siril's `pp_light_*.fit`)
  had the sense its y axis feeds the wrong way round in the dithering cells, the CSV's
  `move_ra_px` / `move_dec_px`, the star drift and the polar handedness: the solved FITS was
  flipped against the lights as it is against the raws, while FITS lights are stored as the
  solve is. The flip now applies to raw lights only; the raw sessions read as before
  (R-038, R-050; ADR 0023).
- The CSV of a session whose lights are a mosaic of unknown Bayer order (Siril's calibrated
  `pp_light_*.fit`, for one) had four cells more than its header on every row: the channel
  names `CFA[0,0]` to `CFA[1,1]` were written bare, comma and all. A channel name with a
  comma is now quoted (R-028).
- A FITS light whose data is shorter than its header says (a copy cut mid-transfer) crashed
  `lightscheck --frame N` and was listed with `Index was outside the bounds of the array.`;
  the reader now refuses it with `FITS: data cut short: ...` (`FITS: date trunchiate: ...` with
  `--lang ro`) and both byte counts, so the console exits 1 with the `ERROR:` line. Taken from FlatCheck's fix (R-008, R-017, ADR 0021).
- `--pixel NaN` and `--pixel Infinity` were accepted by the console, `Infinity` by the window.
  Both now refuse anything that is not a finite number greater than 0, with the same message as
  before, by one check in the core (`SeriesOptions.PixelSizeIsValid`; R-004, R-029).
- In the window, a star cut-out decode that failed after another frame had been selected wrote
  its `EROARE` note under the newer frame; a stale decode now writes nothing, success or
  failure alike (R-031).
- `lightscheck --frame N` on a raw libraw cannot open (a `.NEF` that is not a raw) crashed with
  libraw's own exception; the reader now reports it as an unreadable file, `<file>: libraw nu
  poate citi fisierul`, so the console prints the `EROARE:` line and exits 1 (R-007, ADRs 0019
  and 0020).
- The exposure verdict of the summary could come from a frame too short to stack: the three
  frames the shot/read ratio is measured on (the first, the middle and the last) are now taken
  among the frames that are not under half the usual exposure, so a 0.2 s last frame no longer
  turns the session's verdict to `MARGINAL` (R-024, ADR 0047; CR-001 of the review of
  2026-11-13).
- Under a bright sky (from about 20 % of the scale: light pollution, the moon, a long exposure)
  saturated stars were measured for width and elongation, and being the brightest they came
  first, though a clipped star reads wider than it is. A saturated star is now left out of the
  shapes whatever the sky (R-014; CR-002 of the review of 2026-11-13).
- With FITS lights directly in the folder (no `lights\`), Siril's stacked result beside them
  (`result.fit`) was counted as a light: one frame too many, with the stack's exposure, time,
  stars and sky in the session's figures. A FITS whose header says it is a stack (`STACKCNT` or
  `NCOMBINE` above 1) is no longer a light, whatever its name (R-002, ADR 0048; CR-003 of the
  review of 2026-11-13).
- A frame turned against the first by about 0.7 degrees or more could come back as aligned on
  some ten stars of 600, with a wrong position: two dither moves that did not happen. An
  alignment that matches under a fifth of the stars now fails, and the frame reads `could not be
  aligned` (R-018, ADR 0049; CR-004 of the review of 2026-11-13).
- After a meridian flip no frame could be aligned, and nothing said that the dithering, the
  drift and the fixed pattern described the first part of the night only. Such a frame is now
  recognised (it aligns when turned upside down): its reason reads `taken after the meridian
  flip ...` and DITHERING opens with a `meridian flip` row that names the frames and says what
  the figures cover. The frames after the flip are still not measured for position (R-087, ADR
  0049; CR-004).
- The fixed pattern counted stars as hot pixels when the frames had barely moved: it was read
  whenever no group of frames within 3 px held half of them, whatever the stars' width, so a
  bright star sitting between two close groups of frames, or frames drifting slowly without
  dithering, left it in. On the Milky Way session of 2026-08-12 (20 mm, three spots) 13 of the
  14 hot pixels were two stars. The group is now judged within three times the stars' width,
  and such a session reads `cannot be measured (the frames stayed in place too much ...; the
  largest group within 13 px, three times the stars' width, has 20 frames of 32)` (R-046, ADR
  0050; CR-005 of the review of 2026-11-13).
- The fixed pattern's strength was too high on a short session: with no pattern at all, 7 frames
  read 17 % of one frame's noise, 8 read 14 % and 12 read 10 %, and 10 frames read too little.
  The noise left in the frames' median is now worked out for the count of frames it was taken
  over, and noise alone reads about nothing whatever the count (R-046, ADR 0051; CR-006 of the
  review of 2026-11-13).
- Stars wider than about 4 px are read narrower than they are (5 px read 4.8, 7 px about 6), so
  on such a session a frame slightly out of focus could pass as good with nothing said. The
  width is now measured in a way that follows the star, the first entry under Changed (R-014,
  ADR 0052 and ADR 0056; CR-007 of the review of 2026-11-13).
- A short satellite or plane trail, of 251 to 400 px, was counted as a trail and as a star too:
  one star too many, and a point in the list the frames are aligned by. What the program calls
  a trail is now a trail and nothing else (R-015; CR-013 of the review of 2026-11-13).
- A raw whose colour mosaic is not a Bayer one, such as Fujifilm's X-Trans, was measured as a
  monochrome frame, on pixels of three colours, with nothing said. It is now refused: `<file>:
  the sensor's colour mosaic is not a Bayer one (Fujifilm X-Trans); LightsCheck measures only
  Bayer and monochrome raws.` (R-007, ADR 0053; CR-008 of the review of 2026-11-13).
- A DNG that states its black level as a 2 x 2 pattern (`BlackLevelRepeatDim 2 2`) was read with
  black 0: `scale 0 .. 16383 ADU`, and every level above black, the sky and the saturation
  margin included, carried the black as a pedestal. The pattern is now read (R-007, ADR 0055;
  CR-009 of the review of 2026-11-13), shown on DNG files the tests write. A Nikon D3300 raw
  reads its black as before; a raw of another camera whose black is held as such a pattern
  would now read it too, which was not measured.
- In the window, the Quality tab says its points are frames `in the order of the file names`,
  not `in the order they were shot`: the first is what the charts show (R-080, R-089).
- When the file names are not in the order the frames were taken (a camera whose counter passes
  from `DSC_9999` to `DSC_0001` during the night, names without leading zeros), the pauses, the
  trends, the drift and the dithering were read in the names' order with nothing said. The
  order stays the names', and the session lines now say it: `WARNING : the file names are not
  in the order the frames were taken: DSC_9999.NEF is listed after DSC_0002.NEF and was taken
  before it. ...` (R-089, ADR 0054; CR-010 of the review of 2026-11-13).
- The `field rotation` row's `a star in the corner moves ... px over one exposure` used the
  exposure of the first aligned frame: a 0.2 s test shot at the start of the session made the
  figure 600 times too small, and frames without an exposure read `0.00 px`. It now uses the
  session's exposure, as the drift over one exposure does, and is left out when no frame
  carries an exposure (R-023; CR-011 of the review of 2026-11-13).
- Without a plate solve, a trailed frame too short to stack (a 0.2 s test shot) voted for the
  direction of the trails, from which the RA axis is read, though the tracking cannot draw a
  trail in a fraction of a second: one trailed frame and one such shot were enough to name an
  axis. A frame too short to stack now casts no vote, trailed or not (R-085, R-025, ADR 0061;
  CR-012 of the review of 2026-11-13). The `trail direction` row, when no direction is known,
  says which frames count: `not known (too few bad frames, long enough to stack, with trails in
  the same direction)` (ADR 0065).
- The report files could be written among the frames: `--out <session>\lights`, or in the
  window a double click on `lights` in the folder dialog, left the three files beside the raws,
  against the rule that nothing is written there. A folder that holds the session's frames
  (`lights\`, `biases\`, `darks\`, a folder inside one of them, or the session folder itself
  when the frames sit directly in it) is now refused, in the console before any frame is
  measured and in the window on the line under the top bar: `ERROR: the files are not written
  into <folder>: it is the folder with the session's lights, and LightsCheck writes nothing
  among the frames. Choose another folder.` (R-028, R-032, ADR 0060; CR-014 of the review of
  2026-11-13).
- One failure after every frame had been measured could lose the whole run: a FITS file in the
  session folder that Windows refused to open, tried as the plate solve, ended the run with
  `ERROR:` and no report, and so would a frame whose alignment met a fit without a solution.
  Such a file is now skipped as the plate solve, such a frame reads `could not be aligned`, each
  with a line in the log, and the report is written from what was measured (R-018, R-025,
  R-026, ADR 0062; CR-015 of the review of 2026-11-13).
- In the window, a pixel size that is not a number, such as `3,76` typed with a comma, looked
  like any other and the run went on as if the field were empty, with nothing said. The field
  now has a red border while its value is wrong, and a tooltip: `Not a positive number (with a
  dot as the separator): the pixel size is taken as if the field were empty` (R-029, ADR 0063;
  CR-016 of the review of 2026-11-13).
- In the window, the progress reports of a run that was stopped or replaced could still land
  after the next run had started and show the old run's counts on the bar and the wait line;
  a report of a run that is no longer the current one is now dropped (R-029).
- A small negative figure was written as a zero with a minus: `halo : -0.000`, `(-0 %): the
  focus held`, `Y -0.00 px/min`, a cell `-0.0` in the frame table, `-0` on a chart's axis. A
  figure that rounds to zero now has no minus (`0.000`, `0.0`), and reads `+0 %`, `+0.00` where
  the sign is always written (R-092, ADR 0066; CR-021 of the review of 2026-11-13).
- The `exposure` row of SUMMARY could give a verdict against its own figure: a shot/read ratio
  of 9.96 read `MARGINAL - ... shot/read 10.0 (good from 10)`. The verdict is now taken on the
  ratio as it is shown, so that session reads `GOOD`. The row also said `the read noise adds
  5 %` at a ratio of 10.0, beside `adds under 5 %` in EXPOSURE AND NOISE; it now gives the
  figure with one decimal, `adds 4.9 %` (R-024, ADR 0067; CR-017 of the review of 2026-11-13).
- A count of one was written with a plural word in a few places: `1 slabe`, `1 bune`,
  `1 necitite` in the Romanian SUMMARY, `first / last 1 good frames` in FOCUS (`first / last 0
  good frames` with under two good frames), `1 darks in darks\`, and `the session has 1 frames`
  after `--frame` past the end. They now read `1 slab`, `1 bun`, `1 necitit`, `first / last good
  frame` (`first / last good frames` when nothing is compared), `1 dark` and `1 frame`; and the
  Romanian warning of 20 or more unread frames takes its `de`, `20 de cadre nu s-au putut citi`
  (R-093; CR-019 of the review of 2026-11-13).
- The row `marginal (elongation between 1.45 and 1.73)` of TRAILED FRAMES listed every marginal
  frame, also those marginal for wide stars or too few stars, whose elongation is nowhere near
  those bounds. It now lists the frames marginal by their elongation, and the others have a row
  under it, shown only when there are any: `marginal for another reason: 4, 5 (wide stars or too
  few stars)`. The Rejected tab's explanation points at both rows (R-094, ADR 0068; CR-020 of
  the review of 2026-11-13).
- The console's Romanian tables did not sit under their headers: in the frame table `FWHM`,
  `stele`, `fond`, `pauza` and `pas` ended a column before their figures and the titles from
  `dX` on stood two columns off, and in the table of `--inventory` `ISO`, `f/`, `focala` and
  `pauza` ended a column early. A row with a long cell was pushed to
  the right in both languages: the Romanian class `la limita`, a pause of 1000 s or more, a
  cell such as `10/10 de la 100`. The headers are now built with the rows' widths in both
  languages, and a long cell widens its column for every row (R-095; CR-018 of the review of
  2026-11-13).
- The lines across a chart did not stand at the values written beside them: five lines stood at
  equal parts of an axis whose ends are not round, and each label was rounded on its own, so a
  line at 1.644 read `1.6` and the limit drawn at 1.60 sat under it; on the bar charts the line
  at 5.4 px read `5`, and on a float FITS three lines read `0.010`. The lines now stand at round
  values, at most six of them, 1, 2 or 5 times a power of ten apart, and each label is its
  line's value: `1.1 1.2 1.3 1.4 1.5 1.6`, `0 2 4 6 8 10` (R-096; CR-026 of the review of
  2026-11-13).
- In the window, Stop showed nothing until the frames being read had finished: for the seconds
  a frame takes, the wait screen went on counting, `13 / 87`, `14 / 87`, as if nothing had
  been pressed. Its line now reads `Stopping... The frames being read now are finished first.`
  from the press, the bar stays where it was, and both Stop buttons are greyed until the run
  has ended (R-097; CR-022 of the review of 2026-11-13).
- In the window, an input changed after a result changed nothing on screen until the folder was
  chosen again, and nothing said so: with `EAST` moved to `←` the top bar showed `←` while the
  Frames tab, the bars' tips and the files written still used `→`. Changing `EAST` or `NORTH`
  now renames the moves of the result on screen at once, with no new analysis, and the files
  written afterwards follow. A changed pixel size, which enters the figures, is said in a line
  under the top bar, with the size the figures were made with and the one a new analysis would
  use, until the folder is chosen again or the field is put back (R-098, ADR 0069; CR-023 of
  the review of 2026-11-13).
- The Frames tab cut the `same spot` cell from 14 letters on: `10/10 de la 61`, the tenth frame
  of a run that starts at frame 61, was drawn `10/10 de la 6`, as if the run started at frame
  6. The column is now wide enough for a run of 100 frames that starts at frame 1000, and a
  cell longer still is cut with `…` and shown whole in its tooltip (R-099; CR-024 of the review
  of 2026-11-13).
- The tables of the Dithering tab cut every cell at 14 letters: `13.29 px = 81.2"`, the average
  move of a session, lost its last decimal and the arcsecond mark, and the Romanian `o singura
  miscare` its last letters. A column is now as wide as its widest cell needs and never narrower
  than before, so a table without a long cell looks as it did (R-100; CR-025 of the review of
  2026-11-13).
- In the Dithering tab, the chart of the distance to the nearest other frame carried the step
  chart's amber line `move >= 5 px` over figures that are not moves. It now has the `10 px:
  another spot` line alone, the one its caption explains (R-030; CR-027 of the review of
  2026-11-13).
- `--help` said of `--pixel`: `without it, the files' XPIXSZ, else ...`, as if the option came
  before the pixel size written in the files. It is the other way round, as the README and the
  window's tip already said: a typed size is used only when the files carry none. The help now
  says so (R-004; CR-031 of the review of 2026-11-13).
- The `exposure` row of SUMMARY could end `the read noise adds NaN %`, on a session whose
  weakest channel is no noisier than the biases (a sky too faint, an exposure too short). It
  now ends `the sky's own noise does not show above the read noise` there, as the rows of
  EXPOSURE AND NOISE already wrote `-` for that figure (R-024; CR-029 of the review of
  2026-11-13).
- The CSV of a raw session wrote the exposure and the f-number with the stray digits of the
  single-precision numbers libraw keeps them in: `120.19999694824219` for 120.2 s,
  `2.799999952316284` for f/2.8, and a pause of 22.8 s as `22.8000031`. The four figures read
  from a raw (exposure, f-number, focal length, ISO) are now taken by their shortest decimal,
  which for a figure the camera wrote as a decimal is that figure: `120.2`, `2.8`, and a pause
  of `22.8`. The end of an exposure is worked out to the nearest 100 ns, so the pause after an
  exposure such as 133.2 s has no stray digit either (R-003, R-006, ADR 0070; CR-028 of the
  review of 2026-11-13).
- On float FITS lights, the frames Siril writes after calibration, on a scale from 0 to 1, every
  level read `0` and every noise `0.0`: the CFA levels and the background of `--frame`, the `bg`
  column, the sky and the read noise of EXPOSURE AND NOISE, the pattern's strength. A level on
  such a scale is now written with five decimals and a noise with six (`median 0.03052`,
  `noise sigma 0.000423`); nothing changes for a raw or an integer FITS, but for the `bg`
  column of the window's Frames tab, 8 px wider so that such a level fits, a longer one cut
  with `…` and shown whole in its tooltip (R-101, ADR 0071; CR-030 of the review of
  2026-11-13).
- A light without a focal length (a telescope, a lens without a chip) read `- mm` in the
  `focal` column of the frames' table; it reads `-`, as every field a file does not carry
  (R-003; CR-033 of the review of 2026-11-13).
- With lights that carry no exposure time (FITS files without `EXPTIME`) the summary's
  `leave out of stack` row read `65 frames stay, that is 0 s of exposure`; it now reads `65
  frames stay (their total exposure is not known: the frames carry no exposure time)` (R-078;
  CR-034 of the review of 2026-11-13).
- A hidden file and a file whose name starts with a dot are no longer taken as frames. A card
  or disk a Mac has written to carries a `._DSC_0001.NEF` beside each file: `lights\` with 87
  raws gave 174 lights, the first 87 unreadable, and two such files in `biases\` left the
  session without its read noise (R-002, ADR 0072; CR-032 of the review of 2026-11-13).
- On the Dithering tab's two bar charts the first and the last frame's bars stood half outside
  the plot, over the axis's labels and past the chart's edge; on a session of two frames each
  bar was a third of the chart wide. Every bar now stands inside the plot, 40 px wide at most. On a
  session with a very large step (a re-centring, a meridian flip) the label of the 10 px line
  was painted over that of the 5 px line; the two are now written side by side (R-102;
  CR-035 of the review of 2026-11-13).
- With a plate solve, a trail is judged against the direction of RA the solve gives, no longer
  against the image axis nearest to it: with the camera turned 25 to 65 degrees from RA a
  trail that lay exactly along RA read `oblique`, the word for a knock. Nothing changes for a
  camera mounted square to the axes, nor without a plate solve (R-033, ADR 0073; CR-036 of
  the review of 2026-11-13).
- The session lines say `WARNING : 1 frame could not be read` also for a light whose header
  reads and whose pixels do not, a FITS cut short during a copy; until now only the frame table
  and the exit code said so (R-026; CR-039 of the review of 2026-11-13).
- The `exposure` row of SUMMARY said `the biases are missing` whenever the read noise was not
  measured. It now says what is missing: no bias, `there is only one bias, and two are needed`,
  or `the first two biases, A and B, could not be read or are not the same size`, by their
  names; the `read noise` row names those two as well. With fewer than two good frames the row
  said `the sky could not be measured` and the `sky background` row read `- -> - ADU`; they now
  say there are too few good frames to compare the start with the end (R-024; CR-038 of the
  review of 2026-11-13).
- A session of one frame read `the frames are aligned on frame 1` and then `the frames could
  not be aligned`; with only the first frame aligned, `how often` read `no move` and the
  longest stretch without a move ran over the whole session. These rows now say why nothing
  is known: `a single frame has nothing to be aligned with`, `no frame could be aligned`, or
  `no other frame could be aligned with frame 1`. A frame without a position (not aligned,
  unread, after a meridian flip) now ends the longest stretch without a move instead of
  lengthening it. With every frame left out the `leave out of stack` row ends `no frame stays`,
  not `0 frames stay, that is 0 s of exposure` (R-103, R-019; CR-041 of the review of
  2026-11-13).
- A word could stand against the figure beside it at a limit: an elongation written `1.73` on
  a marginal frame, where the report says a frame is bad from 1.73, `streaks of at most 3.0 px
  (under 3 px they do not show)`, `the pattern adds up in place: 1.7 % ... (fine up to 1.7 %)`, `1.3"/min; at most
  1.3"/min comes from the alignment, the rest comes from the tracking`, `too few stars: 599,
  under 599`. The verdict is now taken on the figure as it is written, as the exposure verdict
  already was, so a frame whose elongation is written `1.73` is bad; a limit moves by less
  than its last written digit. The star limit is written as the whole count a frame must
  reach (R-022, R-084, R-050, ADR 0074; CR-040 of the review of 2026-11-13).
- The window opens maximised, and the size it took at Restore Down, 1360 x 820, was not fitted
  to the screen: on a screen lower than that its bottom lay under the taskbar and below. The
  restored window is now no larger than the screen's work area and inside it (R-104; CR-037
  of the review of 2026-11-13).

### Internal

- NLog 6.2.2 is the third third-party component, with its `NLog.Targets.AtomicFile` package so
  two windows writing one log lose no line (BSD-3-Clause, R-073, ADR 0029), as FlatCheck has it;
  the core logs at its seams and never in `Analysis/`, `Report/` or the readers copied from
  FlatCheck, and every test runs every log line on its path. The console dispatches on one mode,
  `Options.Mode`, which the log's `mode=` line reads too.
- Every type and method in the code has its XML documentation comment (the kit's rule
  "Documentation comments"), and every comment is English: the files copied from FlatCheck take
  FlatCheck's English text, their code unchanged (ADR 0018). No behaviour changed.
- The validation case V-014 follows the Veil session of 2026-11-06 as it now is: 82 lights, the
  three short frames deleted, no darks, and the stack's plate solve at the root, which gives the
  RA axis; its drift and walking-noise figures move with the frames (1.19 px per exposure instead
  of 1.97), its verdicts stay. No code changed.
- The validation cases V-001, V-008 and V-014 follow their session folders as they are on
  2026-11-13: 30 and 35 darks where there were none. Both sessions hold a plate-solved stack at
  their root again, and keep their RA axis and polar figures (`docs/validation.md`). V-013's
  fixed pattern is no longer measured (CR-005, above). No code changed for the three.
- The validation case V-008 records the fixed pattern's strength as the report now prints it,
  1.3 / 2.1 / 2.1 / 2.2 ADU where it was 1.4 / 2.1 / 2.1 / 2.3, after the fix of CR-006 (ADR
  0051). No code changed.

## [1.0.0] - 2026-10-25

### Added

- The project, started from `ClaudeCodeStarterKit` on 2026-10-09 (ADR 0001): the kit's gate,
  skills, hooks and documentation set; the raw and FITS readers, the PNG encoder and the
  bitmap font copied from FlatCheck 2.3.0 (ADR 0003), the raw reader extended with the shot
  metadata (exposure, ISO, time of capture); libraw under LGPL-2.1 as the only package.
- The console `lightscheck <folder sesiune>` (R-001 to R-006, ADR 0004): opens a Siril session
  folder (`lights/` or the folder itself, `biases/` optional), reads the metadata of every
  light without decoding it, and prints the inventory: camera, lens, exposure, the interval
  with the integration and the duty, and one row per frame with its time, exposure, ISO,
  f-number, focal length and the pause before it. A frame that cannot be read is listed with
  its error and the run exits 1.
- `lightscheck <folder> --frame N` and the frame analyzer behind it (R-012 to R-017, ADR
  0006): the levels of the four CFA positions, the green channel's tile background and noise,
  the stars (4-connected components of the smoothed residual over 5 sigma) with their second
  moments (FWHM, elongation, angle), the fraction elongated, the angle vote and its coherence,
  the FWHM per radial zone, the halo of the brightest stars, the satellite trails, and the
  list of the 600 brightest stars for the registration of the series. Every constant is in
  `Thresholds.cs`. V-002 to V-007 check six Veil frames against the Python prototype's figures.
- The whole series (R-018 to R-028, ADR 0007): `lightscheck <folder>` measures every light in
  parallel, registers them to the first (shift, rotation, matched stars), and prints the
  report the hand analysis had: focus and its trend, exposure against the read noise from the
  biases, dew, the trailed frames (bad at elongation 1.6, marginal at 1.35, each with its
  figures and thresholds), drift and field rotation, the RA axis from a plate-solved FITS at
  the root or from the trail direction, the dithering (moves and pauses, "every N frames",
  size classes, axes and signs, coverage, runs, the hot-pixel and walking-noise verdicts),
  the frames to drop, and a table per frame. Every REZUMAT line and every verdict line opens
  with a verdict word (`NEDETERMINAT`, `NEMASURAT` where there is none to give). `--out DIR`
  writes the report, a CSV with every figure and the plain list of rejected file names.
  `--inventory` keeps the metadata-only run. `--threads`, `--pixel` for the pixel size when
  the files do not say it. V-008 checks the whole Veil session against the hand report.
- The window, `LightsCheck.Wpf.exe` (R-029 to R-032, ADR 0008): open a session folder (or pass
  it on the command line), the series runs by itself with a progress bar and a stop button;
  the tabs Rezumat (the report's rows with verdict chips), Cadre (one row per frame, the star
  cut-outs of the selected frame), Dithering (the map of positions, the step per frame, the
  nearest-frame distance, the dithering rows), Calitate (FWHM, elongation, stars, background
  over the night), Respinse, Raport (the console's text); the pixel size and the thread count
  as inputs with the D3300's defaults; `Scrie fisierele...` writes the three files of `--out`
  into a chosen folder. The dark theme, the About window and the icon follow FlatCheck; the
  icon is LightsCheck's own, drawn per size by `Icon/make_icon.py`.
- `prototype/`: the Python scripts of the 2026-10-09 analysis of the Veil session, frozen, and
  their report and figures under `docs/validation/2026-10-06-veil/`; V-001 checks the inventory
  on that session.
- The axis of each trail (R-033, ADR 0011): a trailed or marginal frame's reason says on which
  mount axis its stars stretched, `dara pe RA (-90 grade)`, `pe DEC` or `oblica`, when the RA
  axis is known and the frame's stars agree on a direction; the `directia darelor` row ends
  with the same word, the CSV gets `trail_on`. V-009 checks the words on the Veil session.
- The run at 10 px per frame (R-034, R-035, ADR 0011): the column `acelasi loc` of the frame
  table and of the Cadre tab (`7/10 de la 61`: the seventh of ten consecutive frames at the
  spot of frame 61), three `spot_run_*` CSV columns, and a ring instead of a dot on the
  dithering map for those frames. No class changes: a run is a property of the stack, not a
  defect of the frame.
- The Respinse tab explains its words under the heading: the elongation and its thresholds,
  the trail and its axis, what RA against DEC points to, where the marginal frames are listed.
- The Dithering tab shows the DITHERING figures as five tables (how often, how far,
  direction, coverage per radius, runs) beside the rows that are not tables; the Cadre
  headers read `dX (DEC)` / `dY (RA)` when the RA axis is known; the Respinse explanation is
  one paragraph per line with the RA-against-DEC sentence in bold (R-036, R-037, ADR 0012).
  V-010 checks the tables on the Veil session.
- The mount's move behind each dither (R-038, R-039, ADR 0013): the column `dithering` of the
  frame table and the Cadre tab says on which mount axis, how many pixels, in which sense on
  the sky and which SynScan arrow (`RA 15 px V (dreapta), DEC 12 px S (jos)`), the sense from
  the plate-solved FITS at the root with Siril's bottom-up rows accounted for, measured on the
  Veil session with two plate-solved raws; the step bars of the Dithering tab show it as a
  tooltip; the CSV gets `move_ra_px`, `move_dec_px`, `move_arrows`. V-011 checks the cells on
  the Veil session.
- The SynScan arrow keys as a setting (R-040, R-041, ADR 0014): `--est stanga|dreapta` and
  `--nord sus|jos` in the console, the selectors `EST` and `NORD` in the window's top bar,
  remembered in `%LOCALAPPDATA%\LightsCheck\settings.json`.
- The session's `darks/` folder is counted, never read, and printed after `biases` in the
  session lines (R-042).
- The walking-noise verdict reads the drift (R-043, ADR 0015): DRIFT SI ROTATIE gains
  `drift intr-o expunere`, the drift over one exposure and the dash of walking noise, the
  span of the widest stretch of consecutive frames at one spot; a dash under 3 px is `FARA walking noise` whatever the
  dithering, as on the Smida session at 20 mm, where the same drift as Veil's is a seventh of
  a pixel per frame. `INSUFICIENT` and `FARA` say the dash, the drift and the run.
- DITHERING gains `scara`, what a move of 5 and 10 px is in arcseconds at the session's focal
  length (R-044); `pattern in stiva`, how much of one frame's pattern the mean of the stack
  keeps against the ideal of one over the frames (R-048); and `pattern fix`, the sensor's
  pattern read from the lights' own median, its sigma per channel in ADU and as a share of a
  frame's noise and its hot pixels per megapixel, with whether the session's darks will take
  it out (R-046, ADR 0015).
- The Dithering tab explains walking noise, the focal length, what breaks it and how to take
  darks without touching the lens, in five paragraphs worded in the core (R-045, R-047);
  `README.md` says the same.
- V-012 and V-013 add the Smida session of 2026-08-12 (20 mm) to the validation cases.
- The polar alignment, read from the frames (R-050, ADR 0016): DRIFT SI ROTATIE gets
  `aliniere polara`, the error bracketed between the DEC drift over the sidereal rate and that
  plus the field rotation over the rate times cos DEC (the declination from the solved FITS at
  the root), with the drift the alignment can cause in one exposure and the elongation it adds,
  and `drift pe RA`, how much of the RA drift the alignment can explain and that the rest is the
  tracking; REZUMAT gets the verdict, `OK`, `LA LIMITA` or `ATENTIE` by that drift against a
  third of the FWHM. The rotation is first cleared of the dithers' slews (each turns the frame by its RA step
  times sin DEC) and read only over an hour or more. On the Veil session: between 4.5' and
  6.7', at most 0.46 px per exposure, and over 3.7 of the 4.4 "/min of RA drift are not the
  alignment.

### Changed

- The projects target .NET 8 instead of .NET 9, so the Astro Darkroom suite ships one runtime
  (ADR 0017).

- The drift is measured on the pairs of consecutive frames with no pause and no move between
  them, where nothing was pressed and the mount did not jump, and falls back to the pairs
  without a move, worded approximate, under three such pairs (R-049, ADR 0016). On Veil nine
  post-pause presses of 3 to 5 px had halved the RA drift: -0.48 px/min becomes -0.73, 1.1 px
  per exposure becomes 1.5 and the walking-noise dash over frames 61-70 9.9 px becomes
  13.7 px (V-008).

- The reason of a frame at the limit carries the trail angle too (`alungire 1.49 la limita
  (prag 1.35), dara la -90 grade`), as the bad frames' did.
- FOCUS closes with a `verdict` row, as ROUA does: the console prints it and the window's
  FOCUS card shows the chip it lacked (R-036, ADR 0012).
- The dithering verdict prints its two parts worst first (`ATENTIE la pixeli calzi, FARA
  walking noise ...`), so the window's chip takes the colour of the worse one (R-043); a chip
  opening with `OK` or `FARA` is now the good colour, where `OK pentru walking noise, OK
  pentru pixeli calzi` was the fair one.
- The arrows of the `dithering` cell are symbols after the pixels, `RA 15 px ← V, DEC 12 px ↓ S`
  instead of `RA 15 px V (dreapta), DEC 12 px S (jos)`, and the default mapping is the owner's
  SynScan, right east and up north, the reverse of the forum default of ADR 0013 (ADR 0014);
  the console window is switched to UTF-8 for the run so the symbols show, and `--out` stays
  the way to a file.
