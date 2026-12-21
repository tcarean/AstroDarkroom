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
using System.Globalization;
using System.IO.Pipes;
using System.Reflection;
using System.Runtime.Versioning;
using System.Text;
using System.Text.RegularExpressions;
using NLog;
using NLog.Targets;
using Xunit.Abstractions;
using static CopyWcs.Tests.LogFiles;

namespace CopyWcs.Tests;

/// <summary>
/// The diagnostic log (R-040 to R-046, ADR 0009), after FlatCheck's LoggingTests: where the files
/// go and how they roll, the lines of a process, what a copy writes, the level, the two writers,
/// the language. The file tests run the applications' configuration (<see cref="LogSetup.Build"/>)
/// in a private <see cref="LogFactory"/>, so they touch neither the test assembly's log
/// (<see cref="LogCapture"/>) nor the tests beside them.
/// </summary>
public class LoggingTests
{
    private readonly ITestOutputHelper _output;

    /// <summary>The runner's output, for the measured file lists.</summary>
    public LoggingTests(ITestOutputHelper output) => _output = output;

    /// <summary>The keys of the test pair's copy, in the order the selection takes them (R-007).</summary>
    private static readonly string[] PairKeys =
        ["CTYPE1", "CTYPE2", "CRPIX1", "CRPIX2", "CRVAL1", "CRVAL2", "CDELT1", "CDELT2", "PLTSOLVD", "A_0_2", "BP_1_1", "FOCALLEN", "XPIXSZ", "OBJECT", "TELESCOP"];

    /// <summary>Writes <paramref name="bytes"/> of lines through one executable's configuration and closes it.</summary>
    private static void WriteThrough(string folder, string executable, long bytes, string tag)
    {
        using LogFactory factory = Factory(LogSetup.Build(executable, folder, LogLevel.Debug));
        Logger log = factory.GetLogger("Rolling");
        string payload = new('x', 4000);
        long lines = bytes / (payload.Length + 100) + 1;
        for (long i = 0; i < lines; i++)
        {
            log.Info($"{tag} {i:D6} {payload}");
        }

        log.Info($"{tag} last");
        factory.Shutdown();
    }

    // ---------------------------------------------------------------- R-040: the files

    [Fact]
    public void R040_TheLogFolderIsBesideTheExecutableAndTheFileBeginsWithItsName()
    {
        using var ws = new TempWorkspace();
        string fallback = ws.FilePath("fallback");

        string folder = LogSetup.ResolveFolder(ws.Dir, fallback, "copywcs", out bool fellBack);

        Assert.False(fellBack);
        Assert.Equal(Path.Combine(ws.Dir, "log"), folder);
        Assert.True(Directory.Exists(folder));
        Assert.Empty(Directory.GetFileSystemEntries(folder));   // the probe is gone
        Assert.False(Directory.Exists(fallback));

        using (LogFactory factory = Factory(LogSetup.Build("copywcs", folder, LogLevel.Debug)))
        {
            factory.GetLogger("Test").Info("hello");
            factory.Shutdown();
        }

        string file = Path.Combine(folder, "copywcs.log");
        Assert.Equal([file], Directory.GetFiles(folder));
        byte[] bytes = File.ReadAllBytes(file);
        Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "no BOM");
        string line = Encoding.UTF8.GetString(bytes).TrimEnd('\r', '\n');
        Assert.Matches(LinePrefix, line);
        Assert.EndsWith(" INFO  [" + Environment.ProcessId + ":" + Environment.CurrentManagedThreadId + "] Test hello", line, StringComparison.Ordinal);
    }

    [Fact]
    public void R040_WhenTheFolderBesideCannotBeWrittenTheLogGoesToTheFallback()
    {
        using var ws = new TempWorkspace();
        // A FILE named log where the folder should be: the folder cannot be created.
        ws.WriteFile("log", [1]);
        string fallbackRoot = ws.FilePath("LocalAppData");

        string folder = LogSetup.ResolveFolder(ws.Dir, fallbackRoot, "copywcs", out bool fellBack);

        Assert.True(fellBack);
        Assert.Equal(Path.Combine(fallbackRoot, "CopyWcs", "log"), folder);
        Assert.True(Directory.Exists(folder));
        Assert.Empty(Directory.GetFileSystemEntries(folder));
        Assert.Contains("(fallback", LogSetup.StartupLine("copywcs", [], folder, true, LogLevel.Debug), StringComparison.Ordinal);
    }

    /// <summary>
    /// The folder probe also opens the file NLog will append to: a read-only newest file sends
    /// the log to the fallback, where it would otherwise pass the probe and lose every line
    /// (FlatCheck's review, A16).
    /// </summary>
    [Fact]
    public void R040_AReadOnlyNewestLogFileSendsTheLogToTheFallback()
    {
        using var ws = new TempWorkspace();
        string beside = ws.FilePath("exe");
        string folder = Path.Combine(beside, LogSetup.FolderName);
        Directory.CreateDirectory(folder);
        string newest = Path.Combine(folder, "copywcs_03.log");
        File.WriteAllText(Path.Combine(folder, "copywcs.log"), "old\n");
        File.WriteAllText(newest, "newest\n");
        File.SetAttributes(newest, FileAttributes.ReadOnly);
        try
        {
            string chosen = LogSetup.ResolveFolder(beside, ws.FilePath("fallback"), "copywcs", out bool fellBack);

            Assert.True(fellBack);
            Assert.Equal(Path.Combine(ws.FilePath("fallback"), LogSetup.FallbackFolder, LogSetup.FolderName), chosen);
        }
        finally
        {
            File.SetAttributes(newest, FileAttributes.Normal);
        }
    }

    /// <summary>A file another process of the same executable holds open (R-045) passes the
    /// probe: the second window logs beside the first.</summary>
    [Fact]
    public void R040_ALogFileAnotherProcessHoldsOpenStillPassesTheProbe()
    {
        using var ws = new TempWorkspace();
        string beside = ws.FilePath("exe");
        string folder = Path.Combine(beside, LogSetup.FolderName);
        using LogFactory other = Factory(LogSetup.Build("copywcs", folder, LogLevel.Debug));
        other.GetLogger("Other").Info("held open");

        string chosen = LogSetup.ResolveFolder(beside, ws.FilePath("fallback"), "copywcs", out bool fellBack);

        Assert.False(fellBack);
        Assert.Equal(folder, chosen);
        other.Shutdown();
    }

    [Fact]
    public void R040_TheLogRollsAt1MiBAndKeepsAtMost5Files()
    {
        using var ws = new TempWorkspace();
        string folder = ws.FilePath("log");

        WriteThrough(folder, "copywcs", 8 * LogSetup.FileSizeLimit, "console");

        string[] files = FilesOf(folder, "copywcs");
        foreach (string f in files)
        {
            _output.WriteLine($"{Path.GetFileName(f)} {new FileInfo(f).Length} bytes");
        }

        Assert.Equal(Directory.GetFiles(folder).Length, files.Length);   // nothing else is left
        Assert.Equal(LogSetup.FilesPerExecutable, files.Length);
        Assert.All(files, f => Assert.InRange(new FileInfo(f).Length, 1, LogSetup.FileSizeLimit + 4200));
        // The newest file is the one with the highest number, and it holds the last line.
        Assert.Equal(["copywcs_03.log", "copywcs_04.log", "copywcs_05.log", "copywcs_06.log", "copywcs_07.log"],
                     files.Select(Path.GetFileName));
        Assert.EndsWith("console last", File.ReadAllLines(files[^1])[^1], StringComparison.Ordinal);

        // The next process goes on in the newest file: the same five names, the newest grown,
        // nothing started and nothing deleted (one file per process was rejected, ADR 0009).
        long newestBefore = new FileInfo(files[^1]).Length;
        WriteThrough(folder, "copywcs", 1000, "next");
        string[] after = FilesOf(folder, "copywcs");
        foreach (string f in after)
        {
            _output.WriteLine($"after a second process: {Path.GetFileName(f)} {new FileInfo(f).Length} bytes");
        }

        Assert.Equal(files.Select(Path.GetFileName), after.Select(Path.GetFileName));
        Assert.True(new FileInfo(after[^1]).Length > newestBefore, "the newest file did not grow");
        Assert.EndsWith("next last", File.ReadAllLines(after[^1])[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void R040_OneExecutablesRollingLeavesTheOthersFilesAlone()
    {
        using var ws = new TempWorkspace();
        string folder = ws.FilePath("log");
        // The window's log first, rolled once, then the console's, rolled many times, in the
        // same folder: CopyWcs.Wpf begins with the same letters as copywcs, in another case.
        WriteThrough(folder, "CopyWcs.Wpf", 3 * LogSetup.FileSizeLimit / 2, "window");
        string[] window = FilesOf(folder, "CopyWcs.Wpf");
        Assert.Equal(2, window.Length);

        WriteThrough(folder, "copywcs", 8 * LogSetup.FileSizeLimit, "console");

        Assert.Equal(window, FilesOf(folder, "CopyWcs.Wpf"));
        Assert.EndsWith("window last", File.ReadAllLines(window[^1])[^1], StringComparison.Ordinal);
        Assert.Equal(LogSetup.FilesPerExecutable, FilesOf(folder, "copywcs").Length);
    }

    [Theory]
    // Windows paths with forward slashes, which Windows accepts and Unix can split too: the test
    // project is portable, and a backslash is not a separator there.
    [InlineData("C:/Tools/copywcs.exe", "copywcs", "copywcs")]
    [InlineData("C:/Tools/copywcs-1.1.exe", "copywcs", "copywcs-1.1")]
    [InlineData("C:/Program Files/dotnet/dotnet.exe", "copywcs", "copywcs")]
    [InlineData("/usr/share/dotnet/dotnet", "copywcs", "copywcs")]
    [InlineData(null, "CopyWcs.Wpf", "CopyWcs.Wpf")]
    public void R040_TheFilesBeginWithTheExecutablesName(string? processPath, string entry, string expected)
    {
        Assert.Equal(expected, LogSetup.ExecutableName(processPath, entry));
    }

    // ---------------------------------------------------------------- R-041: the lines of a process

    [Fact]
    public void R041_TheFirstLineCarriesTheFacts()
    {
        string line = LogSetup.StartupLine("copywcs", [@"D:\stacks\solved one.fit", "--lang", "ro"],
                                           @"D:\tools\log", false, LogLevel.Debug);

        Assert.StartsWith("copywcs " + VersionInfo.Value + " starting; exe=", line, StringComparison.Ordinal);
        Assert.Contains(@"; args=[""D:\stacks\solved one.fit"", ""--lang"", ""ro""]; cwd=", line, StringComparison.Ordinal);
        Assert.Contains(@"; log=D:\tools\log; level=Debug; os=", line, StringComparison.Ordinal);
        Assert.DoesNotContain("fallback", line, StringComparison.Ordinal);
        foreach (string part in new[] { "; cpus=", "; memory=", " GiB; runtime=", "; culture=", "; tz=", " (UTC" })
        {
            Assert.Contains(part, line, StringComparison.Ordinal);
        }

        Assert.EndsWith("; pid=" + Environment.ProcessId, line, StringComparison.Ordinal);
    }

    /// <summary>
    /// An argument holding a control character is written with it as <c>\xNN</c>, so the first
    /// line stays one line (R-041; Cleanup 15 of the review of 2026-11-16: a line break in an
    /// argument split it, the rest of the line without its time or level).
    /// </summary>
    [Fact]
    public void R041_AnArgumentHoldingALineBreakStaysOnTheFirstLine()
    {
        string line = LogSetup.StartupLine("copywcs", ["a\nb.fit", "c\r\nd.fit", "e\tf.fit"],
                                           @"D:\tools\log", false, LogLevel.Debug);

        Assert.DoesNotContain('\n', line);
        Assert.DoesNotContain('\r', line);
        Assert.Contains(@"; args=[""a\x0Ab.fit"", ""c\x0D\x0Ad.fit"", ""e\x09f.fit""]; cwd=", line, StringComparison.Ordinal);
    }

    [Fact]
    public void R041_TheConfigurationHasOneFileTargetAndNoConsole()
    {
        var config = LogSetup.Build("copywcs", @"C:\any\log", LogLevel.Debug);

        var file = Assert.IsType<AtomicFileTarget>(Assert.Single(config.AllTargets));
        Assert.Equal(LogSetup.FileSizeLimit, file.ArchiveAboveSize);
        Assert.Equal(LogSetup.FilesPerExecutable, file.MaxArchiveFiles);
        Assert.True(file.KeepFileOpen);
        Assert.True(file.ConcurrentWrites);
        var rule = Assert.Single(config.LoggingRules);
        Assert.True(rule.IsLoggingEnabledForLevel(LogLevel.Debug));
        Assert.False(rule.IsLoggingEnabledForLevel(LogLevel.Trace));
    }

    /// <summary>
    /// The lines of a process, of every level, through the process's logger and a run's, as the
    /// code writes them: the first line, a run's Trace, Debug, Info, Warn and Error lines, the
    /// process's Error and Fatal lines, the last line.
    /// </summary>
    private static readonly (string Logger, LogLevel Level, string Message)[] FramedLines =
    [
        (LogSetup.ProcessLogger, LogLevel.Info, "copywcs 1.0.0 starting; args=[\"a.fit\", \"b.fit\"]"),
        ("FitsHeader", LogLevel.Trace, "a.fit card 1: SIMPLE  = T"),
        ("WcsCopy", LogLevel.Debug, "selected 15 keys"),
        ("WcsCopy", LogLevel.Info, "copy start source=a.fit dest=b.fit"),
        ("WcsCopy", LogLevel.Warn, "dimensions differ: source 100x80, destination 200x80; not forced, nothing is written"),
        ("WcsCopy", LogLevel.Error, "the write of b.fit failed"),
        (LogSetup.ProcessLogger, LogLevel.Error, "a task failed and nobody awaited it"),
        (LogSetup.ProcessLogger, LogLevel.Fatal, "unhandled exception, the process ends"),
        (LogSetup.ProcessLogger, LogLevel.Info, "exit 1 after 0.1 s"),
    ];

    /// <summary>Writes <see cref="FramedLines"/> through the applications' configuration at <paramref name="minimum"/> and reads back each line's level, logger and message.</summary>
    private static List<(string Logger, LogLevel Level, string Message)> WriteFramedLines(LogLevel minimum)
    {
        using var ws = new TempWorkspace();
        string folder = ws.FilePath("log");
        using (LogFactory factory = Factory(LogSetup.Build("copywcs", folder, minimum)))
        {
            foreach ((string logger, LogLevel level, string message) in FramedLines)
            {
                factory.GetLogger(logger).Log(level, message);
            }

            factory.Shutdown();
        }

        var line = new Regex(@"^\S+ \S+ (?<level>[A-Z]+) +\[\d+:\d+\] (?<logger>\S+) (?<message>.*)$");
        return File.ReadAllLines(Path.Combine(folder, "copywcs.log"))
                   .Select(l => line.Match(l))
                   .Select(m => (m.Groups["logger"].Value, LogLevel.FromString(m.Groups["level"].Value), m.Groups["message"].Value))
                   .ToList();
    }

    /// <summary>
    /// Above Info, the process's first and last lines still frame its log, the only Info lines
    /// written; every other line follows the level, the process's own Error line included (R-041,
    /// R-044, ADR 0035; CR-024 of the review of 2026-11-16: at warn the log held a lone WARN line,
    /// with no version and no exit).
    /// </summary>
    /// <param name="level">The level asked.</param>
    /// <param name="expected">The indexes in <see cref="FramedLines"/> of the lines written, by hand.</param>
    [Theory]
    [InlineData("Warn", new[] { 0, 4, 5, 6, 7, 8 })]
    [InlineData("Error", new[] { 0, 5, 6, 7, 8 })]
    [InlineData("Fatal", new[] { 0, 7, 8 })]
    public void R041_AboveInfoTheFirstAndLastLinesAreStillWritten(string level, int[] expected)
    {
        var written = WriteFramedLines(LogLevel.FromString(level));

        Assert.Equal(expected.Select(i => FramedLines[i]).ToList(), written);
        Assert.StartsWith("copywcs 1.0.0 starting", written[0].Message, StringComparison.Ordinal);
        Assert.Equal("exit 1 after 0.1 s", written[^1].Message);
    }

    /// <summary>
    /// At Info and below the level alone decides which lines are written, each once (R-041, R-044,
    /// ADR 0035). A second rule for the process's lines would not double them, NLog writing an
    /// event once into a target; that one rule is kept there is
    /// <see cref="R041_TheConfigurationHasOneFileTargetAndNoConsole"/>'s to see.
    /// </summary>
    /// <param name="level">The level asked.</param>
    /// <param name="expected">The indexes in <see cref="FramedLines"/> of the lines written, by hand.</param>
    [Theory]
    [InlineData("Info", new[] { 0, 3, 4, 5, 6, 7, 8 })]
    [InlineData("Debug", new[] { 0, 2, 3, 4, 5, 6, 7, 8 })]
    [InlineData("Trace", new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 })]
    public void R041_AtInfoAndBelowEveryLineOfTheLevelIsWrittenOnce(string level, int[] expected)
    {
        var written = WriteFramedLines(LogLevel.FromString(level));

        Assert.Equal(expected.Select(i => FramedLines[i]).ToList(), written);
    }

    /// <summary>A crash the window's dispatcher sees and then the process sees again is written
    /// once with its stack: the second Fatal line names the first (FlatCheck's ADR 0072).</summary>
    [Fact]
    public void R041_TheSameCrashSeenByTwoHooksIsWrittenOnce()
    {
        var crash = new InvalidOperationException("the window fell over");
        using var capture = LogCapture.Start();

        LogSetup.Fatal(crash, "unhandled exception on the window's thread");
        LogSetup.Fatal(crash, "unhandled exception, the process ends");
        LogSetup.Fatal(new InvalidOperationException("another"), "unhandled exception, the process ends");

        var fatal = capture.Events.Where(e => e.Level == LogLevel.Fatal && e.Logger == "Process").ToList();
        Assert.Equal(3, fatal.Count);
        Assert.Same(crash, fatal[0].Exception);
        Assert.Null(fatal[1].Exception);
        Assert.Equal("unhandled exception, the process ends: the exception logged above", fatal[1].Message);
        Assert.NotNull(fatal[2].Exception);
    }

    /// <summary>The log writes an elapsed time in two forms only: milliseconds, or seconds with
    /// one decimal, as the last line does; never whole seconds.</summary>
    [Fact]
    public void R041_TheLastLineGivesTheSecondsWithOneDecimal()
    {
        Assert.Equal("12.9 s", LogText.Seconds(TimeSpan.FromMilliseconds(12900)));
        Assert.Equal("0.8 s", LogText.Seconds(TimeSpan.FromMilliseconds(800)));
        Assert.Equal("5 ms", LogText.Ms(5));
    }

    /// <summary>The console's executable as the build copies it beside the tests.</summary>
    private static string ConsoleExe => Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "copywcs.exe" : "copywcs");

    /// <summary>
    /// Runs the real console, without a window, its level variable as given: removed for null,
    /// whatever the developer's own environment says (ADR 0040). It runs in a working folder of its
    /// own, which its first line names, and its lines are read while this test still holds its
    /// handle, so no other process can be given its id meanwhile. Its output is read while the test
    /// waits for its end, so a console that never ends fails the test after 30 s instead of holding
    /// the gate (the review of the branch, 2026-11-23).
    /// </summary>
    /// <param name="level">The value of <c>COPYWCS_LOG</c>, or null for none.</param>
    /// <param name="args">The console's arguments.</param>
    /// <returns>The exit code, the whole lines the process wrote in the log, in order, and the
    /// seconds from its start to its end as the test measured them.</returns>
    private static async Task<(int Code, List<string> Lines, double Seconds)> RunTheConsole(string? level, params string[] args)
    {
        Assert.True(File.Exists(ConsoleExe), "the console's executable is not beside the tests: " + ConsoleExe);
        using var cwd = new TempWorkspace();
        ProcessStartInfo start = new(ConsoleExe) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = cwd.Dir };
        foreach (string a in args)
        {
            start.ArgumentList.Add(a);
        }

        start.Environment.Remove(LogSetup.LevelVariable);
        if (level is not null)
        {
            start.Environment[LogSetup.LevelVariable] = level;
        }

        Stopwatch clock = Stopwatch.StartNew();
        using Process p = Process.Start(start)!;
        Task<string> output = p.StandardOutput.ReadToEndAsync();
        if (!p.WaitForExit(30_000))
        {
            p.Kill();
            p.WaitForExit(5_000); // the kill only starts the end; its working folder goes after it
            Assert.Fail("copywcs did not end within 30 s");
        }

        double seconds = clock.Elapsed.TotalSeconds;
        await output;
        return (p.ExitCode, ConsoleLinesOf(p.Id, Path.GetFileName(cwd.Dir)), seconds);
    }

    /// <summary>
    /// The lines one console process wrote, in the log beside the executable: those of its process
    /// id from its first line on, the one that names its working folder; none when it wrote no
    /// first line. The files are opened sharing every access, as another test's process may hold
    /// them.
    /// </summary>
    /// <param name="pid">The process's id.</param>
    /// <param name="folderName">The name of its working folder.</param>
    /// <returns>The whole lines, in the files' order.</returns>
    private static List<string> ConsoleLinesOf(int pid, string folderName)
    {
        string folder = Path.Combine(AppContext.BaseDirectory, LogSetup.FolderName);
        List<string> lines = [];
        if (!Directory.Exists(folder))
        {
            return lines;
        }

        string mark = " [" + pid.ToString(CultureInfo.InvariantCulture) + ":";
        foreach (string f in FilesOf(folder, "copywcs"))
        {
            using FileStream s = new(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using StreamReader r = new(s);
            for (string? l = r.ReadLine(); l is not null; l = r.ReadLine())
            {
                if (l.Contains(mark, StringComparison.Ordinal) && (lines.Count > 0
                    || (l.Contains(" starting; ", StringComparison.Ordinal) && l.Contains(folderName, StringComparison.Ordinal))))
                {
                    lines.Add(l);
                }
            }
        }

        return lines;
    }

    /// <summary>
    /// The real console's log begins with its first line and ends with its last, the exit code and
    /// the seconds since the log was opened, at the default level and at <c>warn</c>, where those
    /// two are all a help writes (R-041; CR-031 of the review of 2026-11-16: <c>LogSetup.Apply</c>
    /// and <c>Close</c> ran in no test, only the entry points call them, ADR 0040). The seconds lie
    /// between the time from the first line to the last, the clock having started before the first
    /// line, and the time the test saw the process run, each give or take the rounding to a tenth;
    /// a correct console may write <c>0.0 s</c> on a machine fast enough, so zero is allowed.
    /// </summary>
    /// <param name="level">The value of <c>COPYWCS_LOG</c>, or null for none.</param>
    /// <param name="levelName">The level the first line names.</param>
    /// <returns>Completes when the test has run.</returns>
    [Theory]
    [InlineData(null, "Debug")]
    [InlineData("warn", "Warn")]
    public async Task R041_TheRealConsoleBeginsAndEndsItsLogWithItsFirstAndLastLines(string? level, string levelName)
    {
        (int code, List<string> lines, double ran) = await RunTheConsole(level, "--help");

        Assert.Equal(0, code);
        Assert.True(lines.Count >= 2, "the console's lines:\n" + string.Join("\n", lines));
        Assert.All(lines, l => Assert.Matches(LinePrefix, l));
        string first = LinePrefix.Replace(lines[0], "", 1);
        string last = LinePrefix.Replace(lines[^1], "", 1);
        Assert.Contains(" INFO  ", lines[0], StringComparison.Ordinal);
        Assert.Contains("] " + LogSetup.ProcessLogger + " ", lines[0], StringComparison.Ordinal);
        Assert.StartsWith("copywcs " + VersionInfo.Value + " starting; ", first, StringComparison.Ordinal);
        Assert.Contains("; args=[\"--help\"]; ", first, StringComparison.Ordinal);
        Assert.Contains("; level=" + levelName + "; ", first, StringComparison.Ordinal);
        Assert.Contains("] " + LogSetup.ProcessLogger + " ", lines[^1], StringComparison.Ordinal);
        Assert.Matches(@"^exit 0 after \d+\.\d s$", last);
        double written = double.Parse(last["exit 0 after ".Length..^" s".Length], CultureInfo.InvariantCulture);
        DateTime At(string line) => DateTime.ParseExact(line[..24], "yyyy-MM-dd HH:mm:ss.ffff", CultureInfo.InvariantCulture);
        double between = (At(lines[^1]) - At(lines[0])).TotalSeconds;
        Assert.True(written >= between - 0.05 && written <= ran + 0.05,
            $"the last line says {written} s; {between:F3} s from the first line to the last, {ran:F3} s of the process");
        if (level is null)
        {
            Assert.Contains(lines, l => LinePrefix.Replace(l, "", 1) == "help shown (exit 0)");
        }
        else
        {
            Assert.Equal(2, lines.Count);
        }
    }

    // ---------------------------------------------------------------- R-042: what a copy writes

    /// <summary>The console's run in process: the exit code and stderr.</summary>
    private static (int Code, string Stderr) Cli(params string[] args)
    {
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();
        int code = CopyWcsCli.Run(args, stdout, stderr);
        return (code, stderr.ToString());
    }

    /// <summary>The test pair: a plate-solved <c>source.fit</c> and a processed <c>dest.fit</c>, 100 x 80, with the same 400 bytes of data.</summary>
    private static (string Source, string Dest) Pair(TempWorkspace ws, List<string>? source = null, List<string>? dest = null)
    {
        byte[] data = FitsTestData.DeterministicData(400);
        return (ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(source ?? FitsTestData.PlateSolvedCards(), data)),
                ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(dest ?? FitsTestData.ProcessedCards(), data)));
    }

    /// <summary>The done line of the one run a capture saw.</summary>
    private static string DoneLine(LogCapture capture) =>
        Assert.Single(capture.Messages, m => m.StartsWith("copy done ", StringComparison.Ordinal));

    [Fact]
    public void R042_ACopyLogsTheRequestBothHeadersEveryCardAndTheStages()
    {
        using var ws = new TempWorkspace();
        List<string> destCards = FitsTestData.ProcessedCards();
        destCards[5] = FitsTestData.Card("OBJECT", "'M43'");
        var (src, dst) = Pair(ws, dest: destCards);
        using var capture = LogCapture.Start();

        var (code, stderr) = Cli(src, dst);

        Assert.Equal(0, code);
        Assert.Equal("", stderr);
        IReadOnlyList<string> messages = capture.Messages;
        _output.WriteLine(capture.Text);
        Assert.Equal("copy start source=" + src + " dest=" + dst + " output=in place optical=yes force=no dryRun=no", messages[0]);
        Assert.Contains("read " + src + " (3.2 KiB) bytes=3280 cards=20 blocks=1 dataOffset=2880 data=400 BITPIX=16 NAXIS=2 NAXIS1=100"
                        + " NAXIS2=80 NAXIS3=none EXTEND=none CTYPE1='RA---TAN-SIP' CTYPE2='DEC--TAN-SIP' ROWORDER=none A_ORDER=none PLTSOLVD=T", messages);
        Assert.Contains("read " + dst + " (3.2 KiB) bytes=3280 cards=6 blocks=1 dataOffset=2880 data=400 BITPIX=16 NAXIS=2 NAXIS1=100"
                        + " NAXIS2=80 NAXIS3=none EXTEND=none CTYPE1=none CTYPE2=none ROWORDER=none A_ORDER=none PLTSOLVD=none", messages);
        Assert.Contains("selected 15 keys: 9 WCS, 2 SIP, 4 optical (optical keys asked: yes)", messages);
        Assert.Contains("card CTYPE1: CTYPE1  = 'RA---TAN-SIP' / TAN + SIP | dest: none", messages);
        Assert.Contains("card OBJECT: OBJECT  = 'M42' | dest: OBJECT  = 'M43'", messages);
        // One card line per key selected, in the selection's order, the other 14 new to the destination.
        string[] cardLines = messages.Where(m => m.StartsWith("card ", StringComparison.Ordinal)).ToArray();
        Assert.Equal(PairKeys, cardLines.Select(m => m[5..m.IndexOf(':', StringComparison.Ordinal)]));
        Assert.Equal(14, cardLines.Count(m => m.EndsWith(" | dest: none", StringComparison.Ordinal)));
        Assert.Contains("appended HISTORY WCS copied from source.fit", messages);
        Assert.Contains(messages, m => Regex.IsMatch(m, "^write " + Regex.Escape(dst) + " through " + Regex.Escape(dst)
                                                        + @"\.copywcs-[0-9a-f]{8}\.tmp, the data from byte 2880 of " + Regex.Escape(dst) + "$"));
        Assert.Contains("wrote " + dst + " (3.2 KiB) bytes=3280 cards=21 blocks=1 data=400", messages);
        Assert.Matches("^copy done copied 15 keys into " + Regex.Escape(dst) + @" \(new 14, replaced 1, identical 0, dropped 0\) in \d+ ms"
                       + @" \(source \d+ ms, dest \d+ ms, select \d+ ms, write \d+ ms\)$", DoneLine(capture));
        Assert.Contains(capture.Events, e => e.Logger == "FitsHeader" && e.Message.StartsWith("read " + src, StringComparison.Ordinal));
        Assert.Contains(capture.Events, e => e.Logger == "WcsCopy" && e.Message.StartsWith("card OBJECT:", StringComparison.Ordinal));
        Assert.All(capture.Events, e => Assert.Matches(LinePrefix, e.Line));
    }

    [Fact]
    public void R042_ADryRunLogsTheCardsItWouldCopyAndWritesNoFile()
    {
        using var ws = new TempWorkspace();
        var (src, dst) = Pair(ws);
        using var capture = LogCapture.Start();

        Assert.Equal(0, Cli(src, dst, "--dry-run").Code);

        Assert.Contains("card OBJECT: OBJECT  = 'M42' | dest: same", capture.Messages);
        Assert.DoesNotContain(capture.Messages, m => m.StartsWith("write ", StringComparison.Ordinal) || m.StartsWith("wrote ", StringComparison.Ordinal));
        Assert.Matches(@"^copy done previewed 15 keys \(new 14, replaced 0, identical 1, dropped 0\) in \d+ ms \(source \d+ ms, dest \d+ ms, select \d+ ms\)$",
                       DoneLine(capture));
    }

    [Fact]
    public void R042_ADroppedCardIsLoggedWithTheDestinationsCard_InACopyAndInADryRun()
    {
        using var ws = new TempWorkspace();
        var (src, dst) = Pair(ws, dest: FitsTestData.OldSolveCards());

        using (var preview = LogCapture.Start())
        {
            Assert.Equal(0, Cli(src, dst, "--dry-run").Code);

            string[] dropLines = preview.Messages.Where(m => m.StartsWith("drop ", StringComparison.Ordinal)).ToArray();
            Assert.Equal(FitsTestData.OldSolveKeysToDrop, dropLines.Select(m => m[5..m.IndexOf(':', StringComparison.Ordinal)]));
            Assert.Contains("drop CD1_1: CD1_1   = -0.000264", dropLines);
            Assert.Contains("drop A_3_0: A_3_0   = 5.0e-10", dropLines);
            Assert.Matches(@"^copy done previewed 15 keys \(new 7, replaced 7, identical 1, dropped 6\) in \d+ ms",
                           DoneLine(preview));
        }

        using var capture = LogCapture.Start();
        Assert.Equal(0, Cli(src, dst).Code);
        Assert.Equal(6, capture.Messages.Count(m => m.StartsWith("drop ", StringComparison.Ordinal)));
        Assert.Matches("^copy done copied 15 keys into " + Regex.Escape(dst) + @" \(new 7, replaced 7, identical 1, dropped 6\) in \d+ ms",
                       DoneLine(capture));
    }

    /// <summary>A mirrored destination (R-017): the warning line with both determinants, then the refusal's reason, or the forced copy going on.</summary>
    [Fact]
    public void R042_AMirroredDestinationIsLoggedWithBothDeterminants()
    {
        using var ws = new TempWorkspace();
        var (src, dst) = Pair(ws, dest: FitsTestData.MirroredSolveCards());

        using (var refused = LogCapture.Start())
        {
            Assert.Equal(1, Cli(src, dst).Code);
            Assert.Contains("mirrored plate solve: source det -9.3025E-8, destination det +9.3025E-8; not forced, nothing is written", refused.Messages);
            Assert.Matches(@"^copy done refused: mirrored plate solve \(source det -9\.3025E-8, destination det \+9\.3025E-8\) in \d+ ms",
                           DoneLine(refused));
        }

        using var forced = LogCapture.Start();
        Assert.Equal(0, Cli(src, dst, "--force", "-o", ws.FilePath("out.fit")).Code);
        Assert.Contains("mirrored plate solve: source det -9.3025E-8, destination det +9.3025E-8; forced, the copy goes on", forced.Messages);
    }

    /// <summary>The comparison of R-017 is logged at Debug when it passes or cannot be made, so a copy that should have been refused leaves a trace.</summary>
    [Fact]
    public void R042_TheOrientationsAreLoggedWhenTheyMatchOrCannotBeCompared()
    {
        using var ws = new TempWorkspace();
        var (src, sameWay) = Pair(ws, dest: FitsTestData.OldSolveCards());
        string unsolved = ws.WriteFile("unsolved.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards()));
        using var capture = LogCapture.Start();

        Assert.Equal(0, Cli(src, sameWay, "--dry-run").Code);
        Assert.Equal(0, Cli(src, unsolved, "--dry-run").Code);

        Assert.Contains("same orientation: source det -9.3025E-8, destination det -9.28E-8", capture.Messages);
        Assert.Contains("orientation not compared: source det -9.3025E-8, destination det none", capture.Messages);
    }

    /// <summary>A keyword the destination holds twice: one <c>drop</c> line per card, while the done line counts the key once.</summary>
    [Fact]
    public void R042_AKeywordHeldTwiceIsLoggedCardByCard_AndCountedOnce()
    {
        using var ws = new TempWorkspace();
        List<string> destCards = FitsTestData.ProcessedCards();
        destCards.Add(FitsTestData.Card("CD1_1", "-0.000264"));
        destCards.Add(FitsTestData.Card("CD1_1", "-0.000265"));
        var (src, dst) = Pair(ws, dest: destCards);
        using var capture = LogCapture.Start();

        Assert.Equal(0, Cli(src, dst, "--dry-run").Code);

        Assert.Equal(["drop CD1_1: CD1_1   = -0.000264", "drop CD1_1: CD1_1   = -0.000265"],
                     capture.Messages.Where(m => m.StartsWith("drop ", StringComparison.Ordinal)));
        Assert.Matches(@"^copy done previewed 15 keys \(new 14, replaced 0, identical 1, dropped 1\) in \d+ ms", DoneLine(capture));
    }

    [Fact]
    public void R042_AFileThatCannotBeReadIsAWarningWithTheExceptionAndItsStack()
    {
        using var ws = new TempWorkspace();
        var (_, dst) = Pair(ws);
        string notFits = ws.WriteFile("notes.fit", Encoding.ASCII.GetBytes("not a FITS file, only some text"));
        using var capture = LogCapture.Start();

        var (code, stderr) = Cli(notFits, dst);

        Assert.Equal(1, code);
        Assert.Single(stderr.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n'));
        LogCapture.Captured warn = Assert.Single(capture.Events, e => e.Level == LogLevel.Warn);
        Assert.Equal("WcsCopy", warn.Logger);
        Assert.Equal("cannot read the source " + notFits, warn.Message);
        Assert.IsType<InvalidDataException>(warn.Exception);
        Assert.Contains("System.IO.InvalidDataException: ", warn.Line, StringComparison.Ordinal);
        Assert.Contains("   at CopyWcs.FitsHeader.ReadFrom", warn.Line, StringComparison.Ordinal);
        Assert.DoesNotContain(capture.Events, e => e.Level >= LogLevel.Error);
        Assert.Matches(@"^copy done refused: cannot read the source in \d+ ms \(source \d+ ms\)$", DoneLine(capture));
    }

    [Theory]
    [InlineData("missingdest", @"cannot read the destination in \d+ ms \(source \d+ ms, dest \d+ ms\)")]
    [InlineData("dims", @"dimensions differ \(source 100x80, destination 200x80\) in \d+ ms \(source \d+ ms, dest \d+ ms, select \d+ ms\)")]
    [InlineData("nokey", @"no relevant key in the source in \d+ ms \(source \d+ ms, dest \d+ ms, select \d+ ms\)")]
    [InlineData("samefile", @"the source and the destination are the same file in \d+ ms \(source \d+ ms, dest \d+ ms, select \d+ ms\)")]
    [InlineData("newfileissource", @"the new file is the source in \d+ ms \(source \d+ ms, dest \d+ ms, select \d+ ms\)")]
    [InlineData("newfileisdest", @"the new file is the destination in \d+ ms \(source \d+ ms, dest \d+ ms, select \d+ ms\)")]
    [InlineData("nosizesource", @"no image size in the source in \d+ ms \(source \d+ ms, dest \d+ ms, select \d+ ms\)")]
    [InlineData("nosizedest", @"no image size in the destination in \d+ ms \(source \d+ ms, dest \d+ ms, select \d+ ms\)")]
    public void R042_EveryRefusalSaysWhyInTheDoneLine(string scenario, string reason)
    {
        using var ws = new TempWorkspace();
        var (src, dst) = Pair(ws);
        string[] args = scenario switch
        {
            "missingdest" => [src, ws.FilePath("missing.fit")],
            "dims" => [src, ws.WriteFile("wide.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(naxis1: 200)))],
            "nokey" => [ws.WriteFile("unsolved.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards())), dst, "--no-optical"],
            "samefile" => [src, src, "--dry-run"],
            "newfileissource" => [src, dst, "-o", src],
            "newfileisdest" => [src, dst, "-o", dst],
            "nosizesource" => [ws.WriteFile("nosize.fit", FitsTestData.MinimalFitsFile(WithoutNaxis1(FitsTestData.PlateSolvedCards()))), dst, "--force"],
            "nosizedest" => [src, ws.WriteFile("nosize.fit", FitsTestData.MinimalFitsFile(WithoutNaxis1(FitsTestData.ProcessedCards())))],
            _ => throw new ArgumentException(scenario),
        };
        using var capture = LogCapture.Start();

        Assert.Equal(1, Cli(args).Code);

        Assert.Matches("^copy done refused: " + reason + "$", DoneLine(capture));
        Assert.Contains(capture.Events, e => e.Level == LogLevel.Warn && e.Logger == "WcsCopy");
    }

    /// <summary>The cards without NAXIS1: a header with no image size (R-060).</summary>
    private static List<string> WithoutNaxis1(List<string> cards)
        => cards.Where(c => !c.StartsWith("NAXIS1  ", StringComparison.Ordinal)).ToList();

    /// <summary>A refusal of R-060 is one Warn line with the size as read, and no exception.</summary>
    [Fact]
    public void R060_ANoSizeRefusalIsAWarnLineWithTheSizeAsRead()
    {
        using var ws = new TempWorkspace();
        var (src, _) = Pair(ws);
        string dst = ws.WriteFile("nosize.fit", FitsTestData.MinimalFitsFile(WithoutNaxis1(FitsTestData.ProcessedCards())));
        using var capture = LogCapture.Start();

        Assert.Equal(1, Cli(src, dst).Code);

        LogCapture.Captured warn = Assert.Single(capture.Events, e => e.Level == LogLevel.Warn);
        Assert.Equal("no image size in the destination (NAXIS1 or NAXIS2 missing): -1x80; nothing is written", warn.Message);
        Assert.Null(warn.Exception);
    }

    /// <summary>A refusal of R-019 is one Warn line naming both paths as given, without an exception: nothing failed, the paths name one file.</summary>
    [Fact]
    public void R042_APathThatNamesTheSourceAsTheNewFileIsAWarnLineWithBothPaths()
    {
        using var ws = new TempWorkspace();
        var (src, dst) = Pair(ws);
        using var capture = LogCapture.Start();

        Assert.Equal(1, Cli(src, dst, "-o", src).Code);

        LogCapture.Captured warn = Assert.Single(capture.Events, e => e.Level == LogLevel.Warn);
        Assert.Equal("the new file " + src + " is the source " + src + "; nothing is written", warn.Message);
        Assert.Null(warn.Exception);
        Assert.DoesNotContain(capture.Events, e => e.Message.StartsWith("write ", StringComparison.Ordinal));
    }

    /// <summary>A long string's cards make one card line, joined by " + ", so the log shows the whole value the copy takes (R-042, R-010).</summary>
    [Fact]
    public void R042_ALongStringIsOneCardLineWithItsContinueCards()
    {
        using var ws = new TempWorkspace();
        List<string> sourceCards = FitsTestData.PlateSolvedCards();
        int at = sourceCards.FindIndex(c => c.StartsWith("OBJECT", StringComparison.Ordinal));
        sourceCards[at] = FitsTestData.Card("OBJECT", "'NGC 6960 &'");
        sourceCards.Insert(at + 1, FitsTestData.Continue("'Veil'"));
        var (src, dst) = Pair(ws, source: sourceCards);
        using var capture = LogCapture.Start();

        Assert.Equal(0, Cli(src, dst, "--dry-run").Code);

        Assert.Contains("card OBJECT: OBJECT  = 'NGC 6960 &' + CONTINUE  'Veil' | dest: OBJECT  = 'M42'", capture.Messages);
        Assert.DoesNotContain(capture.Messages, m => m.StartsWith("card CONTINUE", StringComparison.Ordinal));
    }

    /// <summary>The destination's CHECKSUM, which a copy drops, is named with its card at Debug, in a dry run too (R-042, R-018).</summary>
    [Fact]
    public void R042_ADroppedChecksumIsLoggedWithItsCard_InADryRunToo()
    {
        using var ws = new TempWorkspace();
        List<string> destCards = FitsTestData.ProcessedCards();
        destCards.Add(FitsTestData.Card("CHECKSUM", "'6jF39j936jE36j93'", "HDU checksum"));
        var (src, dst) = Pair(ws, dest: destCards);
        using var capture = LogCapture.Start();

        Assert.Equal(0, Cli(src, dst, "--dry-run").Code);

        LogCapture.Captured line = Assert.Single(capture.Events, e => e.Message.StartsWith("drop CHECKSUM:", StringComparison.Ordinal));
        Assert.Equal(LogLevel.Debug, line.Level);
        Assert.Equal("drop CHECKSUM: CHECKSUM= '6jF39j936jE36j93' / HDU checksum", line.Message);
    }

    /// <summary>
    /// A write that fails at the rename (a read-only destination, in place) removes its temporary
    /// file, the one its write line named, and says so at Debug (R-042, R-014; CR-016).
    /// </summary>
    [Fact]
    public void R042_AFailedWriteRemovesItsTemporaryFileAndSaysSo()
    {
        using var ws = new TempWorkspace();
        var (src, dst) = Pair(ws);
        File.SetAttributes(dst, FileAttributes.ReadOnly);
        try
        {
            using var capture = LogCapture.Start();

            Assert.Equal(1, Cli(src, dst).Code);

            string write = Assert.Single(capture.Messages, m => m.StartsWith("write ", StringComparison.Ordinal));
            string temp = Regex.Match(write, " through (.+?), the data from byte ").Groups[1].Value;
            Assert.Matches("^" + Regex.Escape(dst) + @"\.copywcs-[0-9a-f]{8}\.tmp$", temp);
            Assert.Contains("removed " + temp + ", the temporary file of the failed write", capture.Messages);
            Assert.False(File.Exists(temp));
        }
        finally
        {
            File.SetAttributes(dst, FileAttributes.Normal);
        }
    }

    [Fact]
    public void R042_AWriteThatFailsIsAnErrorWithTheException()
    {
        using var ws = new TempWorkspace();
        var (src, dst) = Pair(ws);
        string output = ws.FilePath(Path.Combine("missing", "out.fit"));
        using var capture = LogCapture.Start();

        Assert.Equal(1, Cli(src, dst, "-o", output).Code);

        LogCapture.Captured error = Assert.Single(capture.Events, e => e.Level == LogLevel.Error);
        Assert.Equal("the write of " + output + " failed", error.Message);
        Assert.IsType<DirectoryNotFoundException>(error.Exception);
        Assert.Matches(@"^copy done refused: the write failed in \d+ ms \(source \d+ ms, dest \d+ ms, select \d+ ms, write \d+ ms\)$", DoneLine(capture));
    }

    [Fact]
    public void R042_TheTwoWarningsAreLogged()
    {
        using var ws = new TempWorkspace();
        var (src, _) = Pair(ws);
        string wide = ws.WriteFile("wide.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(naxis1: 200)));
        string unsolved = ws.WriteFile("unsolved.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards()));
        string plain = ws.WriteFile("plain.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards()));

        using (var capture = LogCapture.Start())
        {
            Assert.Equal(0, Cli(src, wide, "--force").Code);
            Assert.Contains("dimensions differ: source 100x80, destination 200x80; forced, the copy goes on", capture.Messages);
        }

        using (var capture = LogCapture.Start())
        {
            Assert.Equal(0, Cli(unsolved, plain).Code);
            Assert.Contains("the source has no CTYPE1, it does not look plate-solved; the copy goes on", capture.Messages);
        }
    }

    /// <summary>A control character in a card (here a NUL in a comment) is written as <c>\x00</c>:
    /// a raw NUL in the file would make grep take the whole log for binary (FlatCheck's review, A4).</summary>
    [Fact]
    public void R042_AControlCharacterInACardIsEscaped_NoNulByteInTheLog()
    {
        using var ws = new TempWorkspace();
        List<string> cards = FitsTestData.PlateSolvedCards();
        int obj = cards.FindIndex(c => c.StartsWith("OBJECT", StringComparison.Ordinal));
        cards[obj] = FitsTestData.Card("OBJECT", "'M42'", "a\0b");
        var (src, dst) = Pair(ws, source: cards);
        using var capture = LogCapture.Start();

        Assert.Equal(0, Cli(src, dst, "--dry-run").Code);

        Assert.DoesNotContain('\0', capture.Text);
        Assert.Contains(@"card OBJECT: OBJECT  = 'M42' / a\x00b | dest: OBJECT  = 'M42'", capture.Messages);
    }

    /// <summary>
    /// A keyword that holds a line feed after a SIP coefficient's digits is no key of the lists, so
    /// no log line names it raw: it split the source's <c>card</c> line and the destination's
    /// <c>drop</c> line in two, the second half without time or level, and the drop line on
    /// screen too (R-042, R-007; CR-021 of the review of 2026-11-16).
    /// </summary>
    [Fact]
    public void R042_AKeywordWithALineFeedAfterItsDigitsSplitsNoLine()
    {
        using var ws = new TempWorkspace();
        List<string> source = FitsTestData.PlateSolvedCards();
        source.Add(FitsTestData.Pad("A_1_2\n  = 1.0e-05"));
        List<string> dest = FitsTestData.ProcessedCards();
        dest.Add(FitsTestData.Pad("B_2_0\n  = 2.0e-05"));
        var (src, dst) = Pair(ws, source, dest);
        using var capture = LogCapture.Start();

        var outcome = WcsCopy.Run(new WcsCopyRequest(src, dst, null, IncludeOptical: true, Force: false, DryRun: false));

        Assert.Equal(WcsCopyKind.Copied, outcome.Kind);
        Assert.Null(outcome.Dropped);
        Assert.DoesNotContain(capture.Messages, m => m.Contains('\n', StringComparison.Ordinal));
    }

    /// <summary>
    /// A path holding a line break, a source, a destination or a new file, is written in every
    /// line with it as <c>\x0A</c> or <c>\x0D\x0A</c>, so no line splits, the Trace lines of the
    /// write included; only the exception's text runs over the lines under its line (R-042;
    /// Cleanup 15 of the review of 2026-11-16, measured on 2026-11-25 with the Release console:
    /// the start line, the request, the refusals, the write's lines and each of its Trace lines
    /// split).
    /// </summary>
    [Fact]
    public void R042_APathHoldingALineBreakSplitsNoLine()
    {
        using var ws = new TempWorkspace();
        var (src, dst) = Pair(ws);
        string output = Path.Combine(ws.Dir, "out\nx.fit");
        using var capture = LogCapture.Start();

        Assert.Equal(1, Cli(src + "\nx", dst, "--dry-run").Code);
        Assert.Equal(1, Cli(src, dst + "\r\nx", "--dry-run").Code);
        Assert.Equal(1, Cli(src, dst, "-o", output).Code);

        Assert.DoesNotContain(capture.Messages, m => m.Contains('\n', StringComparison.Ordinal) || m.Contains('\r', StringComparison.Ordinal));
        string escaped = output.Replace("\n", @"\x0A", StringComparison.Ordinal);
        Assert.Contains("copy start source=" + src + @"\x0Ax dest=" + dst + " output=in place optical=yes force=no dryRun=yes", capture.Messages);
        Assert.Contains("cannot read the source " + src + @"\x0Ax", capture.Messages);
        Assert.Contains("cannot read the destination " + dst + @"\x0D\x0Ax", capture.Messages);
        Assert.Contains(capture.Messages, m => m.StartsWith("write " + escaped + " through ", StringComparison.Ordinal));
        Assert.Contains(capture.Messages, m => m.StartsWith(escaped + " card 1: SIMPLE", StringComparison.Ordinal));
        Assert.Contains("the write of " + escaped + " failed", capture.Messages);
    }

    /// <summary>
    /// A usage error's line and a refused <c>--lang</c> are written as the user was shown them,
    /// save a control character, written <c>\xNN</c>, so an option or a value holding a line
    /// break splits no line (R-042, R-046; Cleanup 15 of the review of 2026-11-16).
    /// </summary>
    [Fact]
    public void R042_AnOptionOrALangValueHoldingALineBreakSplitsNoLine()
    {
        using var capture = LogCapture.Start();

        Assert.Equal(2, Cli("--lang", "en", "a.fit", "b.fit", "--dry\nrun").Code);
        Assert.Equal(1, Cli("--lang", "r\no").Code);

        Assert.Contains(capture.Events, e => e.Logger == "Cli" && e.Message == @"usage error (exit 2): Unknown option: --dry\x0Arun");
        Assert.Contains(capture.Events, e => e.Logger == "Cli" && e.Message == @"refused (exit 1): --lang expects en or ro, got 'r\x0Ao'");
    }

    /// <summary>
    /// A header read from a stream that cannot seek (a named pipe) has no length to tell: the
    /// read line says so instead of throwing, and the run goes on as it did before the log
    /// (R-041, R-042; the review of 2026-10-30 found <c>FileStream.Length</c> ending such a run
    /// with an unhandled exception). Windows only: the test returns elsewhere.
    /// </summary>
    [Fact]
    public async Task R042_AHeaderReadFromAPipeIsLoggedWithoutItsSize()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var ws = new TempWorkspace();
        var (_, dst) = Pair(ws);
        string name = "copywcs-tests-" + Guid.NewGuid().ToString("N");
        byte[] header = FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards());
        var done = new TaskCompletionSource();
        // A run that never opens the source must fail the test, not hang the gate: the wait for
        // the client gives up after 30 s.
        using var connect = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var server = new NamedPipeServerStream(name, PipeDirection.Out, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        Task serve = Task.Run(async () =>
        {
            await server.WaitForConnectionAsync(connect.Token);
            await server.WriteAsync(header);
            await done.Task;
        });
        string pipe = @"\\.\pipe\" + name;
        using var capture = LogCapture.Start();

        int code;
        try
        {
            // The run is bounded too: one that read past the header would wait on the pipe for
            // ever; after 30 s the test fails here, and disposing the server ends that read.
            code = (await Task.Run(() => Cli(pipe, dst, "--dry-run")).WaitAsync(TimeSpan.FromSeconds(30))).Code;
        }
        finally
        {
            done.SetResult();
            await serve;
        }

        Assert.Equal(0, code);
        Assert.Contains(capture.Messages, m => m.StartsWith(
            "read " + pipe + " (size unknown) bytes=none cards=20 blocks=1 dataOffset=2880 data=none BITPIX=16 ", StringComparison.Ordinal));
    }

    /// <summary>
    /// A stream that says it can seek and then throws when asked its length (a share that drops
    /// after the header was read, a query the system denies or aborts) gives the read line no
    /// length, whatever it throws: a value the log reads never stops a run (R-041; the third
    /// review of 2026-10-30 found only an <see cref="IOException"/> caught, and nothing making the
    /// query throw). The pipe test above pins the line a missing length gives.
    /// </summary>
    [Theory]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    [InlineData(typeof(NotSupportedException))]
    [InlineData(typeof(OperationCanceledException))]
    public void R042_ALengthThatCannotBeReadIsNone_WhateverTheQueryThrows(Type thrown)
    {
        using var stream = new LengthThrowingStream((Exception)Activator.CreateInstance(thrown)!);

        Assert.Null(FitsHeader.LengthOf(stream));
    }

    /// <summary>A stream that can seek gives its length to the read line.</summary>
    [Fact]
    public void R042_ASeekableStreamGivesItsLength()
    {
        using var stream = new MemoryStream(new byte[2880]);

        Assert.Equal(2880, FitsHeader.LengthOf(stream));
    }

    /// <summary>
    /// A card is written as the file holds it: a HISTORY card built from a source named with a
    /// letter outside ASCII is logged with the base letter the card gets for it (R-011, ADR
    /// 0010), not with the letter (the review of 2026-10-30 first pinned the <c>?</c> of the
    /// ASCII writer here).
    /// </summary>
    [Fact]
    public void R042_ACardIsLoggedAsTheFileHoldsIt_TheHistoryCardWithTheBaseLetter()
    {
        using var ws = new TempWorkspace();
        byte[] data = FitsTestData.DeterministicData(400);
        // A-ring, one letter outside ASCII, by its code point so this file stays ASCII.
        string src = ws.WriteFile("Nebula-" + (char)0xC5 + ".fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards(), data));
        string dst = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(), data));
        using (var capture = LogCapture.Start())
        {
            Assert.Equal(0, Cli(src, dst).Code);
            Assert.Contains("appended HISTORY WCS copied from Nebula-A.fit", capture.Messages);
        }

        // The file's own bytes, as Latin-1 keeps each one: the whole 80-byte card, so nothing may
        // follow the name.
        Assert.Contains("HISTORY WCS copied from Nebula-A.fit".PadRight(80), Encoding.Latin1.GetString(File.ReadAllBytes(dst)), StringComparison.Ordinal);
    }

    /// <summary>
    /// A byte above 0x7F in a card, which the header keeps as it is (R-010), is logged as its
    /// hex code like a control character, so the log stays ASCII and says which byte the file
    /// holds (ADR 0010).
    /// </summary>
    [Fact]
    public void R042_AByteAboveAsciiInACardIsLoggedAsItsHexCode()
    {
        using var ws = new TempWorkspace();
        List<string> cards = FitsTestData.PlateSolvedCards();
        int obj = cards.FindIndex(c => c.StartsWith("OBJECT", StringComparison.Ordinal));
        cards[obj] = FitsTestData.Card("OBJECT", "'M42'", "Orion #");
        byte[] source = FitsTestData.MinimalFitsFile(cards, FitsTestData.DeterministicData(400));
        // The marker's byte becomes 0xC5 (A-ring in Latin-1), put into the file's bytes so this file stays ASCII.
        source[Encoding.Latin1.GetString(source).IndexOf("Orion #", StringComparison.Ordinal) + "Orion ".Length] = 0xC5;
        string src = ws.WriteFile("source.fit", source);
        string dst = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(), FitsTestData.DeterministicData(400)));
        using var capture = LogCapture.Start();

        Assert.Equal(0, Cli(src, dst, "--dry-run").Code);

        Assert.Contains(@"card OBJECT: OBJECT  = 'M42' / Orion \xC5 | dest: OBJECT  = 'M42'", capture.Messages);
        Assert.DoesNotContain(capture.Text, c => c > 0x7F);
    }

    /// <summary>
    /// A backslash in a card is written <c>\x5C</c>, so every <c>\xNN</c> of a card line stands for
    /// one byte: a card holding the text <c>\x00</c> does not read as a NUL, and the Trace lines
    /// give a header back exactly (R-042; Cleanup 16 of the review of 2026-11-16; none of the
    /// owner's 4,874 FITS headers held a backslash on 2026-11-25).
    /// </summary>
    [Fact]
    public void R042_ABackslashInACardIsLoggedAsItsHexCode()
    {
        using var ws = new TempWorkspace();
        List<string> cards = FitsTestData.PlateSolvedCards();
        int obj = cards.FindIndex(c => c.StartsWith("OBJECT", StringComparison.Ordinal));
        cards[obj] = FitsTestData.Card("OBJECT", "'M42'", @"a\x00b");
        var (src, dst) = Pair(ws, source: cards);
        using var capture = LogCapture.Start();

        Assert.Equal(0, Cli(src, dst, "--dry-run").Code);

        Assert.Contains(@"card OBJECT: OBJECT  = 'M42' / a\x5Cx00b | dest: OBJECT  = 'M42'", capture.Messages);
    }

    /// <summary>
    /// A read line writes a key's value as the reader takes it, after the card's first <c>=</c>
    /// wherever it stands: <c>NAXIS1  =100</c> and <c>NAXIS1    = 100</c>, which the reader reads
    /// as 100, were logged <c>NAXIS1==100</c> and <c>NAXIS1== 100</c> (R-042; Cleanup 17 of the
    /// review of 2026-11-16; none of the owner's 4,874 FITS headers held such a card on
    /// 2026-11-25).
    /// </summary>
    /// <param name="card">The NAXIS1 card the source holds.</param>
    [Theory]
    [InlineData("NAXIS1  =100")]
    [InlineData("NAXIS1    = 100")]
    [InlineData("NAXIS1  =100 / the width")]
    public void R042_AReadLineWritesAKeysValueAsTheReaderTakesIt(string card)
    {
        var (header, line) = ReadWithNaxis1(card);

        Assert.Equal(100, header.GetInt("NAXIS1"));
        Assert.Contains(" NAXIS1=100 NAXIS2=", line, StringComparison.Ordinal);
    }

    /// <summary>
    /// A card with no <c>=</c>, which the reader takes for one with no value, is written in a read
    /// line with its text from column 9, as before 2026-11-25, so the log shows what the card holds
    /// (R-042; the owner's answer of 2026-11-25 on Cleanup 17 of the review of 2026-11-16).
    /// </summary>
    [Fact]
    public void R042_AReadLineWritesACardWithNoEqualsSignAsItsTextFromColumn9()
    {
        var (header, line) = ReadWithNaxis1("NAXIS1    100");

        Assert.Equal(-1, header.GetInt("NAXIS1"));
        Assert.Contains(" NAXIS1=100 NAXIS2=", line, StringComparison.Ordinal);
    }

    /// <summary>Reads a source whose NAXIS1 card is the one given, its read line captured.</summary>
    /// <param name="card">The NAXIS1 card's text, which the helper pads to 80 characters.</param>
    /// <returns>The header read and its read line.</returns>
    private static (FitsHeader Header, string Line) ReadWithNaxis1(string card)
    {
        using var ws = new TempWorkspace();
        List<string> cards = FitsTestData.PlateSolvedCards();
        int naxis1 = cards.FindIndex(c => c.StartsWith("NAXIS1 ", StringComparison.Ordinal));
        cards[naxis1] = FitsTestData.Pad(card);
        string path = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(cards, FitsTestData.DeterministicData(400)));
        using var capture = LogCapture.Start();

        FitsHeader header = FitsHeader.ReadPrimary(path);

        return (header, Assert.Single(capture.Messages, m => m.StartsWith("read ", StringComparison.Ordinal)));
    }

    [Fact]
    public void R042_ARunThatEndsWithoutAnOutcomeSaysSoWithItsStages()
    {
        Logger log = LogManager.GetLogger("RunClockTest");
        using var capture = LogCapture.Start();

        using (RunClock clock = RunClock.Start(log, "copy", "source=a.fit dest=b.fit"))
        {
            clock.Lap("source");
        }

        Assert.Equal("copy start source=a.fit dest=b.fit", capture.Messages[0]);
        Assert.Matches(@"^copy ended without an outcome after \d+ ms \(source \d+ ms\)$", capture.Messages[1]);
    }

    /// <summary>A run that ends without an outcome broke off, so its last line is a warning, shown at <c>warn</c> too (R-042, ADR 0035; CR-024 of the review of 2026-11-16).</summary>
    [Fact]
    public void R042_ARunThatEndsWithoutAnOutcomeIsAWarning()
    {
        Logger log = LogManager.GetLogger("RunClockTest");
        using var capture = LogCapture.Start();

        using (RunClock clock = RunClock.Start(log, "copy", "source=a.fit dest=b.fit"))
        {
            clock.Lap("source");
        }

        Assert.Equal([LogLevel.Info, LogLevel.Warn], capture.Events.Select(e => e.Level));
        Assert.StartsWith("copy ended without an outcome after ", capture.Events[1].Message, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- R-043: the console's own lines

    [Fact]
    public void R043_TheConsoleLogsAUsageErrorHelpAndARefusedLang()
    {
        using (var capture = LogCapture.Start())
        {
            Assert.Equal(2, Cli("--lang", "en", "one.fit").Code);
            Assert.Contains(capture.Events, e => e.Logger == "Cli" && e.Level == LogLevel.Warn
                && e.Message == "usage error (exit 2): Exactly two files are needed: the source and the destination.");
        }

        using (var capture = LogCapture.Start())
        {
            Assert.Equal(0, Cli("--help").Code);
            Assert.Contains(capture.Events, e => e.Logger == "Cli" && e.Message == "help shown (exit 0)");
        }

        using (var capture = LogCapture.Start())
        {
            Assert.Equal(1, Cli("--lang", "xx").Code);
            Assert.Contains(capture.Events, e => e.Logger == "Cli" && e.Level == LogLevel.Warn
                && e.Message == "refused (exit 1): --lang expects en or ro, got 'xx'");
        }
    }

    // ---------------------------------------------------------------- R-044: the level

    [Fact]
    public void R044_TraceHoldsEveryCardOfEveryHeaderReadAndWritten()
    {
        using var ws = new TempWorkspace();
        var (src, dst) = Pair(ws);
        string output = ws.FilePath("out.fit");
        using var capture = LogCapture.Start();

        Assert.Equal(0, Cli(src, dst, "-o", output).Code);

        var trace = capture.Events.Where(e => e.Level == LogLevel.Trace).Select(e => e.Message).ToList();
        Assert.Contains(src + " card 1: SIMPLE  = T", trace);
        Assert.Contains(dst + " card 1: SIMPLE  = T", trace);
        Assert.Contains(output + " card 1: SIMPLE  = T", trace);
        Assert.Equal(20, trace.Count(m => m.StartsWith(src + " card ", StringComparison.Ordinal)));
        Assert.Equal(21, trace.Count(m => m.StartsWith(output + " card ", StringComparison.Ordinal)));
        Assert.DoesNotContain(capture.Events, e => e.Level != LogLevel.Trace && e.Message.Contains(" card 1: ", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(null, "Debug")]
    [InlineData("", "Debug")]
    [InlineData("nonsense", "Debug")]
    [InlineData("OFF", "Off")]
    [InlineData(" fatal ", "Fatal")]
    [InlineData("Error", "Error")]
    [InlineData("warn", "Warn")]
    [InlineData("info", "Info")]
    [InlineData("debug", "Debug")]
    [InlineData("TRACE", "Trace")]
    public void R044_TheLevelComesFromTheEnvironmentVariable(string? value, string level)
    {
        Assert.Equal(LogLevel.FromString(level), LogSetup.LevelFrom(value));
    }

    /// <summary>The variable is the one the README tells the user to set: a typo in the constant
    /// would leave every other test green and <c>set COPYWCS_LOG=trace</c> doing nothing (the
    /// review of 2026-10-30).</summary>
    [Fact]
    public void R044_TheVariableIsCOPYWCS_LOG()
    {
        Assert.Equal("COPYWCS_LOG", LogSetup.LevelVariable);
    }

    [Fact]
    public void R044_OffCreatesNeitherTheFolderNorAFile()
    {
        using var ws = new TempWorkspace();

        LogPlace off = LogSetup.Plan("copywcs", ws.FilePath("copywcs.exe"), ws.Dir, ws.FilePath("fallback"), "off");

        Assert.Null(off.Folder);
        Assert.Empty(Directory.GetFileSystemEntries(ws.Dir));
        Assert.Empty(LogSetup.Build("copywcs", ws.FilePath("log"), LogLevel.Off).AllTargets);
        Assert.Empty(LogSetup.Build("copywcs", null, LogLevel.Debug).AllTargets);

        LogPlace trace = LogSetup.Plan("copywcs", ws.FilePath("copywcs.exe"), ws.Dir, ws.FilePath("fallback"), "trace");
        Assert.Equal(LogLevel.Trace, trace.Level);
        Assert.Equal(ws.FilePath("log"), trace.Folder);
    }

    // ---------------------------------------------------------------- R-045: two writers

    /// <summary>
    /// Two processes of one executable write into the same file at full speed, and every line of
    /// both arrives whole, once, past the 1 MiB roll too (R-040, R-045), through the build of
    /// <c>NLog.Targets.AtomicFile</c> the console ships, its <c>net10.0</c> one; the window's
    /// build has its own test in CopyWcs.Wpf.Tests. NLog's plain target failed this in FlatCheck:
    /// closed between lines it lost about 1 % of them, kept open one writer lost all of its
    /// (FlatCheck's ADR 0070).
    /// </summary>
    [Fact]
    public void R045_TwoProcessesWritingAtFullSpeedKeepEveryLine()
    {
        Assert.Null(typeof(AtomicFileTarget).Assembly.GetCustomAttribute<TargetPlatformAttribute>());
        using var ws = new TempWorkspace();
        string folder = ws.FilePath("log");
        const int Lines = 4000;   // about 1.6 MiB together: the writers cross the roll

        TwoWriters result = WriteTwoAtFullSpeed(folder, "copywcs", Lines);

        foreach (string f in result.Files)
        {
            _output.WriteLine($"{Path.GetFileName(f)} {new FileInfo(f).Length} bytes");
        }

        _output.WriteLine($"whole lines: {result.FromA.Count} from A, {result.FromB.Count} from B; broken: {result.Broken}");
        AssertEveryLineKept(folder, result, Lines);
    }

    // ---------------------------------------------------------------- R-046: the language

    /// <summary>The arguments of one console scenario, every file written into <paramref name="ws"/>.</summary>
    private static string[] Scenario(TempWorkspace ws, string scenario)
    {
        byte[] data = FitsTestData.DeterministicData(400);
        string solved = ws.WriteFile("source.fit", FitsTestData.MinimalFitsFile(FitsTestData.PlateSolvedCards(), data));
        string processed = ws.WriteFile("dest.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(), data));
        string wide = ws.WriteFile("wide.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(naxis1: 200), data));
        string unsolved = ws.WriteFile("unsolved.fit", FitsTestData.MinimalFitsFile(FitsTestData.ProcessedCards(), data));
        string notFits = ws.WriteFile("notes.fit", Encoding.ASCII.GetBytes("not a FITS file, only some text"));
        string oldSolve = ws.WriteFile("oldsolve.fit", FitsTestData.MinimalFitsFile(FitsTestData.OldSolveCards(), data));
        string mirrored = ws.WriteFile("mirrored.fit", FitsTestData.MinimalFitsFile(FitsTestData.MirroredSolveCards(), data));
        return scenario switch
        {
            "dropping" => [solved, oldSolve],
            "mirrored" => [solved, mirrored],
            "mirroredforced" => [solved, mirrored, "--force"],
            "copy" => [solved, processed],
            "preview" => [solved, processed, "--dry-run"],
            "newfile" => [solved, processed, "-o", ws.FilePath("out.fit")],
            "forced" => [solved, wide, "--force"],
            "nosolve" => [unsolved, processed],
            "dims" => [solved, wide],
            "nokey" => [unsolved, processed, "--no-optical"],
            "unreadable" => [notFits, processed],
            "writeerror" => [solved, processed, "-o", ws.FilePath(Path.Combine("missing", "out.fit"))],
            "samefile" => [solved, solved],
            _ => throw new ArgumentException(scenario),
        };
    }

    /// <summary>
    /// The same run in English and in Romanian writes the same messages, the times aside: the
    /// log's words never go through the translation (R-046). The exception of a file that cannot
    /// be read keeps its message as the user saw it, but under the line, not in the message. The
    /// destination's old plate solve dropped (R-016) and a mirrored one, refused and forced (R-017),
    /// are among the runs (CR-031 of the review of 2026-11-16: none of their lines was).
    /// </summary>
    [Theory]
    [InlineData("dropping")]
    [InlineData("mirrored")]
    [InlineData("mirroredforced")]
    [InlineData("copy")]
    [InlineData("preview")]
    [InlineData("newfile")]
    [InlineData("forced")]
    [InlineData("nosolve")]
    [InlineData("dims")]
    [InlineData("nokey")]
    [InlineData("unreadable")]
    [InlineData("writeerror")]
    [InlineData("samefile")]
    public void R046_TheLogIsTheSameInBothLanguages(string scenario)
    {
        IReadOnlyList<string> Run(string lang)
        {
            using var ws = new TempWorkspace();
            string[] args = Scenario(ws, scenario);
            using var capture = LogCapture.Start();
            CopyWcsCli.Run([.. args, "--lang", lang], new StringWriter(), new StringWriter());
            // The times and the random part of a write's temporary file (R-012) differ from run to run.
            return capture.Messages.Select(m => Regex.Replace(Regex.Replace(m.Replace(ws.Dir, "<ws>", StringComparison.Ordinal), @"\d+ ms\b", "# ms"),
                                                              @"\.copywcs-[0-9a-f]{8}\.tmp", ".copywcs-#.tmp")).ToArray();
        }

        IReadOnlyList<string> en = Run("en");
        IReadOnlyList<string> ro = Run("ro");

        Assert.NotEmpty(en);
        Assert.Equal(en, ro);
    }

    // ---------------------------------------------------------------- invariants of the repository

    /// <summary>The C# sources under the given folders of the repository, without bin/ and obj/
    /// (filtered on the relative path, the walk LicenseHeaderTests does).</summary>
    private static IEnumerable<string> CsSources(params string[] folders)
    {
        string root = TestData.FindRepoRoot();
        foreach (string folder in folders)
        {
            foreach (string f in Directory.EnumerateFiles(Path.Combine(root, folder), "*.cs", SearchOption.AllDirectories))
            {
                string rel = Rel(f);
                if (!rel.Contains("/bin/", StringComparison.Ordinal) && !rel.Contains("/obj/", StringComparison.Ordinal))
                {
                    yield return f;
                }
            }
        }
    }

    /// <summary>A file's path as the assertions name it: relative to the repository, with forward slashes.</summary>
    private static string Rel(string f) => Path.GetRelativePath(TestData.FindRepoRoot(), f).Replace('\\', '/');

    /// <summary>
    /// Only the two entry points configure the log for a user's run, and nothing but LogSetup (for
    /// them) and LogCapture (for the tests) names a member of NLog's log manager other than
    /// GetLogger, LogCapture its configuration alone; so a library use logs into nothing and every
    /// test into the capture (ADR 0009; Cleanup 20 of the review of 2026-11-16: the check saw a
    /// configuration set and Setup only, not a Shutdown, a Flush or a ThrowExceptions elsewhere).
    /// It reads the class's name and the member after it, so another way into NLog's state, its
    /// internal logger or an alias of the class, would pass unseen; none is used.
    /// </summary>
    [Fact]
    public void OnlyTheTwoEntryPointsConfigureTheLog()
    {
        var callers = CsSources("src", "tests")
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"LogSetup\.(Apply|Close)\("))
            .Select(Rel).OrderBy(f => f, StringComparer.Ordinal).ToArray();
        var touchers = CsSources("src", "tests")
            .Where(f => ManagerMembers(File.ReadAllText(f)).Any(m => m != "GetLogger"))
            .Select(Rel).OrderBy(f => f, StringComparer.Ordinal).ToArray();
        string capture = Path.Combine(TestData.FindRepoRoot(), "tests", "CopyWcs.Tests", "LogCapture.cs");

        Assert.Equal(["src/CopyWcs.Cli/Program.cs", "src/CopyWcs.Wpf/App.xaml.cs"], callers);
        Assert.Equal(["src/CopyWcs.Core/Logging/LogSetup.cs", "tests/CopyWcs.Tests/LogCapture.cs"], touchers);
        Assert.Equal(["Configuration"], ManagerMembers(File.ReadAllText(capture)).Where(m => m != "GetLogger").Distinct());
    }

    /// <summary>The members of NLog's log manager a C# source names, comments included, in order.</summary>
    /// <param name="text">The source.</param>
    /// <returns>Each name after <c>LogManager.</c>: <c>GetLogger</c>, <c>Configuration</c>, ...</returns>
    private static IEnumerable<string> ManagerMembers(string text)
        => Regex.Matches(text, @"\bLogManager\.(\w+)").Select(m => m.Groups[1].Value);

    /// <summary>
    /// A call whose text becomes a log line: a logger's, the run clock's start, its laps and its
    /// done line, which <c>RunClock</c> writes for its caller, and <c>LogSetup.Fatal</c>'s.
    /// </summary>
    private static readonly Regex LogCall = new(@"\b\w*[Ll]og\.(Trace|Debug|Info|Warn|Error|Fatal)\(|\bRunClock\.Start\(|\.(Lap|Done)\(|\bLogSetup\.Fatal\(");

    /// <summary>
    /// The lines, counted from 1, where a call of <see cref="LogCall"/> composes its text through the
    /// T(english, romanian) pair, however many lines the call spans (up to its <c>);</c>).
    /// </summary>
    /// <param name="text">A C# source.</param>
    /// <returns>The line of each such call.</returns>
    private static IEnumerable<int> TranslatedLogCalls(string text)
    {
        var callEnd = new Regex(@"\)\s*;");
        foreach (Match m in LogCall.Matches(text))
        {
            Match end = callEnd.Match(text, m.Index);
            string whole = end.Success ? text.Substring(m.Index, end.Index + end.Length - m.Index) : text[m.Index..];
            if (Regex.IsMatch(whole, @"\bT\("))
            {
                yield return text.Take(m.Index).Count(c => c == '\n') + 1;
            }
        }
    }

    /// <summary>
    /// The log's own words are English whatever the language (R-046): no log call composes its
    /// message through the T(english, romanian) pair, however many lines the call spans, and no
    /// text handed to the run clock does either (CR-031 of the review of 2026-11-16: the check saw
    /// the loggers' calls alone). The check is first shown to see each kind. And every logger is
    /// declared the one way, a <c>Logger</c> field or property named <c>Log</c> taken from
    /// <c>LogManager.GetLogger</c> with <c>using NLog</c> (LogSetup's and App's fetched on use, on
    /// purpose), and <c>GetCurrentClassLogger</c> is refused, so the first check sees the calls of
    /// every logger made either way (the reviews of the branch, 2026-11-23 and 2026-11-24: any name,
    /// and the other way, were taken).
    /// </summary>
    [Fact]
    public void NoLogLineGoesThroughTheTranslation()
    {
        Assert.Equal([1], TranslatedLogCalls("Log.Info(T(\"a\", \"b\"));"));
        Assert.Equal([2], TranslatedLogCalls("int x = 1;\nLog.Warn(\"x \"\n    + T(\"a\", \"b\"));"));
        Assert.Equal([1], TranslatedLogCalls("using RunClock c = RunClock.Start(Log, T(\"a\", \"b\"), \"\");"));
        Assert.Equal([1], TranslatedLogCalls("clock.Lap(T(\"a\", \"b\"));"));
        Assert.Equal([1], TranslatedLogCalls("clock.Done(T(\"a\", \"b\"));"));
        Assert.Equal([1], TranslatedLogCalls("LogSetup.Fatal(e, T(\"a\", \"b\"));"));
        Assert.Empty(TranslatedLogCalls("clock.Done(\"refused\");\nreturn Refused(T(\"a\", \"b\"));"));

        var declaration = new Regex(@"static readonly Logger Log = LogManager\.GetLogger\(|static Logger Log => LogManager\.GetLogger\(");
        var offenders = new List<string>();
        var declarations = new List<string>();
        foreach (string f in CsSources("src"))
        {
            string text = File.ReadAllText(f);
            offenders.AddRange(TranslatedLogCalls(text).Select(line => Rel(f) + ":" + line));

            string[] lines = File.ReadAllLines(f);
            for (int i = 0; i < lines.Length; i++)
            {
                bool inline = (lines[i].Contains("GetLogger(", StringComparison.Ordinal) && !declaration.IsMatch(lines[i]))
                              || lines[i].Contains("GetCurrentClassLogger(", StringComparison.Ordinal);
                bool qualified = lines[i].Contains("NLog.Logger", StringComparison.Ordinal) || lines[i].Contains("NLog.LogManager", StringComparison.Ordinal);
                if (inline || qualified)
                {
                    declarations.Add(Rel(f) + ":" + (i + 1));
                }
            }
        }

        Assert.Empty(offenders);
        Assert.Empty(declarations);
    }

    /// <summary>A stream that says it can seek, and throws the given exception when asked its length.</summary>
    private sealed class LengthThrowingStream : Stream
    {
        private readonly Exception _thrown;

        public LengthThrowingStream(Exception thrown)
        {
            _thrown = thrown;
        }

        public override bool CanRead => true;
        public override bool CanSeek => true;
        public override bool CanWrite => false;
        public override long Length => throw _thrown;

        public override long Position
        {
            get => 0;
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count) => 0;
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
