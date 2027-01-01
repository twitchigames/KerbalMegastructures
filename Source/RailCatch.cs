using System;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// A ship thrown off the launch rail for a rail skyhook, on its way up to the tip. It flies freely, air and all, and
    /// the window forecasts from where it is and how it moves how far from the tip it will be when the tip comes down,
    /// so it can be steered in. As the tip comes down, if the ship is within reach, the grapple takes it; if not, it flies on.
    /// </summary>
    public class RailCoast : MonoBehaviour
    {
        public static RailCoast Current;
        public Skyhook hook;
        public double pass;                      // when the tip comes down for it
        public const double After = 3;           // seconds past the pass the grapple still reaches for it

        /// <summary>The rail skyhook this ship is flying up to, or null.</summary>
        public static Skyhook HookOf(Vessel v)
        {
            if (v == null) return null;
            RailCoast c = v.GetComponent<RailCoast>();
            return c == null ? null : c.hook;
        }

        public static RailCoast Start(Vessel v, Skyhook h, double pass)
        {
            RailCoast c = v.gameObject.AddComponent<RailCoast>();
            c.hook = h; c.pass = pass; Current = c;
            Debug.Log("[Megastructures] Thrown for " + h.name + ", catch in " + (pass - Planetarium.GetUniversalTime()).ToString("F1") + " s");
            return c;
        }

        Vessel V { get { return gameObject.GetComponent<Vessel>(); } }

        /// <summary>How far the ship is from the tip now.</summary>
        public double Gap(double ut) { Vessel v = V; return v == null ? double.NaN : Phys.Sub(HookRide.Com(v), hook.TipAt(ut)).magnitude; }

        /// <summary>
        /// Where the ship will be against the tip at the pass if it coasts from here with no air: how far off in all,
        /// how far above the tip (below if negative), ahead of it along its way (behind if negative), and to the side;
        /// and how fast it will be moving against the tip. False if it cannot tell (escaping, or past the pass).
        /// </summary>
        public bool Forecast(double ut, out double miss, out double above, out double ahead, out double side, out double speed)
        {
            miss = above = ahead = side = speed = double.NaN;
            Vessel v = V; double dt = pass - ut;
            if (v == null || dt < 0) return false;
            CelestialBody b = hook.Body; Vector3d c = Phys.Centre(b);
            Vector3d rel = Phys.Sub(HookRide.Com(v), c), vel = Phys.OrbitVel(v.orbit, ut);
            double re = rel.magnitude; Vector3d up = rel * (1.0 / re);
            double vr = Vector3d.Dot(vel, up); Vector3d hv = Phys.Sub(vel, up * vr); double vh = hv.magnitude;
            if (vh < 1) return false;
            Vector3d hd = hv * (1.0 / vh);
            double rho, swept, ur, uh;
            if (!SkyMath.Arc(Phys.Mu(b), re, vr, vh, dt, out rho, out swept, out ur, out uh)) return false;
            // Where it will be, turned back by the ground's turn meanwhile, to compare with the tip in the ground's terms.
            Vector3d there = (up * Math.Cos(swept) + hd * Math.Sin(swept)) * rho;
            // The axis the ground turns about, taken so that a positive turn carries the ground east.
            Vector3d axis = Phys.Norm(Phys.Cross(Phys.Sub(b.GetWorldSurfacePosition(0, 0, 0), c), Phys.Sub(b.GetWorldSurfacePosition(0, 90, 0), c)));
            there = Turn(there, axis, -Phys.Omega(b) * dt);
            Vector3d tip = Phys.Sub(hook.TipAt(pass), c), d = Phys.Sub(there, tip);
            Vector3d tu = Phys.Norm(tip), te = Phys.Norm(Phys.Cross(axis, tu));
            miss = d.magnitude; above = Vector3d.Dot(d, tu); ahead = Vector3d.Dot(d, te); side = Phys.Sub(d, tu * above + te * ahead).magnitude;
            double tipSpeed = hook.radius * hook.n - hook.length * (hook.spin + hook.n);
            speed = Math.Sqrt(ur * ur + (uh - tipSpeed) * (uh - tipSpeed));
            return true;
        }

        static Vector3d Turn(Vector3d p, Vector3d k, double a)
        {
            double co = Math.Cos(a), si = Math.Sin(a);
            return p * co + Phys.Cross(k, p) * si + k * (Vector3d.Dot(k, p) * (1 - co));
        }

        /// <summary>Stops waiting for the catch: the ship flies on by itself.</summary>
        public void WaveOff(string why) { Ui.Say(why); Finish(); }

        void Finish() { if (Current == this) Current = null; Destroy(this); }
        void OnDestroy() { if (Current == this) Current = null; }

        void FixedUpdate()
        {
            try { Step(); }
            catch (Exception e) { Debug.LogException(e); Ui.Say("Lost the catch: " + e.Message); Finish(); }
        }

        void Step()
        {
            Vessel v = V;
            if (v == null || hook == null || hook.Body != v.mainBody) { Finish(); return; }
            double ut = Planetarium.GetUniversalTime();
            if (ut < pass - Skyhooks.Early) return;
            double gap = Gap(ut);
            if (gap <= Cfg.HookRailReachKm * 1000 && hook.Spinning && !hook.TooLow)
            {
                Vector3d vel = Phys.OrbitVel(v.orbit, ut);
                Finish();
                HookRide.Grab(v, hook, vel);
                return;
            }
            if (ut > pass + After) { Finish(); Ui.Say("The tip went by " + Phys.Close(gap) + " away: no catch. Flying on."); }
        }
    }
}
