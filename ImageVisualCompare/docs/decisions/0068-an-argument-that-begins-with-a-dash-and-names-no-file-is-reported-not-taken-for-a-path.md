# 0068. An argument that begins with a dash and names no file is reported, not taken for a path

Date: 2026-11-23
Status: accepted 2026-11-23

## Context

The command line has one option, `--lang` (R-100); every other argument is a candidate for the
pair (R-002), and a path that does not exist falls through to the open dialogs in silence. The
review of 2026-11-13 listed what follows as CR-023 (`docs/review/2026-11-13-code-review.md`):
`ImageVisualCompare.Wpf.exe -lang=ro A.png B.png`, with one dash, or `--language=ro`, or a
`–lang=ro` whose dash a document turned into an en dash, takes the option for image A's path.
That file does not exist, so the interface stays English and the dialogs ask, and nothing on
screen says why; only the log does. R-102 exists to say such a mistake, for a `--lang` whose
value is unknown, and says nothing of an option misspelt.

The owner chose on 2026-11-23, of three: report such an argument as R-102 reports a language;
the same, and report a path that does not exist too; leave it as specified.

## Decision

- An argument whose first character is `-`, one of the hyphens and dashes U+2010 to U+2015, or
  the minus sign U+2212, that is not `--lang` or its value and that names no existing file, is
  an unknown option (R-103). `StartupArguments.Parse` sets it aside, not among the paths, so the
  rest of the line works as without it: `-lang=ro A.png B.png` opens A and B, in English.
- The main window says so before the open dialogs or the pair, after R-102's message when there
  is one: `Unknown option`, one line for each such argument, then the one option there is, in
  the interface's language, which `--lang` may have chosen correctly on the same line.
- Whether an argument names a file is asked of the file system by `App.ApplyCommandLine`, which
  hands `File.Exists` to the parser; Core reads no file.

## Alternatives rejected

- **Reporting a path that does not exist too.** It would also say `/lang:ro` and a mistyped
  file name, but turns R-002's quiet fall-through into a message at every start with a stale
  path, and the dialogs that follow already show that no pair was given.
- **Leaving it as specified.** R-002 does say a missing path falls through; but the user who
  typed an option almost right sees an English interface and two dialogs with no reason given.
- **Taking a near spelling (`-lang`, `–lang`) for `--lang`.** The owner was not offered it: it
  would guess at what was meant, and a guess the user cannot see is the defect being fixed.

## Consequences

- `/lang:ro` is still a path, missing, and falls through in silence: a path may begin with `/`
  on Windows (the root of the current drive).
- A file whose name begins with a dash stays a path when it exists; when it does not, it is
  reported as an option, which says the same thing a missing path would: it was not used.
- Guards: `StartupArgumentsTests.R103_*` (the dashes, the order, a file, the value after
  `--lang`) and `UiTextTests.R103_*` (both wordings, the start-up keeping the pair after the
  option, the window's two messages in their order). The real start-up dialog is to be seen by
  launching (ADR 0026).

Source: docs/review/2026-11-13-code-review.md (CR-023);
src/ImageVisualCompare.Core/StartupArguments.cs; src/ImageVisualCompare.Wpf/App.xaml.cs;
src/ImageVisualCompare.Wpf/MainWindow.xaml.cs.
