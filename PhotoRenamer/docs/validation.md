# Validation

The project's memory of "how well it works, measured on what". Every case lives in
`validation.json` and is explained here. A number changes only after a re-measurement, with a
dated line below saying old value, new value and why.

PhotoRenamer computes no figure. It reads a date out of a file and composes a name, so its one case
says which date each of a set of real photos gives. The measurement behind the choice of the
date's source is in ADR 0004.

## The photos

Copies of 12 real photos and one `.xmp` file, 122 MB, in
`E:/Photografie/Astro/code-testdata/PhotoRenamer`; `tests/testdata/manifest.json` lists each with its
hash and where it comes from. The tests only read them.

## Cases

| ID | Measured on | What it guards |
| --- | --- | --- |
| V-001 | 2026-12-26 | R-003 and R-009 on real files: one `.NEF`, `.CR2`, `.RAF`, `.PEF`, `.ARW` and two `.CR3`, a camera's `.JPG` and a phone's, all with a certain date; a `.jpeg` and a `.jpg` that have only `DateTime`, and a `.jpg` with no EXIF, all uncertain; `IMG_7278.CR2.xmp` tied to its photo. |

The expected dates were not taken from PhotoRenamer. A script written for this read the same files
without MetadataExtractor: it walked the TIFF directories by hand, and for the two `.CR3` files, which
are not TIFF, searched the bytes for a date's text, finding one value in each.

The types of R-002 that no real file was at hand for: `.heic`, `.heif`, `.nrw`, `.dng`, `.orf`,
`.rw2`, `.srw`. The README claims none of them (ADR 0005).

## How to re-measure

```powershell
dotnet test PhotoRenamer.sln -c Release --filter "Category=Validation" --logger "console;verbosity=detailed"
```

It prints the date and the source of each photo beside the expected ones. The case also runs in the
gate.
