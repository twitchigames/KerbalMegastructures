using System;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// A ship thrown off the launch rail for a rail skyhook. From the end of the rail to the catch it is held on rails
    /// and moved along its arc as if there were no air, as the sled carried it through the air before, so the tip finds
    /// it where it was told to look. As the tip comes down to the top of the arc its grapple takes the ship. If the ship
    /// is too far from the tip then, it is let go to fly on as an ordinary throw.
    /// </summary>
    public class RailCoast : MonoBehaviour
    {
        public static RailCoast Current;
        public Skyhook hook;
        public double pass;                      // when the tip comes down for it
        double t0, lat, lon, re, vr, vh;

        /// <summary>The rail skyhook this ship is coasting up to, or null.</summary>
        public static Skyhook HookOf(Vessel v)
        {
            if (v == null) return null;
            RailCoast c = v.GetComponent<RailCoast>();
            return c == null ? null : c.hook;
        }

        /// <summary>Starts the coast from the end of the rail: com and vel are the ship's centre of mass and velocity as it leaves.</summary>
        public static RailCoast Start(Vessel v, Skyhook h, double pass, Vector3d com, Vector3d vel)
        {
            RailCoast c = v.gameObject.AddComponent<RailCoast>();
            c.hook = h; c.pass = pass; Current = c;
            c.t0 = Planetarium.GetUniversalTime();
            CelestialBody b = h.Body;
            Vector3d rel = Phys.Sub(com, Phys.Centre(b));
            c.re = rel.magnitude;
            Vector3d up = rel * (1.0 / c.re);
            c.vr = Vector3d.Dot(vel, up); c.vh = Phys.Sub(vel, up * c.vr).magnitude;
            TowerSite t = h.Tower;
            double r, u, e, g;
            if (t != null) Skyhook.RailExit(t, out r, out u, out e, out g, out c.lon); else c.lon = h.lon;
            c.lat = h.lat;
            Debug.Log("[Megastructures] Thrown for " + h.name + ": " + c.vr.ToString("F1") + " m/s up, " + c.vh.ToString("F1") + " m/s along, catch in " + (pass - c.t0).ToString("F1") + " s");
            return c;
        }

        /// <summary>Where the ship is on its arc at ut, and its velocity there as the game reckons it.</summary>
        public Vector3d At(double ut)
        {
            CelestialBody b = hook.Body;
            double rho, swept, ur, uh;
            SkyMath.Arc(Phys.Mu(b), re, vr, vh, ut - t0, out rho, out swept, out ur, out uh);
            double east = swept - Phys.Omega(b) * (ut - t0);
            return b.GetWorldSurfacePosition(lat, lon + east * 180 / Math.PI / Math.Max(0.2, Math.Cos(lat * Math.PI / 180)), rho - b.Radius);
        }

        public Vector3d Velocity(double ut)
        {
            Vector3d a = At(ut - 0.05), c = At(ut + 0.05);
            return Phys.Sub(c, a) * 10.0 + hook.Body.getRFrmVel(At(ut));
        }

        /// <summary>How far the ship is from the tip at ut.</summary>
        public double Miss(double ut) { return Phys.Sub(At(ut), hook.TipAt(ut)).magnitude; }

        /// <summary>Lets the ship go to fly on by itself, with no catch.</summary>
        public void WaveOff(string why)
        {
            Ui.Say(why);
            Finish();
        }

        void Finish() { if (Current == this) Current = null; Destroy(this); }
        void OnDestroy() { if (Current == this) Current = null; }

        void FixedUpdate()
        {
            try { Step(); }
            catch (Exception e) { Debug.LogException(e); Ui.Say("Lost the catch: " + e.Message); Finish(); }
        }

        void Step()
        {
            Vessel v = gameObject.GetComponent<Vessel>();
            if (v == null || hook == null || hook.Body != v.mainBody) { Finish(); return; }
            Late.CallStatic(typeof(OrbitPhysicsManager), "HoldVesselUnpack", 5);
            double ut = Planetarium.GetUniversalTime();
            Vector3d at = At(ut), vel = Velocity(ut);
            if (ut >= pass - Skyhooks.Early)
            {
                double miss = Phys.Sub(at, hook.TipAt(ut)).magnitude;
                Phys.Move(v, at, vel);
                Finish();
                if (miss <= Cfg.HookRailReachKm * 1000 && hook.Spinning && !hook.TooLow) HookRide.Grab(v, hook, vel);
                else Ui.Say("The tip came down " + Phys.Km(miss) + " away: no catch. Flying on.");
                return;
            }
            Phys.Move(v, at, vel);
        }
    }
}
