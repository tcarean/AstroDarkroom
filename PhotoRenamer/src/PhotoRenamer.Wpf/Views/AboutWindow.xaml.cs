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
using System.Windows.Navigation;

namespace PhotoRenamer.Wpf;

/// <summary>The About window, over an <see cref="AboutViewModel"/> (R-013).</summary>
public partial class AboutWindow : Window
{
    /// <summary>The window, with the icon's largest frame as its logo; once it has a handle, its
    /// title bar is dark and it is no taller than its screen.</summary>
    public AboutWindow()
    {
        InitializeComponent();
        DataContext = new AboutViewModel();
        Logo.Source = AppIcon.Largest();
        SourceInitialized += (_, _) =>
        {
            DarkTitleBar.Apply(this);
            MaxHeight = ScreenArea.WorkAreaOf(this).Height;
        };
    }

    /// <summary>Opens the address of a link; a test replaces it so that no browser starts.</summary>
    internal Action<string> OpenAddress { get; set; } = ExternalLink.Open;

    /// <summary>A link was clicked: its address in the system's browser.</summary>
    /// <param name="sender">The window, which catches the links' event.</param>
    /// <param name="e">The navigation; marked handled.</param>
    private void OpenLink(object sender, RequestNavigateEventArgs e)
    {
        e.Handled = true;
        OpenAddress(e.Uri.OriginalString);
    }

    /// <summary>The Close button.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private void CloseClick(object sender, RoutedEventArgs e) => Close();
}
