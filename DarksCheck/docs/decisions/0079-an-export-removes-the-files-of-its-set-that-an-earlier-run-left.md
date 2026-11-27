# 0079. An export removes the files of its set that an earlier run left

Date: 2026-11-27
Status: accepted 2026-11-27

## Context

An export writes up to seven files of fixed names into the folder the user gives (R-026): the
report, the darks' CSV and the dark map always, the biases' CSV, the lights' CSV and the two
bias maps only when the run has biases or lights. Files of those names already in the folder
are written over. The code review of 2026-11-13 (CR-033, `confirmed`) followed the other case:
a session with biases and lights exported into `D:\out`, then a library, which has neither,
into `D:\out` too. The report, `darkscheck-darks.csv` and the dark map were the library's;
`darkscheck-biases.csv`, `darkscheck-lights.csv` and two maps were still the session's, and
nothing said so. The same happens on a second run of one session whose biases or lights could
not be used that time.

## Decision

The owner chose on 2026-11-26, the option recommended: **the stale files of the set are
removed, and each is named.**

1. The seven names are one set (`DarkOutputs.SetNames`). Once a run's own files are written, a
   file of the set that the run did not write and that exists in the folder is deleted
   (`DarkOutputs.RemoveStale`). Nothing else in the folder is read or removed: a file of
   another name, however alike, is not the program's to judge.
2. The console names each after the written ones, `-> sters: <path> (ramas de la o rulare mai
   veche; rularea asta nu are un asemenea fisier)`; the window lists them under `Sters, ramas de
   la o rulare mai veche:`.
3. A file that cannot be removed (a spreadsheet holds it open, it is read-only) does not fail
   the export, whose own files are written: it is named as not this run's, `-> ATENTIE: <path>
   e ramas de la o rulare mai veche si nu s-a putut sterge (poate e deschis in alt program); nu
   e al rularii asteia`, the exit code unchanged. The system's own sentence, English whatever
   the language, goes to the diagnostic log, not to the user.

## Alternatives rejected

- **Leaving the files and warning**: nothing is deleted, but the folder still holds two runs'
  files under one report, and the warning is read once while the files stay.
- **Refusing a folder that holds another run's files**: the program cannot tell another run's
  files from this session's own earlier export, which is the common case and must go on
  working.
- **Emptying the folder first**: it would delete files that are not the program's.

## Consequences

- Deleting is in line with what an export already did: the three files every run writes were
  always replaced without a word.
- The removal comes after the writing, so an export that fails part-way deletes nothing.
- `DarkOutputs.WriteAll` returns `OutputFiles` (written, removed, left); the console and the
  window word the lists and write the log lines (`LogText.Removed`, `LogText.NotRemoved`);
  R-026, R-074, R-101.
