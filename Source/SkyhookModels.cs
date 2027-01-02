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
        class Yoke { public GameObject root; public Transform armL, armR, pinL, pinR, crown, socket, rodL, rodR; public LineRenderer[] puffs; }
        /// <summary>The rods start this far in from the pin (model metres), stop this short of the middle, and shoot in over the last RodSeconds before the catch.</summary>
        public const float RodStart = 0.45f, RodGap = 0.1f;
        public const double RodSeconds = 0.3;
        static Material puffMat;
        /// <summary>Seconds before the catch the yoke's thrusters start trimming it in, and after it, while it draws the ship in.</summary>
        public const double PuffBefore = 12, PuffAfter = 10;
        class Hub { public GameObject root; public GameObject flame; public Transform reel; }
        static readonly Dictionary<Skyhook, Yoke> yokes = new Dictionary<Skyhook, Yoke>();
        static readonly Dictionary<Skyhook, Hub> hubs = new Dictionary<Skyhook, Hub>();
        static bool broken;
        public const double ShowWithin = 60000, Clearance = 1.5, Open = 1.2, Grip = 0.15, Clunk = 0.25, CloseSeconds = 1.2, ModelArm = 6, ModelHalf = 2.5;     // the model is built with 6 m arms and a 5 m crown

        /// <summary>How the ship stands against a point and an up direction: its top above it, and its widest reach from the line up through it.</summary>
        /// <summary>How far the ship reaches below this point, down the cable: where it would stand on the tip.</summary>
        public static double Below(Vessel v, Vector3d at, Vector3d up)
        {
            double low = 1;
            foreach (Part p in v.parts) low = Math.Max(low, -Vector3d.Dot(Phys.Sub((Vector3d)p.transform.position, at), up) + 0.6);
            return low;
        }

        public static void Measure(Vessel v, Vector3d at, Vector3d up, Vector3d axis, out double top, out double radius)
        {
            // radius: how far the ship reaches out towards the pins, along their axis. A ship lying the other way, along
            // its swing, does not spread the arms, so the yoke keeps its slim look round any ship.
            // top: how far the arms must reach past the pins. The ship keeps its attitude while the yoke swings round it
            // on the pins, so the crown must clear every part whichever way the ship ends up turned: the farthest part
            // from the pin axis, and never less than 3/4 of the ship's longest size.
            top = 2; radius = 1;
            List<Vector3d> ps = new List<Vector3d>();
            foreach (Part p in v.parts)
            {
                Vector3d d = Phys.Sub((Vector3d)p.transform.position, at);
                double h = Vector3d.Dot(d, up), r = Math.Abs(Vector3d.Dot(d, axis));
                double round = Phys.Sub(d, axis * Vector3d.Dot(d, axis)).magnitude;
                top = Math.Max(top, Math.Max(h, round) + 0.6); radius = Math.Max(radius, r + 0.6);
                ps.Add(d);
            }
            double longest = 0;
            for (int i = 0; i < ps.Count; i++) for (int j = i + 1; j < ps.Count; j++) longest = Math.Max(longest, Phys.Sub(ps[i], ps[j]).magnitude);
            top = Math.Max(top, SwingShare * (longest + 1.2));
        }

        /// <summary>The yoke's arms are at least this share of the ship's longest size, so it never clips the ship as it swings.</summary>
        public const double SwingShare = 0.75;

        /// <summary>The two catches: from the tower's pad, the tip coming straight down onto a ship standing still; and off the launch rail, meeting a ship at the top of its arc. Everything that looks or acts differently between them asks this.</summary>
        public enum CatchKind { Pad, Rail }
        public static CatchKind Kind(Skyhook h) { return h.rail ? CatchKind.Rail : CatchKind.Pad; }

        /// <summary>
        /// Where the yoke is drawn: the tip, except around a catch. The tip itself comes down onto the ship from above, and
        /// the yoke would pass through it, so in the last ApproachBlend seconds it is drawn easing over to come in level
        /// from behind the ship, along its way, open face first, slowing to meet it just as it catches. While it draws the
        /// ship in afterwards it is drawn round the ship, so both go to the tip together. Only the drawing: the catch is
        /// where it always was.
        /// </summary>
        public static Vector3d DrawnTip(Skyhook h, double ut)
        {
            Vector3d tip = h.TipAt(ut);
            HookRide ride = HookRide.Current != null && HookRide.Current.hook == h ? HookRide.Current : null;
            if (ride != null) return tip + ride.Offset(ut);
            // The pad catch comes straight down, as the tip does: only the rail catch is drawn coming in from behind.
            if (Kind(h) != CatchKind.Rail) return tip;
            Vessel v = FlightGlobals.ActiveVessel;
            if (v == null || RailCoast.HookOf(v) != h) return tip;
            double left = h.NextPass(ut) - Skyhooks.Early - ut;
            if (left > ApproachBlend || left < 0) return tip;
            Vector3d up = Phys.Norm(Phys.Sub(h.HubAt(ut), tip)), fw = Phys.Norm(Phys.Cross(PinAxis(h, ut), up));
            Vector3d path = Phys.Sub(Phys.Sub(HookRide.Com(v), up * h.clawAlong), fw * (ApproachRate * left * left));
            double p = Math.Max(0, Math.Min(1, (ApproachBlend - left) / (ApproachBlend - ApproachFollow))), w = p * p * (3 - 2 * p);
            return tip + Phys.Sub(path, tip) * w;
        }
        /// <summary>Seconds before the catch the drawn yoke starts easing over, and by when it is on its level run in from behind; the run's slowing, m/s².</summary>
        public const double ApproachBlend = 14, ApproachFollow = 7, ApproachRate = 0.8;

        /// <summary>The axis the yoke's pins lie along: square to the hub's orbit.</summary>
        public static Vector3d PinAxis(Skyhook h, double ut)
        {
            return Phys.Norm(Phys.Cross(Phys.Sub(h.HubAt(ut), Phys.Centre(h.Body)), h.HubVelocity(ut)));
        }

        /// <summary>
        /// The yoke at ut: how far up the cable from the tip its pins are (the ship's centre of mass), how long its arms
        /// are, and how far out each pin is from the middle. Remembers the last ship, so it does not jump when one is let go.
        /// </summary>
        public static void Pose(Skyhook h, double ut, out double pins, out double arms, out double spread) { double r; Pose(h, ut, out pins, out arms, out spread, out r); }

        /// <summary>... and reach: how far the locking rods have run in from the pins to the middle, 0 to 1.</summary>
        public static void Pose(Skyhook h, double ut, out double pins, out double arms, out double spread, out double reach)
        {
            HookRide ride = HookRide.Current != null && HookRide.Current.hook == h ? HookRide.Current : null;
            Vessel v = FlightGlobals.ActiveVessel;
            bool waiting = ride == null && v != null && (Skyhooks.Waiting(v) == h || RailCoast.HookOf(v) == h);
            if (waiting && h.rail)
            {
                // Over a ship thrown up off the rail: sized to it as it will stand on the tip.
                Vector3d up = Phys.Norm(Phys.Sub(h.HubAt(ut), h.TipAt(ut))), com = HookRide.Com(v);
                double top, radius;
                Measure(v, com, up, PinAxis(h, ut), out top, out radius);
                h.clawAlong = Below(v, com, up); h.clawTop = top; h.clawRadius = radius;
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
                    Measure(v, com, up, PinAxis(h, ut), out top, out radius);
                    h.clawAlong = along; h.clawTop = top; h.clawRadius = radius;
                }
            }
            pins = h.clawAlong;
            arms = h.clawTop + Clearance;
            double shut = h.clawRadius + Grip, open = h.clawRadius + Open;
            spread = open; reach = 0;
            if (ride != null || (!double.IsNaN(h.grabUT) && (double.IsNaN(h.releaseUT) || h.releaseUT < h.grabUT)))
            {
                // Already shut as it takes the ship: a little bounce as the pins lock.
                double since = ut - h.grabUT;
                spread = shut - (since >= 0 && since < 0.35 ? Math.Sin(since / 0.35 * Math.PI) * Clunk : 0);
                reach = 1;
            }
            else if (waiting)
            {
                // The arms swing in during the last moments before the tip arrives, so the pins meet the hull as it catches.
                double before = h.NextPass(ut) - ut - Skyhooks.Early;
                double p = Math.Max(0, Math.Min(1, 1 - before / CloseSeconds));
                double ease = p * p * (3 - 2 * p);
                spread = open - (open - shut) * ease;
                reach = Math.Max(0, Math.Min(1, 1 - before / RodSeconds));          // the rods shoot in as it catches
            }
            else if (!double.IsNaN(h.releaseUT) && ut - h.releaseUT < 0.6)
            {
                double p = (ut - h.releaseUT) / 0.6;
                spread = shut + (open - shut) * (1 - (1 - p) * (1 - p));          // swings open
                reach = Math.Max(0, 1 - (ut - h.releaseUT) / 0.25);                // the rods pull out first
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
                    if (t.name == "rod_l") m.rodL = t; if (t.name == "rod_r") m.rodR = t;
                }
                yokes[h] = m;
            }
            m.root.SetActive(want);
            if (!want) return;
            double pins, arms, spread, reach; Pose(h, ut, out pins, out arms, out spread, out reach);
            Vector3d up = Phys.Norm(Phys.Sub(h.HubAt(ut), tip));
            m.root.transform.position = (Vector3)(DrawnTip(h, ut) + up * pins);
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
            // The locking rods run in from the pins right to the middle, whatever the ship: into it, so it is seen held.
            float run = (float)Math.Max(0.01, (w - RodStart - RodGap / k) * reach);
            if (m.rodL != null) { m.rodL.gameObject.SetActive(reach > 0); m.rodL.localPosition = new Vector3(-w + RodStart, 0, 0); m.rodL.localScale = new Vector3(run, 1, 1); }
            if (m.rodR != null) { m.rodR.gameObject.SetActive(reach > 0); m.rodR.localPosition = new Vector3(w - RodStart, 0, 0); m.rodR.localScale = new Vector3(run, 1, 1); }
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
            if (Kind(h) == CatchKind.Rail && left <= ApproachFollow)
            {
                // On its run in from behind, slowing: braking jets blow forward, the way it is going.
                Vector3d u = Phys.Norm(Phys.Sub(h.HubAt(ut), h.TipAt(ut)));
                exhaust = Phys.Norm(Phys.Cross(PinAxis(h, ut), u)) * 0.7;
                return true;
            }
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
