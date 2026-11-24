# 0073. A FITS keyword outside printable ASCII ends the header

Date: 2026-11-23
Status: accepted 2026-11-23

## Context

`FitsHeader.ReadCards` reads a header a 2880-byte block at a time, card by card, up to the card
whose keyword is `END`, and had no other way to stop than the end of the stream. A file that
starts `SIMPLE  =` and whose header has lost its `END` was therefore read to its end, every
80 bytes of its data taken for a card, before the message `FITS: the header ends before its
END card.`: the whole file was read for a message, 277 MB for the real FITS pair's size. The
review of 2026-11-13 listed it in its cleanup section (`docs/review/2026-11-13-code-review.md`),
and the owner took it into the task of 2026-11-23 with CR-028 and CR-029.

The standard allows only printable ASCII, 32 to 126, anywhere in a header, and a keyword only
upper-case letters, digits, the hyphen, the underscore and spaces. cfitsio, which Siril reads
with, has no cap on a header's length either; read on 2026-11-23 through its source
(`fitscore.c`, `getkey.c`), its search for `END` goes card by card and stops with an error,
`BAD_KEYCHAR`, at a keyword holding a character outside 32 to 126, with the hint that this "may
indicate a missing END keyword"; it does not check the value or the comment there. Binary data
has such a byte in the first eight of some card of a block unless it happens to be text: a
sample of a dark sky in 16 bits, for one, is stored with a high byte near 0x80 in the usual
unsigned file (`BZERO` 32768, as cameras and Siril write it) and near 0 in a signed one.

## Decision

`ReadCards` checks the keyword field of every card, its first 8 bytes, on the bytes as read, and
a byte outside 32 to 126 ends the header there with the message of a header cut short (R-019).
The value and the comment, columns 9 to 80, are not checked. The check reads the bytes, not the
text `Encoding.ASCII` makes of them, which turns a byte over 127 into a printable `?`.

## Alternatives rejected

- **A cap on the header's length** (a number of blocks or bytes). The standard has none, nor
  does cfitsio, and any number would one day refuse a long header that is right, such as one
  with a long history of processing steps.
- **Every byte of the card checked.** Closer to the standard, but cfitsio reads a card whose
  comment carries a degree sign in Latin-1 or a UTF-8 letter, which a capture program may write:
  the application would refuse a file Siril opens.
- **The strict keyword alphabet** (`A-Z`, `0-9`, `-`, `_`, space). It would also refuse a
  keyword in lower case, outside the standard but printable, for no gain against data: the
  printable range is what stops data, and it is what cfitsio checks.

## Consequences

- A header that lost its `END` is refused within the first block of its data, with the message
  it had; a file whose data happen to be all printable ASCII in those columns is still read to
  its end, as before.
- A header padded before its `END` with zeros, which the standard does not allow, is now
  refused at the first zero card; it was read before.
- Guards: `FitsHeaderTests.R019_AHeaderWithNoEnd_IsRefusedWithinTheFirstBlockOfItsData` (no
  more than two blocks read of 101), `R019_AKeywordWithAByteOutsidePrintableAscii_EndsTheHeader`
  (0, 31, 127, 128, 176, 255), `R019_AKeywordOfPrintableAscii_IsRead` (32, 126) and
  `R019_AByteOutsidePrintableAsciiInAComment_IsRead`.

Source: docs/review/2026-11-13-code-review.md (Cleanup); src/ImageVisualCompare.Core/FitsHeader.cs.
