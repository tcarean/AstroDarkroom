# 0044. RemoveCards returns nothing, and a card is padded where it enters the header, not at the write

Date: 2026-11-24
Status: accepted 2026-11-24

## Context

The Cleanup section of the review of 2026-11-16 (ADR 0017) found that `FitsHeader.RemoveCards`
walked the header twice and that only tests read the cards it returned. The double walk had gone
with 2ed7ac1b (CR-005, ADR 0022), which rewrote it as one walk taking each card with its
`CONTINUE` cards; the list it returned was still built for every call and read by three tests of
R-016 alone: the run drops the destination's old plate-solve cards and its `CHECKSUM` through it
and ignores the list, having logged the same cards through `CardsOf` before anything changed, in
a dry run too (R-042).

## Decision

`RemoveCards` returns nothing, and its three tests read the header after the removal: the
owner's choice of 2026-11-24, the recommended option.

## Alternatives rejected

- **The list kept and the entry closed as rejected**: it let the tests see what went, but the
  header itself shows the same facts after the removal, and a return no caller reads says the
  run needs it.

## Consequences

The three R016 tests of `FitsHeaderTests` were rewritten for the signature, not to pass: they
assert the same facts through `Contains`, `CardsOf`, `Keywords` and `GetCard` (which cards went,
the others and their order and bytes, the `CONTINUE` cards gone with theirs), and the one that
named the return in its name was renamed for what it checks. Shown on 2026-11-24 with two
mutations, each run against the core suite and taken out: `RemoveCards` taking the first card
without its `CONTINUE` cards is red in `R016_RemoveCards_TakesEachCardWithItsContinueCards` alone;
taking only a keyword's first card is red in both rewritten tests that hold one twice and in
`R016_Run_AKeywordHeldTwice_DropsBothCards_AndNamesItOnceInTheSingular`.
