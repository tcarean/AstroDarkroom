# 0071. A folder dialog starts only in a folder Windows can open it in

Date: 2026-11-22
Status: accepted 2026-11-22

## Context

The window has three folder dialogs that propose a folder: `Write the files...` proposes the
open folder (R-074), the partner's dialog the current partner (R-073), the lights' dialog the
current choice (R-122). The code review of 2026-11-13 (CR-021, `to measure`) read that the
export dialog was given the open folder as it was, with no check, and that WPF's dialog passes
it on and absorbs only "not found".

Measured on 2026-11-22 with a throw-away console, kept outside the repository: it called, by
reflection, the method WPF's `OpenFolderDialog` hands `InitialDirectory` to
(`MS.Internal.AppModel.ShellUtil.GetShellItemForPath`, PresentationFramework 8.0.3426.52217).
No dialog was shown.

| Start folder | `Directory.Exists` | What WPF does |
|---|---|---|
| `C:\Windows`, `C:\`, `C:\Windows\`, `\\localhost\C$\Windows` | true | takes it |
| `C:\no-such-folder`, `sub\folder` | false | no start folder (absorbed) |
| `.` | true | throws `ArgumentException` |
| `C:/Windows` (forward slashes) | true | throws `ArgumentException` |
| `C:\Windows\.`, `C:\Windows\System32\..`, `C:\Windows\\System32` | true | throws `ArgumentException` |
| `\\?\C:\Windows` | true | throws `ArgumentException` |
| `Q:\gone` (a drive that is not there) | false | throws `Win32Exception` |
| `\\no-such-server\share\session` (a share that is not there) | false | throws `FileNotFoundException`, after 2.3 s |
| a folder 292 characters deep, and one 353 deep (long paths off on this PC) | true | takes it |

The exception leaves the click handler; `App` logs an unhandled exception of the window's
thread and does not handle it (ADR 0025), so the window closes with the result on screen. Both
cases of the entry are real: a session on a card or a share that went away after the run, and a
window started as `DarksCheck.Wpf.exe .` (the command line takes any existing folder, R-070).
Three more spellings fail though the folder exists: forward slashes, a `.` or `..` part, a
`\\?\` prefix. So the guard the two sibling dialogs had, `Directory.Exists` on the folder as
held, was not enough either; their folders come from a dialog, which gives full paths, so no
case of theirs is known.

## Decision

One rule for the three dialogs, `DialogFolder.StartIn` (R-127): the folder is made a full path
(`Path.GetFullPath`, which turns a relative folder, forward slashes, `.`, `..` and a doubled
separator into the spelling the dialog takes) and is proposed only when that path exists as a
folder and has no `\\?\` or `\\.\` prefix, which `GetFullPath` leaves as it is. Otherwise the
dialog gets no start folder and opens where Windows puts it.

## Alternatives rejected

- **Catching the exception around `ShowDialog` and showing the dialog again without a start
  folder.** It would cover what the rule cannot foresee, but the dialog throws several types
  (three measured), one of them the common `ArgumentException`, and a handler that wide around a
  whole modal dialog would also swallow a real bug of the handlers that run while it is open.
- **Asking the shell first** (`SHCreateItemFromParsingName`, the call WPF makes). It is the
  exact test, but one more native call to keep in step with WPF for no case the rule misses in
  the table.
- **Fixing the export dialog alone.** The three dialogs do the same thing; one rule is less to
  get wrong than three.

## Consequences

- `DarksCheck.Wpf.exe .` then `Write the files...` opens the dialog in the session folder, by
  its full path; a session whose drive or share is gone opens it where Windows puts it.
- A folder removed between the check and the dialog, milliseconds apart, still fails as before.
  Not covered.
- A share that is not there costs the check the seconds Windows takes to give up on it (2.3 s
  measured in the dialog's own call), on the window's thread, once per click.
- The folder is made full at the click, not when it was opened: a window started on `.` whose
  current directory has moved since would propose another folder. That is the review list's
  CR-048, open, which keeps the folder relative for the reruns too.
- LightsCheck's export dialog is given its folder the same unguarded way (its
  `MainWindow.xaml.cs`, seen at the review of this branch on 2026-11-22); its list has no entry
  for it yet.
- The folder dialogs themselves are not shown by any test: the rule is tested on its own
  (`DialogFolderTests`), and what the dialog does with each spelling is the table above.
