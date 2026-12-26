# PhotoRenamer

PhotoRenamer is a small WPF window that puts a prefix in front of the names of the photos in one
folder copied from a camera: the day each photo was taken, as Android phones write it
(`20260812_DSC_0142.NEF`), or a text the user types (`sesiunea1_DSC_0142.NEF`). A photo that
already has the prefix keeps its name. It shows every new name before it changes anything. It
does not edit, move, copy or sort photos, and it has no console.

State on 2026-12-26: the kit is in place, the owner accepted the requirements and the mockup and
approved `docs/plans/2026-12-26-build-the-core-and-the-window.md`. No step of it is built yet:
there is no window. Its last step removes this paragraph.

## Commands

- Gate (what pre-commit, pre-merge-commit and the Claude commit hook run):
  `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1`
- Fast loop, no tests: `... scripts/verify.ps1 -SkipTests`
- Build: `dotnet build PhotoRenamer.sln -c Release --nologo`
- Test: `dotnet test PhotoRenamer.sln -c Release --nologo`
- One test: `dotnet test PhotoRenamer.sln --filter "FullyQualifiedName~R014"`
- Format: `dotnet format PhotoRenamer.sln` (check only: `--verify-no-changes`)
- Test data hashes after an intentional fixture change: `scripts/check-testdata.ps1 -Update`
- Design notes a branch touched (the index and Covers paths are a gate step):
  `scripts/check-design.ps1 -Since main`
- Take the kit's shared folders and settings keys after a change there: `scripts/sync.ps1`
  (`-Check` only compares)

## Layout

- `src/PhotoRenamer.Core/` - all logic. No Console, no UI, no entry point: a compile boundary.
  Today it holds the version and the copyright only.
- `tests/PhotoRenamer.Tests/` - the requirement tests (`R###_...`) and the repo rules
  (`RepoInvariantTests`, `LicenseHeaderTests`, `VersionTests`). `tests/testdata/` holds only the
  manifest.
- `docs/mockups/` - the window's mockup, one HTML page to open in a browser. A picture of the
  requirements for the review, not their source: where the two differ, the requirements win.
- `docs/requirements.md` - the behaviour, with IDs. Source of truth. `docs/decisions/` - ADRs.
  `docs/validation.md` + `.json` - no measured figures yet. `docs/design/` - the design notes.
  `docs/plans/` - approved plans. `README.md` - the user documentation, English.
- `kit.json` - what the kit's scripts, skills and agent need to know about PhotoRenamer.
  `docs/skills.md` - PhotoRenamer's additions to the kit's skills. `scripts/`, `.claude/skills/`,
  `.claude/agents/`, `.claude/rules/kit/` and the process keys of `.claude/settings.json` are the
  kit's, the same here (the kit's ADRs 0017, 0018 and 0028).
- The process rules are the kit's, in `.claude/rules/kit/process.md`; PhotoRenamer's own are in
  this file. The reasons behind the process are in `GHID.md` in the kit folder
  `ClaudeCodeStarterKit` beside this project in the `photo` repository (for people, not loaded).

## Rules

The process rules every project made from the kit follows are in `.claude/rules/kit/process.md`,
loaded with this file (the kit's ADR 0028). These are PhotoRenamer's own; one that extends or
varies a kit rule names it.

- **Core has no UI.** `PhotoRenamer.Core` never references Console, WPF, file dialogs or anything
  with a UI. It decides every new name and every status; the window shows them.
- **The user's photos are never at risk.** No code path overwrites, deletes, moves to another
  folder or opens for writing a photo or its `.xmp` file; the only change is the name. Tests work
  on files they make in a temp folder, never on real photos.
- **Two interface languages, English everywhere else** (varies the kit's rule "Languages", ADR
  0002). Every text the user sees in the window is a pair `T("english", "romana")`, the Romanian
  without diacritics. The diagnostic log, `README.md`, code, comments, tests, docs, commits and
  the CHANGELOG are English; the Romanian wordings, and the tests, docs and mockups that quote
  them, are the one exception.
- **License headers.** Every source file (`.cs`, `.xaml`, `.py`) starts with the GPL notice
  (R-014, `LicenseHeaderTests`).
- **Package notices** (extends the kit's rule "Packages"). A package the program ships also needs
  a section in `THIRD-PARTY-NOTICES.md`, with its licence's compatibility with the GPLv3 argued,
  and a line in the About window (R-013).

## Workflow

The kit's workflow in `.claude/rules/kit/process.md` applies. PhotoRenamer adds:

- A release is tagged `photorenamer-vX.Y.Z`.
- The main checkout of the kit's rule "Worktrees" is the shared checkout `E:\Photografie\Code`.

## Read before touching

`docs/design/README.md` maps every area to its note. Read the note before editing that area.

## Style

- `.editorconfig` and the analyzers enforce style at build time; do not restate style here.
- Nullable enabled, warnings are errors, `AnalysisLevel` latest-recommended. Fix, do not
  suppress, unless the suppression carries a comment with the reason.
