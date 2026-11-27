# 0083. A setting is written as it was set, and a small factor with the digits that count

Date: 2026-11-27
Status: accepted 2026-11-27

## Context

Two texts of the report printed a figure with fewer digits than the figure needs, so the text
said another number than the one the report was worked out with. Both are from the code review
of 2026-11-13, `confirmed`.

**The doubling rule (CR-039).** The window lets the owner set how many degrees double the dark
current (R-076, default `Th.DoublingCelsius`, 6), and every degree of the report is worked out
with the setting. Check 4's OK verdict names the rule, and printed the setting without
decimals: 5.5 read `semnalul termic se dubleaza la fiecare 6 grade`, the default's own words.
The gain setting, in the `1 ADU-eq` row, prints two decimals and `(setarea ta)`.

## Decision

The owner approved the texts on 2026-11-27, with the plan
(`docs/plans/2026-11-27-fix-cr-036-to-cr-040.md`).

1. **The doubling is written as it was set**, to two decimals at most and without trailing
   zeros (`5.5`, `5.25`, `12`), the form the window's own box gives the default.
2. **A setting other than the default is marked as the owner's**, `la fiecare 5.5 grade
   (setarea ta)`, as the gain's is. With the default the sentence is as it was, `la fiecare 6
   grade`.

## Alternatives rejected

- **Always one or two decimals** (`6.0 grade`): the default's sentence would change in every
  report for nothing, and `6.0` reads as a measured figure.
- **Leaving the mark out**: a reader who meets `5.5` cannot tell a constant of the program from
  what they set themselves; the gain beside it already says which it is.

## Consequences

- A setting with more than two decimals (5.123) prints rounded to two, `5.12`: the box takes
  any positive number, and two decimals of a degree are more than the rule is known to.
