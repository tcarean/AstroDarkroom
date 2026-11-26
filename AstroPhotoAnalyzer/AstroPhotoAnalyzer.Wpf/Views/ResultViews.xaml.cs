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

// ResultViews.xaml.cs - the links with the XAML of the seven tabs. The behaviour is in the
// view-models; here there is only the size of the Editare Curbe tab's gallery, which only the view
// knows.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using NLog;

namespace AstroPhotoAnalyzer.Wpf
{
    /// <summary>The Raport tab's view (R-112); the XAML holds everything.</summary>
    public partial class ReportView : UserControl
    {
        /// <summary>Loads the XAML.</summary>
        public ReportView() => InitializeComponent();
    }

    /// <summary>The Tonuri tab's view (R-113); the XAML holds everything.</summary>
    public partial class TonesView : UserControl
    {
        /// <summary>Loads the XAML.</summary>
        public TonesView() => InitializeComponent();
    }

    /// <summary>The Export tab's view (R-114); the XAML holds everything.</summary>
    public partial class ExportView : UserControl
    {
        /// <summary>Loads the XAML.</summary>
        public ExportView() => InitializeComponent();
    }

    /// <summary>The Rezolutie tab's view (R-115); the XAML holds everything.</summary>
    public partial class ResolutionView : UserControl
    {
        /// <summary>Loads the XAML.</summary>
        public ResolutionView() => InitializeComponent();
    }

    /// <summary>The Culoare tab's view (R-116); the XAML holds everything.</summary>
    public partial class BackgroundView : UserControl
    {
        /// <summary>Loads the XAML.</summary>
        public BackgroundView() => InitializeComponent();
    }

    /// <summary>The Soft proof tab's view (R-163); the XAML holds everything.</summary>
    public partial class SoftProofView : UserControl
    {
        /// <summary>Loads the XAML.</summary>
        public SoftProofView() => InitializeComponent();
    }

    /// <summary>
    /// The soft proof's controls (R-163), shared by the tab and the full-screen window over the
    /// same view-model; the window hides the "Full screen" button. The file dialog of the
    /// comparison (R-166) is opened here, not by the main window, so that it is owned by the
    /// window the button was pressed in (ADR 0091).
    /// </summary>
    public partial class SoftProofControls : UserControl
    {
        /// <summary>The diagnostic log: the comparison's file dialog and its answer (R-171, ADR 0069).</summary>
        static readonly Logger Log = LogManager.GetLogger(Loggers.Window);

        /// <summary>
        /// "Compara cu alta imagine..." and "Schimba imaginea...": asks for an image file, over
        /// the window this control is in, starting in the analysed image's folder, and has the
        /// view-model proof it for the comparison; nothing on a cancel.
        /// </summary>
        /// <param name="sender">The button; not read.</param>
        /// <param name="e">The click; not read.</param>
        void ChooseOther(object sender, RoutedEventArgs e)
        {
            if (DataContext is not SoftProofTabViewModel tab) return;
            string file = MainWindow.ChooseImageFile(Window.GetWindow(this),
                Tr.Pick("Choose the image to compare with", "Alege imaginea cu care compari"), tab.InputFolder);
            if (file == null)
            {
                Log.Info("compare dialog: cancelled");
                return;
            }
            // The tab may have started a computation or lost its proof while the dialog was open
            // (a key in the other window): the file is then not taken, and the log says so.
            Log.Info("compare dialog: chose " + file + (tab.CanCompare ? "" : "; not taken, the tab cannot compare now"));
            _ = tab.CompareAsync(file);
        }

        /// <summary>Whether the "Full screen" button is shown; the tab keeps it, the window hides it.</summary>
        public static readonly DependencyProperty ShowFullScreenButtonProperty =
            DependencyProperty.Register(nameof(ShowFullScreenButton), typeof(bool), typeof(SoftProofControls), new PropertyMetadata(true));

        /// <summary>Loads the XAML.</summary>
        public SoftProofControls() => InitializeComponent();

        public bool ShowFullScreenButton
        {
            get => (bool)GetValue(ShowFullScreenButtonProperty);
            set => SetValue(ShowFullScreenButtonProperty, value);
        }
    }

    /// <summary>
    /// The Culori pentru hartie tab's view (R-178): the XAML alone. The images are the whole
    /// image whatever the gallery's area (R-188), so the view reports no size.
    /// </summary>
    public partial class GamutFitView : UserControl
    {
        /// <summary>Loads the XAML.</summary>
        public GamutFitView() => InitializeComponent();
    }

    /// <summary>
    /// The Crop with aspect ratio tab's view (R-183): the XAML, plus the two things the viewer
    /// tells that the view-model must hear: the drags of the rectangle and the area's size.
    /// </summary>
    public partial class CropView : UserControl
    {
        /// <summary>Loads the XAML and hands the viewer's drags to the view-model.</summary>
        public CropView()
        {
            InitializeComponent();
            Viewer.DragStarted += () => Tab?.BeginDrag();
            Viewer.MoveDragged += (dx, dy) => Tab?.MoveBy(dx, dy);
            Viewer.CornerDragged += (corner, x, y) => Tab?.ResizeTo(corner, x, y);
            Viewer.DragEnded += () => Tab?.EndDrag();
        }

        /// <summary>The tab's view-model, when the data context is one.</summary>
        CropTabViewModel Tab => DataContext as CropTabViewModel;

        /// <summary>
        /// The reduced copy is asked for at the size of the image area, in pixels of the screen
        /// (R-146's rule): this handler puts it in the view-model at every layout pass.
        /// </summary>
        /// <param name="sender">The image area; not read.</param>
        /// <param name="e">The size change; the area's size is read from the area itself.</param>
        void AreaSizeChanged(object sender, SizeChangedEventArgs e) => SendArea(VisualTreeHelper.GetDpi(this));

        /// <summary>
        /// The window came onto a screen with another scaling (R-190): the area keeps its size
        /// in the window's units and holds another number of screen pixels, which no size
        /// change would tell, so it is sent again.
        /// </summary>
        /// <param name="oldDpi">The scaling of the screen left; passed on to WPF.</param>
        /// <param name="newDpi">The scaling of the screen the view is on now.</param>
        protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
        {
            base.OnDpiChanged(oldDpi, newDpi);
            SendArea(newDpi);
        }

        /// <summary>Hands the view-model the image area's size in pixels of the screen.</summary>
        /// <param name="dpi">The scaling of the screen the view is on.</param>
        void SendArea(DpiScale dpi)
        {
            if (Tab is not CropTabViewModel vm) return;
            vm.SetArea((int)(ImageArea.ActualWidth * dpi.DpiScaleX), (int)(ImageArea.ActualHeight * dpi.DpiScaleY));
        }
    }

    /// <summary>
    /// The Editare Curbe tab's view (R-146): the XAML, plus the gallery's size for the view-model.
    /// </summary>
    public partial class CurvesView : UserControl
    {
        /// <summary>Loads the XAML.</summary>
        public CurvesView() => InitializeComponent();

        /// <summary>
        /// The previews are asked for at the size of the gallery area (R-146), in pixels of the
        /// screen: this handler puts it in the view-model at every layout pass, which recomputes
        /// by itself when the size allows a finer preview (ADR 0084).
        /// </summary>
        /// <param name="sender">The gallery area; not read.</param>
        /// <param name="e">The size change; the area's size is read from the area itself.</param>
        void GallerySizeChanged(object sender, SizeChangedEventArgs e) => SendGallerySize(VisualTreeHelper.GetDpi(this));

        /// <summary>
        /// The window came onto a screen with another scaling (R-190): the gallery area keeps
        /// its size in the window's units and holds another number of screen pixels, which no
        /// size change would tell, so it is sent again.
        /// </summary>
        /// <param name="oldDpi">The scaling of the screen left; passed on to WPF.</param>
        /// <param name="newDpi">The scaling of the screen the view is on now.</param>
        protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
        {
            base.OnDpiChanged(oldDpi, newDpi);
            SendGallerySize(newDpi);
        }

        /// <summary>Hands the view-model the gallery area's size in pixels of the screen.</summary>
        /// <param name="dpi">The scaling of the screen the view is on.</param>
        void SendGallerySize(DpiScale dpi)
        {
            if (DataContext is not CurvesTabViewModel vm) return;
            vm.SetGallerySize((int)(GalleryArea.ActualWidth * dpi.DpiScaleX), (int)(GalleryArea.ActualHeight * dpi.DpiScaleY));
        }
    }
}
