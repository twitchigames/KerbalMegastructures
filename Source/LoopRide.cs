using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// A ride on a launch loop. The ship boards a sled at the west station and is carried on rails the whole way, moved
    /// each physics step to where the ride says it is at that moment, so time warp on the climb is fine:
    /// - Climb: up the west ramp, slowly (the air does not matter at a few hundred m/s), easing to a stop at the crest.
    /// - Hitch: the handover. The rotor wakes under the sled, the magnet shoes fold down and lock on, a countdown.
    /// - Run: the shoes bite and the rotor throws the sled along the level track at LoopG.
    /// - Release: the shoes open and the ship flies on, by the player's button, at a set speed, or at a target's speed.
    /// - Brake: not released in time: the sled brakes on the rotor and the ship is set down at the east station.
    /// </summary>
    public class LoopRide : MonoBehaviour
    {
        public static LoopRide Current;
        public enum Phase { Climb, Hitch, Run, Brake }
        public enum Mode { Button, Speed, Target }

        public LaunchLoop loop;
        public Phase phase = Phase.Climb;
        public Mode mode = Mode.Button;
        public double setSpeed = 2300, targetAp = -1;
        public double started, phaseStart, s, speed, runFrom;
        public bool released;
        double stand;        // the ship's centre of mass above the sheath's top
        double[] alongAt, heightAt, arc;      // the line, every Step metres along the ground: full height, and length along the track
        public double crestArc;
        LoopSounds sounds; LoopArcs arcs; GameObject sled;
        bool turned;

        public const double Step = 250, ClimbSpeed = 300, ClimbAccel = 5, HitchSeconds = 7, SledHeight = 1.6;
        public static double Accel { get { return Cfg.LoopG * 9.81; } }

        public Vessel V { get { return GetComponent<Vessel>(); } }

        /// <summary>Loads a ship landed at the west station onto the sled at the foot of the ramp.</summary>
        public static LoopRide Board(Vessel v, LaunchLoop l)
        {
            TowerLift.Unstick(v);
            LoopRide r = v.gameObject.AddComponent<LoopRide>();
            r.loop = l; Current = r;
            r.Prepare();
            double ut = Planetarium.GetUniversalTime();
            r.started = r.phaseStart = ut; r.s = 0; r.speed = 0;
            Vector3d at, dir, up; r.Place(0, out at, out dir, out up);
            r.stand = Math.Min(60, HookModels.Below(v, HookRide.Com(v), up)) + SledHeight;      // a ship more than 60 m below its centre of mass is a measuring slip
            r.Turn(v, dir, up, true);
            r.Place(0, out at, out dir, out up);
            Phys.Teleport(v, at, r.loop.Body.getRFrmVel(at));       // onto rails: from here on it is moved, not flown
            v.Landed = false; v.landedAt = string.Empty;
            r.sounds = new LoopSounds(); r.arcs = new LoopArcs();
            MegaScenario.Count("loopBoardings");
            Debug.Log("[Megastructures] Boarded " + l.name + ": " + v.vesselName + ", " + v.GetTotalMass().ToString("F1") + " t");
            return r;
        }

        /// <summary>The line's full-height profile and the length along the track to each point.</summary>
        void Prepare()
        {
            double span = loop.Span; int n = (int)Math.Ceiling(span / Step) + 1;
            alongAt = new double[n]; heightAt = new double[n]; arc = new double[n];
            double gw = Loops.Ground(loop, 0), ge = Loops.Ground(loop, span);
            for (int i = 0; i < n; i++) { alongAt[i] = Math.Min(span, i * Step); heightAt[i] = loop.Profile(alongAt[i], gw, ge); }
            for (int i = 1; i < n; i++) { double da = alongAt[i] - alongAt[i - 1], dh = heightAt[i] - heightAt[i - 1]; arc[i] = arc[i - 1] + Math.Sqrt(da * da + dh * dh); }
            crestArc = ArcAt(loop.TrackStart);
        }

        double ArcAt(double along)
        {
            double f = along / Step; int i = Math.Max(0, Math.Min(arc.Length - 2, (int)Math.Floor(f)));
            return arc[i] + (arc[i + 1] - arc[i]) * (f - i);
        }

        /// <summary>Ground distance along the line for a length along the track.</summary>
        public double AlongFor(double arcLen)
        {
            int lo = 0, hi = arc.Length - 1;
            if (arcLen <= 0) return 0;
            if (arcLen >= arc[hi]) return alongAt[hi];
            while (hi - lo > 1) { int m = (lo + hi) / 2; if (arc[m] <= arcLen) lo = m; else hi = m; }
            double f = (arcLen - arc[lo]) / Math.Max(1e-9, arc[hi] - arc[lo]);
            return alongAt[lo] + (alongAt[hi] - alongAt[lo]) * f;
        }

        double HeightFor(double along)
        {
            double f = along / Step; int i = Math.Max(0, Math.Min(heightAt.Length - 2, (int)Math.Floor(f)));
            return heightAt[i] + (heightAt[i + 1] - heightAt[i]) * (f - i);
        }

        /// <summary>Where the ship's centre of mass rides at this length along the track, the way along it, and up.</summary>
        public void Place(double arcLen, out Vector3d at, out Vector3d dir, out Vector3d up)
        {
            CelestialBody b = loop.Body;
            double a = AlongFor(arcLen);
            Func<double, Vector3d> point = aa =>
            {
                double la, lo; loop.At(aa, out la, out lo);
                return b.GetWorldSurfacePosition(la, lo, HeightFor(aa) + LoopDrawer.SheathRadius * 2);
            };
            Vector3d p = point(a);
            up = Phys.Norm(Phys.Sub(p, Phys.Centre(b)));
            dir = Phys.Norm(Phys.Sub(point(Math.Min(loop.Span, a + 20)), point(Math.Max(0, a - 20))));
            Vector3d side = Phys.Norm(Phys.Cross(dir, up));
            up = Phys.Cross(side, dir);          // square to the track, tilted with it on the ramps
            at = p + up * stand;
        }

        // ---- the climb: ease up to speed, cruise, ease to a stop at the crest ----
        double ClimbTime { get { double t1 = ClimbSpeed / ClimbAccel, d1 = ClimbSpeed * t1 / 2; return 2 * t1 + Math.Max(0, crestArc - 2 * d1) / ClimbSpeed; } }
        void ClimbAt(double t, out double arcLen, out double v)
        {
            double t1 = ClimbSpeed / ClimbAccel, d1 = ClimbSpeed * t1 / 2, cruise = Math.Max(0, crestArc - 2 * d1) / ClimbSpeed, total = 2 * t1 + cruise;
            if (t <= 0) { arcLen = 0; v = 0; return; }
            if (t < t1) { v = ClimbAccel * t; arcLen = v * t / 2; return; }
            if (t < t1 + cruise) { v = ClimbSpeed; arcLen = d1 + ClimbSpeed * (t - t1); return; }
            if (t < total) { double r = total - t; v = ClimbAccel * r; arcLen = crestArc - v * r / 2; return; }
            v = 0; arcLen = crestArc;
        }
        public double ClimbLeft(double ut) { return Math.Max(0, ClimbTime - (ut - phaseStart)); }

        /// <summary>The track speed the release wants in the chosen mode, or NaN for the button alone.</summary>
        public double WantSpeed()
        {
            if (mode == Mode.Speed) return setSpeed;
            if (mode == Mode.Target && targetAp > 0) return SpeedFor(loop, targetAp);
            return double.NaN;
        }

        /// <summary>Track speed, against the ground, that lets go level at the track's height with this apoapsis radius (or circular at it).</summary>
        public static double SpeedFor(LaunchLoop l, double apRadius)
        {
            CelestialBody b = l.Body; double r = b.Radius + l.Height + LoopDrawer.SheathRadius * 2, mu = Phys.Mu(b);
            double ra = Math.Max(r, apRadius);
            double v = Math.Sqrt(mu * 2 * ra / (r * (r + ra)));
            return v - Phys.Omega(b) * r;      // the ground, and the sled with it, already moves east at the world's turn
        }

        /// <summary>The fastest the track can throw: the whole level track at LoopG.</summary>
        public static double MaxSpeed(LaunchLoop l) { return Math.Sqrt(2 * Accel * Cfg.LoopTrackKm * 1000 * 0.97); }

        void FixedUpdate()
        {
            try { Tick(); }
            catch (Exception e) { Debug.LogException(e); Ui.Say("The loop's sled stopped: " + e.Message); Finish(); }
        }

        void Tick()
        {
            Vessel v = V;
            if (v == null || loop == null || v.mainBody != loop.Body) { Finish(); return; }
            Late.CallStatic(typeof(OrbitPhysicsManager), "HoldVesselUnpack", 5);
            double ut = Planetarium.GetUniversalTime(), t = ut - phaseStart;
            switch (phase)
            {
                case Phase.Climb:
                    ClimbAt(t, out s, out speed);
                    if (t >= ClimbTime) { phase = Phase.Hitch; phaseStart = ut; s = crestArc; speed = 0; NoWarp(); Ui.Say("At the crest. The rotor is waking up."); }
                    break;
                case Phase.Hitch:
                    NoWarp();
                    s = crestArc; speed = 0;
                    if (t >= HitchSeconds) { phase = Phase.Run; phaseStart = ut; runFrom = crestArc; Ui.Say("Go!"); if (sounds != null) sounds.Kick(); }
                    break;
                case Phase.Run:
                    NoWarp();
                    speed = Accel * t; s = runFrom + Accel * t * t / 2;
                    double want = WantSpeed();
                    if (!double.IsNaN(want) && speed >= want) { Release(); return; }
                    double left = AlongToEnd();
                    if (left <= speed * speed / (2 * Accel) + 1500) { phase = Phase.Brake; phaseStart = ut; runFrom = s; setSpeed = speed; Ui.Say("Not let go: braking on the rotor."); }
                    break;
                case Phase.Brake:
                    speed = Math.Max(0, setSpeed - Accel * t); s = runFrom + (setSpeed * setSpeed - speed * speed) / (2 * Accel);
                    if (speed <= 0) { SetDown(); return; }
                    break;
            }
            Vector3d at, dir, up; Place(s, out at, out dir, out up);
            Turn(v, dir, up, false);
            Phys.Move(v, at, dir * speed + loop.Body.getRFrmVel(at));
            Look(at, dir, up, t);
        }

        double AlongToEnd() { return loop.TrackEnd - AlongFor(s); }

        /// <summary>No time warp for the handover and the run: they take seconds, and are the point of the ride.</summary>
        static void NoWarp()
        {
            try { if (Convert.ToInt32(Late.GetStatic(typeof(TimeWarp), "CurrentRateIndex")) > 0) Late.CallStatic(typeof(TimeWarp), "SetRate", 0, true); } catch (Exception) { }
        }

        /// <summary>
        /// Lays the ship along the track, nose first, as a mass driver's crawler does. Only when it has drifted more than a
        /// degree from that, not every step: the track turns slowly, and the ship is on rails.
        /// </summary>
        void Turn(Vessel v, Vector3d dir, Vector3d up, bool first)
        {
            Quaternion want = Quaternion.LookRotation((Vector3)(up * -1), (Vector3)dir);      // the ship's up (its nose) along the track, its belly down
            if (!first && turned && Angle(v.transform.rotation, want) < 1) return;
            Late.Call(v, "SetRotation", want);
            turned = true;
        }

        static double Angle(Quaternion a, Quaternion b)
        {
            Vector3d fa = (Vector3d)(a * new Vector3(0, 1, 0)), fb = (Vector3d)(b * new Vector3(0, 1, 0));
            return Math.Acos(Math.Max(-1, Math.Min(1, Vector3d.Dot(Phys.Norm(fa), Phys.Norm(fb))))) * 180 / Math.PI;
        }

        /// <summary>The shoes open and the ship flies on by itself.</summary>
        public void Release()
        {
            Vessel v = V; if (v == null || released) return;
            released = true;
            Vector3d at, dir, up; Place(s, out at, out dir, out up);
            Vector3d vel = dir * speed + loop.Body.getRFrmVel(at);
            Phys.Move(v, at, vel);
            double pe, ap; Forecast(at, vel, out pe, out ap);
            CelestialBody b = loop.Body;
            MegaScenario.Count("loopRides");
            bool orbit = pe > Phys.LowestSafe(b) - 1;
            if (orbit) MegaScenario.Count("loopOrbits");
            Debug.Log("[Megastructures] Let go off " + loop.name + " at " + speed.ToString("F0") + " m/s, " + Phys.Km(AlongFor(s) - loop.TrackStart) + " along the top: pe " + Phys.Km(pe - b.Radius) + (double.IsInfinity(ap) ? ", escaping" : ", ap " + Phys.Km(ap - b.Radius)));
            ReleaseSettle.Start(v, false, "Off the launch loop");
            if (sounds != null) sounds.Release();
            Ui.Say("Let go at " + speed.ToString("N0") + " m/s. " + (double.IsInfinity(ap) ? "Leaving " + b.bodyName + "'s pull." : "Apoapsis " + Phys.Km(ap - b.Radius) + ", periapsis " + Phys.Km(pe - b.Radius) + (orbit ? ": in orbit." : ".")));
            Finish();
        }

        /// <summary>Periapsis and apoapsis radius for a state in the world.</summary>
        public void Forecast(Vector3d at, Vector3d vel, out double pe, out double ap)
        {
            CelestialBody b = loop.Body; Vector3d r = Phys.Sub(at, Phys.Centre(b));
            ShotMath.Apsides(Phys.Mu(b), new[] { r.x, r.y, r.z }, new[] { vel.x, vel.y, vel.z }, out pe, out ap);
        }

        /// <summary>Braked to a stop without letting go: carried down the east ramp and set down at the east station.</summary>
        void SetDown()
        {
            Vessel v = V; CelestialBody b = loop.Body;
            double la, lo; ShotMath.Walk(loop.East.Lat, loop.East.Lon, 180, 400 / b.Radius, out la, out lo);
            Finish();
            Phys.LowerTo(v, la, lo, false);
            Ui.Say("The sled brought the ship back down the east ramp, to " + loop.East.Name + ".");
        }

        /// <summary>The sled under the ship, the handover's arcs and the sounds.</summary>
        void Look(Vector3d at, Vector3d dir, Vector3d up, double t)
        {
            if (sled == null) { try { sled = ElevatorStation.Model("sled"); } catch (Exception) { sled = new GameObject("MegaLoopSled"); } }
            sled.transform.position = (Vector3)(at + up * (0.2 - stand));
            sled.transform.rotation = Quaternion.LookRotation((Vector3)dir, (Vector3)up);
            double shoes = phase == Phase.Hitch ? Math.Max(0, Math.Min(1, (t - 2) / 1.5)) : phase == Phase.Run || phase == Phase.Brake ? 1 : 0;
            bool crackle = phase == Phase.Hitch && t > 3.2 || phase == Phase.Run && t < 3;
            if (arcs != null) arcs.Tick(at + up * -stand, dir, up, shoes, crackle);
            if (sounds != null) sounds.Tick(at, phase, t, speed);
        }

        void Finish()
        {
            if (Current == this) Current = null;
            if (sled != null) Destroy(sled);
            sled = null;
            if (arcs != null) arcs.Stop();
            if (sounds != null) sounds.Stop();
            Destroy(this);
        }

        void OnDestroy() { if (Current == this) Current = null; if (sled != null) Destroy(sled); if (arcs != null) arcs.Stop(); if (sounds != null) sounds.Stop(); }
    }

    /// <summary>
    /// The handover's lightning: the magnet shoes, four violet lines from the sled's sides down to the sheath as they
    /// fold down and lock on, and jagged arcs crackling along the sheath as they bite on the rotor.
    /// </summary>
    public class LoopArcs
    {
        readonly List<LineRenderer> lines = new List<LineRenderer>();
        static Material mat;
        readonly System.Random rnd = new System.Random();
        static readonly Color Violet = new Color(0.8f, 0.5f, 1f, 1);
        const int Points = 8;

        LineRenderer Make()
        {
            if (mat == null) mat = new Material(Visuals.LineShader());
            GameObject g = new GameObject("MegaLoopArc"); g.layer = 15;
            LineRenderer l = g.AddComponent<LineRenderer>();
            l.material = mat; l.positionCount = Points; l.useWorldSpace = true;
            l.startWidth = 0.25f; l.endWidth = 0.1f;
            l.startColor = Violet; l.endColor = new Color(Violet.r, Violet.g, Violet.b, 0.4f);
            return l;
        }

        public void Tick(Vector3d sledBase, Vector3d dir, Vector3d up, double shoes, bool crackle)
        {
            while (lines.Count < 4) lines.Add(Make());
            Vector3d side = Phys.Norm(Phys.Cross(dir, up));
            for (int i = 0; i < 4; i++)
            {
                LineRenderer l = lines[i];
                bool on = shoes > 0;
                l.gameObject.SetActive(on);
                if (!on) continue;
                double fore = (i < 2 ? 1 : -1) * 3, lr = (i % 2 == 0 ? 1 : -1);
                Vector3d from = sledBase + dir * fore + side * (lr * 2.2), to = sledBase + dir * fore + side * (lr * 2.2 * (1 - shoes) + lr * 0.4 * shoes) + up * (-LoopDrawer.SheathRadius * shoes);
                for (int k = 0; k < Points; k++)
                {
                    double f = k / (double)(Points - 1);
                    Vector3d p = from + Phys.Sub(to, from) * f;
                    if (crackle && k > 0 && k < Points - 1) p = p + dir * ((rnd.NextDouble() - 0.5) * 1.6) + side * ((rnd.NextDouble() - 0.5) * 1.2);
                    l.SetPosition(k, (Vector3)p);
                }
                float w = crackle ? 0.35f + (float)rnd.NextDouble() * 0.3f : 0.2f;
                l.startWidth = w; l.endWidth = w * 0.4f;
            }
        }

        public void Stop() { foreach (LineRenderer l in lines) if (l != null) UnityEngine.Object.Destroy(l.gameObject); lines.Clear(); }
    }

    /// <summary>
    /// The ride's sounds, from the rail's set: the motor's hum for the climb, rising as the rotor wakes at the crest, a
    /// klaxon and a clunk as the shoes lock, the banks dumping at the kick, the motor howling up with speed, and the
    /// release. On an object of their own, never the ship's.
    /// </summary>
    public class LoopSounds
    {
        const string Path = "Megastructures/Sounds/";
        GameObject spot; AudioSource motor, klaxon, clunk, dump, release;
        bool broken, klaxoned, clunked;

        static AudioSource Make(GameObject on, string clip, bool loop)
        {
            AudioClip c = GameDatabase.Instance.GetAudioClip(Path + clip);
            if (c == null) throw new InvalidOperationException("Sound missing: " + clip);
            AudioSource s = on.AddComponent<AudioSource>();
            s.clip = c; s.loop = loop; s.playOnAwake = false;
            s.spatialBlend = 1; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 20; s.maxDistance = 600; s.dopplerLevel = 0;
            return s;
        }

        static float Volume { get { try { return Convert.ToSingle(Late.GetStatic(typeof(GameSettings), "SHIP_VOLUME")); } catch (Exception) { return 1; } } }

        public void Tick(Vector3d at, LoopRide.Phase phase, double t, double speed)
        {
            if (broken) return;
            try
            {
                if (spot == null)
                {
                    spot = new GameObject("MegaLoopSounds");
                    motor = Make(spot, "motor.wav", true); klaxon = Make(spot, "klaxon.wav", false); clunk = Make(spot, "release.wav", false);
                    dump = Make(spot, "dump.wav", false); release = Make(spot, "release.wav", false);
                }
                spot.transform.position = (Vector3)at;
                float vol = Volume;
                if (!motor.isPlaying) motor.Play();
                double pitch = phase == LoopRide.Phase.Climb ? 0.45 + speed / LoopRide.ClimbSpeed * 0.25
                    : phase == LoopRide.Phase.Hitch ? 0.55 + Math.Min(1, t / LoopRide.HitchSeconds) * 0.6
                    : 1.1 + speed / 2500 * 1.2;
                motor.pitch = (float)pitch; motor.volume = vol * (phase == LoopRide.Phase.Climb ? 0.35f : 0.9f);
                if (phase == LoopRide.Phase.Hitch && !klaxoned) { klaxoned = true; klaxon.volume = vol; klaxon.Play(); }
                if (phase == LoopRide.Phase.Hitch && t > 3.5 && !clunked) { clunked = true; clunk.volume = vol; clunk.pitch = 0.7f; clunk.Play(); }
            }
            catch (Exception e) { broken = true; Debug.Log("[Megastructures] Loop sounds off: " + e.Message); }
        }

        public void Kick() { try { if (dump != null) { dump.volume = Volume; dump.Play(); } } catch (Exception) { } }
        public void Release() { try { if (release != null) { release.volume = Volume; release.Play(); } } catch (Exception) { } }
        public void Stop()
        {
            // The release clank plays on after the ride ends; the rest stop now. The object goes once it has finished.
            if (spot == null) return;
            try { if (motor != null) motor.Stop(); } catch (Exception) { }
            GameObject g = spot; spot = null;
            try { Late.CallStatic(typeof(UnityEngine.Object), "Destroy", g, 3f); } catch (Exception) { UnityEngine.Object.Destroy(g); }
        }
    }
}
