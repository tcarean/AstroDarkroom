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
using ImageVisualCompare.Wpf;
using ImageVisualCompare.Wpf.Imaging;

namespace ImageVisualCompare.Tests;

/// <summary>
/// The main window at the smallest width it allows, in both languages (R-065, ADR 0072). In the
/// language collection, since the Romanian case switches <c>UiText.Current</c> for the process.
/// </summary>
[Collection(UiLanguageCollection.Name)]
public class MainWindowWidthTests
{
    // The frame Windows draws around a resizable window at display scale 1, both sides together:
    // a window 1100 wide had a client 1084 wide, measured on 2026-11-23. MinWidth counts it.
    private const double Frame = 16;

    // CR-029 of the review of 2026-11-13: the window had no smallest width, and below a client of
    // about 1081 in English (1153 in Romanian) the toolbar cut Change B… away: at 944, a window
    // 960 wide, it had 0 of its 101 DIPs on screen.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task R065_AtTheNarrowestWindow_TheChangeButtonsAndTheToolsAreWhole(bool romanian)
    {
        (string Name, double Full, double Visible)[] items = [];

        await WpfThread.RunAsync(() =>
        {
            using InRomanian? language = romanian ? new InRomanian() : null;
            var window = new MainWindow(new MainWindowTests.CountingDialogs(), new ImagePairLoader(new MainWindowTests.StalledLoader()));
            window.BeforeName.Text = "starless_denoised_syqon_studio_in_max_0.75_stretch0.12-logd4_Moderate_sat0.25.tif";
            window.AfterName.Text = "result_3813s_Graxpert_AI.fit";

            double client = Math.Max(0, window.MinWidth - Frame);
            var root = (Grid)window.Content;
            root.Measure(new Size(client, 528));
            root.Arrange(new Rect(0, 0, client, 528));
            root.UpdateLayout();

            FrameworkElement[] elements = [window.ChangeBeforeButton, window.ChangeAfterButton, window.NavigationLabel, window.AboutButton];
            items = elements
                .Select(e => (e.Name, e.ActualWidth, MainWindowTests.VisibleWidth(e, root)))
                .ToArray();
        });

        Assert.All(items, item =>
        {
            Assert.True(item.Full > 0, item.Name);
            Assert.True(Math.Abs(item.Full - item.Visible) < 0.001, $"{item.Name}: {item.Visible:F1} of {item.Full:F1} on screen");
        });
    }
}
