using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Megastructures
{
    /// <summary>Numbers a player can change in Settings.cfg.</summary>
    public static class Cfg
    {
        public static double CoreTonnes = 6, PowerTonnes = 5, RailTonnes = 9, MaxTonnes = 15, MaxSpeed = 1500, RechargeSeconds = 300, MinBend = 8000, ScanSwath = 8000, ScanCeiling = 15000, ScanPower = 4;
        public static double AnchorTonnes = 8, GarageTonnes = 6, ElevPowerTonnes = 6, ClimbSpeed = 1000, AirSpeed = 250, ClimbAccel = 5, SlotLon = 1, SlotAlt = 0.01, DeploySeconds = 1200, MaxWarp = 100;
        public static double TowerTop = 20000, TowerTonnesPerKm = 2.5, TowerFootTonnes = 8, TowerPowerTonnes = 4, TowerMinKm = 12, TowerMaxKm = 150, LiftSpeed = 250, CrookTonnes = 20, CrookMaxSpeed = 1200;
        public static double TowerPrice = 150000, StationPrice = 100000;
        public static double BaseFromKsc = 50000, CableTonnes = 10, CableRate = 5, CableCap = 20, MagnetRate = 5, MagnetCap = 20, LoopWestTonnes = 30, LoopPowerTonnes = 10, LoopEastTonnes = 20, LoopMagnets = 120, LoopSpinSeconds = 10800, LoopTrackKm = 170, LoopPrice = 400000, LoopG = 3, LoopMaxTonnes = 60, MapWidth = 0.6, MapNeed = 0.5, LineNeed = 0.67;
        public static double HookLength = 200000, HookCoreTonnes = 10, HookPowerTonnes = 5, HookReelTonnes = 5, HookCableTonnes = 10, HookSpinSeconds = 7200, HookSlotKm = 10, HookReachKm = 2.5, HookReachSpeed = 10;
        public static double HookBudget = 200, HookLowKm = 5, HookStopKm = 10, HookBoostKmPerTonne = 1, HookPrice = 200000, HookRailMaxSpeed = 1500, HookRailReachKm = 5;
        public static int Crew = 2;
        public static bool Test;
        static bool read;
        public static void Read()
        {
            if (read || GameDatabase.Instance == null) return;
            read = true;
            foreach (ConfigNode n in GameDatabase.Instance.GetConfigNodes("MEGASTRUCTURES_SETTINGS"))
            {
                Take(n, "coreTonnes", ref CoreTonnes); Take(n, "powerTonnes", ref PowerTonnes); Take(n, "railTonnes", ref RailTonnes);
                Take(n, "maxShipTonnes", ref MaxTonnes); Take(n, "maxSpeed", ref MaxSpeed); Take(n, "rechargeSeconds", ref RechargeSeconds);
                Take(n, "tightestBendMetres", ref MinBend);
                Take(n, "scanSwathMetres", ref ScanSwath); Take(n, "scanCeilingMetres", ref ScanCeiling); Take(n, "scanPower", ref ScanPower);
                Take(n, "elevatorAnchorTonnes", ref AnchorTonnes); Take(n, "elevatorGarageTonnes", ref GarageTonnes); Take(n, "elevatorPowerTonnes", ref ElevPowerTonnes);
                Take(n, "climbSpeed", ref ClimbSpeed); Take(n, "climbSpeedInAir", ref AirSpeed); Take(n, "climbAcceleration", ref ClimbAccel); Take(n, "climbMaxWarp", ref MaxWarp);
                Take(n, "counterweightLongitudeTolerance", ref SlotLon); Take(n, "counterweightAltitudeTolerance", ref SlotAlt); Take(n, "cableLoweringSeconds", ref DeploySeconds);
                double km = BaseFromKsc / 1000; Take(n, "elevatorBaseMinKmFromSpaceCenter", ref km); BaseFromKsc = km * 1000;
                Take(n, "elevatorCableTonnes", ref CableTonnes); Take(n, "cablePerSixHours", ref CableRate); Take(n, "cableStockMax", ref CableCap); Take(n, "magnetsPerSixHours", ref MagnetRate); Take(n, "magnetStockMax", ref MagnetCap); Take(n, "loopWestTonnes", ref LoopWestTonnes); Take(n, "loopPowerTonnes", ref LoopPowerTonnes); Take(n, "loopEastTonnes", ref LoopEastTonnes); Take(n, "loopRotorMagnets", ref LoopMagnets); Take(n, "loopSpinUpSeconds", ref LoopSpinSeconds); Take(n, "loopTrackKm", ref LoopTrackKm); Take(n, "loopPrice", ref LoopPrice); Take(n, "loopGees", ref LoopG); Take(n, "loopMaxShipTonnes", ref LoopMaxTonnes);
                Take(n, "mapStripPerAltitude", ref MapWidth); Take(n, "mapCoverageNeeded", ref MapNeed); Take(n, "lineCoverageNeeded", ref LineNeed);
                Take(n, "towerTopAltitude", ref TowerTop); Take(n, "towerTonnesPerKm", ref TowerTonnesPerKm); Take(n, "towerFootTonnes", ref TowerFootTonnes);
                Take(n, "towerPowerTonnes", ref TowerPowerTonnes); Take(n, "towerSiteMinKm", ref TowerMinKm); Take(n, "towerSiteMaxKm", ref TowerMaxKm); Take(n, "towerLiftSpeed", ref LiftSpeed);
                Take(n, "towerPrice", ref TowerPrice); Take(n, "stationPrice", ref StationPrice);
                Take(n, "skyhookCableLength", ref HookLength); Take(n, "skyhookCoreTonnes", ref HookCoreTonnes); Take(n, "skyhookPowerTonnes", ref HookPowerTonnes); Take(n, "skyhookReelTonnes", ref HookReelTonnes);
                Take(n, "skyhookCableTonnes", ref HookCableTonnes); Take(n, "skyhookSpinUpSeconds", ref HookSpinSeconds); Take(n, "skyhookSlotKm", ref HookSlotKm); Take(n, "skyhookReachKm", ref HookReachKm); Take(n, "skyhookReachSpeed", ref HookReachSpeed);
                Take(n, "skyhookMomentum", ref HookBudget); Take(n, "skyhookBoostAtKm", ref HookLowKm); Take(n, "skyhookStopAtKm", ref HookStopKm); Take(n, "skyhookBoostKmPerTonne", ref HookBoostKmPerTonne); Take(n, "skyhookPrice", ref HookPrice); Take(n, "skyhookRailMaxSpeed", ref HookRailMaxSpeed); Take(n, "skyhookRailReachKm", ref HookRailReachKm);
                Take(n, "crookTonnes", ref CrookTonnes); Take(n, "crookMaxSpeed", ref CrookMaxSpeed);
                double c = Crew; Take(n, "crew", ref c); Crew = (int)c;
                double t = 0; Take(n, "testMode", ref t); Test = t > 0;
            }
        }
        static void Take(ConfigNode n, string k, ref double v) { if (n.HasValue(k)) v = Structure.Num(n, k); }
    }

    /// <summary>A place a rail could go, and, once chosen, the station built there.</summary>
    public class RailSite : IBuildSite, ITrack
    {
        public string name = "", body = "";
        public double lat, lon, heading = 90, step;
        public double[] rail = new double[0];      // rail height above datum at each step
        public double angle, tallest, dip, score;
        public bool scanned, crewed;
        public double core, power, track;          // tonnes delivered
        public double readyAt;
        public readonly List<string> staff = new List<string>();      // workers who moved in

        public bool CoreDone { get { return core >= Cfg.CoreTonnes - 0.001; } }
        public bool PowerDone { get { return power >= Cfg.PowerTonnes - 0.001; } }
        public bool TrackDone { get { return track >= Cfg.RailTonnes - 0.001; } }
        public bool Open { get { return CoreDone && PowerDone && TrackDone && crewed; } }
        public string Name { get { return name; } }
        public double Lat { get { return lat; } }
        public double Lon { get { return lon; } }
        public bool PartsDone { get { return TrackDone; } }
        public bool WantsCable { get { return false; } }
        public double DeliverCable(double tonnes) { return 0; }

        // ---- Munar cable: an open station spins it in its spare time, up to a limit ----
        public double cable, cableAt;
        public double Cable(double ut)
        {
            if (!Open || MakesMagnets) return 0;
            if (cableAt <= 0) { cableAt = ut; return cable; }
            return Math.Min(Cfg.CableCap, cable + Math.Max(0, ut - cableAt) * CableRate / 21600);
        }
        /// <summary>Takes up to this much cable from the stock. Returns what was taken.</summary>
        /// <summary>Tonnes of cable spun every six hours here: best near the point under the planet.</summary>
        public double CableRate { get { return Cfg.CableRate * Survey.CableFactor(Body, lat, lon); } }

        public double TakeCable(double tonnes, double ut)
        {
            double have = Cable(ut), t = Math.Max(0, Math.Min(have, tonnes));
            cable = have - t; cableAt = ut;
            return t;
        }

        // ---- Minmus magnets: a station on a magnet world grows magnets instead of cable ----
        public double magnets, magnetsAt;
        /// <summary>Set a KSP alarm for each cask this station fires, at its first low point round the planet above.</summary>
        public bool alarm;
        /// <summary>This station is on a world that grows magnets (Minmus), not cable.</summary>
        public bool MakesMagnets { get { return Survey.MagnetWorld(Body); } }
        public double Magnets(double ut)
        {
            if (!Open || !MakesMagnets) return 0;
            if (magnetsAt <= 0) { magnetsAt = ut; return magnets; }
            return Math.Min(Cfg.MagnetCap, magnets + Math.Max(0, ut - magnetsAt) * Cfg.MagnetRate / 21600);
        }
        public double TakeMagnets(double tonnes, double ut)
        {
            double have = Magnets(ut), t = Math.Max(0, Math.Min(have, tonnes));
            magnets = have - t; magnetsAt = ut;
            return t;
        }
        /// <summary>Counts a step of building or using this station, and the same again under a magnet world's own name, for the Minmus contracts.</summary>
        public void Count(string key) { MegaScenario.CountAt(Body, key); }

        // ---- survey coverage: the rail's line is split into strips, each needing to be swept by the scanner ----
        public const int Strips = 24;
        public readonly bool[] swept = new bool[Strips];
        public int Swept { get { int n = 0; foreach (bool b in swept) if (b) n++; return n; } }
        /// <summary>Strips that must be swept before the line counts as mapped.</summary>
        public static int Needed { get { return Math.Max(1, Math.Min(Strips, (int)Math.Ceiling(Strips * Cfg.LineNeed - 1e-9))); } }
        public int Percent { get { return Math.Min(100, Swept * 100 / Needed); } }

        /// <summary>Marks the strips within reach of this spot. Returns how many were new.</summary>
        public int Sweep(double fromLat, double fromLon, double reach)
        {
            if (scanned) return 0;
            int fresh = 0;
            double len = (rail.Length - 1) * step;
            for (int i = 0; i < Strips; i++)
            {
                if (swept[i]) continue;
                double la, lo; ShotMath.Walk(lat, lon, heading, len * (i + 0.5) / Strips / Body.Radius, out la, out lo);
                if (Phys.GroundDistance(Body, fromLat, fromLon, la, lo) <= reach) { swept[i] = true; fresh++; }
            }
            if (Swept >= Needed) { scanned = true; Count("linesMapped"); }
            return fresh;
        }

        CelestialBody cached;
        public CelestialBody Body
        {
            get
            {
                if (cached == null) foreach (CelestialBody b in FlightGlobals.Bodies) if (b.bodyName == body) cached = b;
                return cached;
            }
        }

        RailPath path;
        public RailPath Path { get { return path ?? (path = new RailPath(rail, step, Body.Radius)); } }

        public double RideSide { get { return 1; } }
        public bool Carried { get { return false; } }

        public void Cleared(Vessel v, double speed)
        {
            double t = v.GetTotalMass();
            MegaScenario m = MegaScenario.Instance;
            m.AddStat("railShots", 1); m.MaxStat("maxThrow", t); m.MaxStat("maxThrowAway", t); m.AddStat("cableFired", Phys.CableAboard(v)); m.AddStat("magnetsFired", Phys.MagnetsAboard(v)); if (MakesMagnets) m.AddStat("magnetRailShots", 1);
            if (t >= 10) MegaScenario.Count("heavyThrowsAway");
            Ui.Say("Clear of the rail at " + speed.ToString("N0") + " m/s. Safe travels!");
        }

        // ---- the rail's own axes, in the world as it is this instant ----
        public void Frame(out Vector3d origin, out Vector3d forward, out Vector3d up)
        {
            CelestialBody b = Body;
            origin = b.GetWorldSurfacePosition(lat, lon, rail[0]);
            up = Phys.Norm(Phys.Sub(origin, Phys.Centre(b)));
            forward = Phys.Aim(b, lat, lon, heading, 0);
        }

        /// <summary>Which way a shot leaves compared with the moon's own travel: -1 straight back along the orbit, +1 straight ahead.</summary>
        public double AlongOrbit()
        {
            CelestialBody b = Body;
            if (b.referenceBody == null || b.referenceBody == b) return 0;
            Vector3d v = Phys.OrbitVel(b.orbit, Planetarium.GetUniversalTime()), o, f, u;
            Frame(out o, out f, out u);
            return Vector3d.Dot(Phys.Norm(v), f);
        }

        public string Side()
        {
            double a = AlongOrbit();
            string home = Body.referenceBody == null ? "the planet" : Body.referenceBody.bodyName;
            if (Phys.IsStar(Body.referenceBody))
                return a < -0.35 ? "Shots head back along the orbit, towards the inner planets." : a > 0.35 ? "Shots head forward along the orbit, towards the outer planets."
                    : "Shots leave sideways to the orbit. Fine for hops, poor for going anywhere else.";
            if (a < -0.35) return "Shots head back along the orbit and fall towards " + home + ". Good for ore and homeward ships.";
            if (a > 0.35) return "Shots head forward along the orbit, away from " + home + ". Good for deep space.";
            return "Shots leave sideways to the orbit. Fine for " + Body.bodyName + " hops, poor for anywhere else.";
        }

        /// <summary>Unload up to this many tonnes of station parts, in building order. Returns what was used.</summary>
        public double Deliver(double tonnes)
        {
            double start = tonnes;
            bool c = CoreDone, p = PowerDone, t = TrackDone;
            Fill(ref core, Cfg.CoreTonnes, ref tonnes);
            Fill(ref power, Cfg.PowerTonnes, ref tonnes);
            Fill(ref track, Cfg.RailTonnes, ref tonnes);
            if (!c && CoreDone) Count("coresBuilt");
            if (!p && PowerDone) Count("powerBuilt");
            if (!t && TrackDone) Count("railsBuilt");
            return start - tonnes;
        }
        /// <summary>One line on what the station is waiting for.</summary>
        public string StillNeeds()
        {
            if (!CoreDone) return "The core needs " + (Cfg.CoreTonnes - core).ToString("F1") + " t more.";
            if (!PowerDone) return "The power plant needs " + (Cfg.PowerTonnes - power).ToString("F1") + " t more.";
            if (!TrackDone) return "The rail needs " + (Cfg.RailTonnes - track).ToString("F1") + " t more.";
            return crewed ? "Everything is in place." : "All parts delivered. It just needs a crew.";
        }

        static void Fill(ref double have, double need, ref double tonnes)
        {
            double t = Math.Max(0, Math.Min(tonnes, need - have));
            have += t; tonnes -= t;
        }

        public void Save(ConfigNode n)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            n.AddValue("name", name); n.AddValue("body", body);
            Action<string, double> put = (k, v) => n.AddValue(k, v.ToString("R", c));
            put("lat", lat); put("lon", lon); put("heading", heading); put("step", step); put("angle", angle); put("tallest", tallest); put("dip", dip); put("score", score);
            put("core", core); put("power", power); put("track", track); put("readyAt", readyAt); put("cable", cable); put("cableAt", cableAt); put("magnets", magnets); put("magnetsAt", magnetsAt); put("alarm", alarm ? 1 : 0);
            foreach (string w in staff) n.AddValue("staff", w);
            put("scanned", scanned ? 1 : 0); put("crewed", crewed ? 1 : 0);
            n.AddValue("swept", string.Concat(Array.ConvertAll(swept, b => b ? "1" : "0")));
            n.AddValue("rail", string.Join(" ", Array.ConvertAll(rail, h => h.ToString("F2", c))));
        }

        public static RailSite Load(ConfigNode n)
        {
            RailSite s = new RailSite { name = n.GetValue("name") ?? "Site", body = n.GetValue("body") ?? "" };
            Func<string, double> get = k => Structure.Num(n, k);
            s.lat = get("lat"); s.lon = get("lon"); s.heading = get("heading"); s.step = get("step"); s.angle = get("angle"); s.tallest = get("tallest"); s.dip = get("dip"); s.score = get("score");
            s.core = get("core"); s.power = get("power"); s.track = get("track"); s.readyAt = get("readyAt"); s.cable = get("cable"); s.cableAt = get("cableAt"); s.magnets = get("magnets"); s.magnetsAt = get("magnetsAt"); s.alarm = get("alarm") > 0;
            s.staff.AddRange(n.GetValues("staff"));
            s.scanned = get("scanned") > 0; s.crewed = get("crewed") > 0;
            string w = n.GetValue("swept") ?? "";
            for (int i = 0; i < Strips && i < w.Length; i++) s.swept[i] = w[i] == '1';
            string[] h = (n.GetValue("rail") ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            s.rail = Array.ConvertAll(h, x => double.Parse(x, CultureInfo.InvariantCulture));
            return s.rail.Length < 4 || s.step <= 0 || s.body == "" ? null : s;
        }
    }

    /// <summary>Looks for crater walls worth launching off, using the terrain in the player's own game.</summary>
    public static class Survey
    {
        public const double ScanStep = 150, Reach = 17000, Clearance = 6, MinLength = 3000, MaxLength = 12000;

        /// <summary>The home world's nearest moon with a surface (the Mun).</summary>
        // ---- the near side: where the best cable grows ----
        /// <summary>How far from the point under its planet the career contract's station may stand, in degrees.</summary>
        public const double NearSide = 15;
        static readonly Dictionary<string, double[]> under = new Dictionary<string, double[]>();
        static float underAt;

        /// <summary>A moon that always shows its planet the same face.</summary>
        public static bool Locked(CelestialBody b)
        {
            if (b == null || Phys.IsStar(b) || Phys.IsStar(b.referenceBody) || b.orbit == null || b.orbit.period <= 0) return false;
            return Math.Abs(b.rotationPeriod - b.orbit.period) < 0.01 * b.orbit.period;
        }

        /// <summary>The point on a moon directly under its planet. False for a world that is not a moon.</summary>
        public static bool Under(CelestialBody b, out double lat, out double lon)
        {
            lat = lon = 0;
            if (b == null || Phys.IsStar(b) || Phys.IsStar(b.referenceBody)) return false;
            if (Time.realtimeSinceStartup > underAt) { under.Clear(); underAt = Time.realtimeSinceStartup + 10; }
            double[] got;
            if (under.TryGetValue(b.bodyName, out got)) { lat = got[0]; lon = got[1]; return true; }
            Vector3d p = Phys.Centre(b.referenceBody);
            Func<double, double, double> far = (la, lo) => Phys.Sub(b.GetWorldSurfacePosition(la, lo, 0), p).magnitude;
            double best = double.MaxValue;
            for (double lo = -180; lo < 180; lo += 2) { double d = far(0, lo); if (d < best) { best = d; lon = lo; } }
            double cl = lon;
            for (double la = -6; la <= 6; la += 0.2)
                for (double lo = cl - 3; lo <= cl + 3; lo += 0.2) { double d = far(la, lo); if (d < best) { best = d; lat = la; lon = lo; } }
            lon = MegaMath.WrapDegrees(lon);
            under[b.bodyName] = new[] { lat, lon };
            return true;
        }

        /// <summary>Degrees across the ground from the point under the planet, or -1 for a world that is not a moon.</summary>
        public static double FromUnder(CelestialBody b, double lat, double lon)
        {
            double ula, ulo;
            if (!Under(b, out ula, out ulo)) return -1;
            return Phys.GroundDistance(b, lat, lon, ula, ulo) / b.Radius * 180 / Math.PI;
        }

        /// <summary>
        /// The career contract's rule for the first station: near side, near the equator, within NearSide degrees of
        /// the point under Kerbin. Null when no rule applies (sandbox, science, or any later station).
        /// </summary>
        public static Func<double, double, bool> Rule(CelestialBody b)
        {
            MegaScenario m = MegaScenario.Instance;
            if (!MegaScenario.Career || m == null || !m.Reached(Stage.Survey) || b == null || b != Target) return null;
            double ula, ulo;
            if (!Under(b, out ula, out ulo)) return null;
            return (la, lo) => Phys.GroundDistance(b, la, lo, ula, ulo) / b.Radius * 180 / Math.PI <= NearSide;
        }

        /// <summary>How far around the Space Center the first contract wants mapped, in degrees: 150 km on Kerbin.</summary>
        public static double KscDegrees(CelestialBody home) { return home == null ? 14 : 150000 / home.Radius * 180 / Math.PI; }

        /// <summary>Career, while the prospecting contract is being worked, on the home world.</summary>
        public static bool Prospecting(CelestialBody b)
        {
            MegaScenario m = MegaScenario.Instance;
            return MegaScenario.Career && m != null && b != null && b.isHomeWorld && !m.Done(Stage.Prospect) && m.Working(Stage.Prospect);
        }

        /// <summary>How much of the ground within 150 km of the Space Center is mapped from orbit.</summary>
        public static double KscCoverage()
        {
            CelestialBody home = null; foreach (CelestialBody c in FlightGlobals.Bodies) if (c.isHomeWorld) home = c;
            if (home == null) return 0;
            WorldMap w = Mapping.For(home, false);
            return w == null ? 0 : w.CoverageAround(Elevators.KscLat, Elevators.KscLon, KscDegrees(home));
        }

        /// <summary>How much of the ground the survey needs is mapped: the near side patch under the rule, else the crater belt.</summary>
        public static double MapCoverage(CelestialBody b)
        {
            double ula, ulo;
            if (Rule(b) != null && Under(b, out ula, out ulo)) { WorldMap w = Mapping.For(b, false); return w == null ? 0 : w.CoverageAround(ula, ulo, NearSide); }
            return Mapping.Coverage(b, -Mapping.CraterBand, Mapping.CraterBand);
        }

        /// <summary>
        /// Cable grows best under the planet's steady pull: full rate within NearSide degrees of the point under it,
        /// down to a quarter on the far side. Only on moons that keep one face to their planet; elsewhere, full rate.
        /// </summary>
        public static double CableFactor(CelestialBody b, double lat, double lon)
        {
            if (!Locked(b)) return 1;
            double d = FromUnder(b, lat, lon);
            if (d < 0) return 1;
            return Math.Max(0.25, 1 - 0.75 * Math.Max(0, d - NearSide) / (180 - NearSide));
        }

        public static CelestialBody Target
        {
            get
            {
                CelestialBody best = null;
                foreach (CelestialBody b in FlightGlobals.Bodies)
                    if (b.referenceBody != null && b.referenceBody != b && b.referenceBody.isHomeWorld && b.pqsController != null && (best == null || b.orbit.semiMajorAxis < best.orbit.semiMajorAxis)) best = b;
                return best;
            }
        }

        /// <summary>Rails need solid ground, no air to burn up in, and a world big enough to lay several kilometres of track on.</summary>
        /// <summary>
        /// Worlds that grow magnets: the home world's moons other than the survey target (in the stock game, Minmus).
        /// Any launch station there makes magnets instead of cable.
        /// </summary>
        public static bool MagnetWorld(CelestialBody b)
        {
            if (b == null || b.referenceBody == null || b.referenceBody == b || !b.referenceBody.isHomeWorld || b.atmosphere) return false;
            CelestialBody t = Target;
            return t != null && b != t;
        }

        /// <summary>The world magnets come from, if there is one.</summary>
        public static CelestialBody MagnetTarget
        {
            get
            {
                CelestialBody best = null;
                foreach (CelestialBody b in FlightGlobals.Bodies)
                    if (MagnetWorld(b) && b.pqsController != null && (best == null || b.orbit.semiMajorAxis < best.orbit.semiMajorAxis)) best = b;
                return best;
            }
        }

        public static bool CanHost(CelestialBody b) { return b != null && b.pqsController != null && !b.atmosphere && b.Radius >= 50000; }

        /// <summary>A station already there: within 5 km, or in the same named crater.</summary>
        public static RailSite Neighbour(RailSite s)
        {
            return MegaScenario.Instance.sites.Find(x => x.body == s.body && (x.name == s.name || Phys.GroundDistance(s.Body, x.lat, x.lon, s.lat, s.lon) < 5000));
        }

        static double Height(CelestialBody b, double lat, double lon) { return Phys.Terrain(b, lat, lon); }

        /// <summary>Fits a rail to the ground running from a point along a heading. Null if nothing usable.</summary>
        public static RailSite Try(CelestialBody b, string name, double lat, double lon, double heading, double step)
        {
            int n = (int)(Reach / step) + 1;
            double[] g = new double[n];
            for (int i = 0; i < n; i++)
            {
                double la, lo;
                ShotMath.Walk(lat, lon, heading, i * step / b.Radius, out la, out lo);
                g[i] = Height(b, la, lo);
            }
            double grav = Phys.Mu(b) / (b.Radius * b.Radius);
            double shortest = RailProfile.Loose ? MinLength * 0.7 : MinLength;
            RailProfile p = RailProfile.Solve(g, step, Clearance, Cfg.MinBend, shortest, MaxLength, grav)
                ?? RailProfile.Solve(g, step, Clearance, Cfg.MinBend * 0.6, shortest, MaxLength, grav);
            if (p == null) return null;
            RailSite s = new RailSite { name = name, body = b.bodyName, lat = lat, lon = lon, heading = heading, step = step, angle = p.exitAngle, tallest = p.tallest, dip = p.dip };
            s.score = Math.Max(1, p.score * RailProfile.EquatorFactor(lat) - RailProfile.GroundPenalty(Spread(b, lat, lon, 120)));
            s.rail = new double[p.end + 1];
            double[] soft = p.rail;
            for (int pass = 0; pass < (int)(900 / step); pass++)       // ease in and out of each bend, so the g-force does not jump
            {
                double[] o = (double[])soft.Clone();
                for (int i = 1; i < o.Length - 1; i++) o[i] = (soft[i - 1] + 2 * soft[i] + soft[i + 1]) / 4;
                soft = o;
            }
            for (int i = 0; i < s.rail.Length; i++) s.rail[i] = Math.Max(soft[i], g[i] + Clearance);      // smoothing must never take it into the ground
            return s;
        }

        /// <summary>Difference between the highest and lowest ground on a ring around a point.</summary>
        public static double Spread(CelestialBody b, double lat, double lon, double radius)
        {
            double lo = Height(b, lat, lon), hi = lo;
            for (int i = 0; i < 6; i++)
            {
                double la, ln; ShotMath.Walk(lat, lon, i * 60, radius / b.Radius, out la, out ln);
                double h = Height(b, la, ln); lo = Math.Min(lo, h); hi = Math.Max(hi, h);
            }
            return hi - lo;
        }

        /// <summary>The flattest place to park near a site: to the right of the rail, clear of the buildings, inside loading range.</summary>
        public static void Parking(RailSite s, out double lat, out double lon)
        {
            CelestialBody b = s.Body; double best = double.MaxValue; lat = s.lat; lon = s.lon;
            for (double d = 200; d <= 1400; d += 100)
                for (double a = 60; a <= 150; a += 15)
                {
                    double la, ln; ShotMath.Walk(s.lat, s.lon, s.heading + a, d / b.Radius, out la, out ln);
                    double q = Spread(b, la, ln, 12) + d / 1000;      // metres of tilt, with a nudge towards closer spots
                    if (q < best) { best = q; lat = la; lon = ln; }
                }
        }

        static bool Named(string n) { return n.Contains("Crater") && !n.Contains("Highland") && !n.Contains("Midland") && !n.Contains("Lowland") && !n.Contains("Polar"); }

        /// <summary>The search, chopped into small steps so the game keeps running. Yields progress from 0 to 1.</summary>
        public static IEnumerable Search(CelestialBody b, List<RailSite> found) { return Search(b, found, null); }

        /// <summary>As above, only where ok allows: the career contract's near side rule.</summary>
        public static IEnumerable Search(CelestialBody b, List<RailSite> found, Func<double, double, bool> ok)
        {
            Dictionary<string, List<double[]>> craters = new Dictionary<string, List<double[]>>();
            if (b.BiomeMap != null)
                for (int la = -45; la <= 45; la++)
                {
                    for (int lo = -180; lo < 180; lo++)
                    {
                        if (!Mapping.Mapped(b, la, lo)) continue;          // only ground mapped from orbit
                        if (ok != null && !ok(la, lo)) continue;
                        string n = b.BiomeMap.GetAtt(la * Math.PI / 180, lo * Math.PI / 180).name;
                        if (!Named(n)) continue;
                        List<double[]> l;
                        if (!craters.TryGetValue(n, out l)) craters[n] = l = new List<double[]>();
                        l.Add(new double[] { la, lo });
                    }
                    yield return 0.0;
                }
            int total = craters.Count + Zones;
            HashSet<string> tried = new HashSet<string>();
            foreach (KeyValuePair<string, List<double[]>> c in craters)
            {
                foreach (object o in Best(b, c.Key, c.Value, found)) yield return (tried.Count + (double)o) / total;
                tried.Add(c.Key);
            }

            // Too few? Reroll with looser limits: craters that gave nothing, then open ground near the equator.
            // Places that already have a station are still left out.
            if (found.Count < Wanted)
            {
                RailProfile.Loose = true;
                try
                {
                    Debug.Log("[Megastructures] Only " + found.Count + " sites on strict limits. Rerolling with looser ones.");
                    int k = 0;
                    foreach (KeyValuePair<string, List<double[]>> c in craters)
                    {
                        if (found.Count >= Wanted) break;
                        if (found.Exists(f => f.name == c.Key)) continue;
                        foreach (object o in Best(b, c.Key, c.Value, found)) yield return (k + (double)o) / total;
                        k++;
                    }
                    // Under the near side rule, three strips of open ground across the allowed patch instead.
                    double ula, ulo;
                    if (ok != null && Under(b, out ula, out ulo))
                        for (int z = 0; z < 3 && found.Count < Wanted; z++)
                        {
                            List<double[]> l = new List<double[]>();
                            for (double la = ula - 12; la <= ula + 12; la += 3)
                                for (double lo = ulo - 14 + z * 9.5; lo <= ulo - 4.5 + z * 9.5; lo += 2) { double ln = MegaMath.WrapDegrees(lo); if (Mapping.Mapped(b, la, ln) && ok(la, ln)) l.Add(new double[] { la, ln }); }
                            if (l.Count == 0) continue;
                            foreach (object o in Best(b, "Near side plain " + (z + 1), l, found)) yield return (craters.Count + z + (double)o) / total;
                        }
                    for (int z = 0; ok == null && z < Zones && found.Count < Wanted; z++)
                    {
                        List<double[]> l = new List<double[]>();
                        for (int la = -12; la <= 12; la += 4) for (int lo = 0; lo < 40; lo += 5) { double ln = MegaMath.WrapDegrees(z * 360.0 / Zones + lo); if (Mapping.Mapped(b, la, ln)) l.Add(new double[] { la, ln }); }
                        if (l.Count == 0) continue;
                        foreach (object o in Best(b, b.bodyName + " plain " + (z + 1), l, found)) yield return (craters.Count + z + (double)o) / total;
                    }
                }
                finally { RailProfile.Loose = false; }
            }
            found.Sort((x, y) => y.score.CompareTo(x.score));
            if (found.Count > 5) found.RemoveRange(5, found.Count - 5);
        }

        const int Wanted = 4, Zones = 9;     // the survey contract needs three, so aim for one spare

        /// <summary>The best site in one area, skipping anywhere with a station already. Adds it to found. Yields progress through the area, 0 to 1.</summary>
        static IEnumerable Best(CelestialBody b, string name, List<double[]> spots, List<RailSite> found)
        {
            RailSite best = null;
            int skip = Math.Max(1, spots.Count / 100);
            for (int i = 0; i < spots.Count; i += skip)
            {
                RailSite s = Try(b, name, spots[i][0], spots[i][1], 90, ScanStep);
                if (s != null && Neighbour(s) != null) yield break;          // this crater already has a station
                if (s != null && (best == null || s.score > best.score)) best = s;
                yield return i / (double)spots.Count;
            }
            if (best == null) yield break;
            // Shuffle around the best start and try slightly different headings.
            List<RailSite> near = new List<RailSite> { best };
            foreach (double h in new double[] { 82, 90, 98 })
                for (int dx = -2; dx <= 2; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        RailSite s = Try(b, name, best.lat + dy * 0.4, MegaMath.WrapDegrees(best.lon + dx * 0.4), h, ScanStep);
                        if (s != null && Neighbour(s) == null) near.Add(s);
                        yield return 1.0;
                    }
            // The 150 m scan can step right over a narrow gully. Survey the top few at the 50 m the station is built from,
            // and keep whichever is still best once those dips show up.
            near.Sort((x, y) => y.score.CompareTo(x.score));
            RailSite pick = null;
            for (int i = 0; i < Math.Min(4, near.Count); i++)
            {
                RailSite f = Try(b, name, near[i].lat, near[i].lon, near[i].heading, 50);
                if (f != null && Neighbour(f) == null && (pick == null || f.score > pick.score)) pick = f;
                yield return 1.0;
            }
            if (pick != null) found.Add(pick);
        }

        /// <summary>Same place, measured finely enough to build on.</summary>
        public static RailSite Refine(RailSite s)
        {
            RailSite f = Try(s.Body, s.name, s.lat, s.lon, s.heading, 50);
            if (f != null) return f;
            RailProfile.Loose = true;                  // found on the loose reroll: measure it on the same limits
            try { return Try(s.Body, s.name, s.lat, s.lon, s.heading, 50) ?? s; }
            finally { RailProfile.Loose = false; }
        }
    }
}
