# Fix the rest of the review list: the Cleanup section and two leftovers

## Context

`docs/review/2026-11-13-code-review.md` (ADR 0051): every numbered entry, CR-001 to CR-029, is
fixed and merged (the last as c2e67fe5 on 2026-11-24). On 2026-11-24 the owner asked to do now
whatever the review left. What is left is the Cleanup section, 25 bullets not yet marked fixed,
and two leftovers of the last task: `Ctrl+0`/`Ctrl+1` take any chord with Ctrl (named in the
Ctrl+O bullet), and at the narrowest window the status bar's memory text is cut mid-word (found
by that task's review). Worktree and branch exist, cut from `main` at c2e67fe5:
`ImageVisualCompare/.claude/worktrees/Fix-ImageVisualCompare-review-cleanup-items`,
`claude/Fix-ImageVisualCompare-review-cleanup-items`; the solution builds there.

## Measured before the plan (2026-11-24, throw-away harness in the scratchpad)

- **Gray + alpha.** WIC decodes a gray+alpha PNG (colour type 4) and a gray+alpha TIFF
  (SamplesPerPixel 2, Photometric 1, ExtraSamples 2) as `Bgra32` at 8 bits and `Rgba64` at 16;
  the loader reports them `8-bit RGBA` / `16-bit RGBA`. WIC's metadata has no `/IHDR` (every
  query throws `IOException`); the TIFF tags 277, 262, 338 read 2, 1, 2.
- **The unhandled-exception line is written.** Main's structure (dispatcher handler that does not
  handle, `try { Run } finally { Close(exitCode) }`) under the project's own `LogSetup`: the log
  ends `FATAL ... window's thread`, `FATAL ... the process ends`, then `INFO ... ended by an
  unhandled exception after 0.6 s`. The .NET 8 runtime runs the `finally` after the
  unhandled-exception event; the review's "probably never written" is wrong.
- **Documentation XML in a publish.** The suite bundle 0.9.0 carries `ImageVisualCompare.Core.xml`
  and `ImageVisualCompare.Wpf.xml`; FlatCheck (ADR 0059) and AstroPhotoAnalyzer (ADR 0038)
  already set `<PublishDocumentationFiles>false</PublishDocumentationFiles>`, and their XML is
  absent from the bundle.
- **Thumb over the badge**, from the XAML: the vertical bar is 9 wide at 3 from the right
  (`Theme.xaml`, `CompareView.xaml`), the badge at 10 from the right (`CompareView.xaml.cs`),
  so the thumb at its top covers the badge's right 2 DIPs.

## The owner's answers (2026-11-24)

1. The nine members only tests call: **moved into the test project**.
2. Gray + alpha: **reported right**, read from the file's own header.
3. `Ctrl+0` and `Ctrl+1`: **Ctrl alone**, as `Ctrl+O`.
4. The memory text: **trimmed with `…`**, as the hint is.

## Choices this plan settles (the approval of this plan is the owner's word)

- ADR 0076, test-only code lives in the tests: `FitsScale.ToByte` and `Level(double)`,
  `FitsRowDecoder.ReadFileRow(int, Span<byte>)` with `_planesRow`/`_linear`,
  `FloatSamples.ToBgra32`, `LevelLookup.Level`, `RainbowTable.Colour`,
  `SampleHistogram.Count(ushort)`, `Viewport.ContentToScreen`, `RectD.Right`/`Bottom` become
  helpers in a test file (`CoreReferences.cs`), built on the public members production uses
  (`FitsScale.SixteenBit`, `ToSixteenBits`, `LevelLookup.Table`, `RainbowTable.WriteBgra`, the
  span `Count`, `DisplayRenderer`). Deleted outright, no caller at all: `UiText.ChangeImage`,
  `MinimapView.Hide`, and `LevelLookup.Linear` (the placeholder: a non-linear renderer's lookups
  stay unset until `Prepare`, and `Render` before it throws `InvalidOperationException`; its one
  test goes, the high byte stays covered by the `DisplayRenderer` linear tests). R-015 stops
  naming `ToByte` as production's reference.
- ADR 0077, gray + alpha: a new branch in `WicImageLoader.Describe` only (reporting, not decoding):
  a PNG whose IHDR colour type (byte 25 of the file, read from the stream already open) is 4, or
  a TIFF with SamplesPerPixel 2 and Photometric 0 or 1, is `ColorChannels.GrayAlpha` at WIC's
  bits per channel; the pixels stay WIC's. R-011's table gets the two rows.
- ADR 0078, `Ctrl+0`/`Ctrl+1` with Ctrl alone; supersedes ADR 0075 in the part that kept them
  loose (ADR 0075's Status only). Through an internal static helper tested as `IsOpenChord` is.
- ADR 0079, the memory text trims with an ellipsis: `TextTrimming` on `StatusMemory`; R-054.
  If ADR 0060 says the memory is cut, not trimmed, it is superseded in that part.
- ADR 0080, no publish ships the documentation XML, as FlatCheck's ADR 0059 and AstroPhotoAnalyzer's
  ADR 0038: `PublishDocumentationFiles` false in `Directory.Build.props`, with its comment.
- The rest follows each bullet's own direction (no ADR; a line in the covering note):
  - the shared count/rescale/prepare/render sequence of the two loaders becomes one Core
    function over a pass delegate `(fullScale, render) -> above`, tested with a fake pass;
  - `FitsHeader.CardSize` is made public and replaces `CardBytes`;
  - one `ImageInfo.DimensionsOf(width, height)` serves `ImageInfo` and `PadPlan`;
  - `UiText.ZoomPercent(scale)` serves the badge and the toolbar readout;
  - `DividerLayout` gives the handle's corner radius, replacing the XAML's `13`;
  - `FloatSamplesOf` guards its TIFF tag reads as the log does: a TIFF whose tags cannot be read
    takes WIC's path; no failing test can be built (no known file makes the query throw);
  - the zoom badge moves to 16 from the right: the bar's 3 + 9, then 4.

## Steps (requirement and failing test first where behaviour changes; gate before each commit)

1. Test-only code into the tests, three dead members out (ADR 0076). Commit.
2. Gray + alpha (R-011, ADR 0077): tests with a PNG and a TIFF written by bytes
   (`TempImages.WriteBytes`, a PNG builder with zlib and CRC, a TIFF builder), red today.
3. `Ctrl+0`/`Ctrl+1` (R-063, ADR 0078): helper test, red today.
4. Memory ellipsis (R-054, ADR 0079): at a width where the memory has part of its room, the
   memory's layout clip is null and its desired width is below its text's full width; red today.
5. Written twice (the five above): Core tests for the pass function, `ZoomPercent`,
   `DimensionsOf`, the corner radius; loaders' tests stay green; `/validate` after.
6. Small inaccuracies, with tests where behaviour changes:
   - FITS string with a doubled quote keeps one quote (R-019's card rules), red first;
   - `VersionInfo` fall-back gives three parts (R-070) through a pure function, red first;
   - `App.ApplyCommandLine` clears `_startupSelection` first; red first; `LoggingTests` drops
     its by-hand reset;
   - `LogSetup.Apply` composes the first line before configuring and hooking (no test: nothing
     in `StartupLine` is known to throw; said so);
   - `LogText.Quoted` writes an inner quote as `\"`, `OneLine` turns a lone `\r` into ` | `,
     red first;
   - the badge clears the vertical bar: a `CompareViewTests` layout test, red first;
   - leftovers without behaviour: `process.Refresh()`, the two `Visibility` lines, one reused
     `RectangleGeometry`, `OnKeyUp` beside `OnKeyDown`, a XAML comment on why
     `SnapsToDevicePixels`/`UseLayoutRounding` are false (from ADR 0053/rendering.md), the
     `TooLarge`/`CreateBitmap` wrappers inlined, `AssemblyInfo.cs`'s template `ThemeInfo`
     removed (no `generic.xaml`), the stray blank line in `ThirdParty.cs`, the `//` above
     `///` in `FitsScale.cs`;
   - the unhandled-exception bullet: rejected by the measurement; `Program.cs`'s and
     `LogSetup.Close`'s comments and `logging.md` state the fact instead of the hedge.
7. Publish without the XML (ADR 0080): publish before and after into the scratchpad, list
   `*.xml`.
8. Close everything in the review list: each bullet `(Fixed <hash>)` or `(Rejected: ...)`, the
   two leftovers noted under their bullets; CHANGELOG lines (Fixed: gray+alpha, Ctrl+0/1, the
   memory ellipsis, the doubled quote, the badge, the log's quotes; Changed: no XML in a
   publish; Internal: test-only code moved, one pass sequence); plan saved to
   `docs/plans/2026-11-24-fix-the-review-cleanup-items.md`; README where a key or a text changed.

## Verification

- `scripts/verify.ps1` green after every step; `scripts/check-design.ps1 -Since main`.
- `/validate` (the five files copied into the worktree's `tests/testdata/large/`).
- The real window off the desktop on the real pair (harness built as `ImageVisualCompare.Tests`,
  with the pair set before `Show`, never activated): renders at 1180 in both languages, the badge
  clear of the bar, the memory ending in `…` where it is short; the log's first line, `load done`,
  `exit 0`.
- Then the two subagent reviews (branch, then the fix commit), and the merge proposal.
- Left to the owner: the wiki manual (keys, the smallest width), a version bump.

## As built (2026-11-24)

- Commits: test-only code 009d207c, gray + alpha 7ddb78a5, `Ctrl+0`/`Ctrl+1` 4e27c73e, the
  memory's ellipsis e8f33795, what was written twice c3b2a012, the small inaccuracies ed44c6dd,
  the publish e2e6f422; ADRs 0076 to 0080 as planned.
- The shared pass sequence is `DecodePasses.Run` in Core. `TooLarge` and `CreateBitmap` were
  inlined with it (step 5), not in step 6. The handle's corner radius is
  `DividerModel.HandleCornerRadius`, not a member of `DividerLayout` as planned.
- The zoom's percentage got a test named for R-053, which moved from `accepted` to
  `implemented`; the handle's radius one for R-032.
- The doubled quote: one keyword was affected after all. `XTENSION= 'IMAGE'' '` was taken for
  an image extension; the rule went into R-014, which holds the card rules, not R-019.
- `LoggingTests` keeps its takes of the startup pair in `finally`: they cover a test that fails
  between its call and its own take.
- `AssemblyInfo.cs` held only the template's `ThemeInfo`, so the file is deleted.
- `/validate`: six of six pass (memory MB, tolerance 60): V-001 178.1 / -0.8 after release,
  V-002 170.6 / -2.1, V-003 199.3 / 0.9, V-004 177.5 / 0.2, V-005 232.6 / 25.6,
  V-006 195.6 / 2.1.
- The real window off the desktop at 1180 (asked 960): the FITS pair in Romanian and the
  same-size PNG and TIFF pair in English load, the buttons are whole, the badge ends at 1148
  where the bar begins at 1152, the handle's radius is 13, the Romanian memory reads
  `memorie …`, and the log ends `exit 0`. A first run on the padded pair (V-002's) asked the
  padding question, a `MessageDialog`, which stood for 60 s, likely on the owner's screen,
  until the harness closed the window; the run was repeated on a pair of one size.
- Once, the full suite failed the five tests that press `M` and `F1`, and passed twice right
  after: they read the real `Keyboard.Modifiers`, so a key held on the keyboard at that moment
  fails them (suspected, not proved).
- The branch review found that the PNG's colour type was read after WIC had the file's handle,
  moving the handle's pointer (measured: 65 536); not seen to break a decode (a 1 MB RGBA PNG
  decoded right), it is read before WIC now, 92c9e75f, which also tests the handle drawn instead
  of a constant and corrects ADR 0076, the CHANGELOG, R-015 and a comment. The review of that
  commit found it correct and asked for wording only, applied after it.
