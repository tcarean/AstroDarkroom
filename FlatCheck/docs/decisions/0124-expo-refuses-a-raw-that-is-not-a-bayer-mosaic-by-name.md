# 0124. `--expo` refuses a raw that is not a Bayer mosaic, by name

Date: 2026-11-27
Status: accepted 2026-11-27

## Context

`--expo` splits a frame into four parts by the parity of its rows and columns, the four
positions of a 2 x 2 Bayer mosaic (ADR 0022). `RawReader` refused a raw only when libraw gave
no 16-bit mosaic at all (a Foveon file); a raw whose mask says "not a 2 x 2 mosaic" went on
with no colour order. The review of 2026-11-13 found what follows (CR-033): on Fujifilm's
X-Trans, a 6 x 6 mosaic, the four parity parts hold the same mix of colours, so their medians
are alike and the sanity gate takes the file for a debayered one.

Measured on 2026-11-27 on a Fujifilm X-T2 raw (raw.pixls.us
`data/Fujifilm/X-T2/20170114_174341_TFW04727.RAF`, CC0, 23,346,352 bytes, SHA-256
`f756ad5b...b0287602`, downloaded with the owner's approval, kept as V-051). libraw 0.21.1
gives `filters=0x00000009`, visible 6032 x 4028 of 6048 x 4038, and `--expo` printed:

```
    mono/processed image (no CFA)
    !! THE FILE DOES NOT LOOK LIKE A RAW FLAT !!
    The 4 colour channels are almost identical (difference 1.000): the file was
    already processed (debayered). The exposure check needs the raw file, with the channels apart.
    Typical cause: you opened the NEF in Siril and pressed Save (that debayers).
```

exit 1. The exit code was right by accident; the reason and the advice were wrong: the file
is the camera's own raw, and `.raf` is in the list of accepted extensions (R-004).

## Decision

The owner's choice of 2026-11-26: the refusal is `--expo`'s alone. `RawReader.MosaicOf` turns
libraw's mask into a `RawMosaic` on the loaded frame (9 X-Trans, 0 none, 1 another kind, every
other value Bayer; a FITS says nothing and counts as Bayer, as before). `ExposureRun.Execute`
refuses a frame that is not Bayer before measuring, with `ExposureReport.NotBayer`:

- `--expo: X.RAF comes from an X-Trans sensor, whose colour mosaic is 6 x 6. The exposure check
  reads the four positions of a 2 x 2 Bayer mosaic, so it cannot measure this file.`
- `--expo: X has no colour mosaic (a monochrome sensor, or a raw already made full colour). The
  exposure check reads ...`
- `--expo: X has a colour mosaic that is not a 2 x 2 Bayer one. The exposure check reads ...`

The console prints it after `ERROR:` and exits 1; the window's Exposure tab shows it on its
failure card, as it shows the impossible scale of R-041. `--histeq` is unchanged: it shows
such a raw as one grey picture, which is a picture and not a verdict.

## Alternatives rejected

- **Refuse such a raw in the reader, for every mode**, as a Foveon file is. Simpler, but
  `--histeq` would stop showing a frame it can show, and the structure run's `--raw` reads
  only the metadata of the raw, which an X-Trans file gives like any other.
- **Measure an X-Trans raw per colour** from libraw's 6 x 6 table. A new measurement with its
  own thresholds, not a fix; no X-Trans flat is at hand to design it on.
- **Measure a monochrome raw as one channel**, skipping the "four channels alike" gate. Right
  in principle, but it is a feature with no file to measure it on; until then such a raw is told why it is not measured, not that it
  was saved from Siril.

## Consequences

- An X-Trans or monochrome raw gets one sentence that names its sensor, where it got a
  diagnosis of a mistake the person did not make. Still exit 1, still no verdict.
- The mosaic is known for a full decode only; a metadata read (`LoadInfo`) leaves the field at
  Bayer, and nothing asks it there.
- A four-colour 2 x 2 mosaic (a `cdesc` that is not R, G, B) stays as it was: measured, its
  positions unnamed.
