# File map

> Moved unchanged on 2026-10-02 (ADR 0001) from `docs/specification.md` §16; the lines that
> named the old documents now name the new ones. What each folder owns is `CLAUDE.md`,
> "Layout". **Covers:** `AstroPhotoAnalyzer.Core/`, `AstroPhotoAnalyzer/` and
> `AstroPhotoAnalyzer.Wpf/`, one line per file; the tests are listed by pointer only. A change
> to the code this describes means this note is updated in the same task, or deleted with the
> decision it explains.

## File map

```
Directory.Build.props                  version, copyright
AstroPhotoAnalyzer.sln
LICENSE, THIRD-PARTY-NOTICES.md, CLAUDE.md, README.md, CHANGELOG.md
kit.json, global.json, Directory.Packages.props   the kit's process (CLAUDE.md, "Layout")
Icon/make_icon.py, Icon/AstroPhotoAnalyzer.ico
docs/requirements.md                   the behaviour, with IDs
docs/decisions/                        the ADRs
docs/design/                           these notes; README.md is the index
docs/validation.md, validation.json    the figures on the reference image
docs/plans/                            approved plans, the implementation plan of 2026-09-20 first

AstroPhotoAnalyzer.Core/
  Input/Raster.cs                      Raster, SourceInfo
  Input/RasterOps.cs                   subsample, crop (a rectangle as a new raster, R-181), gamma, levels, L* plane, linear guard
  Input/LiftTable.cs                   the two linearisers: exact, or lifted with a gamma through one 16-bit table (ADR 0035)
  Input/ColorMath.cs                   sRGB, luminance, L*, L*a*b*, paper black
  Input/Stats.cs                       percentiles (numpy), robust sigma, Otsu, SeededRandom
  Input/IFrameReader.cs, FitsReader.cs, ImageSharpReader.cs, IccProfileInfo.cs, IccPaperBlack.cs (the Dmax of a printer profile, R-028), ImageLoader.cs,
        FitsWriter.cs (the saved FITS with a curve applied, R-145; the crop of a FITS, copied from its bytes, R-181), AtomicFile.cs (a file written whole or not at all, R-005, R-145),
        TiffWriter.cs (the saved 16-bit TIFF of the paper fit, R-177, and the TIFF of a crop, 16 or 8 bits, R-181), IccProfiles.cs (the sRGB profile the fit embeds when a colour input has none),
        PngWriter.cs (the PNG of a crop, through ImageSharp's encoder, R-181)
  Input/Wcs.cs                         the TAN WCS of a plate-solved FITS, pixel <-> sky (R-018)
  Input/Astrometry.cs                  unit vectors, separation, B1950 -> J2000, galactic latitude
  Input/DarkNebulaCatalogue.cs, ldn.txt  the Lynds catalogue (embedded resource) and its reader
  Analysis/FileFacts.cs, BitDepthAnalyzer.cs, CropAnalyzer.cs, TonalAnalyzer.cs,
           FrameCrop.cs (the crop rectangle for a frame: the largest, a move, a resize from a corner, its figures; R-180),
           DustAnalyzer.cs (the five classes of the patches, by the band or by the modelled sky, the one measurement of the dust and the sky, the catalogue's clouds),
           PrintStretchSimulator.cs (the grid, the ladder, the recommendation, the cloud rows),
           PrintPreview.cs (a row as an image, for the preview window),
           ToneCurve.cs, CurveAdvisor.cs (the suggested curves: spline, anchors, recipe, the dust move, evidence; R-140 to R-143, R-184),
           GamutAnalyzer.cs (the share outside the paper's gamut, R-144),
           GamutFit.cs (the paper fit: the table of the largest chroma over L* and hue, the target under the warning, the knee, the recipe; R-175, R-176, R-187),
           SoftProof.cs (the soft proof: the profile's tables per intent, the display step; R-160 to R-162),
           NoiseAnalyzer.cs, BackgroundAnalyzer.cs,
           StarAnalyzer.cs, PrintSizeAnalyzer.cs, QuantizationAnalyzer.cs, JpegAnalyzer.cs
  Report/Recommendation.cs             Verdict, Topic, Recommendation, VerdictText
  Report/Recommendations.cs            the rules
  Report/ReportWriter.cs               the text
  Report/Fmt.cs                        invariant number formatting; the ** marks of a because (ADR 0063)
  Report/RunReport.cs                  banner, warranty
  Report/CurveTexts.cs                 the Editare Curbe tab's sentences and the HISTORY text
  Report/ProofTexts.cs                 the Soft proof tab's sentences
  Report/GamutFitTexts.cs              the Culori pentru hartie tab's sentences, the HISTORY and description texts
  Report/CropTexts.cs                  the Crop with aspect ratio tab's sentences, the proposed name, the HISTORY and description texts
  Runs/AnalysisRun.cs                  the chain, AnalysisResult, RefusedImageException
  Runs/CurveRun.cs                     the second run, after the analysis: CurveSet, CurveExport
  Runs/ProofRun.cs                     the third run, after the analysis: ProofSet (ADR 0066)
  Runs/GamutFitRun.cs                  the fourth run, after the analysis: GamutFitSet, GamutFitExport (ADR 0083)
  Runs/CropRun.cs                      the crop: the reduced copy, CropOutput (the kind of file), CropExport (ADR 0098)
  Logging/LogSetup.cs                  the diagnostic log's configuration, its first and last lines (ADR 0069)
  Logging/LogText.cs                   how a value is written in the log; a result record's figures
  Logging/RunClock.cs                  a run's start and done lines, with the time of each stage
  Parameters.cs, Thresholds.cs, ThirdParty.cs, Version.cs
  Language.cs                          the interface language: Tr.Pick, the --lang parser (ADR 0048)

AstroPhotoAnalyzer/                    Program.cs, Options.cs, AnalyzerCli.cs

AstroPhotoAnalyzer.Wpf/
  App.xaml(.cs), MainWindow.xaml(.cs), Theme/Dark.xaml
  app.manifest                         per-monitor DPI awareness, embedded in the executable (R-190)
  Loggers.cs                           the names of the window's loggers in the diagnostic log
  Interop/DarkTitleBar.cs, Interop/ScreenArea.cs, Mvvm/ObservableObject.cs, Mvvm/RelayCommand.cs
  Presentation/AppIcon.cs, BarsCanvas.cs, CurveCanvas.cs, Converters.cs, RasterBitmaps.cs, VerdictPalette.cs,
               TExtension.cs (a XAML text in both languages), Emphasis.cs (a because's ** marks in bold, R-112),
               AccessibleTabControl.cs (the window's tabs, their content in the UI Automation tree, R-157),
               ZoomPanViewer.cs (the soft proof's viewer: wheel zoom, drag pan, double-click fit, R-163),
               BeforeAfterViewer.xaml(.cs) (two images compared across a dragged line, over that viewer, R-179),
               SplitDivider.cs (the line: its place, its handle, what a press grabs, R-179),
               CropViewer.cs (the image with the crop rectangle over it and the drags that move it, R-183),
               UnclippedTextBlock.cs (a text never cut to its place: a cloud's name over its circle, R-130),
               Manual.cs (the wiki manual's sections and addresses, which Help and F1 open, R-186),
               ExternalLink.cs (an address opened in the browser: a link of "Despre", the manual)
  ViewModels/MainViewModel.cs, ParameterFields.cs, ResultTabs.cs, Rows.cs, AboutViewModel.cs,
             MapViewModel.cs (the map window, R-130), PreviewWindowViewModel.cs (the preview window, R-131),
             IccPickerViewModel.cs (the profile window, R-132),
             WindowSettings.cs (the remembered settings file, R-156),
             CurvesTab.cs (the Editare Curbe tab, its box for the dust move and the curve window, R-146, R-147, R-185),
             SoftProofTab.cs (the Soft proof tab and its window, R-163),
             GamutFitTab.cs (the Culori pentru hartie tab, R-178, R-179)
  Views/ReportView, TonesView, ExportView, ResolutionView, BackgroundView, CurvesView, GamutFitView, SoftProofView,
        SoftProofControls (.xaml),
        ResultViews.xaml.cs, AboutWindow.xaml(.cs), BusyOverlay.xaml(.cs),
        MapWindow.xaml, PreviewWindow.xaml, CurveWindow.xaml, SoftProofWindow.xaml, OverlayWindows.xaml.cs,
        IccPickerWindow.xaml(.cs)

AstroPhotoAnalyzer.Tests/              see testing.md; Golden/*.txt and *.en.txt; testdata/ (manifest, README; the large files outside git, ADR 0088);
                                       RunsInRomanian, LanguageTests, RomanianWords (language.md)
                                       ProgramTests (the console's outputs in UTF-8, R-191)
AstroPhotoAnalyzer.Wpf.Tests/          StaFixture, WindowSmokeTests, CultureTests, ParameterFieldsTests, ViewModelTests, OverlayWindowTests, IccPickerTests,
                                       MapWindowLayoutTests (the map's names and its left column, R-130),
                                       AppManifestTests (the manifest in the built files, the views on a DPI change, R-190),
                                       ProfileBarTests (the bar's profile and the settings, R-155, R-156),
                                       RunsInRomanian, AppLanguageTests, WindowEnglishTests,
                                       EmphasisTests (the bold marks, R-112), ExportTabTests (the Export tab's facts, R-114)
```
