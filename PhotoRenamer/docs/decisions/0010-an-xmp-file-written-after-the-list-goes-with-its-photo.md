# 0010. An `.xmp` file written after the list goes with its photo

Date: 2026-12-26
Status: proposed

## Context

R-009 renames a photo and its `.xmp` file together or not at all. The program ties the two when it reads
the folder, and the user may look at the list for minutes, or keep the window open after the rename to be
able to put the old names back. A photo editor open on the same folder writes an `.xmp` file at the first
edit. The code review of 2026-12-26 showed both cases on files: the photo got its new name, the `.xmp`
file kept the old one, the window said `Redenumita`, and the editor would have opened the photo without
its edits.

## Decision

Each run, the rename and the way back, lists the folder's names once more before it changes anything, and
ties the `.xmp` files that were not there before to their photos. They go with them under the rules of
R-009: both or neither. The row then shows `+ .xmp`, and the way back takes them along.

## Alternatives rejected

- **Refuse such a photo, with a reason.** The user would have to choose the folder again to get the same
  names, and a way back would leave the photo with a name they no longer want.
- **Read the folder again and show the list again.** The button would have to be pressed twice for a file
  the user did not ask about.
- **Look for the file just before each photo.** It asks the disk twice for each photo and needs the rule
  of the raw photo and the `.JPG` a second time.

## Consequences

One name is changed that the list did not show, always with its photo and by the same prefix; the log has
its line. An `.xmp` file written during the run itself, after the names were listed, still stays behind.
