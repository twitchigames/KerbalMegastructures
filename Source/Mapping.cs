using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>Which parts of a world the survey scanner has mapped from orbit, in 2° squares. Saved with the game.</summary>
    public class WorldMap
    {
        public const int W = 180, H = 90, Cell = 2;
        public string body = "";
        public readonly bool[] cells = new bool[W * H];

        static int Row(double lat) { return Math.Max(0, Math.Min(H - 1, (int)Math.Floor((lat + 90) / Cell))); }
        static int Col(double lon) { return ((int)Math.Floor((MegaMath.WrapDegrees(lon) + 180) / Cell) % W + W) % W; }

        public bool Has(double lat, double lon) { return cells[Row(lat) * W + Col(lon)]; }

        /// <summary>Marks every square whose centre is within this many degrees of a point. Returns how many were new.</summary>
        public int Mark(double lat, double lon, double radius)
        {
            int fresh = 0;
            for (int y = Row(lat - radius); y <= Row(lat + radius); y++)
            {
                double cl = (y + 0.5) * Cell - 90, dl = cl - lat;
                if (Math.Abs(dl) > radius) continue;
                double c = Math.Cos(cl * Math.PI / 180), half = c < 1e-3 ? 180 : Math.Sqrt(radius * radius - dl * dl) / c;
                if (half >= 180) { for (int x = 0; x < W; x++) if (!cells[y * W + x]) { cells[y * W + x] = true; fresh++; } continue; }
                for (double lo = lon - half; lo <= lon + half + 1e-9; lo += Cell)
                {
                    int i = y * W + Col(lo);
                    if (!cells[i]) { cells[i] = true; fresh++; }
                }
                int j = y * W + Col(lon + half);
                if (!cells[j]) { cells[j] = true; fresh++; }
            }
            return fresh;
        }

        /// <summary>Fraction mapped of the squares between two latitudes.</summary>
        public double Coverage(double south, double north)
        {
            int have = 0, all = 0;
            for (int y = 0; y < H; y++)
            {
                double cl = (y + 0.5) * Cell - 90;
                if (cl < south || cl > north) continue;
                for (int x = 0; x < W; x++) { all++; if (cells[y * W + x]) have++; }
            }
            return all == 0 ? 0 : have / (double)all;
        }

        /// <summary>Fraction mapped of the squares whose centres are within this many degrees of a point.</summary>
        public double CoverageAround(double lat, double lon, double radius)
        {
            int have = 0, all = 0;
            double r = radius * Math.PI / 180, la0 = lat * Math.PI / 180;
            for (int y = 0; y < H; y++)
            {
                double cl = (y + 0.5) * Cell - 90;
                if (Math.Abs(cl - lat) > radius) continue;
                for (int x = 0; x < W; x++)
                {
                    double clo = x * Cell - 180 + Cell / 2.0, la1 = cl * Math.PI / 180, dlo = (clo - lon) * Math.PI / 180;
                    double c = Math.Sin(la0) * Math.Sin(la1) + Math.Cos(la0) * Math.Cos(la1) * Math.Cos(dlo);
                    if (Math.Acos(Math.Max(-1, Math.Min(1, c))) > r) continue;
                    all++; if (cells[y * W + x]) have++;
                }
            }
            return all == 0 ? 0 : have / (double)all;
        }

        public void Save(ConfigNode n)
        {
            byte[] bits = new byte[(cells.Length + 7) / 8];
            for (int i = 0; i < cells.Length; i++) if (cells[i]) bits[i / 8] |= (byte)(1 << (i % 8));
            // No '/' allowed: KSP reads "//" in a save file as the start of a comment and drops the rest of the line.
            n.AddValue("body", body); n.AddValue("cells", Convert.ToBase64String(bits).Replace('/', '_').Replace('+', '-').TrimEnd('='));
        }

        public static WorldMap Load(ConfigNode n)
        {
            WorldMap m = new WorldMap { body = n.GetValue("body") ?? "" };
            string text = (n.GetValue("cells") ?? "").Trim().Replace('_', '/').Replace('-', '+').TrimEnd('=');
            text = text.Substring(0, text.Length - text.Length % 4);       // maps saved before 0.3.23 were cut short at the first "//": keep what is there
            try
            {
                byte[] bits = Convert.FromBase64String(text);
                for (int i = 0; i < m.cells.Length && i / 8 < bits.Length; i++) m.cells[i] = (bits[i / 8] & (1 << (i % 8))) != 0;
            }
            catch (FormatException) { }
            return m.body == "" ? null : m;
        }
    }

    /// <summary>
    /// Mapping from orbit. While the survey scanner is on and the ship is in the mapping band, the ground under its
    /// track is marked as mapped. The track is worked out from the orbit, so time warp leaves no gaps.
    /// </summary>
    public static class Mapping
    {
        public const double CraterBand = 45;                // launch sites are looked for this far either side of the equator

        public static WorldMap For(CelestialBody b, bool make)
        {
            MegaScenario m = MegaScenario.Instance;
            if (m == null || b == null) return null;
            WorldMap w;
            if (!m.maps.TryGetValue(b.bodyName, out w) && make) m.maps[b.bodyName] = w = new WorldMap { body = b.bodyName };
            return w;
        }

        public static bool Mapped(CelestialBody b, double lat, double lon) { WorldMap w = For(b, false); return w != null && w.Has(lat, lon); }
        public static double Coverage(CelestialBody b, double south, double north) { WorldMap w = For(b, false); return w == null ? 0 : w.Coverage(south, north); }

        /// <summary>Heights above the ground the scanner can map from: above the air, up to three quarters of the world's radius.</summary>
        public static void Band(CelestialBody b, out double low, out double high)
        {
            low = Math.Max(Cfg.ScanCeiling, b.atmosphere ? b.atmosphereDepth + 5000 : 0);
            high = Math.Max(low * 3, b.Radius * 0.75);
        }

        /// <summary>Half the width of the mapped strip, in degrees of the world, from this height.</summary>
        public static double Swath(CelestialBody b, double height) { return Math.Min(12, height * Cfg.MapWidth / b.Radius * 180 / Math.PI); }

        /// <summary>
        /// Maps the ground passed over since the last call. Positions come from the orbit itself, lined up against the
        /// ship's real latitude and longitude now, so it works the same at any time warp. Returns new squares mapped.
        /// </summary>
        public static int Sweep(Vessel v, ref double lastUT)
        {
            CelestialBody b = v.mainBody; Orbit o = v.orbit;
            double ut = Planetarium.GetUniversalTime(), low, high;
            Band(b, out low, out high);
            WorldMap w = For(b, true);
            if (double.IsNaN(lastUT) || ut - lastUT > o.period * 30 || ut < lastUT) lastUT = ut;
            double w0 = 360 / b.rotationPeriod;
            Vector3d p0 = (Vector3d)Late.Call(o, "getRelativePositionAtUT", ut);
            double offset = v.longitude - (Math.Atan2(p0.y, p0.x) * 180 / Math.PI - w0 * ut);
            double sign = p0.z * v.latitude < 0 && Math.Abs(v.latitude) > 0.01 ? -1 : 1;
            int fresh = 0;
            if (ut == lastUT)
            {
                double h0 = v.altitude;
                if (h0 >= low && h0 <= high) fresh += w.Mark(v.latitude, v.longitude, Swath(b, h0));
                return fresh;
            }
            double n = 2 * Math.PI / Math.Max(1, o.period), step = Math.Max(1, Swath(b, low) * 0.6 * Math.PI / 180 / n);
            int steps = Math.Min(800, (int)Math.Ceiling((ut - lastUT) / step));
            for (int k = 1; k <= steps; k++)
            {
                double t = lastUT + (ut - lastUT) * k / steps;
                Vector3d p = (Vector3d)Late.Call(o, "getRelativePositionAtUT", t);
                double r = p.magnitude, h = r - b.Radius;
                if (h < low || h > high) continue;
                double lat = sign * Math.Asin(Math.Max(-1, Math.Min(1, p.z / r))) * 180 / Math.PI;
                double lon = MegaMath.WrapDegrees(Math.Atan2(p.y, p.x) * 180 / Math.PI - w0 * t + offset);
                fresh += w.Mark(lat, lon, Swath(b, h));
            }
            lastUT = ut;
            return fresh;
        }
    }
}
