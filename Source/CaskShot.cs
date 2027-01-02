using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// A station packs its own goods into a cask and fires it off its rail, from anywhere: the cask appears at the end
    /// of the rail on its way out, and from then on it is an ordinary vessel, aimed for the long catch orbit round the
    /// planet above (low point safely above the air, high point out by the moon). You go and dock with it there. Left
    /// alone, it stays in that orbit, and the moon it came from may pull it about, or take it back.
    /// The VAB casks are the same parts, for flying the goods yourself.
    /// </summary>
    public static class CaskShot
    {
        /// <summary>Cask sizes: Mk1 1.25 m, Mk2 2.5 m, Mk3 3.75 m, holding this many tonnes.</summary>
        public static readonly double[] Tonnes = { 2, 8, 20 };
        public static readonly string[] Mk = { "Mk1", "Mk2", "Mk3" };

        /// <summary>Each size's empty price, as in its part file, in case the part cannot be read.</summary>
        static readonly double[] Prices = { 3800, 9800, 21000, 4600, 11800, 25000 };

        /// <summary>What a fired cask costs in career: the empty cask, as if bought for the VAB. The goods are the station's own. Free outside career.</summary>
        public static double Price(bool magnets, int size)
        {
            if (!MegaScenario.Career) return 0;
            try
            {
                AvailablePart p = PartLoader.getPartInfoByName(PartFor(magnets, size));
                object c = p == null ? null : Late.Get(p, "cost");
                if (c != null) return Convert.ToDouble(c);
            }
            catch (Exception) { }
            return Prices[(magnets ? 3 : 0) + size];
        }

        public static string PartFor(bool magnets, int size)
        {
            string b = magnets ? Phys.MagnetPart : Phys.CablePart;
            return size == 0 ? b : b + (size + 1);
        }

        /// <summary>Every cask part of one kind, smallest first.</summary>
        public static string[] Parts(bool magnets) { return new[] { PartFor(magnets, 0), PartFor(magnets, 1), PartFor(magnets, 2) }; }

        /// <summary>A catch orbit's low point round the planet above: 25 km over its air, or 30 km over the ground with none.</summary>
        public static double CatchPe(RailSite s) { return Phys.LowestSafe(s.Body.referenceBody) + 25000; }

        /// <summary>The rail speed that drops a cask into the catch orbit, or 0 if this station cannot.</summary>
        public static double Speed(RailSite s)
        {
            CelestialBody h = s.Body == null ? null : s.Body.referenceBody;
            if (h == null || h == s.Body || Phys.IsStar(h) || s.rail == null || s.rail.Length < 2) return 0;
            try { return Forecast.SpeedForHome(s, CatchPe(s), Cfg.MaxSpeed); }
            catch (Exception e) { Debug.LogException(e); return 0; }
        }

        /// <summary>Why this station cannot fire a cask now, or null if it can.</summary>
        public static string Problem(RailSite s, double ut)
        {
            if (!s.Open) return "The station is not open yet.";
            double have = s.MakesMagnets ? s.Magnets(ut) : s.Cable(ut);
            if (have < 0.05) return "Nothing in store yet.";
            if (s.readyAt > ut) return "Capacitors recharging: " + (s.readyAt - ut).ToString("F0") + " s.";
            if (RailRide.Current != null && RailRide.Current.site == s) return "The sled is busy.";
            return null;
        }

        /// <summary>Packs up to a cask's worth from the store and fires it. Returns the cask's name, or null if it could not.</summary>
        public static string Fire(RailSite s, int size, double speed)
        {
            double ut = Planetarium.GetUniversalTime();
            if (Problem(s, ut) != null || speed <= 0 || s.rail == null || s.rail.Length < 2) return null;
            bool mag = s.MakesMagnets;
            double price = Price(mag, size);
            if (price > 0 && !Workers.Pay(price, "VesselRollout")) return null;
            double t = mag ? s.TakeMagnets(Tonnes[size], ut) : s.TakeCable(Tonnes[size], ut);
            if (t < 0.01) return null;

            // Where the rail lets go, and how fast: as the forecast works it out.
            CelestialBody b = s.Body; RailPath r = s.Path;
            Vector3d o, fw, up; s.Frame(out o, out fw, out up);
            double pf, pu, df, du; r.At(r.Length, out pf, out pu, out df, out du);
            Vector3d at = o + fw * pf + up * pu, vel = (fw * df + up * du) * speed + b.getRFrmVel(at);
            at = at + up * 20;      // clear of the rail's end
            Orbit orbit = new Orbit(0, 0, b.Radius * 2, 0, 0, 0, ut, b);
            orbit.UpdateFromStateVectors(Phys.Swap(Phys.Sub(at, Phys.Centre(b))), Phys.Swap(vel), b, ut);

            MegaScenario m = MegaScenario.Instance;
            int n = m == null ? 1 : (int)m.Stat("casksFired") + 1;
            string name = s.name + " " + (mag ? "magnet" : "cable") + " cask " + n;
            string part = PartFor(mag, size);
            uint id = ShipConstruction.GetUniqueFlightID(HighLogic.CurrentGame.flightState);
            ConfigNode pn = ProtoVessel.CreatePartNode(part, id);
            Fill(pn, mag ? Phys.Magnets : Phys.Cable, t, Tonnes[size]);
            ConfigNode found = ProtoVessel.CreateDiscoveryNode(Late.E<DiscoveryLevels>("Owned"), Late.E<UntrackedObjectClass>("A"), double.PositiveInfinity, double.PositiveInfinity);
            ConfigNode node = ProtoVessel.CreateVesselNode(name, Late.E<VesselType>("Ship"), orbit, 0, new[] { pn }, found);
            HighLogic.CurrentGame.AddVessel(node);
            LastArrival = double.NaN;
            try { LastArrival = Arrival(s, speed, vel, at, ut); } catch (Exception e) { Debug.LogException(e); }
            if (s.alarm && !double.IsNaN(LastArrival)) Alarm(name, LastArrival, s.Body.referenceBody);

            s.readyAt = ut + Cfg.RechargeSeconds;
            s.Count("casksFired");
            if (m != null) m.AddStat(mag ? "magnetsFired" : "cableFired", t);
            Debug.Log("[Megastructures] " + s.name + " fired " + name + " (" + Mk[size] + ", " + t.ToString("F1") + " t) at " + speed.ToString("F0") + " m/s");
            return name;
        }

        /// <summary>When the last cask fired first passes its low point round the planet above, or NaN.</summary>
        public static double LastArrival = double.NaN;

        /// <summary>
        /// When a cask leaving the rail at this state first reaches its low point round the planet above: out of the moon's
        /// pull (coasted step by step, as the forecast does), then along its orbit round the planet to the low point.
        /// </summary>
        static double Arrival(RailSite s, double speed, Vector3d vel, Vector3d at, double ut)
        {
            CelestialBody b = s.Body, home = b.referenceBody;
            Vector3d rel = Phys.Sub(at, Phys.Centre(b));
            double[] p = { rel.x, rel.y, rel.z }, v = { vel.x, vel.y, vel.z };
            double t = ShotMath.Escape(Phys.Mu(b), b.sphereOfInfluence, p, v);
            if (t < 0) return double.NaN;
            double out0 = ut + t;
            Vector3d mp = Phys.Sub(b.orbit.getPositionAtUT(out0), Phys.Centre(home)), mv = Phys.OrbitVel(b.orbit, out0);
            double[] hp = { mp.x + p[0], mp.y + p[1], mp.z + p[2] }, hv = { mv.x + v[0], mv.y + v[1], mv.z + v[2] };
            double tp = TimeToPe(Phys.Mu(home), hp, hv);
            return double.IsNaN(tp) ? double.NaN : out0 + tp;
        }

        /// <summary>Time from this state to the next periapsis, by Kepler. NaN if it is not on a closed orbit.</summary>
        public static double TimeToPe(double mu, double[] p, double[] v)
        {
            double r = ShotMath.Len(p), s2 = v[0] * v[0] + v[1] * v[1] + v[2] * v[2], rv = p[0] * v[0] + p[1] * v[1] + p[2] * v[2];
            double a = 1 / (2 / r - s2 / mu);
            if (a <= 0) return double.NaN;
            double ec = 1 - r / a, es = rv / Math.Sqrt(mu * a), e = Math.Sqrt(ec * ec + es * es);
            double E = Math.Atan2(es, ec), M = E - e * Math.Sin(E), n = Math.Sqrt(mu / (a * a * a));
            M = (M % (2 * Math.PI) + 2 * Math.PI) % (2 * Math.PI);
            return (2 * Math.PI - M) / n;
        }

        /// <summary>A stock KSP alarm, found by name: the Alarm Clock arrived in 1.12 and is not in every build. False if it could not be set.</summary>
        public static bool Alarm(string cask, double ut, CelestialBody home)
        {
            try
            {
                Type raw = Type.GetType("AlarmTypeRaw, Assembly-CSharp"), sc = Type.GetType("AlarmClockScenario, Assembly-CSharp");
                if (raw == null || sc == null) { Debug.Log("[Megastructures] No stock Alarm Clock: no alarm for " + cask); return false; }
                object a = Activator.CreateInstance(raw);
                Late.Set(a, "title", cask + " at its low point");
                Late.Set(a, "description", cask + " passes the low point of its orbit round " + home.bodyName + ": the easiest place to meet it and dock.");
                Late.Set(a, "ut", ut);
                Late.CallStatic(sc, "AddAlarm", a);
                Debug.Log("[Megastructures] Alarm set for " + cask + " at UT " + ut.ToString("F0"));
                return true;
            }
            catch (Exception e) { Debug.Log("[Megastructures] Could not set an alarm for " + cask + ": " + e.Message); return false; }
        }

        /// <summary>Sets the cask's goods in its part node: the RESOURCE node KSP made from the part, or a new one.</summary>
        static void Fill(ConfigNode part, string res, double tonnes, double cap)
        {
            string units = (tonnes / Phys.PartsDensity).ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            ConfigNode[] rs = part.GetNodes("RESOURCE");
            if (rs != null)
                foreach (ConfigNode r in rs)
                    if (r.GetValue("name") == res) { r.SetValue("amount", units, true); return; }
            ConfigNode n = part.AddNode("RESOURCE");
            n.AddValue("name", res); n.AddValue("amount", units); n.AddValue("maxAmount", (cap / Phys.PartsDensity).ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            n.AddValue("flowState", "True"); n.AddValue("isTweakable", "False"); n.AddValue("hideFlow", "False"); n.AddValue("isVisible", "True"); n.AddValue("flowMode", "Both");
        }
    }
}
