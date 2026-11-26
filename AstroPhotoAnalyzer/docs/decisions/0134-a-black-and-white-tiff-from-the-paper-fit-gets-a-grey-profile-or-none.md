# 0134. A black-and-white TIFF from the paper fit gets a grey profile or none

Date: 2026-11-26
Status: accepted 2026-11-26

## Context

`Salveaza ca...` on the Culori pentru hartie tab writes a 16-bit TIFF with the input's ICC
profile, or the standard sRGB profile when the input has none (R-177, ADR 0083): a file without
a profile is read by the next program in whatever space it assumes, and sRGB is what this tool
assumed when it measured. The rule was written for a colour image. A black-and-white image is
written with one sample per pixel, and with no profile of its own it got the same sRGB profile:
a three-channel RGB profile in a one-channel file, which a colour-managed reader refuses or
ignores (CR-037 of the code review of 2026-11-13). The same happens when the input's own profile
is an RGB one and the image is black and white.

## Decision

A black-and-white image saved as a TIFF carries the input's profile only when that profile is a
grey one (the colour space in its header, bytes 16 to 19, is `GRAY`:
`IccProfileInfo.IsGrey`); otherwise it carries none. A colour image is written as before: the
input's profile, or sRGB. `GamutFitExport.ProfileFor` holds the rule, and the log line of the
save says `icc=input`, `icc=sRGB` or `icc=none`. The owner chose this on 2026-11-26.

## Alternatives

- **A grey profile built by the tool** (the sRGB curve on one channel), embedded as sRGB is for
  colour. It would tell the next program what the tool assumed, but it is a second profile to
  build and to prove right for a file there is little reason to save: the fit changes only
  chroma, and a black-and-white image has none (ADR 0094).
- **Refuse to save a black-and-white image as a TIFF.** A refusal for a file that would be a
  correct copy of the image is harder to explain than the file.

## Consequences

- A black-and-white TIFF from the fit, read by a program that manages colour, is taken as that
  program's default grey, not as sRGB's curve; the samples are the input's.
- The crop (`CropExport`, ADR 0098) is not touched: it writes the input's own samples with the
  input's own profile, whatever that is.
- Guard: `GamutFitTests.R177_ABlackAndWhiteTiffCarriesAGreyProfileOrNone`.
