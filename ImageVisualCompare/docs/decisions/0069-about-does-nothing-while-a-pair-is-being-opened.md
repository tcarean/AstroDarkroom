# 0069. About does nothing while a pair is being opened

Date: 2026-11-23
Status: accepted 2026-11-23

## Context

While a pair is being opened, an image changed or the display mode switched, the loading overlay
covers the whole window and stops the mouse, but not the keyboard (R-006). ADR 0036 made a
second open do nothing then, and the change of one image and the switch of mode check the same
field, `_opening`. The review of 2026-11-13 listed About as the one action left out, CR-024
(`docs/review/2026-11-13-code-review.md`): Tab to `About` and Space during a load open its modal
window, and the load then ends inside About's modal loop. On success the pair appears behind
it; on a failure the message is a second modal dialog of the same window, then the file dialogs
ask, and cancelling them with no pair shown closes the main window with About still open. The
entry's direction was to ignore the click while a pair is being opened, as the other three flows
do; it was confirmed by reading, with no run on screen.

## Decision

- While `_opening` is set, `About` does nothing and writes one `Debug` line,
  `About asked while a pair is being opened: ignored` (R-072).
- Help and F1 stay allowed during a load (R-066): they open the browser at the section of the
  loading veil, and leave no window of this program in front of the load.

## Alternatives rejected

- **Disabling the toolbar during a load.** Every button would grey out for the second or two a
  decode takes, the focus would leave a disabled button, and the overlay already says the
  window is busy; the four guards on one field keep the toolbar as it is.
- **Opening About once the load has ended.** The user who pressed Space during a load watches
  that load end; a window that opens by itself afterwards is a surprise, as ADR 0036 says of a
  queued open.

## Consequences

- A Space on `About` during a load is lost, as a `Ctrl+O` is (ADR 0036).
- `MainWindow.ShowAbout` is a delegate, as `ShowMessage` and `OpenAddress` are, so that a test
  reaches the click without a modal window.
- Guards: `MainWindowTests.R072_About_WhileAPairIsBeingOpened_DoesNothing` and
  `R072_About_WithNoLoadRunning_OpensTheAboutWindow`, through the button's click; the keyboard's
  way to it is read, not run.

Source: docs/review/2026-11-13-code-review.md (CR-024);
src/ImageVisualCompare.Wpf/MainWindow.xaml.cs.
