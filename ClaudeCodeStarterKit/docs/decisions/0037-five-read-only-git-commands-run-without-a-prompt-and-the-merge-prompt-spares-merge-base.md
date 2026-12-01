# 0037. Five read-only git commands run without a prompt, and the merge prompt spares merge-base

Date: 2026-12-01
Status: accepted 2026-12-01

## Context

On 2026-11-30, in the DesktopPortfolioManager project (its ADR 0065, outside the `photo`
repository), the owner asked why so many of the assistant's commands, its subagents' included,
waited for a manual approval. `permissions.defaultMode` stays unset (ADR 0028), so a command
outside `allow` prompts, and the kit's `allow` held only six git commands: status, diff, log,
branch, add and commit. The Claude Code permissions page (code.claude.com/docs/en/permissions,
read 2026-11-30) gives the rest. Every part of a command joined by `&&`, `;` or `|` must be
allowed on its own. Rules are evaluated deny, then ask, then allow, and the first match wins.
`Bash(ls*)` matches `lsof`, while `Bash(ls *)` does not and still matches a bare `ls`. The
commands that prompted there included `git ls-tree` and `git merge-base`, which `allow` lacked;
`git merge-base` would have prompted even if allowed, because the `ask` entry `git merge*`
matches it. On 2026-12-01 the owner asked for the same change in the kit, so that every project
made from it gets it.

## Decision

- `allow` gets five git commands that only read, for Bash and for PowerShell: `git ls-tree`,
  `git merge-base`, `git show`, `git rev-parse` and `git worktree list`. Each is written with a
  space before its star, so it matches its own command, bare or with arguments, and no longer
  subcommand.
- The merge entry of `ask` becomes `git merge *`, for Bash and for PowerShell. It still catches
  `git merge` bare and with any argument. It no longer catches `git merge-base`,
  `git mergetool`, `git merge-file` or `git merge-tree`. Of these, only `git merge-base` is
  allowed; the others still prompt because no `allow` entry covers them. The other `ask` and
  `deny` entries keep their form: no other git command name starts with push, rebase or tag.

## Alternatives rejected

- **Allow `git -C *`.** A `git -C <path> push` starts with neither `git push` nor `git merge`, so
  no `ask` entry would catch it, and pushes, merges and rebases would run without a prompt.
- **Allow all of git (`git *`).** It would also allow checkout, reset, clean and the `-C`
  bypass above.
- **Add `git merge-base` to `allow` and keep `git merge*`.** `ask` is evaluated first, so
  merge-base would still prompt.
- **Set `permissions.defaultMode`.** It is a process key that stays unset (ADR 0028). The
  permission mode of a session is the owner's choice in the app.
- **Leave the old entries without a space before the star, as the six older git entries are.**
  The new entries would then also match longer command names, as `git merge*` matched
  `git merge-base`; the older six are left as they are, since this task changes no entry it
  does not name.

## Consequences

Reading the history and the trees of branches no longer prompts. Every merge, push, rebase,
tag and forced branch delete still does. The entries are process keys (ADR 0028): `sync.ps1`
copies them to every project, one commit each, and step 0 of `verify.ps1` is red in a project
until it has them. A `cd` into another folder followed by `git` in one call still prompts
whatever the lists say, since git there can run that folder's hooks. No test covers
`.claude/settings.json`; the matching rules above come from the documentation, not from a
measurement. The next session in the default mode shows whether these five commands still
prompt.
