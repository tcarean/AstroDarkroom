# 0004. The day comes from the photo's EXIF, else from the file's modified date

Date: 2026-12-26
Status: accepted 2026-12-26

## Context

The day in the prefix should be the day the photo was taken. Measured on 2026-12-26 on 3311 of the
owner's 6555 photo files, spread over all the folders:

| type | read | with an EXIF capture date | file's modified date on another day |
| --- | --- | --- | --- |
| `.nef` | 2681 | 2681 | 5 of 2681 |
| `.cr2` | 339 | 339 | 339 of 339 |
| `.arw` | 1 | 1 | 1 of 1 |
| `.jpg` | 229 | 221 | 170 of 225 with any EXIF date |

So the modified date cannot come first. The first draft of this decision refused it altogether; on
reading it, the owner asked for it as the fallback when a photo has no other date. All 467 `.jpg`
and `.jpeg` files were then read, and 27 have no capture date:

- 10 have the EXIF field `DateTime`; for 9 of them it says 6 to 10 March 2022 and the modified
  date 15 May 2022, for the tenth the two agree;
- 17 have the modified date only; in the 3 whose names hold a day, it is the modified date's day.

In a sample of 1677 files, 23 of 181 folders held photos of more than one day, 11 of them within 14
hours: one night.

## Decision

The date is the first there is of EXIF `DateTimeOriginal`, `DateTimeDigitized`, `DateTime` and the
file's modified date (R-003). One from the last two is uncertain: the photo is renamed by it, and
the list says so before the rename (R-004, R-007). Each photo gets its own day.

## Alternatives rejected

- **No rename without a capture date.** The owner prefers a likely day to none.
- **The modified date right after the capture date, `DateTime` left out.** It gives the day of a
  copy, two months late, for 9 of the 10 photos that have both.
- **The fallback without a mark in the list.** A wrong day in a name looks like a right one; the
  time to notice is before the rename.
- **One day for the whole folder.** Android phones name each photo by its own day, which is what
  the owner asked for; for a night that passes midnight, a text such as `sesiunea1` keeps the
  photos together.

## Consequences

Practically every photo can get a day. A photo without EXIF that was edited or saved again after it
was taken gets the day of that save. A camera whose clock is wrong gives wrong days, and those are
not marked; the list shows the date and time read.
