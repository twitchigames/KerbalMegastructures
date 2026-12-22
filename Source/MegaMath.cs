using System;

namespace Megastructures
{
    /// <summary>Pure orbital mechanics. No game types in here, so it can be unit tested outside KSP.</summary>
    public static class MegaMath
    {
        /// <summary>Electric charge per kilojoule of payload kinetic energy. Physically it would be 1; this keeps it playable.</summary>
        public const double EcPerKilojoule = 0.01;

        public static double SyncRadius(double mu, double rotationPeriod)
        {
            double w = 2 * Math.PI / Math.Abs(rotationPeriod);
            return Math.Pow(mu / (w * w), 1.0 / 3.0);
        }

        public static double CircularSpeed(double mu, double r) { return Math.Sqrt(mu / r); }

        /// <summary>
        /// Orbit from radius, horizontal and vertical speed. Apoapsis is +infinity for an escape trajectory.
        /// </summary>
        public static void Apsides(double mu, double r, double vHoriz, double vVert, out double pe, out double ap)
        {
            double v2 = vHoriz * vHoriz + vVert * vVert;
            double energy = v2 / 2 - mu / r;
            double h = r * vHoriz;
            double e = Math.Sqrt(Math.Max(0, 1 + 2 * energy * h * h / (mu * mu)));
            double p = h * h / mu;
            pe = p / (1 + e);
            ap = e < 1 - 1e-12 ? p / (1 - e) : double.PositiveInfinity;
        }

        /// <summary>Lowest radius at which letting go of the elevator leaves you in an orbit with periapsis above minPe.</summary>
        public static double MinReleaseRadius(double mu, double omega, double minPe, double syncRadius)
        {
            double lo = minPe, hi = syncRadius;
            for (int i = 0; i < 80; i++)
            {
                double mid = (lo + hi) / 2, pe, ap;
                Apsides(mu, mid, omega * mid, 0, out pe, out ap);
                if (pe < minPe) lo = mid; else hi = mid;
            }
            return hi;
        }

        public static double DriverCharge(double tonnes, double speed)
        {
            return 0.5 * tonnes * speed * speed * EcPerKilojoule; // t * (m/s)^2 = kJ
        }

        public static double DriverMaxSpeed(double tonnes, double charge)
        {
            if (tonnes <= 0 || charge <= 0) return 0;
            return Math.Sqrt(2 * charge / (tonnes * EcPerKilojoule));
        }

        public static double TrackLength(double speed, double accel) { return speed * speed / (2 * accel); }

        /// <summary>Speed left over at infinity after a prograde boost from circular orbit, or -1 if still bound.</summary>
        public static double ExcessSpeed(double mu, double r, double v)
        {
            double c3 = v * v - 2 * mu / r;
            return c3 < 0 ? -1 : Math.Sqrt(c3);
        }

        /// <summary>Descent speed for the tether brake: quick when high, gentle at touchdown.</summary>
        public static double BrakeSpeed(double height)
        {
            return Math.Max(1.2, Math.Min(25, height / 5));
        }

        /// <summary>
        /// Moves a climber along the cable towards a stop, speeding up at accel to at most top speed, cruising, then braking
        /// to arrive exactly at rest. Exact for any time step, so it holds up under heavy time warp. Heights in metres,
        /// speed positive upwards. Returns true once it is at rest at the stop.
        /// </summary>
        public static bool Climb(ref double h, ref double v, double stop, double top, double accel, double dt)
        {
            for (int guard = 0; guard < 12 && dt > 1e-9; guard++)
            {
                double d = stop - h;
                if (Math.Abs(d) < 1e-3 && Math.Abs(v) < 1e-3) { h = stop; v = 0; return true; }
                double dir = d >= 0 ? 1 : -1, s = Math.Abs(d), u = v * dir, t;    // u: speed towards the stop
                if (u < 0)                                   // heading the wrong way: stop first
                {
                    t = Math.Min(dt, -u / accel);
                    h += dir * (u * t + 0.5 * accel * t * t); u += accel * t;
                }
                else if (u > 0 && u * u / (2 * accel) >= s - 1e-9)     // time to brake, just hard enough to stop on the mark
                {
                    double b = u * u / (2 * Math.Max(s, 1e-9)), tStop = u / b;
                    t = Math.Min(dt, tStop);
                    if (t >= tStop - 1e-12) { h = stop; v = 0; dt -= t; continue; }
                    h += dir * (u * t - 0.5 * b * t * t); u -= b * t;
                }
                else if (u < top - 1e-9)                    // speed up, to top speed or to the point where braking must start
                {
                    double peak = Math.Min(top, Math.Sqrt((2 * accel * s + u * u) / 2));
                    t = Math.Min(dt, Math.Max(0, (peak - u) / accel));
                    if (t <= 1e-12) { t = Math.Min(dt, 1e-3); }
                    h += dir * (u * t + 0.5 * accel * t * t); u += accel * t;
                }
                else                                         // cruise until braking distance
                {
                    u = top;
                    t = Math.Min(dt, Math.Max(1e-6, (s - u * u / (2 * accel)) / u));
                    h += dir * u * t;
                }
                v = u * dir; dt -= t;
            }
            return Math.Abs(stop - h) < 1e-3 && Math.Abs(v) < 1e-3;
        }

        /// <summary>Seconds a climb from rest to rest takes over this distance.</summary>
        public static double ClimbTime(double distance, double top, double accel)
        {
            distance = Math.Abs(distance);
            double ramp = top * top / accel;          // distance used speeding up and braking at full top speed
            return distance <= ramp ? 2 * Math.Sqrt(distance / accel) : 2 * top / accel + (distance - ramp) / top;
        }

        public static double WrapDegrees(double d)
        {
            d %= 360;
            if (d > 180) d -= 360;
            if (d <= -180) d += 360;
            return d;
        }
    }
}
