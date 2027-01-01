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

        /// <summary>Where the flight camera is, in the world.</summary>
        static Vector3d Eye()
        {
            Camera cam = null;
            try { if (FlightCamera.fetch != null) cam = Late.Get(FlightCamera.fetch, "mainCamera") as Camera; } catch (Exception) { }
            if (cam == null) cam = Camera.main;
            return cam == null ? new Vector3d(0, 0, 0) : (Vector3d)cam.transform.position;
        }

        /// <summary>The eye for lines in scaled space: the map camera, or the flight camera moved into scaled space.</summary>
        static Vector3d ScaledEye(bool map) { return map ? (Vector3d)MapView.MapCamera.transform.position : (Vector3d)Scaled(Eye()); }

        /// <summary>Angular width, radians, that far lines are kept to: about two pixels.</summary>
        public const double Px = 0.0015, MapPx = 0.0025;

        /// <summary>
        /// Points along a straight line from a to b, close together near the eye and spreading out away from it, so
        /// widths set per point follow the distance. A line with one width along its whole length looks like a long
        /// thin triangle when the eye is near one end: wide where it is close, a point far off.
        /// </summary>
        public static List<Vector3d> Along(Vector3d a, Vector3d b, Vector3d eye)
        {
            Vector3d d = Phys.Sub(b, a); double len = d.magnitude;
            List<double> at = new List<double> { 0, len };
            if (len > 0)
            {
                Vector3d u = d * (1 / len);
                double s0 = Math.Max(0, Math.Min(len, Vector3d.Dot(Phys.Sub(eye, a), u)));
                double gap = Math.Max(len / 4000, Phys.Sub(eye, a + u * s0).magnitude * 0.5);
                at.Add(s0);
                for (double q = gap; q < len && at.Count < 60; q *= 1.6) { if (s0 + q < len) at.Add(s0 + q); if (s0 - q > 0) at.Add(s0 - q); }
                at.Sort();
            }
            List<Vector3d> pts = new List<Vector3d>();
            for (int i = 0; i < at.Count; i++) if (i == 0 || at[i] > at[i - 1]) pts.Add(len > 0 ? a + d * (at[i] / len) : a);
            if (pts.Count < 2) pts.Add(b);
            return pts;
        }

        /// <summary>
        /// Sets a line's points with a width at each: its real width where that is wider than the eye's few pixels, and
        /// otherwise as wide as a few pixels at that distance. So it reads as a thin even line however it is seen.
        /// </summary>
        public static void Even(LineRenderer l, List<Vector3d> pts, Vector3d eye, double real, double px)
        {
            int n = pts.Count;
            l.positionCount = n;
            double total = 0; double[] run = new double[n], w = new double[n]; double top = 0;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) total += Phys.Sub(pts[i], pts[i - 1]).magnitude;
                run[i] = total;
                l.SetPosition(i, (Vector3)pts[i]);
                w[i] = Math.Max(real, Phys.Sub(pts[i], eye).magnitude * px); top = Math.Max(top, w[i]);
            }
            if (top <= 0) top = 1;
            Keyframe[] keys = new Keyframe[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)(total > 0 ? run[i] / total : i), v = (float)(w[i] / top);
                keys[i] = new Keyframe(t, v);
            }
            for (int i = 0; i < n; i++)      // straight between points, no overshoot
            {
                float slopeIn = i > 0 && keys[i].time > keys[i - 1].time ? (keys[i].value - keys[i - 1].value) / (keys[i].time - keys[i - 1].time) : 0;
                float slopeOut = i < n - 1 && keys[i + 1].time > keys[i].time ? (keys[i + 1].value - keys[i].value) / (keys[i + 1].time - keys[i].time) : 0;
                Keyframe k = keys[i]; k.inTangent = i > 0 ? slopeIn : slopeOut; k.outTangent = i < n - 1 ? slopeOut : slopeIn; keys[i] = k;
            }
            l.widthCurve = new AnimationCurve(keys);
            l.widthMultiplier = (float)top;
        }

        void OnDestroy()
        {
            foreach (LineRenderer l in far.Values) Kill(l);
            foreach (LineRenderer l in near.Values) Kill(l);
            foreach (LineRenderer l in track) Kill(l);
            foreach (LineRenderer l in cables.Values) Kill(l);
            foreach (LineRenderer l in hookFar.Values) Kill(l);
            foreach (LineRenderer l in hookNear.Values) Kill(l);
            HookModels.Forget();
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
            foreach (Skyhook h in new List<Skyhook>(hookFar.Keys)) if (!m.hooks.Contains(h)) { Kill(hookFar[h]); hookFar.Remove(h); if (hookNear.ContainsKey(h)) { Kill(hookNear[h]); hookNear.Remove(h); } HookModels.Forget(h); }
            foreach (Skyhook h in m.hooks)
                if (h.Body != null && h.PartsDone) Hook(h, map, flight);
                else if (h.Body != null && flight) HookModels.Draw(h, !map, Eye());       // the hub going up, before it has a cable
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
            // Anywhere near the cable, all of it is drawn in the flight scene, from the claw to the hub, so both ends
            // meet the models exactly. Drawn far off, in scaled space, its ends wandered from the hub station and the
            // claw by hundreds of metres at orbital speed. Scaled space only draws it from further away, and on the map.
            Vector3d up = Phys.Norm(Phys.Sub(hub, tip));
            // The cable leaves the reel at its fairlead, on the rim, which the reel keeps turned towards the tip.
            hub = HookModels.Fairlead(h, Planetarium.GetUniversalTime());
            if (h.Spinning && flight && !map) tip = HookModels.DrawnTip(h, Planetarium.GetUniversalTime()) + up * HookModels.Lift(h);      // the cable ends at the claw, just above the ship it holds or waits for
            Vector3d eye0 = Eye();
            bool near = flight && !map && (h.Spinning || h.SpinningUp) && DistanceToSegment(eye0, tip, hub) < NearCable;
            Vector3d farEnd = tip;
            HookModels.Draw(h, flight && !map, eye0);
            LineRenderer l;
            if (!hookFar.TryGetValue(h, out l) || l == null) hookFar[h] = l = Make("MegaSkyhook", ScaledLayer, 2, CableColour);
            float unit = Unit(b);
            Vector3d hubSun = Phys.Centre(b) + Phys.Norm(Phys.Sub(hub, Phys.Centre(b))) * b.Radius;
            float lit = Lit(SunDot(b, hubSun), b.Radius, h.radius - b.Radius);
            l.startColor = Dim(HubColour, lit); l.endColor = Dim(FarCable, lit);
            Vector3d seye = ScaledEye(map);
            l.gameObject.SetActive(!near);
            Even(l, Along((Vector3d)Scaled(hub), (Vector3d)Scaled(farEnd), seye), seye, CableWidth * unit, map ? MapPx : Px);

            LineRenderer c;
            if (!hookNear.TryGetValue(h, out c) || c == null)
            {
                hookNear[h] = c = Make("MegaSkyhookTip", 0, 2, new Color(1, 1, 1, 1));
                c.material = LatticeMaterial(); c.textureMode = LineTextureMode.Tile;
            }
            c.gameObject.SetActive(near);
            if (!near) return;
            Vector3d eye = Eye();
            float tlit = Lit(SunDot(b, tip), b.Radius, Phys.Sub(tip, Phys.Centre(b)).magnitude - b.Radius);
            c.startColor = Dim(LatticeColour, tlit); c.endColor = Dim(LatticeColour, tlit);
            Even(c, Along(tip, hub, eye), eye, CableWidth, Px);
        }

        public static readonly Color FarCable = new Color(0.7f, 0.7f, 0.72f, 0.5f), LatticeColour = new Color(0.62f, 0.63f, 0.66f, 1f);
        static Material lattice;
        /// <summary>Metres of cable per diamond of the net.</summary>
        public const float LatticeTile = CableWidth * 2.5f;

        /// <summary>
        /// The skyhook's cable is a Hoytether: a flat net of strands, two rails along the edges and diagonal links
        /// between them, so a cut strand leaves the rest holding. Drawn here as a repeating picture, one diamond for
        /// every few metres of cable; far off it blurs to a pale grey band.
        /// </summary>
        /// <summary>How solid the net is at a point of one tile: across the ribbon 0 to 1, along it 0 to 1, for a tile this many pixels across.</summary>
        public static double LatticeAlpha(double across, double along, int w)
        {
            // Soft-edged strands: each fades out over a pixel, so the net is smooth up close, not stepped.
            Func<double, double, double> strand = (dist, half) => Math.Max(0, Math.Min(1, half + 0.5 - dist));
            double rail = Math.Min(across, 1 - across) * w;                                  // pixels from the nearer edge
            double d1 = Math.Abs(across - along) * w, d2 = Math.Abs(across - (1 - along)) * w;   // the two diagonals of the diamond
            return Math.Max(strand(rail, w * 0.07), Math.Max(strand(d1, w * 0.035), strand(d2, w * 0.035)) * 0.85);
        }

        public static Material LatticeMaterial()
        {
            if (lattice != null) return lattice;
            const int W = 128, H = 256;
            Texture2D t = new Texture2D(H, W, TextureFormat.RGBA32, true);       // u runs along the cable, v across it
            for (int x = 0; x < H; x++)
                for (int y = 0; y < W; y++)
                {
                    t.SetPixel(x, y, new Color(1, 1, 1, (float)LatticeAlpha(y / (double)(W - 1), x / (double)H, W)));
                }
            t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear;
            t.Apply();
            lattice = new Material(LineShader());
            lattice.mainTexture = t;
            lattice.mainTextureScale = new Vector2 { x = 1f / LatticeTile, y = 1 };       // one diamond every 7.5 m
            return lattice;
        }

        /// <summary>The skyhook cable's real width, metres, and how much of it, from the tip up, is drawn up close.</summary>
        public const float CableWidth = 1.2f;        // a Hoytether's net is a ribbon a few metres wide
        const double NearCable = 300000;      // within this of the cable, it is all drawn up close

        static double DistanceToSegment(Vector3d p, Vector3d a, Vector3d b)
        {
            Vector3d d = Phys.Sub(b, a); double len2 = Vector3d.Dot(d, d);
            double t = len2 <= 0 ? 0 : Math.Max(0, Math.Min(1, Vector3d.Dot(Phys.Sub(p, a), d) / len2));
            return Phys.Sub(p, a + d * t).magnitude;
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
            {
                Vector3d foot = b.GetWorldSurfacePosition(e.lat, e.lon, 0);
                float lit = Lit(SunDot(b, foot), b.Radius, 36000000);       // a cable that tall is in sunlight nearly all night
                l.startColor = Dim(FarCable, lit); l.endColor = Dim(FarCable, lit);
            }
            Vector3d centreWorld = Phys.Centre(b);
            Vector3 centre = Scaled(centreWorld);
            float unit = Vector3.Distance(Scaled(centreWorld + new Vector3d(1000000, 0, 0)), centre) / 1000000f;
            double low = b.Radius + e.Floor, tip = e.radius - e.Lowered(Planetarium.GetUniversalTime()) * (e.radius - low);
            Vector3d ceye = ScaledEye(map);
            Even(l, Along((Vector3d)Scaled(b.GetWorldSurfacePosition(e.lat, e.lon, tip - b.Radius)), (Vector3d)Scaled(b.GetWorldSurfacePosition(e.lat, e.lon, e.tail - b.Radius)), ceye), ceye, CableWidth * unit, map ? MapPx : Px);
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
