# The session, the inventory and the console

**Covers:** `src/LightsCheck.Core/Session/SessionFolder.cs`, `src/LightsCheck.Core/Session/FrameInfo.cs`, `src/LightsCheck.Core/Analysis/CadenceAnalyzer.cs`, `src/LightsCheck.Core/Runs/InventoryRun.cs`, `src/LightsCheck.Core/Report/InventoryReport.cs`, `src/LightsCheck.Core/Report/RunReport.cs`, `src/LightsCheck.Core/Report/TextTable.cs`, `src/LightsCheck.Cli/Options.cs`, `src/LightsCheck.Cli/Program.cs`.

The part every run goes through before a pixel is decoded: finding the frames, reading what
their files say about the shot, the rhythm of the night, and the console that dispatches the
three runs. The behaviour is R-001 to R-006 and the folder rules are ADR 0004; this note is
how the code does it.

## The session folder (`SessionFolder`)

`SessionFolder.Open(path)` resolves the full path and throws `DirectoryNotFoundException`
when it is missing. When `lights/` exists it is the lights folder, empty or not (an empty one
throws, never falls back to the root, which holds `result.fit` and the other stacked
results); otherwise the folder itself is, and then `WithoutStacks` drops from its FITS frames
the ones whose header counts more than one stacked frame (`StackedFrames`: the larger of
`STACKCNT`, Siril's, and `NCOMBINE`; one header read per file, only in this case, and a header
that cannot be read counts none, so the file stays a light and its row says the error; ADR
0048), with a log line per file left out. `FramesIn(dir)` lists one folder's frames: the
camera raws (`RawReader.IsRawPath`) when there are any, else the FITS files
(`FitsReader.IsFitsPath`), sorted by file name with an ordinal case-insensitive compare, so
`DSC_0010` follows `DSC_0009` and a lower-case extension changes nothing. It reads the folder
once, as `FileInfo` entries, and leaves out the files `IsHidden` names: those whose name starts
with a dot and those with the Hidden attribute, both read from the listing itself, so no file
is opened; each is a Debug line in the log and the folder's count an Info line (ADR 0072). A
folder of sidecar raws alone therefore falls back to its FITS files. No frames at all
throws `InvalidOperationException` naming the folder and the extensions looked for.
`biases/` and `darks/` go through the same `FramesIn`; `BiasesDir` and `DarksDir` are null
when the folder is absent or empty, and the report prints `(missing)`. The darks are only
counted (R-042): the `fixed pattern` row of the series report says whether Siril will subtract
the sensor's pattern, and no dark is ever opened. The record exposes `Root`, `LightsDir`,
`BiasesDir`, `DarksDir`, `Lights`, `Biases` and `Darks` as full paths, and `LightsAreRaws`,
true when the lights are camera raws rather than FITS files (one file decides, since
`FramesIn` never mixes the two; the series uses it to flip the solve, ADR 0023); nothing
here writes.

## The metadata of a frame (`FrameInfo`)

One record per light, with its 1-based `Index`, its path, the shot fields (camera, focal
length, f-number, exposure, ISO, timestamp, pixel size, the raw's 35 mm-equivalent focal
length and visible size (R-066), the lens's ID, mount and name as the raw gives them (R-065,
`imaging.md`) and the lens's own focal range and maximum aperture, all nullable) and an
`Error`. `FrameInfo.Read(index, path)`
never throws: it calls `ImageLoader.LoadInfo` (the metadata without the pixels,
`imaging.md`) and turns any exception into the record's `Error`: libraw's own type no longer
reaches it (`RawReader` wraps it into `InvalidDataException` naming the file, ADR 0019), and a
`.fit` that is not a FITS is refused by the reader itself with `FITS: the file does not begin
with SIMPLE.` (R-008, ADR 0027), so the record guesses nothing from an empty header any more.
`FrameInfo.From(index, path,
loaded)` builds the same record from a frame that was decoded for measuring, so `FrameRun`
and `SeriesRun` read the file once.

## The cadence (`CadenceAnalyzer`)

`Analyze(frames)` walks the list in order and keeps a pause per position of the list, not
per frame index, so a filtered list (the good frames only) works too. A frame with a
timestamp and an exposure is timed: the first timed start is `Start`, the latest end
(start plus exposure) is `End`, the exposures sum to `IntegrationSeconds`, and the pause
before a timed frame is its start minus the previous timed frame's end. The end is worked out
in ticks, the exposure rounded to the nearest 100 ns: `DateTime.AddSeconds` cuts the fraction
instead, which put the end one tick early whenever the fraction of a second times ten million
came out, as a double, just short of a whole count of ticks (133.2 s and 2.3 s, whose doubles
lie under their decimals; not 0.6 s, which lies under too but whose product is whole), and a
stray digit in the pause after it (R-006). A frame without a
time or an exposure gets no pause, breaks the chain (the next timed frame gets none either)
and stays out of the span and the integration. `DutyPct` is integration over span; 0 when
nothing is timed. `Backwards` (`FirstBackwards`) is the first pair of frames with a time, the
second listed after the first with no frame with a time between them, where the second was
taken before the first: the list is in the order of the names, and nothing here or in the
series puts it in the order of the times (R-089, ADR 0054). It compares the times alone, so a
frame without an exposure still counts, and equal times, which a raw's whole seconds give in a
burst, are no disagreement. With the names against the times the start is the first frame of
the list and not the earliest, a pause can be negative and the duty above 100 %; the figures
are left as they come out and the header says why.

## The inventory (`InventoryRun`, `InventoryReport`)

`InventoryRun.Run(folder)` opens the session, reads every light's metadata in order and
returns `Inventory(Session, Lights, Cadence)`; `HasErrors` is true when any light carries an
error, which is what makes the console exit 1. `InventoryReport.Write` prints the header and
the table. `WriteHeader` is shared: the series report opens with the same session lines
(the total exposure, folders with their frame counts and extension, camera, lens, exposure,
interval, and a `WARNING` line when frames could not be read). The count of that line is the
caller's: the inventory passes the lights whose metadata carries an error, and the series
report, through `SeriesReport.WriteSessionLines`, the frames whose measurement failed
(`AnalyzedFrame.Error`), which also holds a light whose header reads and whose pixels do not
(R-026). The first line, labelled
`TotalLabel`, is the cadence's `IntegrationSeconds` through `RunReport.DurationToTheSecond`, the
same figure the interval line gives in minutes, and an `unknown` sentence when no frame is timed
(R-086); the window's session card finds that row by its label. The lens line puts the shot's focal length
and f-number first, then the lens as its chip declares it (`135 mm f/2.0 lens`, a range
for a zoom) and the lens as the raw names it: the name in quotes, then the ID and the mount in
one parenthesis (`"EF50mm f/1.4 USM" (ID 198, Canon EF mount)`), or the ID with the mount when the
raw gives no name (`ID 74 (Nikon F mount)`), nothing for a mount alone (R-065); the frame read is the
first readable one with a focal length, an ID or a name; the exposure line lists each distinct exposure and ISO
pair and says `(different exposures)` when there is more than one; the interval line is start,
end, span, integration, timed frame count and duty; after it, when the cadence has a
`Backwards` pair, a `WARNING` line names the two files, the one taken first and the one listed
before it, and says what follows the names (R-089), with no change of the exit code, unlike
the `WARNING` of the frames that could not be read, which comes after it. The table prints one row per light with
`-` for a missing field, without the unit (`mm`, `s`) a figure there would carry, and `error: <message>` in place of the fields for a frame that
could not be read. File names are cut at 20 characters.

## The console's tables (`TextTable`)

The table of the lights and the frame table of the series report are written by one small
class. It is given the columns (a title, already in the run's language, the side its cells
are set to, and a least width), then the rows as plain cells, and only when it is written
does it fix each column's width: the widest of the least width, the title and the cells. The
header and every row are then padded with those widths, so a title cannot stand apart from
its cells in either language, and a cell longer than the least width (the Romanian `la
limita`, a pause of 1000 s) widens its column for all rows (R-095). The least widths are the
ones the tables had when their rows were format strings, which keeps the English output as it
was wherever no cell is longer. A last column of words is not padded. `AddSpanning` is for
the inventory's unreadable light: its number and name in their columns, then the error as
one text over the rest. The sections are rows of a label and a value
(`SeriesReport.Section`). The REJECTED block of the series report is not written through this
class: it pads its number and its file name with a format string of its own and does not cut
the name (CR-063 of the review list).

## The lines every run shares (`RunReport`)

`WriteBanner` prints the two lines of R-001 from `VersionInfo` (`Version.cs`: the version
and the copyright of `Directory.Build.props`, read from the core assembly's attributes),
before the arguments are parsed. `WarrantyLines` is the GPLv3 disclaimer `--help` prints, with the
licence URL. `F(value, decimals)` is the one number formatter of the reports (invariant
culture, fixed decimals); it formats first and then drops the minus when no digit other than 0
follows it, so a figure that rounds to zero reads `0.0` (R-092), and `Signed(value, decimals)`
puts a `+` before whatever `F` wrote without a minus, `+0.00` for such a figure. The angle of a
trail in a frame's flag (`SeriesAnalyzer`) and the labels along the value axis of the window's
charts (`ChartElement.Num`) are written by `F` too. `Shown(value, decimals)` is the figure as the
user reads it, the text of `F` read back, for a word that is decided beside its figure (ADR
0067); `ShownAtLeast` and `ShownAbove` compare a figure with its limit that way, both read
back at the same decimals, and are what the series analysis and the RA drift row call (ADR
0074). `LevelDecimals(scale)` is how many decimals a level in ADU gets, 0 on a scale of 10 ADU
or more and 5 on the 0..1 of a float FITS (R-101, ADR 0071); `FrameReport` asks it for the
frame it writes, `SeriesReport.FrameRows` for each frame, and the rows of the whole session
for the first measured frame (`SeriesReport.LevelDecimals`); a noise gets one decimal more.
`Duration(seconds)` prints `48 s`, `54 min` or
`3 h 22 min`;
`DurationToTheSecond(seconds)` rounds the same way and keeps the seconds: `38 s`, `45 min 12 s`,
`2 h 54 min 30 s`. Every report in `Report/` uses them, so no text is formatted by a view-model
or the console.

## The console (`Options`, `Program`)

`Options.Parse(args)` takes one folder and the options `--inventory`, `--frame N`,
`--out DIR`, `--threads N`, `--pixel UM`, `--est stanga|dreapta`, `--nord sus|jos`,
`-h`/`--help`, and `--east left|right` / `--north up|down` beside the two arrow options, each
name taking either language's words (R-064); no arguments at all means help. The first error
wins and is a sentence in the run's language naming the argument: an option without its value, a frame or thread count under 1,
a pixel size that is not a finite positive number (`SeriesOptions.PixelSizeIsValid`, the check
the window shares), an arrow word that is not one of the two, an
unknown option (anything else starting with `-`), a second folder, a missing folder,
`--inventory` with `--frame`. The pixel size is null unless `--pixel` was given (the run then
reads it from the files or the raws, `series-analysis.md`, R-066), the thread count defaults to
0, which `SeriesRun` reads as half the cores, and the arrow keys to
`ArrowKeys.Default` (right east, down north), each option replacing one key of the record.

`Program.Run(args, stdout, stderr)` is the whole console, called by `Main` with the real
streams (after switching the console's output encoding to UTF-8 for the run, since the report
carries the arrow symbols of R-040, and putting the previous one back in a `finally`, the code
page outliving the process otherwise; a process without a console reads the code page but throws
`IOException` on the setter, which `SwitchToUtf8` writes to the log at Debug, handing back
nothing to put back) and by the tests with `StringWriter`s: it writes the banner, takes
`--lang` out and runs the rest in its language (`language.md`), parses, and dispatches to `FrameRun` + `FrameReport` for `--frame`, to `InventoryRun` +
`InventoryReport` for `--inventory`, and otherwise to `SeriesRun.Run(folder,
SeriesOptions(pixel, threads, arrows, out), progress)` + `SeriesReport.Write`, then
`SeriesOutputs.WriteAll` when `--out` was given,
printing `-> written: <path>` (`-> scris:`) per file. The `--out` folder travels in the
options so that the run can refuse it right after `SessionFolder.Open`, before a frame is
measured: `SeriesOutputs.Refusal(session, dir)` gives the sentence when the folder is that of
the lights, the biases or the darks or lies inside one (full paths, the trailing separator
dropped, the case ignored on Windows; where the lights sit in the session folder itself,
that folder is refused and a folder inside it is not, its `biases\` and `darks\` as anywhere),
and the run throws it as an `InvalidOperationException`, one of the types
below. `WriteAll` asks `Refusal` again before it creates anything, so no caller can write
among the frames; the window, which gives the run no folder, asks `Refusal` itself before it
calls `WriteAll` (`window.md`; R-028, ADR 0060). The series progress goes to stderr as one line
rewritten in place (`\r    frame 12 / 87`, `cadrul` in Romanian), written synchronously on the reporting thread
under a lock, because a `Progress<T>` would post to the thread pool and could print after
the report; stdout stays the report alone, which is what the goldens compare. Exit codes:
0 for help and for a clean run; 1 for a parse error, for any `IOException`,
`InvalidDataException`, `InvalidOperationException`, `ArgumentException` or
`UnauthorizedAccessException` the runs throw (printed as `RunReport.Error(message)`,
`ERROR: <message>` or `EROARE: <message>`, on stderr, the same line the window shows), and
for an inventory or a series in which a frame could not be read, the report having been
printed in full. Any other exception is a bug and crashes. `WriteUsage` is the `--help`
text, written whole per language, the arrows' defaults in the words `Options.ArrowWords` gives
for `ArrowKeys.Default`, so the help follows the core; the goldens `help.txt` and `en_help.txt`
hold it.

`Options.Mode` is the mode, decided once from what `Parse` read by the precedence above: help,
then an error, then `--frame`, then `--inventory`, else the series. `RunIn` dispatches on it and
the diagnostic log's `mode=` line reads it, so the two cannot disagree. `Main` starts the log
before anything else and closes it last, after the code page is put back; `Run` and `RunIn`
configure nothing, so the tests call them in-process. `SessionFolder.Open` writes the session's
line, `FrameInfo.Read` a frame whose metadata could not be read (unless its caller, the series,
takes the exception back through the overload with an `out` parameter and writes it itself), and
`InventoryRun` its start and done lines (`logging.md`).
