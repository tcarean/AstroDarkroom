# 0115. The words after `--lenses` are its search text

Date: 2026-11-22
Status: accepted 2026-11-22

## Context

`--lenses` lists the lenses with a vignetting profile, filtered by the text of `--lens` (R-070).
It was a flag without a value: a word after it was taken as the input file, which the list never
reads, and dropped. The refusal of `--synthetic` for a text that matches nothing recommends
`--lenses <text>`. The review of 2026-11-13 (CR-023) read the lines; measured on 2026-11-22 with
the console built from `main`, on this machine's profiles: `flatcheck --lenses tokina` printed
3807 lines, the whole list, and `flatcheck --lenses --lens tokina` printed 68.

## Decision

The owner's choice of 2026-11-22, between "the text filters the list" and "the word is refused
and the hint is corrected":

1. With `--lenses`, every token that is not an option is part of the search text; several are
   joined by a space, so `--lenses tokina 11-20` is `--lenses --lens "tokina 11-20"`.
2. `--lens <text>` keeps working with `--lenses`, and the two forms give the same list.
3. A text given both ways is refused, exit 1: `--lenses got its text twice ("tokina" and --lens
   "samyang"); give it once`.
4. With `--lenses` no token is an input file. Without it nothing changes: one input file, and a
   second word is refused.

## Alternatives rejected

- **Refuse the word and correct the hint to `--lenses --lens <text>`.** The form the tool
  already recommends, and the one a person types first, would stay an error.
- **Join the positional text and the `--lens` text.** `--lenses tokina --lens samyang` is more
  likely a line edited by half than a search for both words.
- **Take only one word and refuse a second.** `--lenses tokina 11-20` without quotes is the same
  slip one step later, and the search already matches every word of its text.

## Consequences

- A line that named a file beside `--lenses` (`flatcheck master.fit --lenses`) used to list
  everything and now searches for the file's name, which matches nothing; the list says so.
  With `--lens` on the same line (`flatcheck master.fit --lenses --lens tokina`, which listed
  the Tokinas) it is refused as a text given twice, the file's path quoted as the first.
- `R070_...` in `OptionsTests` and `GoldenOutputTests` pin the two forms, the joined words and
  the refusal. The help text's line (`flatcheck --lenses [<text>]`) changed in `help.txt` and
  `en_help.txt`.
- `SyntheticReport.NoMatch` keeps its hint: the form it names now exists.
