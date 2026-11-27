# Fix the next five review findings (CR-031 to CR-035)

## Context

`docs/review/2026-11-13-code-review.md` holds the findings of the whole-code review (ADR 0100).
CR-001 to CR-030, CR-048 and CR-061 are fixed and merged. The owner asked on 2026-11-26 for the
next five open ones and for the list to be marked, so later sessions know what is done: CR-031
to CR-035, all of severity 3. As before: one branch, `claude/Fix-FlatCheck-CR-031-to-CR-035`,
in its own worktree (`FlatCheck/.claude/worktrees/Fix-FlatCheck-CR-031-to-CR-035`, already made
from `main` at a9e30bc8), one commit per entry with its requirement, failing test, fix, docs
and gate, then a commit that closes the five entries in the list. CR-062 (severity 1) and
CR-063 stay open: they were added after the review and are not among the first five.

## What was read and measured (2026-11-26 and 27)

The console was built in the worktree from `main`; outputs went to the scratchpad.

- **CR-031, read.** `LightAnalyzer.FitBackground` starts with every tile kept. One tile whose
  background is NaN makes the sums NaN, every residual NaN and the threshold NaN, so the clip
  keeps no tile, the next round's system is singular and the light is refused with "too few
  usable tiles". The failing test will show it; no real file is known to produce it.
- **CR-032, read in libraw's source, and not found on any real file.** LibRaw 0.21.1 (the
  version the package carries): `copy_bayer` in `src/preprocessing/raw2image.cpp` colours the
  visible pixel `(row, col)` with `fcol(row, col)` and adds the margins only to the buffer
  index; `fcol` in `src/utils/utils_dcraw.cpp` ends in `return FC(row, col);` and adds
  `top_margin` only for the special mask 1; `COLOR(row, col)` in `libraw/libraw.h` is
  `FC(row, col)`. So `filters` describes the visible origin, and `RawReader` is wrong to
  evaluate it at `(TopMargin, LeftMargin)`: with an odd margin the order comes out one row or
  column off. With even margins the two readings agree, and every raw at hand has even
  margins: the six samples of V-041 to V-046 (38/72, 38/72, 0/0, 108/156, 32/60, 0/0), the
  D3300, and the three Canon files downloaded with the owner's yes to look for the reviewer's
  "top margin of 51" (EOS 600D `_MG_2587.CR2`, EOS 7D `_MG_0001.CR2`, EOS 5D Mark II
  `IMG_0051.CR2`): libraw gives all three `top=52`, `left=142/158/158`, `filters=0x4B4B4B4B`,
  and `--expo` names them G1, B, R, G2 with the two greens equal (7.5/7.5, 9.2/9.2, 7.0/7.0 %).
  So the defect is real by libraw's definition but latent with this libraw on these bodies;
  the fix rests on the source, and the entry will say that no file with an odd margin was run.
- **CR-033, measured.** Fujifilm X-T2 `20170114_174341_TFW04727.RAF` (downloaded with the
  owner's yes): libraw gives `filters=0x00000009`, and `--expo` prints `mono/processed image
  (no CFA)`, then `!! THE FILE DOES NOT LOOK LIKE A RAW FLAT !!`, `The 4 colour channels are
  almost identical (difference 1.000): the file was already processed (debayered).`, `Typical
  cause: you opened the NEF in Siril and pressed Save`, exit 1.
- **CR-034, measured with Siril 1.4.4.** A tiny generated session (3 biases, 3 flats) run by
  `siril-cli -i <private copy of the config>` with the first half of the owner's script: with
  `extension=.fit` Siril writes `pp_flat_stacked.fit`; with `extension=.fits` it writes
  `pp_flat_stacked.fits` and every other frame as `.fits`. The owner's config was not touched.
  `FitsReader` already reads `.fit`, `.fits` and `.fts`; only the window's search names `.fit`
  (`SirilSession.FlatMasterName`, `SeriesFinder.DefaultPattern`).
- **CR-035, measured on this machine and read in Siril's source.** `script_path` names three
  folders; their top levels hold 0, 6 and 0 `.ssf`, their subfolders 17 more (the scripts
  repository), and 3 `.ssf` are ticked in `selected_scripts`. `src/gui/script_menu.c` (branch
  1.4) lists a folder with `g_dir_open` / `g_dir_read_name`, no recursion, and adds the ticked
  files in a loop of their own. Siril's menu: 9 `.ssf`. FlatCheck's list: 23.

## The owner's choices (2026-11-26, all the recommended one)

1. Download the CC0 samples from raw.pixls.us to measure CR-032 and CR-033.
2. **CR-033:** the refusal is `--expo`'s alone; `--histeq` keeps showing the picture.
3. **CR-034:** the window looks for the master and the lights as `.fit`, `.fits` and `.fts`;
   the console stays as it is (a file, or `--pattern`).

## The fixes

### 1. CR-031: a tile without a value is left out of the fit (R-030 extended)

- `FlatCheck.Core/Analysis/LightAnalyzer.cs` (`FitBackground`): `keep[i]` starts from
  `double.IsFinite(V[i])`. The clip already drops such a tile in later rounds (a NaN residual
  is not under the threshold). `TotalTiles` still counts every tile; `tiles used` counts the
  finite ones the last fit used. The doc comment of `Analyze` says when it throws (any round
  singular, e.g. no finite tile), not "only at the first iteration".
- Tests (`LightAnalyzerTests`, `R030_...`): one NaN among the tile values gives the
  coefficients of the fit without that tile, with it marked unused; a light with a NaN patch
  gets a result where today it throws; every tile NaN still throws the "too few usable tiles"
  sentence. A `ParityGoldenTests` scenario for the new branch (a light with a NaN patch),
  judged like any golden. No existing golden line is expected to move; one that does stops
  the task.

### 2. CR-032: the raw's colour order is read at the visible origin (ADR 0123)

- `FlatCheck.Core/CfaPattern.cs`: `FromLibRaw(filters, cdesc)` loses its two offsets and reads
  the four positions at `(0..1, 0..1)`; `FlatCheck.Core/RawReader.cs` (`Decode`) calls it so,
  and its comment says what libraw's source says.
- Tests (`CfaPatternTests`): the measured masks of real files (`0x4B4B4B4B` -> GBRG, the EOS
  7D; `0xB4B4B4B4` -> RGGB, the D3300) and the textbook ones, without offsets. **One existing
  test goes with the parameters it tested:** `TheCropOriginShiftsTheMosaicPhase` (five rows
  pinning that an offset shifts the order). It pins the arithmetic that was the defect; it is
  deleted, not edited, and named at wrap-up. The fix is first seen failing through a stand-in
  that keeps the old call with an odd margin.
- A validation case on a real file (below): the EOS 7D sample reads GBRG.

### 3. CR-033: `--expo` refuses a raw that is not a Bayer mosaic, by name (R-042 extended, ADR 0124)

- `RawReader.Decode` records what libraw's mask says about the mosaic (a small enum on
  `LoadedFrame`: Bayer, X-Trans for 9, none for 0, another kind for 1); a FITS is Bayer as
  today (nobody knows otherwise). `ExposureRun.Execute` refuses before measuring; the sentence
  is composed in `ExposureReport`. The console prints it after `ERROR:` and exits 1; the
  Exposure tab shows it on its refusal card, as it does R-041's. `--histeq` is unchanged.

| Case | Today | Proposed (English / Romanian) |
|---|---|---|
| X-Trans raw | `!! THE FILE DOES NOT LOOK LIKE A RAW FLAT !!` ... `already processed (debayered)` ... `you opened the NEF in Siril and pressed Save` | `--expo: X.RAF comes from an X-Trans sensor, whose colour mosaic is 6 x 6. The exposure check reads the four positions of a 2 x 2 Bayer mosaic, so it cannot measure this file.` / `--expo: X.RAF vine de la un senzor X-Trans, cu mozaic de culoare de 6 x 6. Verificarea expunerii citeste cele patru pozitii ale unui mozaic Bayer de 2 x 2, deci nu poate masura fisierul asta.` |
| raw with no colour mosaic | the same wrong refusal | `--expo: X.DNG has no colour mosaic (a monochrome sensor, or a raw already made full colour). The exposure check reads ...` / `--expo: X.DNG nu are mozaic de culoare (senzor monocrom, sau raw deja transformat in culoare completa). Verificarea expunerii citeste ...` |
| another mosaic (libraw's mask 1) | the same | `--expo: X has a colour mosaic that is not a 2 x 2 Bayer one. The exposure check reads ...` / `--expo: X are un mozaic de culoare care nu e Bayer de 2 x 2. Verificarea expunerii citeste ...` |

- Not done, said in the entry: measuring a monochrome raw as one channel (a feature, no file
  to measure it on).
- Tests: the mask-to-kind function; the run refusing a frame of each kind with the sentence in
  both languages and measuring a Bayer one as today; a validation case on the real RAF.
  README: one sentence under `--expo`.

### 4. CR-034: the window finds the master and the lights under Siril's three extensions (R-080, R-083 extended, ADR 0125)

- `FlatCheck.Wpf/Session/SirilSession.cs`: the master is `pp_flat_stacked` plus one of the
  extensions `FitsReader` reads (the list is exposed by the reader, not typed again), in
  `masters/` and `process/`. Rule unchanged: the newest by last-write time wins, and when
  there is more than one the next newest is named. The synthetic flat's name already follows
  the master's extension.
- The light series: `pp_light_*` with the same three extensions (`SeriesFinder` gets the three
  Siril patterns beside `DefaultPattern`; `LightSeriesRun.Execute` accepts them; the console
  passes its one pattern as today, so no console output changes). `r_pp_light_*` stays out.
- The Split tab follows by itself (it asks `SirilSession` for each part's master).
- Texts that name the file, both languages:

| Where | Today | Proposed |
|---|---|---|
| missing-master card | `Cannot find the flat master, pp_flat_stacked.fit, in either of the two places the Siril scripts leave it:` + the two full `.fit` paths | `Cannot find the flat master, pp_flat_stacked.fit (or .fits / .fts, as Siril's FITS extension is set), in either of the two places the Siril scripts leave it:` + the two folders / `Nu gasesc masterul de flat, pp_flat_stacked.fit (sau .fits / .fts, dupa extensia FITS setata in Siril), in niciunul din cele doua locuri in care il lasa scripturile Siril:` |
| no lights, the Light tab's source line and tip | `pp_light_*.fit` | `pp_light_*.fit, pp_light_*.fits, pp_light_*.fts` |
| Histogram "nothing to equalise", Split "left no master" | `pp_flat_stacked.fit` | `pp_flat_stacked.fit (or .fits / .fts)` / `(sau .fits / .fts)` |

- Tests (`SirilSessionTests` and the tab tests, `R080_...`, `R083_...`): a folder whose master
  is `process/pp_flat_stacked.fits` opens (today: the missing-master card); `.fts` too; a `.fit`
  and a newer `.fits` give the newer one and name the other; `pp_light_*.fits` are listed and
  `r_pp_light_*.fits` are not; `pp_flat_stacked_synthetic.fits` never becomes the master.

### 5. CR-035: the script list is Siril's menu: top level of each folder, plus the ticked files (R-088 extended, ADR 0126)

- `FlatCheck.Wpf/Session/SirilInstall.cs`: the folders of `script_path` are listed at their
  top level only; the ticked `.ssf` of `selected_scripts` are added as today. The fallback
  (no config, or a config that yields no script) keeps the recursion, since the repository
  keeps its scripts in subfolders. On this machine the list goes from 23 to 9 scripts and
  `OSC_Preprocessing_WithoutDark.ssf`, which is ticked, stays the one proposed.
- The comment at the top of the file and `SessionMessages.PreprocessLead` ("The list below is
  the one in Siril's scripts menu") become true for `.ssf` files and keep their words.
- Left as it is, said in the entry: `use_scripts_repository=false` (Siril then leaves the
  ticked files out; FlatCheck still lists them), and part (b) of CR-037 about the same text.
- Tests (`SirilInstallTests`, on a temporary folder): a `.ssf` in a subfolder of a configured
  folder is not listed, one at the top level is, a ticked one in a subfolder is; without a
  config the fallback still finds the subfolder's script.

### 6. Close the entries

The Status column of the five rows and a `Status:` line per entry: commit, requirement, ADR,
what was measured, what was chosen and what stays open, as for CR-001 to CR-030.

## The kept samples

Two of the four downloaded files are read by a validation test, so they are kept beside the
six samples, in `E:\Photografie\Astro\Flats and Darks\Samples\raw.pixls.us\`, with their
hashes in `FlatCheck.Tests/testdata/manifest.json` and two new cases in `RawSampleTests` and
`docs/validation.md` / `.json` (new records, no existing figure touched):

- `Canon - EOS 7D - _MG_0001.CR2` (25,812,218 bytes, SHA-256 `b303a596...`): libraw's margins
  52 / 158, mask `0x4B4B4B4B`, order GBRG.
- `Fujifilm - X-T2 - 20170114_174341_TFW04727.RAF` (23,346,352 bytes, SHA-256 `f756ad5b...`):
  mask 9, `--expo` refuses it with the X-Trans sentence.

The EOS 600D and EOS 5D Mark II files showed the same as the 7D and are not kept; their
figures and hashes go into CR-032's entry.

## Docs in the same commits

`docs/requirements.md` (R-030, R-042 and the row on a raw's colour order, R-080, R-083, R-088);
`docs/decisions/0123` to `0126` (numbers checked against `main` before the merge);
`CHANGELOG.md` (five `Fixed` lines); the design notes that cover the touched files
(`modes-light.md`, `modes-expo.md`, `two-applications.md`, `code-map.md`, `known-issues.md`
where a line names these), checked with `scripts/check-design.ps1 -Since main`; `README.md`
(`--expo` on an X-Trans raw; the window accepting `.fits` / `.fts`). This plan saved as
`docs/plans/2026-11-27-fix-review-findings-cr-031-to-cr-035.md`.

## Verification

- Each new test seen failing before its fix, then green; the gate (`scripts/verify.ps1`) at
  every commit; a `--no-incremental -warnaserror` build before the last one.
- `/validate` on the real masters at the end (`Analysis/LightAnalyzer.cs` is touched; no
  figure is expected to move), the table pasted, with the two new cases.
- By hand with the console built in the worktree, `-o` into the scratchpad: the RAF again (the
  new sentence, exit 1), the three Canon files and one D3300 NEF (the same order as before),
  a real calibrated light before and after (the same figures); the window's render of a
  session whose master is `.fits` (`FLATCHECK_DUMP_SCREENS`), and the script list read from
  this machine's config (9 scripts).
- Then a subagent review of the branch, its findings applied, a second review of those fixes,
  and only then the merge proposed and asked.

## What deviated (written at wrap-up, 2026-11-27)

- **The commits.** e3036ce5 (CR-031), 0b659fe6 (CR-032), af16ef5a (CR-033), ada6d835 (CR-035),
  d128b55d (CR-034); bad740fe closes the entries in the list and applies the first review;
  the commit after it applies the second.
- **The order and the ADR numbers.** CR-035 was done before CR-034, which waited for a second
  answer from the owner, so CR-035's record is ADR 0125 and CR-034's is ADR 0126, the other way
  round from this plan.
- **CR-034, the lights.** The plan took the lights under the three extensions together, through
  new patterns in `SeriesFinder` and `LightSeriesRun`. The existing test
  `TheSeriesDoesNotSwallowLongerExtensions` pins that a `.fits` frame beside `.fit` frames is
  not part of the series, and a folder preprocessed twice under two extensions would give
  every light twice. Put to the owner on 2026-11-27, who chose the lights with the master's
  extension: `SirilSession.LightPattern`, and no change in the core or the console. The owner
  also chose the new wording of the warning for more than one master (`There is MORE THAN ONE
  flat master in this folder`), since two can now sit in one folder. The table's row "no
  lights, the Light tab's source line and tip" therefore shows one pattern, the session's.
- **Tests changed or deleted with the requirement.** `TheCropOriginShiftsTheMosaicPhase`
  deleted, as planned (CR-032). `R080_WithNoMasterAnywhereThePathIsNullAndBothPlacesAreNamed`:
  the paths looked at are six. `WithTwoMastersTheNewerIsAnalysedAndAWarningNamesBoth`: the
  warning's word is `MAI MULTE`, not `DOUA`. The count in
  `TheTableHasTheThirtyNineScenariosLeftOfTheCrossCheckAndNoTwoShareAGolden` is 41.
- **Goldens.** One new file, `parity_light_nan_patch.txt`, a snapshot judged like any golden:
  its radial figure, `+45.57 %`, is the one of `parity_light_undercorrected.txt`, the same
  scene without the patch, on 1684 instead of 1712 of 1764 tiles. No existing golden changed.
- **CR-032, the evidence.** As the plan said: no raw with an odd margin exists among the eight
  at hand or the three Canon files tried, so the fix rests on libraw's source. The cases in
  `docs/validation.md` are rows of `RawSampleTests` (V-050, V-051), like V-041 to V-048;
  `docs/validation.json`, which the plan also named, holds runs on masters and was not touched.
- **CR-035, the requirement's status.** R-088 went from `accepted` to `implemented`: the
  invariant asks it of a requirement whose tests carry its name. The two `R088_` tests cover
  the list; the rest of the row is tested under other names. For the owner to confirm.
- **The review of the branch** (a subagent, read-only, 2026-11-27) found one defect of
  behaviour, in CR-031: a tile at minus infinity was left out of the first round only, its
  residual passed the clip and it came back in the second, so such a light was still refused.
  Fixed: the clip's mask asks for a finite value in every round, with a third row in
  `R030_ATileWithoutAValueIsLeftOutOfTheFit` that failed first. No defect in the other four.
  Also applied: the assertion of `R030_ALightWithAPatchWithoutValues_IsMeasuredOnTheRest`
  (it passed whether or not the patch's tiles were left out); a test that the run itself
  refuses an X-Trans frame, through a loader handed to `ExposureRun.Execute`, since nothing in
  the gate tied the run to the refusal; the English of the reworded warning; the section of
  `modes-expo.md` that had cut another paragraph in two; four comments that still told the old
  story; the README on the script list and on the synthetic flat's name; the supersession marks
  between ADR 0034 and ADR 0126; and three "left as it is" lines in the entries (a tile with
  a few NaN pixels reads a little low, the Exposure tab's card title, a FITS made from an
  X-Trans raw); the greens of the two D3300 raws in `validation.md`; and two lines in the
  consequences of ADR 0126 (R-087 names the synthetic flat as `.fit` too; with three or more
  masters the warning names two). Not applied: a window test of the Exposure tab's card for
  the refusal (the tab shows any exception's message the same way, R-041's included), and a test that
  `RawReader.Decode` sets the mosaic, which needs a real raw and is the validation case V-051.
- **The second review** (a subagent, read-only, 2026-11-27, of bad740fe alone) found no
  defect of behaviour and worked out the patch test's count by hand: 30 tiles touched, 28
  without a value, the 28 of the goldens. Applied in the commit after bad740fe, documents
  only: `ExposureRun.Execute`'s signature in `code-map.md`; bad740fe named in CR-031's Status
  beside e3036ce5; "the same scene", not "the same frame", for the two parity fixtures (one is
  16-bit, the other float); a tile with a few NaN pixels reads "at or a little below" its
  value, not always below; the README's sentence on scripts in subfolders says what happens
  when the config names no script; this section's lists completed.
- **The other reviewer of bad740fe.** The second review was run twice: the first reviewer
  stopped on a permission prompt and a second one, limited to reading, was started; both
  finished. The first rebuilt the fit in a script of its own, reproduced both goldens, and
  found what the other could not see by reading: the assertion written after the first review
  for `R030_ALightWithAPatchWithoutValues_IsMeasuredOnTheRest`, a difference of kept tiles in
  20..32, passed at its very edge. The frame without the patch keeps 1704 tiles in that test
  (exact values, not the 16-bit fixture's 1712) and the patched one 1684, so the difference is
  20: 28 tiles without a value, less the 8 the clip no longer cuts. The test now asks the
  thing itself: 28 tiles have no value and none of them is in the last fit's mask. Applied in
  the commit after df78104f, with the count of raws corrected above (eight, not nine).
- **`/validate`**, run twice: on the five fix commits, and again on bad740fe, since the first
  review's fix touched `Analysis/LightAnalyzer.cs`. Both times 38 of 38 large files present
  and their hashes right, and 54 of 54 passed (the 36 cases, the 8 lens rows, the 9
  colour-order rows and the X-Trans case), in 4.2 and 5.6 min; all 262 figures of the 36 cases
  equal to their records to the last digit both times. The commit after bad740fe changes
  documents only.
