# 0043. Only the space pads a number or a keyword, and a keyword starts in column 1, as Siril reads them

Date: 2026-11-24
Status: accepted 2026-11-24
Supersedes: 0010 in part (the keyword trimmed at both ends)

## Context

The review of 2026-11-16 (ADR 0017) listed two things in its Cleanup section. `FitsHeader.GetInt`
read its value with `int.TryParse(value, out n)`, .NET's default integer styles in the current
culture: a character 0x09 to 0x0D before or after the digits was taken as white space, so
`NAXIS1  = <tab>100` read as 100, where its summary, `fits-header.md` and ADR 0010 said the value
is trimmed of spaces only; and a culture's own signs would have changed how a sign is read, where
`GetDouble` names the invariant culture. `GetDouble` read its number with `NumberStyles.Float`,
which allows the same white space. And `KeywordOf` trimmed the keyword field with `Trim(' ')`, at
both ends, so `  NAXIS1= 100` passed for `NAXIS1`, though FITS pads a keyword at its end alone;
ADR 0010 had chosen the space-only trim to keep 0xA0 and the control characters in a keyword, and
named `Trim(' ')` without weighing its front.

Measured on 2026-11-24 on 100 x 80 16-bit files: Siril 1.4.4 (`siril-cli` with an empty settings
file of its own, `load`) loads the file with a plain `NAXIS1` and refuses one with a tab before
NAXIS1's digits, one with a tab after them (`ffgtknjj ... Expected positive integer keyword NAXIS1,
but instead found keyword NAXIS1 with value <tab>`) and one with `  NAXIS1=`, two spaces in front
(`... found keyword  with value 100`, a blank keyword), exit 1 each. astropy 8.0.1
(`Header.fromstring`) reads all three as `NAXIS1 = 100`, without a warning. None of the owner's
4,856 FITS headers under `E:\Photografie` that day held a keyword field beginning with a space or
a character 0x09 to 0x0D in a value; the only signed integers were `BITPIX` (2,482 files, `-32`)
and `HEALPIX` (13).

## Decision

An integer is its digits after an optional `+` or `-`, with the value's spaces trimmed and no
other white space (`NumberStyles.AllowLeadingSign`), read in the invariant culture; a number is
read the same way with a decimal point and an exponent. A keyword is the card's columns 1 to 8
without their trailing spaces (`TrimEnd(' ')`). Both as Siril reads them: the owner's choices of
2026-11-24, the recommended options.

NULs at the end of the value, after the spaces are trimmed, stay ignored, in an integer and in a
number: .NET's parse ignores them whatever the styles, and Siril 1.4.4 loaded a 100 x 80 file
whose NAXIS1 is `100` followed by a NUL (measured on 2026-11-24). The review of the branch found
the first wording of this decision saying "nothing else"; the code was kept and the docs say so,
which the session decided as following the decision above, without a question to the owner.

## Alternatives rejected

- **The code kept and the comments made to say so**, as astropy reads it: CopyWcs would pass as 100
  wide a destination Siril cannot open, and copy into it; and a source card with a space in front
  of its keyword would replace the destination's good card with one Siril does not read as that
  keyword.
- **`GetInt` alone.** `GetDouble`'s summary says it reads like `GetInt`; a white-space rule of its
  own would make that untrue.

## Consequences

A `NAXIS1` or `NAXIS2` with a tab beside its digits, or with a space in front of its keyword, is
R-060's file with no image size, refused with R-060's line, which says `NAXIS1 or NAXIS2 is
missing` and that the image may be in an extension, as for a `NAXIS1 = 'abc'` before: the review of
the branch found the line misleading there, since the card is present but unreadable, and the
owner chose on 2026-11-24 to keep the line approved on 2026-11-18 (the recommended option, for a
case none of the 4,856 headers holds); a CD, CDELT or PC value with a tab beside it is no
number, so R-017's determinant of that solve is unknown and the two orientations are not compared; a first card ` SIMPLE` does not look
like FITS (R-015), and `  END` does not end the header. A card with a space in front of its keyword
is neither copied, replaced nor dropped. `R060_GetInt_ACharacter0x09To0x0DBesideTheDigits_IsNoInteger`,
`R060_GetInt_ReadsASignTheSameInAnyCulture`, `R060_GetInt_ANulAfterTheDigits_IsIgnoredAsSirilReadsIt`,
`R017_GetDouble_ATabBesideTheNumber_IsNoNumber`, `R017_GetDouble_ANulAfterTheNumber_IsIgnored`,
`R010_ReadFrom_AKeywordWithSpacesInFront_IsNotThatKeyword`,
`R015_ReadFrom_SimpleWithASpaceInFront_DoesNotLookLikeFits` and
`R060_Run_ADestinationWhoseNAXIS1SirilCannotRead_IsRefused` guard it (the NUL test pins .NET's parse, not Siril). Siril was not
measured on a tab or a NUL beside a CD value, on the characters 0x0A to 0x0D, on a NUL after a
space, nor on a space in front of `SIMPLE` or `END`.
