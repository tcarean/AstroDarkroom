# Fix CP-3 and the first four Cleanup entries of the code review

Date: 2026-11-24. Approved by the owner on 2026-11-24; the owner's answers of that day are below.

## Context

The review list `WCS_Copy/docs/review/2026-11-16-code-review.md` (ADR 0017) has every numbered
entry, CR-001 to CR-031, and CP-1/CP-2 fixed and merged (last 9e6ab2f7, then 7ea9c703 on main).
The owner asked for "the first five unresolved bugs", fixed and marked in the list. Left are CP-3
and the Cleanup section; the owner chose the list's order: CP-3 and the first four Cleanup
entries, all four in `FitsHeader.cs`.

| Entry | Today |
| --- | --- |
| CP-3 | `src/CopyWcs.Wpf/Presentation/DarkTitleBar.cs`: two catches (`DllNotFoundException`, `EntryPointNotFoundException`), one empty with no comment, neither writes a log line; AstroDarkroom, the copy's source (ADR 0007), already has one filtered catch with `Log.Debug(e, "the title bar cannot be darkened on this system")`, as LightsCheck, DarksCheck, FlatCheck and AstroPhotoAnalyzer |
| Cleanup 1 | `GetInt`: `int.TryParse(value, out n)` accepts 0x09 to 0x0D around the digits (its summary says spaces only) and reads with the current culture, where `GetDouble` names the invariant one |
| Cleanup 2 | `KeywordOf`: `card[..8].Trim(' ')` also strips spaces in front, so `  NAXIS1= 100` passes for `NAXIS1` |
| Cleanup 3 | `RemoveCards`: the double walk the entry names went with 2ed7ac1b (CR-005); the list it returns is read by three R016 tests only, `WcsCopy.cs:277` and `:284` drop it |
| Cleanup 4 | `Pad(card)` in `WriteWithDataFrom`'s loop is redundant, and `KeywordOf`'s `card.Length < 8` branch unreachable: every card in `_cards` is 80 characters (read as such, `SetValueCards` and `AddHistory` pad) |

**Measured on 2026-11-24** (scratchpad scripts, read-only on the owner's files):
- Siril 1.4.4 (`siril-cli -i <empty ini> -d <scratch> -s`, `load`), on 100 x 80 16-bit files: the
  normal one loads ("100x80 pixels, 16 bits"); a tab before NAXIS1's digits, a tab after them and
  `  NAXIS1=` with two spaces in front are each refused: "ffgtknjj ... Expected positive integer
  keyword NAXIS1, but instead found keyword NAXIS1 with value \t" (resp. "100\t", and "found
  keyword  with value 100", a blank keyword), exit 1. *Corrected by the Opus review the same day
  (see the Outcome): the file for a tab before the digits had spaces after the tab, which Siril
  refuses; a tab right before the digits Siril reads as 100.*
- astropy 8.0.1 `Header.fromstring` reads all three as `NAXIS1 = 100`, no warning.
- The owner's FITS files under `E:\Photografie` (worktrees, bin, obj skipped): 4,856 headers in
  51 s, 0 with a keyword field that begins with a space, 0 with 0x09 to 0x0D in a value; signed
  integers only in `BITPIX` (2,482) and `HEALPIX` (13).

**The owner's answers (2026-11-24), all four the recommended option:**
1. `GetInt`: only spaces pad an integer, read invariant; a tab beside the digits is no integer.
2. `KeywordOf`: `TrimEnd(' ')`, the keyword begins in column 1, as Siril reads it.
3. `RemoveCards` returns nothing; the three R016 tests read the header after the removal.
4. The write's `Pad` and the short branch go; the 80-character invariant is written down.

Assumption stated here for the approval: `GetDouble`, whose summary says it reads "like
`GetInt`", follows answer 1 too (`NumberStyles.Float` without the two white-space flags), so a
tab beside a CD value is no number for R-017 either. No user-visible text changes.

## Setup

- Worktree `WCS_Copy/.claude/worktrees/Fix-CopyWcs-CP-3-and-four-cleanup-entries`, branch
  `claude/Fix-CopyWcs-CP-3-and-four-cleanup-entries` from `main` (7ea9c703), already made; the
  project is `<worktree>\WCS_Copy`. Builds, tests and the gate only there, full paths, no `cd`.
- New ADRs: 0043 (answers 1 and 2: only the space pads, the keyword starts in column 1, as
  Siril 1.4.4 reads them, with the measurements), 0044 (answers 3 and 4). No new requirement ID;
  R-010, R-043 and R-060 amended.
- Test strings with a tab or 0xA0 are built with `(char)0x09` or the `#`-replacement of the
  existing 0xA0 test, never a `\t` escape typed through a tool (the escapes trap).
- One commit per entry, then one that closes the five in the list.

## Commit 1: CP-3, the title bar's log line

- `DarkTitleBar.cs`: AstroDarkroom's lines, `using NLog`, `private static readonly Logger Log =
  LogManager.GetLogger(Loggers.Window)` with its summary, one `catch (Exception e) when (e is
  DllNotFoundException or EntryPointNotFoundException)` writing the siblings' Debug line, the
  class summary saying so; the header comment stays "Copied from AstroDarkroom".
- No test, reason written in the entry: the line needs `dwmapi.dll` missing or without the entry
  point, which a test process on Windows 10 cannot arrange (the binding is made once per process,
  at the first window a test shows, so `NativeLibrary.SetDllImportResolver` would depend on test
  order), and a seam would make this copy differ from its five siblings' (ADR 0007); none of them
  tests it. *Corrected on 2026-11-25 (see the Outcome): a test project of its own, in a process of
  its own, could set the resolver before any window is shown, with no seam; put to the owner,
  who kept no test: ADR 0045.* The existing `R037_BothWindowsAskForTheDarkTitleBar` and the logger-name check of
  `LoggingTests` stay green.
- Docs: R-043 lists "a title bar that could not be darkened (at Debug, with the exception)";
  `logging.md`'s table gets a `DarkTitleBar.Apply` row; `window.md`'s sentence on `Apply`.

## Commit 2: Cleanup 1, `GetInt` (and `GetDouble`) read spaces only, invariant (ADR 0043)

- **Tests first**, each seen red:
  - `FitsHeaderTests.R060_GetInt_ACharacter0x09To0x0DBesideTheDigits_IsNoInteger` (theory, before
    and after the digits, 0x09 and 0x0D at least): -1 (today 100).
  - `FitsHeaderTests.R005_GetInt_ReadsASignTheSameInAnyCulture`: `BITPIX = -32` under a clone of
    the invariant culture whose `NegativeSign` is `~`, restored in a `finally`: -32 (today -1).
  - `FitsHeaderTests.R017_GetDouble_ATabBesideTheNumber_IsNoNumber`: `CD1_1` with a tab: null.
  - `WcsCopyTests.R060_Run_ADestinationWhoseNAXIS1SirilCannotRead_IsRefused` (theory, case "a tab
    beside the digits"): refused with the destination's R-060 line, the destination unchanged
    (today copied).
- **Code:** `GetInt`: `int.TryParse(value, NumberStyles.AllowLeadingSign,
  CultureInfo.InvariantCulture, out n)`; `GetDouble`: the same flags plus `AllowDecimalPoint` and
  `AllowExponent`; summaries say spaces only, invariant.
- **Docs:** R-060 ("not a whole number": a character other than the space beside the digits
  included, as Siril 1.4.4 refuses it, the first measurement, corrected in the Outcome);
  `fits-header.md`'s `GetInt` paragraph; ADR 0043;
  CHANGELOG `Fixed`, one line for commits 2 and 3.

## Commit 3: Cleanup 2, `KeywordOf` trims the end only (ADR 0043)

- **Tests first**, each seen red:
  - `FitsHeaderTests.R010_ReadFrom_AKeywordWithSpacesInFront_IsNotThatKeyword`: cards `SIMPLE`,
    `  NAXIS1= 100`, last `  END` (so each assertion fails on its own, as the 0xA0 test):
    `Keywords` is `SIMPLE`, `  NAXIS1`, `  END`; `Contains("NAXIS1")` false; `GetInt` -1.
  - `FitsHeaderTests.R015_ReadFrom_SimpleWithASpaceInFront_DoesNotLookLikeFits`: the "does not
    begin with SIMPLE" message.
  - The run theory of commit 2 gets the case "spaces in front of the keyword".
- **Code:** `card[..8].TrimEnd(' ')`; its summary: the keyword starts in column 1 and only its
  trailing spaces are padding.
- **Docs:** R-010 (only the space pads a keyword, from column 1: a card with a space in front of
  its keyword is not that keyword, as Siril reads it); `fits-header.md`'s `KeywordOf` paragraph.

## Commit 4: Cleanup 3, `RemoveCards` returns nothing (ADR 0044)

- **Code:** `public void RemoveCards(string key)`, its `<returns>` gone; the run unchanged.
- **Tests:** the three R016 tests rewritten because the return they read goes, asserting the same
  facts through the header: which cards went (`CardsOf` empty, `Contains` false), the others and
  their order (`Keywords`, `GetCard`), the CONTINUE cards gone with theirs; the third keeps
  `CardsOf`'s three cards checked explicitly. `R016_..._AndReturnsThemInOrder` renamed for what
  it checks. Shown able to fail with two mutations, taken out: only the first card of the run
  removed (CONTINUE cards left), only the first occurrence removed.
- **Docs:** `fits-header.md` ("and returns them" goes); ADR 0044.

## Commit 5: Cleanup 4, the write's `Pad` and the short branch go (ADR 0044)

- **Code:** the write loop writes `CardEncoding.GetBytes(card)`; `KeywordOf` is
  `card[..8].TrimEnd(' ')`, its `<param>` saying the card has 80 characters; `_cards` gets a
  comment: every card exactly 80 characters, read so by `ReadFrom`, padded by `Pad` in
  `SetValueCards` and `AddHistory`, the only places a card enters.
- **Shown:** the mutation `SetValueCards` without `Pad` run against the core suite before and
  after the change (before, the write padded the short card; after, the CR-028 length and
  padding tests catch it), the red counts in the entry; taken out.
- **Docs:** `fits-header.md`'s card model; ADR 0044.

## Commit 6: close the five entries

- The list: a `**Status:** fixed <commit>` line under CP-3 and under each of the four Cleanup
  bullets, with what was done and measured; Cleanup 3 says the double walk went with 2ed7ac1b.
- This plan saved under `docs/plans/`, with its outcome; the requirements' plan sentence.

## Verification

- `scripts/verify.ps1` green before each commit (the commit hook runs it too); each red test seen
  red first; each mutation seen red, then taken out.
- `dotnet test tests/CopyWcs.Tests --filter "FullyQualifiedName~R060|FullyQualifiedName~R010|FullyQualifiedName~R016"` for the loop.
- Then the two subagent reviews (the branch, then the fix commit alone), findings applied, the
  merge proposed to the owner; the memory note updated.

## Outcome (2026-11-24)

- Commits: c5f0ac15 (CP-3, R-043), d8ba5f1e (Cleanup 1, R-060, ADR 0043), c2e6b147 (Cleanup 2,
  R-010, ADR 0043 completed, superseding ADR 0010's trim at both ends), d7b6eb18 (Cleanup 3, ADR
  0044), c787e64e (Cleanup 4, ADR 0044 completed); the five entries closed in the commit that adds
  this file. Core tests 405 to 419, window tests 108; 421 core tests after the two reviews.
- What differed from the plan:
  - Commit 5's claim that the CR-028 tests would catch a short card held for `AddHistory` only.
    Measured with mutations: `AddHistory` without its `Pad`, 4 red while the write padded, 40
    without it; `SetValueCards` without its `Pad`, the same 2 `SetCard` tests before and after,
    since every other test hands it 80-character cards. So
    `R013_WriteWithDataFrom_ACardSetShortOrLong_IsWrittenAs80Bytes` was added, red under that
    mutation (ADR 0044).
  - `Loggers.Window`'s summary and `logging.md`'s list of loggers name the `Presentation/` pieces
    that use it (`DarkTitleBar`, `ScreenArea`, `ExternalLink`), which they had not since
    `ScreenArea` and `ExternalLink` took it.
  - The run theory of commits 2 and 3 builds the two NAXIS1 cards Siril refused with `(char)0x09`
    and plain spaces; the test file stays ASCII.
- **Review of the branch (2026-11-24):** no severity 1 to 3 defect in the code; five findings,
  each checked. Applied: R-060's line says "is missing" for a NAXIS1 present but unreadable, as it
  did for `'abc'`: the owner kept the line (the recommended option), ADR 0043's sentence that
  claimed otherwise corrected; .NET ignores NULs after the digits whatever the styles (measured
  on .NET 8.0.34) and Siril 1.4.4 loads a file whose NAXIS1 is `100` and a NUL, so the code stays,
  the docs say so and `R060_GetInt_ANulAfterTheDigits_IsIgnoredAsSirilReadsIt` pins it; the
  culture test renamed `R060_GetInt_ReadsASignTheSameInAnyCulture`, R-060 saying "in any
  culture"; `GetInt`'s `<returns>` and the CHANGELOG no longer cite Siril for the characters 0x0A to
  0x0D and 0xA0, which it was not measured on. Rejected: a surrogate pair in a card set through
  `SetCard` is not written one byte short; `Encoding.Latin1` writes it as `??`, 80 bytes for 80
  characters (measured on .NET 8.0.34).
- **Second review (592c3bb0 alone, 2026-11-24):** no severity 1 to 3, five of severity 4, all
  applied: the design note still cited Siril for 0x0A to 0x0D; `GetDouble` ignores NULs that end
  its number too, now said in its docs and pinned by `R017_GetDouble_ANulAfterTheNumber_IsIgnored`;
  R-060 and the note said "NULs after them ignored" where the code ignores only NULs that end the
  value (`100`, a space, a NUL is no integer, now in the NUL test); ADR 0043's Decision kept
  "nothing else" beside the NUL sentence and let the NUL rule read as the owner's choice, now a
  paragraph of its own saying it was the session's; this outcome's test count. Two rounds, the
  owner's usual limit.
- **Opus review at the owner's word (2026-11-24, max effort), applied in 8abbdb08:** one severity
  3. The first "tab before the digits" file given to Siril had the tab followed by spaces
  (`<tab>     100`), which Siril refuses; the tests used a tab right before the digits
  (`<tab>100`), which Siril reads as 100 (the review's probe through Siril's own cfitsio, then
  `siril-cli` on ten layouts: it also reads a line feed or a carriage return right before the
  digits, `100` and a NUL, and `100` followed by a space and a NUL, a tab or `abc`; it refuses
  `<tab> 100` and `100<tab>`). None of the 4,856 headers holds a NUL in a value or a value of two
  words. Put to the owner as a new question: spaces only, strict, the recommended option, so a NUL
  is refused too (`NumberText`), and the docs say where the rule is stricter than Siril. Also
  applied: `R017_GetDouble_ReadsANumberTheSameInAnyCulture` (GetDouble in the current culture was
  caught by no test, red now under that mutation alone); the NUL tests turned to refusals and
  renamed (`R060_GetInt_ANulBesideTheDigits_IsNoInteger`,
  `R017_GetDouble_ANulAfterTheNumber_IsNoNumber`); the run theory renamed
  `R060_Run_ADestinationWhoseNAXIS1HoldsMoreThanSpacesAndDigits_IsRefused` with four cases, two
  that Siril refuses and two it reads; ADR 0043 rewritten and renamed (its title no longer says
  "as Siril reads them"). Core tests 424, window tests 108.
- **Review of 8abbdb08 and 40d75edd (2026-11-24):** no severity 1 to 3, five of severity 4, all
  applied: ADR 0043 named "a character 0x09 to 0x0D right before the digits" among Siril's
  readings, where only a tab, a line feed and a carriage return were measured, and left out
  8e111768 among the outdated commit subjects; the CHANGELOG said a NUL before the digits had
  passed (only one after them did); the run theory, renamed
  `R060_Run_ANAXIS1WithMoreThanSpacesBesideItsDigitsOrSpacesBeforeItsKeyword_IsRefused`, had a name
  its keyword case did not fit; R-017 now says what a number is and that a tab or a NUL beside a CD
  value leaves the mirror check out, which ADR 0043's Consequences says too.
- **Third review, of the whole branch, at the owner's word (2026-11-25, Opus, max effort):** no
  severity 1; every measured claim reproduced (Siril on 21 layouts, astropy, .NET, the scan of
  the 4,856 headers, the test counts, the mutations of ADR 0044). Severity 2: R-010's promise that
  a card with a space in front of its keyword is neither copied, replaced nor dropped had no run
  test, two mutations of `WcsMetadataKeys` (the drop and the SIP match on trimmed keywords) leaving
  the 424 tests green; now `R010_Run_AKeywordWithSpacesInFront_IsNeitherCopiedNorReplacedNorDropped`,
  red under each. Severity 3: R-060 made `-100` a whole number, though the run refuses any negative
  and any value above 2,147,483,647 as no size; R-060, `run-and-console.md` and `fits-header.md`
  now say from 0 to 2,147,483,647, and
  `R060_Run_ANAXIS1BelowZeroOrAbove2147483647_IsRefusedWithForceToo` pins it, red for `-100` when
  the run tests for -1 alone. Severity 4: R-017 added to the requirements' plan sentence and to the
  CHANGELOG line, with what it costs the mirror check; CP-3's no-test reason said a test cannot
  arrange the failure, where a resolver can, though only in an order the tests do not promise, now
  ADR 0045; this plan's first measurement marked where it stands; the NUL test renamed
  `R060_GetInt_ANulInTheValue_IsNoInteger`, its summary saying which case the explicit check is
  for; the title bar's comment names the fifth sibling; ADR 0043 quotes Siril's two spaces and takes
  in the review's new Siril measurements (0x0B and 0x0C before the digits, a tab before a sign,
  `100<NUL>abc`, a line feed after the digits, `<NUL>100`, ` SIMPLE`, `  END`, CD cards with spaces
  in front). Core tests 427, window tests 108.
- **Review of d269ab50 at the owner's word (2026-11-25):** no severity 1. Severity 2: R-060's
  range was pinned for NAXIS1 alone, a mutation that checks NAXIS2 for -1 alone leaving the 427
  tests green; the theory, renamed
  `R060_Run_ASizeBelowZeroOrAbove2147483647_IsRefusedWithForceToo`, has NAXIS2 cases now, red under
  it. Severity 3: the two design notes did not give the upper bound the bullet above says they
  gave, now they do; and ADR 0045's reason against a process of its own was untrue: a resolver set
  on the window's assembly needs no seam (the review's probe, run again here), so a test project
  of its own could test the line. The plan's reason, rewritten in place by d269ab50, is restored
  and marked, and the choice goes to the owner: ADR 0045 proposed. Severity 4: ADR 0043's rejected
  alternative and its not-measured list claim no more than was measured, `100<NUL>abc` moved to
  the NUL case, and Siril leaves the spaced CD cards out of the file it saves, where it was said to
  ignore them; the requirements' plan sentence names the change of 2026-11-25 to R-060;
  `GetInt`'s `<returns>` says a NUL anywhere; two notes rewrapped. Core tests 429, window tests
  108.
- **The owner's answer (2026-11-25):** no test for the title bar's line, the recommended option;
  ADR 0045 accepted. The merge into `main` asked and given the same day.
