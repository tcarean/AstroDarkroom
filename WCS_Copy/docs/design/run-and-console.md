# The copy run, the console and the language

**Covers:** `src/CopyWcs.Core/WcsCopy.cs`, `src/CopyWcs.Core/FileIdentity.cs`, `src/CopyWcs.Core/Language/Ui.cs`,
`src/CopyWcs.Core/Language/LanguageArgument.cs`, `src/CopyWcs.Core/VersionInfo.cs`,
`src/CopyWcs.Core/LicenseInfo.cs`, `src/CopyWcs.Core/ThirdParty.cs`, `src/CopyWcs.Cli/Program.cs`,
`src/CopyWcs.Cli/CopyWcsCli.cs` and `src/CopyWcs.Cli/Options.cs`.

How a copy runs in the core, how the console drives it and prints it, and how the texts pick
their language. The header engine the run calls is in `fits-header.md`; the window, which
calls the same run and shows the same outcome, is in `window.md`.

## The run (`WcsCopy`)

`WcsCopy.Run(WcsCopyRequest)` is the one sequence both applications call (ADR 0001). The
request is the six things the console's options say: source, destination, output or in
place, optical keys or not, force, dry run. The outcome is a record of lines already worded:

| Field | What it holds | Who prints it |
| --- | --- | --- |
| `Kind` | `Copied`, `Previewed` or `Refused` | decides the exit code: 0, 0, 1 |
| `Error` | the one line of a refusal, else null | stderr |
| `Warnings` | the `WARNING:` lines, in order; forced mismatch, missing `CTYPE1`, forced mirror | stdout, before anything else |
| `Cards` | the raw 80-character cards selected, in the source's order, a long string's `CONTINUE` cards under the card they continue (R-010), so there may be more cards than keys | the preview, indented, trailing spaces trimmed (a 0xA0 stays); a byte above 0x7F shows as the character of its Latin-1 code, which the log alone escapes (ADR 0010) |
| `Notes` | the preview's heading, or the count copied, naming the file written, and the flip reminder | stdout: a preview's heading first, above its cards; a copy's lines last |
| `Dropped` | the one line naming the destination's old plate-solve keys dropped, or a preview would drop (R-016), else null | stdout: a preview's after its cards, a copy's before its notes, so the count and the reminder stay the last two lines (R-012) |

The sequence: read the source, read the destination (each read failure is a refusal naming
which file and why, R-004; the reader's own messages of R-015 travel in it); refuse paths that
name one file twice (`PathClash`, R-019, ADR 0018: the source as the destination, then a new file
that is the source, then one that is the destination, the destination's own spelling included),
before anything else so that even a dry run never gets that far; refuse a file whose
`NAXIS1` or `NAXIS2` is missing or not a whole number from 0 to 2,147,483,647 (`GetInt`
gives a negative: -1, or the negative the card holds), the source checked first, force or not
(R-060, ADR 0028); compare `NAXIS1`/`NAXIS2` (a refusal, or a warning under force, R-005); warn on a missing `CTYPE1`
(R-006); ask `WcsMetadataKeys.Mirrored` whether the destination's own plate solve is the mirror
image of the source's (true is a refusal, or a warning under force, R-017, ADR 0012; force passes
both checks; false or null is a Debug line with both determinants); select the keys (R-007; none is a refusal, R-008) and, when the source has `CTYPE1`,
the destination's keys to drop (`WcsMetadataKeys.SelectKeysToDrop`, R-016, ADR 0011); on a dry
run return the cards, the heading and the drop line (R-009); else remove the dropped keys' cards
and the destination's `CHECKSUM`, which the changed header would no longer match, whatever the
source holds (R-018, ADR 0021; `DATASUM` stays, the data being untouched, and no line says it),
set each selected key's value cards verbatim (`SetValueCards`, a long string whole, R-010), move a copied `WCSAXES` right above the first card of the plate solve when one stands above it (`FitsHeader.MoveAbove`, R-061, ADR 0032), append the HISTORY card, write through the header engine (a
write failure is a refusal, R-014, its message through `FitsHeader.WriteErrorMessage`, which
names the target where the system named the temporary file) and return the count, the reminder and the drop line (R-012); the heading's count and the closing line's count are of keys, not of cards.
The keys dropped and the keys set never overlap: a dropped key is one the source lacks. A
refusal drops nothing and carries no drop line, the write error's included, since the header in
memory is thrown away. The warnings raised before a refusal stay in the outcome, so the console
prints them before the error, as it did before the split. The core composes every sentence
about the copy; an application adds nothing to them. Beside the outcome, the run writes its own lines
to the diagnostic log, in English (`logging.md`, "A copy's lines").

`FileIdentity.Same(a, b)` tells two paths apart by the file each opens. It opens both with every
sharing allowed (`File.OpenHandle`, so a file another program holds open is still told) and, on
Windows, compares the volume serial number and the 64-bit file index `GetFileInformationByHandle`
gives each handle (a `LibraryImport` that fills the 13 fields of `BY_HANDLE_FILE_INFORMATION`
into an array, so no struct is declared): another letter case, a `..`, a `\\?\` prefix, a short
8.3 name or a link names the file it leads to, and the two names of a hard-linked file are one
file. A path that cannot be opened (missing, a folder, empty) is never the same as another: it
is no file the run could overwrite, and its read or its write says why it fails. Off Windows,
when the call fails, or when the file system gives the index 0, which would make all its files
one, the two full paths are compared, letter case ignored on Windows. The file index is exact on
NTFS; Microsoft documents the 64-bit index as not guaranteed unique on ReFS, where two files
could be taken for one and the run refused, writing nothing (ADR 0018: no ReFS drive here to try
the 128-bit id of `GetFileInformationByHandleEx` on). `FileIdentityTests` checks
the spellings, two files, a missing file, an empty path, a folder and a file held open elsewhere.

## The console (`CopyWcsCli`, `Options`, `Program`)

`Program.Main` is a shim: it opens the diagnostic log, calls `CopyWcsCli.Run(args, stdout,
stderr)` once, which the tests drive with string writers, and closes the log (`logging.md`). `Run` prints the banner and the copyright first (R-001), then takes
`--lang` out of the arguments (below), then parses `Options`: two positional paths, the flags
in any position, each matched exactly (ordinal, no `=` form), any other argument that starts with
a dash an unknown option, a path included (ADR 0037), `-h` stopping the parse at once, the value after `-o` refused when it starts
with a dash as a path is (ADR 0030), or is empty or blank, as cmd passes `-o ""` (ADR 0036); a parse error is one line on stderr, the
usage on stdout and exit 2 (R-002); `--help` is the usage and exit 0 (R-003). The usage is
written whole per language because its columns are aligned by hand, one raw string each
(`EnglishUsage`, `RomanianUsage`), its line ends, LF in the repository, replaced by the
writer's own (`ReplaceLineEndings(writer.NewLine)`), so its lines end in CR LF on Windows as
every other line of the console (CR-023: one `WriteLine` of the raw string left 10 bare LF
inside the CRLF output; the tests' `Lines()` normalise line ends and could not see it, and
`R003_EveryLineOfTheUsageEndsInTheConsolesLineEnd` writes into a CR LF writer); the warranty
paragraph of GPLv3 section 5(d) follows it, there and not under the banner so that it does not
weigh on every run. Then the run, and the printing of the outcome as the table above says. Exit codes:
0 success or preview, 1 refused or a bad `--lang`, 2 usage.

## The language (`Ui`, `LanguageArgument`)

FlatCheck's mechanism (ADR 0004): `Ui.T(en, ro)` returns the wording of `Ui.Current`, which is
the innermost open `Ui.Use(language)` scope on the current flow (an `AsyncLocal`, so parallel
tests each keep their own) or `Ui.Default`, English at start-up. `LanguageArgument.Extract`
removes every `--lang x` and `--lang=x` from the arguments, case-insensitive, the last one
counting, and returns the language, a bad value if any, and the rest; the console refuses a
bad value in English with exit 1 (R-022) and runs the rest inside `Ui.Use(chosen)` when one
was given (R-020, R-021). The test assembly sets `Ui.Default` to Romanian once
(`RomanianByDefault`), so the tests written before the English interface assert the Romanian
wordings unchanged, and `LanguageTests` opens English scopes or passes `--lang en`; the
language with no `--lang` at all is seen on `copywcs.exe`, built beside the tests, run as a
process of its own (ADR 0040).
`Ui.RoCount(n)` writes a count the way Romanian puts it before a noun, with "de" from 20 on
unless the last two digits are 01 to 19; the copy's closing line and the drop line use it, each
choosing its own singular for one key (ADR 0013).

## The banner, the copyright and the warranty (`VersionInfo`, `LicenseInfo`)

`<Version>` and `<Copyright>` in `Directory.Build.props` (ADR 0003) become
`AssemblyInformationalVersion` and `AssemblyCopyright`; `VersionInfo.Value` reads the first, cuts
any `+commit` suffix and yields `1.0.0` (an assembly built without it gives its assembly version,
`1.0.0.0`, or `0.0.0.0` built without that too; `0.0.0` when the informational version is blank or
the name has no version; no build here makes any of them; ADR 0047), and `Banner` is `copywcs ` plus
it; `LicenseInfo.Copyright` reads the second, with a literal fallback for an assembly built without
the attribute, the same text, which `TheCopyrightFallbackIsTheBuildPropsCopyright` holds to the
props, so a year roll changes both (ADR 0047). `VersionTests` and `LicenseNoticeTests` bind the file
and the assembly, and check lines 1 and 2 of every run, failed runs included.

The warranty paragraph of GPLv3 section 5(d) is `LicenseInfo.WarrantyLines`: the five lines
of each language, wrapped by hand, picked by `Ui.Current`; `Options.PrintUsage` writes them
one per line under the usage, and `LicenseInfo.Warranty` joins them with a space for the
About window (ADR 0007), so the two applications cannot disagree about the licence.
`LicenseInfo.LicenseUrl` is the one place the licence's address is written.

`ThirdParty.Components` is the list of what the core links, as values (ADR 0009, DarksCheck's
shape): today one component, NLog, which claims the two packages `NLog` and
`NLog.Targets.AtomicFile`, with its role as a pair, its licence, its copyright line and its link.
The About window shows it; `THIRD-PARTY-NOTICES.md` beside the source holds the licence's whole
text. `ThirdPartyTests` binds the list to the `PackageReference`s of `CopyWcs.Core.csproj` in
both directions and each name to a heading of the notices file, so a package cannot be added
without its notice.
