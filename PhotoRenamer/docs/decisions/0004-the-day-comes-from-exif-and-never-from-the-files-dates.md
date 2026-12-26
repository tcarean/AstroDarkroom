# 0004. The day comes from the photo's EXIF, never from the file's dates

Date: 2026-12-26
Status: proposed

## Context

The day in the prefix must be the day the photo was taken. Measured on 2026-12-26 on 3311 of the
owner's 6555 photo files, spread over all the folders:

| type | read | with an EXIF capture date | file's modified date on another day |
| --- | --- | --- | --- |
| `.nef` | 2681 | 2681 | 5 of 2681 |
| `.cr2` | 339 | 339 | 339 of 339 |
| `.arw` | 1 | 1 | 1 of 1 |
| `.jpg` | 229 | 221 | 170 of 225 with any EXIF date |

Programs that edit or copy a photo change the modified date; the capture date stays. In a second
sample, 23 of 181 folders held photos of more than one day, 11 of them within 14 hours: one night.

## Decision

The day is EXIF `DateTimeOriginal`, else `DateTimeDigitized`, as the camera's clock wrote it
(R-003), and each photo gets its own (R-004). A photo without either is not renamed with the day
as prefix; it is shown first in the list with the reason. The text prefix still works for it.

## Alternatives rejected

- **The modified date when there is no EXIF date.** It is the wrong day for every `.cr2` measured
  and for 170 of 225 JPGs, and a wrong day in a name looks like a right one.
- **One day for the whole folder.** Android phones name each photo by its own day, which is what
  the owner asked for; for a night that passes midnight, a text such as `sesiunea1` keeps the
  photos together.

## Consequences

Photos sent through chat programs, which remove the EXIF, cannot get a day. A camera whose clock is
wrong gives wrong days; the list shows the date and time read, so it can be seen before the rename.
