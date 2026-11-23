# 0074. Bgr565 is reported as 5/6/5-bit RGB

Date: 2026-11-23
Status: accepted 2026-11-23

## Context

The status bar says what each file was (R-011, ADR 0022): `WicImageLoader.Classify` maps the
file's WIC pixel format to the bits of one channel and a channel layout, and `UiText.Format`
words the two, `16-bit RGB`. `Bgr555` and `Bgr565` both mapped to 5 bits of RGB, so a `Bgr565`
file read `5-bit RGB`, while its green has 6 bits. The review of 2026-11-13 listed it in its
cleanup section (`docs/review/2026-11-13-code-review.md`), and the owner took it into the task
of 2026-11-23 with CR-028 and CR-029.

Measured on 2026-11-23: a BMP of 16 bits a pixel with the masks `F800`, `07E0`, `001F`
(`BI_BITFIELDS`), written byte by byte, is decoded by WIC as `Bgr565`, and one with
`7C00`, `03E0`, `001F` as `Bgr555`. The open dialog's own filter shows PNG, TIFF and FITS;
such a file comes in through `All files`.

## Decision

`Bgr565` is the channel layout `ColorChannels.Rgb565`, worded `5/6/5-bit RGB` in English and
`RGB pe 5/6/5 biți` in Romanian, whatever the bits; its `BitsPerChannel` is 16, the whole
pixel's, as for a format the table does not know, which is what the log's `bits=` shows.
`Bgr555` stays `5-bit RGB`. Nothing after the load reads the layout (the rule "Formats are
reported, not branched on"), so the new value changes only the words.

## Alternatives rejected

- **6 bits**, the deepest channel: `6-bit RGB` would be wrong for red and blue, as `5-bit RGB`
  was for green.
- **16 bits a pixel with no layout**, as an unknown format: `16-bit` beside a file of 16 bits a
  channel, `16-bit RGB`, reads as the same depth, which it is not.
- **A depth per channel in `ImageInfo`** for every format: a wider record and every loader
  changed, for the one format WIC has whose channels differ.

## Consequences

- A `Bgr565` file reads `5/6/5-bit RGB` in the status bar; nothing else on screen changes.
- Guards: `WicImageLoaderTests.R011_A16BitBmp_IsReportedByTheBitsOfEachChannel` (both BMPs,
  probed and loaded), `ImageInfoTests.R011_FormatDescription_ReportsWhatWasLoaded` and
  `UiTextTests.R101_TheFormat_InRomanian`.

Source: docs/review/2026-11-13-code-review.md (Cleanup);
src/ImageVisualCompare.Wpf/Imaging/WicImageLoader.cs; src/ImageVisualCompare.Core/ImageInfo.cs;
src/ImageVisualCompare.Core/UiText.cs.
