# Commit lines up to 140 characters, in the kit and every project made from it

## Context

The owner asked, in chat on 2026-12-14, to raise the commit message limit from 100 to 140
characters, in the kit and in every project that follows it. The limit is enforced by one
`commit-msg` hook at the root of the `photo` repository (`.githooks/`, installed from the kit's
`scripts/hooks/commit-msg`), so it already applies to every folder; the texts that state it are
in the kit's synced rules and skill, in the kit's docs and ADRs, in one FlatCheck ADR and in
DitherCalculator's own `CLAUDE.md`. Measured on `git log --since=2026-09-28` of the whole
repository: 1823 subjects, none over 100, 486 (27 %) between 95 and 100, 405 between 90 and 94:
the limit is where a quarter of the messages stop. The rest of the rule (one line, English, no
body, no trailers) stays as it is.

## Branch and worktree

From the kit folder, in the kit's way (rule "Worktrees", kit ADR 0038):
`git worktree add .claude/worktrees/Raise-the-commit-limit-to-140 -b feature/Raise-the-commit-limit-to-140 main`.
All edits, builds and tests in that worktree. The plan is saved there as
`ClaudeCodeStarterKit/docs/plans/2026-12-14-raise-the-commit-limit-to-140.md`.

Until the merge, git keeps running the main checkout's `.githooks/commit-msg` (kit ADR 0016),
so this task's own commit messages stay at 100 characters or fewer.

## Steps

1. **Test first.** `tests/Starter.Tests/GitHookTests.cs`: `CommitMsg_LimitsTheLineTo100Characters`
   becomes `CommitMsg_LimitsTheLineTo140Characters`, cases `(140, true)` and `(141, false)`,
   the refusal must say "140 characters", the summary cites ADR 0039. Run it alone: red (140
   is refused by the current hook).
2. **The hook.** `scripts/hooks/commit-msg`: the header comment, `-gt 140` and the message
   "keep the line to 140 characters at most", citing ADRs 0021, 0023 and 0039. Run the kit's
   `scripts/install-hooks.ps1` from the worktree so `.githooks/commit-msg` at the repository
   root gets the same bytes. The test goes green.
3. **Kit texts.**
   - `.claude/rules/kit/process.md`, rule "Commits and merges": "at most 140 characters"
     (the kit's ADR 0039).
   - `.claude/skills/wrap-up/SKILL.md` step 7: "at most 140 characters".
   - `GHID.md` (Romanian): the two hook tables ("peste 140 de caractere", "cel mult 140 de
     caractere") and the section "Mesajul de commit": 140, with the history (72 until
     2026-09-28, 100 until 2026-12-14) and the why (ADR 0039).
   - `README.md` (Romanian): "peste 140 de caractere".
   - New `docs/decisions/0039-commit-lines-up-to-140-characters.md`:
     `Supersedes: 0023 in part (the 100-character limit)`; context with the figures above;
     decision: one line of at most 140 characters, nothing else changes; alternatives
     rejected: keep 100 (a quarter of the messages are pressed against it), no limit (a line
     would grow into a paragraph; `git log --oneline` stays readable at 140); consequences:
     the hook guards it for every committer, `GitHookTests` checks 140/141.
   - `docs/decisions/0023-...md` Status: `accepted 2026-09-28; the 100-character limit superseded by 0039`.
     ADR 0021's note "(100 characters)" is history and stays.
   - `CHANGELOG.md` `[Unreleased]` / Changed: a commit message may be one line of up to 140
     characters (was 100), ADR 0039.
   - Old plans and old CHANGELOG lines that say 100 are history: unchanged.
4. **Every project.** `scripts/sync.ps1` from the kit worktree copies the two synced files
   (`process.md`, `wrap-up/SKILL.md`) to AstroDarkroom, AstroPhotoAnalyzer, DarksCheck,
   FlatCheck, ImageVisualCompare, LightsCheck and WCS_Copy. Besides the sync:
   - FlatCheck `docs/decisions/0053-...md` Status gains
     `; the 100-character limit superseded by the kit's ADR 0039` (header bookkeeping, kit ADR 0024,
     as the ADR 0038 task did for 0050 and 0052).
   - DitherCalculator `CLAUDE.md` (no kit, rules applied by hand): the two sentences that say
     100 become 140.
   - No project CHANGELOG line (the kit's line records the process change, as for ADR 0038).
5. **Gates and commits.** Kit `scripts/verify.ps1` green (sync check, decisions check, all
   tests). Then one commit for the kit and one per project, each through the commit gate,
   which runs that project's `verify.ps1`; they run in the background (about 45 minutes for
   all eight, measured at the ADR 0038 squash). DitherCalculator has no gate; its commit is
   the one-file `CLAUDE.md` change. Messages, each at most 100 characters:
   - kit: `Allow commit lines up to 140 characters, so a full reason fits on the line (ADR 0039)`
   - each project: `Sync the kit's 140-character commit line rule (kit ADR 0039)`
6. **Read the diff** of the whole branch against `main`, summarise it in plain words, update
   the memory note on the commit policy (140 once merged), and stop: the first code review is
   next (global rule "Stop before the first code review").

## Verification

- `dotnet test Starter.sln --filter "FullyQualifiedName~CommitMsg"` red before step 2, green after.
- `cmp ClaudeCodeStarterKit/scripts/hooks/commit-msg .githooks/commit-msg` in the worktree: identical.
- `scripts/sync.ps1 -Check` in every project (step 0 of each gate) green; `check-decisions`
  green in the kit and in FlatCheck.
- `git grep -n -E '100 (characters|de caractere)'` on the branch: only history left (old plans,
  CHANGELOG entries of past versions, ADR 0021's and 0023's own text).
- After the owner merges: a message of 101-140 characters is accepted in the main checkout.
