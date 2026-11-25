# 0046. The outcome names no target, the --lang argument has no Given, and the determinant stays as it is

Date: 2026-11-25
Status: accepted 2026-11-25
Supersedes: 0004 in part (FlatCheck's API for LanguageArgument, its Given)

## Context

The Cleanup section of the review of 2026-11-16 (ADR 0017) found three things with more than one
reasonable answer.

`WcsMetadataKeys.Determinant` built its array of the four `CDi_j` keys on every call, and a copy
calls it four times: twice through `Mirrored`, once per header, and twice more for the log line
that writes both determinants beside the comparison (R-042). Measured on 2026-11-25 by a scratch
console on the two fixture headers, the Siril solve of 96 cards and the SyQon file of 118, three
rounds of a million calls each after 10,000 to warm up: 16.1 to 34.8 µs a call, 43,800 or 73,624
bytes allocated, of which the array is 56; the same body with the keys in a static array allocated
56 bytes less and took 16.9 to 52.9 µs, within the rounds' spread. The bytes are the card search's:
`FitsHeader.IndexOf` cuts the keyword of every card it walks as a new string, and one determinant
walks the header 18 times for the Siril source, which holds no `CDi_j` card, and 10 times for the
SyQon destination, which does. The four calls take about 0.1 ms of a copy; a forced dry run of the
two header-only fixtures took 1.557 ms over 200 runs, both reads included, and a real copy writes
the whole file: the console's whole write of the 290 MB Veil stack onto E: took 2.7 to 3.2 s (ADR
0031).

`WcsCopyOutcome.Target`, the path of the file written, was read by no application: the console
prints the notes, whose first line names the file, and the window reads the destination's facts
again after a run. Four asserts of `WcsCopyTests` and the window's R055 test read it.

`LanguageArgument.Given`, true when the command line holds a `--lang`, was read by nothing in
`src/`, only by two asserts of `LanguageTests`. The file is FlatCheck's mechanism (ADR 0004);
FlatCheck's and DarksCheck's copies hold `Given` too, read by their tests alone, and LightsCheck's
has none.

## Decision

`Determinant` stays as it is, an array per call and four calls per copy. `WcsCopyOutcome` has no
`Target`, and `LanguageArgument` no `Given`. The owner's three choices of 2026-11-25, the
recommended options.

## Alternatives rejected

- **The four keys in a static array.** It saves 56 of the 73,624 bytes a call allocates, and no
  time the measurement could tell from the rounds' spread.
- **One determinant per header, handed to the mirror check and to the log line.** It saves about
  0.05 ms of a copy (the two determinants' sum, 46.6 to 56.1 µs in the three rounds), and changes
  `Mirrored`'s signature and its tests.
- **`Target` kept for the tests.** The closing line and the file written show the same facts, and
  a member no application reads says the applications need it.
- **`Given` kept, as FlatCheck's and DarksCheck's copies have it.** No copy reads it outside its
  tests, LightsCheck's lives without it, and the copies already differ in small ways (FlatCheck's
  `BadValue` is not nullable).

## Consequences

Cleanup 5 is closed as rejected. Were the header search ever to matter, `IndexOf`'s string per
card is what to look at, not the array.

The tests that read the two members were rewritten for the signatures, not to pass, as with
`RemoveCards` (ADR 0044). For `Target`: the asserts that a refusal and a preview have none went,
since the kind, the empty notes and the untouched destination already say nothing was written;
the forced in-place copy asserts that its closing line ends in ` in <dest>.`; the new-file copy
already asserted its closing line and read the file; the window's R055 test replaces the
request's target in the notes. For `Given`: its two asserts went, and the language, `BadValue` and
the rest asserted beside them stay. Shown with mutations on 2026-11-25, each taken out: the run
ignoring `-o` was red in 22 core tests, none reading `Target`; `BadValue` as the value alone, red
in 20, `R020_Extract_SpacedAndEqualsForms_InAnyCase_NameRomanian` among them.

With `Given` went the local `given` of `Extract`, which only guarded `BadValue`, where the value of
the last `--lang` is null exactly when there was none. CopyWcs's `LanguageArgument` departs from
FlatCheck's API by that member, which its header comment says, so this ADR supersedes ADR 0004's
"FlatCheck's API" for that member alone (the kit's ADR 0024); the rest of ADR 0004 stands, the
forms `--lang <code>` and `--lang=<code>` in any letter case, the last one counting, among it.
