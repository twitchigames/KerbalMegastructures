using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Megastructures
{
    /// <summary>Anything parts can be delivered to by canister: a launch station or an elevator base.</summary>
    public interface IBuildSite
    {
        string Name { get; }
        CelestialBody Body { get; }
        double Lat { get; }
        double Lon { get; }
        bool PartsDone { get; }
        bool WantsCable { get; }
        double Deliver(double tonnes);
        double DeliverCable(double tonnes);
        string StillNeeds();
    }

    /// <summary>
    /// The bottom of a space elevator: an anchor that two cable ribbons are tied to, a garage the climber parks in,
    /// a power plant and crew quarters. Built from canister deliveries like a launch station. The cable is lowered
    /// from a counterweight the player parks in stationary orbit overhead.
    /// </summary>
    public class ElevatorBase : IBuildSite
    {
        public string name = "", body = "";
        public double lat, lon;
        public double anchor, garage, power;          // tonnes delivered
        public bool crewed, deployed, markerAway;      // markerAway: a counterweight reached the slot, so its beacon is packed away
        public double deployStart = -1, radius, tail;  // when the cable started down; stationary radius; top of the cable
        public readonly List<string> staff = new List<string>();

        public string Name { get { return name; } }
        public double Lat { get { return lat; } }
        public double Lon { get { return lon; } }

        public bool AnchorDone { get { return anchor >= Cfg.AnchorTonnes - 0.001; } }
        public bool GarageDone { get { return garage >= Cfg.GarageTonnes - 0.001; } }
        public bool PowerDone { get { return power >= Cfg.ElevPowerTonnes - 0.001; } }
        public bool PartsDone { get { return AnchorDone && GarageDone && PowerDone; } }
        public bool WantsCable { get { return false; } }       // the cable goes on the counterweight, not here
        /// <summary>Everything delivered: ready for the counterweight to lower the cable.</summary>
        public bool Ready { get { return PartsDone; } }
        public bool Deploying { get { return deployStart >= 0 && !deployed; } }
        public bool Open { get { return Ready && crewed && deployed; } }

        /// <summary>How much of the cable is down, 0 to 1.</summary>
        public double Lowered(double ut) { return deployed ? 1 : deployStart < 0 ? 0 : Math.Max(0, Math.Min(1, (ut - deployStart) / Cfg.DeploySeconds)); }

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
        /// <summary>Height of the garage floor above datum: the highest ground under the pad, so nothing floats.</summary>
        public double Floor
        {
            get
            {
                if (!double.IsNaN(ground)) return ground;
                CelestialBody b = Body; double g = Phys.Terrain(b, lat, lon);
                for (int i = 0; i < 8; i++)
                {
                    double la, lo; ShotMath.Walk(lat, lon, i * 45, 20 / b.Radius, out la, out lo);
                    g = Math.Max(g, Phys.Terrain(b, la, lo));
                }
                return ground = g + 0.5;
            }
        }

        /// <summary>Radius of the climber deck when parked in the garage.</summary>
        public double DeckRadius { get { return Body.Radius + Floor + ElevatorStation.DeckHeight; } }

        public double Deliver(double tonnes)
        {
            double start = tonnes;
            bool a = AnchorDone, g = GarageDone, p = PowerDone;
            Fill(ref anchor, Cfg.AnchorTonnes, ref tonnes);
            Fill(ref garage, Cfg.GarageTonnes, ref tonnes);
            Fill(ref power, Cfg.ElevPowerTonnes, ref tonnes);
            if (!a && AnchorDone) MegaScenario.Count("elevAnchors");
            if (!g && GarageDone) MegaScenario.Count("elevGarages");
            if (!p && PowerDone) MegaScenario.Count("elevPowers");
            return start - tonnes;
        }

        public double DeliverCable(double tonnes) { return 0; }

        static void Fill(ref double have, double need, ref double tonnes)
        {
            double t = Math.Max(0, Math.Min(tonnes, need - have));
            have += t; tonnes -= t;
        }

        /// <summary>Munar cable wound onto counterweights, by vessel, in tonnes. Kept by the mod so any counterweight can take it.</summary>
        public static double Wound(Vessel v) { double t; return MegaScenario.Instance != null && MegaScenario.Instance.wound.TryGetValue(v.id.ToString(), out t) ? t : 0; }

        /// <summary>Empties this ship's casks onto its counterweight's drum, up to what the cable needs. Returns tonnes wound.</summary>
        public static double Wind(Vessel v)
        {
            double room = Math.Max(0, Cfg.CableTonnes - Wound(v)), done = 0;
            foreach (Part p in v.parts)
            {
                PartResource r = p.Resources[Phys.Cable];
                if (r == null || r.amount <= 0) continue;
                double take = Math.Min(r.amount, (room - done) / Phys.PartsDensity);
                if (take <= 0) break;
                r.amount -= take; done += take * Phys.PartsDensity;
            }
            if (done > 0) { MegaScenario.Instance.wound[v.id.ToString()] = Wound(v) + done; MegaScenario.Count("cableDelivered", done); }
            return done;
        }

        public string StillNeeds()
        {
            if (!AnchorDone) return "The anchor needs " + (Cfg.AnchorTonnes - anchor).ToString("F1") + " t more.";
            if (!GarageDone) return "The climber garage needs " + (Cfg.GarageTonnes - garage).ToString("F1") + " t more.";
            if (!PowerDone) return "The power plant needs " + (Cfg.ElevPowerTonnes - power).ToString("F1") + " t more.";
            if (!deployed) return Deploying ? "The cable is on its way down." : "All parts delivered. Now park a counterweight overhead and lower the cable.";
            return crewed ? "Everything is in place." : "The cable is anchored. It just needs a crew.";
        }

        public void Save(ConfigNode n)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            n.AddValue("name", name); n.AddValue("body", body);
            Action<string, double> put = (k, v) => n.AddValue(k, v.ToString("R", c));
            put("lat", lat); put("lon", lon); put("anchor", anchor); put("garage", garage); put("power", power);
            put("crewed", crewed ? 1 : 0); put("deployed", deployed ? 1 : 0); put("markerAway", markerAway ? 1 : 0); put("deployStart", deployStart); put("radius", radius); put("tail", tail);
            foreach (string w in staff) n.AddValue("staff", w);
        }

        public static ElevatorBase Load(ConfigNode n)
        {
            ElevatorBase s = new ElevatorBase { name = n.GetValue("name") ?? "Elevator base", body = n.GetValue("body") ?? "" };
            Func<string, double> get = k => Structure.Num(n, k);
            s.lat = get("lat"); s.lon = get("lon"); s.anchor = get("anchor"); s.garage = get("garage"); s.power = get("power");
            s.crewed = get("crewed") > 0; s.deployed = get("deployed") > 0; s.markerAway = get("markerAway") > 0; s.deployStart = n.HasValue("deployStart") ? get("deployStart") : -1;
            s.radius = get("radius"); s.tail = get("tail");
            s.staff.AddRange(n.GetValues("staff"));
            return s.body == "" ? null : s;
        }

        /// <summary>A finished elevator from before 0.3, when the anchor part was linked straight to a counterweight.</summary>
        public static ElevatorBase FromOld(Structure old)
        {
            ElevatorBase s = new ElevatorBase { name = old.body + " elevator", body = old.body, lat = old.lat, lon = old.lon, radius = old.radius, deployed = true, crewed = true };
            s.anchor = Cfg.AnchorTonnes; s.garage = Cfg.GarageTonnes; s.power = Cfg.ElevPowerTonnes;
            s.tail = s.Body == null ? old.radius * 1.5 : Elevators.Tail(s.Body);
            return s;
        }
    }

    /// <summary>What the window shows a counterweight pilot: how close the orbit is to the slot over the base.</summary>
    public class SlotCheck
    {
        public double alt, altNeed, altTol, ecc, inc, dLon, drift, eta;   // drift: degrees an hour, positive eastward. eta: hours, -1 if not closing
        public bool altOk, eccOk, incOk, lonOk;
        public bool Ok { get { return altOk && eccOk && incOk && lonOk; } }
    }

    public static class Elevators
    {
        public const double EccTol = 0.01, IncTol = 1.0;

        /// <summary>Null if this world can hold an elevator, otherwise why not.</summary>
        public static string Problem(CelestialBody b)
        {
            if (b == null) return "Nothing to build on.";
            if (b.pqsController == null) return b.bodyName + " has no solid ground to anchor to.";
            double sync = Phys.Sync(b);
            if (sync > b.sphereOfInfluence * 0.9) return b.bodyName + " turns too slowly: its stationary orbit would be outside its gravity well.";
            if (sync < Phys.LowestSafe(b)) return b.bodyName + " turns so fast that its stationary orbit is too low.";
            CelestialBody moon;
            if (Tail(b, out moon) < sync * 1.05) return moon.bodyName + "'s orbit crosses where the cable would hang.";
            return null;
        }

        public static double Tail(CelestialBody b) { CelestialBody m; return Tail(b, out m); }

        /// <summary>Top of the cable: half as high again as stationary orbit, but kept clear of moons and the edge of the gravity well.</summary>
        public static double Tail(CelestialBody b, out CelestialBody moon)
        {
            double t = Math.Min(Phys.Sync(b) * 1.5, b.sphereOfInfluence * 0.9);
            moon = null;
            foreach (CelestialBody m in FlightGlobals.Bodies)
            {
                if (m == b || m.referenceBody != b || m.orbit == null) continue;
                double pe = m.orbit.semiMajorAxis * (1 - m.orbit.eccentricity) - m.Radius * 2;
                if (pe * 0.95 < t) { t = pe * 0.95; moon = m; }
            }
            return t;
        }

        /// <summary>Where a counterweight must sit, and how far off this vessel is.</summary>
        public static SlotCheck Slot(Vessel v, ElevatorBase e)
        {
            CelestialBody b = e.Body; Orbit o = v.orbit;
            SlotCheck c = new SlotCheck();
            double sync = Phys.Sync(b);
            c.altNeed = sync - b.Radius; c.alt = o.semiMajorAxis - b.Radius; c.altTol = sync * Cfg.SlotAlt;
            c.ecc = o.eccentricity; c.inc = Math.Abs(MegaMath.WrapDegrees(o.inclination));
            c.dLon = MegaMath.WrapDegrees(v.longitude - e.lon);
            double n = 2 * Math.PI / o.period, w = Phys.Omega(b);
            c.drift = (n - w) * 180 / Math.PI * 3600;
            c.eta = Math.Abs(c.dLon) < 1e-9 ? 0 : c.dLon * c.drift < 0 ? Math.Abs(c.dLon / c.drift) : -1;
            c.altOk = Math.Abs(o.semiMajorAxis - sync) <= c.altTol; c.eccOk = c.ecc <= EccTol; c.incOk = c.inc <= IncTol; c.lonOk = Math.Abs(c.dLon) <= Cfg.SlotLon;
            return c;
        }

        /// <summary>
        /// Flat, dry places near the equator, well spread round the world. The home world also gets the flattest
        /// spot 150 to 330 km west of the Space Center, out towards the mountains: known without mapping, but far
        /// enough that the parts have to be flown there. Yields progress from 0 to 1.
        /// </summary>
        public static IEnumerable FindBases(CelestialBody b, List<ElevatorBase> found)
        {
            List<double[]> spots = new List<double[]>();      // lat, lon, roughness
            for (int lo = -180; lo < 180; lo += 2)
            {
                for (double la = -0.8; la <= 0.81; la += 0.4)
                {
                    if (!Mapping.Mapped(b, la, lo) || SpotProblem(b, la, lo) != null) continue;      // only mapped ground, and not on the Space Center's doorstep
                    double r = Rough(b, la, lo);
                    if (r >= 0) spots.Add(new[] { la, (double)lo, r });
                }
                yield return (lo + 180) / 360.0 * 0.8;
            }
            spots.Sort((x, y) => x[2].CompareTo(y[2]));
            List<ElevatorBase> picked = new List<ElevatorBase>();
            if (b.isHomeWorld)
            {
                double[] best = null;
                foreach (object o in AnnexSearch(b, r => best = r)) yield return 0.8 + 0.2 * (double)o;
                if (best != null) picked.Add(Make(b, Annex, best[0], best[1]));
            }
            foreach (double[] s in spots)
            {
                if (picked.Count >= (b.isHomeWorld ? 4 : 3)) break;
                if (picked.Exists(p => Math.Abs(MegaMath.WrapDegrees(p.lon - s[1])) < 30)) continue;
                picked.Add(Make(b, b.bodyName + " " + Math.Abs(s[1]).ToString("F0") + "°" + (s[1] < 0 ? "W" : "E"), s[0], s[1]));
            }
            found.AddRange(picked);
            yield return 1.0;
        }

        public const double KscLat = -0.0972, KscLon = -74.5577, AnnexWalk = 400000;

        /// <summary>
        /// The western annex: walk west from the Space Center over land until the sea, find the highest ridge on the way
        /// (the mountains), then take the flattest spot just past it, as close behind the ridge as the ground allows and
        /// joined to the Space Center by land all the way. Hands back lat, lon and how far it is, or nothing.
        /// </summary>
        public static IEnumerable AnnexSearch(CelestialBody b, Action<double[]> done)
        {
            const double Step = 1000;
            List<double> h = new List<double>();
            int wet = 0;
            for (double d = 0; d <= AnnexWalk; d += Step)
            {
                double la, lo; ShotMath.Walk(KscLat, KscLon, 270, d / b.Radius, out la, out lo);
                double g = Phys.RawTerrain(b, la, lo);
                wet = d > 3000 && b.ocean && g < 2 ? wet + 1 : 0;
                if (wet > 8) { h.RemoveRange(h.Count - (wet - 1), wet - 1); break; }    // the coast, not a lake or river: the annex stays on the Space Center's own land
                h.Add(g);
            }
            int land = h.Count, ridge = Math.Min(10, land - 1);
            for (int i = 10; i < land; i++) if (h[i] > h[ridge]) ridge = i;
            yield return 0.3;
            double from = Math.Max(ridge * Step + 10000, Cfg.BaseFromKsc), to = Math.Min(ridge * Step + 120000, (land - 6) * Step);
            if (to < from) { to = (land - 6) * Step; from = Math.Min(from, to); }
            double[] best = null;
            for (double d = from; d <= to; d += 2000)
            {
                double la0, lo0; ShotMath.Walk(KscLat, KscLon, 270, d / b.Radius, out la0, out lo0);
                for (double off = -1.5; off <= 1.501; off += 0.1)
                {
                    double la = la0 + off, lo = lo0;
                    if (Math.Abs(la) > Phys.ElevatorMaxLat || !Dry(b, la0, lo0, la)) continue;
                    double r = Rough(b, la, lo);
                    if (r < 0) continue;
                    double score = r + (d - from) / 15000 + Math.Abs(off) * 3;      // flattest, then closest behind the ridge, then nearest the line
                    if (best == null || score < best[3]) best = new[] { la, lo, d, score };
                }
                yield return 0.3 + 0.7 * (d - from) / Math.Max(1, to - from);
            }
            if (best != null) done(best);
        }

        /// <summary>Land all the way north or south from a point on the walk to a spot beside it.</summary>
        static bool Dry(CelestialBody b, double lat0, double lon, double lat)
        {
            if (!b.ocean) return true;
            int n = (int)Math.Ceiling(Math.Abs(lat - lat0) * b.Radius * Math.PI / 180 / 1000);
            for (int i = 0; i <= n; i++) if (Phys.RawTerrain(b, lat0 + (lat - lat0) * i / Math.Max(1, n), lon) < 2) return false;
            return true;
        }
        public const string Annex = "Western annex";

        static ElevatorBase Make(CelestialBody b, string name, double lat, double lon) { return new ElevatorBase { name = name, body = b.bodyName, lat = lat, lon = lon }; }

        /// <summary>Metres of height difference round a spot, or -1 if it is under water.</summary>
        static double Rough(CelestialBody b, double lat, double lon)
        {
            if (b.ocean && Phys.RawTerrain(b, lat, lon) < 5) return -1;
            double r = Survey.Spread(b, lat, lon, 150);
            if (b.ocean) for (int i = 0; i < 4; i++) { double la, ln; ShotMath.Walk(lat, lon, i * 90, 600 / b.Radius, out la, out ln); if (Phys.RawTerrain(b, la, ln) < 3) return -1; }
            return r + Math.Abs(lat) * 2;
        }

        /// <summary>
        /// Null if a base may go here, otherwise why not. On the home world it must be well away from the Space
        /// Center, so its parts have to be flown out and not just driven across the grass.
        /// </summary>
        public static string SpotProblem(CelestialBody b, double lat, double lon)
        {
            if (Math.Abs(lat) > Phys.ElevatorMaxLat) return "Too far from the equator: " + Math.Abs(lat).ToString("F1") + "°, limit " + Phys.ElevatorMaxLat + "°.";
            if (b.isHomeWorld)
            {
                double d = Phys.GroundDistance(b, lat, lon, KscLat, KscLon);
                if (d < Cfg.BaseFromKsc) return "Too close to the Space Center: " + Phys.Km(d) + ". Bases go at least " + Phys.Km(Cfg.BaseFromKsc) + " away.";
            }
            return null;
        }

        /// <summary>Another base too close: elevators need 5° of longitude between them, one cable each.</summary>
        public static ElevatorBase Neighbour(ElevatorBase s)
        {
            return MegaScenario.Instance.bases.Find(x => x != s && x.body == s.body && Math.Abs(MegaMath.WrapDegrees(x.lon - s.lon)) < 5);
        }
    }
}
