# 0043. Only the space pads a number or a keyword, and a keyword starts in column 1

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

Measured on 2026-11-24 with Siril 1.4.4 (`siril-cli` with an empty settings file of its own,
`load`) on 100 x 80 16-bit files that differ in their NAXIS1 card alone:

- Loaded as 100 x 80: the plain card; a tab, a line feed or a carriage return right before the
  digits (`NAXIS1  = <tab>100`, right-justified too); `100` and a NUL; `100`, a space and then a
  NUL, a tab or `abc`, Siril's reader taking the value up to its first space.
- Refused, `ffgtknjj ... Expected positive integer keyword NAXIS1, but instead found keyword NAXIS1
  with value ...`, exit 1: a tab then spaces before the digits (`<tab>     100`), a tab right after
  the digits (`100<tab>`), and `  NAXIS1=` with two spaces in front of the keyword
  (`found keyword  with value 100`, two spaces: a blank keyword).

The first measurement of that day had only the tab followed by spaces, and was taken by mistake
for a tab right before the digits, which the tests then used; the Opus review of the branch found
it through Siril's own cfitsio library, and `siril-cli` confirmed it. astropy 8.0.1
(`Header.fromstring`) reads a tab before or after the digits and the keyword with spaces in front
as `NAXIS1 = 100`, without a warning. None of the owner's 4,856 FITS headers under `E:\Photografie`
that day held a keyword field beginning with a space, a character 0x09 to 0x0D or a NUL in a value,
or a value of two words; the only signed integers were `BITPIX` (2,482 files, `-32`) and `HEALPIX`
(13).

The third review of the branch measured more layouts the same way on 2026-11-25. Siril loaded as
100 x 80 a vertical tab (0x0B) or a form feed (0x0C) right before the digits, a tab before a sign
(`<tab>+100`) and `100`, a NUL and `abc`; it refused a line feed right after the digits, and
loaded `<NUL>100` as an image 0 pixels wide. It refused a first card ` SIMPLE` (`This does not
look like a FITS file.`), and a card `  END` did not end the header: `dumpheader` listed the card
after it. A file whose four CD cards had two spaces in front of their keywords, beside CDELT and
PC cards, was saved with the scale of the CDELT and PC cards, as the same file without the CD
cards was, and without the four spaced cards (`Keyword name contains embedded space(s):   CD1_1`
in its log); with the CD keywords in column 1 it was saved with the CD scale.

## Decision

An integer is its digits after an optional `+` or `-`, with the value's spaces trimmed at both
ends and nothing else beside them, no other white space and no NUL (`NumberStyles.AllowLeadingSign`,
a value holding a NUL refused before the parse, which ignores NULs at the end of its text whatever
the styles), read in the invariant culture; a number is read the same way with a decimal point and
an exponent. A keyword is the card's columns 1 to 8 without their trailing spaces
(`TrimEnd(' ')`), as Siril reads it.

The owner's choices of 2026-11-24, each the recommended option: spaces only and the keyword from
column 1, when the first measurement seemed to show Siril refusing a tab right before the digits;
then, told that Siril reads that tab, a NUL after the digits and anything after a space after them,
spaces only all the same, the strict rule.

## Alternatives rejected

- **The code kept and the comments made to say so**, as astropy reads it: CopyWcs would copy into
  a destination whose NAXIS1 Siril cannot open (a tab right after the digits), and a source card
  with a space in front of its keyword would replace the destination's good card with one Siril
  does not read as that keyword.
- **Exactly as Siril reads it**: the value its first word, up to a space or a `/`, ending at its
  first NUL, a character 0x09 to 0x0D allowed right before the digits and a tab before a sign,
  and no tab or line feed after them. It matches every layout measured, but copies cfitsio's
  reader, reads `100 abc` as 100 and `<NUL>100` as 0.
- **Spaces, and NULs at the end ignored**, the code after the first review of the branch: a quirk of
  .NET's parse rather than a rule, and a rule no simpler to state than the strict one.
- **`GetInt` alone.** `GetDouble`'s summary says it reads like `GetInt`; a white-space rule of its
  own would make that untrue.

## Consequences

The rule is stricter than Siril in the cases measured where Siril reads the number, none in the
owner's files: a character 0x09 to 0x0D right before the digits, a tab before a sign, a NUL after
the digits, with more text after it (`100<NUL>abc`, which the code before this ADR refused too) or
not, and anything after a space after the digits (`100 abc`, refused before this ADR too);
`<NUL>100`, which Siril loads as an image 0 pixels wide, is no number here either. A `NAXIS1` or `NAXIS2` written in any
of those ways, or in the ways Siril refuses, or with a space in front of its keyword, is R-060's
file with no image size, refused with R-060's line, which says `NAXIS1 or NAXIS2 is
missing` and that the image may be in an extension, as for a `NAXIS1 = 'abc'` before: the review
of the branch found the line misleading there, since the card is present but unreadable, and the
owner chose on 2026-11-24 to keep the line approved on 2026-11-18 (the recommended option, for a
case none of the 4,856 headers holds). A CD, CDELT or PC value with a tab or a NUL beside it is no
number, so R-017's determinant of that solve is unknown and the two orientations are not compared.
A first card ` SIMPLE` does not look like FITS (R-015), and `  END` does not end the header, both
as Siril reads them. A card with a space in front of its keyword is neither copied, replaced nor
dropped: it stays byte for byte, where Siril, which does not read a CD card written so as a CD
card either, leaves it out of the file it saves.

`R060_GetInt_ACharacter0x09To0x0DBesideTheDigits_IsNoInteger`,
`R060_GetInt_ANulInTheValue_IsNoInteger`, `R060_GetInt_ReadsASignTheSameInAnyCulture`,
`R017_GetDouble_ATabBesideTheNumber_IsNoNumber`, `R017_GetDouble_ANulAfterTheNumber_IsNoNumber`,
`R017_GetDouble_ReadsANumberTheSameInAnyCulture`,
`R010_ReadFrom_AKeywordWithSpacesInFront_IsNotThatKeyword`,
`R010_Run_AKeywordWithSpacesInFront_IsNeitherCopiedNorReplacedNorDropped`,
`R015_ReadFrom_SimpleWithASpaceInFront_DoesNotLookLikeFits` and
`R060_Run_ANAXIS1WithMoreThanSpacesBesideItsDigitsOrSpacesBeforeItsKeyword_IsRefused` guard it.
For R-017 the strict rule leaves more out rather than refusing more: a CD, CDELT or PC value with a
tab beside it or a NUL after it, which the code before this ADR read as its number, now leaves the mirror
check out, so such a destination's mirror image is not refused. Siril was not measured on a tab or
a NUL beside a CD value, on a character other than the tab before a sign, on a carriage return, a
vertical tab or a form feed after the digits, nor on a space in front of a keyword other than
`NAXIS1`, `SIMPLE`, `END` and the CD keywords. The subjects of commits
d8ba5f1e ("as Siril refuses a tab beside NAXIS1's digits"), 592c3bb0 ("a trailing NUL stays ignored
as Siril reads it") and 8e111768 ("only NULs that end a value are ignored, GetDouble's too") say
what this ADR no longer does; they were not rewritten.
