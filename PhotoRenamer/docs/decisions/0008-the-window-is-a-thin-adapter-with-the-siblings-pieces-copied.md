# 0008. The window is a thin adapter over the core, with the siblings' pieces copied

Date: 2026-12-26
Status: accepted 2026-12-26

## Context

The owner asked for a window like FlatCheck's: the same theme, the same log, the same `--lang`. Seven
windows of this repository already share those pieces, each in its own copy. CopyWcs is the closest
neighbour: one small window over a core, nullable on, .NET 10. The list before the rename is what
makes PhotoRenamer safe to use, so what the list says and what the rename does must come from one
place.

## Decision

`PhotoRenamer.Core` reads the photos, decides every new name, status and sentence with a count, and
renames; `PhotoRenamer.Wpf` binds, shows and asks Windows for a folder. The pieces the siblings share
(the language, the log, the title bar, the fit into the screen, the links, the theme, the publish of
the .NET licence texts) are copied and adapted, each with a line that says where it comes from.

## Alternatives rejected

- **A shared library for the pieces.** The suite's tools are released one by one, and each keeps the
  copy it was tested with; one library would tie eight programs to every change of it. The siblings
  chose the same (CopyWcs's ADR 0007).
- **The rules in the view-model.** They would be tested through a window, and a second front end
  would have to write them again.

## Consequences

Every rule is tested without a window. A fix found in one copy has to be carried to the others by
hand: the names and the shapes are kept for that. `PhotoRenamer.Wpf.Tests` draws every view of the
mockup in both languages and holds the theme's colours to the mockup's.
