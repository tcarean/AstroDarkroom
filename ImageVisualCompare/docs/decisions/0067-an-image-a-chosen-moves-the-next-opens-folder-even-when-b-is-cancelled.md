# 0067. An image A chosen moves the next open's folder, even when B's dialog is cancelled

Date: 2026-11-21
Status: accepted 2026-11-21

## Context

`Open…` and `Ctrl+O` ask for a pair with two Windows open dialogs, A's then B's (R-001). R-001
says that a later first dialog opens "in the folder of the image A chosen last, whether or not
that pair loaded". The window learnt that folder only from a pair whose two dialogs were both
answered: `IFileDialogService.PickImagePair` returned the two files or nothing. The review of
2026-11-13 listed it as CR-021 (`docs/review/2026-11-13-code-review.md`): with a pair open from
folder X, `Ctrl+O`, an image A picked in folder Y and B's dialog cancelled, the next `Ctrl+O`
opened its first dialog in X. It was an owner's call: R-001 read as Y, the code did X.

The owner chose on 2026-11-21, of two (Y, as R-001 says; X, with R-001 worded for a cancelled
B).

## Decision

`PickImagePair` takes a callback, `beforeChosen`, which `FileDialogService` calls with A's file
as soon as A is chosen, before B's dialog opens; `MainWindow.OpenPairAsync` keeps that file's
folder for the next open. The pair that reaches the load is the same as before.

## Alternatives rejected

- **X, with R-001 worded for a cancelled B.** The user has just walked to Y, where B most
  likely is too; the next dialog would send them back to where they came from.
- **A result that carries A alone when B is cancelled.** Every caller and fake would read a new
  result type for the one fact the window needs; the callback adds that fact and changes
  nothing else.

## Consequences

- An A chosen in a folder by mistake also moves the next open there; the first dialog is one
  folder away from where the user wants it, as after any pair opened from there.
- A fake of `IFileDialogService` that does not call the callback leaves the folder as before;
  the window still keeps A's folder from a whole pair, and from the command line's.
- Guard: `MainWindowTests.R001_AnImageAChosen_ThenBCancelled_IsWhereTheNextOpenStarts`. The real
  dialogs' call of the callback is to be checked by launching (ADR 0026), which was not done on
  2026-11-21, with the owner at the PC.

Source: docs/review/2026-11-13-code-review.md (CR-021);
src/ImageVisualCompare.Wpf/Services/FileDialogService.cs;
src/ImageVisualCompare.Wpf/MainWindow.xaml.cs.
