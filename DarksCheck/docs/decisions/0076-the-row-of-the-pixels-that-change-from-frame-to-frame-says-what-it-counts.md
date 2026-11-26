# 0076. The row of the pixels that change from frame to frame says what it counts

Date: 2026-11-26
Status: accepted 2026-11-26
Supersedes: 0030 in part (the word RTS kept in the stabilitate row); 0033 in part (the words of the pixels that jump between two levels)

## Context

Check 6's `stabilitate` row ends with a count: the pixels of the reference plane whose value
changes from frame to frame by more than `Th.RtsSigmaFactor` (6) times the noise of one frame
(R-031, from the hand analysis). ADR 0030 and ADR 0033 worded it `92 de pixeli verzi G1 sar
intre doua niveluri (RTS: ...)`, and the window's line under the check's title said the same.
The code review of 2026-11-13 (CR-030, `owner`) read the rule and found that a steady hot
pixel passes it: its own level brings noise, and the camera's warming moves it with every
frame.

Measured on 2026-11-26 on the six real dark sets, with a throw-away test kept outside the
repository, on `main`'s code. For every counted pixel the test took out what its own brightness
and the warming explain (the level times the frame's ratio to the master, and the noise a
level brings by the camera's gain), asked whether the pixel still changes by more than 6 times
what is expected, then dropped the one frame farthest from the rest and asked again:

| Set | Counted | Explained by the pixel's brightness and the warming | Bright in one frame only | Still changing in several frames |
|---|---:|---:|---:|---:|
| Smida (20 darks, ISO 400) | 92 | 27 | 65 | 0 |
| library 15.8 °C (30, ISO 1600) | 291 | 226 | 63 | 2 |
| the leak set (30) | 439 | 381 | 53 | 5 |
| library 13.3 °C (30) | 228 | 163 | 64 | 1 |
| library 9.5 °C (30) | 233 | 129 | 101 | 3 |
| library -2 °C (35) | 133 | 34 | 93 | 6 |

The count recomputed by the test equals the program's on all six. The one-frame pixels are
brighter in that frame every time and their number hardly follows the temperature: a particle
that crossed the sensor during the two minutes, most likely. The median master leaves them
out. Pixels that go on changing between frames are 0 to 6 a set. So "jump between two levels"
was true of almost none of the pixels the row counted, and on a warm set four pixels in five
were plain hot pixels.

## Decision

The owner chose on 2026-11-26, the option recommended: **the count stays, the text says what is
counted.**

1. The row's last statement reads `92 de pixeli verzi G1 se schimba mult de la un cadru la altul
   (cu peste 6 ori cat zgomotul unui cadru, 1.51): cel mai des pixeli fierbinti puternici, care
   urmeaza temperatura aparatului, sau pixeli luminosi intr-un singur cadru` (`92 green pixels
   G1 change a lot from one frame to the next (by more than 6 times the noise of one frame,
   1.51): most often strong hot pixels, which follow the camera's temperature, or pixels bright
   in a single frame`). With none counted the sentence ends at the bracket.
2. The window's line under check 6's title says `cati se schimba mult de la un cadru la altul`
   (`how many change a lot from one frame to the next`), and `README.md` describes the count the
   same way. No user text names RTS any more.
3. The figure is the one of before: `HotStability.RtsCandidates`, `Th.RtsSigmaFactor` and the
   key `rts` of `docs/validation.json` keep their names, which are records, not texts; their
   comments say what the figure counts.

## Alternatives rejected

- **Splitting the count in three** (hot pixels that follow the temperature, pixels bright in
  one frame, pixels that go on changing): the true picture, but a new formula that needs the
  camera's gain, so it works only for a camera in the application's table, and every recorded
  `rts` figure would change. Check 6 only informs; the owner kept the count.
- **Counting only the pixels that are not hot**: no gain needed, but it still counts the
  one-frame pixels as jumping, and drops a pixel that jumps to a high level most of the time.
- **Leaving the text**: it stated as fact something measured false on every set.

## Consequences

- `DarkReport.Stability`, `WindowTexts` (the lead of check 6), `README.md`, R-031; the ten
  goldens change in the `stabilitate` row alone. No figure moves.
- The AstroDarkroom wiki's DarksCheck page still quotes the old row.
- ADR 0030 kept `RTS` in the row "with what it means beside it" and ADR 0033 worded the tab's
  text as the pixels that `sar intre doua niveluri`; this decision replaces both wordings.
