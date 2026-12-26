# Renaming

**Covers:** `src/PhotoRenamer.Core/Renaming/Prefix.cs`, `src/PhotoRenamer.Core/Renaming/RenamePlan.cs`,
`src/PhotoRenamer.Core/Renaming/RenameResult.cs`, `src/PhotoRenamer.Core/Renaming/Renamer.cs`,
`src/PhotoRenamer.Core/Texts.cs`.

The behaviour is R-004 to R-010; the reasons are ADR 0006 (which names have the prefix), ADR 0007 (the
`.xmp` files, the way back) and ADR 0009 (a way back that fails for some).

## From a photo to a row

`Prefix` is the day (`Prefix.Day`) or a checked text (`Prefix.FromText`). It answers two questions about
a photo: what goes in front of its name (`For`) and whether the name has it already (`IsOn`).

`FromText` refuses a text that makes a device of every name, `nul.` for one. Windows 10 reads such a name
as the device whatever follows the dot, and `File.Move`, which allows a move by copy and delete, copies
the photo into it, deletes the photo and reports nothing (tried on 2026-12-26 on a file made for it).

`RenamePlan` asks them in this order, and the first answer that applies is the photo's status: it has
the prefix; it has no date; a new name, its own or an `.xmp` file's, is over 255 characters; its new
name is taken; an `.xmp` file's new name is taken; it is renamed, by an uncertain date or not. A photo
that has the prefix therefore needs no date. Two photos of one plan never get the same new name: two
prefixes of the same length in front of two names would have to give one text, so the names would be
equal. And a new name that is taken is taken for good, since a file that starts with the prefix is
never renamed itself. So the order in which the photos are renamed does not matter.

The plan touches no disk and is made again at every key typed. The rows are sorted into three groups
by a stable sort, which keeps the order by name inside each.

## The rename

`Renamer.Rename` and `Renamer.PutBack` are one loop, `Run`, over a list of name changes per photo. The
second gets the changes the first left in effect, turned round.

- `Change` is the only line of the program that alters anything in the user's folder: `File.Move` with
  `overwrite: false`. Windows refuses the change when the new name exists, whatever the list said, so
  there is no check before it that another program could slip past. `FileOf` gives it both paths, and
  refuses a name that is a device once more, wherever it came from.
- Before anything changes, `PhotoFolder.WithNewXmp` ties the `.xmp` files written since the folder was
  read (ADR 0010). The rename adds them to the photo's changes. The way back adds them to `Changed`, as if
  the rename had made them, so a try that fails keeps them for the next one, and takes out of `Changed`
  the `.xmp` files that are gone. The folder is listed once a run, by `FilesOf`; when that fails, `Run`
  gives every photo the reason and changes nothing. After a way back that gave every name back, the same
  listing, with the names changed, ties the `.xmp` files anew for the list that comes up.
- `ChangeTogether` changes the photo first, then its `.xmp` files. When one fails, `TakeBack` gives the
  ones before it their names back, the last first. That can fail too, when another program opened the
  photo in between: the photo is then `HalfRenamed`, the row says so, and the change stays in
  `Changed`, so the way back can still undo it.
- A failure never leaves the loop. `FailureOf` reads the Windows error out of the exception's
  `HResult`; the numbers it knows are in its comments, and any other is shown as a number.
- A stop is looked at only before a photo, so the photo in hand is always whole.

`PhotoResult.Changed` is what is on the disk, not what was meant: the way back, `CanPutBack` and
`HasNewName`, which the window's "new name" column shows, all read it. `RenameResult.HasFailed` depends
on the direction: a photo the rename could not change has its old name, so it is no failure of the way
back.

Measured on 2026-12-26 from the published program, on copies on an SSD: 11 photos and one `.xmp` file
renamed in 37 to 338 ms, the first run of a process being the slow one.

## The words

`Texts` holds every sentence with a count, a status or a reason; the window's fixed labels are in its
XAML. A status has at most about 40 characters: the window's last column is as wide as the widest of
them (`docs/design/window.md`).
