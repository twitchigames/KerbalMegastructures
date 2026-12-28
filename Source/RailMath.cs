using System;

namespace Megastructures
{
    /// <summary>
    /// Fits a rail to a line of terrain heights. No game types, so it can be tested outside KSP.
    /// The rail is the lowest curve that stays above the ground and never bends tighter than a given radius.
    /// </summary>
    public class RailProfile
    {
        public double step;
        public double[] ground, rail;      // heights at each step
        public int end;                    // index of the muzzle
        public double exitAngle, tallest, dip, descent, sag, score, clearAhead;

        public double Length { get { return end * step; } }

        /// <summary>Highest downward parabolas (sign +1) or lowest upward ones (sign -1) through f, on a grid padded by pad cells.</summary>
        static double[] Sweep(double[] f, double k, int from, int to, int offset, bool max)
        {
            double[] o = new double[to - from + 1];
            for (int t = from; t <= to; t++)
            {
                double best = max ? double.NegativeInfinity : double.PositiveInfinity;
                for (int i = 0; i < f.Length; i++)
                {
                    double d = i + offset - t, p = max ? f[i] - 0.5 * k * d * d : f[i] + 0.5 * k * d * d;
                    if (max ? p > best : p < best) best = p;
                }
                o[t - from] = best;
            }
            return o;
        }

        public static double[] Fit(double[] ground, double step, double clearance, double radius)
        {
            int n = ground.Length, pad = (int)(0.8 * radius / step);
            double k = step * step / radius;
            double[] t = new double[n];
            for (int i = 0; i < n; i++) t[i] = ground[i] + clearance;
            double[] crest = Sweep(t, k, 0, n - 1, 0, true);           // round off the hilltops
            double[] cups = Sweep(crest, k, -pad, n - 1 + pad, 0, true); // then bridge the dips with wide arcs
            return Sweep(cups, k, 0, n - 1, -pad, false);
        }

        /// <summary>Best muzzle position for this ground, or null if no part of it makes a usable launcher.</summary>
        /// <summary>Looser limits, for when the strict search found too few sites: lower climbs, taller supports, less clear ground ahead.</summary>
        public static bool Loose;

        public static RailProfile Solve(double[] ground, double step, double clearance, double radius, double minLength, double maxLength, double gravity)
        {
            RailProfile p = new RailProfile { step = step, ground = ground, rail = Fit(ground, step, clearance, radius) };
            double tall = 0, high = p.rail[0], dip = 0, descent = 0, gaps = 0;
            for (int e = 1; e < ground.Length - 1; e++)
            {
                tall = Math.Max(tall, p.rail[e] - ground[e]);
                high = Math.Max(high, p.rail[e]); dip = Math.Max(dip, high - p.rail[e]);
                descent += Math.Max(0, p.rail[e - 1] - p.rail[e]);              // every bit of downhill, so several small dips add up
                gaps += p.rail[e] - ground[e];
                double len = e * step;
                if (len < minLength) continue;
                if (len > maxLength) break;
                double angle = Math.Atan2(p.rail[e + 1] - p.rail[e - 1], 2 * step) * 180 / Math.PI;
                double sag = gaps / e;                                             // average height of the rail above the ground
                double s = Score(len, angle, tall, dip, descent, sag);
                if (s <= p.score) continue;
                double clear = Clear(ground, step, e, p.rail[e], angle, gravity);
                if (clear < (Loose ? 8 : 15)) continue;
                p.score = s; p.end = e; p.exitAngle = angle; p.tallest = tall; p.dip = dip; p.descent = descent; p.sag = sag; p.clearAhead = clear;
            }
            return p.score > 0 ? p : null;
        }

        /// <summary>0 to 100. Long, a real climb at the end, not absurdly tall, and above all no dropping back down on the way:
        /// the deepest dip, the total downhill, and how far the ground falls away under the rail all count against it.
        /// On strict limits a dip deeper than 40 m rules a site out; the loose reroll only marks it down.</summary>
        public static double Score(double length, double angle, double tall, double dip, double descent = 0, double sag = 0)
        {
            double low = Loose ? 2.5 : 4, high = Loose ? 50 : 45, top = Loose ? 480 : 320;
            if (angle < low || angle > high || tall > top) return 0;
            if (!Loose && dip > 40) return 0;
            double a = angle < 14 ? (angle - low) / (14 - low) : angle <= 28 ? 1 : (high - angle) / (high - 28);
            double rough = 50 * Math.Min(1, dip / (Loose ? 120 : 40)) + 20 * Math.Min(1, descent / (Loose ? 250 : 100)) + 10 * Math.Min(1, sag / (Loose ? 80 : 40));
            return Math.Max(1, 25 * Math.Min(1, length / 9000) + 45 * a + 15 * (1 - tall / top) + 25 - rough);
        }

        /// <summary>What the score is multiplied by: 1 at the equator, falling to 0.6 at 40 degrees and beyond.</summary>
        public static double EquatorFactor(double lat) { return 1 - 0.4 * Math.Min(1, Math.Abs(lat) / 40); }

        /// <summary>What is taken off for lumpy ground where the buildings go. Up to 5 m of variation is free.</summary>
        public static double GroundPenalty(double spread) { return Math.Min(20, Math.Max(0, spread - 5) * 0.6); }

        /// <summary>Smallest gap between the ground ahead and a slowish 300 m/s shot.</summary>
        static double Clear(double[] ground, double step, int e, double height, double angle, double gravity)
        {
            double tan = Math.Tan(angle * Math.PI / 180), cos = Math.Cos(angle * Math.PI / 180), best = double.PositiveInfinity;
            for (int i = e + 1; i < ground.Length; i++)
            {
                double x = (i - e) * step, y = height + x * tan - gravity * x * x / (2 * 90000 * cos * cos);
                best = Math.Min(best, y - ground[i]);
            }
            return double.IsInfinity(best) ? 1000 : best;
        }
    }

    /// <summary>
    /// The finished rail as a smooth path. It lies in one vertical plane, so each point is just
    /// (forward, up) metres from the start, with the curve of the world included.
    /// </summary>
    public class RailPath
    {
        readonly double[] f, u, tf, tu, d;
        public readonly double Length, Radius;
        public int Count { get { return d.Length; } }

        public RailPath(double[] height, double step, double bodyRadius) : this(Bent(height, step, bodyRadius), bodyRadius + height[0]) { }

        /// <summary>Heights along the ground turned into (forward, up) points, with the curve of the world.</summary>
        static double[][] Bent(double[] height, double step, double bodyRadius)
        {
            int n = height.Length; double r0 = bodyRadius + height[0];
            double[] f = new double[n], u = new double[n];
            for (int i = 0; i < n; i++)
            {
                double a = i * step / bodyRadius, r = bodyRadius + height[i];
                f[i] = r * Math.Sin(a); u[i] = r * Math.Cos(a) - r0;
            }
            return new[] { f, u };
        }

        /// <summary>A path through (forward, up) points given directly, which may climb straight up.</summary>
        public RailPath(double[][] points, double radius)
        {
            int n = points[0].Length;
            f = (double[])points[0].Clone(); u = (double[])points[1].Clone(); tf = new double[n]; tu = new double[n]; d = new double[n];
            Radius = radius;
            for (int i = 1; i < n; i++) d[i] = d[i - 1] + Math.Sqrt((f[i] - f[i - 1]) * (f[i] - f[i - 1]) + (u[i] - u[i - 1]) * (u[i] - u[i - 1]));
            for (int i = 0; i < n; i++)
            {
                int a = Math.Max(0, i - 1), b = Math.Min(n - 1, i + 1);
                double x = f[b] - f[a], y = u[b] - u[a], l = Math.Sqrt(x * x + y * y);
                tf[i] = x / l; tu[i] = y / l;
            }
            Length = d[n - 1];
        }

        /// <summary>Position and unit direction at a distance along the rail (cubic between samples, straight beyond the ends).</summary>
        public void At(double s, out double pf, out double pu, out double dirF, out double dirU)
        {
            int n = d.Length;
            if (s <= 0 || s >= Length)
            {
                int k = s <= 0 ? 0 : n - 1;
                pf = f[k] + tf[k] * (s - d[k]); pu = u[k] + tu[k] * (s - d[k]); dirF = tf[k]; dirU = tu[k];
                return;
            }
            int i = Array.BinarySearch(d, s);
            if (i < 0) i = ~i - 1;
            if (i > n - 2) i = n - 2;
            double h = d[i + 1] - d[i], t = (s - d[i]) / h, t2 = t * t, t3 = t2 * t;
            double a = 2 * t3 - 3 * t2 + 1, b = t3 - 2 * t2 + t, c = -2 * t3 + 3 * t2, e = t3 - t2;
            pf = a * f[i] + b * h * tf[i] + c * f[i + 1] + e * h * tf[i + 1];
            pu = a * u[i] + b * h * tu[i] + c * u[i + 1] + e * h * tu[i + 1];
            double da = (6 * t2 - 6 * t) / h, db = 3 * t2 - 4 * t + 1, de = 3 * t2 - 2 * t;
            double x = da * f[i] + db * tf[i] - da * f[i + 1] + de * tf[i + 1], y = da * u[i] + db * tu[i] - da * u[i + 1] + de * tu[i + 1];
            double l = Math.Sqrt(x * x + y * y);
            dirF = x / l; dirU = y / l;
        }

        /// <summary>Distance along the rail closest to this (forward, up) point.</summary>
        public double Nearest(double pf, double pu) { return Nearest(pf, pu, pf); }

        /// <summary>The same, starting the search from a distance along the rail near the answer.</summary>
        public double Nearest(double pf, double pu, double guess)
        {
            double s = guess;
            for (int i = 0; i < 12; i++)
            {
                double x, y, dx, dy;
                At(s, out x, out y, out dx, out dy);
                double e = (pf - x) * dx + (pu - y) * dy;
                s += e;
                if (Math.Abs(e) < 1e-6) break;
            }
            return s;
        }

        /// <summary>Tightest bend, as a radius in metres.</summary>
        public double TightestRadius()
        {
            double worst = 0;
            for (int i = 1; i < d.Length; i++)
            {
                double c = Math.Abs(tf[i - 1] * tu[i] - tu[i - 1] * tf[i]) / (d[i] - d[i - 1]);
                worst = Math.Max(worst, c);
            }
            return worst < 1e-9 ? 1e9 : 1 / worst;
        }
    }

    public static class ShotMath
    {
        /// <summary>
        /// Coasts a ship away from a body until it leaves the sphere of influence.
        /// p and v are body-centred and non-rotating, and are replaced by the state at the edge.
        /// Returns the time taken, or -1 if it falls back.
        /// </summary>
        public static double Escape(double mu, double soi, double[] p, double[] v)
        {
            double r = Len(p);
            if (Len(v) * Len(v) / 2 - mu / r <= 0) return -1;
            double t = 0;
            for (int i = 0; i < 4000; i++)
            {
                r = Len(p);
                if (r >= soi) return t;
                double dt = 0.02 * r / Len(v);
                double k = -mu / (r * r * r);
                for (int j = 0; j < 3; j++) v[j] += 0.5 * dt * k * p[j];
                for (int j = 0; j < 3; j++) p[j] += dt * v[j];
                r = Len(p); k = -mu / (r * r * r);
                for (int j = 0; j < 3; j++) v[j] += 0.5 * dt * k * p[j];
                t += dt;
            }
            return -1;
        }

        public static double Len(double[] a) { return Math.Sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2]); }

        /// <summary>Periapsis and apoapsis radius from a full state.</summary>
        public static void Apsides(double mu, double[] p, double[] v, out double pe, out double ap)
        {
            double r = Len(p), vv = (p[0] * v[0] + p[1] * v[1] + p[2] * v[2]) / r, s = Len(v);
            MegaMath.Apsides(mu, r, Math.Sqrt(Math.Max(0, s * s - vv * vv)), vv, out pe, out ap);
        }

        /// <summary>Walks along a great circle. Degrees in, degrees out; distance as an angle in radians.</summary>
        public static void Walk(double lat, double lon, double heading, double angle, out double lat2, out double lon2)
        {
            double d = Math.PI / 180, a = lat * d, h = heading * d;
            double s = Math.Sin(a) * Math.Cos(angle) + Math.Cos(a) * Math.Sin(angle) * Math.Cos(h);
            lat2 = Math.Asin(Math.Max(-1, Math.Min(1, s))) / d;
            lon2 = MegaMath.WrapDegrees(lon + Math.Atan2(Math.Sin(h) * Math.Sin(angle) * Math.Cos(a), Math.Cos(angle) - Math.Sin(a) * s) / d);
        }
    }
}
