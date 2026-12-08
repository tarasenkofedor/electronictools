// The moving logo on the Welcome page. A line of liquid light comes in from the left, stops, rises up and down into the stem of the E,
// and then all three arms flow out together. It is one closed outline at every moment; no part is ever added.
//
// The upper half of the shape is a simple polygon (line, stem, arms), mirrored at y = 64 on the logo's 128 x 128 grid. Every corner bends
// the outline around it, like surface tension:   point(s) = polygon(s) + sum of turn * reach * Bend((s - corner) / reach)
// A big reach looks liquid, a small one gives the logo's own corners. An arm of length 0 changes nothing, a short one is a soft swelling.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace ElectronicTools
{
    public sealed class Prism : FrameworkElement
    {
        /// <summary>Seconds until the logo is finished.</summary>
        public const double Done = 2.4;
        public static readonly DependencyProperty TimeProperty = DependencyProperty.Register("Time", typeof(double), typeof(Prism), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        public double Time { get { return (double)GetValue(TimeProperty); } set { SetValue(TimeProperty, value); } }

        struct Corner { public double X, Y, Reach, S, Dx, Dy; }   // S = distance along the polygon, Dx and Dy = direction after the corner
        struct Spot { public double X, Y, S, Dx, Dy; }

        // Start, how long the push lasts (seconds), speed and damping of each move.
        static readonly double[] Fly = { -0.05, 0.25, 12, 0.95 }, Stem = { 0.45, 0.3, 11, 0.88 }, Tail = { 0.48, 0.36, 11, 0.9 }, Arms = { 0.96, 0.35, 9, 0.88 };
        const double Line = 4, Length = 165, Liquid = 12, Tall = 33.62;   // half thickness and length of the line, reach while liquid, half height of the stem
        // Reach of the finished logo's corners: stem, arm tip above and below, inner corners of the outer and middle arm, middle tip.
        static readonly double[] Sharp = { 2.48, 3.62, 2.5, 2.5, 3.14, 3.14 };
        static readonly double[] At = { 0.17, 0.25, 0.33, 0.42, 0.5, 0.58, 0.67, 0.75, 0.83, 0.92, 1 };
        static readonly Color[][] Colours = new[]
        {
            "#F4FBFD #F3FAFD #EFF2FD #E7E5FC #DFD8FB #D7CAFA #CFBCF8 #C7AEF6 #C0A1F3 #B893F1 #B184EE",
            "#F4FCFD #F3FBFD #EBF8FD #DFF2FC #D1EDFB #C4E7FA #B5E1FA #A6DAF9 #97D3F8 #87CCF7 #76C4F6",
            "#F4FCFD #F2FBFC #E8F9F6 #D7F5EC #C5F1E1 #B2EDD6 #9EE7C9 #89E0BB #72D9AD #58D29E #35CB90"
        }.Select(s => s.Split(' ').Select(c => (Color)ColorConverter.ConvertFromString(c)).ToArray()).ToArray();
        static readonly Brush Light = FadeIn();
        readonly DrawingGroup logo;

        /// <param name="logo">The real logo: an empty frame, the tile, then the letter.</param>
        public Prism(DrawingGroup logo) { this.logo = logo; }

        protected override void OnRender(DrawingContext dc)
        {
            dc.PushTransform(new ScaleTransform(ActualWidth / 128, ActualHeight / 128));
            if (Time >= Done) dc.DrawDrawing(logo);
            else { dc.DrawDrawing(logo.Children[1]); DrawLiquid(dc, Time); }
            dc.Pop();
        }

        static double Mix(double a, double b, double k) { return a + (b - a) * k; }
        static double Part(double t, double a, double b) { return Math.Min(1, Math.Max(0, (t - a) / (b - a))); }
        static double Smooth(double k) { return k * k * k * (k * (6 * k - 15) + 10); }
        static double Inner(double x) { return 17.5 + (x - 48) * 8.5 / 54; }    // lower edge of the upper arm, measured from the middle
        static double Middle(double x) { return 7 + (x - 48) * 2 / 46; }        // edge of the middle arm

        // From 0 to 1 like a damped spring whose target also needs a moment to get there: soft start, soft finish.
        static double Flow(double t, double[] move) { return (Run(t - move[0], move[2], move[3]) - Run(t - move[0] - move[1], move[2], move[3])) / move[1]; }
        static double Run(double t, double w, double z)
        {
            if (t <= 0) return 0;
            var v = w * Math.Sqrt(1 - z * z);
            return t - 2 * z / w + Math.Exp(-z * w * t) * (2 * z / w * Math.Cos(v * t) + (2 * z * z - 1) / v * Math.Sin(v * t));
        }

        static double Bend(double x) { x = Math.Abs(x); return x >= 1 ? 0 : (3 - 8 * x + 6 * x * x - x * x * x * x) / 16; }
        static double Slope(double x) { return Math.Abs(x) >= 1 ? 0 : (12 * x - 4 * x * x * x - (x < 0 ? -8 : 8)) / 16; }

        static void DrawLiquid(DrawingContext dc, double t)
        {
            var sharp = Smooth(Part(t, 1.3, 2.15));   // 0 = liquid, 1 = the finished logo
            Func<double[], double> go = m => Mix(Flow(t, m), 1, sharp);
            Func<int, double> reach = i => Mix(Liquid, Sharp[i], sharp);
            double up = go(Stem), drawn = go(Tail), out_ = go(Arms);
            double right = Mix(-122, 48, go(Fly)), left = right - 20, rest = Length * (1 - drawn), end = left - rest;   // what is left of the line
            var thin = Mix(Line, 9, 1 - Smooth(Part(rest, 0, 34)));   // the last of the line melts into the stem
            double tip = right + 54 * out_, midTip = right + 46 * out_, high = Mix(Line, Tall, up), k = Math.Min(1, high / Tall), tilt = 1.62 * Smooth(Part(out_, 0, 1));
            Func<double, double> top = x => high - tilt + (x - left) * 12 / 74 * tilt / 1.62, low = x => Inner(x - right + 48) * k, mid = x => Middle(x - right + 48) * k;
            // round fronts: each corner is cut off by this much before it is bent
            Func<double, double> room = x => (x - right) * (x - right) / ((x - right) * (x - right) + 200);
            double cut = 1 - sharp, c0 = Math.Min(cut * 6.5, (high - thin) * 0.4 + 0.01), c1 = cut * 6 * room(tip), c2 = cut * 5 * room(midTip), half = (tip + right) / 2, midHalf = (midTip + right) / 2;
            var shoulder = Mix(thin, high - tilt - c0, 0.5);

            var c = new List<Corner>();
            Action<double, double, double> add = (x, h, r) => c.Add(new Corner { X = x, Y = 64 - h, Reach = r });
            add(end, 0, 0);
            add(end, thin, Mix(24, Liquid, Smooth(Part(drawn, 0.4, 0.95))));
            add(rest > 16 ? end + 16 : left, thin, Liquid);
            add(left, thin, Liquid);
            add(left, shoulder, Liquid);
            add(left, high - tilt - c0, reach(0));
            add(left + c0, top(left + c0), reach(0));
            add(half - c0, top(half - c0), Liquid);
            add(tip - c0, top(tip - c0), reach(1));
            add(tip, top(tip) - c0, reach(1));
            add(tip, low(tip) + c1, reach(2));
            add(tip - c1, low(tip - c1), reach(2));
            add(half, low(half), Liquid);
            add(right, 17.5 * k, reach(3));
            add(right, 7 * k, reach(4));
            add(midHalf, mid(midHalf), Liquid);
            add(midTip - c2, mid(midTip - c2), reach(5));
            add(midTip, mid(midTip) - c2, reach(5));
            add(midTip, 0, 0);

            Spot a, b;   // where the stem ends and the coloured pieces begin: at the left shoulder, and in the gap between the arms
            var all = Outline(c, new Point(left, 64 - shoulder), new Point(right, 64 - 12.25 * k), out a, out b);
            dc.DrawGeometry(Light, null, Shape(all.Concat(Mirror(all).Skip(1)).ToList()));
            if (a.X < -50) return;   // the line is still fading in
            var from = 28 + Math.Max(0, b.X - 48);
            var outer = all.Where(p => p.S >= a.S && p.S <= b.S).ToList();
            var inner = all.Where(p => p.S >= b.S).ToList();
            dc.DrawGeometry(Colour(0, from), null, Shape(outer));
            dc.DrawGeometry(Colour(2, from), null, Shape(Mirror(outer)));
            dc.DrawGeometry(Colour(1, from), null, Shape(inner.Concat(Mirror(inner).Skip(1)).ToList(), new Point(b.X - 8, 128 - b.Y), new Point(b.X - 8, b.Y)));
        }

        // The bent outline of the upper half, as spots that are close enough for smooth curves between them.
        static List<Spot> Outline(List<Corner> corners, Point first, Point second, out Spot a, out Spot b)
        {
            var p = new List<Corner>();
            for (var i = 0; i < corners.Count; i++)
                if (i == 0 || i == corners.Count - 1 || Distance(corners[i], p[p.Count - 1]) > 1e-7) p.Add(corners[i]);
            double s = 0;
            for (var i = 0; i < p.Count; i++)
            {
                var q = p[i];
                q.S = s;
                if (i + 1 < p.Count)
                {
                    var l = Math.Max(1e-9, Distance(p[i + 1], q));
                    q.Dx = (p[i + 1].X - q.X) / l;
                    q.Dy = (p[i + 1].Y - q.Y) / l;
                    s += l;
                }
                p[i] = q;
            }
            // Every corner also works from the mirrored half, past both ends.
            var turns = new List<Corner>();
            for (var i = 1; i < p.Count - 1; i++)
            {
                double x = p[i].Dx - p[i - 1].Dx, y = p[i].Dy - p[i - 1].Dy, r = p[i].Reach;
                if (Math.Abs(x) + Math.Abs(y) < 1e-9) continue;
                turns.Add(new Corner { S = p[i].S, Reach = r, Dx = x, Dy = y });
                turns.Add(new Corner { S = -p[i].S, Reach = r, Dx = x, Dy = -y });
                turns.Add(new Corner { S = 2 * s - p[i].S, Reach = r, Dx = x, Dy = -y });
            }
            double m0 = Nearest(p, first), m1 = Nearest(p, second);
            var stops = new List<double> { 0, s, m0, m1 };
            foreach (var t in turns) for (var i = -2; i <= 2; i++) { var v = t.S + t.Reach * i / 2; if (v > 0 && v < s) stops.Add(v); }
            stops.Sort();
            var spots = new List<Spot>();
            for (var i = 0; i < stops.Count; i++) if (i == 0 || stops[i] - stops[i - 1] > 1e-3) spots.Add(Place(p, turns, stops[i]));
            a = Place(p, turns, m0);
            b = Place(p, turns, m1);
            return spots;
        }

        static double Distance(Corner a, Corner b) { return Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)); }

        static double Nearest(List<Corner> p, Point to)
        {
            double best = 0, far = double.MaxValue;
            for (var i = 0; i + 1 < p.Count; i++)
            {
                var k = Math.Min(p[i + 1].S - p[i].S, Math.Max(0, (to.X - p[i].X) * p[i].Dx + (to.Y - p[i].Y) * p[i].Dy));
                double x = p[i].X + p[i].Dx * k - to.X, y = p[i].Y + p[i].Dy * k - to.Y, d = x * x + y * y;
                if (d < far) { far = d; best = p[i].S + k; }
            }
            return best;
        }

        static Spot Place(List<Corner> p, List<Corner> turns, double s)
        {
            var i = 0;
            while (i < p.Count - 2 && p[i + 1].S <= s) i++;
            var r = new Spot { S = s, X = p[i].X + p[i].Dx * (s - p[i].S), Y = p[i].Y + p[i].Dy * (s - p[i].S), Dx = p[i].Dx, Dy = p[i].Dy };
            foreach (var t in turns)
            {
                var u = (s - t.S) / t.Reach;
                if (u <= -1 || u >= 1) continue;
                double bend = t.Reach * Bend(u), slope = Slope(u);
                r.X += t.Dx * bend;
                r.Y += t.Dy * bend;
                r.Dx += t.Dx * slope;
                r.Dy += t.Dy * slope;
            }
            return r;
        }

        static List<Spot> Mirror(List<Spot> spots) { return spots.Select(p => new Spot { S = p.S, X = p.X, Y = 128 - p.Y, Dx = -p.Dx, Dy = p.Dy }).Reverse().ToList(); }

        static Geometry Shape(List<Spot> p, params Point[] close)
        {
            var g = new StreamGeometry { FillRule = FillRule.Nonzero };
            if (p.Count < 2) return g;
            using (var c = g.Open())
            {
                c.BeginFigure(new Point(p[0].X, p[0].Y), true, true);
                for (var i = 1; i < p.Count; i++)
                {
                    Spot o = p[i - 1], q = p[i];
                    double h = Math.Abs(q.S - o.S) / 3, x = q.X - o.X, y = q.Y - o.Y;
                    if (Math.Abs(o.Dx * y - o.Dy * x) + Math.Abs(q.Dx * y - q.Dy * x) < 1e-3) c.LineTo(new Point(q.X, q.Y), false, false);
                    else c.BezierTo(new Point(o.X + o.Dx * h, o.Y + o.Dy * h), new Point(q.X - q.Dx * h, q.Y - q.Dy * h), new Point(q.X, q.Y), false, false);
                }
                foreach (var q in close) c.LineTo(q, false, false);
            }
            return g;
        }

        static Brush Colour(int n, double from)
        {
            var b = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(from, 0), EndPoint = new Point(104, 0) };
            for (var i = 0; i < At.Length; i++) b.GradientStops.Add(new GradientStop(Colours[n][i], At[i]));
            return b;
        }

        // White, but the line appears softly out of the dark on the far left.
        static Brush FadeIn()
        {
            var b = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(-116, 0), EndPoint = new Point(-50, 0) };
            b.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0xF4, 0xFC, 0xFD), 0));
            b.GradientStops.Add(new GradientStop(Color.FromRgb(0xF4, 0xFC, 0xFD), 1));
            b.Freeze();
            return b;
        }
    }
}
