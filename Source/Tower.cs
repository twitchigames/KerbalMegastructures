using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// A space tower: a lattice standing on the ground, its top deck at a fixed height above sea level, with a lift up
    /// the middle and a pad on top for launching from above most of the air. Built from canister deliveries: the
    /// foot, a power plant, then the body itself, which rises as its segments arrive. A site on high ground needs
    /// less tower.
    /// </summary>
    public class TowerSite : IBuildSite
    {
        public string name = "", body = "";
        public double lat, lon;
        public double foot, power, segments, crook;      // tonnes delivered

        public string Name { get { return name; } }
        public double Lat { get { return lat; } }
        public double Lon { get { return lon; } }

        public bool FootDone { get { return foot >= Cfg.TowerFootTonnes - 0.001; } }
        public bool PowerDone { get { return power >= Cfg.TowerPowerTonnes - 0.001; } }
        public bool BodyDone { get { return segments >= BodyTonnes - 0.001; } }
        public bool PartsDone { get { return FootDone && PowerDone && BodyDone; } }
        public bool WantsCable { get { return false; } }
        /// <summary>Built: the lift runs and the pad is in use.</summary>
        public bool Open { get { return PartsDone; } }
        /// <summary>The crook, the launch rail from the pad, is finished.</summary>
        public bool CrookDone { get { return crook >= Cfg.CrookTonnes - 0.001; } }
        /// <summary>
        /// Parts unloaded at a finished tower go to the crook: outside career always, in career once its contract is
        /// accepted.
        /// </summary>
        public bool CrookWanted { get { return Open && !CrookDone && (MegaScenario.Instance == null || MegaScenario.Instance.Working(Stage.TowerCrook)); } }
        CrookTrack track;
        public CrookTrack Crook { get { return track ?? (track = new CrookTrack(this)); } }
        /// <summary>Station parts the tower itself still needs, not counting the crook.</summary>
        public double TowerTonnesLeft { get { return Math.Max(0, Cfg.TowerFootTonnes - foot) + Math.Max(0, Cfg.TowerPowerTonnes - power) + Math.Max(0, BodyTonnes - segments); } }

        CelestialBody cached;
        public CelestialBody Body
        {
            get
            {
                if (cached == null) foreach (CelestialBody b in FlightGlobals.Bodies) if (b.bodyName == body) cached = b;
                return cached;
            }
        }

        double ground = double.NaN;
        /// <summary>
        /// Height of the lift floor above datum: the highest ground under the lift house or any of the six legs, so no
        /// leg is buried. Where the ground is lower, blocks are stacked down to it.
        /// </summary>
        public double Floor
        {
            get
            {
                if (!double.IsNaN(ground)) return ground;
                CelestialBody b = Body; double g = Phys.Terrain(b, lat, lon);
                double legs = Towers.TopHalfWidth + Towers.Taper * Math.Max(1000, Cfg.TowerTop - g);
                for (int i = 0; i < 6; i++)
                    foreach (double d in new[] { 16.0, legs })
                    {
                        double la, lo; ShotMath.Walk(lat, lon, i * 60 + 30, d / b.Radius, out la, out lo);
                        g = Math.Max(g, Phys.Terrain(b, la, lo));
                    }
                return ground = g + 0.5;
            }
        }
        /// <summary>Half the width across the legs at the foot, as Floor reckons it before the height is known.</summary>
        public double FootLegs { get { return HalfWidth(0); } }

        /// <summary>From the lift floor to the top deck, when finished.</summary>
        public double Height { get { return Math.Max(1000, Cfg.TowerTop - Floor); } }
        /// <summary>Station parts the body needs: a fixed amount for each kilometre of height.</summary>
        public double BodyTonnes { get { return Math.Ceiling(Cfg.TowerTonnesPerKm * Height / 1000); } }
        /// <summary>How tall it stands so far, from the lift floor.</summary>
        public double Built { get { return !FootDone ? 0 : Height * Math.Max(0, Math.Min(1, segments / BodyTonnes)); } }
        /// <summary>Half the width across the legs at a height above the lift floor, on the finished tower.</summary>
        public double HalfWidth(double h) { return Towers.TopHalfWidth + Towers.Taper * (Height - h); }

        public double Deliver(double tonnes)
        {
            double start = tonnes;
            bool f = FootDone, p = PowerDone, d = BodyDone, c = CrookDone;
            Fill(ref foot, Cfg.TowerFootTonnes, ref tonnes);
            Fill(ref power, Cfg.TowerPowerTonnes, ref tonnes);
            if (FootDone) Fill(ref segments, BodyTonnes, ref tonnes);
            if (CrookWanted) Fill(ref crook, Cfg.CrookTonnes, ref tonnes);
            if (!c && CrookDone) MegaScenario.Count("crooksBuilt");
            if (!f && FootDone) MegaScenario.Count("towerFeet");
            if (!p && PowerDone) MegaScenario.Count("towerPowers");
            if (!d && BodyDone) MegaScenario.Count("towersBuilt");
            return start - tonnes;
        }

        public double DeliverCable(double tonnes) { return 0; }

        static void Fill(ref double have, double need, ref double tonnes)
        {
            double t = Math.Max(0, Math.Min(tonnes, need - have));
            have += t; tonnes -= t;
        }

        public string StillNeeds()
        {
            if (!FootDone) return "The foot needs " + (Cfg.TowerFootTonnes - foot).ToString("F1") + " t more.";
            if (!PowerDone) return "The power plant needs " + (Cfg.TowerPowerTonnes - power).ToString("F1") + " t more.";
            if (!BodyDone) return "The tower stands " + Phys.Km(Built) + " tall. " + (BodyTonnes - segments).ToString("F1") + " t more takes it to " + Phys.Km(Height) + ".";
            if (CrookWanted) return "The launch rail needs " + (Cfg.CrookTonnes - crook).ToString("F1") + " t more.";
            return "The tower is finished. The lift is running.";
        }

        public void Save(ConfigNode n)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            n.AddValue("name", name); n.AddValue("body", body);
            Action<string, double> put = (k, v) => n.AddValue(k, v.ToString("R", c));
            put("lat", lat); put("lon", lon); put("foot", foot); put("power", power); put("segments", segments); put("crook", crook);
        }

        public static TowerSite Load(ConfigNode n)
        {
            TowerSite s = new TowerSite { name = n.GetValue("name") ?? "Tower", body = n.GetValue("body") ?? "" };
            Func<string, double> get = k => Structure.Num(n, k);
            s.lat = get("lat"); s.lon = get("lon"); s.foot = get("foot"); s.power = get("power"); s.segments = get("segments"); s.crook = get("crook");
            return s.body == "" ? null : s;
        }
    }

    public static class Towers
    {
        /// <summary>The lattice: 20 m across the legs at the top, widening 9 mm for every metre down.</summary>
        public const double TopHalfWidth = 20, Taper = 0.009;

        /// <summary>
        /// Places for a tower near the Space Center: flat and dry, as high as possible, not too far to fly the parts.
        /// Three picks: the highest, the nearest, and the best trade between the two. Yields progress from 0 to 1.
        /// </summary>
        public static IEnumerable Find(CelestialBody b, List<TowerSite> found) { return Find(b, found, Elevators.KscLat, Elevators.KscLon); }

        /// <summary>As above, around any point: the Space Center at home, the ship or the zero mark elsewhere.</summary>
        public static IEnumerable Find(CelestialBody b, List<TowerSite> found, double lat0, double lon0)
        {
            List<double[]> spots = new List<double[]>();      // lat, lon, ground, distance, bearing
            double far = Math.Min(Cfg.TowerMaxKm * 1000, Math.PI * b.Radius * 0.8), near = Math.Min(Cfg.TowerMinKm * 1000, far / 4);
            double step = Math.Max(500, Math.Min(3000, far / 40));
            for (double d = near; d <= far; d += step)
            {
                int n = Math.Max(12, (int)(2 * Math.PI * d / step));
                for (int i = 0; i < n; i++)
                {
                    double bearing = 360.0 * i / n, la, lo;
                    ShotMath.Walk(lat0, lon0, bearing, d / b.Radius, out la, out lo);
                    double g = Phys.RawTerrain(b, la, lo);
                    if (b.ocean && g < 20) continue;
                    spots.Add(new[] { la, lo, g, d, bearing });
                }
                yield return 0.5 * (d - near) / Math.Max(1, far - near);
            }
            // Only the most promising get the closer look for flatness.
            Func<double[], double> value = s => s[2] / 1000 * Cfg.TowerTonnesPerKm - s[3] / 25000;
            spots.Sort((x, y) => value(y).CompareTo(value(x)));
            List<double[]> flat = new List<double[]>();
            List<double[]> look = spots.GetRange(0, Math.Min(400, spots.Count));
            spots.Sort((x, y) => x[3].CompareTo(y[3]));
            look.AddRange(spots.GetRange(0, Math.Min(200, spots.Count)));        // and the nearest, for a close-in choice
            for (int i = 0; i < look.Count; i++)
            {
                double[] s = look[i];
                if (flat.Exists(f => f == s)) continue;
                if (Survey.Spread(b, s[0], s[1], 150) <= 25 && Survey.Spread(b, s[0], s[1], 60) <= 12) flat.Add(s);
                if (i % 20 == 0) yield return 0.5 + 0.5 * i / look.Count;
            }
            List<double[]> picked = new List<double[]>();
            Action<Comparison<double[]>> take = c =>
            {
                List<double[]> l = flat.FindAll(s => !picked.Exists(p => Phys.GroundDistance(b, p[0], p[1], s[0], s[1]) < 20000));
                if (l.Count == 0) return;
                l = l.FindAll(s => !MegaScenario.Instance.towers.Exists(t => t.body == b.bodyName && Phys.GroundDistance(b, t.lat, t.lon, s[0], s[1]) < 5000));
                if (l.Count == 0) return;
                l.Sort(c); picked.Add(l[0]);
            };
            take((x, y) => value(y).CompareTo(value(x)));       // best trade
            take((x, y) => y[2].CompareTo(x[2]));               // highest
            take((x, y) => x[3].CompareTo(y[3]));               // nearest
            foreach (double[] s in picked)
            {
                string nm = Compass(s[4]) + " tower site";
                if (found.Exists(f => f.name == nm) || picked.FindAll(p => Compass(p[4]) == Compass(s[4])).Count > 1) nm = Compass(s[4]) + " tower site, " + Phys.Km(s[3]);
                found.Add(new TowerSite { name = nm, body = b.bodyName, lat = s[0], lon = s[1] });
            }
            yield return 1.0;
        }

        public static string Compass(double bearing)
        {
            string[] n = { "North", "North-east", "East", "South-east", "South", "South-west", "West", "North-west" };
            return n[(int)Math.Round(((bearing % 360) + 360) % 360 / 45) % 8];
        }

        /// <summary>Distance from the Space Center, for the window.</summary>
        public static double FromKsc(TowerSite s) { return Phys.GroundDistance(s.Body, s.lat, s.lon, Elevators.KscLat, Elevators.KscLon); }

        /// <summary>The towers on this world, any number.</summary>
        public static List<TowerSite> On(CelestialBody b) { return MegaScenario.Instance == null || b == null ? new List<TowerSite>() : MegaScenario.Instance.towers.FindAll(t => t.body == b.bodyName); }

        /// <summary>The tower on this world nearest a point, if any.</summary>
        public static TowerSite Nearest(CelestialBody b, double lat, double lon)
        {
            TowerSite best = null; double d = double.MaxValue;
            foreach (TowerSite t in On(b)) { double e = Phys.GroundDistance(b, lat, lon, t.lat, t.lon); if (e < d) { d = e; best = t; } }
            return best;
        }

        /// <summary>A name no tower or tower site has yet.</summary>
        public static string Unique(string name)
        {
            MegaScenario m = MegaScenario.Instance; if (m == null) return name;
            string n = name; int i = 2;
            while (m.towers.Exists(t => t.name == n)) n = name + " " + i++;
            return n;
        }
    }
}
