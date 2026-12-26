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

using System.Diagnostics.CodeAnalysis;
using NLog;
using static PhotoRenamer.Core.Ui;

namespace PhotoRenamer.Wpf;

/// <summary>What the window shows under its top bar.</summary>
public enum Screen
{
    /// <summary>No folder yet: the invitation to choose one.</summary>
    Start,

    /// <summary>Photos are being read, renamed or given their old names back.</summary>
    Busy,

    /// <summary>A folder without photos, or one that cannot be read.</summary>
    Problem,

    /// <summary>The list before the rename.</summary>
    List,

    /// <summary>What a rename did.</summary>
    Done,
}

/// <summary>
/// The window's state over the core: the folder, the choice of the prefix, the list and what a
/// rename left. It decides nothing about a photo (ADR 0008); the reading and the renaming run off
/// the window's thread, one at a time.
/// </summary>
public sealed class MainViewModel : ObservableObject
{
    private static readonly Logger Log = LogManager.GetLogger(Loggers.Window);

    private PhotoFolder? _folder;
    private RenamePlan? _plan;
    private RenameResult? _result;
    private CancellationTokenSource? _stop;

    private Screen _screen = Screen.Start;
    private string? _folderPath;
    private bool _isRunning;
    private bool _isRenaming;
    private bool _byDay = true;
    private string _ownText = T("session1", "sesiunea1");
    private string _busyTitle = "";
    private PhotoProgress _progress;
    private string _problemTitle = "";
    private string _problemText = "";
    private IReadOnlyList<PhotoRow> _rows = [];

    /// <summary>
    /// How long a run goes before the window shows its progress: a rename of a few photos is over
    /// sooner, and a view that comes and goes at once would only flicker. The tests set zero.
    /// </summary>
    internal TimeSpan ShowProgressAfter { get; set; } = TimeSpan.FromMilliseconds(250);

    /// <summary>The core's reading of a folder; a test replaces it to hold it in flight.</summary>
    internal Func<string, IProgress<PhotoProgress>, CancellationToken, PhotoFolder> ReadFolder { get; set; } = PhotoFolder.Read;

    /// <summary>The core's rename; a test replaces it to hold it in flight.</summary>
    internal Func<RenamePlan, IProgress<PhotoProgress>, CancellationToken, RenameResult> RenamePhotos { get; set; } = Renamer.Rename;

    /// <summary>The core's way back to the old names; a test replaces it to hold it in flight.</summary>
    internal Func<RenameResult, IProgress<PhotoProgress>, CancellationToken, RenameResult> PutNamesBack { get; set; } = Renamer.PutBack;

    // ---------------------------------------------------------------- the top bar

    /// <summary>The program's name and version.</summary>
    [SuppressMessage("Performance", "CA1822", Justification = "XAML binds it, and a binding needs an instance member.")]
    public string Banner => VersionInfo.Banner;

    /// <summary>The copyright line.</summary>
    [SuppressMessage("Performance", "CA1822", Justification = "XAML binds it, and a binding needs an instance member.")]
    public string Copyright => VersionInfo.Copyright;

    /// <summary>The folder chosen, or a note that there is none.</summary>
    public string FolderText => _folderPath ?? T("(none chosen)", "(niciunul ales)");

    /// <summary>True once a folder was chosen.</summary>
    public bool HasFolder => _folderPath is not null;

    /// <summary>The folder chosen, for the next folder dialog to start at; null for none.</summary>
    internal string? FolderPath => _folderPath;

    /// <summary>True while photos are read, renamed or given their old names back.</summary>
    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (Set(ref _isRunning, value))
            {
                Raise(nameof(IsIdle));
                Raise(nameof(CanRename));
            }
        }
    }

    /// <summary>The opposite of <see cref="IsRunning"/>: the buttons work.</summary>
    public bool IsIdle => !IsRunning;

    /// <summary>True while names are being changed, in either direction: a close waits for the photo in hand (R-008).</summary>
    internal bool IsRenaming => _isRenaming;

    // ---------------------------------------------------------------- which view

    /// <summary>What the window shows.</summary>
    public Screen Screen
    {
        get => _screen;
        private set
        {
            if (Set(ref _screen, value))
            {
                Raise(nameof(ShowsPhotos));
            }
        }
    }

    /// <summary>True for the two views that have the list of photos.</summary>
    public bool ShowsPhotos => Screen is Screen.List or Screen.Done;

    // ---------------------------------------------------------------- the progress

    /// <summary>What is being done.</summary>
    public string BusyTitle { get => _busyTitle; private set => Set(ref _busyTitle, value); }

    /// <summary>The photos done.</summary>
    public int ProgressDone => _progress.Done;

    /// <summary>All the photos to do; at least 1, so that an empty bar is not a full one.</summary>
    public int ProgressTotal => Math.Max(1, _progress.Total);

    /// <summary>How many are done: <c>212 of 430</c>.</summary>
    public string ProgressText => Texts.Progress(_progress);

    // ---------------------------------------------------------------- the folder without a list

    /// <summary>What is wrong with the folder.</summary>
    public string ProblemTitle { get => _problemTitle; private set => Set(ref _problemTitle, value); }

    /// <summary>What it holds, or why it cannot be read.</summary>
    public string ProblemText { get => _problemText; private set => Set(ref _problemText, value); }

    // ---------------------------------------------------------------- the prefix

    /// <summary>The choice of the day each photo was taken; selected at start (R-004).</summary>
    public bool ByDay
    {
        get => _byDay;
        set
        {
            if (Set(ref _byDay, value))
            {
                Raise(nameof(ByText));
                MakeList();
            }
        }
    }

    /// <summary>The choice of a text of the user's (R-005); always the opposite of <see cref="ByDay"/>.</summary>
    public bool ByText { get => !ByDay; set => ByDay = !value; }

    /// <summary>The user's text. Typing in it selects it (R-005).</summary>
    public string OwnText
    {
        get => _ownText;
        set
        {
            if (!Set(ref _ownText, value ?? ""))
            {
                return;
            }

            if (ByDay)
            {
                ByDay = false;
            }
            else
            {
                MakeList();
            }
        }
    }

    /// <summary>Why the text cannot be a prefix; empty when it can, or when the day is chosen.</summary>
    public string TextProblem { get; private set; } = "";

    /// <summary>True when <see cref="TextProblem"/> says something.</summary>
    public bool HasTextProblem => TextProblem.Length > 0;

    /// <summary>The prefix the example shows: the mockup's day, or the user's text.</summary>
    public string ExamplePrefix { get; private set; } = ExampleDay;

    /// <summary>The day of the example; not one of the folder's.</summary>
    private const string ExampleDay = "20260812_";

    // ---------------------------------------------------------------- the list

    /// <summary>The photos, before or after the rename.</summary>
    public IReadOnlyList<PhotoRow> Rows { get => _rows; private set => Set(ref _rows, value); }

    /// <summary>The counts under the list; empty when the text cannot be a prefix.</summary>
    public string Summary => _plan is null ? "" : Texts.Summary(_plan);

    /// <summary>How many files are not photos.</summary>
    public string OtherFiles => _folder is null ? "" : Texts.OtherFiles(_folder.OtherFiles);

    /// <summary>The rename button's text, with the number of photos.</summary>
    public string RenameText => Texts.RenameButton(_plan?.ToRename ?? 0);

    /// <summary>True when the rename button has something to do.</summary>
    public bool CanRename => IsIdle && _plan is { ToRename: > 0 };

    // ---------------------------------------------------------------- after the rename

    /// <summary>How many photos got the name they should have, and how many did not.</summary>
    public string Headline => _result is null ? "" : Texts.Headline(_result);

    /// <summary>What can still be done about it.</summary>
    public string DoneNote => _result switch
    {
        null => "",
        { CanPutBack: false } => T("The photos themselves are unchanged.", "Pozele in sine nu s-au schimbat."),
        { IsPutBack: true } => T(
            "The rest can be tried again until you choose another folder or close the window.",
            "Celelalte se mai pot incerca pana alegi alt folder sau inchizi fereastra."),
        _ => T(
            "The photos themselves are unchanged. The old names can be put back until you choose another folder or close the window.",
            "Pozele in sine nu s-au schimbat. Numele vechi se pot pune la loc pana alegi alt folder sau inchizi fereastra."),
    };

    /// <summary>True while there is a new name to undo (R-010).</summary>
    public bool CanPutBack => _result is { CanPutBack: true };

    // ---------------------------------------------------------------- the three runs

    /// <summary>Reads a folder and shows its list, or why there is none (R-002).</summary>
    /// <param name="path">The folder.</param>
    /// <returns>Completes when the list is shown.</returns>
    internal Task Open(string path)
    {
        if (IsRunning)
        {
            return Task.CompletedTask;
        }

        _folderPath = path;
        _folder = null;
        _plan = null;
        _result = null;
        Raise(nameof(FolderText));
        Raise(nameof(HasFolder));
        return Run(T("Reading when the photos were taken", "Citesc cand au fost facute pozele"), renames: false,
            (progress, stop) => ReadFolder(path, progress, stop),
            folder =>
            {
                _folder = folder;
                if (folder.Photos.Count == 0)
                {
                    Problem(T("There are no photos in this folder", "In folderul asta nu sunt poze"), Texts.WithoutPhotos(folder.OtherFiles, folder.Folders));
                    return;
                }

                MakeList();
                Screen = Screen.List;
            },
            error => Problem(T("This folder cannot be read", "Folderul asta nu se poate citi"), Texts.Unreadable(error)));
    }

    /// <summary>Renames the photos of the list (R-008) and shows what happened (R-010).</summary>
    /// <returns>Completes when the outcome is shown; at once when there is nothing to rename.</returns>
    internal Task Rename()
    {
        if (!CanRename || Screen != Screen.List)
        {
            return Task.CompletedTask;
        }

        RenamePlan plan = _plan!;
        return Run(T("Renaming the photos", "Redenumesc pozele"), renames: true,
            (progress, stop) => RenamePhotos(plan, progress, stop), Show);
    }

    /// <summary>
    /// Puts the old names back (R-010): the list again when every one is back, else what happened,
    /// with the button still there.
    /// </summary>
    /// <returns>Completes when the names are back, or it is shown why not; at once when there is nothing to undo.</returns>
    internal Task PutBack()
    {
        if (IsRunning || !CanPutBack)
        {
            return Task.CompletedTask;
        }

        RenameResult result = _result!;
        return Run(T("Putting the old names back", "Pun la loc numele vechi"), renames: true,
            (progress, stop) => PutNamesBack(result, progress, stop), back =>
            {
                if (back.CanPutBack)
                {
                    Show(back);
                    return;
                }

                _result = null;
                _folder = back.Folder;
                MakeList();
                Screen = Screen.List;
            });
    }

    /// <summary>Stops the run in flight between two photos; nothing when there is none.</summary>
    internal void Stop() => _stop?.Cancel();

    /// <summary>
    /// Runs one piece of the core's work off the window's thread, its progress shown when it takes
    /// long enough, then hands its result to the window. The buttons are off meanwhile.
    /// </summary>
    /// <typeparam name="TResult">What the work gives.</typeparam>
    /// <param name="title">What is being done, for the user.</param>
    /// <param name="renames">True when names are changed: a close then waits for the photo in hand.</param>
    /// <param name="work">The work, told where to report and when to stop.</param>
    /// <param name="show">Shows the result.</param>
    /// <param name="failed">Shows why there is no result; null for work that throws only on a defect, which then ends the program as any defect does.</param>
    /// <returns>Completes when the result is shown.</returns>
    private async Task Run<TResult>(string title, bool renames, Func<IProgress<PhotoProgress>, CancellationToken, TResult> work, Action<TResult> show, Action<Exception>? failed = null)
    {
        using var stop = new CancellationTokenSource();
        _stop = stop;
        _isRenaming = renames;
        IsRunning = true;
        BusyTitle = title;
        Report(default);
        var progress = new Progress<PhotoProgress>(p =>
        {
            // A report can still be on its way when the run is over and the next one has begun.
            if (_stop == stop)
            {
                Report(p);
            }
        });
        try
        {
            Task<TResult> task = Task.Run(() => work(progress, stop.Token));
            if (await Task.WhenAny(task, Task.Delay(ShowProgressAfter)).ConfigureAwait(true) != task)
            {
                Screen = Screen.Busy;
            }

            TResult result;
            try
            {
                result = await task.ConfigureAwait(true);
            }
            catch (OperationCanceledException)
            {
                // Only the window's close stops a reading; there is nothing left to show it to.
                Log.Debug("the reading was stopped");
                return;
            }
            catch (Exception e) when (failed is not null)
            {
                failed(e);
                return;
            }

            show(result);
        }
        finally
        {
            _stop = null;
            _isRenaming = false;
            IsRunning = false;
        }
    }

    /// <summary>Shows how far a run has come.</summary>
    /// <param name="progress">The two counts.</param>
    private void Report(PhotoProgress progress)
    {
        _progress = progress;
        Raise(nameof(ProgressDone));
        Raise(nameof(ProgressTotal));
        Raise(nameof(ProgressText));
    }

    /// <summary>Shows a folder that has no list.</summary>
    /// <param name="title">What is wrong.</param>
    /// <param name="text">Why, or what the folder holds.</param>
    private void Problem(string title, string text)
    {
        ProblemTitle = title;
        ProblemText = text;
        Screen = Screen.Problem;
    }

    /// <summary>Makes the list again from the choice and the text, without reading the photos (R-007).</summary>
    private void MakeList()
    {
        PrefixProblem problem = PrefixProblem.None;
        Prefix? prefix = ByDay ? Prefix.Day : Prefix.FromText(OwnText, out problem);
        TextProblem = Texts.Problem(problem);
        ExamplePrefix = prefix is null ? "" : prefix.Text ?? ExampleDay;
        _plan = prefix is null || _folder is null ? null : new RenamePlan(_folder, prefix);
        Rows = _plan is null ? [] : _plan.Rows.Select(r => new PhotoRow(r)).ToArray();
        foreach (string name in new[] { nameof(TextProblem), nameof(HasTextProblem), nameof(ExamplePrefix), nameof(Summary), nameof(OtherFiles), nameof(RenameText), nameof(CanRename) })
        {
            Raise(name);
        }
    }

    /// <summary>Shows what a rename, or a try at putting the old names back, left.</summary>
    /// <param name="result">What it left.</param>
    private void Show(RenameResult result)
    {
        _result = result;
        Rows = result.Rows.Select(r => new PhotoRow(r)).ToArray();
        Raise(nameof(Headline));
        Raise(nameof(DoneNote));
        Raise(nameof(CanPutBack));
        Screen = Screen.Done;
    }
}
