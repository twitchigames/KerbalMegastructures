using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// Markers for elevators. While flying a counterweight, the slot it has to reach: a box on the map showing the
    /// allowed spread of altitude and longitude above the base, and in flight a ring at the spot with a label giving
    /// distance and drift. On the ground, a beam of light and a landing circle at each base.
    /// </summary>
    public class ElevatorMarkers : MonoBehaviour
    {
        const int ScaledLayer = 10, BoxPoints = 64, RingPoints = 64;
        const double See = 200000;
        public static ElevatorBase Target;      // the base the counterweight is heading for, chosen in the window
        LineRenderer box, stalk, ring;
        readonly Dictionary<ElevatorBase, LineRenderer[]> beams = new Dictionary<ElevatorBase, LineRenderer[]>();
        readonly Dictionary<string, LineRenderer[]> loopBeams = new Dictionary<string, LineRenderer[]>();
        readonly Dictionary<TowerSite, LineRenderer[]> towerBeams = new Dictionary<TowerSite, LineRenderer[]>();
        Material mat; int errors;
        string label; Vector3 labelAt; Color labelColour; bool labelOn, hidden;

        static readonly Color Amber = new Color(1f, 0.72f, 0.25f, 0.85f), Green = new Color(0.4f, 1f, 0.5f, 0.85f), Blue = new Color(0.55f, 0.85f, 1f, 0.8f);

        LineRenderer Make(string name, int layer, int points)
        {
            if (mat == null) mat = new Material(Visuals.LineShader());
            GameObject g = new GameObject(name); g.layer = layer;
            LineRenderer l = g.AddComponent<LineRenderer>();
            l.material = mat; l.useWorldSpace = true; l.positionCount = points;
            return l;
        }

        static void Paint(LineRenderer l, Color c, double width) { l.startColor = c; l.endColor = c; l.widthMultiplier = (float)width; }
        static void Kill(LineRenderer l) { if (l != null) Destroy(l.gameObject); }
        static void Show(LineRenderer l, bool on) { if (l != null) l.gameObject.SetActive(on); }

        void Clear()
        {
            Kill(box); Kill(stalk); Kill(ring); box = stalk = ring = null;
            foreach (LineRenderer[] b in beams.Values) foreach (LineRenderer l in b) Kill(l);
            beams.Clear(); labelOn = false;
            foreach (LineRenderer[] b in towerBeams.Values) foreach (LineRenderer l in b) Kill(l);
            towerBeams.Clear();
            foreach (LineRenderer[] b in loopBeams.Values) foreach (LineRenderer l in b) Kill(l);
            loopBeams.Clear();
        }

        void OnDestroy() { Clear(); }

        void LateUpdate()
        {
            if (errors > 3) return;
            try { Tick(); }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (++errors > 3) { Clear(); Debug.LogError("[Megastructures] Elevator markers switched off after repeated errors."); }
            }
        }

        /// <summary>The base a counterweight on this world should head for: the one picked in the window, or the first waiting for its cable.</summary>
        public static ElevatorBase SlotFor(CelestialBody b)
        {
            MegaScenario m = MegaScenario.Instance;
            if (m == null) return null;
            if (Target != null && Target.Body == b && !Target.deployed && m.bases.Contains(Target)) return Target;
            ElevatorBase best = null;
            foreach (ElevatorBase e in m.bases)
                if (e.Body == b && !e.deployed && !e.Deploying && (best == null || e.PartsDone && !best.PartsDone)) best = e;
            return best;
        }

        void Tick()
        {
            labelOn = false;
            MegaScenario m = MegaScenario.Instance;
            bool flight = HighLogic.LoadedSceneIsFlight;
            Vessel v = flight ? FlightGlobals.ActiveVessel : null;
            if (m == null || v == null) { if (box != null || beams.Count > 0 || towerBeams.Count > 0 || loopBeams.Count > 0) Clear(); return; }
            bool map = (bool)Late.GetStatic(typeof(MapView), "MapIsEnabled");
            // The slot shows on the map whenever a base on this world is waiting for its cable. Flying a counterweight,
            // it also shows in flight, and turns green once you are in it.
            bool pilot = !v.LandedOrSplashed && Phys.HasPart(v, Phys.CounterPart);
            ElevatorBase slot = SlotFor(v.mainBody);
            SlotCheck c = slot == null || !pilot ? null : Elevators.Slot(v, slot);
            Color col = c != null && c.Ok ? Green : Amber;

            Show(box, slot != null && map); Show(stalk, slot != null && map); Show(ring, slot != null && !map && pilot);
            if (slot != null && map) MapBox(slot, c, col);
            if (slot != null && !map && pilot) WorldRing(v, slot, c, col);
            Beams(v, map || ElevatorRide.Current != null || RailRide.Current != null);
            TowerBeams(v, map || ElevatorRide.Current != null || RailRide.Current != null || TowerLift.Current != null);
            LoopBeams(v, map || ElevatorRide.Current != null || RailRide.Current != null || TowerLift.Current != null);
        }

        /// <summary>A beam of light and the landing circle at each launch loop station that still wants parts or magnets.</summary>
        void LoopBeams(Vessel v, bool hide)
        {
            MegaScenario m = MegaScenario.Instance; CelestialBody b = v.mainBody;
            Dictionary<string, LoopEnd> want = new Dictionary<string, LoopEnd>();
            if (!hide && Beacons.On)
                foreach (LaunchLoop l in m.loops)
                    if (l.Body == b)
                        foreach (LoopEnd e in new[] { l.West, l.East })
                            if ((!e.PartsDone || e.WantsMagnets) && Phys.GroundDistance(b, v.latitude, v.longitude, e.Lat, e.Lon) < See) want[e.Name] = e;
            foreach (string k in new List<string>(loopBeams.Keys)) if (!want.ContainsKey(k)) { foreach (LineRenderer l in loopBeams[k]) Kill(l); loopBeams.Remove(k); }
            float pulse = 0.6f + 0.4f * (float)Math.Sin(Time.realtimeSinceStartup * 3);
            foreach (KeyValuePair<string, LoopEnd> kv in want)
            {
                LoopEnd e = kv.Value; double la0 = e.Lat, lo0 = e.Lon;
                LineRenderer[] set;
                if (!loopBeams.TryGetValue(kv.Key, out set)) loopBeams[kv.Key] = set = new[] { Make("MegaLoopBeam", 0, 2), Make("MegaLoopCircle", 0, RingPoints + 1) };
                Vector3d foot = b.GetWorldSurfacePosition(la0, lo0, Phys.Terrain(b, la0, lo0)), up = Phys.Norm(Phys.Sub(foot, Phys.Centre(b)));
                double seen = Phys.Sub(Phys.Pos(v), foot).magnitude, away = Phys.GroundDistance(b, v.latitude, v.longitude, la0, lo0);
                Color c = away < Ui.Range ? Green : Amber;
                Paint(set[0], new Color(c.r, c.g, c.b, c.a * pulse), Math.Max(3, seen * 0.003));
                set[0].endColor = new Color(c.r, c.g, c.b, 0);
                set[0].SetPosition(0, foot + up * 40); set[0].SetPosition(1, foot + up * Math.Max(3000, seen * 0.35));
                for (int i = 0; i <= RingPoints; i++)
                {
                    double la, lo; ShotMath.Walk(la0, lo0, i * 360.0 / RingPoints, Ui.Range / b.Radius, out la, out lo);
                    set[1].SetPosition(i, b.GetWorldSurfacePosition(la, lo, Phys.Terrain(b, la, lo) + 20));
                }
                Paint(set[1], c, Math.Max(5, Math.Min(80, seen * 0.0035)));
                if (!labelOn && !(v.LandedOrSplashed && away < Ui.Range))
                {
                    Camera cam = FlightCam();
                    if (cam != null) Place(cam.WorldToScreenPoint(foot + up * 60), 1, "<b>" + e.Name + "</b>\n" + Beacons.Far(v, foot) + (away < Ui.Range ? "\n" + Beacons.InRange(v) : ""), c);
                }
            }
        }

        /// <summary>
        /// A beam of light and the landing circle at each possible tower site found, and at a tower still being built.
        /// A finished tower marks itself.
        /// </summary>
        void TowerBeams(Vessel v, bool hide)
        {
            MegaScenario m = MegaScenario.Instance; CelestialBody b = v.mainBody;
            List<TowerSite> want = new List<TowerSite>();
            if (!hide && Beacons.On)
            {
                want.AddRange(m.towerCandidates); want.AddRange(m.towers.FindAll(t => !t.Open));
                want = want.FindAll(t => t.Body == b && Phys.GroundDistance(b, v.latitude, v.longitude, t.lat, t.lon) < See);
            }
            foreach (TowerSite t in new List<TowerSite>(towerBeams.Keys)) if (!want.Contains(t)) { foreach (LineRenderer l in towerBeams[t]) Kill(l); towerBeams.Remove(t); }
            float pulse = 0.6f + 0.4f * (float)Math.Sin(Time.realtimeSinceStartup * 3);
            foreach (TowerSite t in want)
            {
                LineRenderer[] set;
                bool candidate = !m.towers.Contains(t);
                double ring = candidate ? t.HalfWidth(0) + 20 : Ui.Range;
                if (!towerBeams.TryGetValue(t, out set)) towerBeams[t] = set = new[] { Make("MegaTowerBeam", 0, 2), Make("MegaTowerCircle", 0, RingPoints + 1) };
                Vector3d foot = b.GetWorldSurfacePosition(t.lat, t.lon, t.Floor + t.Built), up = Phys.Norm(Phys.Sub(foot, Phys.Centre(b)));
                double seen = Phys.Sub(Phys.Pos(v), foot).magnitude, away = Phys.GroundDistance(b, v.latitude, v.longitude, t.lat, t.lon);
                Color c = candidate ? Blue : away < Ui.Range ? Green : Amber;
                Paint(set[0], new Color(c.r, c.g, c.b, c.a * pulse), Math.Max(3, seen * 0.003));
                set[0].endColor = new Color(c.r, c.g, c.b, 0);
                set[0].SetPosition(0, foot + up * 40); set[0].SetPosition(1, foot + up * Math.Max(3000, seen * 0.35));
                for (int i = 0; i <= RingPoints; i++)
                {
                    double la, lo; ShotMath.Walk(t.lat, t.lon, i * 360.0 / RingPoints, ring / b.Radius, out la, out lo);
                    set[1].SetPosition(i, b.GetWorldSurfacePosition(la, lo, Phys.Terrain(b, la, lo) + 20));
                }
                Paint(set[1], c, Math.Max(5, Math.Min(80, seen * 0.0035)));
                if (!labelOn && !(v.LandedOrSplashed && away < Ui.Range))
                {
                    Camera cam = FlightCam();
                    string what = candidate ? "possible space tower, " + Phys.Km(t.Height) + " to build" : "space tower, " + Phys.Km(t.Built) + " of " + Phys.Km(t.Height);
                    if (cam != null) Place(cam.WorldToScreenPoint(foot + up * 60), 1, "<b>" + t.name + "</b>\n" + what + "\n" + Beacons.Far(v, foot) + (away < Ui.Range && !candidate ? "\n" + Beacons.InRange(v) : ""), c);
                }
            }
        }

        static Vector3 Scaled(Vector3d p)
        {
            object o = Late.CallStatic(typeof(ScaledSpace), "LocalToScaledSpace", p);
            return o is Vector3d ? (Vector3)(Vector3d)o : (Vector3)o;
        }

        /// <summary>The allowed window drawn round the slot: inner and outer arcs at the altitude limits, joined at the longitude limits.</summary>
        void MapBox(ElevatorBase e, SlotCheck c, Color col)
        {
            CelestialBody b = e.Body;
            if (box == null) { box = Make("MegaSlotBox", ScaledLayer, BoxPoints * 2 + 3); stalk = Make("MegaSlotStalk", ScaledLayer, 2); }
            // c is null when not flying a counterweight
            double sync = Phys.Sync(b), tol = c != null ? c.altTol : sync * Cfg.SlotAlt, lo = sync - tol, hi = sync + tol, span = Math.Max(Cfg.SlotLon, 0.2);
            Vector3d centre = Phys.Centre(b);
            float unit = Vector3.Distance(Scaled(centre + new Vector3d(1000000, 0, 0)), Scaled(centre)) / 1000000f;
            Camera cam = MapCam();
            float width = cam == null ? 1 : Math.Max(30000 * unit, Vector3.Distance(cam.transform.position, Scaled(centre)) * 0.002f);
            Func<double, double, Vector3> at = (r, dl) => Scaled(b.GetWorldSurfacePosition(e.lat, e.lon + dl, r - b.Radius));
            int k = 0;
            for (int i = 0; i <= BoxPoints; i++) box.SetPosition(k++, at(hi, -span + 2 * span * i / BoxPoints));
            for (int i = BoxPoints; i >= 0; i--) box.SetPosition(k++, at(lo, -span + 2 * span * i / BoxPoints));
            box.SetPosition(k++, at(hi, -span));
            Paint(box, col, width);
            stalk.SetPosition(0, at(b.Radius + e.Floor, 0)); stalk.SetPosition(1, at(lo, 0));
            Paint(stalk, new Color(col.r, col.g, col.b, 0.35f), width * 0.5);
            if (cam != null)
            {
                Vector3 p = cam.WorldToScreenPoint(at(sync, 0));
                Place(p, 1, Text(e, c), col);
            }
        }

        static Camera MapCam()
        {
            try { return Late.GetStatic(typeof(PlanetariumCamera), "Camera") as Camera; } catch (MissingMemberException) { return null; }
        }

        /// <summary>A ring round the slot itself, sized so it can be seen from a few hundred kilometres.</summary>
        void WorldRing(Vessel v, ElevatorBase e, SlotCheck c, Color col)
        {
            CelestialBody b = e.Body;
            if (ring == null) ring = Make("MegaSlotRing", 0, RingPoints + 1);
            double sync = Phys.Sync(b);
            Vector3d p = b.GetWorldSurfacePosition(e.lat, e.lon, sync - b.Radius), up = Phys.Norm(Phys.Sub(p, Phys.Centre(b)));
            Vector3d north = Phys.North(b), east = Phys.Norm(Phys.Cross(up, north));
            double away = Phys.Sub(Phys.Pos(v), p).magnitude, size = Math.Max(500, Math.Min(20000, away * 0.04));
            for (int i = 0; i <= RingPoints; i++)
            {
                double a = 2 * Math.PI * i / RingPoints;
                ring.SetPosition(i, p + east * (size * Math.Cos(a)) + north * (size * Math.Sin(a)));
            }
            Paint(ring, col, Math.Max(20, away * 0.002));
            Camera cam = FlightCam();
            if (cam != null) Place(cam.WorldToScreenPoint(p), 1, Text(e, c) + "\n" + (away < 10000 ? (away / 1000).ToString("F1") + " km" : Phys.Km(away)) + " away", col);
        }

        static Camera FlightCam()
        {
            Camera cam = null;
            try { if (FlightCamera.fetch != null) cam = Late.Get(FlightCamera.fetch, "mainCamera") as Camera; } catch (MissingMemberException) { }
            return cam ?? Camera.main;
        }

        static string Text(ElevatorBase e, SlotCheck c)
        {
            if (c == null) return "<b>Counterweight slot: " + e.name + "</b>\n" + Phys.Km(Phys.Sync(e.Body) - e.Body.Radius) + " up, over the base. Park a counterweight here.";
            string side = Math.Abs(c.dLon) < 0.05 ? "overhead" : Math.Abs(c.dLon).ToString("F1") + "° " + (c.dLon > 0 ? "east" : "west");
            return "<b>Counterweight slot: " + e.name + "</b>\n" + (c.Ok ? "In the slot. Lower the cable." : "You are " + side + ", drifting " + Math.Abs(c.drift).ToString("F2") + "°/h " + (c.drift >= 0 ? "east" : "west"));
        }

        void Place(Vector3 screen, int unused, string text, Color c)
        {
            float x, y;
            Beacons.Place(screen.x, screen.y, screen.z, Screen.width, Screen.height, out x, out y);
            labelAt = new Vector3(x, y, 0); label = text; labelColour = c; labelOn = true;
        }

        /// <summary>A beam of light and the landing circle at each base on this world within reach.</summary>
        void Beams(Vessel v, bool hide)
        {
            MegaScenario m = MegaScenario.Instance; CelestialBody b = v.mainBody;
            List<ElevatorBase> want = hide || !Beacons.On ? new List<ElevatorBase>() : m.bases.FindAll(e => e.Body == b && Phys.GroundDistance(b, v.latitude, v.longitude, e.lat, e.lon) < See);
            foreach (ElevatorBase e in new List<ElevatorBase>(beams.Keys)) if (!want.Contains(e)) { foreach (LineRenderer l in beams[e]) Kill(l); beams.Remove(e); }
            float pulse = 0.6f + 0.4f * (float)Math.Sin(Time.realtimeSinceStartup * 3);
            foreach (ElevatorBase e in want)
            {
                LineRenderer[] set;
                if (!beams.TryGetValue(e, out set)) beams[e] = set = new[] { Make("MegaBaseBeam", 0, 2), Make("MegaBaseCircle", 0, RingPoints + 1) };
                Vector3d foot = b.GetWorldSurfacePosition(e.lat, e.lon, e.Floor), up = Phys.Norm(Phys.Sub(foot, Phys.Centre(b)));
                double seen = Phys.Sub(Phys.Pos(v), foot).magnitude, away = Phys.GroundDistance(b, v.latitude, v.longitude, e.lat, e.lon);
                Color c = e.Open ? Blue : away < Ui.Range ? Green : Amber;
                Paint(set[0], new Color(c.r, c.g, c.b, c.a * pulse), Math.Max(3, seen * 0.003));
                set[0].endColor = new Color(c.r, c.g, c.b, 0);
                set[0].SetPosition(0, foot + up * 40); set[0].SetPosition(1, foot + up * Math.Max(3000, seen * 0.35));
                for (int i = 0; i <= RingPoints; i++)
                {
                    double la, lo; ShotMath.Walk(e.lat, e.lon, i * 360.0 / RingPoints, Ui.Range / b.Radius, out la, out lo);
                    set[1].SetPosition(i, b.GetWorldSurfacePosition(la, lo, Phys.Terrain(b, la, lo) + 20));
                }
                Paint(set[1], c, Math.Max(5, Math.Min(80, seen * 0.0035)));
                if (!labelOn && !(v.LandedOrSplashed && away < Ui.Range))
                {
                    Camera cam = FlightCam();
                    if (cam != null) Place(cam.WorldToScreenPoint(foot + up * 60), 1, "<b>" + e.name + "</b>\n" + Beacons.Far(v, foot) + (away < Ui.Range ? "\n" + Beacons.InRange(v) : ""), c);
                }
            }
        }

        void Update() { if (HighLogic.LoadedSceneIsFlight && Input.GetKeyDown(KeyCode.F2)) hidden = !hidden; }

        void OnGUI()
        {
            if (!labelOn || hidden || errors > 3 || Event.current.type != EventType.Repaint) return;
            try
            {
                GUI.skin = HighLogic.Skin;
                string hex = "#" + ((int)(labelColour.r * 255)).ToString("x2") + ((int)(labelColour.g * 255)).ToString("x2") + ((int)(labelColour.b * 255)).ToString("x2");
                GUI.Label(new Rect(labelAt.x - 5, labelAt.y - 11, 20, 24), "<color=" + hex + "><b>+</b></color>");
                GUI.Label(new Rect(labelAt.x + 14, labelAt.y - 11, 260, 80), "<color=" + hex + ">" + label + "</color>");
            }
            catch (Exception e) { errors++; Debug.LogException(e); }
        }
    }
}
