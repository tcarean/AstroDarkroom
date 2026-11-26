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
using System.Text;

namespace AstroPhotoAnalyzer.Tests;

/// <summary>
/// R-191 (ADR 0133): the console writes UTF-8, the bytes of the `-o` file, whatever it is
/// started from. `Program.Main` is the only place that touches the console, so its two helpers
/// are tested alone and the built console is started once with its output in a pipe.
/// </summary>
public class ProgramTests
{
    /// <summary>`poză_é_ș.fit`: one letter the Western pages lack, one they hold, one no console page holds.</summary>
    const string Name = "poz\u0103_\u00E9_\u0219.fit";

    [Fact]
    public void R191_TheConsoleIsSwitchedToUtf8ForTheRunAndPutBack()
    {
        // A console: its page is read, UTF-8 without a byte order mark is set, the old one comes back to be restored.
        Encoding? set = null;
        Encoding? previous = Program.SwitchToUtf8(() => Encoding.Latin1, e => set = e);
        Assert.Same(Encoding.Latin1, previous);
        Assert.NotNull(set);
        Assert.Equal(Encoding.UTF8.CodePage, set!.CodePage);
        Assert.Empty(set.GetPreamble());

        // No console (the output in a file, started by a program without one): the page cannot
        // be set, nothing was switched and there is nothing to put back; the run goes on.
        Assert.Null(Program.SwitchToUtf8(() => Encoding.Latin1, _ => throw new IOException("The handle is invalid.")));
        Assert.Null(Program.SwitchToUtf8(() => throw new IOException("The handle is invalid."), _ => { }));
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
    /// code page of the console the process was given (`poza_é_?.fit` at 850).
    /// </summary>
    [Fact]
    public async Task R191_AFileNameOutsideAsciiComesOutAsUtf8()
    {
        using var ws = new TempWorkspace();
        string exe = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "AstroPhotoAnalyzer.exe" : "AstroPhotoAnalyzer");
        ProcessStartInfo start = new(exe)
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
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        Task errors = p.StandardError.BaseStream.CopyToAsync(err, limit.Token);
        await p.StandardOutput.BaseStream.CopyToAsync(output, limit.Token);
        await errors;
        await p.WaitForExitAsync(limit.Token);

        Assert.Equal(1, p.ExitCode);
        string hex = Convert.ToHexString(err.ToArray());
        Assert.True(hex.Contains(Convert.ToHexString(Encoding.UTF8.GetBytes(Name)), StringComparison.Ordinal),
            "stderr does not hold the name in UTF-8: " + Encoding.Latin1.GetString(err.ToArray()) + " [" + hex + "]");
        Assert.StartsWith("AstroPhotoAnalyzer ", Encoding.UTF8.GetString(output.ToArray()));
        Assert.False(output.ToArray().AsSpan().StartsWith(Encoding.UTF8.GetPreamble()), "stdout starts with a byte order mark");
    }
}
