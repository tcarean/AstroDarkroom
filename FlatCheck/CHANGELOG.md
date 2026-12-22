# Changelog

All notable changes to this project. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/);
versions follow [SemVer](https://semver.org/). The version number itself lives in
`Directory.Build.props`; the owner bumps it.

## [Unreleased]

### Changed

- The programs run on .NET 10, supported until November 2028, instead of .NET 8, whose support ended on
  2026-11-10 (the kit's ADR 0040).

### Fixed

- A Siril run no longer stays "running" for good after Siril has ended by itself (R-142, ADR 0127).
  Siril starts a helper program at every start, and after a script that ends or fails within its
  first commands that helper sometimes stays suspended and holds Siril's output, which the window
  waited for: 3 of 38 runs of such scripts, measured with Siril 1.4.4. The run now ends with
  Siril's own result once 2 s have passed without a new line, 30 s after Siril at the latest, and
  the log says so. Every other run ends as before, unless the window is still showing Siril's
  lines 30 s after Siril has ended: the lines left then are dropped, and the log says that too.
- A stopped Siril run whose last lines the window is still showing 2 s after the stop no longer
  flatly blames, in the log, a program Siril left running: the log says that lines were still
  coming, that such a program may also still hold Siril's output, and that those not shown yet are
  dropped (R-140, ADR 0128).

## [2.3.0] - 2026-11-29

### Added

- The window's top bar has a `Help` (`Ajutor`) button, with an icon, between `Choose folder...` and
  `About`; it and the F1 key open the manual in the browser at the section of the tab on screen,
  or at the section on opening a session when no tab shows (R-141, ADR 0112).
- When LibRaw cannot be loaded, the diagnostic log says why, on a Warn line with the loader's
  exception (R-110, ADR 0085): on Windows, the folder `raw_r.dll` was found in, or that none of
  the folders .NET searches holds it, and which of the four DLLs of Microsoft's Visual C++
  runtime Windows does not load, in the Astro Darkroom launcher's words (`Visual C++ runtime:
  missing vcomp140.dll`).
- The Structure tab offers `My lens` when the raw gives only a focal range (a manual lens, such as
  the Samyang 135 f/2 on a Nikon, whose "non-CPU lens" ID no profile carries) and more than one
  lens of the camera's mount has that range (R-121, ADR 0081): a picker with every lens of the
  range and a first entry meaning no choice. A pick redoes the comparison with that lens alone,
  without reloading the master - its row, its verdict, the saved report naming the lens chosen and
  those left out - and is remembered in the folder's `flatcheck.json` as `lens`.
- The Structure tab's card `VIGNETTING against the lens profile` opens with the box `I didn't use
  any filters on my lens`, ticked by default (R-118, ADR 0078). Unticked, the run is the plain
  `flatcheck master`: the verdict is the five tests' alone, `Test result.txt` is the plain report,
  and the card keeps only the master's depth with a line saying why a filter voids the comparison.
  Flipping the box redoes the comparison and the verdict on the kept result, without reloading the
  master (measured on the real masters: load and analysis 2.6-5.2 s, the comparison 24-322 ms).
- The window remembers that box and the Exposure tab's `Sky flat` box per session folder, in
  `flatcheck.json` in its root (R-119): read when the folder opens, written when one changes, never
  when none did; a file that cannot be read gives the defaults.
- While the analyses started by opening a folder run, the window shows a panel listing them -
  the structure, the end-to-end test, the Synthetic tab's lens list - with each one's state and
  progress, instead of the tabs; the tabs appear once all three have ended (R-120, ADR 0079).
- A diagnostic log, for bug reports (R-109 to R-112, ADR 0070): each application writes
  `log\flatcheck.log` or `log\FlatCheck.Wpf.log` beside its executable (or under
  `%LOCALAPPDATA%\FlatCheck\log` when that folder cannot be written), at most 5 files of 1 MiB
  each, rolled by NLog. It holds the arguments, the machine and the runtime, every file read, each
  run's inputs, figures, verdict and stage times, the lens profiles and candidates, every file
  written, the window's session, tab runs and actions, siril-cli's output, and every exception with
  its stack, those the program recovers from included (not a cancellation the user asked for, nor
  a race at the window's close). The log's own words are English whatever `--lang` says, an
  error's or a refusal's message as the user saw it; nothing more on stdout or stderr.
  `FLATCHECK_LOG=off|fatal|error|warn|info|debug|trace` sets the level, Debug by default.
- The lens is identified from a raw of any make, not only a Nikon (R-018, R-108, ADR 0068): the
  maker's lens ID is read by mount (Nikon's own field on a Nikon body, the MakerNote's on Canon,
  Sony, Pentax and the rest; Adobe's two-number Pentax IDs read as libraw does), and the lens's
  name as the camera wrote it (EXIF LensModel) is the first key where the camera writes one, the
  only one for a Sony E lens, whose Adobe files carry no ID. The reports say `the lens "EF50mm
  f/1.4 USM" (ID 198) from the raw (Canon EF, 50 mm f/1.4)` where they said `the Nikon ID 139`.
  On a Canon RF body the name is the key by itself, since libraw's RF lens type is in no
  Adobe file. Measured on six CC0 samples of raw.pixls.us, kept as validation data (V-041 to
  V-046).
- Lightroom Classic's and Lightroom's own lens-profile folders,
  `C:\Program Files\Adobe\<app>\Resources\LensProfiles\1.0`, are read too, after the two Camera
  Raw folders (R-107, ADR 0066): a Lightroom-only installation now fills the Adobe half of the
  list, and the 102 files (72 lenses) Lightroom has beyond the DNG Converter's are listed. A file
  present in two folders is read once, from the first; the sources summary says how many
  copies were skipped.
- The window's End to end tab explains itself in place, in both languages (R-105, ADR 0064):
  a line under each of the four series figures saying what it is and how it is judged, a
  tooltip on each column header of the frames table, and a paragraph under the radial map
  saying what the picture is and what its colours mean. The thresholds in the texts are read
  from `Th`, never retyped.
- False colours for the `--histeq` picture, after Siril 1.4.4's rainbow table (R-104, ADR
  0063): `--rainbow` beside `--histeq` writes the mosaic (or the mono channel) coloured from
  magenta at the lowest level to red at the highest, and prints the legend; the window's
  Histogram tab gets a "False colours" chip beside the view chips, on the Mosaic, the channel
  and the mono views, never on RGB. The colours are ranks, not values. `--rainbow` without
  `--histeq` is an error.
- The console speaks English or Romanian, chosen by `--lang en|ro` (or `--lang=ro`), anywhere
  on the line; English when it is not given (R-100, ADR 0062). The usage, the parse errors, the
  reports, the verdict words (`REDO` for `REFA`, `GOOD` for `BUN`...), the refusals and the
  error prefix follow it; the figures and the exit codes do not move. A value other than `en`
  or `ro` stops with an English error and exit 1 (R-102). The Romanian is the text as it was.
- The window speaks English or Romanian too, with the same `--lang` on its command line,
  English by default (R-101): tabs, labels, guides, messages and reports. A value it does not
  understand is said in an English message, and the window goes on in English.

- The window's `Split` tab (R-091 to R-093, ADR 0054): divides the flats of a session into 2
  or 4 consecutive groups, builds a temp session per group (every folder the script enters,
  at most 2 lights, the group's flats), runs the chosen Siril script in each, and compares the
  part masters with the whole session's master: the five tests with a verdict per cell, the
  vignetting depth, one row per lens profile (the Structure tab's list) with the difference
  and its verdict, the whole's nearest profile marked as the reference, and a verdict per
  column, the worse of shape and depth against that reference. Before the run the tab shows
  a disk estimate (copies exact, Siril's `process/` from a measured bytes-per-pixel model,
  free space on the temp drive).
  Saves `Split result.txt` and `flatcheck-split.png` (the residual maps side by side on one
  scale, labelled with a built-in bitmap font, version and date in the title) in the session
  root; the original session is only read. Version 2.3.0 at the owner's request.

- `ParityGoldenTests` (R-098): the 43 scenarios the Python cross-check used to run are golden
  files now, `Golden/parity_*.txt`, captured on 2026-09-26 while `flatcheck.py` still agreed on
  every number (43 scenarios, 0 numeric differences). They carry the prototype's last confirmed
  figures into the gate; a re-approval there is a C#-only decision (ADR 0047).
- The window's Structure tab says in red, at the top of the card "VIGNETTING against the lens
  profile", when `flats/` holds a raw and no Adobe lens profile was found on the computer, and
  how to get them: the free Adobe DNG Converter (a link to Adobe's page), or Lightroom Classic,
  Lightroom or Photoshop's Camera Raw, then a restart; and the folders it looked in (R-113, ADR
  0073). The console's report is unchanged.

### Changed

- F1 opens the manual instead of `About`, which now opens from its button alone (R-089, R-141,
  ADR 0112).
- The structure and `--light` figures no longer depend on the way up a frame is read (R-131, ADR
  0095): the radial model, the asymmetry and the tilt fit are built about the frame's geometric
  centre `((w-1)/2, (h-1)/2)` instead of the index `(w/2, h/2)`, the tilt fit reads every pixel,
  the tile grids of the residual, worst-tile, local-spot and `--light` background tests are laid
  symmetric about the centre, and the sums a threshold follows are order-independent. A frame
  and its mirror give the same figures to the last bit. The figures of the real masters moved
  by up to about half a point against 2.3.0 (`docs/validation.md`), and one master's verdict,
  PERFECT to GOOD, by a tilt of 2.001 % on the 2 % edge.
- A FITS is read with the file's first row at the bottom, whatever `ROWORDER` says, as Siril
  shows every FITS (R-130, ADR 0094): the maps, the histeq picture, the printed `(x, y)` and the
  corner names of a Siril master are now the way up Siril and the camera show the frame (they
  were upside down against them), and the same flat reads the same as a NEF and as its Siril
  conversion. The CFA positions of a Siril master are named as the sensor has them, `RGGB`
  for `RGGB` (R-044); a `BAYERPAT` without `ROWORDER` shifts by one row instead. The figures
  move a little with the orientation, since the model's centre and the tile grid sit on pixel
  indices: 17 validation cases re-recorded, by 0.05 to 0.58 points, no verdict changed
  (`docs/validation.md`).
- The depth verdict of the vignetting comparison comes from the lens's Adobe profile when the raw's
  lens ID or name found the lens and Adobe has a file for it (R-128, ADR 0090); the lensfun rows
  stay in the list for comparison. Of two Adobe names with the same figures (the Tokina AT-X 11-20
  PRO DX and atx-i 11-20 CF), the file whose own lens ID is the raw's decides. By range alone (a
  manual lens), with a `--lens` text, with a lens chosen, or without an Adobe file, the nearest
  profile still decides. On the author's library the run's verdict of 3 of 15 masters moves one band
  stricter: the Tokina monitor master with the diffuser close (GOOD to ACCEPTABLE; its depth PERFECT
  to ACCEPTABLE, +0.19 stops) and the two paper masters (GOOD to ACCEPTABLE, +0.15 and +0.14). The
  Split tab's reference profile follows.
- The Structure tab's guide under the residual map, `How to read the map`, is open when the window
  starts (R-127, ADR 0089); folded by hand, it stays folded until the window closes. Its card is
  capped by its own scroll bar, so a maximized 1920 x 1080 window keeps 85 % of the map's size.
- The Structure tab shows one verdict scale instead of two (R-126, ADR 0088): under the vignetting
  card, `THE VERDICT SCALE` gives each band its interval for the five tests in percent and, when
  the vignetting was compared with the lens profile, the same band for the depth in stops, then
  what the band means. The cell each verdict fell in is marked, not the row, so the five tests and
  the depth read apart when they land in different bands. The card no longer carries a depth
  scale of its own, and the paragraph on why the residual matters most now stands under the
  five tests it speaks of. The console's report does not change.
- The End to end tab's explanations, and the `--light` diagnosis, reasons, refusal and warnings
  the console shares with it, are in plain words (R-105, ADR 0082): how much darker or brighter
  the corners are than the centre after the flat, and what is sky, with no fit, plane, Pearson,
  standard deviation, clipping or degeneracy. The thresholds stay read from the code. The
  `light_*` goldens and the eleven `parity_light_*` goldens were recaptured for those text lines
  alone, every figure unchanged.
- The Structure tab's explanations, and the sentences the console shares with it (the advices, the
  scale, the local-spot note and warning, the illumination-offset note, the depth comparison's
  block), are in plain words (R-122, ADR 0083): a usual vignetting symmetric about the centre, one
  side of the frame brighter than the other, a small compact spot, the sky; no radial symmetry,
  fit, gradient, sector, Lambertian or mosaic. The thresholds stay read from the code; the names
  of the five tests stay. The `structure_*` goldens and the parity goldens that print those
  sentences were recaptured for those text lines alone, every figure unchanged.
- The Exposure, Histogram, Synthetic and Split tabs' explanations, and the sentences the console
  shares with them (the exposure's reading, verdicts and refusal, the equalisation's caveat, the
  synthetic flat's caveat and depth notes, the comparison's and the split's row notes), are in
  plain words (R-123, ADR 0084): the average level (ADR 0093), the middle of the frame, the
  colour channels, burnt pixels and saturation; no median, distribution, CFA, Bayer, gamma,
  clipping, SNR, radial, gradient, sector, tile, rank or extrapolation. The labels stay. The
  goldens that print those sentences, parity ones included, were recaptured for the text lines
  alone, every figure unchanged. The same goes for the note above the Histogram tab's list of
  files and the console's `--rainbow` help line.
- When LibRaw cannot be loaded, a raw is refused with a message that names Microsoft's Visual C++
  runtime, missing or too old, as the likely cause, and ends with Microsoft's link to its latest
  x64 package, `https://aka.ms/vc14/vc_redist.x64.exe`, in English or Romanian (R-124, ADR 0085).
  LibRaw's DLLs import that runtime and no release ships it. The old message told the user to put
  the DLLs beside `flatcheck.exe` and to publish with `IncludeNativeLibrariesForSelfExtract`, and
  quoted the loader's error, which names `libraw.dll`, a file that exists nowhere (in the
  single-file console, nothing at all). On another system the message keeps the advice about
  LibRaw's native files.
- About lists the three libraries LibRaw's DLL calls as components of their own, as the Astro
  Darkroom folder's notices do: libjpeg-turbo (`jpeg8.dll`), Little CMS (`lcms2.dll`) and zlib
  (`zlib1.dll`), each with its licence and copyright, libjpeg-turbo's with the IJG sentence; the
  lead counts seven components (R-095, ADR 0085). ImageSharp's licence is named Apache-2.0 alone,
  as its Split License asks. The lead now says where each licence's whole text is, true from the
  Astro Darkroom folder and from FlatCheck's own release alike: `THIRD-PARTY-NOTICES.txt` beside
  the program in the Astro Darkroom folder, and online, at a link under the lead; it used to point
  to `THIRD-PARTY-NOTICES.md` "beside the source".
- About is never taller than the work area of its screen (R-125, ADR 0086): the cards scroll, with
  the wheel and, while they can, the arrow, Page Up, Page Down, Home and End keys, and the Close
  button stays in view in a row of its own. With the three new rows the window would have been
  about 1200 DIP high; it already ran off the screen at 125 % and on a 1366x768 laptop.
- The window's folder button is disabled while the Smoothing or the Synthetic tab is busy, as
  it is during the opening chain (R-117, ADR 0077): measured on a 24 MP master, their main
  runs take 6.4-6.7 s and about 8 s, long enough for a folder change to land on the new
  folder's tabs; an Exposure pick, about 4 s, leaves it live.
- `README.md`, the user guide, is in English (ADR 0069), up to date (two packages, five projects,
  the SDK the build needs, how to publish both applications, the lens read from the raw on every
  mount) and holds only what a user needs: the development process, the parity goldens and the
  differences from the Python prototype are left to `CLAUDE.md` and `docs/`, which already hold
  them. The Romanian README is gone; the interface keeps its Romanian with `--lang ro`.
  `THIRD-PARTY-NOTICES.md` is in English too, its legal arguments unchanged; its table of test
  packages now lists all four (`xunit.runner.visualstudio` and `coverlet.collector` were missing).
- The second maps the console writes have English names in both languages (R-103): `--ratio`
  writes `<name>-world.png` (was `-lume`), `--smooth` writes `<name>-after.png` (was `-dupa`).
- The files the window writes have English names in both languages (R-101): `Test result.txt`
  (was `Rezultat testare.txt`), `Split result.txt` (was `Rezultat split.txt`),
  `pp_flat_stacked_smoothed.fit` (was
  `_netezit`), `pp_flat_stacked_synthetic.fit` (was `_sintetic`), the split's `part-<i>`
  folders. Files with the old names are no longer recognised: rename them to keep them.
- The window's Expo and End to end tabs share more of their sentences with the console (the
  review of 2026-10-25 after the documentation backfill's area 4): the "not a raw flat"
  reasons on the Expo card are now the console's lines, each one paragraph (`--expo are
  nevoie de...`, where the card used to say `Modul are nevoie de...`), only the way out
  staying the window's; the End to end field line is the console's value unpadded (`30.0
  grade  (WCS)`, `nedeterminat (FOCALLEN=20mm, fara marimea pixelului)`, `necunoscut
  (headerul nu da nici focala, nici scara)`), and a refusal judged from the focal length
  alone now says, as the console does, that the decision assumed the largest plausible
  sensor (R-083). The console texts are unchanged.
- The window lets one heavy run compute at a time, whatever is clicked (ADR 0061, R-081): the
  analyses started by opening a folder and every run a click starts (Ratio, Expo, Histogram,
  Netezire, Sintetic, the Split's analysis) take one gate, so a Histogram or Expo pick during
  the opening chain waits for it as a Ratio pair already did, two clicks wait for each other,
  and a new folder waits for a run of the old one still computing. Measured 2026-10-25 on the
  24 MP masters: 0.7-1.25 GB of peak working set per run alone, 1.3-2.2 GB for two at once.
- While a run waits its turn, the waiting screen says so (`Astept sa se termine analizele
  pornite la deschiderea folderului...`) instead of naming work that has not begun; the run's
  own message takes over once it starts (R-082, R-084, R-085).
- The FITS reader checks the file's magic: a file that does not begin with the `SIMPLE` card
  fails with `FITS: fisierul nu incepe cu SIMPLE.` in both reads, the full load and the
  metadata-only one (`ImageLoader.LoadInfo`), and a header cut before `END` fails in both with
  `FITS: header incomplet.` (R-008, ADR 0057). The metadata read used to answer either with an
  empty header, so the window's Sintetic tab now says why its prefill failed on a master that
  is not a FITS; the console names the real fault on a `.jpg` given by mistake instead of
  `header incomplet` or a parse error further in.
- `--help` names `--out` beside `-o` for the output map, as the README and R-006 do; the
  golden `help.txt` was re-approved for that one line.
- The Python prototype is frozen at 2.2.0 and no longer maintained (ADR 0047, supersedes 0005
  and 0038): rule 16 now asks for `/validate` after a formula change instead of the cross-check,
  `scripts/release.ps1` writes `<Version>` only, and `check-staged.ps1` and the Stop hook no
  longer treat `flatcheck.py` as code. `flatcheck.py` and `crosscheck.py` stay in the repository
  as prior art; `CrossCheckFixtures` can still dump the fixtures for a comparison by hand.

### Fixed

- The window opens a session that Siril wrote with the FITS extension `.fits` or `.fts`: the
  master is looked for as `pp_flat_stacked.fit`, `.fits` and `.fts` in `masters/` and `process/`,
  and the lights of the end-to-end test are taken with the master's extension (R-080, R-083, ADR
  0126). Such a folder showed `The flat master is missing`, and `Run in Siril` from that card
  ended well and came back to it. The warning for more than one master now reads `There is MORE
  THAN ONE flat master in this folder`, since two can sit in one folder. The console is
  unchanged.
- The window's list of Siril scripts (on the card of a folder without a master and on the Split
  tab) is the list of Siril's own scripts menu: the scripts ticked in Siril and those at the top
  level of each script folder (R-088, ADR 0125). It also took every script in the subfolders of
  those folders, so with Siril's scripts repository among them it showed all the repository's
  scripts, not only the ticked ones.
- `--expo` on a raw from a sensor that is not a 2 x 2 Bayer mosaic (Fujifilm's X-Trans, a
  monochrome camera) says so and measures nothing: `--expo: DSCF0001.RAF comes from an X-Trans
  sensor, whose colour mosaic is 6 x 6. The exposure check reads the four positions of a 2 x 2
  Bayer mosaic, so it cannot measure this file.` (R-042, ADR 0124). It answered `THE FILE DOES
  NOT LOOK LIKE A RAW FLAT` and blamed a Save from Siril. The Exposure tab shows the same
  sentence; `--histeq` still shows the file.
- A camera raw's colour order (the `R`, `G1`, `G2`, `B` names of `--expo` and the colours of
  `--histeq`) is read from libraw's mask at the first pixel of the visible area, as libraw
  defines it; the masked margins were added to it, which would have shifted the names by one
  row or column on a raw with an odd margin (R-044, ADR 0123). No raw measured has one, so no
  report changes.
- `--light` no longer refuses a light for one background tile without a value (NaN or infinite,
  as a float frame with empty pixels gives): such tiles are left out of the fit and of `tiles
  used`, and the figures come from the rest of the frame (R-030). It used to answer `The
  background fit failed (singular system) - too few usable tiles.`
- `--light` prints as `tiles used` the tiles the figures were fitted on (R-030, ADR 0122, the
  review's CR-030). It counted the mask made after the last fit, which no fit used: a few tiles
  fewer (1032 instead of 1038 of 1080 on a real light). No other figure and no verdict changes.
- The window reads a FITS header as the console reads the file (R-008, ADR 0121, the review's
  CR-029 and CR-048). On a file whose image is in an extension behind an empty primary HDU, the
  Sintetic tab's prefill had no focal length, no camera and a master of 0 x 0, and the Split
  tab counted 0 pixels; they now take the header of the HDU that holds the image. A text in
  quotes is read whole by both (`INSTRUME= 'A/B cam'` gave `A` to the console and `A/B cam` to
  the window). A compressed image or an impossible header is refused by the prefill with the
  sentence the console prints, and a header longer than 1000 blocks is no longer cut.
- A `--raw` file that does not exist or cannot be read is an error, exit 1, before the master is
  read (R-002, ADR 0120, the review's CR-028). A typo after `--raw` used to print the whole
  report, with `cannot compare: the raw beside the master could not be read`, and exit on the
  master's own verdict, 0 on a good master. The window, which finds the raw itself, is unchanged.
- `--against` and the Sintetic tab's comparison write a depth that rounds to zero as `0.00 stops`,
  never `-0.00 stops` (R-129, ADR 0119, the review's CR-027): two flats 0.003 stops apart read
  `PERFECT: -0.00 stops` two lines above `Two correct flats of the same lens give PERFECT and
  0.00 stops.`
- A folder given with `--light` and the flag of another mode (`flatcheck lights/ --light --histeq`)
  is refused by name, exit 1: the mode that runs is the other one, and it expects a file (R-003,
  the review's CR-026). It used to pass the folder check and end in `ERROR: Access to the path
  '...\lights' is denied.`
- `--synthetic` and the Sintetic tab no longer write a flat with values at or below zero (R-071,
  ADR 0118, the review's CR-061). A profile asked beyond the sensor it was measured on falls
  below zero toward the corners; measured with a profile made on APS-C and `--crop 1.0`, the
  written flat had 5.96 % of its pixels at or below zero, under `NaN % of the axis` and exit 0.
  It is refused, exit 1, with the share of the frame and how far the corner lies beyond the
  profile's own; so is a profile that reaches zero inside its own sensor (a circular fisheye's,
  and a few lenses' in their last corner pixels), which says the lens does not light that part.
- A figure that rounds onto a boundary no longer contradicts the word beside it (R-032, R-043,
  R-072, ADR 0117, the review's CR-025): an error of the mean of 2.003 reads `2.00 points <- at
  the threshold of 2.00` instead of `above`, a centre at 49.96 % reads `at 50.0 %, just below the
  target 50-65 %` instead of `0.0 points below`, and a corner at 1.0004 times the calibration
  corner no longer gets `at 1.00 x ...: a little beyond what was measured`. No verdict changes.
- A lens profile that gives no value at the master's corner no longer turns the verdict to `REDO`
  (R-016, R-017, ADR 0116, the review's CR-024). Measured with a profile made on APS-C and
  `--crop 1.0`: the report printed `NaN stops ... [REDO]`, `VERDICT: REDO`, exit 3 and the advice
  for a master that darkens less than the profile, on a master the five tests call good. Such a
  row now reads `no usable value at your corner - not compared` and never decides; when no profile
  can be read the block says so, names the lens and how far the corner lies beyond the profile's
  own, and the verdict and exit code are the five tests'. The Split tab shows a dash in its cells.
- `flatcheck --lenses tokina` lists the lenses that match `tokina`, as `--lenses --lens tokina`
  does: the word was taken for an input file and dropped, so the form the "no lens matches"
  refusal recommends printed every lens. Several words are joined (`--lenses tokina 11-20`), and
  a text given both ways is refused (R-070, ADR 0115, the review's CR-023).
- A negative sky correlation that stops the `--light` series verdict is no longer marked `<- above
  the threshold of 0.70` with the reason `moves together with the sky`: the mark reads `<- below
  the threshold of -0.70`, the reason `moves opposite to the sky`, and the End to end tab's line
  under the figure names both directions (R-032, R-105, the review's CR-022).
- `--light` on a folder with one frame, and the End to end tab, no longer print `NaN points <-
  above the threshold of 2.00` and the reason `the frames differ too much from each other`: the
  line and the reason say the error of the mean `cannot be computed from one frame` (R-032, the
  review's CR-021).
- `--expo` and the Exposure tab no longer print `Lower the exposure by ~-0.1 stops` (or `~0.0
  stops`) for a flat whose centre is burnt while its level is at the target or below it: the
  sentence is `Lower the exposure.`, and a figure appears only from 0.1 stops up (R-043, ADR
  0114, the review's CR-020).
- The reason `the camera's crop is not known` no longer adds `(unknown - the profile's calibration
  sensor is taken)`, which is false there (the lensfun profiles are left out): it says the camera
  is not in the lensfun database, or that no file names the camera. The `--synthetic` report's
  crop row says `unknown` once, not twice (R-017, R-072, the review's CR-019).
- The reasons `the focal length is not known` and `the aperture is not known` no longer say there
  was no raw when one was read: they name the file that does not give the value and stop
  offering `--raw`; when the raw could not be read they say so, with the error (R-106, R-017,
  the review's CR-018).
- `flatcheck master.fit --lens <text>` with a text that matches no lens now says so (`no lens in
  the list matches --lens "tokna"; --lenses shows the list`); it said `no raw beside the master
  ... Give --lens <text>`, or that the raw's own lens matched nothing. A lens that is found but
  has no vignetting profile for raw files is named with that reason, where the report said no
  lens matched the text (R-017, the review's CR-017). With `--source adobe` or `--source
  lensfun` the sentence names that source and says only it was searched, since the text may
  match a lens of the other source.
- A folder the chosen Siril script enters (`flats/`, `lights/`, `biases/`) that cannot be listed
  (its permissions, a broken junction) now blocks the script with a text that names the folder
  and the system's error, and leaves one Warn line in the log (R-080, ADR 0113, the review's
  CR-016). Before, a folder without a master showed a grey `Run in Siril` button with no reason
  and nothing in the log; a session with a master was refused whole with the card `The folder
  could not be read` for `lights/` or `biases/`, which only the Split tab needs, and now opens
  (`flats/` beside a master still gives that card: the window lists it for its own tabs); and
  `Start Split` seemed to do nothing when the folder turned unlistable after the opening. An
  opening that fails in a way no card covers is written to the log at Error.
- Stopping a Siril run no longer closes the window when a program Siril started cannot be
  stopped, and the run no longer stays "running" until that program ends by itself (R-140, ADR
  0111, the review's CR-015). Measured with a child that refuses to be ended: the stop threw
  an error nothing caught, and, with that caught, the run waited the 20 s the child lived,
  because the wait for Siril's exit also waits for its output to close. The stop now logs the
  process it could not end and the run is reported as stopped at most 2 s after Siril itself
  is gone. An ordinary stop is unchanged.
- A lens profile whose name has digits other than 0 to 9 (full-width or Arabic-Indic ones, in
  a profile the user adds) no longer stops the lens identification (R-018, ADR 0110, the
  review's CR-014). The search that reads every name of the catalogue for its focal range
  threw on that one name, for every raw that reached it. Such a number is now not read: the
  name says no range or no aperture, and contradicts nothing. No profile Adobe or lensfun
  ships has such a name.
- A FITS whose header cannot be right is refused by name instead of hanging or crashing the
  run (R-139, the review's CR-013). A negative `NAXISn` sent the reader back onto the header it
  had just read, for ever (`BITPIX = 8`, `NAXIS1 = -2880`, `NAXIS2 = 2`); a header without
  `BITPIX` let any `NAXIS1` x `NAXIS2` through to the allocation and ended in an overflow
  error; a cube of no planes ended in an error out of the row copy. Each is now a sentence that
  names the card (`FITS: invalid header: NAXIS1 = -2880; an axis cannot be shorter than 0.`),
  exit `1`, before any pixel is allocated. Only a broken or crafted file reaches it.
- A write that fails half way no longer leaves a cut file under the real name (R-138, ADR 0109,
  the review's CR-012). Every file FlatCheck writes (the map and the synthetic flat of the
  console; the synthetic flat, the Structure report and map and the Split report and mosaic of
  the window) was written into the existing file, which the write first emptied: a full disk, a
  drive that dropped or the window closed during the 96 MB of a synthetic flat left a FITS with
  a whole header and cut data, and the earlier good file was gone. The bytes now go to
  `<name>.tmp` beside the target, which replaces it in one move at the end, so the name always
  holds a whole file. A target that another program holds open, or a read-only one, is not
  replaced: the write fails with a sentence that names the file and the two causes.
- The console no longer writes its picture over a file it has just read (R-137, ADR 0108, the
  review's CR-011). `flatcheck master.fit -o master.fit` printed the report and then replaced
  the master with the PNG; the same happened to the second flat of `--against`, to the `--raw`
  file and to a frame of a `--light` folder, and `--synthetic` could be pointed at the `--raw`
  file. Each is now refused before anything runs, exit `1`, with a sentence that names the
  output. An `-o` that names any other file still replaces it.
- The azimuthal asymmetry no longer depends on which way up a frame is read when its analysis
  raster has an odd width or height (R-131, ADR 0107, the review's CR-010). The pixels of the
  centre column or row lie exactly between two of the twelve sectors and went always to the
  same side, so a mirrored frame put them in the other sector: 4.2164 against 4.2184 points on
  a 459 x 305 raster, 3.3613 against 3.3716 on 526 x 259. They now count in both sectors. Even
  rasters are untouched, among them the D3300's 1504 x 1004: no figure of the validation
  library and no golden text changed.
- The vertical decentring of an Adobe profile is no longer 1.5 times too large (R-072, ADR
  0106, the review's CR-009). A profile may say that the lens's axis is not at the centre of
  the frame; the vertical value was read as a fraction of the long side, as Adobe's document
  words it, where the profiles themselves count it in image heights (a centred axis reads 0.50
  in them on 3:2 and 4:3 bodies alike). On a 3:2 body the synthetic flat's axis was therefore
  moved up or down by half as much again as the profile means: 0.85 mm where 0.57 is meant,
  for a vertical centre of 0.537 on a sensor 23 mm wide. It changes the top-bottom balance of a synthetic flat (the offset and corner-spread
  rows of `--against`), and only for the 126 of 3531 Adobe files that carry such a centre; the
  depth at the corners hardly moves. The profiles used for the Tokina 11-20, the Nikkor 35 DX
  and the Samyang 135 are centred, so their figures are the same.
- A compressed FITS is refused with a sentence that says so (R-136, ADR 0105, the review's
  CR-008). A file saved with Siril's FITS compression, or packed with `fpack`, holds its image
  as a table; the reader took the table for a picture 8 pixels wide, so the structure mode
  printed a whole report and REDO on bytes that are not pixels, and `--histeq` wrote a picture
  of them. Every mode now stops with `FITS: the image is stored compressed ... Save the file
  without compression.`, exit 1. Other table extensions are skipped, and an image extension
  after them is read.
- `--expo` no longer gives a verdict on a white level at or below the black level (R-041, the
  review's CR-007). Only `--sat` against `--black` was checked; an option against the file's
  own level was not. `flat.NEF --expo --sat 100` on a raw whose black is 150 said the file
  "does not look like a raw flat", and `flat.fit --expo --black 8192` on a 12-bit FITS read
  the centre at 151 % and said TOO HIGH, lower the exposure. Both now stop with one sentence
  that names the two levels and where each came from, exit 1.
- The Synthetic tab no longer shows one lens's comparison under another lens's figures (R-135,
  the review's CR-006). After a flat was written and compared, choosing another lens, pressing
  Write and answering No to the overwrite question left the new lens's profile line and depth
  rows above the verdict, the table and the map of the lens written before, with nothing to
  say whose they were. The comparison now leaves the screen as soon as the figures above it
  change. And a comparison that fails after the file was written says so in a line of its own:
  the written flat's figures and the "saved" line stay, where the tab used to show "The
  analysis failed" and keep the older comparison.
- The camera's crop and mount are no longer taken from a longer model name that contains the
  camera's (R-133, ADR 0101, the review's CR-001): a `Nikon D750` read the D7500's crop 1.534
  where its own is 1.0, a `Canon EOS R5` the R50 V's, a `Pentax K-1` the K100D Super's, and any
  `QHY...` camera the Pentax Q's 5.53, so the profile's depth and the depth verdict were those
  of another sensor. On the shipped lensfun table 137 camera names landed on a body with
  another crop; now none does. The D3300 was not affected. The crop line names the table's
  model. A camera the table does not hold no longer borrows the crop of a body whose name
  shares a part of a word with it: its crop reads as unknown, and `--crop` gives it.
- The console no longer reads a number with a comma as another number (R-005, ADR 0102, the
  review's CR-002): `--fstop 2,8` was taken as f/28, `--crop 1,5` as 15 and `--focal 13,5` as
  135, without a word, and the figures were those of that aperture, sensor or focal length. A
  comma, `NaN` and `Infinity` are now refused with the option's own error, exit 1, for `--sat`,
  `--black`, `--fov`, `--focal`, `--fstop` and `--crop`. Write the decimals with a dot.
- The Split tab compares with the lens profile the way the Structure tab does (R-093, the
  review's CR-003). It ignored the lens chosen there (R-121), so `Split result.txt` and `Test
  result.txt` could judge the same master's depth against two different profiles, and it
  ignored the box "I didn't use any filters on my lens" (R-118), so it could print REDO for a
  depth the Structure tab had rightly left out. Now a chosen lens is the only one compared, and
  with the box off nothing is compared and the reference line says why.
- An Adobe profile made for JPEGs is no longer used (R-134, ADR 0103, the review's CR-004).
  Adobe ships many lenses as two files, `X (L) - RAW.lcp` and `X (L).lcp`, and the two were read
  as one lens, so the profile nearest the request could be the JPEG one: on the Canon EF 17-40
  f/4 L at 40 mm f/11 that is about a third less vignetting than the raw profile says, and the
  depth verdict was read against it. An entry is now left out by what the file itself says
  (`CameraRawProfile`), not by its name: 529 lenses on the owner's machine are read from their
  raw file alone, and a lens that has only a JPEG profile is listed and refused when chosen,
  with the reason. The three lenses of the validation library are not affected.
- A lens is no longer left out of the candidates because a model code in its name was read as
  its aperture (R-018, ADR 0104, the review's CR-005). `TAMRON SP 35mm F_1.4 Di USD F045` was
  read as f/45, `Zeiss Distagon T 21 f28 ZE` as f/28 and `smc Pentax-F 28mm f/2.8` as f/28 (its
  focal length), so for a raw that says f/1.4 or f/2.8 the right lens contradicted it and the
  depth verdict came from another one. A number followed by `mm` is now a focal length, and one
  outside f/0.7 to f/11 says nothing about the aperture; 37 of the 3242 lens names in the two
  catalogues are read differently, the Tokina, the Nikkor 35 and the Samyang as before.
- Typing in the Sintetic tab's lens field no longer freezes the window for half a second at
  every keystroke (R-132, ADR 0099): the text each lens is searched in is built once, while the
  profiles load, and a search takes under a millisecond on 3799 lenses. The same lenses are
  found, in the same order; the console's `--lens` text and `--lenses` are half a second faster too.
- The synthetic flat is written from the raster's last row to its first, so Siril shows it the
  way up it was built and the same way up as the lights it calibrates; a file with no
  `ROWORDER` to copy says `BOTTOM-UP` (R-130).
- A negative difference that rounds to zero no longer reads `-+0.00 stops` (R-129, ADR 0092): the profile
  rows, the comparison summary and the depth verdict of the structure report, the Split tab's
  difference cells, the ends of the map's scale in the legend and the mosaic's title, and the
  screen-to-raw gap of `--expo` write `+0.00` (`+0.0`, `+0` where fewer decimals are shown), the
  way the local spot already did. Seen on a
  master that was the model of a lensfun profile itself. The radial figure of `--light` keeps
  `-0.00`, as the Python prototype wrote it.
- The structure map no longer draws a circle on the inscribed radius of a master whose azimuthal
  profile mixes 2θ and 4θ (the Rosette master of a Canon 40D: +1.4 / -0.6 % at that radius): the
  even-harmonic correction of the radial model now applies on every ring, the whole rings
  included, where the plain median of such a mix sat up to 0.44 % above the level (R-014, ADR
  0091). The residual of that master reads 3.65 % instead of 3.76; on a fixture with no even
  term the figure moves by 0.01.
- A lensfun lens is a candidate for the raw's camera only on a mount the camera takes, by lensfun's
  own camera and mount tables (R-116, ADR 0076): on a computer without Adobe's profiles the Nikkor
  35 DX master was compared against the Viltrox, MEKE and Nikkor Z 35 f/1.8 lenses too, because
  the rule was the camera's first word in the lens's mount or maker, and the verdict came from the
  Viltrox Z. The word stays (an Adobe file carries no mount; a camera lensfun does not know keeps
  it alone); the Z lenses go, on the range-only path and on the join beside an Adobe ID hit alike.
- A `lensfun/` folder beside the executable that cannot be listed (a deny rule, broken
  permissions) no longer fails the profile search, and with it the console's structure mode
  with `--raw` or `--lens`, `--lenses` and `--synthetic` (exit 1) and the window's Structure and
  Split runs with a raw in `flats/` ("The analysis failed"): the folder is left out whole, with
  a Warn line in the log, as
  an Adobe root that cannot be listed is, and the lens list says "the folder could not be read"
  instead of "missing or empty" (R-115, ADR 0075).
- The content of the window's tabs is in the UI Automation tree: a screen reader such as
  Narrator, or a UI Automation tool, now reaches the controls inside a tab, where it found only
  the seven tab headers before (R-114, ADR 0074).
- `--synthetic` on a lens whose Adobe file carries no vignetting model (a lens measured for
  distortion or colour only; 1275 of the 3531 files on the author's machine) refuses with the
  reason and exit 1, where it failed with `ERROR: Object reference not set to an instance of an
  object.` (R-071, ADR 0071). The window shows the same refusal.
- The window: a session folder with a subfolder the user cannot list (a deny rule, a broken
  junction) shows a card naming the folder and the error instead of seven empty tabs (R-080).
- A subfolder of an Adobe profile folder without list rights loses its own files only; before,
  the whole root's 3500 profiles were left out (R-107, ADR 0066 corrected).
- The note under the illumination offset in the structure report no longer says the offset falls
  back toward 0 past a threshold: since ADR 0014 the row reads `undetermined` / `nedeterminat` once
  the peak leaves the frame, and the note now says so (R-013). Every structure golden changes in
  that one line, the 15 structure parity goldens included, recaptured with the owner's yes; no
  figure moved. The window's map guide no longer names the rotation test removed with `--ratio`
  ("No rotation removes it", as the README says), and R-081 says the window saves its report and
  map in the session folder, as it always did.
- `.pef` (Pentax) is a raw extension: a PEF was refused as a FITS that "does not begin with
  SIMPLE" while libraw read it without trouble (R-004, ADR 0068). A Canon raw with an EF lens no
  longer reads as a raw that says nothing about the lens.
- A raw beside the master that says nothing about the lens (a camera on a telescope or on a
  lens without contacts: focal length 0, no lens ID, no focal range, as a Canon EOS 40D session
  wrote) is named as such, with what it lacks and what to give (`--lens <text>`, plus `--focal`
  and `--fstop` when those are unknown too), instead of `no raw beside the master (in flats/)`
  with the raws in plain sight; the Structure tab's card says the same, and the Synthetic tab's
  prefill note says why the aperture stayed empty (R-106, ADR 0065).
- A FITS whose data area is shorter than its header declares (a copy cut mid-transfer) is
  refused with `FITS: data cut short: the header announces <n> bytes of pixels, the file holds
  only <m>.` and exit 1, instead of an `IndexOutOfRangeException` out of the reader's sample
  loop (R-009). A file missing only its last padding block still loads.
- The window no longer fails to open when Siril's settings folder (`%LOCALAPPDATA%\siril`) or
  an uninstall entry in the registry cannot be read: the Siril lookup treats it as not found,
  as it already did for a missing folder; one unreadable uninstall entry no longer hides the
  entries after it.
- Siril's settings are no longer put at risk by FlatCheck (R-094, ADR 0055): every `siril-cli`
  run the window starts (`Ruleaza in Siril`, each Split part) gets its own byte copy of Siril's
  config (`config.1.4.ini` here), passed with `-i` in `%TEMP%\FlatCheck\siril-<guid>` and
  deleted after the exit; the Siril integration tests run on an empty private copy in their
  own workspace. Without it siril-cli rewrote that file at the end of every script, setting
  `wd` to the session or to a Split temp folder, and a failed save deletes it: measured on
  2026-09-30, 5-10 % of saves on the owner's machine, after which the next run saves Siril's
  defaults. That is how the gate's integration tests lost the owner's selected scripts, StarNet
  and GraXpert paths and focal length on 2026-09-26. When the config exists but cannot be read,
  the run does not start and the message names the file.

### Removed

- The `--smooth` mode and the window's Smoothing tab (ADR 0080): the smoothed master, the
  `--scale` option with its `auto` proposal, the `-after` map, the `SMOOTHED` row of the Histogram
  tab and the `pp_flat_stacked_smoothed.fit` it listed. `--smooth` and `--scale` are unknown
  options now, exit 1; the window has six tabs and its folder button is locked by the Synthetic
  tab alone (R-117). Removing a documented flag is a breaking change by SemVer; the version bump
  is the owner's.
- The `--ratio` mode and the window's Ratio tab (R-020 and R-082 dropped, ADR 0067): the
  attribution by 180-degree rotation needed two masters from two rotated sittings, an input the
  workflow never produced, so the tab stayed empty and the flag unused. `--ratio` is now an
  unknown option, no `-world` map is written, and the sentences of the other modes that sent
  the reader to `--ratio` say instead what one master can and cannot tell apart. The four
  `--ratio` parity goldens are gone and 17 others were recaptured for those sentences, with the
  owner's yes; no figure moved. Removing a documented flag is a breaking change by SemVer.

- `scripts/crosscheck.ps1`, its permission line in `.claude/settings.json`, and the two tests
  that tied `__version__` and `__copyright__` in `flatcheck.py` to the C#.

### Internal

- Three validation cases (V-005, V-037, V-038) are recorded again as measured: their figures had
  moved inside the tolerance with the two geometry changes of 2026-11-09 and the records had
  been left on the old values, where they could not see a later change smaller than the
  tolerance (`docs/validation.md`, History). No formula changed.
- The Exposure tab keeps the run a pick or the Sky switch starts in `Pending`, as the Histogram
  tab does, and the window tests await that run instead of starting a second one beside it: the
  two runs computed at once and the first one's figures could land last, which is how
  `PickingAnotherFileRecomputes` failed once on 2026-10-27 (ADR 0077).
- NLog 6.2.2 is the fifth third-party component, with its `NLog.Targets.AtomicFile` package so two
  windows writing one log lose no line (BSD-3-Clause, R-112, ADR 0070); the core logs at its seams
  and never in `Analysis/` or `Report/`, and every test runs every log line on its path.
- The build writes the XML documentation file in all five projects, so the gate's compiler
  fails a malformed comment, a tag naming no parameter or an unresolved `cref`; CS1591 stays
  muted and no publish ships the files (ADR 0059). The 34 errors it found on `main` are fixed.
- Every comment is English from now on, tests, XAML and project files included (ADR 0060); the
  documentation backfill translates the Romanian ones in five areas while it writes the XML
  comments the kit's ADR 0035 asks for on every type and method. All five areas done: every
  type and method of the core, the console and the window is documented, and every comment of
  the five projects, tests, XAML and project files included, is English; the rule's temporary
  exception for files in two languages is gone from `CLAUDE.md`.
- The window no longer words or computes anything of its own: the Expo tab's verdict, advice,
  channel lines and caption, the End to end tab's field line, refusal and reasons, and the
  notes under the structure rows moved to `Report/` (`ExposureReport`, `LightReport`,
  `LightSeriesReport`, `StructureReport`), where the window's sentences are the console's
  lines joined: one decision tree for the exposure verdict, one set of lines for the light
  field, refusal and reasons. The Expo tab's advice and the End to end tab's warning and reasons
  now read in the console's words (for example "PREA JOS" then "Creste expunerea cu ~1.5
  stopuri. Sub ~30% in centru ..."); the console output is unchanged, the goldens and the 300
  figures of `/validate` with it. The exposure texts quote `Th.ExpoTooLow`, `Th.ExpoSkyTooHigh`
  and the new `Th.ExpoClipWhite` (98 % of white, which the analyzer reads too) instead of
  literals. The dead `StructureTabViewModel.Pct` is gone, and so is the opening chain's call
  into the Ratio tab: a pick made during the chain now waits for it instead (R-082), as the
  smoothing does, rather than loading two more masters beside it. R-084 now says the Expo tab
  lists camera raws only, as the code and its test always did.
- NuGet's audit advisories (NU1902, NU1903) stay warnings under the gate's `-warnaserror`, and
  each one is judged in `docs/design/dependencies.md` (ADR 0058): the five published against
  ImageSharp 3.1.11 on 2026-10-07 are patched in 4.1.2 only, the line ADR 0010 rejects, and none
  applies to a tool that decodes the JPEG preview of the owner's own raws.
- `Directory.Build.props` declares the `win-x64` runtime the release publishes for, on every
  project but the two test projects, and turns off the single-file analyzer, so a release's
  publish no longer rewrites the lock files and stops the release on them (ADR 0056).
- The kit's ADR 0033: after a regeneration the assistant reads the whole diff of the golden
  files, ties every changed line to the change the task meant to make and reports them at
  wrap-up, instead of waiting for the owner's read; a line the task did not mean to change is a
  finding that stops the task. The 43 parity goldens stay figures: any changed line there is a
  finding and the owner re-approves it (ADR 0047, R-098). The routine regeneration is filtered
  to `GoldenOutputTests`, so it leaves them alone; they are recaptured with
  `--filter ParityGoldenTests` only after the owner's yes, and the change is recorded with the
  divergences in `docs/design/python-parity.md`.
- The kit's ADR 0031: how the code works lives only in the design notes, and the kit's
  `check-design.ps1`, a new step of the gate, checks that every note is in the index and that
  every `Covers:` sentence names its files as paths that exist. It found `Report/AgainstReport.cs`
  in lens-profiles.md and modes-synthetic.md, a file that never existed (the class is in
  `Runs/AgainstRun.cs`); both now say so. code-map.md, known-issues.md, flat-sources.md,
  lens-profiles.md, modes-synthetic.md and png-output.md now name as paths the files they named
  by class or in prose, so `/wrap-up` finds them; `DesignNotes_HaveTheirIndex` keeps the folder. `CLAUDE.md` drops "Code structure in design notes",
  now the kit's rule "Design notes", and `RepoInvariantTests.EveryDesignNote_IsInTheIndex`,
  which the check replaces, is removed.
- The kit's ADR 0030: the kit's rules "Two readings" and "Measured numbers" now hold the
  practice for a design choice with more than one reasonable answer, the kit's new rule
  "Questions to the owner" makes options come with a recommendation and sends a new fact against
  an answer back to the owner, and `/new-feature` goes on without re-asking. `CLAUDE.md` keeps
  what is FlatCheck's own: "Discuss before designing" puts every design to the owner first, not
  only such a choice, and "Measured on the masters" names the real data (the masters and raws
  listed in `docs/validation.md`, and a calibrated light for `--light`).
- The kit's ADR 0029: the rule "Version and year are the owner's" is the kit's now, so it left
  `CLAUDE.md`. `release.ps1` runs only on `main` and releases the version the owner already set
  in `Directory.Build.props` (2.3.0, above the newest heading, 2.2.0) instead of refusing it;
  `/release` checks that HEAD did not move and proposes a commit limited to the two files it
  changed. `git tag` asks the owner first.
- The kit's ADR 0028: the process rules FlatCheck shares with the kit come from the kit's
  `.claude/rules/kit/process.md`, synced like `scripts/`, and `CLAUDE.md` keeps FlatCheck's own,
  each with a name instead of a number ("Ratios", "Golden files", ...), saying which kit rule it
  extends or varies. Step 0 of the gate also compares the process keys of `.claude/settings.json`
  with the kit's, and `attribution` is empty. Design notes, `docs/skills.md` and the notices cite
  rules by name; ADR 0001 and 0049 record the part the kit's ADR 0028 supersedes.
- The kit's ADR 0026 and 0027: the repository's git `pre-commit` hook (`.githooks/`, from the
  kit) refuses a Claude Code session's commit on a `claude/` branch in the shared checkout,
  and the desktop app's worktree option is not used any more, so the rename of generated
  branch names is gone from `CLAUDE.md` and, through `sync.ps1`, from `/wrap-up`. ADR 0044 and 0050 record the part the kit's ADR 0027
  retires; ADR 0046 notes why the hooks path stays absolute.
- ADR headers are checked by the kit's `check-decisions.ps1`, a step of `verify.ps1` (the kit's
  ADR 0024), which replaces `Decisions_AreNumberedOnceAndCarryAStatus`: title, date, status,
  unique numbers, and every supersession written on both ADRs. The parts that 0046, 0047, 0053
  and 0055 replaced without saying so on the headers are now on both (0001, 0007, 0035, 0039,
  0040, 0042, 0048). Kit decisions are cited as "the kit's ADR NNNN" and get no FlatCheck ADR
  (the kit's ADR 0025).
- ADR 0053 and rules 9 and 13 (the kit's ADR 0023): a commit message may be one line of up to
  100 characters, and a CHANGELOG line is a judgment made at `/wrap-up`, not a gate.
  `scripts/check-staged.ps1` and `CheckStagedTests` are gone; `pre-commit`, `pre-merge-commit`
  and the Claude commit gate run `verify.ps1` alone, and the Stop hook no longer asks for a
  changed `CHANGELOG.md`.
- ADR 0013 and ADR 0021 restate, in dated lines, the two reasons that still pointed at
  `crosscheck.py` (the centre convention, the ordinal sort of a `--light` series); the comments
  of `SeriesFinder.Find` and `FilesComeBackSortedOrdinallyByName` say why the sort is ordinal
  now that the cross-check is retired. No behaviour changed.
- Seven code comments pointed at `docs/lens-profiles.md`, `docs/smooth-validation.md` and
  `docs/radial-model-even-term.md`, where the notes lived before ADR 0001 moved them; they now
  name `docs/design/`. Comments only; no figure or test changed.
- `WorstRingStep` in `StructureAnalyzerTests` implements the ring-step definition of ADR 0018
  (80 profile bins, bins under 5000 px excluded) and reproduces the whole-library table of
  `radial-model-even-term.md`; ADR 0017 and ADR 0031 carry dated corrections of three figures
  copied wrongly from the notes, each figure named with the master it was measured on, and the
  comment of `VignettingComparison.cs` says what the "worst profile" rule would really have
  given (ACCEPTABIL / BUN, not REFA).
- The six skills and the `docs-auditor` agent are the kit's copies now, byte for byte, taken
  with `scripts/sync.ps1` (ADR 0049; kit ADR 0018). FlatCheck's own steps (test projects, golden
  and parity scenarios, the numeric paths, the masters' folder, the two publish targets, the
  always-filter for Stryker) are in `docs/skills.md`, one section per skill; `kit.json` gains
  `audit.alsoRead` so the auditor may read `THIRD-PARTY-NOTICES.md` and `Golden/`. Rule 19
  names the three folders.
- `scripts/` is now the kit's copy, byte for byte, taken with `scripts/sync.ps1` (ADR 0048,
  supersedes 0002; kit ADR 0017). FlatCheck's values (solution, `Category!=Validation`, the
  code and test folders, the test data folder and `FLATCHECK_TESTDATA_LARGE`, the two publish
  targets, the kit's path) live in `kit.json`; rule 19 says the scripts are never edited here.
  Step 0 of `verify.ps1` is red on any drift. `release.ps1 -PublishProject` is gone.
  `CheckStagedTests` copies the real `kit.json` beside the script.
- ADR 0044 and the CLAUDE.md workflow: a task branch lives in its own worktree; the shared
  checkout `E:\Photografie\Code` stays on `main` for the owner's merges.
- ADR 0050 and the CLAUDE.md workflow: a worktree the assistant makes is named after its branch
  without `claude/`, so the owner finds it to review before the commit (the kit's ADR 0019).
- `FlatCheck.Tests` now runs under `<InvariantGlobalization>`, like `flatcheck.exe` (ADR 0043,
  R-007). The switch is per executable and did not reach the test host, so the golden files and
  the report tests formatted with the machine's culture: they passed on `en-GB` and 63 of them
  failed under `ro-RO`. `InvariantGlobalizationTests` checks the console's runtimeconfig and the
  test host. No golden file changed.

- `scripts/check-staged.ps1` refused every commit made from a linked worktree that touched a
  FlatCheck file: git runs the hook with `GIT_DIR` set, `git rev-parse --show-toplevel` then
  named the FlatCheck folder as the repository root, and every staged file looked like console
  code. The script now finds the root by walking up to the nearest `.git`; `CheckStagedTests`
  runs it in a throwaway repository with and without `GIT_DIR`.

- Adopted the ClaudeCodeStarterKit process (ADR 0001 to 0006): `scripts/verify.ps1` as the one
  gate (manifest, restore, format, build with warnings as errors, tests), `check-staged.ps1`,
  Claude Code hooks and skills, `docs/requirements.md` with IDs, ADRs under `docs/decisions/`,
  `docs/validation.json` read by `ValidationTests` on the real masters, `RepoInvariantTests`.
  CLAUDE.md shrunk from 2709 lines to the rules; its content moved unchanged into
  `docs/design/`. Central package management with lock files; SDK pinned in `global.json`.
- Fixed the nine build warnings in the test projects (nullable annotations, one swapped
  `Assert.Equal` argument) and ran `dotnet format` once over the solution: whitespace, unused
  usings removed, object initialisers wrapped one member per line, 33 files. No behaviour
  changed; the golden files are untouched.
- `ValidationTests` (trait `Category=Validation`, not in the gate) record 40 figures measured on
  the real masters in `docs/validation.json`; `RepoInvariantTests` tie `docs/requirements.md` to
  the `R###_` test names, check the ADR numbering, the design-note index and the validation
  manifest; 64 existing tests renamed with the ID of the requirement they pin.
- Deleted `.github/copilot-instructions.md` (Azure rules Visual Studio had added).
- Branch names and clean-up, as in the kit's ADR 0013: a branch is named `claude/` plus its task
  in English, a generated name is renamed before the first commit, a branch merged into `main` is
  deleted with `git branch -d`, and `git branch -D` joins the `ask` list. CLAUDE.md Workflow,
  `/wrap-up` step 11, `.claude/settings.json`.

## [2.2.0] - 2026-09-23

The state of the tool when the changelog was started. What 2.x holds, in the order it was built:

- 2.0.0: the core became `FlatCheck.Core` and a second application, the WPF window, appeared
  over it; the console and the window call the same `Runs/` and print the same report.
- The `--histeq` mode (Siril's "Histogram" display), the `--smooth` mode (a second master with
  the diffuser texture removed) with `--scale auto`, the smoothed master listed in the window's
  Histogram tab, the "Ruleaza in Siril" button on the problem card, the master found in
  `masters/` as well as `process/`.
- The synthetic flat from the lens's published vignetting profile (`--synthetic`, `--lenses`,
  `--against`, the Sintetic tab), the sixth structure test (the master's vignetting against the
  lens profiles, `--raw` / `--lens`), the calibration crop as part of a lensfun lens's identity,
  the warning when a request is far from the profile used.
- The radial model on partial rings: symmetrisation, then the even 2θ + 4θ correction with one
  q per r² anchored on the full rings (`docs/design/radial-model-even-term.md`); `ROWORDER`
  honoured when naming the CFA positions of a FITS.

Earlier history (1.0.0 to 1.2.0: the four modes, the residual scale, the `--ratio` rewrite, the
`--light` validity guard and series mode, the fifth test, raw input through libraw, the camera
preview) is in `git log`; no changelog was kept then.
