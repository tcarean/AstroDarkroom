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

using System.Runtime.ExceptionServices;
using System.Windows.Threading;
using ImageVisualCompare.Wpf.Logging;
using NLog;

namespace ImageVisualCompare.Wpf.Imaging;

/// <summary>
/// The one thread every decode runs on (R-082, ADR 0070): started at the first decode, kept for
/// the whole run, and processing window messages whenever it is not decoding. WPF gives the
/// thread that first writes a <see cref="System.Windows.Media.Imaging.WriteableBitmap"/> a
/// hidden top-level window, which a program sending a message to every window waits for; on a
/// thread of the pool, which processes no messages, that window went unanswered until the pool
/// ended the thread.
/// </summary>
internal static class DecodeThread
{
    /// <summary>The thread's start, in the diagnostic log (R-121).</summary>
    private static readonly Logger Log = LogManager.GetLogger(Loggers.Load);

    /// <summary>The dispatcher of the thread, which runs it; made at the first decode.</summary>
    private static readonly Lazy<Dispatcher> Instance = new(Start, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Runs a piece of work on the decode thread, after the work asked for before it: decodes
    /// run one at a time, in the order they were asked for.
    /// </summary>
    /// <typeparam name="T">What the work gives back.</typeparam>
    /// <param name="work">
    /// The work, a decode; not null. Its exceptions come back through the task as themselves,
    /// a cancellation with the token it was thrown with, as <c>Task.Run</c> gives them back.
    /// </param>
    /// <param name="cancellationToken">
    /// A load stopped before the work starts ends the task as cancelled, with a
    /// <see cref="TaskCanceledException"/> that carries this token; once it runs, the work looks
    /// at the token itself.
    /// </param>
    /// <returns>The work's result, on the thread that awaits it.</returns>
    public static async Task<T> RunAsync<T>(Func<T> work, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(work);

        // WPF ends an operation whose work throws an OperationCanceledException as cancelled, and
        // its task then throws a new TaskCanceledException without the load's token (measured on
        // 2026-11-23). The work's exception is kept here instead, and thrown again below.
        ExceptionDispatchInfo? failure = null;
        T result;
        try
        {
            result = await Instance.Value.InvokeAsync(
                () =>
                {
                    try
                    {
                        return work();
                    }
                    catch (Exception ex)
                    {
                        failure = ExceptionDispatchInfo.Capture(ex);
                        return default!;
                    }
                },
                DispatcherPriority.Normal,
                cancellationToken).Task.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Stopped before it ran: said with the load's token, as Task.Run says it, whose task
            // throws a TaskCanceledException then.
            throw new TaskCanceledException(null, null, cancellationToken);
        }

        failure?.Throw();
        return result;
    }

    /// <summary>
    /// Starts the thread: a background thread, so it never keeps the process alive, in a
    /// single-threaded apartment, as WPF asks of a thread that runs a dispatcher, whose
    /// dispatcher loop processes the window messages between decodes.
    /// </summary>
    /// <returns>The thread's dispatcher, once the thread has made it.</returns>
    private static Dispatcher Start()
    {
        Dispatcher? dispatcher = null;
        using var started = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            dispatcher = Dispatcher.CurrentDispatcher;
            started.Set();
            Log.Debug("the decode thread started; every decode runs on it, one at a time");
            Dispatcher.Run();
        })
        {
            IsBackground = true,
            Name = "decode",
        };
        thread.SetApartmentState(ApartmentState.STA);

        // The thread outlives the call that starts it, so it does not take that call's context:
        // each decode runs in the context of the call that asked for it.
        using (ExecutionContext.SuppressFlow())
        {
            thread.Start();
        }

        started.Wait();
        return dispatcher!;
    }
}
