# 0126. A width over the limit is never recommended, and the texts around it agree

Date: 2026-11-22
Status: accepted 2026-11-22

## Context

A width over `Thresholds.OversizeCm` (100 cm) is marked `(over the limit)` in the size table
and is never the reference row while a narrower one passes (R-073). Three texts of section 4
contradicted that table (CR-026 of the code review of 2026-11-13):

1. On a frame without stars, with `--sizes 80,100,120 --distance 3`, the report said "Without
   stars it cannot be measured how much detail the image holds" and, two lines on, "the sizes
   over 100 cm have enough detail, but are not recommended".
2. The same report said "the file can be printed up to 100 x 67 cm" and called that "a limit
   of the file", though the 120 cm row passed the same test: the reach was the reference row,
   which stops at 100 cm for reasons that are not the file's.
3. With stars and `--sizes 120,150 --distance 5`, no row is under the limit, the reference row
   falls back to the smallest, and the report said "Recommended: a 120 x 80 cm image", with the
   row marked `120 *` and `(over the limit)`, then "the sizes over 100 cm ... are not
   recommended".

## Decision

The owner's choice on 2026-11-22, the wordings shown beside the old ones.

1. Without stars the note on the sizes over the limit speaks of pixels:
   `the sizes over 100 cm have enough pixels, but are not recommended`
   (`marimile peste 100 cm au destui pixeli, dar nu se recomanda`). With stars it stays as it
   was, "enough detail".
2. Without stars the reach is the widest row of the list that passes the pixel test, over the
   limit or not: `the file can be printed up to 120 x 80 cm (127 dpi)`. No size is recommended
   on such a frame anyway, so the sentence is only about the file, and the 100 cm limit no
   longer stands in it for the file's own; the note on the sizes over the limit follows it.
   "A limit of the file" is exact when a wider width of the list fails; when the widest one
   passes, the list ends before the file does, as it did before this change with the default
   widths, and the sentence still calls that the file's limit (left as CR-084).
3. A row over the limit is never recommended: `SizeRow.Recommended` is false on it, so the
   table has no `*` there, and `PrintSizeResult.RecommendedRow` is null. When the stars are
   points at such a reference row (every width of the list is over the limit), section 4 says,
   at Ok level:
   `No size is recommended: every width of the list is over 100 cm. From 5.0 m the stars look
   like points even at 120 x 80 cm; add widths up to 100 cm to get a recommendation.`
   (`Nu se recomanda o marime: toate latimile din lista trec de 100 cm. De la 5.0 m stelele se
   vad ca puncte si la 120 x 80 cm; adauga latimi pana la 100 cm ca sa primesti o
   recomandare.`), and the table's legend reads `no recommended row: every width of the list is
   over 100 cm` (`fara rand recomandat: toate latimile din lista trec de 100 cm`).

Ok, not Attention: nothing is wrong with the image; the list of widths is what leaves the
question open, and the sentence says what to type.

4. Added the same day, after the review of the branch (CR-084, its second text; the owner's
   choice of two wordings). Without a distance no size is recommended and the sentence names
   the largest width under the limit, "up to 100 cm ... it looks equally sharp". With every
   width of the list over the limit the reference row is the smallest of them, and the
   sentence said `up to 120 cm` of it though the wider ones pass the same test. There it now
   names no width:
   `Without a viewing distance no size is recommended, and every width of the list is over 100
   cm. The image looks equally sharp at any size, because a larger print is viewed from farther
   away; choose the size by the wall. If it will be seen from close up (a hallway, an office),
   give the distance and add widths up to 100 cm: then the program can choose a size.`
   (`Fara distanta de privire nu se recomanda o marime, iar toate latimile din lista trec de
   100 cm. Imaginea arata la fel de clara la orice marime, fiindca un print mai mare se
   priveste de mai departe; alege marimea dupa perete. Daca va fi privita de aproape (hol,
   birou), da distanta si adauga latimi pana la 100 cm: atunci programul poate alege o
   marime.`). The evidence is unchanged. The sentence first ended `give the distance: then the
   program can choose a size`, as the usual one does; the review of that commit pointed out
   that from such a list a distance alone gets no size chosen (point 3), and the owner chose
   the ending that asks for widths too. The second line of the table's legend, shown to the
   owner with it, says the same whenever no distance is given and every width of the list is
   over the limit, the stars points or discs at their usual distance: `the wall chooses the size; give a viewing distance and widths up to 100 cm so that
   the program can choose one` (`marimea o alege peretele; da o distanta de privire si latimi
   pana la 100 cm ca programul sa poata alege una`).

## Alternatives rejected

- **Name the cap as a cap in the starless reach** ("up to 100 cm, the largest size the program
  suggests"): two limits in one sentence, on a frame for which no size is suggested at all.
- **The new sentence as an Attention**: it would raise the verdict of a sound image because of
  a parameter.
- **Recommend the smallest oversize row with a warning**: the table says of that very row that
  it is over the limit.
- **Drop "up to X cm" from the sentence without a distance in every case** (for point 4): one
  text, always true, but the usual case loses the size with the passepartout and the frame.
  (First rejected also because "a golden moves": none holds that sentence. Told so, and that
  point 4 leaves a rest, the owner kept point 4.)

## Consequences

- The reference row itself is chosen as before (the largest passing row under the limit, else
  the smallest), so the plateau of section 1 is judged at the same dpi.
- With the default widths, none over 100 cm, no text changes; no golden moves.
- When the stars are discs at every size and every width is over the limit, the sentence "From
  5.0 m the stars look like discs ..." stays, and the row loses its `*`.
- Not changed: the first text of CR-084. Without stars, when the widest width of the list
  passes, section 4 still calls that width "a limit of the file"; the owner chose no wording
  for it on 2026-11-22, and the entry stays open for it.
- The rest point 4 leaves, also under CR-084: with a list that has widths on both sides of the
  limit (`--sizes 60,120`) the sentence without a distance still says `up to 60 cm`, the
  largest width under the limit, though the 120 cm row passes the same test; with `--sizes
  40,60` it says `up to 60 cm`, where the list stops.
- Guards: `R073_ARowOverTheLimitIsNeverRecommended`,
  `R073_WhenEveryWidthIsOverTheLimitNoSizeIsRecommended`,
  `R074_WithoutStarsTheReachIsTheWidestWidthThatPassesAndTheNoteSpeaksOfPixels`,
  `R073_WithoutADistanceAndEveryWidthOverTheLimitNoWidthIsNamed`.
