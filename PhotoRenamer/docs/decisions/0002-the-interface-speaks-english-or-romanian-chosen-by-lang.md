# 0002. The interface speaks English or Romanian, chosen by `--lang` at start

Date: 2026-12-26
Status: accepted 2026-12-26

## Context

The owner asked for the interface in Romanian and English, with the language as a start parameter,
in an application like FlatCheck. FlatCheck's window already has such a parameter (its R-101 and
ADR 0062), and the Astro Darkroom launcher passes the same one to every tool it starts.

## Decision

FlatCheck's rules, unchanged: `--lang en` or `--lang ro`, English when there is none, a value not
understood said in a message box, the Romanian without diacritics, fixed while the window runs.
Every text the user sees is a pair `T("english", "romana")` where it is composed. The log, the
README and everything about the process are English (varies the kit's rule "Languages").

## Alternatives rejected

- **A language selector in the window, as the launcher has.** The owner asked for a parameter; a
  selector also needs a settings file.
- **Romanian by default.** Every other tool of the repository starts in English, and one that
  differs would surprise whoever starts two of them.

## Consequences

A shortcut with `--lang ro` is how a user gets Romanian. A test walks every text of the window in
English and looks for Romanian words, as FlatCheck's does.
