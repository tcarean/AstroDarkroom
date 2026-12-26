# 2026-12-26 Build PhotoRenamer: the core, then the window

## Context

The owner asked for a small WPF application that puts the day or a text in front of the names of
the photos in a folder, in the order mockup, requirements, review, plan, code. The kit skeleton,
the mockup (`docs/mockups/window.html`) and the requirements are on
`feature/Start-PhotoRenamer-from-the-kit`; the owner accepted R-001 to R-016 and ADRs 0001 to 0007
on 2026-12-26. This plan turns them into code. When it is done, all 16 requirements are
`implemented`, each with tests named after it, and the program runs from a published folder.

## Where it runs

1. This plan is saved as `docs/plans/2026-12-26-build-the-core-and-the-window.md` and committed on
   `feature/Start-PhotoRenamer-from-the-kit`, which is then proposed for merge into `main`.
2. The build is a session of its own, opened in `E:\Photografie\Code\PhotoRenamer` after that merge.
   Reason: the session that wrote the specs started in an empty folder, so the project's
   `CLAUDE.md`, permissions and hooks were never loaded in it. Its worktree:
   `.claude/worktrees/Build-the-photo-renaming-window` on `feature/Build-the-photo-renaming-window`.

## What is reused

`WCS_Copy` (CopyWcs) is the closest neighbour: one small window, the same layout, nullable on,
.NET 10. Its pieces are copied and adapted, as the siblings do among themselves; each copy says in
its header where it comes from. No shared library.

| Piece | From |
| --- | --- |
| `Language/Ui.cs`, `Language/LanguageArgument.cs` | `WCS_Copy/src/CopyWcs.Core/Language/` |
| `Logging/LogSetup.cs`, the general half of `LogText.cs` | `WCS_Copy/src/CopyWcs.Core/Logging/` |
| `LicenseInfo.cs`, `ThirdParty.cs` | `WCS_Copy/src/CopyWcs.Core/` |
| `DarkTitleBar`, `TExtension`, `Mvvm`, `AppIcon`, `ScreenArea`, `WindowFit`, `ExternalLink` | `WCS_Copy/src/CopyWcs.Wpf/Presentation/` |
| `AboutWindow`, `App` start and exit, the close held during a run | `WCS_Copy/src/CopyWcs.Wpf/` |
| `Theme/Dark.xaml` | `FlatCheck/FlatCheck.Wpf/Theme/Dark.xaml`, only the styles used; the radio button from CopyWcs |
| The .NET licence texts in a self-contained publish | `AstroDarkroom/src/AstroDarkroom.Wpf/AstroDarkroom.Wpf.csproj`, target `PublishDotnetLicenceTexts` |
| `LogCapture`, `LogFiles`, `TempWorkspace`, `StaFixture`, `RomanianByDefault`, the render and binding-error helpers | `WCS_Copy/tests/` |

## The shape

`src/PhotoRenamer.Core` (internal, no UI) decides everything; `src/PhotoRenamer.Wpf`
(`PhotoRenamer.exe`) shows it.

- `Photos/PhotoFolder` lists a folder once: the photos by extension, the `.xmp` files tied to
  their photo, the counts of the rest (R-002, R-009).
- `Photos/PhotoDateReader` gives a photo's date and where it comes from, in the order of R-003.
  The only file that names a `MetadataExtractor` type.
- `Renaming/Prefix` is the day or a text, with the check of a typed text and the "already has it"
  test (R-004 to R-006).
- `Renaming/RenamePlan` turns photos and a prefix into rows: new name, status, order, counts
  (R-007). No disk access, so typing in the field recomputes it at once.
- `Renaming/Renamer` carries out a plan and puts names back (R-008 to R-010).
- `Texts` words every status, count and message, both languages, with the Romanian `de`.

How a rename stays safe: `File.Move` without overwrite, which Windows refuses when the new name
exists, whatever the list said a moment earlier. The photo goes first, then its `.xmp` files; if
one of those fails, what was renamed of that photo gets its old name back and the row says why.
Each rename is logged as it happens, so the log is complete even after a crash.

The list is the theme's `ListBox` with one grid per row under a fixed header, which draws only the
visible rows. Reading and renaming run off the window's thread, with progress and a stop.

## Steps, one commit each, the gate green at every one

1. **Foundations.** Language, log, licence and component list, `THIRD-PARTY-NOTICES.md`; packages
   `NLog` and `NLog.Targets.AtomicFile` 6.2.2. Tests: R-011 (the argument and the counts), R-015
   (place, rolling, level, two writers at once).
2. **Photos and dates.** `MetadataExtractor` 2.9.3 with its notices: Apache-2.0, and `XmpCore` under
   Adobe's BSD 3-clause terms (checked on 2026-12-26: the package has no licence file, its README
   names Adobe's licence, and Adobe declares its Java library BSD). Tests on small JPEG and TIFF
   files that the tests write themselves, with each EXIF field present, blank, zero or damaged:
   R-002, R-003, and the pairing half of R-009.
   Then V-001 in `docs/validation.json`: about 12 real files (NEF, CR2, ARW, JPG with a capture
   date, with `DateTime` only, with none, one with its `.xmp`), copied, never moved, to
   `E:\Photografie\Astro\code-testdata\PhotoRenamer`, listed in the manifest with their hashes and
   the date and source each must give.
3. **Names.** `Prefix` and `RenamePlan`. Tests: R-004 (23:50 and 00:05), R-005, R-006, R-007, and the
   mockup's folder of 31 photos giving its exact summary, `27 se redenumesc (1 cu data nesigura)`.
4. **Renaming.** `Renamer`, in temp folders only. Tests: R-008 (contents and modified date
   unchanged, a taken name, a file held open, one gone, a stop between photos), R-009 (both or
   neither), R-010 (everything back; a name taken meanwhile), and R-016's lines.
5. **The window.** `App`, `MainWindow`, `MainViewModel`, `AboutWindow`, the theme, the icon drawn by
   `Icon/make_icon.py` after the mockup's sketch, ADR 0008 (the window is a thin adapter, the
   siblings' pieces are copied). `tests/PhotoRenamer.Wpf.Tests`: R-001, R-012, R-013, every state of
   the mockup rendered in both languages with no binding error, no Romanian word in English, every
   text fitting at 900 x 560, a close held while a photo is being renamed.
6. **Documents.** Design notes `photos-and-dates.md`, `renaming.md`, `window.md`, `logging.md`; the
   README as the user guide (rename before importing into Lightroom; only file types read from a
   real file are claimed); `CLAUDE.md` with the run commands and the layout, its "State" paragraph
   removed; `docs/skills.md`; the CHANGELOG; the statuses.

After step 6 the session stops and says that the first code review is next, as the owner's global
rule asks. Then the review, its fixes, a review of the fixes, and the merge proposal.

## Verification

- `scripts/verify.ps1` at every commit; `dotnet test --filter "Category=Validation"` for V-001.
- The renders of step 5, saved as PNGs and compared by eye with the mockup, state by state.
- End to end, on a **copy** of a real folder in temp, from a published build: rename by day, run
  again (nothing to rename), put back, rename with `sesiunea1`, one photo held open by another
  program. Before and after each, the SHA-256 and the modified date of every file are compared:
  only names may differ. Then the log is read for errors.
- The live window is driven only while the owner is not using the PC; otherwise the owner tries it.

## Not in this plan

What `docs/requirements.md` lists under "Not in this version", a version bump, a release, and a
manual in the wiki.

## What deviated

- R-010 did not say what the window shows when some old names cannot be put back. It says so now
  (ADR 0009, which the owner accepted after the code reviews).
- `RunClock` was not taken from CopyWcs: the reading and the rename each write their own time.
- The names of the real `.CR3`, `.RAF`, `.PEF` and `.ARW` files are those of samples from raw.pixls.us that
  were on the PC already; V-001 has 12 photos and one `.xmp` file. No `.heic`, `.dng`, `.nrw`, `.orf`,
  `.rw2` or `.srw` was at hand, so the README does not claim them.
- The window's columns are not the mockup's proportions: the last one is as wide as the widest status,
  so that every text is whole at 900 x 560.
- The progress view comes up only after a quarter of a second.
- End to end, 2026-12-26, on copies of 11 real photos and one `.xmp` file, from the published build, the
  window driven through UI Automation while the PC had been idle for over five minutes: every step of
  "Verification" gave only changed names, and the log held one warning, the photo held open on
  purpose. The program was given its folder on the command line: Windows' folder dialog was not
  tried, nor the message box of a bad `--lang`.
