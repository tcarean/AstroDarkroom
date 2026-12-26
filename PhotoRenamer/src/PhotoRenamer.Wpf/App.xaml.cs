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

// App.xaml.cs - the application's start and exit, after the CopyWcs project's (ADR 0008): the
// diagnostic log first, so a failure while the resources load is in it too; the command line read
// once, in the constructor, for the language before the first view; the log's last line on the way
// out.

using System.Globalization;
using System.Windows;
using System.Windows.Threading;
using NLog;

namespace PhotoRenamer.Wpf;

/// <summary>What the command line asks of the window (R-001, R-011).</summary>
/// <param name="Language">The language of the last <c>--lang</c>; English when there is none or its value is not understood.</param>
/// <param name="BadLanguage">The value of a <c>--lang</c> that names no language (an empty string for one with none), to be said to the user; null otherwise.</param>
/// <param name="Folder">The first argument that is an existing folder, its path made whole; null when there is none.</param>
internal sealed record StartArgs(UiLanguage Language, string? BadLanguage, string? Folder);

/// <summary>
/// The window application: sets the interface language, pins the number culture, opens the main
/// window and hands it the folder given on the command line, or lets it ask for one.
/// </summary>
public partial class App : Application
{
    private readonly StartArgs _start;

    /// <summary>
    /// Starts the diagnostic log (R-015), then reads the command line and sets the language before
    /// anything else: the constructor runs before App.xaml's resources and the first view load, and
    /// both carry texts.
    /// </summary>
    public App()
    {
        string[] args = Environment.GetCommandLineArgs().Skip(1).ToArray();

        // The log never stops the window: without it the window opens all the same (R-015).
        try { LogSetup.Apply(VersionInfo.Name, args); }
        catch (Exception) { }

        // Logged, not handled: a crash on the window's thread still ends the window.
        DispatcherUnhandledException += (_, e) =>
            LogSetup.Fatal(e.Exception, "unhandled exception on the window's thread, the window closes");

        _start = Parse(args);
        Ui.Default = _start.Language;
    }

    /// <summary>
    /// The start's lines in the diagnostic log. Fetched on use, not a static field: a logger made
    /// by this type's initialiser, before <see cref="LogSetup.Apply"/> ran, could make NLog load a
    /// stray <c>NLog.config</c>.
    /// </summary>
    private static Logger Log => LogManager.GetLogger(Loggers.App);

    /// <summary>
    /// Shows the main window, says a <c>--lang</c> value it did not understand, then opens the
    /// folder of the command line, or Windows' folder dialog when there is none (R-001). The last
    /// step waits until the window is drawn, so the dialog opens over it.
    /// </summary>
    /// <param name="e">The startup arguments; not read, the constructor has them.</param>
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ForceInvariantNumbers();
        Log.Info(StartLine(_start));

        MainWindow window = new();
        MainWindow = window;
        window.Show();

        if (_start.BadLanguage is not null)
        {
            string message = LanguageArgument.BadValueMessage(_start.BadLanguage);
            Log.Warn(LogText.Text(message) + "; the window goes on in English");
            MessageBox.Show(window, message, VersionInfo.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        Dispatcher.InvokeAsync(() => window.Start(_start.Folder), DispatcherPriority.ContextIdle);
    }

    /// <summary>Writes the diagnostic log's last line, with the exit code, and closes it.</summary>
    /// <param name="e">The exit's arguments.</param>
    protected override void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);

        // Guarded like Apply: the log never stops the program, on the way out either.
        try { LogSetup.Close(e.ApplicationExitCode); }
        catch (Exception) { }
    }

    /// <summary>The line of what the command line asked: the language and the folder.</summary>
    /// <param name="start">The command line as <see cref="Parse"/> read it.</param>
    /// <returns>The line: <c>language ro, folder from the command line: none</c>.</returns>
    internal static string StartLine(StartArgs start)
        => "language " + (start.Language == UiLanguage.Romanian ? "ro" : "en")
           + ", folder from the command line: " + LogText.Text(start.Folder ?? "none");

    /// <summary>
    /// Reads a command line: the language of its last <c>--lang</c> (R-011), and the first other
    /// argument that is an existing folder; anything else is ignored, so a wrong argument never
    /// stops the window from opening (R-001).
    /// </summary>
    /// <param name="args">The command line without the executable; not null.</param>
    /// <returns>What it asks.</returns>
    internal static StartArgs Parse(string[] args)
    {
        LanguageArgument lang = LanguageArgument.Extract(args);
        string? folder = lang.Rest.FirstOrDefault(Directory.Exists);
        return new StartArgs(lang.Language ?? Ui.StartupDefault, lang.BadValue, folder is null ? null : Path.GetFullPath(folder));
    }

    /// <summary>
    /// Pins the number culture to the invariant one, for the window's thread and any other, so
    /// that a figure reads the same on every PC.
    /// </summary>
    internal static void ForceInvariantNumbers()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    }
}
