using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// Draws rings and cables. The full-size versions live in "scaled space", the shrunken copy of the solar
    /// system that KSP uses for the map and for anything far away; a local cable covers the bit near the base.
    /// </summary>
    public class Visuals : MonoBehaviour
    {
        const int ScaledLayer = 10, RingPoints = 360, Hoops = 10, HoopPoints = 24;
        readonly Dictionary<Structure, LineRenderer> far = new Dictionary<Structure, LineRenderer>();
        readonly Dictionary<Structure, LineRenderer> near = new Dictionary<Structure, LineRenderer>();
        readonly List<LineRenderer> track = new List<LineRenderer>();
        Material mat;
        int errors;

        static readonly Color CableColour = new Color(0.55f, 0.85f, 1f, 0.9f), RingColour = new Color(1f, 0.8f, 0.4f, 0.9f), TrackColour = new Color(0.4f, 0.8f, 1f, 0.7f);

        /// <summary>How high the sun stands over a point on a world's surface: 1 overhead, 0 on the horizon, negative at night.</summary>
        public static double SunDot(CelestialBody b, Vector3d at)
        {
            CelestialBody star = b;
            while (star != null && !Phys.IsStar(star) && star.referenceBody != null && star.referenceBody != star) star = star.referenceBody;
            if (star == null || star == b) return 1;
            Vector3d up = Phys.Norm(Phys.Sub(at, Phys.Centre(b))), sun = Phys.Norm(Phys.Sub(Phys.Centre(star), at));
            return Vector3d.Dot(up, sun);
        }

        /// <summary>
        /// Brightness for the unlit far-away lines at this height over the ground: full by day, a faint glow at night,
        /// with the top of a tall structure catching the sun before the foot does at dawn and keeping it after dusk.
        /// </summary>
        public static float Lit(double sunDot, double radius, double height)
        {
            double elev = Math.Asin(Math.Max(-1, Math.Min(1, sunDot))), dip = Math.Acos(radius / (radius + Math.Max(0, height)));
            double f = Math.Max(0, Math.Min(1, (elev + dip + 0.02) / 0.12));
            return (float)(0.07 + 0.93 * f * f * (3 - 2 * f));
        }

        /// <summary>A colour dimmed to a brightness, keeping its alpha.</summary>
        public static Color Dim(Color c, float l) { return new Color(c.r * l, c.g * l, c.b * l, c.a); }

        public static Shader LineShader()
        {
            Shader s = null;
            foreach (string n in new[] { "Legacy Shaders/Particles/Alpha Blended", "Particles/Alpha Blended", "KSP/Particles/Alpha Blended", "Sprites/Default", "KSP/Unlit", "KSP/Diffuse" })
                if (s == null) s = Shader.Find(n);
            return s;
        }

        LineRenderer Make(string name, int layer, int points, Color c)
        {
            if (mat == null)
            {
                mat = new Material(LineShader());
            }
            GameObject g = new GameObject(name);
            g.layer = layer;
            LineRenderer l = g.AddComponent<LineRenderer>();
            l.material = mat; l.useWorldSpace = true; l.positionCount = points; l.startColor = c; l.endColor = c;
            return l;
        }

        static void Kill(LineRenderer l) { if (l != null) Destroy(l.gameObject); }

        void OnDestroy()
        {
            foreach (LineRenderer l in far.Values) Kill(l);
            foreach (LineRenderer l in near.Values) Kill(l);
            foreach (LineRenderer l in track) Kill(l);
            foreach (LineRenderer l in cables.Values) Kill(l);
            foreach (LineRenderer l in hookFar.Values) Kill(l);
            foreach (LineRenderer l in hookNear.Values) Kill(l);
        }

        /// <summary>Scaled-space units per metre near this world.</summary>
        public static float Unit(CelestialBody b)
        {
            Vector3d c = Phys.Centre(b);
            return Vector3.Distance(Scaled(c + new Vector3d(1000000, 0, 0)), Scaled(c)) / 1000000f;
        }

        public static Vector3 Scaled(Vector3d p)
        {
            object o = Late.CallStatic(typeof(ScaledSpace), "LocalToScaledSpace", p);
            return o is Vector3d ? (Vector3)(Vector3d)o : (Vector3)o;
        }

        void LateUpdate()
        {
            if (errors > 5) return;
            try { Tick(); }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (++errors > 5) { Debug.LogError("[Megastructures] Drawing switched off after repeated errors; everything else still works."); OnDestroy(); }
            }
        }

        void Tick()
        {
            bool flight = HighLogic.LoadedSceneIsFlight, station = HighLogic.LoadedScene == GameScenes.TRACKSTATION;
            MegaScenario m = MegaScenario.Instance;
            if (m == null || !(flight || station)) return;
            bool map = station || (bool)Late.GetStatic(typeof(MapView), "MapIsEnabled");
            foreach (Structure s in m.structures) if (s.Body != null) Draw(s, map, flight);
            foreach (ElevatorBase e in new List<ElevatorBase>(cables.Keys)) if (!m.bases.Contains(e) || !(e.deployed || e.Deploying)) { Kill(cables[e]); cables.Remove(e); }
            foreach (ElevatorBase e in m.bases) if (e.Body != null && (e.deployed || e.Deploying) && e.radius > 0) Cable(e, map);
            foreach (Skyhook h in new List<Skyhook>(hookFar.Keys)) if (!m.hooks.Contains(h)) { Kill(hookFar[h]); hookFar.Remove(h); if (hookNear.ContainsKey(h)) { Kill(hookNear[h]); hookNear.Remove(h); } }
            foreach (Skyhook h in m.hooks) if (h.Body != null && h.PartsDone) Hook(h, map, flight);
            Track(flight && !map && Ui.ShowTrack && Ui.Driver != null);
        }

        readonly Dictionary<Skyhook, LineRenderer> hookFar = new Dictionary<Skyhook, LineRenderer>(), hookNear = new Dictionary<Skyhook, LineRenderer>();
        static readonly Color HubColour = new Color(1f, 0.85f, 0.5f, 0.95f);

        /// <summary>
        /// A skyhook: the cable from the hub to the tip in scaled space, and up close a real-width line for the bottom
        /// of it, so the tip can be seen coming down to the tower. While it spins up the cable creeps down from the hub.
        /// </summary>
        void Hook(Skyhook h, bool map, bool flight)
        {
            CelestialBody b = h.Body;
            double ut = Planetarium.GetUniversalTime();
            Vector3d hub = h.HubAt(ut), tip;
            if (h.Spinning) tip = h.TipAt(ut);
            else
            {
                double down = h.SpinningUp ? Math.Max(0.01, Math.Min(1, (ut - h.spinStart) / Cfg.HookSpinSeconds)) : 0.01;
                tip = hub + Phys.Norm(Phys.Sub(Phys.Centre(b), hub)) * (h.length * down);
            }
            LineRenderer l;
            if (!hookFar.TryGetValue(h, out l) || l == null) hookFar[h] = l = Make("MegaSkyhook", ScaledLayer, 2, CableColour);
            Vector3d centreWorld = Phys.Centre(b);
            Vector3 centre = Scaled(centreWorld);
            float unit = Unit(b), width = 40f * unit;
            if (map) width = Math.Max(width, Vector3.Distance(MapView.MapCamera.transform.position, centre) * 0.0025f);
            l.widthMultiplier = width;
            l.startColor = HubColour; l.endColor = CableColour;
            l.SetPosition(0, Scaled(hub)); l.SetPosition(1, Scaled(tip));

            bool near = flight && !map && h.Spinning;
            LineRenderer c;
            if (!hookNear.TryGetValue(h, out c) || c == null) hookNear[h] = c = Make("MegaSkyhookTip", 0, 2, CableColour);
            c.gameObject.SetActive(near);
            if (!near) return;
            Vector3d up = Phys.Norm(Phys.Sub(hub, tip));
            c.widthMultiplier = 3f;
            c.SetPosition(0, tip); c.SetPosition(1, tip + up * Math.Min(h.length, 80000));
        }

        void Draw(Structure s, bool map, bool flight)
        {
            CelestialBody b = s.Body;
            LineRenderer l;
            if (!far.TryGetValue(s, out l) || l == null)
                far[s] = l = Make("Mega" + s.kind, ScaledLayer, s.kind == Structure.Ring ? RingPoints + 1 : 2, s.kind == Structure.Ring ? RingColour : CableColour);

            Vector3d centreWorld = Phys.Centre(b);
            Vector3 centre = Scaled(centreWorld);
            float unit = Vector3.Distance(Scaled(centreWorld + new Vector3d(1000000, 0, 0)), centre) / 1000000f;   // scaled units per metre

            // Real width up close, and never thinner than a hair on the map.
            float width = (s.kind == Structure.Ring ? 200f : 60f) * unit;
            if (map) width = Math.Max(width, Vector3.Distance(MapView.MapCamera.transform.position, centre) * 0.0025f);
            l.widthMultiplier = width;

            if (s.kind == Structure.Ring)
            {
                Vector3d n = Phys.North(b), x = Phys.Norm(Phys.Sub(b.GetWorldSurfacePosition(0, 0, 0), centreWorld)), y = Phys.Cross(n, x);
                double r = s.radius * unit, arc = 2 * Math.PI * Math.Min(1.0, s.segments.Count / (double)Structure.SegmentsNeeded);
                for (int i = 0; i <= RingPoints; i++)
                {
                    double a = arc * i / RingPoints;
                    l.SetPosition(i, centre + (Vector3)(x * (r * Math.Cos(a)) + y * (r * Math.Sin(a))));
                }
            }
        }

        readonly Dictionary<ElevatorBase, LineRenderer> cables = new Dictionary<ElevatorBase, LineRenderer>();

        /// <summary>The whole cable in scaled space, from wherever its lower end has got to, up to the top.</summary>
        void Cable(ElevatorBase e, bool map)
        {
            CelestialBody b = e.Body;
            LineRenderer l;
            if (!cables.TryGetValue(e, out l) || l == null) cables[e] = l = Make("MegaCable", ScaledLayer, 2, CableColour);
            Vector3d centreWorld = Phys.Centre(b);
            Vector3 centre = Scaled(centreWorld);
            float unit = Vector3.Distance(Scaled(centreWorld + new Vector3d(1000000, 0, 0)), centre) / 1000000f;
            float width = 40f * unit;
            if (map) width = Math.Max(width, Vector3.Distance(MapView.MapCamera.transform.position, centre) * 0.0025f);
            l.widthMultiplier = width;
            double low = b.Radius + e.Floor, tip = e.radius - e.Lowered(Planetarium.GetUniversalTime()) * (e.radius - low);
            l.SetPosition(0, Scaled(b.GetWorldSurfacePosition(e.lat, e.lon, tip - b.Radius)));
            l.SetPosition(1, Scaled(b.GetWorldSurfacePosition(e.lat, e.lon, e.tail - b.Radius)));
        }

        void Track(bool show)
        {
            if (show && track.Count == 0)
            {
                track.Add(Make("MegaTrack", 0, 2, TrackColour));
                for (int i = 0; i < Hoops; i++) track.Add(Make("MegaHoop", 0, HoopPoints + 1, TrackColour));
            }
            foreach (LineRenderer l in track) l.gameObject.SetActive(show);
            if (!show) return;

            Vessel v = FlightGlobals.ActiveVessel;
            Vector3d dir = Phys.Aim(v.mainBody, v.latitude, v.longitude, Ui.Heading, Ui.Elevation), from = Phys.Pos(v);
            double len = MegaMath.TrackLength(Ui.Speed, Ui.Accel * 9.81);
            track[0].widthMultiplier = 0.4f;
            track[0].SetPosition(0, from); track[0].SetPosition(1, from + dir * len);
            Vector3d side = Phys.Norm(Phys.Cross(dir, Phys.North(v.mainBody) + dir * 0.013)), other = Phys.Cross(dir, side);
            for (int i = 0; i < Hoops; i++)
            {
                LineRenderer l = track[i + 1];
                l.widthMultiplier = 0.5f;
                Vector3d at = from + dir * (len * (i + 1) / Hoops);
                for (int k = 0; k <= HoopPoints; k++)
                {
                    double a = 2 * Math.PI * k / HoopPoints;
                    l.SetPosition(k, at + side * (6 * Math.Cos(a)) + other * (6 * Math.Sin(a)));
                }
            }
        }
    }
}
