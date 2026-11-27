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

**The factor (CR-040).** The factor between 1 ADU-eq and the file's ADU (R-076) was printed
with two decimals. It is 1 at ISO 400 and 120 s and falls with the exposure and the ISO: 0.0042
at ISO 400 and 0.5 s. Run on 2026-11-27 on six synthetic darks at those settings, the `1
ADU-eq` row read `0.00 ADU din fisier la ISO 400, 0.5 s`, and the `electroni` row `1 ADU-eq =
0.00 ADU = 0.0 electroni`.

## Decision

The owner approved the texts on 2026-11-27, with the plan
(`docs/plans/2026-11-27-fix-cr-036-to-cr-040.md`).

1. **The doubling is written as it was set**, to two decimals at most and without trailing
   zeros (`5.5`, `5.25`, `12`), the form the window's own box gives the default.
2. **A setting other than the default is marked as the owner's**, `la fiecare 5.5 grade
   (setarea ta)`, as the gain's is. With the default the sentence is as it was, `la fiecare 6
   grade`.
3. **A factor under 0.1 keeps its first two digits that count** (`DarkReport.Small`): `0.0042`,
   `0.050`, `0.063`, a half going up. From 0.1 up it is printed as before, two decimals. Under
   it, which is ISO 400 under 12 s and ISO 100 under 48 s, a factor that had two decimals gains
   a digit (`0.06` becomes `0.063`), also where it did not read as zero. The rule is used wherever the factor is
   printed: the `1 ADU-eq` row of the header and of the scale section, the section's first
   paragraph, the `electroni` row (the factor, and the electrons of 1 ADU-eq from their one
   decimal: `0.0086 electroni`), and the line of the lights that do not give their settings.

## Alternatives rejected

- **Two digits that count at every size** (`0.25` at one decimal where `0.3` stands): right in
  itself, but it moves figures in reports of ordinary sets, and a test of 2026-11-27 pins the
  limits row at ISO 400 and 20 s; the defect is the figure that reads as zero.
- **More decimals only when the figure would print as zero**: 0.006 would read `0.01`, two
  thirds too much.

- **Always one or two decimals** (`6.0 grade`): the default's sentence would change in every
  report for nothing, and `6.0` reads as a measured figure.
- **Leaving the mark out**: a reader who meets `5.5` cannot tell a constant of the program from
  what they set themselves; the gain beside it already says which it is.

## Consequences

- A setting with more than two decimals (5.123) prints rounded to two, `5.12`: the box takes
  any positive number, and two decimals of a degree are more than the rule is known to. Two
  readings follow from it, both of settings no one means: 6.004 reads `la fiecare 6 grade
  (setarea ta)`, the default's figure with the mark, and a setting under 0.005 reads `la fiecare
  0 grade (setarea ta)`. The second is the range of the box, CR-065 of the review, open.
- The entry's second case, `1.00 ADU din fisier la ISO 0`, cannot happen: `FitsReader` and
  `RawReader` take an ISO or an exposure that is not above 0 as not given, so the row reads
  `fisierele nu spun ISO-ul sau expunerea ...`. Nothing was changed for it.
- Left as they are: the limits of the `praguri pe set` row and of the fourth paragraph in the
  file's ADU, which on such a set still read `(0.0 ADU)`, entered in the review's list as
  CR-091, and the measured figures given in the file's ADU (`in fisier: glow +0.00`), which are
  small there in fact.
