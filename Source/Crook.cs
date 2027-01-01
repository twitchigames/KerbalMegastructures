using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>Anything a sled runs along: a mass driver's rail, or a tower's crook.</summary>
    public interface ITrack
    {
        string Name { get; }
        CelestialBody Body { get; }
        RailPath Path { get; }
        /// <summary>The track's own axes, in the world as it is this instant: its start, forward along the ground, and up.</summary>
        void Frame(out Vector3d origin, out Vector3d forward, out Vector3d up);
        /// <summary>Which side of the rail the ship rides: +1 on top, as on a mass driver; -1 underneath, as on the crook.</summary>
        double RideSide { get; }
        /// <summary>Held on rails the whole ride, as through air, rather than steered by physics.</summary>
        bool Carried { get; }
        /// <summary>A ship has just left the end of the track at this speed.</summary>
        void Cleared(Vessel v, double speed);
    }

    /// <summary>
    /// The crook: a launch rail that runs straight up the tower's east face from the foot, then swings out to the
    /// east in a long curve, leaving the top climbing at 60 degrees. A sled pushes the ship up it the whole way, so
    /// the push is gentle, and the swing out is wide enough to take at speed. Struts tie the curve back to the tower.
    /// The ship rides on the outside, its back to the rail.
    /// </summary>
    public class CrookTrack : ITrack
    {
        public readonly TowerSite site;
        /// <summary>Rail out from the face; sample spacing; radius of the swing; the angle it leaves at.</summary>
        public const double Gap = 16, Step = 20, Bend = 20000, Exit = 60;
        double builtFor = double.NaN, bendAt, reach; RailPath path;

        public CrookTrack(TowerSite s) { site = s; }

        public string Name { get { return site.name + " launch rail"; } }
        public CelestialBody Body { get { return site.Body; } }
        public double RideSide { get { return -1; } }
        public bool Carried { get { return true; } }

        /// <summary>How far east of the tower's middle its east face is, at a height above the lift floor.</summary>
        public double Face(double h) { return site.HalfWidth(h) * Math.Cos(Math.PI / 6); }
        /// <summary>Height above the lift floor where the rail starts to swing out.</summary>
        public double BendsAt { get { Build(); return bendAt; } }
        /// <summary>How far east of the tower's middle the top of the rail is.</summary>
        public double Reach { get { Build(); return reach; } }

        public RailPath Path { get { Build(); return path; } }

        void Build()
        {
            double h = site.Height, key = site.Floor + h;
            if (path != null && key == builtFor) return;
            double f0 = Face(0) + Gap, u0 = TowerDrawer.LiftDeck, lean = Face(h) - Face(0);
            double a0 = Math.Atan2(h, lean), e = Exit * Math.PI / 180, r = Bend;
            double rise = r * (Math.Cos(e) - Math.Cos(a0));
            if (rise > 0.6 * h) { r = 0.6 * h / (Math.Cos(e) - Math.Cos(a0)); rise = 0.6 * h; }
            bendAt = h - rise;
            List<double> fs = new List<double>(), us = new List<double>();
            double run = (bendAt - u0) / Math.Sin(a0);
            int n = Math.Max(2, (int)Math.Ceiling(run / Step));
            for (int i = 0; i < n; i++) { double k = run * i / n; fs.Add(f0 + k * Math.Cos(a0)); us.Add(u0 + k * Math.Sin(a0)); }
            double cf = f0 + run * Math.Cos(a0) + r * Math.Sin(a0), cu = bendAt - r * Math.Cos(a0);       // the swing's centre, out to the east
            int m = Math.Max(2, (int)Math.Ceiling(r * (a0 - e) / Step));
            for (int i = 0; i <= m; i++) { double a = a0 - (a0 - e) * i / m; fs.Add(cf - r * Math.Sin(a)); us.Add(cu + r * Math.Cos(a)); }
            reach = fs[fs.Count - 1];
            path = new RailPath(new[] { fs.ToArray(), us.ToArray() }, Body.Radius + site.Floor);
            builtFor = key;
        }

        public void Frame(out Vector3d origin, out Vector3d forward, out Vector3d up)
        {
            CelestialBody b = Body;
            origin = b.GetWorldSurfacePosition(site.lat, site.lon, site.Floor);
            up = Phys.Norm(Phys.Sub(origin, Phys.Centre(b)));
            forward = Phys.Aim(b, site.lat, site.lon, 90, 0);
            // Square east off against up exactly. East is found from a short chord along the ground, so it dips by 0.005 degrees, and the drawing,
            // which Unity squares up for itself, would then lean away from the path: over a metre at the crook's top.
            forward = Phys.Norm(Phys.Sub(forward, up * Vector3d.Dot(forward, up)));
        }

        public void Cleared(Vessel v, double speed)
        {
            MegaScenario m = MegaScenario.Instance;
            MegaScenario.Count("crookThrows");
            if (m != null) { m.crookLaunched = v.id.ToString(); m.MaxStat("maxCrook", speed); }
            Skyhook h = RailCoast.HookOf(v);
            if (h != null) Ui.Say("Off the launch rail at " + speed.ToString("N0") + " m/s. Coasting up to " + h.name + "'s tip: the window shows how close you will pass.");
            else Ui.Say("Off the launch rail at " + speed.ToString("N0") + " m/s, " + Phys.Km(v.altitude) + " up. Engines!");
        }

        /// <summary>Where to set a ship down at the foot of the crook: east of the rail, clear of the tower.</summary>
        public void Parking(out double lat, out double lon)
        {
            CelestialBody b = Body;
            ShotMath.Walk(site.lat, site.lon, 90, (Face(0) + Gap + 60) / b.Radius, out lat, out lon);
        }

        /// <summary>
        /// The struts tying the swing back to the tower: level beams from the east face out to the girder behind the
        /// rail, as (forward, up) of each end.
        /// </summary>
        public List<double[]> Struts()
        {
            List<double[]> l = new List<double[]>();
            RailPath p = Path; double h = site.Height;
            for (double at = BendsAt + 700; at < h + 1; at += 1000)
            {
                double u = Math.Min(at, h - 30), lo = 0, hi = p.Length, pf = 0, pu = 0, df, du;
                for (int i = 0; i < 40; i++) { double mid = (lo + hi) / 2; p.At(mid, out pf, out pu, out df, out du); if (pu < u) lo = mid; else hi = mid; }
                l.Add(new[] { Face(u), u, pf - CrookDrawing.Depth, u });
            }
            return l;
        }
    }

    /// <summary>
    /// Draws a tower's crook: the girder and rail up the east face and out along the swing, the struts back to the
    /// tower, and the sled under a ship riding it. Pieces near the camera are drawn in full from a small pool; the
    /// whole crook is always drawn as thin lines, like the tower's legs.
    /// </summary>
    public class CrookDrawing
    {
        public const double Piece = 40, Depth = 10, Chord = 0.5;      // the girder's bottom chord has a radius of 0.6 m
        class Slot { public string model; public Vector3 at; public Quaternion turn; public float stretch; public double near; }
        GameObject root, lines, sled, hall;
        Mesh lineMesh; Material mat; MaterialPropertyBlock fade;
        readonly List<Slot> slots = new List<Slot>();
        readonly Dictionary<string, List<GameObject>> pools = new Dictionary<string, List<GameObject>>();
        readonly Dictionary<GameObject, Renderer[]> looks = new Dictionary<GameObject, Renderer[]>();
        readonly RailSounds sounds = new RailSounds();
        CrookTrack built; double builtLength; int sledPieces; float sledRests; double restLength;

        public void Clear()
        {
            if (root != null) UnityEngine.Object.Destroy(root);
            root = lines = sled = hall = shelf = null; shelfBox = null; lineMesh = null; built = null; sledPieces = 0;
            slots.Clear(); pools.Clear(); looks.Clear();
        }

        static RailRide Ride(CrookTrack t) { return RailRide.Current != null && RailRide.Current.track == t ? RailRide.Current : null; }

        public void Tick(TowerSite s, Vector3d me)
        {
            if (!s.CrookDone) { if (root != null) Clear(); return; }
            CrookTrack t = s.Crook;
            if (root == null || built != t || builtLength != t.Path.Length) Build(t);
            Vector3d o, f, u; t.Frame(out o, out f, out u);
            root.transform.position = o;
            root.transform.rotation = Quaternion.LookRotation((Vector3)f, (Vector3)u);
            Vector3d eye = (Vector3d)root.transform.InverseTransformPoint((Vector3)me);

            Dictionary<string, int> used = new Dictionary<string, int>();
            foreach (Slot k in slots)
            {
                double far = Phys.Sub(k.at, eye).magnitude;
                if (far > k.near) continue;
                int n; used.TryGetValue(k.model, out n); used[k.model] = n + 1;
                GameObject g = Pooled(k.model, n);
                g.transform.localPosition = k.at; g.transform.localRotation = k.turn; g.transform.localScale = new Vector3(1, 1, k.stretch);
                Fade(g, Math.Max(0, Math.Min(1, (k.near - far) / (k.near * 0.25))));
            }
            foreach (KeyValuePair<string, List<GameObject>> p in pools)
            {
                int n; used.TryGetValue(p.Key, out n);
                for (int i = 0; i < p.Value.Count; i++) p.Value[i].SetActive(i < n);
            }
            Lines(t, eye);

            RailRide r = Ride(t);
            Sled(r != null ? r.Length : Time.realtimeSinceStartup < sledRests ? restLength : 9);
            double at = RailRide.Start;
            if (r != null && r.fired)
            {
                // From where the ship is drawn this frame, not where the last physics step left it: at 1,000 m/s
                // that is many metres apart, and the sled would trail behind the ship.
                Vector3d d = Phys.Sub(r.transform.position, o);
                at = Math.Min(t.Path.Nearest(Vector3d.Dot(d, f), Vector3d.Dot(d, u), r.along) + r.Middle, t.Path.Length);
                sledRests = Time.realtimeSinceStartup + 12; restLength = r.Length;
            }
            else if (r != null) at = r.SledAt;
            else if (Time.realtimeSinceStartup < sledRests) at = t.Path.Length;
            Pose(sled.transform, t, at);
            Shelf(t, r != null && !r.armed && !r.fired ? r : null);      // gone as the sled locks, before it moves
            sounds.Tick(hall.transform, r, r == null ? new Vector3d(0, 0, 0) : (Vector3d)r.transform.position);
        }

        GameObject Pooled(string model, int i)
        {
            List<GameObject> l;
            if (!pools.TryGetValue(model, out l)) pools[model] = l = new List<GameObject>();
            while (l.Count <= i)
            {
                GameObject g = ElevatorStation.Model(model);
                g.transform.SetParent(root.transform);
                if (model == "crook_truss") Solid(g);
                l.Add(g);
            }
            return l[i];
        }

        void Build(CrookTrack t)
        {
            Clear(); built = t; builtLength = t.Path.Length;
            root = new GameObject("MegaCrook");
            hall = new GameObject("MegaCrookStart"); hall.transform.SetParent(root.transform); hall.transform.localPosition = new Vector3(0, 0, (float)(t.Face(0) + CrookTrack.Gap));
            RailPath p = t.Path;
            for (double d = 0; d < p.Length - 1; d += Piece)
            {
                Vector3 at; Quaternion turn; Place(t, d + Piece / 2, out at, out turn);
                slots.Add(new Slot { model = "rail", at = at, turn = turn, stretch = 1, near = 1500 });
                slots.Add(new Slot { model = "crook_truss", at = at, turn = turn, stretch = 1, near = 3500 });
            }
            foreach (double[] e in t.Struts())
            {
                double len = e[2] - e[0];
                if (len < 5) continue;
                int n = Math.Max(1, (int)Math.Round(len / Piece));
                for (int i = 0; i < n; i++)
                {
                    double k = (i + 0.5) / n;
                    // Level, hanging from its top, so lifted by its depth to run centre to centre.
                    slots.Add(new Slot { model = "crook_truss", at = new Vector3(0, (float)(e[1] + Depth / 2), (float)(e[0] + len * k)), turn = Quaternion.identity, stretch = (float)(len / n / Piece), near = 3500 });
                }
            }
        }

        /// <summary>
        /// The shelf a ship waiting on the sled stands on: a solid plate square to the rail just under the ship's tail,
        /// reaching out from the rail past the ship. It is there only until the sled fires.
        /// </summary>
        void Shelf(CrookTrack t, RailRide r)
        {
            if (r == null) { if (shelf != null) shelf.SetActive(false); return; }
            if (shelf == null)
            {
                shelf = new GameObject("MegaCrookShelf"); shelf.layer = 15;
                shelf.transform.SetParent(root.transform); shelf.transform.localScale = new Vector3(1, 1, 1);
                shelfBox = shelf.AddComponent<BoxCollider>();
            }
            Pose(shelf.transform, t, r.ShelfAt);
            float reach = (float)(r.Height * 2 + 3);
            shelfBox.size = new Vector3(8, reach, (float)ShelfThick); shelfBox.center = new Vector3(0, reach / 2 + 0.3f, (float)(-ShelfThick / 2));
            shelf.SetActive(true);
        }
        GameObject shelf; BoxCollider shelfBox;
        public const double ShelfThick = 0.5;

        /// <summary>Solid on the tower side of the rail, for ships that fly into it; the ship's side is left clear for the sled.</summary>
        static void Solid(GameObject g)
        {
            GameObject c = Solids.Make();
            c.transform.SetParent(g.transform); c.transform.localPosition = new Vector3(0, (float)(-Depth / 2 - 0.8), 0);
            c.transform.localRotation = Quaternion.identity; c.transform.localScale = new Vector3(1, 1, 1);
            BoxCollider b = c.AddComponent<BoxCollider>(); b.size = new Vector3(7, (float)(Depth - 1.2), (float)Piece);
        }

        /// <summary>A piece's place along the rail: its top towards the ship's side, its length along the rail.</summary>
        static void Place(CrookTrack c, double d, out Vector3 at, out Quaternion turn)
        {
            double pf, pu, df, du; c.Path.At(d, out pf, out pu, out df, out du);
            double ny = df * c.RideSide, nz = -du * c.RideSide;
            at = new Vector3(0, (float)pu, (float)pf);
            turn = Quaternion.LookRotation(new Vector3(0, (float)du, (float)df), new Vector3(0, (float)ny, (float)nz));
        }

        static void Pose(Transform t, CrookTrack c, double d)
        {
            Vector3 at; Quaternion turn; Place(c, d, out at, out turn);
            t.localPosition = at; t.localRotation = turn;
        }

        void Sled(double length)
        {
            int n = Math.Max(2, Math.Min(14, (int)Math.Ceiling(length / 3)));
            if (sled != null && n == sledPieces) return;
            if (sled != null) UnityEngine.Object.Destroy(sled);
            sledPieces = n;
            sled = new GameObject("MegaCrookSled");
            sled.transform.SetParent(root.transform); sled.transform.localScale = new Vector3(1, 1, 1);
            for (int i = 0; i <= n; i++)
            {
                GameObject g = ElevatorStation.Model(i < n ? "sled" : "sled_plate");
                g.transform.SetParent(sled.transform);
                g.transform.localPosition = new Vector3(0, 0, i < n ? 3 * (i - (n - 1) / 2f) : -3 * n / 2f - 0.7f);
                g.transform.localRotation = Quaternion.identity; g.transform.localScale = new Vector3(1, 1, 1);
            }
        }

        void Fade(GameObject g, double alpha)
        {
            Renderer[] rs;
            if (!looks.TryGetValue(g, out rs)) looks[g] = rs = g.transform.GetComponentsInChildren<Renderer>();
            if (fade == null) fade = new MaterialPropertyBlock();
            fade.SetFloat("_Opacity", (float)alpha);
            foreach (Renderer r in rs) if (r != null) r.SetPropertyBlock(fade);
        }

        /// <summary>The girder and struts as crossed strips, at least a pixel or two wide however far away.</summary>
        void Lines(CrookTrack t, Vector3d eye)
        {
            if (lines == null)
            {
                if (mat == null) mat = new Material(Visuals.LineShader());
                lines = new GameObject("MegaCrookLines"); lines.layer = 15;
                lines.transform.SetParent(root.transform); lines.transform.localPosition = new Vector3(0, 0, 0); lines.transform.localRotation = Quaternion.identity;
                lineMesh = new Mesh();
                lines.AddComponent<MeshFilter>().sharedMesh = lineMesh;
                lines.AddComponent<MeshRenderer>().material = mat;
            }
            List<Vector3> vs = new List<Vector3>(); List<Color> cs = new List<Color>(); List<int> ts = new List<int>();
            Color c = new Color(0.42f, 0.44f, 0.47f, 1f);
            List<double[]> girder = new List<double[]>();
            RailPath p = t.Path;
            for (double d = 0; ; d += 250)
            {
                double pf, pu, df, du; p.At(Math.Min(d, p.Length), out pf, out pu, out df, out du);
                girder.Add(new[] { pu - df * t.RideSide * Depth, pf + du * t.RideSide * Depth });      // along the bottom chord
                if (d >= p.Length) break;
            }
            // Up close the strips are thinner than the chords they run along, so they hide inside them, like the tower's legs.
            // Unlit lines would glow at night: dim them with the sun, height by height.
            Vector3d o, f, u; t.Frame(out o, out f, out u);
            double sun = Visuals.SunDot(t.Body, o), radius = t.Body.Radius;
            // From afar the rail should read as a fine line beside the tower, not outweigh it: half the tower legs'
            // smallest width and partly see-through, and the struts fade out altogether beyond a few kilometres,
            // where they only looked like the rungs of a ladder.
            Strip(girder, eye, Chord, vs, cs, ts, new Color(c.r, c.g, c.b, 0.6f), sun, radius, 0.0003, 0, 0);
            foreach (double[] e in t.Struts()) Strip(new List<double[]> { new[] { e[1] - Depth / 2, e[0] }, new[] { e[3] - Depth / 2, e[2] } }, eye, Chord, vs, cs, ts, c, sun, radius, 0.0003, 3000, 9000);
            lineMesh.Clear();
            lineMesh.vertices = vs.ToArray(); lineMesh.colors = cs.ToArray(); lineMesh.triangles = ts.ToArray();
            lineMesh.RecalculateBounds();
        }

        /// <summary>Points are (up, forward) in the track's plane; the strips lie across it and in it.</summary>
        /// <summary>
        /// A line along points, a cross of two flat strips at least w wide, and at least px times its distance far
        /// away. Between fadeFrom and fadeTo metres off it fades out; with fadeTo 0 it never does.
        /// </summary>
        static void Strip(List<double[]> at, Vector3d eye, double w, List<Vector3> vs, List<Color> cs, List<int> ts, Color c, double sun, double radius, double px, double fadeFrom, double fadeTo)
        {
            int first = vs.Count;
            for (int k = 0; k < at.Count; k++)
            {
                double[] a = at[k], b = at[Math.Min(at.Count - 1, k + 1)], z = at[Math.Max(0, k - 1)];
                double ay = b[0] - z[0], az = b[1] - z[1], al = Math.Sqrt(ay * ay + az * az), ny = az / al, nz = -ay / al;      // across the line, in the plane
                double ex = eye.x, ey = eye.y - a[0], ez = eye.z - a[1];
                double dist = Math.Sqrt(ex * ex + ey * ey + ez * ez), h = Math.Max(w, dist * px);
                vs.Add(new Vector3((float)h, (float)a[0], (float)a[1])); vs.Add(new Vector3((float)-h, (float)a[0], (float)a[1]));
                vs.Add(new Vector3(0, (float)(a[0] + ny * h), (float)(a[1] + nz * h))); vs.Add(new Vector3(0, (float)(a[0] - ny * h), (float)(a[1] - nz * h)));
                Color lit = Visuals.Dim(c, Visuals.Lit(sun, radius, a[0]));
                if (fadeTo > fadeFrom) lit.a *= (float)Math.Max(0, Math.Min(1, (fadeTo - dist) / (fadeTo - fadeFrom)));
                for (int j = 0; j < 4; j++) cs.Add(lit);
            }
            for (int k = 0; k < at.Count - 1; k++)
                for (int j = 0; j < 4; j += 2)
                {
                    int a0 = first + k * 4 + j, a1 = a0 + 1, b0 = a0 + 4, b1 = b0 + 1;
                    ts.AddRange(new[] { a0, a1, b1, a0, b1, b0, a0, b1, a1, a0, b0, b1 });
                }
        }
    }
}

namespace Megastructures
{
    /// <summary>
    /// Every solid piece of a tower or crook, so they can be switched off while a ship rides the crook. The ship is on
    /// rails then and cannot hit anything, but KSP's camera keeps clear of solid scenery: each strut flashing past
    /// between it and the ship would pull it in and push it out again.
    /// </summary>
    public static class Solids
    {
        static readonly System.Collections.Generic.List<GameObject> all = new System.Collections.Generic.List<GameObject>();
        static bool off;

        /// <summary>Off while a ship is carried up a crook.</summary>
        static bool WantOff { get { return RailRide.Current != null && RailRide.Current.track != null && RailRide.Current.track.Carried; } }

        public static GameObject Make()
        {
            GameObject c = new GameObject("MegaTowerSolid"); c.layer = 15;
            all.Add(c);
            if (off) c.SetActive(false);
            return c;
        }

        /// <summary>Called every frame by the tower drawings.</summary>
        public static void Tick()
        {
            bool want = WantOff;
            if (want == off) return;
            off = want;
            all.RemoveAll(g => g == null);
            foreach (GameObject g in all) g.SetActive(!off);
        }

        public static bool Off { get { return off; } }
    }
}
