using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>Puts the station and rail in the world, one piece at a time as parts are delivered.</summary>
    public class Station : MonoBehaviour
    {
        const float Piece = 40, PylonGap = 80, MastHeight = 20, FootingHeight = 5;
        const double HallBack = -15, HallFront = 75, HallMid = 30;
        const double ShowWithin = 120000;
        const string Models = "Megastructures/Station/";
        public RailSite Site;
        GameObject root, sled, hall, doorLeft, doorRight;
        Light beacon; double open;
        readonly RailSounds sounds = new RailSounds();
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
            sounds.Stop();
            root = sled = hall = doorLeft = doorRight = null; beacon = null; open = 0; sledPieces = 0; built = null; shownTrack = -1;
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

        /// <summary>The ship on this station's sled, if there is one.</summary>
        RailRide Ride { get { return RailRide.Current != null && RailRide.Current.site == Site ? RailRide.Current : null; } }

        void Tick()
        {
            RailSite s = MegaScenario.Instance == null ? null : Site;
            Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (s == null || v == null || s.Body == null || v.mainBody != s.Body) { if (root != null) Clear(); return; }
            Vector3d o, f, u; s.Frame(out o, out f, out u);
            if (Phys.Sub(Phys.Pos(v), o).magnitude > ShowWithin) { if (root != null) Clear(); return; }

            if (root == null || built != s) { Clear(); built = s; root = new GameObject("MegaRailStation"); }
            root.transform.position = o;
            root.transform.rotation = Quaternion.LookRotation((Vector3)f, (Vector3)u);

            Building(s, "marker", "marker", true, -45, 30, 0, 0);
            Building(s, "core", "station_core", s.CoreDone, 5, -30, 24, 20);
            Building(s, "power", "station_power", s.PowerDone, 42, -36, 40, 26);
            Building(s, "crew", "station_crew", s.crewed, 15, 30, 26, 18);
            if (s.CoreDone && hall == null) Hall(s);
            if (hall != null) { Doors(); RailRide sr = Ride; sounds.Tick(hall.transform, sr, sr == null ? new Vector3d(0, 0, 0) : (Vector3d)sr.transform.position); }
            if (s.track > shownTrack) { Track(s); shownTrack = s.track; }

            if (s.TrackDone && s.crewed)
            {
                RailRide r = Ride;
                Sled(r != null ? r.Length : Time.realtimeSinceStartup < sledRests ? restLength : 9);
                double at = 40;
                if (r != null && r.fired)
                {
                    // Work from where the ship is drawn this frame. The physics step's own figure is a moment old,
                    // which at 800 m/s puts the sled many metres behind.
                    Vector3d d = Phys.Sub(r.transform.position, o);
                    at = Math.Min(s.Path.Nearest(Vector3d.Dot(d, f), Vector3d.Dot(d, u)) + r.Middle, s.Path.Length);
                    sledRests = Time.realtimeSinceStartup + 12; restLength = r.Length;
                }
                else if (r != null) at = r.SledAt;
                else if (Time.realtimeSinceStartup < sledRests) at = s.Path.Length;       // stays at the rim for a bit, then goes home
                Pose(sled.transform, s, at);
            }
        }

        /// <summary>Ground height relative to the start of the rail, at metres forward and right of it.</summary>
        static double Ground(RailSite s, double forward, double right)
        {
            CelestialBody b = s.Body; double la, lo;
            double d = Math.Sqrt(forward * forward + right * right), bearing = s.heading + Math.Atan2(right, forward) * 180 / Math.PI;
            ShotMath.Walk(s.lat, s.lon, bearing, d / b.Radius, out la, out lo);
            return Phys.Terrain(b, la, lo) - s.rail[0];
        }

        /// <summary>
        /// A building with its floor level with the highest ground under it, standing on blocks that each go down
        /// as far as the ground does, so slopes give steps and not a floating shelf.
        /// </summary>
        void Building(RailSite s, string key, string model, bool show, double forward, double right, double wide, double deep)
        {
            if (!show || buildings.ContainsKey(key)) return;
            double y = Ground(s, forward, right);
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) y = Math.Max(y, Ground(s, forward + i * deep / 2, right + j * wide / 2));
            GameObject g = buildings[key] = Put(model, new Vector3((float)right, (float)y, (float)forward), Quaternion.identity);
            if (wide <= 0) return;
            Footings(s, forward, right, wide, deep, z => y - 1);
            Lamp(g, 0, 22, 0, 70, 1.6f, new Color(1f, 0.9f, 0.72f, 1f));        // so there is something to see at night
        }

        void Footings(RailSite s, double forward, double right, double wide, double deep, Func<double, double> top)
        {
            int nx = (int)Math.Ceiling(wide / 10), nz = (int)Math.Ceiling(deep / 10);
            double w = wide / nx, d = deep / nz;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    double x = right - wide / 2 + w * (i + 0.5), z = forward - deep / 2 + d * (j + 0.5), low = Ground(s, z, x), t = top(z);
                    for (int k = 0; k < 4; k++) low = Math.Min(low, Ground(s, z + (k / 2 - 0.5) * d, x + (k % 2 - 0.5) * w));
                    int n = Math.Min(20, (int)Math.Ceiling((t - low + 1.5) / FootingHeight));
                    for (int k = 0; k < n; k++)
                        Put("footing", new Vector3((float)x, (float)(t - k * FootingHeight), (float)z), Quaternion.identity).transform.localScale = new Vector3((float)(w / 10), 1, (float)(d / 10));
                }
        }

        static Light Lamp(GameObject on, float x, float y, float z, float range, float power, Color c)
        {
            GameObject lamp = new GameObject("MegaLight");
            lamp.transform.SetParent(on.transform); lamp.transform.localPosition = new Vector3(x, y, z);
            Light l = lamp.AddComponent<Light>();
            l.type = LightType.Point; l.range = range; l.intensity = power; l.color = c;
            return l;
        }

        // ---- the launch hall over the start of the rail ----
        void Hall(RailSite s)
        {
            hall = Put("hall", new Vector3(0, 0, 0), Quaternion.identity);
            Pose(hall.transform, s, HallMid);
            Footings(s, HallMid, 0, 22, HallFront - HallBack, z => { double a, b, c, d; s.Path.At(z, out a, out b, out c, out d); return b - 2; });
            doorLeft = Door(180); doorRight = Door(0);
            Lamp(hall, 0, 8, -28, 45, 1.3f, new Color(1f, 0.93f, 0.8f, 1f));
            Lamp(hall, 0, 8, 12, 45, 1.3f, new Color(1f, 0.93f, 0.8f, 1f));
            beacon = Lamp(hall, 0, 9, 36, 40, 0, new Color(1f, 0.5f, 0.1f, 1f));
        }

        GameObject Door(float turn)
        {
            GameObject g = Model("hall_door");
            g.transform.SetParent(hall.transform);
            g.transform.localRotation = Quaternion.AngleAxis(turn, new Vector3(0, 1, 0));
            g.transform.localScale = new Vector3(1, 1, 1);
            return g;
        }

        void Doors()
        {
            RailRide r = Ride;
            double want = r != null && r.armed ? 1 : 0, step = Time.deltaTime / RailRide.DoorSeconds;
            bool moving = Math.Abs(want - open) > 1e-4;
            open += Math.Max(-step, Math.Min(step, want - open));
            double ease = open * open * (3 - 2 * open);
            float slide = (float)(ease * 8.6), front = (float)(HallFront - HallMid) + 0.7f;
            doorRight.transform.localPosition = new Vector3(slide, 0, front);
            doorLeft.transform.localPosition = new Vector3(-slide, 0, front);
            beacon.intensity = (moving || want > 0) && (int)(Time.realtimeSinceStartup * 4) % 2 == 0 ? 2.5f : 0;
        }

        const float SledPiece = 3;
        int sledPieces; float sledRests; double restLength;

        /// <summary>A sled as long as the ship, made of three metre pieces, with the blast plate just behind the engines.</summary>
        void Sled(double length)
        {
            int n = Math.Max(2, Math.Min(14, (int)Math.Ceiling(length / SledPiece)));
            if (sled != null && n == sledPieces) return;
            if (sled != null) Destroy(sled);
            sledPieces = n;
            sled = new GameObject("MegaSled");
            sled.transform.SetParent(root.transform); sled.transform.localScale = new Vector3(1, 1, 1);
            for (int i = 0; i <= n; i++)
            {
                GameObject g = Model(i < n ? "sled" : "sled_plate");
                g.transform.SetParent(sled.transform);
                g.transform.localPosition = new Vector3(0, 0, i < n ? SledPiece * (i - (n - 1) / 2f) : -SledPiece * n / 2f - 0.7f);
                g.transform.localRotation = Quaternion.identity; g.transform.localScale = new Vector3(1, 1, 1);
            }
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
                    float wide = (float)(1 + Math.Min(1.5, tall / 80)) * (1 + 0.2f * i);        // tall ones start thicker and spread more
                    g.transform.localScale = new Vector3(wide, (float)(tall / n / MastHeight), wide);
                    masts.Add(g);
                }
            }
        }
    }
}
