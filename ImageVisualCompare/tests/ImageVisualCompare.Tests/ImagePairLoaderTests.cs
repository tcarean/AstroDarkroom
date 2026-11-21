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

using System.Windows.Media;
using System.Windows.Media.Imaging;
using ImageVisualCompare.Core;
using ImageVisualCompare.Wpf.Imaging;

namespace ImageVisualCompare.Tests;

public class ImagePairLoaderTests : IDisposable
{
    private readonly TempImages _images = new();

    public void Dispose() => _images.Dispose();

    private static ImagePairLoader Real() => new(new WicImageLoader());

    [Fact]
    public async Task R007_LoadsAMatchingPair()
    {
        string before = _images.WritePng("before.png", PixelFormats.Rgb48, 64, 48);
        string after = _images.WritePng("after.png", PixelFormats.Bgr24, 64, 48);

        ImagePairLoadResult result = await Real().LoadAsync(before, after);

        Assert.True(result.IsSuccess);
        Assert.Equal(64, result.Pair!.PixelWidth);
        Assert.Equal(48, result.Pair.PixelHeight);
        Assert.Equal("16-bit RGB", result.Pair.Before.Info.FormatDescription);
        Assert.Equal("8-bit RGB", result.Pair.After.Info.FormatDescription);
    }

    [Fact]
    public async Task R003_WithNoOneToAskAMismatchedPairIsStillRefused()
    {
        string before = _images.WritePng("before.png", PixelFormats.Bgr24, 64, 48);
        string after = _images.WritePng("after.png", PixelFormats.Bgr24, 65, 48);

        ImagePairLoadResult result = await Real().LoadAsync(before, after);

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Error);
        Assert.Contains("64 × 48", result.Error);
        Assert.Contains("65 × 48", result.Error);
    }

    [Fact]
    public async Task R003_AMismatchedPairIsRejectedBeforeAnyPixelsAreDecoded()
    {
        var loader = new RecordingLoader(
            new ImageInfo("a.png", 100, 100, 8, ColorChannels.Rgb),
            new ImageInfo("b.png", 200, 100, 8, ColorChannels.Rgb));

        ImagePairLoadResult result = await new ImagePairLoader(loader).LoadAsync("a.png", "b.png");

        Assert.False(result.IsSuccess);
        Assert.Equal(2, loader.ProbeCount);
        Assert.Equal(0, loader.LoadCount);
    }

    [Fact]
    public async Task R003_DecliningThePaddingCostsNothingAndIsNotAnError()
    {
        var loader = new RecordingLoader(
            new ImageInfo("a.png", 100, 100, 8, ColorChannels.Rgb),
            new ImageInfo("b.png", 200, 100, 8, ColorChannels.Rgb));

        ImagePairLoadResult result = await new ImagePairLoader(loader)
            .LoadAsync("a.png", "b.png", confirmPadding: _ => Task.FromResult(false));

        Assert.True(result.WasDeclined);
        Assert.False(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal(0, loader.LoadCount);
    }

    [Fact]
    public async Task R004_AcceptingThePaddingGivesACanvasBigEnoughForBothImages()
    {
        var loader = new RecordingLoader(
            new ImageInfo("a.png", 100, 200, 8, ColorChannels.Rgb),
            new ImageInfo("b.png", 300, 50, 8, ColorChannels.Rgb));

        ImagePairLoadResult result = await new ImagePairLoader(loader)
            .LoadAsync("a.png", "b.png", confirmPadding: _ => Task.FromResult(true));

        Assert.True(result.IsSuccess);
        Assert.True(result.Pair!.Pad.RequiresPadding);
        Assert.Equal(300, result.Pair.PixelWidth);
        Assert.Equal(200, result.Pair.PixelHeight);

        // The images themselves are untouched: the padding is something the view draws, not
        // something anyone copied pixels for.
        Assert.Equal(100, result.Pair.Before.Info.PixelWidth);
        Assert.Equal(300, result.Pair.After.Info.PixelWidth);
    }

    [Fact]
    public async Task R003_TheQuestionCarriesBothFilesAndTheResultingCanvas()
    {
        var loader = new RecordingLoader(
            new ImageInfo(@"C:\astro\a.png", 100, 200, 8, ColorChannels.Rgb),
            new ImageInfo(@"C:\astro\b.png", 300, 50, 8, ColorChannels.Rgb));
        PadRequest? asked = null;

        await new ImagePairLoader(loader).LoadAsync("a.png", "b.png", confirmPadding: request =>
        {
            asked = request;
            return Task.FromResult(true);
        });

        Assert.NotNull(asked);
        Assert.Contains("a.png", asked!.Value.Message);
        Assert.Contains("b.png", asked.Value.Message);
        Assert.Contains("300 \u00d7 200", asked.Value.Message);
    }

    [Fact]
    public async Task R003_AMatchingPairIsNeverQuestioned()
    {
        var info = new ImageInfo("x.png", 10, 10, 8, ColorChannels.Rgb);
        var loader = new RecordingLoader(info, info);
        bool asked = false;

        ImagePairLoadResult result = await new ImagePairLoader(loader).LoadAsync(
            "a.png", "b.png", confirmPadding: _ =>
            {
                asked = true;
                return Task.FromResult(true);
            });

        Assert.True(result.IsSuccess);
        Assert.False(asked);
        Assert.False(result.Pair!.Pad.RequiresPadding);
    }

    [Fact]
    public async Task R005_AMissingFileBecomesAMessageNamingIt()
    {
        string before = _images.WritePng("before.png", PixelFormats.Bgr24, 32, 32);
        string missing = _images.PathFor("not-here.png");

        ImagePairLoadResult result = await Real().LoadAsync(before, missing);

        Assert.False(result.IsSuccess);
        Assert.Contains("not-here.png", result.Error);
    }

    [Fact]
    public async Task R005_ACorruptFileBecomesAMessageRatherThanACrash()
    {
        string before = _images.WritePng("before.png", PixelFormats.Bgr24, 32, 32);
        string corrupt = _images.WriteCorrupt("broken.png");

        ImagePairLoadResult result = await Real().LoadAsync(before, corrupt);

        Assert.False(result.IsSuccess);
        Assert.Contains("broken.png", result.Error);
    }

    [Fact]
    public async Task R005_AnImageTooLargeToDecode_IsAMessageNamingIt()
    {
        // It probes as 40000 x 30000, and four bytes a pixel overflow WIC's 32-bit buffer size
        // when the decode sets the pixels aside.
        string huge = _images.WritePngWithHeaderSize("huge.png", 40000, 30000);

        ImagePairLoadResult result = await Real().LoadAsync(huge, huge);

        Assert.Equal(
            "Could not read huge.png." + Environment.NewLine + "An image of 40000 × 30000 is too large to show.",
            result.Error);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task R005_ADamagedWebP_IsAMessage_AtTheProbeOrAtTheDecode(bool lossless)
    {
        string broken = _images.WriteDamagedWebP("broken.webp", lossless);

        ImagePairLoadResult result = await Real().LoadAsync(broken, broken);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Could not read broken.webp." + Environment.NewLine, result.Error);

        // With Windows' WebP codec installed the message is the codec's own, which only the
        // COMException path carries (ADR 0031); without the codec WIC refuses the file as an
        // unknown format, and the test says so rather than passing for the wrong reason.
        string reason = result.Error!.Split(Environment.NewLine)[1];
        bool codecInstalled = reason.Contains("does not conform", StringComparison.Ordinal);
        bool noCodec = reason.Contains("No imaging component suitable", StringComparison.Ordinal);
        Assert.True(codecInstalled || noCodec, $"unexpected reason: {reason}");
    }

    [Fact]
    public async Task R006_ReportsProgressAsEachImageStarts()
    {
        string before = _images.WritePng("before.png", PixelFormats.Bgr24, 32, 32);
        string after = _images.WritePng("after.png", PixelFormats.Bgr24, 32, 32);
        var progress = new RecordingProgress();

        await Real().LoadAsync(before, after, progress);

        Assert.Contains(progress.Reported, p => p.FileName == "before.png");
        Assert.Contains(progress.Reported, p => p.FileName == "after.png");
        Assert.Contains(progress.Reported, p => p.Fraction == 1 && p.FileName is null);
    }

    [Fact]
    public async Task R006_ImagesAreDecodedOneAfterTheOtherSoThePeakStaysLow()
    {
        var info = new ImageInfo("x.png", 10, 10, 8, ColorChannels.Rgb);
        var loader = new RecordingLoader(info, info);

        await new ImagePairLoader(loader).LoadAsync("a.png", "b.png");

        Assert.Equal(1, loader.MaxConcurrentLoads);
    }

    /// <summary>
    /// A loader that answers from canned metadata, by call order and not by path, and records
    /// what was asked of it: the counts, the paths probed and loaded, and the modes.
    /// </summary>
    private sealed class RecordingLoader(ImageInfo first, ImageInfo second) : IImageLoader
    {
        private int _concurrentLoads;

        public int ProbeCount { get; private set; }

        public int LoadCount { get; private set; }

        public List<string> Probed { get; } = [];

        public List<string> Loaded { get; } = [];

        public List<DisplayMode> Modes { get; } = [];

        public int MaxConcurrentLoads { get; private set; }

        public ImageInfo Probe(string path)
        {
            ProbeCount++;
            Probed.Add(path);
            return ProbeCount == 1 ? first : second;
        }

        public async Task<LoadedImage> LoadAsync(
            string path, DisplayMode mode = DisplayMode.Linear, CancellationToken cancellationToken = default)
        {
            int running = Interlocked.Increment(ref _concurrentLoads);
            MaxConcurrentLoads = Math.Max(MaxConcurrentLoads, running);
            LoadCount++;
            Loaded.Add(path);

            await Task.Delay(10, cancellationToken);

            Interlocked.Decrement(ref _concurrentLoads);
            ImageInfo info = LoadCount == 1 ? first : second;
            var bitmap = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, new byte[4], 4);
            bitmap.Freeze();
            Modes.Add(mode);
            return new LoadedImage(info, bitmap, mode);
        }
    }

    /// <summary>
    /// Records each report on the thread that makes it, before the load goes on. A
    /// <see cref="Progress{T}"/> posts its callback through the synchronisation context instead,
    /// so a test that asserts once the load has returned races the posted callbacks.
    /// </summary>
    private sealed class RecordingProgress : IProgress<ImageLoadProgress>
    {
        public List<ImageLoadProgress> Reported { get; } = [];

        public void Report(ImageLoadProgress value) => Reported.Add(value);
    }

    [Fact]
    public async Task R110_TheModeReachesBothLoads_WhenBothFilesAreShownAsStored()
    {
        var stored = new ImageInfo("a.fit", 4, 4, 32, ColorChannels.Rgb, IsFloat: true, ShownAsStored: true);
        var loader = new RecordingLoader(stored, stored);

        ImagePairLoadResult result = await new ImagePairLoader(loader).LoadAsync("a.fit", "b.fit", mode: DisplayMode.FalseColours);

        Assert.Equal([DisplayMode.FalseColours, DisplayMode.FalseColours], loader.Modes);
        Assert.Equal(DisplayMode.FalseColours, result.Pair!.Mode);
        Assert.True(result.Pair.AllowsDisplayModes);
    }

    [Fact]
    public async Task R110_APairWithOneFileNotShownAsStored_IsLinearWhateverIsAsked()
    {
        var stored = new ImageInfo("a.fit", 4, 4, 32, ColorChannels.Rgb, IsFloat: true, ShownAsStored: true);
        var png = new ImageInfo("b.png", 4, 4, 16, ColorChannels.Rgb);
        var loader = new RecordingLoader(stored, png);

        ImagePairLoadResult result = await new ImagePairLoader(loader).LoadAsync("a.fit", "b.png", mode: DisplayMode.Histogram);

        Assert.Equal([DisplayMode.Linear, DisplayMode.Linear], loader.Modes);
        Assert.Equal(DisplayMode.Linear, result.Pair!.Mode);
        Assert.False(result.Pair.AllowsDisplayModes);
    }

    // Changing one image of a pair on screen (R-009): the other is kept as decoded.

    [Fact]
    public async Task R009_ChangingImageB_ProbesAndDecodesOnlyTheNewFile_AndKeepsImageA()
    {
        ImagePair shown = Shown(
            new ImageInfo("a.png", 100, 100, 8, ColorChannels.Rgb),
            new ImageInfo("b.png", 100, 100, 8, ColorChannels.Rgb));
        var loader = new RecordingLoader(new ImageInfo("c.png", 100, 100, 16, ColorChannels.Rgb), shown.Before.Info);
        var progress = new RecordingProgress();

        ImagePairLoadResult result = await new ImagePairLoader(loader).ReplaceAsync(shown, ImageSide.B, "c.png", progress);

        Assert.True(result.IsSuccess);
        Assert.Equal(["c.png"], loader.Probed);
        Assert.Equal(["c.png"], loader.Loaded);
        Assert.Same(shown.Before, result.Pair!.Before);
        Assert.Equal("c.png", result.Pair.After.Info.FileName);
        Assert.False(result.Pair.Pad.RequiresPadding);
        Assert.Equal([(0.0, "c.png"), (1.0, (string?)null)], progress.Reported.Select(p => (p.Fraction, p.FileName)));
    }

    [Fact]
    public async Task R009_ChangingImageA_KeepsImageB()
    {
        ImagePair shown = Shown(
            new ImageInfo("a.png", 100, 100, 8, ColorChannels.Rgb),
            new ImageInfo("b.png", 100, 100, 8, ColorChannels.Rgb));
        var loader = new RecordingLoader(new ImageInfo("c.png", 100, 100, 8, ColorChannels.Rgb), shown.After.Info);

        ImagePairLoadResult result = await new ImagePairLoader(loader).ReplaceAsync(shown, ImageSide.A, "c.png");

        Assert.True(result.IsSuccess);
        Assert.Equal(["c.png"], loader.Probed);
        Assert.Equal(["c.png"], loader.Loaded);
        Assert.Same(shown.After, result.Pair!.After);
        Assert.Equal("c.png", result.Pair.Before.Info.FileName);
    }

    [Fact]
    public async Task R009_ANewFileOfAnotherSize_AsksWithTheKeptImageOnItsSide_AndPadsToBoth()
    {
        ImagePair shown = Shown(
            new ImageInfo(@"C:\astro\a.png", 100, 200, 8, ColorChannels.Rgb),
            new ImageInfo(@"C:\astro\b.png", 100, 200, 8, ColorChannels.Rgb));
        var loader = new RecordingLoader(new ImageInfo(@"C:\astro\c.png", 300, 50, 8, ColorChannels.Rgb), shown.Before.Info);
        PadRequest? asked = null;

        ImagePairLoadResult result = await new ImagePairLoader(loader).ReplaceAsync(
            shown, ImageSide.B, @"C:\astro\c.png", confirmPadding: request =>
            {
                asked = request;
                return Task.FromResult(true);
            });

        Assert.NotNull(asked);
        Assert.Equal(shown.Before.Info, asked!.Value.Before);
        Assert.Equal("c.png", asked.Value.After.FileName);
        Assert.Contains("A: a.png — 100 × 200", asked.Value.Message);
        Assert.Contains("B: c.png — 300 × 50", asked.Value.Message);
        Assert.True(result.IsSuccess);
        Assert.True(result.Pair!.Pad.RequiresPadding);
        Assert.Equal((300, 200), (result.Pair.PixelWidth, result.Pair.PixelHeight));
        Assert.Same(shown.Before, result.Pair.Before);
    }

    [Fact]
    public async Task R009_DecliningThePadding_DecodesNothing_AndIsNotAnError()
    {
        ImagePair shown = Shown(
            new ImageInfo("a.png", 100, 200, 8, ColorChannels.Rgb),
            new ImageInfo("b.png", 100, 200, 8, ColorChannels.Rgb));
        var loader = new RecordingLoader(new ImageInfo("c.png", 300, 50, 8, ColorChannels.Rgb), shown.After.Info);

        ImagePairLoadResult result = await new ImagePairLoader(loader).ReplaceAsync(
            shown, ImageSide.A, "c.png", confirmPadding: _ => Task.FromResult(false));

        Assert.True(result.WasDeclined);
        Assert.Null(result.Error);
        Assert.Equal(0, loader.LoadCount);
    }

    [Fact]
    public async Task R009_WithNoOneToAsk_TheMismatchIsTheError()
    {
        ImagePair shown = Shown(
            new ImageInfo("a.png", 100, 200, 8, ColorChannels.Rgb),
            new ImageInfo("b.png", 100, 200, 8, ColorChannels.Rgb));
        var loader = new RecordingLoader(new ImageInfo("c.png", 300, 50, 8, ColorChannels.Rgb), shown.Before.Info);

        ImagePairLoadResult result = await new ImagePairLoader(loader).ReplaceAsync(shown, ImageSide.B, "c.png");

        Assert.False(result.IsSuccess);
        Assert.False(result.WasDeclined);
        Assert.Contains("300 × 200", result.Error);
        Assert.Equal(0, loader.LoadCount);
    }

    [Fact]
    public async Task R009_TheModeHolds_WhenTheKeptImageAndTheNewFileAreShownAsStored()
    {
        var stored = new ImageInfo("a.fit", 4, 4, 32, ColorChannels.Rgb, IsFloat: true, ShownAsStored: true);
        ImagePair shown = Shown(stored, stored with { Path = "b.fit" }, DisplayMode.Histogram);
        var loader = new RecordingLoader(stored with { Path = "c.fit" }, stored);

        ImagePairLoadResult result = await new ImagePairLoader(loader)
            .ReplaceAsync(shown, ImageSide.B, "c.fit", mode: DisplayMode.Histogram);

        Assert.Equal(["c.fit"], loader.Loaded);
        Assert.Equal([DisplayMode.Histogram], loader.Modes);
        Assert.Equal(DisplayMode.Histogram, result.Pair!.Mode);
        Assert.Same(shown.Before, result.Pair.Before);
        Assert.True(result.Pair.AllowsDisplayModes);
    }

    [Fact]
    public async Task R009_AModeTheNewPairCannotShow_DecodesTheKeptFileAgainInLinear()
    {
        var stored = new ImageInfo("a.fit", 4, 4, 32, ColorChannels.Rgb, IsFloat: true, ShownAsStored: true);
        ImagePair shown = Shown(stored, stored with { Path = "b.fit" }, DisplayMode.Histogram);
        var png = new ImageInfo("c.png", 4, 4, 16, ColorChannels.Rgb);
        var loader = new RecordingLoader(png, stored);
        var progress = new RecordingProgress();

        ImagePairLoadResult result = await new ImagePairLoader(loader)
            .ReplaceAsync(shown, ImageSide.B, "c.png", progress, mode: DisplayMode.Histogram);

        // The new file first, then the kept one in the mode the pair ends in, so the two are
        // never shown one equalised and one linear.
        Assert.Equal(["c.png", "a.fit"], loader.Loaded);
        Assert.Equal([DisplayMode.Linear, DisplayMode.Linear], loader.Modes);
        Assert.Equal(["c.png"], loader.Probed);
        Assert.Equal(
            [(0.0, "c.png"), (0.5, "a.fit"), (1.0, (string?)null)],
            progress.Reported.Select(p => (p.Fraction, p.FileName)));
        Assert.NotSame(shown.Before, result.Pair!.Before);
        Assert.Equal("a.fit", result.Pair.Before.Info.FileName);
        Assert.Equal(DisplayMode.Linear, result.Pair.Before.Mode);
        Assert.Equal("c.png", result.Pair.After.Info.FileName);
        Assert.False(result.Pair.AllowsDisplayModes);
    }

    [Fact]
    public async Task R009_AFileThatCannotBeRead_IsAMessageNamingIt_AndThePairIsNotChanged()
    {
        string before = _images.WritePng("before.png", PixelFormats.Bgr24, 32, 32);
        string after = _images.WritePng("after.png", PixelFormats.Bgr24, 32, 32);
        ImagePair shown = (await Real().LoadAsync(before, after)).Pair!;
        string corrupt = _images.WriteCorrupt("broken.png");

        ImagePairLoadResult result = await Real().ReplaceAsync(shown, ImageSide.A, corrupt);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Could not read broken.png.", result.Error);
    }

    /// <summary>
    /// CR-017 of the review of 2026-11-13. The canvas is settled from the two headers, before
    /// anything is decoded and, when the sizes differ, before a question that can stay open for
    /// minutes; the images were then decoded and put on that canvas whatever size they came out
    /// at. A file saved again in between, cropped, gave an image layer of one size on a
    /// backdrop of another, with no padding question.
    /// </summary>
    [Theory]
    [InlineData("a.fit", "a.fit")]
    [InlineData("b.fit", "a.fit,b.fit")]
    public async Task R005_AFileWhoseSizeChangedSinceItsHeaderWasRead_IsRefused(string changed, string decoded)
    {
        var loader = new ChangingLoader(changed);

        ImagePairLoadResult result = await new ImagePairLoader(loader).LoadAsync("a.fit", "b.fit");

        Assert.False(result.IsSuccess);
        Assert.False(result.WasDeclined);
        Assert.Equal(
            $"Could not read {changed}.{Environment.NewLine}"
                + "The file has changed on disk: it was 4 × 4, it is now 3 × 2. Open the pair again.",
            result.Error);

        // A changed image A ends the load: B is not decoded for a pair that will not be shown.
        Assert.Equal(decoded.Split(','), loader.Loaded);
    }

    /// <summary>
    /// CR-017, the case the review gave: a pair of FITS in <c>Histogram</c>, file A saved again
    /// from Siril, cropped, under the same name, and B then changed to a PNG. The mode falls to
    /// <c>Linear</c>, so the kept A is decoded again, at its new size, while the canvas was
    /// settled from the size A had when it was opened.
    /// </summary>
    [Fact]
    public async Task R009_AKeptFileWhoseSizeChangedOnDisk_IsRefused_NotShownOnTheOldCanvas()
    {
        var loader = new ChangingLoader("a.fit");
        ImagePair shown = Shown(loader.Probe("a.fit"), loader.Probe("b.fit"), DisplayMode.Histogram);

        ImagePairLoadResult result = await new ImagePairLoader(loader)
            .ReplaceAsync(shown, ImageSide.B, "c.png", mode: DisplayMode.Histogram);

        Assert.Equal(["c.png", "a.fit"], loader.Loaded);
        Assert.False(result.IsSuccess);
        Assert.Equal(
            $"Could not read a.fit.{Environment.NewLine}"
                + "The file has changed on disk: it was 4 × 4, it is now 3 × 2. Open the pair again.",
            result.Error);
    }

    [Fact]
    public async Task R009_ANewFileWhoseSizeChangedSinceItsHeaderWasRead_IsRefused()
    {
        var loader = new ChangingLoader("c.fit");
        ImagePair shown = Shown(loader.Probe("a.fit"), loader.Probe("b.fit"));

        ImagePairLoadResult result = await new ImagePairLoader(loader).ReplaceAsync(shown, ImageSide.B, "c.fit");

        Assert.Equal(["c.fit"], loader.Loaded);
        Assert.False(result.IsSuccess);
        Assert.Equal(
            $"Could not read c.fit.{Environment.NewLine}"
                + "The file has changed on disk: it was 4 × 4, it is now 3 × 2. Open the pair again.",
            result.Error);
    }

    /// <summary>
    /// CR-022 of the review of 2026-11-13. An image decoded before a load failed was held by
    /// nothing, and its memory, outside the managed heap, waited for a collection that nothing
    /// asked for until the next decode: measured on 2026-11-21, 88 MiB for a 5938 x 3888 A. The
    /// result now says whether a decode had begun, for the window to give that memory back; a
    /// failure before any decode leaves nothing to give back.
    /// </summary>
    [Theory]
    [InlineData("probe A", false)]
    [InlineData("probe B", false)]
    [InlineData("sizes", false)]
    [InlineData("decode A", true)]
    [InlineData("decode B", true)]
    [InlineData("size B", true)]
    public async Task R005_AFailedLoad_SaysWhetherADecodeHadBegun(string failing, bool afterDecoding)
    {
        ImagePairLoadResult result = await new ImagePairLoader(new FailingLoader(failing)).LoadAsync("a.png", "b.png");

        Assert.False(result.IsSuccess);
        Assert.False(result.WasDeclined);
        Assert.Equal(afterDecoding, result.FailedAfterDecoding);
    }

    /// <summary>CR-022, for the change of one image (R-009): only the new file is decoded.</summary>
    [Theory]
    [InlineData("probe C", false)]
    [InlineData("decode C", true)]
    public async Task R005_AFailedChange_SaysWhetherADecodeHadBegun(string failing, bool afterDecoding)
    {
        var loader = new FailingLoader(failing);
        ImagePair shown = Shown(loader.Probe("a.png"), loader.Probe("b.png"));

        ImagePairLoadResult result = await new ImagePairLoader(loader).ReplaceAsync(shown, ImageSide.B, "c.png");

        Assert.False(result.IsSuccess);
        Assert.Equal(afterDecoding, result.FailedAfterDecoding);
    }

    /// <summary>
    /// Probes every file as a 4 x 4 image and decodes it as such, but fails one stage of one
    /// file, A for <c>a.png</c>, B for <c>b.png</c>, C for <c>c.png</c>: "probe B" throws at
    /// b.png's probe, "decode B" at its decode, "size B" decodes it at 3 x 2, and "sizes" probes
    /// it at 3 x 2, a pair refused with no one to ask about the padding.
    /// </summary>
    private sealed class FailingLoader(string failing) : IImageLoader
    {
        public ImageInfo Probe(string path)
        {
            if (failing == "probe " + Side(path))
            {
                throw new System.IO.IOException("The header is damaged.");
            }

            return failing == "sizes" && Side(path) == "B"
                ? new ImageInfo(path, 3, 2, 8, ColorChannels.Rgb)
                : new ImageInfo(path, 4, 4, 8, ColorChannels.Rgb);
        }

        public Task<LoadedImage> LoadAsync(
            string path, DisplayMode mode = DisplayMode.Linear, CancellationToken cancellationToken = default)
        {
            if (failing == "decode " + Side(path))
            {
                return Task.FromException<LoadedImage>(new System.IO.IOException("The pixels are damaged."));
            }

            ImageInfo info = failing == "size " + Side(path) ? new ImageInfo(path, 3, 2, 8, ColorChannels.Rgb) : Probe(path);
            var bitmap = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, new byte[4], 4);
            bitmap.Freeze();
            return Task.FromResult(new LoadedImage(info, bitmap, mode));
        }

        private static string Side(string path) => System.IO.Path.GetFileNameWithoutExtension(path).ToUpperInvariant();
    }

    /// <summary>
    /// Probes every file as a 4 x 4 image, a <c>.fit</c> shown as stored and any other not, and
    /// decodes the files named as 3 x 2: files saved again, cropped, after their header was read.
    /// </summary>
    private sealed class ChangingLoader(params string[] changed) : IImageLoader
    {
        public List<string> Loaded { get; } = [];

        public ImageInfo Probe(string path)
        {
            bool stored = path.EndsWith(".fit", StringComparison.Ordinal);
            return new ImageInfo(path, 4, 4, 32, ColorChannels.Rgb, IsFloat: stored, ShownAsStored: stored);
        }

        public Task<LoadedImage> LoadAsync(
            string path, DisplayMode mode = DisplayMode.Linear, CancellationToken cancellationToken = default)
        {
            Loaded.Add(path);
            ImageInfo info = Probe(path);
            if (changed.Contains(path))
            {
                info = info with { PixelWidth = 3, PixelHeight = 2 };
            }

            var bitmap = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, new byte[4], 4);
            bitmap.Freeze();
            return Task.FromResult(new LoadedImage(info, bitmap, mode));
        }
    }

    /// <summary>A pair as if on screen: both images decoded, each a 1 x 1 bitmap, in one mode.</summary>
    private static ImagePair Shown(ImageInfo before, ImageInfo after, DisplayMode mode = DisplayMode.Linear)
    {
        var bitmap = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, new byte[4], 4);
        bitmap.Freeze();
        return new ImagePair(
            new LoadedImage(before, bitmap, mode),
            new LoadedImage(after, bitmap, mode),
            ImagePairValidator.Inspect(before, after));
    }
}
