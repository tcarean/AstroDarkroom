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

using System.ComponentModel;
using System.Windows;
using Microsoft.Win32;
using NLog;
using static PhotoRenamer.Core.Ui;

namespace PhotoRenamer.Wpf;

/// <summary>
/// The main window, over one <see cref="MainViewModel"/>. It owns what needs a window: the folder
/// dialog, the About window, the fit into the screen and a close held while names are changed.
/// It decides nothing (ADR 0008).
/// </summary>
public partial class MainWindow : Window
{
    private static readonly Logger Log = LogManager.GetLogger(Loggers.Window);

    private readonly MainViewModel _vm;

    /// <summary>True once a close was asked while names were being changed.</summary>
    private bool _closeWhenTheRunEnds;

    /// <summary>The window over a new view-model.</summary>
    public MainWindow() : this(new MainViewModel())
    {
    }

    /// <summary>The window over a given view-model; a test passes its own.</summary>
    /// <param name="vm">The view-model.</param>
    internal MainWindow(MainViewModel vm)
    {
        _vm = vm;
        InitializeComponent();
        DataContext = vm;
        SourceInitialized += (_, _) =>
        {
            DarkTitleBar.Apply(this);
            FitInto(ScreenArea.WorkAreaOf(this));
        };
        vm.PropertyChanged += CloseWhenTheRunEnds;
    }

    /// <summary>
    /// Shows Windows' folder dialog over a window, starting at a folder (null for wherever Windows
    /// likes), and gives the folder chosen, or null when the user cancels. A test replaces it, so
    /// that no dialog blocks it.
    /// </summary>
    internal Func<Window, string?, string?> AskForFolder { get; set; } = (owner, startAt) =>
    {
        OpenFolderDialog dialog = new() { Title = T("Choose the folder with your photos", "Alege folderul cu poze") };
        if (startAt is not null && Directory.Exists(startAt))
        {
            dialog.InitialDirectory = startAt;
        }

        return dialog.ShowDialog(owner) == true ? dialog.FolderName : null;
    };

    /// <summary>Shows the About window, modal, over a window. A test replaces it.</summary>
    internal Action<Window> OpenAbout { get; set; } = owner => new AboutWindow { Owner = owner }.ShowDialog();

    /// <summary>
    /// What the window does by itself once it is on the screen (R-001): opens the folder of the
    /// command line, or the folder dialog when there is none.
    /// </summary>
    /// <param name="folder">The folder; null for none.</param>
    internal async void Start(string? folder)
    {
        if (folder is not null)
        {
            await _vm.Open(folder).ConfigureAwait(true);
        }
        else
        {
            await Choose().ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Fits the window into the work area of the screen it opens on (R-012): neither side is longer
    /// than the area's, the minimum included, and no edge is outside it.
    /// </summary>
    /// <param name="area">The work area, in device-independent pixels.</param>
    internal void FitInto(Rect area)
    {
        // The minimum first: Windows holds a shown window at its minimum, and WPF then writes that
        // back as its size.
        MinWidth = Math.Min(MinWidth, area.Width);
        MinHeight = Math.Min(MinHeight, area.Height);
        Width = Math.Min(Width, area.Width);
        Height = Math.Min(Height, area.Height);
        Left = WindowFit.Start(Left, Width, area.Left, area.Width);
        Top = WindowFit.Start(Top, Height, area.Top, area.Height);
    }

    /// <summary>
    /// A close while names are being changed waits for the photo in hand (R-008): the rest keep
    /// their names, the window takes no more input, and it closes when the run ends. A close while
    /// photos are only read closes at once. A close Windows forces at the end of the session is not
    /// held: WPF ignores the cancel then.
    /// </summary>
    /// <param name="e">The close; cancelled while names are being changed.</param>
    protected override void OnClosing(CancelEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        _vm.Stop();
        if (_vm.IsRenaming)
        {
            e.Cancel = true;
            if (!_closeWhenTheRunEnds)
            {
                _closeWhenTheRunEnds = true;
                IsEnabled = false;
                Log.Info("close asked during a rename: the photo in hand is finished, then the window closes");
            }

            return;
        }

        base.OnClosing(e);
    }

    /// <summary>Stops following the view-model, so a run that ends later closes nothing.</summary>
    /// <param name="e">The event's arguments; passed on.</param>
    protected override void OnClosed(EventArgs e)
    {
        _vm.PropertyChanged -= CloseWhenTheRunEnds;
        if (_vm.IsRenaming)
        {
            Log.Warn("the window closed during a rename: Windows ended the session");
        }

        base.OnClosed(e);
    }

    /// <summary>Closes the window once the run ends, when a close was held during it.</summary>
    /// <param name="sender">The view-model; not read.</param>
    /// <param name="e">The property that changed; only <see cref="MainViewModel.IsRunning"/> matters.</param>
    private void CloseWhenTheRunEnds(object? sender, PropertyChangedEventArgs e)
    {
        if (_closeWhenTheRunEnds && e.PropertyName == nameof(MainViewModel.IsRunning) && _vm.IsIdle)
        {
            _closeWhenTheRunEnds = false;
            Close();
        }
    }

    /// <summary>Asks for a folder and opens it; nothing changes when the user cancels.</summary>
    /// <returns>Completes when the folder's list is shown, or at once for a cancel.</returns>
    private async Task Choose()
    {
        if (AskForFolder(this, _vm.FolderPath) is { } folder)
        {
            Log.Info("folder picked in the dialog: " + LogText.Text(folder));
            await _vm.Open(folder).ConfigureAwait(true);
        }
        else
        {
            Log.Debug("folder dialog closed without a folder");
        }
    }

    /// <summary>Each of the buttons that choose a folder.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private async void ChooseClick(object sender, RoutedEventArgs e) => await Choose().ConfigureAwait(true);

    /// <summary>The rename button.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private async void RenameClick(object sender, RoutedEventArgs e) => await _vm.Rename().ConfigureAwait(true);

    /// <summary>The button that puts the old names back.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private async void PutBackClick(object sender, RoutedEventArgs e) => await _vm.PutBack().ConfigureAwait(true);

    /// <summary>The choice of a text, clicked: the field is ready for typing, its text selected.</summary>
    /// <param name="sender">The radio button.</param>
    /// <param name="e">The click.</param>
    private void TextChoiceClick(object sender, RoutedEventArgs e)
    {
        OwnField.Focus();
        OwnField.SelectAll();
    }

    /// <summary>The About button.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private void AboutClick(object sender, RoutedEventArgs e)
    {
        Log.Info("About opened");
        OpenAbout(this);
    }
}
