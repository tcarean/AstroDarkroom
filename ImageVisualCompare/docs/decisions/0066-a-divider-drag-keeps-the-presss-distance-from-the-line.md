# 0066. A divider drag keeps the press's distance from the line, to the end of the drag

Date: 2026-11-21
Status: accepted 2026-11-21

## Context

A press starts a drag of the divider when it lands within 8 DIPs of the line, or on the handle,
26 DIPs wide, so up to 13 DIPs from it (R-032). Each move of the drag then put the line under the
pointer (`DividerModel.MoveTo`). The review of 2026-11-13 listed it as CR-020
(`docs/review/2026-11-13-code-review.md`): with the line at x = 1000 on a surface 2000 DIPs
wide, a press at (1012, 500), on the handle, and a move of 1 DIP to the right put the line at
1013, a jump of 13 where 1001 is meant. The direction was to keep the distance at the press and
take it off in each move, in `DividerModel` (ADR 0009).

Kept to the end, the distance has one consequence: on a maximised window the surface reaches
the screen's edge, the pointer stops on the screen's last pixel, and the line stops that far,
up to 13 DIPs, short of the surface's edge. The owner chose on 2026-11-21, of three (the
distance kept; the distance shrunk in proportion on the way, so that the line reaches the edge
with the pointer; the jump kept).

## Decision

`DividerModel.BeginDrag` keeps the distance between the press and the line, right of it
positive, and `DragTo` moves the line to the pointer less that distance, clamped at the two edges
as `MoveTo` clamps; `CompareView` calls the first on the press and the second on each move. The
distance is kept for the whole drag.

## Alternatives rejected

- **The distance shrunk in proportion on the way.** The line would reach the edge with the
  pointer, but it would move faster or slower than the pointer: about 1 % in the middle of a
  surface 2000 DIPs wide, and near an edge, grabbed on that side, at less than half the
  pointer's speed, the handle sliding out from under it.
- **The jump kept.** A line placed on a star moved by up to 13 DIPs as the drag started, in a
  tool built to place it by the pixel.

## Consequences

- The line moves as the pointer does, from the first move on, as anything dragged in Windows.
- On a maximised window a line grabbed on the side of the edge it is dragged to stops up to
  13 DIPs short of that edge; `→` and `Shift+→` (R-031) take it the rest of the way, and so
  does a press on its other side. A window that is not maximised lets the pointer pass the
  surface's edge, since the drag holds the mouse, and the line reaches the edge.
- Guards: `DividerModelTests.R032_ADrag_MovesTheLineByThePointersTravel_NotOntoThePointer` and
  `R032_ADragKeepsItsDistance_UpToTheEdge`.

Source: docs/review/2026-11-13-code-review.md (CR-020); src/ImageVisualCompare.Core/DividerModel.cs;
src/ImageVisualCompare.Wpf/Controls/CompareView.xaml.cs.
