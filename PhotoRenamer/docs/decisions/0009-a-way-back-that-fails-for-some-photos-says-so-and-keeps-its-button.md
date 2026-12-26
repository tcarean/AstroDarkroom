# 0009. A way back that fails for some photos says so and keeps its button

Date: 2026-12-26
Status: accepted 2026-12-26

## Context

R-010 as accepted puts the old names back "under the rules of R-008" and then shows the list again. It
does not say what the window shows when a photo cannot get its old name back, because another program
holds it open or a new file has taken the name. In the list of R-007 such a photo has the prefix, so it
would read `Are deja prefixul` among the others, and nobody would learn that it was missed.

## Decision

When every old name is back, the list comes again, as R-010 says. When some are not, the window stays on
the view after the rename: it says how many are back and how many are not, shows those first, each with
its reason, and keeps `Pune la loc numele vechi` for another try. R-010 has the sentence.

## Alternatives rejected

- **The list, with a message box before it.** Up to 430 reasons do not fit a box, and once it is closed
  they are gone.
- **The list, with the failures only in the log.** The user would believe that every name is back.

## Consequences

Closing the program that held a photo and pressing the button again finishes the way back. The window has
one more state, drawn and tested like the others.
