using System;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// Carries a ship up or down an elevator cable. The ship is held on rails for the whole trip, and every physics
    /// step its orbit is rewritten so it sits on the climber deck: straight above the base, turning with the planet,
    /// plus the climb speed. The climb is worked out from game time, so time warp just makes it quicker.
    /// </summary>
    public class ElevatorRide : MonoBehaviour
    {
        public enum Phase { Parked, Doors, Moving, Arrived }
        public static ElevatorRide Current;
        public ElevatorBase site;
        public Phase phase;
        public bool down;                 // riding down from the top
        public double r, speed, stop;     // radius of the deck, speed upwards, where it will stop
        public double DoorsOpen { get; private set; }    // 0 to 1, for the garage roof
        double lastUT = double.NaN, bottom, doorClock;
        Quaternion attitude = Quaternion.identity;       // the ship's attitude relative to the ground below
        public const double DoorSeconds = 4, DockBelow = 300;

        Vessel V { get { return gameObject.GetComponent<Vessel>(); } }
        CelestialBody B { get { return site.Body; } }
        public double Height { get { return r - B.Radius; } }
        /// <summary>How far below its root the ship reaches: where the deck goes under it.</summary>
        public double Bottom { get { return bottom; } }

        /// <summary>Puts a landed ship on the climber deck inside the garage.</summary>
        public static ElevatorRide Load(Vessel v, ElevatorBase s)
        {
            ElevatorRide e = Attach(v, s);
            e.r = s.DeckRadius; e.stop = s.radius; e.down = false;
            e.Measure(v, Phys.Up(v));
            Phys.Teleport(v, e.Where(), e.Velocity());
            e.Turn(v);
            return e;
        }

        /// <summary>Takes a ship at the top onto the climber, just under the counterweight, ready to ride down.</summary>
        public static ElevatorRide Board(Vessel v, ElevatorBase s)
        {
            ElevatorRide e = Attach(v, s);
            e.r = s.radius - DockBelow; e.stop = s.DeckRadius; e.down = true;
            e.Measure(v, v.transform.up);       // stood up nose first, whichever way it was floating
            Phys.Teleport(v, e.Where(), e.Velocity());
            e.Turn(v);
            return e;
        }

        /// <summary>The ride as saved with the game, so it can carry on after a scene change or a quickload.</summary>
        public void Save(ConfigNode n)
        {
            System.Globalization.CultureInfo c = System.Globalization.CultureInfo.InvariantCulture;
            n.AddValue("vessel", V.id.ToString()); n.AddValue("base", site.name); n.AddValue("phase", phase.ToString()); n.AddValue("down", down ? 1 : 0);
            n.AddValue("r", r.ToString("R", c)); n.AddValue("speed", speed.ToString("R", c)); n.AddValue("stop", stop.ToString("R", c));
            n.AddValue("ut", Planetarium.GetUniversalTime().ToString("R", c));
        }

        /// <summary>Puts a saved ride back on the cable, moved on by however much game time has passed. Null if it finished meanwhile.</summary>
        public static ElevatorRide Resume(Vessel v, ElevatorBase s, ConfigNode n)
        {
            ElevatorRide e = Attach(v, s);
            e.down = Structure.Num(n, "down") > 0; e.r = Structure.Num(n, "r"); e.speed = Structure.Num(n, "speed"); e.stop = Structure.Num(n, "stop");
            try { e.phase = (Phase)Enum.Parse(typeof(Phase), n.GetValue("phase") ?? "Parked"); } catch (ArgumentException) { e.phase = Phase.Parked; }
            if (e.phase == Phase.Doors) { e.phase = Phase.Moving; e.DoorsOpen = 1; }
            e.Measure(v, Phys.Up(v));
            double away = Math.Max(0, Planetarium.GetUniversalTime() - Structure.Num(n, "ut"));
            if (e.phase == Phase.Moving && MegaMath.Climb(ref e.r, ref e.speed, e.stop, Cfg.ClimbSpeed, Cfg.ClimbAccel, away))
            {
                if (!e.down)
                {
                    double t = v.GetTotalMass(), at = e.r;
                    e.Finish();
                    Phys.ReleaseFromElevator(v, s, at);
                    e.Count(t, at);
                    Ui.Say("The climber arrived while you were away, and let go at " + Phys.Km(at - s.Body.Radius) + ".");
                    return null;
                }
                e.phase = Phase.Arrived;
                MegaScenario.Instance.AddStat("elevatorDown", v.GetTotalMass()); MegaScenario.Count("elevatorRidesDown");
            }
            Phys.Teleport(v, e.Where(), e.Velocity());
            e.Turn(v);
            Ui.Say(e.phase == Phase.Moving ? "Back on the climber, " + Phys.Km(e.r - s.Body.Radius) + " up." : "Back on the climber.");
            return e;
        }

        /// <summary>
        /// Leaving the flight scene: hold the ship where it is, as if parked, so it is not left to fall while nobody is
        /// watching. The saved ride puts it back on the cable later.
        /// </summary>
        public void Park()
        {
            Vessel v = V;
            v.Landed = true; v.landedAt = "Megastructures climber";
        }

        static ElevatorRide Attach(Vessel v, ElevatorBase s)
        {
            ElevatorRide e = v.gameObject.AddComponent<ElevatorRide>();
            e.site = s; e.phase = Phase.Parked; Current = e;
            return e;
        }

        /// <summary>Up, out of the garage, east and north at the base: the frame the ship is held still in.</summary>
        Quaternion Ground()
        {
            Vector3d up = Up(), north = Phys.North(B);
            north = Phys.Norm(Phys.Sub(north, up * Vector3d.Dot(north, up)));
            return Quaternion.LookRotation((Vector3)north, (Vector3)up);
        }

        Vector3d Up() { return Phys.Norm(Phys.Sub(B.GetWorldSurfacePosition(site.lat, site.lon, 0), Phys.Centre(B))); }

        /// <summary>Where the ship's root goes: its lowest point resting on the deck.</summary>
        Vector3d Where() { return B.GetWorldSurfacePosition(site.lat, site.lon, r - B.Radius) + Up() * -bottom; }
        Vector3d Velocity() { Vector3d p = Where(); return B.getRFrmVel(p) + Up() * speed; }

        /// <summary>How far below its root the ship reaches, from its real shape, and how it sits compared with the ground.</summary>
        void Measure(Vessel v, Vector3d up)
        {
            double low = double.MaxValue; Vector3d c = v.transform.position;
            foreach (Part p in v.parts)
                foreach (MeshFilter f in p.GetComponentsInChildren<MeshFilter>())
                {
                    Mesh m = f.sharedMesh; Renderer rr = f.GetComponent<Renderer>();
                    if (m == null || rr == null || !rr.enabled || !f.gameObject.activeInHierarchy || f.gameObject.layer != 0) continue;
                    Transform q = f.transform;
                    if (m.isReadable) { foreach (Vector3 k in m.vertices) low = Math.Min(low, Vector3d.Dot(Phys.Sub(q.TransformPoint(k), c), up)); continue; }
                    Bounds b = m.bounds;
                    for (int i = 0; i < 8; i++)
                        low = Math.Min(low, Vector3d.Dot(Phys.Sub(q.TransformPoint(new Vector3(b.center.x + ((i & 1) == 0 ? -1 : 1) * b.extents.x, b.center.y + ((i & 2) == 0 ? -1 : 1) * b.extents.y, b.center.z + ((i & 4) == 0 ? -1 : 1) * b.extents.z)), c), up));
                }
            bottom = low == double.MaxValue ? -2 : Math.Max(-60, Math.Min(0, low)) - 0.15;
            // The ship keeps whatever way up it was, relative to the ground below it.
            Quaternion g = Ground(), to = Quaternion.FromToRotation((Vector3)up, (Vector3)Up());
            attitude = Quaternion.Inverse(g) * (to * v.transform.rotation);
        }

        void Turn(Vessel v) { Late.Call(v, "SetRotation", Ground() * attitude); }

        /// <summary>Starts moving. From the garage, the roof opens first.</summary>
        public void Go()
        {
            if (phase != Phase.Parked) return;
            phase = down ? Phase.Moving : Phase.Doors; doorClock = 0;
        }

        /// <summary>Changes where the climber stops. Too late to stop short of a point already passed, so it turns back.</summary>
        public void StopAt(double radius) { stop = Math.Max(site.DeckRadius, Math.Min(site.tail, radius)); }

        /// <summary>Lets go right now, keeping the climb speed.</summary>
        public void LetGo()
        {
            Vessel v = V;
            Vector3d p = Where(), vel = Velocity();
            double t = v.GetTotalMass();
            Finish();
            Phys.Teleport(v, p, vel);
            Count(t, r);
            Ui.Say("Let go at " + Phys.Km(r - B.Radius) + ", climbing at " + speed.ToString("N0") + " m/s.");
        }

        /// <summary>Takes the ship off the climber at the bottom and sets it down beside the garage.</summary>
        public void Unload()
        {
            Vessel v = V;
            Finish();
            double la, lo; ElevatorStation.Parking(site, out la, out lo);
            Phys.LowerTo(v, la, lo, false);
        }

        void Count(double tonnes, double at)
        {
            if (down) return;
            MegaScenario.Instance.AddStat("elevatorUp", tonnes);
            if (at >= MegaMath.MinReleaseRadius(Phys.Mu(B), Phys.Omega(B), Phys.LowestSafe(B), site.radius) - 1000) MegaScenario.Count("elevatorRidesUp");
        }

        void Finish() { if (Current == this) Current = null; Destroy(this); }
        void OnDestroy() { if (Current == this) Current = null; }

        void FixedUpdate()
        {
            try { Step(); }
            catch (Exception e) { Debug.LogException(e); Ui.Say("The climber let go: " + e.Message); Finish(); }
        }

        void Step()
        {
            Vessel v = V;
            if (v == null || site == null || v.mainBody != site.Body) { Finish(); return; }
            Late.CallStatic(typeof(OrbitPhysicsManager), "HoldVesselUnpack", 5);      // stay on rails: the climber holds the ship, not its landing legs
            double ut = Planetarium.GetUniversalTime(), dt = double.IsNaN(lastUT) ? 0 : Math.Max(0, ut - lastUT);
            lastUT = ut;
            if (phase == Phase.Doors)
            {
                doorClock += dt; DoorsOpen = Math.Min(1, doorClock / DoorSeconds);
                if (doorClock >= DoorSeconds + 0.5) phase = Phase.Moving;
            }
            else if (phase == Phase.Moving)
            {
                // In the air the climber keeps below the speed of sound, braking on the way down so it enters at that speed.
                // Near the edge of the air the step is cut into one-second pieces, so the limit is followed closely at any warp.
                bool there = false;
                for (double left = dt; left > 1e-9 && !there; )
                {
                    double chunk = NearAir() ? Math.Min(left, 1.0) : left;
                    there = MegaMath.Climb(ref r, ref speed, stop, Top(), Cfg.ClimbAccel, chunk);
                    left -= chunk;
                }
                Warp();
                double h = r - site.DeckRadius;
                DoorsOpen = h < 400 ? 1 : Math.Max(0, DoorsOpen - dt / DoorSeconds);       // shut behind it, open again to arrive
                if (down && h < 3000) DoorsOpen = Math.Min(1, (3000 - h) / 1500);
                if (there)
                {
                    if (down)
                    {
                        phase = Phase.Arrived; speed = 0;
                        MegaScenario.Instance.AddStat("elevatorDown", v.GetTotalMass()); MegaScenario.Count("elevatorRidesDown");
                        Ui.Say("Ground floor. Unload when ready.");
                    }
                    else
                    {
                        double t = v.GetTotalMass(), at = r;
                        Finish();
                        Phys.ReleaseFromElevator(v, site, at);
                        Count(t, at);
                        Ui.Say(Math.Abs(at - site.radius) < 1 ? "Top floor. Welcome to stationary orbit." : "Released at " + Phys.Km(at - B.Radius) + ".");
                        return;
                    }
                }
            }
            else if (phase == Phase.Arrived) DoorsOpen = Math.Max(0, DoorsOpen - dt / DoorSeconds);
            Phys.Move(v, Where(), Velocity());
            Turn(v);
        }

        double AirTop { get { return B.atmosphere ? B.Radius + B.atmosphereDepth : 0; } }
        bool NearAir() { return B.atmosphere && r < AirTop + 150000 && (r <= AirTop || stop < r); }

        /// <summary>Top speed here: slow in the air, and coming down, slow enough to be at that speed by the edge of it.</summary>
        double Top()
        {
            if (!B.atmosphere) return Cfg.ClimbSpeed;
            if (r <= AirTop + 1) return Math.Min(Cfg.ClimbSpeed, Cfg.AirSpeed);
            if (stop < r) return Math.Min(Cfg.ClimbSpeed, Math.Sqrt(Cfg.AirSpeed * Cfg.AirSpeed + 2 * Cfg.ClimbAccel * (r - AirTop)));
            return Cfg.ClimbSpeed;
        }

        /// <summary>Seconds of game time until the climber stops.</summary>
        public double TimeLeft()
        {
            double h = r, s = speed, t = 0;
            while (t < 1e5 && !MegaMath.Climb(ref h, ref s, stop, Cfg.ClimbSpeed, Cfg.ClimbAccel, 5)) t += 5;
            return t;
        }

        /// <summary>
        /// Keeps time warp at a rate the climber can follow, and eases it down near the stop: the highest rate that still
        /// leaves a few real seconds of the ride, so it steps down through the rates instead of dropping to normal early.
        /// </summary>
        void Warp()
        {
            float rate = Convert.ToSingle(Late.GetStatic(typeof(TimeWarp), "CurrentRate"));
            if (rate <= 1.01f) return;
            double s = Math.Abs(stop - r), v = Math.Max(1, Math.Abs(speed));
            double left = s < v * v / (2 * Cfg.ClimbAccel) ? 2 * s / v : s / v + v / (2 * Cfg.ClimbAccel);     // braking already, or still to come
            double allowed = Math.Min(Cfg.MaxWarp, Math.Max(1, left / WarpSeconds));
            if (rate <= allowed + 0.5) return;
            int now = (int)Late.GetStatic(typeof(TimeWarp), "CurrentRateIndex");
            bool physics = false;
            try { physics = Late.GetStatic(typeof(TimeWarp), "WarpMode").ToString() == "LOW"; } catch (MissingMemberException) { }
            float[] rates = Late.Get(Late.GetStatic(typeof(TimeWarp), "fetch"), physics ? "physicsWarpRates" : "warpRates") as float[];
            int best = 0;
            if (rates != null) for (int i = 0; i < rates.Length && i < now; i++) if (rates[i] <= allowed + 0.5) best = i;
            Late.CallStatic(typeof(TimeWarp), "SetRate", best, true, false);
        }
        const double WarpSeconds = 6;     // real seconds of ride the warp always leaves before the stop

        /// <summary>The orbit you would be in if you let go right now.</summary>
        public void IfLetGo(out double pe, out double ap)
        {
            double w = Phys.Omega(B);
            MegaMath.Apsides(Phys.Mu(B), r, w * r, speed, out pe, out ap);
        }
    }
}
