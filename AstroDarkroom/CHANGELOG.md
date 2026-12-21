# Changelog

All notable changes to this project. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/);
versions follow [SemVer](https://semver.org/). The version number itself lives in `Directory.Build.props`
and is the version of the whole Astro Darkroom suite (ADR 0002).

## [Unreleased]

### Changed

- The launcher and every tool of the suite run on .NET 10, supported until November 2028, instead
  of .NET 8, whose support ended on 2026-11-10 (the kit's ADR 0040).

## [1.0.0] - 2026-11-29

### Changed

- F1 no longer opens "Despre": the about window opens from its button only (R-021, ADR 0030).
- The launcher says that FlatCheck alone needs Siril (R-009, ADR 0024): the line under the
  subtitle reads "Three tools read a Siril session folder; only FlatCheck needs Siril 1.4.4 or
  newer.", and "Despre" says that the other tools run without Siril and that ImageVisualCompare
  and AstroPhotoAnalyzer open image files from any program.
- "Despre" no longer calls Adobe's lens profiles optional (R-009, ADR 0023): its requirements
  ask for them before FlatCheck's first run, name the free Adobe DNG Converter first, say that
  without them FlatCheck compares the vignetting only with lensfun's less reliable profiles, and
  point at the steps in FlatCheck's manual in the wiki.
- The launcher's main window shows the copyright, `Copyright (C) 2026 Tudor Carean`, at the
  left of its bottom bar, where the folder it runs from and the release's date were (R-019,
  ADR 0018); the folder is still in the log, the date in "Despre", with the components'
  versions.
- The launcher says what its tools do, for someone who does not know them (R-001, ADR 0017):
  the subtitle, in two lines, that they take a night from its frames to the print, in the order
  they are used, and each row, in at most two lines, what its tool checks or does;
  AstroPhotoAnalyzer's, for example, says that it simulates the paper, checks the blacks against
  the paper's limits, helps edit the curves and soft-proofs with the paper's ICC profile. The
  window is seven lines taller.
- The READMEs say that FlatCheck reads Lightroom Classic's and Lightroom's own profile folders
  too (FlatCheck ADR 0066): the root README's Lightroom row says "yes" and names
  `C:\Program Files\Adobe\<app>\Resources\LensProfiles\1.0`.
- The suite's zip and its `.sha256` are attached to the GitHub Release of the tag
  `astrodarkroom-vX.Y.Z` instead of being shared from Google Drive (ADR 0015): the root README,
  the repository's front page on GitHub, links `releases/latest`, and neither README keeps a
  table of versions.

### Added

- A **Help** (**Ajutor**) button in the launcher's bottom bar, a question mark on a blue disc
  before the word, opens the launcher's manual in the browser at its section on the window
  (`https://github.com/tcarean/AstroDarkroom/wiki#the-window`); F1 does the same (R-021,
  ADR 0030).
- The launcher checks at start for Microsoft's Visual C++ v14 runtime (x64), which LibRaw's
  DLLs need and the suite does not ship (R-018, ADR 0016): when Windows cannot load it, missing
  or too old, the main window says that DarksCheck, FlatCheck and LightsCheck cannot read camera
  raw files until its latest version is installed, with Microsoft's download link, and the log
  says which DLLs are missing; the window asks again each time it is activated, so the warning
  goes once the runtime is installed. "Despre" and the READMEs name the runtime among the
  requirements (R-009).
- A diagnostic log, for bug reports (R-011 to R-014, ADR 0012): the launcher writes
  `log\AstroDarkroom.log` beside `AstroDarkroom.exe`, in the same `log` folder as the tools'
  logs (or under `%LOCALAPPDATA%\AstroDarkroom\log` when that folder cannot be written), at most
  5 files of 1 MiB each, rolled by NLog. It holds the version, the arguments, the machine and the
  runtime, what `release.json` says or why it could not be read, the language setting read and
  written, the tools present and missing, the window's size and screens, each language switch,
  each tool opened with the process it became or the error, "Despre", and every exception with
  its stack, those the launcher recovers from included (not the log's own probes, whose outcome
  is in the line they serve, nor a failure of the log itself, which has no log to go to). The
  log's own words are English whatever the language. `ASTRODARKROOM_LOG=off|fatal|error|warn|info|debug|trace` sets the
  level, Debug by default.
- "Despre" lists the component written by others the launcher now ships, NLog, with its role,
  licence, copyright line and address, under "Third-party components" / "Componente terte"
  (R-015, ADR 0013); `THIRD-PARTY-NOTICES.md` holds its licence's whole text.
- The suite folder carries the licences of everything in it that others wrote (R-017, ADR 0014):
  `THIRD-PARTY-NOTICES.txt`, beside `AstroDarkroom.exe`, gives for NLog, Sdcb.LibRaw, LibRaw and
  the three libraries it calls (libjpeg-turbo, Little CMS, zlib), ImageSharp, Unicolour, the
  lensfun database, the Lynds catalogue and .NET with WPF the programs that ship each, its
  copyright notices and its licence's whole text, with those of the code of others it contains,
  and LibRaw's section links what its DLL was built from (LibRaw 0.21.1, LibRaw-cmake, vcpkg's
  port); `DOTNET-LICENSE.txt` and
  `DOTNET-THIRD-PARTY-NOTICES.txt` are the .NET runtime's own, copied from the runtime pack the
  suite is built with. "Despre" points at `THIRD-PARTY-NOTICES.txt` beside the program.
- Each row of the launcher shows its tool's own icon, dimmed when the tool is missing from
  the suite folder (R-010, ADR 0011); the icons are copies of the components' files, kept
  equal to them by `SuiteTests`.
- CopyWcs is the sixth tool of the suite (R-001, ADR 0010): its window, `CopyWcs.Wpf.exe`, is
  published into the suite folder from `../WCS_Copy`, and the launcher lists it between
  ImageVisualCompare and AstroPhotoAnalyzer and opens it in its own language, like the others.
- The launcher says what the suite needs (R-009, ADR 0007): one line under the title and a
  "Cerinte" / "Requirements" card in "Despre" with the Siril session folder, Siril 1.4.4 or
  newer, and, optional for FlatCheck, Adobe's lens profiles with the programs that install
  them; the same in `README.md`.
- The language buttons carry their flag, drawn as vectors (ADR 0007).
- The launcher speaks English or Romanian (R-006..R-008, ADR 0006): two buttons in the bottom
  bar switch every text at once, English at a first start, the choice remembered in
  `%LOCALAPPDATA%\AstroDarkroom\settings.json`; a tool opened from the launcher starts in the
  launcher's language (`--lang=ro` / `--lang=en`).
- The launcher, `AstroDarkroom.exe` (R-001..R-004): one row per tool of the suite, in workflow
  order, with its Romanian title and description, its version from `release.json` and a
  "Deschide" button, disabled with the missing file's name when the tool's window is not in
  the folder; "Despre" (F1) with the suite's version, the licence and every component's
  version. Both windows have a dark title bar, like the tools' (ADR 0004).
- The suite's release (ADR 0002): `kit.json` publishes the launcher and the windows of the five
  tools (DarksCheck, FlatCheck, LightsCheck, ImageVisualCompare, AstroPhotoAnalyzer)
  self-contained for win-x64 into one flat folder, `artifacts/<version>/`, with `release.json`
  and the zip `AstroDarkroom-<version>-win-x64.zip` and its `.sha256` in `artifacts/`. The
  consoles stay in the tools' own releases: their base runtime and the windows' desktop runtime
  carry three DLLs of the same name with different bytes. `SuiteTests` keeps the catalogue,
  `kit.json` and the components' frameworks and package versions in step.
- `README.md`, in English (ADR 0009), has a "Download" section: each version's zip is shared
  from the owner's Google Drive, with its link and SHA-256 in a table, and the command that
  checks the hash (ADR 0005); the repository's root `README.md`, its Bitbucket front page,
  repeats the latest row and says how to build the suite from a checkout (ADR 0008).
- The project, started from `ClaudeCodeStarterKit` on 2026-10-25 as the launcher and the
  release of the Astro Darkroom suite (ADR 0001).

### Changed

- The "unreleased changes" note is no longer shown, in the rows or in "Despre";
  `release.json` keeps its `unreleased` key (ADR 0007).

### Fixed

- The main window fits the screen it opens on (R-020, ADR 0028; CR-005): it is no taller than
  that screen's work area, its rows scroll between the top bar and the bottom bar when they need
  more room, with the mouse wheel or by moving through the buttons with Tab, and the cards keep
  their width beside the scroll bar. At 848 units it was taller than the screen of a 1080p
  laptop at 125 % or 150 % scaling, where the language selector, the About button and, at
  150 %, the last tool were off the screen.
- In a suite taken out of a downloaded zip, Windows no longer asks again at the first start of
  each tool: after its question for `AstroDarkroom.exe`, the launcher starts the tools directly,
  not through the shell (R-003, ADR 0027; CR-003).
- A `release.json` or a `settings.json` whose text holds a `\u` escape that is half of a
  surrogate pair (a hand edit, a cut emoji escape) no longer stops the launcher at start: the
  file gives nothing, as any other file that cannot be read, and the log says so at `WARN`
  (R-004, R-007; CR-002 of the code review).
- In Romanian the row of FlatCheck says `vignetarea`, as "Despre" and FlatCheck's own window
  do; it said `vinietarea` (R-001, ADR 0026; CR-004).
- "Despre" fits the screen it opens on (R-016, ADR 0013): it is no taller than that screen's
  work area, its cards scroll, with a dark scroll bar, the mouse wheel or the arrow, page, Home
  and End keys, when they need more room, and the Close button stays in view under them. It used
  to be as tall as its content, whose bottom, with the Close button, could run past the bottom of
  a small screen.

### Internal

- NLog 6.2.2 and NLog.Targets.AtomicFile 6.2.2 are the launcher's first packages, at
  FlatCheck's and LightsCheck's version, so the suite folder keeps one copy of each DLL;
  `SuiteTests` now compares the launcher's lock files with the components', and the test
  project targets `net8.0-windows`, so its tests load the build of the atomic target the window
  ships (ADR 0012).
