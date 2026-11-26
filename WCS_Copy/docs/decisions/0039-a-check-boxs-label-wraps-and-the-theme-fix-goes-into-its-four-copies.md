# 0039. A check box's label wraps, and the theme's fix goes into its four copies

Date: 2026-11-23
Status: accepted 2026-11-23

## Context

The window's check boxes and the About window's links are drawn by `Theme/Dark.xaml`, whose
check box template and link style are LightsCheck's, which took them from FlatCheck (ADR 0007).
The review of 2026-11-16 listed two defects in them, CP-1 and CP-2:

- **CP-1.** The check box template's comment says a long label breaks onto two lines: the label
  sits in the "*" column of a grid, so it knows its width. But a label given as a plain string,
  as this window gives both of its own, becomes a text block WPF makes without wrapping, and a
  label longer than its column would be cut. Seen on 2026-11-23: a check box of the theme, 200 px
  wide, with the force option's English label laid its text out on one line (`NoWrap`). Today
  both labels fit on one line at the window's minimum width, in both languages.
- **CP-2.** The link's hover trigger sets `Foreground` to the accent colour the style has already
  set; it does nothing.

On 2026-11-23 four themes held both as they are here: FlatCheck's `FlatCheck.Wpf/Theme/Dark.xaml`,
the source; LightsCheck's, copied from it (LightsCheck's `window.md`: FlatCheck's to improve
first); DarksCheck's, copied from LightsCheck; and this one. FlatCheck shows three check boxes:
two give their label as a text block that wraps, working around the defect, and the third, a
short plain-string label, stands in a horizontal panel. LightsCheck and DarksCheck show none. All
four show the link in their About window.

The theme's implicit text style (the colour, the font, `TextFormattingMode` `Display`) reaches the
text block of a check box's label today, the theme being merged into the application's
resources. A nearer implicit style replaces a farther one rather than adding to it.

## Decision

1. **The label wraps.** The template's `ContentPresenter` holds in its resources an implicit
   `TextBlock` style based on the theme's text style, `BasedOn="{StaticResource {x:Type
   TextBlock}}"`, that adds `TextWrapping` `Wrap`; the comment says so. FlatCheck's,
   LightsCheck's and DarksCheck's tooltips hold such a style already, without the `BasedOn`; this
   theme's tooltip, AstroDarkroom's, holds none.
2. **The link's hover sets the underline alone**; the no-op setter goes.
3. **Into the four copies.** The owner chose on 2026-11-23 that the copies take the same lines,
   each with its own gate, so they stay copies (ADR 0007): first LightsCheck, DarksCheck and
   CopyWcs, then, once the review of the branch found that LightsCheck's theme was itself
   FlatCheck's, FlatCheck too, the owner's answer of 2026-11-24. Each project's commit is its own;
   the CopyWcs test is the one that shows the defect.

The owner chose the label that wraps (the recommended option) over a corrected comment.

## Alternatives rejected

- **Correct the comment alone, a long label cut.** A label the window or a translation lengthens
  later, or a larger system font, would be cut with nothing to show it.
- **A `TextBlock` with `TextWrapping` written in each check box's content in XAML**, as two of
  FlatCheck's do. Every check box would have to remember it, and the theme's comment would stay
  false.
- **The fix in CopyWcs alone, or without FlatCheck.** A copy that differs from its source no longer
  takes the source's fixes as they are, and a refresh of LightsCheck's theme from FlatCheck would
  bring both defects back.

## Consequences

Nothing changes on screen today. Every screen CopyWcs's window tests draw (15, on 2026-11-23)
and every screen FlatCheck's `WindowSmokeTests` draw (38, on 2026-11-24) was compared pixel for
pixel before and after: the only pixels that differed were the tests' random temporary folder
names in the paths, which on FlatCheck's opening screen also move its centred card a pixel or two;
the rows of FlatCheck's check boxes were the same in every screen. The second review of the branch
compared all 53 screens FlatCheck's window tests draw, its check boxes' among them: the same.
LightsCheck and DarksCheck ran their gates. `R030_ALongCheckBoxLabelBreaksOntoASecondLine` draws
a check box of the theme narrower than its label, and the window at its minimum width in both
languages, where the two labels stay on one line. The radio buttons, this project's, keep their
template: they stand side by side in a horizontal panel, where a label has no width to wrap at.
FlatCheck's two check boxes that give a wrapping text block of their own keep it; their comments
say a plain string now wraps too.
