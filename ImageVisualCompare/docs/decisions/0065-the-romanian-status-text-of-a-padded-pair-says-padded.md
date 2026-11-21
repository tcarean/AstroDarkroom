# 0065. The Romanian status text of a padded pair says that it was padded: `completată la 5938 × 3888`

Date: 2026-11-21
Status: accepted 2026-11-21

## Context

When the two images of a pair differ in size, the pair is compared on the larger canvas, the
smaller one padded with black (ADR 0014), and the status bar's pair line begins with the canvas
(R-050). In English it reads `5938 × 3888 padded`. The Romanian wording, chosen with the
interface's translation (ADR 0038) and pinned by `UiTextTests`, read `pânză 5938 × 3888`: it
names the size as the canvas, and says nothing of the padding. The review of 2026-11-13 listed
it as CR-019 (`docs/review/2026-11-13-code-review.md`), an owner's call: R-050 shows the canvas
first "when the pair was padded", and whether the canvas word alone says enough was not settled.

The owner chose on 2026-11-21, of three (`completată la 5938 × 3888`; `pânză 5938 × 3888,
completată`; the wording kept).

## Decision

`UiText.PaddedCanvas` gives `completată la <canvas>` in Romanian, `<canvas> padded` in English
as before: `completată la 5938 × 3888  ·  A 5938 × 3888  ·  B 5554 × 3888  ·  A RGB pe 16 biți`.

## Alternatives rejected

- **`pânză 5938 × 3888, completată`.** It keeps the word of the padding question ("comparate pe
  acea pânză"), at four characters more, on the line a narrow window shortens first (ADR 0060).
- **The wording kept.** "Pânza" appears only for a padded pair and the two sizes follow, so a
  reader can work it out, but the English says it in one word and the Romanian should too.

## Consequences

- The verb is the padding question's ("pot fi completate cu negru până la"), so the bar and the
  question use one word for one thing.
- `completată` is feminine, agreeing with the pair, which the line does not name.
- The README's sentence on the Romanian bar quotes the new wording. The wiki manual is English
  and quotes the English bar.
- Guard: `UiTextTests.R101_TheDialogs_InRomanian`.

Source: docs/review/2026-11-13-code-review.md (CR-019); src/ImageVisualCompare.Core/UiText.cs.
