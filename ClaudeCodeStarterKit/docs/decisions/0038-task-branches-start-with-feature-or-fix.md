# 0038. Task branches start with feature/ or fix/

Date: 2026-12-11
Status: accepted 2026-12-11
Supersedes: 0013 in part (the claude/ prefix); 0019 in part (the claude/ prefix in the worktree command); 0021 in part (the branches the assistant commits on); 0026 in part (the branches the git hook refuses)

## Context

Since 2026-09-25 every branch the assistant makes starts with `claude/` (ADR 0013), at the
owner's wish. The prefix said who made the branch, and the commit gate (ADR 0021) and the git
hook of the main checkout (ADR 0026) test for it. ADR 0013 rejected `feature/` and `fix/` as one
more choice per branch, for no reader. On 2026-12-11 the owner asked, in chat, that branches
start from now on with `feature/` or `fix/`, depending on whether the task is a feature or a bug
fix, in every project of the repository. So the category now has a reader, the owner, and that
reason no longer holds.

## Decision

- A task branch is named `fix/` plus its task when the task repairs something wrong: a bug, a
  code-review finding, a wrong text. Any other task, a process, documentation or measurement one
  included, is `feature/` plus its task. The task is written as in ADR 0013.
- Its worktree folder is the branch name without the prefix:
  `git worktree add .claude/worktrees/<Task-name> -b feature/<Task-name> main`, or
  `-b fix/<Task-name>`.
- `claude-commit-gate.ps1` lets the assistant commit only on a `feature/` or `fix/` branch, in
  lower case; `claude/` is refused like any other.
- The git `pre-commit` hook refuses a session's commit in the main checkout on a `feature/`,
  `fix/` or `claude/` branch.
- The projects without the kit (CodeMetrics, DitherCalculator, FocalLenghChecker, SirilCleanup)
  have no commit gate; each one's own `CLAUDE.md` states the rule.

## Alternatives rejected

- **Both prefixes** (`claude/feature/...`). Keeps the mark of who made the branch, but the owner
  asked for the name to start with the category.
- **More categories** (`docs/`, `refactor/`, `chore/`). The owner named two.
- **Let the commit gate accept `claude/` too, for a while.** Old names would keep being made
  with nothing to say so; the refusal names the two prefixes, and a rename (`git branch -m`)
  costs one command.
- **Drop `claude/` from the git hook as well.** A branch with the old prefix still exists, and
  the projects without the kit have no commit gate, so there the git hook is the only guard
  against committing to one in the main checkout.

## Consequences

The name no longer says that the assistant made the branch, so the commit gate cannot tell its
branch from a `feature/` branch the owner made by hand: "only on the branch it created for its
task" (the rule "Commits and merges") now rests on the assistant alone for such a branch.
Branches merged under `claude/` stay in the history as they are, and the records that name them
are not rewritten. A `claude/` branch still open is renamed when its work goes on. `HookTests`
guards the commit gate: `feature/` and `fix/` run the project's gate, while `main`, `master`,
`claude/...`, another prefix and a detached HEAD are refused. `GitHookTests` guards the git hook
for the three prefixes. In `photo` the git hook takes effect when the refreshed `.githooks/` is
merged into `main`.
