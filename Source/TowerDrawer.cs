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
        public const double LiftDeck = 1.5, PadDeck = 2, ShowWithin = 250000;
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
        readonly List<double[]> stack = new List<double[]>();    // bottom height and scale of every bay
        TowerSite built; double stackFor = -1; int errors;

        void OnDestroy() { Clear(); }

        void Clear()
        {
            if (root != null) Destroy(root);
            if (deck != null) Destroy(deck);
            root = foot = pad = deck = power = legs = null; legMesh = null;
            bays.Clear(); rails.Clear(); stack.Clear(); stackFor = -1;
        }

        void LateUpdate()
        {
            if (errors > 3) return;
            try { Tick(); }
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
            TowerSite s = MegaScenario.Instance == null ? null : Site;
            // In flight, seen from the ship; at the Space Center, from its camera, so it stands on the skyline there too.
            Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            bool ksc = HighLogic.LoadedScene == GameScenes.SPACECENTER;
            Camera cam = ksc ? Camera.main : null;
            bool here = s != null && s.Body != null && (v != null ? v.mainBody == s.Body : cam != null && s.Body.isHomeWorld);
            if (!here) { if (root != null) Clear(); return; }
            CelestialBody b = s.Body;
            Vector3d o = b.GetWorldSurfacePosition(s.lat, s.lon, s.Floor), u = Phys.Norm(Phys.Sub(o, Phys.Centre(b))), n = Phys.Aim(b, s.lat, s.lon, 0, 0);
            Vector3d me = v != null ? Phys.Pos(v) : (Vector3d)cam.transform.position;
            double eye = Vector3d.Dot(Phys.Sub(me, o), u), side = Phys.Sub(Phys.Sub(me, o), u * eye).magnitude;
            if (side > ShowWithin && Lift == null) { if (root != null) Clear(); return; }
            if (root == null || built != s) { Clear(); built = s; root = new GameObject("MegaTower"); }
            root.transform.position = o;
            root.transform.rotation = Quaternion.LookRotation((Vector3)n, (Vector3)u);
            Stack(s);
            double r0 = s.HalfWidth(0), height = s.Built;

            if (s.FootDone && foot == null)
            {
                foot = Put("tower_foot", 0, 0, 0);
                for (int i = 0; i < 6; i++)
                {
                    double a = (30 + 60 * i) * Math.PI / 180, x = r0 * Math.Cos(a), z = r0 * Math.Sin(a);
                    double g = Ground(x, z) - s.Floor;
                    float sc = (float)(r0 / Towers.TopHalfWidth);
                    for (int k = 0; k < 12 && -k * 6 * sc > g - 6 * sc; k++)       // shoes stacked down to the ground under each leg
                        Put("tower_shoe", x, -k * 6 * sc, z).transform.localScale = new Vector3(sc, sc, sc);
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
                    if (used == bays.Count) bays.Add(Put("tower_bay", 0, 0, 0));
                    GameObject g = bays[used++];
                    g.SetActive(true);
                    g.transform.localPosition = new Vector3(0, (float)bay[0], 0);
                    g.transform.localScale = new Vector3((float)bay[1], (float)bay[1], (float)bay[1]);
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

            if (s.FootDone && height > 1 && pad == null) { pad = Put("tower_pad", 0, 0, 0); Light(pad, 0, 6, 0, 70, 1.6f, new Color(1f, 0.92f, 0.78f, 1f)); }
            if (pad != null)
            {
                pad.transform.localPosition = new Vector3(0, (float)height, 0);
                float sc = (float)(s.HalfWidth(height) / Towers.TopHalfWidth);
                pad.transform.localScale = new Vector3(sc, 1, sc);         // under construction it is the working deck at the top
            }
            Legs(s, height, me, o, u);

            // The lift deck: under the ship while it rides, otherwise parked at the foot or the top.
            if (s.FootDone && deck == null) deck = ElevatorStation.Model("tower_liftdeck");
            if (deck != null)
            {
                TowerLift lift = Lift;
                Vector3d at = lift == null ? o + u * LiftDeck : (Vector3d)lift.transform.position + u * (lift.Bottom + 0.15);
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
            Color c = new Color(0.8f, 0.82f, 0.85f, 1f);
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
                    for (int j = 0; j < 4; j++) cs.Add(c);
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
