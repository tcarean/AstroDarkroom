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

// Program.cs - the entry point. Main opens the diagnostic log, makes the two outputs UTF-8
// (R-191), runs AnalyzerCli.Run once and closes the log; AnalyzerCli.Run is the place where
// everything can be tested, because it takes the output writers, and it configures no log, so
// the tests that call it in-process keep their capture (ADR 0069).

using System;
using System.IO;
using System.Text;

namespace AstroPhotoAnalyzer
{
    /// <summary>The console's entry point.</summary>
    static class Program
    {
        /// <summary>
        /// Runs the console on the real stdout and stderr, both written in UTF-8 (R-191), between
        /// the diagnostic log's first and last lines (R-170 to R-173).
        /// </summary>
        /// <param name="args">The command-line arguments, without the program's name.</param>
        /// <returns>The exit code of <see cref="AnalyzerCli.Run"/>: 0, 1, 2 or 3.</returns>
        internal static int Main(string[] args)
        {
            // Whatever Apply throws, the run goes on, with the log as far as it was set up, stdout
            // and stderr untouched (R-001, R-171). A folder that cannot be written does not end
            // here (Apply falls back to %LOCALAPPDATA% itself), and NLog's own assembly is no such
            // case: like the core's it must be there, since without it the core's first logger
            // throws.
            try
            {
                LogSetup.Apply("AstroPhotoAnalyzer", args);
            }
            catch (Exception)
            {
                // the run goes on without a log
            }

            // The report holds what the user brings: a path, a profile's name, a note quoted from
            // a file. In the console's own code page a letter it lacks came out as '?', and the
            // -o file, which is UTF-8, said something else (R-191, ADR 0133). Two steps, since
            // neither is enough alone: the console window's page is switched to UTF-8 for the
            // run, so that the screen reads the bytes right, and put back after it, since the
            // page belongs to the window and outlives the process; and the two streams are
            // written through UTF-8 writers of our own, because a process with no console to
            // switch would otherwise write in the system's code page (measured, ADR 0133).
            Encoding previous = SwitchToUtf8(() => Console.OutputEncoding, enc => Console.OutputEncoding = enc);

            // The page is put back at every end the process can still act on: here below, at
            // Ctrl+C or Ctrl+Break, which end the process without running the finally, and when
            // an exception nobody caught ends it, the same. A process ended from outside (Task
            // Manager, taskkill) cannot. Where nothing was switched (Windows without a
            // console) there is nothing to hook.
            Action putBack = PutBackOnce(previous, enc => Console.OutputEncoding = enc);
            if (previous != null)
            {
                try
                {
                    Console.CancelKeyPress += (_, _) => putBack();
                    AppDomain.CurrentDomain.UnhandledException += (_, _) => putBack();
                }
                catch (Exception)
                {
                    // a console that takes no handler: the finally below still puts the page back
                }
            }

            // Run's exit code, for the log's last line. A run that throws past AnalyzerCli's
            // catches crashes: the hook's Fatal line, written first, is then the crash's line.
            int code = 1;
            try
            {
                using TextWriter stdout = Utf8(Console.OpenStandardOutput()), stderr = Utf8(Console.OpenStandardError());
                code = AnalyzerCli.Run(args, stdout, stderr);
                return code;
            }
            finally
            {
                putBack();

                // Guarded like Apply: whatever Close throws, the exit code is kept.
                try
                {
                    LogSetup.Close(code);
                }
                catch (Exception)
                {
                    // the log's last line is lost, the exit code is not
                }
            }
        }

        /// <summary>
        /// Switches the console's output code page to UTF-8 for the run (R-191), through two
        /// delegates that stand for <see cref="Console.OutputEncoding"/>, so that a test can play
        /// a process with a console and one without.
        /// </summary>
        /// <param name="get">Reads the console's output encoding.</param>
        /// <param name="set">Sets it; throws when no console is attached.</param>
        /// <returns>The encoding to put back after the run; null when nothing was switched.</returns>
        internal static Encoding SwitchToUtf8(Func<Encoding> get, Action<Encoding> set)
        {
            try
            {
                Encoding previous = get();
                set(new UTF8Encoding(false));
                return previous;
            }
            catch (Exception)
            {
                // No console to switch (the output in a file or a pipe, from a program that has
                // none), or one that refuses: nothing was switched, nothing is put back, and
                // the run goes on, as it does without a log.
                return null;
            }
        }

        /// <summary>
        /// What puts the console's output code page back after the run (R-191): an action that
        /// sets <paramref name="previous"/> the first time it is called and does nothing after,
        /// so that every end of the run can call it: the normal one, Ctrl+C, a crash.
        /// </summary>
        /// <param name="previous">The encoding to put back; null when nothing was switched, and the action then does nothing.</param>
        /// <param name="set">Sets the console's output encoding; what it throws is swallowed (the console went away during the run).</param>
        /// <returns>
        /// The action; safe to call from any thread, any number of times. A call that finds
        /// another one at work waits for it, so whoever returns from it finds the page back.
        /// </returns>
        internal static Action PutBackOnce(Encoding previous, Action<Encoding> set)
        {
            var gate = new object();
            bool done = false;
            return () =>
            {
                if (previous == null) return;
                // A lock, not a flag alone: Main's finally and the Ctrl+C handler may both be
                // here, and the one that comes second must not let the process end before the
                // first has set the page.
                lock (gate)
                {
                    if (done) return;
                    done = true;
                    try
                    {
                        set(previous);
                    }
                    catch (Exception)
                    {
                        // the console went away during the run: there is no page to put back
                    }
                }
            };
        }

        /// <summary>
        /// A writer of UTF-8 without a byte order mark over one of the process's output
        /// streams (R-191), flushed at every write so that stdout and stderr keep their order
        /// on a screen.
        /// </summary>
        /// <param name="stream">The stream to write to; closed with the writer.</param>
        /// <returns>The writer.</returns>
        internal static TextWriter Utf8(Stream stream) => new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
    }
}
