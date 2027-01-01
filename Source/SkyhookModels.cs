using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// The skyhook's hub station and the trunnion yoke on its tip, drawn up close in flight.
    ///
    /// The yoke is a fork: two arms from a crown on the cable down to a pin each side of the ship, at its centre of mass.
    /// It hangs open over the ship waiting on the pad, its pins coming down to the ship's middle as the tip arrives; when
    /// it catches, the arms close in until the pins meet the hull and lock. The ship then hangs on the pins and keeps the
    /// attitude it had on the pad, as a ship pivoted at its centre of mass would, while the fork swings round it with the
    /// cable. (Turning the ship itself while it was held on rails broke every joint in it when it was let go.)
    /// </summary>
    public static class HookModels
    {
        class Yoke { public GameObject root; public Transform armL, armR, pinL, pinR, crown, socket; public LineRenderer[] puffs; }
        static Material puffMat;
        /// <summary>Seconds before the catch the yoke's thrusters start trimming it in, and after it, while it draws the ship in.</summary>
        public const double PuffBefore = 12, PuffAfter = 10;
        class Hub { public GameObject root; public GameObject flame; public Transform reel; }
        static readonly Dictionary<Skyhook, Yoke> yokes = new Dictionary<Skyhook, Yoke>();
        static readonly Dictionary<Skyhook, Hub> hubs = new Dictionary<Skyhook, Hub>();
        static bool broken;
        public const double ShowWithin = 60000, Clearance = 1.5, Open = 1.2, Grip = 0.15, Into = 0.25, Clunk = 0.25, CloseSeconds = 1.2, ModelArm = 6, ModelHalf = 2.5;     // the model is built with 6 m arms and a 5 m crown

        /// <summary>How the ship stands against a point and an up direction: its top above it, and its widest reach from the line up through it.</summary>
        /// <summary>
        /// How far the hull reaches out from at along the pin axis, at the pins' level: the nearer side, or NaN if it cannot
        /// tell. A part counts if it spans the pins' level up the cable; of its points, those lying out along the axis count.
        /// </summary>
        public static double Hull(Vessel v, Vector3d at, Vector3d up, Vector3d axis)
        {
            Vector3d fw = Phys.Cross(axis, up);
            double plus = 0, minus = 0;
            var pts = new System.Collections.Generic.List<Vector3d>();
            foreach (Part p in v.parts)
                foreach (MeshFilter f in p.GetComponentsInChildren<MeshFilter>())
                {
                    Mesh m = f.sharedMesh; Renderer rr = f.GetComponent<Renderer>();
                    if (m == null || rr == null || !rr.enabled || !f.gameObject.activeInHierarchy || f.gameObject.layer != 0) continue;
                    Transform q = f.transform;
                    if (!m.isReadable)
                    {
                        // Only its box is known: the box's reach along the pin axis, if the pins' line passes through it.
                        Bounds bb = m.bounds;
                        Vector3d c = Phys.Sub((Vector3d)q.TransformPoint(bb.center), at);
                        Vector3d ex = (Vector3d)q.TransformVector(new Vector3(bb.extents.x, 0, 0)), ey = (Vector3d)q.TransformVector(new Vector3(0, bb.extents.y, 0)), ez = (Vector3d)q.TransformVector(new Vector3(0, 0, bb.extents.z));
                        Func<Vector3d, double> reach = d => Math.Abs(Vector3d.Dot(ex, d)) + Math.Abs(Vector3d.Dot(ey, d)) + Math.Abs(Vector3d.Dot(ez, d));
                        if (Math.Abs(Vector3d.Dot(c, up)) > reach(up) || Math.Abs(Vector3d.Dot(c, fw)) > reach(fw)) continue;
                        double ca = Vector3d.Dot(c, axis), ra = reach(axis);
                        plus = Math.Max(plus, ca + ra); minus = Math.Max(minus, ra - ca);
                        continue;
                    }
                    pts.Clear();
                    foreach (Vector3 k in m.vertices) pts.Add(q.TransformPoint(k));
                    double lo = double.MaxValue, hi = double.MinValue;
                    foreach (Vector3d w in pts) { double hh = Vector3d.Dot(Phys.Sub(w, at), up); lo = Math.Min(lo, hh); hi = Math.Max(hi, hh); }
                    if (lo > 0.2 || hi < -0.2) continue;                  // not at the pins' level
                    foreach (Vector3d w in pts)
                    {
                        Vector3d d = Phys.Sub(w, at);
                        double a = Vector3d.Dot(d, axis), side = Math.Abs(Vector3d.Dot(d, fw));
                        if (side > 0.35 * Math.Abs(a) + 0.25) continue;     // off to the side of the pin's line
                        if (a > 0) plus = Math.Max(plus, a); else minus = Math.Max(minus, -a);
                    }
                }
            if (plus <= 0 && minus <= 0) return double.NaN;
            return plus <= 0 ? minus : minus <= 0 ? plus : Math.Min(plus, minus);
        }

        /// <summary>The axis the yoke's pins lie along: square to the hub's orbit.</summary>
        public static Vector3d PinAxis(Skyhook h, double ut)
        {
            Vector3d centre = Phys.Centre(h.Body), hub = h.HubAt(ut);
            return Phys.Norm(Phys.Cross(Phys.Sub(hub, centre), h.HubVelocity(ut)));
        }

        /// <summary>How far the ship reaches below this point, down the cable: where it would stand on the tip.</summary>
        public static double Below(Vessel v, Vector3d at, Vector3d up)
        {
            double low = 1;
            foreach (Part p in v.parts) low = Math.Max(low, -Vector3d.Dot(Phys.Sub((Vector3d)p.transform.position, at), up) + 0.6);
            return low;
        }

        public static void Measure(Vessel v, Vector3d at, Vector3d up, out double top, out double radius)
        {
            top = 2; radius = 1;
            foreach (Part p in v.parts)
            {
                Vector3d d = Phys.Sub((Vector3d)p.transform.position, at);
                double h = Vector3d.Dot(d, up), r = Phys.Sub(d, up * h).magnitude;
                top = Math.Max(top, h + 0.6); radius = Math.Max(radius, r + 0.6);
            }
        }

        /// <summary>
        /// The yoke at ut: how far up the cable from the tip its pins are (the ship's centre of mass), how long its arms
        /// are, and how far out each pin is from the middle. Remembers the last ship, so it does not jump when one is let go.
        /// </summary>
        public static void Pose(Skyhook h, double ut, out double pins, out double arms, out double spread)
        {
            HookRide ride = HookRide.Current != null && HookRide.Current.hook == h ? HookRide.Current : null;
            Vessel v = FlightGlobals.ActiveVessel;
            bool waiting = ride == null && v != null && (Skyhooks.Waiting(v) == h || RailCoast.HookOf(v) == h);
            if (waiting && h.rail)
            {
                // Over a ship thrown up off the rail: sized to it as it will stand on the tip.
                Vector3d up = Phys.Norm(Phys.Sub(h.HubAt(ut), h.TipAt(ut))), com = HookRide.Com(v);
                double top, radius;
                Measure(v, com, up, out top, out radius);
                h.clawAlong = Below(v, com, up); h.clawTop = top; h.clawRadius = radius; h.clawHull = Hull(v, com, up, PinAxis(h, ut));
            }
            else if (waiting)
            {
                // Over the ship on the pad: measured from the pad, straight up from the world's centre.
                TowerSite t = h.Tower;
                if (t != null)
                {
                    CelestialBody b = h.Body;
                    Vector3d pad = b.GetWorldSurfacePosition(t.lat, t.lon, TowerLift.TopDeck(t) - b.Radius), up = Phys.Norm(Phys.Sub(pad, Phys.Centre(b)));
                    Vector3d com = HookRide.Com(v);
                    double along = Vector3d.Dot(Phys.Sub(com, pad), up), top, radius;
                    Measure(v, com, up, out top, out radius);
                    h.clawAlong = along; h.clawTop = top; h.clawRadius = radius; h.clawHull = Hull(v, com, up, PinAxis(h, ut));
                }
            }
            pins = h.clawAlong;
            arms = h.clawTop + Clearance;
            // Shut, the pins sink a little into the hull (they have no colliders), so they are seen to hold it.
            double shut = double.IsNaN(h.clawHull) ? h.clawRadius + Grip : Math.Max(0.3, h.clawHull - Into), open = h.clawRadius + Open;
            spread = open;
            if (ride != null || (!double.IsNaN(h.grabUT) && (double.IsNaN(h.releaseUT) || h.releaseUT < h.grabUT)))
            {
                // Already shut as it takes the ship: a little bounce as the pins lock.
                double since = ut - h.grabUT;
                spread = shut - (since >= 0 && since < 0.35 ? Math.Sin(since / 0.35 * Math.PI) * Clunk : 0);
            }
            else if (waiting)
            {
                // The arms swing in during the last moments before the tip arrives, so the pins meet the hull as it catches.
                double before = h.NextPass(ut) - ut - Skyhooks.Early;
                double p = Math.Max(0, Math.Min(1, 1 - before / CloseSeconds));
                double ease = p * p * (3 - 2 * p);
                spread = open - (open - shut) * ease;
            }
            else if (!double.IsNaN(h.releaseUT) && ut - h.releaseUT < 0.6)
            {
                double p = (ut - h.releaseUT) / 0.6;
                spread = shut + (open - shut) * (1 - (1 - p) * (1 - p));          // swings open
            }
        }

        // ---- drawing ----

        public static void Draw(Skyhook h, bool show, Vector3d eye)
        {
            if (broken) return;
            try { DrawHub(h, show, eye); DrawYoke(h, show, eye); }
            catch (Exception e) { broken = true; Debug.LogError("[Megastructures] Skyhook models switched off."); Debug.LogException(e); Hide(); }
        }

        static void DrawHub(Skyhook h, bool show, Vector3d eye)
        {
            double ut = Planetarium.GetUniversalTime();
            Vector3d at = h.HubAt(ut);
            Hub m;
            bool want = show && (h.core + h.power + h.reel > 0) && Phys.Sub(at, eye).magnitude < ShowWithin;
            if (!hubs.TryGetValue(h, out m) || m == null || m.root == null)
            {
                if (!want) return;
                m = new Hub { root = ElevatorStation.Model("hook_hub") };
                foreach (Transform t in m.root.GetComponentsInChildren<Transform>(true)) { if (t.name == "flame") m.flame = t.gameObject; if (t.name == "reel") m.reel = t; }
                hubs[h] = m;
            }
            m.root.SetActive(want);
            if (!want) return;
            CelestialBody b = h.Body;
            Vector3d up = Phys.Norm(Phys.Sub(at, Phys.Centre(b))), vel = h.HubVelocity(ut);
            Vector3d fw = Phys.Norm(Phys.Sub(vel, up * Vector3d.Dot(vel, up)));
            m.root.transform.position = (Vector3)at;
            m.root.transform.rotation = Quaternion.LookRotation((Vector3)fw, (Vector3)up);
            if (m.flame != null) m.flame.SetActive(!double.IsNaN(h.boostUT) && ut - h.boostUT < 20);
            if (m.reel != null)
            {
                // The reel turns with the cable, so it always leaves the fairlead pointing at the tip. The rest of the
                // station, north and south of it, holds still.
                Vector3d along = h.Spinning ? Phys.Sub(h.TipAt(ut), at) : up * -1.0;
                Vector3 local = Quaternion.Inverse(m.root.transform.rotation) * (Vector3)along;
                local.x = 0;                                                       // in the orbit plane only
                Vector3 rest = new Vector3(0, -1, 0);
                m.reel.localRotation = Vector3d.Dot((Vector3d)local, (Vector3d)rest) < -0.999 * ((Vector3d)local).magnitude
                    ? Quaternion.AngleAxis(180, new Vector3(1, 0, 0)) : Quaternion.FromToRotation(rest, local);
            }
        }

        static void DrawYoke(Skyhook h, bool show, Vector3d eye)
        {
            double ut = Planetarium.GetUniversalTime();
            Yoke m;
            Vector3d tip = h.TipAt(ut);
            bool want = show && h.Spinning && Phys.Sub(tip, eye).magnitude < ShowWithin;
            if (!yokes.TryGetValue(h, out m) || m == null || m.root == null)
            {
                if (!want) return;
                m = new Yoke { root = ElevatorStation.Model("hook_yoke") };
                foreach (Transform t in m.root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "arm_l") m.armL = t; if (t.name == "arm_r") m.armR = t;
                    if (t.name == "pin_l") m.pinL = t; if (t.name == "pin_r") m.pinR = t;
                    if (t.name == "crown") m.crown = t; if (t.name == "socket") m.socket = t;
                }
                yokes[h] = m;
            }
            m.root.SetActive(want);
            if (!want) return;
            double pins, arms, spread; Pose(h, ut, out pins, out arms, out spread);
            Vector3d up = Phys.Norm(Phys.Sub(h.HubAt(ut), tip));
            m.root.transform.position = (Vector3)(tip + up * pins);
            m.root.transform.rotation = YokeTurn(h, ut);
            // Only the arms stretch, along their length, and the crown, across; the pins and the socket keep their shape.
            // The whole yoke is made smaller for a small ship and bigger for a big one, so it does not dwarf a little capsule.
            float k = (float)Math.Max(0.45, Math.Min(2.5, h.clawRadius / ModelHalf));
            m.root.transform.localScale = new Vector3(k, k, k);
            float L = (float)arms / k, w = (float)spread / k, along = L / (float)ModelArm, across = w / (float)ModelHalf;
            if (m.armL != null) { m.armL.localPosition = new Vector3(-w, 0, 0); m.armL.localScale = new Vector3(1, along, 1); }
            if (m.armR != null) { m.armR.localPosition = new Vector3(w, 0, 0); m.armR.localScale = new Vector3(1, along, 1); }
            if (m.pinL != null) m.pinL.localPosition = new Vector3(-w, 0, 0);
            if (m.pinR != null) m.pinR.localPosition = new Vector3(w, 0, 0);
            if (m.crown != null) { m.crown.localPosition = new Vector3(0, L, 0); m.crown.localScale = new Vector3(across, 1, 1); }
            if (m.socket != null) m.socket.localPosition = new Vector3(0, L, 0);
            Puffs(h, m, ut, w, L);
        }

        /// <summary>
        /// Thruster puffs from the ends of the crown, fired against the way the yoke is steering: on the way in, the jets
        /// that would close the gap to the ship and match its motion by the moment of the catch; while it draws the ship
        /// in, the jets that hold it against the pull, blowing towards the ship. Short, flickering white jets.
        /// </summary>
        static void Puffs(Skyhook h, Yoke m, double ut, float w, float L)
        {
            Vector3d steer;         // the way the exhaust goes, in the world, scaled 0 to 1
            bool on = Steer(h, ut, out steer);
            if (m.puffs == null)
            {
                if (!on) return;
                if (puffMat == null) puffMat = new Material(Visuals.LineShader());
                m.puffs = new LineRenderer[JetWay.Length];
                for (int i = 0; i < m.puffs.Length; i++)
                {
                    GameObject g = new GameObject("MegaYokePuff"); g.layer = 15;
                    g.transform.SetParent(m.root.transform, false);
                    LineRenderer l = g.AddComponent<LineRenderer>();
                    l.material = puffMat; l.useWorldSpace = false; l.positionCount = 2;
                    l.startColor = new Color(1, 1, 1, 0.75f); l.endColor = new Color(0.85f, 0.9f, 1, 0f);
                    l.startWidth = 0.35f; l.endWidth = 0.05f;
                    m.puffs[i] = l;
                }
            }
            // The exhaust's way in the yoke's own terms.
            Vector3 local = Quaternion.Inverse(m.root.transform.rotation) * (Vector3)steer;
            double t = Time.realtimeSinceStartup;
            for (int i = 0; i < m.puffs.Length; i++)
            {
                LineRenderer l = m.puffs[i];
                Vector3 way = JetWay[i];
                double push = on ? way.x * local.x + way.y * local.y + way.z * local.z : 0;
                bool fire = push > 0.25 && Math.Sin(t * (7.1 + i * 1.3) + i * 2.1) > -0.6;      // a little stutter, as RCS does
                l.gameObject.SetActive(fire);
                if (!fire) continue;
                Vector3 from = new Vector3(JetEnd[i] * w, L, 0);
                float len = (float)((0.5 + 1.5 * Math.Min(1, push)) * (0.85 + 0.15 * Math.Sin(t * 31 + i)));
                l.SetPosition(0, from); l.SetPosition(1, from + way * len);
            }
        }

        // Each end of the crown has five jets: outwards, up and down the cable, fore and aft.
        static readonly Vector3[] JetWay = { new Vector3(-1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, -1, 0), new Vector3(0, 0, 1), new Vector3(0, 0, -1),
                                             new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, -1, 0), new Vector3(0, 0, 1), new Vector3(0, 0, -1) };
        static readonly float[] JetEnd = { -1, -1, -1, -1, -1, 1, 1, 1, 1, 1 };

        /// <summary>Which way the yoke's exhaust should blow now, or false if its thrusters are quiet.</summary>
        public static bool Steer(Skyhook h, double ut, out Vector3d exhaust)
        {
            exhaust = new Vector3d(0, 0, 0);
            Vessel v = FlightGlobals.ActiveVessel;
            HookRide ride = HookRide.Current != null && HookRide.Current.hook == h ? HookRide.Current : null;
            if (ride != null)
            {
                if (ut - h.grabUT >= PuffAfter) return false;
                Vector3d off = ride.Offset(ut);
                if (off.magnitude < 0.05) return false;
                exhaust = Phys.Norm(off) * Math.Min(1, off.magnitude / 2);      // held against the pull: blowing towards the ship
                return true;
            }
            if (v == null || (Skyhooks.Waiting(v) != h && RailCoast.HookOf(v) != h)) return false;
            double left = h.NextPass(ut) - Skyhooks.Early - ut;
            if (left > PuffBefore || left < 0.05) return false;
            // The push that would bring the yoke onto the ship, moving with it, just as the time runs out.
            Vector3d yoke = h.TipAt(ut) + Phys.Norm(Phys.Sub(h.HubAt(ut), h.TipAt(ut))) * h.clawAlong;
            Vector3d gap = Phys.Sub(HookRide.Com(v), yoke), closing = Phys.Sub(Phys.OrbitVel(v.orbit, ut), h.TipVelocity(ut));
            double T = Math.Max(left, 0.5);
            Vector3d push = gap * (6 / (T * T)) + closing * (4 / T);
            if (push.magnitude < 0.05) return false;
            exhaust = Phys.Norm(push) * (-Math.Min(1, push.magnitude / 20));
            return true;
        }

        /// <summary>Metres from the middle of the reel to where the cable leaves its fairlead.</summary>
        public const double FairleadRadius = 5.6;

        /// <summary>Where the cable leaves the reel: on its rim, in the orbit plane, facing the tip.</summary>
        public static Vector3d Fairlead(Skyhook h, double ut)
        {
            Vector3d hub = h.HubAt(ut), centre = Phys.Centre(h.Body);
            Vector3d axis = Phys.Norm(Phys.Cross(Phys.Sub(hub, centre), h.HubVelocity(ut)));
            Vector3d d = h.Spinning ? Phys.Sub(h.TipAt(ut), hub) : Phys.Sub(centre, hub);
            Vector3d flat = Phys.Sub(d, axis * Vector3d.Dot(d, axis));
            return hub + Phys.Norm(flat) * FairleadRadius;
        }

        /// <summary>
        /// The yoke's facing: up the cable, with its pins along the axis the hook turns about (square to the orbit), so
        /// it swings round them. Taken from the hub's orbit, not the tip's motion, which tilted the pins in game.
        /// </summary>
        public static Quaternion YokeTurn(Skyhook h, double ut)
        {
            Vector3d hub = h.HubAt(ut), tip = h.TipAt(ut), centre = Phys.Centre(h.Body);
            Vector3d up = Phys.Norm(Phys.Sub(hub, tip));
            Vector3d axis = Phys.Norm(Phys.Cross(Phys.Sub(hub, centre), h.HubVelocity(ut)));
            Vector3d fw = Phys.Norm(Phys.Cross(axis, up));          // LookRotation puts x at up x forward, which is then the axis
            return Quaternion.LookRotation((Vector3)fw, (Vector3)up);
        }

        /// <summary>How far up the cable from its tip the yoke's crown is, so the drawn cable ends there.</summary>
        public static double Lift(Skyhook h) { double p, a, s; Pose(h, Planetarium.GetUniversalTime(), out p, out a, out s); return p + a + 0.5; }

        public static void Hide()
        {
            foreach (Yoke c in yokes.Values) if (c != null && c.root != null) c.root.SetActive(false);
            foreach (Hub b in hubs.Values) if (b != null && b.root != null) b.root.SetActive(false);
        }

        /// <summary>Leaving the scene or the skyhook is gone: throw the models away.</summary>
        public static void Forget(Skyhook only = null)
        {
            foreach (Skyhook h in new List<Skyhook>(yokes.Keys)) if (only == null || h == only) { if (yokes[h] != null && yokes[h].root != null) UnityEngine.Object.Destroy(yokes[h].root); yokes.Remove(h); }
            foreach (Skyhook h in new List<Skyhook>(hubs.Keys)) if (only == null || h == only) { if (hubs[h] != null && hubs[h].root != null) UnityEngine.Object.Destroy(hubs[h].root); hubs.Remove(h); }
        }
    }
}
