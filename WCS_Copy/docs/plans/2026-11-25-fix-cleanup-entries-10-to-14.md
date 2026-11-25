# Fix Cleanup entries 10 to 14 of the code review

Date: 2026-11-25. The owner's answers of that day are below.
Approved by the owner on 2026-11-25.

## Context

The review list `WCS_Copy/docs/review/2026-11-16-code-review.md` (ADR 0017) has every numbered
entry, CP-1 to CP-3 and the first nine Cleanup entries closed (last merged e985ec13). The owner
asked for the next five in the list's order:

| Entry | Today (worktree at e985ec13) |
| --- | --- |
| Cleanup 10 | `Options.cs:137`: the Romanian usage's `-o` line reads "Scrie intr-un fisier nou in loc sa modifice destinatia in loc", "in loc" both "instead" and "in place"; `Options.cs:107`: "Sunt necesare exact doua fisiere: sursa si destinatie." against "the source and the destination". No test quotes either line whole (`CopyWcsCliTests:606` asserts "Sunt necesare exact doua fisiere"); R-021 says `--lang ro` gives "the same wordings the tool had before 2026-10-26" |
| Cleanup 11 | `LicenseInfo.cs:20-22` says "Hardcode nothing here ... So there is one place to change", and `Read` holds "Copyright (C) 2026 Tudor Carean" as the fallback for an assembly built without the attribute; ADR 0003 says the year rolls "in this one place". The five siblings hold the same fallback |
| Cleanup 12 | `VersionInfo.Value`'s summary and `Read`'s `<returns>` say "0.0.0" when the assembly carries no version; the chain falls back to `AssemblyName.Version` first, and the code comment says that "would give 1.0.0.0, which is not what is shown". The siblings have the same chain |
| Cleanup 13 | `VersionInfo.cs:23-24` "The owner bumps it by hand, per feature or fix" and `VersionTests.cs:24` "The version is bumped by hand": ADR 0003 has `scripts/release.ps1 -Version X.Y.Z` write it, and the kit's ADR 0029 lets the owner bump it by hand too |
| Cleanup 14 | `Program.cs:44-45`: "a broken NLog on this machine, and the run goes on without a log"; only a failure inside `LogSetup.Apply` is caught |

**Measured on 2026-11-25** (worktree builds, outputs copied to the scratchpad):
- A copy of the Release console's `bin` folder with `NLog.dll` deleted: `copywcs --help` printed
  nothing on stdout and ended with `System.IO.FileNotFoundException: Could not load file or
  assembly 'NLog, Version=6.0.0.0, ...'` at `CopyWcs.CopyWcsCli.Run`, exit 0xE0434352: the
  `catch` around `Apply` took that call's failure, and `Run`, which logs, failed next.
- The single-file publish with `kit.json`'s arguments (`-r win-x64 --self-contained
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true`): `copywcs.exe` of
  68,602,851 bytes, no `.dll` beside it, `--help` exit 0 with its 19 lines.
- The console built with `-p:GenerateAssemblyInformationalVersionAttribute=false`: the banner
  reads `copywcs 1.0.0.0`; built again normally, `copywcs 1.0.0`.

## The owner's answers (2026-11-25), all four the recommended option

1. Cleanup 10, `-o`: "Scrie intr-un fisier nou, fara sa modifice destinatia".
2. Cleanup 10, the two files: "Sunt necesare exact doua fisiere: sursa si destinatia."
3. Cleanup 11: the fallback stays, its comment says the truth, and a new test compares its text
   with `<Copyright>` in `Directory.Build.props`, so a year roll is red until the fallback follows.
4. Cleanup 12: comments only, the code as the siblings'.

Assumptions stated here for the approval:
- Cleanup 13 has one fix, the two comments: the version changes only at the owner's word, by
  hand or through `scripts/release.ps1 -Version X.Y.Z`, which writes it (ADR 0003, the kit's ADR
  0029).
- Cleanup 14 is a comment fix: the comment names what is survived (a failure inside `Apply`: a
  folder that cannot be probed, a configuration NLog refuses) and says that an NLog that cannot
  be loaded is not, which the single-file publish rules out, with the measurement. No code is
  added to survive a missing `NLog.dll`; R-041 ("a log that cannot be set up leaves the tool
  working") stays, a library missing from a build folder being a broken install, not a log that
  cannot be set up.

## Setup

- Worktree `WCS_Copy/.claude/worktrees/Fix-CopyWcs-Cleanup-entries-10-to-14`, branch
  `claude/Fix-CopyWcs-Cleanup-entries-10-to-14` from `main` (e985ec13), already made; the project
  is `<worktree>\WCS_Copy`. Builds, tests and the gate only there, full paths, no `cd`.
- ADR 0047 for the four answers. R-021 amended (commit 1). A CHANGELOG line under `Fixed` for
  the two Romanian texts; none for the comments.
- One commit per entry, then one that closes the five in the list, adds ADR 0047 and saves this
  plan as `docs/plans/2026-11-25-fix-cleanup-entries-10-to-14.md`.

## Commit 1: Cleanup 10, the two Romanian texts (ADR 0047)

- `docs/requirements.md`: R-021 says the wordings are the tool's before 2026-10-26 but for the
  `-o` line and the two-files error, reworded on 2026-11-25 (ADR 0047); the header's plan list
  names this plan for that change.
  *Corrected by the two reviews, see the Outcome: R-021 also names the `--force` line ADR 0012
  reworded and the counts ADR 0013 reworded, and says only the texts from before 2026-10-26 keep
  their wordings.*
- **Tests first**, each seen red: `R021_TheRomanianUsageSaysOnceWhatDashOWrites` (`--help --lang
  ro`: the line `  -o, --output <fisier>  Scrie intr-un fisier nou, fara sa modifice destinatia`
  is in the usage, and "in loc" nowhere in it) and `R002_TheRomanianTwoFilesErrorNamesTheSourceAndTheDestination`
  (one path under the tests' Romanian default: the stderr line is `ERROR: Sunt necesare exact
  doua fisiere: sursa si destinatia.`, the prefix as the console writes it).
  *Corrected in the Outcome: a usage error has no prefix, and the test asserts the bare line; the
  "in loc nowhere" assert was taken out after the review of the branch.*
- `Options.cs`: the two strings. `LanguageTests`' list of Romanian words and every R-023
  scenario stay green.
- `CHANGELOG.md`, `Fixed`: the Romanian `-o` line and the two-files error read plainly.

## Commit 2: Cleanup 11, the copyright fallback bound to the props (ADR 0047)

- **Test first**: `LicenseNoticeTests.TheCopyrightFallbackIsTheBuildPropsCopyright` reads
  `src/CopyWcs.Core/LicenseInfo.cs`, takes its one `"Copyright (C) ..."` literal and asserts it
  equals `<Copyright>` of `Directory.Build.props`. Shown able to fail: the literal set to 2027
  for a run, red, taken out.
- `LicenseInfo.cs`: the header comment says `Read`'s fallback repeats the line for an assembly
  built without the attribute and that the test fails until it follows `<Copyright>`; the
  `Copyright` summary says so too.
- ADR 0003's Consequences line "in this one place" gets a dated note (the kit's ADR 0024):
  `(Corrected 2026-11-25: ...)`, naming the fallback and the test.
  *Changed by the review of the branch, see the Outcome: ADR 0047 supersedes that part of ADR
  0003 instead, and ADR 0003 changes only its Status line.*

## Commit 3: Cleanup 12, `VersionInfo`'s fallback described (ADR 0047)

- `VersionInfo.cs`: `Value`'s summary and `Read`'s `<returns>`: the informational version, else
  the four-part assembly version (`1.0.0.0`, for an assembly built without the informational
  version), else `0.0.0`; the code comment says the assembly version is that fallback. No test
  (comments only; the measurement above shows the case).
  *Corrected by the review of the branch, see the Outcome: an assembly built without either
  version reads `0.0.0.0`; `0.0.0` comes from a blank informational version or a name with no
  version (the second review).*

## Commit 4: Cleanup 13, who changes the version

- `VersionInfo.cs:23-24` and `VersionTests.cs:24`: by hand or through `scripts/release.ps1`, at
  the owner's word (ADR 0003, the kit's ADR 0029). No test.

## Commit 5: Cleanup 14, what `Main`'s catch survives

- `Program.cs`: the comment as in the assumption, with the measurement's facts in a line or two;
  `logging.md`'s sentence on `Apply`'s guard checked and, if it promises the same, the same words.
  No test.

## Commit 6: the list, the ADR, the plan

- Status lines for the five, in the style of the earlier ones, each with what was done, what was
  measured or shown, and the ADR.
- ADR 0047, accepted 2026-11-25: the four answers and the alternatives put to the owner.
- This plan saved in `docs/plans/`, its outcome added at the end.

## Verification

- The gate `powershell -NoProfile -ExecutionPolicy Bypass -File <worktree>\WCS_Copy\scripts\verify.ps1`
  green before each commit (the commit hooks run it).
- After the work, the Release console's `--help --lang ro` and a one-path run read by eye, the
  usage's columns still aligned.
- Review of the whole branch by a subagent, findings applied; then a second subagent reviews only
  the commits that applied them; then the merge is asked of the owner, merged only at their word
  with `git -C E:/Photografie/Code merge --no-ff --no-edit claude/Fix-CopyWcs-Cleanup-entries-10-to-14`,
  then `git worktree remove` and `git branch -d`. Never pushed.
- Memory: `copywcs-whole-code-review-task.md` appended, the CopyWcs line of
  `copywcs-task-notes.md` updated.

## Outcome (2026-11-25)

- Commits: 21f14b33 (Cleanup 10, R-021, two tests seen red), 5cd2404d (Cleanup 11, one test),
  869be2bc (Cleanup 12), 9b27a790 (Cleanup 13), 5388428f (Cleanup 14); the five closed, ADR 0047
  and this file in the commit that adds this file. Core tests 429 to 432, window tests 108.
- What differed from the plan:
  - The design note `run-and-console.md` names both fallbacks, so commits 2 and 3 updated its
    banner paragraph, which the plan did not list.
  - ADR 0003's Decision itself says `VersionInfo` and `LicenseInfo` "hardcode nothing", which
    the copyright fallback, there since d3ccd6c6 (2026-09-01; 514a9a10 only moved it), never
    let hold: commit 6 gave it a second dated note beside the planned one, both replaced after
    the review by a partial supersession (below).
  - `logging.md`'s paragraph on the guard said "swallows anything it throws, because the log
    never stops the tool", true of `Apply` alone: it now says the guard does not reach an NLog
    that cannot be loaded, with the measurement, and that the window was not tried.
  - A usage error has no `ERROR:` prefix (`CopyWcsCli` writes the exception's message alone), so
    the R002 test asserts the bare line, where commit 1 of the plan named a prefix.
- **Review of the branch (2026-11-25):** no severity 1 to 3; the outputs, the tests and the
  measurement without `NLog.dll` checked again. Seven severity 4, applied: `VersionInfo`'s summary,
  the design note and the list said `0.0.0` for an assembly without either version, which the
  reviewer measured as `0.0.0.0`; `Directory.Build.props`'s comment still said "bumped by the owner,
  by hand" and "hardcode nothing", now in the words of `VersionInfo.cs` and `LicenseInfo.cs`; R-021
  and ADR 0047 claimed every other Romanian text was the tool's from before 2026-10-26, though ADR
  0013 reworded the counts and many texts came later; the fallback dates from d3ccd6c6, not
  514a9a10; the prefix above; seven other projects hold the fallback, not five (the owner was told
  five in the question, which changes nothing in the choice); and ADR 0047, which keeps a hardcoded
  copy, supersedes ADR 0003's "hardcode nothing" and "in this one place" in part (the kit's ADR
  0024), ADR 0003 changing only its Status line, its two notes taken out. Also, the R021 test's
  `DoesNotContain("in loc")` went: a later "in locul" would have been red for nothing, and the exact
  line already pins the fix.
- **Review of 225919a3 (2026-11-25), the fixes alone:** the fallback's date, the seven projects, ADR
  0003's Status-only change and the bare usage error found right. Four severity 4, applied: the
  usage's `--force` line, reworded by ADR 0012 (b71348aa), was missing from R-021's and ADR 0047's
  list of changed wordings; `0.0.0` also comes from a blank informational version, which `??` does
  not pass over (the reviewer's probe gave `0.0.0` for `AssemblyInformationalVersion("")`), now in
  `VersionInfo`'s comments, the design note, the list and the plan's note; the Status lines of
  Cleanup 11 and 12 name 225919a3 beside their first commit; and the approved R-021 bullet above has
  its marked note.
- **Review of 55f8c1de and d2961c15 (2026-11-25), at the owner's word:** R-021's list found
  complete (of the 25 Romanian texts at d3ccd6c6, 21 are unchanged, the other four are the ones it
  names); four severity 4, applied in 2bc234df: three paragraphs wrapped unevenly and two plan
  lines over 100 characters, now reflowed; Cleanup 12's Status names 55f8c1de too; and
  `VersionInfo.Read`'s `<returns>` says "blank or nothing was read".
