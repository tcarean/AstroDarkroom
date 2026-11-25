# Fix Cleanup entries 5 to 9 of the code review, and close the two done ones

Date: 2026-11-25. The owner's answers of that day are below.
Approved by the owner on 2026-11-25.

## Context

The review list `WCS_Copy/docs/review/2026-11-16-code-review.md` (ADR 0017) has every numbered
entry, CP-1 to CP-3 and the first four Cleanup entries closed (last merged 1df1f614). This task
takes the next five Cleanup entries in the list's order, and gives the two bullets that carry
only a "(Done with ...)" note a proper Status line.

| Entry | Today (worktree at 1df1f614) |
| --- | --- |
| Cleanup 5 | `WcsMetadataKeys.Determinant` (`WcsMetadataKeys.cs:118`) builds `string[] cd = [...]` on every call; a copy calls it four times: `Mirrored` through `Orientation` for each header, then `WcsCopy.Run` again for each header for the log line (`WcsCopy.cs:212-214`) |
| Cleanup 6 | `WcsCopyKind.Refused` says "The run stopped before writing" and `WcsCopyOutcome`'s `Cards` "empty when the run was refused before the selection"; a failed write (`WcsCopy.cs:313-322`) is `Refused` after both, its outcome with no cards |
| Cleanup 7 | `WcsCopyOutcome.Target`: no application reads it; four asserts of `WcsCopyTests` and the `with` of `WindowSmokeTests.R055_AtItsMinimumHeightTheCardsListShowsFourCards` do; `run-and-console.md`'s outcome table has its row ("Who prints it: nothing") |
| Cleanup 8 | `source.Contains("CTYPE1")` at `WcsCopy.cs:201` (the R-006 warning) and `:262` (the R-016 drop) |
| Cleanup 9 | `LanguageArgument.Given`: no reader in `src/`; two asserts of `LanguageTests` read it. FlatCheck's and DarksCheck's copies carry it, read by their tests only; LightsCheck's has none |
| `Options.cs:137-139` bullet | checked: `PrintUsage` picks `RomanianUsage` or `EnglishUsage` in one line and writes the blank line and the warranty once (f965fa3d) |
| `README.md:98-99` bullet | checked: `README.md:137-138` says "after an in-place copy the destination reads `already plate-solved`" (277cc6bd) |

**Measured on 2026-11-25** (a scratch console in the scratchpad, assembly named `CopyWcs.Tests`
to reach the internals, referencing the worktree's core, Release, on the two fixture headers,
the Siril solve of 96 cards and the SyQon file of 118; three rounds of 1,000,000 calls each,
after 10,000 to warm up):

| Call | Time per call | Allocated per call |
| --- | --- | --- |
| `Determinant`, source | 30.5 to 34.8 µs | 73,624 bytes |
| `Determinant`, destination | 16.1 to 23.5 µs | 43,800 bytes |
| the same body with the four CD keys in a static array, source | 25.3 to 52.9 µs | 73,568 bytes |
| the same, destination | 16.9 to 18.9 µs | 43,744 bytes |
| `Mirrored(source, dest)` (two `Determinant`s inside) | 50.6 to 85.0 µs | 125,896 bytes |
| `WcsCopy.Run`, a forced dry run of the pair, both reads included (200 runs) | 1.557 ms | |
| the two `ReadPrimary` alone (200 pairs) | 0.358 ms | |

The array is 56 bytes of the 73,624 a call allocates (0.08 %); the times of the two bodies
overlap. The bytes are `FitsHeader.IndexOf`'s: `KeywordOf` cuts an 8-character string from every
card it walks, and `Determinant` walks the header about twenty times. The four calls of a copy
take about 0.1 ms, against 1.6 ms for a dry run of two header-only files; a real copy writes the
whole file (2.7 to 3.2 s for the flush alone of the 290 MB Veil stack on E:, ADR 0031).
*Corrected by the review of the branch (2026-11-25), see the Outcome: `Determinant` walks the
header 18 times for the Siril source and 10 times for the SyQon destination; ADR 0031's 2.7 to
3.2 s are the console's whole write of the stack onto E:, not the flush alone.*

## The owner's answers (2026-11-25), all three the recommended option

1. Cleanup 5: rejected, the code as it is, with the figures above.
2. Cleanup 7: `Target` deleted; the tests assert the same facts through the closing line and the
   file written, rewritten for the signature as with `RemoveCards` (ADR 0044).
3. Cleanup 9: `Given` deleted here; FlatCheck and DarksCheck stay as they are.

Assumptions stated here for the approval:
- Cleanup 6 has one fix, the two comments: a failed write's outcome keeps no cards, as today (the
  window and the console show none on a refusal, and `run-and-console.md` already says a refusal
  carries nothing, the write error's included).
- Cleanup 8 has one fix: one local, `solved`, read by the warning and by the drop.
- Cleanup 9, a fact found after the question: once `Given` goes, the local `given` in `Extract`
  only guards `BadValue`, where it is redundant (`value` is null exactly when no `--lang` was
  seen), so it goes too: `BadValue` is `language == null ? value : null`. The question said the
  local stays; this changes no result.

## Setup

- Worktree `WCS_Copy/.claude/worktrees/Fix-CopyWcs-Cleanup-entries-5-to-9`, branch
  `claude/Fix-CopyWcs-Cleanup-entries-5-to-9` from `main` (1df1f614), already made; the project
  is `<worktree>\WCS_Copy`. Builds, tests and the gate only there, full paths, no `cd`.
- New ADR 0046 for the three answers (Target, Given, the determinant kept), with the figures. No
  requirement changes; no CHANGELOG line (internal cleanups and comments, nothing a reader of the
  history sees).
- One commit per changed entry (6, 7, 8, 9; 5 changes no code), then one that closes the seven
  bullets in the list, adds ADR 0046 and saves this plan as
  `docs/plans/2026-11-25-fix-cleanup-entries-5-to-9.md`.

## Commit 1: Cleanup 6, the comments of `Refused` and `Cards`

- `WcsCopy.cs`: `WcsCopyKind.Refused`'s summary says the run stopped before it wrote the target
  or its write failed (R-014), `Error` saying why; `Cards`' `<param>` says empty when the run was
  refused, whatever it reached, a failed write included. No test (comments only).

## Commit 2: Cleanup 7, `WcsCopyOutcome.Target` deleted (ADR 0046)

- `WcsCopy.cs`: the record's `Target` and its `<param>` go; `Refused(...)`, the preview's and the
  copy's constructions lose that argument; `Refused`'s `<returns>` no longer names a target.
- Tests, rewritten for the signature with the same facts:
  - `R004_Run_SourceMissing_...` and `R009_Run_DryRun_...`: the `Assert.Null(outcome.Target)` go
    (the kind, the empty notes and the untouched destination already say nothing was written).
  - `R005_Run_DimensionMismatchWithForce_...`: `Assert.Equal(dest, outcome.Target)` becomes an
    assert that the closing line names `dest`.
  - `R012_Run_Copy_...`: `Assert.Equal(output, outcome.Target)` goes; its next asserts already
    read `Copiate ... in {output}.` and the file at `output`.
  - `WindowSmokeTests.R055_AtItsMinimumHeightTheCardsListShowsFourCards`: the `with` replaces the
    path `request.Output ?? request.Dest` in the notes, no `Target =`.
- `run-and-console.md`: the `Target` row leaves the outcome table; the `Notes` row says the first
  closing line names the file written.
- Mutation, run and taken out: the run's target ignoring `-o` (`var target = request.Dest`) must
  be red in tests that never read `Target` (`R012_Run_Copy_...` among them).

## Commit 3: Cleanup 8, one `CTYPE1` check

- `WcsCopy.cs`: `bool solved = source.Contains("CTYPE1");` above the R-006 warning, with a comment
  that a source without it warns and drops nothing; the drop reads `solved`.
- Mutations, each run and taken out: the warning's test as `false` must be red in
  `R006_Run_SourceWithoutCtype1_WarnsBeforeTheOutcome`; the drop's as `true` red in
  `R016_Run_SourceWithoutCtype1_DropsNothing`.

## Commit 4: Cleanup 9, `LanguageArgument.Given` deleted (ADR 0046)

- `LanguageArgument.cs`: `Given` and its `<param>` go, the local `given` with it, `BadValue` as
  above; the header comment says it is adapted from FlatCheck's, without `Given` (ADR 0046).
- `LanguageTests`: the two `lang.Given` asserts go (the language, `BadValue` and `Rest` asserted
  beside them stay).
- Mutation, run and taken out: `BadValue` as `value` alone must be red in the `R020_` tests that
  name a language.

## Commit 5: the list, the ADR, the plan

- Status lines in the review list, in the style of the first four: Cleanup 5 `rejected:` with the
  figures and the owner's answer; 6 to 9 `fixed <commit>` with what was done and the mutations;
  the `Options.cs` bullet `fixed f965fa3d` and the `README.md` bullet `fixed 277cc6bd`, each
  saying what the code holds now.
- ADR 0046, accepted 2026-11-25: context, decision, the alternatives rejected (the static array,
  one determinant per file; `Target` and `Given` kept), consequences (the tests rewritten, the
  copy departing from FlatCheck's API of ADR 0004 by one member, the mutations).
- This plan saved in `docs/plans/`, its outcome added at the end.

## Verification

- The gate `powershell -NoProfile -ExecutionPolicy Bypass -File <worktree>\WCS_Copy\scripts\verify.ps1`
  green before each commit (run in the background; `check-design.ps1 -Since main` is among its
  steps).
- Review of the whole branch by a subagent, findings applied; then a second subagent reviews only
  the commits that applied them; then the merge is asked of the owner, merged only at their word
  with `git -C E:/Photografie/Code merge --no-ff --no-edit claude/Fix-CopyWcs-Cleanup-entries-5-to-9`,
  then `git worktree remove` and `git branch -d`. Never pushed.
- Memory: `copywcs-whole-code-review-task.md` appended, the CopyWcs line of
  `copywcs-task-notes.md` updated.

## Outcome (2026-11-25)

- Commits: 4bc53bd6 (Cleanup 6), c30714f3 (Cleanup 7, ADR 0046), db59e4e5 (Cleanup 8), 3aa0cdcd
  (Cleanup 9, ADR 0046); Cleanup 5 rejected with no code change; the seven bullets closed, ADR
  0046 and this file in the commit that adds this file. Core tests 429, window tests 108,
  unchanged in number: the work removed five asserts (three of `Target`, two of `Given`),
  replaced one (`R005_Run_DimensionMismatchWithForce_...`'s, by one on the closing line) and
  added no test.
- The mutations, each run against the core suite and taken out, red where the plan said: the run
  ignoring `-o` in 22 tests; the R-006 warning never raised in 5 (written as
  `!solved && warnings.Count < 0`, since a literal `false` makes the block unreachable code, a
  build error here); the drop for any source in 4; `BadValue` as the value alone in 20.
- What differed from the plan: the first mutation, the run writing into the destination whatever
  `-o` said, made the validation tests write into the two fixture copies under the test project's
  `bin` folder, so the next gate, at the first try of commit 2, was red in 8 `ValidationTests`
  while the repository's fixtures were untouched (`git status` clean, their hashes the
  manifest's). The two copies were deleted, the build copied them again with the repository's
  hashes, and the core suite and the gate were green. A mutation that redirects a write is
  followed by a check of the copies' hashes before the next run.
- **Review of the branch (2026-11-25):** no severity 1 to 3; the code, the tests and the comments
  found sound, every reader of the two members gone, the old and the new `BadValue` equal for
  every input, the figures checked against the scratch output. Four severity 4, all applied:
  ADR 0031's 2.7 to 3.2 s are the console's whole write of the Veil stack onto E:, which ADR 0046
  and this plan called the flush alone; "about twenty walks" is the source's figure, counted 18
  for the Siril source and 10 for the SyQon destination (4 + 1 + 1 + 6 x 2, and 1 + 1 + 4 x 2), in
  ADR 0046, this plan and the list; one determinant per header saves about 0.05 ms, not 0.06 (the
  owner was told 0.06 in the question, which changes nothing in the choice); this Outcome said no
  assert was added, where one was replaced; and ADR 0046, which makes ADR 0004's "FlatCheck's
  API" false for `Given`, supersedes that part (the kit's ADR 0024), ADR 0004's Status saying so,
  with a dated note at ADR 0037's "a copy of FlatCheck's".
- **Review of a683c9de (2026-11-25), the fixes alone:** the four fixes found right, the walks, the
  sums per round and the assert counts recounted. Two severity 4, applied: ADR 0037's note sat at
  the end of its paragraph and did not name the phrase it restates, now right after "a copy of
  FlatCheck's" and quoting it; ADR 0046 said "whole" twice in one sentence.
