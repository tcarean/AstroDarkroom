# 0132. The window declares per-monitor DPI awareness, v2, in its manifest

Date: 2026-11-26
Status: accepted 2026-11-26

## Context

The window's csproj held `<ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>` and no
manifest. That property is read by the Windows Forms start-up code only; a WPF application takes
its DPI awareness from the manifest in its executable (CR-035 of the code review of 2026-11-13).
Measured on 2026-11-26:

- the built `AstroPhotoAnalyzer.Wpf.exe` and `AstroPhotoAnalyzer.Wpf.dll` carried only the
  compiler's default manifest (`requestedExecutionLevel level="asInvoker"`, no DPI line);
- a probe project with the same csproj lines, which makes a window's handle and never shows it,
  reported process awareness 1 (system) and a window context that is not per-monitor v2; the same
  probe built with a manifest that declares it reported 2 (per monitor) and per-monitor v2.

A system-aware window is drawn for the main screen's scaling. On a second screen scaled
differently Windows stretches it as a picture: the text is soft, and a view at the image's own
size is no longer one image pixel for one screen pixel. The owner's three screens are all at
100 % (96 dpi each, read the same day), where nothing differs. ImageVisualCompare met the same
defect and declared per-monitor awareness in a manifest (its ADR 0034); on 2026-11-26 the owner
chose the same here over removing the line and writing the limit down.

## Decision

- `AstroPhotoAnalyzer.Wpf/app.manifest` declares `dpiAware` `true/pm` and `dpiAwareness`
  `PerMonitorV2, PerMonitor`, beside what the compiler's default manifest said (`asInvoker`);
  the csproj names it in `ApplicationManifest`, and the build embeds it in the assembly and, from
  there, in the executable Windows starts. The `ApplicationHighDpiMode` line is removed: it did
  nothing.
- The two views that hand a view-model an area in screen pixels, `CropView` and `CurvesView`,
  send it again when the DPI of their screen changes (`OnDpiChanged`), not only when their size
  changes: a window moved to a screen with another scaling keeps its size in device-independent
  units, so no size change would say that the same area now holds more, or fewer, pixels.
- Nothing else changes. `ScreenArea.WorkAreaOf` divides the screen's work area by the window's
  own DPI, and `AboutWindow.FitInto` compares it with the window's own top and height; under
  per-monitor awareness the window's DPI is its screen's, so both stay in one unit.

## Alternatives

- **Remove the line and write the limit into `known-limitations.md`.** Honest and free, but a
  manifest fixes what the note would only warn about, WPF supports it without code, and the
  suite already decided so for ImageVisualCompare.
- **Per-monitor awareness set in code at start-up** (`SetProcessDpiAwarenessContext`). It must
  run before any window exists and Windows documents the manifest as the way; a manifest cannot
  be reached too late.

## Consequences

- Measured after, on the rebuilt window: `AstroPhotoAnalyzer.Wpf.exe` and
  `AstroPhotoAnalyzer.Wpf.dll` both carry `<dpiAware>true/pm</dpiAware>` and
  `<dpiAwareness>PerMonitorV2, PerMonitor</dpiAwareness>` beside `asInvoker`. The process's
  awareness is the probe's figure above; the window itself was not started for it.
- On the owner's screens, all at 100 %, the window looks as before.
- Not run: a move between two screens scaled differently, since no such pair exists here. Until
  the owner sets one screen to another scaling it rests on WPF's documented behaviour (a window
  rescales itself and raises `DpiChanged`), as ImageVisualCompare's ADR 0034 did before its own
  check.
- CR-057 stays open: at 125 % or 150 % the galleries enlarge an image they promise at its own
  size, on any screen; this decision does not touch how a bitmap is drawn.
- The same csproj line without a manifest is in FlatCheck, DarksCheck, LightsCheck and
  AstroDarkroom; each is its own project's to decide.
- Guards: `AppManifestTests.R190_TheWindowDeclaresPerMonitorDpiAwareness` reads the manifest
  from the built assembly and executable; `R190_AScreenWithAnotherScalingGivesTheAreaInItsOwnPixels`
  hands each view a DPI change and reads what its view-model did with the larger area: the
  crop's finer copy, the gallery computed again.
