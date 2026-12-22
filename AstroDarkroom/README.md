# Astro Darkroom

The six astrophotography tools of this repository in one download, with a launcher that lists
them and starts them:

| Tool | What it does | Window |
| --- | --- | --- |
| DarksCheck | checks the darks of a session or of a library | `DarksCheck.Wpf.exe` |
| FlatCheck | checks the flats of a lens | `FlatCheck.Wpf.exe` |
| LightsCheck | checks the lights of a session: focus, trailing, dithering, drift | `LightsCheck.Wpf.exe` |
| ImageVisualCompare | compares two versions of the same processing, pixel by pixel | `ImageVisualCompare.Wpf.exe` |
| CopyWcs | copies the plate solve of one FITS into another | `CopyWcs.Wpf.exe` |
| AstroPhotoAnalyzer | checks a final image before printing | `AstroPhotoAnalyzer.Wpf.exe` |

The suite holds the windows only. The consoles (`darkscheck.exe`, `flatcheck.exe`,
`lightscheck.exe`, `copywcs.exe`, `AstroPhotoAnalyzer.exe`) cannot share its folder; each is
built from its tool's own folder, as the front page says under "For developers". Each tool's user
documentation is the `README.md` of its folder, and the repository's front page, the `README.md`
at its root, describes every tool and how to build the whole suite from a checkout. The suite's
wiki, <https://github.com/tcarean/AstroDarkroom/wiki>, has manuals for the tools' windows. Every
program of the suite is GPLv3 or later ([LICENSE](LICENSE)).

## What you get

A zip, `AstroDarkroom-X.Y.Z-win-x64.zip`, with a `.sha256` file beside it. Unzipped, it is one
folder with every executable side by side and the .NET runtime included (no .NET to install),
and `AstroDarkroom.exe`, the launcher: a window with one row per tool (its icon, title,
description and version) and an **Open** button. A row whose executable is missing from the
folder is disabled and names the missing file. **Help** (or F1) opens the launcher's manual in
the wiki, at its section on the window. **About** shows the suite's version, its
date, the licence, the component written by others that the launcher uses (see "Third-party
components"), the requirements below and the version of every component.

The launcher speaks English or Romanian: the two buttons with a flag in the bottom bar,
**English** / **Romana**, switch every text at once, without a restart. At its first start it is
in English, like the tools; the choice is remembered in
`%LOCALAPPDATA%\AstroDarkroom\settings.json` (`{"language":"ro"}`) and applies at the next start.
A tool opened from the launcher starts in the launcher's language (it receives `--lang=ro` or
`--lang=en`); started directly from the folder, it starts in English, as its README says.

`release.json`, in the same folder, says the same in a form programs read: the suite's version,
its date, its commit, and for each component its version, its commit and whether it had
unreleased changes.

`LICENSE`, beside it, is the GPLv3 every program is under. `THIRD-PARTY-NOTICES.txt` names what
the folder holds that others wrote, which programs ship it, its copyright notices and its
licence's whole text (see "Third-party components"); `DOTNET-LICENSE.txt` and
`DOTNET-THIRD-PARTY-NOTICES.txt` are the .NET runtime's own.

The executables are not signed: on another computer, SmartScreen asks at the first start.

## Requirements

The launcher states these under **About** (the line under its title names the first two)
because the tools expect them; it checks only the Visual C++ runtime, and says on its window
when that is missing or too old:

- **A Siril session folder**: the folder of one night with `lights/`, `darks/`, `flats/` and
  `biases/` as Siril lays them out, and the results of its scripts in `process/` (or `masters/`,
  depending on the script). DarksCheck, FlatCheck and LightsCheck open that folder.
  ImageVisualCompare and AstroPhotoAnalyzer open image files from any program, and CopyWcs a
  FITS that Siril has plate-solved. Each tool's README says exactly what the tool looks for.
- **Siril 1.4.4 or newer, installed** (<https://siril.org>), for FlatCheck: it checks the
  master flat that Siril's preprocessing script makes, and can run that script through
  `siril-cli.exe` from your installation (with a private copy of your settings, which it never
  touches). The tools' figures were measured on 1.4.4. The other tools run without Siril:
  DarksCheck and LightsCheck read the camera's own files from folders named the way Siril names
  them, which you can also make by hand.
- **Microsoft's Visual C++ v14 runtime (x64)**, which most computers already have; Windows
  lists it as "Microsoft Visual C++ v14 Redistributable (x64)", or, when it is older, "Microsoft
  Visual C++ 2015-2022 Redistributable (x64)", "2015-2019", "2017" or "2015" (the last two are
  too old). DarksCheck, FlatCheck and LightsCheck read camera raw files through LibRaw, whose
  DLLs need it, and the suite does not ship it. Without it, or with one too old, those three
  cannot read raw files (FITS still works), and the launcher shows a warning with Microsoft's
  download of the latest version, <https://aka.ms/vc14/vc_redist.x64.exe>; the warning goes when
  you come back to the launcher after installing it.
- **For FlatCheck: Adobe's lens profiles** (`.lcp`), to install before its first run; the free
  Adobe DNG Converter, Camera Raw with Photoshop, Lightroom Classic and Lightroom install them.
  Without them, FlatCheck's check of the vignetting rests on the lensfun database it ships in its
  `lensfun/` folder alone, which is less reliable; with them, the synthetic flat and the
  vignetting comparison have Adobe's own profile of your lens. FlatCheck's manual in the wiki has
  the steps,
  <https://github.com/tcarean/AstroDarkroom/wiki/FlatCheck#installing-adobes-lens-profiles>; the
  front page and FlatCheck's README list the folders FlatCheck reads them from.

## Download

Each version is a GitHub Release of this repository, tagged `astrodarkroom-vX.Y.Z`, with the zip
and its `.sha256` attached. The latest is at
<https://github.com/tcarean/AstroDarkroom/releases/latest>, and the repository's
[Releases page](https://github.com/tcarean/AstroDarkroom/releases) lists every version. The
repository is public: the download needs no account. After the download, check the hash before
you unzip:

```
certutil -hashfile AstroDarkroom-X.Y.Z-win-x64.zip SHA256
```

The result must be identical to the SHA-256 on the release page, beside the zip and in the
release's notes; otherwise the zip broke during the download or is not the published one.

## Logs

The launcher keeps a log of what it did, for the day something goes wrong. To report a problem,
attach the whole `log` folder beside `AstroDarkroom.exe`: it holds the launcher's log and those
of the tools that keep one, each under its own name (`FlatCheck.Wpf.log`,
`LightsCheck.Wpf.log`, ...), so one folder shows what happened from the click in the launcher to
the tool it opened.

**Where it is.** In the folder `log` beside the launcher: `log\AstroDarkroom.log`. When that
folder cannot be written (a suite folder under Program Files, a read-only drive), the log goes
to `%LOCALAPPDATA%\AstroDarkroom\log` instead, and its first line says so; a tool that cannot
write there goes to a folder of its own name under `%LOCALAPPDATA%`. Past 1 MiB a file is left
and the next one is started (`AstroDarkroom_01.log`, `AstroDarkroom_02.log`, ...); the five most
recent files are kept and the older ones deleted, so the launcher's log takes about 5 MiB at most.

**What is in it.** One line per event, numbers with a point: at the start the version, the
command line, the Windows and .NET versions, the processors and the memory, the culture and the
time zone, and the folders; the language and where it came from; what `release.json` says, the
version and commit of every component, or why it could not be read; how many of the six tools
are in the folder and which are missing; the window's size and place on the screen; each change
of language; each tool you open, with its file, its arguments and the process it became, or the
error Windows gave; when **About** was opened and closed; every error with its technical
details, those the launcher works around without a word included (a `release.json` or a
settings file it cannot read, a setting it cannot save); at the end the exit code and how long
the launcher was open. The log's own words are English whatever the window's language; an
error's message appears as you saw it. It holds the paths of the suite folder, of the working
folder and of the settings file, which is under your Windows account's folder and so names the
account, and nothing of your images.

**How much.** The environment variable `ASTRODARKROOM_LOG` sets the level: `off`, `fatal`,
`error`, `warn`, `info`, `debug` (the default) or `trace`; `debug` already writes everything
above, `off` writes no log and creates no folder. Set it once for your account with
`setx ASTRODARKROOM_LOG warn` (or in Windows' environment variables) and start the launcher
again; a program already open keeps the value it started with.

## Third-party components

The programs of the suite ship code and data written by others. `THIRD-PARTY-NOTICES.md`, in this
folder, gives for each its copyright notices, its licence's whole text, with those of the code of
others it contains, and why the licence is compatible with the GPLv3; the launcher publishes it
into the suite folder as `THIRD-PARTY-NOTICES.txt`, beside the .NET runtime's own two files,
`DOTNET-LICENSE.txt` and `DOTNET-THIRD-PARTY-NOTICES.txt`. The launcher's **About** names the
component it links, NLog, with its licence, its copyright line and its address; each tool's
names its own.

| Component | Used for | Shipped by | Licence |
| --- | --- | --- | --- |
| NLog and NLog.Targets.AtomicFile | the diagnostic logs (see "Logs") | the launcher, DarksCheck, FlatCheck, LightsCheck, ImageVisualCompare, CopyWcs, AstroPhotoAnalyzer | BSD-3-Clause |
| Sdcb.LibRaw | the .NET binding to LibRaw | DarksCheck, FlatCheck, LightsCheck | MIT |
| LibRaw (`raw_r.dll`) | reading camera raw files | DarksCheck, FlatCheck, LightsCheck | LGPL-2.1 |
| libjpeg-turbo (`jpeg8.dll`) | JPEG data in raw files, for LibRaw | DarksCheck, FlatCheck, LightsCheck | IJG, BSD-3-Clause, zlib |
| Little CMS (`lcms2.dll`) | colour management, for LibRaw | DarksCheck, FlatCheck, LightsCheck | MIT |
| zlib (`zlib1.dll`) | Deflate data in raw files, for LibRaw | DarksCheck, FlatCheck, LightsCheck | zlib |
| SixLabors.ImageSharp | reading and writing image files | FlatCheck, AstroPhotoAnalyzer | Apache-2.0 |
| Wacton.Unicolour | a printer's ICC profile | AstroPhotoAnalyzer | MIT |
| The lensfun database | lens vignetting profiles | FlatCheck | CC BY-SA 3.0 |
| Lynds' Catalogue of Dark Nebulae | naming the dark nebulae in a frame | AstroPhotoAnalyzer | a citation |
| .NET 10 and WPF | running the programs | every program | MIT |

## For developers

The working rules are in `CLAUDE.md` and `.claude/rules/kit/process.md`, the requirements with
IDs in `docs/requirements.md`, the decisions in `docs/decisions/`, how the launcher is made in
`docs/design/launcher.md` and how its log is made in `docs/design/logging.md`.

### Building

.NET SDK 10.0.4xx (`global.json`), target .NET 10. `dotnet build AstroDarkroom.sln -c Release`
(the window needs Windows). To check the format, make a strict build and run the tests:
`scripts/verify.ps1`. The launcher alone, from the build folder, sees every tool as missing: it
is made to run from the suite's folder, `artifacts/X.Y.Z/`, after a
`scripts/release.ps1 -Version X.Y.Z -PublishOnly` (the steps are in the `README.md` at the
repository's root, under "For developers").

### How a release is made

From Claude Code, in the `AstroDarkroom` folder of the main checkout, on `main`, with every
folder clean: `/release`. The script (`scripts/release.ps1`) checks, writes the version into
`Directory.Build.props` and the dated section into `CHANGELOG.md`, publishes the launcher and
the windows of the six components, as they are on `main`, into `artifacts/X.Y.Z/` (a file that
two publishes would write with different contents stops the release), and writes
`release.json` and the zip with its `.sha256` into `artifacts/`. The commit and the tag
`astrodarkroom-vX.Y.Z` are then made by hand, as the skill proposes them, and pushed to GitHub.
The GitHub Release of that tag is created by hand too, on the web, with the title and the notes
the skill proposes (the version's changes and the zip's line from its `.sha256`), and the zip
and its `.sha256` are attached to it; the skill checks, through GitHub's public API, that the
SHA-256 GitHub computed for the uploaded zip is the one in the `.sha256`. Nothing else is
committed: neither README names a version, and the `README.md` at the repository's root, its
GitHub front page, links the latest release. The components need not be released first:
`release.json` says which version and which commit of each went in.

The suite's version is `<Version>` in this folder's `Directory.Build.props`.
