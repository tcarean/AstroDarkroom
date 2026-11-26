# 0072. A hidden file, or one whose name starts with a dot, is no frame

Date: 2026-11-27
Status: accepted 2026-11-27

## Context

The frames of a folder were every file with a raw or a FITS extension (R-002, ADR 0004);
neither the name nor the attributes were looked at. A memory card or a disk that a Mac has
written to carries, beside each file, a small file with the same name behind `._`
(`._DSC_0001.NEF` beside `DSC_0001.NEF`): macOS keeps there what the card's file system has no
place for. Such a file has the frame's extension and is no image. With 87 raws in `lights\` the
session had 174 lights, the first 87 unreadable: a `WARNING` line, exit code 1, `--frame 1`
pointing at a junk file, 87 junk names in the rejected list. In `biases\` the first two "biases"
were junk, so the read noise was not measured and the exposure had no verdict. The review of
2026-11-13 (CR-032, `confirmed`: the reviewer's listing returned such a file first, since `.`
sorts before the letters).

## Decision

Two kinds of file are left out of a folder's frames, whatever their extension:

- a file whose name starts with a dot: the `._` files of macOS, and any other dot file, which
  is a hidden file by the convention of the systems such names come from;
- a file with Windows' Hidden attribute.

`SessionFolder.FramesIn` leaves them out, so the rule holds for the lights, the biases and the
darks alike, and for lights that sit in the session folder itself. Each file left out is named
in the diagnostic log, and the folder gets one line with their count. The report says nothing
of them: they are not frames, and a folder left with none gives the error it gives when it
holds no frame at all.

## Alternatives rejected

- **Only the `._` prefix.** It is the one case seen, and the narrowest rule. But a name that
  starts with a dot is never a camera's or Siril's, and the next tool that leaves such a file
  (a sync program's `.~lock`, a partial download) would be read as a frame again.
- **Reading each file's first bytes to tell an image from junk.** It would also catch a junk
  file under an ordinary name, but a broken frame under an ordinary name is a frame the user
  must hear of (R-003: its row says the error and the run exits 1), and it costs an open per
  file before the run starts.
- **Counting them and saying so in the session lines.** A line of the report about files that
  are not part of the session, on every run from such a card; the log is the place for it.
- **The plate solve at the session root filtered the same way.** A `._result.fit` there is
  already skipped as a file that cannot be read (ADR 0062), with its line in the log; nothing
  to gain.

## Consequences

- A session copied from a card a Mac touched is read as the frames it holds; the figures, the
  exit code and the rejected list no longer carry the sidecar files.
- A frame the user hid on purpose (the Hidden attribute) is not measured, while Siril, which
  does not look at the attribute, would stack it. The log names it.
- `README.md` says which files are not frames.
