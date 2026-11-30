using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace StinkJars.Deployment
{
    // All artwork uses local vector primitives. No fonts, images or services are fetched at runtime.
    internal static class Ink
    {
        private static readonly Dictionary<string, SolidColorBrush> Colors = new Dictionary<string, SolidColorBrush>();
        private static readonly Dictionary<string, Geometry> Paths = new Dictionary<string, Geometry>();
        internal static readonly FontFamily Sans = new FontFamily("Inter, Segoe UI, Arial");
        internal static readonly FontFamily Display = new FontFamily("Barlow Semi Condensed, Bahnschrift, Segoe UI, Arial");
        internal static readonly FontFamily Mono = new FontFamily("IBM Plex Mono, Consolas, Courier New");
        internal const string Base = "#101512", Paper = "#F0F3EA", Muted = "#A7B2A9";
        internal const string Faint = "#829087", Lime = "#C6F879", Rule = "#344037";

        internal static SolidColorBrush Color(string hex)
        {
            SolidColorBrush brush;
            if (!Colors.TryGetValue(hex, out brush))
            {
                brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
                brush.Freeze();
                Colors.Add(hex, brush);
            }
            return brush;
        }

        internal static Pen Stroke(string color, double width)
        {
            Pen pen = new Pen(Color(color), width);
            pen.Freeze();
            return pen;
        }

        internal static Geometry Shape(string data)
        {
            Geometry geometry;
            if (!Paths.TryGetValue(data, out geometry))
            {
                geometry = Geometry.Parse(data);
                geometry.Freeze();
                Paths.Add(data, geometry);
            }
            return geometry;
        }

        internal static void Path(DrawingContext d, string data, Brush fill, Pen outline)
        {
            d.DrawGeometry(fill, outline, Shape(data));
        }

        internal static void Line(DrawingContext d, double x1, double y1, double x2, double y2, string color, double width)
        {
            d.DrawLine(Stroke(color, width), new Point(x1, y1), new Point(x2, y2));
        }

        internal static void Box(DrawingContext d, double x, double y, double width, double height, string color)
        {
            d.DrawRectangle(Color(color), null, new Rect(x, y, width, height));
        }

        internal static LinearGradientBrush Gradient(bool horizontal, params string[] colors)
        {
            LinearGradientBrush brush = new LinearGradientBrush();
            brush.StartPoint = new Point(0, 0);
            brush.EndPoint = horizontal ? new Point(1, 0) : new Point(0, 1);
            for (int i = 0; i < colors.Length; i++)
                brush.GradientStops.Add(new GradientStop(Color(colors[i]).Color, (double)i / (colors.Length - 1)));
            brush.Freeze();
            return brush;
        }

        internal static double Text(DrawingContext d, string text, double x, double y, double size, string color,
            FontFamily font, FontWeight weight, double width, int lines)
        {
            FormattedText formatted = new FormattedText(text ?? "", CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, new Typeface(font, FontStyles.Normal, weight, FontStretches.Normal),
                size, Color(color));
            formatted.MaxTextWidth = width;
            formatted.MaxLineCount = lines;
            formatted.Trimming = TextTrimming.CharacterEllipsis;
            d.DrawText(formatted, new Point(x, y));
            return formatted.WidthIncludingTrailingWhitespace;
        }

        internal static void Label(DrawingContext d, string label, double x, double y, string color)
        {
            foreach (char letter in label)
                x += Text(d, letter.ToString(), x, y, 12, color, Mono, FontWeights.Normal, 32, 1) + 1.3;
        }

        internal static void Fit(DrawingContext d, string text, double x, double y, double width, double height,
            double preferredSize, double minimumSize, string color, FontWeight weight)
        {
            Typeface face = new Typeface(Sans, FontStyles.Normal, weight, FontStretches.Normal);
            for (double size = preferredSize; ; size = Math.Max(minimumSize, size - 2))
            {
                FormattedText line = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, size, Color(color));
                line.MaxTextWidth = width;
                if (line.Height <= height || size <= minimumSize)
                {
                    line.MaxTextHeight = height;
                    line.Trimming = TextTrimming.CharacterEllipsis;
                    d.DrawText(line, new Point(x, y));
                    return;
                }
            }
        }

        internal static void BrandMark(DrawingContext d, double x, double y)
        {
            d.PushTransform(new TranslateTransform(x, y));
            Path(d, "M 0,0 H 39 L 46,7 V 46 H 7 L 0,39 Z", Color(Lime), null);
            Pen pen = Stroke("#18231B", 2.4);
            Path(d, "M 13,18 H 33 M 15,21 L 12,25 V 33 Q 12,35 15,35 H 31 Q 34,35 34,32 V 25 L 31,21", null, pen);
            Path(d, "M 18,15 C 22,11 16,11 20,7 M 25,15 C 31,11 24,10 28,6 M 15,29 C 20,26 25,33 31,28", null, pen);
            d.Pop();
        }
    }

    internal static class Instrument
    {
        private const double Center = 986, Top = 235, Bottom = 432;
        private const string Chamber = "M 914,198 Q 914,207 899,217 Q 881,229 881,253 L 881,419 Q 881,444 902,450 C 944,461 1030,461 1070,450 Q 1091,444 1091,419 L 1091,253 Q 1091,230 1074,218 Q 1058,208 1058,198 Z";
        private static readonly DrawingGroup Back = StaticLayer(DrawBack);
        private static readonly DrawingGroup Front = StaticLayer(DrawFront);
        private static readonly Brush Liquid = Ink.Gradient(false, "#AEDF60", "#78AA47", "#497C3D");
        private static readonly Brush ErrorLiquid = Ink.Gradient(false, "#E4AE72", "#AA7656", "#73543E");

        private static DrawingGroup StaticLayer(Action<DrawingContext> draw)
        {
            DrawingGroup layer = new DrawingGroup();
            using (DrawingContext d = layer.Open()) draw(d);
            layer.Freeze();
            return layer;
        }

        private static void DrawBack(DrawingContext d)
        {
            // A slightly warmer illuminated area sits behind the glass on the instrument grid.
            d.DrawRectangle(Ink.Color("#141C17"), null, new Rect(760, 111, 460, 401));
            RadialGradientBrush glow = new RadialGradientBrush(Ink.Color("#253528").Color, Ink.Color("#141C17").Color);
            d.DrawEllipse(glow, null, new Point(986, 323), 224, 185);
            for (int x = 775; x < 1215; x += 16)
                for (int y = 126; y < 507; y += 16)
                    d.DrawRectangle(Ink.Color("#344138"), null, new Rect(x, y, 1, 1));
            Ink.Path(d, "M 760,133 V 111 H 783 M 1197,111 H 1220 V 133 M 760,490 V 512 H 783 M 1197,512 H 1220 V 490", null, Ink.Stroke("#57654F", 1));
            Ink.Label(d, "FILL LEVEL", 782, 128, Ink.Muted);
            Ink.Line(d, 786, 469, 1193, 469, "#2D392F", 1);
            Ink.Line(d, Center, 146, Center, 480, "#344337", 1);
            d.DrawEllipse(Ink.Color("#151C16"), null, new Point(Center, 463), 116, 13);
            d.DrawEllipse(Ink.Color("#0E1510"), null, new Point(Center, 464), 79, 8);

            Ink.Path(d, Chamber, Ink.Gradient(true, "#293932", "#19271F", "#253027", "#1E2A22", "#324138"), Ink.Stroke("#8D9E8F", 2));
            Ink.Path(d, "M 894,250 Q 899,227 920,219 M 1078,250 Q 1073,230 1050,219", null, Ink.Stroke("#71866F", 1.3));
            // Curved vapour lines remain visible above the liquid surface.
            Ink.Path(d, "M 940,355 C 923,319 978,310 956,278 C 946,262 949,247 966,231 M 975,353 C 956,333 984,318 994,297 C 1010,273 979,265 996,238 M 1009,347 C 1036,317 1009,303 1030,278 C 1037,268 1038,258 1032,246", null, Ink.Stroke("#435B45", 1.6));

            for (int i = 0; i <= 20; i++)
            {
                double y = Bottom - (Bottom - Top) * i / 20.0;
                bool major = i % 5 == 0;
                Ink.Line(d, 1115, y, 1115 + (major ? 16 : 6), y, major ? "#90A18E" : "#4E5F51", 1);
                if (major) Ink.Text(d, (i * 5).ToString(CultureInfo.InvariantCulture), 1139, y - 8, 12,
                    Ink.Muted, Ink.Mono, FontWeights.Normal, 48, 1);
            }
        }

        private static void DrawFront(DrawingContext d)
        {
            // Glass bevels and the two shoulders are drawn over the calibrated liquid.
            Ink.Path(d, Chamber, null, Ink.Stroke("#ABBAA8", 1.4));
            Ink.Path(d, "M 890,260 V 417 Q 890,436 905,441 M 897,254 V 368 M 1082,251 V 420 Q 1082,434 1071,440", null, Ink.Stroke("#7DA58C9B", 2.5));
            Ink.Path(d, "M 903,261 V 294 M 903,303 V 313 M 1075,268 V 352 M 1073,364 V 380", null, Ink.Stroke("#5CAFBDA9", 3.2));
            Ink.Path(d, "M 902,443 C 945,456 1028,456 1070,443 M 919,449 C 947,455 1023,456 1054,449", null, Ink.Stroke("#8DAB99", 1));
            // Metal neck, threaded collar and knurled lid.
            Ink.Path(d, "M 912,184 H 1060 V 202 C 1038,215 931,215 912,202 Z",
                Ink.Gradient(true, "#526154", "#A3ADA0", "#536152", "#6C7769", "#3F4C41"), Ink.Stroke("#839282", 1));
            Ink.Path(d, "M 913,197 C 943,207 1030,207 1058,197 M 913,202 C 949,212 1028,211 1058,202", null, Ink.Stroke("#354538", 1.5));
            Ink.Path(d, "M 897,167 C 906,149 1060,148 1075,167 V 187 C 1061,204 913,206 897,187 Z",
                Ink.Gradient(true, "#3B483D", "#8F9D8B", "#667565", "#536051", "#3C493E"), Ink.Stroke("#A1AC9A", 1.5));
            for (int i = 0; i < 27; i++)
            {
                double t = (i + 0.5) / 27.0;
                double x = 900 + 172 * t;
                double curve = 11 * Math.Sin(Math.PI * t);
                Ink.Line(d, x, 170 + curve, x, 184 + curve, "#3B493D", 2);
                Ink.Line(d, x + 1.7, 171 + curve, x + 1.7, 183 + curve, "#9BA893", 0.8);
            }
            d.DrawEllipse(Ink.Gradient(false, "#7D8B7A", "#A9B5A3", "#657263"), Ink.Stroke("#BBC6B3", 1.4),
                new Point(Center, 166), 89, 13.8);
            d.DrawEllipse(Ink.Gradient(false, "#758273", "#889684"), Ink.Stroke("#546452", 1),
                new Point(Center, 165), 74, 9.6);
            Ink.Path(d, "M 914,187 C 953,199 1025,197 1060,190", null, Ink.Stroke("#B8C6AF", 1));
            // Screen-printed wordmark on the front of the vessel.
            d.DrawRoundedRectangle(Ink.Color("#E1233027"), Ink.Stroke("#ACBFA3", 0.9), new Rect(948, 331, 76, 38), 4, 4);
            Ink.Text(d, "MSJ", 959, 332, 25, "#E1EADB", Ink.Display, FontWeights.Bold, 65, 1);
        }

        internal static void Draw(DrawingContext d, int? percent, bool failed)
        {
            d.DrawDrawing(Back);
            if (percent.HasValue)
            {
                double y = Bottom - (Bottom - Top) * percent.Value / 100.0;
                if (percent.Value > 0)
                {
                    d.PushClip(Ink.Shape(Chamber));
                    d.DrawRectangle(failed ? ErrorLiquid : Liquid, null, new Rect(880, y, 214, 464 - y));
                    d.DrawEllipse(Ink.Color(failed ? "#EDC29B" : "#C9F886"), Ink.Stroke(failed ? "#F4D4B2" : "#E4FFB3", 1.1),
                        new Point(Center, y), 105, 9);
                    // These fixed inclusions give the liquid texture. They never represent extra progress.
                    for (int i = 0; i < 24; i++)
                    {
                        double bx = 901 + ((i * 71) % 171);
                        double by = 245 + ((i * 43) % 197);
                        double radius = i % 4 == 0 ? 3 : 1.6;
                        if (by > y + 13) d.DrawEllipse(null, Ink.Stroke("#7284AD66", 0.9), new Point(bx, by), radius, radius);
                    }
                    d.Pop();
                }
                d.DrawLine(Ink.Stroke(failed ? "#E7AA77" : Ink.Lime, 1.5), new Point(1096, y), new Point(1111, y));
                d.DrawEllipse(Ink.Color(failed ? "#E7AA77" : Ink.Lime), null, new Point(1096, y), 2.5, 2.5);
            }
            d.DrawDrawing(Front);
        }
    }
}
