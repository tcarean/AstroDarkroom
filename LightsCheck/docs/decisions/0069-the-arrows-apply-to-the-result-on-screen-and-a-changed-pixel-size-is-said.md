# 0069. The arrows apply to the result on screen, and a changed pixel size is said

Date: 2026-11-21
Status: accepted 2026-11-21

## Context

The window's top bar has four inputs: the pixel size, the thread count and the two SynScan
arrows, EAST and NORTH. R-029 and R-041 said they are read when a folder is opened. After a
result was on screen, changing one of them changed nothing in the tabs and nothing said so:
with EAST moved from `→` to `←` the top bar showed `←` while the `dithering` column, the bars'
tips and the CSV written by `Write the files...` still used `→`, though the selector's own tip
says it only names the moves. The review of 2026-11-13 left it to the owner (CR-023, evidence
`owner`): the timing was a requirement; what was missing was any sign of it.

Read in the code on 2026-11-21:

- The arrows enter no figure. Only `SeriesReport.MoveCell`, `SeriesReport.MoveArrows` and the
  step tip read `SeriesResult.Arrows`; nothing in `Analysis/` does.
- The pixel size enters the figures: `PixelPitch.Choose` picks it, the scale in arcseconds a
  pixel comes from it, and `SeriesAnalyzer` is handed that scale. A typed size is used only
  when the frames carry no `XPIXSZ` (R-066).
- The thread count changes how fast the frames are read and no figure.

## Decision

The owner chose, on 2026-11-21, among three options:

- **The arrows apply at once.** Changing EAST or NORTH while a result is on screen writes the
  result's texts again with the new arrows, with no new analysis: the `dithering` column of
  the Frames tab, the bars' tips, the Report tab, and the files written afterwards. The frame
  selected in the Frames tab stays selected.
- **A changed pixel size is said.** While the pixel field holds a size with which a new
  analysis of the same frames would use another pixel size than the result on screen was made
  with, a line under the top bar says so, with both sizes, and that the folder has to be chosen
  again (R-098 quotes it). The line goes when the field is put back. It is not shown when the
  frames carry their own size, since a typed one is not used then. A wrong value is read as a
  blank field: it says nothing after an analysis made with the field blank, and after one made
  with a typed size it is a change like any other, to the size a blank field gives.
- **The thread count says nothing.** It changes no figure of the result.

The texts were approved with the plan of the task
(`docs/plans/2026-11-21-fix-cr-022-to-cr-026.md`).

## Alternatives rejected

- **A line for the arrows too, and nothing applied at once.** It tells the user to run the
  whole analysis again, minutes on a real session, to change a label the result already has
  everything for.
- **Leaving it as it was**, the entry closed as deliberate. The top bar then shows one arrow
  and the tabs and the files use another, with nothing on screen that says which is true.
- **Running the analysis again by itself when the pixel size changes.** The field is typed
  letter by letter, and an analysis takes minutes; a size typed half-way would start one.

## Consequences

`MainViewModel` keeps the result and can write its texts again, so `Populate` must stay
something that only arranges a result. Whether a typed size would change the pixel size is
asked of the core (`SeriesReport.PixelChange`, which calls `PixelPitch.Choose` on the result's
frames and writes the two sizes), so the window decides nothing about them. The frame selected
in the Frames tab is selected again after the texts are rewritten, which reads its cut-outs a
second time. A new input in the
top bar has to be placed in one of the three groups: it names something, it enters the figures,
or it changes neither.
