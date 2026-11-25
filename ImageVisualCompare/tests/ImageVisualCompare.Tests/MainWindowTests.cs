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

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ImageVisualCompare.Core;
using ImageVisualCompare.Wpf;
using ImageVisualCompare.Wpf.Imaging;
using ImageVisualCompare.Wpf.Services;

namespace ImageVisualCompare.Tests;

/// <summary>
/// The main window's open flow and toolbar on the WPF test thread (ADR 0032), with dialogs and
/// a loader of the test's own: the window is built, never shown, and driven through its buttons.
/// </summary>
public class MainWindowTests
{
    // About is left out: its click opens a modal dialog, which a never-shown window cannot. Help's
    // click goes to an address the test keeps, never to a browser.
    [Theory]
    [InlineData("ZoomOutButton")]
    [InlineData("ZoomInButton")]
    [InlineData("FitButton")]
    [InlineData("ActualSizeButton")]
    [InlineData("HistogramButton")]
    [InlineData("FalseColoursButton")]
    [InlineData("OpenButton")]
    [InlineData("HelpButton")]
    [InlineData("ChangeBeforeButton")]
    [InlineData("ChangeAfterButton")]
    public async Task R063_AToolbarClick_HandsTheFocusBackToTheComparisonSurface(string buttonName)
    {
        object? surface = null;
        object? focused = null;

        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader())) { OpenAddress = _ => { } };
            var button = (ButtonBase)window.FindName(buttonName)!;

            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

            // The window has no handle, so the keyboard focus cannot move (ADR 0032); what
            // Focus() leaves behind here is the logical focus of the window's scope, which the
            // keyboard focus follows in the running application.
            surface = window.Compare;
            focused = FocusManager.GetFocusedElement(window);
        });

        Assert.Same(surface, focused);
    }

    // CR-002 of the review of 2026-11-13: the status bar's height is not a whole number of
    // pixels, so the surface above it ended on a fraction of one; and a toolbar whose height is
    // not whole, as it is on a display scaled 150 %, would make the surface start on one.
    [Theory]
    [InlineData(0)]
    [InlineData(0.5)]
    public async Task R022_TheSurfaceStartsAndEndsOnWholePhysicalPixels(double addedToTheToolbar)
    {
        double top = 0;
        double height = 0;
        (double Top, double Height) dips = default;

        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader()));
            var root = (Grid)window.Content;
            double scale = VisualTreeHelper.GetDpi(root).DpiScaleY;

            Thickness padding = window.TopBar.Padding;
            window.TopBar.Padding = new Thickness(padding.Left, padding.Top, padding.Right, padding.Bottom + (addedToTheToolbar / scale));

            // The window's client area: 768 by 528 device-independent pixels, a whole number of
            // physical pixels, as a window's is, at 100, 125, 150, 175 and 200 % alike.
            root.Measure(new Size(768, 528));
            root.Arrange(new Rect(0, 0, 768, 528));
            root.UpdateLayout();

            // In physical pixels of the system's scale, which the tests' windows are laid out at.
            top = window.Compare.TranslatePoint(new Point(0, 0), root).Y * scale;
            height = window.Compare.ActualHeight * scale;
            dips = (top / scale, height / scale);
        });

        Assert.InRange(dips.Top, 30, 60);
        Assert.InRange(dips.Height, 400, 480);
        Assert.Equal(Math.Round(top), top, 9);
        Assert.Equal(Math.Round(height), height, 9);
    }

    [Fact]
    public async Task R022_AChangeOfDisplayScale_LaysTheTwoBarsOutAgain()
    {
        // The bars' heights are rounded to the pixels of the display the window is on; moved to
        // a display scaled differently, they have to be measured again even if nothing else of
        // theirs changed.
        (bool Top, bool Bottom) before = default;
        (bool Top, bool Bottom) after = default;

        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader()));
            var root = (Grid)window.Content;
            root.Measure(new Size(768, 528));
            root.Arrange(new Rect(0, 0, 768, 528));
            root.UpdateLayout();
            before = (window.TopBar.IsMeasureValid, window.BottomBar.IsMeasureValid);

            // What WPF calls when the window comes onto a display scaled differently.
            typeof(MainWindow)
                .GetMethod("OnDpiChanged", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .Invoke(window, [new DpiScale(1, 1), new DpiScale(1.5, 1.5)]);
            after = (window.TopBar.IsMeasureValid, window.BottomBar.IsMeasureValid);
        });

        Assert.Equal((true, true), before);
        Assert.Equal((false, false), after);
    }

    // CR-013 of the review of 2026-11-13: the left of the status bar was a panel that never
    // shrinks, so on a window too narrow for it the bar was cut from the right: the memory, then
    // B's value, then A's, while the pair line, the one item that loses little by being
    // shortened, stayed whole. Measured on 2026-11-21: at a client width of 944, a window 960
    // wide, with a padded pair, B's value had no pixel on screen and A's had 54 of its 128.
    // Since ADR 0072 the narrowest client the window allows is 1164; the three below it stand
    // for the bar's own rule.
    [Theory]
    [InlineData(1164)]
    [InlineData(1008)]
    [InlineData(944)]
    [InlineData(784)]
    public async Task R054_OnANarrowWindow_ThePairLineIsShortened_AndTheValuesStayWhole(double clientWidth)
    {
        StatusBarLayout wide = default!;
        StatusBarLayout narrow = default!;

        await WpfThread.RunAsync(() =>
        {
            wide = LayOutTheStatusBar(1920);
            narrow = LayOutTheStatusBar(clientWidth);
        });

        // The three read-outs are as wide as on a wide window, and no pixel of them is cut.
        Assert.Equal(wide.Cursor.Full, narrow.Cursor.Full, 3);
        Assert.Equal(wide.Before.Full, narrow.Before.Full, 3);
        Assert.Equal(wide.After.Full, narrow.After.Full, 3);
        Assert.Equal(narrow.Cursor.Full, narrow.Cursor.Visible, 3);
        Assert.Equal(narrow.Before.Full, narrow.Before.Visible, 3);
        Assert.Equal(narrow.After.Full, narrow.After.Visible, 3);

        // The pair line is what gave: narrower than its text, trimmed and not cut, still there.
        Assert.InRange(narrow.Pair.Full, 1, wide.Pair.Full - 1);
        Assert.Equal(narrow.Pair.Full, narrow.Pair.Visible, 3);

        // The version and the copyright are never trimmed.
        Assert.Equal(wide.Legal.Full, narrow.Legal.Full, 3);
        Assert.Equal(narrow.Legal.Full, narrow.Legal.Visible, 3);

        // The order on screen is the wide window's.
        Assert.True(narrow.Pair.Left < narrow.Cursor.Left);
        Assert.True(narrow.Cursor.Left < narrow.Before.Left);
        Assert.True(narrow.Before.Left < narrow.After.Left);
        Assert.True(narrow.After.Left < narrow.Legal.Left);
    }

    // Found by the review of the task that fixed CR-029 (2026-11-24): the memory gives up its room
    // after the hint and before the pair line (R-054), but it had no trimming, so on a window
    // that left it part of its width it was cut at the edge, mid-word, where the hint and the pair
    // line end in an ellipsis (ADR 0079).
    [Fact]
    public async Task R054_WhenTheMemoryHasPartOfItsRoom_ItIsTrimmed_NotCut()
    {
        StatusBarLayout wide = default!;
        StatusBarLayout narrow = default!;

        await WpfThread.RunAsync(() =>
        {
            wide = LayOutTheStatusBar(1920);

            // The client width that leaves the memory about half its text: what is left of it once
            // the items on its left, its own margin and the version and copyright on the right
            // with theirs, and the bar's padding, have their room.
            double right = 1920 - wide.Legal.Left;
            narrow = LayOutTheStatusBar(wide.Memory.Left + (wide.Memory.Full / 2) + 16 + 16 + right);
        });

        Assert.InRange(narrow.Memory.Full, 1, wide.Memory.Full - 1);
        Assert.Equal(narrow.Memory.Full, narrow.Memory.Visible, 3);
        Assert.Equal(0, narrow.Hint.Visible, 3);
        Assert.Equal(wide.Pair.Full, narrow.Pair.Full, 3);
    }

    [Fact]
    public async Task R054_OnAWideWindow_TheBarIsLaidOutAsBefore()
    {
        StatusBarLayout bar = default!;

        await WpfThread.RunAsync(() => bar = LayOutTheStatusBar(1920));

        // No item cut, from the left: the pair line, the coordinates, A, B, the memory and the
        // hint, each starting 16 after the end of the one before it, the margin of the status
        // bar's texts; the version and the copyright at the right edge. The hint fills what is
        // left and trims itself there (R-054), which its width here does not tell from whole.
        StatusItem[] items = [bar.Pair, bar.Cursor, bar.Before, bar.After, bar.Memory, bar.Hint, bar.Legal];
        Assert.All(items, item => Assert.Equal(item.Full, item.Visible, 3));
        Assert.All(items, item => Assert.True(item.Full > 0));
        for (int i = 1; i < 6; i++)
        {
            Assert.Equal(items[i - 1].Left + items[i - 1].Full + 16, items[i].Left, 3);
        }

        // The bar's padding is 12.
        Assert.Equal(12, bar.Pair.Left, 3);
        Assert.Equal(1920 - 12, bar.Legal.Left + bar.Legal.Full, 3);
    }

    /// <summary>One text of the status bar after a layout: where it starts, in device-independent
    /// pixels from the window's left edge, how wide it was laid out, and how much of that width
    /// no layout clip cuts.</summary>
    private sealed record StatusItem(double Left, double Full, double Visible);

    /// <summary>The status bar's seven texts after a layout.</summary>
    private sealed record StatusBarLayout(
        StatusItem Pair, StatusItem Cursor, StatusItem Before, StatusItem After, StatusItem Memory, StatusItem Hint, StatusItem Legal);

    /// <summary>
    /// Builds the window, never shown, fills its status bar as a padded pair with the pointer on
    /// its last pixel does (the pair line of R-050's example, the read-outs at their longest), and
    /// lays the window out at a client width. Call it on the WPF test thread.
    /// </summary>
    private static StatusBarLayout LayOutTheStatusBar(double clientWidth)
    {
        var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader()));
        window.StatusPair.Text = "5938 × 3888 padded  ·  A 5938 × 3888  ·  B 5554 × 3888  ·  A 16-bit RGB  ·  B 8-bit RGB";
        window.StatusCursor.Text = "5937, 3887";
        window.StatusBefore.Text = "A 255 255 255";
        window.StatusAfter.Text = "B 255 255 255";
        window.StatusMemory.Text = "managed 2 MB, process 560 MB";

        var root = (Grid)window.Content;
        root.Measure(new Size(clientWidth, 528));
        root.Arrange(new Rect(0, 0, clientWidth, 528));
        root.UpdateLayout();

        StatusItem Item(FrameworkElement text) =>
            new(text.TranslatePoint(new Point(0, 0), root).X, text.ActualWidth, VisibleWidth(text, root));

        return new StatusBarLayout(
            Item(window.StatusPair), Item(window.StatusCursor), Item(window.StatusBefore), Item(window.StatusAfter),
            Item(window.StatusMemory), Item(window.HintText), Item(window.StatusLegal));
    }

    /// <summary>
    /// How much of an element's width is on screen: its box cut by the layout clip of the element
    /// and of each of its ancestors up to <paramref name="root"/>, and by the root's own box. WPF
    /// lays an element that got less room than it needs out at the size it needs and clips it,
    /// so its <c>ActualWidth</c> alone does not say what is seen.
    /// </summary>
    internal static double VisibleWidth(FrameworkElement element, FrameworkElement root)
    {
        var box = new Rect(0, 0, element.ActualWidth, element.ActualHeight);
        Visual current = element;
        while (true)
        {
            if (current is FrameworkElement framework && LayoutInformation.GetLayoutClip(framework) is { } clip)
            {
                box.Intersect(clip.Bounds);
            }

            if (box.IsEmpty)
            {
                return 0;
            }

            if (ReferenceEquals(current, root))
            {
                break;
            }

            var parent = (Visual)VisualTreeHelper.GetParent(current);
            box = current.TransformToAncestor(parent).TransformBounds(box);
            current = parent;
        }

        box.Intersect(new Rect(0, 0, root.ActualWidth, root.ActualHeight));
        return box.IsEmpty ? 0 : box.Width;
    }

    [Fact]
    public async Task R006_ASecondOpenWhileAPairLoads_AsksForNothing()
    {
        var dialogs = new CountingDialogs();

        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(dialogs, new ImagePairLoader(new StalledLoader()));

            // The body holds the dispatcher, so the first open is still loading, suspended at
            // its first await, when the second click comes.
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });

        Assert.Equal(1, dialogs.Asked);
    }

    /// <summary>
    /// CR-024: the overlay stops only the mouse, so Space on a focused About reached its click
    /// while a pair loaded, and the load then ended inside About's modal loop.
    /// </summary>
    [Fact]
    public async Task R072_About_WhileAPairIsBeingOpened_DoesNothing()
    {
        int shown = 0;

        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader()))
            {
                ShowAbout = () => shown++,
            };

            // The first open is still loading, suspended at its decode, when About is clicked.
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            window.AboutButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });

        Assert.Equal(0, shown);
    }

    [Fact]
    public async Task R072_About_WithNoLoadRunning_OpensTheAboutWindow()
    {
        int shown = 0;

        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader()))
            {
                ShowAbout = () => shown++,
            };
            window.AboutButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });

        Assert.Equal(1, shown);
    }

    [Fact]
    public async Task R065_ChangingImageB_ReplacesItAlone_AndKeepsTheView()
    {
        var loader = new ModeLoader(shownAsStored: true);
        var dialogs = new CountingDialogs();
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            window = new MainWindow(dialogs, new ImagePairLoader(loader));
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitForPairAsync(window);

        object? imageA = null;
        Task changed = null!;
        Task switched = null!;
        await WpfThread.RunAsync(() =>
        {
            Assert.True(window.ChangeAfterButton.IsEnabled);
            imageA = window.Compare.BeforeImage.Source;
            window.Compare.Divider.Position = 0.3;
            changed = window.ChangeImageAsync(ImageSide.B, "the test");
        });
        await changed;

        await WpfThread.RunAsync(() =>
        {
            Assert.Equal(("a.png", "c.png"), (window.BeforeName.Text, window.AfterName.Text));
            Assert.StartsWith("a.png  vs  c.png  —  ", window.Title);
            Assert.Same(imageA, window.Compare.BeforeImage.Source);
            Assert.Equal(0.3, window.Compare.Divider.Position);
            Assert.True(window.HistogramButton.IsEnabled);
        });
        Assert.Equal((1, 1), (dialogs.Asked, dialogs.AskedForOne));
        Assert.Equal(ImageSide.B, dialogs.SideAsked);
        Assert.Equal(@"C:\pair", dialogs.DirectoryAsked);
        Assert.Equal([@"C:\pair\a.png", @"C:\pair\b.png", @"C:\pair\c.png"], loader.Loaded);

        // A switch of mode after the change decodes the pair now on screen, not the old file.
        await WpfThread.RunAsync(() => switched = window.ToggleModeAsync(DisplayMode.Histogram));
        await switched;
        Assert.Equal([@"C:\pair\a.png", @"C:\pair\c.png"], loader.Loaded.Skip(3));
    }

    [Fact]
    public async Task R065_ChangingImageA_ReplacesItAlone()
    {
        var loader = new ModeLoader(shownAsStored: true);
        var dialogs = new CountingDialogs();
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            window = new MainWindow(dialogs, new ImagePairLoader(loader));
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitForPairAsync(window);

        object? imageB = null;
        Task changed = null!;
        await WpfThread.RunAsync(() =>
        {
            imageB = window.Compare.AfterImage.Source;
            changed = window.ChangeImageAsync(ImageSide.A, "the test");
        });
        await changed;

        await WpfThread.RunAsync(() =>
        {
            Assert.Equal(("c.png", "b.png"), (window.BeforeName.Text, window.AfterName.Text));
            Assert.Same(imageB, window.Compare.AfterImage.Source);
        });
        Assert.Equal(ImageSide.A, dialogs.SideAsked);
        Assert.Equal([@"C:\pair\a.png", @"C:\pair\b.png", @"C:\other\c.png"], loader.Loaded);

        // Open… then starts in the folder of the image A chosen last, the change's (R-001); the
        // open it starts is waited for, so nothing of it runs on into the next test.
        await WpfThread.RunAsync(() => window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));
        Assert.Equal(@"C:\other", dialogs.PairDirectoryAsked);
        await WaitUntilAsync(window, w => w.BeforeName.Text == "a.png", "the pair opened again");
    }

    [Fact]
    public async Task R065_CancellingTheDialog_LeavesThePairAsItWas()
    {
        var loader = new ModeLoader(shownAsStored: true);
        var dialogs = new CountingDialogs { CancelsTheChange = true };
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            window = new MainWindow(dialogs, new ImagePairLoader(loader));
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitForPairAsync(window);

        Task changed = null!;
        await WpfThread.RunAsync(() => changed = window.ChangeImageAsync(ImageSide.B, "the test"));
        await changed;

        await WpfThread.RunAsync(() => Assert.Equal(("a.png", "b.png"), (window.BeforeName.Text, window.AfterName.Text)));
        Assert.Equal(1, dialogs.AskedForOne);
        Assert.Equal([@"C:\pair\a.png", @"C:\pair\b.png"], loader.Loaded);
    }

    [Fact]
    public async Task R065_AChangeWhileAPairLoads_OrWithNoPair_AsksForNothing()
    {
        var dialogs = new CountingDialogs();

        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(dialogs, new ImagePairLoader(new StalledLoader()));

            Assert.False(window.ChangeBeforeButton.IsEnabled);
            Assert.False(window.ChangeAfterButton.IsEnabled);
            window.ChangeAfterButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

            // The open is still loading, suspended at its first await, when the change comes.
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            window.ChangeBeforeButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });

        Assert.Equal((1, 0), (dialogs.Asked, dialogs.AskedForOne));
    }

    /// <summary>
    /// CR-021 of the review of 2026-11-13. The window learnt the folder of image A only from a
    /// pair whose two dialogs were both answered, so an A picked in another folder and then a
    /// cancelled B left the next open in the old pair's folder, where R-001 says the A chosen
    /// last counts (ADR 0067).
    /// </summary>
    [Fact]
    public async Task R001_AnImageAChosen_ThenBCancelled_IsWhereTheNextOpenStarts()
    {
        var dialogs = new CancelledBDialogs();
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            window = new MainWindow(dialogs, new ImagePairLoader(new ModeLoader(shownAsStored: true)));
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitForPairAsync(window);

        // Both later opens end at their dialogs, before any await, within the click.
        await WpfThread.RunAsync(() =>
        {
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Assert.Equal(("a.png", "b.png"), (window.BeforeName.Text, window.AfterName.Text));
        });

        Assert.Equal([null, @"C:\pair", @"C:\other"], dialogs.FoldersAsked);
    }

    /// <summary>
    /// The first open picks the pair in <c>C:\pair</c>; the second picks A in <c>C:\other</c>,
    /// says so as the real dialogs do, and is cancelled at B's dialog; any later open is
    /// cancelled at A's. Keeps the folder each open's first dialog was to open in.
    /// </summary>
    private sealed class CancelledBDialogs : IFileDialogService
    {
        public List<string?> FoldersAsked { get; } = [];

        public ImagePairSelection? PickImagePair(string? initialDirectory = null, Action<string>? beforeChosen = null)
        {
            FoldersAsked.Add(initialDirectory);
            switch (FoldersAsked.Count)
            {
                case 1:
                    beforeChosen?.Invoke(@"C:\pair\a.png");
                    return new ImagePairSelection(@"C:\pair\a.png", @"C:\pair\b.png");
                case 2:
                    beforeChosen?.Invoke(@"C:\other\x.png");
                    return null;
                default:
                    return null;
            }
        }

        public string? PickImage(ImageSide side, string? initialDirectory = null) => null;
    }

    /// <summary>
    /// CR-022 of the review of 2026-11-13. An image decoded before a load failed was held by
    /// nothing, and the window released memory only when a new pair replaced one: measured on
    /// 2026-11-21, a 5938 x 3888 A kept 88 MiB through the message and the dialogs after a failed
    /// open, and after a failed change or switch for as long as the pair stayed on screen, until
    /// the next decode. The window now gives it back once the message is closed.
    /// </summary>
    [Theory]
    [InlineData("an open", "bad.png")]
    [InlineData("a change of B", "bad.png")]
    [InlineData("a switch to Histogram", "b.png")]
    public async Task R005_AFailedLoad_GivesBackWhatItDecoded_AfterTheMessage(string load, string failed)
    {
        var events = new List<string>();
        string? message = null;
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            var dialogs = new OnePairDialogs(load == "an open" ? "bad.png" : "b.png");
            window = new MainWindow(dialogs, new ImagePairLoader(new DecodeFailingLoader()))
            {
                ShowMessage = (title, text) =>
                {
                    events.Add("message");
                    message = title + ": " + text;
                },
                ReleaseImageBuffers = () => events.Add("release"),
            };
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });

        if (load != "an open")
        {
            await WaitForPairAsync(window);
            Task failing = null!;
            await WpfThread.RunAsync(() => failing = load == "a change of B"
                ? window.ChangeImageAsync(ImageSide.B, "the test")
                : window.ToggleModeAsync(DisplayMode.Histogram));
            await failing;

            // The pair on screen stays, in its mode.
            await WpfThread.RunAsync(() =>
            {
                Assert.Equal(("a.png", "b.png"), (window.BeforeName.Text, window.AfterName.Text));
                Assert.False(window.HistogramButton.IsChecked);
            });
        }
        else
        {
            // The open shows the message, releases in the same turn of the dispatcher, then asks
            // the dialogs again, which cancel, and the window closes.
            await WaitUntilAsync(window, _ => events.Count > 0, "the message was shown");
        }

        Assert.Equal(["message", "release"], events);
        Assert.Equal(
            $"Cannot compare these files: Could not read {failed}.{Environment.NewLine}The pixels are damaged.",
            message);
    }

    /// <summary>
    /// CR-022: a load that fails before any decode, here at a probe, has decoded nothing, and
    /// the window forces no collection for it.
    /// </summary>
    [Fact]
    public async Task R005_ALoadThatFailsBeforeAnyDecode_ReleasesNothing()
    {
        var events = new List<string>();
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            window = new MainWindow(new OnePairDialogs("missing.png"), new ImagePairLoader(new DecodeFailingLoader()))
            {
                ShowMessage = (_, _) => events.Add("message"),
                ReleaseImageBuffers = () => events.Add("release"),
            };
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitUntilAsync(window, _ => events.Count > 0, "the message was shown");

        Assert.Equal(["message"], events);
    }

    /// <summary>
    /// Picks <c>a.png</c> and the file named, both in <c>C:\pair</c>, at the first open and
    /// cancels every later one; picks <c>bad.png</c> for any change of one image.
    /// </summary>
    private sealed class OnePairDialogs(string after) : IFileDialogService
    {
        private int _asked;

        public ImagePairSelection? PickImagePair(string? initialDirectory = null, Action<string>? beforeChosen = null) =>
            _asked++ == 0 ? new ImagePairSelection(@"C:\pair\a.png", @"C:\pair\" + after) : null;

        public string? PickImage(ImageSide side, string? initialDirectory = null) => @"C:\pair\bad.png";
    }

    /// <summary>
    /// Probes every file as an 8 x 8 image shown as stored and decodes it so at once, but fails
    /// the probe of <c>missing.png</c>, the decode of <c>bad.png</c>, and that of <c>b.png</c>
    /// in any mode but linear.
    /// </summary>
    private sealed class DecodeFailingLoader : IImageLoader
    {
        public ImageInfo Probe(string path) => System.IO.Path.GetFileName(path) == "missing.png"
            ? throw new System.IO.FileNotFoundException("The file is not there.", path)
            : new ImageInfo(path, 8, 8, 32, ColorChannels.Rgb, IsFloat: true, ShownAsStored: true);

        public Task<LoadedImage> LoadAsync(
            string path, DisplayMode mode = DisplayMode.Linear, CancellationToken cancellationToken = default)
        {
            string name = System.IO.Path.GetFileName(path);
            if (name == "bad.png" || (name == "b.png" && mode != DisplayMode.Linear))
            {
                return Task.FromException<LoadedImage>(new System.IO.IOException("The pixels are damaged."));
            }

            var bitmap = BitmapSource.Create(8, 8, 96, 96, PixelFormats.Bgra32, null, new byte[8 * 8 * 4], 32);
            bitmap.Freeze();
            return Task.FromResult(new LoadedImage(Probe(path), bitmap, mode));
        }
    }

    /// <summary>
    /// Picks the same pair whenever it is asked, and for one image <c>c.png</c>, in another
    /// folder for A; counts the asking and keeps the folders asked for; with
    /// <see cref="CancelsTheChange"/> the dialog for one image is cancelled.
    /// </summary>
    internal sealed class CountingDialogs : IFileDialogService
    {
        public int Asked { get; private set; }

        public int AskedForOne { get; private set; }

        public ImageSide? SideAsked { get; private set; }

        public string? DirectoryAsked { get; private set; }

        public string? PairDirectoryAsked { get; private set; }

        public bool CancelsTheChange { get; init; }

        public ImagePairSelection? PickImagePair(string? initialDirectory = null, Action<string>? beforeChosen = null)
        {
            Asked++;
            PairDirectoryAsked = initialDirectory;
            return new ImagePairSelection(@"C:\pair\a.png", @"C:\pair\b.png");
        }

        public string? PickImage(ImageSide side, string? initialDirectory = null)
        {
            AskedForOne++;
            SideAsked = side;
            DirectoryAsked = initialDirectory;
            return CancelsTheChange ? null : (side == ImageSide.A ? @"C:\other\c.png" : @"C:\pair\c.png");
        }
    }

    /// <summary>Probes every file as the same small image and never finishes a decode.</summary>
    internal sealed class StalledLoader : IImageLoader
    {
        public ImageInfo Probe(string path) => new(path, 4, 4, 8, ColorChannels.Rgb);

        public Task<LoadedImage> LoadAsync(
            string path, DisplayMode mode = DisplayMode.Linear, CancellationToken cancellationToken = default) =>
            new TaskCompletionSource<LoadedImage>().Task;
    }

    [Fact]
    public async Task R113_ASwitchOfMode_DecodesThePairAgain_AndKeepsTheDivider()
    {
        var loader = new ModeLoader(shownAsStored: true);
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            window = new MainWindow(new CountingDialogs(), new ImagePairLoader(loader));
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitForPairAsync(window);

        Task switched = null!;
        await WpfThread.RunAsync(() =>
        {
            window.Compare.Divider.Position = 0.3;
            switched = window.ToggleModeAsync(DisplayMode.Histogram);
        });
        await switched;

        await WpfThread.RunAsync(() =>
        {
            Assert.Equal(0.3, window.Compare.Divider.Position);
            Assert.True(window.HistogramButton.IsChecked);
            Assert.False(window.FalseColoursButton.IsChecked);
            Assert.EndsWith("  ·  Histogram", window.StatusPair.Text);
        });
        Assert.Equal(
            [DisplayMode.Linear, DisplayMode.Linear, DisplayMode.Histogram, DisplayMode.Histogram],
            loader.Modes);
    }

    /// <summary>
    /// A held H switches once: its repeats, which come about thirty times a second, would each
    /// decode the pair again once the switch before them has ended (R-114, ADR 0044). The test
    /// calls what the key handler hands the repeat to; the F1 test presses a real repeat.
    /// </summary>
    [Fact]
    public async Task R114_AHeldModeKeySwitchesOnce_ItsRepeatsDoNothing()
    {
        var loader = new ModeLoader(shownAsStored: true);
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            window = new MainWindow(new CountingDialogs(), new ImagePairLoader(loader));
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitForPairAsync(window);

        Task switched = null!;
        await WpfThread.RunAsync(() => switched = window.OnModeKeyAsync(DisplayMode.Histogram, isRepeat: false));
        await switched;
        await WpfThread.RunAsync(() => switched = window.OnModeKeyAsync(DisplayMode.Histogram, isRepeat: true));
        await switched;
        await WpfThread.RunAsync(() => switched = window.OnModeKeyAsync(DisplayMode.Histogram, isRepeat: true));
        await switched;

        await WpfThread.RunAsync(() => Assert.True(window.HistogramButton.IsChecked));
        Assert.Equal([DisplayMode.Linear, DisplayMode.Linear, DisplayMode.Histogram, DisplayMode.Histogram], loader.Modes);
    }

    [Fact]
    public async Task R114_TheModeAlreadyShown_SwitchesBackToLinear()
    {
        var loader = new ModeLoader(shownAsStored: true);
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            window = new MainWindow(new CountingDialogs(), new ImagePairLoader(loader));
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitForPairAsync(window);

        Task switched = null!;
        await WpfThread.RunAsync(() => switched = window.ToggleModeAsync(DisplayMode.FalseColours));
        await switched;
        await WpfThread.RunAsync(() => switched = window.ToggleModeAsync(DisplayMode.FalseColours));
        await switched;

        await WpfThread.RunAsync(() =>
        {
            Assert.False(window.HistogramButton.IsChecked);
            Assert.False(window.FalseColoursButton.IsChecked);
            Assert.True(window.HistogramButton.IsEnabled);
            Assert.DoesNotContain("  ·  False colours", window.StatusPair.Text);
        });
        Assert.Equal(
            [DisplayMode.Linear, DisplayMode.Linear, DisplayMode.FalseColours, DisplayMode.FalseColours, DisplayMode.Linear, DisplayMode.Linear],
            loader.Modes);
    }

    [Fact]
    public async Task R110_APairNotShownAsStored_DisablesTheButtons_AndIgnoresTheKeys()
    {
        var loader = new ModeLoader(shownAsStored: false);
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            window = new MainWindow(new CountingDialogs(), new ImagePairLoader(loader));
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitForPairAsync(window);

        Task switched = null!;
        await WpfThread.RunAsync(() => switched = window.ToggleModeAsync(DisplayMode.Histogram));
        await switched;

        await WpfThread.RunAsync(() =>
        {
            Assert.False(window.HistogramButton.IsEnabled);
            Assert.False(window.FalseColoursButton.IsEnabled);
            Assert.False(window.HistogramButton.IsChecked);
        });
        Assert.Equal([DisplayMode.Linear, DisplayMode.Linear], loader.Modes);
    }

    /// <summary>
    /// Waits for the open the test started to put its pair on screen: the open runs on through
    /// the dispatcher once the test's body returns, so the window is looked at between pumps.
    /// </summary>
    private static Task WaitForPairAsync(MainWindow window) =>
        WaitUntilAsync(window, w => w.StatusPair.Text.Length > 0, "the pair was shown");

    /// <summary>Waits up to 5 s, between pumps of the dispatcher, for the window to satisfy a condition.</summary>
    private static async Task WaitUntilAsync(MainWindow window, Func<MainWindow, bool> condition, string what)
    {
        for (int i = 0; i < 100; i++)
        {
            bool satisfied = false;
            await WpfThread.RunAsync(() => satisfied = condition(window));
            if (satisfied)
            {
                return;
            }

            await Task.Delay(50);
        }

        Assert.Fail($"not within 5 s: {what}");
    }

    /// <summary>
    /// Probes every file as one small image, shown as stored or not, decodes it as a 2 x 2
    /// bitmap at once, and records the path and the mode of every load.
    /// </summary>
    private sealed class ModeLoader(bool shownAsStored) : IImageLoader
    {
        public List<DisplayMode> Modes { get; } = [];

        public List<string> Loaded { get; } = [];

        public ImageInfo Probe(string path) =>
            new(path, 2, 2, 32, ColorChannels.Rgb, IsFloat: shownAsStored, ShownAsStored: shownAsStored);

        public Task<LoadedImage> LoadAsync(
            string path, DisplayMode mode = DisplayMode.Linear, CancellationToken cancellationToken = default)
        {
            lock (Modes)
            {
                Modes.Add(mode);
                Loaded.Add(path);
            }

            var bitmap = BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgra32, null, new byte[16], 8);
            bitmap.Freeze();
            return Task.FromResult(new LoadedImage(Probe(path), bitmap, mode));
        }
    }

    /// <summary>
    /// CR-006 of the review of 2026-11-13. The read-out was written only when the pointer moved
    /// onto another image pixel, so under a pointer at rest a switch of display mode, or a
    /// changed image, left the values of the bitmaps that were no longer on screen.
    /// </summary>
    [Theory]
    [InlineData("a switch to Histogram", "A  90  90  90", "B  91  91  91")]
    [InlineData("image B changed", "A  35  35  35", "B  40  40  40")]
    public async Task R051_TheReadOut_FollowsWhatIsUnderARestingPointer(string change, string expectedA, string expectedB)
    {
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new LevelLoader()));

            // A size for the surface, so that a position on it is a pixel of the image.
            var root = (Grid)window.Content;
            root.Measure(new Size(768, 528));
            root.Arrange(new Rect(0, 0, 768, 528));
            root.UpdateLayout();
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitForPairAsync(window);

        (string Cursor, string A, string B) before = default;
        Task changed = null!;
        await WpfThread.RunAsync(() =>
        {
            // The pointer comes to rest on the image, once; nothing reports it again.
            window.Compare.ReportPointer(new Point(window.Compare.ActualWidth / 2, window.Compare.ActualHeight / 2));
            before = (window.StatusCursor.Text, window.StatusBefore.Text, window.StatusAfter.Text);
            changed = change == "image B changed"
                ? window.ChangeImageAsync(ImageSide.B, "the test")
                : window.ToggleModeAsync(DisplayMode.Histogram);
        });
        await changed;

        (string Cursor, string A, string B) after = default;
        await WpfThread.RunAsync(() => after = (window.StatusCursor.Text, window.StatusBefore.Text, window.StatusAfter.Text));

        Assert.Equal(("A  35  35  35", "B  36  36  36"), (before.A, before.B));
        Assert.NotEqual(string.Empty, before.Cursor);
        Assert.Equal((before.Cursor, expectedA, expectedB), after);
    }

    /// <summary>
    /// Decodes every file as an 8 x 8 image of one level, which says what was decoded: 35 for
    /// <c>a.png</c>, 36 for <c>b.png</c>, 40 for <c>c.png</c>, and 55 more in any mode but linear.
    /// </summary>
    private sealed class LevelLoader : IImageLoader
    {
        public ImageInfo Probe(string path) =>
            new(path, 8, 8, 32, ColorChannels.Rgb, IsFloat: true, ShownAsStored: true);

        public Task<LoadedImage> LoadAsync(
            string path, DisplayMode mode = DisplayMode.Linear, CancellationToken cancellationToken = default)
        {
            int level = (System.IO.Path.GetFileName(path) switch { "a.png" => 35, "b.png" => 36, _ => 40 })
                + (mode == DisplayMode.Linear ? 0 : 55);
            byte[] pixels = new byte[8 * 8 * 4];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = i % 4 == 3 ? (byte)255 : (byte)level;
            }

            var bitmap = BitmapSource.Create(8, 8, 96, 96, PixelFormats.Bgra32, null, pixels, 32);
            bitmap.Freeze();
            return Task.FromResult(new LoadedImage(Probe(path), bitmap, mode));
        }
    }

    private const string ManualPage = "https://github.com/tcarean/AstroDarkroom/wiki/ImageVisualCompare";

    /// <summary>
    /// F1, pressed wherever the focus is, and the Help button open the manual at the section of
    /// what is on screen (R-066, ADR 0056): "Opening a pair" while no pair is shown, then the
    /// section of the display mode the pair is shown in. The key goes through the window's own
    /// key handler, as the keyboard's would. The browser never starts: the address is kept.
    /// </summary>
    [Fact]
    public async Task R066_F1AndHelp_OpenTheManualAtTheSectionOfTheViewOnScreen()
    {
        var opened = new List<string>();
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new ModeLoader(shownAsStored: true)))
            {
                OpenAddress = opened.Add,
            };
            Assert.True(PressF1(window, window.Compare));
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitForPairAsync(window);
        await WpfThread.RunAsync(() => Assert.True(PressF1(window, window.Compare)));

        Task switched = null!;
        await WpfThread.RunAsync(() => switched = window.ToggleModeAsync(DisplayMode.Histogram));
        await switched;
        await WpfThread.RunAsync(() => Assert.True(PressF1(window, window.OpenButton)));

        await WpfThread.RunAsync(() => switched = window.ToggleModeAsync(DisplayMode.FalseColours));
        await switched;
        await WpfThread.RunAsync(() => window.HelpButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));

        Assert.Equal(
            [ManualPage + "#opening-a-pair", ManualPage + "#the-window", ManualPage + "#histogram", ManualPage + "#false-colours"],
            opened);
    }

    /// <summary>
    /// While the loading veil is on screen, here over a pair in Linear whose switch to Histogram
    /// is still decoding, F1 opens the section that explains the veil, not the mode's (R-066).
    /// </summary>
    [Fact]
    public async Task R066_F1UnderTheLoadingVeil_OpensOpeningAPair()
    {
        var opened = new List<string>();
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new FirstPairOnlyLoader())) { OpenAddress = opened.Add };
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitForPairAsync(window);

        await WpfThread.RunAsync(() =>
        {
            Assert.True(PressF1(window, window.Compare));

            // Never finishes: the second pair's decode stalls.
            _ = window.ToggleModeAsync(DisplayMode.Histogram);
        });
        await WpfThread.RunAsync(() => Assert.True(PressF1(window, window.Compare)));

        Assert.Equal([ManualPage + "#the-window", ManualPage + "#opening-a-pair"], opened);
    }

    /// <summary>
    /// A held F1 opens the manual once: its repeats, some thirty a second, would each open the
    /// browser again. The repeats go through the window's key handler, as the keyboard's would,
    /// so a handler that dropped the key's repeat flag would fail here.
    /// </summary>
    [Fact]
    public async Task R066_AHeldF1_OpensTheManualOnce()
    {
        var opened = new List<string>();
        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader())) { OpenAddress = opened.Add };
            Assert.True(PressF1(window, window.Compare));
            Assert.True(PressF1(window, window.Compare, isRepeat: true));
            Assert.True(PressF1(window, window.Compare, isRepeat: true));
        });

        Assert.Equal([ManualPage + "#opening-a-pair"], opened);
    }

    /// <summary>
    /// A modifier held on the PC while the tests run, here Shift marked down in the test thread's
    /// own key state (no key is sent), leaves a test's F1 as pressed with no key held: the press
    /// reads the keys the test holds, not the PC's (R-066, ADR 0081). The test reads
    /// <c>Keyboard.Modifiers</c> once, to check that the mark took.
    /// </summary>
    [Fact]
    public async Task R066_AModifierHeldOnThePc_LeavesF1AsWithNoKeyHeld()
    {
        var opened = new List<string>();
        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader())) { OpenAddress = opened.Add };
            using (HeldOnThisThread(VkShift, VkLeftShift))
            {
                Assert.Equal(ModifierKeys.Shift, Keyboard.Modifiers);
                Assert.True(PressF1(window, window.Compare));
            }
        });

        Assert.Equal([ManualPage + "#opening-a-pair"], opened);
    }

    /// <summary>
    /// F1 with Shift, Ctrl, Alt or Windows held, through the window's own key handler, is not
    /// taken and opens nothing; on the same window, with no key held, it opens the manual
    /// (R-066). The keys held are the test's, through the window's <c>ReadModifiers</c> (ADR 0081).
    /// </summary>
    /// <param name="held">The modifier key held with F1.</param>
    [Theory]
    [InlineData(ModifierKeys.Shift)]
    [InlineData(ModifierKeys.Control)]
    [InlineData(ModifierKeys.Alt)]
    [InlineData(ModifierKeys.Windows)]
    public async Task R066_F1WithAModifierHeld_OpensNothing(ModifierKeys held)
    {
        var opened = new List<string>();
        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader())) { OpenAddress = opened.Add };

            Assert.False(PressF1(window, window.Compare, held: held));
            Assert.Empty(opened);

            Assert.True(PressF1(window, window.Compare));
        });

        Assert.Equal([ManualPage + "#opening-a-pair"], opened);
    }

    /// <summary>
    /// The Help button is the drawn icon, a disc of the accent colour, then the word, with its
    /// tooltip and its automation name, between Open… and About; the tooltip is dark, the
    /// theme's own style, not WPF's light one (ADR 0018).
    /// </summary>
    [Fact]
    public async Task R066_TheHelpButton_ShowsTheDrawnIconAndTheWord_BetweenOpenAndAbout()
    {
        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader()));

            var content = Assert.IsType<StackPanel>(window.HelpButton.Content);
            Image icon = Assert.IsType<Image>(content.Children[0]);
            Assert.Same(window.HelpText, content.Children[1]);
            Assert.Equal("Help", window.HelpText.Text);
            Assert.Equal((16.0, 16.0), (icon.Width, icon.Height));
            var drawing = Assert.IsType<DrawingGroup>(Assert.IsType<DrawingImage>(icon.Source).Drawing);
            var disc = Assert.IsType<GeometryDrawing>(drawing.Children[0]);
            Assert.IsType<EllipseGeometry>(disc.Geometry);
            Assert.Equal(Color.FromRgb(0x3F, 0xE0, 0xC8), Assert.IsType<SolidColorBrush>(disc.Brush).Color);

            Assert.Equal("The manual, at the section about what is on screen (F1)", window.HelpButton.ToolTip);
            Assert.Equal("Help", System.Windows.Automation.AutomationProperties.GetName(window.HelpButton));
            int at = window.Toolbar.Children.IndexOf(window.HelpButton);
            Assert.Same(window.OpenButton, window.Toolbar.Children[at - 1]);
            Assert.Same(window.AboutButton, window.Toolbar.Children[at + 1]);

            var tip = Assert.IsType<Style>(window.TryFindResource(typeof(ToolTip)));
            Setter background = tip.Setters.OfType<Setter>().Single(s => s.Property == Control.BackgroundProperty);
            Assert.Equal(Color.FromRgb(0x23, 0x27, 0x2E), Assert.IsType<SolidColorBrush>(background.Value).Color);
        });
    }

    /// <summary>
    /// CR-012 of the review of 2026-11-13: from 100 % up the image's bottom-left corner can only
    /// be brought under the minimap, and its top-right corner under the zoom badge. M takes both
    /// off the image and puts them back (R-067, ADR 0059); what is not over a corner stays.
    /// </summary>
    [Fact]
    public async Task R067_M_HidesTheMinimapAndTheZoomBadge_AndShowsThemAgain()
    {
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new ModeLoader(shownAsStored: true)));
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitForPairAsync(window);

        await WpfThread.RunAsync(() =>
        {
            Assert.Equal(Visibility.Visible, window.Compare.Minimap.Visibility);
            Assert.Equal(Visibility.Visible, window.Compare.ZoomBadge.Visibility);

            Assert.True(Press(window, window.Compare, Key.M));

            Assert.True(window.Compare.OverlaysHidden);
            Assert.Equal(Visibility.Collapsed, window.Compare.Minimap.Visibility);
            Assert.Equal(Visibility.Collapsed, window.Compare.ZoomBadge.Visibility);
            Assert.Equal(Visibility.Visible, window.Compare.DividerLine.Visibility);
            Assert.Equal(Visibility.Visible, window.Compare.DividerHandle.Visibility);

            Assert.True(Press(window, window.Compare, Key.M));

            Assert.False(window.Compare.OverlaysHidden);
            Assert.Equal(Visibility.Visible, window.Compare.Minimap.Visibility);
            Assert.Equal(Visibility.Visible, window.Compare.ZoomBadge.Visibility);
        });
    }

    /// <summary>
    /// A mode switch and a new pair both show the minimap anew with another thumbnail
    /// (<c>MinimapView.Show</c>); what M hid stays hidden through both (R-067).
    /// </summary>
    [Fact]
    public async Task R067_TheHiddenOverlays_StayHiddenThroughAModeSwitchAndANewPair()
    {
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new ModeLoader(shownAsStored: true)));
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitForPairAsync(window);

        Task switched = null!;
        await WpfThread.RunAsync(() =>
        {
            window.OnOverlaysKey(isRepeat: false);
            switched = window.ToggleModeAsync(DisplayMode.Histogram);
        });
        await switched;

        await WpfThread.RunAsync(() =>
        {
            Assert.True(window.HistogramButton.IsChecked);
            Assert.Equal(Visibility.Collapsed, window.Compare.Minimap.Visibility);
            Assert.Equal(Visibility.Collapsed, window.Compare.ZoomBadge.Visibility);

            window.StatusPair.Text = string.Empty;
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitForPairAsync(window);

        await WpfThread.RunAsync(() =>
        {
            Assert.Equal(Visibility.Collapsed, window.Compare.Minimap.Visibility);
            Assert.Equal(Visibility.Collapsed, window.Compare.ZoomBadge.Visibility);

            window.OnOverlaysKey(isRepeat: false);

            Assert.Equal(Visibility.Visible, window.Compare.Minimap.Visibility);
            Assert.Equal(Visibility.Visible, window.Compare.ZoomBadge.Visibility);
        });
    }

    /// <summary>
    /// A held M hides once: its repeats, some thirty a second, would flicker the minimap and
    /// leave it shown or hidden by chance (R-067). The repeats go through the window's key
    /// handler, as the keyboard's would.
    /// </summary>
    [Fact]
    public async Task R067_AHeldM_ActsOnce()
    {
        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader()));

            Assert.True(Press(window, window.Compare, Key.M));
            Assert.True(window.Compare.OverlaysHidden);

            // After each repeat, not at the end only: two repeats that acted would cancel out.
            Assert.True(Press(window, window.Compare, Key.M, isRepeat: true));
            Assert.True(window.Compare.OverlaysHidden);
            Assert.True(Press(window, window.Compare, Key.M, isRepeat: true));
            Assert.True(window.Compare.OverlaysHidden);
        });
    }

    /// <summary>
    /// A modifier held on the PC while the tests run, here Shift marked down in the test thread's
    /// own key state (no key is sent), leaves a test's M as pressed with no key held: the press
    /// reads the keys the test holds, not the PC's (R-067, ADR 0081). The test reads
    /// <c>Keyboard.Modifiers</c> once, to check that the mark took.
    /// </summary>
    [Fact]
    public async Task R067_AModifierHeldOnThePc_LeavesMAsWithNoKeyHeld()
    {
        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader()));
            using (HeldOnThisThread(VkShift, VkLeftShift))
            {
                Assert.Equal(ModifierKeys.Shift, Keyboard.Modifiers);
                Assert.True(Press(window, window.Compare, Key.M));
            }

            Assert.True(window.Compare.OverlaysHidden);
        });
    }

    /// <summary>
    /// M with Shift, Ctrl, Alt or Windows held, through the window's own key handler, is not
    /// taken and hides nothing; on the same window, with no key held, it hides the minimap and
    /// the zoom badge (R-067). The keys held are the test's, through the window's
    /// <c>ReadModifiers</c> (ADR 0081).
    /// </summary>
    /// <param name="held">The modifier key held with M.</param>
    [Theory]
    [InlineData(ModifierKeys.Shift)]
    [InlineData(ModifierKeys.Control)]
    [InlineData(ModifierKeys.Alt)]
    [InlineData(ModifierKeys.Windows)]
    public async Task R067_MWithAModifierHeld_HidesNothing(ModifierKeys held)
    {
        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader()));

            Assert.False(Press(window, window.Compare, Key.M, held: held));
            Assert.False(window.Compare.OverlaysHidden);

            Assert.True(Press(window, window.Compare, Key.M));
            Assert.True(window.Compare.OverlaysHidden);
        });
    }

    /// <summary>
    /// With no pair on the surface there is no minimap to show: M pressed twice then leaves it
    /// as it was, not shown empty (R-067).
    /// </summary>
    [Fact]
    public async Task R067_WithNoPair_MShowsNoEmptyMinimap()
    {
        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader()));

            window.OnOverlaysKey(isRepeat: false);
            window.OnOverlaysKey(isRepeat: false);

            Assert.False(window.Compare.OverlaysHidden);
            Assert.Equal(Visibility.Collapsed, window.Compare.Minimap.Visibility);
        });
    }

    /// <summary>
    /// A cleanup item of the review of 2026-11-13: Ctrl+O was any chord that held Ctrl, so
    /// Ctrl+Shift+O and AltGr+O, which Windows gives as Ctrl and Alt, opened a pair too, where
    /// H and F ask for no modifier at all. The window hands what <c>ReadModifiers</c> gives to
    /// this check, which is called here with each set of modifiers directly (ADR 0081).
    /// </summary>
    [Theory]
    [InlineData(Key.O, ModifierKeys.Control, true)]
    [InlineData(Key.O, ModifierKeys.Control | ModifierKeys.Shift, false)]
    [InlineData(Key.O, ModifierKeys.Control | ModifierKeys.Alt, false)]
    [InlineData(Key.O, ModifierKeys.Control | ModifierKeys.Windows, false)]
    [InlineData(Key.O, ModifierKeys.None, false)]
    [InlineData(Key.O, ModifierKeys.Shift, false)]
    [InlineData(Key.P, ModifierKeys.Control, false)]
    public void R063_CtrlO_OpensAPairWithCtrlAlone(Key key, ModifierKeys modifiers, bool opens)
    {
        Assert.Equal(opens, MainWindow.IsOpenChord(key, modifiers));
    }

    /// <summary>
    /// CR-014 of the review of 2026-11-13. The surface left Up and Down to WPF, whose arrow-key
    /// navigation, which runs for a key-down nothing handled, then moved the keyboard focus from
    /// the surface to a toolbar button (<c>Change A…</c>, by <c>PredictFocus</c> on the real
    /// window, 2026-11-21), where the surface's shortcuts no longer work. Tab is still WPF's,
    /// so the buttons can be reached.
    /// </summary>
    [Theory]
    [InlineData(Key.Up)]
    [InlineData(Key.Down)]
    public async Task R063_UpAndDown_AreTakenByTheSurface_SoTheFocusStaysOnIt(Key key)
    {
        bool arrowHandled = false;
        bool tabHandled = true;

        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader()));

            arrowHandled = KeyDown(window.Compare, key);
            tabHandled = KeyDown(window.Compare, Key.Tab);
        });

        Assert.True(arrowHandled);
        Assert.False(tabHandled);
    }

    /// <summary>
    /// CR-014, its second half. The surface took the focus in its handler of a press, which WPF
    /// does not call for a press something inside has handled: the minimap handles its own, and
    /// a scrollbar's thumb its own. With the focus on a toolbar button, reached by Tab, a drag
    /// in the minimap or of a thumb left it there.
    /// </summary>
    [Theory]
    [InlineData("the image")]
    [InlineData("the minimap")]
    [InlineData("the vertical scrollbar's thumb")]
    [InlineData("the horizontal scrollbar's thumb")]
    public async Task R063_APressAnywhereOnTheSurface_GivesItTheFocus(string where)
    {
        object? surface = null;
        object? before = "not read";
        object? after = null;
        bool pressHandledInside = false;

        await WpfThread.RunAsync(() =>
        {
            var window = new MainWindow(new CountingDialogs(), new ImagePairLoader(new StalledLoader()));
            UIElement target = where switch
            {
                "the image" => window.Compare,
                "the minimap" => window.Compare.Minimap,
                "the vertical scrollbar's thumb" => ThumbOf(window.Compare.VerticalBar),
                _ => ThumbOf(window.Compare.HorizontalBar),
            };

            surface = window.Compare;
            before = FocusManager.GetFocusedElement(window);

            // As the mouse does it: the press goes from the window down to the element under the
            // pointer, then back up, and each element on the way sees it as a left press.
            target.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.PreviewMouseDownEvent });
            var down = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.MouseDownEvent };
            target.RaiseEvent(down);
            pressHandledInside = down.Handled;

            // The window has no handle, so this is the logical focus of the window's scope, which
            // Focus() sets only while nothing has it; the keyboard focus follows it in the
            // running application (ADR 0032).
            after = FocusManager.GetFocusedElement(window);
            (target as Thumb)?.CancelDrag();
        });

        Assert.Null(before);
        Assert.Same(surface, after);

        // The minimap and the thumbs do handle their own press: the case the fix is for. The
        // image is the control: its press reached the surface's own handler before the fix too.
        if (where != "the image")
        {
            Assert.True(pressHandledInside);
        }
    }

    /// <summary>The thumb of one of the surface's scrollbars, whose template is applied first: a
    /// bar never laid out has none yet.</summary>
    private static Thumb ThumbOf(ScrollBar bar)
    {
        bar.ApplyTemplate();
        return ((Track)bar.Template.FindName("PART_Track", bar)).Thumb;
    }

    /// <summary>Raises a key-down of <paramref name="key"/>, without a modifier, on
    /// <paramref name="target"/>, on its way back up from the element, where a control's own
    /// handler takes it; returns whether something handled it.</summary>
    private static bool KeyDown(UIElement target, Key key)
    {
        var e = new KeyEventArgs(Keyboard.PrimaryDevice, new KeySource(), 0, key) { RoutedEvent = Keyboard.KeyDownEvent };
        target.RaiseEvent(e);
        return e.Handled;
    }

    /// <summary>Raises a key-down of F1 on <paramref name="target"/>, as <see cref="Press"/>
    /// does.</summary>
    private static bool PressF1(MainWindow window, UIElement target, bool isRepeat = false, ModifierKeys held = ModifierKeys.None) =>
        Press(window, target, Key.F1, isRepeat, held);

    /// <summary>Raises a key-down of <paramref name="key"/> on <paramref name="target"/>, inside
    /// <paramref name="window"/>, as the keyboard would with the focus there, a repeat of a held
    /// key when asked; returns whether something handled it. The modifier keys held are the
    /// test's, <paramref name="held"/>, set on the window's <c>ReadModifiers</c>, never the PC's
    /// keyboard, which a person or another program may hold while the tests run
    /// (ADR 0081).</summary>
    private static bool Press(MainWindow window, UIElement target, Key key, bool isRepeat = false, ModifierKeys held = ModifierKeys.None)
    {
        window.ReadModifiers = () => held;
        var e = new KeyEventArgs(Keyboard.PrimaryDevice, new KeySource(), 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        if (isRepeat)
        {
            // WPF marks a repeat from the keyboard's state, through a member of its own; the test
            // marks it the same way.
            typeof(KeyEventArgs)
                .GetMethod("SetRepeat", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .Invoke(e, [true]);
        }

        target.RaiseEvent(e);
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
    /// reads, as a key held on the PC would (measured on 2026-11-25: Shift so marked on the test
    /// thread reads <c>Shift</c> and stays so); no key is sent, so nothing else on the desktop
    /// sees it. Every other modifier is marked up, so that a modifier someone holds on the PC is
    /// not in the state (not measured with a real key held); one that goes down or up between the
    /// mark and the test's read still reaches it. Disposing puts the state as it was back.
    /// </summary>
    /// <param name="virtualKeys">The virtual-key codes to mark down.</param>
    /// <returns>What puts the thread's key state back when disposed.</returns>
    private static IDisposable HeldOnThisThread(params byte[] virtualKeys)
    {
        var saved = new byte[256];
        Assert.True(GetKeyboardState(saved));
        var held = (byte[])saved.Clone();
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

    [DllImport("user32.dll")]
    private static extern bool GetKeyboardState(byte[] keyState);

    [DllImport("user32.dll")]
    private static extern bool SetKeyboardState(byte[] keyState);

    /// <summary>Puts a thread's saved key state back (<see cref="HeldOnThisThread"/>).</summary>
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

    /// <summary>
    /// Decodes the first pair at once, as <see cref="ModeLoader"/> does, and never finishes a
    /// later decode, so the load after the first stays behind the loading veil.
    /// </summary>
    private sealed class FirstPairOnlyLoader : IImageLoader
    {
        private readonly ModeLoader _first = new(shownAsStored: true);
        private int _loads;

        public ImageInfo Probe(string path) => _first.Probe(path);

        public Task<LoadedImage> LoadAsync(
            string path, DisplayMode mode = DisplayMode.Linear, CancellationToken cancellationToken = default) =>
            Interlocked.Increment(ref _loads) <= 2
                ? _first.LoadAsync(path, mode, cancellationToken)
                : new TaskCompletionSource<LoadedImage>().Task;
    }

    [Fact]
    public async Task R114_AToggleFlippedByItsOwnClick_IsPutBackWhenTheSwitchIsRefused()
    {
        // A ToggleButton flips IsChecked before it raises Click; on a pair that allows no mode
        // the switch is refused, and the toggle must not stay lit for a mode not shown.
        var loader = new ModeLoader(shownAsStored: false);
        MainWindow window = null!;
        await WpfThread.RunAsync(() =>
        {
            window = new MainWindow(new CountingDialogs(), new ImagePairLoader(loader));
            window.OpenButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        await WaitForPairAsync(window);

        Task switched = null!;
        await WpfThread.RunAsync(() =>
        {
            window.HistogramButton.IsChecked = true;
            switched = window.ToggleModeAsync(DisplayMode.Histogram);
        });
        await switched;

        await WpfThread.RunAsync(() => Assert.False(window.HistogramButton.IsChecked));
        Assert.Equal([DisplayMode.Linear, DisplayMode.Linear], loader.Modes);
    }
}
