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
using System.Windows.Input;
using Microsoft.Win32;
using NLog;
using static CopyWcs.Ui;

namespace CopyWcs.Wpf;

/// <summary>
/// The main window: the band at the top, the two files, the output choice, the options, the two
/// commands and the core's outcome, over one <see cref="MainViewModel"/>. It owns what needs a
/// window (the file dialogs, the About window, the manual opened by Help and F1, a close held
/// while a run is in flight, a look again at the files when it comes back to the front) and
/// computes nothing (ADR 0007, ADR 0008, ADR 0016, ADR 0019, ADR 0027).
/// </summary>
public partial class MainWindow : Window
{
    // The dialogs' filter: FITS first, everything else second; the FITS label reads the same
    // in both languages.
    private const string FitsPattern = "*.fit;*.fits;*.fts";

    /// <summary>The window's lines in the diagnostic log: the files picked in the dialogs, the About window, the manual opened, a close held during a run (R-043).</summary>
    private static readonly Logger Log = LogManager.GetLogger(Loggers.Window);

    private readonly MainViewModel _vm;

    /// <summary>True once a close was asked while a run was in flight: the window closes when the run ends (R-050).</summary>
    private bool _closeWhenTheRunEnds;

    /// <summary>
    /// Opens an address in the system's browser: <see cref="ExternalLink.Open(string)"/>, which a
    /// test replaces so that no browser starts.
    /// </summary>
    internal Action<string> OpenAddress { get; set; } = ExternalLink.Open;

    /// <summary>
    /// Shows the About window, modal, over the window given: a new <see cref="AboutWindow"/> each
    /// time, which a test replaces so that no modal window blocks it.
    /// </summary>
    internal Action<Window> OpenAbout { get; set; } = owner => new AboutWindow { Owner = owner }.ShowDialog();

    /// <summary>
    /// Shows a file dialog of a Browse button, modal, over the window given, and gives its answer:
    /// true when a file was picked, its path then in the dialog's <c>FileName</c>. A test replaces
    /// it so that no modal dialog blocks it (ADR 0041).
    /// </summary>
    internal Func<CommonDialog, Window, bool?> ShowFileDialog { get; set; } = (dialog, owner) => dialog.ShowDialog(owner);

    /// <summary>
    /// Gives the modifier keys held now, which F1 is read with (<see cref="IsHelpKey"/>): by
    /// default the keyboard's, <see cref="Keyboard.Modifiers"/>, which follows the PC's real
    /// keyboard even on a thread whose window is not shown. A test replaces it, so that no test
    /// reads the keys held on the PC (ADR 0049).
    /// </summary>
    internal Func<ModifierKeys> ReadModifiers { get; set; } = () => Keyboard.Modifiers;

    /// <summary>The window over a new view-model.</summary>
    public MainWindow() : this(new MainViewModel())
    {
    }

    /// <summary>
    /// The window over a given view-model (the tests pass their own): binds it, asks for the
    /// dark title bar and fits itself into its screen (R-055) once it has a handle, follows the
    /// view-model's running state, so that a close held during a run is done when the run ends
    /// (R-050), and looks at the files again each time the window comes back to the front (R-054).
    /// </summary>
    /// <param name="vm">The view-model the window binds; not null.</param>
    internal MainWindow(MainViewModel vm)
    {
        _vm = vm;
        InitializeComponent();
        DataContext = _vm;
        SourceInitialized += (_, _) =>
        {
            DarkTitleBar.Apply(this);
            FitInto(ScreenArea.WorkAreaOf(this));
        };
        _vm.PropertyChanged += CloseWhenTheRunEnds;
        Activated += LookAgainWhenBackInFront;
    }

    /// <summary>
    /// Fits the window into the work area of the screen it opens on (R-055), once it has its
    /// handle, WPF having placed it by then: its height and its minimum are capped at the area's,
    /// so a window opened on a short screen (a 1080p laptop at 150 %) is not cut by the taskbar,
    /// and its top is kept inside the area (<see cref="WindowFit.Top"/>). It stays resizable, and
    /// a window that fits where it opened is not changed.
    /// </summary>
    /// <param name="workArea">The work area of the window's screen, in device-independent pixels.</param>
    internal void FitInto(Rect workArea)
    {
        // The minimum first: Windows holds a shown window at its minimum, and WPF then writes
        // that back as its height (the review of the branch, 2026-11-18).
        MinHeight = Math.Min(MinHeight, workArea.Height);
        Height = Math.Min(Height, workArea.Height);
        Top = WindowFit.Top(Top, Height, workArea.Top, workArea.Height);
    }

    /// <summary>
    /// The window back in front, from Siril or File Explorer most often: the files the boxes name
    /// are looked at again, off this thread, so a file saved or plate-solved meanwhile shows as it
    /// is now (R-054).
    /// </summary>
    /// <param name="sender">The window itself; not read.</param>
    /// <param name="e">The activation; not read.</param>
    private void LookAgainWhenBackInFront(object? sender, EventArgs e) => _vm.LookAgain();

    /// <summary>
    /// Holds a close asked while a Preview or a Copy is in flight (R-050): the run goes on to its
    /// end, its file whole and its lines in the log, and the window closes then, taking no more
    /// input meanwhile, so no dialog opened after the close is open under it when it closes; a
    /// close with no run closes at once. A close Windows itself forces (a logoff) is not held:
    /// WPF ignores the cancel then, and <see cref="OnClosed"/> logs that the run was cut short.
    /// </summary>
    /// <param name="e">The close; cancelled while a run is in flight.</param>
    protected override void OnClosing(CancelEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (_vm.IsRunning)
        {
            e.Cancel = true;
            if (!_closeWhenTheRunEnds)
            {
                _closeWhenTheRunEnds = true;
                IsEnabled = false;
                Log.Info("close asked while a run is in flight: the window closes when it ends");
            }

            return;
        }

        base.OnClosing(e);
    }

    /// <summary>
    /// Stops following the view-model once the window is closed, so a run that ends later closes
    /// nothing, stops it from starting looks at the files, so the run a close was held for writes
    /// no read line after the window's last one (R-054; a look already in flight ends as it
    /// would), and logs a close that came while a run was still in flight: one Windows forced
    /// as the session ended (a logoff, a shutdown), since every other close is held (R-050). The
    /// run ends with the process unless it reaches its end first: its target is left as it was, or
    /// replaced whole (R-012, R-014).
    /// </summary>
    /// <param name="e">The event's arguments; passed on.</param>
    protected override void OnClosed(EventArgs e)
    {
        _vm.PropertyChanged -= CloseWhenTheRunEnds;
        _vm.StopLooking();
        _closeWhenTheRunEnds = false;
        if (_vm.IsRunning)
        {
            Log.Warn("the window closed while a run is in flight: Windows ended the session, the run is cut short");
        }

        base.OnClosed(e);
    }

    /// <summary>Closes the window once the run ends, when a close was held during it (R-050).</summary>
    /// <param name="sender">The view-model; not read.</param>
    /// <param name="e">The property that changed; only <see cref="MainViewModel.IsRunning"/> is looked at.</param>
    private void CloseWhenTheRunEnds(object? sender, PropertyChangedEventArgs e)
    {
        if (_closeWhenTheRunEnds && e.PropertyName == nameof(MainViewModel.IsRunning) && !_vm.IsRunning)
        {
            _closeWhenTheRunEnds = false;
            Log.Info("the run ended: the window closes");
            Close();
        }
    }

    /// <summary>Fills the boxes from the command line (R-034); a box whose file is absent stays empty.</summary>
    /// <param name="source">The path of the plate-solved source, or null.</param>
    /// <param name="dest">The path of the destination, or null.</param>
    internal void Start(string? source, string? dest)
    {
        if (source is not null)
        {
            _vm.Source = source;
        }

        if (dest is not null)
        {
            _vm.Dest = dest;
        }
    }

    /// <summary>The source's Browse button: asks for the plate-solved file.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private void BrowseSource(object sender, RoutedEventArgs e)
    {
        OpenFileDialog dlg = OpenDialog(T("Plate-solved source (FITS)", "Sursa plate-solved (FITS)"), _vm.SourcePath);
        if (ShowFileDialog(dlg, this) == true)
        {
            Log.Info("source picked in the dialog: " + LogText.Text(dlg.FileName));
            _vm.PickSource(dlg.FileName);
        }
        else
        {
            Log.Debug("source dialog closed without a file");
        }
    }

    /// <summary>The destination's Browse button: asks for the file that receives the cards.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private void BrowseDest(object sender, RoutedEventArgs e)
    {
        OpenFileDialog dlg = OpenDialog(T("Destination (FITS)", "Destinatia (FITS)"), _vm.DestPath);
        if (ShowFileDialog(dlg, this) == true)
        {
            Log.Info("destination picked in the dialog: " + LogText.Text(dlg.FileName));
            _vm.PickDest(dlg.FileName);
        }
        else
        {
            Log.Debug("destination dialog closed without a file");
        }
    }

    /// <summary>The new file's Browse button: asks where to write, starting at the new file's path, or beside the destination (R-051).</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private void BrowseOutput(object sender, RoutedEventArgs e)
    {
        SaveFileDialog dlg = SaveDialog(_vm.DestPath, _vm.OutputPath);
        if (ShowFileDialog(dlg, this) == true)
        {
            Log.Info("new file picked in the dialog: " + LogText.Text(dlg.FileName));
            _vm.Output = dlg.FileName;
        }
        else
        {
            Log.Debug("new file dialog closed without a file");
        }
    }

    /// <summary>The Preview button: the core's dry run, off this thread; the buttons are off until it ends.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private async void Preview(object sender, RoutedEventArgs e) => await _vm.Preview().ConfigureAwait(true);

    /// <summary>The Copy button: the core's copy, off this thread; the buttons are off until it ends.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private async void CopyCards(object sender, RoutedEventArgs e) => await _vm.Copy().ConfigureAwait(true);

    /// <summary>The band's About button, and only it: the About window, modal, over this one (R-035, R-038).</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private void ShowAbout(object sender, RoutedEventArgs e)
    {
        Log.Info("About opened");
        OpenAbout(this);
    }

    /// <summary>The band's Help button: the manual at the section of what the card shows (R-039).</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private void HelpClick(object sender, RoutedEventArgs e) => ShowHelp();

    /// <summary>
    /// Takes F1 wherever the focus is in the window, before any control sees it (R-039): the
    /// first press opens the manual, as the Help button does; a repeat of the key held down,
    /// some thirty a second, is taken and does nothing, since each would open the browser again.
    /// Any other key, and F1 with a modifier, go on as before.
    /// </summary>
    /// <param name="sender">The window itself; not read.</param>
    /// <param name="e">The key; marked handled when it is F1 alone (<see cref="IsHelpKey"/>).</param>
    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (IsHelpKey(e.Key, ReadModifiers()))
        {
            e.Handled = true;
            if (!e.IsRepeat)
            {
                ShowHelp();
            }
        }
    }

    /// <summary>Whether a key pressed with these modifiers is Help's: F1 alone (R-039).</summary>
    /// <param name="key">The key pressed.</param>
    /// <param name="modifiers">The modifier keys held with it, as <see cref="ReadModifiers"/> gives them.</param>
    /// <returns>True for F1 with no modifier; false for any other key and for F1 with Shift, Ctrl, Alt or Windows.</returns>
    internal static bool IsHelpKey(Key key, ModifierKeys modifiers) => key == Key.F1 && modifiers == ModifierKeys.None;

    /// <summary>
    /// The Help button and F1 (R-039, ADR 0016): the manual in the browser, at the section that
    /// <see cref="Manual.SectionFor"/> picks from what the outcome card shows, and the address in
    /// the log.
    /// </summary>
    private void ShowHelp()
    {
        string address = Manual.Url(Manual.SectionFor(_vm.HasOutcome, _vm.HasError, _vm.HasWarnings));
        Log.Info("Help opened: " + address);
        OpenAddress(address);
    }

    /// <summary>
    /// An open-file dialog for FITS files, starting in the folder of a path when it has one, that
    /// puts the working folder back as it closes, so a path typed relative keeps its meaning
    /// (R-051).
    /// </summary>
    /// <param name="title">The dialog's title, in the run's language.</param>
    /// <param name="current">The box's whole path (<see cref="MainViewModel.SourcePath"/>, <see cref="MainViewModel.DestPath"/>), whose folder is proposed when it exists; may be empty.</param>
    /// <returns>The dialog, not yet shown.</returns>
    internal static OpenFileDialog OpenDialog(string title, string current)
    {
        OpenFileDialog dlg = new() { Title = title, Filter = Filter(), CheckFileExists = true, RestoreDirectory = true };
        string? folder = Path.GetDirectoryName(current);
        if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
        {
            dlg.InitialDirectory = folder;
        }

        return dlg;
    }

    /// <summary>
    /// The save dialog of the new file, for FITS files, asking before it overwrites one, that puts
    /// the working folder back as it closes (R-051): it starts in the folder of the new file's
    /// path with its name typed, or beside the destination when the path is empty (no name) or
    /// its folder does not exist (the name typed).
    /// </summary>
    /// <param name="dest">The destination's whole path, whose folder is proposed when the new file's is not; may be empty.</param>
    /// <param name="output">The new file's whole path, as a run would be given it (<see cref="MainViewModel.OutputPath"/>); may be empty.</param>
    /// <returns>The dialog, not yet shown.</returns>
    internal static SaveFileDialog SaveDialog(string dest, string output)
    {
        SaveFileDialog dlg = new()
        {
            Title = T("Write a new file", "Scrie un fisier nou"),
            Filter = Filter(),
            DefaultExt = ".fit",
            AddExtension = true,
            OverwritePrompt = true,
            RestoreDirectory = true,
        };
        string? folder = output.Length > 0 ? Path.GetDirectoryName(output) : null;
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
        {
            folder = Path.GetDirectoryName(dest);
        }

        if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
        {
            dlg.InitialDirectory = folder;
        }

        if (output.Length > 0)
        {
            dlg.FileName = Path.GetFileName(output);
        }

        return dlg;
    }

    /// <summary>The dialogs' filter, worded in the run's language.</summary>
    /// <returns>Two entries: the FITS extensions, then every file.</returns>
    private static string Filter()
        => $"FITS ({FitsPattern})|{FitsPattern}|" + T("All files", "Toate fisierele") + "|*.*";
}
