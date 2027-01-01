using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// Draws a space tower: the lift house and leg shoes at its foot, the power plant beside it, the lattice rising as
    /// it is built, and the pad on top. The lattice is a stack of bays, each a scaled copy of the one above, so the
    /// legs taper in a straight line. Only the bays near the camera are drawn in full; the whole height is drawn as
    /// six thin legs that keep about the same width on screen however far away, so from the Space Center it reads as
    /// a needle into the sky.
    /// </summary>
    public class TowerDrawer : MonoBehaviour
    {
        public TowerSite Site;
        // The lift deck stands 30 cm proud of the lift house floor (z = 1.5 in its model), so the two do not flicker where they meet.
        public const double LiftDeck = 1.8, PadDeck = 2, ShowWithin = 250000;
        /// <summary>
        /// A bay is drawn in full while it is nearer than this many times its own height. Further away its legs would
        /// be thinner than a pixel, and the far-away legs, the same width on screen as the real ones there, take over.
        /// So the lattice and the lines meet where they look alike, instead of at a fixed height.
        /// </summary>
        public const double BayDetail = 90;
        const double BayK = 1 - Towers.Taper;      // each bay is this much narrower than the one below; its height equals its half-width
        GameObject root, foot, pad, deck, power, legs;
        Mesh legMesh; Material mat;
        readonly List<GameObject> bays = new List<GameObject>(), rails = new List<GameObject>();
        readonly Dictionary<GameObject, Renderer[]> looks = new Dictionary<GameObject, Renderer[]>();
        MaterialPropertyBlock fade;
        static Mesh bayHull;
        readonly List<double[]> stack = new List<double[]>();    // bottom height and scale of every bay
        TowerSite built; double stackFor = -1; int errors;
        readonly CrookDrawing crook = new CrookDrawing();

        void OnDestroy() { Clear(); }

        void Clear()
        {
            if (root != null) Destroy(root);
            if (deck != null) Destroy(deck);
            root = foot = pad = deck = power = legs = null; legMesh = null; crook.Clear();
            bays.Clear(); rails.Clear(); stack.Clear(); stackFor = -1; looks.Clear();
        }

        void LateUpdate()
        {
            if (errors > 3) return;
            try { Solids.Tick(); Tick(); }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (++errors > 3) { Clear(); Debug.LogError("[Megastructures] Tower drawing switched off after repeated errors."); }
            }
        }

        TowerLift Lift { get { return TowerLift.Current != null && TowerLift.Current.site == Site ? TowerLift.Current : null; } }

        GameObject Put(string name, double x, double y, double z)
        {
            GameObject g = ElevatorStation.Model(name);
            g.transform.SetParent(root.transform);
            g.transform.localPosition = new Vector3((float)x, (float)y, (float)z); g.transform.localRotation = Quaternion.identity; g.transform.localScale = new Vector3(1, 1, 1);
            return g;
        }

        /// <summary>Bays from the foot up: a bay at the very top has half-width TopHalfWidth, each one below is 1/BayK wider.</summary>
        void Stack(TowerSite s)
        {
            if (stackFor == s.Height && stack.Count > 0) return;
            stack.Clear(); stackFor = s.Height;
            List<double[]> down = new List<double[]>();
            double top = s.Height, scale = 1;      // the top bay ends at the deck, TopHalfWidth across
            while (top > 0 && down.Count < 2000)
            {
                double h = 20 * scale / BayK;       // the bay's own height, from its bottom half-width
                down.Add(new[] { top - h, scale / BayK });
                top -= h; scale /= BayK;
            }
            for (int i = down.Count - 1; i >= 0; i--) stack.Add(down[i]);
        }

        void Tick()
        {
            // A tower that is no longer in the game (removed, or left over from another scene's copy of the save) is not drawn.
            if (MegaScenario.Instance == null || !MegaScenario.Instance.towers.Contains(Site)) { Clear(); Destroy(this); return; }
            TowerSite s = Site;
            // In flight, seen from the ship; at the Space Center, from its camera, so it stands on the skyline there too.
            Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            bool ksc = HighLogic.LoadedScene == GameScenes.SPACECENTER;
            Camera cam = ksc ? Camera.main : null;
            bool here = s != null && s.Body != null && (v != null ? v.mainBody == s.Body : cam != null && s.Body.isHomeWorld);
            if (!here) { if (root != null) Clear(); return; }
            CelestialBody b = s.Body;
            Vector3d o = b.GetWorldSurfacePosition(s.lat, s.lon, s.Floor), u = Phys.Norm(Phys.Sub(o, Phys.Centre(b))), n = Phys.Aim(b, s.lat, s.lon, 0, 0);
            n = Phys.Norm(Phys.Sub(n, u * Vector3d.Dot(n, u)));      // exactly level, so the tower is drawn plumb
            Vector3d me = v != null ? Phys.Pos(v) : (Vector3d)cam.transform.position;
            double eye = Vector3d.Dot(Phys.Sub(me, o), u), side = Phys.Sub(Phys.Sub(me, o), u * eye).magnitude;
            if (side > ShowWithin && Lift == null && (RailRide.Current == null || RailRide.Current.track != s.Crook)) { if (root != null) Clear(); return; }
            if (root == null || built != s) { Clear(); built = s; root = new GameObject("MegaTower"); }
            root.transform.position = o;
            root.transform.rotation = Quaternion.LookRotation((Vector3)n, (Vector3)u);
            Stack(s);
            double r0 = s.HalfWidth(0), height = s.Built;

            if (s.FootDone && foot == null)
            {
                foot = Put("tower_foot", 0, 0, 0);
                Box(foot, 0, 0.75, 0, 27, 1.5, 27);
                // Blocks under the lift house where the ground falls away, and under each leg.
                Stand(0, 0, 4, s);
                float sc = (float)(r0 / Towers.TopHalfWidth);
                for (int i = 0; i < 6; i++)
                {
                    double a = (30 + 60 * i) * Math.PI / 180, x = r0 * Math.Cos(a), z = r0 * Math.Sin(a);
                    Stand(x, z, sc, s);
                    // A beam along the ground from the lift house out to the leg, so the middle is joined to the frame.
                    GameObject beam = Put("tower_spoke", 16 * Math.Cos(a), LiftDeck, 16 * Math.Sin(a));
                    beam.transform.localRotation = Quaternion.AngleAxis((float)(-a * 180 / Math.PI), new Vector3(0, 1, 0));
                    beam.transform.localScale = new Vector3((float)(r0 - 16), 1, 1);
                    Box(beam, 0.5, -1, 0, 1, 2, 2.4);
                }
                Light(foot, 0, 9, 0, 60, 1.4f, new Color(1f, 0.92f, 0.78f, 1f));
            }
            if (s.PowerDone && power == null)
            {
                double x = 0, z = -(r0 + 40);
                power = Put("station_power", x, Ground(x, z) - s.Floor - 0.5, z);
            }

            // The lattice, in full wherever it is close enough for its members to show.
            double near = Math.Max(0, Math.Min(height, eye));
            int used = 0;
            if (s.FootDone)
                foreach (double[] bay in stack)
                {
                    double h = 20 * bay[1];
                    if (bay[0] >= height) break;
                    double mid = Math.Max(0, bay[0] + h / 2), dy = eye - mid, far = Math.Sqrt(dy * dy + side * side);
                    if (far > h * BayDetail) continue;
                    if (used == bays.Count) { GameObject nb = Put("tower_bay", 0, 0, 0); Hull(nb); bays.Add(nb); }
                    GameObject g = bays[used++];
                    g.SetActive(true);
                    g.transform.localPosition = new Vector3(0, (float)bay[0], 0);
                    g.transform.localScale = new Vector3((float)bay[1], (float)bay[1], (float)bay[1]);
                    // Fades in over the last quarter of the distance, instead of popping in.
                    Fade(g, Math.Max(0, Math.Min(1, (h * BayDetail - far) / (h * BayDetail * 0.25))));
                }
            for (int i = used; i < bays.Count; i++) bays[i].SetActive(false);
            // The lift's guide rails, the same size all the way up, near the camera only: they are thin.
            int ru = 0;
            if (s.FootDone && side < 2000)
                for (double z = Math.Floor((near - 1500) / 20) * 20; z < Math.Min(height, near + 1500); z += 20)
                {
                    if (z < 0) continue;
                    if (ru == rails.Count) rails.Add(Put("tower_rail", 0, 0, 0));
                    rails[ru].SetActive(true); rails[ru++].transform.localPosition = new Vector3(0, (float)z, 0);
                }
            for (int i = ru; i < rails.Count; i++) rails[i].SetActive(false);

            if (s.FootDone && height > 1 && pad == null)
            {
                pad = Put("tower_pad", 0, 0, 0); Light(pad, 0, 6, 0, 70, 1.6f, new Color(1f, 0.92f, 0.78f, 1f));
                // The deck round the lift hole. Not the clamps: a ship wider than the hole stands among them.
                Box(pad, 0, 1, 15.5, 48, 2, 17); Box(pad, 0, 1, -15.5, 48, 2, 17); Box(pad, 15.5, 1, 0, 17, 2, 14); Box(pad, -15.5, 1, 0, 17, 2, 14);
            }
            if (pad != null)
            {
                pad.transform.localPosition = new Vector3(0, (float)height, 0);
                float sc = (float)(s.HalfWidth(height) / Towers.TopHalfWidth);
                pad.transform.localScale = new Vector3(sc, 1, sc);         // under construction it is the working deck at the top
            }
            Legs(s, height, me, o, u);
            crook.Tick(s, me);

            // The lift deck: under the ship while it rides, otherwise parked at the foot or the top.
            if (s.FootDone && deck == null) deck = ElevatorStation.Model("tower_liftdeck");
            if (deck != null)
            {
                TowerLift lift = Lift;
                // At the lift's own deck height, which the ship is placed on: not worked out from the ship, whose root
                // part may be anywhere in it.
                Vector3d at = lift == null ? o + u * LiftDeck : o + u * (lift.Height + TowerLift.Spare);      // up to the ship's lowest point: it is placed with a little spare under it
                if (lift != null && lift.phase == TowerLift.Phase.Clamped) at = o + u * (height + PadDeck);
                deck.transform.position = at;
                deck.transform.rotation = root.transform.rotation;
            }
        }

        /// <summary>
        /// Six legs the full height of the tower, as thin strips that stay at least a pixel or two wide far away.
        /// Up close they sit inside the real legs of the bays and are not seen.
        /// </summary>
        void Legs(TowerSite s, double height, Vector3d me, Vector3d o, Vector3d u)
        {
            if (!s.FootDone || height < 1) { if (legs != null) legs.SetActive(false); return; }
            if (legs == null)
            {
                if (mat == null) mat = new Material(Visuals.LineShader());
                legs = new GameObject("MegaTowerLegs"); legs.layer = 15;
                legs.transform.SetParent(root.transform); legs.transform.localPosition = new Vector3(0, 0, 0); legs.transform.localRotation = Quaternion.identity;
                legMesh = new Mesh();
                legs.AddComponent<MeshFilter>().sharedMesh = legMesh;
                legs.AddComponent<MeshRenderer>().material = mat;
            }
            legs.SetActive(true);
            const int Seg = 24;
            List<Vector3> vs = new List<Vector3>(); List<Color> cs = new List<Color>(); List<int> ts = new List<int>();
            Vector3 e3 = root.transform.InverseTransformPoint((Vector3)me);
            double ex = e3.x, ey = e3.y, ez = e3.z;
            Color c = new Color(0.42f, 0.44f, 0.47f, 1f);      // unlit, so darker than the white paint, to sit with the shaded lattice
            // Unlit lines would glow at night: dim them with the sun, height by height.
            CelestialBody b = s.Body; double sun = Visuals.SunDot(b, o);
            for (int i = 0; i < 6; i++)
            {
                double a = (30 + 60 * i) * Math.PI / 180, dx = Math.Cos(a), dz = Math.Sin(a);
                int first = vs.Count;
                for (int k = 0; k <= Seg; k++)
                {
                    double h = height * k / Seg, r = s.HalfWidth(h), px = dx * r, pz = dz * r;
                    double far = Math.Sqrt((ex - px) * (ex - px) + (ey - h) * (ey - h) + (ez - pz) * (ez - pz));
                    double w = Math.Max(0.85 * r / Towers.TopHalfWidth, far * 0.0006);      // just inside the real leg, or about a pixel
                    vs.Add(new Vector3((float)(px + dz * w), (float)h, (float)(pz - dx * w))); vs.Add(new Vector3((float)(px - dz * w), (float)h, (float)(pz + dx * w)));
                    vs.Add(new Vector3((float)(px - dx * w), (float)h, (float)(pz - dz * w))); vs.Add(new Vector3((float)(px + dx * w), (float)h, (float)(pz + dz * w)));
                    Color lit = Visuals.Dim(c, Visuals.Lit(sun, b.Radius, h));
                    for (int j = 0; j < 4; j++) cs.Add(lit);
                }
                for (int k = 0; k < Seg; k++)
                    for (int j = 0; j < 4; j += 2)
                    {
                        int a0 = first + k * 4 + j, a1 = a0 + 1, b0 = a0 + 4, b1 = b0 + 1;
                        ts.AddRange(new[] { a0, a1, b1, a0, b1, b0, a0, b1, a1, a0, b0, b1 });
                    }
            }
            legMesh.Clear();
            legMesh.vertices = vs.ToArray(); legMesh.colors = cs.ToArray(); legMesh.triangles = ts.ToArray();
            legMesh.RecalculateBounds();
        }

        /// <summary>Blocks stacked from the floor down to the ground, under the lift house or a leg.</summary>
        void Stand(double x, double z, float sc, TowerSite s)
        {
            double g = Ground(x, z) - s.Floor;
            for (int k = 0; k < 40 && -k * 6 * sc > g - 6 * sc; k++)
            {
                GameObject b = Put("tower_shoe", x, -k * 6 * sc, z);
                b.transform.localScale = new Vector3(sc, sc, sc);
                Box(b, 0, -3, 0, 8, 6, 8);
            }
        }

        /// <summary>A solid box for ships to hit, on a piece of the tower, in that piece's own units.</summary>
        static void Box(GameObject on, double x, double y, double z, double w, double h, double d)
        {
            GameObject c = Solids.Make();
            c.transform.SetParent(on.transform); c.transform.localPosition = new Vector3((float)x, (float)y, (float)z);
            c.transform.localRotation = Quaternion.identity; c.transform.localScale = new Vector3(1, 1, 1);
            BoxCollider b = c.AddComponent<BoxCollider>(); b.size = new Vector3((float)w, (float)h, (float)d);
        }

        /// <summary>
        /// A solid frame for ships to hit, shaped like the bay's legs, ring and braces, one mesh shared by every bay and
        /// scaled with it. The lift shaft up the middle stays open.
        /// </summary>
        static void Hull(GameObject bay)
        {
            if (bayHull == null)
            {
                List<Vector3> v = new List<Vector3>(); List<int> t = new List<int>();
                Func<double, double, double, Vector3> P = (a, r, y) => new Vector3((float)(r * Math.Cos(a)), (float)y, (float)(r * Math.Sin(a)));
                for (int i = 0; i < 6; i++)
                {
                    double a = (30 + 60 * i) * Math.PI / 180, a2 = (90 + 60 * i) * Math.PI / 180, r1 = 20 * BayK;
                    Bar(v, t, P(a, 20, 0), P(a, r1, 20), 0.9);
                    Bar(v, t, P(a, 20, 0), P(a2, 20, 0), 0.45);
                    Bar(v, t, P(a, 20, 0), P(a2, r1, 20), 0.3); Bar(v, t, P(a2, 20, 0), P(a, r1, 20), 0.3);
                }
                bayHull = new Mesh(); bayHull.vertices = v.ToArray(); bayHull.triangles = t.ToArray(); bayHull.RecalculateBounds();
            }
            GameObject c = Solids.Make();
            c.transform.SetParent(bay.transform); c.transform.localPosition = new Vector3(0, 0, 0); c.transform.localRotation = Quaternion.identity; c.transform.localScale = new Vector3(1, 1, 1);
            c.AddComponent<MeshCollider>().sharedMesh = bayHull;
        }

        /// <summary>A square bar from one point to another, half-width w, as eight corners and twelve triangles.</summary>
        static void Bar(List<Vector3> v, List<int> t, Vector3 p, Vector3 q, double w)
        {
            double dx = q.x - p.x, dy = q.y - p.y, dz = q.z - p.z, l = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            dx /= l; dy /= l; dz /= l;
            double ax = Math.Abs(dy) < 0.9 ? 0 : 1, ay = Math.Abs(dy) < 0.9 ? 1 : 0;      // any direction not along the bar
            double ux = ay * dz, uy = -ax * dz, uz = ax * dy - ay * dx, ul = Math.Sqrt(ux * ux + uy * uy + uz * uz);
            ux /= ul; uy /= ul; uz /= ul;
            double vx = dy * uz - dz * uy, vy = dz * ux - dx * uz, vz = dx * uy - dy * ux;
            int s = v.Count;
            foreach (Vector3 e in new[] { p, q })
                for (int k = 0; k < 4; k++)
                {
                    double su = (k & 1) == 0 ? -w : w, sv = (k & 2) == 0 ? -w : w;
                    v.Add(new Vector3((float)(e.x + ux * su + vx * sv), (float)(e.y + uy * su + vy * sv), (float)(e.z + uz * su + vz * sv)));
                }
            int[] f = { 0, 1, 3, 0, 3, 2, 4, 6, 7, 4, 7, 5, 0, 4, 5, 0, 5, 1, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 5, 7, 1, 7, 3 };
            foreach (int i in f) t.Add(s + i);
        }

        /// <summary>See-through by this much, 0 to 1, through the shader's own opacity setting.</summary>
        void Fade(GameObject g, double alpha)
        {
            Renderer[] rs;
            if (!looks.TryGetValue(g, out rs)) looks[g] = rs = g.transform.GetComponentsInChildren<Renderer>();
            if (fade == null) fade = new MaterialPropertyBlock();
            fade.SetFloat("_Opacity", (float)alpha);
            foreach (Renderer r in rs) if (r != null) r.SetPropertyBlock(fade);
        }

        /// <summary>Ground height above datum at metres east and north of the tower's middle.</summary>
        double Ground(double east, double north)
        {
            CelestialBody b = Site.Body; double la, lo;
            double d = Math.Sqrt(east * east + north * north), bearing = Math.Atan2(east, north) * 180 / Math.PI;
            ShotMath.Walk(Site.lat, Site.lon, bearing, d / b.Radius, out la, out lo);
            return Phys.Terrain(b, la, lo);
        }

        static Light Light(GameObject on, float x, float y, float z, float range, float power, Color c)
        {
            GameObject lamp = new GameObject("MegaLight");
            lamp.transform.SetParent(on.transform); lamp.transform.localPosition = new Vector3(x, y, z);
            Light l = lamp.AddComponent<Light>();
            l.type = LightType.Point; l.range = range; l.intensity = power; l.color = c;
            return l;
        }

        /// <summary>The flattest place to set a ship down beside the tower, clear of its legs and the power plant.</summary>
        public static void Parking(TowerSite s, out double lat, out double lon)
        {
            CelestialBody b = s.Body; double best = double.MaxValue, r0 = s.HalfWidth(0); lat = s.lat; lon = s.lon;
            for (double d = r0 + 60; d <= r0 + 400; d += 40)
                for (double a = 0; a < 360; a += 30)
                {
                    if (Math.Abs(a - 180) < 31) continue;       // the power plant is to the south
                    double la, ln; ShotMath.Walk(s.lat, s.lon, a, d / b.Radius, out la, out ln);
                    double q = Survey.Spread(b, la, ln, 12) + d / 1000;
                    if (q < best) { best = q; lat = la; lon = ln; }
                }
        }
    }
}
