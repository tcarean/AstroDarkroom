# 0077. A gray and alpha file is reported from its own header

Date: 2026-11-24
Status: accepted 2026-11-24

## Context

The status bar says what a file was, not what it became (ADR 0022): the format comes from the
frame WIC decodes with `PreservePixelFormat`, named by `WicImageLoader.Classify`.
`ColorChannels.GrayAlpha` and its two wordings, `gray + alpha` and `gri + alfa`, existed, and the
review of 2026-11-13 (`docs/review/2026-11-13-code-review.md`, Cleanup) found no loader produced
it. Measured on 2026-11-24 with files written byte by byte: WIC decodes a PNG of colour type 4
and a TIFF of two samples a pixel (Photometric 1, ExtraSamples 2) to `Bgra32` at 8 bits and to
`Rgba64` at 16, so the status bar read `8-bit RGBA` and `16-bit RGBA` for a gray file. WIC has
no pixel format of two channels, and its metadata has no IHDR for a PNG (every `/IHDR` query
throws `IOException`); the TIFF's tags 277, 262 and 338 read 2, 1 and 2. The owner chose, of
two, to report such a file right rather than delete the enum value.

## Decision

`WicImageLoader.Describe`, for a frame `Classify` calls RGBA, asks the file: a PNG whose colour
type, byte 25 of the file, is 4, or a TIFF with SamplesPerPixel 2 and Photometric 0 or 1, is
`GrayAlpha` at the bits per channel WIC gives. The PNG's byte is read from the file's stream
before WIC is given it, and the stream is set back to its start: WPF hands WIC the
`FileStream`'s handle, and a read through the stream moves the handle's own pointer to the
end of what the stream buffered, which setting `Position` back does not undo. Measured on
2026-11-24: on a file larger than the 64 KB buffer the pointer was at 65 536, and a handle
taken after `Position = 0` was at 0; read after WIC had the handle, a 1 MB RGBA PNG still
decoded right, WIC placing its own reads, but the order no longer depends on that. A TIFF tag that cannot be read leaves
the report at RGBA. Only the report changes: the pixels are WIC's, as for every integer format.

## Alternatives rejected

- **Deleting `GrayAlpha` and saying in R-011 that such a file is RGBA.** Less code, but the
  status bar would name channels the file does not have, against ADR 0022.
- **Reading the PNG's header through WIC's metadata.** It has no IHDR reader to ask.

## Consequences

- R-011's table gains the two rows; `WicImageLoaderTests` writes the four files by bytes
  (`TempImages.WriteGrayAlphaPng`, `WriteGrayAlphaTiff`) and probes and loads each.
  `R010_ALargeRgbaPng_DecodesAsTheSameBytesDoFromMemory` guards the decode of an RGBA PNG
  larger than the stream's buffer; it passed with the read after WIC too, so it reproduces
  nothing, and the order is held by the measurement above.
- A gray and alpha file in another container (a BMP, a JPEG XR) stays reported as WIC decodes it.

Source: docs/review/2026-11-13-code-review.md (Cleanup); src/ImageVisualCompare.Wpf/Imaging/WicImageLoader.cs.
