# 0040. Every project targets .NET 10 LTS, with the SDK pinned to 10.0.4xx

Date: 2026-12-21
Status: accepted 2026-12-21

## Context

The kit targeted .NET 9, the tools of the `photo` repository .NET 8, and every `global.json` pinned
SDK 9.0.318. Both releases left support on 2026-11-10. On 2026-10-24 the owner had chosen .NET 8
for the Astro Darkroom suite and declined .NET 10 "for now" (DarksCheck's ADR 0018, LightsCheck's
0017, ImageVisualCompare's 0037, AstroDarkroom's 0002, WCS_Copy's 0001). On 2026-12-21 the owner
asked to move every application to .NET 10.

Measured that day on a copy of `main` (da32b8d9) with only the target and the SDK pin changed, SDK
10.0.405 and runtime 10.0.16:

- the nine solutions build with warnings as errors, no source line changed, and the format check
  is clean in the eight projects that have it;
- no package resolves to another version; `NLog.Targets.AtomicFile` 6.2.2 brings builds of its own
  for .NET 10, which the programs now ship;
- every test passes but the ones that pin the framework, and one in LightsCheck (R-104) that fails
  on .NET 8 too;
- the validation cases on the real data pass, none skipped: DarksCheck 11, LightsCheck 14,
  FlatCheck 54, AstroPhotoAnalyzer 29, ImageVisualCompare 6;
- the suite publishes with no collision: 369 files, 150.4 MB, the zip 62.7 MB;
- Stryker.NET 4.16.0 runs on the kit's core: 26 mutants, score 88.5 %, as on SDK 9.

## Decision

- Every .NET project of the repository, the kit included, targets `net10.0`, and `net10.0-windows`
  where it uses WPF.
- `global.json` pins SDK 10.0.405 with `latestPatch`, in every project, FocalLenghChecker included,
  which had no pin and was built by the newest SDK installed.
- The projects of the Astro Darkroom suite move to another .NET together, in one merge, since the
  suite ships one runtime.

## Alternatives rejected

- **Staying on .NET 8.** No security fixes any more, and the suite carries the runtime with it.
- **.NET 11.** A standard-term release whose support ends on the same day as that of .NET 10,
  2028-11-14; it would add changes to check and win no time.
- **One merge per tool.** AstroDarkroom's `SuiteTests` wants one .NET in every component, so its
  gate would be red from the first merge to the last.
- **Using the new APIs on the way** (`System.Threading.Lock`, C# 14). The move changes no
  behaviour on purpose; new code may use them.

## Consequences

Whoever builds from a checkout needs SDK 10.0.405 or a later 10.0.4xx. Two changes of the runtime
reach numeric code without a compiler message: since .NET 9 a conversion of a floating point value
to an integer saturates and gives 0 for NaN, where x64 gave the smallest integer before; the
validation cases are what says no figure rests on it. A console closed by its window's button now
ends at once, without `ProcessExit`; no program here has code on that event. Guarded by
`TargetFramework_IsNet10_...` in the `RepoInvariantTests` of DarksCheck, LightsCheck,
ImageVisualCompare, WCS_Copy and AstroDarkroom, and for the whole suite by AstroDarkroom's
`SuiteTests`. .NET 10 leaves support on 2028-11-14: the next move is due before that.
