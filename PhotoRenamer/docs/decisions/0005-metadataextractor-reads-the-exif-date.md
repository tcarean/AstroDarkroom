# 0005. MetadataExtractor reads the EXIF date

Date: 2026-12-26
Status: accepted 2026-12-26

## Context

R-003 needs one EXIF field out of fifteen file types. A new package needs the owner's yes (the
kit's rule "Packages"). `MetadataExtractor` 2.9.3 is already used by `FocalLenghChecker` in this
repository. Measured on 2026-12-26 on 1677 of the owner's photo files: it gave the same capture
date as a small reader written for the test on all 1647 files that have one, and no date on the
other 30, in 21.0 ms a photo from a hard disk (the small reader: 13.6 ms, on other files). The
largest folder has 430 photos, about 9 seconds.

## Decision

`PhotoRenamer.Core` references `MetadataExtractor` 2.9.3 and, through it, `XmpCore` 6.1.10.1. Both
are managed code, with no native library. `MetadataExtractor` is Apache-2.0, which the GPLv3
accepts. `XmpCore`'s package names Adobe's licence page and no licence identifier: its text is read
and its compatibility argued in `THIRD-PARTY-NOTICES.md` before the first commit that references it.

## Alternatives rejected

- **A reader of our own.** About 60 lines read every `.nef`, `.cr2`, `.arw` and `.jpg` measured,
  but `.heic` and `.cr3` are another kind of file, and `.raf`, `.orf` and `.rw2` differ from TIFF;
  each would be code to write and test without a sample file at hand.
- **WPF's own decoders.** They read raw files only where Windows has the camera's codec installed.
- **LibRaw, which FlatCheck ships.** It opens the whole raw, brings native libraries and the
  Visual C++ runtime, and does not read JPGs.

## Consequences

Two more components in the About window and in the notices. `.heic`, `.cr3`, `.raf`, `.orf`, `.rw2`,
`.nrw`, `.pef`, `.srw` and `.dng` are not among the files measured: a type is claimed in the README
only after a real file of that type was read.
