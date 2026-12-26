// SPDX-License-Identifier: GPL-3.0-or-later
//
// Copyright (C) 2026 Tudor Carean
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.

using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using PhotoRenamer.Core;
using PhotoRenamer.Tests;

namespace PhotoRenamer.Wpf.Tests;

/// <summary>
/// Every state of docs/mockups/window.html, drawn by the real window in both languages (R-011,
/// R-012): no binding error, every text whole at the smallest size, no word of the other language.
/// XAML is checked only at run time: a misnamed resource or a binding to a property that does not
/// exist pass the compiler.
/// </summary>
[Collection("window")]
public partial class WindowRenderTests
{
    private readonly StaFixture _sta;

    public WindowRenderTests(StaFixture sta) => _sta = sta;

    // ---------------------------------------------------------------- the states

    /// <summary>The states of the window, each with what brings it up.</summary>
    private static readonly Dictionary<string, Func<MainViewModel, TempWorkspace, Task>> States = new()
    {
        ["start"] = (_, _) => Task.CompletedTask,
        ["reading"] = (vm, ws) =>
        {
            // Held long enough to be drawn; the window is thrown away.
            vm.ReadFolder = (_, progress, _) =>
            {
                progress.Report(new PhotoProgress(212, 430));
                Thread.Sleep(TimeSpan.FromMilliseconds(700));
                return MockupFolder.InMemory();
            };
            _ = vm.Open(@"E:\Poze\Vacanta august");
            return Until(() => vm.Screen == Screen.Busy && vm.ProgressDone == 212);
        },
        ["renaming"] = async (vm, ws) =>
        {
            vm.ReadFolder = (_, _, _) => MockupFolder.InMemory();
            await vm.Open(@"E:\Poze\Vacanta august");
            vm.RenamePhotos = (plan, progress, _) =>
            {
                progress.Report(new PhotoProgress(12, 27));
                Thread.Sleep(TimeSpan.FromMilliseconds(700));
                return new RenameResult(plan.Folder, [], putBack: false);
            };
            _ = vm.Rename();
            await Until(() => vm.Screen == Screen.Busy && vm.ProgressDone == 12);
        },
        ["empty"] = (vm, _) =>
        {
            vm.ReadFolder = (path, _, _) => new PhotoFolder(path, [], new HashSet<string>(), 12, 3);
            return vm.Open(@"E:\Poze\Vacanta august");
        },
        ["unreadable"] = (vm, _) =>
        {
            vm.ReadFolder = (_, _, _) => throw new UnauthorizedAccessException();
            return vm.Open(@"E:\Poze\Vacanta august");
        },
        ["list"] = (vm, _) => List(vm),
        ["list-text"] = async (vm, _) =>
        {
            await List(vm);
            vm.ByText = true;
        },
        ["list-bad-text"] = async (vm, _) =>
        {
            await List(vm);
            vm.OwnText = "tabara/2026";
        },
        ["list-control-text"] = async (vm, _) =>
        {
            await List(vm);
            vm.OwnText = "a\tb";
        },
        ["list-device-text"] = async (vm, _) =>
        {
            await List(vm);
            vm.OwnText = "nul. tabara";
        },
        ["done"] = async (vm, ws) => await Done(vm, ws),
        ["done-half-back"] = async (vm, ws) =>
        {
            await Done(vm, ws);
            using FileStream held = HoldOpen(ws.FilePath("20260812_DSC_0150.NEF.xmp"));
            ws.WriteFile("Panorama.jpg", [1]);
            await vm.PutBack();
        },
    };

    public static TheoryData<string, string> EveryStateInBothLanguages()
    {
        var data = new TheoryData<string, string>();
        foreach (string state in States.Keys)
        {
            data.Add(state, "Romanian");
            data.Add(state, "English");
        }

        return data;
    }

    private static Task List(MainViewModel vm)
    {
        vm.ReadFolder = (_, _, _) => MockupFolder.InMemory();
        return vm.Open(@"E:\Poze\Vacanta august");
    }

    /// <summary>The mockup's folder on files, renamed while DSC_0152 is open in another program.</summary>
    private static async Task Done(MainViewModel vm, TempWorkspace ws)
    {
        MockupFolder.WriteTo(ws);
        await vm.Open(ws.Dir);
        using FileStream held = HoldOpen(ws.FilePath("DSC_0152.NEF"));
        await vm.Rename();
    }

    private static FileStream HoldOpen(string path) => new(path, FileMode.Open, FileAccess.Read, FileShare.Read);

    private static async Task Until(Func<bool> condition)
    {
        for (int i = 0; i < 500 && !condition(); i++)
        {
            await Task.Delay(10);
        }

        Assert.True(condition(), "the state did not come up");
    }

    /// <summary>
    /// Each state at the window's opening size, saved for the eye, and at the smallest size, where
    /// every text must be whole; no binding error; no word of the other language.
    /// </summary>
    [Theory]
    [MemberData(nameof(EveryStateInBothLanguages))]
    public Task R011_R012_EveryStateIsWholeInItsLanguageAtTheSmallestSize(string state, string language)
        => _sta.InvokeAsync(async () =>
        {
            using IDisposable _ = new SpokenLanguage(Enum.Parse<UiLanguage>(language));
            using var ws = new TempWorkspace();
            using var errors = new Rendered.BindingErrors();
            var vm = new MainViewModel { ShowProgressAfter = state is "reading" or "renaming" ? TimeSpan.Zero : TimeSpan.FromMinutes(1) };
            var window = new MainWindow(vm);
            await States[state](vm, ws);

            string file = state + (language == "Romanian" ? "-ro" : "-en");
            FrameworkElement content = Rendered.Render(window, 1100, 700, file);
            Assert.Empty(Rendered.TextsThatDoNotFit(content));
            Rendered.Render(window, 900, 560, file + "-small");
            Assert.Empty(Rendered.TextsThatDoNotFit(content));
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
            AssertOnlyIn(language, Rendered.Texts(content).Where(t => !t.Contains(ws.Dir, StringComparison.Ordinal)));
        });

    /// <summary>The About window the same way, as high as its content asks.</summary>
    [Theory]
    [InlineData("Romanian")]
    [InlineData("English")]
    public void R011_R013_TheAboutWindowIsWholeInItsLanguage(string language)
        => _sta.Invoke(() =>
        {
            using IDisposable _ = new SpokenLanguage(Enum.Parse<UiLanguage>(language));
            using var errors = new Rendered.BindingErrors();
            var about = new AboutWindow();

            FrameworkElement content = Rendered.Render(about, 600, null, "about" + (language == "Romanian" ? "-ro" : "-en"));

            Assert.Empty(Rendered.TextsThatDoNotFit(content));
            Assert.True(errors.Text.Length == 0, "binding errors:\n" + errors.Text);
            AssertOnlyIn(language, Rendered.Texts(content));
        });

    // ---------------------------------------------------------------- what each state says

    /// <summary>The words of the mockup's states, as the requirements quote them.</summary>
    [Theory]
    [InlineData("start", "Alege folderul cu poze", "Alege folder...", "Despre", "(niciunul ales)", "PhotoRenamer 0.1.0", "Copyright (C) 2026 Tudor Carean")]
    [InlineData("reading", "Citesc cand au fost facute pozele", "212 din 430")]
    [InlineData("renaming", "Redenumesc pozele", "12 din 27")]
    [InlineData("empty", "In folderul asta nu sunt poze", "Alege alt folder...",
        "Are 3 foldere si 12 fisiere, dar niciunul nu e poza. PhotoRenamer nu se uita in folderele din cel ales: alege-l pe cel in care sunt chiar pozele.")]
    [InlineData("unreadable", "Folderul asta nu se poate citi", "Windows nu te lasa sa te uiti in el.", "Alege alt folder...")]
    [InlineData("list", "Ziua in care a fost facuta fiecare poza", "Un text ales de mine:", "ramane cum e", "Redenumeste 27 de poze",
        "2 fisiere care nu sunt poze raman neatinse.", "20260903_Panorama.jpg", "Poza nu spune cand a fost facuta. Asta e data la care s-a modificat fisierul.",
        "In folder: 31 de poze. 27 se redenumesc (1 cu data nesigura), 3 au deja prefixul, 1 nu se poate redenumi, prima in lista.")]
    [InlineData("list-bad-text", "Un nume de fisier nu poate avea \\ / : * ? \" < > |", "Numele noi apar aici cand textul e bun.", "Redenumeste")]
    [InlineData("done", "26 de poze redenumite, 1 nu s-a putut", "Pune la loc numele vechi", "Neredenumita: e deschisa in alt program", "Redenumita", "NUMELE VECHI", "+ .xmp")]
    [InlineData("done-half-back", "24 de poze au din nou numele vechi, 2 nu s-au putut", "Numele vechi exista deja", "Pune la loc numele vechi")]
    public Task R012_EachStateSaysWhatTheRequirementsQuote(string state, params string[] words)
        => _sta.InvokeAsync(async () =>
        {
            using var ws = new TempWorkspace();
            var vm = new MainViewModel { ShowProgressAfter = state is "reading" or "renaming" ? TimeSpan.Zero : TimeSpan.FromMinutes(1) };
            var window = new MainWindow(vm);
            await States[state](vm, ws);

            List<string> texts = Rendered.Texts(Rendered.Render(window, 1100, 700));

            Assert.All(words, w => Assert.Contains(w, texts));
        });

    /// <summary>The top bar: the name over the copyright at the left, the folder in the middle, the two
    /// buttons at the right, on FlatCheck's panel colour, edge to edge.</summary>
    [Fact]
    public Task R012_TheTopBarHasTheNameTheFolderAndTheTwoButtons()
        => _sta.InvokeAsync(async () =>
        {
            var vm = new MainViewModel();
            var window = new MainWindow(vm);
            await List(vm);
            FrameworkElement content = Rendered.Render(window, 1100, 700);

            Rect Of(string text) => Rendered.Box(Rendered.Drawn(content).OfType<TextBlock>().First(t => Rendered.TextOf(t) == text), content);
            Rect banner = Of(VersionInfo.Banner), copyright = Of(VersionInfo.Copyright), folder = Of(@"E:\Poze\Vacanta august");
            Rect choose = Rendered.Box(window.ChooseButton, content), about = Rendered.Box(window.AboutButton, content);
            Assert.True(banner.Bottom <= copyright.Top && copyright.Right < folder.Left && folder.Right < choose.Left && choose.Right < about.Left);
            Assert.Equal(content.ActualWidth - 20, about.Right, 1.0);
            Border bar = Rendered.Drawn(content).OfType<Border>().First();
            Assert.Equal((0.0, 0.0, content.ActualWidth), (Rendered.Box(bar, content).Left, Rendered.Box(bar, content).Top, bar.ActualWidth));
            Assert.Equal(Color.FromRgb(0x23, 0x23, 0x26), Assert.IsType<SolidColorBrush>(bar.Background).Color);
        });

    /// <summary>The columns of the rows stand under their headings, with and without a scroll bar.</summary>
    [Fact]
    public Task R007_TheColumnsStandUnderTheirHeadings()
        => _sta.InvokeAsync(async () =>
        {
            var vm = new MainViewModel();
            var window = new MainWindow(vm);
            await List(vm);
            FrameworkElement content = Rendered.Render(window, 1100, 700);

            double Left(string text) => Rendered.Box(Rendered.Drawn(content).OfType<TextBlock>().First(t => Rendered.TextOf(t) == text), content).Left;
            Assert.Equal(Left("NUMELE DE ACUM"), Left("Panorama.jpg"), 1.0);
            Assert.Equal(Left("NUMELE NOU"), Left("20260903_Panorama.jpg"), 1.0);
            Assert.Equal(Left("FACUTA LA"), Left("2026-09-03 21:14"), 1.0);
            Assert.Equal(Left("CE SE INTAMPLA") + 16, Left("Se redenumeste, data nu e sigura"), 1.0);
        });

    /// <summary>The choice the view-model holds is the one drawn as selected, and only it.</summary>
    [Fact]
    public Task R005_OneChoiceIsSelected_AndTypingSelectsTheText()
        => _sta.InvokeAsync(async () =>
        {
            var vm = new MainViewModel();
            var window = new MainWindow(vm);
            await List(vm);
            Rendered.Render(window, 1100, 700);
            Assert.Equal((true, false), (window.DayChoice.IsChecked, window.TextChoice.IsChecked));

            window.OwnField.Text = "tabara";
            Assert.Equal((false, true), (window.DayChoice.IsChecked, window.TextChoice.IsChecked));
            Assert.Equal("tabara_", vm.ExamplePrefix);
            Assert.Equal("tabara_DSC_0141.NEF", vm.Rows.First(r => r.Name == "DSC_0141.NEF").NewName);

            window.DayChoice.IsChecked = true;
            Assert.Equal((true, false, true), (window.DayChoice.IsChecked, window.TextChoice.IsChecked, vm.ByDay));
            Assert.Equal("tabara", vm.OwnText);
        });

    /// <summary>The prefix is in the accent colour, an uncertain date in the warning colour (R-007).</summary>
    [Fact]
    public Task R007_ThePrefixAndTheUncertainDateHaveTheirColours()
        => _sta.InvokeAsync(async () =>
        {
            var vm = new MainViewModel();
            var window = new MainWindow(vm);
            await List(vm);
            FrameworkElement content = Rendered.Render(window, 1100, 700);

            TextBlock Block(string text) => Rendered.Drawn(content).OfType<TextBlock>().First(t => Rendered.TextOf(t) == text);
            var prefix = (System.Windows.Documents.Run)Block("20260903_Panorama.jpg").Inlines.FirstInline;
            Assert.Equal(("20260903_", "#FF4EA8DE"), (prefix.Text, prefix.Foreground.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            Assert.Equal("#FFE3B341", Block("2026-09-03 21:14").Foreground.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal("#FFE4E4E7", Block("2026-08-12 19:05").Foreground.ToString(System.Globalization.CultureInfo.InvariantCulture));
        });

    /// <summary>
    /// A right click on a scroll bar opens nothing: the menu WPF gives a bar that has none, as it is
    /// about to open, is English and light. The test is after ImageVisualCompare's (its ADR 0061).
    /// </summary>
    [Fact]
    public Task R011_TheScrollBarHasNoMenu()
        => _sta.InvokeAsync(async () =>
        {
            var vm = new MainViewModel();
            var window = new MainWindow(vm);
            await List(vm);
            ScrollBar bar = Assert.Single(Rendered.Drawn(Rendered.Render(window, 900, 560)).OfType<ScrollBar>());

            var opening = (ContextMenuEventArgs)Activator.CreateInstance(typeof(ContextMenuEventArgs),
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, [bar, true], null)!;
            opening.RoutedEvent = ContextMenuService.ContextMenuOpeningEvent;
            bar.RaiseEvent(opening);

            Assert.Null(bar.ContextMenu);
        });

    /// <summary>The text field's menu is the window's own, in its language and its colours: WPF's is in English
    /// whatever the window speaks.</summary>
    [Theory]
    [InlineData("Romanian", "Decupeaza", "Copiaza", "Lipeste")]
    [InlineData("English", "Cut", "Copy", "Paste")]
    public void R011_TheTextFieldsMenuIsInTheWindowsLanguage(string language, params string[] items)
        => _sta.Invoke(() =>
        {
            using IDisposable _ = new SpokenLanguage(Enum.Parse<UiLanguage>(language));
            var window = new MainWindow(new MainViewModel());
            ContextMenu menu = Assert.IsType<ContextMenu>(window.OwnField.ContextMenu);

            MenuItem[] all = menu.Items.Cast<MenuItem>().ToArray();
            Assert.Equal(items, all.Select(i => i.Header));
            Assert.Equal([ApplicationCommands.Cut, ApplicationCommands.Copy, ApplicationCommands.Paste], all.Select(i => i.Command));
            // They act on the field the menu was opened over.
            menu.PlacementTarget = window.OwnField;
            menu.Measure(new Size(400, 400));   // its items find their menu once it is laid out, as when it opens
            menu.Arrange(new Rect(menu.DesiredSize));
            menu.UpdateLayout();
            menu.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Loaded);
            Assert.All(all, i => Assert.Same(window.OwnField, i.CommandTarget));
            Assert.All(items, i => Assert.Contains(i, Rendered.Texts(menu)));

            // Cut and Copy wait for a selection. Nothing is copied here: the clipboard is the user's.
            void AskAgain()
            {
                CommandManager.InvalidateRequerySuggested();
                menu.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            }

            AskAgain();
            Assert.Equal((false, false), (all[0].IsEnabled, all[1].IsEnabled));
            window.OwnField.SelectAll();
            AskAgain();
            Assert.Equal((true, true), (all[0].IsEnabled, all[1].IsEnabled));
            Assert.Equal("#FF2B2B2F", menu.Background.ToString(System.Globalization.CultureInfo.InvariantCulture));
        });

    /// <summary>A list draws only the rows on the screen: a folder of thousands opens as fast.</summary>
    [Fact]
    public Task R012_TheListDrawsOnlyTheVisibleRows()
        => _sta.InvokeAsync(async () =>
        {
            Photo[] photos = Enumerable.Range(0, 3000).Select(i => new Photo($"DSC_{i:D4}.NEF", new PhotoDate(new DateTime(2026, 8, 12), DateSource.DateTimeOriginal, null), [])).ToArray();
            var vm = new MainViewModel { ReadFolder = (path, _, _) => new PhotoFolder(path, photos, photos.Select(p => p.Name).ToHashSet(), 0, 0) };
            var window = new MainWindow(vm);
            await vm.Open(@"E:\Poze");
            FrameworkElement content = Rendered.Render(window, 1100, 700);

            Assert.Equal(3000, window.PhotoList.Items.Count);
            Assert.InRange(Rendered.Drawn(content).OfType<ListBoxItem>().Count(), 5, 60);
        });

    // ---------------------------------------------------------------- every status

    /// <summary>
    /// The language of the whole process for a while, as the window's start sets it: WPF resolves
    /// some bindings in calls of its own, which a scope of <see cref="Ui.Use"/> does not reach. This
    /// assembly's tests do not run in parallel.
    /// </summary>
    private sealed class SpokenLanguage : IDisposable
    {
        private readonly UiLanguage _before = Ui.Default;

        internal SpokenLanguage(UiLanguage language) => Ui.Default = language;

        public void Dispose() => Ui.Default = _before;
    }

    private static readonly bool[] BothWays = [false, true];

    /// <summary>Whatever a row says, in either language, is whole in its column, which is as wide at every size of the window.</summary>
    [Fact]
    public void R012_EveryStatusFitsItsColumn()
        => _sta.Invoke(() =>
        {
            var block = new TextBlock { FontFamily = new FontFamily("Segoe UI"), FontSize = 13 };
            var tooWide = new List<string>();
            foreach (UiLanguage language in Enum.GetValues<UiLanguage>())
            {
                using IDisposable _ = Ui.Use(language);
                var planned = new PlannedPhoto(new Photo("a.jpg", new PhotoDate(null, DateSource.None, null), []), "x_", PlanStatus.WillRename);
                IEnumerable<string> all = Enum.GetValues<PlanStatus>().Select(Texts.Status)
                    .Concat(from outcome in Enum.GetValues<Outcome>()
                            from failure in Enum.GetValues<RenameFailure>()
                            from xmp in BothWays
                            select Texts.Status(new PhotoResult(planned, outcome, [], failure, xmp, WindowsError: unchecked((int)0x8007FFFF))));
                foreach (string words in all.Distinct())
                {
                    block.Text = words;
                    double width = Rendered.Measured(block).WidthIncludingTrailingWhitespace;
                    if (width > 284 - 16)   // the column, less the dot and its room
                    {
                        tooWide.Add($"{words}: {width:F0}");
                    }
                }
            }

            Assert.Empty(tooWide);
        });

    // ---------------------------------------------------------------- the languages

    /// <summary>
    /// The words that only one language's labels hold, taken from the sources themselves: every pair
    /// of a <c>{l:T}</c> label and of a <c>T("...", "...")</c> call. A text of one language that
    /// holds a word of the other was left untranslated.
    /// </summary>
    private static readonly Lazy<(HashSet<string> English, HashSet<string> Romanian)> OnlyWords = new(() =>
    {
        var english = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var romanian = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string src = Path.Combine(TestData.FindRepoRoot(), "src");
        foreach (string file in Directory.EnumerateFiles(src, "*.*", SearchOption.AllDirectories).Where(f => Regex.IsMatch(f, @"\.(cs|xaml)$") && !Regex.IsMatch(f, @"[\\/](bin|obj)[\\/]")))
        {
            string text = File.ReadAllText(file);
            foreach (Match m in file.EndsWith(".xaml", StringComparison.Ordinal) ? XamlPair().Matches(text) : CodePair().Matches(text))
            {
                english.UnionWith(Word().Matches(m.Groups["en"].Value).Select(w => w.Value));
                romanian.UnionWith(Word().Matches(m.Groups["ro"].Value).Select(w => w.Value));
            }
        }

        string[] both = english.Intersect(romanian, StringComparer.OrdinalIgnoreCase).ToArray();
        english.ExceptWith(both);
        romanian.ExceptWith(both);
        return (english, romanian);
    });

    private static void AssertOnlyIn(string language, IEnumerable<string> texts)
    {
        HashSet<string> foreign = language == "Romanian" ? OnlyWords.Value.English : OnlyWords.Value.Romanian;
        Assert.True(OnlyWords.Value.English.Count > 60 && OnlyWords.Value.Romanian.Count > 60, "too few words were read from the sources");
        // Not a label: a file's name, an address, a licence's name and a copyright line are the same in both.
        Assert.Empty(texts.Where(t => !t.StartsWith("Copyright", StringComparison.Ordinal) && !t.StartsWith("https://", StringComparison.Ordinal) && t != LicenseInfo.Name)
                          .Where(t => Word().Matches(t.Replace(ThirdParty.NoticesFile, "", StringComparison.Ordinal)).Any(w => foreign.Contains(w.Value))).Distinct());
    }

    /// <summary>Every label of the XAML has both wordings, and no source of the program holds a letter
    /// outside ASCII: the Romanian is written without diacritics (R-011).</summary>
    [Fact]
    public void R011_EveryLabelHasBothWordingsAndNoDiacritics()
    {
        string src = Path.Combine(TestData.FindRepoRoot(), "src");
        string[] files = Directory.EnumerateFiles(src, "*.*", SearchOption.AllDirectories)
            .Where(f => Regex.IsMatch(f, @"\.(cs|xaml)$") && !Regex.IsMatch(f, @"[\\/](bin|obj)[\\/]")).ToArray();
        Assert.Empty(files.Where(f => File.ReadAllText(f).Any(c => c > 127)).Select(Path.GetFileName));

        foreach (string file in files.Where(f => f.EndsWith(".xaml", StringComparison.Ordinal)))
        {
            string text = Regex.Replace(File.ReadAllText(file), "<!--.*?-->", "", RegexOptions.Singleline);
            Assert.Equal(Regex.Count(text, @"\{l:T "), XamlPair().Count(text));
            // A fixed text outside a pair would be the same in both languages.
            string[] bare = Regex.Matches(text, @"\b(?:Text|Content|ToolTip|Title)=""(?<t>[^""{]*[A-Za-z]{2}[^""{]*)""").Select(m => m.Groups["t"].Value).Distinct().ToArray();
            Assert.Subset(new HashSet<string> { "PhotoRenamer", "DSC_0141.NEF" }, bare.ToHashSet());
        }
    }

    [GeneratedRegex(@"\{l:T En='(?<en>[^']+)', Ro='(?<ro>[^']+)'\}")]
    private static partial Regex XamlPair();

    [GeneratedRegex(@"\bT\(\s*(?:[\w =?()]+\?\s*)?""(?<en>(?:[^""\\]|\\.)*)""[^;]*?,\s*(?:[\w =?()]+\?\s*)?""(?<ro>(?:[^""\\]|\\.)*)""")]
    private static partial Regex CodePair();

    [GeneratedRegex(@"(?<![\w.\\])[A-Za-z]{3,}(?![\w\\])")]
    private static partial Regex Word();
}
