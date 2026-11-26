# 0123. A FITS's colour profile is read, and a FITS without one gets a note, not a caution

Date: 2026-11-22
Status: accepted 2026-11-22

## Context

The reader gave every FITS `Icc = null`, so section 6 told every FITS "The file has no colour
profile (ICC): the lab will assume sRGB ..." as an Attention, and the verdict of a FITS was
never better than CAUTION. R-096 stated the rule without an exception for the format nobody
sends to a lab. The code review of 2026-11-13 (CR-023) left the caution to the owner and asked
for a measurement first: does Siril write a profile into a FITS at all?

Measured on 2026-11-22 on the nine FITS of the reference folder
(`E:\Photografie\Astro\code-testdata\AstroPhotoAnalyzer`), by walking their HDUs: one,
`Andromeda_WithStars_andWCS.fit` (written by Siril 1.4.4), holds after its image an `IMAGE`
extension with `EXTNAME = 'ICCProfile'`, `BITPIX = 8`, `NAXIS = 1`, `NAXIS1 = 1256`: a whole
ICC profile, version 4.3, named `sRGB-elle-V4-srgbtrc.icc`. The other eight have no extension.
So a FITS can carry its profile, and most of the ones met here do not. (First written as ten
files and nine without: the listing of the walk has ten lines, two of them the two HDUs of that
one file; the review of the branch counted the files.)

## Decision

The owner's choice on 2026-11-22, of three shown side by side.

1. **The profile is read.** After the image, `FitsReader` walks the HDUs that follow and takes
   the data of the first `IMAGE` extension named `ICCProfile` (BITPIX 8, one axis) as the
   file's profile, when it is one: at least an ICC header (128 bytes) with the `acsp`
   signature, and at most `FitsReader.MaxIccBytes` (16 MB; the largest printer profile of the
   reference folder is 3 MB, a working-space profile a few kilobytes). Such a FITS is then
   judged as a TIFF is: nothing when the profile's name holds `sRGB`, the "not sRGB" caution
   otherwise.
2. **A FITS without a profile gets a note at Ok level**, not the Attention:
   `The FITS has no colour profile (ICC), which is normal for a FITS; the program measured it
   as sRGB. When you export the file for the lab, include the sRGB profile in it.`
   (`FITS-ul nu are profil de culoare (ICC), ceea ce e normal la un FITS; programul l-a masurat
   ca sRGB. Cand exporti fisierul pentru laborator, include in el profilul sRGB.`). A TIFF, a
   PNG or a JPEG without a profile keeps the Attention: that file may be the one sent.

Whatever is wrong after the image (a header cut short, an impossible size, an extension that
is not a profile) means "no profile" and never fails the load: the image was read, and the
profile changes no measurement.

## Alternatives rejected

- **Read the profile and keep the Attention for a FITS without one**: eight of the nine reference
  FITS would still raise the verdict for something the file's kind explains.
- **Read the profile and say nothing of a FITS without one**: the advice to include sRGB in the
  export is still worth one line, since the export is what the lab gets.
- **A limit in `Thresholds.cs`**: the 16 MB is a guard of the reader against a damaged header,
  like its `MaxAxes`, not a rule of thumb of the analysis; no text shows it.

## Consequences

- The paper fit's TIFF of a FITS that has a profile carries that profile, where it carried the
  standard sRGB one (`GamutFitRun`); the FITS the tool writes from a FITS already kept the
  extension, since the writer copies what follows the image.
- The measurements do not change: the pixels are still measured as sRGB (R-016).
- The golden `dark-sky-wcs` (both languages) changes in section 6: the heading's verdict, the
  mark and the sentence.
- Guards: `R011_TheColourProfileWrittenAfterTheImageIsRead`,
  `R011_WhatFollowsTheImageNeverFailsTheLoad`,
  `R096_AFitsWithoutAProfileGetsANoteNotACaution`, and, on the reference file (not in the
  gate), `ValidationTests.TheReferenceFitsWithAProfileGivesItAndItsName`.
