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

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using PhotoRenamer.Core;
using PhotoRenamer.Tests;

namespace PhotoRenamer.Wpf.Tests;

/// <summary>
/// The window's start (R-001), its size on its screen (R-012) and its close during a rename
/// (R-008). No test shows a window or a dialog: the folder dialog is replaced by an answer.
/// </summary>
[Collection("window")]
public class StartAndCloseTests
{
    private readonly StaFixture _sta;

    public StartAndCloseTests(StaFixture sta) => _sta = sta;

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

    // ---------------------------------------------------------------- the command line

    /// <summary>The example of R-001, and the folder on either side of <c>--lang</c>.</summary>
    [Fact]
    public void R001_TheCommandLineGivesTheFolderAndTheLanguage()
    {
        using var ws = new TempWorkspace();
        string folder = ws.FilePath("Vacanta august");
        Directory.CreateDirectory(folder);

        Assert.Equal(new StartArgs(UiLanguage.Romanian, null, folder), App.Parse([folder, "--lang", "ro"]));
        Assert.Equal(new StartArgs(UiLanguage.Romanian, null, folder), App.Parse(["--lang=RO", folder]));
        Assert.Equal(new StartArgs(UiLanguage.English, null, folder), App.Parse([folder]));
        Assert.Equal(new StartArgs(UiLanguage.English, null, null), App.Parse([]));
        Assert.Equal("language ro, folder from the command line: " + folder, App.StartLine(App.Parse([folder, "--lang", "ro"])));
        Assert.Equal("language en, folder from the command line: none", App.StartLine(App.Parse([])));
    }

    /// <summary>An argument that is not an existing folder is ignored: a missing one, a file.</summary>
    [Fact]
    public void R001_AnArgumentThatIsNoFolderIsIgnored()
    {
        using var ws = new TempWorkspace();
        string file = ws.WriteFile("a.jpg", [1]);

        Assert.Null(App.Parse([ws.FilePath("gone"), file, "--dry-run"]).Folder);
        Assert.Equal(ws.Dir, App.Parse([ws.FilePath("gone"), file, ws.Dir]).Folder);
    }

    /// <summary>A <c>--lang</c> value is never the folder, even when it is one that exists.</summary>
    [Fact]
    public void R011_ABadLanguageIsKeptToBeSaid_AndTheWindowIsEnglish()
    {
        using var ws = new TempWorkspace();

        Assert.Equal(new StartArgs(UiLanguage.English, "fr", ws.Dir), App.Parse([ws.Dir, "--lang", "fr"]));
        Assert.Equal(new StartArgs(UiLanguage.English, ws.Dir, null), App.Parse(["--lang", ws.Dir]));
        Assert.Equal(new StartArgs(UiLanguage.English, "", null), App.Parse(["--lang"]));
    }

    // ---------------------------------------------------------------- the dialog

    [Fact]
    public Task R001_WithoutAFolderTheDialogOpensByItself_AndItsFolderIsRead()
        => _sta.InvokeAsync(async () =>
        {
            using var ws = new TempWorkspace();
            MockupFolder.WriteTo(ws);
            var vm = new MainViewModel();
            var window = new MainWindow(vm);
            var startedAt = new List<string?>();
            window.AskForFolder = (_, at) =>
            {
                startedAt.Add(at);
                return ws.Dir;
            };

            window.Start(null);
            await Until(() => vm.Screen == Screen.List);

            Assert.Equal([null], startedAt);
            Assert.Equal((ws.Dir, 31), (vm.FolderText, vm.Rows.Count));
            // The button asks again, from the folder chosen.
            Click(window.ChooseButton);
            Assert.Equal([null, ws.Dir], startedAt);
        });

    [Fact]
    public Task R001_AFolderOnTheCommandLineIsOpenedWithoutTheDialog()
        => _sta.InvokeAsync(async () =>
        {
            using var ws = new TempWorkspace();
            MockupFolder.WriteTo(ws);
            var vm = new MainViewModel();
            var window = new MainWindow(vm) { AskForFolder = (_, _) => throw new InvalidOperationException("no dialog here") };

            window.Start(ws.Dir);
            await Until(() => vm.Screen == Screen.List);

            Assert.Equal(27, vm.Rows.Count(r => r.IsRenamed));
        });

    /// <summary>A cancelled dialog leaves what was there: the invitation at start, the list later.</summary>
    [Fact]
    public Task R001_ACancelledDialogChangesNothing()
        => _sta.InvokeAsync(async () =>
        {
            var vm = new MainViewModel { ReadFolder = (_, _, _) => MockupFolder.InMemory() };
            var window = new MainWindow(vm) { AskForFolder = (_, _) => null };

            window.Start(null);
            Assert.Equal((Screen.Start, "(niciunul ales)", true), (vm.Screen, vm.FolderText, window.ChooseButton.IsEnabled));

            await vm.Open(@"E:\Poze");
            Click(window.ChooseButton);
            Assert.Equal((Screen.List, @"E:\Poze"), (vm.Screen, vm.FolderText));
        });

    /// <summary>The top bar's button works at all times except while the program reads or renames.</summary>
    [Fact]
    public Task R001_TheChooseButtonIsOffOnlyWhileTheProgramReadsOrRenames()
        => _sta.InvokeAsync(async () =>
        {
            using var go = new ManualResetEventSlim();
            var vm = new MainViewModel
            {
                ReadFolder = (_, _, _) =>
                {
                    go.Wait(TimeSpan.FromSeconds(20), CancellationToken.None);
                    return MockupFolder.InMemory();
                },
            };
            var window = new MainWindow(vm);
            Rendered.Render(window, 1100, 700);
            Assert.True(window.ChooseButton.IsEnabled);

            Task opening = vm.Open(@"E:\Poze");
            Assert.False(window.ChooseButton.IsEnabled);
            Assert.True(window.AboutButton.IsEnabled);
            // A second folder while the first is read is not taken.
            await vm.Open(@"E:\Altele");
            Assert.Equal(@"E:\Poze", vm.FolderText);
            go.Set();
            await opening;
            Assert.True(window.ChooseButton.IsEnabled);

            go.Reset();
            vm.RenamePhotos = (plan, _, _) =>
            {
                go.Wait(TimeSpan.FromSeconds(20), CancellationToken.None);
                return new RenameResult(plan.Folder, [], putBack: false);
            };
            Click(window.RenameButton);
            Assert.True(vm.IsRunning);
            Assert.False(window.ChooseButton.IsEnabled);
            Assert.False(window.RenameButton.IsEnabled);
            go.Set();
            await Until(() => vm.Screen == Screen.Done);
            Assert.True(window.ChooseButton.IsEnabled);
        });

    // ---------------------------------------------------------------- the size

    [Fact]
    public void R012_TheWindowOpensAt1100By700CentredAndGoesDownTo900By560()
        => _sta.Invoke(() =>
        {
            var window = new MainWindow(new MainViewModel());

            Assert.Equal((1100.0, 700.0, 900.0, 560.0), (window.Width, window.Height, window.MinWidth, window.MinHeight));
            Assert.Equal(WindowStartupLocation.CenterScreen, window.WindowStartupLocation);
        });

    /// <summary>On a screen smaller than the window it is as large as the work area, even under its
    /// minimum, and starts where the area does; where it fits it is not touched.</summary>
    [Theory]
    [InlineData(0, 0, 1920, 1040, 410, 170, 1100, 700)]
    [InlineData(0, 0, 1093, 582, 0, 0, 1093, 582)]
    [InlineData(-1280, 40, 800, 500, -1280, 40, 800, 500)]
    public void R012_TheWindowIsAtMostAsLargeAsItsScreensWorkArea(double left, double top, double width, double height, double atLeft, double atTop, double wide, double tall)
        => _sta.Invoke(() =>
        {
            // Where Windows' centring puts a window of the size asked.
            var window = new MainWindow(new MainViewModel()) { Left = left + (width - 1100) / 2, Top = top + (height - 700) / 2 };

            window.FitInto(new Rect(left, top, width, height));

            Assert.Equal((atLeft, atTop, wide, tall), (window.Left, window.Top, window.Width, window.Height));
            Assert.True(window.MinWidth <= width && window.MinHeight <= height);
        });

    [Theory]
    [InlineData(100, 700, 0, 1040, 100)]    // it fits
    [InlineData(-20, 700, 0, 1040, 0)]      // past the first edge
    [InlineData(500, 700, 0, 1040, 340)]    // past the last edge
    [InlineData(100, 1200, 40, 1000, 40)]   // larger than the area
    public void R012_WindowFitKeepsAnEdgeInsideTheArea(double start, double size, double areaStart, double areaSize, double expected)
        => Assert.Equal(expected, WindowFit.Start(start, size, areaStart, areaSize));

    // ---------------------------------------------------------------- the close

    /// <summary>
    /// A close during a rename waits for the photo in hand, with its <c>.xmp</c> file, leaves the
    /// rest, takes no more input meanwhile, and then the window closes by itself, once. The rename is
    /// held as its second photo ends; a stop inside a photo is RenamerTests' to see.
    /// </summary>
    [Fact]
    public Task R008_ACloseDuringARenameFinishesThePhotoInHandThenCloses()
        => _sta.InvokeAsync(async () =>
        {
            using var ws = new TempWorkspace();
            foreach (string name in "a.jpg b.jpg c.jpg".Split(' '))
            {
                ws.WriteFile(name, PhotoFiles.Jpeg("2026:08:12 23:50:00"));
            }

            ws.WriteFile("b.jpg.xmp", [1]);
            using var held = new ManualResetEventSlim();
            using var go = new ManualResetEventSlim();
            var vm = new MainViewModel();
            vm.RenamePhotos = (plan, _, stop) => Renamer.Rename(plan, new Told(p =>
            {
                if (p.Done == 2)
                {
                    held.Set();
                    Assert.True(go.Wait(TimeSpan.FromSeconds(20), CancellationToken.None), "the close never came");
                }
            }), stop);
            var window = new MainWindow(vm);
            int closed = 0;
            window.Closed += (_, _) => closed++;
            await vm.Open(ws.Dir);

            Task renaming = vm.Rename();
            await Until(() => held.IsSet);
            window.Close();
            window.Close();
            Assert.Equal((0, false), (closed, window.IsEnabled));
            go.Set();
            await renaming;

            Assert.Equal(1, closed);
            Assert.Equal(["20260812_a.jpg", "20260812_b.jpg", "20260812_b.jpg.xmp", "c.jpg"],
                         Directory.GetFiles(ws.Dir).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        });

    /// <summary>A close while photos are only read closes at once and stops the reading.</summary>
    [Fact]
    public Task R008_ACloseDuringAReadingClosesAtOnce()
        => _sta.InvokeAsync(async () =>
        {
            CancellationToken seen = default;
            using var reading = new ManualResetEventSlim();
            var vm = new MainViewModel
            {
                ReadFolder = (_, _, stop) =>
                {
                    seen = stop;
                    reading.Set();
                    stop.WaitHandle.WaitOne(TimeSpan.FromSeconds(20));
                    stop.ThrowIfCancellationRequested();
                    return MockupFolder.InMemory();
                },
            };
            var window = new MainWindow(vm);
            int closed = 0;
            window.Closed += (_, _) => closed++;

            Task opening = vm.Open(@"E:\Poze");
            await Until(() => reading.IsSet);
            window.Close();

            Assert.Equal(1, closed);
            Assert.True(seen.IsCancellationRequested);
            await opening;
            Assert.False(vm.IsRunning);
        });

    [Fact]
    public void ACloseWithNothingInFlightClosesAtOnce()
        => _sta.Invoke(() =>
        {
            var window = new MainWindow(new MainViewModel());
            int closed = 0;
            window.Closed += (_, _) => closed++;

            window.Close();

            Assert.Equal(1, closed);
        });

    private sealed class Told(Action<PhotoProgress> told) : IProgress<PhotoProgress>
    {
        public void Report(PhotoProgress value) => told(value);
    }

    private static async Task Until(Func<bool> condition)
    {
        for (int i = 0; i < 1000 && !condition(); i++)
        {
            await Task.Delay(10);
        }

        Assert.True(condition(), "the state did not come up");
    }
}
