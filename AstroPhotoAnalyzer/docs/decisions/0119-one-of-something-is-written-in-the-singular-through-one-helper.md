# 0119. One of something is written in the singular, through one helper

Date: 2026-11-21
Status: accepted 2026-11-21

## Context

The texts interpolated a count before a fixed plural noun. `Fmt.RoCount` adds the Romanian "de"
from 20 on and has no singular; `ReportWriter`'s private `Clouds` and `Stars` did handle one.
The code review of 2026-11-13 (CR-016) gave the cases: the two starless validation images
measure exactly one star (V-010, V-013), so section 4 said `only 1 stars measured` / `doar 1
stele masurate`; one clean tile gave `in the 1 small areas of smooth sky`; and the Rezolutie tab
wrote a zone's stars itself, `1 stele` and `64 stele`, where the report behind the same tab says
`1 stea` and `64 de stele`. The same tab built `coltul ...` with a `Replace` on a name the core
wrote.

Looking for the family, two more places were found that the entry does not name: the FITS
reader's note (`1 valori in afara [0, 1] au fost taiate la citire`, and `25 valori` without its
"de"), which a test pinned as it was, and Appendix D's Romanian `stele: 1 masurate`.

## Decision

The owner's choice on 2026-11-21, with the old and the new wording side by side: every place of
the entry and the two found beside it.

1. `Fmt.Count(n, one, many, roOne, roMany)` gives a count with its noun in the language in use.
   It takes the words for one and for more, not a noun alone, because what stands beside the
   noun agrees with it: `1 stea masurata`, `5 stele masurate`; `1 value no longer fits`, `25
   values no longer fit`. The Romanian "de" is `Fmt.RoCount`'s, unchanged.
2. Section 1 names its tiles with an article, which has no form for one with a figure: `in the
   only small area of smooth sky` / `in singura zona mica de cer neted`, and `in the 11 small
   areas` / `in cele 11 zone mici` as before.
3. Where a pronoun follows the count it agrees too: `the curve lifts it over ...` / `curba o
   ridica peste ...` in the save's refusal.
4. Appendix D keeps `stars: 1 measured` in English, a label and a figure, and says `stele: 1
   masurata` in Romanian.
5. The Rezolutie tab's zone rows take the stars from `ReportWriter.Stars`, the text Appendix D
   prints, and the zone's name after "in" from the core (`StarRegion.NameAfterIn`: `the
   upper-left corner`, `coltul stanga-sus`), written beside `Name` where the zones are defined.
   The labels on screen do not change.
6. Added on 2026-11-21 after the review of the branch, which found five more counts of the
   family. The owner's choice, of three: the two an ordinary Romanian run meets take their
   "de" now: the TIFF reader's notes (`TIFF cu 32 de biti pe
   esantion, citit prin conversia ImageSharp`, where the crop tab already said `32 de biti` of
   the same file; `TIFF cu 20 de pagini`) and the map window's list of clouds (`(50 de dale)`).
   The pages and the patches cannot be one; the depth can, on a file of one bit, and that
   case stays as it is with the two others that need a file of one bit or a frame of one
   level: entry CR-083 of the review list.
7. The smooth areas have one text, `ReportWriter.SmoothAreas`, as the stars have, so the Export
   tab's view-model holds no copy of the four words.

## Alternatives rejected

- **A helper that takes the noun alone** (`Count(n, "star", "stars", ...)`) and leaves the rest
  of the sentence fixed: `1 stea masurate` is no better than `1 stele masurate`.
- **Only the places the entry names**, the reader's note and Appendix D's line going into the
  list as a new entry: the same defect, the same helper, and the first review of this list's
  fixes found the half an entry did not quote.
- **`in the 1 small area`** in section 1: an article before the figure 1 reads as a typing
  error in both languages.

## Consequences

- No golden moves: no scene of the console snapshots measures one of anything.
- `FitsReaderTests.R013_ANaNSampleIsClippedToZeroAndCounted` asserted `1 valori ... au fost
  taiate`; its expected text is the new one, an intended change of the output.
- The counts that cannot be one are left as they are (the smooth tiles of a noise that was
  measured, at least `NoiseMinTiles`; the stars of a frame that has enough; the places tried, a
  constant). Three that can be one on unusual input are left too, as CR-083: the bits of a
  1-bit TIFF or PNG, and the levels used after the shadows are lifted.
- `NameAfterIn` is a text in the user's language held by a record, so the diagnostic log leaves
  it out beside `Name` (ADR 0069).
- Guards: `R189_ACountTakesTheWordsForOneOrForMore`,
  `R189_OneOfSomethingIsWrittenInTheSingularInTheReport`,
  `R189_TheSaveRefusalOfOneValueIsInTheSingular`, `R189_TheClippedValuesNoteAgreesWithItsCount`,
  `R189_TheTabsCountOneInTheSingularAsTheReportDoes`, `R189_TheTiffNotesTakeDeWhereTheCountDoes`,
  and the captions' rule in `R130_TheMapCarriesTheFiveLayersTheCloudsAndTheirCaptions`.
