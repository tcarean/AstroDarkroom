# Fix CR-028, CR-029 and three cleanup items of the review list

## Context

`docs/review/2026-11-13-code-review.md` (ADR 0051): CR-001 to CR-027 are fixed and merged. The
owner asked for the next five open bugs, fixed and marked in the list. Only two entries are open;
asked on 2026-11-23, the owner chose **CR-028 + CR-029 + three items of the Cleanup section**:

- CR-028: notes, requirements and comments that describe code that is gone (one task).
- CR-029: on a narrow window the toolbar cuts `Change B…` away.
- Cleanup: `Bgr565` reported as 5 bits a channel (green has 6); a FITS with no `END` card read
  to the end of the file before the message; `Ctrl+O` matching any chord with Ctrl.

Worktree and branch exist, cut from `main` at da764449:
`ImageVisualCompare/.claude/worktrees/Fix-ImageVisualCompare-CR-028-and-CR-029`,
`claude/Fix-ImageVisualCompare-CR-028-and-CR-029`; the solution builds there.

## Measured before the plan (2026-11-23)

Throw-away harness in the scratchpad on the worktree's build, the real `MainWindow`, measured
at client widths 600..1400, three name pairs (short, Siril's, a 449-DIP name):

- Tools on the right: 717.1 DIPs in English, 779.6 in Romanian. `Change B…` 101.4 / 106.1.
- `Change B…` and `About` whole from a client of 1081 (English), 1153 (Romanian), long names;
  1055 / 1127 with two short names. At 944 (a window 960 wide) `Change B…` has 0 of 101.4.
- Frame: a window 1100 wide has a client of 1084 (16 DIPs at display scale 1).
- Dropping the word `Navigation` gains 67.7 / 57.4 DIPs: not enough for 960.

cfitsio (read through the web-fetch agent, partly verbatim): the END search goes card by card,
has no cap on the header's length, and stops with an error at a keyword holding a character
outside 32..126 (`fftrec`, `BAD_KEYCHAR`, with the hint "This may indicate a missing END
keyword"); value and comment bytes are not checked.

## The owner's answers (2026-11-23)

1. Scope: CR-028, CR-029 and the three cleanup items above.
2. CR-029: `MinWidth` 1180 for the window (recommended), as DarksCheck's 1180.

## Choices this plan settles (each gets an ADR; the approval of this plan is the owner's word)

- **CR-029:** `MinWidth="1180"` on `MainWindow`, frame included: client 1164, 11 DIPs over the
  Romanian need. ADR 0072. Cost recorded: no half-screen snap on a 1920 screen.
- **FITS without END:** as cfitsio, a card whose keyword field (bytes 0..7) holds a byte outside
  32..126 ends the header there with the existing `FITS: the header ends before its END card.`;
  binary data stops the read inside its first block. Bytes 8..79 stay unchecked (comments with
  a degree sign or Latin-1 keep reading). ADR 0073.
- **Bgr565:** reported as `5/6/5-bit RGB`, Romanian `RGB pe 5/6/5 biți`, through a new
  `ColorChannels.Rgb565` (nothing after the load reads the layout, the rule "Formats are
  reported, not branched on"); `BitsPerChannel` is 16, the whole pixel, as for a format the
  table does not know; `Bgr555` stays `5-bit RGB`. ADR 0074.
- **Ctrl+O:** only with Ctrl alone (`Keyboard.Modifiers == Control`): Ctrl+Shift+O and AltGr+O
  (Ctrl+Alt) do nothing, as H and F ask for no modifier. The surface's `Ctrl+0`/`Ctrl+1` have
  the same looseness; left as they are and named at wrap-up. ADR 0075.

## Steps (one commit per item, requirement and failing test first)

Each step: requirement, failing test seen red, fix, design note, `Fixed` line in `CHANGELOG.md`
(not for CR-028, a doc fix), XML comments on what is added or edited, the gate, a one-line
commit under 100 characters (counted before committing).

1. **CR-029.** R-065 gets: the window is at least 1180 DIPs wide, frame included, so both
   buttons and the tools are whole in both languages (ADR 0072). Test in `MainWindowTests`
   (`R065_AtTheNarrowestWindow_TheButtonsAndTheToolsAreWhole`, both languages, long names): lay
   the root out at `window.MinWidth - 16` and assert `Change A…`, `Change B…` and `About` whole,
   reusing the file's `VisibleWidth`. Red today (MinWidth 0). Fix: `MinWidth="1180"` in
   `MainWindow.xaml`, comment saying where 1180 comes from. Note: `docs/design/shell.md`.
2. **CR-028**, one commit; an ADR's text is not edited, the covering note says what is true:
   - `logging.md:84` outcome `declined: the padding was answered no`.
   - `language.md:76-77`: `SelectImage` keeps the dialogs from choosing a side by hand; the
     window's buttons take `ChangeA`/`ChangeB` (`ChangeImage` stays, a cleanup item not taken).
   - R-015 and `CLAUDE.md`'s rule "A FITS, and a float TIFF, is shown as stored": `FitsScale`
     is the only place a value becomes a 16-bit sample; the level is its high byte, taken by
     `DisplayRenderer` (linear) and `LevelLookup`; `FitsScale.ToByte` is the tests' reference.
   - `rendering.md`: `CompareView` has no `Clear` (ADRs 0010, 0013 name it); `imaging.md`: the
     float path is `FloatSamples.ToSixteenBit`, `ToBgra32` is the tests' (ADR 0035 names it).
     `Viewport` content size: "0 before the first pair", not "when nothing is shown".
   - `MainWindow.OpenPairAsync`'s `from`: `the start`, `the Open button`, `Ctrl+O`.
   - `DisplayRenderer` ctor comment: the linear mode takes each sample's high byte, no lookup.
   - `UiText.cs:109` hint comment: drop "shortest first to go when trimmed".
   - `CompareView.UpdateScrollBars`: remove the `_updatingScrollBars` guard, which the comment
     already says is not needed, with a test pinning WPF's fact (setting `Value`, `Maximum`,
     `ViewportSize` of a `ScrollBar` raises no `Scroll`).
   - `WicImageLoader`: `OpenRead` "once per pass" (LoadFloat reads up to three times); the
     band-write comment without the unmeasured lock claim (`FitsImageLoader` writes a row a
     write).
   - `LogSetup.StartupLine`: `(fallback: the log folder beside the executable, or its newest
     file, cannot be written)`; R-121 / `logging.md` / `LoggingTests:114` follow (the test's
     expected text changes with the intended output, red first).
   - `PairLabelLayout.For`: refuse every NaN, not only the one with the sign bit; failing test
     with `BitConverter.Int64BitsToDouble(0x7FF8000000000000)` (R065_ prefix).
   - `IFileDialogService` summary (two files, or one), `ImagePairValidator.Inspect` summary
     without history, `DividerModel.LineGrabTolerance` in DIPs.
3. **FITS without END** (ADR 0073). R-019 gets the keyword rule. Test in the FITS header tests:
   a header with no `END`, then 100 blocks of zeros, read through a counting stream: the message,
   and no more than two blocks read. Red today (reads all). Fix in `FitsHeader.ReadCards` on the
   raw bytes (`Encoding.ASCII` turns a byte over 127 into `?`). Note: `imaging.md`'s FITS part.
   `/validate` FITS cases after it.
4. **Bgr565** (ADR 0074). R-011's table gets `Bgr565` → `5/6/5-bit RGB` and `Bgr555` → `5-bit
   RGB`. Test: a 565 BMP written by bytes (`TempImages.WriteBytes`, BI_BITFIELDS masks
   F800/07E0/001F), probed: `5/6/5-bit RGB`; `UiTextTests` for the Romanian. If WIC does not
   decode it as `Bgr565`, the test calls `Classify` through `InternalsVisibleTo` instead.
5. **Ctrl+O** (ADR 0075). R-063 gets "Ctrl alone". The check moves to an internal static
   `MainWindow.IsOpenChord(Key, ModifierKeys)`, tested (`Keyboard.Modifiers` cannot be faked).
6. **Close the entries** in the review list: CR-028 and CR-029 `fixed <hash>` in the table and
   the status lines; the three cleanup bullets marked `(fixed <hash>)` as earlier ones are.
7. Plan saved to `docs/plans/2026-11-23-fix-cr-028-cr-029-and-three-cleanups.md` in step 1.

## Verification

- `scripts/verify.ps1` green after every step; `scripts/check-design.ps1 -Since main`.
- `/validate` (copy the five files into the worktree's `tests/testdata/large/`), all cases.
- The real window off the desktop on the real pair (harness, never activated): a render at
  1180 in both languages, `Change B…` whole; the log's first line, `load done`, `exit 0`.
- Then the two subagent reviews (branch, then the fix commit), and the merge proposal.
- Left to the owner: the wiki manual (smallest width, Ctrl+O), a version bump, a real-key run.

## As built (2026-11-24)

Commits: CR-029 23ef64b4, CR-028 b238490d, FITS without `END` e264f7ca, Bgr565 77c80c52,
`Ctrl+O` 3fdc7ac4, the list closed in 515e490e, README 1c772040; the first subagent review
applied in befc51fb, the second (of that commit) in e4fd88df. What differs from the plan:

- The CR-029 test is `MainWindowWidthTests.R065_AtTheNarrowestWindow_TheChangeButtonsAndTheToolsAreWhole`,
  a file of its own in the language collection, since its Romanian case switches the language
  for the process; it also reads `Navigation`.
- R-054's example described a window 960 wide, which the window no longer allows; it now
  describes the window at 1180, and `R054_OnANarrowWindow_...` got a case at a client of 1164.
- The `ColorChannels.Rgb565` test writes the BMP byte by byte with `TempImages.WriteBytes`; WIC
  decoded it as `Bgr565` (and the 555 masks as `Bgr555`), so no `Classify` call was needed.
- The `Ctrl+O` check was first added with the old rule, to see its test fail on the chords
  rather than on a missing method, then corrected.
- The reviews added to ADR 0072 what a screen narrower than 1180 DIPs would do (expected, not
  seen), and found that on such a screen the English toolbar had fitted whole before.
- A measuring harness that showed the window without a pair opened a real file dialog on the
  owner's screen; the harness stopped showing it.
