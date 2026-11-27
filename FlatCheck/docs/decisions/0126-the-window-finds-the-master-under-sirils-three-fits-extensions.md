# 0126. The window finds the master under Siril's three FITS extensions, and takes the lights with the master's

Date: 2026-11-27
Status: accepted 2026-11-27
Supersedes: 0034 in part (the single name `pp_flat_stacked.fit`; the card printing both paths)

## Context

The window takes the flat master by convention: `pp_flat_stacked.fit` in `masters/` or in
`process/` (ADR 0034, which this record extends and whose rules stay; R-080), and the
calibrated lights by the console's default pattern, `pp_light_*.fit` (R-083). Siril has a preference for the extension of the FITS files it writes
(`extension` in `[core]` of its config, the `setext` command: `fit`, `fts` or `fits`). The review
of 2026-11-13 asked what a Siril set to `.fits` leaves (CR-034, "owner": R-080 named the file
exactly).

Measured on 2026-11-26 with Siril 1.4.4: a generated session of 3 biases and 3 flats, run by
`siril-cli -i <private copy of the config> -d <session> -s <script>` with the first half of
`OSC_Preprocessing_WithoutDark.ssf` (convert, stack the biases, convert, calibrate and stack the
flats). With `extension=.fit` the folder `process/` ends with `pp_flat_stacked.fit`; with
`extension=.fits`, with `pp_flat_stacked.fits` and every other frame as `.fits`
(`bias_00001.fits`, `pp_flat_00001.fits`, `bias_stacked.fits`). The window then showed "The flat
master is missing" for a folder whose master is there, and "Run in Siril" from that card ended
well and came back to the same card.

`FitsReader` reads `.fit`, `.fits` and `.fts` alike; only the two names the window looks for
said `.fit`.

## Decision

The owner's choices of 2026-11-26 and 27:

- **The master** is `pp_flat_stacked` plus one of the extensions `FitsReader.FitsExtensions`
  lists, in `masters/` and in `process/`: six exact names (`SirilSession.FlatMasterCandidates`).
  The rules of ADR 0034 stay: when more than one exists the newest by last-write time is
  measured and the next newest is named in the warning; only the master is required.
- **The lights** are `pp_light_*` with the extension of the master found
  (`SirilSession.LightPattern`), not the three extensions together: one Siril run writes every
  file with one extension, so the lights that belong with the master carry its extension.
- **The console is unchanged**: it is given the file, and `--pattern` for a folder of lights.
- **The warning** for more than one master is reworded, since two masters can now sit in one
  folder and there can be more than two: `There is MORE THAN ONE flat master in this folder -
  more than one preprocessing run. The newest is measured: ... The next one, older, is not
  read: ...` (`Sunt MAI MULTE mastere de flat in folderul asta - mai multe rulari de
  preprocesare. Se masoara cel mai nou: ... Urmatorul, mai vechi, nu e citit: ...`), where it
  said `There are TWO flat masters in this folder, in masters/ and in process/`.
- The card of a folder without a master says `pp_flat_stacked.fit (or .fits / .fts, as Siril's
  FITS extension is set)` and names the two folders, where it listed the two `.fit` paths.

## Alternatives rejected

- **Keep `.fit` alone and say so on the card**, naming a `pp_flat_stacked.fits` when one is
  there. The person would have to change a Siril preference and preprocess again to use a
  window whose reader already reads the file.
- **The lights under the three extensions together.** The first plan; given up when it met
  the test `TheSeriesDoesNotSwallowLongerExtensions` (a `.fits` frame beside `.fit` frames is
  not part of the series). A folder preprocessed twice with two extension settings holds every
  light twice, and a series counted twice halves the error of the mean without a word.
- **The extension that has frames, whichever the master's.** It would find the lights of a
  folder whose master was kept in `masters/` from an older run under another extension, at
  the price of a rule nobody can state in one sentence.

## Consequences

- A session written as `.fits` or `.fts` opens, runs its light series and writes its synthetic
  flat with the same extension (`pp_flat_stacked_synthetic.fits`); the Split tab follows, since
  it asks the same class for each part's master.
- Not found, and said in the message: lights whose extension differs from the master's (a
  master kept from a run made with another extension setting). The explanation names the
  pattern looked for and says the extension is the master's.
- `SirilSession.FlatMasterName` stays the `.fit` name, for the texts. Left as it is: the
  Synthetic tab's lead text names `pp_flat_stacked_synthetic.fit` whatever the master's
  extension, and so does R-087.
- With three or more masters the warning names the newest and the next one, not all of them.
- Two tests changed with the requirement:
  `R080_WithNoMasterAnywhereThePathIsNullAndBothPlacesAreNamed` (the paths looked at are six,
  not two) and `WithTwoMastersTheNewerIsAnalysedAndAWarningNamesBoth` (the warning's word,
  `MAI MULTE` for `DOUA`).
