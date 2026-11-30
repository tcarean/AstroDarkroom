# 0032. The front page links each manual from the tool's title alone

Date: 2026-11-30
Status: accepted 2026-11-30
Supersedes: 0021 in part (the link to its manual after each tool's sentences)

## Context

ADR 0021 gave each tool's section on the front page two links to the same wiki page: the
tool's name in its title, and a line "Read the <tool> manual, with pictures" after its
sentences. ADR 0031 then put a screenshot between the sentences and that line. On 2026-11-30
the owner asked for the six lines to go, since the title already links the manual.

## Decision

- Each tool's section links its manual once, from the tool's name in its title. The line "Read
  the <tool> manual, with pictures" is gone from all six sections.
- The other links to the wiki stay: the launcher's manual under "The tools" and in "Download",
  and FlatCheck's section on Adobe's lens profiles.

## Alternatives rejected

- **Keeping the line and dropping the title's link.** The title is where a reader looks first,
  and a section headed by a link reads as a way in.

## Consequences

- A reader who looks for the manual finds it only on the tool's name. Each section now ends on
  its screenshot.
