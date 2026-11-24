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
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ImageVisualCompare.Core;
using ImageVisualCompare.Wpf.Logging;
using NLog;

namespace ImageVisualCompare.Wpf.Imaging;

/// <summary>
/// Decodes through the Windows Imaging Component — the same codec WPF uses internally,
/// which is why the result reaches the <c>Image</c> control without an intermediate copy.
///
/// Nothing downstream branches on bit depth or channel layout: WIC is asked for the file
/// exactly as it was written, the format is recorded for the status bar, and then everything
/// is converted to Bgra32, opaque: a file's transparency is not shown (ADR 0054). A 16-bit PNG
/// from Siril, an 8-bit screenshot and a palettised image all arrive at the same place. The one exception is floating-point samples, as in the
/// 32-bit TIFF exports of Siril and GraXpert: WIC's conversion to levels takes them for linear
/// light and brightens them, so they are shown as stored, as a FITS of the same samples is
/// (ADR 0035).
///
/// WIC fails some files with exception types of its own, which <see cref="ImagePairLoader"/>
/// does not take for a failure of the file: <see cref="OverflowException"/> when it sets aside
/// the pixels of an image too large for it, and <see cref="COMException"/> when a codec rejects
/// a damaged file, as Windows' WebP, HEIC and AVIF codecs do, at the probe or at the decode.
/// This loader turns them into a <see cref="NotSupportedException"/> and a
/// <see cref="FileFormatException"/>, which become a message (ADR 0031).
/// </summary>
public sealed class WicImageLoader : IImageLoader
{
    /// <summary>What WIC made of a file, in the diagnostic log (R-121).</summary>
    private static readonly Logger Log = LogManager.GetLogger(Loggers.Wic);

    /// <inheritdoc/>
    public ImageInfo Probe(string path)
    {
        using FileStream stream = OpenRead(path);

        try
        {
            // DelayCreation reads the header and stops there, so this costs nothing even on a
            // 108 MB file.
            BitmapFrame frame = CreateDecoder(stream, BitmapCreateOptions.DelayCreation).Frames[0];
            ImageInfo info = Describe(path, frame, stream);
            LogFrame("probed", frame, info);
            return info;
        }
        catch (COMException ex)
        {
            throw Rejected(ex);
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// On <see cref="DecodeThread"/>: a float file is written into a bitmap row band by row band,
    /// and the thread that writes a bitmap must answer window messages (R-082).
    /// </remarks>
    public Task<LoadedImage> LoadAsync(
        string path, DisplayMode mode = DisplayMode.Linear, CancellationToken cancellationToken = default) =>
        DecodeThread.RunAsync(() => Load(path, mode, cancellationToken), cancellationToken);

    /// <summary>
    /// Decodes the full image on the calling thread: the file's own format first, reported as
    /// it is, then converted to Bgra32 with alpha 255 and frozen, float samples as stored (see
    /// the class summary). The file is closed again before this returns. A file that cannot be read or
    /// decoded throws an exception of a type <see cref="ImagePairLoader"/> turns into a message,
    /// WIC's own failures included.
    /// </summary>
    /// <param name="path">The file; what it holds, not its name, says what it is.</param>
    /// <param name="mode">
    /// How the samples become pixels: honoured for float samples, which are shown as stored;
    /// every other format is <see cref="DisplayMode.Linear"/> through WIC's conversion (R-110).
    /// </param>
    /// <param name="cancellationToken">
    /// Looked at before each band of rows of float samples; a stopped load throws
    /// <see cref="OperationCanceledException"/>. Any other format WIC converts in one call that
    /// does not look at it.
    /// </param>
    /// <returns>The frozen Bgra32 pixels, and what the file was.</returns>
    public LoadedImage Load(string path, DisplayMode mode = DisplayMode.Linear, CancellationToken cancellationToken = default)
    {
        using FileStream stream = OpenRead(path);

        try
        {
            // PreservePixelFormat stops WIC from quietly converting on the way in, so the format
            // reported to the user is the one the file really has.
            BitmapFrame frame = CreateDecoder(stream, BitmapCreateOptions.PreservePixelFormat).Frames[0];
            ImageInfo info = Describe(path, frame, stream);
            LogFrame("decoding", frame, info);

            if (info.ShownAsStored)
            {
                return LoadFloat(frame, info, mode, cancellationToken);
            }

            BitmapSource converted = Opaque(frame);

            // The conversion above is lazy. Realise makes the pixels now, while the file stream
            // is still open, and Freeze makes the result usable from the UI thread even though
            // the decode happened on a worker.
            CachedBitmap bitmap = Realise(converted, info);
            bitmap.Freeze();

            return new LoadedImage(info, bitmap);
        }
        catch (COMException ex)
        {
            throw Rejected(ex);
        }
    }

    /// <summary>
    /// Converts a frame of integer samples to Bgra32 with every alpha 255, lazily: through Bgr32,
    /// which has no alpha, so the colours come as WIC decodes them, not multiplied by the file's
    /// alpha, and the conversion on to Bgra32 writes 255 (R-010, ADR 0054). A file without alpha
    /// comes out byte for byte as the direct conversion gave it (the R-010 tests, on whole small
    /// images of five formats), in the same time and memory (measured on the three real files,
    /// 2026-11-14).
    /// </summary>
    /// <param name="frame">The decoded frame, in the file's own pixel format.</param>
    /// <returns>The frame as Bgra32, opaque; nothing is decoded until it is realised.</returns>
    private static BitmapSource Opaque(BitmapSource frame) =>
        new FormatConvertedBitmap(
            new FormatConvertedBitmap(frame, PixelFormats.Bgr32, null, 0), PixelFormats.Bgra32, null, 0);

    /// <summary>
    /// Decodes and converts the pixels into memory, with <see cref="BitmapCacheOption.OnLoad"/>.
    /// An image too large for WIC fails here with an <see cref="OverflowException"/> (a PNG
    /// whose header says 40000 x 30000 does, measured on 2026-10-22), which is said as a
    /// message instead.
    /// </summary>
    /// <param name="converted">The frame, converted to Bgra32 lazily.</param>
    /// <param name="info">What the file is; its size goes into the message.</param>
    /// <returns>The pixels in memory, not yet frozen.</returns>
    /// <exception cref="NotSupportedException">The image is too large for WIC to hold.</exception>
    private static CachedBitmap Realise(BitmapSource converted, ImageInfo info)
    {
        try
        {
            return new CachedBitmap(converted, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        }
        catch (OverflowException ex)
        {
            throw TooLarge(info, ex);
        }
    }

    /// <summary>
    /// Decodes floating-point samples as a FITS of the same samples is shown: as stored, through
    /// <see cref="FloatSamples"/>, read as 0 to 1, and once more as 0 to 65535 when
    /// <see cref="FitsScale.IsRescaled"/> finds the image counts so (ADR 0035), and rendered in
    /// the mode asked for (ADR 0040). The colours are the file's own whatever its alpha: a
    /// fourth sample is not read, and colours stored multiplied by an associated alpha are not
    /// divided by it (R-091).
    /// </summary>
    /// <param name="frame">The decoded frame, in its own float format.</param>
    /// <param name="info">
    /// What the file is, float, gray, RGB or RGBA; the range is added here.
    /// </param>
    /// <param name="mode">How the samples become pixels; every mode is honoured.</param>
    /// <param name="cancellationToken">
    /// Looked at before each band of rows; a stopped load throws
    /// <see cref="OperationCanceledException"/>.
    /// </param>
    /// <returns>
    /// The frozen Bgra32 pixels, and what the file was, with the range its values were read in.
    /// </returns>
    private static LoadedImage LoadFloat(
        BitmapFrame frame, ImageInfo info, DisplayMode mode, CancellationToken cancellationToken)
    {
        bool gray = info.Channels == ColorChannels.Gray;

        // Between float formats of the same kind of alpha WIC copies the values; its conversion to
        // levels takes them for light, and the one from associated (premultiplied) alpha to
        // straight divides the colours by alpha (measured on 2026-11-14: a stored 0.2 at alpha
        // 0.5 came back 0.4). So a premultiplied frame is asked for as it is, and its colours
        // arrive as stored (R-091). Colour comes four floats a pixel, the fourth not read.
        PixelFormat target = gray ? PixelFormats.Gray32Float
            : frame.Format == PixelFormats.Prgba128Float ? PixelFormats.Prgba128Float
            : info.Channels == ColorChannels.Rgba ? PixelFormats.Rgba128Float
            : PixelFormats.Rgb128Float;
        var floats = new FormatConvertedBitmap(frame, target, null, 0);

        WriteableBitmap bitmap = Bitmaps.Create(info.PixelWidth, info.PixelHeight, fits: false);
        var renderer = new DisplayRenderer(mode, info.PixelWidth, gray ? 1 : 3);
        double fullScale = FitsScale.FullScale(-32);
        long samples = (long)info.PixelWidth * info.PixelHeight * (gray ? 1 : 3);
        string? valueRange = null;

        // As for a float FITS: whether the samples count in 0 to 1 or in 0 to 65535 is known only
        // once all of them have been seen, so the rare image in 0 to 65535 is decoded twice; a
        // mode that equalises counts every sample before it renders any, as the FITS loader does.
        long above;
        if (renderer.NeedsCount)
        {
            above = Pass(floats, gray, renderer, fullScale, bitmap: null, cancellationToken);
            if (FitsScale.IsRescaled(-32, above, samples))
            {
                fullScale = FitsScale.FullScale(-32, rescaled: true);
                valueRange = FitsScale.SixteenBitRange;
                renderer.ClearCounts();
                Pass(floats, gray, renderer, fullScale, bitmap: null, cancellationToken);
            }

            renderer.Prepare();
            Pass(floats, gray, renderer, fullScale, bitmap, cancellationToken);
        }
        else
        {
            above = Pass(floats, gray, renderer, fullScale, bitmap, cancellationToken);
            if (FitsScale.IsRescaled(-32, above, samples))
            {
                Pass(floats, gray, renderer, FitsScale.FullScale(-32, rescaled: true), bitmap, cancellationToken);
                valueRange = FitsScale.SixteenBitRange;
            }
        }

        Log.Debug(info.Path + ": " + LogText.FloatRange(above, samples, rescaled: valueRange is not null));
        bitmap.Freeze();
        return new LoadedImage(info with { ValueRange = valueRange }, bitmap, mode);
    }

    /// <summary>
    /// Writes what WIC made of a file, at <c>Debug</c>, the facts behind <see cref="ImageInfo"/>:
    /// its decoder, its pixel format as WPF names it, or <c>unnamed</c>, its bits per pixel, its
    /// size, for a TIFF the three tags <see cref="FloatSamplesOf"/> decides on, and how many
    /// colour profiles it carries.
    /// </summary>
    /// <param name="stage">What is being done to the file: <c>probed</c> or <c>decoding</c>.</param>
    /// <param name="frame">The file's first frame, in its own pixel format.</param>
    /// <param name="info">What <see cref="Describe"/> made of the frame; its path is written.</param>
    private static void LogFrame(string stage, BitmapFrame frame, ImageInfo info)
    {
        if (Log.IsDebugEnabled)
        {
            // WPF names the formats it knows; any other, such as the 96 bpp float RGB that Siril
            // and GraXpert write, comes back as its Default, which is no format at all.
            string format = frame.Format.ToString();
            Log.Debug(stage + " " + info.Path + ": decoder=" + (frame.Decoder?.GetType().Name ?? "none")
                + " format=" + (format == "Default" ? "unnamed" : format) + " bpp=" + LogText.Int(frame.Format.BitsPerPixel)
                + " " + LogText.Size(frame.PixelWidth, frame.PixelHeight) + TiffSampleTags(frame)
                + " profiles=" + ColourProfiles(frame));
        }
    }

    /// <summary>
    /// Reads, for the log, a TIFF's SampleFormat, BitsPerSample and SamplesPerPixel, the tags that
    /// say what its samples are when WPF has no name for its format. A query that fails is written
    /// as such: the log never changes what the load does.
    /// </summary>
    /// <param name="frame">The file's first frame.</param>
    /// <returns>
    /// The three tags with a leading space, <c> SampleFormat=3 BitsPerSample=32 SamplesPerPixel=3</c>,
    /// each <c>none</c> when the file lacks it; empty for a file that is not a TIFF.
    /// </returns>
    private static string TiffSampleTags(BitmapFrame frame)
    {
        if (frame.Decoder is not TiffBitmapDecoder)
        {
            return string.Empty;
        }

        try
        {
            if (frame.Metadata is not BitmapMetadata tags)
            {
                return " tags=none";
            }

            return " SampleFormat=" + Number(tags.GetQuery("/ifd/{ushort=339}"))
                + " BitsPerSample=" + Number(tags.GetQuery("/ifd/{ushort=258}"))
                + " SamplesPerPixel=" + Number(tags.GetQuery("/ifd/{ushort=277}"));
        }
        catch (Exception)
        {
            // Every exception, on purpose: these reads are the log's alone, and WPF turns WIC's
            // errors into several types; one escaping here would refuse a file that opens.
            return " tags=unreadable";
        }

        static string Number(object? value) => FirstNumber(value) is { } number ? LogText.Int(number) : "none";
    }

    /// <summary>
    /// Counts, for the log, the colour profiles a frame carries: a profile in one file of a pair
    /// and not in the other is a lead when the two look different on screen.
    /// </summary>
    /// <param name="frame">The file's first frame.</param>
    /// <returns>The count, <c>0</c> when there is none, or <c>?</c> when the codec cannot say.</returns>
    private static string ColourProfiles(BitmapFrame frame)
    {
        try
        {
            return LogText.Int(frame.ColorContexts?.Count ?? 0);
        }
        catch (Exception)
        {
            // Every exception, on purpose, as for the TIFF tags: the read is the log's alone.
            return "?";
        }
    }

    /// <summary>
    /// One pass over every row of float samples, a band of rows at a time: each row brought to
    /// sixteen bits by <see cref="FloatSamples.ToSixteenBit"/> and either counted towards the
    /// renderer's histograms or rendered into the bitmap.
    /// </summary>
    /// <param name="floats">
    /// The frame converted to a float format: one float a pixel when <paramref name="gray"/>,
    /// otherwise four.
    /// </param>
    /// <param name="gray">True for one float a pixel.</param>
    /// <param name="renderer">Counts or renders the rows, in the mode asked for.</param>
    /// <param name="fullScale">
    /// The value shown as white (<see cref="FitsScale.FullScale"/>).
    /// </param>
    /// <param name="bitmap">
    /// Receives the rows, the image's size, Bgra32, not yet frozen; null for a pass that only
    /// counts.
    /// </param>
    /// <param name="cancellationToken">
    /// Looked at before each band; a stopped pass throws
    /// <see cref="OperationCanceledException"/>.
    /// </param>
    /// <returns>How many samples count towards the rescale.</returns>
    private static long Pass(
        BitmapSource floats,
        bool gray,
        DisplayRenderer renderer,
        double fullScale,
        WriteableBitmap? bitmap,
        CancellationToken cancellationToken)
    {
        int width = floats.PixelWidth;
        int height = floats.PixelHeight;
        int floatsPerRow = width * (gray ? 1 : 4);

        // A band at a time keeps the floats held to a few megabytes; the whole of a 6016 x 4016
        // RGB image as floats would be 386 MB.
        int bandRows = Math.Max(1, BandFloats / floatsPerRow);
        float[] band = new float[bandRows * floatsPerRow];
        ushort[] planesRow = new ushort[width * (gray ? 1 : 3)];
        int stride = width * 4;
        byte[] levels = new byte[bandRows * stride];
        long above = 0;

        for (int top = 0; top < height; top += bandRows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int rows = Math.Min(bandRows, height - top);
            floats.CopyPixels(new Int32Rect(0, top, width, rows), band, floatsPerRow * sizeof(float), 0);
            for (int y = 0; y < rows; y++)
            {
                above += FloatSamples.ToSixteenBit(band.AsSpan(y * floatsPerRow, floatsPerRow), gray, planesRow, fullScale);
                if (bitmap is null)
                {
                    renderer.Count(planesRow);
                }
                else
                {
                    renderer.Render(planesRow, levels.AsSpan(y * stride, stride));
                }
            }

            // The band is already in one buffer, so it goes to the bitmap in one write.
            // FitsImageLoader writes a row a write; neither was measured against the other.
            bitmap?.WritePixels(new Int32Rect(0, top, width, rows), levels, stride, 0);
        }

        return above;
    }

    /// <summary>The floats a band of rows holds at most, 8 MB of them.</summary>
    private const int BandFloats = 2 * 1024 * 1024;

    /// <summary>
    /// Makes the refusal for an image too large for WIC to hold, through
    /// <see cref="Bitmaps.TooLarge"/>, in the general wording.
    /// </summary>
    /// <param name="info">What the file is; its size is named in the message.</param>
    /// <param name="ex">The exception WIC threw.</param>
    /// <returns>The exception to throw; its message is what the user reads.</returns>
    private static NotSupportedException TooLarge(ImageInfo info, Exception ex) =>
        Bitmaps.TooLarge(info.PixelWidth, info.PixelHeight, fits: false, ex);

    /// <summary>
    /// Makes the refusal for a file a codec rejected with an error of its own, in a type the pair
    /// loader turns into a message.
    /// </summary>
    /// <param name="ex">
    /// The codec's exception; its message says what is wrong with the file.
    /// </param>
    /// <returns>
    /// The exception to throw, with the codec's message and the codec's exception inside.
    /// </returns>
    private static FileFormatException Rejected(COMException ex) => new(ex.Message, ex);

    /// <summary>
    /// Opens a file to be read from start to end, sharing it with other readers. A float TIFF's
    /// load reads the one stream through up to three times (<see cref="LoadFloat"/>), so the
    /// sequential-scan hint holds for each pass, not for the whole load.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>The open stream, with a 64 KB buffer.</returns>
    private static FileStream OpenRead(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 1 << 16, FileOptions.SequentialScan);

    /// <summary>Asks WIC for a decoder of whatever format the stream holds.</summary>
    /// <param name="stream">The open file, at its start.</param>
    /// <param name="options">
    /// <see cref="BitmapCreateOptions.DelayCreation"/> to read the header only,
    /// <see cref="BitmapCreateOptions.PreservePixelFormat"/> to decode the pixels as stored.
    /// </param>
    /// <returns>The decoder, caching nothing; its first frame is the image.</returns>
    private static BitmapDecoder CreateDecoder(Stream stream, BitmapCreateOptions options) =>
        BitmapDecoder.Create(stream, options, BitmapCacheOption.None);

    /// <summary>Says what a frame is, for the status bar.</summary>
    /// <param name="path">The file the frame came from.</param>
    /// <param name="frame">
    /// The first frame, probed or decoded, in the file's own pixel format.
    /// </param>
    /// <param name="stream">
    /// The file, which the frame's decoder reads; a PNG's colour type is read from it and its
    /// position put back.
    /// </param>
    /// <returns>
    /// The frame's size, and its depth and channels: for float samples as
    /// <see cref="FloatSamplesOf"/> reads them, with <see cref="ImageInfo.IsFloat"/>; for any
    /// other format as <see cref="Classify"/> does, but gray and alpha for a file that stores
    /// them (<see cref="StoresGrayAndAlpha"/>).
    /// </returns>
    private static ImageInfo Describe(string path, BitmapFrame frame, Stream stream)
    {
        if (FloatSamplesOf(frame) is { } floats)
        {
            return new ImageInfo(
                path, frame.PixelWidth, frame.PixelHeight, floats.BitsPerChannel, floats.Channels, IsFloat: true, ShownAsStored: true);
        }

        (int bitsPerChannel, ColorChannels channels) = Classify(frame.Format);
        if (channels == ColorChannels.Rgba && StoresGrayAndAlpha(frame, stream))
        {
            channels = ColorChannels.GrayAlpha;
        }

        return new ImageInfo(path, frame.PixelWidth, frame.PixelHeight, bitsPerChannel, channels);
    }

    /// <summary>
    /// Tells whether a file WIC decodes to RGBA stores only gray and alpha. WIC has no format of
    /// two channels and widens such a PNG or TIFF to <c>Bgra32</c> or <c>Rgba64</c> (measured on
    /// 2026-11-24), so only the file's own header says what it was (ADR 0077): a PNG's IHDR,
    /// which WIC's metadata does not show, and a TIFF's sample tags. The pixels stay WIC's.
    /// </summary>
    /// <param name="frame">The first frame, whose format WIC reports as RGBA.</param>
    /// <param name="stream">The file the frame's decoder reads.</param>
    /// <returns>
    /// True for a PNG of colour type 4, and for a TIFF of two samples a pixel whose
    /// photometric interpretation is gray (0 or 1); false for anything else, a tag that cannot
    /// be read included.
    /// </returns>
    private static bool StoresGrayAndAlpha(BitmapFrame frame, Stream stream)
    {
        if (frame.Decoder is PngBitmapDecoder)
        {
            return PngColourType(stream) == 4;
        }

        if (frame.Decoder is not TiffBitmapDecoder)
        {
            return false;
        }

        try
        {
            return frame.Metadata is BitmapMetadata tags
                && FirstNumber(tags.GetQuery("/ifd/{ushort=277}")) == 2
                && FirstNumber(tags.GetQuery("/ifd/{ushort=262}")) is 0 or 1;
        }
        catch (Exception)
        {
            // Every exception, on purpose, as for the log's reads of the same tags: the report
            // stays what WIC decoded, and a tag that cannot be read never refuses a file.
            return false;
        }
    }

    /// <summary>
    /// Reads a PNG's colour type, byte 25 of the file: the IHDR chunk comes first after the
    /// eight-byte signature, its length and its name, then width, height and bit depth.
    /// </summary>
    /// <param name="stream">The file; its position is put back before this returns.</param>
    /// <returns>
    /// The colour type, 0 gray, 2 RGB, 3 indexed, 4 gray and alpha, 6 RGBA; -1 when the file
    /// does not begin with an IHDR chunk.
    /// </returns>
    private static int PngColourType(Stream stream)
    {
        // WIC reads this stream again when it decodes (BitmapCacheOption.None), so the read
        // leaves it where it found it.
        long at = stream.Position;
        try
        {
            Span<byte> start = stackalloc byte[26];
            stream.Position = 0;
            int read = stream.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);
            return read == start.Length && start[12..16].SequenceEqual("IHDR"u8) ? start[25] : -1;
        }
        finally
        {
            stream.Position = at;
        }
    }

    /// <summary>
    /// Tells whether a frame's samples are floating point: by the pixel format when WPF names a
    /// float one, and otherwise, for a TIFF, by its own tags, SampleFormat 3 (IEEE float) with
    /// SamplesPerPixel and BitsPerSample, as in the 96 bpp RGB that Siril and GraXpert write and
    /// WPF has no name for.
    /// </summary>
    /// <param name="frame">
    /// The first frame, probed or decoded, in the file's own pixel format.
    /// </param>
    /// <returns>
    /// The bits of one sample, 32, and the channels, gray, RGB or RGBA; null for integer samples,
    /// and for float samples of any other depth or layout (a 16-bit half, a 64-bit double, two
    /// channels), which WIC then converts like any format, as it did before ADR 0035.
    /// </returns>
    private static (int BitsPerChannel, ColorChannels Channels)? FloatSamplesOf(BitmapFrame frame)
    {
        PixelFormat format = frame.Format;
        if (format == PixelFormats.Gray32Float) return (32, ColorChannels.Gray);
        if (format == PixelFormats.Rgb128Float) return (32, ColorChannels.Rgb);
        if (format == PixelFormats.Rgba128Float || format == PixelFormats.Prgba128Float) return (32, ColorChannels.Rgba);

        // Only a TIFF has these tags to ask; another format's metadata has no TIFF directory. Only
        // 32-bit samples go the measured way: the conversion of a half or a double to a 128-bit
        // float format has not been measured, so those keep WIC's own path.
        if (frame.Decoder is not TiffBitmapDecoder
            || frame.Metadata is not BitmapMetadata tags
            || FirstNumber(tags.GetQuery("/ifd/{ushort=339}")) != 3
            || FirstNumber(tags.GetQuery("/ifd/{ushort=258}")) != 32)
        {
            return null;
        }

        return FirstNumber(tags.GetQuery("/ifd/{ushort=277}")) switch
        {
            1 => (32, ColorChannels.Gray),
            3 => (32, ColorChannels.Rgb),
            4 => (32, ColorChannels.Rgba),
            _ => null,
        };
    }

    /// <summary>Reads the first number of a TIFF tag, as WIC's metadata query returns it.</summary>
    /// <param name="value">
    /// What the query returned: one number, an array of them, or null for a tag the file lacks.
    /// </param>
    /// <returns>The first number; null when there is none.</returns>
    private static int? FirstNumber(object? value) => value switch
    {
        ushort one => one,
        ushort[] { Length: > 0 } several => several[0],
        uint one => (int)one,
        uint[] { Length: > 0 } several => (int)several[0],
        _ => null,
    };

    /// <summary>
    /// Translates a WIC pixel format of integer samples into something worth showing a person;
    /// float samples are <see cref="FloatSamplesOf"/>'s. Unrecognised formats fall through to
    /// the raw bits-per-pixel rather than being rejected — the conversion to Bgra32 handles
    /// them regardless.
    /// </summary>
    /// <param name="format">The frame's pixel format, as the file stores it.</param>
    /// <returns>
    /// The bits of one channel and the channel layout; for <c>Bgr565</c>, whose channels differ,
    /// the 16 bits of the whole pixel and <see cref="ColorChannels.Rgb565"/>; for a format not
    /// listed, the bits of a whole pixel and <see cref="ColorChannels.Unknown"/>.
    /// </returns>
    private static (int BitsPerChannel, ColorChannels Channels) Classify(PixelFormat format)
    {
        if (format == PixelFormats.BlackWhite) return (1, ColorChannels.Gray);
        if (format == PixelFormats.Gray2) return (2, ColorChannels.Gray);
        if (format == PixelFormats.Gray4) return (4, ColorChannels.Gray);
        if (format == PixelFormats.Gray8) return (8, ColorChannels.Gray);
        if (format == PixelFormats.Gray16) return (16, ColorChannels.Gray);

        if (format == PixelFormats.Indexed1) return (1, ColorChannels.Indexed);
        if (format == PixelFormats.Indexed2) return (2, ColorChannels.Indexed);
        if (format == PixelFormats.Indexed4) return (4, ColorChannels.Indexed);
        if (format == PixelFormats.Indexed8) return (8, ColorChannels.Indexed);

        if (format == PixelFormats.Bgr24 || format == PixelFormats.Rgb24) return (8, ColorChannels.Rgb);
        if (format == PixelFormats.Bgr32) return (8, ColorChannels.Rgb);
        if (format == PixelFormats.Bgr555) return (5, ColorChannels.Rgb);
        if (format == PixelFormats.Bgr565) return (16, ColorChannels.Rgb565);
        if (format == PixelFormats.Rgb48) return (16, ColorChannels.Rgb);
        if (format == PixelFormats.Bgr101010) return (10, ColorChannels.Rgb);

        if (format == PixelFormats.Bgra32 || format == PixelFormats.Pbgra32) return (8, ColorChannels.Rgba);
        if (format == PixelFormats.Rgba64 || format == PixelFormats.Prgba64) return (16, ColorChannels.Rgba);

        return (format.BitsPerPixel, ColorChannels.Unknown);
    }
}
