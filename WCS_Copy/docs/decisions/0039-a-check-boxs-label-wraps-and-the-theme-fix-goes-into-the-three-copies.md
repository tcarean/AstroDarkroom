# 0039. A check box's label wraps, and the theme's fix goes into its three copies

Date: 2026-11-23
Status: accepted 2026-11-23

## Context

The window's check boxes and the About window's links are drawn by `Theme/Dark.xaml`, whose
check box template and link style are LightsCheck's (ADR 0007). The review of 2026-11-16 listed
two defects in them, CP-1 and CP-2:

- **CP-1.** The check box template's comment says a long label breaks onto two lines: the label
  sits in the "*" column of a grid, so it knows its width. But a label given as a plain string,
  as this window gives both of its own, becomes a text block WPF makes without wrapping, and a
  label longer than its column would be cut. Seen on 2026-11-23: a check box of the theme, 200 px
  wide, with the force option's English label laid its text out on one line (`NoWrap`). Today
  both labels fit on one line at the window's minimum width, in both languages.
- **CP-2.** The link's hover trigger sets `Foreground` to the accent colour the style has already
  set; it does nothing.

On 2026-11-23 LightsCheck's `Theme/Dark.xaml` held both as they are here; DarksCheck's copy (from
LightsCheck) held both too. Neither LightsCheck nor DarksCheck shows a check box anywhere; all
three show the link in their About window. FlatCheck, LightsCheck's own source for the rest of its
theme, has neither style, so LightsCheck is the source of these two.

The theme's implicit text style (the colour, the font, `TextFormattingMode` `Display`) reaches the
text block of a check box's label today, the theme being merged into the application's
resources. A nearer implicit style replaces a farther one rather than adding to it.

## Decision

1. **The label wraps.** The template's `ContentPresenter` holds in its resources an implicit
   `TextBlock` style based on the theme's text style, `BasedOn="{StaticResource {x:Type
   TextBlock}}"`, that adds `TextWrapping` `Wrap`; the comment says so. The tooltip already uses
   the same pattern.
2. **The link's hover sets the underline alone**; the no-op setter goes.
3. **Into the three copies, the source first.** The owner chose on 2026-11-23 that LightsCheck,
   the source, DarksCheck and CopyWcs take the same lines, each with its own gate, so the copies
   stay copies (ADR 0007). Each project's commit is its own; the CopyWcs test is the one that
   shows the defect, CopyWcs being the one window with a check box.

The owner chose the label that wraps (the recommended option) over a corrected comment.

## Alternatives rejected

- **Correct the comment alone, a long label cut.** A label the window or a translation lengthens
  later, or a larger system font, would be cut with nothing to show it.
- **A `TextBlock` with `TextWrapping` written in each check box's content in XAML.** Every check
  box would have to remember it, and the theme's comment would stay false.
- **The fix in CopyWcs alone.** The owner's choice above; CopyWcs is the one user of the check
  box, but a copy that differs from its source no longer takes the source's fixes as they are.

## Consequences

Nothing changes on screen today: every screen the window tests draw is the same, pixel for pixel,
before and after (compared on 2026-11-23; the only pixels that differed were the tests' random
temporary folder names in the paths). `R030_ALongCheckBoxLabelBreaksOntoASecondLine` draws a
check box of the theme narrower than its label, and the window at its minimum width in both
languages, where the two labels stay on one line. The radio buttons, this project's, keep their
template: they stand side by side in a horizontal panel, where a label has no width to wrap at.
