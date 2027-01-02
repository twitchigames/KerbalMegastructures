using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// The lift up the middle of a space tower. Like the elevator's climber, the ship is held on rails while it moves,
    /// its orbit rewritten every step so it rides the lift deck straight up, turning with the planet. At the top the
    /// pad's clamps take over: the ship comes off rails and is held still in the air until its own engines can lift
    /// it, then let go, like the stock launch clamps. It can also ride back down.
    /// </summary>
    public class TowerLift : MonoBehaviour
    {
        public enum Phase { Parked, Moving, Clamped, Arrived }
        public static TowerLift Current;
        public TowerSite site;
        public Phase phase;
        public bool down;
        /// <summary>The spare the ship's underside is measured with (Phys.Underside): it rides this far above the deck height, so the deck is drawn up to meet it.</summary>
        public const double Spare = 0.15;
        public double r, speed, stop;          // radius of the lift deck, speed upwards, where it stops
        double lastUT = double.NaN, bottom;
        double holdLat, holdLon, holdAlt = double.NaN;    // where the clamps hold the ship's centre of mass
        Quaternion attitude = Quaternion.identity;
        /// <summary>Thrust in kN the ship's engines are making now. Swappable so tests can light engines.</summary>
        public static Func<Vessel, double> ThrustOf = Thrust;

        Vessel V { get { return gameObject.GetComponent<Vessel>(); } }
        CelestialBody B { get { return site.Body; } }
        public double Bottom { get { return bottom; } }
        public double Height { get { return r - B.Radius - site.Floor; } }

        public static double FootDeck(TowerSite s) { return s.Body.Radius + s.Floor + TowerDrawer.LiftDeck; }
        public static double TopDeck(TowerSite s) { return s.Body.Radius + s.Floor + s.Built + TowerDrawer.PadDeck; }

        /// <summary>Puts a landed ship on the lift deck at the foot.</summary>
        public static TowerLift Load(Vessel v, TowerSite s)
        {
            TowerLift e = Attach(v, s);
            e.r = FootDeck(s); e.stop = TopDeck(s); e.down = false;
            e.Measure(v, Stand(v));
            // Turned first, then placed: KSP turns a ship about its root part, which moves its centre of mass, and it
            // places a ship by its centre of mass. Placed first, a ship stood up from lying sank by the gap between the two.
            e.Turn(v);
            Phys.Teleport(v, e.Where(), e.Velocity());
            return e;
        }

        static TowerLift Attach(Vessel v, TowerSite s)
        {
            TowerLift e = v.gameObject.AddComponent<TowerLift>();
            e.site = s; e.phase = Phase.Parked; Current = e;
            return e;
        }

        public void Save(ConfigNode n)
        {
            System.Globalization.CultureInfo c = System.Globalization.CultureInfo.InvariantCulture;
            n.AddValue("vessel", V.id.ToString()); n.AddValue("tower", site.name); n.AddValue("phase", phase.ToString()); n.AddValue("down", down ? 1 : 0);
            n.AddValue("r", r.ToString("R", c)); n.AddValue("speed", speed.ToString("R", c)); n.AddValue("stop", stop.ToString("R", c));
            n.AddValue("ut", Planetarium.GetUniversalTime().ToString("R", c));
        }

        /// <summary>Puts a saved ride back on the lift, moved on by the game time that has passed.</summary>
        public static TowerLift Resume(Vessel v, TowerSite s, ConfigNode n)
        {
            TowerLift e = Attach(v, s);
            e.down = Structure.Num(n, "down") > 0; e.r = Structure.Num(n, "r"); e.speed = Structure.Num(n, "speed"); e.stop = Structure.Num(n, "stop");
            try { e.phase = (Phase)Enum.Parse(typeof(Phase), n.GetValue("phase") ?? "Parked"); } catch (ArgumentException) { e.phase = Phase.Parked; }
            e.Measure(v, Stand(v));
            double away = Math.Max(0, Planetarium.GetUniversalTime() - Structure.Num(n, "ut"));
            if (e.phase == Phase.Moving && MegaMath.Climb(ref e.r, ref e.speed, e.stop, Cfg.LiftSpeed, Cfg.ClimbAccel, away)) e.Arrive();
            if (e.phase == Phase.Clamped) e.r = TopDeck(s);
            // Turned first, then placed: KSP turns a ship about its root part, which moves its centre of mass, and it
            // places a ship by its centre of mass. Placed first, a ship stood up from lying sank by the gap between the two.
            e.Turn(v);
            Phys.Teleport(v, e.Where(), e.Velocity());
            return e;
        }

        /// <summary>Leaving the flight scene: count the ship as parked, so it is not left to fall while nobody watches.</summary>
        public void Park() { Vessel v = V; v.Landed = true; v.landedAt = "Megastructures tower"; }

        Vector3d Up() { return Phys.Norm(Phys.Sub(B.GetWorldSurfacePosition(site.lat, site.lon, 0), Phys.Centre(B))); }
        Quaternion Ground()
        {
            Vector3d up = Up(), north = Phys.North(B);
            north = Phys.Norm(Phys.Sub(north, up * Vector3d.Dot(north, up)));
            return Quaternion.LookRotation((Vector3)north, (Vector3)up);
        }
        Vector3d Where() { return B.GetWorldSurfacePosition(site.lat, site.lon, r - B.Radius) + Up() * -bottom; }
        Vector3d Velocity() { return B.getRFrmVel(Where()) + Up() * speed; }

        void Measure(Vessel v, Vector3d up)
        {
            // From the centre of mass: KSP places a moved ship by it, so the ship's underside lands on the deck whatever
            // part is its root. (Measured from the root, a ship with its root at the nose sank into the deck.)
            bottom = Phys.Underside(v, up, HookRide.Com(v));
            Quaternion g = Ground(), to = Quaternion.FromToRotation((Vector3)up, (Vector3)Up());
            attitude = Quaternion.Inverse(g) * (to * v.transform.rotation);
        }
        void Turn(Vessel v) { Late.Call(v, "SetRotation", Ground() * attitude); }

        /// <summary>
        /// Which way up the lift carries a ship: the way it is to stand on the deck. A rocket stands nose up, whichever
        /// way it was lying. A ship on wheels or landing gear (a plane, a rover) rides as it stands on them, so a plane
        /// goes up level.
        /// </summary>
        public static Vector3d Stand(Vessel v)
        {
            if (OnWheels(v)) return Phys.Up(v);
            return Phys.Norm((Vector3d)v.transform.up);
        }

        /// <summary>A ship with wheels or landing gear.</summary>
        public static bool OnWheels(Vessel v)
        {
            foreach (Part p in v.parts)
            {
                System.Collections.IEnumerable ms = null;
                try { ms = Late.Get(p, "Modules") as System.Collections.IEnumerable; } catch (Exception) { }
                if (ms == null) continue;
                foreach (object m in ms)
                {
                    string n = null;
                    try { n = Late.Get(m, "moduleName") as string; } catch (Exception) { }
                    if (n != null && (n.StartsWith("ModuleWheel") || n == "ModuleLandingGear" || n == "ModuleAdvancedLandingGear")) return true;
                }
            }
            return false;
        }

        /// <summary>Starts moving: up from the foot, or down from the pad.</summary>
        public void Go()
        {
            if (phase == Phase.Parked) { phase = Phase.Moving; lastUT = double.NaN; Unrest(); }
        }

        /// <summary>From the pad: back onto rails and down to the foot.</summary>
        public void RideDown()
        {
            if (phase != Phase.Clamped) return;
            Vessel v = V;
            r = TopDeck(site); stop = FootDeck(site); speed = 0; down = true; holdAlt = double.NaN;
            Measure(v, Phys.Up(v));
            Turn(v);
            Phys.Teleport(v, Where(), Velocity());
            phase = Phase.Moving; lastUT = double.NaN; Unrest();
        }

        /// <summary>Opens the clamps now, whatever the engines are doing.</summary>
        public void Release(string why)
        {
            Vessel v = V;
            MegaScenario.Instance.towerLaunched = v.id.ToString();
            Finish();
            Ui.Say(why);
        }

        /// <summary>Takes the ship off the lift at the foot and sets it down beside the tower.</summary>
        public void Unload()
        {
            Vessel v = V;
            Finish();
            double la, lo; TowerDrawer.Parking(site, out la, out lo);
            Phys.LowerTo(v, la, lo, false);
        }

        void Arrive()
        {
            speed = 0;
            if (down) { phase = Phase.Arrived; Ui.Say("Ground floor. Unload when ready."); return; }
            phase = Phase.Clamped; holdAlt = double.NaN;
            MegaScenario.Count("towerRidesUp");
            try
            {
                // One line for the log, to tell at once if a ship ever arrives buried in the deck or bent.
                Vessel v = V; Vector3d com = HookRide.Com(v);
                double low = Vector3d.Dot(Phys.Sub(com, Phys.Centre(B)), Up()) + Phys.Underside(v, Up(), com) + Spare - r;
                Debug.Log("[Megastructures] Lift at the pad: ship's underside " + low.ToString("F2") + " m above the deck, packed " + Late.Get(v, "packed") + ", " + v.parts.Count + " parts, " + ((Vector3d)v.srf_velocity).magnitude.ToString("F2") + " m/s over the ground");
                // When KSP takes the ship back into physics on the pad, every part starts at rest there, and no part is left pinned.
                ReleaseSettle.Start(v, true, "On the pad");
                PadWatch.Start(v, site);
            }
            catch (Exception) { }
            Ui.Say("On the pad, " + Phys.Km(r - B.Radius) + " up. The clamps let go when your engines can lift the ship: stage when ready.");
        }

        void Finish() { Unrest(); if (Current == this) Current = null; Destroy(this); }

        bool resting, restBroken;

        /// <summary>
        /// While the ship stands still on the lift (waiting at the foot, or clamped on the pad) it counts as landed. KSP
        /// otherwise sees a ship 20 km up in the air, says it is about to crash, will not switch ships, and will not
        /// time warp past 4x. Done once, when it comes to rest: its lowest part is marked as touching the ground, and
        /// KSP works out the rest. Undone once, when it moves off, launches, or the skyhook takes it; that also clears
        /// the "stuck in the ground" mark KSP gives a part that has touched it for long, which otherwise pins the part
        /// in place when physics starts again (0.5.4 to 0.5.11 never cleared it, and ships let go by the skyhook flew
        /// into their own pinned pod).
        /// </summary>
        void Rest(Vessel v)
        {
            if (restBroken) return;
            if (MarkLanded(v, site.name)) { resting = true; RememberStance(v); } else restBroken = true;
        }

        /// <summary>
        /// Tells KSP where the ship stands and which way it is turned, as it does itself for a ship resting on the ground.
        /// The lift moved and turned the ship while KSP held it, so what KSP remembered was from before; time warp then
        /// put the ship back that way, lying down where it had last lain on the ground.
        /// </summary>
        public static void RememberStance(Vessel v)
        {
            try { Late.Call(v, "UpdatePosVel"); } catch (Exception) { }
            try
            {
                Transform body = Late.Get(v.mainBody, "bodyTransform") as Transform;
                if (body != null) Late.Set(v, "srfRelRotation", Quaternion.Inverse(body.rotation) * v.transform.rotation);
            }
            catch (Exception e) { Debug.Log("[Megastructures] Could not tell KSP how the ship stands: " + e.Message); }
        }

        /// <summary>Counts a ship held still on a structure as landed there, so KSP lets time warp run on rails. False if the game would not take it.</summary>
        public static bool MarkLanded(Vessel v, string where)
        {
            try
            {
                foreach (Part p in v.parts) { Late.Set(p, "GroundContact", true); break; }
                v.Landed = true; v.Splashed = false; v.landedAt = where;
                Phys.Situation(v, "LANDED");
                return true;
            }
            catch (Exception e) { Debug.LogError("[Megastructures] Could not count the ship as landed on " + where + ": " + e.Message); return false; }
        }

        /// <summary>Moving again: flying, and moved along its orbit when on rails.</summary>
        public static void MarkFlying(Vessel v)
        {
            try
            {
                Unstick(v);
                v.Landed = false; v.landedAt = string.Empty;
                Phys.Situation(v, "FLYING");
                object driver = Late.Get(v, "orbitDriver");
                Type mode = driver == null ? null : driver.GetType().GetNestedType("UpdateMode");
                if (mode != null) Late.Call(driver, "SetOrbitMode", Enum.Parse(mode, "UPDATE"));
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>No part touching the ground or held as stuck in it, for ships saved by the builds that set it.</summary>
        public static void Unstick(Vessel v)
        {
            foreach (Part p in v.parts)
            {
                try { Late.Set(p, "GroundContact", false); } catch (Exception) { }
                try { Late.Set(p, "PermanentGroundContact", false); } catch (Exception) { }
            }
        }

        /// <summary>Moving or leaving: flying again.</summary>
        void Unrest()
        {
            if (!resting) return;
            resting = false;
            Vessel v = V;
            if (v == null) return;
            try
            {
                Unstick(v);
                v.Landed = false; v.landedAt = string.Empty;
                Phys.Situation(v, "FLYING");
                // A landed ship on rails is held to the ground, not moved along its orbit: hand it back to its orbit.
                object driver = Late.Get(v, "orbitDriver");
                Type mode = driver == null ? null : driver.GetType().GetNestedType("UpdateMode");
                if (mode != null) Late.Call(driver, "SetOrbitMode", Enum.Parse(mode, "UPDATE"));
            }
            catch (Exception e) { Debug.LogException(e); }
        }
        /// <summary>Lets the ship go without setting it down, for the move across to the crook at the foot.</summary>
        public void Leave() { Finish(); }
        void OnDestroy() { if (Current == this) Current = null; }

        void FixedUpdate()
        {
            try { Step(); }
            catch (Exception e) { Debug.LogException(e); Ui.Say("The tower lift let go: " + e.Message); Finish(); }
        }

        void Step()
        {
            Vessel v = V;
            if (v == null || site == null || v.mainBody != site.Body) { Finish(); return; }
            bool still = phase != Phase.Moving;            // only when it comes to rest or moves off
            if (still && !resting) Rest(v); else if (!still && resting) Unrest();
            if (phase == Phase.Clamped && !(bool)Late.Get(v, "packed")) { Hold(v); return; }
            if (phase != Phase.Clamped) Late.CallStatic(typeof(OrbitPhysicsManager), "HoldVesselUnpack", 5);      // on rails while the lift carries it
            double ut = Planetarium.GetUniversalTime(), dt = double.IsNaN(lastUT) ? 0 : Math.Max(0, ut - lastUT);
            lastUT = ut;
            if (phase == Phase.Moving)
            {
                bool there = false;
                for (double left = dt; left > 1e-9 && !there; )
                {
                    double chunk = Math.Min(left, 1.0);
                    there = MegaMath.Climb(ref r, ref speed, stop, Cfg.LiftSpeed, Cfg.ClimbAccel, chunk);
                    left -= chunk;
                }
                Warp();
                if (there) Arrive();
            }
            Turn(v);
            Phys.Move(v, Where(), Velocity());
        }

        /// <summary>
        /// Off rails on the pad: hold the ship where it stands, against gravity and drift, until its engines make more
        /// thrust than it weighs.
        /// </summary>
        void Hold(Vessel v)
        {
            if (double.IsNaN(holdAlt)) { holdLat = v.latitude; holdLon = v.longitude; holdAlt = v.altitude; }
            double weight = v.GetTotalMass() * Phys.Gravity(v), thrust = ThrustOf(v);
            if (thrust > weight * 1.02)
            {
                Unrest();
                Release("Clamps released at " + Phys.Km(holdAlt) + ". " + (thrust / weight).ToString("F1") + " times its weight in thrust. Good luck.");
                return;
            }
            Vector3d target = B.GetWorldSurfacePosition(holdLat, holdLon, holdAlt), err = Phys.Sub(target, Phys.Pos(v));
            if (err.magnitude > 200) { Release("The clamps lost hold of the ship."); return; }
            Vector3d want = err * 1.0;      // drift back towards the clamps at up to a metre a second for every metre out
            Phys.Nudge(v, Phys.Sub(want, v.srf_velocity) + Phys.Up(v) * (Phys.Gravity(v) * Time.fixedDeltaTime));
        }

        /// <summary>Total thrust of the ship's running engines, kN.</summary>
        static double Thrust(Vessel v)
        {
            double t = 0;
            foreach (Part p in v.parts)
            {
                System.Collections.IEnumerable ms = Late.Get(p, "Modules") as System.Collections.IEnumerable;
                if (ms == null) continue;
                foreach (object m in ms)
                {
                    if (m == null || !m.GetType().Name.StartsWith("ModuleEngines")) continue;
                    try { t += Convert.ToDouble(Late.Get(m, "finalThrust")); } catch (Exception) { }
                }
            }
            return t;
        }

        /// <summary>Seconds of game time until the lift stops.</summary>
        public double TimeLeft()
        {
            double h = r, s = speed, t = 0;
            while (t < 1e5 && !MegaMath.Climb(ref h, ref s, stop, Cfg.LiftSpeed, Cfg.ClimbAccel, 1)) t += 1;
            return t;
        }

        /// <summary>Keeps time warp to a rate the lift can follow, stepping it down near the stop.</summary>
        void Warp()
        {
            float rate = Convert.ToSingle(Late.GetStatic(typeof(TimeWarp), "CurrentRate"));
            if (rate <= 1.01f) return;
            double allowed = Math.Min(Cfg.MaxWarp, Math.Max(1, TimeLeft() / 6));
            if (rate <= allowed + 0.5) return;
            int now = (int)Late.GetStatic(typeof(TimeWarp), "CurrentRateIndex");
            bool physics = false;
            try { physics = Late.GetStatic(typeof(TimeWarp), "WarpMode").ToString() == "LOW"; } catch (MissingMemberException) { }
            float[] rates = Late.Get(Late.GetStatic(typeof(TimeWarp), "fetch"), physics ? "physicsWarpRates" : "warpRates") as float[];
            int best = 0;
            if (rates != null) for (int i = 0; i < rates.Length && i < now; i++) if (rates[i] <= allowed + 0.5) best = i;
            Late.CallStatic(typeof(TimeWarp), "SetRate", best, true, false);
        }
    }

    /// <summary>
    /// For a few seconds after a ship reaches the pad, writes to KSP.log any step in which the ship, or any part of it,
    /// jumps by more than a metre against the pad, and what KSP thinks of it then. To find what moves a ship that
    /// arrives whole and at rest and then comes apart.
    /// </summary>
    public class PadWatch : MonoBehaviour
    {
        TowerSite site; int step; Vector3d lastRoot; Dictionary<uint, Vector3d> last = new Dictionary<uint, Vector3d>();
        public const int Steps = 150;

        public static void Start(Vessel v, TowerSite s)
        {
            PadWatch old = v.GetComponent<PadWatch>(); if (old != null) Destroy(old);
            PadWatch w = v.gameObject.AddComponent<PadWatch>(); w.site = s;
        }

        void FixedUpdate()
        {
            try
            {
                Vessel v = gameObject.GetComponent<Vessel>();
                if (v == null || site == null || ++step > Steps) { Destroy(this); return; }
                CelestialBody b = site.Body;
                Vector3d pad = b.GetWorldSurfacePosition(site.lat, site.lon, TowerLift.TopDeck(site) - b.Radius);
                Vector3d root = Phys.Sub((Vector3d)v.transform.position, pad);
                double worst = 0; string who = "";
                foreach (Part p in v.parts)
                {
                    Vector3d at = Phys.Sub((Vector3d)p.transform.position, pad), was;
                    if (last.TryGetValue(p.flightID, out was)) { double d = Phys.Sub(at, was).magnitude; if (d > worst) { worst = d; who = p.name; } }
                    last[p.flightID] = at;
                }
                double jump = step == 1 ? 0 : Phys.Sub(root, lastRoot).magnitude;
                lastRoot = root;
                if (step == 1 || jump > 1 || worst > 1)
                    Debug.Log("[Megastructures] Pad watch, step " + step + ": root " + root.magnitude.ToString("F2") + " m from the pad centre, moved " + jump.ToString("F2") + " m; most moved part " + who + " " + worst.ToString("F2") + " m; packed " + Late.Get(v, "packed") + ", " + Late.Get(v, "situation") + ", landed " + v.Landed + ", lat " + v.latitude.ToString("F6") + " lon " + v.longitude.ToString("F6") + " alt " + v.altitude.ToString("F1"));
            }
            catch (Exception e) { Debug.LogException(e); Destroy(this); }
        }
    }
}
