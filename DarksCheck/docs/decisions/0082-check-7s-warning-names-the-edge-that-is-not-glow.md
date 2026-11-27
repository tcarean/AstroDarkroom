# 0082. Check 7's warning names the edge that is not glow

Date: 2026-11-27
Status: accepted 2026-11-27

## Context

Check 7 (R-040) is `ATENTIE` when the master's fixed banding passes `Th.BandingAdu` or the leak
map's largest offset from the centre passes `Th.LeakAdu`, and its words are to name what
exceeds. Since R-029 the offset of an edge is split, when the series warmed enough, into a glow
part that grows with the warming and a constant part, and `PatternVerdict.GlowAdu` holds the
glow part alone. The verdict's words tested that part again; the verdict itself is on the whole
offset. The code review of 2026-11-13 (CR-037, `confirmed`) followed R-029's own example, an
edge brighter by the same amount in every dark: the offset is over the limit, the glow part is
near 0, neither clause of the words applies. Run on 2026-11-27 on eight synthetic darks warming
0.8 to 1.2 whose left edge is 3 ADU up and fades over 64 columns, with flat biases (offset
+2.19, glow under 1, banding under 2), the row read `ATENTIE: ; fara dark-uri, desenul acesta
ramane in lights`.

## Decision

The owner approved the texts on 2026-11-27, with the plan
(`docs/plans/2026-11-27-fix-cr-036-to-cr-040.md`).

1. **The verdict stays as R-040 has it**, on the whole offset. No verdict changes.
2. **The words name the edge**: when the offset is over `Th.LeakAdu` and the glow part is not,
   `ATENTIE: +3.00 ADU-eq la stanga fata de centru, care nu cresc cand senzorul se incalzeste,
   deci nu e glow: verificarea 3 spune ce e`. Check 3 holds the split, the cause and the advice
   (R-029); check 7 does not repeat them.
3. **The tail goes with what the sensor does.** `; fara dark-uri, desenul acesta ramane in
   lights` follows the banding or the glow. An edge that does not grow with the warming may be
   light that got into the camera while the darks were taken; that light is not in the lights,
   so the tail would be false of it.
4. With banding over its limit too, the banding keeps its sentence and its tail and the edge
   comes last, after `; in plus, `.
5. A glow part over the limit keeps `glow de +3.00 ADU-eq`, and so does an offset no split could
   be measured on (too few frames, a series that did not warm), where the whole offset stands
   for the glow, as before.

## Alternatives rejected

- **Not warning** (the verdict on the glow part where the split is measured): check 7 would
  read `OK: ... marginile sub 1.0 fata de centru` over an edge 3 ADU from the centre, and a
  verdict would change without a requirement asking for it.
- **Repeating check 3's cause here** (`e lumina intrata in aparat`): two rows to keep in step
  for one finding; check 3 is three sections up.

## Consequences

- The row is one a `Pattern` warning could not print before; no other text moves.
- A glow part over the limit beside an offset under it (a glow of +1.5 over a constant of -0.8)
  is still named when the banding alone made the warning, as before.
