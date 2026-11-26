# 0038. The window stays system DPI aware and names no DPI mode in its project file

Date: 2026-11-23
Status: accepted 2026-11-23

## Context

`src/CopyWcs.Wpf/CopyWcs.Wpf.csproj` held `<ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>`,
copied with the siblings' project files, and there is no `app.manifest`. CR-027 of the review of
2026-11-16 read that the property is for Windows Forms alone, so the window is not per-monitor
aware as the line suggests. Measured on 2026-11-23: the SDK 9.0.321 reads the property only in
`Sdks/Microsoft.NET.Sdk.WindowsDesktop/targets/System.Windows.Forms.Analyzers.props`, under
`UseWindowsForms`; the window built in Release with `--no-incremental` with the line and
without it gave the same 12 files, byte for byte (SHA-256); the built `CopyWcs.Wpf.exe`, started
and asked by `GetProcessDpiAwareness`, is system DPI aware (1). On a second screen of another
scale Windows therefore scales the window as a bitmap; the PC's three screens are all at 100 %,
so it was not seen. AstroDarkroom's owner was asked once whether the suite's windows should be
per-monitor aware and did not take it (its plan of 2026-10-30); ImageVisualCompare declares it in
a manifest (its ADR 0034).

## Decision

The line goes, and the window stays system DPI aware, as its siblings; `docs/design/window.md`
says so. Whether the suite's windows become per-monitor aware is a question for the whole suite.
The owner chose this on 2026-11-23, the recommended option.

## Alternatives rejected

- **An `app.manifest` with `PerMonitorV2`, as ImageVisualCompare.** The window would stay sharp
  on any screen; `ScreenArea`, copied from AstroDarkroom, is written for both modes, but neither
  it nor the window's fit into its screen (R-055, ADR 0029) has been seen on a screen of another
  scale, which this PC cannot show, and the siblings would differ from it.
- **Keep the line.** It tells a reader of the project file something that is not so.

## Consequences

Nothing a user or a test sees changes; the build output is the same. A later per-monitor window
starts from a manifest and a measurement on two screens of different scales. No test: the
measurement above stands for one.
