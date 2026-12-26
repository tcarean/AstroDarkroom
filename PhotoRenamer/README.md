# PhotoRenamer

PhotoRenamer puts a prefix in front of the names of the photos in a folder copied from a camera:

- the day each photo was taken, the way Android phones name their photos: `DSC_0142.NEF` becomes
  `20260812_DSC_0142.NEF`;
- or a text of your own: with `session1`, `DSC_0142.NEF` becomes `session1_DSC_0142.NEF`.

It shows every new name before it changes anything, never writes over another file, and can put the old
names back. Only names change: a photo's contents and its modified date stay as they are.

**Rename before you import.** Lightroom and darktable remember a photo by its name. Rename the photos
first, then import them: a photo already in a catalogue would be reported missing after a rename.

There is no release to download yet; [For developers](#for-developers) says how to build the program.

## How to use it

1. Start `PhotoRenamer.exe`. Windows asks for a folder: choose the one that holds the photos themselves.
   The folders inside it are not looked into.
2. Choose what goes in front of the names: the day each photo was taken, or a text. The `_` after a text
   is added by itself.
3. Look at the list. It shows each photo's name now, its new name, when it was taken and what will
   happen to it. The photos that cannot be renamed come first, then those whose date is not certain.
4. Press **Rename**. The button says how many photos it will rename.
5. If something is not as you wanted, press **Put the old names back**. It works until you choose
   another folder or close the window.

A photo that already has the prefix keeps its name, so the same folder can be renamed again after you
have added photos to it. With the day as prefix, any date at the start of a name counts as the prefix.

## Which day a photo gets

Each photo gets its own day, so the photos of one night have two prefixes when the night passes midnight.
A text such as `session1` keeps them together.

The day is the first of these that the photo has:

1. the date the camera wrote when it took the photo;
2. the date a program wrote in the photo when it saved it;
3. the date the file was last modified.

The last two may be later than the photo. Such a photo is renamed too, but the list says that its date is
not certain, before you press the button.

A camera whose clock is wrong gives wrong days. The list shows the date and time it read.

## Which files are renamed

Photos, by their extension: `.jpg`, `.jpeg`, `.nef`, `.cr2`, `.cr3`, `.arw`, `.raf` and `.pef`, each tried
on real files. `.heic`, `.heif`, `.nrw`, `.dng`, `.orf`, `.rw2` and `.srw` are listed and renamed as well,
but no real file of these types was at hand to check the date read from them: look at the dates in the
list before you press the button. Films and all other files keep their names.

An `.xmp` file, where darktable, Lightroom and Camera Raw keep the edits of a photo, is renamed with its
photo: `IMG_7278.CR2` with `IMG_7278.CR2.xmp`, or with `IMG_7278.xmp`. The two are renamed together or not
at all, also when the photo editor wrote the `.xmp` file after the list came up. Two other files that
darktable can make are not recognised and keep their names: the one of a second version of a photo
(`IMG_7278_01.CR2.xmp`) and the one ending in `.dtdata`.

## When a photo keeps its name

| The list says | Why |
| --- | --- |
| Already has the prefix | There is nothing to do. |
| Has no date | The photo has no date and that of its file is before 1990. A text still works. |
| The new name is already taken | Another file or folder has that name. Nothing is written over it. |
| The new .xmp name is already taken | The same, for the `.xmp` file that goes with the photo. |
| The new name is too long | Windows allows 255 characters. |
| Not renamed: open in another program | Close that program and choose the folder again. |
| Not renamed: no longer in the folder | The file was moved or deleted after the list was made. |
| Not renamed: the card is read-only | Copy the photos to the PC first, or slide the card's lock. |
| Not renamed: Windows does not allow it | The folder belongs to another user or is protected. |

The other photos are renamed all the same.

## Starting it from a shortcut

```text
PhotoRenamer.exe "E:\Photos\MySessionFolder" --lang ro
```

A folder on the command line is opened without asking. `--lang ro` gives the window in Romanian, `--lang en`
or nothing in English.

## The log

Each start adds to a text file, `PhotoRenamer.log`, in the folder `log` beside the program, or in
`%LOCALAPPDATA%\PhotoRenamer\log` when that folder cannot be written. It has both names of every photo
renamed, so a rename can be traced after the window was closed. At most five files of 1 MiB are kept. If
something goes wrong, send the log with the report; it holds the names of your folders and photos, and
nothing leaves the PC by itself.

The environment variable `PHOTORENAMER_LOG` changes how much is written: `off`, `fatal`, `error`, `warn`,
`info`, `debug` (the default) or `trace`.

## Licence

GPL-3.0-or-later, see [LICENSE](LICENSE). Copyright (C) 2026 Tudor Carean. The components written by others
and their licences are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) and in the About window.

## For developers

PhotoRenamer needs Windows; building it needs the .NET SDK 10.0.4xx. This makes a folder with the program
and everything it needs, .NET included:

```powershell
dotnet publish src/PhotoRenamer.Wpf -c Release -r win-x64 --self-contained -o artifacts/PhotoRenamer
```

The project is made from the `ClaudeCodeStarterKit` folder of the same repository: the commands and the
rules are in [CLAUDE.md](CLAUDE.md), the behaviour in [docs/requirements.md](docs/requirements.md), how the
code works in [docs/design](docs/design), the decisions in [docs/decisions](docs/decisions).
