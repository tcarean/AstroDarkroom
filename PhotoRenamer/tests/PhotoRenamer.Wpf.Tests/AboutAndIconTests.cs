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

using System.Globalization;
using System.Reflection;
using System.Runtime.Versioning;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using NLog.Targets;
using PhotoRenamer.Core;
using PhotoRenamer.Tests;

namespace PhotoRenamer.Wpf.Tests;

/// <summary>The About window and the texts beside the program (R-013), the icon and the palette
/// (R-012), and the window's own build of the log's file target (R-015).</summary>
[Collection("window")]
public partial class AboutAndIconTests
{
    private readonly StaFixture _sta;

    public AboutAndIconTests(StaFixture sta) => _sta = sta;

    [Fact]
    public void R013_AboutShowsTheVersionTheLicenceAndEveryComponent()
        => _sta.Invoke(() =>
        {
            List<string> texts = Rendered.Texts(Rendered.Render(new AboutWindow(), 600));

            Assert.Contains("PhotoRenamer " + VersionInfo.Value, texts);
            Assert.Contains("Copyright (C) 2026 Tudor Carean", texts);
            Assert.Contains(texts, t => t.StartsWith("Acest program vine FARA NICIO GARANTIE", StringComparison.Ordinal));
            Assert.Contains("GNU General Public License v3", texts);
            Assert.Equal(["MetadataExtractor", "XmpCore", "NLog"], ThirdParty.Components.Select(c => c.Name));
            foreach (ThirdPartyComponent c in ThirdParty.Components)
            {
                Assert.Contains(c.Name + "  -  " + c.Role, texts);
                Assert.Contains(c.Licence, texts);
                Assert.Contains(c.Copyright, texts);
                Assert.Contains(c.Url, texts);
            }
        });

    /// <summary>A click on a link hands its address to the browser; nothing but a web address would go there.</summary>
    [Fact]
    public void R013_TheLinksOpenTheLicenceAndTheProjects()
        => _sta.Invoke(() =>
        {
            var opened = new List<string>();
            var about = new AboutWindow { OpenAddress = opened.Add };
            FrameworkElement content = Rendered.Render(about, 600);

            foreach (Hyperlink link in Rendered.Drawn(content).OfType<TextBlock>().SelectMany(t => t.Inlines).OfType<Hyperlink>())
            {
                link.RaiseEvent(new RequestNavigateEventArgs(link.NavigateUri, null) { RoutedEvent = Hyperlink.RequestNavigateEvent });
            }

            Assert.Equal([LicenseInfo.Url, .. ThirdParty.Components.Select(c => c.Url)], opened);
            Assert.All(opened, a => Assert.True(ExternalLink.IsWebAddress(a, out _)));
            Assert.False(ExternalLink.IsWebAddress("LICENSE", out _));
            Assert.False(ExternalLink.IsWebAddress("file:///C:/Windows", out _));
        });

    [Fact]
    public void R013_TheAboutButtonOpensAboutAndCloseClosesIt()
        => _sta.Invoke(() =>
        {
            int opened = 0;
            var window = new MainWindow(new MainViewModel()) { OpenAbout = _ => opened++ };
            window.AboutButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Assert.Equal(1, opened);

            var about = new AboutWindow();
            int closed = 0;
            about.Closed += (_, _) => closed++;
            Button close = Assert.Single(Rendered.Drawn(Rendered.Render(about, 600)).OfType<Button>());
            Assert.True(close.IsCancel && close.IsDefault);
            close.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Assert.Equal(1, closed);
        });

    /// <summary>The two texts About speaks of are beside the program, byte for byte the repository's.</summary>
    [Theory]
    [InlineData("LICENSE", "LICENSE")]
    [InlineData("THIRD-PARTY-NOTICES.md", "THIRD-PARTY-NOTICES.txt")]
    public void R013_TheLicenceTextsAreBesideTheProgram(string inTheRepository, string besideTheProgram)
    {
        Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "PhotoRenamer.dll")), "the program is not beside the tests");
        Assert.Equal(File.ReadAllBytes(Path.Combine(TestData.FindRepoRoot(), inTheRepository)),
                     File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, besideTheProgram)));
        Assert.True(besideTheProgram == "LICENSE" || besideTheProgram == ThirdParty.NoticesFile);
    }

    // ---------------------------------------------------------------- the icon and the palette

    /// <summary>The sizes Icon/make_icon.py draws; 20 and 40 are the title bar at 125 % and 250 % DPI.</summary>
    private static readonly int[] Sizes = [16, 20, 24, 32, 40, 48, 64, 256];

    [Fact]
    public void R012_BothWindowsCarryTheIconInEverySize()
        => _sta.Invoke(() =>
        {
            foreach (Window window in new Window[] { new MainWindow(new MainViewModel()), new AboutWindow() })
            {
                BitmapFrame icon = Assert.IsAssignableFrom<BitmapFrame>(window.Icon);
                Assert.Equal(Sizes, icon.Decoder.Frames.Select(f => f.PixelWidth).Order());
            }

            Assert.Equal(256, AppIcon.Largest().PixelWidth);
            string script = File.ReadAllText(Path.Combine(TestData.FindRepoRoot(), "Icon", "make_icon.py"));
            Assert.Equal(Sizes, SizesLine().Match(script).Groups[1].Value.Split(',').Select(s => int.Parse(s, CultureInfo.InvariantCulture)));
        });

    /// <summary>The theme's palette is the mockup's, which is FlatCheck's.</summary>
    [Fact]
    public void R012_ThePaletteIsTheMockups()
        => _sta.Invoke(() =>
        {
            string css = File.ReadAllText(Path.Combine(TestData.FindRepoRoot(), "docs", "mockups", "window.html"));
            (string Css, string Brush)[] pairs =
            [
                ("window", "WindowBg"), ("panel", "PanelBg"), ("panel2", "PanelBg2"), ("hover", "HoverBg"), ("border", "BorderBr"),
                ("text", "TextBr"), ("muted", "MutedBr"), ("faint", "FaintBr"), ("accent", "AccentBr"),
                ("bad", "BadBr"), ("warn", "WarnBr"), ("good", "GoodBr"), ("neutral", "NeutralBr"),
            ];
            foreach ((string name, string brush) in pairs)
            {
                string expected = Regex.Match(css, @"--" + name + @": (#[0-9A-F]{6});").Groups[1].Value;
                Color colour = Assert.IsType<SolidColorBrush>(Application.Current.FindResource(brush)).Color;
                Assert.Equal((name, expected), (name, $"#{colour.R:X2}{colour.G:X2}{colour.B:X2}"));
            }
        });

    // ---------------------------------------------------------------- the log

    /// <summary>Two windows writing at once keep every line, through the <c>net10.0-windows</c> build of
    /// the file target, the one the window ships.</summary>
    [Fact]
    public void R015_TwoWindowsWritingAtOnceKeepEveryLine()
    {
        Assert.NotNull(typeof(AtomicFileTarget).Assembly.GetCustomAttribute<TargetPlatformAttribute>());
        using var ws = new TempWorkspace();
        string folder = ws.FilePath("log");
        const int Lines = 4000;

        LogFiles.AssertEveryLineKept(folder, LogFiles.WriteTwoAtFullSpeed(folder, "PhotoRenamer", Lines), Lines);
    }

    [GeneratedRegex(@"^SIZES\s*=\s*\[([0-9,\s]+)\]", RegexOptions.Multiline)]
    private static partial Regex SizesLine();
}
