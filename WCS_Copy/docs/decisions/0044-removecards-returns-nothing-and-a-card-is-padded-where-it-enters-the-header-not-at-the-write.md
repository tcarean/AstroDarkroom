# 0044. RemoveCards returns nothing, and a card is padded where it enters the header, not at the write

Date: 2026-11-24
Status: accepted 2026-11-24

## Context

The Cleanup section of the review of 2026-11-16 (ADR 0017) found two things in `FitsHeader`.

`RemoveCards` walked the header twice, and only tests read the cards it returned. The double walk
had gone with 2ed7ac1b (CR-005, ADR 0022), which rewrote it as one walk taking each card with its
`CONTINUE` cards; the list it returned was still built for every call and read by three tests of
R-016 alone: the run drops the destination's old plate-solve cards and its `CHECKSUM` through it
and ignores the list, having logged the same cards through `CardsOf` before anything changed, in
a dry run too (R-042).

`WriteWithDataFrom` wrote each card through `Pad`, and `KeywordOf` had a branch for a card shorter
than 8 characters, though every card the header holds is 80 characters: `ReadFrom` cuts them so
from the blocks, and `SetValueCards` and `AddHistory`, the only other places a card enters, pad
or cut each one already.

## Decision

`RemoveCards` returns nothing, and its three tests read the header after the removal. The write
pads no card and `KeywordOf` has no short branch; the 80 characters are written down on the card
list, as an invariant its three entry points keep. Both the owner's choices of 2026-11-24, the
recommended options.

## Alternatives rejected

- **The list kept and the entry closed as rejected**: it let the tests see what went, but the
  header itself shows the same facts after the removal, and a return no caller reads says the
  run needs it.
- **The write's `Pad` and the short branch kept as a guard, with a comment**: a card that entered
  unpadded would be written padded, and nothing would say the entry point had broken; with the
  padding where a card enters, a test of each entry point says it.

## Consequences

The three R016 tests of `FitsHeaderTests` were rewritten for the signature, not to pass: they
assert the same facts through `Contains`, `CardsOf`, `Keywords` and `GetCard` (which cards went,
the others and their order and bytes, the `CONTINUE` cards gone with theirs), and the one that
named the return in its name was renamed for what it checks. Shown on 2026-11-24 with two
mutations, each run against the core suite and taken out: `RemoveCards` taking the first card
without its `CONTINUE` cards is red in `R016_RemoveCards_TakesEachCardWithItsContinueCards` alone;
taking only a keyword's first card is red in both rewritten tests, which hold a keyword twice,
and in `R016_Run_AKeywordHeldTwice_DropsBothCards_AndNamesItOnceInTheSingular`.

A card that entered the list shorter or longer than 80 characters would now be written so, and
every card after it would shift. Measured on 2026-11-24 with mutations against the core suite,
each taken out: `AddHistory` without its `Pad` was red in 4 tests (its own) while the write padded,
and is red in 40 without it, the written files' tests of CR-028 among them; `SetValueCards`
without its `Pad` was red in the same 2 tests before and after (`SetCard_ShortCard_PadsTo80Chars`,
`SetCard_OverlongCard_TruncatesTo80Chars`, which read the stored card), since every other test
hands it 80-character cards. `R013_WriteWithDataFrom_ACardSetShortOrLong_IsWrittenAs80Bytes`,
added then, writes a card set short and one set long and reads 80 bytes each and END after them:
red under that mutation, green with the padding.
