# The window

**Covers:** `src/DarksCheck.Wpf/`, `tests/DarksCheck.Wpf.Tests/`, `Icon/make_icon.py`.

The behaviour is R-070 to R-079, R-120, R-121, R-125 and R-127 to R-131; the reasons are ADR 0009 and, for
About, ADR 0027, for Help, ADR 0061, for the dialogs' start folder, ADR 0071, for Stop, ADR 0072,
for the Lights tab's scroll, ADR 0073, for the frames table's widths, ADR 0074. The pieces copied from LightsCheck (`Theme/Dark.xaml`,
`Presentation/*.cs` but six,
`Views/AboutWindow.*`, `ViewModels/AboutViewModel.cs`, the test fixture `StaFixture` and the
tests' `QueuedContext`) are marked
as such in their headers and are LightsCheck's to improve first; `Presentation/ScreenArea.cs` and
About's fit to its screen came with LightsCheck's ADR 0031 (here ADR 0027). Of the six,
`Presentation/AccessibleTabControl.cs` was taken from AstroPhotoAnalyzer with the theme's tab
style it reads, as LightsCheck took both (ADR 0024), `Presentation/TExtension.cs` from FlatCheck
(ADR 0021), and `Presentation/Emphasis.cs` is DarksCheck's own, as are `Presentation/Manual.cs`
and `Presentation/ExternalLink.cs` (FlatCheck's Help, rewritten for this window),
`Presentation/DialogFolder.cs` (R-127), `Theme/Rows.xaml`
(DarksCheck's templates, merging the theme), `MainViewModel`, the views and `WindowTexts`.

## The shape

`MainWindow.xaml` is the top bar (banner, folder, the four settings, the buttons) and one
content grid holding four overlapping states: the empty state (no folder and no problem), the
problem card (`HasProblem`), the `TabControl` (`HasResult`) and the wait screen over everything
(`IsRunning`). Each state is a visibility binding on `MainViewModel`; there is no navigation
code. The six tab views under `Views/` are `UserControl`s with no code of their own beyond
`InitializeComponent`, except `IndexView`, whose three buttons call back into `MainWindow`
(`CopyLabelFromView`, `ChoosePartnerFromView`, `ClearPartnerFromView`), and `LightsView` (its
card, below), since the folder dialogs and the clipboard belong to the window. `AboutWindow` is the only
second window.

The tab control is an `AccessibleTabControl`, whose automation peer gives each tab the stock
`TabItemAutomationPeer`'s children and, under the selected tab only, the children of the
presenter the theme's template names `ContentHost`: the selected tab's content, so a screen
reader reaches it (R-079, ADR 0024). The stock peer adds that content only through the stock
name `PART_SelectedContentHost`, which would also move the keyboard focus into a tab on a click
on its header. The theme's tab style targets the class, and the window's local style, the one
that hides the tabs until `HasResult`, is based on that type's style.

`App`'s constructor starts the diagnostic log, before the resources load, and hooks the window
thread's unhandled exceptions to it; `OnExit` closes it (ADR 0025). The view-model numbers its
runs and writes each one's options and outcome, the window its dialogs and buttons, and
`UserSettings`, `DarkTitleBar`, `AboutWindow` and `ScreenArea` the failures they swallow; the
lines and the two logger names of `Loggers` are in `logging.md`.

## About

`AboutViewModel` turns `ThirdParty.Components` into rows, in the core's order, and takes its
headings from `WindowTexts`. The lead above the rows is the core's, `ThirdParty.Lead`: it says
how many components there are as a word, which `ThirdPartyTests` holds to the list's length, and
names the two places of the licence texts (R-120).

The window is no taller than the work area of the main window's screen (R-121):
`MainWindow.ShowAbout` passes `ScreenArea.WorkAreaOf(this)` and the constructor sets it as
`MaxHeight`. `WorkAreaOf` asks Windows for the screen nearest the window (`MonitorFromWindow`,
`GetMonitorInfoW`, through `LibraryImport` as `DarkTitleBar`) and turns its work area into the
window's DIP with `ToDips`, each edge divided by the window's DPI scale on its own axis; without
a handle, or without an answer, it gives the primary screen's `SystemParameters.WorkArea`, the
latter with a Debug line. The cards are in a
`ScrollViewer` named `Cards`, transparent so the wheel scrolls over the gaps too, and not
focusable; the Close button sits in a second grid row, so it stays in view whatever the cards
do. At `ContentRendered`, when a window sized to its content has its final height (at `Loaded`
its bindings are not resolved yet, as AstroPhotoAnalyzer measured), `FitInto` keeps the top
inside the area (`ScreenArea.TopInside`) and writes its Debug line. `PreviewKeyDown` gives Up,
Down, Page Up, Page Down, Home and End to the cards only while they can scroll (`Scroll`), so
where the window fits the arrows still move the focus between the links. The cards' panel
(`24,20,24,0`) and the button (`24,16,24,20`) add up to the old margins where the window fits.
The heights measured at four work areas are in ADR 0027.

## Help and the manual

The Help button and F1 reach one handler, `MainWindow.ShowHelp`, through
`ApplicationCommands.Help`, whose default gesture is F1: the button's `Command` is that command
and the window's `CommandBinding` runs the handler, so no input binding is needed. About opens
from its own `Click` (R-125). `ShowHelp` reads the selected tab's section from its `Tag` (each
`TabItem` carries a `ManualSection`), asks `Manual.SectionFor` with the view-model's
`HasProblem`, `HasResult` and `IsRunning`, writes the Info line `Help opened: <address>` and
hands the address to `OpenAddress`, which is `ExternalLink.Open` unless a test replaced it.
`SectionFor` follows what `MainWindow.xaml` shows: the wait screen first, since it covers
everything, then the problem card, then the tabs while a result is there, and "Opening a folder"
for the rest (no folder yet, the empty window after a stopped run). `Manual.Url` puts the
anchor GitHub makes from the wiki heading after the page's address. The wiki is a separate
repository, so no gate test can read its headings: a heading renamed there must be renamed in
`Manual.Anchor` in the same breath, or the browser lands at the top of the page.

The icon is a `DrawingImage` in the main window's own resources, FlatCheck's drawing, since the
theme is LightsCheck's copy; `ExternalLink` fails as About's link handler does, a Debug line and
nothing more, while About keeps that handler as LightsCheck wrote it. The window's `MinWidth`,
1180 px, counts the window's 16 px frame; the 1164 px left inside keep the top bar's folder
heading on two lines with Help in the bar, 11 px over the narrowest that does (the heights per
width are in ADR 0061): that column takes what the others leave, and its heading wraps.

## One view-model, fed by the core

`MainViewModel` has every property the XAML binds, the window's own sentences included
(`WindowTexts`, which quote every threshold they name from `Th`, so a tooltip never says a
number the core no longer uses). Its constructor reads `UserSettings.Load` into the four
setting texts; the three numeric fields carry `*IsValid` flags that
`Theme/Rows.xaml`'s `SettingField` style turns into a red border and a tooltip while the text
is not a positive number. `OpenAsync(folder)` cancels a run in flight,
clears the result, builds `DarkOptions` from the texts (`Options`: a text that is not a
positive number gives the core's default, `ParseInt` / `ParseDouble` with the invariant
culture) and runs `DarkSeriesRun.Run` on `Task.Run` with a `Progress<RunProgress>` whose
callback lands on the UI thread and sets `Progress` and `BusyMessage` (the phase word is the
core's). `ConfigureAwait(true)` brings `Populate` back to the UI thread; a run whose token was
cancelled returns before `Populate`, so a stopped run leaves nothing and `Status` says so. The
exception types the core throws for a bad folder, and the `AggregateException` a failure
inside a parallel loop arrives wrapped in (flattened to its distinct messages, as the console
does), become `ProblemText`; anything else is a bug and propagates. A superseded run's
progress callbacks are dropped once its token is cancelled, so they never write over the new
run's bar.

The Stop buttons call `Stop()`, which cancels the token, as `CancelPending` does for a replaced
run and a closing window, and also says so (R-128, ADR 0072): the core lets the frames in work
finish, so `Stop()` sets `BusyMessage` to `WindowTexts.Stopping` and a flag that takes `CanStop`
false, which both buttons bind as `IsEnabled`. The drop of a cancelled run's reports, above, is
also what keeps the frames still finishing from writing a count over that line or moving the
bar. `OpenAsync` clears the flag when a run starts and when the current run has returned. A
current run that fails with its token cancelled sets no `ProblemText`: it is a stopped run,
`Status` says so, and the failure is an Info line of the log.

`RerunAsync` opens the same folder again, with the settings and the partner as
they are now. `ChoosePartnerAsync` and `ChooseLightsFromAsync` set the choice (null clears it)
and call it, so every choice the window hands them, the same folder again and a clear
included, runs at once, with no button and no status line (ADR 0048); without a folder open
they only set it. The `Partner` and `LightsFrom` setters alone run nothing.

`Populate(DarkSeriesResult)` arranges, it does not compute:

- `Report` is `RunReport.WriteBanner` plus `DarkReport.Write` into a `StringWriter`: the
  console's text;
- the SESIUNE card takes `InventoryReport.HeaderRows` and `DarkReport.HeaderRows`, with
  `DarkReport.HeaderLine` as its subtitle; every other card
  takes a `ReportSection` of `DarkReport.Sections` as a `SectionVm` of `RowVm(Label, Value,
  Rest, Verdict, Bold, Lines, Table)`, the chip being `Verdict` and the text `Rest`, both read
  in the core (`ReportRow`), `Lines` the core's `ReportRow.Lines` or `Rest` alone (empty for a
  row with a table), `Table` the core's `ReportRow.Table` as a `TableVm(Header, Rows, Note)` or
  null; the Rezumat's cards are
  the sections in the core's order, each holding only the rows whose `ReportRow.Summary` is
  true (ADR 0041, ADR 0046); `HotRows`, `LightRows` and `IndexRows` are all the rows of the
  sections whose `ReportSection.Check` is `HotPixels`, `Lights` and `Index`, and the maps'
  rows are those of `Leaks`, for the tabs that show one check beside a chart; the core's
  `Lines` of the verdicts of checks 3 and 4 put each statement on its own line (ADR 0047);
- the shared `ReportRow` template draws each of a row's `Lines` as a wrapped `TextBlock`, one
  under the other, through `Emphasis`, an attached property in `Presentation/` that rebuilds
  the `TextBlock`'s inlines from the line and `RowVm.Bold` (`Emphasis.Segments`: every
  occurrence of every bold substring that stands as a figure of its own, longest first, never
  overlapping; the rebuild is deferred to the end of the binding pass so the two properties
  cost one) as plain and bold runs (ADR 0016), or, for a row with one, its `Table` in place
  of the text through the `ReportTable` template: a header grid and one grid per row, five `Auto`
  columns in one `Grid.IsSharedSizeScope` so they line up (`TableVm.Columns`, the width of check
  9's table; `TableVm.HeaderCells` and `RowCells` fill a narrower table's cells with empty ones,
  so the template binds five cells whatever the core gave), the figures right-aligned, the
  core's note in the muted style under them;
- a row of a Rezumat card whose `ReportRow.Choice` is set (check 9's `cu n cadre`, with lights)
  becomes a `RowVm` with a `ChoiceVm` (`CardRow`): the core's label and options and the selected
  index, whose setter calls `MainViewModel.ChooseStackLimit` for another valid index. The
  `ReportRow` template draws it above the table as the muted label and a `ComboBox` bound both
  ways to `SelectedIndex`. `ChooseStackLimit` takes the limit at that index of
  `Th.StackNoiseLimits`, asks `DarkSeriesRun.WithStackLimit` for the result judged at it and
  calls `Populate` again, so every tab, the report's text included, is shaped from the new
  result and the dropdown is drawn anew with the core's selected option; no frame is read, and a
  new analysis starts at the core's default again (R-123, ADR 0051);
- a row the core marks (`ReportRow.Alert`, copied to `RowVm.Alert` by `Row`) stands out
  (R-124, ADR 0055): in the `ReportRow` template a `DataTrigger` on `Alert` swaps the chip's
  template for `AlertChip` (the word on `BadBr`, 14 px bold), and the style of each line's
  `TextBlock` has a `DataTrigger` on the row's `Alert`, read through the lines' `ItemsControl`,
  that sets `BadBr`, 16 px and semi-bold. The style is based on the theme's implicit
  `TextBlock` style, so an unmarked row is drawn as before. Which rows are marked is the
  core's decision alone;
- the tab `Explicatii scara ADU` (`ScaleView`) binds `ScaleRows` (`ScaleReport.Rows` as
  `RowVm`, the `ReportRow` template) and `ScaleParagraphs` (`ScaleReport.Paragraphs`, one
  wrapped `TextBlock` each) under `ScaleTitle`, the core's title;
- the two tables take `DarkReport.FrameRows` and `LightRows` as `FrameRowVm` / `LightRowVm`,
  the console's cells as they are, with the unit note of the table header (`[pixelii verzi G1; ...]`, `[G1; ...]` for the lights) on
  a wrapped line under the frames table's title and as the lights table's last column's header, and the hints of `zgomot` and `>20` set from the core with it
  (`NoiseHeaderTip`, `HotHeaderTip`), since they name the series' pixels, and so is the last column's own name
  (`HotHeader`, from `DarkReport.HotColumnHeader`: `>20`, or the limit a short or low-ISO set was counted at, R-033; `>20` again when the result is forgotten); a dark row's `Off` is set when the core gave it a `Note` (a frame
  off the end of the series, R-023), and `FramesView` then tints the row (`FrameRowGrid`, the note as
  its tooltip), colours the `sfarsit` cell bold (`EndCell`) and shows the note on a second
  row of the row's grid, under the cells and spanning them, all in the attention colour of
  `VerdictPalette.Warn` as local brushes; a third row of that grid holds `Skipped` or `Error`,
  why a frame was left out or could not be read, wrapped across the columns (R-130);
- the Harti tab takes the three `BinnedMap`s of the reference plane through
  `DarkOutputs.MapRaster` and `RasterBitmaps.Grey`, each with its check-3 row (`master dark`,
  `master bias`, `dark - bias`) as its note under the titles `MASTER DARK`, `MASTER BIAS` and
  `DARK MINUS BIAS`; a map without blocks, or an absent group, is a `MapVm` without image and
  the card says why (`WindowTexts.NoDarkMap`, `NoBiasMap`);
- the charts take `ChartPoint(X, Y, Label, Colour, Tip)` lists: the warming (every dark's
  `AmpRatioMedian`, the frames of `Warming.OffEndFrames` in the attention colour, guide
  at 1 and, with an end, at `EndRatio`, `OffEndLow` and `OffEndHigh`; the card's
  sentence is `DarkReport.WarmingChartNote`, as `WarmingNote`), the residual sigma (`Residuals[rp].Sigma`, the outlier
  frames of `NoiseVerdict.OutlierFrames` in the attention colour, guide at
  `NoiseVerdict.OutlierLimitAdu`), the random banding (`ResidualFigures.RowBandingRatio`,
  guide at 1), the noise curve (`NoiseVsN.Curve` measured as points, expected as the dashed
  `Reference`, each point's tip its frames and the two figures) and the lights' ratio (`AmpRatioMedian` per
  light, coloured by `LightsAnalysis.Judge` through `VerdictPalette.For(MatchVerdict)`, so
  with the `Direct` band the traces allow, R-067; five guides, the green ones named by what to do with the dark and the others by how far it
  is, none for lights at other settings than
  the darks, whose points are all red,
  the two green ones at `TraceFigures.DirectLow` and `DirectHigh`, `0.9 asa cum e` or, when the
  band is `Widened`, `0.80 asa cum e` with two decimals, then `0.7 la cateva grade` and `0.4 mult
  mai cald` at `Th.Match*`; the sentence above it is `WindowTexts.LightsChartLead(TraceFigures, otherSettings)`,
  which names the same band, or, for lights at other settings than the darks (`Lights.Other`),
  says that every point is red and the dark is not subtracted as it is, and is raised with the
  result); a frame without a figure is `NaN`
  and the chart leaves a gap;
- `Label` and `Tag` are the result's `Label` and `LabelTag` (the tag the label ends with,
  decided in `DarkSeriesRun`: the darks' index tag, or the lights' for a folder whose darks are
  the partner's, R-066); `IndexLead`, the text under the label, is `WindowTexts.IndexLead` or,
  for such a folder, `IndexLeadLights`, or, for darks that do not say their ISO or exposure
  (`DarkSeriesAnalysis.SaysSettings` false, the core's answer), `IndexLeadNoSettings` (R-087),
  raised with the result; `Partner` is the folder of
  `--against`.

The problem card has a second button, `Alege partener...` (R-077): the Index tab's
`MainWindow.ChoosePartner`, the partner dialog and, when a folder was chosen, `ChoosePartnerAsync`,
which runs the folder again; a cancelled dialog does nothing. So a session with lights and no darks goes from the refusal
to its run without choosing the folder again. `Export(dir)` calls `DarkOutputs.WriteAll`, which refuses a folder inside the session, the
partner or the chosen lights' folder as `--out` does (the same list, `DarkOutputs.CheckOut`; the
partner's from `DarkSeriesResult.PartnerFolder`, so also after a partner that failed), and shows
the paths (`WindowTexts.Written`: the files written, then the earlier run's files removed, then
those that could not be, R-074) or the error in `Status`; a refusal is an `OutputFolderRefusedException`, and
`Status` takes its `WindowMessage`, the core's sentence without `--out`, where every other
error shows its own message (ADR 0077). `LabelCopied` sets the
status line after the window put the label in the clipboard.

The Potrivire cu lights tab's first card, `LIGHTS-URI DIN ALT FOLDER` (R-122, ADR 0039), is
the partner card's twin for `--lights`: `LightsFrom` on the view-model (blank is null;
`HasLightsFrom`, `LightsFromText` with `WindowTexts.NoLightsFrom` for none), reaching the
core as `DarkOptions.LightsFrom` through `Options`. Neither it nor the partner is stored (ADR 0041):
`SaveSettings` knows the four settings alone, and `OpenAsync` drops both when the folder
opened differs from the one open (`SameFolder`: full paths, case ignored) and one was open, so
a rerun, the problem card's run and the first open after the choice keep them. The
card's buttons go through `LightsView`'s code-behind to `MainWindow.ChooseLightsFromView`
(the `OpenFolderDialog` titled `ChooseLightsTitle`) and `ClearLightsFromView`, both ending in
`ChooseLightsFromAsync`; the lead is `WindowTexts.LightsFromLead`.

`FramesView` is two columns, the table's card and the charts, `3*` and `2*`, each with a
minimum width; the sums behind the two minimums are ADR 0074's (R-130). The table's twelve
columns are fixed, the same widths in the header's grid and in each row's. No column is a `*`:
a star column would be resolved against the rows' viewer, which is narrower than the header by
its scroll bar when the bar shows, and the cells would leave their headers. The lights table has the tab's whole
width and keeps its eleventh, `*` column for a light's error.

`LightsView` is one `ScrollViewer` around its three rows (R-129, ADR 0073), as `SummaryView`
and `IndexView` are: the card above, check 2 beside its chart, and the lights table each take
the height they need, and the tab scrolls as a page. The table's rows are a plain
`ItemsControl`, with no viewer of their own: a viewer inside a scrolling page is measured
without a height limit, so it would never scroll, and one of a fixed height would take the
wheel from the page.

The three dialogs that propose a folder (the export's the nearest folder above the open one
that the export accepts, `MainViewModel.ExportStart`, which asks the core's
`DarkOutputs.ProposedFolder` at the click, R-074, ADR 0077; the partner's the current partner,
the lights' the current choice) set `InitialDirectory` only from
`DialogFolder.StartIn` (R-127, ADR 0071): WPF's dialog throws, out of the click handler, for a
start folder it cannot open as written, and `App` only logs such an exception. `StartIn` makes
the folder a full path and gives it back when it exists and has no `\\?\` or `\\.\` prefix;
null leaves the dialog without a start folder. `Choose`, the dialog of the folder to open,
proposes none.

## The settings (`UserSettings`)

`StoredSettings(Threads, MaxFrames, IsoFactor, Doubling)`, four strings as typed, in
`%LOCALAPPDATA%\DarksCheck\settings.json`, written on every change through
`System.Text.Json` with the path unescaped; a missing or unreadable file gives nulls, a failed
write is swallowed, and both leave a Debug line with their exception in the diagnostic log; the
class judges nothing; a file written before ADR 0041 keeps a `partner` key, which the
deserializer ignores. `UserSettings.Path` lets the tests point at a
file of their own, and `TestSettings` does so for the whole run before any test
(`ModuleInitializer`); a test that reads the file back takes `TestSettings.Own`, a fresh file
restored on dispose.

## Drawing (`Charts.cs`)

`SeriesChart` is LightsCheck's: a `FrameworkElement` that draws in `OnRender`, a line with
dots or bars over x, gridlines at round values, guide lines with labels on a dark backing, a
`Minimum`, and one owned `ToolTip` opened on hover over the point whose slot holds the cursor
(`PointAt`). DarksCheck adds `Reference`, a second series drawn first as a dashed line without
dots; the axes span both series.

The value axis runs from the smallest value or guide to the largest, with 8 % of that length
added above and, for a line chart without a set minimum, below, so its ends are not round. Its
gridlines are therefore not parts of the axis but the round values that lie on it (R-131,
LightsCheck's R-096): `ChartElement.Ticks(min, max)` tries the steps 1, 2 and 5 times a power
of ten in ascending order, from two powers of ten under the axis's length, and takes the first
that leaves at most six multiples of itself between the ends. A step under 1 is written as a
division by a power of ten, and so is each line's value, so that the line at 0.0102 is the
double nearest it. `ChartElement.Num` then writes a label with the decimals of the step's first
digit, which is every digit a multiple of that step has: the label read back is the line's
value. An end that is itself a multiple keeps its line though the division that places it is
rounded: the ends are given room, counted in steps, that grows with the axis's distance from
zero and stops at a thousandth of a step. An axis without a finite length, shorter than 1e-300
(its steps would come out as zero), with an end that is not finite, or a thousand million times
shorter than its distance from zero gets no line; `OnRender` widens a flat series to a length
of 1 before it asks. `SeriesChart.Gridlines` keeps the lines of the last drawing, value, label
and place, for the tests: what the chart drew, not what `Ticks` would give. The code is
LightsCheck's as it stood on 2026-11-21; only `Num` differs, which writes a number as this file
always did where LightsCheck's goes through its report's formatter.

## Language

`App`'s constructor sets `Ui.Default` from the command line (`App.LanguageFromArgs`, over
`LanguageArgument.Extract`; `docs/design/session-and-console.md`, "The interface language")
before `App.xaml`'s resources and the first view load, since both carry texts; a value it does
not understand is kept and said in an English `MessageBox` once the main window is shown, and
the window goes on in English. `FolderFromArgs` looks only at the arguments left once `--lang`
and its value are out. A XAML label is a `{l:T En='...', Ro='...'}` pair (`TExtension`, taken
from FlatCheck): on a dependency property or a `Setter` it returns a one-time binding, so a
template parsed once picks its wording when each element is made; elsewhere it returns the
wording at once. The view-model's sentences (`WindowTexts`, the chart captions) are `T(...)`
pairs read as properties. The verdict chips colour either language's words
(`VerdictPalette.Severity`: OK good, ATENTIE / WARNING attention, REFA / REDO and EROARE /
ERROR bad, NEMASURAT / UNMEASURED neutral). The window still finds the maps' rows by the
labels `master dark`,
`master bias` and `dark - bias`, which the report keeps the same in both languages, and the
sections by their `ReportSection.Check`, never by the number in the title. `LanguageWindowTests` render every tab in an
English scope and look for Romanian words, and the Cadre, Harti, Pixeli fierbinti, Potrivire cu lights and Index
tabs and the empty window's start screen and top bar in both languages for the method's words of
R-083 to R-088, the list `PlainWords.cs` that the core's tests share, linked like the fixtures.

## Culture, title bar, icon

`App.ForceInvariantNumbers` sets the default and current cultures to the invariant one at
start, for the UI thread and the pool threads; a WPF project cannot use
`InvariantGlobalization` (FlatCheck's ADR 0037), and `CultureTests` keep the report identical
to the console's under `ro-RO`. `DarkTitleBar` asks DWM for the dark title bar through one
`LibraryImport`. `AppIcon.Largest` picks the 256 px frame of the one `.ico` for the About
window; `IconTests` tie both executables' `ApplicationIcon` to `Icon/darkscheck.ico`.
The window project carries its own `runtimeconfig.template.json` with the same
`System.GC.ConserveMemory=9` knob as the console's (ADR 0007), so the decoded rasters are
collected as eagerly under the window as under `darkscheck.exe`. `Icon/make_icon.py` draws the
icon per size with Pillow (a charcoal frame with a faint pixel
grid and amber hot pixels, the strongest with a halo; the small sizes drop the grid and draw
fewer, larger dots) and saves the 256 px frame as the base image, since Pillow drops every
size above it.

## The tests

`WindowSmokeTests` builds each view with a real result from `WindowFixture` (six darks with
the lattice hot pixels, three biases, four lights at 1.3 of the darks, a partner library at
2), lays it out, renders it to a bitmap and fails on any binding error traced by
`PresentationTraceSources`; with `DARKSCHECK_DUMP_SCREENS=<folder>` each render is saved as a
PNG. `StaFixture` is the one STA thread with a `Dispatcher.Run` loop the view-model's awaits
need; the assembly disables test parallelization. `MainViewModelTests` cover R-070 to R-076
without a window, the report tab against `Program.Run`'s text. R-123 is tested twice, on twenty
noisy darks with five lights, which are enough at 10 % and few at 5 %: `MainViewModelTests` sets
the `ChoiceVm`'s index and reads the cards, the report and the result's own objects; a smoke test
sets the rendered `ComboBox`'s `SelectedIndex` and reads the redrawn card, after an empty
`Dispatcher.Invoke` at `ContextIdle`, since `Emphasis` rebuilds a row's runs in a deferred
dispatcher call the forced layout does not wait for. `AutomationTreeTests` (R-079)
select each tab of a window over the same session and ask the automation peers in process: the
tab's content under its item, once, and under no other tab's item. Keyboard focus needs a
window on screen, which no test shows, so the second test makes WPF's own lookup of the stock
presenter name in the applied template and finds nothing. `WindowLoggingTests` cover the
window's log lines over the view-model, and the two-writer check on the window's own build of
the atomic file target (`logging.md`, "In the tests"). `AboutTests` hold About's rows to the
core's list and its lead to the core's; `AboutWindowFitTests` (R-121, LightsCheck's) lay About's
content out at the height a capped window leaves it, raise the keys through a stand-in
presentation source, call the window's `OnContentRendered` for the fit, and test `TopInside`,
`ToDips` at 125 % and 150 % and Windows' answer apart. `HelpTests` (R-125) hold the ten
addresses to the states and tabs, the tabs' tags, F1 raised as a key event on elements of a
window never shown (a stand-in presentation source, `OpenAddress` replaced so no browser
starts), the Debug line of an address the shell refuses, and the top bar, moved into a `Border`
host since an unshown window renders white, laid out in the window's text mode at what the
minimum width leaves inside the frame (`Frame`, 16 px, measured on a real window shown
off-screen): the button's icon, word, tooltip and place, About without F1, the bar's fit and its
height.
