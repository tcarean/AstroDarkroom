# The window

> Moved unchanged on 2026-10-02 (ADR 0001) from `docs/specification.md` §10 and
> `docs/implementation-plan.md`, "Notes from phases 5-7". The behaviour is stated with IDs in
> `../requirements.md` (R-110 to R-119); the rule that the window explains and never decides
> is ADR 0020, the two "fundal" ADR 0013, the culture ADR 0021. The parameter fields and their
> help texts are in `console.md`, "Parameters". **Covers:** `AstroPhotoAnalyzer.Wpf/`. A
> change to the code this describes means this note is updated in the same task, or deleted
> with the decision it explains.

## The window (`AstroPhotoAnalyzer.Wpf/`)

**Layout** (`MainWindow.xaml`): top bar (banner, image path and under it the ICC profile in use
with its "Scoate" button (R-155: `ParameterFields.ProfileText`, red through a style trigger on
`ProfileIsProblem`, muted on none; the button visible on `HasProfile`, enabled on the window's
`IsIdle`, in a left-aligned two-column grid whose text column is a star one, so a long line is
trimmed at any window width instead of running on under the buttons, and a short one keeps the
button right after it; the bar's middle column stops 20 px short of the buttons; R-155, ADR 0102),
"Deschide imagine...",
"Salveaza raportul...", "Ajutor" (the manual, R-186), "Despre", and under the four buttons a fixed two-line place for
`SaveMessage` / `SaveError`, as the Editare Curbe tab has for its own save); left column `ParameterFields` card with
"Analizeaza" (the WCS field, R-027, under the target background); right: a placeholder when nothing is loaded (its "Open image..." button bound to `IsIdle` like the top bar's, since the panel is visible during a run; ADR 0106; its text, `PlaceholderText`, says a file is written only on request, ADR 0121), an error card when the run
failed, otherwise a `TabControl` with Raport, Tonuri, Export, Rezolutie, Culoare,
Editare Curbe, Culori pentru hartie, Soft proof, Crop with aspect ratio (the Preview tab was removed on 2026-10-30, ADR 0067);
`BusyOverlay` over the right side while running. "Fundal" names one thing, the
sky; Tonuri measures its *level* (`BackgroundMedian`, "Nivelul fundalului") and Culoare
its *colour* (`BackgroundResult.Levels`, "Culoarea fundalului"), and every label, row
and appendix says which of the two it shows. Starts maximised. A file from
the command line (`App.FileFromArgs`) is opened at once; otherwise the open dialog is
shown.

**`MainViewModel`**: `Path`, `HasPath`, `IsBusy`/`IsIdle`, `CanRun`, `BusyMessage`
(the progress stage), `Error`/`HasError`, `HasResult`, `CanSave` (announced by `HasResult` and by `IsBusy`, the two it is computed from: the save button, `SaveButton`, is bound to it, ADR 0116), `DefaultReportPath`
(`Report.txt`, `Raport.txt` in Romanian, beside the image), `Banner`, `Copyright`; `OpenAsync(path)` sets the path
and runs, changing nothing while a run lasts (ADR 0106), and for another image than the one whose result is on screen it first drops that
result (`DropResult`: no result, empty tabs, the soft proof's comparison ended), since the run
checks the fields before it clears anything and a bad field would leave one image's tabs under
another's path (ADR 0097); `RunAsync()` validates the fields (`ParameterFields.TryBuild`), clears the
tabs, runs `AnalysisRun.Execute` via `Task.Run`, populates the tabs, or sets `Error`
(`Describe` joins inner messages, no stack: the stack goes to the diagnostic log, where each run
is numbered with its outcome, `logging.md`); `SaveReport(file)` writes `WriteFull` through
`ReportWriter.SaveFull` (whole or not at all, as the console's `-o`) and tells
the outcome rather than throwing it: `SaveMessage` ("raport salvat: " and the path) or
`SaveError` (`Describe` of the exception: a file another program holds open, a folder that
refuses writing or does not exist), both cleared as soon as the next run is asked, before the
fields are checked (R-111). The place under the buttons takes its width from the buttons row
(`TopButtons`): in an Auto column a text has no width to wrap or trim against. It opens no dialogs
(the window does), so it is fully testable. `ChooseProfile(row)` and `ClearProfile()` (R-155)
apply the profile through `ParameterFields.UseProfile` / `ClearProfile` and return `RunAsync()`
when something changed, a completed task otherwise, so the window fires and forgets and the
tests await; the constructor takes a `WindowSettings` (R-156, ADR 0053): the remembered path is
read again by `IccPaperBlack.Read` and given to `ParameterFields.RestoreProfile`, then the
view-model subscribes to `Parameters`' `Profile` change and writes the settings on each one.
The parameterless constructor passes `WindowSettings.None`.

**`WindowSettings`** (`ViewModels/WindowSettings.cs`, R-156): one JSON object, today the key
`iccProfile`; `Read(path)` tolerates a missing, unreadable or malformed file, and a value the
parser lets through that is no text (a `\ud800` escape alone, ADR 0115), as no profile;
`Write()` goes through `<file>.tmp` and one move and swallows IO and access errors, both writing
the exception to the diagnostic log at Warn; a null path reads and writes nothing.
`InLocalAppData()` is the user's file, passed by `App`.

**`ParameterFields` and the profile** (R-155): `Profile` is the one place the profile lives;
`UseProfile` sets it before the Dmax text (the `Dmax` setter drops a readable profile whose
text differs from the new value, so the new profile must already be in place), `ClearProfile`
puts the medium's Dmax back, `RestoreProfile` applies a readable row and only shows an
unreadable one; the `Medium` setter drops any profile. `TryBuild` names the profile when it is
set and readable, no text comparison left: the setter keeps the two in step.

**Tabs** (`ResultTabs.cs`, each a `ResultTabViewModel` with `Populate(AnalysisResult)`,
`Clear()`, `HasResult`; every tab's `Clear` empties its rows as well as `HasResult`, which
`R111_ClearEmptiesEveryTab` checks on the tabs of this file):

| tab | shows |
|---|---|
| `ReportTabViewModel` | `VerdictLabel`; `Sections` (number, title, verdict label, `RecommendationRow`s with mark, text, because, verdict label); `Text` = the full report; `ShowText` toggle |
| `TonesTabViewModel` | `Rows` (metric rows, each with a `Description` - what it measures, thresholds interpolated from `Thresholds`), `Histogram` (101 values), `PaperBlack` and `LowSeparation` (the two marker positions: paper black from the result, the visibility threshold from `Thresholds`, both NaN when cleared), `HistogramHeading` and `HistogramNote` (the chart's heading and the note under it, naming the red solid and the amber dashed line - the preview window's colours for the same two classes - with the threshold interpolated; each sentence of the note says what lies left of one line, never which line is left of the other, and the threshold's sentence says what the eye does there without saying that the paper separates those tones, so it holds on canvas, where paper black is right of L* 15 and the paper separates none of them; ADR 0124), `SimulationRows` (`SimulationRowItem`s: the report's mono line, the target, and a `Preview` command on every target row - none on the header and the footer - that raises `PreviewRequested` with a `PreviewWindowViewModel`), `RangeChoices`, `SelectedRange` and `RangeNote` (the "Show intervals" list above the table, R-047: the three labels, the chosen index, 0 at every start and kept across images by `Clear`, and the core's note for under the table, null with no range; setting the index calls `BuildSimulationTable`, the one method that writes the table for `Populate` too, with `ReportWriter.SimulationHeaderFor`, `SimulationLine(row, kind)` and `RangeNote` on the result at hand, so the choice costs no analysis and the preview commands are rebuilt with the rows), `Definition` (the dust and the sky in use, `ReportWriter.DustDefinition`), `ExactLine`, `NoWcsWarning` (the red sentence, `NoWcsSentence`, or null), `OpenMap` (raises `MapRequested` with a `MapViewModel`), `LadderRows` (mono strings from `TonalAnalyzer.LstarLadder`, "<- mediul ales" on the chosen medium; a static note under it says the level is a grey's), `Guide` (`GuideParagraph`s of the last card, "CUM SE CITESTE TABUL": what the tab asks, the two scales and the conversion, paper black per medium, the dust and the sky, the two figures ("L* cer si L* praf."), the intervals, the verdict, the simulation - every number from `Thresholds`, `Parameters.DmaxOf` and `ColorMath`, none typed in). It keeps the `AnalysisResult` privately to build the two windows on demand (`BuildMap`, `BuildPreview`); `MainWindow` subscribes to the two events and shows the windows, non-modal and maximised |
| `MapViewModel` (the map window, R-130) | `Image` (the whole frame, its long side at most `PreviewMaxSide`), `Layers` (one `ClassLayer` per class of the map, always five, named for the path by `DustMap.ClassNames`: name, legend with the share (`DustMap.FractionOf`), the definition with the image's own thresholds on the sky path, and for the dust and the sky the L\* the verdict took and which rule gave it, the `RasterBitmaps.Overlay` bitmap from a patch index per reduced pixel, a swatch, `IsVisible`), `Clouds` (`CloudLayer`s: name, caption with L\*, target and patch count, centre and radius in reduced pixels, `Labelled` for the darkest `DustCloudReportRows`, `IsVisible`), `ShowClouds` (circles and labels together; off, the cloud list is disabled), `SelectAllClouds` / `DeselectAllClouds`, `HasWcs` (the clouds box is disabled and off without one), `Definition`, `NoWcsWarning`, the two legends. `MapWindow.xaml` stacks the image, the layer bitmaps (an `ItemsControl` on a `Grid`) and a `Canvas` of ellipses and labels in one `Viewbox`, so that everything scales together; a label is an `UnclippedTextBlock`, centred in a grid as wide as its circle, because a plain `TextBlock` is cut to that width and on a real frame, reduced to fit the window, most circles are narrower than their names (10 of 15 on the reference frame). The left column is a `ScrollViewer` over a `DockPanel` (the legends docked to the top, the cloud list filling the rest), and `MapWindow.FitColumn`, called at every size change of the column, of the legends and of the list's rows, decides between two layouts: the legends and `CloudListMinHeight` of the list (or the list's own rows when they are fewer) fit, and the panel takes the column's height, so only the list scrolls; or they do not, and the panel takes that height, rounded up to a whole pixel (on a scaled screen the heights are not whole, and a panel a hair too low would give the list a scroll bar for nothing), the column's bar is switched on and the whole column scrolls. The bar's visibility is set by that method, never left to `Auto`, and the panel's right margin holds the bar's place while there is none (as wide as the bar, or 16 px when the bar is narrower: the theme asks for 11 px and the system's style keeps its least width, 17 px, under it), so the texts have one width in both layouts and the decision cannot flip with the bar (ADR 0131). `MapWindow.ListWheel` hands the mouse wheel to the column when the list has nothing to scroll, since a `ScrollViewer` takes the wheel also when it cannot move. A label takes no click (`IsHitTestVisible` off): wider than its circle, it would take those meant for what lies under it |
| `IccPickerViewModel` (the profile window, R-132) | `Profiles` (`IccProfileRow`s from `IccPaperBlack.Installed`: `Name`, `File`, `Detail` = `IccPaperBlack.Describe`, `Note`, `Readable`, `DmaxText`), `Selected` (the first readable one at the start), `CanUse`, `IsEmpty`, `Folder`, `Explanation`, `AddFile(path)` (reads one more profile, adds and selects it). The window (`IccPickerWindow`) opens the file dialog and closes with a result; `MainWindow.ChooseProfile` then calls `MainViewModel.ChooseProfile(Selected)`, which applies it and re-runs (R-155) |
| `PreviewWindowViewModel` (the preview window, R-131) | `Image` (`PrintPreview.Render` at the row's gamma), `BlackLayer` / `LowLayer` (overlays from the `PreviewClass`es, one per pixel but its 32 px patch's, ADR 0082), `ShowBlack` / `ShowLow`, `Title`, `Caption` (target, gamma, dust, sky, paper black, print-safe), the two legends with the shares of the patches, `Note` (the reduced copy and the simple curve, and the colours covering the patches the table counts; the patch side from `Thresholds.DustPatchPx`) |
| `ExportTabViewModel` | `JpegRows` (mono strings), `JpegGuide` (`GuideParagraph`s under the table: how it is measured, each column group, what is recommended - thresholds from `Thresholds`, and the highest quality under 100 that fails with its maximum error, `JpegResult.HighestFailingBelow100`, ADR 0061; for an image a JPEG cannot hold, `JpegResult.TooLarge`, `JpegRows` is the core's one line, `ReportWriter.JpegNotMeasured`, and `JpegGuide` is empty, ADR 0113), `Rows` (TIFF size, rounding, stress, plateau at the reference row's dpi; each with a `Description` - what it measures, thresholds interpolated from `Thresholds`) |
| `ResolutionTabViewModel` | `Rows` (count, FWHM, effective detail as the report's count of stars, `ReportWriter.StarsAcross` (ADR 0122), the five regions as "Latimea stelelor (FWHM) in <region>", the region from `StarRegion.NameAfterIn` and its stars from `ReportWriter.Stars` (ADR 0119), corner/centre; each with a `Description` - what it measures, thresholds interpolated from `Thresholds` - except the four corner rows, which the centre row's description covers), `SizeRows` (mono strings from `ReportWriter.SizeTable`, header and rows, and `SizeTableFooter`: "*" on the recommended row, or the note on why there is none); a static note under the table states the star rule and the pixel-grid rule (180 dpi in bold); `DpiRows` (mono strings, the dpi - distance reference scale from `DpiLadder`, window only, each title right-aligned over its column, ADR 0130) |
| `BackgroundTabViewModel` (the Culoare tab) | `Rows` (the background colour per channel, cast metrics; each with a `Description` - what it measures, thresholds interpolated from `Thresholds`), `RegionRows` (mono strings as in the report, a region measured on every pixel carrying `EdgeRegion.PixelsNote`, except that a flagged region ends in "! colorat" or "! neutru" - "!" alone on mono), `Guide` (`GuideParagraph`s under the table: the zones, the difference from the sky, the "!" mark, coloured vs neutral with the reference image's two corners, black and white) |
| `SoftProofTabViewModel` (the Soft proof tab, R-163; its full-screen window, R-164) | the intent, the two boxes, the margin, the proof and its warning layer, the core's lines and legend, `FullScreen` (raises `ProofRequested` with the same view-model), the other image of a comparison with its own layer, name and legend (`CompareAsync`, `StopComparing`; R-166); filled by the third run `MainViewModel` starts beside the curves' (`ProofComputation`); the whole area in `soft-proof.md` |
| `GamutFitTabViewModel` (the Culori pentru hartie tab, R-178, R-179) | the gallery of the three variants of the paper fit (`GamutFitGalleryItem`: the bitmap, the red layer of what is still outside, the evidence rows) and `Before`, the original they are compared with, `ShowOutside` (the box, pushed to every item and to `Before`), `Next`/`Previous`/`SaveAs`, the core's sentences and `ViewerHelp`; filled by the fourth run, which `MainViewModel` starts when the proof's has ended (`GamutFitComputation`, ADR 0118); the whole area in `paper-fit.md` |

Tables are pre-aligned mono strings, the same the report writes, rendered with
`MonoRowTemplate`; the alternative was a template per table for the same text.

**Presentation**: `Theme/Dark.xaml` (palette, styles, converters, templates
`VerdictChip`, `RecommendationRowTemplate`, `SectionTemplate`, `MetricRowTemplate`,
`MonoRowTemplate`, `ComponentRowTemplate`,
`DescribedMetricRowTemplate`, `GuideParagraphTemplate`). Its tab style targets
`AccessibleTabControl` (`Presentation/AccessibleTabControl.cs`), the window's tabs: the template
names the presenter of the selected content `ContentHost`, and the control's automation peer
adds that presenter's children, the selected tab's view, under the tab's item, which the stock
peer does only through the stock name `PART_SelectedContentHost`; that name would also move
the keyboard focus into a tab on a click on its header (R-157, ADR 0065). `MetricRowTemplate` puts the
optional `Description` under the label in the label's column only, wrapped, and the `Note`
below it across both columns. `DescribedMetricRowTemplate` (the described panels: Tonuri,
Export's Cuantizare, Rezolutie's stars, Culoare's colour) is the same row with the value
column `Auto` and shared by the table's rows (`SharedSizeGroup="DescribedValue"`, the
`Grid.IsSharedSizeScope` on each view's `ItemsControl`): the values right-aligned in a column
as wide as the table's widest, label, description and note in all the width to its left minus
24 px, so every line of text stops before every value of its table (R-174, ADR 0080); its rows sit 14 px apart, each being a paragraph; the Tonuri
percentiles are one per line. `VerdictPalette`
(colour from the core's label: OK green, ATENTIE amber, PROBLEMA red, anything else
neutral); `RasterBitmaps` (a raster region as `BitmapSource`, at an integer stride,
frozen); `BarsCanvas` (a `FrameworkElement` drawing a histogram with up to two marker lines in
`OnRender`, the second dashed, each at the centre of its value's bin since the bins are centred on their index); `DarkTitleBar` (DWM attribute 20, falling back to 19); `AppIcon` (largest
frame of the .ico for "Despre"); `ScreenArea` (the work area of a window's screen, from
`MonitorFromWindow` and `GetMonitorInfoW` divided by the window's DPI scale, and `TopInside`, the
top that keeps a window inside an area).

**The scaling of the screen** (R-190, ADR 0132). `app.manifest`, which the csproj names in
`ApplicationManifest`, declares per-monitor DPI awareness, version 2; the build embeds it in the
assembly and from there in the executable, where Windows reads it when the process starts.
WPF then lays each window out for the screen it is on and calls `OnDpiChanged` down the visual
tree when a window comes onto a screen with another scaling. Two views count screen pixels, the
size of an area times the DPI scale: `CropView` (`SendArea`) and `CurvesView`
(`SendGallerySize`); each sends from its area's `SizeChanged` and from its own `OnDpiChanged`,
because a move between two scalings keeps the area's size in the window's units, so the first
would not fire. `ScreenArea.WorkAreaOf` needs nothing more: it divides by the window's DPI at
the moment it is asked. No screen pair with two scalings was at hand when this was written; the
move itself is not run by any test (the test hands the views the DPI change WPF would).

**"Despre" fits its screen** (R-158, ADR 0070):
- `MainWindow` passes it the work area of its own screen, and the window's `MaxHeight` is that
  area's height. Below the cap it sizes to its content as before.
- Its cards are in the `ScrollViewer` `Cards`, which has a transparent background so that the
  wheel works over the margins, with the theme's dark scroll bar. The Close button is in a row
  of its own under it.
- While the cards can scroll, the window's `PreviewKeyDown` passes Up, Down, Page Up, Page Down,
  Home and End to them (`Scroll`). Where they fit it takes no key, so the arrows move the focus
  between the links and the Close button as before.
- At `ContentRendered`, when its size is final, `FitInto` keeps its top inside the area and
  writes its Debug line. At `Loaded` it still has its first height.
- Where it fits, the margins add up to the same layout as before.

**The manual: Help and F1** (R-186, ADR 0102). One `ApplicationCommands.Help` binding on
`MainWindow`, whose default gesture is F1, serves the top bar's button and the key; "Despre" is a
plain click. The handler reads the selected tab's `Tag` (a `ManualSection`, set on each `TabItem`
in the XAML) and the view-model's `IsBusy`, `HasResult` and `HasError`, and asks
`Presentation/Manual.SectionFor` for the section in the order the right side stacks: the busy
overlay over all of it, the tabs (drawn over the error card when a refused field leaves both,
CR-040), the error card, the invitation. Each viewing window (`Views/OverlayWindows.xaml.cs`) binds
the same command to its own section; the soft proof's full screen to the Soft proof section, which
explains it. Each of these windows also calls `Manual.IgnoreHeldF1`, which keeps a flag of its
own for F1 being down, set at its key-down, cleared at its key-up and when the window is
deactivated, and takes the key-downs in between in the preview pass, before WPF turns each into
the command, so F1 held down opens one browser tab. WPF's `KeyEventArgs.IsRepeat` would do
the same until the browser takes a key-up: WPF only forgets the last key on a key-up it receives,
and would then call the next press a repeat. `Manual.Open` writes `Help opened: <address>` and hands the address to the window's
`OpenAddress`, `ExternalLink.Open(string)` outside the tests; `Presentation/ExternalLink.cs` also
opens the "Despre" window's links, a relative one failing on its absolute form before the shell
sees it. `Manual.Url` makes the address from the anchors GitHub derives from the wiki page's
headings (`The Dust / sky map window` keeps two hyphens where its slash was); the wiki is a
repository of its own, so a heading renamed there is renamed in `Manual.cs` by hand, and nothing
in the gate notices if it is not (the browser then lands at the top of the page). The icon is the
theme's `HelpIcon`, a `DrawingImage`, FlatCheck's.

**Culture**: `App.ForceInvariantNumbers` pins `DefaultThreadCurrentCulture` and
`CurrentCulture` to invariant at startup; `InvariantGlobalization` must **not** be set on
the WPF project (XAML fails to load without culture data).

**The diagnostic log**: `App`'s constructor starts it, before `App.xaml`'s resources load, and
hooks the dispatcher's unhandled exceptions to it; `OnExit` closes it; the window's four loggers
are named in `Loggers.cs` (`logging.md`, ADR 0069).

**Language**: `App.OnStartup` sets the interface language from `--lang` before the first
window; every XAML text is `{local:T En=..., Ro=...}` and every view-model text a
`Tr.Pick(english, romanian)` pair, the window's file argument never `--lang` or its value
(`language.md`, ADR 0048).

**The Editare Curbe tab** (`ViewModels/CurvesTab.cs`, `Views/CurvesView.xaml`; R-146, ADR 0032,
ADR 0051). Unlike the other tabs it is filled by a second run: `Populate` only keeps the result,
and `MainViewModel.RunAsync`, once every tab is filled and the busy overlay is gone, starts
`ComputeAsync`, which runs `CurveRun.Execute` on a pool thread and keeps the task in
`CurvesComputation` for the tests to await (`Compute(w, h)` is the same body, synchronous, for
most tests). Before the tab is first shown no size has been reported, so the first computation
uses `Thresholds.CurvePreviewDefaultWidth` x `Height`; the previews are made at least as large as
the view shows them, the image's aspect fitted into the area (`CurveRun.PreviewStride`, the
largest step that still covers the fitted size, never over `CurvePreviewMaxPixels`, ADR 0084),
and the view shrinks them to fit, with the bitmaps scaled at high quality, so the image fills
the area; only when the core says the preview was held under the cap (`CurveSet.PreviewCapped`,
the tab's `PreviewCapped`) may the view enlarge it, so an image
smaller than the area stays at its own size: in `CurvesView` a `Viewbox` that is `DownOnly`
unless a style trigger says otherwise. The Culori pentru hartie tab followed the same rule
until ADR 0118; it now shows the whole image and reports no size (`paper-fit.md`).
`SetGallerySize`, called at
every layout pass, compares the step the new size allows with the step the last computation was
asked for (`_askedWidth` x `_askedHeight`) and runs `ComputeAsync` again by itself when the new
one is finer (`Computation` holds it for the tests); the gallery shown stays until the new one
is there. There is no button since ADR 0084. The gallery is a list of `CurveGalleryItem` (name,
frozen bitmap, evidence lines, the core's suggestion), the original first; `Next` /
`Previous` move an index and stop at the ends, `OpenCurve` and `SaveAs` are disabled on the
original. The view is a grid, not a scrolled column, so the image takes the room left, and that room
never changes while browsing: the evidence of every item is laid out in one cell, only the
current item's visible (`CurveGalleryItem.IsCurrent`, `Hidden` rather than `Collapsed`), so the
cell is as tall as the longest evidence (a row the core marks as a warning, a paper check, is
drawn in red), and the save message has a fixed two-line place. When the core gives a reason
for no curve (`CurveSet.Problem`) the tab sets `IsProblem` and the view paints `Message` red;
"se calculeaza" and an exception are not problems and stay grey. The
original and the suggestions are therefore drawn at the same size in the same place. The view
reports the gallery area's size in screen pixels (`GallerySizeChanged`, `SetGallerySize`) and
the previews are computed to cover it (the stride above). A result without a gallery (a
problem) is never recomputed for a larger area: its reason does not depend on the size. The run
is always for print, and there are two galleries (`Gallery`: the print set, the screen set
derived from it by `CurveRun.ForScreen`, the bitmaps, the reduction step its previews were made with): the
curves with the dust move (`_moved`, R-184, no screen set) and the plain ones (`_plain`). `Show`
files a set under one or the other by `CurveSet.DustOnPaperBlack`, makes its bitmaps once and
drops the preview rasters; `ShowWanted` then shows the one the purpose and the box ask for
(`WantMoved`: print, the choice on, the move available), at the position kept, and starts
`ComputeAsync` for it when it is not made yet or the area allows a finer step than it was made
with (never for a size alone: the area's height changes with the evidence under the image),
unless the running computation is already that one (`_runMoved`). A refusal that the core gives
only when asked (`_askedRefusal`) stays for the image. So with the box off, or the move refused, changing
the purpose only rebuilds the rows over the same bitmaps; with it on, the first change to
`Ecran` or the first untick computes the plain gallery, and after that nothing. The box of R-185
is three properties: `DustOnPaperBlack` (the owner's choice `_dustChoice` and `DustBoxEnabled`,
so a box that would do nothing never shows ticked; setting it sets the choice, which `Reset`
keeps), `DustBoxEnabled` (print, something computed, no refusal) and `DustBoxReason` (the
screen's sentence, or `CurveSet.DustMoveRefusal`); `Footnote` is the shown set's sentence. The
first computation of an image asks the core for the move whenever the choice is on (`AskMoved`),
and the set that comes back says whether it could. `CurveWindowViewModel.From` gives an L\* only
to the five classes' rows (`CurvePoint.Extra` marks the two a dust move adds). `SaveAs` keeps
the suggestion on screen in `_saving` before it raises `SaveRequested`, and `Save` writes that
one, since another gallery may land under the dialog; without a dialog before it `Save` writes
the curve shown. In the view the top row is a grid: the choices at their own width, then the
box's reason and the tab's message one under the other in the room left, so that each wraps
inside the tab (`GamutFitView` docks its message the same way; a horizontal panel offered them
unlimited width). A disabled check box is dimmed by the theme (`Dark.xaml`, the `CheckBox`
style: the system template, 40 % when disabled, as the buttons). Each run has
a number (`_run`): `Reset`, on another image or a clear, advances it and frees `IsBusy`, and a
computation that ends with an old number touches nothing, on success or on failure. The Left and
Right keys are caught on the window (`MainWindow.GalleryKeys`, `PreviewKeyDown`), before the
`TabControl`, which would use them to change the tab; they act only while the Editare Curbe tab is
selected, the gallery exists and the focus is not in a text box. `SaveRequested` makes the
window show the save dialog with the core's proposed name, then `Save(path)` calls
`CurveExport.Save` and shows `SaveMessage` or `SaveError`.

**The Soft proof tab and its window** (`ViewModels/SoftProofTab.cs`, `Views/SoftProofView.xaml`,
`Views/SoftProofControls.xaml`, `Views/SoftProofWindow.xaml`; R-163, ADR 0066): the last but
one tab, filled like the Editare Curbe tab by a run after the analysis, `ProofRun`; the tab, the window over
the same view-model, their keys and the comparison with another image's proof (R-166, ADR 0091)
are described in `soft-proof.md`.

**The Culori pentru hartie tab** (`ViewModels/GamutFitTab.cs`, `Views/GamutFitView.xaml`; R-178,
R-179, ADR 0083, ADR 0090): between the two, filled like the Editare Curbe tab by a run after
the analysis, `GamutFitRun`, with the same gallery pattern (the run number, the stacked evidence,
the save through `SaveRequested`) plus the box of the red layers and, in place of the single
image, the comparison with the original across a line (`Presentation/BeforeAfterViewer.xaml`,
`Presentation/SplitDivider.cs`); described in `paper-fit.md`. The arrow
keys of `MainWindow.GalleryKeys` serve whichever of the two gallery tabs is selected.

**The Crop with aspect ratio tab** (`ViewModels/CropTab.cs`, `Views/CropView.xaml`,
`Presentation/CropViewer.cs`; R-183, ADR 0098): the last tab, filled by `Populate` itself, with
no run after the analysis: the frame's two sizes, the image on the whole area with the crop
rectangle the core makes of them, dragged with the mouse, and the save of what it keeps as a
file of the input's kind; described in `crop.md`. Its two fields are kept from one image to
the next, `Clear` leaving them: the frame does not change with the image.

**The curve window** (`Views/CurveWindow.xaml`, `CurveWindowViewModel`; R-147): the table of
control points (label, input, output at three decimals, the class's L\* before and after) and
two `CurveCanvas` charts, the whole curve and the shadows up to `CurveShadowChartFactor`
times the band's input, where the dust and the sky sit and the whole chart shows nothing.
Both charts get every labelled point (the five classes and the rows of a dust move); on the
whole curve those of a dust move sit within a few pixels of each other, so
`CurveCanvas.LabelStarts` starts a label under the ones it would run over (nearer across the
chart than a text is thick), or back at the top when it would leave the plot.
`Presentation/Emphasis.cs` holds the attached properties `Emphasis.Label` and `Emphasis.Text`
of the Raport tab's "fiindca" block (`Theme/Dark.xaml`, `RecommendationRowTemplate`): the
block's inlines are rebuilt from both, the label semi-bold and then the `Because`, the parts
between the core's `**` marks (`Fmt.Strong`) as `Bold`, an unclosed mark kept as text; the
label is a property and not content because a XAML attribute is applied before the content,
which put the label after the text. `Presentation/ZoomPanViewer.cs` is the soft proof's viewer (`soft-proof.md`), which the paper fit's comparison holds too (`paper-fit.md`). `Presentation/CurveCanvas.cs` draws in `OnRender`, after `BarsCanvas`: grid with tick labels,
the diagonal, the sampled curve, the control points, a dotted vertical with a rotated label
per class; the output axis ends at the largest value drawn. Not modal, not maximised, Esc
closes it.

## Notes from phases 5-7

- **The window adds no number and no sentence.** `MainViewModel.RunAsync` calls
  `AnalysisRun.Execute` on a pool thread; the tab view-models turn the result records
  into rows (the Editare Curbe and Soft proof tabs are filled by runs started after them, see above). Tables are rendered as pre-aligned mono strings - the same strings the
  report writes - instead of one XAML template per table.
- **View-models are public and therefore cannot expose core types**, which are internal.
  The compiler enforces that everything shown passes through the simple rows in
  `Rows.cs`.
- **Parameters are text fields, parsed once at "Analizeaza"** (`ParameterFields`): a
  TextBox bound to a double refuses to be emptied while typing. Parsing is invariant;
  a comma decimal gets a message that says to use the point. The Dmax field shows
  the chosen medium's Dmax and is rewritten when the medium changes (`console.md`,
  "Parameters"; ADR 0028).
- **The saved `Raport.txt` is `ReportWriter.WriteFull`** - banner plus body, the same
  bytes the console writes with `-o`. `CultureTests` proves the body is identical under
  `ro-RO` even without forcing the culture, because every number goes through `Fmt`.
- **`WindowSmokeTests` renders the window's *content*, not the window**: an unshown
  `Window` renders transparent. `APA_DUMP_SCREENS=<dir>` saves the renders.
- **Edge-region verdicts changed after the real image** - see
  `../validation.md`: neutral brightening is informative, coloured departure is
  Attention.
- **The explanation pass (after phase 7).** Every metric row got a `Description`, every
  mono table its `GuideParagraph`s, every preview tile a `Check`, proposed and reviewed
  tab by tab. The texts live in the view-models - the one sentence a view-model writes -
  but every number in them is interpolated, and three literals had to be lifted into
  `Thresholds` to make that possible: the edge-region fractions (analyzer), the 5 % of
  samples over 2 levels at q100 (recommendations), the monitor pixel pitch (new). Two
  things the pass changed beyond text: the Fundal table marks a flagged region
  "! colorat" / "! neutru" in the window (the report keeps "!"; the distinction was only
  in the recommendations), and the Preview tab computes the screen-versus-paper rule on
  the image (`ScreenEquivalentWidthCm`, `ScreenStepBackFactor`, window only) with two
  branches, since a small image prints larger than its 100 % view - the synthetic scenes
  are 512 px and land on that branch. Layout lessons: described rows need one value
  column for the whole table, not label/auto per row, or every description ends at a different
  margin (the two equal columns of the time gave way to the shared column of ADR 0080); a preview
  tile's text must wrap to the image's width or it widens the card. The Preview tab, its
  tiles, the step-back rule and the monitor pixel pitch were removed on 2026-10-30, once the
  Soft proof tab showed the image better (ADR 0067); what is said of them here is history.
- **The naming pass (after the explanation pass).** Writing the tooltip for the
  target-background field exposed that "fundal" named two numbers: the Tonuri tab's
  `BackgroundMedian` (median of the green channel over the frame, 0..1, what the
  simulation lifts) and the tab called Fundal's `BackgroundResult.Levels` (per-channel
  medians of the sky patches, 0..255, for cast and gradients; the darkest quarter before
  ADR 0055). The only place that
  said so was a row description. Rather than a third term ("cer curat") or one
  measurement for both (which would move the acceptance number 0.103), the labels now
  name the *property*: the tab is Culoare, the rows are "Nivelul fundalului" and
  "Culoarea fundalului", and Anexa B / Anexa E and the background `Because` say which
  one they carry. The tooltip itself needed two ranges nobody had written down - where a
  screen image's sky sits (0.05-0.10) and where a print's should (0.15-0.25) - which
  went into `Thresholds` as help-only constants, the first literals lifted for a text
  that no rule reads.
