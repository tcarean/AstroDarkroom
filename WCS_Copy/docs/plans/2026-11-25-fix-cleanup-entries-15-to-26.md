# Fix Cleanup entries 15 to 26 of the code review

Date: 2026-11-25. The owner's answers of that day are below.

## Context

The review list `WCS_Copy/docs/review/2026-11-16-code-review.md` (ADR 0017) has every numbered
entry, CP-1 to CP-3 and the first fourteen Cleanup entries closed (last merged 1abe832e). The
owner asked for the last twelve ("Rezolva si restul de 12 intrari"). Lines are those of the
worktree at 1abe832e:

| Entry | Today |
| --- | --- |
| 15 | `LogSetup.StartupLine` (`LogSetup.cs:410`) writes each argument as `"` + it + `"`, `LogText.Request` the three paths as given, and every other log line a path or a user's text as given: a line break in one splits the line |
| 16 | `LogText.Escape` writes a control character and a byte above 0x7F as `\xNN` but a backslash as itself, so a card holding the text `\x00` reads as an escaped NUL, and `logging.md`'s "at Trace the card lines rebuild both headers" is not exact |
| 17 | `LogText.Value` (`LogText.cs:127-130`): a card without `= ` in columns 9-10 gives its text from column 9, so `NAXIS1  =100` is logged `NAXIS1==100`, `NAXIS1    = 100` `NAXIS1== 100`; the reader (`FitsHeader.ValueText`, `GetString`) takes the value after the card's first `=`, wherever it stands, and reads 100 |
| 18 | `LogSetup.NewestLog` (`LogSetup.cs:332`) is `internal`; only `CanWrite` calls it, no test |
| 19 | `RunClock`'s summary: "its caller logs the exception"; neither caller of `WcsCopy.Run` catches (the console's `CopyWcsCli.Run`, the window's `RunAsync` through `async void` handlers): the process's hooks write it at Fatal (`LogSetup.Fatal`, `App`'s dispatcher hook) |
| 20 | `LoggingTests.OnlyTheTwoEntryPointsConfigureTheLog` (`LoggingTests.cs:1269`) looks for `LogManager.Configuration =` and `LogManager.Setup(` only; `LogSetup` also calls `Shutdown`, `Flush` and sets `ThrowExceptions` |
| 21 | `FitsHeaderTests.GetInt_CardWithNoEqualsSign_ReturnsNegativeOne` (`:239`): `HISTORY something happened` gives -1 with or without `ValueText`'s `eq < 0` branch, since without it the whole card is parsed and fails; its comment says "no '=' in column 9", which the reader does not look at |
| 22 | `logging.md`: "the two warnings and the two refusals" was already rewritten by d1178b79 (CR-001's fix; now "the three warnings and the refusals without one"); the crash paragraph of "Reading a log" describes the console's crash alone |
| 23 | `MainViewModel.cs:87-94` and `:264-267`: two `#pragma warning disable CA1822` blocks for one reason (`Banner`, `Copyright`; `RefusedHeading`). The entry's first half went with CR-006's fix, 9dc2a351 |
| 24 | `MainWindow.OpenDialog(title, current)` and `SaveDialog(dest)` get the boxes' raw text: a quoted path proposes no folder; the Save dialog always starts beside the destination, whatever the new file's box holds, where `window.md` says "the folder of the current path proposed" |
| 25 | `App.Parse` (`App.xaml.cs:140`): `string.IsNullOrWhiteSpace(a) ||` before `!File.Exists(a)`, which is false for null, empty and blank; `AppTests:74` passes `""` and `"  "` |
| 26 | `AboutWindow`'s summary lists the icon, version, copyright and GPLv3 notice, not the third-party card it shows (`AboutWindow.xaml:67-69`); DarksCheck's copy already names it, so the fix is local |

*Note (2026-11-25, after the review of the branch): the quoted request is the owner's Romanian,
"resolve the remaining 12 entries too"; the plan should have given it in English, as earlier plans
did, and the approved text keeps it.*

**Measured on 2026-11-25:**
- The worktree's Release console copied to the scratchpad, run by a Python probe at
  `COPYWCS_LOG=trace` with a line break in each kind of argument (`scratchpad\lf_probe.py`): a
  source path holding LF, a destination holding CR LF, `-o` holding LF (forced), an unknown
  option `--dry<LF>run`, `--lang r<LF>o`. Split lines: the process's first line (the arguments),
  `copy start` (the request), `cannot read the source` / `the destination <path>`, `write
  <target> through <temp>, ...` (Debug), each of the 112 Trace card lines of the write (they begin
  with the target's path), `the write of <target> failed`, `usage error (exit 2): Unknown option:
  --dry` / `run`, `refused (exit 1): --lang expects en or ro, got 'r` / `o'`. The exception text
  under a line spans lines, as it should.

  *Note (2026-11-25, during the work): 114 Trace card lines, counted in the probe's output;
  112 was read by eye.*
- The primary headers of every `.fit`, `.fits` and `.fts` under `E:\Photografie`
  (`scratchpad\scan_headers.py`): 4,874 read, 0 cards holding a backslash, 0 with `=` in column 9
  and no space after it, 0 value cards whose first `=` is not in column 9.

## The owner's answers (2026-11-25), all the recommended option

1. Cleanup 15: one `LogText` piece writes each control character of a text the user gave, and of
   every path, as `\xNN` (`\x0A` for a line feed); backslashes and diacritics stay. R-041, R-042,
   R-046 say so.
2. Cleanup 16: in a card, a backslash is written `\x5C`.
3. Cleanup 17: the value the log writes is the one the reader takes: after the card's first `=`;
   a card without `=` as today.
4. Cleanup 24: the new file's dialog opens in the folder of the box's path, made whole as the run
   makes it, with its name typed; an empty box, beside the destination as today. A quoted path
   proposes its folder in all three dialogs.
5. Cleanup 22: the crash paragraph says it describes the console and that the window's crash has
   not been run; nothing measured.

Assumptions stated here for the approval:
- Cleanup 20: the check becomes general: outside `LogSetup` and `LogCapture` no source names a
  `LogManager` member but `GetLogger`, and `LogCapture` names only `Configuration`; that covers
  `Shutdown` and `ThrowExceptions` and any other global setting (`GlobalThreshold`, ...).
- Cleanup 23: `RefusedHeading` moves into the first block, whose comment names the three.
- Cleanup 18, 19, 21, 23, 25, 26 are pure cleanups: no new test; coverage shown by a mutation where
  it is cheap (21 is a test change, shown red under the mutation it must catch).

## Setup

- Worktree `WCS_Copy/.claude/worktrees/Fix-CopyWcs-Cleanup-entries-15-to-26`, branch
  `claude/Fix-CopyWcs-Cleanup-entries-15-to-26` from `main` (1abe832e), already made and built;
  the project is `<worktree>\WCS_Copy`. Builds, tests and the gate only there, full paths, no `cd`.
- ADR 0048 for the five answers. Requirements amended where behaviour changes (15, 16, 17, 24).
  CHANGELOG `Fixed` lines for 15, 16+17 (the log) and 24 (the dialogs); none for the cleanups.
- One commit per entry (or per pair where one test serves both), then one that closes the twelve
  in the list, adds ADR 0048 and saves this plan as
  `docs/plans/2026-11-25-fix-cleanup-entries-15-to-26.md`.

## Commit 1: Cleanup 15, a line break in a user's text or a path stays on its line

- `docs/requirements.md`: R-041 "the arguments verbatim, a control character in one written
  `\xNN`"; R-042 a path and a text the user gave written with each control character as `\xNN`;
  R-046 the usage error's line "as shown, save a control character, written `\xNN`".
- **Tests first**, each seen red (in `LoggingTests`, `R041_`/`R042_`/`R043_` names):
  - `StartupLine` with an argument `a<LF>b`: the line holds no CR or LF and holds `"a\x0Ab"`.
  - `CopyWcsCli.Run` under a `LogCapture` with each probe case above (source LF, destination CR LF,
    `-o` LF forced at the capture's Trace, `--dry<LF>run`, `--lang r<LF>o`): no captured message
    holds a CR or an LF, and the start, `copy start`, refusal and usage lines hold `\x0A`/`\x0D`.
  - The window: the view-model's facts line for a box holding `a<LF>b` (its look's Debug line).

    *Note (2026-11-25, during the work): dropped. The test could not fail: the window looks only
    at a file that exists (`MainViewModel.Look`), and Windows allows no character 1 to 31 in a file
    name, so no facts line can hold a line break. The window's lines go through `LogText.Text`
    anyway; `logging.md` says why there is no window test.*

- `LogText`: `Escape` takes the predicate; new `Text(string)`: each `char.IsControl` character
  (0x00-0x1F, 0x7F-0x9F) as `\xNN`, nothing else touched. Used for every path and user's text in a
  log line: `StartupLine`'s arguments (exe, cwd and the log folder too), `Request`, `WcsCopy`'s
  read, clash and write lines, `FitsHeader`'s read, Trace card, write, replace and temporary-file
  lines, `CopyWcsCli`'s two Warn lines, `App`'s refused `--lang` and `StartLine`, `MainWindow`'s
  three picked lines, the view-model's two facts lines.
- `logging.md` "The line": a path or a user's text is written through `LogText.Text`.
- CHANGELOG `Fixed`: a line break in an argument or a path no longer splits a log line.

## Commit 2: Cleanup 16 and 17, a card's backslash and a value without `= ` (one test file)

- `docs/requirements.md` R-042: a backslash in a card is `\x5C`; the keys of a read line are
  written with the value the reader takes, after the card's first `=`.
- **Tests first**, seen red: a card holding `\x00` text is logged `\x5Cx00` (`R042_`, through
  `LogText.Card` and a Trace read); a header with `NAXIS1  =100` and one with `NAXIS1    = 100`
  give `NAXIS1=100` in the read line (`R042_`), a card without `=` as today.
- `LogText`: `Card`'s predicate adds `\\`; `Value` cuts at the first `=` (the reader's rule, named
  in its summary), then as today (quoted string whole, else up to `/`, trimmed); no `=`: the text
  from column 9, trimmed.
- `logging.md` "The line": the backslash and the value's rule.
- CHANGELOG `Fixed`: one line for both.

## Commit 3: Cleanup 24, the dialogs start where the boxes point (R-051)

- `docs/requirements.md` R-051: each Browse dialog starts in the folder of the path its box makes
  whole (a quoted path included); the new file's in the folder of the new file's path, made whole
  against the destination's folder as the run makes it, with its name typed, or beside the
  destination when its box is empty.
- **Tests first**, seen red, in `WindowSmokeTests` with `ShowFileDialog` replaced (the pattern of
  `R043_EachBrowseButtonPutsThePickedFileInItsBoxAndLogsIt`): a quoted source and destination
  propose their folders; the new file's box holding a path in another folder opens there with the
  name; a bare name opens beside the destination with the name; an empty box beside the
  destination with no name.
- `MainViewModel`: internal read-only `SourcePath`, `DestPath` and `OutputPath` (the whole paths
  it already makes, `Whole(Clean(...))`); `MainWindow`'s three handlers pass them;
  `SaveDialog(dest, output)` sets `InitialDirectory` and `FileName`. Summaries updated;
  `window.md` says what each dialog proposes.

  *Note (2026-11-25, during the work): a new file's path whose folder does not exist starts the
  dialog beside the destination with the name typed, a case the plan did not name; R-051 and
  the test say it.*
- CHANGELOG `Fixed`: the dialogs start in the folder the boxes name.

## Commits 4 to 10: the cleanups, no new test

- 18: `NewestLog` private (`R040_AReadOnlyNewestLogFileSendsTheLogToTheFallback` still green).
- 19: `RunClock`'s summary: the exception goes on to `WcsCopy.Run`'s caller, which neither
  application catches; the process's hooks write it (`logging.md`, "Reading a log").
- 20: the general check above; shown able to fail with a `LogManager.Flush()` put in a test file
  for one run, taken out.
- 21: the test reads a card whose keyword is digits (`2880`), which the whole-card parse would read
  as 2880, and its comment says the reader looks for any `=`; shown red with the `eq < 0` branch
  taken out for one run.
- 22: `logging.md`'s crash paragraph says it is the console's, the window's crash not yet run.
- 23: one `#pragma` block for the three bound members.
- 25: `File.Exists(a)` alone; shown: `AppTests` green, and red with `!File.Exists(a)` taken out.
- 26: `AboutWindow`'s summary names the third-party card.

## The last commit: the list, the ADR, the plan

- Status lines for the twelve (22 naming d1178b79 for its first half, 23 9dc2a351), each with what
  was done, measured or shown, and the ADR.
- ADR 0048, accepted 2026-11-25: the five answers and the alternatives put to the owner.
- This plan in `docs/plans/`, its Outcome added at the end.

## Verification

- The gate `powershell -NoProfile -ExecutionPolicy Bypass -File <worktree>\WCS_Copy\scripts\verify.ps1`
  green before each commit (the commit hooks run it); after a mutation, the fixture copies in
  `tests/CopyWcs.Tests/bin/.../testdata/fixtures` checked against the repository.
- The probe `lf_probe.py` run again on the new Release console: no split line, only exception text
  under a line.
- Review of the whole branch by a subagent, findings applied; then a second subagent reviews only
  the commits that applied them; then the merge is asked of the owner, merged only at their word
  with `git -C E:/Photografie/Code merge --no-ff --no-edit claude/Fix-CopyWcs-Cleanup-entries-15-to-26`,
  then `git worktree remove` and `git branch -d`. Never pushed.
- Memory: `copywcs-whole-code-review-task.md` appended, the CopyWcs line of
  `copywcs-task-notes.md` updated (the list finished).

## Outcome

Done on 2026-11-25 on `claude/Fix-CopyWcs-Cleanup-entries-15-to-26`, eleven commits and the one that
closes the list:

| Commit | Entry |
| --- | --- |
| b85dd69c | 15: `LogText.Text`, every logged path and given text through it; R-041, R-042, R-046 |
| bd256bfc | 16 and 17: a card's backslash `\x5C`; a key's value after the card's first `=`; R-042 |
| e390d76f | 24: the dialogs start at the view-model's whole paths, the new file's with its name; R-051 |
| 67f6c0d8 | 18: `NewestLog` private |
| 77f2191b | 19: `RunClock`'s summary |
| dfb75fd8 | 20: the general check of the log manager's members |
| 5a619e75 | 21: the digit keyword |
| 60a2b22c | 22: the crash paragraph is the console's |
| 23fff945 | 23: one CA1822 block |
| acd277d1 | 25: `File.Exists` alone |
| a1a1a750 | 26: `AboutWindow`'s summary |

Each new test was seen red before its fix: the three line-break tests, the backslash test, three of
the four read-line cases (the one with no `=` was green before, the behaviour kept), and
`R051_EachDialogStartsWhereItsBoxPoints` (every dialog proposed nothing for quoted paths). The
mutations, each taken out after its run: `ValueText` without its `eq < 0` branch (red in the
digit-keyword test alone), a `Shutdown` named in `VersionTests.cs` and a `Flush` in
`LogCapture.cs` (the configurer check red), `App.Parse` without its file check (R034 red). The gate
ends at 440 core tests and 109 window tests.

The probe `lf_probe.py`, run again on the Release console built after the cleanups: no line split
in the five cases; the paths read `out\x0Ax.fit`, the console's refusals `--dry\x0Arun` and
`'r\x0Ao'`.

Two things met on the way:

- The gate of the first try at bd256bfc failed once in `R035_AboutOpensFromItsButtonOnly`, a window
  test the commit did not touch; it passed in the 13 runs that followed (3 alone, 4 of the window
  project, 6 in whole runs of the solution) and in every gate after. Its message was not caught;
  it is reported to the owner, not fixed here.
- A mutation put back with `mv` keeps the original file's old time, so the incremental build kept
  the mutated assembly and the next gate was red in the mutated case (5a619e75's first try). The
  file was touched and rebuilt; later mutations were put back with `cp` and `touch`.

The reviews:

- **Review of the whole branch** (a subagent, 2026-11-25): nothing of severity 1 to 3; ten of
  severity 4, applied in the commit after 285290d2: ADR 0048's dialog bullet without the missing
  folder; `R051_EachDialogStartsWhereItsBoxPoints` with the source and the destination in one
  folder, so swapped paths would pass (the source now in a folder of its own); the read-line
  theory's case with no `=`, where `GetInt` reads -1, under a name that says "as the reader takes
  it" (now `R042_AReadLineWritesACardWithNoEqualsSignAsItsTextFromColumn9`, and `Value`'s summary
  says the reader takes such a card for one with no value); the option and `--lang` test named R043
  for a rule of R-042 and R-046 (now `R042_`); a window path said to name a file that exists, where
  the Save dialog's pick need not; the configurer check's summary claiming more than it reads;
  U+2028 and U+2029, not control characters, left as they are, now said in `logging.md`; "the log
  itself stays ASCII", true of a card's text only, in R-042, `logging.md` and two summaries; the
  console's comment "the line as the user saw it"; five wrapped comment blocks over 100 columns; and
  the plan's untranslated request, which a note under Context marks.
- **Review of c999a8da alone** (a subagent, 2026-11-25): the ten fixes true; seven slips of severity
  4, applied in the next commit: the Cleanup 17 Status line still gave the case with no `=` to the
  theory; `logging.md` put that case under "where the reader takes it"; the console's comment at 103
  columns; the renamed `R042_AnOptionOrALangValueHoldingALineBreakSplitsNoLine` still under the
  R-043 banner of `LoggingTests` (moved into R-042's section); `ReadWithNaxis1`'s parameter read as
  if the caller padded the card; "cannot hold a line break" where Windows forbids CR and LF but not
  U+2028 (now "a CR or an LF"); the note under Context set between a sentence and its table (moved
  below the table).
