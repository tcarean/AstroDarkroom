# 0121. The first screen says a file is written only on request, and a role names every use

Date: 2026-11-21
Status: accepted 2026-11-21

## Context

Three texts were written before the tool wrote any image and were not changed when it began to
(the code review of 2026-11-13, CR-018):

- The window's first screen, under "Open a finished image": `The tool measures and recommends;
  it writes no file to send to the lab.` Since ADR 0032 the Editare Curbe tab saves a FITS with
  a suggested curve, since ADR 0083 the Culori pentru hartie tab saves a FITS or a 16-bit TIFF
  fitted to the paper, of which ADR 0083 says "the file is what the lab takes", and since ADR
  0098 the crop tab saves the part for a frame.
- The role of `Wacton.Unicolour` in About (`ThirdParty.cs`) and in the README's table: the
  Dmax, the Curves Editing tab and the Soft proof tab. The Colours for paper tab uses the
  package too: `GamutFitRun` builds the table of the paper's limit with `GamutAnalyzer.Build`
  and asks `GamutAnalyzer.Outside` about the pixels near the limit, both round trips through the
  profile.

`THIRD-PARTY-NOTICES.md` had the same gap in its Role paragraph, which ends "It never changes
the image itself".

## Decision

1. The first screen, the owner's choice on 2026-11-21 of two wordings shown beside the old one:
   - `An already stretched TIFF, PNG or FITS - what you would export from Siril for print. The
     tool measures and recommends; it writes a new file only when you ask for one, and never
     changes the image you open.`
   - `TIFF, PNG sau FITS deja stretch-uit - ce ai exporta din Siril pentru print. Unealta
     masoara si recomanda; scrie un fisier nou doar cand i-l ceri, iar imaginea deschisa nu o
     modifica niciodata.`
   It names no tab and no kind of file, so it does not go stale with the next export.
2. A component's role names every use the tool makes of it. Unicolour's gains `for the Colours
   for paper tab` (`pentru tabul Culori pentru hartie`) in About, the README and the notices. The
   notices also say what the package does there, and that the colours of the saved file are
   moved by the tool's own code: the package still never changes the image.

## Alternatives rejected

- **Only "the image you open is never changed"**, without the files: shorter, but a user who
  reads "measures and recommends" does not learn that there is something to save.
- **List the three files on the first screen**: the README's opening paragraph does that; the
  first screen is one sentence, and a list is what went stale.

## Consequences

- The placeholder's text block is named `PlaceholderText`, for the test.
- Guards: `R110_TheFirstScreenSaysAFileIsWrittenOnlyOnRequest`,
  `R122_UnicoloursRoleNamesTheColoursForPaperTab`.
- The suite's notices (`AstroDarkroom/THIRD-PARTY-NOTICES.md`) give Unicolour's role in their own
  words and lack the tab too; that file is the suite's, for a task there.
