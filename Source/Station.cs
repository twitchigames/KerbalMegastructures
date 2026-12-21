using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>Puts the station and rail in the world, one piece at a time as parts are delivered.</summary>
    public class Station : MonoBehaviour
    {
        const float Piece = 40, PylonGap = 120, MastHeight = 20;
        const double ShowWithin = 120000;
        const string Models = "Megastructures/Station/";
        GameObject root, sled;
        readonly Dictionary<string, GameObject> buildings = new Dictionary<string, GameObject>();
        readonly List<GameObject> track = new List<GameObject>(), masts = new List<GameObject>();
        readonly List<double> trackAt = new List<double>(), mastAt = new List<double>();
        RailSite built; double shownTrack = -1; int errors;

        static GameObject Model(string name)
        {
            GameObject g = Late.Call(GameDatabase.Instance, "GetModel", Models + name) as GameObject;
            if (g == null) throw new InvalidOperationException("Model missing: " + name);
            g.SetActive(true);
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 15;   // local scenery: lit and shadowed like the ground
            return g;
        }

        GameObject Put(string name, Vector3 at, Quaternion turn)
        {
            GameObject g = Model(name);
            g.transform.SetParent(root.transform);
            g.transform.localPosition = at; g.transform.localRotation = turn; g.transform.localScale = new Vector3(1, 1, 1);
            return g;
        }

        void Clear()
        {
            if (root != null) Destroy(root);
            root = sled = null; built = null; shownTrack = -1;
            buildings.Clear(); track.Clear(); masts.Clear(); trackAt.Clear(); mastAt.Clear();
        }

        void OnDestroy() { Clear(); }

        void LateUpdate()
        {
            if (errors > 3) return;
            try { Tick(); }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (++errors > 3) { Clear(); Debug.LogError("[Megastructures] Station drawing switched off after repeated errors."); }
            }
        }

        void Tick()
        {
            RailSite s = MegaScenario.Instance == null ? null : MegaScenario.Instance.site;
            Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (s == null || v == null || s.Body == null || v.mainBody != s.Body) { if (root != null) Clear(); return; }
            Vector3d o, f, u; s.Frame(out o, out f, out u);
            if (Phys.Sub(Phys.Pos(v), o).magnitude > ShowWithin) { if (root != null) Clear(); return; }

            if (root == null || built != s) { Clear(); built = s; root = new GameObject("MegaRailStation"); }
            root.transform.position = o;
            root.transform.rotation = Quaternion.LookRotation((Vector3)f, (Vector3)u);

            Building(s, "marker", "marker", true, -30, 25);
            Building(s, "core", "station_core", s.CoreDone, -35, -55);
            Building(s, "power", "station_power", s.PowerDone, -110, -45);
            Building(s, "crew", "station_crew", s.crewed, -45, 55);
            if (s.track > shownTrack) { Track(s); shownTrack = s.track; }

            if (s.TrackDone && s.crewed)
            {
                if (sled == null) sled = Put("sled", new Vector3(0, 0, 0), Quaternion.identity);
                Pose(sled.transform, s, RailRide.Current == null ? 40 : Math.Min(RailRide.Current.along, s.Path.Length));
            }
        }

        /// <summary>Forward and right in metres from the start of the rail; height comes from the ground there.</summary>
        void Building(RailSite s, string key, string model, bool show, double forward, double right)
        {
            if (!show || buildings.ContainsKey(key)) return;
            CelestialBody b = s.Body;
            double d = Math.Sqrt(forward * forward + right * right), bearing = s.heading + Math.Atan2(right, forward) * 180 / Math.PI, la, lo;
            ShotMath.Walk(s.lat, s.lon, bearing, d / b.Radius, out la, out lo);
            float y = (float)(Phys.Terrain(b, la, lo) - s.rail[0]);
            GameObject g = buildings[key] = Put(model, new Vector3((float)right, y, (float)forward), Quaternion.identity);
            if (key == "marker") return;
            GameObject lamp = new GameObject("MegaFloodlight");      // so there is something to see at night
            lamp.transform.SetParent(g.transform); lamp.transform.localPosition = new Vector3(0, 22, 0);
            Light l = lamp.AddComponent<Light>();
            l.type = LightType.Point; l.range = 70; l.intensity = 1.6f; l.color = new Color(1f, 0.9f, 0.72f, 1f);
        }

        static void Pose(Transform t, RailSite s, double d)
        {
            double pf, pu, df, du; s.Path.At(d, out pf, out pu, out df, out du);
            t.localPosition = new Vector3(0, (float)pu, (float)pf);
            t.localRotation = Quaternion.LookRotation(new Vector3(0, (float)du, (float)df), new Vector3(0, (float)df, (float)-du));
        }

        void Track(RailSite s)
        {
            double len = s.Path.Length, want = len * Math.Min(1, s.track / Cfg.RailTonnes);
            if (s.track <= 0) return;
            for (double d = track.Count * Piece; d < want - 1; d += Piece)
            {
                GameObject g = Put("rail", new Vector3(0, 0, 0), Quaternion.identity);
                Pose(g.transform, s, d + Piece / 2);
                track.Add(g);
            }
            CelestialBody b = s.Body;
            for (double d = mastAt.Count == 0 ? 20 : mastAt[mastAt.Count - 1] + PylonGap; d < want; d += PylonGap)
            {
                mastAt.Add(d);
                double pf, pu, df, du, la, lo; s.Path.At(d, out pf, out pu, out df, out du);
                double a = Math.Atan2(pf, s.Path.Radius + pu);
                ShotMath.Walk(s.lat, s.lon, s.heading, a, out la, out lo);
                double top = Math.Sqrt(pf * pf + (s.Path.Radius + pu) * (s.Path.Radius + pu)) - b.Radius - 1.2, foot = Phys.Terrain(b, la, lo) - 3;
                double tall = Math.Max(2, top - foot);
                int n = (int)Math.Ceiling(tall / (MastHeight * 1.25));
                Vector3 up = new Vector3(0, (float)Math.Cos(a), (float)Math.Sin(a)), at = new Vector3(0, (float)pu, (float)pf) + up * -1.2f;
                Quaternion q = Quaternion.FromToRotation(new Vector3(0, 1, 0), up);
                for (int i = 0; i < n; i++)
                {
                    // Models hang from their top, so stack them downwards from the rail.
                    GameObject g = Put("mast", at + up * (float)(-tall * i / n), q);
                    float wide = 1 + 0.25f * i;
                    g.transform.localScale = new Vector3(wide, (float)(tall / n / MastHeight), wide);
                    masts.Add(g);
                }
            }
        }
    }
}
