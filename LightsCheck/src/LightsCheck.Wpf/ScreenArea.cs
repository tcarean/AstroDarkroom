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

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using NLog;

namespace LightsCheck.Wpf;

/// <summary>
/// The work area of the screen a window is on, and where a window's top goes to stay inside it
/// (R-076, ADR 0031): AstroPhotoAnalyzer's <c>ScreenArea</c>, its <c>TopInside</c> the launcher's
/// <c>WindowFit.Top</c>; and a window's whole rectangle fitted into that area, for the main
/// window's restored bounds (R-104).
/// </summary>
internal static partial class ScreenArea
{
    /// <summary>The diagnostic log: a screen's work area that could not be read (R-071).</summary>
    private static readonly Logger Log = LogManager.GetLogger(Loggers.Window);

    /// <summary>MONITOR_DEFAULTTONEAREST: the screen nearest the window, even when it is on none.</summary>
    private const uint MonitorDefaultToNearest = 2;

    /// <summary>MonitorFromWindow of user32.dll: the screen nearest a window.</summary>
    /// <param name="hwnd">The window's handle.</param>
    /// <param name="flags">What to return for a window on no screen: <see cref="MonitorDefaultToNearest"/>.</param>
    /// <returns>The screen's handle; zero when there is none.</returns>
    [LibraryImport("user32.dll")]
    private static partial IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    /// <summary>GetMonitorInfoW of user32.dll: what Windows says of one screen.</summary>
    /// <param name="monitor">The screen's handle.</param>
    /// <param name="info">Filled in; its <see cref="MonitorInfo.Size"/> must be set first.</param>
    /// <returns>True when the information was given.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    /// <summary>
    /// The work area of the screen a window is on, in its device-independent pixels: the screen
    /// nearest it, without the taskbar. WPF knows the primary screen's alone
    /// (<see cref="SystemParameters.WorkArea"/>), so Windows is asked, and its answer, in the
    /// pixels it gives this process, is divided by the window's DPI scale.
    /// </summary>
    /// <param name="window">A window, normally shown, so that it has a handle and a screen; not null.</param>
    /// <returns>The area; the primary screen's when the window has no handle or Windows gives no answer.</returns>
    internal static Rect WorkAreaOf(Window window)
    {
        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return SystemParameters.WorkArea;
        }

        try
        {
            IntPtr monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
            MonitorInfo info = new() { Size = Marshal.SizeOf<MonitorInfo>() };
            if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info))
            {
                Log.Debug("the work area of the window's screen could not be read; the primary screen's is used");
                return SystemParameters.WorkArea;
            }

            DpiScale dpi = VisualTreeHelper.GetDpi(window);
            return ToDips(info.Work.Left, info.Work.Top, info.Work.Right, info.Work.Bottom, dpi.DpiScaleX, dpi.DpiScaleY);
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            Log.Debug(e, "the work area of the window's screen could not be read; the primary screen's is used");
            return SystemParameters.WorkArea;
        }
    }

    /// <summary>
    /// A rectangle Windows gives in this process's pixels, in a window's device-independent
    /// pixels: each edge divided by the window's DPI scale on its own axis.
    /// </summary>
    /// <param name="left">The left edge, in pixels; negative on a screen left of the primary.</param>
    /// <param name="top">The top edge, in pixels; negative on a screen above the primary.</param>
    /// <param name="right">The right edge, outside the rectangle, in pixels.</param>
    /// <param name="bottom">The bottom edge, outside the rectangle, in pixels.</param>
    /// <param name="scaleX">The window's horizontal DPI scale, 1.25 at 125 %; above 0.</param>
    /// <param name="scaleY">The window's vertical DPI scale; above 0.</param>
    /// <returns>The rectangle in device-independent pixels.</returns>
    internal static Rect ToDips(int left, int top, int right, int bottom, double scaleX, double scaleY)
        => new(left / scaleX, top / scaleY, (right - left) / scaleX, (bottom - top) / scaleY);

    /// <summary>
    /// The top of a window of the given height kept inside a work area: its own top when it fits
    /// there, moved down to the area's top or up until its bottom is the area's when it runs past
    /// one edge, and the area's top when it is as tall as the area or taller, so its title bar
    /// stays on the screen. The launcher's <c>WindowFit.Top</c>.
    /// </summary>
    /// <param name="top">Where the window's top is before the fit, in device-independent pixels.</param>
    /// <param name="height">The window's height, title bar included; not negative.</param>
    /// <param name="areaTop">The work area's top.</param>
    /// <param name="areaHeight">The work area's height; not negative.</param>
    /// <returns>The window's top inside the area.</returns>
    internal static double TopInside(double top, double height, double areaTop, double areaHeight)
        => height >= areaHeight ? areaTop : Math.Clamp(top, areaTop, areaTop + areaHeight - height);

    /// <summary>
    /// A window's rectangle fitted into a work area (R-104): no wider and no taller than the
    /// area, and moved the least that puts it inside, left or up until its right or bottom edge
    /// is the area's, right or down to the area's left or top. On an axis where it is as large
    /// as the area it starts at the area's edge, so the title bar stays on the screen
    /// (<see cref="TopInside"/>).
    /// </summary>
    /// <param name="bounds">The window's place and size, in device-independent pixels; not empty.</param>
    /// <param name="area">The work area of its screen, in the same pixels; not empty.</param>
    /// <returns>The rectangle inside the area; <paramref name="bounds"/> itself when it already is.</returns>
    internal static Rect FitInside(Rect bounds, Rect area)
    {
        double width = Math.Min(bounds.Width, area.Width), height = Math.Min(bounds.Height, area.Height);
        // The same rule on both axes: the top's, with the left and the widths in its place.
        return new Rect(TopInside(bounds.Left, width, area.Left, area.Width), TopInside(bounds.Top, height, area.Top, area.Height), width, height);
    }

    /// <summary>A screen rectangle in the pixels Windows gives this process (RECT).</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        /// <summary>The left edge.</summary>
        public int Left;

        /// <summary>The top edge.</summary>
        public int Top;

        /// <summary>The right edge, outside the rectangle.</summary>
        public int Right;

        /// <summary>The bottom edge, outside the rectangle.</summary>
        public int Bottom;
    }

    /// <summary>What Windows says of one screen (MONITORINFO).</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        /// <summary>The structure's size in bytes, which the caller sets.</summary>
        public int Size;

        /// <summary>The whole screen.</summary>
        public NativeRect Monitor;

        /// <summary>The screen without the taskbar and the docked bars.</summary>
        public NativeRect Work;

        /// <summary>1 for the primary screen.</summary>
        public uint Flags;
    }
}
