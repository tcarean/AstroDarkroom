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

using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media;
using AstroPhotoAnalyzer.Tests;

namespace AstroPhotoAnalyzer.Wpf.Tests;

/// <summary>
/// R-190 (ADR 0132): the window declares per-monitor DPI awareness in its manifest, and the two
/// views that count screen pixels follow the screen. Windows reads the manifest from the
/// executable when the process starts, so what counts is what the built files carry; they are
/// loaded as data here, never run.
/// </summary>
[Collection("fereastra")]
public class AppManifestTests
{
    readonly StaFixture _sta;

    public AppManifestTests(StaFixture sta) => _sta = sta;

    [Fact]
    public void R190_TheWindowDeclaresPerMonitorDpiAwareness()
    {
        string assembly = typeof(MainWindow).Assembly.Location;
        string executable = Path.ChangeExtension(assembly, ".exe");
        Assert.True(File.Exists(executable), executable);

        foreach (string file in new[] { assembly, executable })
        {
            string manifest = Encoding.UTF8.GetString(TheManifestOf(file));
            Assert.Contains("PerMonitorV2", manifest);
            Assert.Contains("true/pm", manifest, StringComparison.OrdinalIgnoreCase);
            // What the compiler's default manifest said stays said.
            Assert.Contains("asInvoker", manifest);
        }
    }

    /// <summary>
    /// A window moved to a screen with another scaling keeps its size in its own units, so no
    /// size change tells the views that the same area now holds another number of pixels: the
    /// DPI change itself must. The change is handed to each view as WPF hands it,
    /// <c>Visual.OnDpiChanged</c>.
    /// </summary>
    [Fact]
    public Task R190_AScreenWithAnotherScalingGivesTheAreaInItsOwnPixels()
        => _sta.InvokeAsync(async () =>
        {
            MethodInfo dpiChanged = typeof(Visual).GetMethod("OnDpiChanged", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var from = new DpiScale(1, 1);
            var to = new DpiScale(3, 3);

            // The Decupare image: a reduced copy at least as large as the area, in screen pixels.
            // The view is laid out first, as in the window; the area is then given once more at
            // a scaling of 1, whatever this machine's own is (at 150 % the area laid out here
            // would already hold the scene's 512 px, and nothing would be left to refine).
            AnalysisResult result = AnalysisRun.Execute(Scenes.DarkSky(), "memorie", Scenes.OnBuiltForPaper());
            var crop = new CropTabViewModel();
            var cropView = new CropView { DataContext = crop };
            WindowSmokeTests.Render(cropView, 900, 400);
            crop.SetArea((int)cropView.ImageArea.ActualWidth, (int)cropView.ImageArea.ActualHeight);
            crop.Populate(result);
            int reduced = crop.Image.PixelWidth;
            Assert.True(reduced < result.Raster.W, $"the copy is not reduced: {reduced} of {result.Raster.W}; the area is {cropView.ImageArea.ActualWidth:F0} x {cropView.ImageArea.ActualHeight:F0}");
            dpiChanged.Invoke(cropView, new object[] { from, to });
            Assert.True(crop.Image.PixelWidth > reduced, $"the copy stayed at {reduced} px on a screen scaled 3 times; the area is {cropView.ImageArea.ActualWidth:F0} x {cropView.ImageArea.ActualHeight:F0}");

            // The Editare Curbe gallery: computed again by itself when the area allows a finer preview.
            var curves = new CurvesTabViewModel();
            var curvesView = new CurvesView { DataContext = curves };
            WindowSmokeTests.Render(curvesView, 900, 250);
            curves.Populate(result);
            curves.Compute((int)curvesView.GalleryArea.ActualWidth, (int)curvesView.GalleryArea.ActualHeight);
            Assert.True(curves.HasGallery, curves.Message);
            Assert.False(curves.IsBusy);
            int preview = curves.Current!.Width;
            Assert.True(preview < result.Raster.W, $"the preview is not reduced: {preview} of {result.Raster.W}; the area is {curvesView.GalleryArea.ActualWidth:F0} x {curvesView.GalleryArea.ActualHeight:F0}");
            dpiChanged.Invoke(curvesView, new object[] { from, to });
            Assert.True(curves.IsBusy, $"no finer preview was asked for on a screen scaled 3 times (the preview is {preview} px wide)");
            await curves.Computation;
            Assert.True(curves.Current!.Width > preview, $"{curves.Current.Width} after {preview}");
        });

    /// <summary>The one manifest resource a built file carries; fails when it carries none or several.</summary>
    static byte[] TheManifestOf(string file)
    {
        IntPtr module = LoadLibraryEx(file, IntPtr.Zero, LoadAsDatafile | LoadAsImageResource);
        Assert.True(module != IntPtr.Zero, "cannot load " + file);
        try
        {
            var names = new List<IntPtr>();
            EnumResourceNames(module, Manifest, (_, _, name, _) => { names.Add(name); return true; }, IntPtr.Zero);
            Assert.True(names.Count == 1, $"{names.Count} manifest resources in {file}");

            IntPtr found = FindResource(module, names[0], Manifest);
            int length = (int)SizeofResource(module, found);
            byte[] bytes = new byte[length];
            Marshal.Copy(LockResource(LoadResource(module, found)), bytes, 0, length);
            return bytes;
        }
        finally
        {
            FreeLibrary(module);
        }
    }

    /// <summary>The resource type of a manifest (RT_MANIFEST).</summary>
    static readonly IntPtr Manifest = 24;

    const uint LoadAsDatafile = 0x2;
    const uint LoadAsImageResource = 0x20;

    delegate bool EnumResNameProc(IntPtr module, IntPtr type, IntPtr name, IntPtr param);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr LoadLibraryEx(string path, IntPtr file, uint flags);

    [DllImport("kernel32.dll")]
    static extern bool FreeLibrary(IntPtr module);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumResourceNames(IntPtr module, IntPtr type, EnumResNameProc callback, IntPtr param);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindResource(IntPtr module, IntPtr name, IntPtr type);

    [DllImport("kernel32.dll")]
    static extern uint SizeofResource(IntPtr module, IntPtr resource);

    [DllImport("kernel32.dll")]
    static extern IntPtr LoadResource(IntPtr module, IntPtr resource);

    [DllImport("kernel32.dll")]
    static extern IntPtr LockResource(IntPtr data);
}
