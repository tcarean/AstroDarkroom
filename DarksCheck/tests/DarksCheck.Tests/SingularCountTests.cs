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
/// R-096 (CR-028 of the review of 2026-11-13): a count of one takes the singular, in both languages. Each test
/// builds the session that brings one count to one and reads the text that names it.
/// </summary>
public class SingularCountTests
{
    private static DarkSeriesResult Run(SessionFixture s) => DarkSeriesRun.Run(s.Root, new DarkOptions(Threads: 2));

    private static string Report(DarkSeriesResult r)
    {
        using StringWriter sw = new();
        DarkReport.Write(r, sw);
        return sw.ToString();
    }

    [Fact]
    public void R096_OneHotPixelIsOnePixelThatShows()
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i, Hot = [(21, 20, 60)] });
        DarkSeriesResult r = Run(s);
        Assert.Equal(1, r.Darks.Hot.Hot);
        string ro = Report(r);
        Assert.Contains("verdict            : OK (informativ): 1 pixel peste 20 ", ro, StringComparison.Ordinal);
        Assert.Contains("stabilitate        : 1 din 1 se vede (peste jumatate din prag) in toate cele 6 cadre; 0 lipsesc din 2 sau mai multe; ", ro, StringComparison.Ordinal);
        using (Ui.Use(UiLanguage.English))
        {
            string en = Report(r);
            Assert.Contains("verdict            : OK (informative): 1 pixel above 20 ", en, StringComparison.Ordinal);
            Assert.Contains("stability          : 1 of 1 shows (above half the threshold) in all 6 frames; 0 are missing from 2 or more; ", en, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void R096_OneOfTwoHotPixelsShowsAndOneIsMissing()
    {
        // the second pixel is hot in four frames of six: hot in the median master, missing from two frames
        using SessionFixture s = new SessionFixture().WithDarkSeries(6, i => new SyntheticDark { Seed = 100 + i, Hot = i < 2 ? [(21, 20, 60)] : [(21, 20, 60), (30, 31, 60)] });
        DarkSeriesResult r = Run(s);
        Assert.Equal(2, r.Darks.Hot.Hot);
        Assert.Equal(1, r.Darks.Hot.Always);
        Assert.Equal(1, r.Darks.Hot.Flicker);
        Assert.Contains("stabilitate        : 1 din 2 se vede (peste jumatate din prag) in toate cele 6 cadre; 1 lipseste din 2 sau mai multe; ", Report(r), StringComparison.Ordinal);
        using (Ui.Use(UiLanguage.English))
        {
            string en = Report(r);
            Assert.Contains("stability          : 1 of 2 shows (above half the threshold) in all 6 frames; 1 is missing from 2 or more; ", en, StringComparison.Ordinal);
            Assert.Contains("verdict            : OK (informative): 2 pixels above 20 ", en, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void R096_OneLitFrameIsTakenOutAsIt()
    {
        // the last frame alone carries +0.6 ADU everywhere, over a series that warms
        (int X, int Y, double Adu)[] tenHot = [.. Enumerable.Range(0, 10).Select(k => (60 + 7 * k, 100 + 5 * k, 100.0))];
        using SessionFixture s = new SessionFixture().WithDarkSeries(8, i => new SyntheticDark { Seed = 100 + i, Hot = tenHot, HotFactor = 0.8 + 0.4 * i / 7, Extra = i == 7 ? (x, y) => 0.6 : null });
        DarkSeriesResult r = Run(s);
        Assert.Equal([8], r.Verdicts.Leak.Frames!.LitFrames);
        string ro = Report(r);
        Assert.Contains("1 cadru are lumina in plus fata de restul seriei (", ro, StringComparison.Ordinal);
        Assert.Contains("); scoate-l din darks\\ sau refa seria", ro, StringComparison.Ordinal);
        using (Ui.Use(UiLanguage.English))
        {
            string en = Report(r);
            Assert.Contains("1 frame has more light than the rest of the series (", en, StringComparison.Ordinal);
            Assert.Contains("); take it out of darks\\ or redo the series", en, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void R096_TwoBiasesAreOnePair()
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(4, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticDark.OnePerLevel }, biases: 2);
        DarkSeriesResult r = Run(s);
        Assert.Contains(" ADU (din 1 pereche de bias-uri luate unul dupa altul)", Report(r), StringComparison.Ordinal);
        using (Ui.Use(UiLanguage.English))
        {
            Assert.Contains(" ADU (from 1 pair of biases taken one after the other)", Report(r), StringComparison.Ordinal);
        }

        using SessionFixture three = new SessionFixture().WithDarkSeries(4, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticDark.OnePerLevel }, biases: 3);
        Assert.Contains(" ADU (din 2 perechi de bias-uri luate unul dupa altul)", Report(Run(three)), StringComparison.Ordinal);
    }

    [Fact]
    public void R096_OneLightIsAStackMadeOfASingleLight()
    {
        using SessionFixture s = new SessionFixture()
            .WithDarkSeries(10, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticLight.Lattice })
            .WithLights(1, i => new SyntheticLight { Seed = 300 + i, Hot = SyntheticLight.Lattice, Stars = SyntheticLight.ThreeStars });
        DarkSeriesResult r = Run(s);
        Assert.Equal(1, r.Verdicts.Enough.Stack!.Lights);
        string ro = Report(r);
        Assert.Contains(": stack-ul facut dintr-un singur light iese cu ", ro, StringComparison.Ordinal);
        Assert.Contains("; e stack-ul facut dintr-un singur light (", ro, StringComparison.Ordinal);
        Assert.Contains(" ADU de zgomot), socotit fara dithering", ro, StringComparison.Ordinal);
        Assert.DoesNotContain("celor 1 lights", ro, StringComparison.Ordinal);
        Assert.EndsWith(" (pixelii verzi G1, din 1 light)", ScaleReport.Rows(r).Single(x => x.Label == "cer").Value, StringComparison.Ordinal);
        Assert.Contains("; stack-ul facut dintr-un singur light are ", ScaleReport.Rows(r).Single(x => x.Label == "zgomot in master").Value, StringComparison.Ordinal);
        Assert.Contains(" In stack-ul facut dintr-un singur light zgomotul pe pixel scade la ", ScaleReport.Paragraphs(r)[2], StringComparison.Ordinal);
        using (Ui.Use(UiLanguage.English))
        {
            string en = Report(r);
            Assert.Contains(": the stack made of a single light comes out ", en, StringComparison.Ordinal);
            Assert.Contains("; it is the stack made of a single light (", en, StringComparison.Ordinal);
            Assert.Contains(" ADU of noise), counted without dithering", en, StringComparison.Ordinal);
            Assert.DoesNotContain("the 1 lights", en, StringComparison.Ordinal);
            Assert.EndsWith(" (the green pixels G1, from 1 light)", ScaleReport.Rows(r).Single(x => x.Label == "sky").Value, StringComparison.Ordinal);
            Assert.Contains("; the stack made of a single light has ", ScaleReport.Rows(r).Single(x => x.Label == "master noise").Value, StringComparison.Ordinal);
            Assert.Contains(" In the stack made of a single light the noise per pixel falls to ", ScaleReport.Paragraphs(r)[2], StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The review of the branch: a single dark does get a master noise, predicted from its own noise (R-024), so
    /// "made of 1 frames" was printed, in the row and in the second paragraph.
    /// </summary>
    [Fact]
    public void R096_OneDarkIsAMasterMadeOfOneFrame()
    {
        using SessionFixture s = new SessionFixture().WithDarkSeries(1, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticDark.OnePerLevel });
        DarkSeriesResult r = Run(s);
        Assert.False(double.IsNaN(r.Darks.Noise.MasterNoise));
        Assert.StartsWith("masterul dark, facut din 1 cadru, mai are ", ScaleReport.Rows(r).Single(x => x.Label == "zgomot in master").Value, StringComparison.Ordinal);
        Assert.Contains(" Masterul dark, facut din 1 cadru, mai are ", ScaleReport.Paragraphs(r)[1], StringComparison.Ordinal);
        using (Ui.Use(UiLanguage.English))
        {
            Assert.StartsWith("the dark master, made of 1 frame, still has ", ScaleReport.Rows(r).Single(x => x.Label == "master noise").Value, StringComparison.Ordinal);
            Assert.Contains(" The dark master, made of 1 frame, still has ", ScaleReport.Paragraphs(r)[1], StringComparison.Ordinal);
        }

        using SessionFixture four = new SessionFixture().WithDarkSeries(4, i => new SyntheticDark { Seed = 100 + i, Hot = SyntheticDark.OnePerLevel });
        Assert.StartsWith("masterul dark, facut din 4 cadre, mai are ", ScaleReport.Rows(Run(four)).Single(x => x.Label == "zgomot in master").Value, StringComparison.Ordinal);
    }

    /// <summary>
    /// The review of the branch: the partner's `pixeli comuni` row kept "1 din 2 ... sunt peste" for one shared pixel.
    /// </summary>
    [Fact]
    public void R096_OneSharedPixelIsAboveAtThePartner()
    {
        // the session and the partner each have two pixels above 50 ADU, and share one of them
        (int X, int Y, double Adu)[] own = [(21, 20, 100), (41, 40, 100)], other = [(21, 20, 100), (61, 60, 100)];
        using SessionFixture s = new SessionFixture().WithDarkSeries(5, i => new SyntheticDark { Seed = 100 + i, Hot = own });
        using SessionFixture p = new SessionFixture().WithDarkSeries(5, i => new SyntheticDark { Seed = 200 + i, Hot = other }, inSubfolder: false);
        DarkSeriesResult r = DarkSeriesRun.Run(s.Root, new DarkOptions(Threads: 2, Against: p.Root));
        Assert.Equal(2, r.Partner!.OwnHot50);
        Assert.Equal(1, r.Partner.OwnHot50InPartner50);
        Assert.Equal(2, r.Partner.PartnerHot50);
        Assert.Equal(1, r.Partner.PartnerHot50InOwn20);
        IReadOnlyList<string> Shared() => DarkReport.Sections(r).Single(x => x.Check == ReportCheck.Index).Rows.Single(row => row.Label == Ui.T("shared pixels", "pixeli comuni")).Lines!;
        Assert.StartsWith("1 din 2 ai sesiunii peste 50 ADU-eq e peste 50 si la partener", Shared()[0], StringComparison.Ordinal);
        Assert.StartsWith("1 din 2 ai partenerului peste 50 e peste 20 in sesiune", Shared()[1], StringComparison.Ordinal);
        using (Ui.Use(UiLanguage.English))
        {
            Assert.StartsWith("1 of the session's 2 above 50 ADU-eq is above 50 at the partner too", Shared()[0], StringComparison.Ordinal);
            Assert.StartsWith("1 of the partner's 2 above 50 is above 20 in the session", Shared()[1], StringComparison.Ordinal);
        }
    }

    [Fact]
    public void R096_TheStackTheSeriesFramesAndItsMinutesFollowTheirCount()
    {
        Assert.Equal("1 min al seriei", DarkReport.SeriesMinutes("1", english: false));
        Assert.Equal("cele 12 min ale seriei", DarkReport.SeriesMinutes("12", english: false));
        Assert.Equal("the 1 min", DarkReport.SeriesMinutes("1", english: true));
        Assert.Equal("the 12 min", DarkReport.SeriesMinutes("12", english: true));
        Assert.Equal("stack-ul facut dintr-un singur light", DarkReport.StackOfLights(1));
        Assert.Equal("stack-ul celor 5 lights", DarkReport.StackOfLights(5));
        Assert.Equal("stack-ul celor 32 de lights", DarkReport.StackOfLights(32));
        Assert.Equal("1 cadru al seriei", DarkReport.SeriesFrames("1", english: false));
        Assert.Equal("cele 7 cadre ale seriei", DarkReport.SeriesFrames("7", english: false));
        Assert.Equal("cele 20 de cadre ale seriei", DarkReport.SeriesFrames("20", english: false));
        Assert.Equal("the 1 frame", DarkReport.SeriesFrames("1", english: true));
        Assert.Equal("the 7 frames", DarkReport.SeriesFrames("7", english: true));
        using (Ui.Use(UiLanguage.English))
        {
            Assert.Equal("the stack made of a single light", DarkReport.StackOfLights(1));
            Assert.Equal("the stack of the 32 lights", DarkReport.StackOfLights(32));
        }
    }
}
