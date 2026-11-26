# Fix the next five review findings (CR-021 to CR-025)

## Context

`docs/review/2026-11-13-code-review.md` holds 60 findings (ADR 0100). CR-001 to CR-020 are
fixed and merged. The owner asked on 2026-11-22 for the next five open ones and for the list to
be marked, so later sessions know what is done: CR-021 to CR-025, all of severity 3 (a wrong
text). As before: one branch, `claude/Fix-FlatCheck-CR-021-to-CR-025`, in its own worktree
(`FlatCheck/.claude/worktrees/Fix-FlatCheck-CR-021-to-CR-025`), one commit per entry with its
requirement, failing test, fix, docs and gate, then a commit that closes the five entries in
the list.

## What was read and measured (2026-11-22)

All five were read again in today's code. Two were run with the console already built from
`main` (2026-11-14, after the last code commit), on the real master
`Nikkor 35mm DX/ISO400/f2.8-sky/process/pp_flat_stacked.fit`; nothing was built.

- **CR-021.** `LightSeriesAnalyzer.Combine` gives the error of the mean as NaN for one frame,
  on purpose. `LightSeriesReport` then prints `NaN points <- above the threshold of 2.00` and
  the reason "its error (NaN) is larger even than the OK threshold (2.00), because the frames
  differ too much". The window's End to end tab shows `NaN points` too
  (`LightTabViewModel.Populate`).
- **CR-022.** The sky correlation fails on its absolute value, but the mark always says "above
  the threshold of 0.70" and the reason always says "moves together with the sky", also at
  -0.94. The window's note under the figure says the same.
- **CR-023, measured.** `flatcheck --lenses tokina` prints 3807 lines, the whole list;
  `flatcheck --lenses --lens tokina` prints 68. The word after `--lenses` is taken as an input
  file and never used, while `SyntheticReport.NoMatch` recommends `--lenses <text>`.
- **CR-024, measured (it was "to measure").** `--lens "tokina 11-20" --source lensfun --focal 20
  --fstop 2.8 --crop 1.0`: both lensfun profiles were measured on APS-C, and at a full-frame
  corner (1.53 and 1.61 times their own corner) their formula goes below zero. The report
  prints `NaN stops (corner = NaN % of centre)   difference NaN stops = NaN % [REDO]`, the run's
  verdict becomes REDO (exit 3) on a master whose five tests say GOOD, and the advice says the
  master darkens LESS than the profile. So the entry is worse than listed: the verdict is wrong,
  not only the words.
- **CR-025.** The mark and the sentence are chosen on the exact value and printed beside the
  rounded one: an error of 2.003 reads `2.00 points <- above the threshold of 2.00`; a centre at
  49.96 % reads `at 50.0 %, 0.0 points below the target 50-65 %`; a corner at 1.0004 times the
  calibration corner reads `at 1.00 x ...: a little beyond what was measured`.

Goldens: the two lines of `parity_light_series_sweeping.txt` and `light_series_undetermined.txt`
that carry `<- above the threshold of ...` (16.33 and 0.98) keep their text letter for letter;
no golden line is expected to change.

## The owner's three choices (2026-11-22, all the recommended one)

1. **CR-024:** a profile that cannot be read at the master's corner gives no verdict. When no
   profile can be read, the verdict is the five tests' alone, with a sentence that says why.
2. **CR-023:** the text after `--lenses` filters the list.
3. **CR-025:** only the words follow the figure as shown; no verdict changes.

## The fixes

### 1. CR-021: one frame says so (R-032 and R-105 extended)

- `FlatCheck.Core/Report/LightSeriesReport.cs`: a new `SemValue(r)` beside the existing
  `CorrelationValue(r)`, used by the console line and by `LightTabViewModel` (which stops
  formatting the figure itself); the "sem" reason gets its own words when the error is not a
  number. The mark is not printed then.

| Where | Today | Proposed (English / Romanian) |
|---|---|---|
| console line | `error of the mean         :     NaN points   <- above the threshold of 2.00` | `error of the mean         : cannot be computed from one frame` / `eroarea mediei            : nu se poate calcula dintr-un singur cadru` |
| reason | `the mean is too uncertain: its error (NaN) is larger even than the OK threshold (2.00), because the frames differ too much from each other. A verdict here would be an opinion, not a measurement.` | `the error of the mean cannot be computed from one frame, so nothing says how sure the figure is. A verdict here would be an opinion, not a measurement.` / `eroarea mediei nu se poate calcula dintr-un singur cadru, deci nimic nu spune cat de sigura e cifra. Un verdict aici ar fi o parere, nu o masuratoare.` |
| window, the figure | `NaN points` | `cannot be computed from one frame` / `nu se poate calcula dintr-un singur cadru` |

  With two or more frames and an error that is still not a number (not seen in practice), the
  same texts without "from one frame" / "dintr-un singur cadru".
- Tests: `LightSeriesReportTests` (one frame, both languages: no `NaN`, no mark, the new
  reason; the "too few frames" reason stays first), `LightTabTests` for the window's figure.

### 2. CR-022: a negative correlation is said as negative (R-032 and R-105 extended)

- `LightSeriesReport.cs`: the mark and the "corelatie" reason by the sign.
  `FlatCheck.Wpf/Session/SessionMessages.cs` (`LightCorrelationNote`): both directions.

| Where | Today | Proposed (English / Romanian) |
|---|---|---|
| mark, at -0.94 | `<- above the threshold of 0.70` | `<- below the threshold of -0.70` / `<- sub pragul de -0.70` |
| mark, at +0.98 | `<- above the threshold of 0.70` | unchanged (the goldens print it) |
| reason, at -0.94 | `the radial figure moves together with the sky (correlation -0.94, on a sky that changed by 23 points): what is measured is the sky, not the flat.` | `the radial figure moves opposite to the sky (correlation -0.94, on a sky that changed by 23 points): what is measured is the sky, not the flat.` / `cifra radiala se misca invers fata de cer (corelatie -0.94, pe un cer care s-a schimbat cu 23 puncte): ce se masoara e cerul, nu flat-ul.` |
| window note | `When they move together, above 0.70, what is measured is the sky, not the flat, ...` | `When they move together (above 0.70) or opposite to each other (below -0.70), what is measured is the sky, not the flat, ...` / `Daca se misca impreuna (peste 0.70) sau invers una fata de alta (sub -0.70), ce masuram e cerul, nu flat-ul, ...` |

- Left as it is: a correlation that is not a number while the sky moved needs frames with the
  very same radial figure to the last digit; not reachable with real frames.
- Tests: `LightSeriesReportTests` (a series with a correlation near -0.9, both languages; the
  positive texts unchanged), the note's text in the window tests.

### 3. CR-023: the text after `--lenses` filters the list (R-070 extended, ADR 0115)

- `FlatCheck/Options.cs`: with `--lenses`, the words that are not options are the search text,
  joined by a space, so `--lenses tokina` and `--lenses tokina 11-20` work like
  `--lenses --lens "tokina 11-20"`. Both forms stay. A text given both ways is refused:

  `ERROR: --lenses got its text twice ("tokina" and --lens "samyang"); give it once` /
  `EROARE: --lenses a primit textul de doua ori ("tokina" si --lens "samyang"); da-l o singura data`

- The hint of `SyntheticReport.NoMatch` (`--lenses <text>`) stays: the form now exists. The
  usage text and the README's Options section show `flatcheck --lenses [<text>]`.
- Tests: `OptionsTests` and the console tests (`R070_...`): the positional filters, several
  words join, the two forms give the same list, the double text is refused with exit 1.

### 4. CR-024: a profile that cannot be read at the corner gives no verdict (R-016 and R-017 extended, ADR 0116)

- `FlatCheck.Core/Analysis/VignettingComparison.cs`: a row whose difference is not a finite
  number is "not readable": its verdict is `Stats.NotApplicable`, it never decides (today's
  "a NaN never wins", widened to the infinities), and it is left out of the spread between
  profiles. When no row is readable the comparison is not made: a new gap,
  `ComparisonGap.NoReadableProfile`, so the run's verdict is the five tests' and the exit code
  follows it. `Stats.DepthVerdict` itself is not touched.
- `FlatCheck.Core/Report/StructureReport.cs` (`GapText`, `ProfileRows`, `ComparisonSummary`)
  and `SplitReport.cs` (the cell of such a row is a dash). The window shows the same through
  the core's texts.

| Case | Today | Proposed (English / Romanian) |
|---|---|---|
| no profile can be read (one lens) | the rows with `NaN`, `[REDO]`, `VERDICT: REDO`, the advice `LESS than the lens profile` | `cannot compare: "<lens>" was found, but its profile gives no usable value at your corner: your corner is at 1.53 x the corner the profile was measured on, beyond what was measured. Take a profile measured on your format, or check --crop` / `nu se poate compara: "<obiectiv>" a fost gasit, dar profilul lui nu da o valoare folosibila in coltul tau: coltul tau e la 1.53 x coltul pe care a fost masurat profilul, dincolo de ce s-a masurat. Ia un profil masurat pe formatul tau, sau verifica --crop` |
| no profile can be read (several lenses) | as above | `cannot compare: <n> lenses were found, but none of their profiles gives a usable value at your corner (your corner is at 1.53 to 1.61 x the corners they were measured on). Take a profile measured on your format, or check --crop` / `nu se poate compara: s-au gasit <n> obiective, dar niciun profil nu da o valoare folosibila in coltul tau (coltul tau e la 1.53 pana la 1.61 x colturile pe care au fost masurate). Ia un profil masurat pe formatul tau, sau verifica --crop` |
| one row of several cannot be read | `profile 20 mm, f/2.8, infinity : NaN stops (corner = NaN % of centre)   difference NaN stops = NaN % [REDO]` | `profile 20 mm, f/2.8, infinity : no usable value at your corner - not compared` / `profil 20 mm, f/2.8, infinit : nicio valoare folosibila in coltul tau - necomparat` |

  The part about the corner is said only when the corner is beyond the calibration corner; a
  profile that fails inside it gets the sentence without it.
- Tests: `VignettingComparisonTests` and `StructureReportTests` (`R016_...`, `R017_...`), with
  the shipped coefficients of the measured case: one unreadable row alone (gap, the five tests'
  verdict, no `NaN`, no `REDO`); an unreadable row beside a readable one (the readable one
  decides); `SplitReport`'s cell. A golden scenario for the console text where
  `docs/design/process.md` says a new branch gets one.
- To check with the fix, not to fix here: what `--synthetic` writes from such a profile. If it
  writes values at or below zero without saying so, it becomes a new entry at the end of the
  list (ADR 0100).

### 5. CR-025: the word beside a figure agrees with the figure as shown (R-032, R-043, R-072 extended, ADR 0117)

The verdicts stay on the exact values. Only the words are chosen on the digits printed, as
`Numbers.RoundsToZero` already does for the local spot and for CR-020.

| Where | Today | Proposed (English / Romanian) |
|---|---|---|
| error of the mean 2.003 | `2.00 points   <- above the threshold of 2.00` | `2.00 points   <- at the threshold of 2.00` / `<- la pragul de 2.00` |
| its reason | `its error (2.00) is larger even than the OK threshold (2.00)` | `its error (2.00) is as large as the OK threshold (2.00)` / `eroarea ei (2.00) e cat pragul de OK (2.00)` |
| correlation 0.7004 (or -0.7004) | `0.70          <- above the threshold of 0.70` | `0.70          <- at the threshold of 0.70` / `<- la pragul de 0.70` (with `-0.70` for the negative one) |
| centre at 49.96 % | `at 50.0 %, 0.0 points below the target 50-65 %` | `at 50.0 %, just below the target 50-65 %` / `la 50.0 %, putin sub tinta 50-65 %` |
| centre at 65.04 % | `at 65.0 %, 0.0 points above the target 50-65 %` | `at 65.0 %, just above the target 50-65 %` / `la 65.0 %, putin peste tinta 50-65 %` |
| corner at 1.0004 x | `; your corner is at 1.00 x the corner the profile was measured on: a little beyond what was measured` | nothing, as when the two corners coincide |

- Files: `LightSeriesReport.cs`, `ExposureReport.cs` (`HistogramReading`),
  `SyntheticReport.cs` (`ExtrapolationTail`), with one small helper in `Numbers.cs` that says
  whether two values print the same at the decimals shown.
- Left as it is, and named in the entry: the verdict scales (a difference of 0.0296 stops
  prints `+0.03` and PERFECT under "under 0.03 stops PERFECT"); the review did not list them and
  they are another kind of text.
- Tests: `LightSeriesReportTests`, `ExposureReportTests`, `LensProfileTests` or
  `SyntheticReportTests` (`R032_...`, `R043_...`, `R072_...`), each at the boundary and one step
  away from it, both languages.

### 6. Close the entries

The Status column of the five rows and a `Status:` line per entry (commit, requirement, ADR,
what stays open), as for CR-001 to CR-020.

## Docs in the same commits

`docs/requirements.md` (R-016, R-017, R-032, R-043, R-070, R-072, R-105 extended; a new ID only
if none fits); `docs/decisions/0115` (the text after `--lenses` filters the list), `0116` (a
profile that cannot be read at the corner gives no verdict), `0117` (the words follow the
figure as shown, the verdicts do not), numbers checked against `main` before the merge;
`CHANGELOG.md` (five `Fixed` lines); the design notes that cover the touched files
(`modes-light.md`, `modes-structure.md`, `modes-synthetic.md`, `modes-expo.md`,
`lens-profiles.md`, `code-map.md`, `thresholds.md`, `process.md`), checked with
`scripts/check-design.ps1 -Since main`; `README.md` (the `--lenses` form, and any text it
quotes). This plan saved as `docs/plans/2026-11-22-fix-review-findings-cr-021-to-cr-025.md`.

## Verification

- Each new test seen failing before its fix, then green; the gate (`scripts/verify.ps1`) at
  every commit; a `--no-incremental -warnaserror` build before the last one.
- Goldens: no line expected to change; any changed line is read and reported, and a parity
  golden line stops the task.
- `/validate` at the end, since files under `Analysis/` and `Report/` are touched; no figure's
  formula changes, so no drift is expected, and the table is pasted.
- By hand in the worktree, with the console built there and `-o` into the scratchpad: the
  measured CR-024 command (the gap sentence, the five tests' verdict, exit code 0 or 2 instead
  of 3) and `--lenses tokina` (68 lines).
- Then a subagent review of the branch offered, its findings applied minimally, and the merge
  proposed and asked.

## What deviated (written at wrap-up, 2026-11-22)

- **Goldens.** The plan expected no golden line to change. Two did, both meant: the `--lenses`
  line of the help text in `help.txt` and `en_help.txt` (`flatcheck --lenses [<text>]`, CR-023).
  Two goldens are new, `structure_profile_unreadable.txt` and its English twin (CR-024). No
  parity golden changed.
- **An older assertion changed (CR-022).** `BothFailedConditionsAreSpelledOut` in
  `LightSeriesReportTests` read "se misca odata cu cerul" on the real session's figures, whose
  correlation is negative: it pinned the words the entry was about. It now reads "se misca
  invers fata de cer", the text approved with this plan.
- **CR-024, the fixtures.** On a square test frame the corner lies beyond every profile's own
  corner (1.18 times for a profile measured on the same format), so the two tests that need one
  row that can be read use 3:2 frames. The gap's sentence also has a form without a lens, for a
  comparison built by hand without rows (`EveryGapHasWordsAndNoneOfThemUsesDiacritics` builds
  one per gap).
- **CR-024, `--synthetic`.** Checked as planned: from the same profile it prints `NaN % of the
  axis (NaN stops)` for the corner, writes the flat and exits 0. Added to the list as CR-061,
  open; not fixed here.
- **CR-024, the README.** One sentence was added to the paragraph on a profile measured on
  another format, saying that a profile with no value at the corner is not compared. It was not
  shown to the owner with the plan.
- **CR-023, the README.** The example and the Options line show `--lenses <text>`; the `--lens`
  line says that with `--lenses` it is the same as the words after it.
- **A stale count.** `docs/design/language.md` said `EnglishOutputTests` runs 31 main golden
  scenarios; the list held 24 on `main` and holds 25 with the new one. Corrected to 25.
- **The review of the branch** (a subagent, read-only, 2026-11-22) found one defect of
  behaviour, applied in the commit after a584d339: "cannot be read" was asked of the
  difference, which is NaN for a master whose own depth is not a number too, so such a master
  lost its `REFA` to the gap that blames the profile; it is asked of the profile's depth. Also
  applied: the gap says "beyond what was measured" only for a corner that prints beyond `1.00
  x`; two test comments back above their tests; tests for the gap's sentence without the corner
  part and for an error of the mean that is not a number on several frames; R-093 says the
  Split cell is a dash; notes, ADRs and comments the review found inexact. Left for the owner:
  the grey `NOT APPLICABLE` chip on a row that was not compared, and the Split tab's reference
  line, which gives `(no raw beside the master, or no profiles)` as the reason whatever the
  reason was.
- **CR-061 fixed on this branch too**, at the owner's word of 2026-11-22 ("fixeaza si CR-061"),
  after the plan: commit b9ea6bb4, ADR 0118. The choice (refuse to write) and the refusal's two
  texts were put to the owner in chat and approved as proposed; the form `less than 0.1 %`
  for a share that would print as `0.0 %` was added without being shown. An older assertion
  that held the old behaviour for the very case changed with it, named under CR-061 in the
  list. The second review covers this commit whole, beside the first review's fixes.
  `/validate` after it and again after the second review's fixes: 44 of 44 both times.
- **The second review** (a subagent, read-only, 2026-11-26, of 2f651fe5 and b9ea6bb4) found no
  wrong figure, verdict, file or exit code, and one fact given to the owner that was worded
  wrongly: the 134 lensfun entries that reach zero inside their own sensor are not all circular
  fisheyes (35 are; 99 are fifteen ordinary lenses and compacts, in their last corner pixels).
  It went back to the owner, who kept the refusal for them too. Applied in the commit after
  b9ea6bb4: the refusal names its cause by where the zero first appears, as it had been
  described to the owner, not by where the frame's corner falls; a test comment back above its
  test; the documents corrected; CR-062 added to the list (the model sizes a 4:3 frame by its
  long side), open. No third review was asked for; that commit's code is one field, one line
  of the builder's loop and one condition of the refusal's wording.
- `/validate` on the real masters at the end: 36 of 36 large files present, 44 of 44 passed
  (the 36 cases within their tolerances and the 8 raw samples), 4.8 min, on the binaries of
  bba5c674.
