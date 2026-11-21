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

// AutomationTreeTests.cs - the window's controls are in the UI Automation tree, the one a screen
// reader and every UI Automation client walk, and putting them there leaves the keyboard focus
// where a click puts it (R-157).
//
// WPF builds that tree from automation peers, and the peers are asked here directly, in process:
// a client in another process is answered by the same peers.

using AstroPhotoAnalyzer.Tests;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;

namespace AstroPhotoAnalyzer.Wpf.Tests;

[Collection("fereastra")]
public class AutomationTreeTests
{
    readonly StaFixture _sta;

    public AutomationTreeTests(StaFixture sta) => _sta = sta;

    static IEnumerable<AutomationPeer> Descendants(AutomationPeer peer)
    {
        foreach (AutomationPeer child in peer.GetChildren() ?? new List<AutomationPeer>())
        {
            yield return child;
            foreach (AutomationPeer below in Descendants(child)) yield return below;
        }
    }

    static IEnumerable<DependencyObject> VisualDescendants(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);
            yield return child;
            foreach (DependencyObject below in VisualDescendants(child)) yield return below;
        }
    }

    /// <summary>
    /// CR-018: the first screen said the tool "writes no file to send to the lab", from before
    /// the curve's FITS, the paper fit's FITS or TIFF and the crop. It says what is true of
    /// all three: a new file only on request, the opened image never changed.
    /// </summary>
    [Theory]
    [InlineData(true, "An already stretched TIFF, PNG or FITS - what you would export from Siril for print. The tool measures and recommends; it writes a new file only when you ask for one, and never changes the image you open.")]
    [InlineData(false, "TIFF, PNG sau FITS deja stretch-uit - ce ai exporta din Siril pentru print. Unealta masoara si recomanda; scrie un fisier nou doar cand i-l ceri, iar imaginea deschisa nu o modifica niciodata.")]
    public void R110_TheFirstScreenSaysAFileIsWrittenOnlyOnRequest(bool english, string expected)
    {
        _sta.Invoke(() =>
        {
            using IDisposable scope = Tr.Use(english ? UiLanguage.English : UiLanguage.Romanian);
            var window = new MainWindow { DataContext = new MainViewModel() };
            try
            {
                Assert.Equal(expected, ((TextBlock)window.FindName("PlaceholderText")).Text);
            }
            finally
            {
                window.DataContext = null;
            }
        });
    }

    /// <summary>
    /// CR-009: the placeholder's "Open image..." button, visible while a run lasts, had no
    /// IsEnabled; the busy overlay stops the mouse and not the keyboard, so Space on the button
    /// that kept the focus opened the dialog again during the run. Both buttons follow the run.
    /// </summary>
    [Fact]
    public async Task R110_BothOpenButtonsAreDisabledWhileARunLasts()
    {
        using var ws = new TempWorkspace();
        Raster r = Scenes.CleanSky();
        string tif = ws.WriteFile("a.tif", TiffTestData.Build16Rgb(r.W, r.H, (x, y, c) => RasterOps.Level16(r.At(c, y, x)), IccTestData.V4("sRGB IEC61966-2.1")));
        var vm = new MainViewModel();

        await _sta.InvokeAsync(async () =>
        {
            var window = new MainWindow { DataContext = vm };
            try
            {
                var content = (FrameworkElement)window.Content;
                content.Measure(new Size(1400, 860)); content.Arrange(new Rect(0, 0, 1400, 860)); content.UpdateLayout();
                var top = (Button)window.FindName("OpenButton");
                var placeholder = (Button)window.FindName("PlaceholderOpenButton");
                Assert.True(top.IsEnabled);
                Assert.True(placeholder.IsEnabled);

                Task run = vm.OpenAsync(tif);
                Assert.True(vm.IsBusy);
                content.UpdateLayout();
                Assert.False(top.IsEnabled);
                Assert.False(placeholder.IsEnabled);

                await run;
                Assert.True(vm.HasResult, vm.Error);
                content.UpdateLayout();
                Assert.True(top.IsEnabled);
                Assert.True(placeholder.IsEnabled);
                await vm.CurvesComputation;
            }
            finally
            {
                window.DataContext = null;
            }
        });
    }

    /// <summary>
    /// CR-014: "Save the report..." is bound to CanSave, which only HasResult announced, and a
    /// run sets HasResult while it is still busy; the end of the run announced nothing for it,
    /// so the button read false once and stayed grey after every analysis.
    /// </summary>
    [Fact]
    public async Task R110_TheSaveButtonIsEnabledOnceARunHasEndedWithAResult()
    {
        using var ws = new TempWorkspace();
        Raster r = Scenes.CleanSky();
        string tif = ws.WriteFile("a.tif", TiffTestData.Build16Rgb(r.W, r.H, (x, y, c) => RasterOps.Level16(r.At(c, y, x)), IccTestData.V4("sRGB IEC61966-2.1")));
        var vm = new MainViewModel();

        await _sta.InvokeAsync(async () =>
        {
            var window = new MainWindow { DataContext = vm };
            try
            {
                var content = (FrameworkElement)window.Content;
                content.Measure(new Size(1400, 860)); content.Arrange(new Rect(0, 0, 1400, 860)); content.UpdateLayout();
                var save = (Button)window.FindName("SaveButton");
                Assert.False(save.IsEnabled);

                Task run = vm.OpenAsync(tif);
                Assert.True(vm.IsBusy);
                content.UpdateLayout();
                Assert.False(save.IsEnabled);

                await run;
                Assert.True(vm.HasResult, vm.Error);
                content.UpdateLayout();
                Assert.True(save.IsEnabled, "the report of the result on screen cannot be saved: the button is disabled");

                // The next run takes it away while it lasts and gives it back.
                run = vm.RunAsync();
                content.UpdateLayout();
                Assert.False(save.IsEnabled);
                await run;
                content.UpdateLayout();
                Assert.True(save.IsEnabled);
                await vm.CurvesComputation;
            }
            finally
            {
                window.DataContext = null;
            }
        });
    }

    /// <summary>
    /// Every tab, selected in turn over a real result, has its view under its item in the tree,
    /// once, and under no other tab's item, and on Tonuri the simulation's Preview buttons are
    /// found there, as a client looks for them.
    /// </summary>
    [Fact]
    public async Task R157_EveryTabsContentIsInTheAutomationTree()
    {
        using var ws = new TempWorkspace();
        string tif = WindowSmokeTests.DarkTiff(ws);
        var vm = new MainViewModel();

        await _sta.InvokeAsync(async () =>
        {
            await vm.OpenAsync(tif);
            Assert.True(vm.HasResult, vm.Error);
            var window = new MainWindow { DataContext = vm };
            try
            {
                var content = (FrameworkElement)window.Content;
                var tabs = (TabControl)window.FindName("Tabs");
                AutomationPeer tabsPeer = UIElementAutomationPeer.CreatePeerForElement(tabs);

                Assert.NotEmpty(tabs.Items);
                var views = tabs.Items.Cast<TabItem>().Select(t => t.Content).ToList();
                bool sawTones = false;
                foreach (TabItem item in tabs.Items)
                {
                    tabs.SelectedItem = item;
                    content.Measure(new Size(1400, 860)); content.Arrange(new Rect(0, 0, 1400, 860)); content.UpdateLayout();
                    tabsPeer.ResetChildrenCache();
                    List<ItemAutomationPeer> itemPeers = tabsPeer.GetChildren().OfType<ItemAutomationPeer>().ToList();
                    foreach (ItemAutomationPeer peer in itemPeers) peer.ResetChildrenCache();
                    AutomationPeer itemPeer = itemPeers.Single(p => p.Item == item);

                    Assert.Single(itemPeer.GetChildren() ?? new List<AutomationPeer>(), p => p is UIElementAutomationPeer u && u.Owner == item.Content);
                    // A screen reader must not find the selected view under another tab's name.
                    foreach (ItemAutomationPeer other in itemPeers.Where(p => p.Item != item))
                        Assert.DoesNotContain(other.GetChildren() ?? new List<AutomationPeer>(), p => p is UIElementAutomationPeer u && views.Contains(u.Owner));
                    if (item.Content is TonesView)
                    {
                        sawTones = true;
                        Assert.Contains(Descendants(itemPeer), p => p.GetAutomationControlType() == AutomationControlType.Button && p.GetName() == "Preview");
                    }
                }
                Assert.True(sawTones, "no tab holds the Tonuri view");

                await vm.CurvesComputation;
            }
            finally
            {
                // Radio buttons with a GroupName and no PresentationSource, as in a window never
                // shown, form one group across the process: the Curves tab's Print box left
                // checked here would uncheck the Print box of a later test's CurvesView, a failure
                // of this test included. Without its view-model the window's boxes go back to
                // unchecked.
                window.DataContext = null;
            }
        });
    }

    /// <summary>
    /// A click on a tab's header leaves the keyboard focus on the header: nothing in the applied
    /// template carries the stock name of the content's presenter, through which WPF would move
    /// the focus into the tab, where the focused control would scroll a tab left scrolled down
    /// back up to itself.
    /// </summary>
    [Fact]
    public void R157_AClickOnATabsHeaderLeavesTheFocusOnIt()
    {
        _sta.Invoke(() =>
        {
            var window = new MainWindow();
            try
            {
                // Keyboard focus needs a window on screen, which no test shows. What moves it into
                // the tab is WPF finding the presenter by that name (TabItem's
                // OnPreviewGotKeyboardFocus, through TabControl.SelectedContentPresenter), so the
                // test makes the same lookup in the applied template and finds nothing.
                var tabs = (TabControl)window.FindName("Tabs");
                tabs.ApplyTemplate();
                Assert.Single(VisualDescendants(tabs).OfType<ContentPresenter>(), p => p.ContentSource == "SelectedContent");
                Assert.Null(tabs.Template.FindName("PART_SelectedContentHost", tabs));
            }
            finally
            {
                // The Curves tab's Print box, as in the test above.
                window.DataContext = null;
            }
        });
    }
}
