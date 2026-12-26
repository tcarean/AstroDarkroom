# 0001. Start from the kit, with a core library and a window, on .NET 10

Date: 2026-12-26
Status: accepted 2026-12-26

## Context

The owner asked on 2026-12-26 for a new WPF application in C# on .NET 10 that implements the kit,
with mockups first, then the requirements, a review, an implementation plan and only then the
code. The kit ships a sample console and its own tests, decisions and plans, none of which belong
in a project (the kit's ADR 0025).

## Decision

PhotoRenamer is a folder of the `photo` repository made from the kit: `src/PhotoRenamer.Core` for
all logic, later `src/PhotoRenamer.Wpf` for the window (`PhotoRenamer.exe`), and
`tests/PhotoRenamer.Tests`. The sample code, the kit's tests of its own scripts and the CI files
are left out, as AstroDarkroom did; the core starts with the version and the copyright only.

## Alternatives rejected

- **Keep the kit's sample code until the first feature.** Its requirements would take R-001 to
  R-004, and an ID is never reused.
- **A console beside the window, as FlatCheck has.** Nobody asked for one, and the list before the
  rename is what makes the tool safe to use.

## Consequences

The gate runs from the first commit. `kit.json` already names the window's project for a release,
which fails until that project exists.
