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

using DarksCheck.Core;

namespace DarksCheck.Tests;

/// <summary>
/// A run asked to stop ends at the next frame or step, whatever it is doing, and gives no
/// result (R-128, CR-022 of the review of 2026-11-13). Until 2026-11-22 only the decoding of the
/// frames and the lights' loop looked at the stop: a run stopped while it measured the darks
/// went on to the end and returned a whole result.
/// </summary>
public class StopTests
{
    /// <summary>
    /// Asks for the stop at the first report of one phase, or at the report of a given count of
    /// it, and keeps what is reported after it.
    /// </summary>
    private sealed class StopAt(string phase, CancellationTokenSource cts, int? atDone = null) : IProgress<RunProgress>
    {
        private readonly object _gate = new();
        private readonly List<RunProgress> _after = [];
        private bool _asked;

        internal bool Asked
        {
            get
            {
                lock (_gate)
                {
                    return _asked;
                }
            }
        }

        internal IReadOnlyList<RunProgress> After
        {
            get
            {
                lock (_gate)
                {
                    return [.. _after];
                }
            }
        }

        public void Report(RunProgress value)
        {
            lock (_gate)
            {
                if (_asked)
                {
                    _after.Add(value);
                }
                else if (value.Phase == phase && (atDone is null || value.Done == atDone))
                {
                    _asked = true;
                    cts.Cancel();
                }
            }
        }
    }

    private static SessionFixture Session() => new SessionFixture()
        .WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticLight.Lattice }, biases: 3);

    /// <summary>
    /// A stop asked when the first dark has been measured: the run throws the cancellation
    /// and measures at most the frame already taken up, on one thread; the five others are not
    /// measured and no result comes back.
    /// </summary>
    [Fact]
    public void R128_AStopWhileTheDarksAreMeasuredEndsTheRunWithoutAResult()
    {
        using SessionFixture s = Session();
        using CancellationTokenSource cts = new();
        StopAt stop = new("Se masoara dark-urile", cts);

        Assert.ThrowsAny<OperationCanceledException>(() => DarkSeriesRun.Run(s.Root, new DarkOptions(Threads: 1), stop, cts.Token));

        Assert.True(stop.Asked);
        Assert.InRange(stop.After.Count, 0, 1);
    }

    /// <summary>
    /// A stop asked while the partner's darks are read ends the run as well: it is no failure
    /// of the partner, which would only become a line of the report. This held before R-128, the
    /// partner's frames being decoded under the stop already; the test keeps it so.
    /// </summary>
    [Fact]
    public void R128_AStopWhileThePartnerIsReadEndsTheRun()
    {
        using SessionFixture s = Session();
        using SessionFixture partner = new SessionFixture()
            .WithDarkSeries(3, i => new SyntheticDark { Seed = 700 + i, Hot = SyntheticLight.Lattice, HotFactor = 2 }, inSubfolder: false);
        using CancellationTokenSource cts = new();
        StopAt stop = new("Se citeste partenerul", cts);

        Assert.ThrowsAny<OperationCanceledException>(() => DarkSeriesRun.Run(s.Root, new DarkOptions(Threads: 1, Against: partner.Root), stop, cts.Token));

        Assert.True(stop.Asked);
    }

    /// <summary>
    /// A stop asked while the darks are read ends the run also when none of them can be read:
    /// the files are tried one at a time until one decodes, and that loop looks at the stop too.
    /// Until the review of this branch it did not: every file was tried, and the run then failed
    /// with "no dark could be read", an error where a stop was asked.
    /// </summary>
    [Fact]
    public void R128_AStopWhileDarksThatCannotBeReadAreTriedEndsTheRunWithoutAnError()
    {
        using TempWorkspace ws = new();
        for (int i = 1; i <= 4; i++)
        {
            ws.WriteFile($"DSC_000{i}.fit", new byte[100]);
        }

        using CancellationTokenSource cts = new();
        StopAt stop = new("Se citesc dark-urile", cts);

        Assert.ThrowsAny<OperationCanceledException>(() => DarkSeriesRun.Run(ws.Dir, new DarkOptions(Threads: 1), stop, cts.Token));

        Assert.True(stop.Asked);
        Assert.Empty(stop.After);

        // asked as the last of them was tried: still a stop, though no file is left to look before
        using CancellationTokenSource late = new();
        StopAt atTheLast = new("Se citesc dark-urile", late, atDone: 4);

        Assert.ThrowsAny<OperationCanceledException>(() => DarkSeriesRun.Run(ws.Dir, new DarkOptions(Threads: 1), atTheLast, late.Token));

        Assert.True(atTheLast.Asked);
        Assert.Empty(atTheLast.After);
    }

    /// <summary>
    /// A stop asked after the last dark was measured still gives no result: the run looks at
    /// the stop between its steps, three times after the verdicts. The moment is marked by the
    /// run's own log line of the verdicts, written once they are judged; the session has no
    /// lights and no partner, so nothing after that line would end the run by itself. Any one
    /// of the three looks catches this stop, so the test fails only with all three gone: which
    /// of them is there cannot be seen from outside.
    /// </summary>
    [Fact]
    public void R128_AStopAskedOnceTheVerdictsAreJudgedStillGivesNoResult()
    {
        using SessionFixture s = Session();
        using CancellationTokenSource cts = new();
        using LogCapture log = LogCapture.Start();
        bool asked = false;
        log.Seen = e =>
        {
            if (e.Message.StartsWith("verdicts: ", StringComparison.Ordinal))
            {
                asked = true;
                cts.Cancel();
            }
        };

        Assert.ThrowsAny<OperationCanceledException>(() => DarkSeriesRun.Run(s.Root, new DarkOptions(Threads: 1), null, cts.Token));

        Assert.True(asked);
    }

    /// <summary>
    /// Each step that takes time looks at the stop by itself: the headers read for the
    /// inventory, the biases measured, the darks measured, the partner's master built. Asked
    /// for before the step starts, each throws the cancellation; without a stop each gives its
    /// figures as before.
    /// </summary>
    [Fact]
    public void R128_EveryStepOfTheRunEndsOnAStop()
    {
        using SessionFixture s = Session();
        SessionFolder session = SessionFolder.Open(s.Root);
        FrameStack darks = FrameStack.Load(session.Darks, 1, 60);
        FrameStack biases = FrameStack.Load(session.Biases, 1, 60);
        CancellationToken stopped = new(canceled: true);

        Assert.ThrowsAny<OperationCanceledException>(() => InventoryRun.ReadAll(session.Darks, stopped));
        Assert.ThrowsAny<OperationCanceledException>(() => InventoryRun.Run(s.Root, null, stopped));
        Assert.ThrowsAny<OperationCanceledException>(() => BiasAnalyzer.Analyze(biases, 1, stopped));
        Assert.ThrowsAny<OperationCanceledException>(() => DarkSeriesAnalyzer.Analyze(darks, 1, null, stopped));
        Assert.ThrowsAny<OperationCanceledException>(() => DarkSeriesAnalyzer.MedianMaster(darks, 1, stopped));
        Assert.ThrowsAny<OperationCanceledException>(() => DarkSeriesRun.Run(s.Root, new DarkOptions(Threads: 1), null, stopped));

        Assert.Equal(6, InventoryRun.ReadAll(session.Darks, CancellationToken.None).Length);
        Assert.Equal(3, BiasAnalyzer.Analyze(biases, 1, CancellationToken.None).Used);
        Assert.Equal(6, DarkSeriesAnalyzer.Analyze(darks, 1, null, CancellationToken.None).Used);
        Assert.Equal(darks.Width * darks.Height, DarkSeriesAnalyzer.MedianMaster(darks, 1, CancellationToken.None).Length);
    }
}
