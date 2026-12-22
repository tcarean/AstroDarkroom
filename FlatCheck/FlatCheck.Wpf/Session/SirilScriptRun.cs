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

// SirilScriptRun.cs - launching siril-cli on a script, with its output read live.
//
//   siril-cli.exe -d <the session folder> -s <script> -i <the copy of Siril's settings>
//
// THE SETTINGS. siril-cli reads Siril's settings file at start-up and rewrites it whole at
// the end of every script, successful or not, with the folder from -d as "wd". Measured on
// 30/09/2026, Siril 1.4.4, on copies: on the author's machine between 5 and 10 percent of the
// saves fail ("g_rename() failed: Permission denied"), and each failure leaves the file
// DELETED, with its content in a <file>.XXXXXX beside it. The next run without -i finds
// nothing any more, starts with the default values and saves those. That is how the user lost
// the settings on 26/09/2026 - the ticked scripts, the StarNet and GraXpert paths, the focal
// length - from the integration tests, which ran siril-cli twice at every check.
//
// That is why each run gets with -i a copy of them, in a folder of its own only,
// %TEMP%\FlatCheck\siril-<guid>\siril.ini, deleted after siril-cli has exited. The user's
// config is only read, and nothing a run changes in the copy (wd, a set* from the script)
// goes back into it. A folder, not a file: Siril's save leaves a siril.ini.XXXXXX beside the
// copy, which goes with the folder. The file given with -i must exist - its absence means an
// exit with 1 and "Could not load or create settings file" on stderr - and an empty one means
// the default values ("nothing could be read"), exactly what Siril would use with no config at
// all. A config that exists but cannot be read stops the run before it starts: without a
// copy, Siril would work with the default values and nobody would know. Why so, and what was
// rejected: ADR 0055.
//
// Measured: the log comes out on stdout line by line, as it happens, and through a pipe - the
// pauses between lines coincide with the work, they do not all come at the end. The exit code
// is 0 on success and 1 when the script stops at a command; a failed save of the copy does not
// change it, it shows only in the log. stderr is read on the same channel: that is where Siril
// writes when it cannot load its settings.
//
// Cancellation kills the process (and its children - Siril starts gspawn helpers), and is
// reported as an OperationCanceledException, not as an exit code: a code would look like a
// failure of the script, and it is not one. A child that cannot be killed (a process the user
// may not terminate) neither throws out of the stop nor holds the run: once siril-cli itself
// has exited, the run waits OutputGrace for the output to close and is then reported as
// stopped (R-140, ADR 0111).
//
// A siril-cli that exits by itself may leave such a child too. Measured on 21/12/2026: at the
// start of every run Siril starts a helper that asks its Python for its version; after a script
// of two or three commands that helper outlives siril-cli, by 0.2 s as a rule, but in 3 runs of
// 38 it stayed suspended, with the output open, for good. So the wait for the output has an end
// here too: OutputGrace without a new line, OutputLimit at most (R-142, ADR 0127).

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NLog;

namespace FlatCheck.Wpf
{
    /// <summary>What the window runs: it receives the lines, it returns the exit code. Replaced
    /// in the tests.</summary>
    /// <param name="onLine">Called for each stdout or stderr line, on a reader thread of the
    /// process, not the UI thread.</param>
    /// <param name="ct">Cancels the run by killing the process.</param>
    /// <returns>siril-cli's exit code: 0 on success, 1 when the script stopped at a
    /// command.</returns>
    internal delegate Task<int> SirilRunner(Action<string> onLine, CancellationToken ct);

    /// <summary>
    /// Builds the <see cref="SirilRunner"/> that starts siril-cli on a session folder and a
    /// script, with a private copy of Siril's settings (ADR 0055).
    /// </summary>
    internal static class SirilScriptRun
    {
        /// <summary>How long a run still waits for siril-cli's output to close, once siril-cli
        /// itself has exited: after a stop, counted from the kill (R-140, ADR 0111); after an
        /// exit of its own, counted from the exit and again from every line taken since (R-142,
        /// ADR 0127). The output closes when the last process that holds it ends and the window
        /// has taken the last line, so the wait is this long only when a process siril-cli
        /// started outlives it, or, after a stop, while the window is still showing a line
        /// (ADR 0128).</summary>
        internal static readonly TimeSpan OutputGrace = TimeSpan.FromSeconds(2);

        /// <summary>The longest a run waits for the output after siril-cli has exited by
        /// itself, whatever lines still come: a process it left behind may go on printing, or
        /// the window may still be showing them. Those not shown yet are then left out (R-142,
        /// ADR 0127).</summary>
        internal static readonly TimeSpan OutputLimit = TimeSpan.FromSeconds(30);

        /// <summary>How often, in milliseconds, a stopped run looks whether a siril-cli that
        /// outlived the kill has exited.</summary>
        const int ExitPollMs = 250;

        /// <summary>Where the copies of the settings sit, one siril-&lt;guid&gt; folder per
        /// run - beside the Split tab's splits.</summary>
        static string PrivateRoot => Path.Combine(Path.GetTempPath(), "FlatCheck");

        /// <summary>
        /// A real runner, over siril-cli, on a copy of the config the list of scripts comes
        /// from too. The config is looked up only at run time, so that any error reaches its
        /// verdict. The lines come from the process's reader threads.
        /// </summary>
        /// <param name="cliPath">The full path of siril-cli.exe.</param>
        /// <param name="folder">The session folder, passed with -d and used as the working
        /// directory.</param>
        /// <param name="scriptPath">The .ssf to run, passed with -s.</param>
        /// <returns>The runner; nothing starts until it is called.</returns>
        internal static SirilRunner For(string cliPath, string folder, string scriptPath)
            => (onLine, ct) => ExecuteAsync(cliPath, folder, scriptPath, SirilInstall.FindConfig(), PrivateRoot, OutputLimit, onLine, ct);

        /// <summary>
        /// The same run, with the config to copy and the copy's place given from outside - for
        /// the tests. A null config means an empty copy: Siril's default values.
        /// </summary>
        /// <param name="cliPath">The full path of siril-cli.exe.</param>
        /// <param name="folder">The session folder.</param>
        /// <param name="scriptPath">The .ssf to run.</param>
        /// <param name="settings">The settings file to copy, or null for an empty
        /// copy.</param>
        /// <param name="privateRoot">The folder under which the run's private folder is
        /// made.</param>
        /// <param name="outputLimit">The longest wait for the output after siril-cli has
        /// exited by itself; null for <see cref="OutputLimit"/>. Shorter in a test that reaches
        /// it.</param>
        /// <returns>The runner; nothing starts until it is called.</returns>
        internal static SirilRunner For(string cliPath, string folder, string scriptPath, string settings, string privateRoot,
                                        TimeSpan? outputLimit = null)
            => (onLine, ct) => ExecuteAsync(cliPath, folder, scriptPath, settings, privateRoot, outputLimit ?? OutputLimit, onLine, ct);

        /// <summary>
        /// Copies the settings into a private folder, starts siril-cli on the script, forwards
        /// every output line, waits for the exit and deletes the folder. Throws an
        /// <see cref="IOException"/> before starting anything when the settings cannot be
        /// read, and an <see cref="OperationCanceledException"/> after the process was killed
        /// on cancellation: when siril-cli has exited and its output has closed, or
        /// <see cref="OutputGrace"/> after the kill when the output is still open then, held by a
        /// process it started that could not be killed or by a line the window is still showing
        /// (R-140, ADR 0128). When siril-cli exits by itself and such a
        /// process holds the output, the run ends as <see cref="OutputClosedAsync"/> says
        /// (R-142).
        /// </summary>
        /// <param name="cliPath">The full path of siril-cli.exe.</param>
        /// <param name="folder">The session folder.</param>
        /// <param name="scriptPath">The .ssf to run.</param>
        /// <param name="settings">The settings file to copy, or null for an empty
        /// copy.</param>
        /// <param name="privateRoot">The folder under which the private folder is
        /// made.</param>
        /// <param name="outputLimit">The longest wait for the output after siril-cli has
        /// exited by itself: <see cref="OutputLimit"/>, shorter in the tests.</param>
        /// <param name="onLine">Called for each stdout and stderr line, on a reader
        /// thread.</param>
        /// <param name="ct">Kills the process tree when cancelled.</param>
        /// <returns>siril-cli's exit code.</returns>
        static async Task<int> ExecuteAsync(string cliPath, string folder, string scriptPath, string settings,
                                            string privateRoot, TimeSpan outputLimit, Action<string> onLine, CancellationToken ct)
        {
            // the reading first: if it fails, nothing has been created and nothing starts
            byte[] copy = ReadSettings(settings);

            string dir = Path.Combine(privateRoot, "siril-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string config = Path.Combine(dir, "siril.ini");
                File.WriteAllBytes(config, copy);

                var psi = new ProcessStartInfo
                {
                    FileName = cliPath,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8,
                    WorkingDirectory = folder,
                };
                psi.ArgumentList.Add("-d");
                psi.ArgumentList.Add(folder);
                psi.ArgumentList.Add("-s");
                psi.ArgumentList.Add(scriptPath);
                psi.ArgumentList.Add("-i");
                psi.ArgumentList.Add(config);

                using var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
                var lines = new LineClock(onLine);
                process.OutputDataReceived += (_, e) => { if (e.Data != null) lines.Take(e.Data); };
                process.ErrorDataReceived += (_, e) => { if (e.Data != null) lines.Take(e.Data); };
                // the exit alone; WaitForExitAsync also waits for the output to close
                var exited = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                process.Exited += (_, _) => exited.TrySetResult();

                // The command line as the process gets it, from ProcessStartInfo itself, so the
                // log cannot drift from what runs.
                Log.Info("starting " + psi.FileName + " " + string.Join(" ", psi.ArgumentList.Select(a => "\"" + a + "\""))
                         + " (settings copied from " + LogText.Str(settings) + ", " + LogText.Int(copy.Length) + " bytes)");
                process.Start();
                Log.Debug("siril-cli started, pid " + LogText.Int(process.Id));
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                // The wait is for the exit and for the output to close. On cancellation the
                // process is killed through Register, it exits, its output closes and the wait
                // ends normally - only then is the cancellation reported. The token is not the
                // run's: it only bounds the wait for the output after a kill (R-140), which a
                // process that could not be killed holds open for as long as it lives (20 s in
                // the measurement of ADR 0111). Without a stop the wait is bounded once
                // siril-cli has exited (R-142).
                using var outputWait = new CancellationTokenSource();
                using (ct.Register(() => { Kill(process); outputWait.CancelAfter(OutputGrace); }))
                {
                    Task closed = process.WaitForExitAsync(outputWait.Token);
                    await Task.WhenAny(exited.Task, closed).ConfigureAwait(false);
                    var sinceExit = Stopwatch.StartNew();
                    bool leftOpen = !ct.IsCancellationRequested
                                    && !await OutputClosedAsync(closed, lines, OutputGrace, outputLimit).ConfigureAwait(false);
                    if (leftOpen)
                    {
                        // Nothing came for the grace: a process that prints nothing holds the
                        // output. Otherwise the limit ended the wait while lines still came,
                        // from such a process or from a window slower than the script, and
                        // those not taken yet are lost when the process is disposed.
                        string why = lines.Silence >= OutputGrace
                            ? ", but its output is still open " + LogText.Seconds(sinceExit.Elapsed)
                              + " later: a process it started still holds it; the run ends without waiting for it"
                            : ", but its lines were still coming " + LogText.Seconds(sinceExit.Elapsed)
                              + " later; the run ends, and the lines not shown yet are left out";
                        Log.Warn("siril-cli has exited with code " + LogText.Int(process.ExitCode) + why);
                        outputWait.Cancel();                    // ends "closed", which nobody awaits any more
                    }

                    try { if (!leftOpen) await closed.ConfigureAwait(false); }
                    catch (OperationCanceledException)
                    {
                        bool outputOpen = true;
                        if (!process.HasExited)
                        {
                            // siril-cli itself outlived the kill: a run is never called stopped
                            // while Siril still works in the session folder. The wait is for
                            // the process alone (a wait with a time limit does not also wait
                            // for the output), and the output then gets its grace again.
                            Log.Warn("siril-cli is still running " + LogText.Seconds(OutputGrace) + " after the kill; waiting for it to exit");
                            await Task.Run(() => { while (!process.WaitForExit(ExitPollMs)) { } }).ConfigureAwait(false);
                            using var afterExit = new CancellationTokenSource(OutputGrace);
                            try
                            {
                                await process.WaitForExitAsync(afterExit.Token).ConfigureAwait(false);
                                outputOpen = false;
                            }
                            catch (OperationCanceledException) { }
                        }
                        // A line in hand holds back the output's end until the window has shown
                        // it, even with no process left, as at the end of a long log; it does
                        // not rule out a process the kill could not find, such as one started
                        // through a launcher that has already exited. None in hand: the readers
                        // wait on the pipe, which a process holds. Not the silence, as after an
                        // exit of its own: this wait counts from the kill, and a line taken
                        // after it leaves less than the grace even when a process that prints
                        // nothing holds the output (ADR 0128).
                        if (outputOpen)
                            Log.Warn("siril-cli has exited, but " + (lines.InHand
                                ? "its lines were still coming " + LogText.Seconds(OutputGrace)
                                  + " later, and a process it started may still hold its output;"
                                  + " the run is reported as stopped, and the lines not shown yet are left out"
                                : "its output is still open " + LogText.Seconds(OutputGrace)
                                  + " later: a process it started is still running; the run is reported as stopped"));
                    }
                }

                ct.ThrowIfCancellationRequested();
                return process.ExitCode;
            }
            finally
            {
                // after Opreste too: siril-cli has already exited, so the copy is nobody's any
                // more
                DeleteQuietly(dir);
            }
        }

        /// <summary>
        /// Waits for the output to close after siril-cli has exited by itself, for as long as
        /// lines keep coming (R-142, ADR 0127): the last ones may still be in the pipe, and the
        /// window may show them more slowly than siril-cli printed them. Called right after the
        /// exit, from which both times are counted. Internal, for the tests.
        /// </summary>
        /// <param name="closed">Completes when the output has closed.</param>
        /// <param name="lines">What takes the lines, and knows since when none came.</param>
        /// <param name="grace">How long without a line ends the wait.</param>
        /// <param name="limit">How long ends the wait whatever still comes.</param>
        /// <returns>True when <paramref name="closed"/> completed, false when the wait ended
        /// before it.</returns>
        internal static async Task<bool> OutputClosedAsync(Task closed, LineClock lines, TimeSpan grace, TimeSpan limit)
        {
            var sinceExit = Stopwatch.StartNew();
            while (!closed.IsCompleted)
            {
                TimeSpan elapsed = sinceExit.Elapsed, silence = lines.Silence;
                if (silence > elapsed) silence = elapsed;       // a quiet command before the exit does not count
                TimeSpan left = grace - silence < limit - elapsed ? grace - silence : limit - elapsed;
                if (left <= TimeSpan.Zero) return false;
                await Task.WhenAny(closed, Task.Delay(left)).ConfigureAwait(false);
            }
            return true;
        }

        /// <summary>
        /// Hands siril-cli's lines on and knows how long ago the last one was done with. The two
        /// reader threads, stdout's and stderr's, use it at the same time.
        /// </summary>
        /// <param name="onLine">Takes each line; the window's handler shows it before it
        /// returns.</param>
        internal sealed class LineClock(Action<string> onLine)
        {
            /// <summary>How many lines are being handed on now: 0, 1 or 2.</summary>
            int _open;

            /// <summary>When the last line was done with, as a <see cref="Stopwatch"/>
            /// timestamp; at first, when the clock was made.</summary>
            long _last = Stopwatch.GetTimestamp();

            /// <summary>Hands one line on and returns when it was taken.</summary>
            /// <param name="line">The line, not null.</param>
            internal void Take(string line)
            {
                Interlocked.Increment(ref _open);
                try { onLine(line); }
                finally
                {
                    Volatile.Write(ref _last, Stopwatch.GetTimestamp());
                    Interlocked.Decrement(ref _open);
                }
            }

            /// <summary>Whether a line is being taken now: the window has not finished showing
            /// it.</summary>
            internal bool InHand => Volatile.Read(ref _open) > 0;

            /// <summary>How long no line has come or been in hand; zero while one is being
            /// taken.</summary>
            internal TimeSpan Silence => InHand ? TimeSpan.Zero : Stopwatch.GetElapsedTime(Volatile.Read(ref _last));
        }

        /// <summary>
        /// The bytes of Siril's config, or none when there is no config. ReadAllBytes shares
        /// the file for reading only. By the GLib source, a Siril save that lands exactly then
        /// fails and leaves the file whole; if the read shared deletion too, Siril could delete
        /// it and be left without it. So not FileShare.Delete, nor File.Copy, whose sharing
        /// mode is not checked.
        /// </summary>
        /// <param name="path">The config file, or null.</param>
        /// <returns>The file's bytes, or an empty array for null. Throws an
        /// <see cref="IOException"/> with the window's message when the file cannot be
        /// read.</returns>
        static byte[] ReadSettings(string path)
        {
            if (path == null) return Array.Empty<byte>();
            try { return File.ReadAllBytes(path); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                throw new IOException(SessionMessages.SirilSettingsUnreadable(path, e.Message), e);
            }
        }

        /// <summary>
        /// The copy's folder, with everything Siril left in it. Measured: it is deleted at the
        /// first try right after the exit (100 runs out of 100); if not after all, a few KB
        /// stay in %TEMP%.
        /// </summary>
        /// <param name="dir">The private folder to delete; a failure is ignored.</param>
        static void DeleteQuietly(string dir)
        {
            try { Directory.Delete(dir, recursive: true); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Log.Debug(e, "the private settings folder " + dir + " could not be deleted; it stays in %TEMP%");
            }
        }

        /// <summary>The diagnostic log: the command line started and what could not be
        /// cleaned up (R-110).</summary>
        static readonly Logger Log = LogManager.GetLogger(Loggers.Siril);

        /// <summary>Kills the process and its children, if it is still running; never
        /// throws. It runs inside the cancellation's callback, so anything it threw would
        /// leave <c>Cancel()</c> and, from a button, close the window (R-140).</summary>
        /// <param name="p">The siril-cli process.</param>
        static void Kill(Process p)
        {
            try
            {
                if (!p.HasExited)
                {
                    Log.Info("killing siril-cli and its children, the run was stopped");
                    p.Kill(entireProcessTree: true);
                }
            }
            catch (AggregateException e)
            {
                // Kill(entireProcessTree) ends every process it can and then reports the ones
                // it could not, together: a process the user may not terminate.
                Log.Warn(e, "not every process siril-cli started could be killed; one of them goes on running");
            }
            catch (Exception e) when (e is InvalidOperationException || e is System.ComponentModel.Win32Exception)
            {
                Log.Debug(e, "siril-cli could not be killed; it had probably exited");
            }
        }
    }
}
