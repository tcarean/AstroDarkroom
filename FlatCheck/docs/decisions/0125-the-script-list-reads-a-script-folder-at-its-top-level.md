# 0125. The script list reads a script folder at its top level, as Siril's menu does

Date: 2026-11-27
Status: accepted 2026-11-27

## Context

The window runs a Siril preprocessing script from the problem card and from the Split tab
(ADR 0035, R-088, R-091), and offers "the scripts Siril's own menu shows": the files of
`selected_scripts` and the `.ssf` files of the folders of `script_path`, both from Siril's
config. `SirilInstall.ListScripts` searched each folder with its subfolders. The review of
2026-11-13 found that Siril does not (CR-035).

Read on 2026-11-26 in Siril's source, `src/gui/script_menu.c` on branch 1.4: a folder of
`script_path` is listed with `g_dir_open` and `g_dir_read_name`, with no recursion and no test
for a directory; the files of `selected_scripts` are added in a loop of their own, each by
its full path, when `use_scripts_repository` is on.

Measured on 2026-11-26 on this machine (Siril 1.4.4, `config.1.4.ini`): `script_path` names
three folders, the user's `Roaming\siril\scripts` (no `.ssf`), the installation's `scripts`
(6 `.ssf`, all at its top level) and the cloned repository `Local\siril-scripts` (no `.ssf` at
its top level, 17 in `preprocessing/` and `processing/`); `selected_scripts` ticks 3 of those
17. Siril's menu holds 9 `.ssf`; the window listed 23, among them scripts that preprocess
nothing (`DSA-HubbleMatic.ssf`, `WAF-HDR_brightness_weighted.ssf`).

## Decision

A folder of `script_path` is listed at its top level only; the ticked files are added as
before. `SirilInstall.ScriptsOf` is the one place that reads the disk for the list. Its
fallback, used when the config gives no script at all (no config file, or one that names no
script that exists), keeps the search with subfolders over the installation's `scripts` folder
and `%LOCALAPPDATA%\siril-scripts`: the repository keeps every script one level down, and a
list of nothing would leave the run button without a script on a machine where the scripts are
there.

## Alternatives rejected

- **Leave the recursion and reword the text** that says the list is Siril's menu. The list is
  offered so that the person finds the script they know from Siril; 14 more that Siril does not
  show, some of them not for preprocessing, work against that.
- **No recursion in the fallback either.** Without a config the repository's scripts would
  never be found, and the fallback exists for exactly that machine.

## Consequences

- On this machine the list goes from 23 scripts to the 9 of Siril's menu.
  `OSC_Preprocessing_WithoutDark.ssf` is ticked, so it stays the one proposed.
- A script kept in a subfolder of a script folder and not ticked in Siril is no longer
  offered; ticking it in Siril's Preferences brings it back, as it does in Siril's menu.
- Not followed: `use_scripts_repository=false`. Siril then leaves the ticked files out of its
  menu; the window still lists them. What Siril does when the key is absent was not read.
