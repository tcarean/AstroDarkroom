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

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace AstroPhotoAnalyzer.Tests;

/// <summary>
/// R-191 (ADR 0133): the console writes UTF-8, the encoding of the `-o` file, whatever it is
/// started from. `Program.Main` is the only place that touches the console, so its helpers are
/// tested alone and the built console is started twice: with its outputs in pipes, and with no
/// console at all.
/// </summary>
public class ProgramTests
{
    /// <summary>`poză_é_ș.fit`: one letter the Western pages lack, one they hold, one no console page holds.</summary>
    const string Name = "poz\u0103_\u00E9_\u0219.fit";

    static string ConsoleExe => Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "AstroPhotoAnalyzer.exe" : "AstroPhotoAnalyzer");

    [Fact]
    public void R191_TheConsoleIsSwitchedToUtf8ForTheRunAndPutBack()
    {
        // A console: its page is read, UTF-8 without a byte order mark is set, the old one comes back to be restored.
        var set = new List<Encoding>();
        Encoding? previous = Program.SwitchToUtf8(() => Encoding.Latin1, set.Add);
        Assert.Same(Encoding.Latin1, previous);
        Encoding utf8 = Assert.Single(set);
        Assert.Equal(Encoding.UTF8.CodePage, utf8.CodePage);
        Assert.Empty(utf8.GetPreamble());

        // Put back once, however many of the run's ends ask for it: its normal end, Ctrl+C, a crash.
        Action putBack = Program.PutBackOnce(previous, set.Add);
        putBack();
        putBack();
        Assert.Equal(2, set.Count);
        Assert.Same(Encoding.Latin1, set[1]);

        // No console (the output in a file, started by a program without one): the page cannot
        // be set, nothing was switched and there is nothing to put back; the run goes on.
        Assert.Null(Program.SwitchToUtf8(() => Encoding.Latin1, _ => throw new IOException("The handle is invalid.")));
        Assert.Null(Program.SwitchToUtf8(() => throw new IOException("The handle is invalid."), _ => { }));
        int calls = 0;
        Program.PutBackOnce(null, _ => calls++)();
        Assert.Equal(0, calls);

        // A console that went away during the run: the put-back does not throw.
        Program.PutBackOnce(Encoding.Latin1, _ => throw new IOException("The handle is invalid."))();
    }

    [Fact]
    public void R191_TheWritersWriteUtf8WithoutAByteOrderMark()
    {
        using var bytes = new MemoryStream();
        using (TextWriter w = Program.Utf8(bytes))
        {
            w.WriteLine("File: " + Name);
            Assert.Equal(Encoding.UTF8.GetBytes("File: " + Name + Environment.NewLine), bytes.ToArray());   // written at once, no buffer left for the end
        }
    }

    /// <summary>
    /// The built console, its two outputs in pipes, on a file that does not exist: the refusal
    /// names the file, and the name must come out in UTF-8. Before the fix it came out in the
    /// code page of the console the process was given (`poza_é_?.fit` at 850). The child gets a
    /// console without a window here, so either half of the fix, the page or the writers,
    /// passes this one; the next test is the one only the writers pass.
    /// </summary>
    [Fact]
    public async Task R191_AFileNameOutsideAsciiComesOutAsUtf8()
    {
        using var ws = new TempWorkspace();
        ProcessStartInfo start = new(ConsoleExe)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = ws.Dir,
        };
        start.ArgumentList.Add(Path.Combine(ws.Dir, Name));
        start.Environment["APA_LOG"] = "off";

        using Process p = Process.Start(start)!;
        using var err = new MemoryStream();
        using var output = new MemoryStream();
        Task all = Task.WhenAll(p.StandardError.BaseStream.CopyToAsync(err), p.StandardOutput.BaseStream.CopyToAsync(output), p.WaitForExitAsync());
        using var limit = new CancellationTokenSource();
        if (await Task.WhenAny(all, Task.Delay(TimeSpan.FromSeconds(30), limit.Token)) != all)
        {
            p.Kill(entireProcessTree: true);   // a read of a pipe cannot be cancelled: end the child, and the reads end with it
            Assert.Fail("AstroPhotoAnalyzer did not end within 30 s");
        }
        limit.Cancel();
        await all;

        Assert.Equal(1, p.ExitCode);
        AssertHoldsTheNameInUtf8(err.ToArray(), "stderr");
        Assert.StartsWith("AstroPhotoAnalyzer ", Encoding.UTF8.GetString(output.ToArray()));
        Assert.False(output.ToArray().AsSpan().StartsWith(Encoding.UTF8.GetPreamble()), "stdout starts with a byte order mark");
    }

    /// <summary>
    /// The built console started with no console at all (Windows' DETACHED_PROCESS), its two
    /// outputs in a file: there is no code page to switch, and .NET's own console writers
    /// encode in the system's ANSI page there (measured: `poza_é_?.fit`, with `E9` for the
    /// `é`), so only the writers of <c>Program.Utf8</c> make this UTF-8.
    /// </summary>
    [Fact]
    public void R191_WithNoConsoleAtAllTheOutputIsStillUtf8()
    {
        if (!OperatingSystem.IsWindows()) return;   // a detached process is Windows' notion

        using var ws = new TempWorkspace();
        string capture = ws.PathTo("captured.txt");
        int code = Detached.Run(ConsoleExe, Path.Combine(ws.Dir, Name), capture, TimeSpan.FromSeconds(30));

        Assert.Equal(1, code);
        // Read sharing every access: while the capture's handle could be inherited, a process
        // another test class started at that moment (the tests run in parallel) got a copy of
        // it too, and may still hold the file open for writing.
        byte[] bytes;
        using (var read = new FileStream(capture, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var copy = new MemoryStream())
        {
            read.CopyTo(copy);
            bytes = copy.ToArray();
        }
        AssertHoldsTheNameInUtf8(bytes, "the captured output");
        Assert.StartsWith("AstroPhotoAnalyzer ", Encoding.UTF8.GetString(bytes));
    }

    static void AssertHoldsTheNameInUtf8(byte[] bytes, string what)
    {
        string hex = Convert.ToHexString(bytes);
        Assert.True(hex.Contains(Convert.ToHexString(Encoding.UTF8.GetBytes(Name)), StringComparison.Ordinal),
            what + " does not hold the name in UTF-8: " + Encoding.Latin1.GetString(bytes) + " [" + hex + "]");
    }

    /// <summary>Starts a program with no console, its stdout and stderr in one file.</summary>
    static class Detached
    {
        const uint DetachedProcess = 0x8, UseStdHandles = 0x100, HandleFlagInherit = 1, WaitTimeout = 0x102;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct StartupInfo
        {
            public int Size;
            public string? Reserved, Desktop, Title;
            public int X, Y, XSize, YSize, XCountChars, YCountChars, FillAttribute, Flags;
            public short ShowWindow, Reserved2Size;
            public IntPtr Reserved2, StdInput, StdOutput, StdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ProcessInformation
        {
            public IntPtr Process, Thread;
            public int ProcessId, ThreadId;
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool CreateProcess(string? application, StringBuilder commandLine, IntPtr processAttributes, IntPtr threadAttributes, bool inheritHandles,
            uint flags, IntPtr environment, string? directory, ref StartupInfo startup, out ProcessInformation information);

        [DllImport("kernel32.dll")]
        static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);

        [DllImport("kernel32.dll")]
        static extern bool GetExitCodeProcess(IntPtr process, out int code);

        [DllImport("kernel32.dll")]
        static extern bool TerminateProcess(IntPtr process, int code);

        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr handle);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool SetHandleInformation(IntPtr handle, uint mask, uint flags);

        /// <summary>Runs the program on one argument and returns its exit code; a program that outlives the limit is ended and fails the test.</summary>
        internal static int Run(string exe, string argument, string captureFile, TimeSpan limit)
        {
            using var capture = new FileStream(captureFile, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
            IntPtr handle = capture.SafeFileHandle.DangerousGetHandle();
            Assert.True(SetHandleInformation(handle, HandleFlagInherit, HandleFlagInherit), "the capture file's handle cannot be inherited");
            var startup = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>(), Flags = (int)UseStdHandles, StdOutput = handle, StdError = handle };
            // APA_LOG is not set here: the child inherits this process's environment, and the log
            // it may write beside the executable is the tests' own folder.
            var commandLine = new StringBuilder("\"" + exe + "\" \"" + argument + "\"");
            Assert.True(CreateProcess(null, commandLine, IntPtr.Zero, IntPtr.Zero, true, DetachedProcess, IntPtr.Zero, null, ref startup, out ProcessInformation started),
                "CreateProcess failed: " + Marshal.GetLastWin32Error());
            try
            {
                if (WaitForSingleObject(started.Process, (uint)limit.TotalMilliseconds) == WaitTimeout)
                {
                    TerminateProcess(started.Process, 1);
                    Assert.Fail("AstroPhotoAnalyzer did not end within " + limit.TotalSeconds + " s");
                }
                Assert.True(GetExitCodeProcess(started.Process, out int code));
                return code;
            }
            finally
            {
                CloseHandle(started.Process);
                CloseHandle(started.Thread);
            }
        }
    }
}
