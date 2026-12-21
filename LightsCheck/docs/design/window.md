# The window

**Covers:** `src/LightsCheck.Wpf/`, `src/LightsCheck.Core/Analysis/StarCrops.cs`, `tests/LightsCheck.Wpf.Tests/`, `Icon/make_icon.py`.

The behaviour is R-029 to R-032; the reasons are ADR 0008. The pieces copied from FlatCheck
(`Theme/Dark.xaml`, `Presentation/*.cs` but four) are FlatCheck's to improve first (the same
rule as the readers, ADR 0003); `Charts.cs` and the view-models are LightsCheck's own,
`Presentation/Manual.cs` and `Presentation/ExternalLink.cs` are LightsCheck's, made on
FlatCheck's model (ADR 0064), and `Presentation/AccessibleTabControl.cs` is AstroPhotoAnalyzer's
class in LightsCheck's style (ADR 0028).

## The shape

`MainWindow.xaml` is the top bar (banner, folder, the four inputs, the buttons) and one content
grid holding four overlapping states: the empty state (no folder and no problem), the problem
card (`HasProblem`), the tabs (`HasResult`) and the wait screen over everything
(`IsRunning`). Each state is a visibility binding on `MainViewModel`; there is no navigation
code. Five of the six tabs are `UserControl`s under `Views/` with no code of their own beyond
`InitializeComponent`, the sixth the report's text box in a card; `AboutWindow` is the only
second window.

Each of the four inputs is a group (`PixelInput`, `ThreadsInput`, `EastInput`, `NorthInput`, its
label and its field) whose tooltip is an `x:Static` of `MainViewModel`'s static tip properties
(R-083). They are read once, when the window is built, after the start-up has set the language;
`ToolTipService.ShowOnDisabled` keeps them while a run disables the fields. The pixel field has
the theme's `SettingField` style and its `Tag` bound to `PixelIsValid`. The style brings a
template of its own, WPF's stock one for a text box plus a second border named `wrong`, in
the bad colour, collapsed: while `Tag` is false the template's last trigger shows it, and a
trigger of the style gives the field a tooltip of its own, which then shows over the field in
place of the group's, during a run too (R-029, ADR 0063). The mark is a separate element
because the stock template's triggers paint the field's own border blue while the field has
the keyboard or the pointer, whatever its `BorderBrush`. The thread field keeps the plain
`Field` style: it has no wrong state.

`MainWindow` fits the bounds it takes at Restore Down to its screen (R-104). It opens
maximised and asks for 1360 x 820, and Windows, not WPF, places those bounds: `CenterScreen`
moves only a window that opens in its normal state. On `SourceInitialized`, when the window
has a handle and is not yet shown, `FitRestoredInto` reads `RestoreBounds`, passes them
through `ScreenArea.FitInside` with the work area of the window's screen (the `WorkArea`
property, `ScreenArea.WorkAreaOf` unless a test sets a low screen's), and, when that
changes them, sets `Left`, `Top`, `Width` and `Height`, then gives them to Windows with
`ScreenArea.SetRestored`; nothing moves on the screen. `FitInside` caps each side at the area's
and places each axis with `TopInside`.

The four properties alone are not enough, for two reasons:

- WPF passes a property on to Windows only when its value changes, and before the fit a
  maximised window's `Left` and `Top` read where the maximised window is, not its restored
  bounds. Measured on 2026-12-21 on three monitors joined into one screen: they read (1920, 0)
  while `RestoreBounds` began at (208, 208), so `Top = 0` changed nothing and the window kept
  the top Windows chose.
- Windows keeps the restored bounds relative to the work area. When WPF passes on `Left` or
  `Top` it takes the taskbar's pixels off a value in units, and scales the result after
  (`Window.UpdateHwndRestoreBounds`). At 100 %, or with the taskbar at the bottom or at the
  right, that is right. Measured on 2026-12-21 with the scale and the taskbar simulated inside
  the test process: on a screen of 1920 x 1080 with a taskbar of 40 units at the top the bounds
  began 6.4, 20 and 40 units above the work area at 125, 150 and 200 %.

So `SetRestored` comes last and corrects what WPF did; the properties are set all the same, so
that WPF's own values agree with the restored bounds. It calls `SetWindowPlacement` and depends
on none of the four. It moves each edge by the difference from `RestoreBounds`, so it needs no
conversion between the screen and the work area; both are rounded to whole pixels before they
are subtracted, so the bounds land on the same pixels wherever they stood before. It passes
`SW_HIDE` for a window not shown yet: the placement Windows gives reads "maximised" even then,
and set as read it would show the window.

`MainWindowFitTests` gives the window the work area of a 1366 x 768 screen and a handle
(`EnsureHandle`), which shows nothing, and reads `RestoreBounds`. Three tests put the properties
and the bounds apart with `SetRestored` (`WithItsBoundsApart`), so that they run alike on any
screen: one is the first reason above, one pins the order on both axes, which is as near as an
unscaled screen comes to the second, and one the rounding.

`AboutWindow` fits its screen (R-076, ADR 0031), as AstroPhotoAnalyzer's does. `MainWindow`
passes the work area of its own screen, `ScreenArea.WorkAreaOf`. That asks Windows for the screen
nearest the window (`MonitorFromWindow`, `GetMonitorInfoW`, through `LibraryImport`) and divides
the answer by the window's DPI scale on each axis (`ToDips`). It falls back to
`SystemParameters.WorkArea`: silently when the window has no handle, with a Debug line when
Windows gives no answer. The constructor caps `MaxHeight` at the area's height.
The window is a two-row grid:

- The cards, the logo block included, are in the `ScrollViewer` `Cards`, transparent so the wheel
  scrolls anywhere over it.
- `CloseButton` is in the second row, its margins giving the old gaps, 16 DIP above and 20 below.

`PreviewKeyDown` passes Up, Down, Page Up, Page Down, Home and End to `Cards`, only while
`ScrollableHeight` is above 0 (`Scroll`). Elsewhere the arrows move the focus, as before.
`ContentRendered`, when the window's height is final, calls `FitInto`. That clamps `Top` with
`ScreenArea.TopInside`, the launcher's `WindowFit.Top`, and writes the Debug line `About shown
WxH at (L,T); work area WxH at (L,T); cards scroll: yes|no`. `AboutWindowFitTests` lays the
content out at a capped height without showing a window, raises the keys through a stand-in
presentation source, and calls `OnContentRendered` by reflection.

The tabs are an `AccessibleTabControl` (R-067, ADR 0028). The theme's template for it names the
presenter of the selected content `ContentHost`, and the control's automation peer adds that
presenter's children, the selected tab's view, under the tab's item, which the stock peer does
only through the stock name `PART_SelectedContentHost`; that name would also move the keyboard
focus into a tab on a click on its header. The theme's style targets the class, and the
window's own style of the tabs, the `HasResult` trigger, is based on it: an implicit style
applies to its exact type only.

## Help, F1 and the links

`ApplicationCommands.Help`, whose default gesture is F1, is bound on the window to `ShowHelp`,
and the Help button runs the same command, so the key and the button reach one handler; About is
a plain click (R-091, ADR 0064). `ShowHelp` reads the selected tab's `Tag`, a `ManualSection`
set in the XAML, and asks `Manual.SectionFor` with the view-model's `HasResult` and
`IsRunning`: the tab's section when the tabs show, `OpeningASession` for every other screen.
`Manual.Url` adds the section's anchor to the wiki page. The anchors are the ones GitHub makes
from the headings of `LightsCheck.md` in the wiki, which is outside the repository: no test sees
a renamed heading, so a heading and `Manual.cs` change together. `OpenAddress`,
`ExternalLink.Open` by default, is the seam `HelpTests` replaces.

WPF turns every key-down that matches a command's gesture into that command, the repeats of a
held key included. The window's `PreviewKeyDown`, `IgnoreHeldF1`, marks a repeat of F1 handled,
so WPF raises no KeyDown for it and the command never sees it: F1 held down opens the manual
once. WPF calls a key-down a repeat when the same key went down last with no release seen in
between, and it forgets nothing when the window loses the front: the browser a press brings
forward may take the release. So the window counts a repeat only after an F1 that went through
since it was last activated (`_f1Through`, cleared on `Activated`).

`ExternalLink.Open` is the one place that starts the browser, for the manual and for the About
window's links. A failure, a relative link included (asking for its absolute address throws
before anything starts), is a Debug line that names the link as written. The process object the
shell may return is disposed at once.

The icon is the theme's `HelpIcon`, a `DrawingImage` (FlatCheck's drawing). The folder's column
is the top bar's one `*` column, so it gives way when the window narrows. Its texts never wrap,
so the bar keeps its height. The minimum width, 1040 px, counts Windows 10's frame, 8 px on each
side, so the content is 1024 px wide; during a run in Romanian the folder's column keeps about
23 px of it. `HelpTests` renders the bar at that content width, idle and during a real run, and
checks that About ends inside the bar, that Help stays enabled and that the bar keeps its
height.

## One view-model, fed by the core

`MainViewModel` has every property the XAML binds. `OpenAsync(folder)` cancels a run in
flight, clears the result, then runs `SeriesRun.Run` on `Task.Run` with a `Progress<T>` whose
callback lands on the UI thread (the `Progress<T>` is created on it) and sets `Progress` and
`BusyMessage`, only while its run is still the current one (`IsCurrent(cts)`, the same check the
`catch` and the `finally` make): the frames in flight when a run is stopped or replaced still
report, and their posts may sit in the dispatcher's queue when the next run starts.
`ConfigureAwait(true)` brings `Populate` back to the UI thread; a run whose
token was cancelled returns before `Populate` so a stopped run leaves nothing.

The Stop buttons call `Stop()`, which cancels the token, as `CancelPending` does for a replaced
run and a closing window, and also says so (R-097): the core lets the frames already started
finish, seconds on raws, so `Stop()` sets `BusyMessage` to `WindowTexts.Stopping` and a flag
that takes `CanStop` false, which both buttons bind as `IsEnabled`. The progress callback
drops the reports of a run whose token is cancelled, so the frames still finishing cannot
write a count over that line or move the bar. `OpenAsync` clears the flag when a run starts
and when the current run has returned. The three
exception types the core throws for a bad folder become `ProblemText`; anything else is a
bug and propagates. Each run's start and outcome go to the diagnostic log, and a bug's exception
is written there by an exception filter that returns false, before it leaves in the task nobody
awaits; the window's log lines and the two logger names of `Loggers` are in `logging.md`.

`Populate(SeriesResult)` arranges, it does not compute:

- the section cards take `SeriesReport.SummaryRows(r)` and the other row producers as
  `RowVm(Label, Value, Verdict)`; the session card takes the lines `SeriesReport.WriteSessionLines`
  prints (split on `" : "`) plus `SeriesReport.ScaleLine`, and marks `Emphasis` on the one whose
  label is `InventoryReport.TotalLabel`, the total exposure that opens them, which `SummaryView`'s
  row template draws bold, its label at 14 px and its value at 15 px, 2 px over the other rows
  (R-086);
- the frames table takes `SeriesReport.FrameRows(r)`, the console's table cells already
  formatted (the run cell as `Spot`), plus the frame's path for the cut-outs, and its `dX` /
  `dY` headers from `SeriesReport.PositionHeaders` (`DxHeader`, `DyHeader`); `FramesView`
  gives each column a fixed width, written twice, in the header's grid and in the row
  template's, since the rows are drawn only while in sight and so cannot size a column; the
  `bg` column is 60 px, for the seven letters of a level on the scale 0..1 (R-101); a cell
  whose text can outgrow its column, `bg`, `dithering`, `same spot` (136 px for 18 letters, R-099)
  and `reasons` (560 px, R-079), is cut with an ellipsis and has its text as a tooltip; `Rejected` is
  the frames `SeriesReport.RejectedRows` names, `RejectedHeading` is
  `SeriesReport.RejectedHeading` and `RejectedExplanation` maps
  `SeriesReport.RejectedExplanation` to `ParagraphVm`s, which `RejectedView` lists one per
  line with a `DataTrigger` on `Emphasis` for the bold one;
- the Dithering tab's card takes `SeriesReport.DitherScalarRows` as `DitherRows` and
  `SeriesReport.DitherTables` as `TableVm`s; `DitherView` lays a table out as its title, a
  header row and the rows, each row an `ItemsControl` with a horizontal panel of cells, no
  grid control and no column logic in code. A cell is a `TextBlock` in a `Grid` of one column,
  and that column is in a shared-size group named after the cell's place in its row (`c0`,
  `c1`, from the row's `AlternationIndex`), the table's panel being the scope
  (`Grid.IsSharedSizeScope`): WPF then gives the cells at one place the width of the widest of
  them, in the header and in every row, and the column's `MinWidth` keeps it at the 100 px
  every cell had when the widths were fixed (R-100). A cell's text has a margin of 8 px after
  it, inside the column, so a cell that widens its column stays clear of the next one. A
  header cell keeps its own width of 100 px, so a long title wraps instead of widening its
  column. The shared widths settle in a second layout pass, which WPF asks for through the
  dispatcher: a shown window runs it by itself, and a test that renders the tab lets the
  dispatcher work and lays out again. Under the tables it lists
  `DitherExplanation`, `SeriesReport.DitherExplanation` as `ParagraphVm`s with the same
  `DataTrigger` on `Emphasis` as the Rejected tab (R-047);
- the charts take `ChartPoint(X, Y, Label, Colour)` lists: the map from the registration's
  `Dx`/`Dy`, the steps and nearest distances from `DitherAnalysis`, the four quality series
  from `FrameMeasurement`; a frame without a figure is `NaN` and the chart leaves a gap. The
  guide lines quote `Th` (the move threshold, the 10 px coverage radius, the two elongation
  classes) so a change there moves the lines: the step chart has the move line and the 10 px
  line (`StepGuides`), the chart of the nearest other frame the 10 px line alone
  (`NearestGuides`, the same `GuideLine`), since its figures are not moves (R-030); a map
  point whose frame sits in a run at 10 px
  (`DitherAnalysis.SpotRun`) carries `Ring`, the map's axis labels are
  `SeriesReport.AxisLabels`, and each step point carries the table row's `StepTip` as its
  `Tip`; the labels along the value axis are written by the reports' formatter
  (`ChartElement.Num` calls `RunReport.F`), so a line a hair under zero reads `0.0` as the
  texts do (R-092); the frames table shows the row's `Move` as the `dithering` column;

The window's sentences built in code are `WindowTexts`, each a pair of English and Romanian; its
fixed labels are `{local:T}` pairs in the XAML (`language.md`, which also covers the start-up's
`--lang`). `WindowTexts` holds the empty and
problem cards, the wait line (`Busy`, `BusyRegistering`), the dialog titles, the status after
an export, the cut-out notes, the two bar charts' guide labels (`MoveGuide`, `WalkingNoiseGuide`,
given the core's formatted figure) and the map's grid note (`GridNote`). The About window's lead
above the third-party list is the core's `ThirdParty.Lead`, beside the list it counts (R-075),
and its rows are `ThirdParty.Components`. The class words on
the elongation guides are `SeriesReport.ClassWord`, the session card's `scale` label is
`SeriesReport.ScaleLabel`, and the `ERROR: ` / `EROARE: ` line of an export error or a failed cut-out decode
is `RunReport.Error`, the console's own, so a verdict word or the prefix changes in `Report/`
alone (ADR 0020).

An input changed while a result is on screen (R-098, ADR 0069). The arrows enter no figure,
so their setters call `Relabel()`, which hands `Populate` the same result with the new arrows
(`_result with { Arrows = ... }`): every text is written again and nothing is measured. The
Frames list gets a new table and drops its selection with the old rows, so `Relabel` selects
the row of the same frame number again, which reads the cut-outs again. The list keeps the
place it was scrolled to when it is handed the new table (measured in a shown window on
2026-11-21), so the row is still in sight and nothing scrolls to it. The pixel size enters
the figures, so it is only said: `PixelNote` asks the core, `SeriesReport.PixelChange`, whether
a new run on the result's frames would use another size with what is typed now, and puts the
two sizes it returns into `WindowTexts.PixelChanged`; it is raised when the field changes and
with the result, and `MainWindow.xaml` shows it in the band `PixelNoteBand`, under the status
line's. The thread count changes no figure and has neither.

`Report` is `RunReport.WriteBanner` plus `SeriesReport.Write` into a `StringWriter`: the
console's text. `Export(dir)` calls `SeriesOutputs.WriteAll` and shows the paths in `Status`;
`WriteAll` hands it each file as soon as the file is written, for the log's `wrote` line. A
folder among the session's frames is refused by `WriteAll` itself (`session-and-console.md`,
ADR 0060); `Export` asks `SeriesOutputs.Refusal` first and shows the sentence through
`RunReport.Error`, so that it need not catch `InvalidOperationException`, which from the
writers would be a defect to see.

## The star cut-outs (`StarCrops`)

In the core, because they choose which stars to show. `Build(path, m)` decodes the frame again
(the measured frames are not kept: 87 frames x 400 MB), interpolates the green channel as the
analyzer did, and picks from `m.Shapes` by flux: the two brightest within the central two
fifths, the brightest in each corner quarter. Each pick is a `(2 x Radius + 1)` square (25 px)
stretched from its own 5th percentile to its own maximum into bytes, with the position word
and the `StarShape`; `SeriesReport.CropCaption` writes the caption (the words stay in
`Report/`), and `RasterBitmaps.Grey` turns the bytes into a frozen `Gray8` bitmap in the
window, shown 5x with nearest-neighbour scaling so the pixels stay square. Whatever the
decoder throws becomes the note of that frame, caught by the same net `SeriesRun` casts per
frame. `CropsPending` is the decode in flight; a selection made while it runs wins
(`LoadCropsAsync` checks the selected row before publishing the cut-outs and before publishing
an error alike: a stale decode that fails writes nothing).

## Drawing (`Charts.cs`)

Two `FrameworkElement`s that draw in `OnRender`, no chart library. `SeriesChart` is a line or
bar chart over the frame index with optional guide lines and a minimum; `DitherMap` is the
positions on a 10 px grid (50 px once the span passes 400 px), equal scales on both axes, each
point coloured by its class, joined
to the next and numbered, a `Ring` point drawn as a hollow circle in the same colour. Both
redraw when `Points` changes (the dependency properties call
`InvalidateVisual`) and draw nothing under a minimum size.

The value axis of a `SeriesChart` runs from the smallest value or guide to the largest, with
8 % of that length added above and, for a line chart without a set minimum, below, so its ends
are not round. Its gridlines are therefore not parts of the axis but the round values that lie
on it (R-096): `ChartElement.Ticks(min, max)` tries the steps 1, 2 and 5 times a power of ten in
ascending order, from two powers of ten under the axis's length, and takes the first that
leaves at most six multiples of itself between the ends. A step under 1 is written as a
division by a power of ten, and so is each line's value, so that the line at 0.0102 is the
double nearest it. `ChartElement.Num` then writes a label with the decimals of the step's first
digit, which is every digit a multiple of that step has: the label read back is the line's
value. An end that is itself a multiple keeps its line though the division that places it is
rounded: the ends are given room, counted in steps, that grows with the axis's distance from
zero and stops at a thousandth of a step. An axis without a finite length, shorter than
1e-300 (its steps would come out as zero), with an end that is not finite, or a thousand
million times shorter than its distance from zero gets no line;
`OnRender` widens a flat series to a length of 1 before it asks. `SeriesChart.Gridlines` keeps
the lines of the last drawing, value, label and place, for the tests: what the chart drew, not
what `Ticks` would give.

Along the frame axis a line chart puts its first point on the y axis and its last on the plot's
right edge. A bar chart cannot: a bar centred on an end would be half outside the plot. There
every frame has a slot, the plot's width divided by the count of frame indices from the first
to the last, the first slot starting at the y axis, and `XOf` puts the frame in the middle of
its slot; the frame numbers under the axis go through the same mapping. A bar is 70 % of its
slot wide, never under 2 px nor over 40 px, and is cut at the plot's edges when the least width
is more than the slot (more frames than pixels). A guide's label is written above the right
end of its line; one whose box would meet a label already written is moved to that label's
left, 4 px away, again until it meets none, unless that would take it out of the plot (R-102).
`PlotArea`, `BarRects` and `GuideLabelRects` keep the plot, the bars and the labels' boxes of
the last drawing for the tests.

`SeriesChart` keeps its last
layout (`_xMin`, `_xMax`, `_plotW`, whether it drew bars, the points drawn) and owns one `ToolTip` placed at the
mouse: on `OnMouseMove` it finds the point whose slot holds the cursor (`PointAt`) and, when
that point changes, closes the tip and reopens it with the point's `Tip` (none for a point
without one), closing it on leave. It opens and closes the tip itself because a tooltip the
framework opens shows once per entry into the element and then stays shut.

## The one stored setting (`UserSettings`)

The SynScan arrow keys (R-041, ADR 0014) are the window's only setting that outlives a run:
`UserSettings.Load` reads `%LOCALAPPDATA%\LightsCheck\settings.json` (two strings, `east` and
`north`, written as the symbols themselves; nulls on a missing or unreadable file) and `Save`
writes it through `System.Text.Json`, swallowing IO errors; the class judges nothing.
`MainViewModel` loads them in its constructor into `EastArrow` / `NorthArrow`, keeping a
stored string only when `ArrowKeys.FromSymbol` says it is an arrow of that axis and taking
`ArrowKeys.Default`'s symbol otherwise, offers `EastChoices` / `NorthChoices` built from the
core's default and its derived opposite, saves on every change and writes a result on screen
again with them (above), and `Options` turns the
symbols back into `ArrowKeys`, so the symbols and the default live in the core alone.
`UserSettings.Path` lets the tests point at a file of their own, and `TestSettings` in the
test project does so for the whole run before any test, so no test touches the developer's
file. The pixel size and the thread count stay per run, read when a folder is opened.

## Culture, title bar, icon

`App.ForceInvariantNumbers` sets the default and current cultures to the invariant one at
start, for the UI thread and the pool threads; a WPF project cannot use
`InvariantGlobalization` (FlatCheck's ADR 0037), and `CultureTests` keep the report identical
to the console's under `ro-RO`. `DarkTitleBar` asks DWM for the dark title bar through one
`LibraryImport`. `AppIcon.Largest` picks the 256 px frame of the one `.ico` for the About
window; `IconTests` ties both executables' `ApplicationIcon` to `Icon/lightscheck.ico`.

## The tests

`WindowSmokeTests` builds each view with a real result from `SessionFixture.Pattern`, lays it
out, renders it to a bitmap and fails on any binding error traced by
`PresentationTraceSources`; with `LIGHTSCHECK_DUMP_SCREENS=<folder>` each render is saved as a
PNG. One render also reads the drawn session card back, the bold and the sizes of its first row
against the next (R-086). `StaFixture` is the one STA thread with a `Dispatcher.Run` loop the view-models' awaits
need; the assembly disables test parallelization. `MainViewModelTests` cover R-029 to R-032
without a window. `AutomationTreeTests` ask the automation peers in process, the same ones a
client in another process is answered by: every tab's content under its item, once, and under
no other tab's item; and nothing in the tabs' applied template by the stock name, a lookup,
since keyboard focus needs a window on screen. `HelpTests` raise F1 as WPF's keyboard device
does, a PreviewKeyDown and, only when nothing handled it, a KeyDown with new arguments, through
a stand-in presentation source, as `AboutWindowFitTests` do with the About window's keys, so the
key goes through WPF's own translation of a gesture into a command; a repeat is marked through
`KeyEventArgs`'s own `SetRepeat`, and the window's activation is raised through `OnActivated`,
both by reflection.
