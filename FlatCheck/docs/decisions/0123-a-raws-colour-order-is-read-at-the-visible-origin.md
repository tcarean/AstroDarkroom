# 0123. A raw's colour order is libraw's mask read at the visible origin

Date: 2026-11-27
Status: accepted 2026-11-27

## Context

`RawReader` hands the visible area of a raw, without the masked margins, and names its four
Bayer positions from libraw's `filters` mask and `cdesc` (ADR 0023). Until 2026-11-27 it
evaluated the mask at `(TopMargin + y, LeftMargin + x)`, on the reading that `filters`
describes the whole raw buffer, margins included. The review of 2026-11-13 doubted that reading
(CR-032) from memory of libraw and asked for a measurement.

Read on 2026-11-26 in LibRaw's source at tag 0.21.1, the version the package carries:

- `copy_bayer` in `src/preprocessing/raw2image.cpp` gives the visible pixel `(row, col)` the
  colour `fcol(row, col)` and adds the margins only to the index into the buffer:
  `raw_image[(row + S.top_margin) * S.raw_pitch / 2 + (col + S.left_margin)]`.
- `fcol` in `src/utils/utils_dcraw.cpp` ends in `return FC(row, col);`. It adds `top_margin`
  and `left_margin` only for the special mask 1 (a 16 x 16 table), and reads `xtrans` for 9.
- `COLOR(row, col)` in `libraw/libraw.h`, the public call, is `FC(row, col)`, and `FC` is
  `filters >> (((row << 1 & 14) | (col & 1)) << 1) & 3`.

So an ordinary mask describes the visible area from its own first pixel, and adding the
margins is wrong: with an odd margin the order comes out one row or one column off (R named
as a green, the raw-against-screen table pairing the wrong channels, the `--histeq` composite
in the wrong colours). With even margins both readings give the same order.

Measured on 2026-11-26 and 27, to find a file that shows it: every raw at hand has even
margins. The six samples of V-041 to V-046 give top / left 38 / 72, 38 / 72, 0 / 0, 108 / 156,
32 / 60 and 0 / 0; the D3300's are even; and three Canon bodies the reviewer named for a top
margin of 51, downloaded from raw.pixls.us with the owner's yes, are given by libraw 0.21.1
with `top=52` and `filters=0x4B4B4B4B` (GBRG), their two greens equal as `--expo` names them:

| File (raw.pixls.us, CC0) | SHA-256 | visible of raw | top / left | greens |
|---|---|---|---|---|
| Canon EOS 600D `_MG_2587.CR2` | `1b0892df...9976a288` | 5202 x 3464 of 5344 x 3516 | 52 / 142 | 7.5 / 7.5 % |
| Canon EOS 7D `_MG_0001.CR2` (kept, V-050) | `b303a596...393fdb39` | 5202 x 3464 of 5360 x 3516 | 52 / 158 | 9.2 / 9.2 % |
| Canon EOS 5D Mark II `IMG_0051.CR2` | `81c5ee6d...8dd4f69c` | 5634 x 3752 of 5792 x 3804 | 52 / 158 | 7.0 / 7.0 % |

No file with an odd margin was found, so the defect was never seen in a report: it is real by
libraw's own definition and latent on these bodies with this libraw.

## Decision

`CfaPattern.FromLibRaw(filters, cdesc)` reads the four positions at rows 0 to 1 and columns 0
to 1 of the mask, and takes no offset; `RawReader.Decode` calls it so. The margins are used
where libraw uses them: to find the visible pixels in the buffer.

## Alternatives rejected

- **Keep adding the margins until a file shows the fault.** The source leaves no second
  reading, and a wrong colour name is the one thing ADR 0023 forbids: it looks measured.
- **Keep the offset parameters and pass zero.** They would stay as a way to make the same
  mistake again, with a test pinning that an offset shifts the order.

## Consequences

- No report changes on any raw with even margins, which is every raw measured: the eight of
  V-041 to V-048 and the three Canon files give the same order before and after.
- `TheCropOriginShiftsTheMosaicPhase` in `CfaPatternTests`, which pinned that an offset shifts
  the order, is deleted with the parameters it tested.
- The EOS 7D sample is kept as V-050: its order reads GBRG, and `RawSampleTests` checks on
  every Bayer sample that the two positions named green hold the same level.
- A libraw that reports a mask of another kind for some file (the 16 x 16 table of mask 1)
  is not affected: such a file has no 2 x 2 order and stays unnamed (ADR 0124 for `--expo`).
