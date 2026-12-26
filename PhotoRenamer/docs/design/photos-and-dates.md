# Photos and dates

**Covers:** `src/PhotoRenamer.Core/Photos/PhotoFolder.cs`,
`src/PhotoRenamer.Core/Photos/PhotoDateReader.cs`, `src/PhotoRenamer.Core/Photos/PhotoDate.cs`,
`tests/PhotoRenamer.Tests/PhotoFiles.cs`, `tests/PhotoRenamer.Tests/ValidationTests.cs`.

The behaviour is R-002, R-003 and the pairing half of R-009; the reasons are ADR 0004 (which date) and
ADR 0005 (which library).

## Reading a folder

`PhotoFolder.Read` lists the folder once, with `DirectoryInfo.GetFileSystemInfos`. The listing carries
each file's modified date, so no file is asked for it again, and the names of all files and folders go
into `Names`, a set that ignores letter case: the list needs it to see a new name that is taken. The
photos are kept by name, `OrdinalIgnoreCase`, and every later grouping keeps that order.

Each photo's date is then read one after the other. Two at once were not tried: the measured 21 ms a
photo (ADR 0005) is a hard disk's, whose head would only move more. The caller is told after each
photo and can stop between two. The method throws what Windows says when the folder itself cannot be
read, and never for a photo. A modified time past the year 9999, which a damaged file can have, makes
.NET throw where it is asked for, and so does one that only the time zone takes there: `ModifiedOf`
gives none instead.

`WithNames` gives the same folder after a rename, from the names that changed, without the disk: that
is how the list comes back after the old names do. `FilesNow` lists the names once more, just before
names are changed; from it `WithNewXmp` adds the `.xmp` files that were not there, and only them, and
`WithoutXmp` takes out those that are gone (ADR 0010). When every old name is back, `TiedAgain` ties all of
them anew: a file named after a raw and its JPG belongs to the JPG for as long as only that one has the name.

## The .xmp files

`TieXmp` looks at what stands before `.xmp`. A photo of that full name owns the file
(`IMG_7278.CR2.xmp`); else a photo whose name without its extension is the same (`IMG_7278.xmp`), the
raw one first. Two raw photos that share a name, a `.DNG` beside its `.NEF`, are not in R-009: the
first by name gets the file. An `.xmp` file of no photo is one of the other files and keeps its name.
So do two kinds of files that darktable's manual describes and R-009 does not: the one of a second
version of a photo, `IMG_7278_01.CR2.xmp`, and `IMG_7278.CR2.dtdata`.

## A photo's date

`PhotoDateReader` opens the file for reading and lets other programs do anything with it meanwhile
(`FileShare.ReadWrite | FileShare.Delete`), so reading never stands in the way of a photo editor.
MetadataExtractor finds the type by the file's bytes, not by its extension, and gives one directory of
fields per block of the file. The reader asks every EXIF directory but the thumbnail's, whose
`DateTime` is the thumbnail's own: a `.NEF` repeats `DateTimeOriginal` in its first directory. The
fields are tried in the order of `Fields`, and within a field the first directory with
a real date wins.

`Parse` is ours, not the library's `TryGetDateTime`. Tried on 2026-12-26 with version 2.9.3, that one
turns `2026:08:12 23:50:07+03:00` into 20:50:07 UTC, which near midnight is another day, and finds no
date in `2026:08:12   :  :  ` or `2026:08:12 25:61:00`. Here the day decides: a time zone is ignored, and a
time that is blank or impossible becomes midnight. The digits are ASCII only.

Every source passed over leaves a reason in `PhotoDate.Why`, in English, for the log: the field that
is missing, its text when it holds no real date, what the library reported as damaged, or the
exception that ended the reading. The library can throw almost anything on a damaged file, so the
`catch` takes everything: the photo still has its modified date. It also repairs some damage by
itself: a first directory past the end of the file is looked for at its usual place.

## The tests' photos

`PhotoFiles` writes a TIFF body of one to three directories, byte by byte, and a JPEG around one. A raw
file starts as such a body, so a `.NEF` in the tests is one, without an image. The real types are
V-001's: 12 copies of real photos, whose expected dates were read by a script that does not use the
library (`docs/validation.md`).
