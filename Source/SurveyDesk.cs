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
        IEnumerator search; List<RailSite> found;
        public double Progress { get; private set; }
        public bool Searching { get { return search != null; } }
        public bool CameUpEmpty;
        readonly List<Waypoint> points = new List<Waypoint>();
        string shown = ""; float next; bool waypointsBroken;

        static MegaScenario M { get { return MegaScenario.Instance; } }

        public void Begin()
        {
            CelestialBody b = Survey.Target;
            if (b == null || Searching) return;
            found = new List<RailSite>(); Progress = 0; CameUpEmpty = false;
            search = Survey.Search(b, found).GetEnumerator();
        }

        void Update()
        {
            if (M == null) return;
            try
            {
                Work();
                if (Time.realtimeSinceStartup < next) return;
                next = Time.realtimeSinceStartup + 0.5f;
                if (MegaScenario.Career && M.stage == 0 && M.site == null && M.candidates.Count == 0 && !Searching && !CameUpEmpty && M.Working(0)) Begin();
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
                foreach (RailSite s in found) if (!M.candidates.Exists(c => c.name == s.name)) M.candidates.Add(s);
                CameUpEmpty = found.Count == 0;
                Debug.Log("[Megastructures] Survey search finished, sites: " + found.Count);
                foreach (RailSite s in found)
                    Debug.Log("[Megastructures]   " + s.name + " at " + s.lat.ToString("F2") + ", " + s.lon.ToString("F2") + " heading " + s.heading + ": length "
                        + s.Path.Length.ToString("F0") + " m, exit " + s.angle.ToString("F1") + " deg, tallest " + s.tallest.ToString("F0") + " m, score " + s.score.ToString("F0"));
                Ui.Say(found.Count > 0 ? "Satellite maps suggest " + found.Count + " crater walls to look at" : "No obvious walls on the maps. Fly low and survey one yourself.");
                return;
            }
        }

        /// <summary>A pass counts within 20 km and below 15 km.</summary>
        void Passes()
        {
            if (!HighLogic.LoadedSceneIsFlight || M.site != null) return;
            Vessel v = FlightGlobals.ActiveVessel;
            if (v == null || !v.loaded) return;
            foreach (RailSite s in M.candidates)
            {
                if (s.scanned || s.Body != v.mainBody || v.altitude - Phys.Terrain(v.mainBody, v.latitude, v.longitude) > 15000) continue;
                if (Phys.GroundDistance(v.mainBody, v.latitude, v.longitude, s.lat, s.lon) > 20000) continue;
                s.scanned = true;
                Ui.Say(s.name + " surveyed: scores " + s.score.ToString("F0") + " out of 100");
            }
        }

        void Waypoints()
        {
            if (waypointsBroken) return;
            bool place = HighLogic.LoadedSceneIsFlight || HighLogic.LoadedScene == GameScenes.TRACKSTATION;
            List<RailSite> want = new List<RailSite>();
            if (place) { if (M.site != null) want.Add(M.site); else want.AddRange(M.candidates); }
            string key = "";
            foreach (RailSite s in want) key += Label(s) + ";";
            if (key == shown) return;
            try
            {
                Remove();
                shown = key;
                int i = 0;
                foreach (RailSite s in want)
                {
                    Waypoint w = new Waypoint();
                    w.celestialName = s.Body.name; w.latitude = s.lat; w.longitude = s.lon; w.altitude = 0; w.height = Phys.Terrain(s.Body, s.lat, s.lon);
                    w.name = Label(s); w.id = "report"; w.seed = 77; w.index = i++;
                    w.isOnSurface = true; w.isNavigatable = true; w.visible = true;
                    WaypointManager.AddWaypoint(w);
                    points.Add(w);
                }
            }
            catch (Exception e) { waypointsBroken = true; Debug.LogException(e); }
        }

        static string Label(RailSite s) { return s == M.site ? s.name + " launch station" : s.name + (s.scanned ? " (surveyed)" : " east wall"); }

        void Remove() { foreach (Waypoint w in points) WaypointManager.RemoveWaypoint(w); points.Clear(); }
        void OnDestroy() { try { Remove(); } catch (Exception e) { Debug.LogException(e); } }
    }
}
