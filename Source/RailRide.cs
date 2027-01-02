using System;
using UnityEngine;

namespace Megastructures
{
    /// <summary>What a shot at a given speed will do.</summary>
    public class Forecast
    {
        public bool escapes; public double ap, pe, homePe, homeAp, peakG, pushG, seconds;

        public static Forecast Make(ITrack s, double speed)
        {
            CelestialBody b = s.Body; RailPath r = s.Path; Forecast f = new Forecast();
            Vector3d o, fw, up; s.Frame(out o, out fw, out up);
            double pf, pu, df, du; r.At(r.Length, out pf, out pu, out df, out du);
            Vector3d at = o + fw * pf + up * pu, c = Phys.Centre(b), rel = Phys.Sub(at, c), vel = (fw * df + up * du) * speed + b.getRFrmVel(at);
            double[] p = { rel.x, rel.y, rel.z }, v = { vel.x, vel.y, vel.z };
            ShotMath.Apsides(Phys.Mu(b), p, v, out f.pe, out f.ap);
            double a = speed * speed / (2 * r.Length);
            f.pushG = a / 9.81; f.seconds = 2 * r.Length / speed;
            // What the crew feels: the push along, the turn, and the sled holding them up against gravity.
            double worst = 0, g = Phys.Mu(b) / (Phys.Sub(at, c).magnitude * Phys.Sub(at, c).magnitude);
            for (double d = 25; d < r.Length; d += 50)
            {
                double x, y, x0, y0, x1, y1;
                r.At(d - 25, out x, out y, out x0, out y0); r.At(d + 25, out x, out y, out x1, out y1);
                double v2 = 2 * a * d, ax = a * (x0 + x1) / 2 + (x1 - x0) / 50 * v2, ay = a * (y0 + y1) / 2 + (y1 - y0) / 50 * v2 + g;
                worst = Math.Max(worst, Math.Sqrt(ax * ax + ay * ay));
            }
            f.peakG = worst / 9.81;

            CelestialBody home = b.referenceBody;
            if (home == null || home == b) return f;
            double t = ShotMath.Escape(Phys.Mu(b), b.sphereOfInfluence, p, v);
            if (t < 0) return f;
            f.escapes = true;
            double ut = Planetarium.GetUniversalTime() + s.Path.Length / Math.Max(1, speed) + t;
            Vector3d mp = Phys.Sub(b.orbit.getPositionAtUT(ut), Phys.Centre(home)), mv = Phys.OrbitVel(b.orbit, ut);
            ShotMath.Apsides(Phys.Mu(home), new[] { mp.x + p[0], mp.y + p[1], mp.z + p[2] }, new[] { mv.x + v[0], mv.y + v[1], mv.z + v[2] }, out f.homePe, out f.homeAp);
            return f;
        }

        /// <summary>Slowest speed that drops the ship to this periapsis radius at the parent world, or 0 if none does.</summary>
        public static double SpeedForHome(ITrack s, double pe, double max)
        {
            double last = 0;
            for (double v = 25; v <= max; v += 25)
            {
                Forecast f = Make(s, v);
                if (f.escapes && f.homePe <= pe)
                {
                    if (last == 0) return v;
                    double lo = last, hi = v;
                    for (int i = 0; i < 12; i++) { double m = (lo + hi) / 2; f = Make(s, m); if (f.escapes && f.homePe <= pe) hi = m; else lo = m; }
                    return hi;
                }
                last = v;
            }
            return 0;
        }
    }

    /// <summary>
    /// Carries a ship along the rail. The rail has no colliders: the ship is steered every physics step, with the
    /// same change of velocity applied to every part, so nothing gets shaken loose.
    /// </summary>
    public class RailRide : MonoBehaviour
    {
        public static RailRide Current;
        public ITrack track;
        /// <summary>The mass driver this ride is on, or null on a tower's crook.</summary>
        public RailSite site { get { return track as RailSite; } }
        public bool fired, armed;      // armed: the hall doors are opening. fired: moving.
        public const double DoorSeconds = 3;
        double wait;
        public double speed, along, now;
        double height = 5, settled, lastUT = double.NaN;
        Quaternion offset = Quaternion.identity;      // the vessel's rotation relative to its control point
        public double Length { get; private set; }     // nose to tail
        public double Middle { get; private set; }     // centre of the ship, metres ahead of the root part
        public double SledAt { get { return along + Middle; } }
        /// <summary>How far above the rail the root part rides.</summary>
        public double Height { get { return height; } }
        /// <summary>Where along the rail the shelf the waiting ship stands on is: just under its tail.</summary>
        public double ShelfAt { get { return along + Middle - Length / 2 - ShelfGap; } }
        public const double ShelfGap = 0.05;
        public const double Start = 40;
        /// <summary>Where the middle of the sled starts. Up a climbing rail, far enough up that a long ship's tail clears the ground.</summary>
        public double startAt = Start;

        public static RailRide Load(Vessel v, ITrack s)
        {
            RailRide r = v.gameObject.AddComponent<RailRide>();
            r.track = s; Current = r;
            r.Measure(v);
            if (s.RideSide < 0) r.startAt = Math.Max(Start, r.Length / 2 + 5);
            r.along = r.startAt - r.Middle;                       // middle of the ship over the middle of the sled
            Vector3d pos, dir, nrm; r.Rail(r.along, out pos, out dir, out nrm);
            // Held on rails for about a second while KSP settles, so start slightly high.
            Vector3d at = pos + nrm * (r.height + 1);
            Phys.Teleport(v, at, v.mainBody.getRFrmVel(at));
            Transform t = Control(v);
            r.offset = Quaternion.Inverse(t.rotation) * v.transform.rotation;
            Quaternion want = Quaternion.LookRotation((Vector3)(nrm * -1.0), (Vector3)dir);
            Late.Call(v, "SetRotation", want * Quaternion.Inverse(t.rotation) * v.transform.rotation);
            return r;
        }

        internal static Transform Control(Vessel v) { return (Late.Get(v, "ReferenceTransform") as Transform) ?? v.transform; }

        // Sled shape, matching the model: deck top, saddle block top, and how far out the blocks sit.
        const double Deck = 0.72, Blocks = 1.22, BlockIn = 1.0, BlockOut = 1.7;

        /// <summary>
        /// Measures the ship from its real shape as it will lie on the sled, nose forward and belly down,
        /// then works out how low it can sit without touching the deck or the saddle blocks.
        /// </summary>
        void Measure(Vessel v)
        {
            Transform t = Control(v);
            Vector3d c = v.transform.position, nose = t.up, down = t.forward, side = Phys.Cross(nose, down);
            double fore = double.MinValue, aft = double.MaxValue, lift = double.MinValue;
            Action<Vector3> point = w =>
            {
                Vector3d d = Phys.Sub(w, c);
                double x = Math.Abs(Vector3d.Dot(d, side)), y = -Vector3d.Dot(d, down), z = Vector3d.Dot(d, nose);
                fore = Math.Max(fore, z); aft = Math.Min(aft, z);
                lift = Math.Max(lift, Deck - y);
                if (x > BlockIn && x < BlockOut) lift = Math.Max(lift, Blocks - y);
            };
            foreach (Part p in v.parts)
                foreach (MeshFilter f in p.GetComponentsInChildren<MeshFilter>())
                {
                    Mesh m = f.sharedMesh; Renderer r = f.GetComponent<Renderer>();
                    if (m == null || r == null || !r.enabled || !f.gameObject.activeInHierarchy || f.gameObject.layer != 0) continue;   // layer 0: solid parts, not flames
                    Transform q = f.transform;
                    if (m.isReadable) { foreach (Vector3 k in m.vertices) point(q.TransformPoint(k)); continue; }
                    Bounds b = m.bounds;
                    for (int i = 0; i < 8; i++)
                        point(q.TransformPoint(new Vector3(b.center.x + ((i & 1) == 0 ? -1 : 1) * b.extents.x, b.center.y + ((i & 2) == 0 ? -1 : 1) * b.extents.y, b.center.z + ((i & 4) == 0 ? -1 : 1) * b.extents.z)));
                }
            if (fore < aft) { fore = 2; aft = -2; lift = 3; }
            height = Math.Max(0.5, Math.Min(15, lift)); Length = fore - aft; Middle = (fore + aft) / 2;
            Debug.Log("[Megastructures] Loaded " + v.vesselName + ": " + Length.ToString("F1") + " m long, middle " + Middle.ToString("F1") + " m from root, root " + height.ToString("F2") + " m above the rail");
        }

        void Rail(double d, out Vector3d pos, out Vector3d dir, out Vector3d nrm)
        {
            Vector3d o, f, u; track.Frame(out o, out f, out u);
            double pf, pu, df, du; track.Path.At(d, out pf, out pu, out df, out du);
            pos = o + f * pf + u * pu; dir = f * df + u * du; nrm = (u * df + f * -du) * track.RideSide;
        }

        public void Fire(double v) { speed = v; armed = true; }

        // ---- firing for a rail skyhook ----
        /// <summary>The rail skyhook this throw is timed for, the pass it is for, and when the sled locks to fire.</summary>
        public Skyhook catchFor;
        public double catchPass = double.NaN, armAt = double.NaN;

        /// <summary>Seconds from the sled starting to move until the ship's middle leaves the end, at this speed.</summary>
        public double ClearSeconds(double s)
        {
            double len = track.Path.Length, push = len - startAt - 20, left = len - Middle - along;
            return 2 * push / s + Math.Max(0, left - push) / s;
        }

        /// <summary>Sets the sled to fire by itself at the moment, and the speed, that put the ship at the hook's tip on its next pass that can be met.</summary>
        public void TimeFor(Skyhook h)
        {
            double ut = Planetarium.GetUniversalTime(), lead = h.coast + ClearSeconds(h.railSpeed) + DoorSeconds + 0.3;
            catchFor = h; speed = h.railSpeed;
            catchPass = h.NextPass(ut + lead + 10); armAt = catchPass - lead;
        }

        public void Untime() { catchFor = null; catchPass = armAt = double.NaN; }

        // ---- leaving the sled ----
        /// <summary>
        /// Takes the ship off the sled, then does then (put it on the lift, or set it down). A ship that has stood on the
        /// shelf in ordinary physics is first taken back onto rails and held on the sled, as a ship was before the shelf,
        /// for a few steps, and only then handed on. Handed on straight from the shelf, it came apart the next time KSP
        /// let it go, wherever that was (0.5.39's log: on the pad it jumped 480 m in one step a moment after, then flew off
        /// at 3 km/s). A ship going up the rail already goes onto rails first this way, and is fine.
        /// </summary>
        public void Leave(Action then)
        {
            leaving = then;
            if (placed <= PlaceSteps || holding) { Action a = then; leaving = null; Stop(true); a(); }
        }
        Action leaving; int leftSteps;
        public const int LeaveSteps = 10;
        public bool Leaving { get { return leaving != null; } }

        // Waiting on the sled before firing, the ship stands on a solid shelf under its tail, as on the tower pad, in
        // ordinary physics, so KSP keeps it and time warp runs as it would on the ground. It is put in place for a few
        // steps, let go onto the shelf, and counted as landed once it has settled. If it will not stay (it slides off
        // or topples), it is held in place every step instead, as before the shelf.
        public bool resting; bool holding, packedToFire; int placed; Vector3d restSpot, lastSpot;
        public const int PlaceSteps = 10;
        public const double DriftLimit = 1.0;

        /// <summary>The ship's centre of mass, or its root if the game will not say.</summary>
        static Vector3d Com(Vessel v)
        {
            try { object c = Late.Get(v, "CoMD"); if (c is Vector3d) return (Vector3d)c; } catch (Exception) { }
            return v.transform.position;
        }


        /// <summary>Takes the ship off the sled. The sled is free for another ship at once.</summary>
        /// <summary>
        /// Takes the ship off the sled. handover: straight onto the lift, which picks it up as it stands, in ordinary
        /// physics on the shelf, just as it picks up a ship from the ground; nothing is changed about it first. (Marking
        /// it flying first told KSP to move it along its orbit while it still stood in physics, and a ship moved across
        /// that way came apart when the lift let KSP have it back at the top.)
        /// </summary>
        public void Stop(bool handover = false)
        {
            if (resting && !handover) { Vessel v = gameObject.GetComponent<Vessel>(); if (v != null) TowerLift.MarkFlying(v); }
            resting = false;
            if (Current == this) Current = null; Destroy(this);
        }

        void OnDestroy() { if (Current == this) Current = null; }

        void FixedUpdate()
        {
            try { Step(); }
            catch (Exception e) { Debug.LogException(e); Ui.Say("The sled let go: " + e.Message); Destroy(this); }
        }

        void Step()
        {
            Vessel v = gameObject.GetComponent<Vessel>();
            if (v == null) { Destroy(this); return; }
            if (track.Carried) { Carry(v); return; }
            if (Phys.Packed(v)) return;
            double dt = Time.fixedDeltaTime;
            if (armed && !fired) { wait += dt; if (wait > DoorSeconds + 0.3) fired = true; }
            Vector3d o, f, u, pos, dir, nrm, me = v.transform.position;
            track.Frame(out o, out f, out u);
            if (fired)
            {
                Vector3d d = Phys.Sub(me, o);
                along = track.Path.Nearest(Vector3d.Dot(d, f), Vector3d.Dot(d, u), along);
            }
            Rail(along, out pos, out dir, out nrm);
            now = Vector3d.Dot(v.srf_velocity, dir);

            if (fired && along >= track.Path.Length)
            {
                track.Cleared(v, now);
                Destroy(this); return;
            }

            double accel = fired ? speed * speed / (2 * (track.Path.Length - startAt - 20)) : 0;
            double target = fired ? Math.Min(speed, Math.Max(0, now) + accel * dt) : 0;
            Vector3d off = Phys.Sub(pos + nrm * height, me);
            if (fired) off = Phys.Sub(off, dir * Vector3d.Dot(off, dir));       // along-track timing is free, side to side is not
            Vector3d pull = off * 4.0;
            if (pull.magnitude > 15) pull = Phys.Norm(pull) * 15;
            Phys.Nudge(v, Phys.Sub(dir * target + pull, v.srf_velocity) + Phys.Up(v) * (Phys.Gravity(v) * dt));
            if (!fired && settled < 10) settled += dt;
            Turn(v, dir, nrm);
        }

        /// <summary>
        /// A ride through air: the ship is held on rails the whole way, like the tower lift, and moved along the track
        /// at the sled's speed, so the air can neither slow it nor turn it over. It comes off rails as it leaves the end.
        /// </summary>
        void Carry(Vessel v)
        {
            if (armed || fired || holding || placed <= PlaceSteps) Late.CallStatic(typeof(OrbitPhysicsManager), "HoldVesselUnpack", 5);
            double ut = Planetarium.GetUniversalTime(), dt = double.IsNaN(lastUT) ? 0 : Math.Max(0, ut - lastUT);
            lastUT = ut;
            if (!armed && catchFor != null && ut >= armAt)
            {
                // Time to lock the sled for the catch. Too late, or still in time warp: wait for the next pass.
                object rate = Late.GetStatic(typeof(TimeWarp), "CurrentRate");
                if (ut - armAt > 1 || Convert.ToDouble(rate) > 1.01) { TimeFor(catchFor); Ui.Say("Missed the moment to fire: set for the next pass, in " + Math.Floor((armAt - ut) / 60) + " min."); }
                else { armed = true; wait = ut - armAt; dt = 0; }
            }
            if (leaving != null)
            {
                // Back onto rails, as for the ride up, and held on the sled for a few steps before it is handed on.
                if (leftSteps == 0)
                {
                    if (resting) { TowerLift.MarkFlying(v); resting = false; }
                    Late.Call(v, "GoOnRails");
                }
                Late.CallStatic(typeof(OrbitPhysicsManager), "HoldVesselUnpack", 5);
                if (++leftSteps > LeaveSteps) { Action a = leaving; leaving = null; Stop(true); a(); return; }
                holding = true;          // placed on the sled every step below, like a ship held there
            }
            if (armed && !packedToFire)
            {
                // Off the shelf and onto rails for the ride: a ship in physics moved this fast tears itself apart.
                packedToFire = true;
                if (resting) { TowerLift.MarkFlying(v); resting = false; }
                if (placed > PlaceSteps) Late.Call(v, "GoOnRails");
                Late.CallStatic(typeof(OrbitPhysicsManager), "HoldVesselUnpack", 5);
            }
            if (!armed && !fired && !holding && ++placed > PlaceSteps)
            {
                // Standing on the shelf: leave it to physics, and only check it stays put.
                Vector3d here = Com(v);
                if (placed == PlaceSteps + 1) { restSpot = lastSpot = here; return; }
                if (Phys.Sub(here, restSpot).magnitude > DriftLimit)
                {
                    holding = true;
                    if (resting) { TowerLift.MarkFlying(v); resting = false; }
                    Debug.Log("[Megastructures] " + v.vesselName + " would not stand on the launch rail's shelf: holding it on the sled instead");
                }
                else
                {
                    bool still = Phys.Sub(here, lastSpot).magnitude < 0.01;
                    lastSpot = here;
                    if (!resting && still && placed > PlaceSteps + 25) resting = TowerLift.MarkLanded(v, track.Name);
                    return;
                }
            }
            if (armed && !fired) { wait += dt; if (wait > DoorSeconds + 0.3) { fired = true; dt = 0; } }
            double end = track.Path.Length - Middle;           // the root's distance along when the middle of the ship leaves the rail
            if (fired)
            {
                double accel = speed * speed / (2 * (track.Path.Length - startAt - 20));
                for (double left = dt; left > 1e-9 && along < end; )
                {
                    double step = Math.Min(left, 0.02);
                    double was = now; now = Math.Min(speed, now + accel * step);
                    along += (was + now) / 2 * step; left -= step;
                }
            }
            Vector3d pos, dir, nrm;
            Rail(Math.Min(along, end), out pos, out dir, out nrm);
            Vector3d at = pos + nrm * height;
            // KSP puts a ship's centre of mass where it is told, not its root part: tell it where the centre of mass goes.
            Vector3d com = Phys.Sub(Com(v), v.transform.position);
            Phys.Move(v, at + com, dir * now + v.mainBody.getRFrmVel(at));
            Late.Call(v, "SetRotation", Quaternion.LookRotation((Vector3)(nrm * -1.0), (Vector3)dir) * offset);
            if (fired && along >= end)
            {
                if (catchFor != null) RailCoast.Start(v, catchFor, catchPass);
                track.Cleared(v, now);
                Destroy(this);
            }
        }

        /// <summary>Keeps the nose pointed along the rail by turning the whole ship as one solid object.</summary>
        void Turn(Vessel v, Vector3d dir, Vector3d nrm)
        {
            Transform t = Control(v);
            Vector3d nose = t.up, belly = t.forward, down = nrm * -1.0;
            Vector3d want = (Phys.Cross(nose, dir) + Phys.Cross(belly, down)) * 2.0;      // radians a second
            if (want.magnitude > 1.5) want = Phys.Norm(want) * 1.5;
            Rigidbody root = v.GetComponent<Rigidbody>();
            if (root == null) return;
            Vector3d change = Phys.Sub(want, root.angularVelocity) * 0.25, c = root.worldCenterOfMass;
            foreach (Part p in v.parts)
            {
                Rigidbody r = p.GetComponent<Rigidbody>();
                if (r == null) continue;
                r.angularVelocity = r.angularVelocity + (Vector3)change;
                r.velocity = r.velocity + (Vector3)Phys.Cross(change, Phys.Sub(r.worldCenterOfMass, c));
            }
        }
    }
}
