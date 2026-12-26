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

using System.Text;
using System.Text.RegularExpressions;
using NLog;
using NLog.Config;
using NLog.Targets;
using PhotoRenamer.Core;
using Xunit.Abstractions;
using static PhotoRenamer.Tests.LogFiles;

namespace PhotoRenamer.Tests;

/// <summary>
/// The diagnostic log's files and frame (R-015, R-016, ADR 0003), after the CopyWcs project's
/// LoggingTests: where the files go and how they roll, the level, two writers at once, the first
/// and the last line of a process. The file tests run the program's configuration
/// (<see cref="LogSetup.Build"/>) in a private <see cref="LogFactory"/>, so they touch neither the
/// test assembly's log (<see cref="LogCapture"/>) nor the tests beside them.
/// </summary>
public class LoggingTests
{
    private const string Exe = "PhotoRenamer";

    private readonly ITestOutputHelper _output;

    /// <summary>The runner's output, for the measured file lists.</summary>
    public LoggingTests(ITestOutputHelper output) => _output = output;

    /// <summary>Writes <paramref name="bytes"/> of lines through the program's configuration and closes it.</summary>
    private static void WriteThrough(string folder, long bytes, string tag)
    {
        using LogFactory factory = Factory(LogSetup.Build(Exe, folder, LogLevel.Debug));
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

    // ---------------------------------------------------------------- R-015: the files

    [Fact]
    public void R015_TheLogIsPlainUtf8WithoutBomInAFolderLogBesideTheProgram()
    {
        using var ws = new TempWorkspace();
        string fallback = ws.FilePath("fallback");

        string folder = LogSetup.ResolveFolder(ws.Dir, fallback, Exe, out bool fellBack);

        Assert.False(fellBack);
        Assert.Equal(Path.Combine(ws.Dir, "log"), folder);
        Assert.Empty(Directory.GetFileSystemEntries(folder));   // the probe is gone
        Assert.False(Directory.Exists(fallback));

        using (LogFactory factory = Factory(LogSetup.Build(Exe, folder, LogLevel.Debug)))
        {
            factory.GetLogger("Test").Info("Panorama \u0103.jpg");
            factory.Shutdown();
        }

        string file = Path.Combine(folder, "PhotoRenamer.log");
        Assert.Equal([file], Directory.GetFiles(folder));
        byte[] bytes = File.ReadAllBytes(file);
        Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "no BOM");
        string line = Encoding.UTF8.GetString(bytes).TrimEnd('\r', '\n');
        Assert.Matches(LinePrefix, line);
        Assert.EndsWith(" INFO  [" + Environment.ProcessId + ":" + Environment.CurrentManagedThreadId + "] Test Panorama \u0103.jpg", line, StringComparison.Ordinal);
    }

    [Fact]
    public void R015_WhenTheFolderBesideCannotBeWrittenTheLogGoesToLocalAppData()
    {
        using var ws = new TempWorkspace();
        // A FILE named log where the folder should be: the folder cannot be created.
        ws.WriteFile("log", [1]);
        string localAppData = ws.FilePath("LocalAppData");

        string folder = LogSetup.ResolveFolder(ws.Dir, localAppData, Exe, out bool fellBack);

        Assert.True(fellBack);
        Assert.Equal(Path.Combine(localAppData, "PhotoRenamer", "log"), folder);
        Assert.True(Directory.Exists(folder));
        Assert.Contains("(fallback", LogSetup.StartupLine(Exe, [], folder, true, LogLevel.Debug), StringComparison.Ordinal);
    }

    /// <summary>The folder probe also opens the file NLog will append to: a read-only newest file
    /// would pass a probe of the folder alone and lose every line.</summary>
    [Fact]
    public void R015_AReadOnlyNewestLogFileSendsTheLogToLocalAppData()
    {
        using var ws = new TempWorkspace();
        string beside = ws.FilePath("exe");
        string folder = Path.Combine(beside, "log");
        Directory.CreateDirectory(folder);
        string newest = Path.Combine(folder, "PhotoRenamer_03.log");
        File.WriteAllText(Path.Combine(folder, "PhotoRenamer.log"), "old\n");
        File.WriteAllText(newest, "newest\n");
        File.SetAttributes(newest, FileAttributes.ReadOnly);
        try
        {
            string chosen = LogSetup.ResolveFolder(beside, ws.FilePath("fallback"), Exe, out bool fellBack);

            Assert.True(fellBack);
            Assert.Equal(Path.Combine(ws.FilePath("fallback"), "PhotoRenamer", "log"), chosen);
        }
        finally
        {
            File.SetAttributes(newest, FileAttributes.Normal);
        }
    }

    /// <summary>A file another window holds open passes the probe: the second logs beside the first.</summary>
    [Fact]
    public void R015_ALogFileAnotherWindowHoldsOpenStillPassesTheProbe()
    {
        using var ws = new TempWorkspace();
        string beside = ws.FilePath("exe");
        string folder = Path.Combine(beside, "log");
        using LogFactory other = Factory(LogSetup.Build(Exe, folder, LogLevel.Debug));
        other.GetLogger("Other").Info("held open");

        string chosen = LogSetup.ResolveFolder(beside, ws.FilePath("fallback"), Exe, out bool fellBack);

        Assert.False(fellBack);
        Assert.Equal(folder, chosen);
        other.Shutdown();
    }

    /// <summary>The example of R-015, then the next start going on in the newest file.</summary>
    [Fact]
    public void R015_TheLogRollsAt1MiBAndKeepsAtMost5Files()
    {
        using var ws = new TempWorkspace();
        string folder = ws.FilePath("log");

        WriteThrough(folder, 8 * 1024 * 1024, "first");

        string[] files = FilesOf(folder, Exe);
        foreach (string f in files)
        {
            _output.WriteLine($"{Path.GetFileName(f)} {new FileInfo(f).Length} bytes");
        }

        Assert.Equal(Directory.GetFiles(folder).Length, files.Length);   // nothing else is left
        Assert.Equal(["PhotoRenamer_03.log", "PhotoRenamer_04.log", "PhotoRenamer_05.log", "PhotoRenamer_06.log", "PhotoRenamer_07.log"],
                     files.Select(Path.GetFileName));
        Assert.All(files, f => Assert.InRange(new FileInfo(f).Length, 1, 1024 * 1024 + 4200));
        Assert.EndsWith("first last", File.ReadAllLines(files[^1])[^1], StringComparison.Ordinal);

        long newestBefore = new FileInfo(files[^1]).Length;
        WriteThrough(folder, 1000, "next");
        string[] after = FilesOf(folder, Exe);
        Assert.Equal(files, after);
        Assert.True(new FileInfo(after[^1]).Length > newestBefore, "the newest file did not grow");
        Assert.EndsWith("next last", File.ReadAllLines(after[^1])[^1], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("C:/Tools/PhotoRenamer.exe", "PhotoRenamer")]
    [InlineData("C:/Tools/PhotoRenamer-0.1.exe", "PhotoRenamer-0.1")]
    [InlineData("C:/Program Files/dotnet/dotnet.exe", "PhotoRenamer")]
    [InlineData(null, "PhotoRenamer")]
    public void R015_TheFilesBeginWithTheProgramsName(string? processPath, string expected)
    {
        Assert.Equal(expected, LogSetup.ExecutableName(processPath, Exe));
    }

    // ---------------------------------------------------------------- R-015: the level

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
    public void R015_TheLevelComesFromTheEnvironmentVariable(string? value, string level)
    {
        Assert.Equal("PHOTORENAMER_LOG", LogSetup.LevelVariable);
        Assert.Equal(LogLevel.FromString(level), LogSetup.LevelFrom(value));
    }

    [Fact]
    public void R015_OffMakesNeitherFolderNorFile()
    {
        using var ws = new TempWorkspace();

        LogPlace off = LogSetup.Plan(Exe, ws.FilePath("PhotoRenamer.exe"), ws.Dir, ws.FilePath("fallback"), "off");

        Assert.Null(off.Folder);
        Assert.Empty(Directory.GetFileSystemEntries(ws.Dir));
        Assert.Empty(LogSetup.Build(Exe, ws.FilePath("log"), LogLevel.Off).AllTargets);
        Assert.Empty(LogSetup.Build(Exe, null, LogLevel.Debug).AllTargets);

        LogPlace trace = LogSetup.Plan(Exe, ws.FilePath("PhotoRenamer.exe"), ws.Dir, ws.FilePath("fallback"), "trace");
        Assert.Equal(LogLevel.Trace, trace.Level);
        Assert.Equal(ws.FilePath("log"), trace.Folder);
    }

    /// <summary>A log that cannot be written never stops the program: neither place can be made, and
    /// the lines are dropped without an exception.</summary>
    [Fact]
    public void R015_ALogThatCannotBeWrittenAnywhereThrowsNothing()
    {
        using var ws = new TempWorkspace();
        ws.WriteFile("log", [1]);
        string root = ws.WriteFile("LocalAppData", [1]);

        string folder = LogSetup.ResolveFolder(ws.Dir, root, Exe, out bool fellBack);
        Assert.True(fellBack);

        using LogFactory factory = Factory(LogSetup.Build(Exe, folder, LogLevel.Debug));
        factory.GetLogger("Test").Info("dropped");
        factory.Shutdown();
        Assert.Equal([ws.FilePath("LocalAppData"), ws.FilePath("log")], Directory.GetFileSystemEntries(ws.Dir).Order(StringComparer.Ordinal));
    }

    // ---------------------------------------------------------------- R-015: two windows

    /// <summary>Two windows writing into the same file at full speed keep every line, past the
    /// 1 MiB roll too, through the <c>net10.0</c> build of the target; the window's own build has the
    /// same test in PhotoRenamer.Wpf.Tests.</summary>
    [Fact]
    public void R015_TwoWindowsWritingAtOnceKeepEveryLine()
    {
        using var ws = new TempWorkspace();
        string folder = ws.FilePath("log");
        const int Lines = 4000;   // about 1.6 MiB together: the writers cross the roll

        TwoWriters result = WriteTwoAtFullSpeed(folder, Exe, Lines);

        _output.WriteLine($"whole lines: {result.FromA.Count} from A, {result.FromB.Count} from B; broken: {result.Broken}");
        AssertEveryLineKept(folder, result, Lines);
    }

    // ---------------------------------------------------------------- R-016: the first and the last line

    [Fact]
    public void R016_TheFirstLineSaysTheVersionTheArgumentsTheFoldersAndTheMachine()
    {
        string line = LogSetup.StartupLine(Exe, [@"E:\Poze\Vacanta august", "--lang", "ro"], @"D:\tools\log", false, LogLevel.Debug);

        Assert.StartsWith("PhotoRenamer " + VersionInfo.Value + " starting; exe=", line, StringComparison.Ordinal);
        Assert.Contains(@"; args=[""E:\Poze\Vacanta august"", ""--lang"", ""ro""]; cwd=", line, StringComparison.Ordinal);
        Assert.Contains(@"; log=D:\tools\log; level=Debug; os=", line, StringComparison.Ordinal);
        Assert.DoesNotContain("fallback", line, StringComparison.Ordinal);
        foreach (string part in new[] { "; runtime=.NET 10.", "; culture=", "; tz=", " (UTC" })
        {
            Assert.Contains(part, line, StringComparison.Ordinal);
        }

        Assert.EndsWith("; pid=" + Environment.ProcessId, line, StringComparison.Ordinal);
    }

    /// <summary>A control character in an argument is written as its code, so the line stays one line.</summary>
    [Fact]
    public void R016_AnArgumentHoldingALineBreakStaysOnTheFirstLine()
    {
        string line = LogSetup.StartupLine(Exe, ["a\nb", "c\r\nd"], @"D:\tools\log", false, LogLevel.Debug);

        Assert.DoesNotContain('\n', line);
        Assert.DoesNotContain('\r', line);
        Assert.Contains(@"; args=[""a\x0Ab"", ""c\x0D\x0Ad""]; cwd=", line, StringComparison.Ordinal);
    }

    [Fact]
    public void R016_TheTimesHaveOneForm()
    {
        Assert.Equal("12.9 s", LogText.Seconds(TimeSpan.FromMilliseconds(12900)));
        Assert.Equal("0.8 s", LogText.Seconds(TimeSpan.FromMilliseconds(800)));
        Assert.Equal("5 ms", LogText.Ms(5));
        Assert.Equal("2026-08-12 23:50:07", LogText.Date(new DateTime(2026, 8, 12, 23, 50, 7)));
        Assert.Equal("none", LogText.Date(null));
    }

    /// <summary>At any level but off the process's first and last lines are written; the other lines follow the level.</summary>
    [Theory]
    [InlineData("Trace", new[] { 0, 1, 2, 3, 4, 5 })]
    [InlineData("Debug", new[] { 0, 2, 3, 4, 5 })]
    [InlineData("Info", new[] { 0, 3, 4, 5 })]
    [InlineData("Warn", new[] { 0, 4, 5 })]
    [InlineData("Fatal", new[] { 0, 5 })]
    public void R016_TheFirstAndTheLastLineFrameTheLogAtEveryLevel(string level, int[] expected)
    {
        (string Logger, LogLevel Level, string Message)[] lines =
        [
            (LogSetup.ProcessLogger, LogLevel.Info, "PhotoRenamer 0.1.0 starting"),
            ("Renamer", LogLevel.Trace, "a trace line"),
            ("Renamer", LogLevel.Debug, "a debug line"),
            ("Renamer", LogLevel.Info, "renamed a.jpg -> b.jpg"),
            ("Renamer", LogLevel.Warn, "a.jpg not renamed"),
            (LogSetup.ProcessLogger, LogLevel.Info, "exit 0 after 0.1 s"),
        ];
        using var ws = new TempWorkspace();
        string folder = ws.FilePath("log");
        using (LogFactory factory = Factory(LogSetup.Build(Exe, folder, LogLevel.FromString(level))))
        {
            foreach ((string logger, LogLevel at, string message) in lines)
            {
                factory.GetLogger(logger).Log(at, message);
            }

            factory.Shutdown();
        }

        string[] written = File.ReadAllLines(Path.Combine(folder, "PhotoRenamer.log")).Select(l => LinePrefix.Replace(l, "")).ToArray();
        Assert.Equal(expected.Select(i => lines[i].Message), written);
    }

    /// <summary>A crash the window's thread sees and then the process sees again is written once with its stack.</summary>
    [Fact]
    public void R016_TheSameCrashSeenByTwoHooksIsWrittenOnce()
    {
        var crash = new InvalidOperationException("the window fell over");
        using var capture = LogCapture.Start();

        LogSetup.Fatal(crash, "unhandled exception on the window's thread");
        LogSetup.Fatal(crash, "unhandled exception, the process ends");

        LogCapture.Captured[] fatal = capture.Events.Where(e => e.Level == LogLevel.Fatal).ToArray();
        Assert.Equal(2, fatal.Length);
        Assert.Same(crash, fatal[0].Exception);
        Assert.Null(fatal[1].Exception);
        Assert.Equal("unhandled exception, the process ends: the exception logged above", fatal[1].Message);
    }

    [Fact]
    public void TheConfigurationHasOneFileTargetAndNoConsole()
    {
        LoggingConfiguration config = LogSetup.Build(Exe, @"C:\any\log", LogLevel.Debug);

        var file = Assert.IsType<AtomicFileTarget>(Assert.Single(config.AllTargets));
        Assert.Equal(LogSetup.FileSizeLimit, file.ArchiveAboveSize);
        Assert.Equal(LogSetup.FilesPerExecutable, file.MaxArchiveFiles);
        Assert.True(file.ConcurrentWrites);
        Assert.Single(config.LoggingRules);
    }

    // ---------------------------------------------------------------- the sources

    /// <summary>The C# sources under a folder of the project, build output left out.</summary>
    private static IEnumerable<string> CsSources(params string[] folders)
        => folders.SelectMany(f => Directory.EnumerateFiles(Path.Combine(TestData.FindRepoRoot(), f), "*.cs", SearchOption.AllDirectories))
                  .Where(f => !Regex.IsMatch(f, @"[\\/](bin|obj)[\\/]"));

    private static string Rel(string f) => Path.GetRelativePath(TestData.FindRepoRoot(), f).Replace('\\', '/');

    /// <summary>The log's own words are English whatever the window's language (R-016): no log call
    /// composes its message through <c>T(english, romanian)</c> or <c>Texts</c>, however many lines
    /// it spans, up to its <c>);</c>.</summary>
    [Fact]
    public void R016_NoLogLineGoesThroughTheTranslation()
    {
        static bool Translated(string text) => Regex.Matches(text, @"\b(Log\.(Trace|Debug|Info|Warn|Error|Fatal)|LogSetup\.Fatal)\(")
            .Any(m => Regex.IsMatch(Regex.Match(text[m.Index..], @"^.*?\)\s*;", RegexOptions.Singleline).Value, @"\bT\(|\bTexts\."));

        Assert.True(Translated("int x = 1;\nLog.Warn(\"x \"\n    + T(\"a\", \"b\"));"));
        Assert.True(Translated("Log.Info(Texts.Photos(3));"));
        Assert.False(Translated("Log.Info(\"three\");\nreturn T(\"a\", \"b\");"));

        Assert.Empty(CsSources("src").Where(f => Translated(File.ReadAllText(f))).Select(Rel));
    }

    /// <summary>Only the window's entry point configures the log for a user's run: a test never writes
    /// into a user's log.</summary>
    [Fact]
    public void OnlyTheWindowsEntryPointConfiguresTheLog()
    {
        string[] callers = CsSources("src", "tests")
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"LogSetup\.(Apply|Close)\("))
            .Select(Rel).ToArray();

        Assert.All(callers, f => Assert.Equal("src/PhotoRenamer.Wpf/App.xaml.cs", f));
    }
}
