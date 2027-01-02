using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// Draws a launch loop: the sheath along its whole line (the ramps and the level track), the rotor showing through it
    /// as a violet streak once it spins, stay cables down to the ground along the top, and the two end stations.
    /// The line is cut into pieces of ChunkKm. Each piece is a mesh built once in its own frame on the ground, and only
    /// built again when the track has risen a little further; every frame the piece is only put back where its bit of
    /// ground is, as the other structures are.
    /// </summary>
    public class LoopDrawer : MonoBehaviour
    {
        public LaunchLoop Site;
        public const double ShowWithin = 250000, ChunkKm = 10, Step = 250, StayEvery = 5000, StaySpread = 1500;
        const float SheathW = 9, RotorW = 3.5f, StayW = 1.4f;
        static readonly Color SheathColour = new Color(0.78f, 0.79f, 0.8f, 1), RotorColour = new Color(0.78f, 0.5f, 1f, 0.95f), StayColour = new Color(0.55f, 0.56f, 0.58f, 0.85f);

        class Chunk { public GameObject go; public Mesh mesh; public double from, to, midAlong; public double la, lo; }
        readonly List<Chunk> chunks = new List<Chunk>();
        GameObject westRoot, eastRoot;
        readonly Dictionary<string, GameObject> pieces = new Dictionary<string, GameObject>();
        double builtRise = -1; bool builtSpin; LaunchLoop built; double[] ground; int errors;
        static Material mat;

        void OnDestroy() { Clear(); }

        void Clear()
        {
            foreach (Chunk c in chunks) if (c.go != null) Destroy(c.go);
            chunks.Clear();
            if (westRoot != null) Destroy(westRoot);
            if (eastRoot != null) Destroy(eastRoot);
            westRoot = eastRoot = null; pieces.Clear(); builtRise = -1; built = null; ground = null;
        }

        void LateUpdate()
        {
            if (errors > 3) return;
            try { Tick(); }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (++errors > 3) { Clear(); Debug.LogError("[Megastructures] Launch loop drawing switched off after repeated errors."); }
            }
        }

        static Material Mat()
        {
            if (mat == null) mat = new Material(Visuals.LineShader());
            return mat;
        }

        /// <summary>The ground frame at a point of the line: origin at sea level, east along the line, up, north.</summary>
        void Frame(double la, double lo, out Vector3d o, out Vector3d east, out Vector3d up, out Vector3d north)
        {
            CelestialBody b = Site.Body;
            o = b.GetWorldSurfacePosition(la, lo, 0);
            up = Phys.Norm(Phys.Sub(o, Phys.Centre(b)));
            north = Phys.Aim(b, la, lo, 0, 0); north = Phys.Norm(Phys.Sub(north, up * Vector3d.Dot(north, up)));
            east = Phys.Cross(up, north);
        }

        void Tick()
        {
            LaunchLoop s = Site;
            if (MegaScenario.Instance == null || !MegaScenario.Instance.loops.Contains(s)) { Clear(); Destroy(this); return; }
            Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (v == null || s.Body == null || v.mainBody != s.Body) { if (chunks.Count > 0 || westRoot != null) Clear(); return; }
            if (built != s) { Clear(); built = s; }
            Vector3d me = Phys.Pos(v);
            Stations(s, me);
            if (!s.PartsDone) { foreach (Chunk c in chunks) if (c.go != null) c.go.SetActive(false); return; }
            double rise = s.Risen(Planetarium.GetUniversalTime());
            if (chunks.Count == 0 || Math.Abs(rise - builtRise) > 0.004 || (rise >= 1) != (builtRise >= 1) || s.Spinning != builtSpin) Build(s, rise);
            bool map = (bool)Late.GetStatic(typeof(MapView), "MapIsEnabled");
            foreach (Chunk c in chunks)
            {
                Vector3d o, e, u, n; Frame(c.la, c.lo, out o, out e, out u, out n);
                bool show = !map && Phys.Sub(me, o + u * (s.Height * rise * 0.5)).magnitude < ShowWithin;
                c.go.SetActive(show);
                if (!show) continue;
                c.go.transform.position = o;
                c.go.transform.rotation = Quaternion.LookRotation((Vector3)n, (Vector3)u);
            }
        }

        /// <summary>Builds every piece's mesh for the track risen this far.</summary>
        void Build(LaunchLoop s, double rise)
        {
            builtRise = rise; builtSpin = s.Spinning;
            double span = s.Span;
            int samples = (int)Math.Ceiling(span / Step) + 1;
            if (ground == null || ground.Length != samples) { ground = new double[samples]; for (int i = 0; i < samples; i++) ground[i] = Loops.Ground(s, Math.Min(span, i * Step)); }
            double gw = ground[0], ge = ground[samples - 1];
            int count = (int)Math.Ceiling(span / (ChunkKm * 1000));
            while (chunks.Count < count)
            {
                Chunk c = new Chunk(); c.go = new GameObject("MegaLoopTrack"); c.go.layer = 15;
                c.mesh = new Mesh(); c.go.AddComponent<MeshFilter>().sharedMesh = c.mesh; c.go.AddComponent<MeshRenderer>().material = Mat();
                chunks.Add(c);
            }
            for (int k = 0; k < count; k++)
            {
                Chunk c = chunks[k];
                c.from = k * ChunkKm * 1000; c.to = Math.Min(span, (k + 1) * ChunkKm * 1000); c.midAlong = (c.from + c.to) / 2;
                s.At(c.from, out c.la, out c.lo);
                Vector3d o, e, u, n; Frame(c.la, c.lo, out o, out e, out u, out n);
                Quaternion inv = Quaternion.Inverse(Quaternion.LookRotation((Vector3)n, (Vector3)u));
                Func<double, double, double, Vector3d> local = (along, hh, side) =>
                {
                    double la, lo; s.At(along, out la, out lo);
                    Vector3d p0, e0, u0, n0; Frame(la, lo, out p0, out e0, out u0, out n0);
                    Vector3d w = p0 + u0 * hh + n0 * side;
                    return (Vector3d)(inv * (Vector3)Phys.Sub(w, o));
                };
                Func<double, double> hAt = along =>
                {
                    int i = (int)Math.Round(along / Step); i = Math.Max(0, Math.Min(samples - 1, i));
                    double g = ground[i];
                    return g + rise * (s.Profile(along, gw, ge) - g) + 2;
                };
                List<Vector3> verts = new List<Vector3>(); List<Color> cols = new List<Color>(); List<int> tris = new List<int>();
                // The sheath: a cross of two strips, so it shows from the side and from above alike.
                List<double> at = new List<double>();
                for (double a = c.from; a < c.to; a += Step) at.Add(a);
                at.Add(c.to);
                Strip(verts, cols, tris, at, a => local(a, hAt(a), 0), a => Phys.Sub(local(a, hAt(a), SheathW / 2), local(a, hAt(a), 0)), a => Phys.Sub(local(a, hAt(a) + SheathW / 2, 0), local(a, hAt(a), 0)), SheathColour);
                // The rotor, showing through the sheath's slots once it spins.
                if (s.Spinning)
                    Strip(verts, cols, tris, at, a => local(a, hAt(a) + SheathW * 0.55, 0), a => Phys.Sub(local(a, hAt(a), RotorW / 2), local(a, hAt(a), 0)), a => Phys.Sub(local(a, hAt(a) + RotorW / 2, 0), local(a, hAt(a), 0)), RotorColour);
                // Stay cables, in pairs spreading out to the ground on either side, once the track is off the ground.
                if (rise > 0.05)
                    for (double a = Math.Ceiling(c.from / StayEvery) * StayEvery; a < c.to; a += StayEvery)
                    {
                        double h = hAt(a);
                        int i = Math.Max(0, Math.Min(samples - 1, (int)Math.Round(a / Step)));
                        if (h - ground[i] < 500) continue;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            double aa = a, sd = side;
                            Vector3d top = local(aa, h, 0), foot = local(aa, ground[i], sd * StaySpread * rise);
                            Line(verts, cols, tris, top, foot, StayW, StayColour);
                        }
                    }
                c.mesh.Clear();
                c.mesh.vertices = verts.ToArray(); c.mesh.colors = cols.ToArray(); c.mesh.triangles = tris.ToArray();
                c.mesh.RecalculateBounds();
            }
        }

        /// <summary>A cross of two strips along a run of points: across gives half the flat strip's width, upward half the upright one's.</summary>
        static void Strip(List<Vector3> verts, List<Color> cols, List<int> tris, List<double> at, Func<double, Vector3d> mid, Func<double, Vector3d> across, Func<double, Vector3d> upward, Color col)
        {
            int start = verts.Count;
            foreach (double a in at)
            {
                Vector3d m = mid(a), x = across(a), y = upward(a);
                verts.Add((Vector3)Phys.Sub(m, x)); verts.Add((Vector3)(m + x)); verts.Add((Vector3)Phys.Sub(m, y)); verts.Add((Vector3)(m + y));
                for (int j = 0; j < 4; j++) cols.Add(col);
            }
            for (int k = 0; k + 1 < at.Count; k++)
                for (int j = 0; j < 4; j += 2)
                {
                    int a0 = start + k * 4 + j, a1 = a0 + 1, b0 = a0 + 4, b1 = b0 + 1;
                    tris.AddRange(new[] { a0, a1, b1, a0, b1, b0, a0, b1, a1, a0, b0, b1 });     // both sides
                }
        }

        /// <summary>A straight cable: a cross of two strips from one point to another.</summary>
        static void Line(List<Vector3> verts, List<Color> cols, List<int> tris, Vector3d a, Vector3d b, float w, Color col)
        {
            Vector3d d = Phys.Sub(b, a);
            Vector3d x = Phys.Cross(d, new Vector3d(0, 0, 1)); if (x.magnitude < 1e-3) x = Phys.Cross(d, new Vector3d(1, 0, 0));
            x = Phys.Norm(x) * (w / 2.0); Vector3d y = Phys.Norm(Phys.Cross(d, x)) * (w / 2.0);
            int s = verts.Count;
            verts.Add((Vector3)Phys.Sub(a, x)); verts.Add((Vector3)(a + x)); verts.Add((Vector3)Phys.Sub(b, x)); verts.Add((Vector3)(b + x));
            verts.Add((Vector3)Phys.Sub(a, y)); verts.Add((Vector3)(a + y)); verts.Add((Vector3)Phys.Sub(b, y)); verts.Add((Vector3)(b + y));
            for (int j = 0; j < 8; j++) cols.Add(col);
            for (int j = 0; j < 8; j += 4) tris.AddRange(new[] { s + j, s + j + 1, s + j + 3, s + j, s + j + 3, s + j + 2, s + j, s + j + 3, s + j + 1, s + j, s + j + 2, s + j + 3 });
        }

        /// <summary>The end stations: a marker always, and each building as its parts come in.</summary>
        void Stations(LaunchLoop s, Vector3d me)
        {
            Place(ref westRoot, "MegaLoopWest", s.West.Lat, s.West.Lon, me);
            Place(ref eastRoot, "MegaLoopEast", s.East.Lat, s.East.Lon, me);
            Piece(westRoot, "w.marker", "marker", true, 30, 0, 30);
            Piece(westRoot, "w.core", "station_core", s.WestDone, 0, 0, 0);
            Piece(westRoot, "w.power", "station_power", s.PowerDone, 0, 0, -60);
            Piece(eastRoot, "e.marker", "marker", true, 30, 0, 30);
            Piece(eastRoot, "e.turn", "elev_garage", s.EastDone, 0, 0, 0);
        }

        bool westShown, eastShown;

        void Place(ref GameObject root, string name, double la, double lo, Vector3d me)
        {
            CelestialBody b = Site.Body;
            Vector3d o = b.GetWorldSurfacePosition(la, lo, Phys.Terrain(b, la, lo));
            bool show = Phys.Sub(me, o).magnitude < ShowWithin;
            if (name == "MegaLoopWest") westShown = show; else eastShown = show;
            if (!show) { if (root != null) root.SetActive(false); return; }
            if (root == null) root = new GameObject(name);
            root.SetActive(true);
            Vector3d u = Phys.Norm(Phys.Sub(o, Phys.Centre(b))), n = Phys.Aim(b, la, lo, 0, 0);
            n = Phys.Norm(Phys.Sub(n, u * Vector3d.Dot(n, u)));
            root.transform.position = o;
            root.transform.rotation = Quaternion.LookRotation((Vector3)n, (Vector3)u);
        }

        void Piece(GameObject root, string key, string model, bool on, double x, double y, double z)
        {
            if (root == null || (root == westRoot ? !westShown : !eastShown)) return;
            GameObject g;
            if (!pieces.TryGetValue(key, out g))
            {
                if (!on) return;
                g = ElevatorStation.Model(model);
                g.transform.SetParent(root.transform);
                g.transform.localPosition = new Vector3((float)x, (float)y, (float)z); g.transform.localRotation = Quaternion.identity; g.transform.localScale = new Vector3(1, 1, 1);
                pieces[key] = g;
            }
            g.SetActive(on);
        }
    }
}
