# 0047. Two Romanian texts reworded, the copyright fallback held to the props, and the version fallback kept

Date: 2026-11-25
Status: accepted 2026-11-25
Supersedes: 0003 in part (LicenseInfo hardcoding nothing and the year in one place)

## Context

The Cleanup section of the review of 2026-11-16 (ADR 0017) found four things with more than one
reasonable answer.

The Romanian usage's `-o` line read `Scrie intr-un fisier nou in loc sa modifice destinatia in
loc`, "in loc" standing for "instead" and then for "in place" (the English: `Write a new file
instead of changing the destination in place`), and the usage error for a count of paths other
than two read `Sunt necesare exact doua fisiere: sursa si destinatie.`, where the English names
"the source and the destination". The Romanian wordings are the owner's (R-021).

`LicenseInfo.cs` said "Hardcode nothing here ... So there is one place to change", and ADR 0003
that `LicenseInfo` hardcodes nothing and the year rolls "in this one place", while
`LicenseInfo.Read` has held `Copyright (C) 2026 Tudor Carean` as its fallback for an assembly
built without the attribute since d3ccd6c6 (2026-09-01), before ADR 0003 was written, as seven
other projects of the `photo` repository hold it (AstroDarkroom, AstroPhotoAnalyzer, DarksCheck,
FlatCheck, FocalLenghChecker, ImageVisualCompare, LightsCheck): a year roll had that second place
to change, and nothing would say it was missed, since only an assembly without the attribute
shows the fallback.

`VersionInfo`'s comments said the version is "0.0.0" when the assembly carries none, while the
code falls back to the assembly version first. Measured on 2026-11-25: the console built with
`GenerateAssemblyInformationalVersionAttribute` false printed the banner `copywcs 1.0.0.0`, and
built again normally `copywcs 1.0.0`. The siblings have the same chain.

## Decision

The owner's four choices of 2026-11-25, each the recommended option:

- The `-o` line reads `Scrie intr-un fisier nou, fara sa modifice destinatia`.
- The usage error reads `Sunt necesare exact doua fisiere: sursa si destinatia.`
- The copyright fallback stays, its comments say it is a second copy, and
  `LicenseNoticeTests.TheCopyrightFallbackIsTheBuildPropsCopyright` compares it with
  `<Copyright>` in `Directory.Build.props`, so a year roll is red until the fallback follows.
- `VersionInfo`'s code stays as the siblings'; its comments say what it falls back to.

## Alternatives rejected

- **`Scrie intr-un fisier nou in loc sa modifice direct destinatia`**, which keeps the English's
  shape with "direct" for "in place", and **`... in loc sa suprascrie destinatia`**: the chosen
  line says what `-o` does in the fewest words.
- **`Trebuie exact doua fisiere: sursa si destinatia.`**: the article alone was what differed
  from the English.
- **Only the copyright comment fixed**: nothing would remind a year roll of the fallback.
- **The copyright fallback removed**: an assembly without the attribute would print an empty
  second line; `TheCopyrightComesFromTheBuildProps` already catches a lost attribute, but the
  code would differ from the other projects' for a case no build here makes.
- **The `AssemblyVersion` fallback removed, so that "0.0.0" comes out as the comment said**: it
  changes code the siblings share for the same case, which `TheVersionComesFromTheBuildProps`
  and `VersionIsAThreePartNumber` catch either way.

## Consequences

R-021 says which two wordings changed on 2026-11-25, beside the `--force` line ADR 0012 reworded
and the counts ADR 0013 reworded; the texts added since 2026-10-26 have their own wordings.
`R021_TheRomanianUsageSaysOnceWhatDashOWrites` and
`R002_TheRomanianTwoFilesErrorNamesTheSourceAndTheDestination` were red before the change and
pin the two texts.

This ADR supersedes ADR 0003's "`LicenseInfo` ... hardcode nothing" and its year rolling "in this
one place" (the kit's ADR 0024): the fallback is a second copy, kept. The fallback test reads
`src/CopyWcs.Core/LicenseInfo.cs` and wants exactly one quoted `Copyright (C)` literal in it, so a
comment that quotes the line would be a second one. Shown able to fail on 2026-11-25: the
fallback's year set to 2027 for a run was red in that test alone, the other seven of
`LicenseNoticeTests` green. The other projects' identical fallbacks have no such test; that is
theirs to take up.
