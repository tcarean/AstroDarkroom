# 0130. A table column grows with the widest value it shows

Date: 2026-11-26
Status: accepted 2026-11-26

## Context

The report's tables and the window's mono tables print figures under a header, each column at
a fixed width (`docs/design/language.md`, "Tables whose columns are aligned"). Three columns
were narrower than what they can hold (CR-030 of the code review of 2026-11-13):

- the cloud table gave the name 28 characters. A cloud's name is `LDN n` followed by the
  Barnard numbers it is identified with, and three names of the catalogue are longer (the
  longest has 54 characters); such a row stood up to 26 columns right of its header;
- the size table gave the dpi 3 characters. A 6000 px frame with `--sizes 13,15,20` has 1172
  and 1016 dpi on its first two rows, each one column right of the rows under it;
- in the Resolution tab the dpi ladder's title `pixel mm`, 8 characters, stood over a column 6
  wide, and the distance's title is 18 characters in English and 20 in Romanian over a column
  of 19, so every title after the first was shifted, by another amount in each language.

## Decision

A column that a value outgrew is as wide as the widest value its table shows and never
narrower than it was, so the report's two tables are printed as before when no value is that
wide; a column narrower than its title takes the title's width:

- the cloud table's name column: the longest name among the rows printed, at least 28
  (`ReportWriter.CloudNameWidth`, `CloudHeaderFor`, `CloudLine`);
- the size table's dpi column: the widest dpi of the table, at least 3
  (`ReportWriter.SizeTable`, which writes the header and the rows for the report and for the
  Resolution tab; the tab held a second copy of the header);
- the dpi ladder: the dpi as wide as its widest figure, at least the title; the pixel as wide
  as its title; the distance as wide as the longer of the two languages' titles. Every title is
  right-aligned over its figures, so the English title ends where the Romanian one does.

## Alternatives

- **Cut a long name** (`LDN 1495 (B7, B10, B209, ...`). It keeps the width, but the Barnard
  numbers are how the owner knows a cloud, and the cut ones are the ones lost.
- **A fixed dpi column of four.** Simpler, but it moves every row of every size table by one
  column, in every golden file, for a case few runs meet; and five digits would break it again
  (a 60 000 px mosaic at 13 cm).

## Consequences

- No golden file moves: none has a name over 28 characters or a dpi over 999.
- A report whose cloud table has a long name has a wider table than one that has none; the
  tables of two reports are no longer the same width by construction.
- `docs/design/language.md` names the columns that grow.
- Two more columns have a fixed width that a value can outgrow, and are left as they are, as
  CR-088 of the review list: the size table's width (six characters; a width given with four
  decimals has seven) and the cloud table's patch count (four digits).
