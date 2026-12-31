using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// The skyhook's hub station and the claw on its tip, drawn up close in flight.
    ///
    /// The claw hangs just above whatever it is about to take or is holding: over the ship waiting on the pad, its
    /// fingers wide open; over the ship it has, gripping its top. When it catches a ship the fingers swing in, curl
    /// round until their pads meet the hull, give a last squeeze, and hold. When it lets go they spring open.
    /// </summary>
    public static class HookModels
    {
        class Claw { public GameObject root; public Transform[] upper = new Transform[3], lower = new Transform[3]; }
        class Hub { public GameObject root; public GameObject flame; public Transform reel; }
        static readonly Dictionary<Skyhook, Claw> claws = new Dictionary<Skyhook, Claw>();
        static readonly Dictionary<Skyhook, Hub> hubs = new Dictionary<Skyhook, Hub>();
        static bool broken;
        public const double ShowWithin = 60000, HeadHeight = 2.4, OpenRadius = 2.5, MaxCurl = 62, Clench = 3, Splay = 28;      // degrees: open wide, past the built pose, while it waits

        // ---- the claw's shape, in its own units (Unity axes: y up the cable, x and z across) ----

        /// <summary>A finger's knuckle, middle joint and tip as built: wide open.</summary>
        public static void Rest(int i, out Vector3d k, out Vector3d j, out Vector3d t)
        {
            double a = 2 * Math.PI * i / 3, c = Math.Cos(a), s = Math.Sin(a);
            k = new Vector3d(1.3 * c, -2.3, 1.3 * s); j = new Vector3d(2.9 * c, -3.7, 2.9 * s); t = new Vector3d(2.5 * c, -6.0, 2.5 * s);
        }

        /// <summary>
        /// A finger curled by this many degrees: the upper part swings in about its knuckle, and the lower part curls
        /// a little further about the middle joint, the way a hand closes. Returns where the joint and tip end up.
        /// </summary>
        public static void Curl(int i, double deg, out Vector3d j, out Vector3d t)
        {
            Vector3d k, j0, t0; Rest(i, out k, out j0, out t0);
            double a = 2 * Math.PI * i / 3;
            Vector3d axis = new Vector3d(-Math.Sin(a), 0, Math.Cos(a));
            double up = Turn(j0, k, axis, deg);              // the angle's sign that moves the finger inwards
            j = k + Rot(Phys.Sub(j0, k), axis, up);
            t = j + Rot(Rot(Phys.Sub(t0, j0), axis, up), axis, up * 0.7);
        }

        static double Turn(Vector3d p, Vector3d pivot, Vector3d axis, double deg)
        {
            Vector3d q = pivot + Rot(Phys.Sub(p, pivot), axis, deg);
            return Math.Sqrt(q.x * q.x + q.z * q.z) < Math.Sqrt(p.x * p.x + p.z * p.z) ? deg : -deg;
        }

        /// <summary>Rodrigues' rotation of v about a unit axis.</summary>
        static Vector3d Rot(Vector3d v, Vector3d axis, double deg)
        {
            double r = deg * Math.PI / 180, c = Math.Cos(r), s = Math.Sin(r);
            return v * c + Phys.Cross(axis, v) * s + axis * (Vector3d.Dot(axis, v) * (1 - c));
        }

        /// <summary>How far the fingers curl before their tips meet a hull this far from the middle, in claw units.</summary>
        public static double Contact(double radius)
        {
            for (double d = 0; d <= MaxCurl; d += 0.5)
            {
                Vector3d j, t; Curl(0, d, out j, out t);
                if (Math.Sqrt(t.x * t.x + t.z * t.z) <= radius + 0.25) return d;
            }
            return MaxCurl;
        }

        /// <summary>The claw is made bigger for a ship too wide for it.</summary>
        public static double Scale(double radius) { return Math.Max(1, (radius + 0.4) / OpenRadius); }

        /// <summary>How the ship stands against a point and an up direction: its top above it, and its widest reach from the line up through it.</summary>
        public static void Measure(Vessel v, Vector3d at, Vector3d up, out double top, out double radius)
        {
            top = 2; radius = 1;
            foreach (Part p in v.parts)
            {
                Vector3d d = Phys.Sub((Vector3d)p.transform.position, at);
                double h = Vector3d.Dot(d, up), r = Phys.Sub(d, up * h).magnitude;
                top = Math.Max(top, h + 0.7); radius = Math.Max(radius, r + 0.9);
            }
        }

        /// <summary>
        /// Where the claw is and how closed, at ut: how far up the cable from the tip its socket is, its scale, and how
        /// far each finger is curled. Remembers the last ship, so it does not jump when one is let go.
        /// </summary>
        public static void Pose(Skyhook h, double ut, out double lift, out double scale, out double curl)
        {
            HookRide ride = HookRide.Current != null && HookRide.Current.hook == h ? HookRide.Current : null;
            Vessel v = FlightGlobals.ActiveVessel;
            if (ride == null && v != null && Skyhooks.Waiting(v) == h)
            {
                // Over the ship on the pad: measure it against the pad, straight up from the world's centre.
                TowerSite t = h.Tower;
                if (t != null)
                {
                    CelestialBody b = h.Body;
                    Vector3d pad = b.GetWorldSurfacePosition(t.lat, t.lon, TowerLift.TopDeck(t) - b.Radius);
                    double top, radius; Measure(v, pad, Phys.Norm(Phys.Sub(pad, Phys.Centre(b))), out top, out radius);
                    h.clawTop = top; h.clawRadius = radius;
                }
            }
            scale = Scale(h.clawRadius);
            lift = h.clawTop + HeadHeight * scale + 0.2;
            double shut = Contact(h.clawRadius / scale);
            curl = -Splay;
            if (ride != null || (!double.IsNaN(h.grabUT) && (double.IsNaN(h.releaseUT) || h.releaseUT < h.grabUT)))
            {
                double since = ut - h.grabUT;
                double p = Math.Max(0, Math.Min(1, (since - 0.4) / 2.2));
                double ease = p * p * (3 - 2 * p);
                double squeeze = since > 2.6 && since < 3.2 ? Math.Sin((since - 2.6) / 0.6 * Math.PI) * Clench : 0;
                curl = -Splay + (shut + Splay) * ease + squeeze;
            }
            else if (!double.IsNaN(h.releaseUT) && ut - h.releaseUT < 0.8)
            {
                double p = (ut - h.releaseUT) / 0.8;
                curl = -Splay + (shut + Splay) * (1 - p) * (1 - p);      // springs open
            }
        }

        // ---- drawing ----

        public static void Draw(Skyhook h, bool show, Vector3d eye)
        {
            if (broken) return;
            try { DrawHub(h, show, eye); DrawClaw(h, show, eye); }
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

        static void DrawClaw(Skyhook h, bool show, Vector3d eye)
        {
            double ut = Planetarium.GetUniversalTime();
            Claw m;
            Vector3d tip = h.TipAt(ut);
            bool want = show && h.Spinning && Phys.Sub(tip, eye).magnitude < ShowWithin;
            if (!claws.TryGetValue(h, out m) || m == null || m.root == null)
            {
                if (!want) return;
                m = new Claw { root = ElevatorStation.Model("hook_claw") };
                foreach (Transform t in m.root.GetComponentsInChildren<Transform>(true))
                    for (int i = 0; i < 3; i++)
                    {
                        if (t.name == "finger" + i + "_a") m.upper[i] = t;
                        if (t.name == "finger" + i + "_b") m.lower[i] = t;
                    }
                claws[h] = m;
            }
            m.root.SetActive(want);
            if (!want) return;
            double lift, scale, curl; Pose(h, ut, out lift, out scale, out curl);
            Vector3d up = Phys.Norm(Phys.Sub(h.HubAt(ut), tip)), vel = h.TipVelocity(ut);
            Vector3d fw = Phys.Norm(Phys.Sub(vel, up * Vector3d.Dot(vel, up)));
            m.root.transform.position = (Vector3)(tip + up * lift);
            m.root.transform.rotation = Quaternion.LookRotation((Vector3)fw, (Vector3)up);
            m.root.transform.localScale = new Vector3((float)scale, (float)scale, (float)scale);
            for (int i = 0; i < 3; i++)
            {
                Vector3d k, j0, t0, j, t; Rest(i, out k, out j0, out t0); Curl(i, curl, out j, out t);
                if (m.upper[i] != null) m.upper[i].localRotation = Quaternion.FromToRotation((Vector3)Phys.Sub(j0, k), (Vector3)Phys.Sub(j, k));
                if (m.lower[i] != null)
                {
                    m.lower[i].localPosition = (Vector3)j;
                    m.lower[i].localRotation = Quaternion.FromToRotation((Vector3)Phys.Sub(t0, j0), (Vector3)Phys.Sub(t, j));
                }
            }
        }

        /// <summary>How far up the cable from its tip the claw's socket is, so the drawn cable ends there.</summary>
        public static double Lift(Skyhook h) { double l, s, c; Pose(h, Planetarium.GetUniversalTime(), out l, out s, out c); return l; }

        public static void Hide()
        {
            foreach (Claw c in claws.Values) if (c != null && c.root != null) c.root.SetActive(false);
            foreach (Hub b in hubs.Values) if (b != null && b.root != null) b.root.SetActive(false);
        }

        /// <summary>Leaving the scene or the skyhook is gone: throw the models away.</summary>
        public static void Forget(Skyhook only = null)
        {
            foreach (Skyhook h in new List<Skyhook>(claws.Keys)) if (only == null || h == only) { if (claws[h] != null && claws[h].root != null) UnityEngine.Object.Destroy(claws[h].root); claws.Remove(h); }
            foreach (Skyhook h in new List<Skyhook>(hubs.Keys)) if (only == null || h == only) { if (hubs[h] != null && hubs[h].root != null) UnityEngine.Object.Destroy(hubs[h].root); hubs.Remove(h); }
        }
    }
}
