using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// The skyhook's sums, with no game objects, so the tests can check them.
    ///
    /// A hub in a low circular orbit over the equator turns a cable round like a wheel rolling along the orbit. At
    /// the bottom of each turn the cable's tip comes down to the top of a space tower, moving east at the speed the
    /// ground turns, so to the pad it is all but standing still. Half a turn later it is at the top, moving at the
    /// hub's speed plus the tip's.
    ///
    /// The hub is placed so the tip meets the tower on every pass of the hub over it: the cable turns a whole number
    /// of times (k) between passes. That fixes the hub's height for a given k; the k whose cable is nearest the
    /// length asked for is used.
    /// </summary>
    public static class SkyMath
    {
        /// <summary>
        /// Solves the hook for a tip that comes down to radius rt at latitude lat, turning with a world of this mu and
        /// spin rate (radians a second). Returns false if no hub height works.
        /// r: hub radius. k: turns per pass. spin: the cable's turn rate relative to the line from the world's centre
        /// to the hub, radians a second. n: the hub's orbital rate.
        /// </summary>
        public static bool Solve(double mu, double omega, double rt, double lat, double length, double lowest, out double r, out int k, out double spin, out double n)
        {
            r = 0; k = 0; spin = 0; n = 0;
            double vg = omega * rt * Math.Cos(lat * Math.PI / 180), best = double.MaxValue;
            for (int kk = 1; kk <= 30; kk++)
            {
                double lo = Math.Max(rt + 1000, lowest), hi = rt + length * 6;
                Func<double, double> f = x => { double nn = Math.Sqrt(mu / (x * x * x)); return x * nn - (x - rt) * (nn + kk * (nn - omega)) - vg; };
                if (f(lo) < 0 || f(hi) > 0) continue;
                for (int i = 0; i < 80; i++) { double m = (lo + hi) / 2; if (f(m) > 0) lo = m; else hi = m; }
                double rr = (lo + hi) / 2, nn2 = Math.Sqrt(mu / (rr * rr * rr));
                if (nn2 <= omega) continue;
                double miss = Math.Abs((rr - rt) - length);
                if (miss < best) { best = miss; r = rr; k = kk; n = nn2; spin = kk * (nn2 - omega); }
            }
            return k > 0;
        }

        /// <summary>
        /// Where the tip is, t seconds after a pass, as seen from the turning world: its distance from the centre, and
        /// how far east of the tower it is, in radians round the world.
        /// </summary>
        public static void Tip(double r, double length, double spin, double n, double omega, double t, out double rho, out double east)
        {
            double a = Math.PI + spin * t;
            double x = r + length * Math.Cos(a), y = length * Math.Sin(a);
            rho = Math.Sqrt(x * x + y * y);
            east = (n - omega) * t + Math.Atan2(y, x);
        }

        /// <summary>Seconds between passes of the hub over the tower.</summary>
        public static double PassSeconds(double n, double omega) { return 2 * Math.PI / (n - omega); }

        /// <summary>The tip's speed relative to the turning ground at the bottom of a pass, which the design makes zero.</summary>
        public static double CatchSpeed(double r, double length, double spin, double n, double omega)
        {
            // Inertial speed at the bottom: the hub's speed, less the cable's turn (spin plus the hub's own turn) times its length.
            double tip = r * n - length * (spin + n), ground = omega * (r - length);
            return tip - ground;
        }

        /// <summary>
        /// A coast in a vacuum from radius re, moving up at vr and along at vh (inertial): t seconds later, its radius,
        /// the angle it has swept round the world's centre, and its speeds up and along. False if it is not bound.
        /// </summary>
        public static bool Arc(double mu, double re, double vr, double vh, double t, out double rho, out double swept, out double ur, out double uh)
        {
            rho = re; swept = 0; ur = vr; uh = vh;
            double h = re * vh, en = (vr * vr + vh * vh) / 2 - mu / re;
            if (en >= 0 || h <= 0) return false;
            double a = -mu / (2 * en), e = Math.Sqrt(Math.Max(0, 1 + 2 * en * h * h / (mu * mu))), p = h * h / mu, mean = Math.Sqrt(mu / (a * a * a));
            double nu0 = Anomaly(e, p, re, vr, h, mu), m0 = MeanOf(e, nu0), m = m0 + mean * t;
            double ea = m;                                                    // Kepler's equation, by Newton's method
            for (int i = 0; i < 30; i++) ea -= (ea - e * Math.Sin(ea) - m) / (1 - e * Math.Cos(ea));
            double nu = 2 * Math.Atan2(Math.Sqrt(1 + e) * Math.Sin(ea / 2), Math.Sqrt(1 - e) * Math.Cos(ea / 2));
            nu += 2 * Math.PI * Math.Round((ea - nu) / (2 * Math.PI));       // unwrapped, to follow the eccentric anomaly round
            rho = p / (1 + e * Math.Cos(nu)); swept = nu - nu0;
            uh = h / rho; ur = mu / h * e * Math.Sin(nu);
            return true;
        }

        /// <summary>The top of that coast: its radius and speed there, the seconds to get there, and the angle swept. False if none.</summary>
        public static bool Apex(double mu, double re, double vr, double vh, out double ra, out double va, out double seconds, out double swept)
        {
            ra = va = seconds = swept = double.NaN;
            double h = re * vh, en = (vr * vr + vh * vh) / 2 - mu / re;
            if (en >= 0 || h <= 0 || vr <= 0) return false;
            double a = -mu / (2 * en), e = Math.Sqrt(Math.Max(0, 1 + 2 * en * h * h / (mu * mu))), p = h * h / mu;
            double nu0 = Anomaly(e, p, re, vr, h, mu);
            ra = a * (1 + e); va = h / ra; swept = Math.PI - nu0;
            seconds = (Math.PI - MeanOf(e, nu0)) / Math.Sqrt(mu / (a * a * a));
            return true;
        }

        static double Anomaly(double e, double p, double r, double vr, double h, double mu)
        {
            if (e < 1e-9) return 0;
            double nu = Math.Atan2(vr * h / mu / e, (p / r - 1) / e);
            return nu;
        }

        static double MeanOf(double e, double nu)
        {
            double ea = 2 * Math.Atan2(Math.Sqrt(1 - e) * Math.Sin(nu / 2), Math.Sqrt(1 + e) * Math.Cos(nu / 2));
            return ea - e * Math.Sin(ea);
        }

        /// <summary>
        /// The rail hook. It shares the tower hook's orbit (hub radius r, orbital rate n), and its tip comes down to meet
        /// a ship thrown off a launch rail at the top of the ship's arc, where both move level and at the same speed.
        /// The rail leaves at radius re, pointing up by dirUp and east by dirEast (a unit vector's parts), and the ground
        /// there moves east at vGround. The rail's speed is the free choice: it is set so the cable turns a whole number
        /// of times between passes. The arc's top must be at or above lowest. False if no speed in range works.
        /// </summary>
        public static bool SolveRail(double mu, double omega, double r, double n, double re, double dirUp, double dirEast, double vGround,
            double minSpeed, double maxSpeed, double lowest, out double speed, out int k, out double spin, out double ra, out double va, out double seconds, out double swept)
        {
            speed = spin = ra = va = seconds = swept = double.NaN; k = 0;
            double rel = n - omega;
            if (rel <= 0) return false;
            // Turns a pass the cable would need for a rail speed s, or NaN if the arc does not suit.
            Func<double, double> turns = s =>
            {
                double a, v, t, w;
                if (!Apex(mu, re, s * dirUp, s * dirEast + vGround, out a, out v, out t, out w) || a < lowest || a > r - 5000) return double.NaN;
                double sp = (r * n - v) / (r - a) - n;
                return sp > 0 ? sp / rel : double.NaN;
            };
            double step = 2, last = double.NaN, lastS = 0;
            for (double s = minSpeed; s <= maxSpeed + 1e-9; s += step)
            {
                double f = turns(s);
                if (!double.IsNaN(f) && !double.IsNaN(last) && Math.Floor(f) != Math.Floor(last))
                {
                    int kk = (int)Math.Max(Math.Floor(f), Math.Floor(last));
                    double lo = lastS, hi = s;
                    for (int i = 0; i < 60; i++) { double mid = (lo + hi) / 2, fm = turns(mid); if (double.IsNaN(fm)) break; if ((fm - kk) * (last - kk) > 0) lo = mid; else hi = mid; }
                    speed = (lo + hi) / 2; k = kk; spin = kk * rel;
                    Apex(mu, re, speed * dirUp, speed * dirEast + vGround, out ra, out va, out seconds, out swept);
                    return kk > 0;
                }
                last = f; lastS = s;
            }
            return false;
        }
    }

    /// <summary>
    /// A skyhook. Its hub is built in orbit from station parts unloaded by ships that fly into its slot; then Munar
    /// cable is wound onto its reel, the cable let down and spun up. It serves one space tower: ships wait on the
    /// tower's pad and its tip's grapple takes them as it comes down. Every catch lowers the hub a little, and
    /// propellant unloaded in the slot raises it again.
    /// </summary>
    public class Skyhook : IBuildSite
    {
        public string name = "", body = "", tower = "";
        public double lat, lon;                         // the tower's foot: the hook passes over it
        public double radius, length, spin, n, epoch;   // the design: hub radius, cable length, turn rate, orbital rate, a pass time
        public int k;
        /// <summary>
        /// A rail hook catches ships thrown off the tower's launch rail, at the top of their arc, instead of from the pad.
        /// It shares the tower hook's orbit, half an orbit behind it. lat and lon are then where its tip comes down.
        /// railSpeed: the throw it is built for; coast: seconds from leaving the rail to the catch.
        /// </summary>
        public bool rail;
        public double railSpeed, coast;
        public double core, power, reel, cable;          // tonnes delivered
        public double spinStart = -1, sunk;              // when spinning up began; how far the hub has sunk, metres
        public bool spun;
        // For drawing only, not saved: when the claw last caught and let go, the last boost, and the ship it is sized to.
        public double grabUT = double.NaN, releaseUT = double.NaN, boostUT = double.NaN, clawAlong = 3, clawTop = 3, clawRadius = 1.5;

        public string Name { get { return name; } }
        public double Lat { get { return lat; } }
        public double Lon { get { return lon; } }

        public bool CoreDone { get { return core >= Cfg.HookCoreTonnes - 0.001; } }
        public bool PowerDone { get { return power >= Cfg.HookPowerTonnes - 0.001; } }
        public bool ReelDone { get { return reel >= Cfg.HookReelTonnes - 0.001; } }
        public bool PartsDone { get { return CoreDone && PowerDone && ReelDone; } }
        /// <summary>Cable the reel takes: a rail hook's is shorter, so it needs less.</summary>
        public double CableNeed { get { return rail ? Math.Max(1, Math.Round(Cfg.HookCableTonnes * length / Cfg.HookLength, 1)) : Cfg.HookCableTonnes; } }
        public bool CableDone { get { return cable >= CableNeed - 0.001; } }
        public bool WantsCable { get { return PartsDone && !CableDone; } }
        public bool SpinningUp { get { return spinStart >= 0 && !spun; } }
        public bool Spinning { get { return spun; } }
        /// <summary>Sunk so far that the tip would hit the tower: the grapple stays up until the hub is boosted.</summary>
        public bool TooLow { get { return sunk >= Cfg.HookStopKm * 1000 - 1; } }
        /// <summary>Sunk enough to want a boost.</summary>
        public bool Low { get { return sunk >= Cfg.HookLowKm * 1000 - 1; } }
        public double HubHeight { get { return radius - sunk - (Body == null ? 0 : Body.Radius); } }
        public double TipHeight { get { return radius - length - (Body == null ? 0 : Body.Radius); } }

        CelestialBody cached;
        public CelestialBody Body
        {
            get
            {
                if (cached == null) foreach (CelestialBody b in FlightGlobals.Bodies) if (b.bodyName == body) cached = b;
                return cached;
            }
        }

        public TowerSite Tower { get { return MegaScenario.Instance == null ? null : MegaScenario.Instance.towers.Find(x => x.name == tower); } }

        /// <summary>A skyhook over this tower, designed to reach down to its pad. Null if no hub height works here.</summary>
        public static Skyhook Over(TowerSite t, double now)
        {
            CelestialBody b = t.Body;
            if (b == null) return null;
            double rt = TowerLift.TopDeck(t), r, spin, n; int k;
            if (!SkyMath.Solve(Phys.Mu(b), Phys.Omega(b), rt, t.lat, Cfg.HookLength, Phys.LowestSafe(b) + 20000, out r, out k, out spin, out n)) return null;
            return new Skyhook { name = t.name + " skyhook", body = t.body, tower = t.name, lat = t.lat, lon = t.lon, radius = r, length = r - rt, spin = spin, n = n, k = k, epoch = now };
        }

        /// <summary>
        /// A rail hook for this tower, sharing the tower hook's orbit half an orbit behind it. Its tip meets a ship thrown off
        /// the tower's launch rail at the top of the ship's arc. Null if no rail speed in range gives a catch above the air.
        /// </summary>
        public static Skyhook ForRail(TowerSite t, Skyhook first)
        {
            CelestialBody b = t.Body;
            if (b == null || first == null || first.rail || !t.CrookDone) return null;
            double re, up, east, ground, exitLon; RailExit(t, out re, out up, out east, out ground, out exitLon);
            double air = b.Radius + (b.atmosphere ? b.atmosphereDepth : 0) + 5000, omega = Phys.Omega(b);
            double speed, spin, ra, va, secs, swept; int k;
            if (!SkyMath.SolveRail(Phys.Mu(b), omega, first.radius, first.n, re, up, east, ground, 200, Cfg.HookRailMaxSpeed, Math.Max(air, Phys.LowestSafe(b)), out speed, out k, out spin, out ra, out va, out secs, out swept)) return null;
            double cosLat = Math.Max(0.2, Math.Cos(t.lat * Math.PI / 180));
            double catchEast = (exitLon - t.lon) * Math.PI / 180 * cosLat + swept - omega * secs;      // radians round the world, east of the tower
            Skyhook h = new Skyhook { name = t.name + " rail skyhook", body = t.body, tower = t.name, rail = true, railSpeed = speed, coast = secs,
                lat = t.lat, lon = t.lon + catchEast * 180 / Math.PI / cosLat, radius = first.radius, n = first.n, length = first.radius - ra, spin = spin, k = k };
            // Half an orbit behind the tower hook: its hub is over the catch point when the other is over the far side of the world.
            double rel = first.n - omega, e = first.epoch + (catchEast + Math.PI) / rel, p = 2 * Math.PI / rel;
            h.epoch = e - Math.Floor((e - first.epoch) / p) * p;
            return h;
        }

        /// <summary>Where the tower's launch rail lets go: radius, the way it points (up and east parts), the ground's speed east there, and its longitude.</summary>
        public static void RailExit(TowerSite t, out double re, out double up, out double east, out double ground, out double lon)
        {
            CelestialBody b = t.Body; CrookTrack c = t.Crook; RailPath path = c.Path;
            Vector3d o, fw, u; c.Frame(out o, out fw, out u);
            double pf, pu, df, du; path.At(path.Length, out pf, out pu, out df, out du);
            Vector3d at = o + fw * pf + u * pu, rel = Phys.Sub(at, Phys.Centre(b)), dir = fw * df + u * du;
            re = rel.magnitude; Vector3d upE = rel * (1.0 / re);
            Vector3d eastE = Phys.Norm(Phys.Sub(fw, upE * Vector3d.Dot(fw, upE)));
            up = Vector3d.Dot(dir, upE); east = Vector3d.Dot(dir, eastE);
            ground = Phys.Omega(b) * re * Math.Cos(t.lat * Math.PI / 180);
            lon = t.lon + pf / (b.Radius + t.Floor) * 180 / Math.PI / Math.Max(0.2, Math.Cos(t.lat * Math.PI / 180));
        }

        public double Omega { get { return Phys.Omega(Body); } }
        public double PassSeconds { get { return SkyMath.PassSeconds(n, Omega); } }
        /// <summary>The next time the tip comes down to the tower, at or after ut.</summary>
        public double NextPass(double ut) { double p = PassSeconds; return epoch + Math.Ceiling((ut - epoch) / p - 1e-9) * p; }
        /// <summary>The pass nearest to ut, before or after.</summary>
        public double NearestPass(double ut) { double p = PassSeconds; return epoch + Math.Round((ut - epoch) / p) * p; }
        /// <summary>Seconds after the nearest pass, in the cable's own turn: 0 at the bottom, half a turn at the top.</summary>
        public double TurnAngle(double ut) { double a = spin * (ut - NearestPass(ut)); return a - 2 * Math.PI * Math.Floor(a / (2 * Math.PI)); }
        /// <summary>The next time the tip is at the top of its turn.</summary>
        public double NextTop(double ut) { double a = TurnAngle(ut), left = Math.PI - a; if (left <= 0.001) left += 2 * Math.PI; return ut + left / spin; }

        double Shift(double east) { return east * 180 / Math.PI / Math.Max(0.2, Math.Cos(lat * Math.PI / 180)); }

        /// <summary>The tip's position in the world, at ut.</summary>
        public Vector3d TipAt(double ut)
        {
            CelestialBody b = Body; double rho, east;
            SkyMath.Tip(radius, length, spin, n, Omega, ut - NearestPass(ut), out rho, out east);
            return b.GetWorldSurfacePosition(lat, lon + Shift(east), rho - b.Radius);
        }

        /// <summary>
        /// The hub's position in the world, at ut: on the equator, in a true circular orbit, so the marker vessel there
        /// keeps pace with it. (A tower a little off the equator gets a cable that leans a fraction of a degree.)
        /// </summary>
        public Vector3d HubAt(double ut)
        {
            CelestialBody b = Body;
            double east = (n - Omega) * (ut - NearestPass(ut));
            return b.GetWorldSurfacePosition(0, lon + east * 180 / Math.PI, radius - b.Radius);
        }

        /// <summary>The hub's velocity, as the game reckons it.</summary>
        public Vector3d HubVelocity(double ut)
        {
            Vector3d a = HubAt(ut - 0.05), c = HubAt(ut + 0.05);
            return Phys.Sub(c, a) * 10.0 + Body.getRFrmVel(HubAt(ut));
        }

        /// <summary>The tip's velocity, as the game reckons it (relative to the world's centre, not turning with it).</summary>
        public Vector3d TipVelocity(double ut)
        {
            Vector3d a = TipAt(ut - 0.05), c = TipAt(ut + 0.05), p = TipAt(ut);
            return Phys.Sub(c, a) * 10.0 + Body.getRFrmVel(p);
        }

        /// <summary>What letting go at ut would do: periapsis and apoapsis radii, or escapes.</summary>
        public void Forecast(double ut, out double pe, out double ap, out bool escapes)
        {
            CelestialBody b = Body; Vector3d p = Phys.Sub(TipAt(ut), Phys.Centre(b)), v = TipVelocity(ut);
            double mu = Phys.Mu(b);
            ShotMath.Apsides(mu, new[] { p.x, p.y, p.z }, new[] { v.x, v.y, v.z }, out pe, out ap);
            escapes = v.magnitude * v.magnitude / 2 - mu / p.magnitude >= 0 || ap > b.sphereOfInfluence || ap < 0;
        }

        // ---- building ----
        public double Deliver(double tonnes)
        {
            double start = tonnes; bool was = PartsDone;
            Fill(ref core, Cfg.HookCoreTonnes, ref tonnes);
            Fill(ref power, Cfg.HookPowerTonnes, ref tonnes);
            Fill(ref reel, Cfg.HookReelTonnes, ref tonnes);
            if (!was && PartsDone) MegaScenario.Count(rail ? "railHookHubs" : "hookHubs");
            return start - tonnes;
        }

        public double DeliverCable(double tonnes)
        {
            if (!PartsDone) return 0;
            bool was = CableDone; double start = tonnes;
            Fill(ref cable, CableNeed, ref tonnes);
            if (!was && CableDone) MegaScenario.Count("hookCables");
            return start - tonnes;
        }

        static void Fill(ref double have, double need, ref double tonnes)
        {
            double t = Math.Max(0, Math.Min(tonnes, need - have));
            have += t; tonnes -= t;
        }

        public string StillNeeds()
        {
            if (!CoreDone) return "The hub core needs " + (Cfg.HookCoreTonnes - core).ToString("F1") + " t more.";
            if (!PowerDone) return "The power plant needs " + (Cfg.HookPowerTonnes - power).ToString("F1") + " t more.";
            if (!ReelDone) return "The reel needs " + (Cfg.HookReelTonnes - reel).ToString("F1") + " t more.";
            if (!CableDone) return "The reel needs " + (CableNeed - cable).ToString("F1") + " t more Munar cable.";
            if (!spun) return SpinningUp ? "The tip is on its way down." : "Ready to lower the tip and spin up.";
            return TooLow ? "The hub has sunk too far: boost it." : "Spinning.";
        }

        /// <summary>Starts letting the cable down and spinning up.</summary>
        public void StartSpin(double ut) { if (CableDone && spinStart < 0) spinStart = ut; }

        /// <summary>Finishes spinning up once the time is up. True when it just finished.</summary>
        public bool Tick(double ut)
        {
            if (!SpinningUp || ut < spinStart + Cfg.HookSpinSeconds) return false;
            spun = true; MegaScenario.Count(rail ? "railHooksSpun" : "hooksSpun");
            return true;
        }

        /// <summary>
        /// A ship of this mass was let go, this much faster than when it was caught: the hub pays for it in height.
        /// The hub has a momentum budget (Settings.cfg); spending all of it sinks the hub to where catching stops.
        /// </summary>
        public void Throw(double tonnes, double gained)
        {
            double spent = tonnes * Math.Max(0, gained) / 1000;       // tonne-kilometres a second
            sunk += spent / Math.Max(1, Cfg.HookBudget) * Cfg.HookStopKm * 1000;
        }

        /// <summary>What letting this ship go at ut would sink the hub by, metres.</summary>
        public double SinkFor(double tonnes, Vector3d caughtAt, double ut)
        {
            double gained = Phys.Sub(TipVelocity(ut), caughtAt).magnitude;
            return tonnes * gained / 1000 / Math.Max(1, Cfg.HookBudget) * Cfg.HookStopKm * 1000;
        }

        /// <summary>The moons of this hook's world, which the ride can aim out to.</summary>
        public List<CelestialBody> Moons()
        {
            List<CelestialBody> l = new List<CelestialBody>();
            foreach (CelestialBody c in FlightGlobals.Bodies) if (c != null && c != Body && c.referenceBody == Body && c.orbit != null) l.Add(c);
            l.Sort((a, c) => a.orbit.semiMajorAxis.CompareTo(c.orbit.semiMajorAxis));
            return l;
        }

        public const string AimNow = "Now", AimOrbit = "Orbit", AimTop = "Top";

        /// <summary>
        /// When to let go, from ut, for an aim: now; the release whose low point is highest while still bound (the
        /// best start for an orbit); the first release whose high point reaches a moon's orbit; or the top of the turn.
        /// NaN if this turn has no such moment.
        /// </summary>
        public double AimTime(string aim, double ut)
        {
            if (aim == AimNow) return ut;
            if (aim == AimTop) return NextTop(ut);
            double end = NextTop(ut), step = 2, pe, ap; bool esc;
            if (aim == AimOrbit)
            {
                double best = double.NaN, bestPe = double.MinValue;
                for (double t = ut; t <= end; t += step) { Forecast(t, out pe, out ap, out esc); if (!esc && pe > bestPe) { bestPe = pe; best = t; } }
                if (double.IsNaN(best)) return best;
                double lo = Math.Max(ut, best - step), hi = Math.Min(end, best + step);
                for (int i = 0; i < 30; i++)       // the peak of the low point, by narrowing in on it
                {
                    double a = lo + (hi - lo) / 3, c = hi - (hi - lo) / 3, pa, pc;
                    Forecast(a, out pa, out ap, out esc); bool ea = esc; Forecast(c, out pc, out ap, out esc);
                    if ((ea ? double.MinValue : pa) < (esc ? double.MinValue : pc)) lo = a; else hi = c;
                }
                return (lo + hi) / 2;
            }
            CelestialBody moon = Moons().Find(c => c.bodyName == aim);
            if (moon == null) return double.NaN;
            double want = moon.orbit.semiMajorAxis;
            Func<double, bool> reaches = t => { double p, a; bool e; Forecast(t, out p, out a, out e); return e || a >= want; };
            if (reaches(ut)) return double.NaN;
            for (double t = ut + step; t <= end + step; t += step)
                if (reaches(Math.Min(t, end)))
                {
                    double lo = t - step, hi = Math.Min(t, end);
                    for (int i = 0; i < 40; i++) { double m = (lo + hi) / 2; if (reaches(m)) hi = m; else lo = m; }
                    return hi;
                }
            return double.NaN;
        }

        /// <summary>Raises the hub with this much propellant. Returns the tonnes used.</summary>
        public double Boost(double tonnes)
        {
            if (sunk <= 0) return 0;     // each tonne of propellant raises the hub skyhookBoostKmPerTonne
            double used = Math.Min(tonnes, sunk / (Cfg.HookBoostKmPerTonne * 1000));
            sunk = Math.Max(0, sunk - used * Cfg.HookBoostKmPerTonne * 1000);
            if (sunk < 1) { sunk = 0; MegaScenario.Count("hookBoosts"); }
            return used;
        }

        // ---- the slot ----
        /// <summary>How far this ship is from the hub, and how fast it is moving relative to it.</summary>
        public void FromHub(Vessel v, out double distance, out double speed)
        {
            double ut = Planetarium.GetUniversalTime();
            distance = Phys.Sub(v.orbit.getPositionAtUT(ut), HubAt(ut)).magnitude;
            speed = Phys.Sub(Phys.OrbitVel(v.orbit, ut), HubVelocity(ut)).magnitude;
        }

        /// <summary>Null when this ship is alongside the hub, close enough to unload; otherwise what is wrong.</summary>
        public string SlotProblem(Vessel v)
        {
            CelestialBody b = Body;
            if (v == null || b == null) return "No ship.";
            if (v.mainBody != b) return "Not at " + b.bodyName + ".";
            if (v.LandedOrSplashed) return "On the ground.";
            double d, rel; FromHub(v, out d, out rel);
            if (d <= Cfg.HookReachKm * 1000 && rel <= Cfg.HookReachSpeed) return null;
            if (d <= Cfg.HookReachKm * 1000) return "Alongside the hub but moving " + rel.ToString("F0") + " m/s against it: match speed (under " + Cfg.HookReachSpeed.ToString("F0") + " m/s).";
            string orbit = OrbitProblem(v);
            return (orbit != null ? orbit + " " : "") + "Hub " + Phys.Km(d) + " away: target " + HubMarker.Name(this) + " and meet it, within " + Cfg.HookReachKm.ToString("F0") + " km.";
        }

        /// <summary>Null when this ship's orbit is near the hub's; otherwise what is wrong with it.</summary>
        public string OrbitProblem(Vessel v)
        {
            CelestialBody b = Body;
            Orbit o = v.orbit; double want = radius, tol = Cfg.HookSlotKm * 1000;
            if (o.eccentricity >= 1 || o.semiMajorAxis <= 0) return "Escaping " + b.bodyName + ".";
            double pe = o.semiMajorAxis * (1 - o.eccentricity), ap = o.semiMajorAxis * (1 + o.eccentricity);
            if (pe < want - tol) return "Periapsis " + Phys.Km(pe - b.Radius) + ": raise it to within " + Phys.Km(tol) + " of " + Phys.Km(want - b.Radius) + ".";
            if (ap > want + tol) return "Apoapsis " + Phys.Km(ap - b.Radius) + ": lower it to within " + Phys.Km(tol) + " of " + Phys.Km(want - b.Radius) + ".";
            double inc = Math.Abs(o.inclination); if (inc > 90) inc = 180 - inc;
            double allow = Math.Abs(lat) + 1.5;
            if (inc > allow) return "Inclination " + inc.ToString("F1") + "°: bring it under " + allow.ToString("F1") + "°, over the equator.";
            if (o.inclination > 90) return "Going the wrong way round: the hub orbits east.";
            return null;
        }

        /// <summary>Propellant aboard, in tonnes: liquid fuel, oxidiser and monopropellant.</summary>
        public static double Propellant(Vessel v)
        {
            double t = 0;
            foreach (Part p in v.parts) foreach (string r in Props) { PartResource x = p.Resources[r]; if (x != null) t += x.amount * Density(r); }
            return t;
        }

        static readonly string[] Props = { "LiquidFuel", "Oxidizer", "MonoPropellant" };
        static double Density(string r) { return r == "MonoPropellant" ? 0.004 : 0.005; }      // tonnes a unit, as in the stock game

        /// <summary>Takes propellant from the ship to raise the hub. Returns the tonnes used.</summary>
        public double UnloadPropellant(Vessel v)
        {
            double need = sunk / (Cfg.HookBoostKmPerTonne * 1000), took = 0;
            foreach (Part p in v.parts)
                foreach (string r in Props)
                {
                    PartResource x = p.Resources[r];
                    if (x == null || x.amount <= 0 || took >= need) continue;
                    double units = Math.Min(x.amount, (need - took) / Density(r));
                    x.amount -= units; took += units * Density(r);
                }
            Boost(took);
            if (took > 0) boostUT = Planetarium.GetUniversalTime();
            return took;
        }

        // ---- saving ----
        public void Save(ConfigNode node)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            node.AddValue("name", name); node.AddValue("body", body); node.AddValue("tower", tower);
            Action<string, double> put = (key, v) => node.AddValue(key, v.ToString("R", c));
            put("lat", lat); put("lon", lon); put("radius", radius); put("length", length); put("spin", spin); put("n", n); put("epoch", epoch); put("k", k);
            if (rail) { put("rail", 1); put("railSpeed", railSpeed); put("coast", coast); }
            put("core", core); put("power", power); put("reel", reel); put("cable", cable); put("spinStart", spinStart); put("sunk", sunk); put("spun", spun ? 1 : 0);
        }

        public static Skyhook Load(ConfigNode node)
        {
            Skyhook h = new Skyhook { name = node.GetValue("name") ?? "Skyhook", body = node.GetValue("body") ?? "", tower = node.GetValue("tower") ?? "" };
            Func<string, double> get = key => Structure.Num(node, key);
            h.lat = get("lat"); h.lon = get("lon"); h.radius = get("radius"); h.length = get("length"); h.spin = get("spin"); h.n = get("n"); h.epoch = get("epoch"); h.k = (int)get("k");
            h.rail = get("rail") > 0; h.railSpeed = get("railSpeed"); h.coast = get("coast");
            h.core = get("core"); h.power = get("power"); h.reel = get("reel"); h.cable = get("cable");
            h.spinStart = node.HasValue("spinStart") ? get("spinStart") : -1; h.sunk = get("sunk"); h.spun = get("spun") > 0;
            return h.body == "" || h.radius <= 0 || h.spin <= 0 ? null : h;
        }
    }

    /// <summary>
    /// A ship on the skyhook's tip. Like the tower lift, it is held on rails and its orbit rewritten every step so it
    /// rides the tip round. It is pulled in gently over the first seconds, like a docking port's magnets. Letting go
    /// leaves it on the orbit the tip was on at that moment.
    /// </summary>
    public class HookRide : MonoBehaviour
    {
        public static HookRide Current;
        public Skyhook hook;
        public string aim = Skyhook.AimNow;     // what LET GO aims for
        public double armedAt = double.NaN;     // when it will let go, once armed
        public double tonnes;                    // the ship's mass when caught
        public Vector3d caughtAt;                // the tip's velocity when it caught the ship
        double grabbed, along, alongOff;

        /// <summary>How far the ship still is from where the yoke holds it, while it is drawn in (zero once it is).</summary>
        public Vector3d Offset(double ut)
        {
            double pull = Math.Max(0, 1 - (ut - grabbed) / PullSeconds);
            Vector3d fw, up; Frame(ut, out fw, out up);
            return (up * alongOff + side) * (pull * pull);
        }
        Vector3d side;
        // The ship's shape when caught: each part's place and facing relative to the root, put back exactly before it is let go.
        readonly List<Part> shapeParts = new List<Part>(); readonly List<Vector3d> shapeAt = new List<Vector3d>(); readonly List<Quaternion> shapeTurn = new List<Quaternion>();

        /// <summary>
        /// Remembers the shape to hold the ship in on the hook: the shape it was built in (KSP's orgPos and orgRot,
        /// relative to the root part). The shape it had on the pad will not do. When KSP puts a flying ship on rails it
        /// moves every part back to its built place but leaves each part turned as it sagged (a known KSP bug that
        /// KSPCommunityFixes patches), so the ship rode the hook with parts in built places but sagged turns. Let go like
        /// that, two canisters hanging one under the other met. Logs how far the caught shape was from the built one.
        /// </summary>
        const double BuiltLimit = 0.5;

        void KeepShape(Vessel v)
        {
            Transform root = v.transform; Quaternion inv = Quaternion.Inverse(root.rotation);
            double moved = 0, turned = 0; string worst = null; int built = 0;
            List<Vector3d> builtAt = new List<Vector3d>(); List<Quaternion> builtTurn = new List<Quaternion>();
            foreach (Part p in v.parts)
            {
                if (p.transform == root) continue;
                Vector3d at = (Vector3d)(inv * (Vector3)Phys.Sub((Vector3d)p.transform.position, (Vector3d)root.position));
                Quaternion turn = inv * p.transform.rotation;
                try
                {
                    Vector3 op = (Vector3)Late.Get(p, "orgPos"); Quaternion or = (Quaternion)Late.Get(p, "orgRot");
                    double m = Phys.Sub(at, (Vector3d)op).magnitude;
                    double deg = Math.Max(Apart(turn * new Vector3(0, 1, 0), or * new Vector3(0, 1, 0)), Apart(turn * new Vector3(0, 0, 1), or * new Vector3(0, 0, 1)));
                    if (m > moved || deg > turned) worst = p.partInfo.title;
                    moved = Math.Max(moved, m); turned = Math.Max(turned, deg);
                    builtAt.Add((Vector3d)op); builtTurn.Add(or); built++;
                }
                catch (Exception) { builtAt.Add(at); builtTurn.Add(turn); }
                shapeParts.Add(p); shapeAt.Add(at); shapeTurn.Add(turn);
            }
            // Parts a long way from their built places would mean the built shape is not read the way it is meant:
            // then keep the caught shape, as before.
            bool use = built > 0 && moved < BuiltLimit;
            if (use) { shapeAt.Clear(); shapeAt.AddRange(builtAt); shapeTurn.Clear(); shapeTurn.AddRange(builtTurn); }
            Debug.Log("[Megastructures] Ship's shape when caught: worst part " + moved.ToString("F2") + " m and " + turned.ToString("F1") + " degrees off its built shape"
                + (worst != null ? " (" + worst + ")" : "") + "; " + (use ? built + " parts held in their built shape." : "held as caught (built shape not used)."));
        }

        static double Apart(Vector3 a, Vector3 b)
        {
            Vector3d x = Phys.Norm((Vector3d)a), y = Phys.Norm((Vector3d)b);
            return Math.Acos(Math.Max(-1, Math.Min(1, Vector3d.Dot(x, y)))) * 180 / Math.PI;
        }

        /// <summary>Puts every part back where it was relative to the root when caught. Returns how far the worst had strayed, metres.</summary>
        double RestoreShape(Vessel v)
        {
            Transform root = v.transform; double worst = 0;
            for (int i = 0; i < shapeParts.Count; i++)
            {
                Part p = shapeParts[i];
                if (p == null || p.vessel != v) continue;
                Vector3d want = (Vector3d)root.position + (Vector3d)(root.rotation * (Vector3)shapeAt[i]);
                worst = Math.Max(worst, Phys.Sub((Vector3d)p.transform.position, want).magnitude);
                p.transform.position = (Vector3)want;
                p.transform.rotation = root.rotation * shapeTurn[i];
            }
            return worst;
        }
        public const double PullSeconds = 10;

        Vessel V { get { return gameObject.GetComponent<Vessel>(); } }

        /// <summary>
        /// The grapple takes this ship. arrived: for a ship thrown up off the launch rail, its velocity as it is caught, so
        /// the hook pays only for the speed it adds; from the pad, the ship moves with the tip.
        /// </summary>
        public static HookRide Grab(Vessel v, Skyhook h, Vector3d? arrived = null)
        {
            TowerLift lift = v.GetComponent<TowerLift>();
            if (lift != null) lift.Leave();
            TowerLift.Unstick(v);
            HookRide r = v.gameObject.AddComponent<HookRide>();
            r.hook = h; Current = r;
            double ut = Planetarium.GetUniversalTime();
            r.grabbed = ut;
            // The ship keeps its height over the tip, as it stood on the pad; anything sideways is pulled in.
            Vector3d com = Com(v), off = Phys.Sub(com, h.TipAt(ut)), fw, up;
            r.Frame(ut, out fw, out up);
            r.along = Vector3d.Dot(off, up); r.side = Phys.Sub(off, up * r.along);
            if (arrived != null)
            {
                // Caught in the air: the yoke's pins meet it wherever it is, and draw it in to stand on the tip, as on a pad.
                double stand = HookModels.Below(v, com, up);
                r.alongOff = r.along - stand; r.along = stand;
            }
            Phys.Teleport(v, com, h.TipVelocity(ut));     // onto rails: from here on it is moved, not flown
            r.KeepShape(v); r.RestoreShape(v);
            r.tonnes = v.GetTotalMass(); r.caughtAt = arrived ?? h.TipVelocity(ut);
            double top, radius; HookModels.Measure(v, com, up, HookModels.PinAxis(h, ut), out top, out radius);
            h.clawAlong = r.along; h.clawTop = top; h.clawRadius = radius; h.grabUT = ut;
            r.aim = DefaultAim(v, h);
            MegaScenario.Count(arrived != null ? "railCatches" : "hookCatches");
            v.Landed = false; v.landedAt = string.Empty;
            Ui.Say("The grapple has the ship. Hold on.");
            return r;
        }

        /// <summary>Up the cable from the tip, and along its motion.</summary>
        void Frame(double ut, out Vector3d fw, out Vector3d up)
        {
            Vector3d tip = hook.TipAt(ut);
            up = Phys.Norm(Phys.Sub(hook.HubAt(ut), tip));
            Vector3d vel = hook.TipVelocity(ut);
            fw = Phys.Norm(Phys.Sub(vel, up * Vector3d.Dot(vel, up)));
        }

        /// <summary>The aim to start on: the ship's target, if it is one of this world's moons.</summary>
        static string DefaultAim(Vessel v, Skyhook h)
        {
            try
            {
                CelestialBody t = Late.Get(v, "targetObject") as CelestialBody;
                if (t != null && h.Moons().Contains(t)) return t.bodyName;
            }
            catch (Exception) { }
            return Skyhook.AimNow;
        }

        /// <summary>The aims to step through: now, orbit, each moon outwards, the top.</summary>
        public List<string> Aims()
        {
            List<string> l = new List<string> { Skyhook.AimNow, Skyhook.AimOrbit };
            foreach (CelestialBody c in hook.Moons()) l.Add(c.bodyName);
            l.Add(Skyhook.AimTop);
            return l;
        }

        public void StepAim(int by)
        {
            List<string> l = Aims();
            int i = Math.Max(0, l.IndexOf(aim));
            aim = l[(i + by + l.Count) % l.Count];
            armedAt = double.NaN;
        }

        /// <summary>LET GO: now, or at the moment the aim needs.</summary>
        public void Press()
        {
            double ut = Planetarium.GetUniversalTime();
            if (!double.IsNaN(armedAt)) { armedAt = double.NaN; return; }      // pressed again: cancel
            double t = hook.AimTime(aim, ut);
            if (double.IsNaN(t)) { Ui.Say("Not on this turn: ride round and try again."); return; }
            if (t - ut < 0.5) LetGo(); else armedAt = t;
        }

        public void LetGo()
        {
            Vessel v = V;
            double ut = Planetarium.GetUniversalTime(), pe, ap; bool esc;
            hook.Forecast(ut, out pe, out ap, out esc);
            hook.Throw(tonnes, Phys.Sub(hook.TipVelocity(ut), caughtAt).magnitude);
            hook.releaseUT = ut;
            MegaScenario.Count("hookReleases");
            Vector3d tv = hook.TipVelocity(ut);
            Debug.Log("[Megastructures] Skyhook let go: " + v.vesselName + " at " + Phys.Km(Phys.Sub(hook.TipAt(ut), Phys.Centre(hook.Body)).magnitude - hook.Body.Radius)
                + ", tip " + tv.magnitude.ToString("F1") + " m/s, ship's orbit " + Phys.OrbitVel(v.orbit, ut).magnitude.ToString("F1") + " m/s, forecast pe " + Phys.Km(pe - hook.Body.Radius)
                + (esc ? ", escaping" : ", ap " + Phys.Km(ap - hook.Body.Radius)) + ", rotating frame " + Quiet(() => Late.GetStatic(typeof(FlightGlobals), "RefFrameIsRotating")) + ", packed " + Quiet(() => Late.Get(v, "packed")));
            double strayed = RestoreShape(v);
            Debug.Log("[Megastructures] Ship's shape on letting go: worst part " + strayed.ToString("F2") + " m from where it was when caught; put back.");
            ReleaseSettle.Start(v);
            ReleaseWatch.Start(v);
            Skyhooks.Freed(v, hook);
            Finish();
            CelestialBody b = hook.Body;
            Ui.Say("Let go. " + (esc ? "On the way out of " + b.bodyName + "'s pull." : "Apoapsis " + Phys.Km(ap - b.Radius) + ", periapsis " + Phys.Km(pe - b.Radius) + "."));
        }

        void Finish() { if (Current == this) Current = null; Destroy(this); }
        void OnDestroy() { if (Current == this) Current = null; }
        static string Quiet(Func<object> f) { try { return Convert.ToString(f()); } catch (Exception) { return "?"; } }

        void FixedUpdate()
        {
            try { Step(); }
            catch (Exception e) { Debug.LogException(e); Ui.Say("The grapple let go: " + e.Message); Finish(); }
        }

        void Step()
        {
            Vessel v = V;
            if (v == null || hook == null || hook.Body != v.mainBody) { Finish(); return; }
            Late.CallStatic(typeof(OrbitPhysicsManager), "HoldVesselUnpack", 5);
            double ut = Planetarium.GetUniversalTime();
            if (!double.IsNaN(armedAt) && ut >= armedAt) { LetGo(); return; }
            double pull = Math.Max(0, 1 - (ut - grabbed) / PullSeconds);
            Vector3d fw, up; Frame(ut, out fw, out up);
            // Where the centre of mass goes: KSP places a ship by its centre of mass.
            Vector3d at = hook.TipAt(ut) + up * (along + alongOff * pull * pull) + side * (pull * pull);
            Phys.Move(v, at, hook.TipVelocity(ut));
            // The ship keeps the attitude it had on the pad: it hangs on the yoke's pins, at its centre of mass, and the yoke
            // swings round it. Turning a ship while it is held on rails broke every joint in it when it was let go.
        }

        public static Vector3d Com(Vessel v)
        {
            try { object c = Late.Get(v, "CoMD"); if (c is Vector3d) return (Vector3d)c; } catch (Exception) { }
            return v.transform.position;
        }
    }

    /// <summary>Catches: watches a ship waiting on a tower pad for its skyhook's tip.</summary>
    public static class Skyhooks
    {
        static double last = double.NaN;
        /// <summary>How long before the pass the grapple takes the ship.</summary>
        public const double Early = 0.5;

        public static Skyhook Over(TowerSite t) { return t == null || MegaScenario.Instance == null ? null : MegaScenario.Instance.hooks.Find(h => h.tower == t.name && !h.rail); }
        /// <summary>The rail skyhook that catches ships off this tower's launch rail, if it has one.</summary>
        public static Skyhook RailOver(TowerSite t) { return t == null || MegaScenario.Instance == null ? null : MegaScenario.Instance.hooks.Find(h => h.tower == t.name && h.rail); }

        /// <summary>The hook waiting to catch this ship, if it is on a pad with a spinning hook overhead.</summary>
        public static Skyhook Waiting(Vessel v)
        {
            if (v == null) return null;
            TowerLift l = v.GetComponent<TowerLift>();
            if (l == null || l.phase != TowerLift.Phase.Clamped) return null;
            Skyhook h = Over(l.site);
            return h != null && h.Spinning && !h.TooLow ? h : null;
        }

        /// <summary>Every frame in flight: slows time warp before a pass, and grabs the ship as the tip comes down.</summary>
        public static void Tick()
        {
            MegaScenario m = MegaScenario.Instance;
            if (m == null) return;
            double ut = Planetarium.GetUniversalTime();
            foreach (Skyhook h in m.hooks) if (h.Body != null && h.Tick(ut)) Ui.Say(h.name + " is spinning. Its tip now comes down to " + h.tower + " on every pass.");
            if (!HighLogic.LoadedSceneIsFlight) { last = double.NaN; PadWarp.Restore(); return; }
            foreach (Skyhook h in m.hooks) if (h.Spinning && h.Body != null) try { Sweep(h, ut); } catch (Exception e) { Debug.LogException(e); }
            Vessel v = FlightGlobals.ActiveVessel;
            Skyhook w = Waiting(v);
            RailRide rr = v == null ? null : v.GetComponent<RailRide>();
            bool timed = rr != null && rr.catchFor != null && !rr.armed;
            PadWarp.Allow(v == null ? null : v.mainBody, w != null || timed);
            if (timed) { last = ut; SlowFor(rr.armAt - ut); return; }
            if (w == null) { last = ut; return; }
            double pass = w.NearestPass(ut), was = double.IsNaN(last) ? ut : last;
            last = ut;
            if (was < pass - Early && ut >= pass - Early || Math.Abs(ut - pass) < Early) { PadWarp.Restore(); HookRide.Grab(v, w); return; }
            SlowFor(w.NextPass(ut) - ut);
        }

        static double ownWarpUntil = double.NaN, lastStep = double.NaN;

        /// <summary>
        /// Eases time warp down as the tip comes, one ordinary step at a time (as the comma key does), so it is back to
        /// normal a few seconds before the catch. It does nothing while KSP's own warp-to (Warp to the catch) is running:
        /// that slows itself and stops short of the pass. (Cutting the rate while warp-to was running made the two fight,
        /// and the ship flicked on and off rails every frame.)
        /// </summary>
        static void SlowFor(double left)
        {
            double ut = Planetarium.GetUniversalTime();
            if (!double.IsNaN(ownWarpUntil) && ut < ownWarpUntil + 1) return;         // KSP's warp-to has it
            int now = Convert.ToInt32(Late.GetStatic(typeof(TimeWarp), "CurrentRateIndex"));
            if (now <= 0) return;
            float[] rates = Late.Get(Late.GetStatic(typeof(TimeWarp), "fetch"), "warpRates") as float[];
            float rate = rates != null && now < rates.Length ? rates[now] : Convert.ToSingle(Late.GetStatic(typeof(TimeWarp), "CurrentRate"));
            if (left > rate * 8 + 5) return;
            if (!double.IsNaN(lastStep) && Math.Abs(ut - lastStep) < 0.5 * rate) return;   // one step, then let it settle
            lastStep = ut;
            Late.CallStatic(typeof(TimeWarp), "SetRate", now - 1, false, false);
        }

        // ---- the cable cuts what it sweeps through ----

        public const double CutMargin = 1.6, WarnKm = 5;
        static readonly Dictionary<uint, double> before = new Dictionary<uint, double>();     // by part flight id
        static readonly HashSet<Guid> warned = new HashSet<Guid>();

        /// <summary>
        /// The cable sweeps round the hub's orbit plane at up to kilometres a second, and cuts through any part it
        /// passes, as a real one would. For every loaded ship but the one on the hook (or waiting for it), each part
        /// near the plane and within the cable's reach is checked: if the cable swung past it since the last frame, the
        /// part goes. Ships getting near the swept disc are warned once.
        /// </summary>
        // The ship just let go leaves from the tip, in the cable's plane: the cable is not to cut it on its way out.
        static Vessel freed; static Skyhook freedFrom; static double freedUntil;
        public const double FreedSeconds = 120;
        public static void Freed(Vessel v, Skyhook h) { freed = v; freedFrom = h; freedUntil = Planetarium.GetUniversalTime() + FreedSeconds; }
        static bool JustFreed(Vessel v, Skyhook h, double ut) { return v == freed && h == freedFrom && ut < freedUntil; }

        public static void Sweep(Skyhook h, double ut)
        {
            CelestialBody b = h.Body;
            Vector3d hub = h.HubAt(ut), tip = h.TipAt(ut), centre = Phys.Centre(b);
            Vector3d axis = Phys.Norm(Phys.Cross(Phys.Sub(hub, centre), h.HubVelocity(ut)));
            Vector3d e1 = Phys.Norm(Phys.Sub(hub, centre)), e2 = Phys.Cross(axis, e1);
            Vector3d c = Phys.Sub(tip, hub);
            double cable = Math.Atan2(Vector3d.Dot(c, e2), Vector3d.Dot(c, e1)), reach = h.length - HookModels.Lift(h);
            // A tower a little off the equator tilts the cable out of the hub's orbit plane: allow for its lean.
            double lean = Vector3d.Dot(c, axis) / Math.Max(1, Phys.Sub(c, axis * Vector3d.Dot(c, axis)).magnitude);
            Vessel riding = HookRide.Current != null && HookRide.Current.hook == h ? HookRide.Current.GetComponent<Vessel>() : null;
            foreach (Vessel v in FlightGlobals.Vessels)
            {
                if (v == null || !v.loaded || v == riding || Waiting(v) == h || RailCoast.HookOf(v) == h || JustFreed(v, h, ut) || v.vesselName == HubMarker.Name(h)) continue;
                Vector3d rel = Phys.Sub((Vector3d)v.transform.position, hub);
                double off = Math.Abs(Vector3d.Dot(rel, axis)), r = Phys.Sub(rel, axis * Vector3d.Dot(rel, axis)).magnitude;
                if (off < WarnKm * 1000 && r < h.length + WarnKm * 1000 && warned.Add(v.id))
                    Ui.Say(v.vesselName + " is near the plane " + h.name + "'s cable sweeps through. It cuts anything it passes: keep " + WarnKm.ToString("F0") + " km north or south of the hub's orbit.");
                foreach (Part p in v.parts.ToArray())
                {
                    if (p == null) continue;
                    Vector3d q = Phys.Sub((Vector3d)p.transform.position, hub);
                    double side = Vector3d.Dot(q, axis);
                    Vector3d flat = Phys.Sub(q, axis * side);
                    double pr = flat.magnitude;
                    if (Math.Abs(side - lean * pr) > CutMargin || pr < 8 || pr > reach + CutMargin) { before.Remove(p.flightID); continue; }
                    double at = Math.Atan2(Vector3d.Dot(flat, e2), Vector3d.Dot(flat, e1));
                    double diff = Wrap(cable - at), was;
                    bool crossed = before.TryGetValue(p.flightID, out was) && Math.Sign(was) != Math.Sign(diff) && Math.Abs(was) < 0.5 && Math.Abs(diff) < 0.5;   // swung past it, either way round
                    bool on = Math.Abs(diff) * pr < CutMargin;
                    before[p.flightID] = diff;
                    if (crossed || on)
                    {
                        before.Remove(p.flightID);
                        Debug.Log("[Megastructures] " + h.name + "'s cable cut through " + p.partInfo.title + " on " + v.vesselName + ".");
                        Late.Call(p, "explode");
                    }
                }
            }
        }

        static double Wrap(double a) { while (a > Math.PI) a -= 2 * Math.PI; while (a <= -Math.PI) a += 2 * Math.PI; return a; }

        /// <summary>Time warp to a few seconds before the next pass.</summary>
        public static void WarpTo(Skyhook h) { WarpTo(h.NextPass(Planetarium.GetUniversalTime()) - 15); }

        /// <summary>Time warp to this moment.</summary>
        public static void WarpTo(double when)
        {
            double ut = Planetarium.GetUniversalTime();
            if (when <= ut) return;
            ownWarpUntil = when;
            try { Late.Call(Late.GetStatic(typeof(TimeWarp), "fetch"), "WarpTo", when); }
            catch (Exception e) { Debug.LogException(e); Ui.Say("Could not warp; use the time warp keys."); }
        }
    }
}

namespace Megastructures
{
    /// <summary>
    /// A marker vessel at each skyhook's hub, so it can be targeted: KSP then shows the hub's orbit on the map, the
    /// closest approach, distance and relative speed. Like the counterweight slot beacon, it is put back if it drifts
    /// off the hub while nobody is near it, and goes when the skyhook goes.
    /// </summary>
    public static class HubMarker
    {
        static bool broken;
        public const double Drift = 1000;

        public static string Name(Skyhook h) { return "Skyhook hub: " + h.name; }

        public static Vessel Find(Skyhook h)
        {
            string n = Name(h);
            foreach (Vessel v in FlightGlobals.Vessels) if (v != null && v.vesselName == n) return v;
            return null;
        }

        /// <summary>Called every couple of seconds in flight and at the tracking station.</summary>
        public static void Tick(MegaScenario m)
        {
            if (broken || HighLogic.CurrentGame == null) return;
            try
            {
                double ut = Planetarium.GetUniversalTime();
                foreach (Vessel v in FlightGlobals.Vessels)
                    if (v != null && v.vesselName != null && v.vesselName.StartsWith("Skyhook hub: ") && !m.hooks.Exists(h => Name(h) == v.vesselName)) v.Die();
                foreach (Skyhook h in m.hooks)
                {
                    if (h.Body == null) continue;
                    Vessel mk = Find(h);
                    if (mk != null && !mk.loaded && Phys.Sub(mk.orbit.getPositionAtUT(ut), h.HubAt(ut)).magnitude > Drift) { mk.Die(); mk = null; }
                    if (mk == null) Spawn(h, ut);
                }
            }
            catch (Exception ex) { broken = true; Debug.LogError("[Megastructures] Skyhook hub markers switched off."); Debug.LogException(ex); }
        }

        static void Spawn(Skyhook h, double ut)
        {
            CelestialBody b = h.Body;
            Vector3d p = h.HubAt(ut);
            Orbit o = new Orbit(0, 0, b.Radius * 2, 0, 0, 0, ut, b);
            o.UpdateFromStateVectors(Phys.Swap(Phys.Sub(p, Phys.Centre(b))), Phys.Swap(h.HubVelocity(ut)), b, ut);
            uint id = ShipConstruction.GetUniqueFlightID(HighLogic.CurrentGame.flightState);
            ConfigNode[] parts = { ProtoVessel.CreatePartNode(SlotMarker.Part, id) };
            ConfigNode found = ProtoVessel.CreateDiscoveryNode(Late.E<DiscoveryLevels>("Owned"), Late.E<UntrackedObjectClass>("A"), double.PositiveInfinity, double.PositiveInfinity);
            ConfigNode node = ProtoVessel.CreateVesselNode(Name(h), Late.E<VesselType>("Station"), o, 0, parts, found);
            HighLogic.CurrentGame.AddVessel(node);
            Debug.Log("[Megastructures] Placed the skyhook hub marker for " + h.name);
        }
    }

    /// <summary>
    /// KSP will not time warp past 4x low in the air, and a ship on the tower pad sits 20 km up. While a ship waits on
    /// the pad for a skyhook, the world's warp height limits are lowered so the full warp rates are there; they are put
    /// back as soon as it stops waiting.
    /// </summary>
    public static class PadWarp
    {
        static CelestialBody body; static float[] saved;

        public static void Allow(CelestialBody b, bool on)
        {
            try
            {
                if (on && saved == null && b != null)
                {
                    float[] lim = Late.Get(b, "timeWarpAltitudeLimits") as float[];
                    if (lim == null) return;
                    saved = (float[])lim.Clone(); body = b;
                    for (int i = 1; i < lim.Length; i++) lim[i] = Math.Min(lim[i], 1000f);
                }
                else if (!on && saved != null) Restore();
            }
            catch (Exception e) { Debug.LogException(e); saved = null; }
        }

        public static void Restore()
        {
            if (saved == null) return;
            try { float[] lim = Late.Get(body, "timeWarpAltitudeLimits") as float[]; if (lim != null) Array.Copy(saved, lim, Math.Min(saved.Length, lim.Length)); }
            catch (Exception e) { Debug.LogException(e); }
            saved = null; body = null;
        }
    }
}

namespace Megastructures
{
    /// <summary>
    /// After the skyhook lets go, the ship comes off rails at orbital speed. On the first physics step, once, every part
    /// is given the same velocity and no spin, and any part still pinned in place is let go, so nothing can be thrown
    /// into anything else as physics starts. Logs what it found.
    /// </summary>
    public class ReleaseSettle : MonoBehaviour
    {
        int steps, waited;
        bool still; string what = "Off the skyhook";
        public const int Steps = 3, MaxWait = 600;

        /// <summary>
        /// KSP keeps a ship's own parts from hitting each other (designs overlap parts all the time). Ships let go by the
        /// hook broke up as two of their own canisters met. 0.5.42 asked KSP's CollisionManager to set this up again and
        /// that did not help, so this goes to Unity directly: every collider on one part is set to ignore every collider
        /// on the ship's other parts. It logs how many pairs were not already kept apart, to show whether KSP's rules
        /// had been lost. True if it ran.
        /// </summary>
        public static bool OwnPartsApart(Vessel v, string why)
        {
            try
            {
                Type t = typeof(Rigidbody).Assembly.GetType("UnityEngine.Physics");
                System.Reflection.MethodInfo set = t == null ? null : t.GetMethod("IgnoreCollision", new[] { typeof(Collider), typeof(Collider), typeof(bool) });
                System.Reflection.MethodInfo get = t == null ? null : t.GetMethod("GetIgnoreCollision", new[] { typeof(Collider), typeof(Collider) });
                if (set == null) { Debug.Log("[Megastructures] Could not set the ship's own parts apart (" + why + "): no IgnoreCollision."); return false; }
                List<Collider> all = new List<Collider>(); List<Part> owner = new List<Part>();
                foreach (Part p in v.parts)
                {
                    if (p == null) continue;
                    Collider[] cs = p.GetComponentsInChildren<Collider>();
                    if (cs == null) continue;
                    foreach (Collider c in cs)
                        if (c != null && c.enabled && c.gameObject.activeInHierarchy) { all.Add(c); owner.Add(p); }
                }
                int pairs = 0, open = 0; string first = null;
                for (int i = 0; i < all.Count; i++)
                    for (int j = i + 1; j < all.Count; j++)
                    {
                        if (owner[i] == owner[j]) continue;
                        pairs++;
                        bool ignored = get == null || (bool)get.Invoke(null, new object[] { all[i], all[j] });
                        if (ignored) continue;
                        open++;
                        if (open <= 8) first = (first == null ? "" : first + "; ") + owner[i].partInfo.title + " and " + owner[j].partInfo.title;
                        set.Invoke(null, new object[] { all[i], all[j], true });
                    }
                Debug.Log("[Megastructures] " + why + ": " + all.Count + " colliders on " + v.parts.Count + " parts; " + open + " of " + pairs + " pairs between parts could hit each other"
                    + (first != null ? " (" + first + (open > 8 ? "; ..." : "") + ")" : "") + (open > 0 ? "; now set not to." : "; all already kept apart by KSP."));
                return true;
            }
            catch (Exception e) { Debug.Log("[Megastructures] Could not set the ship's own parts apart (" + why + "): " + e.Message); return false; }
        }

        /// <summary>still: the ship is to be at rest on the ground under it (the tower's pad), not moving on as the root part is.</summary>
        public static void Start(Vessel v, bool still = false, string what = "Off the skyhook")
        {
            OwnPartsApart(v, what + ", before physics");
            ReleaseSettle old = v.GetComponent<ReleaseSettle>();
            if (old != null) Destroy(old);
            ReleaseSettle s = v.gameObject.AddComponent<ReleaseSettle>();
            s.still = still; s.what = what;
        }

        /// <summary>The velocity a part of this ship should have in Unity's world: its orbital velocity less Krakensbane's.</summary>
        static bool Want(Vessel v, out Vector3d want)
        {
            want = new Vector3d(0, 0, 0);
            try
            {
                object o = Late.Get(v, "obt_velocity");
                if (!(o is Vector3d)) return false;
                want = Phys.Sub((Vector3d)o, Frame());
                if (FlightGlobalsRotating()) want = Phys.Sub(want, Phys.Sub((Vector3d)o, (Vector3d)v.srf_velocity)) ;   // in a rotating frame, over the ground
                return true;
            }
            catch (Exception) { return false; }
        }

        static bool FlightGlobalsRotating() { try { return (bool)Late.GetStatic(typeof(FlightGlobals), "RefFrameIsRotating"); } catch (Exception) { return false; } }

        static Vector3d Frame()
        {
            try
            {
                Type k = Type.GetType("Krakensbane, Assembly-CSharp");
                object f = k == null ? null : Late.CallStatic(k, "GetFrameVelocity");
                if (f is Vector3d) return (Vector3d)f;
            }
            catch (Exception) { }
            return new Vector3d(0, 0, 0);
        }

        public static double FrameSpeed() { return Frame().magnitude; }

        void FixedUpdate()
        {
            try
            {
                Vessel v = gameObject.GetComponent<Vessel>();
                if (v == null || ++waited > MaxWait) { Destroy(this); return; }
                if ((bool)Late.Get(v, "packed")) return;                 // still on rails: wait for physics
                Rigidbody root = v.GetComponent<Rigidbody>();
                if (root == null) { Destroy(this); return; }
                if (steps == 0) OwnPartsApart(v, what + ", physics step 0");
                Vector3 vel = root.velocity;
                if (still) vel = (Vector3)Phys.Sub((Vector3d)vel, v.srf_velocity);                // at rest on the ground under it
                else
                {
                    // Off the hook: every part moves as KSP says the ship moves in its orbit, less the speed KSP is moving
                    // the world at (Krakensbane). The root part alone can be in the other frame as physics starts.
                    Vector3d want;
                    if (Want(v, out want))
                    {
                        int noBody = 0, far = 0; double spread = 0;
                        foreach (Part p in v.parts)
                        {
                            Rigidbody r = p == null ? null : p.GetComponent<Rigidbody>();
                            if (r == null) { noBody++; continue; }
                            double d = Phys.Sub((Vector3d)r.velocity, want).magnitude;
                            spread = Math.Max(spread, d); if (d > 50) far++;
                        }
                        Debug.Log("[Megastructures] " + what + ", physics step " + steps + ": root part moving " + Phys.Sub((Vector3d)root.velocity, want).magnitude.ToString("F1")
                            + " m/s off the ship's orbit; worst part " + spread.ToString("F1") + " m/s off, " + far + " parts over 50 m/s off, " + noBody + " parts with no body yet; world moving at "
                            + FrameSpeed().ToString("F1") + " m/s. All set to the orbit.");
                        vel = (Vector3)want;
                    }
                }
                double worst = 0, spin = 0;
                foreach (Part p in v.parts)
                {
                    Rigidbody r = p.GetComponent<Rigidbody>();
                    if (r == null) continue;
                    worst = Math.Max(worst, Phys.Sub((Vector3d)r.velocity, (Vector3d)vel).magnitude);
                    try { if ((bool)Late.Get(r, "isKinematic")) { Debug.Log("[Megastructures] Warning: " + p.name + " was pinned in place as physics started; let it go."); Late.Set(r, "isKinematic", false); } } catch (Exception) { }
                    spin = Math.Max(spin, ((Vector3d)r.angularVelocity).magnitude);
                    r.velocity = vel; r.angularVelocity = new Vector3(0, 0, 0);
                }
                if (steps == 0 || worst > 0.5) Debug.Log("[Megastructures] " + what + ", physics step " + steps + ": parts differed by up to " + worst.ToString("F2") + " m/s" + (still ? " (moving " + ((Vector3d)v.srf_velocity).magnitude.ToString("F2") + " m/s over the ground)" : "") + ", spin up to " + spin.ToString("F2") + " rad/s; evened out.");
                if (++steps >= Steps) Destroy(this);
            }
            catch (Exception e) { Debug.LogException(e); Destroy(this); }
        }
    }
}

namespace Megastructures
{
    /// <summary>
    /// Diagnostics for the break-up as a ship comes off the hook (0.5.41 to 0.5.44): for a few seconds after physics
    /// starts, logs anything a part of the ship touches, and on the first steps how far any part has moved from where it
    /// was, relative to the root, when physics started.
    /// </summary>
    public class ReleaseWatch : MonoBehaviour
    {
        public const int Steps = 150, ShapeSteps = 12;
        int steps, waited;
        readonly List<Part> parts = new List<Part>(); readonly List<Vector3d> at = new List<Vector3d>();

        public static void Start(Vessel v)
        {
            ReleaseWatch old = v.GetComponent<ReleaseWatch>();
            if (old != null) Destroy(old);
            v.gameObject.AddComponent<ReleaseWatch>();
        }

        void FixedUpdate()
        {
            try
            {
                Vessel v = gameObject.GetComponent<Vessel>();
                if (v == null || ++waited > 600) { Finish(); return; }
                if ((bool)Late.Get(v, "packed")) return;
                Transform root = v.transform; Quaternion inv = Quaternion.Inverse(root.rotation);
                if (steps == 0)
                {
                    foreach (Part p in v.parts)
                    {
                        if (p == null) continue;
                        parts.Add(p); at.Add((Vector3d)(inv * (Vector3)Phys.Sub((Vector3d)p.transform.position, (Vector3d)root.position)));
                        if (p.gameObject.GetComponent<ReleaseTouch>() == null) p.gameObject.AddComponent<ReleaseTouch>().part = p;
                    }
                    Debug.Log("[Megastructures] Watching " + parts.Count + " parts for " + Steps + " physics steps after letting go.");
                }
                else if (steps <= ShapeSteps)
                {
                    double worst = 0, fast = 0; string who = null, quick = null; int gone = 0;
                    Rigidbody rb = v.GetComponent<Rigidbody>();
                    for (int i = 0; i < parts.Count; i++)
                    {
                        Part p = parts[i];
                        if (p == null || p.vessel != v) { gone++; continue; }
                        double d = Phys.Sub((Vector3d)(inv * (Vector3)Phys.Sub((Vector3d)p.transform.position, (Vector3d)root.position)), at[i]).magnitude;
                        if (d > worst) { worst = d; who = p.partInfo.title; }
                        Rigidbody pr = p.GetComponent<Rigidbody>();
                        if (pr != null && rb != null) { double f = Phys.Sub((Vector3d)pr.velocity, (Vector3d)rb.velocity).magnitude; if (f > fast) { fast = f; quick = p.partInfo.title; } }
                    }
                    Debug.Log("[Megastructures] Let go, step " + steps + ": worst part moved " + (worst * 100).ToString("F1") + " cm from where it started" + (who != null ? " (" + who + ")" : "")
                        + "; fastest part " + fast.ToString("F1") + " m/s against the root" + (quick != null ? " (" + quick + ")" : "")
                        + "; world moving at " + ReleaseSettle.FrameSpeed().ToString("F1") + " m/s" + (gone > 0 ? "; " + gone + " parts no longer on the ship" : "") + ".");
                }
                if (++steps > Steps) Finish();
            }
            catch (Exception e) { Debug.LogException(e); Finish(); }
        }

        void Finish()
        {
            foreach (Part p in parts)
            {
                if (p == null) continue;
                ReleaseTouch t = p.gameObject.GetComponent<ReleaseTouch>();
                if (t != null) Destroy(t);
            }
            Destroy(this);
        }
    }

    /// <summary>Logs what one part of a ship just let go touches, and how hard.</summary>
    public class ReleaseTouch : MonoBehaviour
    {
        public Part part;
        int told;

        void OnCollisionEnter(Collision c) { Tell("hit", c); }
        void OnCollisionStay(Collision c) { if (told < 3) Tell("still touching", c); }

        void Tell(string how, Collision c)
        {
            try
            {
                if (++told > 12) return;
                Collider o = c.collider;
                GameObject g = o == null ? null : o.gameObject;
                Part other = null;
                Transform t = g == null ? null : g.transform;
                for (int i = 0; t != null && other == null && i < 12; i++) { other = t.gameObject.GetComponent<Part>(); t = Late.Get(t, "parent") as Transform; }
                string whose = other == null ? "not a part" : other.vessel == part.vessel ? "this ship's own " + other.partInfo.title : "part " + other.partInfo.title + " of " + (other.vessel != null ? other.vessel.vesselName : "?");
                Debug.Log("[Megastructures] Let go: " + part.partInfo.title + " " + how + " " + (g != null ? "'" + g.name + "' (layer " + g.layer + ")" : "something") + ", " + whose
                    + ", at " + ((Vector3d)c.relativeVelocity).magnitude.ToString("F1") + " m/s.");
            }
            catch (Exception e) { Debug.Log("[Megastructures] Let go: could not describe a touch: " + e.Message); }
        }
    }
}
