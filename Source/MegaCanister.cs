using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>Right-click unloading for station parts canisters. The button only shows when it would work.</summary>
    public class MegaCanister : PartModule
    {
        float next; string shown = "";

        /// <summary>The nearest unfinished launch station or elevator base this ship is parked at, or null.</summary>
        public static IBuildSite Dock(Vessel v)
        {
            if (v == null || !v.loaded || !v.LandedOrSplashed || MegaScenario.Instance == null) return null;
            IBuildSite best = null; double near = Ui.Range;
            List<IBuildSite> all = new List<IBuildSite>();
            foreach (RailSite s in MegaScenario.Instance.sites) all.Add(s);
            foreach (ElevatorBase s in MegaScenario.Instance.bases) all.Add(s);
            foreach (TowerSite s in MegaScenario.Instance.towers) all.Add(s);
            foreach (LaunchLoop l in MegaScenario.Instance.loops) { all.Add(l.West); all.Add(l.East); }
            bool parts = Phys.PartsAboard(v) > 0.001, cable = Phys.CableAboard(v) > 0.001, magnets = Phys.MagnetsAboard(v) > 0.001;
            foreach (IBuildSite s in all)
            {
                LoopEnd le = s as LoopEnd;
                if (!(parts && !s.PartsDone || cable && s.WantsCable || magnets && le != null && le.WantsMagnets) || s.Body != v.mainBody) continue;
                double d = Phys.GroundDistance(s.Body, v.latitude, v.longitude, s.Lat, s.Lon);
                if (d < near) { near = d; best = s; }
            }
            return best;
        }

        /// <summary>Moves station parts from these canisters into the station. Returns the tonnes used.</summary>
        public static double Unload(IEnumerable<Part> from, IBuildSite s)
        {
            double total = 0;
            foreach (Part p in from)
            {
                PartResource r = p.Resources[Phys.Parts];
                if (r != null && r.amount > 0)
                {
                    double used = s.Deliver(r.amount * Phys.PartsDensity);
                    r.amount = Math.Max(0, r.amount - used / Phys.PartsDensity);
                    total += used;
                }
                PartResource mg = p.Resources[Phys.Magnets];
                LoopEnd le = s as LoopEnd;
                if (le != null && mg != null && mg.amount > 0)
                {
                    double used = le.DeliverMagnets(mg.amount * Phys.PartsDensity);
                    mg.amount = Math.Max(0, mg.amount - used / Phys.PartsDensity);
                    total += used;
                }
                PartResource c = p.Resources[Phys.Cable];
                if (c != null && c.amount > 0)
                {
                    double used = s.DeliverCable(c.amount * Phys.PartsDensity);
                    c.amount = Math.Max(0, c.amount - used / Phys.PartsDensity);
                    total += used;
                }
            }
            Ui.Say(total.ToString("F1") + " t unloaded at " + s.Name + ". " + s.StillNeeds());
            return total;
        }

        [KSPEvent]
        public void UnloadParts()
        {
            try
            {
                IBuildSite s = Dock(part.vessel);
                if (s == null) Ui.Say("Not close enough to a station, elevator base or tower that needs parts");
                else Unload(new[] { part }, s);
                next = 0;
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        [KSPAction("Unload station parts")]
        public void UnloadAction(KSPActionParam p) { UnloadParts(); }

        public override void OnStart(StartState state) { Show(""); }

        void Show(string label)
        {
            BaseEvent e = Events["UnloadParts"];
            bool on = label != "";
            Late.Set(e, "active", on); Late.Set(e, "guiActive", on);
            Late.Set(e, "guiActiveUnfocused", on); Late.Set(e, "unfocusedRange", 5f);      // a Kerbal standing beside it can do it too
            if (on) Late.Set(e, "guiName", label);
            shown = label;
        }

        void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || Time.realtimeSinceStartup < next) return;
            next = Time.realtimeSinceStartup + 0.5f;
            try
            {
                PartResource r = part.Resources[Phys.Parts];
                if (r == null || r.amount < 0.01) r = part.Resources[Phys.Cable];
                if (r == null || r.amount < 0.01) r = part.Resources[Phys.Magnets];
                IBuildSite s = r == null || r.amount < 0.01 ? null : Dock(part.vessel);
                string label = s == null ? "" : "Unload " + (r.amount * Phys.PartsDensity).ToString("F1") + " t at " + s.Name;
                if (label != shown) Show(label);
            }
            catch (Exception e) { Debug.LogException(e); next = float.MaxValue; }
        }
    }
}
