# The dark series: the stack, the masters, checks 3 to 9

**Covers:** `src/DarksCheck.Core/Analysis/Planes.cs`, `src/DarksCheck.Core/Analysis/FrameStack.cs`, `src/DarksCheck.Core/Analysis/Normalisation.cs`, `src/DarksCheck.Core/Analysis/DarkSeriesAnalyzer.cs`, `src/DarksCheck.Core/Analysis/BiasAnalyzer.cs`, `src/DarksCheck.Core/Analysis/DarkVerdicts.cs`, `src/DarksCheck.Core/Analysis/LeakAnalyzer.cs`, `src/DarksCheck.Core/Runs/DarkSeriesRun.cs`, `src/DarksCheck.Core/Report/DarkReport.cs`, `src/DarksCheck.Core/Report/ScaleReport.cs`, `src/DarksCheck.Core/Analysis/CameraFacts.cs`, `src/DarksCheck.Core/Analysis/StackNoise.cs`, `src/DarksCheck.Core/Report/ReportRows.cs`, `src/DarksCheck.Core/Report/DarkOutputs.cs`, `src/DarksCheck.Cli/runtimeconfig.template.json`.

The behaviour is R-020 to R-041; the decisions are ADR 0007 (the stack in memory, the FITS
black, the verdict thresholds) and ADR 0004 (the normalisation). This note says how the
pieces fit and what was measured against the prototype (`prototype/analyze_darks.py`,
`supplementary.py`, the figures in `docs/validation/2026-08-12-smida/`).

## The records of the run

Every record the notes name has one home. `Runs/DarkSeriesRun.cs` declares `DarkOptions`
(what a run takes from the user: `Threads`, `MaxFrames`, `Against`, `IsoFactorPerStop`,
`DoublingCelsius`, `LightsFrom`, the folder of `--lights` or null; the run builds its
`Normalisation` from the two settings, hands `LightsFrom` to `InventoryRun.Run`
(`session-and-console.md`, "The folder"), and `EffectiveThreads`
is half the cores when `Threads` is 0), `RunProgress(Phase, Done, Total)` (the phase word is
in the run's language and both applications print it as it is) and `DarkSeriesResult`, the whole result.
`Analysis/DarkSeriesAnalyzer.cs` declares `DarkSeriesAnalysis` and its parts (`PlaneFigures`,
`ResidualFigures`, `DarkFrameFigures`, `MasterFigures`, `HotStability`, `NoisePoint`,
`NoiseVsN`, `Regions`, `BinnedMap`, `BandingFigures`, `Warming`); `Analysis/BiasAnalyzer.cs`
`BiasAnalysis` and `DarkCurrent`; `Analysis/DarkVerdicts.cs` the six verdict records and
`DarkVerdicts`; `Analysis/FrameStack.cs` `StackFrame`; `Analysis/Normalisation.cs` the
settings record, whose defaults are the record's parameter defaults (`IsoFactorPerStop = 2`,
`DoublingCelsius = Th.DoublingCelsius`). The console builds `DarkOptions` in `Program.Run` from
its options and leaves the two settings at their defaults; the window builds it in
`MainViewModel.Options` (`window.md`).

A run is stopped through the `CancellationToken` of `DarkSeriesRun.Run` (R-128, ADR 0072), which
the window passes and the console does not. Everything that takes time looks at it. In this
note's files: `FrameStack.Load` before each header and each frame (the files it tries one at a
time until one decodes included) and once more before it returns a stack;
`BiasAnalyzer.Analyze`, `DarkSeriesAnalyzer.Analyze` and `MedianMaster` through the
`ParallelOptions` of their loops, so before each turn of a loop, a frame, a plane or a row (a
loop over the four planes that has started all four is not cut); the darks' `Analyze` also
before the noise curve and before the hot pixels' stability, which run on one thread; and `Run`
itself between its steps. The inventory's and the lights' looks are in their own notes
(`session-and-console.md`, `lights-and-index.md`). The cancellation is thrown, never kept as a
group's error: the `catch` blocks that turn a group's failure into a line of the report name
other exception types. A frame in work is finished, not cut. What holds each look, the tests
and the build's analyzer, is in ADR 0072.

## The stack

`FrameStack.Load` decodes a group of files into 16-bit mosaics, `threads` at a time. The
readers return a raster of doubles (194 MB at 24 MP); it is converted to `ushort` as soon as
it lands and dropped, with a forced collection per frame, since the collector otherwise lets
those rasters pile up (14 GB of working set measured before the collection and the
`System.GC.ConserveMemory=9` knob of the console's runtime config). Before a pixel is decoded
`Load` reads the metadata of every file, the ones the cap skips included, and `Reference` picks
the frame that carries the group's setting: the first readable frame of the dominant setting
`MatchAnalyzer.Settings` finds, the one check 1 names (ADR 0062). The files are then decoded
one at a time, in order, until one decodes with that setting (`SameSettings`: the ISO and the
exposure each on its own, within `Th.ExposureTolerance`; the frame's settings are those its
metadata read gave, the reading the group's setting came from, and the decoder's only when
that read failed) and sets the geometry and the scale;
the others decode in parallel and must match that setting, that size and that scale
(`SameScale`: the white, and the black when the files carry one, within `Th.ScaleTolerance` of
the stack's white, so files of another bit depth are left out and a black the camera measures
per frame is not; ADR 0066). The first reason that holds names the frame's error: its settings,
its size, then its black and white (`ScaleError`). A frame at another
setting sets nothing and is left out wherever it stands; when no file's metadata can be read
the first decoded frame's settings decide. A float FITS on 0 .. 1 is brought to 0 ..
65535, one already in ADU is kept with 65535 as the presumed white; `ToUshort` takes a float
frame as in ADU when more than `Th.FloatAduMinShare` of its values are over 1, each frame on
its own, the lights' through `DecodeOne` too, so one value just over 1 does not turn a frame on
0 .. 1 into zeros. Which way the frame that set the scale was read stays with the stack
(`FloatScale`: `Unit`, `Adu`, or `None` for whole numbers) and reaches
`DarkSeriesAnalysis.FloatScale`, for the scale section's words. A FITS carries no black
level, so the black of a FITS stack is the median of
the first decoded frame's reference plane, or the black the biases' stack established when
`DarkSeriesRun` read the biases first (a dark's median would overstate the pedestal by the
dark current). That black is handed to `Load` as a `FitsBlack`, with the size of the biases it
was read on, and a stack of another size does not take it: the biases are refused for their
size only after the darks are measured, and must give them nothing. Above `Th.MaxFramesInMemory` (or the cap given) exactly that many files are decoded: `FrameStack.Chosen` flags the first, the last and those at even distances between them, file `round(j x (count - 1) / (cap - 1))`, and `Load` lists the others as skipped without opening their pixels (ADR 0057). `Norm` is the
normalisation factor of ADR 0004, read from the ISO and exposure of the frame that set the geometry, through the
`Normalisation` the caller hands in (`Normalisation.Default` when none): the record of the
two settings of ADR 0009, the gain per ISO stop (`NormOf`: `gain ^ log2(ISO / 400)`, the
linear `ISO / 400` when the gain is 2, times `exposure / 120`) and the degrees per doubling
(`Degrees`: `D x log2(ratio)`, NaN for a ratio that is not positive). The stack keeps the
record, `DarkSeriesAnalysis` carries it on, and the warming, the lights' and the partner's
degrees all read it, so a setting changed in the window moves every degree in the report.
`FrameStack.DecodeOne` is the single-file form for a group that is never stacked (the
lights): the same decode and 16-bit conversion, the frame listed with `dimensiune diferita`
when its size is not the darks', and the file's own black and white returned (NaN black for a
FITS, which the caller replaces).

The two decoding loops, this one and the lights' (`lights-and-index.md`), are the only code of
`Analysis/` that writes the diagnostic log (ADR 0025): one line per frame decoded, with its time
and the process's working set after its collection, a frame left out or failed with its
exception, and the stack's counts and scale in the log's own words. `DarkSeriesRun` writes the
run's stages and every figure of the records it gets back, and `DarkOutputs.WriteAll` tells its
caller each file as soon as it is written, so the console and the window log the files; the
lines are in `logging.md`.

## The planes and the estimators

`Planes` works on one CFA position at a time, p = (y &amp; 1) * 2 + (x &amp; 1), named by
`CfaPattern.Name`. `ClippedSigma` is the prototype's `mad_sigma` with its subsampling (every
k-th value so at most 3 million are read): a median absolute deviation returns 0 on the
D3300's 2 ADU steps, so the noise is a population std after three passes that drop what lies
over 5 sigma (at least 5 ADU) from the running centre. `Median` and `Percentile` are numpy's
(the mean of the two middle values; linear interpolation at rank p / 100 x (n - 1)), by
quickselect on a copy. `BlockMean` bins a plane in `Th.BinPx` squares; `Regions.Of` reads
the nine areas of a map the way the prototype did (centre 40 .. 60 %, corners and edges a
tenth each).

## The masters and the frames

`DarkSeriesAnalyzer.Analyze` sorts the N values of every pixel for the median master (the
mean of the two middle values when N is even, as numpy), accumulates the mean master and the
temporal std in the same pass, row-parallel. Each plane of the median master gives
`MasterFigures` (the counts at `Th.HotLevelsAdu` in ADU-eq, so the Smida master counts above
19.9 ADU at 119.2 s: 443 where the prototype's raw 20 ADU gave 433, ten pixels sitting at
exactly 20.0). The mean master gives the binned maps; the median master's excess, clamped to
the hot threshold so one 600 ADU pixel does not lift its row, gives the structured banding
(profile minus a running median over `Th.BandingWindow`). Every frame then gets its
`PlaneFigures`, its residual against the median master with the row and column banding
against white noise, the median and quartiles of its amplitude at the master's hot pixels
(above the threshold and below `Th.AmplitudeMaxFraction` of white), and the eight regions
(four edges, four corners) of its binned reference plane against the centre, in raw ADU. The stability of the hot pixels counts, per hot
pixel, the frames where it stays above half the threshold; the pixels that change much from frame to
frame (`RtsCandidates`: the prototype's random-telegraph candidates, which measured are
nearly all steady hot pixels and pixels bright in one frame, ADR 0076)
are the reference plane's pixels whose temporal std exceeds `Th.RtsSigmaFactor` times the
median per-frame sigma (the prototype's `sig1`). The noise curve averages the first n frames
against the next n on the central crop, hot pixels masked out, and compares with
sigma / sqrt(n). The mask (`NoiseCurve`'s `quietMask`) keeps a pixel of the crop when the
median master has it less than the hot threshold above the crop's own median level, so it never
empties: half the crop lies at or under that level (ADR 0054). `MeanDiff` and the half against
half read only those pixels. The noise from one frame to the next (`NoiseVsN.TemporalSigma`),
from which the master's noise, check 9's table and frames needed and check 5's noise above the
read noise follow, is not the curve's first point: `NoiseCurve` reads `MeanDiff` on every pair
of consecutive frames and takes the median of their sigmas (ADR 0068), so neither the cold
first pair of a series that warms nor one odd frame sets it; with two frames it is that one
pair's, the curve's first point. `Planes.ClippedSigma` answers NaN, not 0, for an empty array, so a
figure read on nothing can only come out unmeasured.

## The biases and the dark current

`BiasAnalyzer` reads a bias stack the same way, takes the read noise per plane from
consecutive pairs (the clipped sigma of the difference over sqrt(2), the median over the
pairs), the mean master and its maps, and the clipping check on the first frame's reference
plane. `DarkMinusBias` subtracts the two binned mean maps: the dark current per block, read
in regions; its median on the Smida session is 0.14 ADU, below one quantisation step, which
is why a dark's value lies in its hot pixels (the report of 2026-10-11).

Biases are used only when they can stand under the darks. `DarkSeriesRun.Run` leaves them out,
with the reason in `DarkSeriesResult.BiasError` and a null `Biases`, in three cases: none
decodes (`BiasAnalyzer.Analyze` throws), their size is not the darks' (`DarkMinusBias` throws,
after both groups are measured), or their ISO is not the darks' (ADR 0059). The last is decided
before a bias is read, on the inventory's dominant settings (`inv.Match.Biases` and
`inv.Match.Darks`, the partner's darks in a lights-only run), both ISOs given: the biases'
stack is then never loaded, so it gives the darks no black either. Biases of another size are
loaded and measured, since the darks' size is not known before the darks are decoded; their
black reaches the darks' `Load` and is dropped there by its size.

## The warming and the end of the series

`DarkSeriesAnalyzer.WarmingOf` reads check 4 from every frame's amplitude ratio (the median,
over the master's hot pixels under `Th.AmplitudeMaxFraction` of white, of the frame's
amplitude over the master's). The `Warming` record keeps the first and last ratio, their
degrees and how many frames have a ratio (`Measured`), then, when at least
`Th.WarmingFitMinFrames` of them do, the end of the series (ADR 0043): `EndRatio` is the median
ratio of the last `Th.SeriesEndFrames` frames with one, the last decoded ones under the frame
cap, and there is no end when that median is not positive (`HasEnd`). Against it: the first
frame's degrees (`FirstCelsius`), the master's (`MasterCelsius`, `Degrees(1 / end)`, positive
above the end), the band `OffEndLow` .. `OffEndHigh` of `Th.OffEndCelsius` around the end, the
frames outside it (`OffEndFrames`, a ratio at or under 0 among them), where the median ratio of
the frames left would put the master (`MasterWithoutOffCelsius`) and the noise factor
sqrt(frames / frames left). `Cooling` is the end under the first frame, the two figures the row
prints. `TimeConstant` keeps one figure of the old plateau fit, for the `REFA` advice alone:
`TimeAxis` gives the minutes from the first frame (`TimeFromStamps`) or, when a timestamp is
missing, a stamp goes back in series order or the span is zero, the frame's position;
`PlateauFit` tries every time constant on a grid from a fiftieth of the span to three times
it, in steps of a two-hundredth, solves the two linear coefficients of `plateau - drop x
exp(-t / tau)` by least squares for each and keeps the smallest residual sum of squares; the
tau is `TauMinutes` only when the plateau and the fitted last frame are positive, the curve
moves the way the series did (it falls when the drop is negative) and tau is under the top of
the grid, NaN otherwise. `DarkVerdictAnalyzer` adds the frames whose ratio leaves
`Th.MatchNearLow` .. `Th.MatchNearHigh` of the master and the ratio farthest from 1 among them;
the master is near the end (`MasterNearEnd`) when there is no end or `|MasterCelsius|` is
within `Th.MasterNearEndCelsius`.

## The light and the glow

`LeakAnalyzer` reads two per-frame figures against the frame's hot-pixel amplitude ratio
(the warming of check 4), on which dark current, glow included, is proportional and light
from outside is not (ADR 0012). `FrameLightOf` takes the frames that have a ratio (at least
`Th.LeakFitMinFrames`), fits the frame mean above black on the ratio by Theil-Sen (`TheilSen`:
the slope is the median of the pairwise slopes, 0 under two distinct ratios; the intercept the
median of y - slope x), reads the scale as 1.4826 x the median absolute residual, and in up to
`Th.LeakFitPasses` passes leaves out the frames whose residual exceeds the limit (the larger
of `Th.LeakFrameSigmas` scales and `Th.LeakFrameAdu` x the normalisation, in raw ADU) and
refits on the rest, stopping when the kept set no longer changes or would fall under three
frames. Every frame's final residual against the last fit, divided by the normalisation, is its
excess light (`FrameLight.ExcessAdu`, aligned with the series' frames, NaN without figures);
the frames over the limit on the positive side are lit (`LitFrames`, the file index, with their
excess beside them). Those passes are `Passes`, and `FrameLightOf` runs them twice. The median
of the pairwise slopes holds while fewer than about three frames in ten carry light; beyond
that most pairs join a lit frame to a clean one, the line tilts through the lit frames, the
scale grows and nothing is over the limit. So the second run starts from `BlockStart`: among
the lines through two frames, each given the median of the residuals as its intercept, the one
with the smallest median absolute residual (it needs half of the frames to lie close, whatever
the other half does), read again by Theil-Sen over the frames within
`Th.LeakBlockInlierSigmas` scales of it, since a line through two frames is a poor reading of
the many that fit. `Passes` ends by refitting Theil-Sen over the frames it kept, which changes
nothing for the first run and brings the second run's figures to the same estimator. The
second result replaces the first only when it names more lit frames, more than
`Th.LeakBlockMinFraction` and fewer than `Th.LeakBlockMaxFraction` of the fitted frames, with
a smaller scale: a line read from half of a short clean series misreads the other half often
enough that, taken always, it would name clean frames (ADR 0064 has the measurement). `EdgeSplitsOf` then takes the frames that are not lit and, for each of the
eight regions, fits the frame's offset to the centre on the ratio without clipping: the slope
is the glow part (the value at ratio 1, the master's temperature), the intercept the constant
part; with biases, the bias mean map's offset of the same region (the bias's own regions, raw
ADU) is the readout part and the constant minus it the remainder, all divided by the
normalisation. The cause is the part that contributes most on the side the region departs to
(the sign of glow + remainder, what dark minus bias shows, when that passes `Th.LeakAdu`; else the sign of glow + constant, the dark's own departure), glow / readout / leak with biases and glow / constant without,
since a leak that stays constant and a readout offset look the same in the darks alone. The
split is an extrapolation to ratio 0, so `FrameLight.RatioSpan`, the span of the ratios of the
frames not lit, must reach `Th.LeakFitMinSpan`, else `EdgeSplitsOf` returns nothing and the row
says the series did not warm enough. `Regions.OffsetOf` and `EdgeFigures.Of` map a `MapRegion`
to its value for both the verdict and the split; `Planes.Median(IReadOnlyList<double>)` serves
the fits. `SidesOf` reads the four sides (`MapSide`, an edge with its two corners,
`SideLight.RegionsOf`) the same way, on the same frames (`KeptForSplit`): the side's per-frame
offset is the mean of its three regions (`SideOffset`), fitted on the ratio; the intercept is
the constant, with the error `sqrt(scale^2 / n + (mean(x) x slope error)^2)` of a line read at
x = 0: the line's level at the mean ratio is known to the scale over sqrt(n), and carrying it
to ratio 0 adds the slope's error times that distance. The slope error is `SlopeError`, half
the range the line's own pairwise slopes give at one sigma (Sen's interval, ADR 0065), so it
says how well this estimator holds the slope: least squares' formula, used before, shrinks
with one far frame, which the median of the pairwise slopes does not use that way. With biases
the bias master's side offset is taken out. The sides need `Th.LeakSidesMinFrames` frames left after the lit ones, the split three;
`DarkReport.SplitUnmeasured` turns the three reasons (too few frames with a ratio, too little
warming, too few frames left) into the rows' `NEMASURAT` words. `LeakVerdict.ConstantLight`
is the strongest side whose remainder passes `Th.LeakConstantAdu` and `Th.LeakConstantSigmas`
times its error (ADR 0014); `WorstSide` is the side with the most light, which the frames
table shows per frame (`latura`: the frame's side offset minus the bias's, over the
normalisation). `DarkVerdictAnalyzer.Judge` keeps the verdict region's split
beside the eight and lets check 7's glow be the glow part of that region.

## The verdicts

`DarkVerdictAnalyzer.Judge` turns the figures into six verdicts with the constants of
`Th`: the leak from the largest region departure of the dark-minus-bias map (or the dark
master without biases), its sign telling light from a readout offset, `ATENTIE` also when a
frame is lit, and the words of the brighter case from the cause of the split; the drift as
`REFA` (`Verdict.Redo`, `DriftVerdict.MostlyOff`) when more than `Th.RedoOffEndFraction` of
the frames with a ratio are off the end of the series, since the median master is then made of
them (ADR 0038, ADR 0043), else `ATENTIE` only when the master is not near the end or a frame
leaves 0.7 .. 1.4 of the master (the frames off the end are otherwise information, in the
`de aruncat` row, the table's `sfarsit` column and a note on their rows); the noise from the residual sigma outliers, with the temporal noise
over the read noise beside it; the pattern from the worst structured banding and the leak
map's offset, the whole of it (`PatternVerdict.GlowAdu` is only its glow part once the split is
measured, so `DarkReport.Pattern` reads check 3's `LeakVerdict` too: a warning names the
banding, as the rows' or the columns' by `PatternVerdict.BandingOnColumns`, which `Judge` sets
where it takes the larger of the two peak to peaks, and the glow, which carry the tail on what stays in the lights without darks, and an
offset over `Th.LeakAdu` whose glow part is under it by its two parts, the split's glow and
its remainder, the constant with the bias's own edge taken out, which is what stands beside the
glow in an offset read on dark minus bias, and leaves what they are to check 3, R-040, ADR 0082);
the dead and saturated counts; and whether the frames are enough, the next section. The hot levels have a floor of `Th.MinHotAdu` raw ADU
(`DarkSeriesAnalyzer.HotLevel`), and a text that names a level names it as it was counted:
`HotLevelEq` gives the level in ADU-eq, the floor over the factor where `HotLifted` says the
set's settings raise it, and `DarkReport.HotLimit` is that for `Th.HotAdu`. `DarkReport.LimitText`
prints a limit: the level's own number when it is not raised, a raised one to the whole ADU-eq,
with one or two decimals when the whole number would read as one of the thresholds (`19.7`,
`20.1`), and as the threshold when two decimals cannot tell it from one. Every text takes the
figure from it, so `DarkReport.Levels` and `OverlapRow` drop an entry whose label is the next
one's (levels raised to one floor were counted alike), and `ToldAsRaised`, a level raised whose
limit prints as another number than its own, decides the note of `Levels` and whether
`ScaleReport.HotLimitWords` and the fourth paragraph say why the limit is not 20 (R-033, ADR
0078). The dead
limit is raw, and the biases' plane figures are not normalised. `DarkReport` prints the
words; `DarkOutputs` writes the report, two CSV files and three grey PNG maps of the
reference plane, refuses a folder inside the session (the console checks that before the
decoding starts) and skips the PNG of a map without blocks. Its seven names are one set
(`SetNames`): once the run's own files are written, `RemoveStale` deletes the files of the
set the run did not write, which an earlier run left in the folder, and `WriteAll` returns
the three lists as `OutputFiles` (written, removed, left with the system's reason); the
console and the window word them and write the log lines (R-026, ADR 0079). The refusal is one list,
`DarkOutputs.ReadOnlyFolders`: the folder opened, the partner's and the chosen lights', each
with the folders around it when it is a session's subfolder (`AroundBoth`: a library opened as
`name\darks`, lights given as `name\lights`, read both from the name given and from the folder
it really is, `FolderIdentity.Real`, since a link has two names and each stands for a folder;
ADR 0069). Those are given as they were typed, so that a refusal names a folder the user
typed. After them come the same three folders and their session subfolders by the paths they
really have (`AddResolved`, `FolderIdentity.Real`): the folder itself, each of `lights\`,
`darks\`, `biases\` and `flats\` that exists under it, and for a `darks` or `lights`
subfolder that really has that name the folder around it; a session whose own `darks\` is a
link to a folder elsewhere would otherwise leave that folder open to `--out` (CR-080). Every
subfolder counts, read in the run or not (a session's own `lights\` with the lights chosen
elsewhere, its `flats\`, a `biases\` without a frame), and one that is no link is listed by
its own path all the same: where the system cannot name the folder a link leads to, the entry
still tells that folder by its identity, and where a folder has no identity the path is all
that tells it. A path already in the list is not listed again. `CheckOut` holds the output
folder against each of them with `FolderIdentity.IsOrInside`
(`docs/design/session-and-console.md`); the console calls it before the run and `WriteAll`
again, so the window's export refuses what `--out` refuses. A frame the cap skipped, dark or
bias, is listed as `sarit`, not as an error, and the exit code ignores it; a bias that failed
is counted in an `ATENTIE` line of the darks header, since the darks run prints no bias table.
With a single frame the residual, the stability, the warming and the noise curve have nothing
to measure and the report says `NEMASURAT` rather than printing zeros.

## The frames needed and the table of check 9

`DarkVerdictAnalyzer.EnoughOf` judges check 9 (ADR 0051) from `NoiseVsN.MasterNoise`, the
median master's predicted noise with the N frames stacked: `perFrame`, that noise x sqrt(N), is
what one frame brings, so a master of n frames has `perFrame / sqrt(n)`. `Judge` calls it
without lights; `DarkSeriesRun.Run` calls it again once the lights are measured and puts the
result in the verdicts, and `DarkSeriesRun.WithStackLimit` calls it for a finished result at
another limit, reading nothing again (the window's dropdown, R-123).

With lights it takes `LightsAnalyzer.NoiseOnPlane` on the reference plane: the median over the
decoded lights of `LightFigures.LocalSigma` (how much a pixel differs from its neighbours), each
divided by its factor (`LightsAnalyzer.FactorOf`: its own, or the darks' times the light's
over the darks' from the settings both give, ADR 0060), and how many lights gave it; times the darks' normalisation
it is `StackLimit.LightNoise`, in the darks' raw ADU, so it compares with the master's noise.
`StackLimit.ShareAdu` is that noise over sqrt(lights), the lights' own part of the stack's
noise. The master is subtracted from every light alike, so without dithering its noise adds
whole: `StackPenalty` is sqrt(1 + (master / share)^2) - 1. `FramesWithin` turns a limit into
frames: the master's noise may reach share x sqrt((1 + limit)^2 - 1), so the frames are
ceil((perFrame / that)^2), at least `Th.MinDarks`. `StackLimit.Needed` holds them for every
limit of `Th.StackNoiseLimits`, `StackLimit.Limit` the one in force, whose frames are
`EnoughVerdict.FramesNeeded`. Without lights (or when no light gives a noise) there is no
`StackLimit` and the frames needed are `Th.MinDarks` alone: nothing is left to hold the
master's noise against (ADR 0056). The verdict is
`Warning` under `Th.MinDarks` or under the frames needed, `Unmeasured` under two frames or
without a noise, when it has no points.

`EnoughVerdict.Points` are the table's rows: every multiple of `Th.FramesTableStep` under N, N
itself (`FramesPoint.Now`), the next `Th.FramesTablePast` multiples above N, and the frames
needed when they lie beyond the last of those. Each has the master's noise, that noise against
N's (sqrt(N / n) - 1), the stack's figure (NaN without lights) and its `FramesRating`: too few
under `Th.MinDarks`, enough from the frames needed, few between.

## The scale section

`ScaleReport` ends the report with `EXPLICATII SCARA ADU` (R-080, ADR 0015): eleven rows and
four paragraphs built from the result alone. The bits come from the white level
(`ceil(log2(white + 1))`), and a FITS with decimals has none: its white is the 65535 the
program gives it either way, so the `fisier` row and the first paragraph tell it by
`DarkSeriesAnalysis.FloatScale` and say which way it was read (`FloatFile`; until 2026-11-27 by
a white under 255, which no file has, so a float FITS read `16 biti`); the settings from the first decoded dark's `FrameInfo`
(the factor they give is printed by `DarkReport.Small` wherever a text holds it, here and in
`DarkReport.Normalisation` and the lights' line of assumed settings: `F`'s decimals from 0.1
up, and under 0.1 the decimals that show two digits that count, a half going up, so a short
series reads `0.0042` and not `0.00`, R-080, ADR 0083), the sky and
the stack noise from `StackNoise.Of` (below: the lights' `SkyMedian` and their noise against
the neighbours on the reference plane, that noise `/ sqrt(N)`; `SkyShows` decides for the `cer`
row and the third paragraph alike whether there is a sky to set 1 ADU against, on the sky as
the two print it, one decimal above `0.0`, and `SkyHidden` gives both the clause for a sky that
does not come out above the black, R-080, ADR 0081), the thresholds from `Th` times the normalisation, what was
found from `LeakVerdict` (`ConstantLight`, the lit frames, the offset). `CameraFacts.For` maps
a camera name to its published figures (one entry, the D3300; a name containing `D3300` in any
case) and `GainAt` interpolates the gain on the log2 scale between the listed ISO stops,
returning null outside them, so a row never guesses; when `For` returns null the `electroni`
row says `necunoscut pentru <camera>`, the `saturatie` and `zgomot de citire` rows drop the
source's figures, and the first paragraph gains its last sentence, built in `Paragraphs` from
the first dark's `Camera` or the words for no camera (ADR 0023). The words are plain (R-081,
ADR 0028): `PlaneWords` names the reference position as the green pixels `G1` when its name
starts with `G`, by its name alone for another colour, and as `pixelii P2 (unul din patru;
fisierul nu spune culorile)` for frames that give no colour order: `FrameStack.PlaneName` then
names the four positions `P1` to `P4` (`PositionName`, told back by `IsPositionName`) in place
of the copied `Mosaic.Label`'s `CFA[row,col]`, whose comma broke the CSVs' headers, and
`DarkReport.HeaderLine` says which position is which (R-020, R-082, ADR 0080).
`CameraFacts.SourceWords` is the one
provenance phrase, after `Cifre pentru <camera> de pe` in the `electroni` row and in brackets
when the ISO is outside the table. The console writes the rows as
`label : value` and the paragraphs through `ScaleReport.Wrap` at 96 columns with a four-space
indent; the window binds `Rows` and `Paragraphs` as they are, so a paragraph names nothing only
one of the three has: the fourth names the maps as the window's tab and as the files whose
names start with `DarkOutputs.MapFiles`. `StackNoise.Of` holds the lights'
sky median, the noise of one light and the count on the reference plane with the mean and
median stack's noise, the lights' share, that noise / sqrt(N), plus the dark master's noise in
quadrature (the master is subtracted from every light alike, so its noise does not average
out). The noise of one light and the lights counted are check 9's: `Of` calls
`LightsAnalyzer.NoiseOnPlane`, as `DarkVerdictAnalyzer.EnoughOf` does, and multiplies by the
darks' factor with the same expression, so `StackNoise.LightNoiseAdu` equals
`StackLimit.LightNoise` to the last digit and the stack of the scale section is the one check 9
judges (ADR 0075); `LightsAnalyzer.GivesNoise` is the one test of which lights count, and the
sky's median is taken over those. Both sides of the sum
are in the darks' raw ADU: each light's sky median is multiplied by
`LightFigures.ToDarks`, the darks' factor over the light's, which `LightsAnalyzer.Analyze` sets
from `FactorOf` when it measures the light, and its noise is divided by `FactorOf` in
`NoiseOnPlane` and multiplied by the darks' factor, which is the same product;
`StackNoise.Scaled` says that more than half of those lights are at other settings than the
darks, so the medians are those of brought figures. A light is at other settings when
`FrameStack.SameSettings` says so of its metadata and the darks' (`LightFigures.OtherSettings`,
set beside `ToDarks`; `DarkSeriesAnalysis.FirstStacked` is the darks' side): the rule that keeps
a frame in a stack, with check 1's tolerance on the exposure, each setting compared when both
give it, which are the settings `FactorOf` brings a light by, so the note never speaks of
figures that were not brought (ADR 0060). It is not read back from the
factor, which is exactly 1 for twice the ISO at half the exposure and falls on either side of
the tolerance by rounding. When `Scaled` is true the `cer` row says the
figures were worked out for the darks' ISO and exposure, and the third paragraph, which gives
the same figures, opens with that sentence (`Paragraphs`, `onALight`). Check 9 brings the noise of a light to
the darks' settings the same way, through `NoiseOnPlane`.
`ScaleReport.AgainstMasters` turns a light in raw ADU into the words and the bold parts of its
ratio to the dark master's noise (`NoiseVsN.MasterNoise`) and to the stack's, used by the
`ce s-a gasit` row and by check 3's `lumina pe cadre`, `lumina constanta` and
verdict rows in `DarkReport`. A `ReportRow` carries `Bold`, the value's substrings the window
emphasises (ADR 0016); the console ignores it.

## The lights, the index and the partner in the run

Before anything is decoded, `DarkSeriesRun` looks at the session's darks: none (a lights-only
session, ADR 0011) and no `--against` is the refusal `RunReport.LightsOnlyNeedsPartner`; none
and a partner opens the partner (`SessionFolder.Open` without the lights-only flag), takes its
darks as `darkPaths`, recomputes check 1's match with the partner darks' metadata
(`InventoryRun.ReadAll`, kept in `Inventory.PartnerDarks` so the `aparat` row counts their
camera), records the partner's root in `Inventory.DarksFromPartner` and
`DarkSeriesResult.DarksFromPartner` (which `DarkOutputs.WriteAll` refuses as an export folder,
like the session and the chosen lights' folder, each named by `DarkOutputs.OutFolder` in the
refusal; the writer reads the partner's folder from `DarkSeriesResult.PartnerFolder`, the
folder as the run was given it, set whenever a partner was given, so that a partner that failed
and left `Partner` null is still kept clear), keeps the partner's own label in `DarkSeriesResult.DarksFromPartnerLabel` for the
`dark-uri (partener)` row, labels the session on its lights' index once the lights are measured
(R-066, `lights-and-index.md`, "The index") and skips `MatchPartner` (the
darks are the partner's); a partner that does not open fails the run with its own message
prefixed `partenerul: `, so the window's problem card names the right folder. The progress phase then reads
`Se citesc dark-urile partenerului`. After the verdicts, `DarkSeriesRun` computes the index and the label of the darks' master
(`IndexAnalyzer.RankIndex`, `Label`), then, when the session has lights, hands their paths and
the darks' analysis to `LightsAnalyzer.Analyze` (the lights are decoded one at a time and
dropped), and, with `--against`, opens the partner folder, loads its darks into a `FrameStack`,
reduces them to a median master (`DarkSeriesAnalyzer.MedianMaster`) and matches the session's
master against it (`MatchPartner`): the partner is opened with `SessionFolder.Open` like the
input, so a session or a bare folder both work; a partner with no decodable frame is reported
by its file errors, one of another size by the two sizes, and a frame that fails or has other
settings is counted (`Failed`, `FirstError`) and makes the result an error; its
`PartnerAnalysis` carries the
first decoded frame's settings and the stack's normalisation, the index and label of its
master, the session's darks over it (`IndexAnalyzer.SharedRatios`, the partner as reference),
the lights over it (`IndexAnalyzer.Chain`, or each light's ratio in the files brought by its factor over the partner's when a set does not give both settings, `lights-and-index.md`), and the overlap of the two hot-pixel sets at
`Th.PartnerOverlapAdu` (50 ADU-eq): the session's pixels above 50 that the partner has above
50, and the partner's above 50 that the session has above `Th.HotAdu`, each at its own
normalisation (the partner's at the session's times the partner's over the session's from the
settings both give, unless both give both, ADR 0060). Each group is released before the next is decoded. A
failure of the lights or of the partner is an error carried in the result (`LightsError`,
`PartnerError`), printed in its section, and does not stop the rest of the report. `DarkReport`
writes section 2, `INDEX` (the index, the label, the lights' equivalent index, the partner's
lines and the chained lights-over-partner ratio) and `TABEL PE LIGHTS`; one `MatchText` words
every match verdict, the lights' and the partner's, from where the set's hot pixels are (`in
lights`, `in dark-urile sesiunii`) against the master (`in dark`, `la partener`), the lights'
with their `TraceFigures`: a verdict the traces relaxed says the ratio is outside 0.9 .. 1.1 and
why the dark is still taken as it is, one left a few degrees off (`Near`) how much is left
(R-067), and a master at other settings takes the `REFA` words at every measured ratio (ADR 0055,
ADR 0070), a set that shows none of the master's hot pixels keeping its own text; `TraceRow` words
the `ce ramane` row of section 2, a hole for a ratio under 1 and a rest for one over it, and
gives none when the ratio is unmeasured or sits around zero; and `Warmth`
turns a match's degrees into the clause of the INDEX rows (`adica cu 7.5 grade mai reci decat
partenerul`; `la aceeasi temperatura` under `Th.SameTemperatureCelsius`; none for a ratio that
gives no degrees); `DarkOutputs.LightsCsv`
writes `darkscheck-lights.csv` beside the darks' and biases' writers, with the columns `index,
file, time, exposure_s, iso, error`, then per plane `<P>_sky_median, <P>_sky_sigma,
<P>_local_sigma`, then `candidates, isolated_hot, amp_ratio_median, amp_ratio_q25,
amp_ratio_q75`. How the two analyzers work is in `lights-and-index.md`.

## The report as rows

`DarkReport` builds the report as data first (ADR 0009): `HeaderLine` is the `=== DARK-URI`
line, `HeaderRows` the rows under it (`1 ADU-eq`, `pasul valorilor`, the biases' warnings),
`Sections` the nine `ReportSection(Check, Title, Rows)` of checks 2 to 9 and INDEX, in the order
the Rezumat shows them and numbered as they stand, each named by its `ReportCheck`, by which the
window and the core's tests find it (ADR 0046), `FrameRows` and
`LightRows` the two tables as `DarkTableRow` / `LightTableRow` of formatted cells, with
`FrameTableHeader` and `LightTableHeader` as the header lines, each column name ending where its
figures end (the file and the time, left-aligned, start where theirs start). `Write` prints exactly those:
a row as `    {label,-19}: {value}`, a table row with the console's column widths
(`FrameLine` for a dark: the cells, then the row's `Note` after the last column when the frame
is off the end of the series, `End` being its degrees from that end or `-` without one), a file
name cut to 20 characters at print time only. The header line takes the scale's source as
`FrameStack` words it: a raw's `libraw (exact)`, the copied reader's label, becomes
`citite exact din raw` (`RawSource`), a FITS says its bits and where its white and black came
from, and `HeaderLine` puts only a FITS's words in brackets. The `1 ADU-eq` rows, the header's
and the scale section's, call a set at
the reference settings themselves (`AtReference`: ISO `Th.NormIso` and `Th.NormExposureSeconds`)
by those words and any other set, a factor of 1 at ISO 800 and 60 s included, by its factor.
`WarmingChartNote` is the sentence the window
puts under its warming chart: the end of the series and the band of the frames to discard,
when there is an end. Check 4's rows (`EndRow`, `OffEndRow`, `Drift`) take the camera's
direction from `Warming.Cooling`, set once in `WarmingOf` (the end under the first frame;
without an end, `DeltaCelsius` negative), print every distance to the end unsigned with "above"
or "below" (`FromEnd`, and `FromIt` where the sentence has just named the end; "level with"
within 0.05 °C), name the end by `EndWords` (the average of the last five frames, a median said
as ADR 0035 says), and give the `REFA` advice of a cooling series as three times `TauMinutes`
rounded up to a multiple of five, or without minutes when `TauMinutes` is NaN (ADR 0038,
ADR 0043); a series without an end says why by `NoEnd`, too few frames or hot pixels that do not
show in its last ones. An `ATENTIE` for a master far from the end names the side: under it the
colder frames of the start pull it down, above it the warmer ones pull it up and the cause is
named.
Every side text, check 3's, the note's and the ADU scale section's, names a side
with its preposition (`SideWithPreposition`: `latura de sus`, `latura din dreapta`). A frame
whose hot pixels do not show at all (a ratio at or under 0) is off the end in `WarmingOf`,
and `FrameRows` gives it its own reason, with no degrees; `NoiseColumnTip` and `HotColumnTip`
are the hints of two columns that name the series' pixels. A `ReportRow` reads its own verdict word off the
value (`Verdict`: OK, ATENTIE, REFA or NEMASURAT, or their English WARNING, REDO and UNMEASURED, when the value
opens with it as a word, or ATENTIE (WARNING) when that is the row's label, the warnings about frames that failed; `Rest` the value without
a leading word and the `: ` or space after it, the whole value otherwise), so the window shows
the chip and the rest without parsing prose; the word list and the split live here, in
`ReportRows.cs`. `InventoryReport.HeaderRows` gives the session lines the same way and
`WriteHeader` prints them. Every sentence stays in the reports' private helpers, unchanged by
the refactor; the goldens pin the text. The two figures the window charts and the tables both
need are properties of the records, not of the window: `ResidualFigures.RowBandingRatio` and
`NoiseVerdict.OutlierLimitAdu`. `DarkOutputs.MapRaster` is the grey raster of a binned map (each block a
`MapScale` square stretched from the 1st to the 99th percentile), what `WriteMap` encodes as
PNG and what the window shows as an image.

A `ReportRow` may carry more than its line (ADR 0041): `Lines`, the statements the window
shows one under the other, which the value holds joined by `; ` (`StabilityRow`: the four
statements of `Stability`, or its one unmeasured line without `Lines`; INDEX's `pixeli comuni`
row: its two; the verdicts of checks 3 and 4, through `ReportRow.WithStatements`, which cuts
`Rest` with `StatementsOf` at every `; ` outside round and square brackets and sets `Lines` only
for two or more, so the value and the console's text stay as they were, ADR 0047); `Table`, a `ReportTable(Header, Rows, Note)` of formatted cells the window draws
under the label while the console prints the value alone (`OverlapRow` for the two overlap rows
of check 2, one row per hot level, `peste 10`, `20 din 20`, `100 %`; `FramesRow` for check 9's
`cu n cadre`, one row per `FramesPoint` with the frames, the master's noise, the change against
now, with lights the stack's figure, and the rating, four or five columns; the
note is the value's bracket hint without its brackets, empty when the value has none, and for
`FramesRow` led by the name of the column it explains, `stack mai zgomotos cu: `, which the console's
bracket leaves out since the console prints no column); `Choice`, a
`ReportChoice(Label, Options, Selected)` the window offers above the table and the console
ignores (`FramesRow` with lights alone: the limits of `Th.StackNoiseLimits` as percents, the one
in force selected, ADR 0051); `Summary`, false on check 6's three
count rows, which the Rezumat's card leaves to the Pixeli fierbinti tab; and `Alert`, true on the
rows the window draws large and red and the console prints as they are (check 1's match when it
is a WARNING, a verdict against a master made at other settings, ADR 0055). Check 9's other rows are
plain lines: `CurveRow` prints the last point of `NoiseVsN.Curve` beside what the frame's sigma
gave to expect, `EnoughFrom` the frames needed, the limit in force first and the other limits'
after it, and `EnoughVerdictText` the verdict, with the frames that could be left out
(`Frames - FramesNeeded`) when there are any and no dark was skipped by the frame cap: `Frames`
is `DarkSeriesAnalysis.Used`, the frames read, which above the cap are only some of the
folder's, so the table's `(acum)` row and the frames needed speak of the frames read.
`StackPercent` prints the stack's figure with one decimal, or with more, up to four, while the
text would be that of one of `Th.StackNoiseLimits` for a figure that is not that limit, since the
verdict, the ratings and the frames of every limit are decided on the unrounded figure. Check 2 ends with
`index dark-uri` (`index partener` when the darks are the partner's), the darks' tag, and
`index lights`, the lights' equivalent tag with the parenthesis INDEX's `lights` row also uses,
both from `LightsLike` (`IndexFigures.TagFor` on `LightsIndex`; null, and no row, when it is
NaN: not measured, or lights that show none of the dark's hot pixels, R-064), then the verdict
(R-056).

## Measured

On the owner's machine (8 cores, 32 GB; 4 decoding threads), 2026-10-11: the Smida session
(30 biases then 20 darks, 24 MP NEF) runs in 35 s with a peak working set of 4.5 to 4.7 GB
once the memory knob is set (14 GB without it), the 30-frame library in 24 to 26 s and 2.9 to
3.3 GB (runs of 2026-10-11 and 2026-10-16). The figures
agree with the prototype on every line of `docs/validation.md` (V-003, V-004) to the
tolerances recorded there, the definitional differences listed in its History.
