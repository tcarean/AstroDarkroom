# 0080. The positions of frames without a colour order are named P1 to P4

Date: 2026-11-27
Status: accepted 2026-11-27

## Context

Every figure is taken per position of the 2 x 2 square of the mosaic, and a position is named
by its colour, read from the file's colour order: `R`, `G1`, `G2`, `B` (R-020). A FITS that
gives no order (a mono camera, a capture program that does not write `BAYERPAT`) had its
positions named by the copied reader, `Mosaic.Label`: `CFA[0,0]` to `CFA[1,1]`. The code review
of 2026-11-13 (CR-034, `confirmed`) found two things wrong with that name:

- it holds a comma, and the CSVs' header cells are the plane's name plus the figure's, not
  quoted: the darks' header had 80 fields more than each row, the biases' 32, the lights' 12,
  so a spreadsheet shifted every column;
- it reached the texts (`pixelii CFA[0,1]`, `5 pixeli CFA[0,1] se schimba mult`), where R-082
  allows no `CFA`.

Every fixture of the tests was RGGB, so no test met it.

## Decision

The owner chose on 2026-11-26, the option recommended:

1. **The four positions are `P1`, `P2`, `P3`, `P4`**: top-left, top-right, bottom-left,
   bottom-right of each 2 x 2 square, as the file is read. Short, without a comma, the same in
   both languages. `FrameStack.PlaneName` gives them when the stack has no colour order; the
   copied `Imaging/Mosaic.cs` is not changed (the rule "Copied files stay copies").
2. **The `=== DARK-URI` line says which is which**: `ordinea filtrelor de culoare necunoscuta
   (cele patru pozitii de pixeli se numesc P1 .. P4: stanga-sus, dreapta-sus, stanga-jos,
   dreapta-jos)`.
3. **A row that says which pixels a figure was measured on** reads `pixelii P2 (unul din patru;
   fisierul nu spune culorile)` (`the pixels P2 (one in four; the file does not say the
   colours)`). The rows that list the four positions read `P1 12  P2 9  P3 8  P4 3`, and check
   6's last statement `5 pixeli P2 se schimba mult ...`.
4. **The CSVs' columns** are `P2_median` and so on: a header has as many fields as its rows.

The reference position stays the second of the first row, now `P2`.

## Alternatives rejected

- **`TL`, `TR`, `BL`, `BR`**: they say the place at once, but are English in the Romanian
  report too.
- **Quoting the header cells and keeping `CFA[0,1]`**: the CSV would be right, and the texts
  would still name `CFA`.
- **Guessing a colour order**: it differs from camera to camera, and a mono camera has none.

## Consequences

- `FrameStack.PlaneName`, `PositionName`, `IsPositionName`; `ScaleReport.PlaneWords`;
  `DarkReport.HeaderLine`; R-020, R-026, R-082. The test fixtures can leave `BAYERPAT` out
  (`SyntheticDark.Bayer`, `SyntheticLight.Bayer`).
- A CSV written before this change for such frames has other column names.
- "Top" is the top of the frame as the program reads it; for a FITS whose rows are stored
  bottom-up that is CP-1 of the review, still open.
