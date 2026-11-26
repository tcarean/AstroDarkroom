# 0077. The export dialog starts above the open folder, and the window refuses in its own words

Date: 2026-11-27
Status: accepted 2026-11-27

## Context

`Write the files...` asks for a folder and writes the files of `--out` into it (R-074). The
dialog started in the open folder (R-074 said "proposing the session root"), and the export
refuses that folder and every folder inside it (the rule "Read-only input", R-026). So the
shortest path through the dialog, `Select Folder` pressed at once, or a new subfolder made
there, ended in a refusal. The refusal was the console's: `EROARE: --out nu poate fi folderul
sesiunii sau unul din el`, an option the window's user never typed. The code review of
2026-11-13 entered it as CR-031, `owner`, since R-074 asked for both.

## Decision

The owner chose on 2026-11-26, the option recommended:

1. **The dialog starts one level up**, in the nearest folder above the open one that the export
   accepts (`DarkOutputs.ProposedFolder`). For a session that is the folder that holds it. For
   a library opened as `<name>\darks`, which stands for `<name>` (R-061, ADR 0069), it is the
   folder that holds `<name>`. When the partner's or the chosen lights' folder is the one
   above, it is the next one up. When no folder above can be written into, none is proposed
   and the dialog opens where Windows puts it, as for a folder it cannot open in (R-127,
   ADR 0071).
2. **The window's refusal names no option**: `EROARE: fisierele nu se pot scrie in folderul
   sesiunii sau intr-unul din el (<folder>): acolo nu se scrie nimic. Alege un folder din afara
   lui.` (`ERROR: the files cannot be written into the session's folder or one inside it
   (<folder>): nothing is written there. Choose a folder outside it.`), with `folderul
   partenerului` and `folderul lights-urilor alese` for the other two folders. The console
   keeps `--out`, which its user did type.

Both sentences are the core's (`DarkOutputs.RefusalWords`, the rule "Computed only in the
core"): the refusal is an `OutputFolderRefusedException`, an `InvalidOperationException` whose
message is the console's and which carries the window's words beside it.

## Alternatives rejected

- **Only the words changed, the dialog left in the open folder**: the user still starts in the
  one place that is refused.
- **The last export folder remembered**: a setting to store and to explain, and a folder
  remembered from another session is no better a guess than the folder above this one.
- **Leaving it**: the refusal named an option of another program.

## Consequences

- `DarkOutputs` (`ProposedFolder`, `RefusalWords`, `OutputFolderRefusedException`),
  `MainViewModel.ExportStart` and `Export`, `MainWindow.ExportFiles`; R-074, R-127, `README.md`.
- The folder above a session often holds other sessions: files written there by `Select
  Folder` pressed at once lie beside the session folders, and a later export from another
  session there replaces them. The dialog still lets the user make or pick a folder.
- A real Windows dialog cannot be driven by a test: the folder it is given is what the tests
  hold.
