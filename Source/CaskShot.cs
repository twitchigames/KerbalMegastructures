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

            s.readyAt = ut + Cfg.RechargeSeconds;
            s.Count("casksFired");
            if (m != null) m.AddStat(mag ? "magnetsFired" : "cableFired", t);
            Debug.Log("[Megastructures] " + s.name + " fired " + name + " (" + Mk[size] + ", " + t.ToString("F1") + " t) at " + speed.ToString("F0") + " m/s");
            return name;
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
