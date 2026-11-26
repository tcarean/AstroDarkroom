# 0127. The outer size names only the passepartout and the frame that are there

Date: 2026-11-26
Status: accepted 2026-11-26

## Context

Section 4 gives the size of the framed print after the image's own size, in two sentences: the
recommended size (`Recommended: a 60 x 40 cm image, ~80 x 60 cm with the passepartout and the
frame.`) and, without a viewing distance, the width up to which the image looks equally sharp.
Both wrote "with the passepartout and the frame" whatever the two parameters were (CR-027 of the
code review of 2026-11-13). Both parameters take 0, and R-025 names 0 as "no passepartout":

- `--passepartout 0 --frame 2` read `~64 x 44 cm with the passepartout and the frame`, a
  passepartout the print does not have;
- with both at 0 the sentence gave the image's own size twice: `a 60 x 40 cm image, ~60 x 40 cm
  with the passepartout and the frame`.

## Decision

The clause names only what the print gets, and is left out when it gets neither
(`Recommendations.OuterSize`):

| passepartout | frame | the clause |
|---|---|---|
| over 0 | over 0 | `, ~80 x 60 cm with the passepartout and the frame` / `cu passepartout si rama` |
| 0 | over 0 | `, ~64 x 44 cm with the frame` / `cu rama` |
| over 0 | 0 | `, ~74 x 54 cm with the passepartout` / `cu passepartout` |
| 0 | 0 | nothing: `Recommended: a 60 x 40 cm image.` |

The same clause serves both sentences. The size table's last column, the outer size of every
row, is not changed: with neither it repeats the image's size, under a heading that still says
"outer frame".

## Alternatives

- **Say what is missing too** (`~64 x 44 cm with the frame, no passepartout`). Shown to the
  owner beside the chosen wording on 2026-11-26; it repeats a choice the user made a line
  above, in the parameters, and makes the common sentence longer.
- **One neutral wording for every case** (`~64 x 44 cm framed`). It would still give the
  image's size twice with both at 0, and would lose the two words the user knows from the
  parameter fields.

## Consequences

- With the default parameters (7 cm and 3 cm) no text changes, and no golden file moves.
- The clause is left out only when both are exactly 0. A frame too thin to change the outer
  size in whole centimetres still gets it, with the image's own figures (`--passepartout 0
  --frame 0.2`: `a 60 x 40 cm image, ~60 x 40 cm with the frame`); no frame is that thin, so it
  is left as it is.
- R-094 says how the outer size is named and got its first test,
  `R094_TheOuterSizeNamesOnlyThePassepartoutAndTheFrameThatAreThere`, so its status is
  `implemented`.
- The wording is the owner's choice of 2026-11-26, shown old and new side by side (the rule
  "Plain words").
