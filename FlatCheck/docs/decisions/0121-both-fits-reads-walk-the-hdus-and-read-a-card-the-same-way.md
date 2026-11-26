# 0121. Both FITS reads walk the HDUs the same way and read a card the same way

Date: 2026-11-26
Status: accepted 2026-11-26
Supersedes: 0105 in part (the header-only read looking at the primary HDU alone)

## Context

`FitsReader` has two reads of one file. `LoadFull` reads everything: it walks the HDUs to the
first one that holds a 2D image (R-136, R-139) and returns that HDU's header with the pixels.
`LoadHeader` reads a header without the pixels, for the window (the Sintetic tab's prefill and
master size, the Split tab's pixel count, the Structure tab's recompare). ADR 0057 gave the two
one keyword function and one magic check, and the comments said they "cannot read a card
differently". The review of 2026-11-13 (CR-029) found that they did, in two ways:

- **Which HDU.** `LoadHeader` returned the primary HDU's header, whatever it held. On an empty
  primary plus an image extension the full load gave the focal length, the camera, the CFA
  order and the size of the extension; the metadata read gave none of them and a size of
  0 x 0. R-009 and R-136 recorded it as two refusals the reads did not share.
- **Which value.** `LoadFull` cut every value at the first `/` (the old known issue 1), so
  `INSTRUME= 'A/B cam'` read `A`; `LoadHeader` had its own code, aware of the quotes, and
  read `A/B cam`. It also took the value from one column further, so a number written right
  after the `=` lost its first digit there and not in the full load.

`LoadHeader` also stopped after 1000 header blocks and answered with what it had read, as if
the header ended there (CR-048).

## Decision

The owner's choice of 2026-11-26, between "one walk and one card reading" and "one card
reading only, the metadata read staying on the primary HDU":

1. **One card reading**, `FitsReader.ValueOf`: the value starts after the `=` of column 9; a
   value that begins with a quote is a text and ends at its closing quote, a doubled quote
   inside being one quote, as the standard writes it; any other value ends at the comment's
   `/`. A text whose quote never closes is read as before: cut at the first `/`, quotes
   trimmed. One block loop, `AddCards`, serves both reads.
2. **One walk**, `FitsReader.Classify`: from an HDU's header it says whether the HDU is the
   image and how long its data area is, and makes the refusals the full load made (a
   tile-compressed image, an axis count or an axis the standard does not allow, a `BITPIX` that
   is missing or not read, a data area the file does not hold). `LoadFull` reads the image it
   finds; `LoadHeader` seeks over the data areas it steps over and returns the header of the
   HDU that holds the image, without reading a pixel.
3. **The one refusal they do not share** is the image's own pixels cut short: the metadata
   read never reads them, the header of such a file is whole, and the Sintetic prefill still
   answers on it (R-009, unchanged). Everything else the full load refuses, the metadata read
   now refuses with the same exception and message: a compressed image, an impossible header,
   a file with no image, a table cut short before the image. An image this reader refuses
   anyway (`BITPIX` 64) whose pixels are also cut is refused by both for the cut, the reason
   the full load meets first.
4. The cap of 1000 blocks is gone: a header ends at `END` or at the end of the file.

## Alternatives rejected

- **One card reading only.** The value would agree, but the window would still show 0 x 0 and
  no focal length for a file whose image sits in an extension, a file the console reads
  whole, and the two reads would keep two answers to "which HDU is the image".
- **The full load's cut at the first `/` for both.** It is the simpler function and the one
  the real masters were validated with, but it is wrong by the standard for every text with a
  slash, and the metadata read already read those rightly.
- **Refuse cut pixels from the metadata read too.** It would make the two reads refuse exactly
  the same files, at the price of a prefill that says nothing about a file whose header is
  whole; R-009 chose the other way on purpose.

## Consequences

- Known issue 1 (a value cut at the first `/`) is marked fixed in `known-issues.md`, where its
  number stays, since other notes cite the items by number. On the keys the
  tool reads from Siril's files (numbers, `BAYERPAT`, `ROWORDER`, `INSTRUME`, `DATE-OBS`) both
  readings give the same value, so no figure on the real masters moves: the validation of
  2026-11-26 passed on all 36 cases, 33 of them on the recorded figures to the last digit, and on
  the three that differ from their records inside the tolerance (V-005, V-037, V-038) the
  console built from `main` prints the same figures as this one.
- A header the window used to prefill from and the full load refused (a compressed image) now
  fails the prefill with the full load's sentence, which says what to do with the file.
- The window loses what only the primary HDU said: on a file whose empty primary carries
  `FOCALLEN` or `INSTRUME` and whose image extension does not, the prefill used to find them
  and now does not, as the console never did. The two applications agree, on the image's own
  header.
- LightsCheck copies `FitsReader.cs` (its ADR 0003): its copy is the older one until a task
  there takes this one.
