# 0037. The console's options are written exactly, and a path that starts with a dash is given from its folder

Date: 2026-11-23
Status: accepted 2026-11-23

## Context

`Options.Parse` matches each flag as the usage writes it, ordinal, and takes any other argument
that starts with a dash for an unknown option, so `copywcs -stack.fit out.fit` gives `Unknown
option: -stack.fit`, and there is no `--` to end the options. `--DRY-RUN` and `--output=x.fit`
are unknown, while `--lang`, taken out before the parse by `LanguageArgument`, a copy of
FlatCheck's, takes any letter case and the form `--lang=ro`. CR-026 of the review of 2026-11-16
put this to the owner: each case fails safely, with exit 2 and nothing written. ADR 0030 had
already said that a file name after `-o` that starts with a dash is written `.\-x.fit`.
AstroDarkroom's launcher starts every tool with `--lang=ro` or `--lang=en`, one token
(`AstroDarkroom.Core/Launcher.cs`), so `--lang`'s `=` form is the suite's.
(Restated 2026-11-25: `LanguageArgument` is adapted from FlatCheck's since ADR 0046 took out its
`Given`; the letter case and the `=` form are read as before.)

## Decision

The parse stays as it is and is written down: the options are written exactly as the usage
shows them, in small letters and with a space before a value; any other argument that starts
with a dash is an unknown option, a path included, and such a file is given as `.\-stack.fit`;
`--lang` alone also takes any letter case and the `=` form (R-002, R-020). The owner chose this
on 2026-11-23, the recommended option.

## Alternatives rejected

- **`--` to end the options.** A second way to give the same file, for a name nobody here
  writes; `.\-stack.fit` already works in every shell and is what ADR 0030 tells.
- **Every option as `--lang`, any case and the `=` form.** More forms to test and to document for
  no request; a mistyped flag fails safely today.
- **`--lang` made exact.** The launcher's `--lang=ro` would stop working.

## Consequences

No code changes. The README's console section and R-002 say how to write the options and a file
whose name starts with a dash. Guarded by `OptionsTests.R002_Parse_APathThatStartsWithADash_IsAnUnknownOption`,
`R002_Parse_APathThatStartsWithADash_IsGivenFromTheCurrentFolder`,
`R002_Parse_AnOptionWrittenOtherwiseThanTheUsage_IsUnknown` and
`CopyWcsCliTests.R002_Run_APathThatStartsWithADash_IsAnUnknownOptionUnlessItsFolderComesFirst`;
`LanguageTests.R020_Extract_SpacedAndEqualsForms_InAnyCase_NameRomanian` keeps `--lang`'s forms.
