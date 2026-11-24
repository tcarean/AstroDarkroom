# 0076. Code only the tests call lives in the test project

Date: 2026-11-24
Status: accepted 2026-11-24
Supersedes: 0059 in part (`MinimapView.Hide` staying on the cleanup list)

## Context

The review of 2026-11-13 (`docs/review/2026-11-13-code-review.md`, Cleanup) listed members of
Core that the application never calls and the tests do: `FitsScale.ToByte` and
`FitsScale.Level(double)`, `FitsRowDecoder.ReadFileRow(int, Span<byte>)` with the two fields it
kept, `FloatSamples.ToBgra32`, `LevelLookup.Level`, `RainbowTable.Colour`,
`SampleHistogram.Count(ushort)`, `Viewport.ContentToScreen`, `RectD.Right` and `Bottom`. Several
are one-call forms of what the application does in two steps (`ToSixteenBit`, then a
`DisplayRenderer`), kept so a test reads in one line. Three more had no caller at all:
`UiText.ChangeImage`, `MinimapView.Hide` (ADR 0059 kept it "on the review's cleanup list") and
`LevelLookup.Linear`, the placeholder each lookup of an equalising renderer held until `Prepare`,
read only by one test. On 2026-11-24 the owner chose, of three, to move the first group into
the test project.

## Decision

- The first group becomes `tests/ImageVisualCompare.Tests/CoreReferences.cs`: static helpers and
  extension methods built only on members the application calls (`FitsScale.SixteenBit`,
  `ToSixteenBits`, `LevelLookup.Table`, `RainbowTable.WriteBgra`, the span `Count`,
  `FitsRowDecoder.ReadFileRow` into 16-bit samples, `DisplayRenderer`). `FitsScale.Level(double)`
  is folded into `CoreReferences.ToByte`, its one caller. `RectD.Right` and `Bottom` are not
  moved: their one test, of the two properties themselves, goes with them, and the one other
  test that used them writes `X + Width`. The other tests' checks stay what they were; an
  extension keeps its old name, so most call sites read the same.
- `UiText.ChangeImage`, `MinimapView.Hide` and `LevelLookup.Linear` are deleted. An equalising
  `DisplayRenderer` has no lookup until `Prepare`, and `Render` before it throws
  `InvalidOperationException` rather than drawing the linear levels it never meant to.
- The one test of `LevelLookup.Linear`, all 65 536 values to their high byte, is now a test of
  the linear `DisplayRenderer`, the path the application runs.

## Alternatives rejected

- **Deleting them and rewriting the tests through the application's path.** The same coverage
  for more change in the tests, and a one-line expectation would become several lines in each.
- **Keeping them, documented as the tests' references.** Core would go on carrying code no
  build of the application runs, which a reader has to tell from the code that does.

## Consequences

- A new member of Core has a caller in the application; a convenience only tests want goes in
  `CoreReferences`.
- R-015 names no member as the tests' reference; `docs/design/imaging.md` and
  `docs/design/testing.md` say where the helpers are.

Source: docs/review/2026-11-13-code-review.md (Cleanup); tests/ImageVisualCompare.Tests/CoreReferences.cs;
src/ImageVisualCompare.Core/DisplayRenderer.cs.
