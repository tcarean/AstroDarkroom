# PhotoRenamer

PhotoRenamer puts a prefix in front of the names of the photos in a folder copied from a camera:

- the day each photo was taken, the way Android phones name their photos: `DSC_0142.NEF` becomes
  `20260812_DSC_0142.NEF`;
- or a text of your own: with `session1`, `DSC_0142.NEF` becomes `session1_DSC_0142.NEF`.

A photo that already has the prefix keeps its name.

**There is no program to download yet.** The window is being designed: its behaviour is in
[docs/requirements.md](docs/requirements.md), and [docs/mockups/window.html](docs/mockups/window.html)
shows it in a browser.

## Licence

GPL-3.0-or-later, see [LICENSE](LICENSE). Copyright (C) 2026 Tudor Carean.

## For developers

The project is made from the `ClaudeCodeStarterKit` folder of the same repository: the commands
and the rules are in [CLAUDE.md](CLAUDE.md), the decisions in [docs/decisions](docs/decisions).
It needs the .NET SDK 10.0.4xx and Windows.
