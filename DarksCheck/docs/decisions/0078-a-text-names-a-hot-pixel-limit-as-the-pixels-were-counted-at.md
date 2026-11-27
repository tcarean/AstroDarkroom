# 0078. A text names a hot-pixel limit as the pixels were counted at

Date: 2026-11-27
Status: accepted 2026-11-27

## Context

The hot-pixel limits are set in ADU-eq (10, 20, 50, 100 and 500; 20 is "hot", 50 the partner's
overlap), and read in the file through the set's factor. A limit is never under
`Th.MinHotAdu`, 5 ADU in the file, so that a short or low-ISO series does not count noise as
hot pixels (R-020). On such a set the pixels were counted above that floor, and the texts still
named the limits in ADU-eq as if nothing had been raised. The code review of 2026-11-13
entered it as CR-032, `confirmed`:

- darks at ISO 400 and 20 s (1 ADU-eq = 0.17 ADU): `hot pixel: above 20 ADU-eq (3 ADU in the
  file)`, while the pixels were counted above 5 ADU, which is 30 ADU-eq;
- darks at ISO 400 and 30 s: 10 ADU-eq raised to 5 ADU, the 20 ADU-eq of the next limit, and
  check 6 read `above 10: 800; above 20: 800`, one count twice.

The rule itself is sound and stays. No count and no constant changes.

## Decision

The owner approved the texts with the plan of 2026-11-26.

1. **A text that names a hot-pixel limit names the limit used**, in ADU-eq:
   `DarkSeriesAnalyzer.HotLevelEq(level, factor)`, the level itself unless the set's settings
   raise it, and then 5 ADU over the factor. It reaches check 6 (the row's name `pe culori,
   peste 30`, the verdict), the frames table's last column and its hint, check 2's `lipsesc din
   master` row and its two tables, and the partner's `pixeli comuni` row, where each limit is
   the one of its own set.
2. **Limits counted alike stand once.** Check 6's `pixeli peste prag` row and check 2's tables
   print one entry for the levels raised to the same floor, and check 6's note says which
   levels it stands for: `pe acest set niciun prag nu coboara sub 30 ADU-eq (5 ADU in fisier),
   ca zgomotul sa nu fie numarat: 10 si 20 se numara ca 30`.
3. **The scale section says why**: `praguri pe set` reads `pixel fierbinte: peste 30 ADU-eq (5
   ADU in fisier: pragul e 20 ADU-eq, dar niciodata sub 5 ADU in fisier, ca zgomotul sa nu fie
   numarat ca pixeli fierbinti)`, and the fourth paragraph `un pixel e fierbinte peste 20
   ADU-eq, dar niciodata sub 5 ADU in fisier, ca zgomotul sa nu fie numarat: pe acest set asta
   inseamna 30 ADU-eq`.
4. **The window's sentence on the Hot pixels tab**, under its rows, shown for every set, says that
   the lowest thresholds are raised on a short or low-ISO series, and no longer names 20.
5. **The CSVs keep their column names** (`G1_above10`, ...). A data file whose columns are
   renamed from set to set is harder to read by program; R-026 says what the low columns hold
   on such a set.

At the reference settings, and wherever no limit is raised, every text of the report is as it
was: no golden changes. The one text that changes for every set is the window's sentence of
point 4.

## Alternatives rejected

- **Keeping the five entries and marking the raised ones** (`above 10 (counted above 30): 800`):
  the same count three times, each needing its bracket.
- **Dropping the floor**, so that the texts are true as they stand: at a factor of 1/16 the
  limit of 20 ADU-eq is 1.25 ADU in the file, under one value step of the D3300, and every
  noisy pixel would be hot.
- **A note in the scale section alone**: check 6's verdict, the frames table and check 2 would
  still name a limit that was not used.

## Consequences

- `DarkSeriesAnalyzer.HotLifted` and `HotLevelEq`; `OverlapAtLevel.UsedAdu`;
  `PartnerAnalysis.OwnOverlapEq`, `OwnHotEq` and `PartnerOverlapEq`; `DarkReport.HotLimit`,
  `HotColumnHeader`, `Levels`, `OverlapRow`; `ScaleReport.HotLimitWords`;
  `WindowTexts.HotTabLead`; the window's column header comes from the result. R-033.
- A raised limit prints without decimals: at ISO 400 and 36 s, 5 ADU is 16.7 ADU-eq and the
  row reads `above 17`. Unless that would read as one of the thresholds' own numbers: at ISO 400
  and 30.5 s, 10 ADU-eq is raised to 19.7, which beside the real 20 printed `above 20` twice
  in one row, and at 29.8 s 20 ADU-eq is raised to 20.1, a raise from 20 to `20`. Such a
  limit keeps the one or two decimals that tell it apart (`DarkReport.LimitText`). One that two
  decimals cannot tell from a threshold, raised exactly onto it or within 0.005 of it, is that
  threshold's limit for every text: it prints as the threshold, entries that print alike stand
  once, and a level whose limit prints as its own number is not said to be raised
  (`DarkReport.ToldAsRaised`). The limit in the file follows: 20 ADU-eq that is 5.08 ADU reads
  `(5.1 ADU in fisier)`, not the 5 ADU of the floor. Found by the two reviews of the branch,
  2026-11-27.
- The frames table's column name is as wide as its limit. Up to five characters (`>20`,
  `>20.1`, `>9999`) it ends over its figures in the console. A longer one, a limit with two
  decimals (`>20.04`) or with one decimal past 100 (`>100.3`), keeps its space after the
  column before it and stands that much to the right of the figures. In the window the
  column is 48 px wide; whether a name of six or seven characters is cut there was not
  rendered.
