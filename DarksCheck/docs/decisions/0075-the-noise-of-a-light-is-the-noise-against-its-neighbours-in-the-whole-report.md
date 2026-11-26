# 0075. The noise of a light is the noise against its neighbours, in the whole report

Date: 2026-11-26
Status: accepted 2026-11-26
Supersedes: 0051 in part (the scale section and the leak rows keeping the sky sigma); 0016 in part (the sky sigma as the noise of a light)

## Context

ADR 0016 put the noise of the lights' stack beside every light found in the darks and in the
ADU scale section, and took the noise of one light from the sky sigma, the spread of the whole
reference plane (`LightFigures.SkySigma`). ADR 0051 judged check 9 against the same stack but
measured that the sky sigma counts vignetting, nebulosity and the Milky Way as noise, so it
took the noise against the neighbours (`LightFigures.LocalSigma`), "in check 9 only", and left
the scale section and the leak rows as "a task of its own". Since then one report held two
noises of a light and two stacks. The code review of 2026-11-13 entered it as CR-029 (`owner`).

The console of `main` on the three real pairs of darks and lights, 2026-11-26 (raw ADU of the
darks, the green pixels G1):

| Pair | Noise of one light, scale section | Noise of one light, check 9 | Stack with the mean, scale section | Check 9 |
|---|---:|---:|---:|---|
| Smida, 20 darks and 32 lights | 18.9 | 6.8 | 3.36 | the stack 5.8 % noisier |
| library 15.8 °C with the Veil lights of 2026-10-06, 30 and 87 | 33.2 | 19.8 | 3.76 | 15.8 % |
| library -2 °C with the Veil lights of 2026-11-08, 35 and 83 | 40.7 | 26.3 | 4.53 | 3.0 % |

The two figures of a light differ by 1.5 to 2.8 times. On Smida the master's 0.41 ADU beside a
stack of 3.36 would make the stack 0.7 % noisier, where check 9, three sections above, says
5.8 %.

## Decision

The owner chose on 2026-11-26, the option recommended: **the noise of one light is the noise
against its neighbours everywhere.**

1. `StackNoise.Of` takes the noise of one light and the lights that give it from
   `LightsAnalyzer.NoiseOnPlane`, the function check 9 calls, and brings it to the darks' ADU by
   the same expression, so `StackNoise.LightNoiseAdu` is `StackLimit.LightNoise` to the last
   digit and the two can not drift apart again. The sky's level stays the median of the lights'
   sky medians, over the same lights.
2. Every text that used the old figure keeps its words and takes the new one: the `cer` row
   (`cu 6.8 ADU de zgomot pe pixel`), the stack of the `zgomot in master` row and of the third
   paragraph, and the ratio `din zgomotul stack-ului de lights` beside a light found (check 3's
   rows and `ce s-a gasit`).
3. The stack of the scale section is the one check 9 judges: its noise over the lights' own
   share is check 9's percentage.
4. **The figure is left as the method gives it.** It reads 2 to 9 % above the noise from one
   frame to the next (measured, under Consequences), which makes check 9 ask for a few darks
   fewer: 12 where 14 on Smida, 49 where 56 on the 15.8 °C library with the Veil lights of
   2026-10-06. The owner chose on 2026-11-26, the option recommended, not to correct it (CR-088
   of the review list, rejected): check 9 already counts the worst case the other way, a stack
   without dithering, and says so, which on a dithered session outweighs a few percent; the
   limit of 10 % is a round choice; and what the method adds is itself known only to a few
   percent, so a correction would not make a verdict truer.

## Alternatives rejected

- **Dividing the figure by what the method adds** (CR-088): the percentages of check 9 and the
  darks needed would move by a little, on a factor that is 9 % by R-067, 2 to 9 % on the real
  lights measured and 12 % on the synthetic ones. Decision 4 says why not.
- **Keeping both and naming each**: no figure moves, but the report goes on describing two
  stacks, one of them, by ADR 0051's own measurement, made of sky structure the master cannot
  spoil.
- **The sky sigma everywhere**: ADR 0051 rejected it for check 9, since it reads 10 darks as
  enough for every cold set.

## Consequences

- The stack's noise the report prints falls, and a light found reads as a larger part of it.
  The same three pairs with the console of the branch:

  | Pair | Noise of one light | Stack with the mean | With the median |
  |---|---:|---:|---:|
  | Smida | 6.8 | 1.27 (was 3.36) | 1.56 (was 4.21) |
  | library 15.8 °C with Veil 2026-10-06 | 19.8 | 2.46 (was 3.76) | 2.93 (was 4.62) |
  | library -2 °C with Veil 2026-11-08 | 26.3 | 2.97 (was 4.53) | 3.68 (was 5.65) |

  Check 9's rows are the same to the digit (5.8 %, 15.8 %, 3.0 %), and now follow from the
  section's figures: on Smida 1.27 over the lights' share of 1.20 is 5.8 % more. Each whole
  report, before against after, differs in these rows alone.

- The noise against the neighbours reads above a pixel's own noise also on an even sky, since
  the neighbours it is taken against have noise too: 6.7 ADU on the synthetic lights of the
  goldens, which are made with a noise of 6 (`SyntheticLight.Noise`), where the sky sigma read
  6.3; R-067 puts it at about 9 % in general. ADR 0016 named that as its reason for the sky
  sigma. The figure is the one check 9 has judged by since ADR 0051.
- Measured on the real lights on 2026-11-26, at the owner's question whether the new figures
  can be trusted: two lights taken one after the other, one subtracted from the other on the
  green pixels G1, the clipped spread of the difference over the square root of 2. What is
  the same in both frames, vignetting, nebulosity and the stars that did not move, goes out;
  stars that moved between the two stay in, so the figure is, if anything, above the noise.
  Six pairs spread over each night, raw ADU:

  | Lights | Pairs | Frame to frame | The report's noise for the same lights | The report's over it | The whole plane's spread over it |
  |---|---:|---|---|---|---|
  | Smida | 6 | 5.94 to 6.71 | 6.72 to 6.91 | 0.3 to 14.2 %, median 8.6 % | 2.7 to 3.4 times |
  | Veil 2026-10-06 | 6 | 18.02 to 19.78 | 19.03 to 21.59 | 4.0 to 9.8 %, median 6.8 % | 1.65 to 2.01 times |
  | Veil 2026-11-08 | 6 | 23.34 to 27.46 | 23.41 to 28.38 | 0.6 to 2.7 %, median 1.7 % | 1.4 to 1.7 times |

  So the figure the report now gives is 2 to 9 % above the noise from one frame to the next,
  which is what R-067 says of the method, and the figure the scale section had was 1.4 to 3.4
  times above it. The 9 % makes check 9 a little kind to the darks: decision 4.
- The lights counted are those with a noise above 0 on the reference plane, as in check 9;
  before, those with a sky level. The two sets are the same for any real light.
- No verdict reads the stack's noise of the scale section, and no figure of
  `docs/validation.json` is one of its figures; `/validate` after the change: 11 of 11.
- `StackNoise.SkySigmaAdu` is `LightNoiseAdu`; `LightsAnalyzer.GivesNoise` is the one test of
  which lights count. R-080 is amended; six goldens change in the `cer` and `zgomot in master`
  rows and the third paragraph.
- `LightFigures.SkySigma` is still measured and written to `darkscheck-lights.csv`; no text
  reads it any more.
