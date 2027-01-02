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
        /// <summary>The sheath is a tube this many metres across, of braided steel; the stay cables are braided too, thinner.</summary>
        public const double SheathRadius = 3, StayRadius = 0.35, BraidTile = 2.4, SlotHalf = 0.35;
        const int Sides = 14, StaySides = 6;
        static readonly Color RotorGlow = new Color(0.75f, 0.45f, 1f, 1);

        class Chunk { public GameObject go, glow; public Mesh mesh, glowMesh; public double from, to, midAlong; public double la, lo; }
        readonly List<Chunk> chunks = new List<Chunk>();
        GameObject westRoot, eastRoot;
        readonly Dictionary<string, GameObject> pieces = new Dictionary<string, GameObject>();
        double builtRise = -1; bool builtSpin; LaunchLoop built; double[] ground; int errors;
        Material mat; static Material glowMat; static Texture2D braid;

        void OnDestroy() { Clear(); }

        void Clear()
        {
            foreach (Chunk c in chunks) if (c.go != null) Destroy(c.go);
            chunks.Clear();
            if (westRoot != null) Destroy(westRoot);
            if (eastRoot != null) Destroy(eastRoot);
            westRoot = eastRoot = null; pieces.Clear(); builtRise = -1; built = null; ground = null;
            if (mat != null) Destroy(mat);
            mat = null;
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

        /// <summary>Braided steel, lit by the sun: KSP's own specular shader.</summary>
        Material Mat()
        {
            if (mat != null) return mat;
            Shader sh = null;
            foreach (string n in new[] { "KSP/Specular", "KSP/Diffuse" }) if (sh == null) sh = Shader.Find(n);
            mat = new Material(sh ?? Visuals.LineShader());
            mat.mainTexture = Braid();
            try { Late.Call(mat, "SetColor", "_SpecColor", new Color(0.75f, 0.75f, 0.78f, 1)); Late.Call(mat, "SetFloat", "_Shininess", 0.35f); } catch (Exception) { }
            return mat;
        }

        /// <summary>The rotor seen through the slot along the top of the sheath: an unlit violet glow, in the vertex colours.</summary>
        static Material GlowMat()
        {
            if (glowMat == null) glowMat = new Material(Visuals.LineShader());
            return glowMat;
        }

        /// <summary>How bright braided steel is at a point of one tile: u along, v around, both 0 to 1.</summary>
        public static double BraidShade(double u, double v)
        {
            // Two helices of flat strands, one winding each way, crossing over and under in turn, as on a braided hose.
            const int Carriers = 8;        // strands each way round the tube, per tile
            double a = (u + v) * Carriers, b = (u - v) * Carriers;
            double fa = a - Math.Floor(a), fb = b - Math.Floor(b);
            int ia = (int)Math.Floor(a), ib = (int)Math.Floor(b);
            bool aOver = ((ia + ib) & 1) == 0;
            // Across a strand: four fine wires, rounded, with a dark gap at each edge.
            Func<double, double> strand = f => { double e = Math.Min(f, 1 - f); double edge = Math.Min(1, e / 0.08); double wire = 0.82 + 0.18 * Math.Cos(f * Math.PI * 8); return edge * wire; };
            double sa = strand(fa), sb = strand(fb);
            return aOver ? Math.Max(sa, sb * 0.55) : Math.Max(sb, sa * 0.55);
        }

        static Texture2D Braid()
        {
            if (braid != null) return braid;
            const int N = 256;
            braid = new Texture2D(N, N, TextureFormat.RGBA32, true);
            for (int x = 0; x < N; x++)
                for (int y = 0; y < N; y++)
                {
                    float l = (float)(0.22 + 0.78 * BraidShade(x / (double)N, y / (double)N));
                    braid.SetPixel(x, y, new Color(0.66f * l, 0.68f * l, 0.71f * l, 1));
                }
            braid.wrapMode = TextureWrapMode.Repeat; braid.filterMode = FilterMode.Trilinear;
            braid.Apply();
            return braid;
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
                c.glow = new GameObject("MegaLoopRotor"); c.glow.layer = 15; c.glow.transform.SetParent(c.go.transform); c.glow.transform.localPosition = new Vector3(0, 0, 0); c.glow.transform.localRotation = Quaternion.identity;
                c.glowMesh = new Mesh(); c.glow.AddComponent<MeshFilter>().sharedMesh = c.glowMesh; c.glow.AddComponent<MeshRenderer>().material = GlowMat();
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
                List<Vector3> verts = new List<Vector3>(), norms = new List<Vector3>(); List<Vector2> uvs = new List<Vector2>(); List<int> tris = new List<int>();
                // The sheath: a braided steel tube along the line, lying on the ground until the rotor lifts it.
                List<double> at = new List<double>();
                for (double a = c.from; a < c.to; a += Step) at.Add(a);
                at.Add(c.to);
                List<Vector3d> centre = new List<Vector3d>(), sideV = new List<Vector3d>(), upw = new List<Vector3d>();
                foreach (double a in at)
                {
                    double h = hAt(a) + SheathRadius;
                    Vector3d m0 = local(a, h, 0);
                    centre.Add(m0); sideV.Add(Phys.Norm(Phys.Sub(local(a, h, 1), m0))); upw.Add(Phys.Norm(Phys.Sub(local(a, h + 1, 0), m0)));
                }
                Tube(verts, norms, uvs, tris, centre, sideV, upw, at, SheathRadius, Sides);
                // Stay cables, in pairs spreading out to the ground on either side, once the track is off the ground.
                if (rise > 0.05)
                    for (double a = Math.Ceiling(c.from / StayEvery) * StayEvery; a < c.to; a += StayEvery)
                    {
                        double h = hAt(a);
                        int i = Math.Max(0, Math.Min(samples - 1, (int)Math.Round(a / Step)));
                        if (h - ground[i] < 500) continue;
                        for (int sd = -1; sd <= 1; sd += 2)
                        {
                            Vector3d top = local(a, h, sd * SheathRadius * 0.8), foot = local(a, ground[i], sd * StaySpread * rise);
                            Vector3d d = Phys.Norm(Phys.Sub(foot, top)), x = Phys.Norm(Phys.Cross(d, Phys.Sub(local(a + 1, h, 0), local(a, h, 0)))), y = Phys.Cross(d, x);
                            double len = Phys.Sub(foot, top).magnitude;
                            Tube(verts, norms, uvs, tris, new List<Vector3d> { top, foot }, new List<Vector3d> { x, x }, new List<Vector3d> { y, y }, new List<double> { 0, len }, StayRadius, StaySides);
                        }
                    }
                c.mesh.Clear();
                c.mesh.vertices = verts.ToArray(); c.mesh.uv = uvs.ToArray(); c.mesh.triangles = tris.ToArray();
                try { Late.Set(c.mesh, "normals", norms.ToArray()); } catch (Exception) { }
                c.mesh.RecalculateBounds();
                // The slot along the top: a thin strip just proud of the sheath, glowing violet while the rotor spins.
                List<Vector3> gv = new List<Vector3>(); List<Color> gc = new List<Color>(); List<int> gt = new List<int>();
                for (int g = 0; g < at.Count; g++)
                {
                    Vector3d top = centre[g] + upw[g] * (SheathRadius + 0.05);
                    gv.Add((Vector3)Phys.Sub(top, sideV[g] * SlotHalf)); gv.Add((Vector3)(top + sideV[g] * SlotHalf));
                    gc.Add(RotorGlow); gc.Add(RotorGlow);
                    if (g > 0) { int q = (g - 1) * 2; gt.AddRange(new[] { q, q + 2, q + 3, q, q + 3, q + 1, q, q + 3, q + 2, q, q + 1, q + 3 }); }
                }
                c.glowMesh.Clear(); c.glowMesh.vertices = gv.ToArray(); c.glowMesh.colors = gc.ToArray(); c.glowMesh.triangles = gt.ToArray(); c.glowMesh.RecalculateBounds();
                c.glow.SetActive(s.Spinning);
            }
        }

        /// <summary>
        /// A round tube along a run of points: at each, a ring of sides round the centre, in the plane of side and up.
        /// The texture runs along it every BraidTile metres, and round it as many times as keeps the braid square.
        /// </summary>
        static void Tube(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, List<Vector3d> centre, List<Vector3d> side, List<Vector3d> up, List<double> along, double r, int n)
        {
            int start = verts.Count;
            int around = Math.Max(1, (int)Math.Round(2 * Math.PI * r / BraidTile));      // the braid keeps its shape: as many tiles round as fit
            for (int k = 0; k < centre.Count; k++)
            {
                float u = (float)((along[k] - along[0]) / BraidTile);
                for (int j = 0; j <= n; j++)
                {
                    double ang = 2 * Math.PI * j / n;
                    Vector3d d = up[k] * Math.Cos(ang) + side[k] * Math.Sin(ang);
                    verts.Add((Vector3)(centre[k] + d * r)); norms.Add((Vector3)d);
                    uvs.Add(new Vector2 { x = u, y = (float)j * around / n });
                }
            }
            int ring = n + 1;
            for (int k = 0; k + 1 < centre.Count; k++)
                for (int j = 0; j < n; j++)
                {
                    int a0 = start + k * ring + j, a1 = a0 + 1, b0 = a0 + ring, b1 = b0 + 1;
                    tris.AddRange(new[] { a0, b0, b1, a0, b1, a1 });
                }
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
