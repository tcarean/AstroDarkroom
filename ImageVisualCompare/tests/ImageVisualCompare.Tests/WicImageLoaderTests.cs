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
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ImageVisualCompare.Core;
using ImageVisualCompare.Wpf.Imaging;

namespace ImageVisualCompare.Tests;

public class WicImageLoaderTests : IDisposable
{
    private readonly TempImages _images = new();
    private readonly WicImageLoader _loader = new();

    public void Dispose() => _images.Dispose();

    [Theory]
    [InlineData(1, "32-bit float gray")]
    [InlineData(3, "32-bit float RGB")]
    [InlineData(4, "32-bit float RGBA")]
    public async Task R090_AFloatTiff_IsReportedAsFloat(int channels, string expected)
    {
        string path = _images.WriteFloatTiff(
            $"float{channels}.tif", 8, 4, channels, Enumerable.Repeat(0.5f, 8 * 4 * channels).ToArray());

        ImageInfo probed = _loader.Probe(path);
        LoadedImage loaded = await _loader.LoadAsync(path);

        Assert.Equal(expected, probed.FormatDescription);
        Assert.Equal(expected, loaded.Info.FormatDescription);
        Assert.True(loaded.Info.IsFloat);
    }

    [Fact]
    public async Task R091_AFloatTiff_IsShownAsStored_NotAsWicConvertsIt()
    {
        // Two RGB pixels. 0.5 is 32768 of 65535 and shows as 128, as the same value in a FITS
        // does; WIC's own conversion takes float samples for linear light and gave 188.
        float[] samples = [0.5f, 0.25f, 1.0f, float.NaN, -1f, 2f];
        string path = _images.WriteFloatTiff("float.tif", 2, 1, 3, samples);

        LoadedImage loaded = await _loader.LoadAsync(path);
        byte[] bgra = new byte[8];
        loaded.Bitmap.CopyPixels(bgra, 8, 0);

        Assert.Equal(new byte[] { 255, 64, 128, 255, 255, 0, 0, 255 }, bgra);
        Assert.Equal("32-bit float RGB", loaded.Info.FormatDescription);
    }

    /// <summary>
    /// CR-004 of the review of 2026-11-13. WIC names a float RGBA TIFF with associated alpha
    /// <c>Prgba128Float</c>, and its conversion to the straight format divides the colours by
    /// alpha: measured on 2026-11-14, the first pixel loaded as 102, the second as black and the
    /// fourth with its red white.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task R091_AFloatTiffWithAlpha_IsShownAsStored_NotDividedByAlpha(bool associatedAlpha)
    {
        // Four RGBA pixels: half transparent, fully transparent with colours left in it, opaque,
        // and one whose red is above its alpha.
        float[] samples =
        [
            0.2f, 0.2f, 0.2f, 0.5f,
            0.3f, 0.1f, 0.05f, 0.0f,
            0.6f, 0.6f, 0.6f, 1.0f,
            0.3f, 0.2f, 0.1f, 0.25f,
        ];
        string path = _images.WriteFloatTiff("alpha.tif", 4, 1, 4, samples, associatedAlpha);

        ImageInfo probed = _loader.Probe(path);
        LoadedImage loaded = await _loader.LoadAsync(path);
        byte[] bgra = new byte[16];
        loaded.Bitmap.CopyPixels(bgra, 16, 0);

        // 0.2 is 13107 of 65535, level 51; 0.3 is 76, 0.1 is 25, 0.05 is 12; 0.6 is 153.
        Assert.Equal(
            new byte[] { 51, 51, 51, 255, 12, 25, 76, 255, 153, 153, 153, 255, 25, 51, 76, 255 },
            bgra);
        Assert.Equal("32-bit float RGBA", probed.FormatDescription);
        Assert.Equal("32-bit float RGBA", loaded.Info.FormatDescription);
    }

    [Fact]
    public async Task R091_AFloatTiffInZeroTo65535_IsReadSo()
    {
        // Every sample is above 2, so the file counts to 65535 (R-016), and 41200, which is
        // 0.6287 of 65535, shows as 160.
        string path = _images.WriteFloatTiff("float65535.tif", 4, 2, 3, Enumerable.Repeat(41200f, 4 * 2 * 3).ToArray());

        LoadedImage loaded = await _loader.LoadAsync(path);
        byte[] bgra = new byte[4];
        loaded.Bitmap.CopyPixels(new System.Windows.Int32Rect(0, 0, 1, 1), bgra, 4, 0);

        Assert.Equal(new byte[] { 160, 160, 160, 255 }, bgra);
        Assert.Equal("32-bit float RGB (0..65535)", loaded.Info.FormatDescription);
    }

    [Fact]
    public void R010_Loads16BitRgbPng_TheFormatSirilProduces()
    {
        string path = _images.WritePng("rgb48.png", PixelFormats.Rgb48, 64, 48);

        LoadedImage loaded = _loader.Load(path);

        Assert.Equal(16, loaded.Info.BitsPerChannel);
        Assert.Equal(ColorChannels.Rgb, loaded.Info.Channels);
        Assert.Equal("16-bit RGB", loaded.Info.FormatDescription);
        Assert.Equal(64, loaded.Info.PixelWidth);
        Assert.Equal(48, loaded.Info.PixelHeight);
    }

    [Theory]
    [InlineData("rgb24.png", 8, ColorChannels.Rgb)]
    [InlineData("gray8.png", 8, ColorChannels.Gray)]
    [InlineData("gray16.png", 16, ColorChannels.Gray)]
    [InlineData("bgra32.png", 8, ColorChannels.Rgba)]
    [InlineData("indexed8.png", 8, ColorChannels.Indexed)]
    public void R011_ReportsWhateverFormatTheFileTurnsOutToHave(string name, int bits, ColorChannels channels)
    {
        PixelFormat format = name switch
        {
            "rgb24.png" => PixelFormats.Bgr24,
            "gray8.png" => PixelFormats.Gray8,
            "gray16.png" => PixelFormats.Gray16,
            "bgra32.png" => PixelFormats.Bgra32,
            _ => PixelFormats.Indexed8,
        };
        string path = _images.WritePng(name, format, 32, 32);

        ImageInfo info = _loader.Load(path).Info;

        Assert.Equal(bits, info.BitsPerChannel);
        Assert.Equal(channels, info.Channels);
    }

    [Fact]
    public void R010_EveryFormatIsNormalisedToFrozenBgra32()
    {
        string sixteenBit = _images.WritePng("a.png", PixelFormats.Rgb48, 32, 32);
        string eightBit = _images.WritePng("b.png", PixelFormats.Bgr24, 32, 32);

        foreach (string path in new[] { sixteenBit, eightBit })
        {
            BitmapSource bitmap = _loader.Load(path).Bitmap;

            Assert.Equal(PixelFormats.Bgra32, bitmap.Format);
            Assert.True(bitmap.IsFrozen, "the UI thread has to be able to use a bitmap decoded on a worker");
        }
    }

    /// <summary>
    /// CR-005 of the review of 2026-11-13. The file's alpha was kept, so a half-transparent pixel
    /// holding 200 was drawn at 100 over the black backdrop while the read-out said 200; a float
    /// TIFF of the same picture was drawn opaque. Now every image is opaque (ADR 0054).
    /// </summary>
    [Fact]
    public void R010_ATransparentPixel_IsLoadedOpaque_WithItsStoredColours()
    {
        // Blue, green, red, alpha: half transparent, fully transparent with colours left in it,
        // opaque, a quarter opaque.
        byte[] eight = [200, 200, 200, 128, 30, 20, 10, 0, 0, 0, 255, 255, 150, 100, 50, 64];

        // The same four pixels at 16 bits, red first, each value 257 times its 8-bit one, which
        // has that 8-bit value as its high byte.
        ushort[] sixteen = [.. new[] { 200, 200, 200, 128, 10, 20, 30, 0, 255, 0, 0, 255, 50, 100, 150, 64 }.Select(v => (ushort)(v * 257))];

        // And as four palette entries with their own alphas.
        var palette = new BitmapPalette(
        [
            Color.FromArgb(128, 200, 200, 200), Color.FromArgb(0, 10, 20, 30),
            Color.FromArgb(255, 255, 0, 0), Color.FromArgb(64, 50, 100, 150),
        ]);

        (string Path, string Format)[] files =
        [
            (_images.WritePng("rgba8.png", PixelFormats.Bgra32, 4, 1, eight), "8-bit RGBA"),
            (_images.WritePng("rgba16.png", PixelFormats.Rgba64, 4, 1, sixteen), "16-bit RGBA"),
            (_images.WritePng("indexed.png", PixelFormats.Indexed8, 4, 1, new byte[] { 0, 1, 2, 3 }, palette), "4-bit indexed"),
        ];

        foreach ((string path, string format) in files)
        {
            LoadedImage loaded = _loader.Load(path);
            byte[] bgra = new byte[16];
            loaded.Bitmap.CopyPixels(bgra, 16, 0);

            Assert.Equal(
                new byte[] { 200, 200, 200, 255, 30, 20, 10, 255, 0, 0, 255, 255, 150, 100, 50, 255 },
                bgra);
            Assert.Equal(PixelFormats.Bgra32, loaded.Bitmap.Format);

            // What the file was is still said as it was (R-011).
            Assert.Equal(format, loaded.Info.FormatDescription);
        }
    }

    /// <summary>
    /// The 16-bit samples of an RGBA file are reduced as those of an RGB one are, to their high
    /// byte (R-015), on the way that drops the alpha too: a sample of 511 is 1, as in a FITS,
    /// not 2. The review of the CR-005 fix asked for it: the values of the test above are all
    /// 257 times a byte, which any rule reduces alike.
    /// </summary>
    [Fact]
    public void R010_ASixteenBitRgbaFile_KeepsTheHighByteOfEachColour_WhateverItsAlpha()
    {
        const int Width = 64;
        const int Height = 48;
        var random = new Random(20261114);
        ushort[] rgba = new ushort[Width * Height * 4];
        for (int i = 0; i < rgba.Length; i++)
        {
            // Every alpha from none to full, the edge values among them.
            rgba[i] = i % 4 == 3 && i % 3 == 0 ? (ushort)65535 : (ushort)random.Next(65536);
        }

        rgba[0] = 511;
        rgba[1] = 255;
        rgba[2] = 256;
        string path = _images.WritePng("rgba16-random.png", PixelFormats.Rgba64, Width, Height, rgba);

        byte[] bgra = new byte[Width * Height * 4];
        _loader.Load(path).Bitmap.CopyPixels(bgra, Width * 4, 0);

        byte[] expected = new byte[bgra.Length];
        for (int pixel = 0; pixel < Width * Height; pixel++)
        {
            expected[(pixel * 4) + 0] = (byte)(rgba[(pixel * 4) + 2] >> 8);
            expected[(pixel * 4) + 1] = (byte)(rgba[(pixel * 4) + 1] >> 8);
            expected[(pixel * 4) + 2] = (byte)(rgba[(pixel * 4) + 0] >> 8);
            expected[(pixel * 4) + 3] = 255;
        }

        Assert.Equal(expected, bgra);
    }

    [Theory]
    [InlineData("Rgb48")]
    [InlineData("Bgr24")]
    [InlineData("Gray16")]
    [InlineData("Gray8")]
    [InlineData("Indexed8")]
    public void R010_AFileWithoutAlpha_LoadsToTheBytesWicConvertsItTo(string formatName)
    {
        PixelFormat format = (PixelFormat)typeof(PixelFormats).GetProperty(formatName)!.GetValue(null)!;
        string path = _images.WritePng(formatName + ".png", format, 16, 8);

        byte[] expected = new byte[16 * 8 * 4];
        using (FileStream stream = File.OpenRead(path))
        {
            BitmapFrame frame = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.None).Frames[0];
            new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0).CopyPixels(expected, 16 * 4, 0);
        }

        byte[] loaded = new byte[expected.Length];
        _loader.Load(path).Bitmap.CopyPixels(loaded, 16 * 4, 0);

        Assert.Equal(expected, loaded);
    }

    [Fact]
    public void R010_ReadsTiffToo()
    {
        string path = _images.WriteTiff("stack.tiff", PixelFormats.Rgb48, 40, 30);

        LoadedImage loaded = _loader.Load(path);

        Assert.Equal("16-bit RGB", loaded.Info.FormatDescription);
        Assert.Equal(40, loaded.Info.PixelWidth);
    }

    // A cleanup item of the review of 2026-11-13: Bgr565 was reported as 5 bits a channel,
    // where green has 6. A 16-bit BMP is the file WIC decodes to it, through "All files".
    [Theory]
    [InlineData(0xF800, 0x07E0, 0x001F, "5/6/5-bit RGB")]
    [InlineData(0x7C00, 0x03E0, 0x001F, "5-bit RGB")]
    public void R011_A16BitBmp_IsReportedByTheBitsOfEachChannel(int red, int green, int blue, string expected)
    {
        string path = _images.WriteBytes($"rgb{expected[0]}{expected[2]}.bmp", SixteenBitBmp(red, green, blue));

        Assert.Equal(expected, _loader.Probe(path).FormatDescription);
        Assert.Equal(expected, _loader.Load(path).Info.FormatDescription);
    }

    /// <summary>
    /// Found by the review of the branch that reports gray and alpha (2026-11-24): the PNG's
    /// colour type is read from the file the decoder holds. A <c>FileStream</c> hands WIC its
    /// handle, and a read through the stream moves the handle's pointer, which resetting
    /// <c>Position</c> does not move back; every RGBA PNG takes that read. A file larger than the
    /// stream's 64 KB buffer must still decode to what the same bytes decode to from memory.
    /// </summary>
    [Fact]
    public void R011_ALargeRgbaPng_DecodesAsTheSameBytesDoFromMemory()
    {
        string path = _images.WritePng("large-rgba.png", PixelFormats.Bgra32, 512, 512);
        Assert.True(new FileInfo(path).Length > 64 * 1024, "the file fits the stream's buffer");

        byte[] loaded = new byte[512 * 512 * 4];
        _loader.Load(path).Bitmap.CopyPixels(loaded, 512 * 4, 0);

        BitmapFrame frame = BitmapDecoder.Create(
            new MemoryStream(File.ReadAllBytes(path)), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        var opaque = new FormatConvertedBitmap(new FormatConvertedBitmap(frame, PixelFormats.Bgr32, null, 0), PixelFormats.Bgra32, null, 0);
        byte[] expected = new byte[512 * 512 * 4];
        opaque.CopyPixels(expected, 512 * 4, 0);

        Assert.Equal(expected, loaded);
    }

    [Theory]
    [InlineData("png", 8, "8-bit gray + alpha")]
    [InlineData("png", 16, "16-bit gray + alpha")]
    [InlineData("tif", 8, "8-bit gray + alpha")]
    [InlineData("tif", 16, "16-bit gray + alpha")]
    public void R011_AGrayAndAlphaFile_IsReportedAsGrayPlusAlpha_NotAsTheRgbaWicDecodesItTo(string extension, int bits, string expected)
    {
        string name = $"gray-alpha-{bits}.{extension}";
        string path = extension == "png" ? _images.WriteGrayAlphaPng(name, bits) : _images.WriteGrayAlphaTiff(name, bits);

        Assert.Equal(expected, _loader.Probe(path).FormatDescription);
        Assert.Equal(expected, _loader.Load(path).Info.FormatDescription);
    }

    /// <summary>
    /// A BMP of 2 × 2 pixels at 16 bits, its channels laid out by the three masks
    /// (<c>BI_BITFIELDS</c>), every pixel white.
    /// </summary>
    private static byte[] SixteenBitBmp(int red, int green, int blue)
    {
        const int offset = 14 + 40 + 12;
        const int pixels = 2 * 2 * 2;
        var bmp = new List<byte>();
        void Add(int value, int bytes)
        {
            for (int i = 0; i < bytes; i++)
            {
                bmp.Add((byte)(value >> (8 * i)));
            }
        }

        bmp.Add((byte)'B');
        bmp.Add((byte)'M');
        Add(offset + pixels, 4);
        Add(0, 4);
        Add(offset, 4);
        Add(40, 4);     // BITMAPINFOHEADER
        Add(2, 4);      // width
        Add(2, 4);      // height, bottom-up
        Add(1, 2);      // planes
        Add(16, 2);     // bits a pixel
        Add(3, 4);      // BI_BITFIELDS
        Add(pixels, 4);
        Add(2835, 4);
        Add(2835, 4);
        Add(0, 4);
        Add(0, 4);
        Add(red, 4);
        Add(green, 4);
        Add(blue, 4);
        for (int i = 0; i < 4; i++)
        {
            Add(red | green | blue, 2);
        }

        return [.. bmp];
    }

    [Fact]
    public void R011_Probe_ReportsTheSameThingAsAFullLoad()
    {
        string path = _images.WritePng("probe.png", PixelFormats.Rgb48, 128, 64);

        ImageInfo probed = _loader.Probe(path);
        ImageInfo loaded = _loader.Load(path).Info;

        Assert.Equal(loaded, probed);
    }

    [Fact]
    public void R010_LoadingLeavesTheFileUnlocked()
    {
        string path = _images.WritePng("unlocked.png", PixelFormats.Bgr24, 32, 32);

        _loader.Load(path);

        // The stream is closed before Load returns, so nothing stops the user replacing the
        // file and opening it again.
        System.IO.File.Delete(path);
    }

    [Fact]
    public async Task R010_LoadAsync_ProducesTheSameResultOffTheCallingThread()
    {
        string path = _images.WritePng("async.png", PixelFormats.Rgb48, 32, 32);

        LoadedImage loaded = await _loader.LoadAsync(path);

        Assert.True(loaded.Bitmap.IsFrozen);
        Assert.Equal(32, loaded.Info.PixelWidth);
    }

    [Fact]
    public async Task R110_AFloatTiff_IsShownAsStored_AndAnIntegerPngIsNot()
    {
        string tiff = _images.WriteFloatTiff("stored.tif", 2, 1, 1, [0.5f, 0.25f]);
        string png = _images.WritePng("rgb48-stored.png", PixelFormats.Rgb48, 4, 4);

        Assert.True(_loader.Probe(tiff).ShownAsStored);
        Assert.True((await _loader.LoadAsync(tiff)).Info.ShownAsStored);
        Assert.False(_loader.Probe(png).ShownAsStored);
        Assert.False((await _loader.LoadAsync(png)).Info.ShownAsStored);
    }

    [Fact]
    public async Task R110_AnIntegerPng_IsLinearWhateverModeIsAsked()
    {
        string png = _images.WritePng("linear.png", PixelFormats.Rgb48, 4, 4);

        LoadedImage linear = await _loader.LoadAsync(png);
        LoadedImage asked = await _loader.LoadAsync(png, DisplayMode.Histogram);

        Assert.Equal(DisplayMode.Linear, asked.Mode);
        byte[] expected = new byte[64];
        byte[] got = new byte[64];
        linear.Bitmap.CopyPixels(expected, 16, 0);
        asked.Bitmap.CopyPixels(got, 16, 0);
        Assert.Equal(expected, got);
    }

    [Fact]
    public async Task R111_AFloatTiff_IsEqualisedPerChannel_AsAFitsIs()
    {
        // 4 x 1 RGB: red 1, 2, 2, 3 of 65535 (64, 191, 191, 255); green all 3 (255); blue
        // 0, 0, 0, 9 (0, 0, 0, 64): the same bytes the FITS of these samples gives.
        float[] samples =
        [
            1 / 65535f, 3 / 65535f, 0, 2 / 65535f, 3 / 65535f, 0, 2 / 65535f, 3 / 65535f, 0, 3 / 65535f, 3 / 65535f, 9 / 65535f,
        ];
        string path = _images.WriteFloatTiff("histogram.tif", 4, 1, 3, samples);

        LoadedImage loaded = await _loader.LoadAsync(path, DisplayMode.Histogram);
        byte[] bgra = new byte[16];
        loaded.Bitmap.CopyPixels(bgra, 16, 0);

        Assert.Equal(new byte[] { 0, 255, 64, 255, 0, 255, 191, 255, 0, 255, 191, 255, 64, 255, 255, 255 }, bgra);
        Assert.Equal(DisplayMode.Histogram, loaded.Mode);
    }

    [Fact]
    public async Task R112_AGrayFloatTiffInZeroTo65535_IsColouredOnThatScale()
    {
        // 10, 20, 20, 30 count to 65535 (every sample above 2) and equalise as 1, 2, 2, 3 do.
        string path = _images.WriteFloatTiff("rainbow.tif", 4, 1, 1, [10f, 20f, 20f, 30f]);

        LoadedImage loaded = await _loader.LoadAsync(path, DisplayMode.FalseColours);
        byte[] bgra = new byte[16];
        loaded.Bitmap.CopyPixels(bgra, 16, 0);

        (byte r, byte g, byte b) = CoreReferences.Colour(64);
        Assert.Equal(new byte[] { b, g, r, 255 }, bgra[..4]);
        (r, g, b) = CoreReferences.Colour(255);
        Assert.Equal(new byte[] { b, g, r, 255 }, bgra[12..16]);
        Assert.Equal("32-bit float gray (0..65535)", loaded.Info.FormatDescription);
    }

    [Fact]
    public async Task R112_AnRgbFloatTiff_IsColouredByTheMeanOfItsPlanes()
    {
        // Per pixel (R, G, B) of 65535: (1,1,1), (2,2,3), (2,3,3), (3,3,3): the means 1, 2, 3, 3
        // of R-112's rounding equalise to 64, 128, 255, 255, as the FITS of these samples does.
        float[] samples =
        [
            1 / 65535f, 1 / 65535f, 1 / 65535f, 2 / 65535f, 2 / 65535f, 3 / 65535f,
            2 / 65535f, 3 / 65535f, 3 / 65535f, 3 / 65535f, 3 / 65535f, 3 / 65535f,
        ];
        string path = _images.WriteFloatTiff("rainbow-rgb.tif", 4, 1, 3, samples);

        LoadedImage loaded = await _loader.LoadAsync(path, DisplayMode.FalseColours);
        byte[] bgra = new byte[16];
        loaded.Bitmap.CopyPixels(bgra, 16, 0);

        foreach ((int pixel, byte level) in new[] { (0, (byte)64), (1, (byte)128), (2, (byte)255), (3, (byte)255) })
        {
            (byte r, byte g, byte b) = CoreReferences.Colour(level);
            Assert.Equal(new byte[] { b, g, r, 255 }, bgra[(pixel * 4)..((pixel * 4) + 4)]);
        }
    }

    [Fact]
    public async Task R111_AGrayFloatTiff_IsEqualisedOnAllThreeChannels()
    {
        string path = _images.WriteFloatTiff("histogram-gray.tif", 4, 1, 1, [1 / 65535f, 2 / 65535f, 2 / 65535f, 3 / 65535f]);

        LoadedImage loaded = await _loader.LoadAsync(path, DisplayMode.Histogram);
        byte[] bgra = new byte[16];
        loaded.Bitmap.CopyPixels(bgra, 16, 0);

        Assert.Equal(new byte[] { 64, 64, 64, 255, 191, 191, 191, 255, 191, 191, 191, 255, 255, 255, 255, 255 }, bgra);
    }
}
