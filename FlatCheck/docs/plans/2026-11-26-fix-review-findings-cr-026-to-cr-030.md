# Fix the next five review findings (CR-026 to CR-030)

## Context

`docs/review/2026-11-13-code-review.md` holds the findings of the whole-code review (ADR 0100).
CR-001 to CR-025 and CR-061 are fixed and merged. The owner asked on 2026-11-26 for the next
five open ones and for the list to be marked, so later sessions know what is done: CR-026 to
CR-030, all of severity 3. As before: one branch, `claude/Fix-FlatCheck-CR-026-to-CR-030`, in
its own worktree (`FlatCheck/.claude/worktrees/Fix-FlatCheck-CR-026-to-CR-030`, already made
from `main` at bea2a84a), one commit per entry with its requirement, failing test, fix, docs
and gate, then a commit that closes the five entries in the list. CR-062 (severity 1, to
measure) stays open: it was added after the review and is not among the first five of the list.

## What was read and measured (2026-11-26)

The console was built in the worktree from `main`; outputs went to the scratchpad.

- **CR-026, measured.** `flatcheck <folder> --light --histeq` prints `ERROR: Access to the path
  '...' is denied.`, exit 1. `FlatCheckCli.RunIn` asks `!o.Light`, while the mode that runs is
  `o.Mode` (histeq wins by R-003). A folder alone gets the proper refusal.
- **CR-027, measured.** Two generated flats 0.003 stops apart: the table's difference cell
  reads `-0.00 stops [PERFECT]` and the verdict `depth : PERFECT: -0.00 stops = 0.2 % error`,
  two lines above `Two correct flats of the same lens give PERFECT and 0.00 stops.`
  (`AgainstRun.Stops`, plain `F2`.)
- **CR-028, measured.** `flatcheck <Samyang f2.8 master> --raw .../DSC_0136.NFE` (no such
  file): the report says `cannot compare: the raw beside the master could not be read
  (DSC_0136.NFE could not be read: Could not find file '...')`, `VERDICT: ACCEPTABLE`, exit 2,
  the master's own verdict. `--raw` is read only by the structure mode.
- **CR-029, read.** `FitsReader.LoadHeader` reads the primary HDU only and has its own
  card-to-value code (quote-aware, value from column 11); `LoadFull` walks to the first image
  HDU and cuts every value at the first `/` (known issue 1). R-009 and R-136 state today that
  the metadata read looks at the primary HDU alone. Its users are the window only: the
  Synthetic tab's prefill and master size, the Split tab's pixel count, the Structure
  recompare.
- **CR-030, measured.** With the count taken from the mask the last fit used (a temporary
  change, removed): two real calibrated lights
  (`code-testdata/FlatCheck/Missmatched-flats-lights/process/pp_light_00001.fit` and `_00080`)
  go from 1032 to 1038 and from 1045 to 1049 of 1080 tiles; the radial figure does not move
  (+10.34 %, +11.73 %). Golden lines that move, the count only: `parity_light_nebulosity`
  (1508 -> 1518), `parity_light_overcorrected` (1680 -> 1696), rows of
  `parity_light_series_sweeping`, and the same rows of `light_series_undetermined` and its
  English twin. The other light goldens keep their counts.

## The owner's four choices (2026-11-26, all the recommended one)

1. **CR-027:** a depth that prints as zero reads `0.00`, without the minus; the other figures
   of `--against` keep their form.
2. **CR-028:** a `--raw` file named on the command line that is missing or cannot be read is an
   error, exit 1, before the master is analysed. The window is unchanged.
3. **CR-029:** one walk over the HDUs and one card-to-value function for both reads.
4. **CR-030:** the count is corrected and the parity goldens' changed lines are recaptured
   (the owner's yes the rule "Golden files" asks for), with the divergence recorded.

## The fixes

### 1. CR-026: the folder check asks the mode that runs (R-003 extended)

- `FlatCheck/FlatCheckCli.cs` (`RunIn`): `o.Mode != Mode.Light` instead of `!o.Light`. When
  `--light` was typed beside the flag of the mode that wins, the refusal says so:

| Case | Today | Proposed (English / Romanian) |
|---|---|---|
| folder, no `--light` | `a folder can be given only with --light, for the run on a series. The other modes expect a file.` | unchanged |
| folder, `--light --histeq` | `Access to the path '...' is denied.` | `--light was given together with --histeq, and --histeq is the mode that runs: it expects a file, not a folder. For the run on a series give --light alone.` / `--light a fost dat impreuna cu --histeq, iar modul care ruleaza e --histeq: el asteapta un fisier, nu un folder. Pentru rularea pe serie da doar --light.` |

  The flag named is the winning mode's (`--synthetic`, `--against`, `--histeq`, `--expo`).
- Tests: console tests `R003_...` for a folder with `--light --histeq` and `--light --expo`
  (exit 1, the new sentence, both languages, no "denied"); the plain folder refusal unchanged.

### 2. CR-027: a zero depth in `--against` has no minus (R-129 extended, ADR 0119)

- `FlatCheck.Core/Runs/AgainstRun.cs` (`Stops`): a value for which
  `Numbers.RoundsToZero(v, 2)` holds prints `0.00`; everything else as today. It serves the
  three depth cells, the verdict's depth line and the window's table, which takes the same rows.

| Where | Today | Proposed |
|---|---|---|
| difference cell | `-0.00 stops [PERFECT]` | `0.00 stops [PERFECT]` |
| verdict line | `depth     : PERFECT: -0.00 stops = 0.2 % error ...` | `depth     : PERFECT: 0.00 stops = 0.2 % error ...` |

- Tests: `SignedZeroTests` (`R129_...`): a ratio depth of -0.003 prints no `-0.00` in the rows
  or in `DepthDetail`, both languages; -0.30 keeps its minus. No golden line changes.

### 3. CR-028: an unreadable `--raw` is an error at the console (R-002 and R-016 extended, ADR 0120)

- `FlatCheck.Core/Runs/StructureRun.cs`: `StructureQuery` gets `RawRequired` (false by
  default, so the window and `SplitRun` behave as today). With it set, `Analyze` reads the
  raw's metadata first, before the master is loaded, and a failure throws with the message
  below instead of becoming `RawError`; the frame read is handed to `Compare`, so the raw is
  not read twice. `FlatCheck/FlatCheckCli.cs` (`RunStructure`) sets it whenever `--raw` is given.

| Case | Today | Proposed (English / Romanian) |
|---|---|---|
| `--raw` names no file, or a file that cannot be read | the whole report, the sentence `cannot compare: the raw beside the master could not be read (...)`, the master's exit code | no report; `ERROR: the raw given with --raw could not be read: DSC_0136.NFE: Could not find file '...'.` / `EROARE: raw-ul dat cu --raw nu s-a putut citi: DSC_0136.NFE: Could not find file '...'.`, exit 1 |

  The part after the file name is the system's message, as for a missing master. A raw that is
  read but says nothing about the lens stays a gap, not an error (R-106).
- Tests: `StructureReportTests` / console tests (`R002_...`): `RawRequired` with a loader that
  throws gives the exception and no report line; without it today's `RawError` sentence stays
  (the existing test at `StructureReportTests.cs:537` unchanged); the console on a missing
  `--raw` exits 1 with the sentence, both languages. README: one sentence under `--raw`.

### 4. CR-029: one HDU walk and one card reading for both FITS reads (R-008, R-009, R-136, R-139 reworded, ADR 0121)

- `FlatCheck.Core/FitsReader.cs`:
  - `ValueOf(card)`, the one card-to-value function: the value starts after the `=` of
    column 9; a value that begins with a quote ends at its closing quote (so `'A/B cam'` reads
    `A/B cam`), any other is cut at the first `/`; then trimmed. `LoadFull` and `LoadHeader`
    both call it, with one `AddCards` loop for a header block. Known issue 1 goes away and is
    removed from `known-issues.md`.
  - One classification of an HDU from its header (image / table to step over / nothing), with
    the refusals it already makes (R-136 compressed image, R-139 impossible header, a table cut
    short), used by both reads. `LoadHeader` walks the file with it, seeking over the data
    areas without reading them, and returns the header of the HDU that holds the image, the
    one `LoadFull` reads.
  - What the metadata read still does not refuse: pixels cut short in the image's own data
    area (it never reads them; R-009's Synthetic prefill case stays). What it newly refuses,
    as the full load does: a tile-compressed image, an impossible header, a file with no image
    HDU. The cap of 1000 header blocks disappears with the shared loop, which is CR-048's
    defect; CR-048 is closed with this entry in the list.
- Requirements: R-008 (the two reads find the same HDU and read a card the same way), R-009
  and R-136 (the sentences saying the metadata read answers on the primary HDU alone).
- Tests (`FitsReaderTests`, `ImageLoaderTests`, generated files as today): an empty primary
  plus an image extension gives the same focal length, camera, CFA and size from both reads;
  `INSTRUME= 'A/B cam'` reads `A/B cam` from both; a compressed image and a header with a
  negative axis are refused by `LoadInfo` with the full load's message; a file whose pixels
  are cut still answers `LoadInfo`; a header longer than 1000 blocks is read whole. The
  existing R-008 / R-009 / R-136 / R-139 tests stay as they are; one that pins "answers on the
  empty primary of a compressed file" (if any) changes with the requirement and is named at
  wrap-up.

### 5. CR-030: "tiles used" counts the tiles the last fit used (R-030 extended, ADR 0122)

- `FlatCheck.Core/Analysis/LightAnalyzer.cs`: the clip loop moves to a small internal function
  that returns the coefficients and the mask they were fitted on; `KeptTiles` counts that
  mask. No coefficient changes, so no figure and no verdict moves.
- Tests: `LightAnalyzerTests` (`R030_...`): on a tile set with contaminants, a least-squares
  fit on the returned mask reproduces the returned coefficients (it does not on today's mask),
  and the count equals that mask's.
- Goldens: the count moves in `parity_light_nebulosity`, `parity_light_overcorrected`,
  `parity_light_series_sweeping` (recaptured with `--filter ParityGoldenTests`, at the owner's
  yes above) and in `light_series_undetermined` + `en_light_series_undetermined`. Every
  changed line is read; a line other than a tiles count stops the task. The divergence from
  the prototype (it counted the mask after the last fit) goes into
  `docs/design/python-parity.md`.

### 6. Close the entries

The Status column of the five rows (and CR-048's) and a `Status:` line per entry: commit,
requirement, ADR, what was chosen and what stays open, as for CR-001 to CR-025.

## Docs in the same commits

`docs/requirements.md` (R-002, R-003, R-008, R-009, R-016, R-030, R-129, R-136, R-139);
`docs/decisions/0119` to `0122` (numbers checked against `main` before the merge);
`CHANGELOG.md` (five `Fixed` lines); the design notes that cover the touched files
(`code-map.md`, `pipeline.md`, `known-issues.md`, `modes-light.md`, `modes-synthetic.md`,
`two-applications.md`, `lens-profiles.md`, `python-parity.md`, `process.md`), checked with
`scripts/check-design.ps1 -Since main`; `README.md` (`--raw`). This plan saved as
`docs/plans/2026-11-26-fix-review-findings-cr-026-to-cr-030.md`.

## Verification

- Each new test seen failing before its fix, then green; the gate (`scripts/verify.ps1`) at
  every commit; a `--no-incremental -warnaserror` build before the last one.
- `/validate` on the real masters at the end (files under `Analysis/` and `Runs/` and the FITS
  reader are touched; no formula changes, so no drift is expected), the table pasted.
- By hand with the console built in the worktree, `-o` into the scratchpad: the four measured
  commands again (the folder with `--light --histeq`, the pair 0.003 stops apart, the typo
  after `--raw`, the two real lights' counts 1038 and 1049).
- Then a subagent review of the branch, its findings applied, a second review of those fixes,
  and only then the merge proposed and asked.

## What deviated (written at wrap-up, 2026-11-26)

- **The commits.** 082515dd (CR-026), 037ec9bb (CR-027), 6fda5254 (CR-028), 01a403df (CR-029,
  with CR-048), 94cb088b (CR-030); the commit after them closes the entries in the list and
  applies the first review.
- **Goldens.** As planned, the tiles count alone: 20 lines in five files, each read. The plan
  quoted the two single-frame fixtures (+10 and +16 of 1764) and only named "rows of
  `parity_light_series_sweeping`"; those six rows move more, 1628, 1628, 1624, 1628, 1626, 1636
  -> 1662, 1662, 1662, 1662, 1662, 1672. The owner's yes for the recapture was given on the
  plan's wording, so the rows are shown with the merge proposal (R-098).
- **CR-029, more than the entry named.** The failing tests showed a third difference between
  the two reads: the header-only read took a value from one column further, so a number written
  right after the `=` lost its first digit (`FOCALLEN=135.5` read `35.5`). `ValueOf` also reads
  a doubled quote inside a text as one quote, as the standard writes it; that was not in the
  plan. No existing test changed: none pinned "answers on the empty primary of a compressed
  file". R-136, which the plan lists among the requirements to reword, was left as it is: it
  has no sentence about the metadata read; R-008, R-009 and R-139 carry the change.
- **CR-028, the order.** The raw is read after the lens profiles are located (the query is built
  first), so a typo is answered in about 3 s on this machine, not at once; still before the
  master is read.
- **The review of the branch** (a subagent, read-only, 2026-11-26) found no defect of behaviour
  in the five fixes. Applied: a test for the metadata read stepping over a table with data to
  the image behind it; the comment in `ImageLoader.cs` that still said strings are cut at the
  first `/`; the supersession marks between ADR 0105 and ADR 0121; the doc comments of
  `StructureRun.Execute`, `Analyze` and `FlatCheckCli.ModeName`; the figures of the series rows
  in ADR 0122 and `python-parity.md`; the lists of what is left as it is (CR-027: every depth
  written with a plain `F2`; CR-028: every mode but structure ignores `--raw`); one more
  consequence in ADR 0121 (a `FOCALLEN` only the empty primary carries is no longer found by
  the prefill). Left open and written in CR-026's entry: `flatcheck a.fit --against <folder>`
  still ends in `Access to the path ... is denied.` Not applied: an assertion in
  `R030_TheTilesCountedAreTheTilesTheLastFitWasMadeOn` that the clip is still moving in the
  fourth round on its fixture; the test was seen failing on the old count, and the recaptured
  goldens pin the count end to end.
- **The second review** (a subagent, read-only, 2026-11-26, of the closing commit alone) found
  that the test added after the first review passed even without the seek it was written for:
  the table's bytes never formed a card, so a read through them reached the extension's header
  all the same. Applied in the commit after e847a939: the table's data now begins with a
  `FOCALLEN` card, which a read through the data would take for the image's. Also applied: two
  figures in ADR 0122 put in the table's order and a cause nothing measured taken out; "known
  issue 1 is gone" corrected to "marked fixed, its number stays"; the note on R-136 above; the
  doc comment of `ModeName`.
- **A third review**, of the whole branch, asked for by the owner on 2026-11-26 (a subagent,
  read-only), found no wrong figure, verdict or exit code, and one case in which the two FITS
  reads still refused a file for different reasons: a 64-bit image whose pixels are cut (the
  full load named the cut, the metadata read the BITPIX). Applied in the commit after b6054ca5:
  `Classify` checks the data area of such an image for the metadata read too, with a row for it
  in the refusals' test; a test row for a text whose quote never closes and one for the first
  depth of `--against` that shows (`-0.01`); the note and the comment that called the window's
  run "exactly" the console's `--raw` run now name the one case that differs, a raw that cannot
  be read; `code-map.md` and `lens-profiles.md` on the one card loop and on what the metadata
  read reads (`modes-synthetic.md`, which the plan also listed, is still true as worded and was
  left); ADR 0120 says that a machine where LibRaw does not load now gets the error for a
  `--raw` run. Not applied: a window test that a raw in `flats/` which cannot be read still
  gives the report; the window does not set `RawRequired`, and the older core test of that
  path stands.
- **`/validate`** on the real masters, on the binaries of 94cb088b and again on those of
  e847a939, with the same figures on all 36 cases both times: 36 of 36 large files
  present, 44 of 44 passed (the 36 cases and the 8 raw samples), 6.8 min. 33 cases measure
  their records to the last digit. Three differ inside their tolerance: V-005 (azimuthal 7.114
  -> 7.098, residual 6.611 -> 6.646, tilt 7.817 -> 7.814, worst tile 4.151 -> 4.168, local spot
  -0.289 -> -0.329), V-037 (ratio residual 10.028 -> 10.016) and V-038 (12.227 -> 12.219). The
  console built from `main` prints the same figures on those three (and writes the same map and
  the same synthetic flats, byte for byte), so the difference is older than this branch; the
  records are left as they are, for the owner to decide.
- **The owner's answers at the merge proposal** (2026-11-26, to the four points put with a
  recommendation each, "merg pe recomandarile tale"): the six recaptured rows of
  `parity_light_series_sweeping` are accepted as shown (1628, 1628, 1624, 1628, 1626, 1636 ->
  1662, 1662, 1662, 1662, 1662, 1672), which is the reading of the diff R-098 asks for; the
  three validation figures that differ from their records inside the tolerance are recorded
  again in a task of their own after the merge, which first finds the older change they come
  from; the folder after `--against` is not fixed here and becomes the entry CR-063 of the
  list; the assistant runs the merge.
