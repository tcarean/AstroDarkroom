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
/// <c>WindowFit.Top</c>; and a window's whole rectangle fitted into that area, and given to
/// Windows as the bounds the window restores to, for the main window (R-104).
/// </summary>
internal static partial class ScreenArea
{
    /// <summary>
    /// The diagnostic log: a screen's work area that could not be read, and a window's restored
    /// bounds that could not be read or set (R-071).
    /// </summary>
    private static readonly Logger Log = LogManager.GetLogger(Loggers.Window);

    /// <summary>MONITOR_DEFAULTTONEAREST: the screen nearest the window, even when it is on none.</summary>
    private const uint MonitorDefaultToNearest = 2;

    /// <summary>SW_HIDE: a placement set with it leaves a window that is not shown hidden.</summary>
    private const int ShowHide = 0;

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

    /// <summary>IsWindowVisible of user32.dll: whether Windows shows a window.</summary>
    /// <param name="hwnd">The window's handle.</param>
    /// <returns>True when the window is shown, even with another window over it.</returns>
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool IsWindowVisible(IntPtr hwnd);

    /// <summary>GetWindowPlacement of user32.dll: how a window is shown and where it restores to.</summary>
    /// <param name="hwnd">The window's handle.</param>
    /// <param name="placement">Filled in; its <see cref="WindowPlacement.Size"/> must be set first.</param>
    /// <returns>True when the placement was given.</returns>
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowPlacement(IntPtr hwnd, ref WindowPlacement placement);

    /// <summary>SetWindowPlacement of user32.dll: sets how a window is shown and where it restores to.</summary>
    /// <param name="hwnd">The window's handle.</param>
    /// <param name="placement">The placement, normally as <see cref="GetWindowPlacement"/> gave it, changed.</param>
    /// <returns>True when the placement was set.</returns>
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPlacement(IntPtr hwnd, ref WindowPlacement placement);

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

    /// <summary>
    /// Sets the bounds a maximised window takes when it is restored (R-104), by asking Windows,
    /// so that they are set whatever the window's Left, Top, Width and Height read; those four
    /// are left as they are. The window stays maximised, and hidden when it is not shown yet.
    /// When Windows refuses, the bounds stay as they were and the diagnostic log says so.
    /// </summary>
    /// <param name="window">A maximised window with a handle, shown or not; not null.</param>
    /// <param name="bounds">The new bounds, on the screen, in the window's device-independent pixels; not empty.</param>
    internal static void SetRestored(Window window, Rect bounds)
    {
        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        WindowPlacement placement = new() { Size = Marshal.SizeOf<WindowPlacement>() };
        if (!GetWindowPlacement(hwnd, ref placement))
        {
            Log.Debug("the window's restored bounds could not be read; they are left as they were");
            return;
        }

        // Windows keeps these bounds relative to the work area, not to the screen, so they differ
        // from RestoreBounds by a taskbar at the left or at the top. Each edge is moved by the
        // difference between the new bounds and the present ones, the same in both. The two are
        // put in whole pixels first, then subtracted, so an edge that falls between two pixels
        // lands on the same one wherever the bounds stood before.
        Rect now = window.RestoreBounds;
        DpiScale dpi = VisualTreeHelper.GetDpi(window);
        placement.Restored.Left += Pixels(bounds.Left, dpi.DpiScaleX) - Pixels(now.Left, dpi.DpiScaleX);
        placement.Restored.Top += Pixels(bounds.Top, dpi.DpiScaleY) - Pixels(now.Top, dpi.DpiScaleY);
        placement.Restored.Right += Pixels(bounds.Right, dpi.DpiScaleX) - Pixels(now.Right, dpi.DpiScaleX);
        placement.Restored.Bottom += Pixels(bounds.Bottom, dpi.DpiScaleY) - Pixels(now.Bottom, dpi.DpiScaleY);
        if (!IsWindowVisible(hwnd))
        {
            // Windows reads "maximised" here even for a hidden window, and set as read it would
            // show the window at once.
            placement.ShowCommand = ShowHide;
        }

        if (!SetWindowPlacement(hwnd, ref placement))
        {
            Log.Debug("the window's restored bounds could not be set; they are left as they were");
        }
    }

    /// <summary>An edge's place in device-independent pixels, in the whole pixels Windows gives this process.</summary>
    /// <param name="dips">The place on the edge's axis; negative left of the primary screen or above it.</param>
    /// <param name="scale">The window's DPI scale on that axis; above 0.</param>
    /// <returns>The place in pixels, rounded to the nearest.</returns>
    private static int Pixels(double dips, double scale) => (int)Math.Round(dips * scale);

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

    /// <summary>A point in the pixels Windows gives this process (POINT).</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        /// <summary>The distance from the left.</summary>
        public int X;

        /// <summary>The distance from the top.</summary>
        public int Y;
    }

    /// <summary>How a window is shown and where it restores to (WINDOWPLACEMENT).</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPlacement
    {
        /// <summary>The structure's size in bytes, which the caller sets.</summary>
        public int Size;

        /// <summary>How the minimised place and a restore from it behave; kept as read.</summary>
        public int Flags;

        /// <summary>How the window is shown (SW_): <see cref="ShowHide"/>, or as read.</summary>
        public int ShowCommand;

        /// <summary>The top left corner when minimised; kept as read.</summary>
        public NativePoint Minimised;

        /// <summary>The top left corner when maximised; kept as read.</summary>
        public NativePoint Maximised;

        /// <summary>The bounds when restored, relative to the screen's work area.</summary>
        public NativeRect Restored;
    }
}
