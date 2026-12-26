# Project additions to the kit's skills

The skills under `.claude/skills/` are the kit's, byte-identical in every project (the kit's ADR 0018).
What a project needs on top of them goes here, one section per skill, and each skill reads
this file before its first step. A section says at which step of the skill its additions
apply; an empty section, or a missing one, adds nothing. Keep it to what a fresh model could
not infer from `CLAUDE.md` and `docs/`: where the tests of each kind go, what a new mode or
scenario also needs, which paths count as numeric code for `/validate`.

Values, not prose, go in `kit.json` (the solution, the folders, the publish list, the files the
`docs-auditor` may also read); this file is for steps. English, like the skills.

## /new-feature

- Step "requirement": a text the user reads is quoted in Romanian; its English wording stands beside it
  in the code, as a `T("english", "romana")` pair.
- Step "test": a rule about a photo is tested in `tests/PhotoRenamer.Tests`, on files made by
  `PhotoFiles`; what only the window does, in `tests/PhotoRenamer.Wpf.Tests`. A new view, or a new state
  of one, gets an entry in `WindowRenderTests.States`.

## /wrap-up

- After a change under `Renaming/` or `Photos/`, before the merge is proposed: try the published
  program end to end on a COPY of a real folder (rename by day, start again, put back, a text, one
  photo held open by another program), and compare the SHA-256 and the modified date of every file
  before and after: only names may differ. The window comes up on the owner's screen: run it only
  while they are away, else ask them to try it.

## /validate

- Step 1: set `PHOTORENAMER_TESTDATA_LARGE` to `E:\Photografie\Astro\code-testdata\PhotoRenamer` first;
  without it the script looks in the repository and reports every file absent. The tests need no
  variable.
- "Numeric code" here is `src/PhotoRenamer.Core/Photos/` and the version of `MetadataExtractor`.
- A photo type is claimed in `README.md` only when V-001 has a real file of it (ADR 0005).

## /release

(none)

## /mutate

(none)

## /docs-health

(none)
