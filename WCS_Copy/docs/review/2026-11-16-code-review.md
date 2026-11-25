# Code review of the whole project, 2026-11-16

The list of what the review found, to be fixed one entry at a time in the order of the summary
table. The decision to hold it, the severity scale and how an entry is closed are ADR 0017.

## How it was done

The code was written by an earlier model and had almost no review. On 2026-11-16 it measured,
blank lines included, 4,447 lines (`src/CopyWcs.Core/` 2,271, `src/CopyWcs.Cli/` 382,
`src/CopyWcs.Wpf/` 1,794) and 6,077 of tests. It was split into four areas. Each area was read
whole by a reviewer with a clean context (a subagent on the session's model), which first read
`CLAUDE.md`, the area's design note and its requirements, so that what is deliberate was not
reported, and read the area's tests for one question: can this test fail, and does it check
what its name says. A reviewer changed nothing in the repository and built nothing there. Every
finding it returned was then checked by the session that wrote this list: the cited lines were
opened and the case followed through the callers. The seams (what `WcsCopy.Run` returns against
how the console and the window use it, the paths, the write) were read by the session itself,
before the reports came in.

| # | Area | Reported | In this list as |
|---|------|---------:|-----------------|
| 1 | The FITS header engine (`FitsHeader`, `AsciiText`, `WcsMetadataKeys`) | 11 | CR-003, 004, 005, 007, 014, 018 to 022, 028 |
| 2 | The run, the console, the language (`WcsCopy`, `Language/`, `CopyWcsCli`, `Options`) | 10 | CR-001, 003, 004, 011, 013 to 015, 023, 026, 029 |
| 3 | The window (`src/CopyWcs.Wpf/`) | 10 | CR-001, 002, 006 to 010, 012, 017, 025, 027, 030; CP-1 to CP-3 |
| 4 | The diagnostic log (`Logging/`, `Program.cs`, the log calls) | 4 | CR-002, 021, 024, 031 |
| - | Seams, read by the session | 5 | CR-001, 007, 011, 016, 018 |

40 findings were reported and none was rejected at the check. The same defect seen from two or
three areas became one entry, which gives the 31 entries below, three more for the pieces
copied from the sibling projects, and a cleanup section. Each of the five seam findings was
found by a reviewer too.

**Shown, not only read.** The project is small and its tests run in seconds, so the cases a
test can build were run: one throw-away test class of 14 tests, built with `FitsTestData`, kept
outside the repository, copied into `tests/CopyWcs.Tests/` for one run on 2026-11-16 and removed
after. An entry marked *shown* quotes that run's output. No test of that class stays in the
repository; a fix writes its own (the kit's rule "Test before fix").

The reviewers also worked outside the repository, read-only on it. Area 1 ran Python scripts on
the two fixtures (the FITS checksum before and after a replicated copy; how astropy 8.0.1 reads
a cut `CONTINUE`; the `AsciiText` table against Python's NFD, no difference) and a small .NET
console (the reader's loop on a 300 MiB stream, `File.Move` over a file). Area 2 ran one F#
script on file sharing and path spellings. Area 3 measured label widths with WPF's
`FormattedText`. Area 4 read NLog's `FileTarget` source on GitHub and ran a console against
NLog 6.2.2 with the log's settings retyped. Their figures are quoted as theirs.

Out of scope: `scripts/` and `.claude/` (the kit's), `prototype/copy_wcs.py` (frozen, ADR 0001;
read only to see what the port lost), `Icon/make_icon.py`, and how strong the tests are line by
line (`/mutate` measures that). The Help button and F1, in work in another task on 2026-11-16
and not on `main`, were not read: that task has its own review.

Line numbers are those of commit `181f21e3`. A task finds its lines again by the names the
entry gives; the window's lines move when the Help task is merged.

## How to read an entry

- **Severity.** 1 = a file written wrong or lost (a wrong, missing or stale card, a damaged or
  truncated file, a file of the owner's overwritten), or an outcome said wrongly. 2 = a crash,
  a hang, a frozen window. 3 = a wrong text or a wrong display, a misleading refusal. 4 =
  robustness and cleanliness, a weak test.
- **Reach.** Who meets it: *common* (an ordinary run), *some files* (another program's FITS
  than Siril's, another shape of header), *some setups* (a slow disk, a small screen, a second
  monitor), *slip* (a mistyped argument or a wrong click), *rare*, *crafted* (a broken or
  hostile file).
- **Evidence.** *shown*: the case was run on 2026-11-16 and the entry quotes the output.
  *confirmed*: the lines were read and the case follows from them. *to measure*: the code was
  read, but the case rests on something only a run of the window, a screenshot or another
  program can show; the task starts by showing it. *owner*: the code does what is described
  and follows a requirement, a note or a test that pins it; whether that is a defect is the
  owner's call.
- **Status.** `open`, then `fixed <commit>` or `rejected: <reason>`, set by the task that
  closes the entry.

The table is ordered by severity; within severity 1, a file lost or truncated comes before a
wrong card, and an unproven case last; within the others, by reach.

An entry gives the direction of a fix, never the fix. A task takes one entry (or the group one
entry names), starts from the requirement and a failing test (the kit's rules "Requirements
first" and "Test before fix"). A text an entry would change is shown to the owner first,
original and proposal side by side.

## Summary

| ID | Sev | Reach | Evidence | Title | Status |
|----|----:|-------|----------|-------|--------|
| CR-001 | 1 | slip | shown | A new-file path that names the source overwrites the solved source, and the run says `Copied` | fixed d1178b79 |
| CR-002 | 1 | slip | confirmed | Closing the window during a copy cuts the write: a truncated new file, and a log that says `exit 0` | fixed c403bfc5 |
| CR-003 | 1 | rare | confirmed | A write to a new file that fails midway leaves a truncated file, and has already destroyed the one that was there | fixed f7d27425 |
| CR-004 | 1 | some files | shown | A destination that holds `CHECKSUM` is written with the checksum left stale | fixed 9453c365 |
| CR-005 | 1 | some files | shown | A long string value loses its `CONTINUE` cards, or keeps the destination's old ones | fixed 2ed7ac1b |
| CR-006 | 1 | rare | to measure | The window's relative paths follow the process's working folder | fixed 9dc2a351 |
| CR-007 | 2 | slip | shown | A large file that is not FITS is read whole before it is refused | fixed 6c2b5d23 |
| CR-008 | 2 | some setups | to measure | The window reads the file facts on its own thread at every keystroke | fixed d346b52d |
| CR-009 | 3 | common | confirmed | The outcome card stays as it was while the boxes change and during the next run | fixed bda57b2e |
| CR-010 | 3 | common | owner | A file's existence and facts are read only when the box's text changes | fixed 277cc6bd |
| CR-011 | 3 | some files | shown | A header without `NAXIS1` is reported as the size -1, with the advice to force | fixed 3d98e508 |
| CR-012 | 3 | some setups | to measure | The window may open taller than a small screen, and the cards may get no height | fixed 1b2f3fe1 |
| CR-013 | 3 | slip | shown | The same file as source and destination is accepted and reported as a copy | fixed d1178b79 |
| CR-014 | 3 | slip | shown | A new-file path that names the destination in another spelling ends in "used by another process" | fixed d1178b79 |
| CR-015 | 3 | slip | owner | `-o` takes a following flag as its file name: `-o --dry-run` writes a file | fixed bae90794 |
| CR-016 | 3 | slip | owner | A read-only destination is refused only after its whole copy is written, and the copy is left | fixed f7d27425 |
| CR-017 | 3 | rare | confirmed | The window draws the warnings under the refusal; R-033 says above | fixed c171e264 |
| CR-018 | 4 | rare | confirmed | The in-place replace is a plain move: creation time, attributes and links are lost, an existing `.tmp` is overwritten | fixed 04143b47 |
| CR-019 | 4 | some files | shown | `WCSAXES` can be written after the WCS cards it must precede | fixed ff02a559 |
| CR-020 | 4 | some files | owner | The SIP keys `A_DMAX` and `B_DMAX` are in neither list | fixed 6a7e9529 |
| CR-021 | 4 | crafted | shown | A keyword ending in a line feed passes for a SIP coefficient and splits a log line | fixed 8b67f05d |
| CR-022 | 4 | rare | shown | Control characters reach the HISTORY card | fixed fc24bc0d |
| CR-023 | 4 | common | shown | The usage block is written with LF line ends inside CRLF output | fixed f965fa3d |
| CR-024 | 4 | rare | confirmed | At `COPYWCS_LOG=warn` or higher the process's first and last lines are not written | fixed 1bc0d3a9 |
| CR-025 | 4 | slip | confirmed | `Copy` is enabled with two quote characters as the new file's path | fixed bba9615e |
| CR-026 | 4 | slip | owner | A path that starts with a dash cannot be given; flags are case-sensitive, `--lang` is not | fixed 929b7548 |
| CR-027 | 4 | some setups | to measure | `ApplicationHighDpiMode` does nothing in a WPF project | fixed 8d4e3de4 |
| CR-028 | 4 | - | confirmed | Weak tests of the header engine: the data offset, the padding, `Distinct` | fixed 8e8e8ce5 |
| CR-029 | 4 | - | confirmed | Weak tests of the run and the console | fixed 530e022a |
| CR-030 | 4 | - | confirmed | Weak and missing tests of the window | fixed bfa7e0c3 |
| CR-031 | 4 | - | confirmed | Weak tests of the log | fixed 77d5556d |

6 of severity 1, 2 of severity 2, 9 of severity 3, 14 of severity 4; 4 `to measure`, 5 `owner`.

CR-001, CR-013 and CR-014 are one group: a check of the three paths against each other, by the
file they name and not by their spelling, serves all three. CR-002, CR-003 and CR-016 share the
write through a temporary file.

## Severity 1

### CR-001 A new-file path that names the source overwrites the solved source

- **Where:** `src/CopyWcs.Core/WcsCopy.cs:247-250`; the mechanism is
  `FitsHeader.WriteWithDataFrom`, `src/CopyWcs.Core/FitsHeader.cs:399-409`. Reached from
  `-o` (`src/CopyWcs.Cli/Options.cs:69-77`) and from the window's `Write a new file` box
  (`MainViewModel.Request`, `src/CopyWcs.Wpf/ViewModels/MainViewModel.cs:240-241`;
  `CanCopy`, line 155, compares no paths).
- **What happens:** `inPlace` compares the destination with the target only. A target that is
  the source is "a new file": `File.Create` truncates it (the source's header was read and its
  handle closed at the first step) and the destination's data is written under the new header.
- **The case:** `copywcs solved.fit stack.fit -o solved.fit`, a slip of tab completion; or the
  source's path pasted in the window's third box. Shown: `kind=Copied`, the note `Copied 15
  keys into ...\source.fit.`, `source unchanged=False`, the source's last data byte 7 (the
  destination's) where it was 63. The solved stack's pixels are gone, with no warning. The
  Browse dialog asks before overwriting (`OverwritePrompt`); a typed path and `-o` do not.
- **Should:** a refusal before anything is written, a dry run included: the output is the
  source.
- **Direction:** in the core, where both applications pass; one check of source, destination
  and output by the file each names (see CR-013 and CR-014).
- **Test:** none gives the source as the output.
- **Evidence:** shown.
- **Status:** fixed d1178b79 (a new file that is the source, in any spelling, is refused before anything is written, a dry run too: one check of the three paths by the file each opens (`FileIdentity`), taken with CR-013 and CR-014 at the owner's word of 2026-11-18; R-019, ADR 0018).

### CR-002 Closing the window during a copy cuts the write

- **Where:** `src/CopyWcs.Wpf/App.xaml:26` (`ShutdownMode="OnMainWindowClose"`),
  `MainViewModel.RunAsync` (`MainViewModel.cs:221-235`, the core on a thread-pool thread),
  `src/CopyWcs.Wpf/MainWindow.xaml.cs` (no `Closing` handler), `App.OnExit`
  (`src/CopyWcs.Wpf/App.xaml.cs:113-120`), `LogSetup.Close`
  (`src/CopyWcs.Core/Logging/LogSetup.cs:175-185`).
- **What happens:** the copy runs on a background thread and nothing waits for it or refuses
  the close. Closing the window ends the process and kills the thread inside
  `input.CopyTo(output)`. The log is shut down first with `exit 0`; the run's `wrote` and
  `copy done` lines are never written.
- **The case:** Copy on a large stack (seconds on a hard disk; the only sign of a run is the
  two dimmed buttons), then the window's X. With `Write a new file`, the chosen file is left
  with a header and part of the data, an existing file the user agreed to overwrite included.
  In place, the destination stays whole and a partial `<dest>.tmp` is left. Nothing says so
  anywhere, and the log ends in a way `docs/design/logging.md` ("Reading a log") does not
  describe.
- **Should:** the close waits for the run, or is refused while it is in flight, and the log
  says how the copy ended.
- **Direction:** a `Closing` handler over the view-model's running state; CR-003's temporary
  file makes a killed write harmless as well.
- **Test:** none runs `App`, `OnExit` or a close during a run.
- **Evidence:** confirmed by reading (a thread-pool thread is a background thread; area 4's
  probe showed a line logged after `LogManager.Shutdown` is dropped). Not run; how wide the
  moment is on a real stack is for the task to measure.
- **Status:** fixed c403bfc5 (a close during a Preview or a Copy is held until the run ends, then the window closes by itself, with no new text, the owner's answer of 2026-11-18; the log has the window's two lines around the run's done line; R-050, ADR 0019. Measured that day with the Release console: a copy of the 290 MB Veil stack wrote in 1327 ms cold, 315 ms and 307 ms warm).

### CR-003 A write to a new file that fails midway leaves a truncated file

- **Where:** `FitsHeader.WriteWithDataFrom`, `src/CopyWcs.Core/FitsHeader.cs:399-431`; the
  catch in `WcsCopy.Run`, `src/CopyWcs.Core/WcsCopy.cs:248-258`, removes nothing.
- **What happens:** only the in-place write goes through a temporary file. For a new file,
  `File.Create(target)` truncates whatever is there at once, and nothing deletes the file when
  `CopyTo` throws.
- **The case:** `copywcs solved.fit stack.fit -o E:\out\final_wcs.fit` with less free space
  than the image, or a drive that drops: exit 1 and `Write error: ...`, but `final_wcs.fit`
  exists with a complete new header and part of the data; a good `final_wcs.fit` of an earlier
  run is gone. R-014 says a failed write leaves "no target file"; the README says a refused
  copy writes nothing.
- **Should:** no target file after a failed write, and an existing one untouched.
- **Direction:** the new file written beside its final name and moved at the end, as in place;
  the partial file deleted on failure.
- **Test:** `R014_Run_WriteFailure_IsRefusedWithTheWriteLine` and
  `R016_Run_AWriteError_DropsNothingAndHasNoLine` use a target in a missing folder, where
  `File.Create` fails before any byte. No test fails a write after it began.
- **Evidence:** confirmed by reading (no cleanup exists on any path); a full disk was not run.
- **Status:** fixed f7d27425 (every write, new file and in place, goes to `<name>.copywcs-<8 hex digits>.tmp` beside the target, created only when no file holds that name, renamed over the target at the end and deleted when anything fails; shown before the fix by a byte-range lock on the middle of the destination's data, which left the new file cut short and an existing one changed; R-012, R-014, ADR 0020).

### CR-004 A destination that holds `CHECKSUM` is written with the checksum left stale

- **Where:** `WcsCopy.Run`, `src/CopyWcs.Core/WcsCopy.cs:231-250`;
  `FitsHeader.WriteWithDataFrom`, `FitsHeader.cs:411-414`. No code names `CHECKSUM` or
  `DATASUM`.
- **What happens:** the header is changed and every other card written back verbatim, the
  `CHECKSUM` card included, which no longer matches the header.
- **The case:** the project's own V-002 destination, the SyQon CLI's output
  (`tests/testdata/fixtures/veil-2026-10-06-syqon-cli-1.1.8-denoised.fit`), holds
  `CHECKSUM= '6jF39j936jE36j93'` and `DATASUM = '2647693551'`. Shown, with the copy forced as
  V-002 does: before, the header's sum plus `DATASUM` is `0xFFFFFFFF` (valid); after `Copied 72
  keys` and 4 keys dropped, the card is unchanged and the sum is `0x2452C8C8`. A reader that
  verifies (astropy with `checksum=True`, `fitsverify`, CFITSIO's `fits_verify_chksum`) reports
  the HDU as corrupted. `DATASUM` stays right, the data being untouched.
- **Should:** `CHECKSUM` recomputed, or the card dropped; the checksum convention asks one of
  the two of a program that changes an HDU.
- **Direction:** a behaviour the port lost: area 1 measured that the prototype's write through
  astropy 8.0.1 keeps the checksum valid. Recomputing is 30 lines of arithmetic over the header
  bytes; dropping is one more key in the drop. The choice is the owner's.
- **Test:** none; `R016_ACopyOfTheRealPair_CopiesTheRecordedCountAndLeavesNoDroppedKey` writes
  this very file and does not look at the card.
- **Evidence:** shown. What Siril, ASTAP and PixInsight do with a stale `CHECKSUM` was not
  measured: the task starts there, since it decides how much this matters to the owner's files.
- **Status:** fixed 9453c365 (the destination's `CHECKSUM` is dropped and `DATASUM` kept, nothing said on screen, the owner's answer of 2026-11-18 over recomputing it; measured that day: Siril 1.4.4 reads a stale `CHECKSUM` without a word, astropy warns only when opened with `checksum=True`, ASTAP and PixInsight are not installed; R-018, ADR 0021).

### CR-005 A long string value loses its `CONTINUE` cards

- **Where:** `FitsHeader.SetCard`, `src/CopyWcs.Core/FitsHeader.cs:321-333` (one card);
  `WcsMetadataKeys.SelectKeysToCopy`, `src/CopyWcs.Core/WcsMetadataKeys.cs:65-77` (one key is
  one card); the caller, `WcsCopy.cs:238-241`.
- **What happens:** the first card of a keyword is copied. The `CONTINUE` cards that follow it
  in the source are not, and the ones that follow the replaced card in the destination stay.
- **The case:** a string of more than 68 characters in a copied key (`OBJECT`, `TELESCOP`,
  `INSTRUME`). Shown: (a) the source's long `TELESCOP` arrives as `'xxx...x&'` with no
  `CONTINUE` card, a value cut with a stray `&`; (b) a destination holding a long `TELESCOP`
  and a source with a short one gives `TELESCOP= 'My Scope'` followed by the destination's old
  `CONTINUE  'old tail'`, which astropy reads as the new value with the old tail glued on
  (area 1's reading).
- **Should:** the whole value copied, and the old continuation removed with the card it
  belonged to.
- **Direction:** a card and the `CONTINUE` cards right under it travel as one, in `GetCard`'s
  and `SetCard`'s place, still verbatim (R-010). The prototype copied the whole string through
  astropy.
- **Test:** none.
- **Evidence:** shown. Siril's own headers hold no such string in the two fixtures.
- **Status:** fixed 2ed7ac1b (a card travels with every `CONTINUE` card right under it, in the copy, the replace and the drop; the outcome lists the `CONTINUE` cards and still counts keys; R-009, R-010, ADR 0022).

### CR-006 The window's relative paths follow the process's working folder

- **Where:** `App.Parse`, `src/CopyWcs.Wpf/App.xaml.cs:130-155` (an argument kept "as given");
  `MainViewModel.Clean`, `MainViewModel.cs:274-278` (never makes a path absolute); the
  dialogs, `MainWindow.xaml.cs:115-122` and `163-173` (no `RestoreDirectory`).
- **What happens:** a relative path is resolved against the working folder each time it is
  used: when the facts are read, and again when the copy runs.
- **The case, certain by reading:** `Write a new file` with `out.fit` typed writes into the
  working folder of the process (the launcher's, or a shortcut's "Start in"), and the window
  says `Copied 15 keys into out.fit.` with no folder.
- **The case to measure:** `CopyWcs.Wpf.exe solved.fit stack.fit` started in folder X, as
  R-034 shows; then Browse for the new file in folder Y. If the dialog moves the working folder
  to Y, Copy is refused with `Cannot read the source 'solved.fit'`, or, when Y holds files of
  the same names (another night's folder), copies between Y's files while the facts under the
  boxes are X's.
- **Should:** each path made absolute once, when it is set, and shown whole.
- **Direction:** in `App.Parse` and the setters; the core takes what it is given.
- **Test:** none; `AppTests` and `R034_StartFillsTheBoxesWithTheFilesGiven` use absolute paths.
- **Evidence:** to measure: whether the file dialog of .NET 8 moves the working folder decides
  between severity 1 and 3. The fix is the same either way.
- **Note (2026-11-18):** a worse case, shown by the second review of the branch of CR-001 to
  CR-005 with a scratch console over the core: the working folder moved after the destination's
  header was read and before the write began (at the `read dest.fit` log line) makes the copy
  write the first folder's header, with the source's WCS, over the other folder's `dest.fit`,
  whose own bytes from the first header's data offset become its data; the run says `Copied`.
  The write itself now makes its two paths whole as it begins (ADR 0020), so a folder that moves
  during the write moves nothing; one that moves before it is this entry's. The owner chose to
  leave it to this entry's own task.
- **Status:** fixed 9dc2a351 (each path is made whole once, when it is given: a file of the command line, and a source or a destination typed relative, against the folder the window started in, the command line's files shown whole in their boxes; a new file typed relative against the destination's folder, so a bare name goes beside it, the owner's answer of 2026-11-18; the three file dialogs set `RestoreDirectory`. The run is given whole paths, so the note's case, a working folder moved between the destination's read and the write, is gone too. Measured that day with .NET 8.0.34, the dialogs run on a desktop of their own: the Save dialog never moved the working folder, the Open dialog with `RestoreDirectory` did not; the Open dialog without it, the window's two Browse buttons before the fix, was not measured, since the PC's security software refused the probe's next builds; severity 1 or 3 stays open, the fix being the same; R-051, ADR 0023).

## Severity 2

### CR-007 A large file that is not FITS is read whole before it is refused

- **Where:** `FitsHeader.ReadFrom`, `src/CopyWcs.Core/FitsHeader.cs:137-164`. Reached from
  `WcsCopy.Run` and, on the window's thread, from `MainViewModel.Facts`
  (`MainViewModel.cs:68`, `83`, `210`, `292`).
- **What happens:** the loop ends only at an `END` card or the end of the stream, keeping every
  80 bytes as a string; the `SIMPLE` test comes after the loop.
- **The case:** the TIFF, XISF, SER or video of the same night picked by mistake through "All
  files", pasted, or passed on the command line. Shown on a 200 MB file of random bytes: 4,588
  ms, the process's peak working set from 65 MB to 611 MB, then `Truncated file, or not a valid
  FITS (the END card is missing)` and never `does not begin with SIMPLE`. Area 1 measured 2.41
  times the file's size on the managed heap. A file of several GB ends in
  `OutOfMemoryException`, which neither `WcsCopy.Run`'s filters nor `Facts`'s catch: the
  console crashes, and the window, which reads the facts in a property setter, freezes and
  then dies.
- **Should:** refused at the first card when it is not `SIMPLE`, with that message, without
  reading further.
- **Direction:** the check moved to the first card read; a ceiling on the number of header
  blocks is the owner's call.
- **Test:** `R015_ReadFrom_MissingSimpleAsFirstCard_Throws` builds a block with `END`, so it
  does not reach this path.
- **Evidence:** shown (the time and the memory; the crash at a given size was not run).
- **Status:** fixed 6c2b5d23 (a file whose first card is not `SIMPLE` is refused after its first 2,880 bytes with the reader's "not FITS" message, and a header with no END in its first 1,000 blocks is refused there with the END message, no new text, the owner's answer of 2026-11-18; the owner's 5,200 FITS files under `E:\Photografie` had headers of 1 to 4 blocks that day. Measured on the same 200 MB of random bytes with the Release console: main took 2,153 and 2,241 ms at a peak working set of 585 MB and said truncated, the fix 161 to 299 ms at 26 to 27 MB; R-015, ADR 0024).

### CR-008 The window reads the file facts on its own thread at every keystroke

- **Where:** the `Source` and `Dest` setters, `MainViewModel.cs:60-87`, bound with
  `UpdateSourceTrigger=PropertyChanged` (`src/CopyWcs.Wpf/MainWindow.xaml:91`, `105`);
  `Copy`, line 210.
- **What happens:** every change of a box's text runs `File.Exists` and, for an existing file,
  `FitsHeader.ReadPrimary`, on the window's thread.
- **The case:** a path typed letter by letter on a share, or on a hard disk that has gone to
  sleep: each `File.Exists` waits for the disk, and the window does not answer meanwhile.
  With CR-007 open, a large file that is not FITS freezes it for seconds.
- **Should:** the window stays live while a file is looked at.
- **Direction:** the facts read off the window's thread, the latest text winning; after
  CR-007's fix the read is one block.
- **Test:** `R030_TheFactsUnderEachBoxComeFromTheHeaderAndVanishWhenTheFileCannotBeRead`
  covers a 60-byte file.
- **Evidence:** to measure, on a sleeping disk or a share; the read on the window's thread is
  certain by reading.
- **Status:** fixed d346b52d (a box's file is looked at off the window's thread, its line empty and the commands off until the look of its latest text ends, a look overtaken by a newer text dropped, and a run waits for each box's latest look, so their read lines stay out of the run's lines in the log; since the branch's review, 845cc26c, a run no longer waits for an overtaken look, the owner's answer of 2026-11-18. Measured on 2026-11-18 with `File.Exists` on paths typed letter by letter: one letter of a path to a computer that does not answer took 2,274 ms, the owner's NAS 56 ms at most, the local disks 3.2 ms at most; the disks spin down after 20 minutes and none was caught asleep; R-052, ADR 0025).

## Severity 3

### CR-009 The outcome card stays as it was while the boxes change and during the next run

- **Where:** `MainViewModel.cs:60-135` (no setter touches `_outcome`), `RunAsync`, lines
  221-229 (the outcome is shown only at the end).
- **The case:** (a) Preview on A into B lists A's 15 cards; change the source to C, or untick
  the optical keys: the card still lists A's cards under boxes that name C. (b) A refused copy
  shows `Refused / Different dimensions`; tick the force box and click Copy on a large stack:
  for the seconds of the write the window still shows `Refused`, and nothing says a copy is
  running.
- **Should:** the outcome cleared or dimmed when a path or an option changes and when a run
  starts, and a run in flight said.
- **Test:** none.
- **Evidence:** confirmed.
- **Status:** fixed bda57b2e (the card empties when the value of a box's text, of the in-place or new-file choice or of either option changes, and when a run starts; during the run it shows only `Preview in progress...` or `Copy in progress...` (`Previzualizare in curs...`, `Copiere in curs...`), then the run's outcome, the owner's answer of 2026-11-18 over dimming, the two texts approved with the plan; Help opens the window's section while the card holds no outcome; R-053, R-039, ADR 0026).

### CR-010 A file's existence and facts are read only when the box's text changes

- **Where:** `MainViewModel.cs:65-70`, `80-85` (`if (Set(ref _source, value))`);
  `ObservableObject.Set`, `src/CopyWcs.Wpf/Presentation/Mvvm.cs:45-55`, returns false for an
  equal value.
- **The case:** (a) paste the path of a file Siril has not saved yet, then save it: Preview and
  Copy stay disabled, and picking the same file in Browse changes nothing, the text being
  equal; the user must edit the text. (b) the box names a source that reads `not
  plate-solved`; solve and save it in Siril: the line still says `not plate-solved` while
  Preview already works on the new header.
- **Should:** the file looked at again on a Browse of the same path, when the window is
  activated, and before a run.
- **Test:** none for a file that changes after its path is set.
- **Evidence:** owner: `docs/design/window.md` makes "checked once, when its path is set"
  deliberate, against a check in the getters; these two cases follow from it and are not
  named there.
- **Status:** fixed 277cc6bd (the owner chose the fix on 2026-11-18: a box's file is looked at again when a Browse of it picks a file, the path the box holds included, both when the window comes back to the front, and both after every Preview and Copy, which stands for "before a run": the run reads both files itself, and a look after it keeps the window's read lines out of the run's lines in the log; a look again keeps the line and the commands until it ends, and one asked during a run is left to the run's end, 8191c3c8; a window that has closed starts no look, so the run a close was held for writes no read line after its last one, 845cc26c; R-054, ADR 0027).

### CR-011 A header without `NAXIS1` is reported as the size -1

- **Where:** `WcsCopy.cs:138-153`; `FitsHeader.GetInt` returns -1 (`FitsHeader.cs:237-241`).
- **The case:** a file whose primary HDU has no image (`NAXIS = 0`, the image in an extension,
  as astropy and fpack write it) against a normal one. Shown: `Different dimensions: source
  (-1, -1) vs destination (100, 80). The WCS would be wrong. Use --force if you know what you
  are doing.` Forcing writes the WCS into a header no program reads the image from. Two files
  that both lack the keys pass as equal sizes (`kind=Previewed`); `docs/design/fits-header.md`
  calls that deliberate.
- **Should:** a line that says the file has no `NAXIS1` and `NAXIS2` in its primary header; -1
  is not a size.
- **Test:** none with a missing `NAXIS1`.
- **Evidence:** shown. The new text is the owner's to approve.
- **Status:** fixed 3d98e508 (a file whose primary header has no `NAXIS1` or `NAXIS2` is refused with a line that names it and says its image may be in an extension, the source checked first, a dry run too, and force does not let it through, the owner's answer of 2026-11-18, the line approved with the plan; two such files, which passed as equal sizes and were copied, are refused too; R-060, ADR 0028).

### CR-012 The window may open taller than a small screen

- **Where:** `src/CopyWcs.Wpf/MainWindow.xaml:31-34` (`Height="700"`, `CenterScreen`,
  `MinHeight="620"`), and the outcome card's rows, lines 147-153 (the cards list is the `*`
  row, with no `MinHeight`).
- **The case:** a 1920 x 1080 laptop at 150 % has a work area of about 680 DIP: the window's
  top and bottom would sit some 10 DIP off the screen. At the minimum height, two forced
  warnings and a drop line may leave the cards list no height.
- **Should:** the window capped to its screen, as AstroDarkroom's (its CR-005), and the list a
  minimum height or the card a scroll.
- **Evidence:** to measure, by a screenshot at 150 % and one at the minimum height.
- **Status:** fixed 1b2f3fe1 (the window fits into the work area of its screen when it opens, its height and minimum capped at the area's and its top kept inside it, AstroDarkroom's `ScreenArea` and `WindowFit.Top` copied; the minimum height is 680, the owner's answer of 2026-11-18. Measured that day by a render of the window shown off the screen: at 720 x 620 a forced copy with two warnings, the drop line and the two closing lines left the cards list 29 px, one card, in both languages; at 680 it has 89 px, four cards (three at 675). The 150 % laptop was not measured, this PC's screens being 1080p at 100 %; the fit is tested with a given work area; R-055, ADR 0029. The review of the branch found the fit set the height before the minimum, which left a shown window 680 high on a work area of 600: the minimum goes first since 7cb286c1).

### CR-013 The same file as source and destination is accepted

- **Where:** `WcsCopy.cs:105-135` (no comparison of the two paths).
- **The case:** `copywcs stack.fit stack.fit`, or the same file in both boxes. Shown:
  `kind=Copied`, `Copied 15 keys into ...\stack.fit.`, and the file gains `HISTORY WCS copied
  from stack.fit`, a card that says it was copied from itself; each further run adds another.
- **Should:** a refusal: the source and the destination are the same file.
- **Test:** none.
- **Evidence:** shown. One check with CR-001 and CR-014.
- **Status:** fixed d1178b79 (with CR-001: the same file as source and destination, in any spelling, is refused, a dry run too; R-019, ADR 0018).

### CR-014 A new-file path that names the destination in another spelling

- **Where:** `FitsHeader.cs:399` (`Path.GetFullPath(dataSource) == Path.GetFullPath(target)`,
  ordinal, on a file system that ignores case).
- **The case:** the destination is `Stack.fit`; `copywcs solved.fit Stack.fit -o stack.fit`.
  Shown: `Write error: The process cannot access the file '...\stack.fit' because it is being
  used by another process.`, the destination unchanged. No other process exists: the tool
  holds the file itself. The same miss follows for a `\\?\` prefix (area 2's probe), an 8.3
  name, a `subst` drive, a junction or a link (not run).
- **Should:** taken as the in-place write it is, or refused in words that say so.
- **Note:** the destination survives only because the input is opened before the output and
  shares for reading alone. Swap those two lines and this case empties the destination. Worth
  a test that pins it.
- **Test:** none; the in-place test passes the identical string twice.
- **Evidence:** shown.
- **Status:** fixed d1178b79 (with CR-001: a new file that is the destination is refused in every spelling, the destination's own included, rather than taken as the in-place write; the destination keeps every byte; R-019, ADR 0018).

### CR-015 `-o` takes a following flag as its file name

- **Where:** `Options.Parse`, `src/CopyWcs.Cli/Options.cs:69-77`.
- **The case:** `copywcs solved.fit stack.fit -o --dry-run`, the file name forgotten. Shown:
  `Output=--dry-run DryRun=False`: no dry run, a real copy into a file named `--dry-run` in
  the working folder. With `-o --force` the force is not applied.
- **Should:** R-002's `--output needs a file name.` with exit 2; a name that really starts
  with a dash can be written `.\-x.fit`.
- **Test:** `OptionsTests.Parse_OutputValueLooksLikeAFlag_ConsumedVerbatimAsFilename` pins the
  present behaviour, with the comment "Existing behaviour".
- **Evidence:** owner: a test pins it and no requirement asks for it; changing it changes that
  test (the kit's rule "No test edited to pass").
- **Status:** fixed bae90794 (a value after `-o` that starts with a dash is R-002's usage error, `--output needs a file name.` and exit 2, any such value and not only the tool's flags, a name that starts with one being written `.\-x.fit`; the owner chose it on 2026-11-18 and had the pinning test replaced by `R002_Parse_OutputFollowedByADash_Throws`; ADR 0030).

### CR-016 A read-only destination is refused only after its whole copy is written

- **Where:** `FitsHeader.cs:399-436`; the catch in `WcsCopy.cs:252-258`.
- **The case:** a destination with the read-only attribute, in place. Shown: `Write error:
  Access to the path is denied.`, and the folder holds `dest.fit` and a `dest.fit.tmp` of the
  same size. On a real stack that is hundreds of MB written first and left behind, and the
  line does not say a file was left.
- **Should:** refused before the data is copied, or the temporary file removed, or the line
  names it.
- **Test:** none with a destination that cannot be replaced.
- **Evidence:** owner: `docs/design/fits-header.md` says "the `.tmp` is left behind" on a
  failure before the move; whether to keep that is the owner's call. Shown.
- **Status:** fixed f7d27425 (with CR-003: a failed write's temporary file is deleted in place too, the owner's answer of 2026-11-18; the destination keeps every byte and nothing is left beside it; R-014, ADR 0020).

### CR-017 The window draws the warnings under the refusal

- **Where:** `src/CopyWcs.Wpf/MainWindow.xaml:156-168` (the refusal in `Grid.Row="0"`, the
  warnings in `Grid.Row="1"`).
- **The case:** a source without `CTYPE1`, the optical keys off: the core gives the warning
  `the source does not look plate-solved` and then the refusal `No relevant key found`. The
  window shows the red block first and the amber line under it; R-033 says "the warnings
  raised before it above it", and the console prints them in that order. A forced copy that
  ends in a write error does the same.
- **Should:** the requirement and the window agree; `docs/design/window.md:30-34` lists the
  blocks in the code's order, so the note and the requirement disagree too.
- **Test:** none checks the order.
- **Evidence:** confirmed.
- **Status:** fixed c171e264 (the window draws the warnings above the refusal, as R-033 says and the console prints them; `window.md` lists the blocks in that order).

## Severity 4

### CR-018 The in-place replace is a plain move

- **Where:** `FitsHeader.cs:400`, `433-436` (`target + ".tmp"`, `File.Move(temp, target,
  overwrite: true)`).
- **The case:** shown: a file the owner already has named `dest.fit.tmp` is overwritten and
  moved away without a word (`tmp exists=False`). Area 1 measured that a destination created
  in 2020 and marked Hidden comes out with the run's creation time and `Archive` alone. By
  reading, not run: the file's permissions become the folder's, a destination that is a
  symbolic link is replaced by a regular file while the linked file stays as it was, two runs
  on one destination (the window and the console) write the same temporary file, and nothing
  is flushed before the move.
- **Direction:** `File.Replace` keeps the times, the attributes and the permissions; a
  temporary name that cannot collide.
- **Evidence:** confirmed; the links are for the task to run.
- **Note (2026-11-18):** still open, but its temporary file changed with CR-003's fix (f7d27425, ADR 0020): it is `<name>.copywcs-<8 hex digits>.tmp`, created only when no file holds that name, so a `dest.fit.tmp` of the owner's is left alone and two runs on one destination no longer share a file. The rest stands: the replaced file's times, attributes and permissions, a destination that is a link, no flush before the rename. With the same fix a new file (`-o`) that replaces an existing one goes the same way, a rename over it, so all of these reach it too, with two more for both writes: the replace needs room for both files, and a folder where the user may change the file but not create one refuses it (the review of the branch, 2026-11-18; ADR 0020).
- **Status:** fixed 04143b47 (an existing target, in place or a file given to `-o`, is replaced by Windows' replace, `File.Replace` with `ignoreMetadataErrors`, and the copy is flushed to the disk first, the owner's answer of 2026-11-18. Measured that day: a target created in 2020 and Hidden keeps both, where a move gave it the day's date and `Archive` alone; an extra `Everyone:(R)` permission is kept; a read-only target is refused with the same line as before; a hard link is broken, as by the move; a symbolic link could not be made on this account and was not measured; the flush makes the 290 MB Veil stack's write on the hard disk 2.7 to 3.2 s, about 0.4 s before. The two limits of the note above stay; R-012, ADR 0031. The review of the branch read in Windows' documentation that a replace can fail halfway, the old file gone or renamed, and the write then deleted its new file too: since 7cb286c1 the replace names a backup beside the target, put back when it fails halfway and named in the line when even that fails, the owner's answer of 2026-11-18; and `-o` naming a folder says access is denied again, as before the replace. The second review, of 7cb286c1, found the line after a put-back still carried Windows' words that the file "has been renamed using the backup name": since 01f74f2d it adds `The file was put back as it was.`, the owner's answer of 2026-11-18).

### CR-019 `WCSAXES` can be written after the WCS cards it must precede

- **Where:** `FitsHeader.SetCard` (replace where it is, else append).
- **The case:** a source that holds `WCSAXES` (astrometry.net writes it; Siril does not) into
  a destination that has `CTYPE1` and the rest but no `WCSAXES`. Shown: `CTYPE1` at index 6,
  `WCSAXES` at 14 of 23. The FITS standard (4.0, section 8.2) says `WCSAXES`, if present, must
  precede all other WCS keywords. The prototype wrote the same order.
- **Evidence:** shown. Whether a reader minds was not measured; if one does, this is a
  severity 1.
- **Status:** fixed ff02a559 (a copied `WCSAXES` is moved right above the first card of the target's plate solve, a WCS key of R-007 or a SIP coefficient, when one stands above it, a destination's own `WCSAXES` the copy replaced too; otherwise no card moves. Measured on 2026-11-19: astropy 8.0.1 reads `WCSAXES` the same before or after the other WCS cards (`NAXIS = 2` with `WCSAXES = 3` gives 3 axes in both places, `NAXIS = 3` with `WCSAXES = 4` gives 4), so no reader measured minds and the entry stays severity 4; Siril was not measured; none of the owner's 5,206 FITS files under `E:\Photografie` holds `WCSAXES`; the review of the branch found that the standard's Table 22 counts the date cards (`DATE`, `DATE-OBS`, `MJD-OBS`), `PVi_m` and `WCSNAME` among the WCS keywords too, which the move does not look at, so in a Siril header `WCSAXES` stands under `DATE-OBS`: the owner chose on 2026-11-19 to keep the code and say so, and the SyQon CLI's alphabetical header, whose plate solve begins with `AP_0_0`, joined the tests, e05a556b; its second review added the real Siril header, a plate solve beginning with `CDELT1` and a source with `WCSAXES` but no `CTYPE1` to the tests, and said that `DATE-OBS` is an optical key the copy sets where it stands, 132f404f; R-061, ADR 0032).

### CR-020 The SIP keys `A_DMAX` and `B_DMAX` are in neither list

- **Where:** `WcsMetadataKeys.cs:30-40`, `54-55`.
- **The case:** a destination whose old solve wrote them keeps them beside the source's SIP
  coefficients, and a source that has them does not pass them on.
- **Evidence:** owner: R-016 and ADR 0011 leave "a plate-solve card outside both lists" alone
  on purpose, naming `RADECSYS` and `PVi_m`; these two belong to the convention the lists
  cover. Neither fixture holds them.
- **Status:** fixed 6a7e9529 (`A_DMAX` and `B_DMAX` join the WCS list, 32 keys: copied when the source has them, dropped from the destination when a plate-solved source lacks them, as the orders are, the owner's answer of 2026-11-19; none of the owner's 5,206 FITS files under `E:\Photografie` holds either, 257 of them a SIP solve; R-007, R-016, ADR 0033).

### CR-021 A keyword ending in a line feed passes for a SIP coefficient

- **Where:** `WcsMetadataKeys.cs:54-55` (`^(A|B|AP|BP)_\d+_\d+$`: in .NET `$` also matches
  before a final `\n`), against `FitsHeader.KeywordOf` (`FitsHeader.cs:201-202`), which keeps
  control characters in a keyword so that no such card passes for another (R-010). The key
  then goes raw into the log's `card` and `drop` lines (`WcsCopy.cs:353`, `363`) and into the
  drop line on stdout.
- **The case:** a card whose keyword field is `A_1_2` and the byte 0x0A. Shown: `keys with a
  line feed selected=1`. The Debug line is written as two physical lines, the second without
  time or level (area 4's probe), where R-042 says a control character is logged as `\xNN`.
- **Direction:** `\z` and `[0-9]` in the pattern.
- **Evidence:** shown.
- **Status:** fixed 8b67f05d (the pattern is `^(A|B|AP|BP)_[0-9]+_[0-9]+\z`: a keyword with a line feed after its digits is no SIP coefficient, so it is neither copied nor dropped, and no `card` or `drop` line of the log, nor the drop line on screen, names it raw; `[0-9]` changes nothing a Latin-1 card can hold and says what the pattern means; none of the owner's 5,206 FITS files holds a keyword with a control character; R-007).

### CR-022 Control characters reach the HISTORY card

- **Where:** `AsciiText.Of`, `src/CopyWcs.Core/AsciiText.cs:115-126` (everything below 0x80 is
  kept); `FitsHeader.AddHistory`, `FitsHeader.cs:364-373`.
- **The case:** a source file named with the character 0x7F, which Windows allows. Shown, for
  `a<tab>b<0x7F>c`: the card's bytes are `... 61 09 62 7F 63`. A FITS header may hold 0x20 to
  0x7E only, and R-011 and ADR 0010 mean the one card the tool composes to be a standard one.
- **Evidence:** shown.
- **Status:** fixed fc24bc0d (a control character, below 0x20 or 0x7F, is one `?` in the HISTORY card, as a character with no ASCII form, the owner's answer of 2026-11-19, the card shown before and after; a source file named `Veil` + 0x7F + `1.fit`, which Windows allowed, gives `HISTORY WCS copied from Veil?1.fit`; R-011, ADR 0034).

### CR-023 The usage block is written with LF line ends

- **Where:** `Options.PrintUsage`, `Options.cs:123-135`, `142-154`: one raw string literal,
  which keeps the source file's line ends, and the repository forces LF.
- **The case:** `copywcs --help > help.txt` on Windows. Shown: 9 lines end in CRLF (the
  banner, the copyright, the warranty) and 10 in a bare LF (the usage).
- **Direction:** the usage written line by line, as the warranty is.
- **Test:** none can see it; the tests' `Lines()` normalise the line ends first.
- **Evidence:** shown.
- **Status:** fixed f965fa3d (each language's usage is written with its line ends replaced by the writer's own, and a test writes into a CR LF writer; the branch's Release console's `--help` redirected to a file gives 19 lines, each ending in CR LF, in both languages; R-003).

### CR-024 At `COPYWCS_LOG=warn` the process's first and last lines are not written

- **Where:** `LogSetup.cs:142`, `183` (both at Info), `243` (one rule from the minimum level).
- **The case:** `COPYWCS_LOG=warn` and a refused copy: the log holds a lone `WARN` line, with
  no version, no arguments, no folder and no `exit` line, though R-041 says each process
  begins and ends with them. `RunClock`'s `ended without an outcome` is at Info too
  (`RunClock.cs:100`).
- **Should:** the two lines written at every level but `off`, or R-041 and the README say
  they are Info lines.
- **Evidence:** confirmed.
- **Status:** fixed 1bc0d3a9 (the first and last lines are written at every level but `off`, through a second rule above Info, Info alone on the `Process` logger, so no other Info line comes back, and at Info and below the one rule keeps taking them; `copy ended without an outcome` is written at Warn, the run having broken off; the owner's answer of 2026-11-23, the recommended option. Shown red before the fix through the applications' configuration at `warn`, `error` and `fatal`; with the branch's Release console on 2026-11-23, a copy refused for different dimensions at `COPYWCS_LOG=warn` left three lines, the first line, the Warn line and `exit 1 after 0.3 s`; R-041, R-042, R-044, ADR 0035).

### CR-025 `Copy` is enabled with two quote characters as the new file's path

- **Where:** `MainViewModel.cs:155` tests the raw text, line 241 sends the cleaned one.
- **The case:** `""` in the third box: Copy is enabled, and the run is refused with a write
  error from an empty path. Nothing is written.
- **Evidence:** confirmed.
- **Status:** fixed bba9615e (`CanCopy` tests the new file's path as the run takes it, without its whitespace and its pair of quotes, so `""` and `"  "` leave Copy off; the console's `-o ""`, which cmd passes as an empty argument and which ended in the same write error with exit 1, and any blank value after `-o`, are R-002's usage error `--output needs a file name.` with exit 2, the owner's answer of 2026-11-23 to take the console too; run by hand from cmd that day with the branch's Release console: exit 2 and that line; R-002, R-030, ADR 0036).

### CR-026 A path that starts with a dash cannot be given

- **Where:** `Options.cs:63-94`.
- **The case:** `copywcs -stack.fit out.fit` gives `Unknown option: -stack.fit`; there is no
  `--` to end the options. `--DRY-RUN` and `--output=x.fit` are unknown, while `--LANG RO` and
  `--lang=ro` are accepted. All fail safely with exit 2.
- **Evidence:** owner.
- **Status:** fixed 929b7548 (the owner chose on 2026-11-23, the recommended option, to keep the parse and write it down: the options are written exactly as the usage shows them, in small letters and with a space before a value, any other argument that starts with a dash is an unknown option, a path included, and such a file is given as `.\-stack.fit`, as ADR 0030 said for `-o`; `--lang` alone keeps any case and the `=` form, which AstroDarkroom's launcher passes (`--lang=ro`). No code changed; tests pin the four cases, and from cmd that day `-solved.fit` gave exit 2 with `Unknown option: -solved.fit` and `.\-solved.fit` was previewed; R-002, README, ADR 0037).

### CR-027 `ApplicationHighDpiMode` does nothing in a WPF project

- **Where:** `src/CopyWcs.Wpf/CopyWcs.Wpf.csproj:16`; there is no `app.manifest`.
- **The case:** the property is read by the Windows Forms targets alone (area 3 searched the
  installed SDK), so the window is not per-monitor aware as the line suggests: dragged to a
  second monitor with another scale, Windows stretches it as a picture.
- **Evidence:** to measure, on two monitors of different scale.
- **Status:** fixed 8d4e3de4 (measured on 2026-11-23: SDK 9.0.321 reads the property only in `System.Windows.Forms.Analyzers.props`, under `UseWindowsForms`; the window built in Release with `--no-incremental`, with the line and without it, gave the same 12 files, byte for byte by SHA-256; the built `CopyWcs.Wpf.exe`, started minimised and asked by `GetProcessDpiAwareness`, is system DPI aware (1). The line goes and `window.md` says the window is system DPI aware, as its siblings, the owner's answer of that day, the recommended option; per-monitor awareness is left to the whole suite. The second monitor of another scale was not measured, the PC's three screens being all at 100 %; ADR 0038).

### CR-028 Weak tests of the header engine

- **The data offset.** No test reads a destination whose header spans more than one block and
  has data after it: every test file with data has a one-block header, and the two real
  fixtures hold no data. By area 1's reading, `h._dataOffset = consumed` (`FitsHeader.cs:166`)
  replaced by the constant 2880 passes the whole suite, while every real file (3 and 4 header
  blocks in the fixtures) would be written with the tail of its old header in front of its
  data. This is the line the tool's safety rests on; no mutation was run.
- **The padding.** R-013 says spaces between `END` and the data; the tests read the file back
  through the same reader, which ignores what follows `END`. A writer that fills with zeros
  passes.
- **The length.** `R012_WriteWithDataFrom_InPlaceOverwrite_NoLeftoverTempFileAndDataPreserved`
  (`FitsHeaderTests.cs:409-428`) compares the last bytes with the data and not the length.
- **`Distinct`.** `R007_SelectKeysToCopy_ResultHasNoDuplicates`
  (`WcsMetadataKeysTests.cs:108-118`) cannot fail: the lists and the pattern never overlap,
  and a SIP keyword twice in the source is in no test.
- **Evidence:** confirmed by reading.
- **Status:** fixed 8e8e8ce5 (tests only: a file whose header spans two blocks is written with its data right after the new header and its length exactly the header and the data, `FitsHeaderTests.R013_WriteWithDataFrom_AHeaderOfTwoBlocks_IsFollowedByItsDataAlone`, and an in-place copy into a destination of three header blocks keeps its data whole, `WcsCopyTests.R013_Run_InPlaceIntoAHeaderOfThreeBlocks_KeepsTheDataWholeAfterTheNewHeader`; `END` and the rest of its block are read as bytes and must be spaces, `R013_WriteWithDataFrom_EndAndTheRestOfItsBlockAreSpaces`; the in-place test also checks the length; `R007_SelectKeysToCopy_ResultHasNoDuplicates` holds a SIP coefficient twice, so it can fail. Shown with mutations on 2026-11-23, each run against the whole core suite and taken out: the data offset fixed at 2880 passed the whole suite before (393 and 100 tests), and after it is red in the two new data tests alone; a fill of zeros is red in the padding test alone; data copied from the file's start is red in seven, the in-place test now among them; `Distinct` removed is red in the duplicates test alone; `END` padded otherwise was already red in 37).

### CR-029 Weak tests of the run and the console

- R-005 says `NAXIS1` or `NAXIS2`; every mismatch test differs in `NAXIS1`. A run that
  compared `NAXIS1` alone passes them all.
- `LicenseNoticeTests.TheCopyrightComesFromTheBuildProps` cannot tell the attribute from the
  fallback: `LicenseInfo.cs:78` holds the same text as `<Copyright>`.
- `LanguageTests.R021_WithoutLang_TheTextsAreEnglish` runs inside `Ui.Use(English)`; the
  initialiser `Ui.Default = StartupDefault` is overwritten by `RomanianByDefault` before any
  test, so no test would see it wrong.
- The text `--output needs a file name.` is asserted nowhere.
- No test covers R-003's "an unknown option before it is still a usage error".
- `VersionTests.TheBannerIsTheNameAndTheVersion` restates the implementation's expression.
- **Evidence:** confirmed by reading; the copyright test and the `-o` test were opened, the
  others taken from the reviewer.
- **Status:** fixed 530e022a (tests only: a mismatch in `NAXIS2` alone, refused and forced, in the core and through the console, `WcsCopyTests.R005_Run_AHeightMismatchAlone_IsRefusedAndForcedWarns` and `CopyWcsCliTests.R005_Run_HeightMismatchAloneWithoutForce_ReturnsOneWritesNothing`; `TheCopyrightComesFromTheBuildProps` compares the assembly's `AssemblyCopyrightAttribute` itself with the props; `LanguageTests.R021_WithoutLangTheRealConsoleSpeaksEnglish` runs `copywcs.exe --help`, built beside the tests, as a process of its own, whose `Ui.Default` no test has set (ADR 0040, as LightsCheck's R-060 test); `R003_Run_AnUnknownOptionBeforeHelpIsAUsageError_OneAfterItIsNotRead`; the banner compared with `copywcs ` and the props' `<Version>`. The `--output needs a file name.` point was already closed by CR-025's fix, bba9615e, whose two console tests assert the line exactly. Shown with mutations on 2026-11-23, each taken out: `NAXIS1` compared alone red in the two new size tests alone; `GenerateAssemblyCopyrightAttribute` false in the core's project red in the copyright test alone, on the attribute's line, the fallback still matching; `Ui.Default` starting in Romanian red in the real-console test alone; `--help` found before the parser reaches it red in the new R-003 test alone. The banner test got no mutation of its own: what it now sees and the old one let pass, a wrong `VersionInfo.Value`, `TheVersionComesFromTheBuildProps` already caught. The review of the branch, 1c361a60: the real-console test reads the output while it waits, so a console that never ends fails it after 30 s).

### CR-030 Weak and missing tests of the window

- R-037's dark title bar: no test runs `DarkTitleBar.Apply`.
- R-035's "`Close`, Enter and Esc close it": nothing asserts `IsCancel` or `IsDefault`.
- `WindowSmokeTests.BindingErrors` has no canary: five tests assert its text is empty, and
  none proves a broken binding puts text there.
- No check that every `{l:T}` has both `En` and `Ro`; a missing `Ro` gives an empty label.
- `Render` uses 720 x 560, the window's outer minimum; the real client area is about 16 px
  narrower.
- Not covered: the two `async void` handlers, the three Browse handlers, `App.OnStartup`.
- **Evidence:** confirmed by the reviewer's reading; spot-checked, not opened one by one.
- **Status:** fixed bfa7e0c3 (the main window and the About window, shown off screen and never activated, read DWM's attribute 20 back as on, `R037_BothWindowsAskForTheDarkTitleBar`, measured working on this PC's Windows 10 19045; About's one button is `IsDefault` and `IsCancel` and its click closes the window; `R037_TheBindingErrorCatcherSeesABrokenBinding`; `R036_EveryLabelInTheXamlHasBothWordings` reads every `{l:T}` of `src/CopyWcs.Wpf` for a non-empty `En` and `Ro`, the check shown first on a label with one wording and on an empty one; `Render` draws by default at the window's content at its minimum, 704 x 641, measured on a shown window and pinned by `R055_TheRendersAreDrawnAtTheWindowsContentAtItsMinimum`, and every layout test passed there; Preview and Copy clicked through their `async void` handlers, `R031_PreviewAndCopyClickedRunTheCore`; the three Browse handlers clicked with the dialog replaced through the new seam `MainWindow.ShowFileDialog`, once picking a file and once not, the boxes and their six log lines read, `R043_EachBrowseButtonPutsThePickedFileInItsBoxAndLogsIt`. `App.OnStartup` runs in no test: a test process has one `Application`, `StaFixture`'s, and each part it calls is tested; the owner's answer of 2026-11-23, the recommended option, ADR 0041. Shown with mutations on 2026-11-23, run together and taken out, each red in its own test alone: `DarkTitleBar.Apply` returning at once, About's button not `IsCancel`, Preview's handler running a copy, a picked destination logged at Debug. The review of the branch, 1c361a60: the Preview and Copy test reads the two buttons' enabled state, off without the files, on with them, off during the run, a raised click running a disabled button's handler too; the title-bar test reads attribute 19 where Windows cannot read 20).

### CR-031 Weak tests of the log

- `R041_TheLastLineGivesTheSecondsWithOneDecimal` (`LoggingTests.cs:284-290`) asserts
  `LogText.Seconds` and `LogText.Ms` only: `LogSetup.Close` and `LogSetup.Apply` are run by no
  test.
- `NoLogLineGoesThroughTheTranslation` (`LoggingTests.cs:914-949`) says it sees every call; its
  pattern matches `Log.Info(`-style calls and not the texts handed to `clock.Done(...)` and
  `RunClock.Start(...)`, which become log lines too.
- `R046_TheLogIsTheSameInBothLanguages` has no scenario of R-016 or R-017.
- **Evidence:** confirmed; the first two were opened.
- **Status:** fixed 77d5556d (tests only: `R041_TheRealConsoleBeginsAndEndsItsLogWithItsFirstAndLastLines` runs `copywcs.exe --help`, built beside the tests, as a process of its own, with `COPYWCS_LOG` unset and at `warn`, and reads its lines from the log beside it by the process id: the first is `copywcs <version> starting; ...` naming its arguments and level, the last `exit 0 after <n.n> s`, and at `warn` those two alone (ADR 0040); `NoLogLineGoesThroughTheTranslation` looks at the texts handed to `RunClock.Start`, `Lap` and `Done` too, the check shown first on each kind; `R046_TheLogIsTheSameInBothLanguages` runs a destination whose old plate solve is dropped (R-016) and a mirrored one, refused and forced (R-017). Shown with mutations on 2026-11-23, taken out: `Main` without `LogSetup.Close` red in the real-console test at both levels; the drop line and the refused mirror's Warn line composed through `T(...)` red in the three new R-046 scenarios, the ten others green; a `clock.Done(T(...))` alone red in the static check, naming `src/CopyWcs.Core/WcsCopy.cs:138`. The review of the branch, 1c361a60: the last line's seconds lie between the time from the first line to the last and the time the test saw the process run (a time ten times too large is red); `LogSetup.Fatal` is among the calls the static check reads; every logger must be a field or property named `Log` taken from `LogManager.GetLogger`, `GetCurrentClassLogger` refused since the second review, so the check sees its calls). The second review of the branch: a correct console may write `0.0 s` on a machine fast enough (it measured 0.1 to 0.2 s in 60 runs from C: on this PC), so the test no longer asks for more than zero, and a `Close` that always wrote `0.0 s`, red while it did, passes again (three runs on 2026-11-24).

## The copied pieces

Fixed in the sibling first (ADR 0007), then copied here. None of the three is in a sibling's
list by that name, as far as this review looked.

- **CP-1** `src/CopyWcs.Wpf/Theme/Dark.xaml:184-186` (from LightsCheck): the CheckBox
  template's comment says a long label breaks into two lines; a string `Content`, which this
  window passes, gets a `TextBlock` that does not wrap and would be cut. Area 3 measured 17 px
  to spare at the minimum width at 100 %, so nothing is cut today.
  **Status:** fixed 6626252d, with LightsCheck's 838b5c46, DarksCheck's 0a7e68ab and FlatCheck's
  ec51cdb8 (the template's presenter holds a `TextBlock` style based on the theme's text style,
  which a nearer style would otherwise replace, with `TextWrapping` `Wrap`; the same lines in the
  four copies, each with its gate, the owner's answers of 2026-11-23, FlatCheck's added on
  2026-11-24 once the review of the branch found LightsCheck's theme to be FlatCheck's; R-030, ADR
  0039. Seen red first: a check box of the theme 200 px wide laid its label out `NoWrap`. The
  screens of CopyWcs's window tests (15) and of FlatCheck's (38, then all 53 by the second review)
  compared pixel for pixel before and after: the same, but for the tests' random temporary folder
  names in the paths, which also move a centred card on FlatCheck's opening screen. LightsCheck
  and DarksCheck show no check box; FlatCheck's three were unchanged).
- **CP-2** `src/CopyWcs.Wpf/Theme/Dark.xaml:83-84` (from LightsCheck): the Hyperlink's hover
  trigger sets `Foreground` to the value it already has.
  **Status:** fixed 6626252d, with LightsCheck's 838b5c46, DarksCheck's 0a7e68ab and FlatCheck's
  ec51cdb8 (the setter goes, the underline stays; no test, nothing on screen changing; ADR
  0039).
- **CP-3** `src/CopyWcs.Wpf/Presentation/DarkTitleBar.cs:69-71` (from AstroDarkroom): an empty
  catch with no comment, and neither catch writes a log line, where ADR 0009 says the window's
  quiet catches got one.
  **Status:** fixed c5f0ac15 (AstroDarkroom, the copy's source, had already fixed it: its lines
  copied, one filtered catch of the two exceptions writing `the title bar cannot be darkened on
  this system` at Debug with the exception, on the `Window` logger, as LightsCheck's, DarksCheck's,
  FlatCheck's and AstroPhotoAnalyzer's copies; R-043 lists the line, `logging.md` has its row. No
  test: the line needs `dwmapi.dll` missing or without the entry point, which a resolver set
  before the first call arranges: in the window tests' shared process such a test would depend on
  their order, the first window a test shows binding the call; a test project of its own could
  arrange it without a seam (found on 2026-11-25), and the owner kept no test that day (ADR
  0045); and a seam would make this copy differ from its siblings', none of which tests it; ADR
  0007).

## Cleanup

Short entries, taken from the reviewers and spot-checked, for a task of their own or the task
that next touches the file.

- `FitsHeader.cs:237-241`: `GetInt`'s comment says "trimmed of spaces only", but
  `int.TryParse` accepts 0x09 to 0x0D around the digits, and it parses with the current
  culture where `GetDouble` names the invariant one.
  **Status:** fixed d8ba5f1e and 8abbdb08 (an integer is an optional sign and digits with spaces
  alone around them, no other white space and no NUL, read invariant; `GetDouble` the same, its
  summary saying it reads like `GetInt`; the owner's answers of 2026-11-24. Measured that day with
  Siril 1.4.4: it refuses a tab right after NAXIS1's digits, or a tab then spaces before them,
  and reads a tab, a line feed or a carriage return right before them, a NUL after them and
  anything after a space after them as 100, so the rule is stricter than Siril there, which the
  owner chose after the Opus review of the branch found that the first "tab before" file had
  spaces between the tab and the digits; astropy 8.0.1 reads a tab before or after as 100; none of
  the owner's 4,856 FITS headers under `E:\Photografie` holds 0x09 to 0x0D or a NUL in a value.
  Such a NAXIS1 is now R-060's refusal, where it passed as 100 and was copied; R-060's line says
  "is missing" for a card present but unreadable, as it did for `NAXIS1 = 'abc'`: the owner kept
  the line; R-060, ADR 0043).
- `FitsHeader.cs:201-202`: `Trim(' ')` trims both ends, so a keyword with spaces in front
  passes for the left-justified one; the comment describes padding, which is `TrimEnd`.
  **Status:** fixed c2e6b147 (`TrimEnd(' ')`: the keyword starts in column 1, the owner's answer
  of 2026-11-24. Measured that day: Siril 1.4.4 reads `  NAXIS1=` as a blank keyword and refuses
  the file, astropy 8.0.1 reads NAXIS1; none of the owner's 4,856 FITS headers has a keyword field
  that begins with a space. Such a card is now neither copied, replaced nor dropped, ` SIMPLE` is
  not FITS and `  END` ends nothing; R-010, ADR 0043, which supersedes ADR 0010's trim at both
  ends).
- `FitsHeader.cs:341-350`: `RemoveCards` walks the list twice, and only tests read what it
  returns.
  **Status:** fixed d7b6eb18 (the double walk had already gone with CR-005's fix, 2ed7ac1b;
  `RemoveCards` now returns nothing, the owner's answer of 2026-11-24, and its three R016 tests
  read the header after the removal, rewritten for the signature with the same facts and shown
  able to fail by two mutations; ADR 0044).
- `FitsHeader.cs:413`: `Pad(card)` in the write loop is redundant; for the same reason the
  `card.Length < 8` branch of `KeywordOf` cannot be reached.
  **Status:** fixed c787e64e (both gone, the owner's answer of 2026-11-24; the card list's comment
  says every card is 80 characters and which three places keep it so. Measured with mutations
  that day: `AddHistory` without its `Pad` was red in 4 tests while the write padded, in 40
  without it; `SetValueCards` without its `Pad` in the same 2 before and after, so
  `R013_WriteWithDataFrom_ACardSetShortOrLong_IsWrittenAs80Bytes` was added, red under it; ADR
  0044).
- `WcsMetadataKeys.cs:98`: the `cd` array is made on every call, and `Determinant` runs four
  times per copy.
  **Status:** rejected: the code stays as it is, the owner's answer of 2026-11-25. Measured that
  day by a scratch console on the two fixture headers (96 and 118 cards), three rounds of a
  million calls: `Determinant` takes 16.1 to 34.8 µs and allocates 43,800 or 73,624 bytes a call,
  of which the array is 56; the same body with a static array allocated 56 bytes less and took as
  long, within the rounds' spread. The bytes are `FitsHeader.IndexOf`'s, which cuts every card's
  keyword as a new string, 18 walks of the header a call for the source, 10 for the destination,
  which holds the `CDi_j` cards. The four calls take about 0.1 ms of a copy, against 1.557 ms for
  a forced dry run of the two header-only fixtures, both reads included, and seconds for a real
  copy, which writes the whole file; ADR 0046.
- `WcsCopy.cs:55`, `66`: the comments of `Refused` and `Cards` say "before writing" and
  "before the selection"; a write error comes after both.
  **Status:** fixed 4bc53bd6 (comments only: `Refused` says the run stopped before it wrote the
  target or its write failed, R-014; `Cards` is empty when the run was refused, whatever stage it
  reached, a failed write included, as the outcome always was; no test, nothing the code does
  changing).
- `WcsCopy.cs:75`: `WcsCopyOutcome.Target` is read by no application.
  **Status:** fixed c30714f3 (`Target` gone from the record, the owner's answer of 2026-11-25; the
  copy's closing line names the file written, which `run-and-console.md`'s table now says. The
  tests rewritten for the signature with the same facts: the asserts that a refusal and a preview
  have no target went, the kind, the empty notes and the untouched destination saying it; the
  forced in-place copy asserts that its closing line ends in ` in <dest>.`; the window's R055 test
  replaces the request's target in the notes. Shown with a mutation that day, taken out: the run
  ignoring `-o` was red in 22 core tests, none reading `Target`; ADR 0046).
- `WcsCopy.cs:160`, `218`: `source.Contains("CTYPE1")` twice.
  **Status:** fixed db59e4e5 (one local, `solved`, read by the R-006 warning and by the R-016
  drop, with a comment that ties the two. Shown with two mutations that day, each taken out: the
  warning never raised was red in 5 core tests, both R006 run tests among them; the drop made for
  any source, red in 4, `R016_Run_SourceWithoutCtype1_DropsNothing` among them).
- `LanguageArgument.cs:31`: `Given` has no reader in `src/`.
  **Status:** fixed 3aa0cdcd (`Given` gone, the owner's answer of 2026-11-25, and with it the local
  `given`, which only guarded `BadValue`, where the value of the last `--lang` is null exactly when
  there was none; the two `LanguageTests` asserts of `Given` went, the language, `BadValue` and the
  rest asserted beside them stay. CopyWcs's copy departs from FlatCheck's API (ADR 0004, that part
  superseded by ADR 0046) by that member, as LightsCheck's already did; FlatCheck's and
  DarksCheck's keep theirs. Shown with a mutation that day, taken out: `BadValue` as the value
  alone was red in 20 core tests, `R020_Extract_SpacedAndEqualsForms_InAnyCase_NameRomanian` among
  them; ADR 0046).
- `Options.cs:137-139`, `156-157`: the same two closing lines in both language branches.
  **Status:** fixed f965fa3d (with CR-023's fix: `PrintUsage` picks `RomanianUsage` or
  `EnglishUsage` in one line, then writes the blank line and the warranty once; checked in the
  code on 2026-11-25).
- `Options.cs:129`, `102`: Romanian wording, the owner's: "in loc sa modifice destinatia in
  loc" uses "in loc" for both "instead" and "in place"; "sursa si destinatie" against "the
  source and the destination".
  **Status:** fixed 21f14b33 (the owner's wordings of 2026-11-25: the `-o` line reads `Scrie
  intr-un fisier nou, fara sa modifice destinatia`, the usage error `Sunt necesare exact doua
  fisiere: sursa si destinatia.`; R-021 names the two; seen red first,
  `R021_TheRomanianUsageSaysOnceWhatDashOWrites` and
  `R002_TheRomanianTwoFilesErrorNamesTheSourceAndTheDestination`; the Release console's `--help
  --lang ro` read by eye, its columns aligned; ADR 0047).
- `LicenseInfo.cs:20-22`: "Hardcode nothing here" above a file whose line 78 holds the
  copyright as a fallback: a year roll has that second place to change.
  **Status:** fixed 5cd2404d and 225919a3 (the fallback, there since d3ccd6c6 of 2026-09-01, stays,
  as in the seven other projects of the `photo` repository that hold it, the owner's answer of
  2026-11-25; the file's comments and `Directory.Build.props`'s say it is a second copy, and
  `TheCopyrightFallbackIsTheBuildPropsCopyright` compares it with `<Copyright>`, so a year roll is
  red until it follows: shown that day with the fallback's year set to 2027, red in that test alone.
  ADR 0047, which supersedes ADR 0003's "hardcode nothing" and "in this one place").
- `VersionInfo.cs:41`: the `<returns>` says `or "0.0.0"`; with the attribute missing the first
  fallback gives the four-part `1.0.0.0`.
  **Status:** fixed 869be2bc, 225919a3 and 55f8c1de (comments only, the code as the siblings', the
  owner's answer of 2026-11-25: `Value` and `Read` say the informational version, else the assembly
  version, `1.0.0.0`, or `0.0.0.0` for an assembly built without one too, and `0.0.0` for a blank
  informational version or a name with no version, which no build here makes. Measured that day: the
  console built with `GenerateAssemblyInformationalVersionAttribute` false printed `copywcs
  1.0.0.0`, built again normally `copywcs 1.0.0`; ADR 0047).
- `VersionInfo.cs:24`, `tests/CopyWcs.Tests/VersionTests.cs:24`: "bumps it by hand" is stale
  beside ADR 0003.
  **Status:** fixed 9b27a790 (comments only: the version changes only at the owner's word, by
  hand or through `scripts/release.ps1 -Version X.Y.Z`, which writes it; ADR 0003, the kit's ADR
  0029).
- `Program.cs:44-45`: the comment promises that "a broken NLog on this machine" is survived;
  only a failure inside `Apply` is. An NLog that cannot load fails the type initialisers of
  the six classes with a static `Logger`. Not reachable in the single-file publish.
  **Status:** fixed 5388428f (comments only: `Main`'s comment and `logging.md` say the guard
  takes what `Apply` throws, not an NLog that cannot be loaded. Measured on 2026-11-25: a copy of
  the Release console's `bin` folder without `NLog.dll` printed nothing at `--help` and ended
  with `FileNotFoundException` for `NLog, Version=6.0.0.0` at `CopyWcsCli.Run`, exit
  0xE0434352; the single-file publish with `kit.json`'s arguments is one `copywcs.exe` of
  68,602,851 bytes with no `.dll` beside it, whose `--help` exits 0. No code to survive a
  missing NLog, R-041 unchanged).
- `LogSetup.cs:394`, `LogText.cs:167-169`: arguments and paths are logged unescaped; an
  argument that holds a line break splits the start line.
  **Status:** fixed b85dd69c (the owner's answer of 2026-11-25: every path and every text given to
  the tool goes into a log line through `LogText.Text`, as given save each control character,
  written `\xNN`, a line feed `\x0A`, its backslashes and letters as they are. Measured that day
  with the Release console and a line break in a source, a destination, a new file, an option and a
  `--lang` value: the first line, the request, the two read refusals, the write's Debug line, each
  of its 114 Trace card lines, the failed write and both console refusals split; the same runs after
  the fix split none. Seen red first: `R041_AnArgumentHoldingALineBreakStaysOnTheFirstLine`,
  `R042_APathHoldingALineBreakSplitsNoLine` and
  `R042_AnOptionOrALangValueHoldingALineBreakSplitsNoLine`; R-041, R-042, R-046, ADR 0048).
- `LogText.cs:178-204`: `Escape` does not escape the backslash, so a card holding the text
  `\x00` reads as an escaped NUL.
  **Status:** fixed bd256bfc (the owner's answer of 2026-11-25: a backslash in a card is written
  `\x5C`, so a card's own text `\x00` is logged `\x5Cx00`; seen red first,
  `R042_ABackslashInACardIsLoggedAsItsHexCode`. None of the 4,874 FITS primary headers under
  `E:\Photografie` held a backslash that day; R-042, ADR 0048).
- `LogText.cs:127-130`: a card with `=` in column 9 and no space after it is logged as
  `NAXIS1==100`.
  **Status:** fixed bd256bfc (the owner's answer of 2026-11-25: a read line writes a key's value
  where the reader takes it, after the card's first `=`, so `NAXIS1  =100` and `NAXIS1    = 100`,
  which `GetInt` reads as 100, are `NAXIS1=100`; a card with no `=` keeps its text from column 9.
  Seen red first, `R042_AReadLineWritesAKeysValueAsTheReaderTakesIt`; the case with no `=`, green
  before and after, is `R042_AReadLineWritesACardWithNoEqualsSignAsItsTextFromColumn9`. None of the
  4,874 headers held such a card; R-042, ADR 0048).
- `LogSetup.cs:316`: `NewestLog` is `internal`, used by `CanWrite` alone.
  **Status:** fixed 67f6c0d8 (`NewestLog` private; no test, the R-040 tests green).
- `RunClock.cs:30-31`: "its caller logs the exception"; no caller of `WcsCopy.Run` does.
  **Status:** fixed 77f2191b (comment only: neither the clock nor a caller of `WcsCopy.Run` logs a
  run's exception, no caller catching it, and the process's hooks write it at Fatal; no test).
- `tests/CopyWcs.Tests/LoggingTests.cs:900`: the configurer check does not see
  `LogManager.Shutdown()` or `LogManager.ThrowExceptions =` outside `LogSetup`.
  **Status:** fixed dfb75fd8 (`OnlyTheTwoEntryPointsConfigureTheLog` wants no source but `LogSetup`
  and `LogCapture` to name a member of the log manager other than `GetLogger`, and `LogCapture` to
  name its configuration alone, which covers `Shutdown`, `Flush`, `ThrowExceptions` and any other.
  Shown able to fail that day, each taken out after: a `Shutdown` named in `VersionTests.cs`, a
  `Flush` named in `LogCapture.cs`).
- `tests/CopyWcs.Tests/FitsHeaderTests.cs:152-159`:
  `GetInt_CardWithNoEqualsSign_ReturnsNegativeOne` gives -1 with or without the branch it
  names.
  **Status:** fixed 5a619e75 (the test reads a card whose keyword is digits, `2880`, which FITS
  allows, so without the branch the whole card parses as 2880; its comment says the reader looks for
  the card's first `=`, not at column 9. Shown on 2026-11-25: red with the branch taken out for one
  run, where the HISTORY card it read before gave -1).
- `docs/design/logging.md:158`: "the two warnings and the two refusals"; since R-017 there are
  three of each. Lines 171-184 describe the console's crash order alone.
  **Status:** fixed d1178b79 and 60a2b22c (d1178b79, CR-001's fix, had rewritten the first sentence:
  "the three warnings and the refusals without one"; the crash paragraph now says it is the
  console's, measured on 2026-10-30, and that the window's crash has not been run, which the owner
  chose on 2026-11-25 to leave unmeasured; ADR 0048).
- `MainViewModel.cs:237`: `Request`'s summary says "without their surrounding whitespace";
  `Clean` takes the quotes off too. Lines 51 and 167: two pragma blocks for one reason.
  (The summary was rewritten by CR-006's fix, 9dc2a351, and no longer says it; the two pragma
  blocks stay.)
  **Status:** fixed 9dc2a351 and 23fff945 (9dc2a351, CR-006's fix, had rewritten the summary;
  `RefusedHeading` now sits under the one CA1822 block with `Banner` and `Copyright`, its comment
  naming the three; no test).
- `MainWindow.xaml.cs:123`, `166`: `Path.GetDirectoryName` gets the raw box text, so a quoted
  path proposes no folder; the Save dialog ignores the output box's own path, against
  `docs/design/window.md:41-42`.
  **Status:** fixed e390d76f (the owner's answer of 2026-11-25: the three handlers pass the
  view-model's whole paths, `SourcePath`, `DestPath` and `OutputPath`, so a quoted path proposes its
  folder; the new file's dialog starts in the folder of the new file's path, made whole against the
  destination's folder as a run takes it, with its name typed, and beside the destination when its
  box is empty or its folder does not exist. Seen red first,
  `R051_EachDialogStartsWhereItsBoxPoints`; R-051, ADR 0048).
- `App.xaml.cs:138`: `string.IsNullOrWhiteSpace(a) ||` is redundant before `File.Exists(a)`.
  **Status:** fixed acd277d1 (`File.Exists(a)` alone; no new test:
  `R034_TheFirstTwoExistingFilesAreTheSourceAndTheDestination` passes `""` and `"  "`, green, and
  was red on 2026-11-25 with the file check taken out for one run).
- `Views/AboutWindow.xaml.cs:31-34`: the summary lists the About window's parts without the
  third-party card.
  **Status:** fixed a1a1a750 (the summary names the third-party list; DarksCheck's copy already did,
  so the fix is CopyWcs's alone; no test).
- `README.md:98-99`: "after a copy the destination reads `already plate-solved`" holds for an
  in-place copy alone (R-032 says so).
  **Status:** fixed 277cc6bd (with CR-010's fix: `README.md:137-138` says "after an in-place copy
  the destination reads `already plate-solved`"; checked on 2026-11-25).
