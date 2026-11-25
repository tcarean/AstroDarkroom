# Testing

> Moved unchanged on 2026-10-02 (ADR 0001) from `CLAUDE.md`, "Testing". Where a paragraph became a
> decision record, its number is given beside it.
> **Covers:** `tests/ImageVisualCompare.Tests/TempImages.cs`,
> `tests/ImageVisualCompare.Tests/FitsFixture.cs`,
> `tests/ImageVisualCompare.Tests/FitsImageLoaderTests.cs`,
> `tests/ImageVisualCompare.Tests/WicImageLoaderTests.cs`,
> `tests/ImageVisualCompare.Tests/ImagePairLoaderTests.cs`,
> `tests/ImageVisualCompare.Tests/WpfThread.cs`,
> `tests/ImageVisualCompare.Tests/WpfThreadTests.cs`,
> `tests/ImageVisualCompare.Tests/MainWindowTests.cs`,
> `tests/ImageVisualCompare.Tests/MainWindowWidthTests.cs`,
> `tests/ImageVisualCompare.Tests/PairLabelLayoutTests.cs`,
> `tests/ImageVisualCompare.Tests/PairLabelPanelTests.cs`,
> `tests/ImageVisualCompare.Tests/DisplayRendererTests.cs`,
> `tests/ImageVisualCompare.Tests/LevelLookupTests.cs`,
> `tests/ImageVisualCompare.Tests/RainbowTableTests.cs`,
> `tests/ImageVisualCompare.Tests/MinimapViewTests.cs`,
> `tests/ImageVisualCompare.Tests/CompareViewTests.cs`,
> `tests/ImageVisualCompare.Tests/AboutWindowTests.cs`,
> `tests/ImageVisualCompare.Tests/Win32Resources.cs`,
> `tests/ImageVisualCompare.Tests/DecodeThreadTests.cs`,
> `tests/ImageVisualCompare.Tests/CoreReferences.cs`,
> and the WPF files it names, `src/ImageVisualCompare.Wpf/MainWindow.xaml.cs`,
> `src/ImageVisualCompare.Wpf/MessageDialog.xaml.cs`,
> `src/ImageVisualCompare.Wpf/Interop/DarkTitleBar.cs`,
> `src/ImageVisualCompare.Wpf/Services/FileDialogService.cs`,
> `src/ImageVisualCompare.Wpf/Imaging/MemoryHousekeeping.cs`,
> `src/ImageVisualCompare.Wpf/App.xaml`.
> A change to the code this describes means this note is updated in the same task, or
> deleted with the decision it explains.

## Testing

142 cases (on 2026-10-02; `RepoInvariantTests` and `ValidationTests` were added the same day). `dotnet test ImageVisualCompare.sln`.

Covered: everything in Core, and the imaging layer. `WicImageLoaderTests` generates fixtures
at run time in six pixel formats plus TIFF via `TempImages`, so the real codecs are exercised
without binary files in the repository; the float32 TIFFs of R-090 and R-091 are written byte
by byte (`TempImages.WriteFloatTiff`), laid out as libtiff writes the 32-bit exports of Siril
and GraXpert, since WPF's own encoder writes float sources as 16-bit integers. FITS files are
built in memory, card by card, by `FitsFixture` (`tests/ImageVisualCompare.Tests/FitsFixture.cs`):
the Core tests read them from a `MemoryStream`, and `FitsImageLoaderTests` writes them to disk
with `TempImages.WriteBytes`, whole or cut short; `WicImageLoaderTests` writes a 16-bit BMP the
same way, byte by byte, with the masks that make WIC decode it as `Bgr565` or `Bgr555`, and a
PNG and a TIFF of gray and alpha (`TempImages.WriteGrayAlphaPng`, `WriteGrayAlphaTiff`), which
WPF's encoders cannot write.
The one-call forms the tests compare against, a value's level, a float row in the linear
display, a false colour, a FITS row as Bgra32, are `CoreReferences`, built on the members the
application calls; Core keeps none of its own for them (ADR 0076). `ImagePairLoaderTests` covers valid,
mismatched, missing and corrupt inputs, the two failures WIC reports with types of its own (ADR
0031: a PNG whose header claims 40000 x 30000, from `TempImages.WritePngWithHeaderSize`, and a
WebP with a garbage bitstream, from `WriteDamagedWebP`), progress reporting (recorded on the
reporting thread: a
`Progress<T>` posts its callbacks, and an assertion after the load raced them), and — with a
recording fake — that a
mismatched pair never reaches a decode, whether it was refused outright or declined at the
prompt.

The WPF layer is mostly untested: event wiring, mouse capture, property assignment, and the
interop that darkens a caption. Every number those controls put on screen comes from Core and
has a test. Since 2026-10-22 a defect a window or a control shows without being shown has a
test of its own (ADR 0032). `WpfThread` starts one STA thread for the run, creates a plain
`Application` there with `Theme.xaml` merged into its resources, so the windows' resources
resolve, and posts each test body to that thread's dispatcher; an exception in the body fails
the test (ADR 0046). `MainWindowTests` builds the main window there with dialogs that count the
asking and a loader whose decode never ends, and clicks Open twice while the body still holds
the dispatcher; the same dialogs pick `c.png` for one image, so the change of one image
(R-065) is driven through `ChangeImageAsync` and read back from the names, the title, the
divider and the other image's `Source`, which has to be the same bitmap object, and the loader
records the paths, so a mode switch after the change is seen to decode the new file.
`PairLabelLayoutTests` pins the widths the two names get (Core); `PairLabelPanelTests` measures
the panel itself on the WPF test thread, with room and without, with two of the owner's long
names in room that holds them, and with the names set after the first layout, the case in which the first panel left them invisible (`shell.md`). For the display modes (R-113, R-114) it uses a loader that decodes a 2 × 2
bitmap at once and records the mode of every load: it clicks Open, waits between pumps of the
dispatcher until the pair line of the status bar is filled, moves the divider, calls
`ToggleModeAsync` and reads the buttons, the status bar and the divider back; the keys `H` and
`F` themselves are checked by launching the application, though they could be pressed as `F1`
and `M` (R-067) are. A `KeyEventArgs` needs a presentation source, which a window never shown does not have, so
`F1` (R-066) is pressed with one of the test's own (`KeySource`, as FlatCheck's tests press it),
raised on the surface or a button so that it tunnels to the window's `PreviewKeyDown`, and its
repeat is marked through `KeyEventArgs`'s internal `SetRepeat`, as WPF marks a held key's; the window's `OpenAddress` keeps the addresses instead of starting a browser,
and a loader that decodes the first pair and stalls every later decode keeps the loading veil up
for the section of a load. `WindowLoggingTests` drives the main
window the same way and reads its lines, and the surface's, in the diagnostic log
(`logging.md`).

WPF's `Application` constructor queues the application's start, which runs at the thread's first
dispatcher pass even though `Application.Run` is never called (the note of 2026-10-30 on ADR
0032). Until 2026-10-30 the thread created the real `App`, whose start read the test host's
arguments and set the interface language, and opened a real `MainWindow`, shown and maximised,
with its Open dialog, at every test run. A plain `Application`'s start is empty: it opens no
window and leaves the language as a test set it (ADR 0046). `WpfThread` sets its `ShutdownMode`
to `OnExplicitShutdown`, since under the default closing the thread's last window, as
`AboutWindowTests` do, ends the application and fails the next window built. `WpfThreadTests`
checks that the thread's application is exactly a plain `Application` in that mode, that no
top-level window of the thread is visible, Win32 ones included, and that `App.xaml`'s resources
are the theme's merge alone, element for element: a resource the windows need goes in
`Theme.xaml`, since the tests do not load `App.xaml`.

The display modes' arithmetic is Core's: `LevelLookupTests` pins Siril's equalisation on
hand-computed histograms (R-111's two examples, the rounding, a uniform histogram, the share
per level), `RainbowTableTests` the ten colours R-112 names and the inverse the readout uses,
`DisplayRendererTests` the three modes over 16-bit rows, including the mean layer of an RGB
image. `FitsImageLoaderTests` and `WicImageLoaderTests` then load fixtures in each mode and
compare bytes, and `ImagePairLoaderTests` checks the fallback to linear for a pair one file of
which is not shown as stored. `MinimapViewTests` lays the minimap out with `Measure`, `Arrange` and
`UpdateLayout` at the size it gives itself, then checks a click on the thumbnail's corner and
the rectangle at the far edge against the thumbnail inside the border, and the two canvases so
long that the thumbnail has no height (9600 × 100: no click) or no width (100 × 7600: no
rectangle, after a pair that had one), shown again on the same minimap as a new pair is. `CompareViewTests` lays
the comparison surface out the same way at 764 × 450, shows a pair whose every pixel carries its
coordinates in its colour, renders the surface with `RenderTargetBitmap`, and compares, on one
row and one column of screen pixels, the image pixel drawn with the one `ReportPointer` reports
(R-028); a screen pixel whose centre is within 1/32 of a physical pixel of an image pixel's edge
is left out: the software rasteriser that renders the bitmap gives an edge to the pixel after
it, the display adapter to the pixel before, which is what `PixelAt` follows and `ViewportTests`
pins on the figures measured on screen (ADR 0052). Two of its cases are at whole scales with a
pan the image is not drawn at, so the read-out is held to where the image is drawn (ADR 0053).
Another test of `CompareViewTests` gives the surface one pointer position and then a zoom, a
pair in place of the one shown, a position off the surface and a `MouseLeave`, and counts what
is reported (R-051); in `MainWindowTests` a loader whose every image is one level, a different
one for each file and mode, shows that the status bar's values follow a switch of mode and a
changed image under that one position.
The third test of `CompareViewTests` shows a checkerboard of one
pixel a square at `100%` on a surface of odd width and height and compares every screen pixel of
an area with the pixel stored (R-022, ADR 0053); `MainWindowTests` lays the window's content out
at a whole size, never shown, and asks that the surface start and end on a whole physical pixel,
also with the toolbar made half a pixel taller, in the pixels of the system's scale, which is the
one a window without a handle is laid out at; a change of display scale it can only stand in for,
by calling `OnDpiChanged` itself. `UiTextTests` builds the
main window in Romanian there and reads its toolbar and hint; it and the other Romanian tests run
alone, in a collection with parallelisation off (`language.md`). `MessageDialogTests` builds the dialog
through its private constructor, never shown, and lays its content out to read the bar of a long
message (R-062); `MainWindowTests` replaces the window's `ShowMessage`, `ShowAbout` and
`ReleaseImageBuffers` delegates, since a window never shown can own no dialog, and reads that a
failed open, change or switch releases after its message (R-005) and that `About` does nothing
while a pair loads (R-072). `DarkTitleBar`, `FileDialogService` and
`MemoryHousekeeping.ReleaseImageBuffers` itself have no test. The start-up, `App.ApplyCommandLine`,
has its tests in `UiTextTests`, which also reads the window's messages about the command line
through `ShowMessage` (`ReportCommandLine`, R-102, R-103); the dialog itself is seen by launching.
`DecodeThreadTests` asks the decode thread its own Win32 thread id through `RunAsync`, then lists
that thread's top-level windows with `EnumThreadWindows` and sends each a `WM_NULL` with
`SendMessageTimeout`: a decode that ran elsewhere leaves the list empty, which is how the test
failed before the loaders used the thread (R-082). Of the diagnostic
log, `Program.Main`, `LogSetup.Apply` and `LogSetup.Close` with their real file and their hooks,
the lines a window writes around a modal dialog (a failed open, a declined padding, About), and the
repeats of `Ctrl+O` and of the zoom keys are checked by launching (`logging.md`); a test cannot make
a `KeyEventArgs` a repeat but through WPF's internal `SetRepeat`, so `MainWindowTests` gives a held
`H` to `OnModeKeyAsync`, which takes the repeat as an argument (R-114, ADR 0044), and presses a
held `F1` through that member (R-066). Every press of `F1` and `M` goes through `Press`, which
sets the window's `ReadModifiers` to the keys the test holds, none unless it names some, so no
press reads the PC's keyboard; `R066_F1WithAModifierHeld_OpensNothing` and
`R067_MWithAModifierHeld_HidesNothing` hold Shift, Ctrl, Alt and Windows in turn, and the two
`..._AModifierHeldOnThePc_...` tests mark Shift down in the test thread's own key state with
`SetKeyboardState`, which `Keyboard.Modifiers` then reads, and press `F1` and `M` as with no key
held (ADR 0081). `KeyDown`, the surface's `Up`, `Down` and `Tab`, bubbles and never reaches the
window's handler. `AboutWindowTests` reads the About window's view
model against `VersionInfo`, `UiText` and `ThirdParty`, and builds the window on the WPF test
thread, never shown, then lays its content out at the client width, which builds the card's rows
from their template: the body that builds it returns before its bindings take their values, in
the dispatcher's data-binding pass, and so do the rows' after the layout, so later bodies read
the title, the logo, Close's Enter and Esc, the links and the row's text, as `MainWindowTests`
waits for a pair (ADR 0045). `Win32Resources`
reads one resource of a type out of a built file, loaded as data, for `AppIconTests` (the icon
group) and `AppManifestTests` (the manifest).

Be aware of what that has meant in practice: both real defects found in this project before
2026-10-21 lived in the untested layer, and neither would have been caught by any reasonable
unit test. One was WPF layout behaviour, the other was build configuration killing text
rendering. Both were found by launching the app and looking at a screenshot. When changing the
WPF layer, run it — a green test suite says little about that code. See ADR 0026.
