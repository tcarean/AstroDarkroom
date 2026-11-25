# 0045. The title bar's log line has no test of its own

Date: 2026-11-25
Status: accepted 2026-11-24

## Context

CP-3 of the review of 2026-11-16 (ADR 0017) found `DarkTitleBar.Apply`'s two catches silent: a
window manager that cannot be called left no line in the log. The fix copied AstroDarkroom's
lines, the copy's source (ADR 0007): one catch of `DllNotFoundException` or
`EntryPointNotFoundException` writing `the title bar cannot be darkened on this system` at Debug,
with the exception, on the `Window` logger. AstroDarkroom's, LightsCheck's, DarksCheck's,
FlatCheck's and AstroPhotoAnalyzer's copies write the same line, and none of them tests it.

The line is written only when `dwmapi.dll` is missing or lacks `DwmSetWindowAttribute`, which a
Windows 10 machine never shows. A test can make the call throw: a
`NativeLibrary.SetDllImportResolver` set before the first call made the same `[LibraryImport]`
throw `EntryPointNotFoundException` in a probe of the third review of the branch, on 2026-11-25.
But the call is bound once per process, at the first window a test shows, and the window tests
share one process, so such a test would pass or fail by the order the tests run in.

## Decision

The line has no test of its own. `R037_BothWindowsAskForTheDarkTitleBar` still checks that both
windows ask for the dark bar, and `NoLogLineGoesThroughTheTranslation` that the logger is declared
the one way and the line is not translated. The owner approved it with the plan of the branch on
2026-11-24; this ADR was written after the third review of the branch found it only in the plan
and the review list.

## Alternatives rejected

- **A resolver in the shared test process**: the test would depend on running before every
  window test, which xUnit does not promise.
- **A seam in `DarkTitleBar`**, a delegate the test replaces: this copy would differ from its five
  siblings, and ADR 0007 has a copied piece improved in its siblings first, for one Debug line.
- **A process of its own**, as ADR 0040 tests what only a separate console shows: the window
  would need a way to be handed the resolver, the same seam.

## Consequences

A change that drops the line or its exception passes the gate; it is caught by reading the copy
against AstroDarkroom's. R-043 lists the line and `logging.md` has its row.
