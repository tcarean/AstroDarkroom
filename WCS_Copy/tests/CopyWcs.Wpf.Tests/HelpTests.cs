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

using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using CopyWcs.Tests;
using NLog;

namespace CopyWcs.Wpf.Tests;

/// <summary>
/// The Help button and F1 (R-039, ADR 0016): the manual's three addresses, the section of what
/// the outcome card shows, F1 pressed through the window's own key handler (a held key's repeats
/// too) and the button clicked, which keys are Help's, About opened by its click and not by F1
/// (R-035), and the guard that hands the shell only a web address. The browser never starts and
/// no modal window opens: the window's <c>OpenAddress</c> and <c>OpenAbout</c> are replaced and
/// what they were given kept. Every F1 is pressed with the modifier keys the test holds, through
/// the window's <c>ReadModifiers</c>, never with the PC's keyboard (ADR 0049); one test marks
/// Shift held in the test thread's key state and checks that F1 still opens the manual as with
/// no key held (ADR 0050). The button's place, icon and words are rendered in
/// <see cref="WindowSmokeTests"/>, the log lines read in <see cref="WindowLoggingTests"/>.
/// </summary>
[Collection("window")]
public class HelpTests
{
    private const string Page = "https://github.com/tcarean/AstroDarkroom/wiki/CopyWcs";

    private readonly StaFixture _sta;

    public HelpTests(StaFixture sta) => _sta = sta;

    /// <summary>The anchors GitHub makes from the page's three headings, and which the card calls for.</summary>
    [Fact]
    public void R039_TheManualOpensAtTheSectionOfWhatTheCardShows()
    {
        Assert.Equal(Page, Manual.Page);
        Assert.Equal(Page + "#the-window", Manual.Url(ManualSection.TheWindow));
        Assert.Equal(Page + "#the-result", Manual.Url(ManualSection.TheResult));
        Assert.Equal(Page + "#when-something-goes-wrong", Manual.Url(ManualSection.WhenSomethingGoesWrong));

        // no outcome yet; a result; a refusal; a warning on a copy that went on
        Assert.Equal(ManualSection.TheWindow, Manual.SectionFor(hasOutcome: false, hasError: false, hasWarnings: false));
        Assert.Equal(ManualSection.TheResult, Manual.SectionFor(hasOutcome: true, hasError: false, hasWarnings: false));
        Assert.Equal(ManualSection.WhenSomethingGoesWrong, Manual.SectionFor(hasOutcome: true, hasError: true, hasWarnings: false));
        Assert.Equal(ManualSection.WhenSomethingGoesWrong, Manual.SectionFor(hasOutcome: true, hasError: false, hasWarnings: true));
        Assert.Equal(ManualSection.WhenSomethingGoesWrong, Manual.SectionFor(hasOutcome: true, hasError: true, hasWarnings: true));
    }

    /// <summary>
    /// F1, pressed on the window and on a box inside it, and the Help button open the section of
    /// the card on screen: the window before any run, the result after a preview, the problems
    /// after a refusal and after a forced preview with its warning (R-039).
    /// </summary>
    [Fact]
    public Task R039_F1AndHelpOpenTheSectionOfTheCardOnScreen()
        => _sta.InvokeAsync(async () =>
        {
            using WindowFixture same = new();
            using WindowFixture wider = new(destWidth: 200);
            List<string> opened = [];
            MainViewModel vm = new() { Source = same.Source, Dest = same.Dest };
            MainWindow w = new(vm) { OpenAddress = opened.Add };
            UIElement inside = FirstTextBox(w);

            Assert.True(PressF1(w, inside));

            await vm.Preview();
            Assert.True(vm.HasCards && !vm.HasError && !vm.HasWarnings);
            Click(w.HelpButton);

            vm.Dest = wider.Dest;
            await vm.Preview();
            Assert.True(vm.HasError);
            Assert.True(PressF1(w));

            vm.Force = true;
            await vm.Preview();
            Assert.True(vm.HasWarnings && !vm.HasError);
            Click(w.HelpButton);

            Assert.Equal(
                [Page + "#the-window", Page + "#the-result", Page + "#when-something-goes-wrong", Page + "#when-something-goes-wrong"],
                opened);
        });

    /// <summary>
    /// While a run is in flight the card shows no outcome, so F1 opens the window's section; once
    /// the run ends and the card shows its result, the result's (R-039, R-053).
    /// </summary>
    [Fact]
    public Task R039_DuringARunHelpOpensTheWindowsSection()
        => _sta.InvokeAsync(async () =>
        {
            using WindowFixture f = new();
            using ManualResetEventSlim release = new();
            List<string> opened = [];
            MainViewModel vm = new() { Source = f.Source, Dest = f.Dest };
            MainWindow w = new(vm) { OpenAddress = opened.Add };
            await vm.Preview();
            Assert.True(vm.HasCards);
            vm.RunCore = WindowCloseTests.HeldRun(release);

            Task preview = vm.Preview();
            Assert.True(PressF1(w));
            release.Set();
            await preview;
            Assert.True(PressF1(w));

            Assert.Equal([Page + "#the-window", Page + "#the-result"], opened);
        });

    /// <summary>
    /// A held F1 opens the manual once: its repeats, some thirty a second, would each open a
    /// browser tab. The repeats go through the window's key handler as the keyboard's would, and
    /// are taken (handled), so no command behind them runs either.
    /// </summary>
    [Fact]
    public void R039_AHeldF1OpensTheManualOnce()
        => _sta.Invoke(() =>
        {
            List<string> opened = [];
            MainWindow w = new() { OpenAddress = opened.Add };

            Assert.True(PressF1(w));
            Assert.True(PressF1(w, isRepeat: true));
            Assert.True(PressF1(w, isRepeat: true));

            Assert.Equal([Page + "#the-window"], opened);
        });

    /// <summary>
    /// About opens from its button, once a click, over the main window; F1 then opens the manual
    /// and not About (R-035, R-039). The About window is replaced by a list of its owners, so no
    /// modal window blocks the test.
    /// </summary>
    [Fact]
    public void R035_AboutOpensFromItsButtonOnly()
        => _sta.Invoke(() =>
        {
            List<string> opened = [];
            List<Window> owners = [];
            MainWindow w = new() { OpenAddress = opened.Add, OpenAbout = owners.Add };

            Click(w.AboutButton);

            Assert.Same(w, Assert.Single(owners));

            Assert.True(PressF1(w));
            Assert.Single(owners);
            Assert.Equal([Page + "#the-window"], opened);
        });

    /// <summary>
    /// F1 alone is Help's key; with Shift, Ctrl, Alt or Windows held it is not, and goes on to
    /// whatever else takes it, as does any other key (R-039).
    /// </summary>
    [Fact]
    public void R039_OnlyF1AloneIsTheHelpKey()
    {
        Assert.True(MainWindow.IsHelpKey(Key.F1, ModifierKeys.None));
        Assert.False(MainWindow.IsHelpKey(Key.F1, ModifierKeys.Shift));
        Assert.False(MainWindow.IsHelpKey(Key.F1, ModifierKeys.Control));
        Assert.False(MainWindow.IsHelpKey(Key.F1, ModifierKeys.Alt));
        Assert.False(MainWindow.IsHelpKey(Key.F1, ModifierKeys.Windows));
        Assert.False(MainWindow.IsHelpKey(Key.F2, ModifierKeys.None));
        Assert.False(MainWindow.IsHelpKey(Key.Help, ModifierKeys.None));
    }

    /// <summary>
    /// F1 pressed with Shift, Ctrl, Alt or Windows held, through the window's own key handler, is
    /// not taken and opens nothing; on the same window, with no key held, it opens the manual
    /// (R-039). The keys held are the test's, through the window's <c>ReadModifiers</c> (ADR 0049).
    /// </summary>
    /// <param name="held">The modifier key held with F1.</param>
    [Theory]
    [InlineData(ModifierKeys.Shift)]
    [InlineData(ModifierKeys.Control)]
    [InlineData(ModifierKeys.Alt)]
    [InlineData(ModifierKeys.Windows)]
    public void R039_F1WithAModifierHeldIsNotTheHelpKey(ModifierKeys held)
        => _sta.Invoke(() =>
        {
            List<string> opened = [];
            MainWindow w = new() { OpenAddress = opened.Add };

            Assert.False(PressF1(w, held: held));
            Assert.Empty(opened);

            Assert.True(PressF1(w));
            Assert.Equal([Page + "#the-window"], opened);
        });

    /// <summary>
    /// A modifier held on the PC while the tests run, here Shift marked down in the test thread's
    /// own key state (no key is sent), leaves a test's F1 acting as with no key held: the press
    /// reads the keys the test holds, not the PC's (R-039, ADR 0050). The test reads
    /// <c>Keyboard.Modifiers</c> once, to check that the mark took, so a modifier that goes down
    /// or up on the PC between the mark and that read can fail it. After ImageVisualCompare's
    /// test.
    /// </summary>
    [Fact]
    public void R039_AModifierHeldOnThePcLeavesF1AsWithNoKeyHeld()
        => _sta.Invoke(() =>
        {
            List<string> opened = [];
            MainWindow w = new() { OpenAddress = opened.Add };

            using (HeldOnThisThread(VkShift, VkLeftShift))
            {
                Assert.Equal(ModifierKeys.Shift, Keyboard.Modifiers);
                Assert.True(PressF1(w));
            }

            Assert.Equal([Page + "#the-window"], opened);
        });

    /// <summary>
    /// Only an absolute http or https address reaches the shell: any other text would be resolved
    /// against the working folder and the PATH, and a <c>file:</c> one would open a file. One
    /// that is not is a Debug line, and nothing starts (R-039).
    /// </summary>
    [Fact]
    public void R039_OnlyAWebAddressReachesTheShell()
    {
        Assert.True(ExternalLink.IsWebAddress(Page + "#the-result", out Uri? uri));
        Assert.Equal(Page + "#the-result", uri!.AbsoluteUri);
        Assert.True(ExternalLink.IsWebAddress("http://example.org/", out _));
        Assert.False(ExternalLink.IsWebAddress("notepad.exe", out _));
        Assert.False(ExternalLink.IsWebAddress("THIRD-PARTY-NOTICES.md", out _));
        Assert.False(ExternalLink.IsWebAddress("file:///C:/Windows/notepad.exe", out _));
        Assert.False(ExternalLink.IsWebAddress("mailto:someone@example.org", out _));
        Assert.False(ExternalLink.IsWebAddress("", out _));

        using LogCapture capture = LogCapture.Start();
        ExternalLink.Open("notepad.exe");

        LogCapture.Captured line = Assert.Single(capture.Events, e => e.Logger == "Window");
        Assert.Equal(LogLevel.Debug, line.Level);
        Assert.Equal("the link notepad.exe is not a web address, so it was not opened", line.Message);
    }

    /// <summary>The first text box of the window's tree, an element inside the window that takes keys.</summary>
    private static System.Windows.Controls.TextBox FirstTextBox(MainWindow w)
    {
        var content = (FrameworkElement)w.Content;
        content.Measure(new Size(720, 560));
        content.Arrange(new Rect(0, 0, 720, 560));
        content.UpdateLayout();
        return Descendants(content).OfType<System.Windows.Controls.TextBox>().First();
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject d)
    {
        int n = VisualTreeHelper.GetChildrenCount(d);
        for (int i = 0; i < n; i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(d, i);
            yield return child;
            foreach (DependencyObject grandchild in Descendants(child))
            {
                yield return grandchild;
            }
        }
    }

    /// <summary>A click of a button, as the mouse's would raise it.</summary>
    internal static void Click(ButtonBase button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

    /// <summary>
    /// F1 pressed on the window or on an element inside it, through the preview event the
    /// keyboard raises first, so the window's own key handler reads it wherever the focus is.
    /// The modifier keys held are the test's, set on the window's <c>ReadModifiers</c>, never the
    /// PC's keyboard, which a person or another program may hold while the tests run: a Shift
    /// held anywhere on the PC failed every test that pressed F1 (ADR 0049). After
    /// ImageVisualCompare's test.
    /// </summary>
    /// <param name="window">The window whose key handler reads the key.</param>
    /// <param name="on">The element inside the window the key goes to; null for the window itself.</param>
    /// <param name="isRepeat">True for a repeat of the key held down.</param>
    /// <param name="held">The modifier keys held with F1; none by default.</param>
    /// <returns>Whether a handler took the key.</returns>
    internal static bool PressF1(MainWindow window, UIElement? on = null, bool isRepeat = false, ModifierKeys held = ModifierKeys.None)
    {
        window.ReadModifiers = () => held;
        KeyEventArgs e = new(Keyboard.PrimaryDevice, new KeySource(), 0, Key.F1) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        if (isRepeat)
        {
            // WPF marks a repeat from the keyboard's state, through a member of its own; the test
            // marks it the same way.
            typeof(KeyEventArgs)
                .GetMethod("SetRepeat", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(e, [true]);
        }

        (on ?? window).RaiseEvent(e);
        return e.Handled;
    }

    private const byte VkShift = 0x10;

    private const byte VkLeftShift = 0xA0;

    /// <summary>The modifiers' virtual keys: Shift, Ctrl and Alt, each also as its left and right
    /// key, and the two Windows keys.</summary>
    private static readonly byte[] ModifierVirtualKeys =
        [0x10, 0x11, 0x12, 0x5B, 0x5C, 0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5];

    /// <summary>
    /// Marks keys down in the calling thread's own key state, which <c>Keyboard.Modifiers</c>
    /// reads, as a key held on the PC would (measured in ImageVisualCompare on 2026-11-25: Shift
    /// so marked on a test thread read <c>Shift</c>, and still did 1.3 s later); no key is sent,
    /// so nothing else on the desktop sees it. Every other modifier is marked up, so that a
    /// modifier someone holds on the PC is not in the state (not measured with a real key held);
    /// one that goes down or up between the mark and the test's read may still reach it. Disposing
    /// puts the state as it was back. After ImageVisualCompare's test.
    /// </summary>
    /// <param name="virtualKeys">The virtual-key codes to mark down.</param>
    /// <returns>What puts the thread's key state back when disposed.</returns>
    private static KeyStateRestorer HeldOnThisThread(params byte[] virtualKeys)
    {
        byte[] saved = new byte[256];
        Assert.True(GetKeyboardState(saved));
        byte[] held = (byte[])saved.Clone();
        foreach (byte modifier in ModifierVirtualKeys)
        {
            held[modifier] = 0;
        }

        foreach (byte key in virtualKeys)
        {
            held[key] = 0x80;
        }

        Assert.True(SetKeyboardState(held));
        return new KeyStateRestorer(saved);
    }

    /// <summary>Copies the calling thread's key state, a byte for each of the 256 virtual
    /// keys.</summary>
    /// <param name="keyState">The 256 bytes to fill; a key is down when its byte's top bit is
    /// set.</param>
    /// <returns>Whether the state was read.</returns>
    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool GetKeyboardState(byte[] keyState);

    /// <summary>Replaces the calling thread's key state; no key event is sent.</summary>
    /// <param name="keyState">The 256 bytes of the new state, as <see cref="GetKeyboardState"/>
    /// gives them.</param>
    /// <returns>Whether the state was set.</returns>
    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool SetKeyboardState(byte[] keyState);

    /// <summary>Puts the saved key state back on the thread that disposes it
    /// (<see cref="HeldOnThisThread"/>).</summary>
    /// <param name="saved">The key state to put back, as <see cref="GetKeyboardState"/> gave
    /// it.</param>
    private sealed class KeyStateRestorer(byte[] saved) : IDisposable
    {
        public void Dispose() => Assert.True(SetKeyboardState(saved));
    }

    /// <summary>The presentation source a key event names: a window never shown has none, and
    /// nothing is drawn through this one.</summary>
    private sealed class KeySource : PresentationSource
    {
        public override Visual RootVisual { get; set; } = null!;

        public override bool IsDisposed => false;

        protected override CompositionTarget GetCompositionTargetCore() => null!;
    }
}
