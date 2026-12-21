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

        public static double WrapDegrees(double d)
        {
            d %= 360;
            if (d > 180) d -= 360;
            if (d <= -180) d += 360;
            return d;
        }
    }
}
