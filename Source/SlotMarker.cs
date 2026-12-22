using System;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// A beacon in the counterweight slot over each elevator base that is waiting for its cable. It is a real vessel in
    /// the exact stationary orbit over the base, so it can be targeted, and KSP shows the closest approach, distance and
    /// relative speed. It packs itself away when a counterweight reaches it, comes back if the counterweight drifts off
    /// again, and is gone for good once the cable is lowered. Spawned the same way Contract Configurator spawns vessels.
    /// </summary>
    public static class SlotMarker
    {
        public const string Part = "megaSlotMarker";
        public const double Arrive = 2000, Slow = 10, Leave = 50000;
        static bool broken;

        public static string Name(ElevatorBase e) { return "Counterweight slot: " + e.name; }

        public static Vessel Find(ElevatorBase e)
        {
            string n = Name(e);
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
                Vessel active = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
                foreach (ElevatorBase e in m.bases)
                {
                    CelestialBody b = e.Body;
                    bool want = b != null && !e.deployed && !e.Deploying && Elevators.Problem(b) == null;
                    Vessel mk = Find(e);
                    if (!want) { if (mk != null) mk.Die(); continue; }
                    Vector3d slot = b.GetWorldSurfacePosition(e.lat, e.lon, Phys.Sync(b) - b.Radius);
                    double near = double.MaxValue, rel = double.MaxValue;
                    foreach (Vessel o in FlightGlobals.Vessels)
                    {
                        if (o == null || o == mk || o.mainBody != b || o.LandedOrSplashed || !Phys.HasPart(o, Phys.CounterPart)) continue;
                        double d = Phys.Sub(o.orbit.getPositionAtUT(ut), slot).magnitude;
                        if (d < near) { near = d; rel = Phys.Sub(Phys.OrbitVel(o.orbit, ut), b.getRFrmVel(slot)).magnitude; }
                    }
                    if (mk != null && near < Arrive && rel < Slow)
                    {
                        mk.Die(); e.markerAway = true;
                        if (active != null && Phys.HasPart(active, Phys.CounterPart)) Ui.Say("In the slot over " + e.name + ". The beacon has packed itself away.");
                        continue;
                    }
                    if (e.markerAway && near > Leave) e.markerAway = false;     // the counterweight wandered off: put the beacon back
                    if (mk == null && !e.markerAway) Spawn(e, ut);
                }
            }
            catch (Exception ex) { broken = true; Debug.LogError("[Megastructures] Slot beacons switched off."); Debug.LogException(ex); }
        }

        static void Spawn(ElevatorBase e, double ut)
        {
            CelestialBody b = e.Body;
            Vector3d p = b.GetWorldSurfacePosition(e.lat, e.lon, Phys.Sync(b) - b.Radius);
            Orbit o = new Orbit(0, 0, b.Radius * 2, 0, 0, 0, ut, b);
            o.UpdateFromStateVectors(Phys.Swap(Phys.Sub(p, Phys.Centre(b))), Phys.Swap(b.getRFrmVel(p)), b, ut);
            uint id = ShipConstruction.GetUniqueFlightID(HighLogic.CurrentGame.flightState);
            ConfigNode[] parts = { ProtoVessel.CreatePartNode(Part, id) };
            ConfigNode found = ProtoVessel.CreateDiscoveryNode(Late.E<DiscoveryLevels>("Owned"), Late.E<UntrackedObjectClass>("A"), double.PositiveInfinity, double.PositiveInfinity);
            ConfigNode node = ProtoVessel.CreateVesselNode(Name(e), Late.E<VesselType>("Probe"), o, 0, parts, found);
            HighLogic.CurrentGame.AddVessel(node);
            Debug.Log("[Megastructures] Placed the counterweight slot beacon over " + e.name);
        }
    }
}
