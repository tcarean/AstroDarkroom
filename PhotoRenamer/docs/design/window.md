# The window

**Covers:** `src/PhotoRenamer.Wpf/`, `tests/PhotoRenamer.Wpf.Tests/`, `Icon/make_icon.py`.

The behaviour is R-001, R-007, R-010, R-012 and R-013; the look is `docs/mockups/window.html`; the
reason for its shape is ADR 0008. The files copied from the siblings say so in their first comment.

## The views

`MainWindow.xaml` is the top bar and, under it, four views in one grid cell. `MainViewModel.Screen`
picks the one that is visible, through the styles `OnStart`, `OnBusy`, `OnProblem`, `OnList` and
`OnDone`; the list before and after a rename is one view with two cards and two sets of headings, so
the rows are laid out in one place.

The rows are `PhotoRowTemplate` in `Theme/Dark.xaml`; the headings repeat its four columns. The last one,
284, holds the widest status of either language (266 at 13 px, measured in the Display mode the window
draws in) and its dot; the date takes 136; the two names share the rest, 22 to 30, which leaves the new
name 217 at the smallest window: `sesiunea1_20260812_DSC_0139.NEF` just fits. The list's own template
lays the scroll bar over the right edge of the rows, which keep 12 for it, so the columns do not move
when it comes and goes. The bar is 17 wide, not the 11 of its style, since WPF's own minimum wins, as in
the siblings; the thumb one sees is its middle 11, and the widest status ends where that starts. Only
the visible rows are drawn.

A right click has a menu of the window's own on the text field and none on a scroll bar: the ones WPF
gives by itself are in English and light (R-011).

The two radio buttons have no `GroupName`: the view-model keeps `ByDay` and `ByText` opposite. A name
would also tie together the buttons of every window the tests make, since WPF groups windows that are
not shown as one.

## A run

`MainViewModel.Run` does the three pieces of work, reading, renaming and putting back. The work goes to
the thread pool, its progress comes back through `Progress<T>`, and the result is shown on the window's
thread. Meanwhile `IsRunning` turns the buttons off. The progress view comes up only after 250 ms
(`ShowProgressAfter`): most renames are over sooner, and a view that flashes tells nothing.

A close asks the run to stop. While photos are only read, the window closes at once. While names are
changed, `OnClosing` cancels the close, turns the window off, and closes it when `IsRunning` falls: the
photo in hand is finished, the rest keep their names.

After a way back that gave every photo its name, the view-model takes the folder from the result and
makes the list again, with the choice as it was. When some photos kept their new names it stays on the
outcome, with the button (ADR 0009).

## The start

`App`'s constructor starts the log and sets the language before any XAML is loaded, since the XAML
carries texts. `OnStartup` shows the window, says a bad `--lang`, and leaves the folder or the dialog
to a call at `ContextIdle`, when the window has been drawn. `FitInto` caps the size at the work area of
the screen the window opened on, the minimum first: Windows holds a shown window at its minimum.

## What the tests do

No test shows a window. `Rendered.Render` lays the content of a window out at a given size and draws it
into a bitmap; a window's size counts 16 by 39 more than its content (Windows 10, 96 dpi).
`WindowRenderTests` brings up every state of the mockup in both languages, at 1100 x 700 and at
900 x 560, and checks that no binding failed, that every text is whole and that no word of the other
language is there; it reads the words of each language from the sources, so a new label needs no change
in the test. With `PHOTORENAMER_DUMP_SCREENS` set to a folder, each drawing is saved there as a PNG, to
compare by eye with the mockup.

The dialogs are properties a test replaces (`AskForFolder`, `OpenAbout`, `OpenAddress`), and so are the
core's three pieces of work, to hold one in flight. A test must not hold a run inside a log line: NLog
keeps a lock there, and the window's own next line would wait for it. What no test covers: Windows'
folder dialog itself, the message box of a bad `--lang`, and how the window looks.
