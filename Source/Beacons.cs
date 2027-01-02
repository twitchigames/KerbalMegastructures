using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// Makes stations and survey lines findable from the cockpit: a beam of light over the site, the landing circle
    /// drawn on the ground, and a label on screen with the distance, which sticks to the edge when the site is out of view.
    /// </summary>
    public class Beacons : MonoBehaviour
    {
        public static bool On = true;
        const double See = 200000;
        const int RingPoints = 120, LinePoints = 48;

        /// <summary>A line draped over the ground. Heights are looked up once, as the ground does not move.</summary>
        class Drape { public LineRenderer line; public double[] lat, lon, height; }
        class Set { public LineRenderer beam; public Drape circle, track; }

        readonly Dictionary<RailSite, Set> sets = new Dictionary<RailSite, Set>();
        Material mat; int errors;
        RailSite label; bool hidden;

        static readonly Color Amber = new Color(1f, 0.72f, 0.25f, 0.75f), Green = new Color(0.4f, 1f, 0.5f, 0.75f), Blue = new Color(0.4f, 0.8f, 1f, 0.7f);

        LineRenderer Make(int points)
        {
            if (mat == null) mat = new Material(Visuals.LineShader());
            LineRenderer l = new GameObject("MegaBeacon").AddComponent<LineRenderer>();
            l.material = mat; l.useWorldSpace = true; l.positionCount = points;
            return l;
        }

        Drape Lay(CelestialBody b, int points, Func<int, double[]> at)
        {
            Drape d = new Drape { line = Make(points), lat = new double[points], lon = new double[points], height = new double[points] };
            for (int i = 0; i < points; i++)
            {
                double[] p = at(i);
                d.lat[i] = p[0]; d.lon[i] = p[1]; d.height[i] = Phys.Terrain(b, p[0], p[1]) + 20;
            }
            return d;
        }

        static double[] Along(RailSite s, double bearing, double distance)
        {
            double la, lo; ShotMath.Walk(s.lat, s.lon, bearing, distance / s.Body.Radius, out la, out lo);
            return new[] { la, lo };
        }

        static void Paint(LineRenderer l, Color c, double width) { l.startColor = c; l.endColor = c; l.widthMultiplier = (float)width; }

        static void Draw(CelestialBody b, Drape d, Color c, double width)
        {
            Paint(d.line, c, width);
            for (int i = 0; i < d.lat.Length; i++) d.line.SetPosition(i, b.GetWorldSurfacePosition(d.lat[i], d.lon[i], d.height[i]));
        }

        static void Kill(LineRenderer l) { if (l != null) Destroy(l.gameObject); }
        void Drop(RailSite s)
        {
            Set x = sets[s]; sets.Remove(s);
            Kill(x.beam); if (x.circle != null) Kill(x.circle.line); if (x.track != null) Kill(x.track.line);
        }
        void Clear() { foreach (RailSite s in new List<RailSite>(sets.Keys)) Drop(s); label = null; }
        void OnDestroy() { Clear(); }

        static bool InMap { get { return (bool)Late.GetStatic(typeof(MapView), "MapIsEnabled"); } }

        /// <summary>What is worth marking right now: every station here, and unfinished survey lines while surveying.</summary>
        static List<RailSite> Wanted(Vessel v)
        {
            MegaScenario m = MegaScenario.Instance;
            List<RailSite> w = m.sites.FindAll(s => s.Body == v.mainBody);
            if (m.Working(MegaScenario.SurveyStage(v.mainBody)) && m.SurveyOpen) w.AddRange(m.candidates.FindAll(c => c.Body == v.mainBody && !c.scanned));
            return w.FindAll(s => Away(v, s) < See);
        }

        static double Away(Vessel v, RailSite s) { return Phys.GroundDistance(s.Body, v.latitude, v.longitude, s.lat, s.lon); }

        void LateUpdate()
        {
            if (errors > 3) return;
            try { Tick(); }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (++errors > 3) { Clear(); Debug.LogError("[Megastructures] Beacons switched off after repeated errors."); }
            }
        }

        void Tick()
        {
            Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (!On || v == null || MegaScenario.Instance == null || RailRide.Current != null || InMap) { if (sets.Count > 0 || label != null) Clear(); return; }
            CelestialBody b = v.mainBody;
            List<RailSite> want = Wanted(v);
            foreach (RailSite s in new List<RailSite>(sets.Keys)) if (!want.Contains(s)) Drop(s);
            label = null;
            double best = double.MaxValue;
            float pulse = 0.6f + 0.4f * (float)Math.Sin(Time.realtimeSinceStartup * 3);
            foreach (RailSite s in want)
            {
                double away = Away(v, s);
                if (away < best) { best = away; label = s; }
                bool station = MegaScenario.Instance.sites.Contains(s);
                Set x;
                if (!sets.TryGetValue(s, out x))
                {
                    sets[s] = x = new Set { beam = Make(2) };
                    double len = (s.rail.Length - 1) * s.step;
                    if (station) x.circle = Lay(b, RingPoints + 1, i => Along(s, i * 360.0 / RingPoints, Ui.Range));
                    else x.track = Lay(b, LinePoints + 1, i => Along(s, s.heading, len * i / LinePoints));
                }
                Vector3d foot = b.GetWorldSurfacePosition(s.lat, s.lon, s.rail[0]), up = Phys.Norm(Phys.Sub(foot, Phys.Centre(b)));
                double seen = Phys.Sub(Phys.Pos(v), foot).magnitude;
                Color c = !station ? Blue : away < Ui.Range ? Green : Amber;
                // Starts above the buildings, and gets wider with distance so it is never thinner than a hair.
                Color glow = new Color(c.r, c.g, c.b, c.a * pulse);
                Paint(x.beam, glow, Math.Max(3, seen * 0.003));
                x.beam.endColor = new Color(c.r, c.g, c.b, 0);
                x.beam.SetPosition(0, foot + up * 40); x.beam.SetPosition(1, foot + up * Math.Max(3000, seen * 0.35));
                double width = Math.Max(5, Math.Min(80, seen * 0.0035));
                if (x.circle != null) Draw(b, x.circle, c, width);
                if (x.track != null) Draw(b, x.track, c, width);
            }
        }

        void Update() { if (HighLogic.LoadedSceneIsFlight && Input.GetKeyDown(KeyCode.F2)) hidden = !hidden; }     // F2 hides KSP's own interface too

        void OnGUI()
        {
            if (label == null || hidden || errors > 3 || Event.current.type != EventType.Repaint) return;
            try { Label(); }
            catch (Exception e) { errors++; Debug.LogException(e); }
        }

        void Label()
        {
            Vessel v = FlightGlobals.ActiveVessel;
            Camera cam = null;
            try { if (FlightCamera.fetch != null) cam = Late.Get(FlightCamera.fetch, "mainCamera") as Camera; } catch (MissingMemberException) { }
            if (cam == null) cam = Camera.main;
            if (v == null || cam == null || label.Body == null) return;
            double away = Away(v, label);
            bool station = MegaScenario.Instance.sites.Contains(label), near = away < Ui.Range;
            if (station && near && v.LandedOrSplashed) return;       // you have arrived
            CelestialBody b = label.Body;
            Vector3 p = cam.WorldToScreenPoint(b.GetWorldSurfacePosition(label.lat, label.lon, label.rail[0] + 60));
            float x, y;
            Place(p.x, p.y, p.z, Screen.width, Screen.height, out x, out y);
            string far = Far(v, b.GetWorldSurfacePosition(label.lat, label.lon, label.rail[0]));
            string text = "<b>" + label.name + "</b>\n" + far + ", bearing " + Bearing(v, label).ToString("000") + "°"
                + (station ? near ? "\n" + InRange(v) : "\n" + ((away - Ui.Range) / 1000).ToString("F1") + " km to the circle" : "\nSurvey line starts here");
            GUI.skin = HighLogic.Skin;
            string colour = !station ? "#66ccff" : near ? "#66ff80" : "#ffb840";
            GUI.Label(new Rect(x - 5, y - 11, 20, 24), "<color=" + colour + "><b>+</b></color>");
            GUI.Label(new Rect(x + 14, y - 11, 240, 70), "<color=" + colour + ">" + text + "</color>");
        }

        /// <summary>Straight-line distance from the ship to a place, so a ship high overhead does not read 0 km.</summary>
        public static string Far(Vessel v, Vector3d place)
        {
            double d = Phys.Sub(Phys.Pos(v), place).magnitude;
            return d < 10000 ? (d / 1000).ToString("F1") + " km" : Phys.Km(d);
        }

        /// <summary>Over the landing circle: "land here" only when the ship is low enough for that to make sense.</summary>
        public static string InRange(Vessel v)
        {
            double high = v.altitude - Phys.Terrain(v.mainBody, v.latitude, v.longitude);
            return high < 20000 ? "In range: land here" : "In range";
        }

        /// <summary>Screen point to window point, pinned inside the edges, and to the correct side when the site is behind the camera.</summary>
        public static void Place(double sx, double sy, double sz, double w, double h, out float x, out float y)
        {
            double px = sx, py = h - sy;
            if (sz < 0) { px = w - px; py = h - 90; if (px > w / 2) px = w; else px = 0; }
            x = (float)Math.Max(30, Math.Min(w - 230, px)); y = (float)Math.Max(60, Math.Min(h - 90, py));
        }

        /// <summary>Compass direction from the ship to a site, 0 to 360.</summary>
        public static double Bearing(Vessel v, RailSite s)
        {
            CelestialBody b = s.Body;
            Vector3d d = Phys.Sub(b.GetWorldSurfacePosition(s.lat, s.lon, 0), b.GetWorldSurfacePosition(v.latitude, v.longitude, 0));
            double a = Math.Atan2(Vector3d.Dot(d, Phys.Aim(b, v.latitude, v.longitude, 90, 0)), Vector3d.Dot(d, Phys.Aim(b, v.latitude, v.longitude, 0, 0))) * 180 / Math.PI;
            return Math.Round((a + 360) % 360) % 360;
        }
    }
}
