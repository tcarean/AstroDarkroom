# 0041. The window's file dialogs are shown through a seam, and its start is left to the tests of its parts

Date: 2026-11-23
Status: accepted 2026-11-23

## Context

The review of 2026-11-16 listed, in CR-030, the window's code that no test ran: the two
`async void` handlers behind Preview and Copy, the three Browse handlers and `App.OnStartup`.

- **Preview and Copy** call the view-model's `Preview()` and `Copy()`, which the tests drive
  directly; a `Click` raised on the button runs the handler as a click does, with no change.
- **Browse** shows a modal `OpenFileDialog` or `SaveFileDialog` over the window, then puts the
  path picked in its box and writes a log line, or writes the line of a dialog closed without a
  file. A modal dialog blocks the test's thread until a person closes it; a probe that drove the
  dialogs on a desktop of its own, written for CR-006 on 2026-11-18, ran once, and every build of
  it after was blocked by the PC's security software, which is not worked around (ADR 0023).
  The dialogs' factories `OpenDialog` and `SaveDialog` are tested
  (R-051); what the handlers do with the answer was not.
- **`App.OnStartup`** shows the window, says a `--lang` value not understood in a message box,
  writes the start line and fills the boxes. A process has one `Application`; the tests' is the
  plain one `StaFixture` builds on its thread with the theme, since `App`'s constructor reads the
  real command line and configures the log (ADR 0009). Each part `OnStartup` calls is tested:
  `Parse`, `StartLine`, `ForceInvariantNumbers`, `MainWindow.Start`,
  `LanguageArgument.BadValueMessage`.

The window already replaces two things a test cannot let run: `OpenAbout`, the About window
shown modal, and `OpenAddress`, the browser.

## Decision

1. **A seam for the dialogs.** `MainWindow.ShowFileDialog`, a `Func<CommonDialog, Window,
   bool?>` set to `dialog.ShowDialog(owner)`, shows each Browse dialog; a test replaces it with
   one that sets the dialog's `FileName` and answers yes, or answers no. The three handlers are
   otherwise unchanged.
2. **The clicks.** The tests raise `Click` on the window's Preview, Copy and three Browse
   buttons, which runs a button's handler as a person's click does, but whether the button is
   enabled or not; the Preview and Copy test reads the two buttons' enabled state apart.
3. **`OnStartup` runs in no test.** Its parts are tested; how it orders them (the window shown
   before the message box, the warning line before it, the start line before the boxes are
   filled) is read, not run.

The owner chose this on 2026-11-23, the recommended option.

## Alternatives rejected

- **A seam for `OnStartup` too**: its body moved into a method that takes the message box as a
  delegate. Considered with the owner; the order of five calls, each tested, does not need the
  move.
- **No seam, the Browse handlers left untested.** Their log lines and what they put in the boxes
  would stay seen only in runs by hand.
- **A dialog driven on a desktop of its own.** Blocked by the security software after one run;
  never worked around.

## Consequences

`R043_EachBrowseButtonPutsThePickedFileInItsBoxAndLogsIt` and
`R031_PreviewAndCopyClickedRunTheCore` run the five handlers. The dialogs a person sees are those
`OpenDialog` and `SaveDialog` make, shown over the window as before.
