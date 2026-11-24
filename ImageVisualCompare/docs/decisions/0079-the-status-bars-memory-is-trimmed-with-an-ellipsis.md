# 0079. The status bar's memory is trimmed with an ellipsis

Date: 2026-11-24
Status: accepted 2026-11-24
Supersedes: 0060 in part (the memory cut at the edge rather than trimmed)

## Context

On a window too narrow for the whole status bar its items give up their room in an order: the
hint, then the memory (R-052), then the pair line (R-054, ADR 0060). The hint and the pair line
trim themselves with an ellipsis; the memory, `StatusMemory`, had no trimming, so a window that
left it part of its width laid it out whole and clipped it at the edge, mid-word. ADR 0060
counted that cut among its consequences. The review of the task that set the window's smallest
width (ADR 0072) saw it at that width in Romanian on 2026-11-24, and the owner chose, of two, to
trim it as the hint is.

## Decision

`StatusMemory` has `TextTrimming="CharacterEllipsis"`: in the room the bar leaves it, it ends in
`…` where the room ends. Its place in the order does not change.

## Alternatives rejected

- **Leaving it cut.** The hint and the pair line say "there is more" with their ellipsis; a word
  cut in half says nothing and reads as a defect.

## Consequences

- No item of the status bar is cut mid-word any more while it has room at all; the read-outs keep
  their fixed boxes (ADR 0060).
- Guard: `MainWindowTests.R054_WhenTheMemoryHasPartOfItsRoom_ItIsTrimmed_NotCut` lays the window
  out, never shown, at the width that leaves the memory half its text: narrower than its text and
  not clipped.

Source: src/ImageVisualCompare.Wpf/MainWindow.xaml; tests/ImageVisualCompare.Tests/MainWindowTests.cs.
