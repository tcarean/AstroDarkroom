# 0045. The title bar's log line has no test of its own

Date: 2026-11-25
Status: proposed

## Context

CP-3 of the review of 2026-11-16 (ADR 0017) found `DarkTitleBar.Apply`'s two catches silent: a
window manager that cannot be called left no line in the log. The fix copied AstroDarkroom's
lines, the copy's source (ADR 0007): one catch of `DllNotFoundException` or
`EntryPointNotFoundException` writing `the title bar cannot be darkened on this system` at Debug,
with the exception, on the `Window` logger. AstroDarkroom's, LightsCheck's, DarksCheck's,
FlatCheck's and AstroPhotoAnalyzer's copies write the same line, and none of them tests it.

The line is written only when `dwmapi.dll` is missing or lacks `DwmSetWindowAttribute`, which a
Windows 10 machine never shows. A test can make the call fail without touching `DarkTitleBar`: a
`NativeLibrary.SetDllImportResolver` that a host set on another assembly, before that assembly's
first call, made its `[LibraryImport("dwmapi.dll")]` throw `EntryPointNotFoundException` (probes
of the reviews of the branch on 2026-11-25, the second run again for this ADR). The resolver is
asked until a binding succeeds, and not again once one has. The window tests share one process,
and the first of them to show a window binds the call, so a test there would pass or fail by the
order the tests run in. A test project of its own runs in a process of its own (`dotnet test`
gives each test project its own host), where the resolver can be set before any window is shown.

The plan of the branch, approved by the owner on 2026-11-24, gave as its reason for no test that a
test process on Windows 10 cannot arrange the failure. The last fact contradicts it, so the choice
goes back to the owner (the kit's rule "Questions to the owner").

## Decision

Proposed: the line has no test of its own. `R037_BothWindowsAskForTheDarkTitleBar` still checks
that both windows ask for the dark bar, and `NoLogLineGoesThroughTheTranslation` that the logger
is declared the one way and the line is not translated.

## Alternatives rejected

- **A test project of its own**, proposed for rejection, the owner's call: it would set the
  resolver on the window's assembly, show a window off screen and check the Debug line, with no
  seam in `DarkTitleBar`. It costs a third test project, its build and its host in every gate run,
  for one Debug line that five siblings write and none tests.
- **A resolver in the shared test process**: the test would depend on running before every window
  test, which xUnit does not promise.
- **A seam in `DarkTitleBar`**, a delegate the test replaces: this copy would differ from its five
  siblings, and ADR 0007 has a copied piece improved in its siblings first, for one Debug line.

## Consequences

A change that drops the line or its exception passes the gate; it is caught by reading the copy
against AstroDarkroom's. R-043 lists the line and `logging.md` has its row. If the owner chooses
the test project, this ADR is rewritten for it before the branch is merged.
