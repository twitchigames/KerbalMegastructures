using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// A launch loop (Lofstrom): an iron rotor of Minmus magnets running inside a sheath, held up by its own speed. It
    /// runs east along the equator: a ramp climbs from the west station on the ground to the track above the air, the
    /// track runs level, and a ramp comes down to the east station, which turns the rotor back. Both stations are built
    /// from station parts; the rotor is filled with magnets at either; spun up, the track rises from the ground over a
    /// few hours. Ships board at the west station, climb the ramp slowly, and are handed to the rotor at the crest.
    /// </summary>
    public class LaunchLoop
    {
        public string name = "", body = "";
        public double lat, lon;                 // the west station, at the foot of the west ramp
        public double west, power, east, magnets;   // tonnes delivered: west station, its power plant, east turnaround, rotor magnets
        public double spinStart = -1;           // when the rotor was spun up; -1 until then

        public const double RampKm = 40;        // each ramp's run along the ground

        CelestialBody cached;
        public CelestialBody Body
        {
            get
            {
                if (cached == null) foreach (CelestialBody b in FlightGlobals.Bodies) if (b.bodyName == body) cached = b;
                return cached;
            }
        }

        public bool WestDone { get { return west >= Cfg.LoopWestTonnes - 0.001; } }
        public bool PowerDone { get { return power >= Cfg.LoopPowerTonnes - 0.001; } }
        public bool EastDone { get { return east >= Cfg.LoopEastTonnes - 0.001; } }
        public bool PartsDone { get { return WestDone && PowerDone && EastDone; } }
        public bool RotorFull { get { return magnets >= Cfg.LoopMagnets - 0.001; } }
        public bool Spinning { get { return spinStart >= 0; } }
        /// <summary>How far the track has risen, 0 on the ground to 1 at full height.</summary>
        public double Risen(double ut) { return !Spinning ? 0 : Math.Max(0, Math.Min(1, (ut - spinStart) / Cfg.LoopSpinSeconds)); }
        public bool Open { get { return Spinning && Risen(Planetarium.GetUniversalTime()) >= 1; } }

        /// <summary>The level track's height above sea level: 5 km over the top of the air, or 30 km on a world with none.</summary>
        public double Height { get { CelestialBody b = Body; return b == null ? 75000 : b.atmosphere ? b.atmosphereDepth + 5000 : 30000; } }
        /// <summary>Ground run of the whole loop, west station to east station, metres.</summary>
        public double Span { get { return (2 * RampKm + Cfg.LoopTrackKm) * 1000; } }
        public double TrackStart { get { return RampKm * 1000; } }
        public double TrackEnd { get { return (RampKm + Cfg.LoopTrackKm) * 1000; } }

        /// <summary>The point on the ground this far east of the west station along the line.</summary>
        public void At(double along, out double la, out double lo)
        {
            CelestialBody b = Body;
            ShotMath.Walk(lat, lon, 90, along / (b == null ? 600000 : b.Radius), out la, out lo);
        }

        /// <summary>The track's height above sea level this far along when fully risen: the ramps ease up and down, the top is level.</summary>
        public double Profile(double along, double groundWest, double groundEast)
        {
            double h = Height, r = TrackStart;
            if (along <= 0) return groundWest;
            if (along >= Span) return groundEast;
            if (along < r) { double f = along / r; f = f * f * (3 - 2 * f); return groundWest + (h - groundWest) * f; }
            if (along > TrackEnd) { double f = (Span - along) / r; f = f * f * (3 - 2 * f); return groundEast + (h - groundEast) * f; }
            return h;
        }

        LoopEnd w, e;
        public LoopEnd West { get { return w ?? (w = new LoopEnd(this, false)); } }
        public LoopEnd East { get { return e ?? (e = new LoopEnd(this, true)); } }

        public string StillNeeds()
        {
            if (!WestDone) return "The west station needs " + (Cfg.LoopWestTonnes - west).ToString("F1") + " t more.";
            if (!PowerDone) return "Its power plant needs " + (Cfg.LoopPowerTonnes - power).ToString("F1") + " t more.";
            if (!EastDone) return "The east station needs " + (Cfg.LoopEastTonnes - east).ToString("F1") + " t more.";
            if (!RotorFull) return "The rotor needs " + (Cfg.LoopMagnets - magnets).ToString("F1") + " t more of Minmus magnets.";
            if (!Spinning) return "The rotor is full. Spin it up.";
            if (!Open) return "The track is rising.";
            return "The loop is open.";
        }

        public void Save(ConfigNode n)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            n.AddValue("name", name); n.AddValue("body", body);
            Action<string, double> put = (k, v) => n.AddValue(k, v.ToString("R", c));
            put("lat", lat); put("lon", lon); put("west", west); put("power", power); put("east", east); put("magnets", magnets); put("spinStart", spinStart);
        }

        public static LaunchLoop Load(ConfigNode n)
        {
            LaunchLoop s = new LaunchLoop { name = n.GetValue("name") ?? "Launch loop", body = n.GetValue("body") ?? "" };
            Func<string, double> get = k => Structure.Num(n, k);
            s.lat = get("lat"); s.lon = get("lon"); s.west = get("west"); s.power = get("power"); s.east = get("east"); s.magnets = get("magnets");
            s.spinStart = n.HasValue("spinStart") ? get("spinStart") : -1;
            return s.body == "" ? null : s;
        }
    }

    /// <summary>One of a loop's two end stations, as a place to unload station parts and magnets.</summary>
    public class LoopEnd : IBuildSite
    {
        public readonly LaunchLoop loop; public readonly bool east;
        public LoopEnd(LaunchLoop l, bool isEast) { loop = l; east = isEast; }
        public string Name { get { return loop.name + (east ? " east station" : " west station"); } }
        public CelestialBody Body { get { return loop.Body; } }
        public double Lat { get { double la, lo; loop.At(east ? loop.Span : 0, out la, out lo); return la; } }
        public double Lon { get { double la, lo; loop.At(east ? loop.Span : 0, out la, out lo); return lo; } }
        /// <summary>Done with station parts: this station's own parts are all in.</summary>
        public bool PartsDone { get { return east ? loop.EastDone : loop.WestDone && loop.PowerDone; } }
        public bool WantsCable { get { return false; } }
        public bool WantsMagnets { get { return !loop.RotorFull; } }
        public double DeliverCable(double tonnes) { return 0; }

        public double Deliver(double tonnes)
        {
            double used = 0;
            if (east)
            {
                double t = Math.Min(tonnes, Math.Max(0, Cfg.LoopEastTonnes - loop.east)); loop.east += t; used += t;
                if (t > 0 && loop.EastDone) MegaScenario.Count("loopEastsBuilt");
            }
            else
            {
                double t = Math.Min(tonnes, Math.Max(0, Cfg.LoopWestTonnes - loop.west)); loop.west += t; used += t;
                if (t > 0 && loop.WestDone) MegaScenario.Count("loopWestsBuilt");
                double p = Math.Min(tonnes - used, Math.Max(0, Cfg.LoopPowerTonnes - loop.power)); loop.power += p; used += p;
                if (p > 0 && loop.PowerDone) MegaScenario.Count("loopPowersBuilt");
            }
            return used;
        }

        public double DeliverMagnets(double tonnes)
        {
            double t = Math.Min(tonnes, Math.Max(0, Cfg.LoopMagnets - loop.magnets));
            bool was = loop.RotorFull;
            loop.magnets += t;
            if (t > 0) MegaScenario.Count("loopMagnets", t);
            if (!was && loop.RotorFull) MegaScenario.Count("loopRotorsFull");
            return t;
        }

        public string StillNeeds() { return loop.StillNeeds(); }
    }

    public static class Loops
    {
        /// <summary>The line's start must be within this of the Space Center, for the contract; and lines are looked for near it.</summary>
        public const double FromKsc = 100000;

        /// <summary>
        /// Lines for a launch loop on a world: west stations on dry, flat ground on the equator, the track running east.
        /// On the home world, near the Space Center; elsewhere anywhere on the equator. Three at most, spread out.
        /// </summary>
        public static List<LaunchLoop> FindLines(CelestialBody b)
        {
            List<LaunchLoop> found = new List<LaunchLoop>();
            if (b == null || b.pqsController == null) return found;
            double from = -180, to = 180, step = 0.05;
            if (b.isHomeWorld) { double d = FromKsc / b.Radius * 180 / Math.PI; from = Elevators.KscLon - d; to = Elevators.KscLon + d; step = 0.02; }
            List<KeyValuePair<double, double>> scored = new List<KeyValuePair<double, double>>();
            for (double lo = from; lo <= to; lo += step)
            {
                double h = Phys.Terrain(b, 0, lo);
                if (b.ocean && h < 5) continue;                 // the west station stands on dry land
                double spread = Survey.Spread(b, 0, lo, 300);
                if (spread > 60) continue;
                double score = spread + (b.isHomeWorld ? Phys.GroundDistance(b, 0, lo, Elevators.KscLat, Elevators.KscLon) / 5000 : 0);
                scored.Add(new KeyValuePair<double, double>(score, lo));
            }
            scored.Sort((x, y) => x.Key.CompareTo(y.Key));
            int n = 0;
            foreach (KeyValuePair<double, double> k in scored)
            {
                if (found.Exists(x => Math.Abs(x.lon - k.Value) < 0.25)) continue;
                n++;
                LaunchLoop l = new LaunchLoop { name = b.bodyName + " loop line " + n, body = b.bodyName, lat = 0, lon = k.Value };
                found.Add(l);
                if (found.Count >= 3) break;
            }
            return found;
        }

        /// <summary>Ground under a point of the line, above sea level: the sea surface over water.</summary>
        public static double Ground(LaunchLoop l, double along)
        {
            CelestialBody b = l.Body; double la, lo; l.At(along, out la, out lo);
            double h = Phys.Terrain(b, la, lo);
            return b.ocean ? Math.Max(0, h) : h;
        }
    }
}
