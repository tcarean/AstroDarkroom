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

using System.IO;
using System.Runtime.InteropServices;
using ImageVisualCompare.Wpf.Imaging;

namespace ImageVisualCompare.Tests;

/// <summary>
/// CR-025: a decode that writes a <c>WriteableBitmap</c>, a FITS's or a float TIFF's, makes WPF
/// give its thread a hidden top-level window. On a thread of the pool that window went
/// unanswered for 18.6 s, until the pool ended the thread (measured on 2026-11-23); on the
/// decode thread it is answered, since the thread processes messages between decodes (R-082).
/// </summary>
public sealed class DecodeThreadTests : IDisposable
{
    /// <summary>How long a window has to answer: far above the milliseconds a pumping thread takes.</summary>
    private const uint AnswerMilliseconds = 2000;

    private readonly TempImages _images = new();

    public void Dispose() => _images.Dispose();

    [Fact]
    public async Task R082_AFitsDecode_RunsOnTheDecodeThread_WhoseWindowsAnswer()
    {
        string path = _images.WriteBytes("plane.fit", FitsFixture.Image(16, 6, 4, 3, new double[6 * 4 * 3]));

        await new FitsImageLoader().LoadAsync(path);

        AssertTheDecodeThreadsWindowsAnswer(await DecodeThread.RunAsync(GetCurrentThreadId));
    }

    [Fact]
    public async Task R082_AFloatTiffDecode_RunsOnTheDecodeThread_WhoseWindowsAnswer()
    {
        string path = _images.WriteFloatTiff("float.tif", 6, 4, 3, new float[6 * 4 * 3]);

        LoadedImage image = await new WicImageLoader().LoadAsync(path);

        Assert.True(image.Info.IsFloat);
        AssertTheDecodeThreadsWindowsAnswer(await DecodeThread.RunAsync(GetCurrentThreadId));
    }

    [Fact]
    public async Task R082_AFailedDecode_ComesBackThroughTheTask()
    {
        await Assert.ThrowsAsync<FileNotFoundException>(() => new FitsImageLoader().LoadAsync(_images.PathFor("missing.fit")));
    }

    /// <summary>
    /// The review of the branch: WPF ends an operation whose work throws an
    /// <see cref="OperationCanceledException"/> as cancelled, and its task throws a new
    /// <see cref="TaskCanceledException"/> without the load's token (measured on 2026-11-23),
    /// where <c>Task.Run</c> gave back the work's own.
    /// </summary>
    [Fact]
    public async Task R082_ADecodeCancelledWhileItRuns_ComesBackAsItsOwnException()
    {
        using var load = new CancellationTokenSource();
        OperationCanceledException? thrown = null;

        OperationCanceledException cancelled = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => DecodeThread.RunAsync<int>(
            () =>
            {
                load.Cancel();
                thrown = new OperationCanceledException(load.Token);
                throw thrown;
            },
            load.Token));

        Assert.Same(thrown, cancelled);
        Assert.Equal(load.Token, cancelled.CancellationToken);
    }

    /// <summary>
    /// The second review of the branch: an <see cref="OperationCanceledException"/> the work
    /// throws while the load goes on is the one case where only the work's own exception, kept
    /// inside the operation, reaches the caller; WPF alone would give a new one.
    /// </summary>
    [Fact]
    public async Task R082_AnOperationCanceledExceptionOfTheWorkAlone_ComesBackAsItself()
    {
        using var load = new CancellationTokenSource();
        var thrown = new OperationCanceledException("a stream gave up");

        OperationCanceledException cancelled = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => DecodeThread.RunAsync<int>(() => throw thrown, load.Token));

        Assert.Same(thrown, cancelled);
        Assert.False(load.IsCancellationRequested);
    }

    [Fact]
    public async Task R082_ADecodeCancelledBeforeItRuns_ComesBackAsTaskRunGivesIt()
    {
        using var load = new CancellationTokenSource();
        load.Cancel();
        bool ran = false;

        TaskCanceledException cancelled = await Assert.ThrowsAsync<TaskCanceledException>(
            () => DecodeThread.RunAsync(() => ran = true, load.Token));

        Assert.False(ran);
        Assert.Equal(load.Token, cancelled.CancellationToken);
    }

    /// <summary>
    /// The decode wrote its bitmap on that thread, so the thread holds WPF's window, and every
    /// top-level window of the thread answers a sent message.
    /// </summary>
    private static void AssertTheDecodeThreadsWindowsAnswer(uint thread)
    {
        var windows = new List<IntPtr>();
        EnumThreadWindows(thread, (window, _) =>
        {
            windows.Add(window);
            return true;
        }, IntPtr.Zero);

        Assert.NotEmpty(windows);
        Assert.All(windows, window => Assert.NotEqual(
            IntPtr.Zero,
            SendMessageTimeout(window, WmNull, IntPtr.Zero, IntPtr.Zero, SmtoBlock, AnswerMilliseconds, out _)));
    }

    private const uint WmNull = 0;

    private const uint SmtoBlock = 1;

    private delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern bool EnumThreadWindows(uint threadId, EnumWindowsProc callback, IntPtr parameter);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(
        IntPtr window, uint message, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);
}
