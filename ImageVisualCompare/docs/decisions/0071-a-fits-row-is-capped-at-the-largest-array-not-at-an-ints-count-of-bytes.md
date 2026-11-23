# 0071. A FITS row is capped at the largest array, not at an int's count of bytes

Date: 2026-11-23
Status: accepted 2026-11-23

## Context

`FitsHeader` refuses as too large an image whose width is over `MaxWidth`, commented "the widest
row whose samples, at 8 bytes each, still fit one array", and set to `int.MaxValue / 8`,
268 435 455. The review of 2026-11-13 listed CR-027 (`docs/review/2026-11-13-code-review.md`):
an array holds at most `Array.MaxLength` bytes, 2 147 483 591, so the seven widths from
268 435 449 to 268 435 455 at `BITPIX` -64 pass the header and their row does not fit one.

Measured on 2026-11-23 on the worktree's build: `new byte[2147483592]` throws
`OutOfMemoryException` ("Array dimensions exceeded supported range."); `Bitmaps.Create` of
268 435 449 × 1 throws first in the application, WPF's `OverflowException` said as
`FITS: an image of 268435449 × 1 is too large to show.`, the message R-019 gives; and such a
header without its data is refused by the data's length,
`FITS: the file ends before the image data does.`. So the application showed the right message
with the data present; only `FitsRowDecoder`, used without the bitmap, would have failed with
.NET's text, and the comment on the limit was not true.

The owner chose on 2026-11-23, of two: the limit from `Array.MaxLength`, with a test; or the
entry rejected, since the application already says the right thing, and the comment corrected.

## Decision

`MaxWidth` is `Array.MaxLength / 8`, 268 435 448, for every `BITPIX`, as the cap was for every
`BITPIX` before: a header wider than that is refused at the probe as too large (R-019).

## Alternatives rejected

- **Rejecting the entry.** The application's message was already right; but Core's reader is
  tested and used without the bitmap, and its own limit would have stayed one it does not keep.
- **A cap per `BITPIX`.** Rows of 1 to 4 bytes a sample could be wider; but no bitmap of WPF's
  holds a row that wide either (`Bitmaps.Create` refused 268 435 449 at height 1), so the wider
  rows would only move the refusal from the header to the decode.

## Consequences

- The seven widths are refused at the probe, before anything is decoded, with the message they
  got from the bitmap before; a header of such a width without its data says too large, where
  it said the file ends early.
- Guards: `FitsHeaderTests.R019_AWidthWhoseRowOfDoublesIsLargerThanAnArray_IsTooLarge` (the
  first and the last of the seven) and `R019_TheWidestRowThatFitsAnArray_IsNotTooLarge`.

Source: docs/review/2026-11-13-code-review.md (CR-027);
src/ImageVisualCompare.Core/FitsHeader.cs.
