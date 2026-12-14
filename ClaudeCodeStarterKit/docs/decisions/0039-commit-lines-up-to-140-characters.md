# 0039. Commit lines up to 140 characters

Date: 2026-12-14
Status: accepted 2026-12-14
Supersedes: 0023 in part (the 100-character limit)

## Context

Since 2026-09-28 the `commit-msg` hook at the root of `photo` refuses a message line of more
than 100 characters (ADR 0023, which raised it from 72). Measured on the 1823 subjects of
`git log --since=2026-09-28` of the whole repository, on 2026-12-14: none over 100, 486 (27 %)
from 95 to 100, 405 from 90 to 94. A quarter of the messages end at the limit. On 2026-12-14
the owner asked, in chat, for 140 characters, in the kit and in every project that follows it.

## Decision

- The `commit-msg` hook accepts one line of at most 140 characters (was 100). The rest of the
  rule stays: one line, English, saying why, no body, no trailers.
- The limit is one for the whole repository, because the hook is one (`.githooks/`, installed
  from the kit); of the projects without the kit, DitherCalculator names the number in its own
  `CLAUDE.md`, and says 140 too.

## Alternatives rejected

- **Keep 100.** A quarter of the messages are pressed against it; the owner asked for room.
- **No length limit.** The one line would grow into a paragraph that `git log --oneline` wraps
  over several terminal lines; the owner named a number.

## Consequences

`GitHookTests` checks that 140 characters pass and 141 are refused. The new limit takes effect
in `photo` when the refreshed `.githooks/commit-msg` is merged into `main`: git runs the main
checkout's copy (ADR 0016), so the commits of the task that brought it still keep to 100.
