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

// OverlayWindows.xaml.cs - the links with the XAML of the viewing windows: the dust / sky map
// (R-130), the preview of a row (R-131), the suggested curve (R-147) and the soft proof full
// screen (R-163, R-164). The behaviour is in the view-models; here only the dark title bar, Esc,
// F1, which opens the window's section of the manual (R-186, ADR 0102), and, for the soft proof
// window, its hover panel and its keys.

using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace AstroPhotoAnalyzer.Wpf
{
    /// <summary>The map window (R-130), over a <see cref="MapViewModel"/>; non-modal.</summary>
    public partial class MapWindow : Window
    {
        /// <summary>
        /// The height the cloud list keeps when the window is too low for the whole column, in
        /// device-independent pixels: about eight rows of 19 px. A shorter list keeps its own
        /// height (R-130).
        /// </summary>
        internal const double CloudListMinHeight = 150;

        /// <summary>
        /// The room right of the column's texts, in device-independent pixels, where the
        /// column's scroll bar goes when it shows; as wide as the bar when the bar is wider.
        /// </summary>
        const double ColumnRightMargin = 16;

        /// <summary>
        /// Loads the XAML, asks for the dark title bar once there is a handle; Esc closes, F1
        /// opens the map's section of the manual (R-186).
        /// </summary>
        public MapWindow()
        {
            InitializeComponent();
            SourceInitialized += (_, _) => DarkTitleBar.Apply(this);
            KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
            CommandBindings.Add(new CommandBinding(ApplicationCommands.Help, (_, _) => Manual.Open(ManualSection.DustSkyMapWindow, OpenAddress)));
            Manual.IgnoreHeldF1(this);
        }

        /// <summary>What opens an address in the browser: <see cref="ExternalLink.Open(string)"/>,
        /// replaced in the tests so that no browser starts.</summary>
        internal Action<string> OpenAddress { get; set; } = ExternalLink.Open;

        /// <summary>
        /// Lays the left column out for the height the window gives it (R-130). When the
        /// legends and the cloud list's least height fit, the panel takes the column's height
        /// and nothing scrolls but the list; when they do not, the panel takes the legends'
        /// height plus the list's least height, the column's scroll bar is shown and the whole
        /// column scrolls. The list's least height is <see cref="CloudListMinHeight"/>, or its
        /// rows' own height when they are fewer. The panel's right margin holds the bar's
        /// place while there is no bar and gives it up while there is one, so the texts are
        /// laid out at one width either way and the answer cannot flip with it. Called at
        /// every size change of the column, of the legends and of the list's rows.
        /// </summary>
        /// <param name="sender">The part whose size changed; not read.</param>
        /// <param name="e">The size change; not read.</param>
        void FitColumn(object sender, SizeChangedEventArgs e)
        {
            // The rows' own height is what they ask for: their actual height is the list's
            // whenever the list is taller than they are.
            double needed = ColumnTop.ActualHeight + Math.Min(CloudListMinHeight, CloudRows.DesiredSize.Height);
            bool scrolls = needed > ColumnScroller.ActualHeight + 0.5;
            ColumnScroller.VerticalScrollBarVisibility = scrolls ? ScrollBarVisibility.Visible : ScrollBarVisibility.Disabled;
            // Rounded up: on a scaled screen the heights are not whole numbers, and a panel a
            // hair lower than its parts would leave the list a hair lower than its rows, enough
            // for the list to show a scroll bar of its own for nothing.
            ColumnPanel.Height = scrolls ? Math.Ceiling(needed) : ColumnScroller.ActualHeight;
            double place = Math.Max(ColumnRightMargin, ColumnBarWidth());
            ColumnPanel.Margin = new Thickness(0, 0, scrolls ? place - ColumnBarWidth() : place, 0);
        }

        /// <summary>
        /// The mouse wheel over the cloud list (R-130). A list with nothing to scroll (a few
        /// clouds, all of them in view) would still take the wheel, WPF's list does, and on a
        /// low screen the column it sits in would not move; the wheel is handed to the column
        /// instead. A list that can scroll keeps it.
        /// </summary>
        /// <param name="sender">The cloud list; not read.</param>
        /// <param name="e">The wheel's turn; marked handled when it is handed on.</param>
        void ListWheel(object sender, MouseWheelEventArgs e)
        {
            // Half a pixel, as FitColumn's own comparison: a remainder of the layout's arithmetic
            // is not something to scroll.
            if (e.Handled || CloudList.ScrollableHeight > 0.5) return;
            e.Handled = true;
            ColumnScroller.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = ColumnScroller });
        }

        /// <summary>
        /// The width the column's scroll bar has when it shows, read from the bar itself: its
        /// style's width or its least width, whichever is larger (the theme asks for a narrow
        /// bar, the system's style keeps a least width under it).
        /// </summary>
        /// <returns>
        /// The width in device-independent pixels; the system's scroll bar width when the bar
        /// cannot be found or says nothing.
        /// </returns>
        double ColumnBarWidth()
        {
            ColumnScroller.ApplyTemplate();
            if (ColumnScroller.Template?.FindName("PART_VerticalScrollBar", ColumnScroller) is not ScrollBar bar) return SystemParameters.VerticalScrollBarWidth;
            double width = Math.Max(Math.Max(double.IsNaN(bar.Width) ? 0 : bar.Width, bar.MinWidth), bar.ActualWidth);
            return width > 0 ? width : SystemParameters.VerticalScrollBarWidth;
        }
    }

    /// <summary>
    /// The curve window (R-147), over a <see cref="CurveWindowViewModel"/>; non-modal.
    /// </summary>
    public partial class CurveWindow : Window
    {
        /// <summary>
        /// Loads the XAML, asks for the dark title bar once there is a handle; Esc closes, F1
        /// opens the curve window's section of the manual (R-186).
        /// </summary>
        public CurveWindow()
        {
            InitializeComponent();
            SourceInitialized += (_, _) => DarkTitleBar.Apply(this);
            KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
            CommandBindings.Add(new CommandBinding(ApplicationCommands.Help, (_, _) => Manual.Open(ManualSection.CurveWindow, OpenAddress)));
            Manual.IgnoreHeldF1(this);
        }

        /// <summary>What opens an address in the browser: <see cref="ExternalLink.Open(string)"/>,
        /// replaced in the tests so that no browser starts.</summary>
        internal Action<string> OpenAddress { get; set; } = ExternalLink.Open;
    }

    /// <summary>
    /// The soft proof's full-screen window (R-163, R-164), over the tab's own
    /// <see cref="SoftProofTabViewModel"/>; non-modal, borderless, over the whole screen. Its
    /// panel of controls shows while the mouse is over the band it occupies at the top, and
    /// when the tab has a reason to show in red (<see cref="PanelShown"/>). The keys G, O and
    /// I go to the view-model; Esc and the panel's Close button close; F1 opens the manual.
    /// </summary>
    public partial class SoftProofWindow : Window
    {
        /// <summary>
        /// Whether the panel over the top of the image is shown (R-164): true while the mouse is
        /// over its band or the margin list is open, set from the band's MouseEnter and
        /// MouseLeave, and from the moment the tab has a reason to show in red until that
        /// reason goes or the mouse next leaves the band (R-166); false at first.
        /// </summary>
        public static readonly DependencyProperty PanelShownProperty =
            DependencyProperty.Register(nameof(PanelShown), typeof(bool), typeof(SoftProofWindow), new PropertyMetadata(false));

        /// <summary>
        /// Loads the XAML; the band's MouseEnter and MouseLeave drive <see cref="PanelShown"/>,
        /// held while the margin list is open, and so does the tab's reason in red, the one it
        /// has when the window gets it included; the keys as above, and F1, which opens the Soft
        /// proof section of the manual, where the full screen is explained (R-186).
        /// </summary>
        public SoftProofWindow()
        {
            InitializeComponent();
            // The band is a transparent Border, so it is under the mouse even while the panel
            // in it is hidden; MouseLeave fires when the mouse leaves the band's subtree. While
            // the margin list is open the ComboBox holds a sub-tree mouse capture, so the band
            // sees no MouseLeave wherever the mouse goes (the list is taller than the band) and
            // the panel stays; the guard below covers the same case should a MouseLeave come
            // through anyway. When the list closes the capture is released: the band's
            // MouseLeave, or the list's DropDownClosed, hides the panel if the mouse is outside
            // the band, whichever comes first (HidePanel twice is harmless).
            PanelZone.MouseEnter += (_, _) => PanelShown = true;
            PanelZone.MouseLeave += (_, _) => { if (!ProofControls.MarginList.IsDropDownOpen) HidePanel(); };
            ProofControls.MarginList.DropDownClosed += (_, _) => { if (!PanelZone.IsMouseOver) HidePanel(); };
            // A reason shown in red is in the panel, which the mouse is rarely over when it
            // comes (a file dialog was just closed): the tab's IsProblem shows the panel
            // (R-166), and one already there when the window opens shows it from the start.
            // The tab outlives this window, so the window lets go of it when closed.
            DataContextChanged += (_, e) =>
            {
                if (e.OldValue is INotifyPropertyChanged before) before.PropertyChanged -= TabChanged;
                if (e.NewValue is INotifyPropertyChanged now) now.PropertyChanged += TabChanged;
                if (e.NewValue is SoftProofTabViewModel { IsProblem: true }) PanelShown = true;
            };
            Closed += (_, _) => { if (DataContext is INotifyPropertyChanged tab) tab.PropertyChanged -= TabChanged; };
            PreviewKeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape) { Close(); e.Handled = true; return; }
                if (Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase) return;
                if (Keyboard.Modifiers != ModifierKeys.None) return;
                if (DataContext is SoftProofTabViewModel vm && vm.HandleKey(e.Key)) e.Handled = true;
            };
            CommandBindings.Add(new CommandBinding(ApplicationCommands.Help, (_, _) => Manual.Open(ManualSection.SoftProof, OpenAddress)));
            Manual.IgnoreHeldF1(this);
        }

        /// <summary>What opens an address in the browser: <see cref="ExternalLink.Open(string)"/>,
        /// replaced in the tests so that no browser starts.</summary>
        internal Action<string> OpenAddress { get; set; } = ExternalLink.Open;

        /// <summary>Whether the panel over the top of the image is shown (R-164).</summary>
        public bool PanelShown
        {
            get => (bool)GetValue(PanelShownProperty);
            set => SetValue(PanelShownProperty, value);
        }

        /// <summary>
        /// Hides the panel and takes the keyboard focus back from it: a hidden control would
        /// otherwise keep it, and the arrow keys would change the intent or the margin unseen.
        /// </summary>
        void HidePanel()
        {
            PanelShown = false;
            if (HoverPanel.IsKeyboardFocusWithin) Focus();
        }

        /// <summary>
        /// Shows the panel when the tab gets a reason to show in red (a file refused for the
        /// comparison, an intent the core refuses), so that the sentence is seen wherever the
        /// mouse is (R-166), and hides it when the reason goes, unless the mouse is over the band
        /// or the margin list is open.
        /// </summary>
        /// <param name="sender">The tab's view-model.</param>
        /// <param name="e">The property that changed; only <c>IsProblem</c> is read.</param>
        void TabChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(SoftProofTabViewModel.IsProblem) || sender is not SoftProofTabViewModel tab) return;
            if (tab.IsProblem) PanelShown = true;
            else if (!PanelZone.IsMouseOver && !ProofControls.MarginList.IsDropDownOpen) HidePanel();
        }

        /// <summary>The panel's Close button (R-164): closes the window, as Esc does.</summary>
        /// <param name="sender">The button; not read.</param>
        /// <param name="e">The click; not read.</param>
        void CloseClicked(object sender, RoutedEventArgs e) => Close();
    }

    /// <summary>
    /// The preview window (R-131), over a <see cref="PreviewWindowViewModel"/>; non-modal.
    /// </summary>
    public partial class PreviewWindow : Window
    {
        /// <summary>
        /// Loads the XAML, asks for the dark title bar once there is a handle; Esc closes, F1
        /// opens the preview's section of the manual (R-186).
        /// </summary>
        public PreviewWindow()
        {
            InitializeComponent();
            SourceInitialized += (_, _) => DarkTitleBar.Apply(this);
            KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
            CommandBindings.Add(new CommandBinding(ApplicationCommands.Help, (_, _) => Manual.Open(ManualSection.PreviewWindow, OpenAddress)));
            Manual.IgnoreHeldF1(this);
        }

        /// <summary>What opens an address in the browser: <see cref="ExternalLink.Open(string)"/>,
        /// replaced in the tests so that no browser starts.</summary>
        internal Action<string> OpenAddress { get; set; } = ExternalLink.Open;
    }
}
