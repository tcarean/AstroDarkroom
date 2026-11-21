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

// TemplateTextTests.cs - what the theme's templates of several runs read as (R-112, R-119).

using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace AstroPhotoAnalyzer.Wpf.Tests;

/// <summary>
/// The texts two of the theme's templates compose from several runs. CR-020: written on three
/// lines, the runs of a text block had a space between them, the line break XAML keeps, so a
/// section heading read "1 .  Title" and an About component "Name  -  role".
/// </summary>
[Collection("fereastra")]
public class TemplateTextTests
{
    readonly StaFixture _sta;

    public TemplateTextTests(StaFixture sta) => _sta = sta;

    static IEnumerable<T> Descendants<T>(DependencyObject d) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(d, i);
            if (child is T t) yield return t;
            foreach (T deeper in Descendants<T>(child)) yield return deeper;
        }
    }

    /// <summary>The whole text of every text block a template shows for a row, runs joined as on screen.</summary>
    static List<string> TextsOf(string templateKey, object row)
    {
        var presenter = new ContentPresenter
        {
            Content = row,
            ContentTemplate = (DataTemplate)Application.Current.FindResource(templateKey),
        };
        WindowSmokeTests.Render(presenter, 600, 300);
        return Descendants<TextBlock>(presenter).Select(b => new TextRange(b.ContentStart, b.ContentEnd).Text).ToList();
    }

    [Fact]
    public void R112_ASectionHeadingIsItsNumberAFullStopAndItsTitle()
    {
        _sta.Invoke(() =>
        {
            List<string> texts = TextsOf("SectionTemplate", new SectionRow
            {
                Number = 1,
                Title = "Formatul de trimis",
                VerdictLabel = "OK",
                Recommendations = Array.Empty<RecommendationRow>(),
            });

            Assert.Contains("1. Formatul de trimis", texts);
        });
    }

    [Fact]
    public void R119_AnAboutComponentIsItsNameADashAndItsRole()
    {
        _sta.Invoke(() =>
        {
            List<string> texts = TextsOf("ComponentRowTemplate", new ComponentRow
            {
                Name = "Wacton.Unicolour",
                Role = "evaluating the tables of a printer ICC profile",
                Licence = "MIT",
                Copyright = "Copyright (c) 2022-2026 William Acton",
                Url = "https://github.com/waacton/Unicolour",
            });

            Assert.Contains("Wacton.Unicolour - evaluating the tables of a printer ICC profile", texts);
        });
    }
}
