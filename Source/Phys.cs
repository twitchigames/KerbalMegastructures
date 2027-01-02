using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>Everything that touches vessels and orbits.</summary>
    public static class Phys
    {
        public const string DriverPart = "megaMassDriver";
        public const string ScannerPart = "megaSurveyScanner", BigCanister = "megaCanister", SmallCanister = "megaCanisterSmall";
        public const string CounterPart = "megaCounterweight";
        public const string RingPart = "megaRingSegment";
        public const double BoardRange = 2500, DriverRange = 1000, ElevatorMaxLat = 2, RingMaxLat = 3;

        // ---- vectors ----
        public static Vector3d Sub(Vector3d a, Vector3d b) { return new Vector3d(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static Vector3d Cross(Vector3d a, Vector3d b)
        {
            return new Vector3d(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        }
        public static Vector3d Norm(Vector3d a) { return a * (1.0 / Math.Max(1e-12, a.magnitude)); }
        /// <summary>World axes and orbit axes have y and z swapped.</summary>
        public static Vector3d Swap(Vector3d a) { return new Vector3d(a.x, a.z, a.y); }

        // ---- bodies ----
        static readonly Dictionary<string, double> mus = new Dictionary<string, double>();
        public static double Mu(CelestialBody b)
        {
            double mu;
            if (mus.TryGetValue(b.bodyName, out mu)) return mu;
            double a = b.Radius * 2;
            Orbit o = new Orbit(0, 0, a, 0, 0, 0, 0, b);
            mu = 4 * Math.PI * Math.PI * a * a * a / (o.period * o.period);
            if (double.IsNaN(mu) || double.IsInfinity(mu) || mu <= 0) mu = b.GeeASL * 9.81 * b.Radius * b.Radius;
            return mus[b.bodyName] = mu;
        }

        /// <summary>Orbital velocity in world axes.</summary>
        public static Vector3d OrbitVel(Orbit o, double ut) { return Swap((Vector3d)Late.Call(o, "getOrbitalVelocityAtUT", ut)); }

        public static bool IsStar(CelestialBody b) { return b == null || b.referenceBody == null || b.referenceBody == b; }

        public static double Omega(CelestialBody b) { return 2 * Math.PI / Math.Abs(b.rotationPeriod); }
        public static double Sync(CelestialBody b) { return MegaMath.SyncRadius(Mu(b), b.rotationPeriod); }
        public static double LowestSafe(CelestialBody b) { return b.Radius + (b.atmosphere ? b.atmosphereDepth : 0) + 5000; }
        public static Vector3d Centre(CelestialBody b) { return b.GetWorldSurfacePosition(0, 0, -b.Radius); }
        public static Vector3d North(CelestialBody b) { return Norm(Sub(b.GetWorldSurfacePosition(90, 0, 0), Centre(b))); }

        public static double Terrain(CelestialBody b, double lat, double lon)
        {
            double h = RawTerrain(b, lat, lon);
            return b.ocean ? Math.Max(0, h) : h;
        }

        /// <summary>Height of the solid ground, even under the sea.</summary>
        public static double RawTerrain(CelestialBody b, double lat, double lon)
        {
            return b.pqsController == null ? 0 : b.pqsController.GetSurfaceHeight(b.GetRelSurfaceNVector(lat, lon)) - b.Radius;
        }

        // ---- vessels ----
        public static Vector3d Pos(Vessel v) { return v.transform.position; }
        public static double GroundDistance(CelestialBody b, double lat1, double lon1, double lat2, double lon2)
        {
            Vector3d a = Norm(Sub(b.GetWorldSurfacePosition(lat1, lon1, 0), Centre(b)));
            Vector3d c = Norm(Sub(b.GetWorldSurfacePosition(lat2, lon2, 0), Centre(b)));
            return Sub(a, c).magnitude * b.Radius;
        }

        public static uint FindPart(Vessel v, string name, ICollection<uint> skip)
        {
            if (v == null) return 0;
            if (v.loaded)
            {
                foreach (Part p in v.parts)
                    if (p.partInfo != null && p.partInfo.name == name && (skip == null || !skip.Contains(p.flightID))) return p.flightID;
            }
            else if (v.protoVessel != null)
                foreach (ProtoPartSnapshot p in v.protoVessel.protoPartSnapshots)
                    if (p.partName == name && (skip == null || !skip.Contains(p.flightID))) return p.flightID;
            return 0;
        }

        public static bool HasPart(Vessel v, string name) { return FindPart(v, name, null) != 0; }

        public const string Parts = "StationParts", Cable = "MunarCable", CablePart = "megaCableCask", Magnets = "MinmusMagnets", MagnetPart = "megaMagnetCask";
        public const double PartsDensity = 0.01;   // tonnes a unit, as in Resources.cfg

        public static double PartsAboard(Vessel v)
        {
            double t = 0;
            foreach (Part p in v.parts) { PartResource r = p.Resources[Parts]; if (r != null) t += r.amount * PartsDensity; }
            return t;
        }

        /// <summary>Tonnes of a cask resource (cable or magnets) aboard.</summary>
        public static double Aboard(Vessel v, string res)
        {
            double t = 0;
            foreach (Part p in v.parts) { PartResource r = p.Resources[res]; if (r != null) t += r.amount * PartsDensity; }
            return t;
        }
        /// <summary>Room for more of a cask resource in this ship's casks, in tonnes.</summary>
        public static double Room(Vessel v, string res)
        {
            double t = 0;
            foreach (Part p in v.parts) { PartResource r = p.Resources[res]; if (r != null) t += (r.maxAmount - r.amount) * PartsDensity; }
            return t;
        }
        /// <summary>Fills the ship's casks with up to this much of a cask resource. Returns the tonnes loaded.</summary>
        public static double Load(Vessel v, string res, double tonnes)
        {
            double done = 0;
            foreach (Part p in v.parts)
            {
                PartResource r = p.Resources[res];
                if (r == null) continue;
                double add = Math.Min(r.maxAmount - r.amount, (tonnes - done) / PartsDensity);
                if (add <= 0) continue;
                r.amount += add; done += add * PartsDensity;
            }
            return done;
        }
        public static double MagnetsAboard(Vessel v) { return Aboard(v, Magnets); }
        /// <summary>A stretch of game time in Kerbin days (6 hours), hours and minutes: "2 d 3 h", "4 h 10 min".</summary>
        public static string Duration(double s)
        {
            if (double.IsNaN(s) || s < 0) return "?";
            long m = (long)Math.Round(s / 60), d = m / 360, h = m % 360 / 60, mm = m % 60;
            if (d > 0) return d + " d " + h + " h";
            return h > 0 ? h + " h " + mm + " min" : mm + " min";
        }
        /// <summary>Whether the ship has any cask, of any size, for this resource.</summary>
        public static bool HasCask(Vessel v, string res)
        {
            foreach (Part p in v.parts) { PartResource r = p.Resources[res]; if (r != null && r.maxAmount > 0) return true; }
            return false;
        }

        public static double CableAboard(Vessel v)
        {
            double t = 0;
            foreach (Part p in v.parts) { PartResource r = p.Resources[Cable]; if (r != null) t += r.amount * PartsDensity; }
            return t;
        }

        /// <summary>Room for more cable in this ship's casks, in tonnes.</summary>
        public static double CableRoom(Vessel v)
        {
            double t = 0;
            foreach (Part p in v.parts) { PartResource r = p.Resources[Cable]; if (r != null) t += (r.maxAmount - r.amount) * PartsDensity; }
            return t;
        }

        /// <summary>Fills the ship's casks with up to this much cable. Returns the tonnes loaded.</summary>
        public static double LoadCable(Vessel v, double tonnes)
        {
            double done = 0;
            foreach (Part p in v.parts)
            {
                PartResource r = p.Resources[Cable];
                if (r == null) continue;
                double add = Math.Min(r.maxAmount - r.amount, (tonnes - done) / PartsDensity);
                if (add <= 0) continue;
                r.amount += add; done += add * PartsDensity;
            }
            return done;
        }

        public static double Charge(Vessel v)
        {
            double t = 0;
            foreach (Part p in v.parts) { PartResource r = p.Resources["ElectricCharge"]; if (r != null) t += r.amount; }
            return t;
        }

        public static void Drain(Vessel v, double amount) { Drain(v, amount, "ElectricCharge"); }
        public static void Drain(Vessel v, double amount, string resource)
        {
            foreach (Part p in v.parts)
            {
                PartResource r = p.Resources[resource];
                if (r == null || amount <= 0) continue;
                double take = Math.Min(r.amount, amount);
                r.amount -= take; amount -= take;
            }
        }

        static double Inclination(Orbit o) { return Math.Abs(MegaMath.WrapDegrees(o.inclination)); }

        public static bool IsStationary(Vessel v)
        {
            if (v.LandedOrSplashed) return false;
            Orbit o = v.orbit; double s = Sync(v.mainBody);
            return s < v.mainBody.sphereOfInfluence && Math.Abs(o.semiMajorAxis / s - 1) < 0.01 && o.eccentricity < 0.02 && Inclination(o) < 3;
        }

        /// <summary>Null if the orbit would do for a ring segment, otherwise what is wrong with it.</summary>
        public static string RingOrbitProblem(Vessel v, Structure ring)
        {
            if (v.LandedOrSplashed) return "Get into orbit first.";
            Orbit o = v.orbit; CelestialBody b = v.mainBody;
            if (Inclination(o) > 1.5) return "Orbit must be equatorial, eastward (inclination under 1.5°, now " + Inclination(o).ToString("F1") + "°).";
            if (o.eccentricity > 0.01) return "Orbit must be circular (eccentricity under 0.01, now " + o.eccentricity.ToString("F3") + ").";
            if (o.semiMajorAxis < LowestSafe(b)) return "Too low: needs at least " + Km(LowestSafe(b) - b.Radius) + ".";
            if (ring == null && o.semiMajorAxis > b.Radius * 1.5) return "Too high: keep the ring under " + Km(b.Radius * 0.5) + ".";
            if (ring != null && Math.Abs(o.semiMajorAxis - ring.radius) > 5000) return "Match the ring altitude of " + Km(ring.radius - b.Radius) + " (within 5 km).";
            return null;
        }

        public static bool AtRing(Vessel v, Structure ring)
        {
            return !v.LandedOrSplashed && ring != null && Math.Abs(v.orbit.semiMajorAxis - ring.radius) < 15000
                && v.orbit.eccentricity < 0.02 && Inclination(v.orbit) < 3;
        }

        public static string Km(double m)
        {
            if (double.IsInfinity(m)) return "escape";
            return m >= 1e7 ? (m / 1e6).ToString("N1") + " Mm" : (m / 1000).ToString("N0") + " km";
        }

        /// <summary>A distance for closing in on something: km far off, then metres, then centimetres.</summary>
        public static string Close(double m)
        {
            if (double.IsNaN(m) || double.IsInfinity(m)) return "?";
            m = Math.Abs(m);
            if (m >= 10000) return (m / 1000).ToString("N0") + " km";
            if (m >= 1000) return (m / 1000).ToString("N1") + " km";
            if (m >= 10) return m.ToString("N0") + " m";
            if (m >= 1) return m.ToString("N1") + " m";
            return (m * 100).ToString("N0") + " cm";
        }

        /// <summary>A speed for closing in on something: m/s, then cm/s.</summary>
        public static string CloseSpeed(double v)
        {
            if (double.IsNaN(v)) return "?";
            v = Math.Abs(v);
            if (v >= 10) return v.ToString("N0") + " m/s";
            if (v >= 1) return v.ToString("N1") + " m/s";
            return (v * 100).ToString("N0") + " cm/s";
        }

        // ---- moving things ----

        /// <summary>
        /// Puts a vessel on the orbit through this world position with this inertial velocity.
        /// Same sequence HyperEdit uses: clear landed state, hold everything on rails, rewrite the orbit.
        /// </summary>
        /// <summary>Sets a vessel's situation by name (LANDED, FLYING and so on), found by reflection.</summary>
        public static void Situation(Vessel v, string name)
        {
            System.Reflection.FieldInfo f = v.GetType().GetField("situation");
            if (f != null) { f.SetValue(v, f.FieldType == typeof(string) ? (object)name : Enum.Parse(f.FieldType, name)); return; }
            System.Reflection.PropertyInfo p = v.GetType().GetProperty("situation");
            if (p != null && p.CanWrite) p.SetValue(v, Enum.Parse(p.PropertyType, name), null);
        }

        /// <summary>
        /// Turns a ship that is on rails to face a new way, every part with it. KSP's own SetRotation moves the parts
        /// round the root but leaves each part facing the way it did, which is fine for the small turns of the tower
        /// lift and the elevator; on the skyhook the ship turns half way round, and its parts ended up overlapping,
        /// so it blew apart when physics started again.
        /// </summary>
        public static void TurnPacked(Vessel v, Quaternion want)
        {
            Transform root = v.transform;
            Quaternion d = want * Quaternion.Inverse(root.rotation);
            Vector3d o = (Vector3d)root.position;
            foreach (Part p in v.parts)
            {
                Transform t = p.transform;
                if (t == root) continue;
                Vector3 off = (Vector3)Sub((Vector3d)t.position, o);
                t.position = (Vector3)(o + (Vector3d)(d * off));
                t.rotation = d * t.rotation;
            }
            root.rotation = want;
        }

        public static void Teleport(Vessel v, Vector3d worldPos, Vector3d worldVel)
        {
            CelestialBody b = v.mainBody;
            double ut = Planetarium.GetUniversalTime();
            Orbit n = new Orbit(0, 0, b.Radius * 2, 0, 0, 0, ut, b);
            n.UpdateFromStateVectors(Swap(Sub(worldPos, Centre(b))), Swap(worldVel), b, ut);
            if (double.IsNaN(n.semiMajorAxis) || double.IsNaN(n.meanAnomalyAtEpoch)) throw new InvalidOperationException("Computed orbit is not valid");

            v.Landed = false; v.Splashed = false; v.landedAt = string.Empty;
            if (v.loaded)
            {
                Late.CallStatic(typeof(OrbitPhysicsManager), "HoldVesselUnpack", 60);
                foreach (Vessel other in FlightGlobals.Vessels.ToArray()) if (other.loaded) Late.Call(other, "GoOnRails");
            }
            SetOrbit(v, n, ut);
            if (v == FlightGlobals.ActiveVessel) ResetFrame();
        }

        /// <summary>
        /// Above about 750 m/s KSP moves the whole world past the active ship instead of moving the ship (Krakensbane),
        /// and remembers that speed. Teleport a ship that was in orbit down to the ground and the remembered speed is
        /// still there when it comes off rails: it arrives moving at orbital speed through the air, red hot. So zero it.
        /// The signature changed in 1.12 (it gained a bool), so it is found by name.
        /// </summary>
        public static void ResetFrame()
        {
            try
            {
                Type k = Type.GetType("Krakensbane, Assembly-CSharp");
                if (k == null) return;
                foreach (var m in k.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                {
                    if (m.Name != "ResetVelocityFrame") continue;
                    var ps = m.GetParameters();
                    if (ps.Length == 0) { m.Invoke(null, null); return; }
                    if (ps.Length == 1 && ps[0].ParameterType == typeof(bool)) { m.Invoke(null, new object[] { true }); return; }
                }
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>
        /// Rewrites the orbit of a vessel that is already on rails, without touching anything else. The elevator
        /// climber calls this every physics step.
        /// </summary>
        public static void Move(Vessel v, Vector3d worldPos, Vector3d worldVel)
        {
            CelestialBody b = v.mainBody;
            double ut = Planetarium.GetUniversalTime();
            Orbit n = new Orbit(0, 0, b.Radius * 2, 0, 0, 0, ut, b);
            n.UpdateFromStateVectors(Swap(Sub(worldPos, Centre(b))), Swap(worldVel), b, ut);
            if (double.IsNaN(n.semiMajorAxis) || double.IsNaN(n.meanAnomalyAtEpoch)) throw new InvalidOperationException("Computed orbit is not valid");
            SetOrbit(v, n, ut);
        }

        static void SetOrbit(Vessel v, Orbit n, double ut)
        {
            CelestialBody b = v.mainBody;
            object driver = Late.Get(v, "orbitDriver");
            Orbit o = v.orbit;
            o.inclination = n.inclination; o.eccentricity = n.eccentricity; o.semiMajorAxis = n.semiMajorAxis;
            o.LAN = n.LAN; o.argumentOfPeriapsis = n.argumentOfPeriapsis;
            o.meanAnomalyAtEpoch = n.meanAnomalyAtEpoch; o.epoch = n.epoch; o.referenceBody = b;
            Late.Call(o, "Init");
            Late.Call(o, "UpdateFromUT", ut);
            Late.Set(driver, "pos", Swap((Vector3d)Late.Get(o, "pos")));
            Late.Set(driver, "vel", Late.Get(o, "vel"));
        }

        /// <summary>Lets go of the elevator at this radius: position fixed over the base, velocity that of the turning planet.</summary>
        public static void ReleaseFromElevator(Vessel v, ElevatorBase e, double radius)
        {
            CelestialBody b = v.mainBody;
            Vessel station = Math.Abs(radius - e.radius) < 1 ? FindStation(e) : null;
            if (station != null && station != v)
            {
                double ut = Planetarium.GetUniversalTime();
                Vector3d at = station.orbit.getPositionAtUT(ut);
                Vector3d vel = Swap((Vector3d)Late.Call(station.orbit, "getOrbitalVelocityAtUT", ut));
                Teleport(v, at + Norm(Sub(Centre(b), at)) * 300, vel);
                return;
            }
            Vector3d p = b.GetWorldSurfacePosition(e.lat, e.lon, radius - b.Radius);
            Teleport(v, p, b.getRFrmVel(p));
        }

        /// <summary>The counterweight vessel, if it is still sitting at the top of its elevator.</summary>
        public static Vessel FindStation(ElevatorBase e)
        {
            Vector3d top = e.Body.GetWorldSurfacePosition(e.lat, e.lon, e.radius - e.Body.Radius);
            double ut = Planetarium.GetUniversalTime();
            foreach (Vessel v in FlightGlobals.Vessels)
                if (v.mainBody == e.Body && HasPart(v, CounterPart) && IsStationary(v)
                    && Sub(v.orbit.getPositionAtUT(ut), top).magnitude < 250000) return v;
            return null;
        }

        public static bool AtElevatorTop(Vessel v, ElevatorBase e)
        {
            if (v.LandedOrSplashed || !IsStationary(v) || v.mainBody != e.Body) return false;
            return TopGap(v, e) < TopRange && ((Vector3d)v.srf_velocity).magnitude < TopSpeed;
        }
        /// <summary>How far the ship is from the climber's dock at the top of the cable, in metres.</summary>
        public static double TopGap(Vessel v, ElevatorBase e)
        {
            Vector3d top = e.Body.GetWorldSurfacePosition(e.lat, e.lon, e.radius - e.Body.Radius);
            return Sub(Pos(v), top).magnitude;
        }
        /// <summary>Boarding the climber at the top is docking: this close to the dock, and this slow against it (it turns with the world).</summary>
        public const double TopRange = 500, TopSpeed = 5, TopNear = 50000;

        public static void ToRingOrbit(Vessel v, Structure ring)
        {
            CelestialBody b = v.mainBody;
            // A kilometre above the ring itself, so you arrive looking at it and not inside it.
            Vector3d p = b.GetWorldSurfacePosition(0.01, v.longitude, ring.radius - b.Radius + 1000);
            double r = Sub(p, Centre(b)).magnitude;
            Teleport(v, p, Norm(b.getRFrmVel(p)) * MegaMath.CircularSpeed(Mu(b), r));
        }

        public static void Sling(Vessel v, double dv)
        {
            double ut = Planetarium.GetUniversalTime();
            Vector3d vel = Swap((Vector3d)Late.Call(v.orbit, "getOrbitalVelocityAtUT", ut));
            Teleport(v, v.orbit.getPositionAtUT(ut), vel + Norm(vel) * dv);
        }

        public static void LowerTo(Vessel v, double lat, double lon, bool bellyDown)
        {
            CelestialBody b = v.mainBody;
            Vector3d p = b.GetWorldSurfacePosition(lat, lon, Terrain(b, lat, lon) + 300);
            Teleport(v, p, b.getRFrmVel(p));
            Vector3 newUp = Norm(Sub(p, Centre(b)));
            Transform t = v.transform;
            Vector3 now = bellyDown ? t.forward * -1f : t.up;
            Late.Call(v, "SetRotation", Quaternion.FromToRotation(now, newUp) * t.rotation);
            TetherBrake old = v.gameObject.GetComponent<TetherBrake>();
            if (old != null) UnityEngine.Object.Destroy(old);
            v.gameObject.AddComponent<TetherBrake>();
        }

        public static bool Packed(Vessel v) { return (bool)Late.Get(v, "packed"); }
        /// <summary>How far below its root the ship reaches along this direction, from its real shape, as a negative number.</summary>
        public static double Underside(Vessel v, Vector3d up) { return Underside(v, up, v.transform.position); }

        /// <summary>How far the ship reaches below point c, along up (negative), a little spare included.</summary>
        public static double Underside(Vessel v, Vector3d up, Vector3d c)
        {
            double low = double.MaxValue;
            foreach (Part p in v.parts)
                foreach (MeshFilter f in p.GetComponentsInChildren<MeshFilter>())
                {
                    Mesh m = f.sharedMesh; Renderer rr = f.GetComponent<Renderer>();
                    if (m == null || rr == null || !rr.enabled || !f.gameObject.activeInHierarchy || f.gameObject.layer != 0) continue;
                    Transform q = f.transform;
                    if (m.isReadable) { foreach (Vector3 k in m.vertices) low = Math.Min(low, Vector3d.Dot(Sub(q.TransformPoint(k), c), up)); continue; }
                    Bounds b = m.bounds;
                    for (int i = 0; i < 8; i++)
                        low = Math.Min(low, Vector3d.Dot(Sub(q.TransformPoint(new Vector3(b.center.x + ((i & 1) == 0 ? -1 : 1) * b.extents.x, b.center.y + ((i & 2) == 0 ? -1 : 1) * b.extents.y, b.center.z + ((i & 4) == 0 ? -1 : 1) * b.extents.z)), c), up));
                }
            return low == double.MaxValue ? -2 : Math.Max(-60, Math.Min(0, low)) - 0.15;
        }

        /// <summary>Compass bearing in degrees from one place to another on the same world.</summary>
        public static double Bearing(CelestialBody b, double lat0, double lon0, double lat1, double lon1)
        {
            Vector3d d = Sub(b.GetWorldSurfacePosition(lat1, lon1, 0), b.GetWorldSurfacePosition(lat0, lon0, 0));
            double a = Math.Atan2(Vector3d.Dot(d, Aim(b, lat0, lon0, 90, 0)), Vector3d.Dot(d, Aim(b, lat0, lon0, 0, 0))) * 180 / Math.PI;
            return (a + 360) % 360;
        }

        public static void Nudge(Vessel v, Vector3d dv) { Late.Call(v, "ChangeWorldVelocity", dv); }
        public static Vector3d Up(Vessel v) { return Norm(Sub(Pos(v), Centre(v.mainBody))); }
        public static double Gravity(Vessel v) { double r = Sub(Pos(v), Centre(v.mainBody)).magnitude; return Mu(v.mainBody) / (r * r); }

        public static Vector3d Aim(CelestialBody b, double lat, double lon, double heading, double elevation)
        {
            Vector3d up = Norm(Sub(b.GetWorldSurfacePosition(lat, lon, 0), Centre(b)));
            Vector3d n = North(b);
            Vector3d north = Norm(Sub(n, up * Vector3d.Dot(n, up)));
            Vector3d east = Norm(b.GetWorldSurfacePosition(lat, lon + 0.01, 0) + b.GetWorldSurfacePosition(lat, lon, 0) * -1.0);
            double h = heading * Math.PI / 180, e = elevation * Math.PI / 180;
            return (north * Math.Cos(h) + east * Math.Sin(h)) * Math.Cos(e) + up * Math.Sin(e);
        }
    }

    /// <summary>Holds a descending vessel on the cable until it touches down.</summary>
    public class TetherBrake : MonoBehaviour
    {
        float left = 240; bool first = true;
        void FixedUpdate()
        {
            try
            {
                Vessel v = gameObject.GetComponent<Vessel>();
                if (v == null || (left -= Time.fixedDeltaTime) < 0) { Destroy(this); return; }
                if (Phys.Packed(v)) return;
                if (v.LandedOrSplashed) { Ui.Say("Touchdown. Tether released."); Destroy(this); return; }
                double height = v.altitude - Phys.Terrain(v.mainBody, v.latitude, v.longitude);
                if (v.heightFromTerrain > 0) height = Math.Min(height, v.heightFromTerrain);
                Vector3d up = Phys.Up(v);
                Vector3d want = up * -MegaMath.BrakeSpeed(height);
                // The first step off rails takes out whatever speed came with it in one go; after that it eases.
                if (first && Phys.Sub(want, v.srf_velocity).magnitude > 20) Ui.Say("Tether caught the ship at " + v.srf_velocity.magnitude.ToString("N0") + " m/s.");
                Phys.Nudge(v, Phys.Sub(want, v.srf_velocity) * (first ? 1.0 : 0.3) + up * (Phys.Gravity(v) * Time.fixedDeltaTime));
                first = false;
            }
            catch (Exception ex) { Debug.LogException(ex); Destroy(this); }
        }
    }

    /// <summary>The shot itself. Every part gets the same push, so the ship is not squashed by it.</summary>
    public class DriverShot : MonoBehaviour
    {
        public Vector3d dir; public double speed, accel;
        double elapsed;
        void FixedUpdate()
        {
            try
            {
                Vessel v = gameObject.GetComponent<Vessel>();
                if (v == null) { Destroy(this); return; }
                if (Phys.Packed(v)) return;
                double dt = Time.fixedDeltaTime;
                elapsed += dt;
                double now = Vector3d.Dot(v.srf_velocity, dir);
                if (now >= speed || elapsed > 2 * speed / accel + 1)
                {
                    Ui.Say("Muzzle velocity " + now.ToString("N0") + " m/s. Good luck!");
                    Destroy(this); return;
                }
                Phys.Nudge(v, dir * (Math.Min(accel * dt, speed - now)) + Phys.Up(v) * (Phys.Gravity(v) * dt));
            }
            catch (Exception ex) { Debug.LogException(ex); Destroy(this); }
        }
    }
}
