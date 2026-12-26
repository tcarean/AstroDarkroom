# 0007. The `.xmp` file follows its photo, and the last rename can be taken back

Date: 2026-12-26
Status: accepted 2026-12-26

## Context

Two things the owner did not ask for, proposed because a rename without them can cost work. Photo
editors keep a raw photo's edits in an `.xmp` file found by the photo's name: the owner's folders
have three, such as `IMG_7278.CR2.xmp`. And a text typed wrong, `sesinuea1` for `sesiunea1`, lands
on every photo of the folder at once, up to 430 in the largest one.

## Decision

An `.xmp` file is renamed with its photo, both or neither (R-009). After a rename, a button puts
the old names back until the user chooses another folder or closes the window (R-010).

## Alternatives rejected

- **Leave the `.xmp` files alone.** The editor would open the renamed photo without its edits.
- **An undo that outlives the window.** It needs a file of its own and rules for a folder that
  changed since; the log already holds both names of every photo (ADR 0003).

## Consequences

A photo already in a Lightroom or darktable catalogue is still lost to it after a rename, since
the catalogue keeps the old name: the README must tell the user to rename before importing.
