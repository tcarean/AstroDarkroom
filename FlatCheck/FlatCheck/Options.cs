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

// Options.cs - the parsing of the command-line arguments.
//
// Since phase 8 the flags may come anywhere: "flatcheck --expo f.fit" and
// "flatcheck f.fit --expo" are equivalent. Before, args[0] was ALWAYS the image's path, so a
// flag put first was swallowed as a file name and failed with
// "Could not find file '--expo'".
//
// Parse does not throw: it returns an Options with Error set, and FlatCheckCli writes it to
// stderr and exits with 1.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NLog;
using static FlatCheck.Ui;

namespace FlatCheck
{
    /// <summary>The mode a command line asks for, by R-003's precedence: the first of these
    /// whose flag is set wins, from <see cref="Lenses"/> down to <see cref="Structure"/>, the
    /// default without a flag.</summary>
    internal enum Mode
    {
        /// <summary>Structure, the default: no mode flag.</summary>
        Structure,
        /// <summary><c>--light</c>, on a frame or a folder.</summary>
        Light,
        /// <summary><c>--expo</c>.</summary>
        Expo,
        /// <summary><c>--histeq</c>.</summary>
        Histeq,
        /// <summary><c>--against</c>.</summary>
        Against,
        /// <summary><c>--synthetic</c>.</summary>
        Synthetic,
        /// <summary><c>--lenses</c>.</summary>
        Lenses,
    }

    /// <summary>
    /// The console's command line, parsed: the input file, the mode flags and their values,
    /// or the error that stopped the parse.
    /// </summary>
    internal sealed class Options
    {
        /// <summary>The diagnostic log: the paths that could not be normalised (R-110).</summary>
        static readonly Logger Log = LogManager.GetLogger("Cli");

        /// <summary>The mode the flags ask for, decided once by <see cref="Parse"/> (R-003);
        /// the dispatch and the log's <c>mode=</c> line both read it, so a mode cannot be in one
        /// and not the other.</summary>
        internal Mode Mode;

        internal string Image;
        internal bool Light;
        internal bool Expo;
        internal bool Sky;

        // Mode 5: Siril's "Histogram" view. It has no verdict; -o is where the picture is
        // written, and --rainbow colours it with Siril's false-colour table (the one-layer
        // view, ADR 0063). --rainbow alone is an error: it modifies this mode's picture only.
        internal bool Histeq;
        internal bool Rainbow;

        // The synthetic flat and the comparison. --lenses needs no input file: its positional
        // words become Lens.
        internal string Synthetic;
        internal string Lens;
        internal ProfileSource? Source;
        internal double? Focal;
        internal double? FStop;
        internal double? Crop;
        internal string Profiles;
        internal bool Lenses;
        internal string Against;

        /// <summary>
        /// A raw from beside the master, for the structure mode: the aperture and the lens ID
        /// are read from it, as in the window, and the master's vignetting is compared with the
        /// lens's profiles. With --lens instead, the lenses come from the text.
        /// </summary>
        internal string Raw;

        internal string OutPng = "flatcheck.png";
        internal double? Sat;
        internal double? Black;

        // The file pattern for --light on a folder. The default and its reason sit in
        // SeriesFinder, beside the matching itself - the WPF application uses the same
        // convention, and it has no command line to receive it from.
        internal string Pattern = SeriesFinder.DefaultPattern;

        // The diagonal field, in degrees, declared by the user. The way out for when the header
        // does not say enough (a DSLR without XPIXSZ) or when the conservative full-frame
        // assumption does a small sensor an injustice. It is not a force flag: it tells the
        // tool the truth, it does not ask it to ignore it.
        internal double? Fov;

        internal bool Help;
        internal string Error;

        static readonly HashSet<string> BoolFlags = new()
        { "--light", "--expo", "--sky", "--histeq", "--rainbow", "--lenses", "-h", "--help" };

        static readonly HashSet<string> ValueFlags = new()
        { "-o", "--out", "--sat", "--black", "--pattern", "--fov",
          "--synthetic", "--lens", "--source", "--focal", "--fstop", "--crop", "--profiles", "--against", "--raw" };

        /// <summary>
        /// Parses the command line: flags anywhere, one positional input file (with --lenses
        /// none: the words that are not options are its search text), each value checked for
        /// its type and range. Does not throw.
        /// </summary>
        /// <param name="args">The arguments as the process received them.</param>
        /// <returns>The options; <see cref="Help"/> set for no argument or -h/--help, and
        /// <see cref="Error"/> set, in <see cref="Ui.Current"/>, when the line is wrong.</returns>
        internal static Options Parse(string[] args)
        {
            var o = new Options();
            if (args.Length == 0 || args.Contains("-h") || args.Contains("--help"))
            {
                o.Help = true;
                return o;
            }

            var positional = new List<string>();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];

                if (BoolFlags.Contains(a))
                {
                    if (a == "--light") o.Light = true;
                    else if (a == "--expo") o.Expo = true;
                    else if (a == "--sky") o.Sky = true;
                    else if (a == "--histeq") o.Histeq = true;
                    else if (a == "--rainbow") o.Rainbow = true;
                    else if (a == "--lenses") o.Lenses = true;
                    continue;
                }

                if (ValueFlags.Contains(a))
                {
                    if (i + 1 >= args.Length)
                        return o.Fail(T($"missing value for {a}", $"lipseste valoarea pentru {a}"));
                    string v = args[i + 1];
                    if (BoolFlags.Contains(v) || ValueFlags.Contains(v))
                        return o.Fail(T($"{a} expects a value, but got the flag {v}", $"{a} asteapta o valoare, dar a primit flagul {v}"));
                    i++;

                    switch (a)
                    {
                        case "-o":
                        case "--out": o.OutPng = v; break;
                        case "--sat":
                            if (!TryNum(v, out var sat)) return o.Fail(T($"--sat expects a number, got '{v}'", $"--sat asteapta un numar, a primit '{v}'"));
                            o.Sat = sat; break;
                        case "--black":
                            if (!TryNum(v, out var blk)) return o.Fail(T($"--black expects a number, got '{v}'", $"--black asteapta un numar, a primit '{v}'"));
                            o.Black = blk; break;
                        case "--pattern":
                            if (v.Length == 0) return o.Fail(T("--pattern expects a file pattern, got an empty string", "--pattern asteapta un tipar, a primit sirul gol"));
                            o.Pattern = v; break;
                        case "--fov":
                            if (!TryNum(v, out var fov)) return o.Fail(T($"--fov expects a number, got '{v}'", $"--fov asteapta un numar, a primit '{v}'"));
                            if (fov <= 0 || fov >= 180)
                                return o.Fail(T($"--fov expects degrees between 0 and 180, got {v}", $"--fov asteapta grade intre 0 si 180, a primit {v}"));
                            o.Fov = fov; break;
                        case "--synthetic":
                            if (v.Length == 0) return o.Fail(T("--synthetic expects the path of the FITS file to write, got an empty string", "--synthetic asteapta calea fisierului FITS de scris, a primit sirul gol"));
                            o.Synthetic = v; break;
                        case "--lens": o.Lens = v; break;
                        case "--source":
                            if (string.Equals(v, "adobe", StringComparison.OrdinalIgnoreCase)) o.Source = ProfileSource.Adobe;
                            else if (string.Equals(v, "lensfun", StringComparison.OrdinalIgnoreCase)) o.Source = ProfileSource.Lensfun;
                            else return o.Fail(T($"--source expects 'adobe' or 'lensfun', got '{v}'", $"--source asteapta 'adobe' sau 'lensfun', a primit '{v}'"));
                            break;
                        case "--focal":
                            if (!TryNum(v, out var focal) || focal <= 0) return o.Fail(T($"--focal expects millimetres, got '{v}'", $"--focal asteapta milimetri, a primit '{v}'"));
                            o.Focal = focal; break;
                        case "--fstop":
                            if (!TryNum(v, out var fstop) || fstop <= 0) return o.Fail(T($"--fstop expects an f-number, got '{v}'", $"--fstop asteapta un f-numar, a primit '{v}'"));
                            o.FStop = fstop; break;
                        case "--crop":
                            if (!TryNum(v, out var cropf) || cropf <= 0) return o.Fail(T($"--crop expects a crop factor, got '{v}'", $"--crop asteapta un crop factor, a primit '{v}'"));
                            o.Crop = cropf; break;
                        case "--profiles":
                            if (v.Length == 0) return o.Fail(T("--profiles expects a folder, got an empty string", "--profiles asteapta un folder, a primit sirul gol"));
                            o.Profiles = v; break;
                        case "--raw":
                            if (v.Length == 0) return o.Fail(T("--raw expects a raw file, got an empty string", "--raw asteapta un fisier raw, a primit sirul gol"));
                            o.Raw = v; break;
                        case "--against":
                            if (v.Length == 0) return o.Fail(T("--against expects a second flat, got an empty string", "--against asteapta un al doilea flat, a primit sirul gol"));
                            o.Against = v; break;
                    }
                    continue;
                }

                // a token that starts with '-' and is not a number is a misspelt flag
                if (a.Length > 1 && a[0] == '-' && !TryNum(a, out _))
                    return o.Fail(T($"unknown option: {a}", $"optiune necunoscuta: {a}"));

                positional.Add(a);
            }

            if (o.Lenses)
            {
                // --lenses is a list, not an analysis: it reads no input file, and the words
                // that are not options are the text it searches, as --lens gives it. They used
                // to be taken as an input file and dropped, so "--lenses tokina", the form the
                // "no lens matches" refusal recommends, printed every lens (R-070, ADR 0115).
                if (positional.Count > 0)
                {
                    string text = string.Join(" ", positional);
                    if (o.Lens != null)
                        return o.Fail(T($"--lenses got its text twice (\"{text}\" and --lens \"{o.Lens}\"); give it once",
                                        $"--lenses a primit textul de doua ori (\"{text}\" si --lens \"{o.Lens}\"); da-l o singura data"));
                    o.Lens = text;
                }
            }
            else
            {
                if (positional.Count == 0) return o.Fail(T("missing input file", "lipseste fisierul de intrare"));
                if (positional.Count > 1)
                    return o.Fail(T("expected a single input file, got: ", "astept un singur fisier de intrare, am primit: ") + string.Join(", ", positional));
                o.Image = positional[0];
            }

            // The synthetic file is not written over the reference: it would destroy the only
            // master photographed, the one the synthetic is compared with.
            if (o.Synthetic != null && SamePath(o.Synthetic, o.Image))
                return o.Fail(T("--synthetic cannot write over the reference frame; give another path", "--synthetic nu poate scrie peste cadrul de referinta; da alta cale"));

            // Nor over any other file the run reads, and the map neither (R-137, ADR 0108):
            // "master.fit -o master.fit" printed its report and then replaced the master with
            // the PNG. Checked whatever the mode, a mode that writes no map included: such a
            // line is a slip, and a refusal costs less than a guess. A series' frames are
            // known only from the disk, so FlatCheckCli checks those (SeriesFrameAtOutput).
            if (o.Synthetic != null && SamePath(o.Synthetic, o.Raw))
                return o.Fail(T("--synthetic cannot write over the raw given with --raw; give another path", "--synthetic nu poate scrie peste raw-ul dat cu --raw; da alta cale"));
            if (SamePath(o.OutPng, o.Image) || SamePath(o.OutPng, o.Against) || SamePath(o.OutPng, o.Raw))
                return o.Fail(T($"-o cannot write the picture over an input file ({o.OutPng}); give another path", $"-o nu poate scrie poza peste un fisier de intrare ({o.OutPng}); da alta cale"));

            // --rainbow modifies the --histeq picture and nothing else: alone it is a typo, and
            // a plain picture written in silence would hide it (R-104).
            if (o.Rainbow && !o.Histeq)
                return o.Fail(T("--rainbow goes with --histeq: it colours that mode's picture", "--rainbow merge cu --histeq: coloreaza poza acelui mod"));

            // --sat 0 would make rng = 0 and every percentage would come out NaN/infinite
            double black = o.Black ?? 0.0;
            if (o.Sat.HasValue && o.Sat.Value <= black)
                return o.Fail(T($"--sat ({o.Sat.Value:F0}) must be greater than --black ({black:F0})", $"--sat ({o.Sat.Value:F0}) trebuie sa fie mai mare decat --black ({black:F0})"));

            o.Mode = ModeOf(o);
            return o;
        }

        /// <summary>The mode the flags ask for, by R-003's precedence: the first match in a
        /// fixed order, which is the mutual exclusion the requirement promises. A new mode is
        /// one more line here, where its precedence belongs.</summary>
        /// <param name="o">The parsed flags.</param>
        /// <returns>The mode.</returns>
        static Mode ModeOf(Options o)
            => o.Lenses ? Mode.Lenses
             : o.Synthetic != null ? Mode.Synthetic
             : o.Against != null ? Mode.Against
             : o.Histeq ? Mode.Histeq
             : o.Expo ? Mode.Expo
             : o.Light ? Mode.Light
             : Mode.Structure;

        /// <summary>
        /// The frame of a <c>--light</c> series that <c>-o</c> would be written over (R-137):
        /// the one check of an output against the inputs that needs the disk, so it is the
        /// run's and not the parse's. Lists the folder as the series run will; what that
        /// listing throws on a folder that cannot be read is thrown here.
        /// </summary>
        /// <returns>The refusal, in the run's language, when <see cref="Image"/> is a folder,
        /// the mode is <c>--light</c> and <see cref="OutPng"/> names a file the pattern
        /// matches there; null otherwise.</returns>
        internal string SeriesFrameAtOutput()
        {
            if (Mode != Mode.Light || !System.IO.Directory.Exists(Image)) return null;
            foreach (string frame in SeriesFinder.Find(Image, Pattern))
                if (SamePath(OutPng, frame))
                    return T($"-o cannot write the picture over a frame of the series ({OutPng}); give another path", $"-o nu poate scrie poza peste un cadru din serie ({OutPng}); da alta cale");
            return null;
        }

        /// <summary>Records the parse error.</summary>
        /// <param name="message">The error, in the run's language, as the user will read it.</param>
        /// <returns>This instance, so a parse can end with <c>return o.Fail(...)</c>.</returns>
        Options Fail(string message) { Error = message; return this; }

        /// <summary>The same path on disk, after normalisation; case-insensitive on
        /// Windows.</summary>
        /// <param name="a">A path, or null.</param>
        /// <param name="b">Another path, or null.</param>
        /// <returns>True when both name the same file; false when either is null. A path
        /// that cannot be normalised is compared as text, ignoring case.</returns>
        internal static bool SamePath(string a, string b)
        {
            if (a == null || b == null) return false;
            string fa, fb;
            try { fa = System.IO.Path.GetFullPath(a); fb = System.IO.Path.GetFullPath(b); }
            catch (Exception e)
            {
                Log.Debug(e, "a path could not be normalised (" + a + ", " + b + "); compared as text");
                return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
            }
            var cmp = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            return string.Equals(fa, fb, cmp);
        }

        /// <summary>
        /// Parses a finite number in the invariant culture: a dot for the decimals, an optional
        /// sign and exponent, blanks around it, nothing else (R-005, ADR 0102). A comma is refused, whether meant
        /// as the decimal sign or as a thousands separator: <c>NumberStyles.Any</c> dropped it
        /// wherever it stood, so "2,8" was 28. "NaN", "Infinity" and a value too large for a
        /// double are refused too, since no range check written as "at or below" stops them.
        /// </summary>
        /// <param name="s">The text.</param>
        /// <param name="v">The number; meaningless when the text is not one.</param>
        /// <returns>True when the text is a finite number.</returns>
        static bool TryNum(string s, out double v)
            => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && double.IsFinite(v);
    }
}
