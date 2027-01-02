using System;
using System.Collections;
using System.Collections.Generic;
using FinePrint;
using UnityEngine;

namespace Megastructures
{
    /// <summary>Runs the terrain search in the background, keeps the waypoints up to date and spots low passes.</summary>
    public class SurveyDesk : MonoBehaviour
    {
        const float Budget = 0.005f;      // seconds of searching per frame
        IEnumerator search; List<RailSite> found; List<ElevatorBase> foundBases;
        public double Progress { get; private set; }
        public bool Searching { get { return search != null && foundBases == null; } }
        public bool SearchingBases { get { return search != null && foundBases != null; } }
        public bool CameUpEmpty; CelestialBody target;
        readonly List<Waypoint> points = new List<Waypoint>();
        string shown = ""; float next; bool waypointsBroken;

        static MegaScenario M { get { return MegaScenario.Instance; } }

        public bool ShowSurvey;      // keep survey markers up once there is a station. Until then they always show

        public void Begin(CelestialBody b)
        {
            if (b == null || search != null) return;
            target = b; foundBases = null;
            M.candidates.RemoveAll(c => c.Body == b && !c.scanned);
            found = new List<RailSite>(); Progress = 0; CameUpEmpty = false;
            search = Survey.Search(b, found, Survey.Rule(b)).GetEnumerator();
        }

        /// <summary>Looks for flat places on the equator for an elevator base.</summary>
        public void BeginBases(CelestialBody b)
        {
            if (b == null || search != null) return;
            target = b; found = null; foundBases = new List<ElevatorBase>(); Progress = 0;
            M.baseCandidates.RemoveAll(c => c.Body == b);
            search = Elevators.FindBases(b, foundBases).GetEnumerator();
        }

        void Update()
        {
            if (M == null) return;
            try
            {
                Work();
                Map();
                if (Time.realtimeSinceStartup < next) return;
                next = Time.realtimeSinceStartup + 0.5f;
                // In career the crater search starts by itself once enough of the Mun is mapped from orbit.
                if (MegaScenario.Career && M.Reached(Stage.Survey) && !M.candidates.Exists(c => c.Body == Survey.Target) && !Searching && !CameUpEmpty && M.Working(Stage.Survey)
                    && Survey.MapCoverage(Survey.Target) >= Cfg.MapNeed) Begin(Survey.Target);
                // And Minmus's, for the magnet works.
                CelestialBody mb = Survey.MagnetTarget;
                if (MegaScenario.Career && mb != null && M.Reached(Stage.MagnetSurvey) && !M.candidates.Exists(c => c.Body == mb) && !Searching && !CameUpEmpty && M.Working(Stage.MagnetSurvey)
                    && Survey.MapCoverage(mb) >= Cfg.MapNeed) Begin(mb);
                Passes();
                Waypoints();
            }
            catch (Exception e) { Debug.LogException(e); search = null; CameUpEmpty = true; next = Time.realtimeSinceStartup + 30; }
        }

        void Work()
        {
            if (search == null) return;
            float stop = Time.realtimeSinceStartup + Budget;
            while (Time.realtimeSinceStartup < stop)
            {
                if (search.MoveNext()) { Progress = (double)search.Current; continue; }
                search = null;
                if (foundBases != null)
                {
                    foreach (ElevatorBase e in foundBases) if (Elevators.Neighbour(e) == null) M.baseCandidates.Add(e);
                    Debug.Log("[Megastructures] Elevator base search of " + target.bodyName + " finished, sites: " + foundBases.Count);
                    Ui.Say(foundBases.Count > 0 ? foundBases.Count + " possible elevator bases marked on " + target.bodyName : "No flat dry ground on " + target.bodyName + "'s equator. Land where you want it and mark it from the ship.");
                    foundBases = null;
                    return;
                }
                foreach (RailSite s in found)
                    if (!M.candidates.Exists(c => c.body == s.body && c.name == s.name) && Survey.Neighbour(s) == null) M.candidates.Add(s);
                CameUpEmpty = found.Count == 0;
                Debug.Log("[Megastructures] Survey of " + target.bodyName + " finished, sites: " + found.Count);
                foreach (RailSite s in found)
                    Debug.Log("[Megastructures]   " + s.name + " at " + s.lat.ToString("F2") + ", " + s.lon.ToString("F2") + " heading " + s.heading + ": length "
                        + s.Path.Length.ToString("F0") + " m, exit " + s.angle.ToString("F1") + " deg, tallest " + s.tallest.ToString("F0") + " m, score " + s.score.ToString("F0"));
                Ui.Say(found.Count > 0 ? "Satellite maps suggest " + found.Count + " launch sites to look at on " + target.bodyName + "" : "No obvious launch sites on the maps. Fly low and survey one yourself.");
                return;
            }
        }

        double lastMap = double.NaN; Vessel mapper; int mapNoted = -1; bool mapShown; string lastMode;

        /// <summary>Every frame while mapping from orbit: marks the ground passed over since last time.</summary>
        void Map()
        {
            Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            MegaSurveyScanner s = v == null || !v.loaded ? null : MegaSurveyScanner.On(v);
            if (s == null || !s.on || !s.status.StartsWith("Mapping") || v != mapper) { lastMap = double.NaN; mapper = v; return; }
            if (Mapping.Sweep(v, ref lastMap) > 0) s.busyUntil = Time.realtimeSinceStartup + 0.6f;
        }

        /// <summary>The part of a world that matters for its maps: the crater belt on an airless world, the equator elsewhere.</summary>
        public static void Belt(CelestialBody b, out double south, out double north)
        {
            north = Survey.CanHost(b) ? Mapping.CraterBand : Phys.ElevatorMaxLat; south = -north;
        }

        /// <summary>Feeds the active ship's scanner: power, height, and which strips of which sites it can see.</summary>
        void Passes()
        {
            if (!HighLogic.LoadedSceneIsFlight) return;
            Vessel v = FlightGlobals.ActiveVessel;
            float now = Time.realtimeSinceStartup;
            if (v == null || !v.loaded || v.isEVA) return;
            MegaSurveyScanner s = MegaSurveyScanner.On(v);
            if (s == null || !s.on) return;
            CelestialBody b = v.mainBody;
            if (b.pqsController == null) { s.status = "Nothing to map at " + b.bodyName; return; }
            double high = v.altitude - Phys.Terrain(b, v.latitude, v.longitude), low, top;
            Mapping.Band(b, out low, out top);
            // Close to the ground (measured from the ground, not sea level) it surveys lines up close; higher up it maps.
            bool close = Survey.CanHost(b) && high <= Cfg.ScanCeiling;
            bool orbit = !close && !v.LandedOrSplashed && v.altitude >= low && v.altitude <= top;
            string mode = close ? "close" : orbit ? "map" : "";
            if (mode != lastMode && mode != "" && lastMode != null)
                Ui.Say(close ? "Survey scanner: close survey, under " + Phys.Km(Cfg.ScanCeiling) + " above the ground. Fly along a marked line." : "Survey scanner: mapping from orbit.");
            lastMode = mode;
            if (!orbit && !close)
            {
                s.status = v.altitude > top ? "Too high to map: under " + Phys.Km(top) + " please"
                    : Survey.CanHost(b) ? "Between jobs: map from " + Phys.Km(low) + " to " + Phys.Km(top) + ", or survey lines below " + Phys.Km(Cfg.ScanCeiling)
                    : "Map from orbit, " + Phys.Km(low) + " to " + Phys.Km(top) + " up";
                return;
            }
            if (Phys.Charge(v) < Cfg.ScanPower * 0.5) { s.status = "No power"; return; }      // the scanner takes its power itself, every physics step
            if (orbit)
            {
                double south, north; Belt(b, out south, out north);
                bool near = Survey.Rule(b) != null, ksc = Survey.Prospecting(b);
                int pc = (int)((ksc ? Survey.KscCoverage() : near ? Survey.MapCoverage(b) : Mapping.Coverage(b, south, north)) * 100);
                string what = ksc ? "the ground around the Space Center" : near ? "the near side under " + b.referenceBody.bodyName : north > 10 ? "the crater belt" : "the equator";
                if (!s.status.StartsWith("Mapping") && !mapShown) { mapShown = true; Ui.OpenForMap(); }      // the first time in each flight, show the map
                s.status = "Mapping from orbit: " + pc + "% of " + what;
                s.strip = Mapping.Swath(b, v.altitude) * Math.PI / 180 * b.Radius;
                if (pc / 10 != mapNoted / 10 && mapNoted >= 0) Ui.Say(b.bodyName + ": " + pc + "% of " + what + " mapped");
                mapNoted = pc;
                return;
            }
            s.strip = Cfg.ScanSwath;
            if (!M.Working(MegaScenario.SurveyStage(v.mainBody))) { s.status = "Waiting for the survey contract"; return; }
            s.status = "Scanning: close survey, fly along a marked line";
            foreach (RailSite c in M.candidates)
            {
                if (c.scanned || c.Body != v.mainBody || c.Sweep(v.latitude, v.longitude, Cfg.ScanSwath) == 0) continue;
                s.busyUntil = now + 1; s.status = "Scanning " + c.name;
                Ui.Watch(c);
                if (c.scanned) Ui.Say(c.name + " surveyed: scores " + c.score.ToString("F0") + " out of 100");
                else if (c.Percent / 25 != (c.Percent - 100 / RailSite.Needed) / 25) Ui.Say(c.name + ": " + c.Percent + "% mapped");
            }
        }

        void Waypoints()
        {
            if (waypointsBroken) return;
            bool place = HighLogic.LoadedSceneIsFlight || HighLogic.LoadedScene == GameScenes.TRACKSTATION;
            List<RailSite> want = new List<RailSite>();
            if (place) { want.AddRange(M.sites); if (M.SurveyOpen) want.AddRange(M.candidates); }
            List<ElevatorBase> elev = new List<ElevatorBase>();
            if (place) { elev.AddRange(M.bases); elev.AddRange(M.baseCandidates); }
            List<TowerSite> towers = new List<TowerSite>();
            if (place) { towers.AddRange(M.towers); towers.AddRange(M.towerCandidates); }
            string key = "";
            foreach (TowerSite t in towers) key += Label(t) + ";";
            foreach (RailSite s in want) key += Label(s) + ";";
            foreach (ElevatorBase e in elev) key += Label(e) + ";";
            if (key == shown) return;
            try
            {
                Remove();
                Stale();
                shown = key;
                int i = 0;
                foreach (RailSite s in want)
                {
                    Waypoint w = new Waypoint();
                    w.celestialName = s.Body.name; w.latitude = s.lat; w.longitude = s.lon; w.altitude = 0; w.height = Phys.Terrain(s.Body, s.lat, s.lon);
                    w.name = Label(s); bool station = M.sites.Contains(s); w.id = station ? "vessel" : "report"; w.seed = station ? 1203 : 77; w.index = i++;      // the seed picks the colour
                    w.isOnSurface = true; w.isNavigatable = true; w.visible = true;
                    WaypointManager.AddWaypoint(w);
                    points.Add(w);
                }
                foreach (ElevatorBase e in elev)
                {
                    if (e.Body == null) continue;
                    Waypoint w = new Waypoint();
                    w.celestialName = e.Body.name; w.latitude = e.lat; w.longitude = e.lon; w.altitude = 0; w.height = Phys.Terrain(e.Body, e.lat, e.lon);
                    w.name = Label(e); bool chosen = M.bases.Contains(e); w.id = chosen ? "vessel" : "report"; w.seed = chosen ? 4410 : 77; w.index = i++;
                    w.isOnSurface = true; w.isNavigatable = true; w.visible = true;
                    WaypointManager.AddWaypoint(w);
                    points.Add(w);
                }
                foreach (TowerSite t in towers)
                {
                    if (t.Body == null) continue;
                    Waypoint w = new Waypoint();
                    w.celestialName = t.Body.name; w.latitude = t.lat; w.longitude = t.lon; w.altitude = 0; w.height = Phys.Terrain(t.Body, t.lat, t.lon);
                    w.name = Label(t); bool chosen = M.towers.Contains(t); w.id = chosen ? "vessel" : "report"; w.seed = chosen ? 5512 : 77; w.index = i++;
                    w.isOnSurface = true; w.isNavigatable = true; w.visible = true;
                    WaypointManager.AddWaypoint(w);
                    points.Add(w);
                }
            }
            catch (Exception e) { waypointsBroken = true; Debug.LogException(e); }
        }

        static string Label(TowerSite t) { return M.towers.Contains(t) ? t.name + (t.Open ? " (space tower)" : " (space tower, building)") : t.name + " (possible space tower)"; }

        static string Label(ElevatorBase e) { return M.bases.Contains(e) ? e.name + (e.Open ? " elevator" : " elevator base") : e.name + " (possible elevator base)"; }

        static string Label(RailSite s) { return M.sites.Contains(s) ? s.name + (s.Open ? " launch station" : " station site") : s.name + (s.scanned ? " (surveyed)" : " survey line"); }

        /// <summary>
        /// KSP keeps waypoints in the save. Any of ours left over from an earlier scene, which it put back by itself,
        /// are found by their names and taken down, so old site markers do not pile up.
        /// </summary>
        void Stale()
        {
            try
            {
                object wm = Late.CallStatic(typeof(WaypointManager), "Instance");
                System.Collections.IEnumerable all = wm == null ? null : Late.Get(wm, "Waypoints") as System.Collections.IEnumerable;
                if (all == null) return;
                List<Waypoint> old = new List<Waypoint>();
                foreach (object o in all) { Waypoint w = o as Waypoint; if (w != null && Ours(w.name) && !points.Contains(w)) old.Add(w); }
                foreach (Waypoint w in old) WaypointManager.RemoveWaypoint(w);
                if (old.Count > 0) Debug.Log("[Megastructures] Took down " + old.Count + " old site markers");
            }
            catch (MissingMethodException) { }
            catch (MissingMemberException) { }
        }

        static bool Ours(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            foreach (string end in new[] { " launch station", " station site", " survey line", " (surveyed)", " elevator base", " (possible elevator base)", " elevator", " (space tower)", " (space tower, building)", " (possible space tower)" }) if (n.EndsWith(end)) return true;
            return false;
        }

        void Remove() { foreach (Waypoint w in points) WaypointManager.RemoveWaypoint(w); points.Clear(); }
        void OnDestroy() { try { Remove(); } catch (Exception e) { Debug.LogException(e); } }
    }
}
