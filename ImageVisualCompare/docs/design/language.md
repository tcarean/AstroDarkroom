# The interface language

> **Covers:** `src/ImageVisualCompare.Core/UiText.cs`, `src/ImageVisualCompare.Core/UiLanguage.cs`,
> `src/ImageVisualCompare.Core/StartupArguments.cs`, `src/ImageVisualCompare.Wpf/App.xaml.cs`,
> `tests/ImageVisualCompare.Tests/InRomanian.cs`.
> A change to the code this describes means this note is updated in the same task, or
> deleted with the decision it explains.

## How the language is chosen

`App.OnStartup` hands the command line to `App.ApplyCommandLine`, a static method a test can
run without an application. `StartupArguments.Parse` takes `--lang` and its value out (`--lang=ro`, or `--lang ro` with the next argument as the value, the last one
counting), sets aside as unknown options the arguments that begin with a dash and name no file
(R-103, ADR 0068), and leaves the other arguments, in their order, as the candidates for the
pair. Core reads no file, so `ApplyCommandLine` hands the parser `File.Exists`, which it asks of
the dash arguments only; a file whose name begins with a dash stays a path. `ApplyCommandLine`
sets `UiText.Current` to the table of the language before `StartupUri` builds the main window,
keeps the pair (R-002), and keeps a value it did not understand and the unknown options for the
main window. The pair
is kept by the two files' full paths, made with `Path.GetFullPath` once the two are known to
exist: the window reads those paths again at every switch of display mode and takes the folder
of its dialogs from them, and a name relative to the current folder would mean another file, or
no folder at all, once an open dialog has moved that folder.
`MainWindow`'s `Loaded` handler calls `ReportCommandLine`, which takes the value
(`App.TakeUnknownLanguage`) and the options (`App.TakeUnknownOptions`) and shows, through
`ShowMessage`, the message of R-102, then that of R-103, before it opens the pair or asks for
one. R-102's message and its title are static members of `UiText`, English only, because the
interface they announce is English; R-103's are members of the table, in the language chosen,
since a correct `--lang` may stand on the same line as the option misspelt.
`ApplyCommandLine` also writes the language, a value it refused, each unknown option and the
pair or its absence in the diagnostic log (`logging.md`, ADR 0043).

The log is not translated: its words are English whatever `--lang` says, composed through
`LogText` and never through `UiText`, which `NoLogLineGoesThroughTheInterfaceTexts` checks on
every log call. The one text of the interface in it is a message the user was shown, logged as
shown; `LanguageLoggingTests` runs the same loads in English and in Romanian and finds the same
messages.

## How a text reaches the screen

`UiText` has one instance per language, `English` and `Romanian`, and every text is a member
that calls `Pick(english, romanian)`: the two wordings are written next to each other, the
compiler refuses a text with one of them missing, and the instance decides which one comes
back. A text with values in it is a method (`Decoding(fileName)`, `PadQuestion(...)`,
`FitsPlanes(planes)`); the values are put in as they are, so a number reads the same in both
languages, and no `CultureInfo` is set anywhere (ADR 0038, ADR 0017).

Every place that writes a text reads `UiText.Current` when it writes it, not before:

- Core: `ImagePairValidator.DescribeMismatch`, `ImageInfo.FormatDescription` (through `Format`,
  then the range of R-016 as it is), and the exceptions of `FitsHeader` and `FitsRowDecoder`,
  whose messages the user reads in the dialog of R-005.
- The imaging layer: `ImagePairLoader`'s first line of a failure, `Bitmaps.TooLarge` (the FITS
  wording or the general one, chosen by `fits`), `MemorySnapshot.Describe`.
- The shell: `MainWindow`'s constructor assigns the toolbar's words, Help's tooltip and
  automation name, and the hint, which the XAML no longer carries; its titles, overlay lines and the padded canvas; `MessageDialog`'s buttons;
  `FileDialogService`'s titles and filter; `AboutViewModel`, which reads the About window's
  words when the window is built, and `ThirdParty.Components`, a computed property for that
  reason.

The Romanian keeps the words the user documentation used while it was in Romanian (ADR 0041):
the divider is "linia", the canvas "pânza", the user "tu". The format puts the channels first
and the depth after "pe", as that README wrote "PNG pe 16 biți"; `Bits` adds the "de" Romanian
puts after a number whose last two digits are 0 or 20 to 99 ("32 de biți"). Left as they are in
both: numbers, file names, `A` and `B`, `100%`, `×`, `—`, FITS keywords, `vs`, the name
`Image Visual Compare`, the GPL's own name in the About window's link (`GNU General Public
License v3`, as the suite's other About windows keep it), the names, licences, copyright lines
and addresses of the components
written by others, which `ThirdParty.cs` holds as their authors wrote them (the paragraph over
them and their roles are `UiText`'s), and the licence itself, which stays the English `LICENSE`
file; the About window's notice that points to it is translated. The messages of Windows and .NET
(a codec's failure, a missing file) come in their own language.

A new text is a new member of `UiText` in both languages, never a literal where it is shown. A
text that exists per image, the dialog title and the change button of A and of B, has a member
for each and a method that picks one by `ImageSide` (`SelectImage`, `ChangeImage`). The dialogs
take the title through `SelectImage`, so `FileDialogService` never chooses a side by hand; the
window's two buttons are built one for each side and take `ChangeA` and `ChangeB` themselves,
and nothing calls `ChangeImage`.

## Tests

The tests of each area pin the English texts and run in parallel, with `UiText.Current` at its
default. The Romanian tests (`UiTextTests`, and `MainWindowWidthTests`, which lays the window
out in both languages) switch it with `InRomanian`, which restores the
previous table when disposed; because `Current` is one value for the process, they belong to the
collection `UiLanguageCollection`, whose parallelisation is off, so xUnit runs them alone after
the others. `R101_EveryText_IsWordedInBothLanguages` reads every string property of the two
tables and fails on a Romanian wording equal to the English one, `OK` aside; the methods are
checked by the tests that call them. `StartupArgumentsTests` pins the parsing, and the
`R100_` and `R102_` tests of `UiTextTests` the start-up (`App.ApplyCommandLine`); the message
the main window shows for an unknown value is a modal dialog, checked by launching.
