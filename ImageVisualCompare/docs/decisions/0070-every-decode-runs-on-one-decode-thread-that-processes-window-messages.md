# 0070. Every decode runs on one decode thread that processes window messages

Date: 2026-11-23
Status: accepted 2026-11-23

## Context

`FitsImageLoader.LoadAsync` and `WicImageLoader.LoadAsync` decoded on the thread pool
(`Task.Run`). The FITS reader, and the WIC loader for float samples, write their rows into a
`WriteableBitmap`. The review of 2026-11-13 listed CR-025 (`docs/review/2026-11-13-code-review.md`):
`WritePixels` on a pool thread may make WPF give that thread a hidden top-level window, on a
thread that never processes messages. It rested on a reviewer's memory of WPF's source.

Measured on 2026-11-23 with the real loaders, on files written as the tests write them:

- After a FITS or a float TIFF decode the pool thread that ran it held a hidden top-level window
  of class `HwndWrapper[...;.NET TP Worker;...]`; a 16-bit PNG decode, whose path has no
  `WriteableBitmap`, left none. A `WM_NULL` sent to that window was not answered for 18.6 s,
  until the pool ended its idle thread, about 20 s after its last work, and the window went with
  it; a thread the pool keeps busy keeps it longer. 100 loads in a row left 2 such windows on
  each of the 2 threads that decoded, not more.
- A message sent with `SendMessage` returns only once the window's thread has processed it, so
  a program that sends one to every top-level window, as a changed system setting is announced
  (`WM_SETTINGCHANGE`), waits for that thread for as long as it lives without processing
  messages. No such broadcast was sent in the measurement; the `WM_NULL` stands for it.
- On one single-threaded-apartment thread running a WPF `Dispatcher` the same window, and an
  `IME` window, answered in 0 to 4 ms; a failing decode came back through the task as its own
  exception. Warm decode times, alternating the pool and that thread, 5 each: a FITS of
  5938 × 3888 × 3 (132 MiB) 346-350 ms on the pool against 335-392 ms; a float TIFF of 264 MiB
  527-547 ms against 543-556 ms.

The owner chose on 2026-11-23, of three: one decode thread that processes messages; no
`WriteableBitmap`, the rows written into a buffer and the bitmap made once at the end; a note
only.

## Decision

- `DecodeThread` owns one background thread in a single-threaded apartment, named `decode`,
  started at the first decode and kept for the run, running a WPF dispatcher loop: it processes
  window messages whenever it is not decoding (R-082).
- `FitsImageLoader.LoadAsync` and `WicImageLoader.LoadAsync`, every decode of either loader,
  run their `Load` on it through `DecodeThread.RunAsync`, one at a time in the order asked. The
  probes stay on the thread pool: a probe makes no bitmap.
- The thread is started without the caller's execution context; each decode runs in the context
  of the load that asked for it, as a `Task.Run` did, so its log lines stay with that load.
- A decode's exception comes back as `Task.Run` gave it back, a cancellation with the load's
  token: `RunAsync` keeps the work's exception and throws it again, since WPF turns an
  `OperationCanceledException` of the work into a new `TaskCanceledException` with no token
  (measured on 2026-11-23, after the branch's review).

## Alternatives rejected

- **No `WriteableBitmap`.** The rows would go into a buffer and the bitmap be made once at the
  end, as the PNG path makes its own, and no window would be made at all. But the image would be
  held twice while it is copied, 88 MiB more at 5938 × 3888, and the memory figures of
  `docs/validation.json` could move.
- **A note only.** The window would stay for about 20 s after each FITS or float TIFF decode,
  and longer on a pool thread kept busy, unanswered.

## Consequences

- While a decode runs, the decode thread processes no messages, as a busy window's thread does
  not: a program sending a message to every window waits that decode out, a second or two, not
  the 20 s of a pool thread that idles.
- The window and the dispatcher live for the run: two hidden windows and one thread, whatever
  the number of decodes.
- Decodes cannot overlap even if a caller asked for two at once; ADR 0015 kept them apart by
  the pair loader's order, and now the thread does too.
- Guards: `DecodeThreadTests.R082_*`, a FITS and a float TIFF decoded through `LoadAsync`, after
  which the decode thread holds windows and each answers a sent `WM_NULL` within 2 s, a failed
  decode that comes back through the task, and a decode cancelled while it runs or before it
  starts, which comes back with the load's token.

Source: docs/review/2026-11-13-code-review.md (CR-025);
src/ImageVisualCompare.Wpf/Imaging/DecodeThread.cs;
src/ImageVisualCompare.Wpf/Imaging/FitsImageLoader.cs;
src/ImageVisualCompare.Wpf/Imaging/WicImageLoader.cs.
