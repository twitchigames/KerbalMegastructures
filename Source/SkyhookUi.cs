using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>The skyhook's boxes: the hub being built, the spinning hook, the wait on the pad, and the ride.</summary>
    public partial class Ui
    {
        object removingHook;

        static string Clock(double seconds)
        {
            seconds = Math.Max(0, seconds);
            if (seconds < 60) return seconds.ToString("F0") + " s";
            if (seconds < 3600) return Math.Floor(seconds / 60) + " min " + Math.Floor(seconds % 60).ToString("00") + " s";
            return Math.Floor(seconds / 3600) + " h " + Math.Floor(seconds % 3600 / 60).ToString("00") + " min";
        }

        /// <summary>The towers here that could have a skyhook planned over them now.</summary>
        static List<TowerSite> HookTowers(CelestialBody b) { return Towers.On(b).FindAll(t => t.Open && Skyhooks.Over(t) == null); }

        /// <summary>Whether Start something here offers a skyhook on this world, and at what price.</summary>
        bool HookOffered(CelestialBody b, out double price)
        {
            price = 0;
            if (!MegaScenario.Career) return Towers.On(b).Exists(t => t.Open && Skyhooks.Over(t) == null);
            if (!b.isHomeWorld) return false;
            if (M.Done(Stage.HookRide)) { price = Cfg.HookPrice; return M.hooks.Count > 0 || Towers.On(b).Exists(t => t.Open); }
            return M.Working(Stage.HookHub) && M.hooks.Count == 0;
        }

        /// <summary>Start something here: one button for each open tower without a hook.</summary>
        void HookStart(CelestialBody b, List<string> labels, List<Action> acts, List<bool> can)
        {
            double price;
            if (!HookOffered(b, out price)) return;
            List<TowerSite> open = HookTowers(b);
            if (open.Count == 0)
            {
                if (MegaScenario.Career && !M.Done(Stage.HookRide)) { labels.Add("Plan a skyhook (needs an open space tower)"); acts.Add(() => { }); can.Add(false); }
                return;
            }
            foreach (TowerSite t in open)
            {
                TowerSite tt = t;
                labels.Add("Plan a skyhook over " + t.name + (price > 0 ? Price(price) : ""));
                acts.Add(() => PlanHook(tt, price)); can.Add(price <= 0 || Afford(price));
            }
        }

        void PlanHook(TowerSite t, double price)
        {
            Skyhook h = Skyhook.Over(t, Planetarium.GetUniversalTime());
            if (h == null) { Say("No skyhook can reach " + t.name + " from a safe orbit."); return; }
            if (price > 0)
            {
                if (!Workers.Pay(price)) { Say("Not enough funds"); return; }
            }
            M.hooks.Add(h); MegaScenario.Count("hooksPlanned");
            Say(h.name + " planned. Its hub is in a circular orbit over the equator, " + Phys.Km(h.HubHeight) + " up: target " + HubMarker.Name(h) + " to meet it.");
        }

        /// <summary>Whether Start something here offers a rail skyhook over this tower, and at what price.</summary>
        bool RailHookOffered(TowerSite t, out double price)
        {
            price = 0;
            if (!t.Open || !t.CrookDone || Skyhooks.Over(t) == null || Skyhooks.RailOver(t) != null) return false;
            if (!MegaScenario.Career) return true;
            if (M.Done(Stage.HookRail)) { price = Cfg.HookPrice; return true; }
            return M.Working(Stage.HookRail) && !M.hooks.Exists(h => h.rail);
        }

        /// <summary>Start something here: a rail skyhook over each tower that has a launch rail and a skyhook.</summary>
        void RailHookStart(CelestialBody b, List<string> labels, List<Action> acts, List<bool> can)
        {
            foreach (TowerSite t in Towers.On(b))
            {
                double price;
                if (!RailHookOffered(t, out price)) continue;
                TowerSite tt = t;
                labels.Add("Plan a rail skyhook for " + t.name + "'s launch rail" + (price > 0 ? Price(price) : ""));
                acts.Add(() => PlanRailHook(tt, price)); can.Add(price <= 0 || Afford(price));
            }
        }

        void PlanRailHook(TowerSite t, double price)
        {
            Skyhook first = Skyhooks.Over(t), h = Skyhook.ForRail(t, first);
            if (h == null) { Say("No rail skyhook in " + first.name + "'s orbit can meet a ship off " + t.name + "'s launch rail above the air."); return; }
            if (price > 0 && !Workers.Pay(price)) { Say("Not enough funds"); return; }
            M.hooks.Add(h);
            Say(h.name + " planned: its hub shares " + first.name + "'s orbit, half an orbit behind it. Target " + HubMarker.Name(h) + " to meet it.");
        }

        /// <summary>A skyhook's box in its world.</summary>
        /// <summary>A skyhook of its own, not over a tower: a box of the world's one-open-at-a-time kind.</summary>
        void HookPanel(Vessel v, CelestialBody b, Skyhook h)
        {
            Fold(h.name, Sky, HookState(h));
            HookBody(v, b, h);
        }

        /// <summary>What a skyhook's box or tab holds.</summary>
        void HookBody(Vessel v, CelestialBody b, Skyhook h)
        {
            double ut = Planetarium.GetUniversalTime();
            bool here = v != null && v.mainBody == b;
            string slot = here ? h.SlotProblem(v) : "away";
            if (here && !v.LandedOrSplashed && (!h.PartsDone || !h.CableDone || h.sunk > 1))
            {
                double d, rel; h.FromHub(v, out d, out rel);
                Row("Hub", d < 10000 ? (d / 1000).ToString("F2") + " km, " + rel.ToString("F0") + " m/s" : Phys.Km(d) + " away", slot == null ? Leaf : Text);
            }
            else if (!h.PartsDone || !h.CableDone) Row("Hub's orbit", Phys.Km(h.radius - b.Radius) + ", circular, over the equator");
            if (HighLogic.LoadedSceneIsFlight && here && (!h.PartsDone || !h.CableDone || h.sunk > 1) && slot != null)
            {
                Vessel mk = HubMarker.Find(h);
                if (mk != null && GUILayout.Button("Target the hub")) Do("Targeting", () => { if (Navigate.Ship(mk)) Say("Target: " + mk.vesselName + "."); });
            }
            if (!h.PartsDone)
            {
                Bar("Hub core", h.core, Cfg.HookCoreTonnes, "t");
                Bar("Power plant", h.power, Cfg.HookPowerTonnes, "t");
                Bar("Reel", h.reel, Cfg.HookReelTonnes, "t");
                double t = here ? Phys.PartsAboard(v) : 0;
                if (here && slot == null && t > 0.01) { if (GUILayout.Button("Unload station parts (" + t.ToString("F1") + " t aboard)")) Do("Unloading", () => MegaCanister.Unload(v.parts, h)); }
                else NextLine(here && slot != null && t > 0.01 ? slot : "fly station parts up to the hub (target it: " + HubMarker.Name(h) + ") and unload them alongside it. " + h.StillNeeds());
                if (MegaScenario.Shortcuts && GUILayout.Button("Shortcut: build the hub now")) Do("Building", () => { h.Deliver(1000); Say("Hub built. Next: " + h.CableNeed + " t of Munar cable."); });
            }
            else if (!h.CableDone)
            {
                Bar("Cable", h.cable, h.CableNeed, "t");
                double t = here ? Phys.CableAboard(v) : 0;
                if (here && slot == null && t > 0.01) { if (GUILayout.Button("Unload cable casks (" + t.ToString("F1") + " t aboard)")) Do("Unloading", () => MegaCanister.Unload(v.parts, h)); }
                else NextLine(here && slot != null && t > 0.01 ? slot : "bring Munar cable from the Mun station in cable casks, carried or fired and caught, and unload it alongside the hub.");
                if (MegaScenario.Shortcuts && GUILayout.Button("Shortcut: wind the cable on now")) Do("Winding", () => { h.DeliverCable(1000); Say("Cable wound on."); });
            }
            else if (!h.spun)
            {
                if (h.spinStart < 0)
                {
                    NextLine("let the cable down and spin it up. It takes " + Clock(Cfg.HookSpinSeconds) + "; you can fly elsewhere meanwhile.");
                    if (GUILayout.Button("Lower the tip and spin up")) Do("Spinning up", () => { h.StartSpin(Planetarium.GetUniversalTime()); Say("The cable is going down. " + h.name + " spins up in " + Clock(Cfg.HookSpinSeconds) + "."); });
                }
                else Row("Spinning up", Clock(h.spinStart + Cfg.HookSpinSeconds - ut) + " left");
                if (MegaScenario.Shortcuts && GUILayout.Button("Shortcut: spin up now")) Do("Spinning up", () => { h.StartSpin(Planetarium.GetUniversalTime()); h.spinStart -= Cfg.HookSpinSeconds; h.Tick(Planetarium.GetUniversalTime()); Say(h.name + " is spinning."); });
            }
            else
            {
                Row("Hub height", Phys.Km(h.HubHeight) + (h.sunk > 1 ? ", " + Phys.Km(h.sunk) + " low" : ""), h.TooLow ? Rust : h.Low ? Amber : Text);
                if (h.rail)
                {
                    Row("Catches off", h.tower + "'s launch rail, " + Phys.Km(h.TipHeight) + " up");
                    Row("Rail speed", h.railSpeed.ToString("N0") + " m/s");
                    Row("Next catch", h.TooLow ? "not catching" : Clock(h.NextPass(ut) - ut));
                    if (h.TooLow) NextLine("the hub has sunk too far: its tip would be in the air. Bring propellant to the hub and unload it there to raise it.");
                    else if (v == null || v.GetComponent<RailRide>() == null) NextLine("load a ship onto the launch rail and fire for the catch.");
                }
                else
                {
                    Row("Reaches down to", h.tower + " pad, " + Phys.Km(h.TipHeight));
                    Row("Next pass over " + h.tower, h.TooLow ? "not catching" : Clock(h.NextPass(ut) - ut));
                    if (h.TooLow) NextLine("the hub has sunk too far: the tip would hit the tower. Bring propellant to the hub and unload it there to raise it.");
                    else if (!Waiting(v)) NextLine("ride the lift to the pad and wait there.");
                }
                if (h.sunk > 1)
                {
                    double p = here ? Skyhook.Propellant(v) : 0;
                    if (here && slot == null && p > 0.01) { if (GUILayout.Button("Unload propellant to raise the hub (" + p.ToString("F1") + " t aboard)")) Do("Boosting", () => { double used = h.UnloadPropellant(v); Say(used.ToString("F1") + " t of propellant used. Hub at " + Phys.Km(h.HubHeight) + "."); }); }
                    else if (h.Low) NextLine(here && slot != null && p > 0.01 ? slot : "bring liquid fuel, oxidiser or monopropellant to the hub and unload it alongside.");
                    if (MegaScenario.Shortcuts && GUILayout.Button("Shortcut: boost now")) Do("Boosting", () => { h.Boost(1e9); Say("Hub back at " + Phys.Km(h.HubHeight) + "."); });
                }
            }
            if (MegaScenario.Shortcuts && GUILayout.Button(removingHook == h ? "Really remove it?" : "Shortcut: remove skyhook"))
            {
                if (removingHook != h) removingHook = h;
                else Do("Removing", () => { M.hooks.Remove(h); removingHook = null; });
            }
        }

        static bool Waiting(Vessel v) { return v != null && Skyhooks.Waiting(v) != null; }

        /// <summary>On the pad, under a skyhook: when the tip comes, and a way to wait for it.</summary>
        void HookPadInfo(Vessel v, TowerSite t)
        {
            Skyhook h = Skyhooks.Over(t);
            if (h == null || !h.Spinning) return;
            double ut = Planetarium.GetUniversalTime();
            if (h.TooLow) { Row(h.name, "too low to catch", Rust); Note("The hub has sunk too far. Boost it before the next ride."); return; }
            double wait = h.NextPass(ut) - ut;
            Row("Skyhook tip arrives in", Clock(wait), wait < 60 ? Leaf : Text);
            Note("Stay on the pad. As the tip comes down it all but stops overhead, and its grapple pulls the ship in.");
            if (wait > 30 && GUILayout.Button("Warp to the catch")) Do("Warping", () => Skyhooks.WarpTo(h));
        }

        /// <summary>On the launch rail's sled, with a rail skyhook spinning: fire for the catch, or wait for it.</summary>
        bool RailCatchPanel(RailRide ride, TowerSite t)
        {
            Skyhook h = Skyhooks.RailOver(t);
            if (h == null || !h.Spinning) return false;
            double ut = Planetarium.GetUniversalTime();
            Divider();
            if (h.TooLow) { Row(h.name, "too low to catch", Rust); return false; }
            Row(h.name, "spinning", Leaf);
            if (ride.catchFor == null)
            {
                Row("Next catch", Clock(h.NextPass(ut) - ut));
                if (HelpButton("FIRE FOR THE CATCH", "The rail throws the ship at " + h.railSpeed.ToString("N0") + " m/s at just the right moment; " + Clock(h.coast) + " later the tip comes down to the top of its arc and takes it.")) Do("Timing", () => { ride.TimeFor(h); Say("Set to fire in " + Clock(ride.armAt - Planetarium.GetUniversalTime()) + "."); });
                return false;
            }
            Row("Fires in", Clock(ride.armAt - ut), ride.armAt - ut < 30 ? Leaf : Text);
            Row("Catch", "in " + Clock(ride.catchPass - ut) + ", " + Phys.Km(h.TipHeight) + " up");
            if (ride.armAt - ut > 30 && GUILayout.Button("Warp to the firing")) Do("Warping", () => Skyhooks.WarpTo(ride.armAt - 15));
            if (GUILayout.Button("Cancel the catch")) Do("Cancelling", () => ride.Untime());
            return true;
        }

        /// <summary>Thrown off the rail, on the way up to the rail skyhook's tip.</summary>
        void CoastFlight(Vessel v, RailCoast c)
        {
            Skyhook h = c.hook; double ut = Planetarium.GetUniversalTime();
            Head(h.name, Sky);
            Big(ut < c.pass ? "Catch in " + Clock(c.pass - ut) : "Reaching for you");
            Row("Tip", Phys.Close(c.Gap(ut)) + " away");
            double miss, above, ahead, side, speed;
            if (c.Forecast(ut, out miss, out above, out ahead, out side, out speed))
            {
                double reach = Cfg.HookRailReachKm * 1000;
                Row("At the catch", Phys.Close(miss) + " off", miss <= reach ? Leaf : Rust);
                Row("   up / down", Phys.Close(above) + (above >= 0 ? " above the tip" : " below the tip"));
                Row("   along", Phys.Close(ahead) + (ahead >= 0 ? " ahead" : " behind"));
                Row("   to the side", Phys.Close(side));
                Row("Against the tip", Phys.CloseSpeed(speed));
                Note(v.altitude < h.Body.atmosphereDepth ? "The forecast leaves out the air, which slows you a little until you are out of it." : "Within " + Phys.Close(reach) + " the grapple takes you. Steer with RCS or engines to close it.");
            }
            if (GUILayout.Button("Wave off: no catch")) Do("Waving off", () => c.WaveOff("Waved off. Flying on."));
        }

        /// <summary>The ride on the hook's tip.</summary>
        void HookFlight(Vessel v, HookRide ride)
        {
            Skyhook h = ride.hook; CelestialBody b = h.Body;
            double ut = Planetarium.GetUniversalTime(), pe, ap; bool esc;
            Head(h.name, Sky);
            Vector3d at = h.TipAt(ut);
            Row("Height", Phys.Km(Phys.Sub(at, Phys.Centre(b)).magnitude - b.Radius));
            Row("Speed", h.TipVelocity(ut).magnitude.ToString("N0") + " m/s");
            double air = b.Radius + (b.atmosphere ? b.atmosphereDepth : 0);
            // One row picks the aim, one line says what it gives, one button lets go.
            GUILayout.BeginHorizontal();
            GUILayout.Label("Let go", GUILayout.Width(60));
            if (GUILayout.Button("◀", GUILayout.Width(30))) Do("Aim", () => ride.StepAim(-1));
            GUILayout.Label(AimLabel(ride.aim), GUILayout.ExpandWidth(true));
            if (GUILayout.Button("▶", GUILayout.Width(30))) Do("Aim", () => ride.StepAim(1));
            GUILayout.EndHorizontal();
            double when = double.IsNaN(ride.armedAt) ? h.AimTime(ride.aim, ut) : ride.armedAt;
            if (double.IsNaN(when)) Note(ride.aim == Skyhook.AimOrbit ? "No release on this turn stays bound: ride round." : "Too late for that on this turn: ride round, or pick another.");
            else
            {
                h.Forecast(when, out pe, out ap, out esc);
                string what = esc ? "escapes " + b.bodyName : "apoapsis " + Phys.Km(ap - b.Radius) + ", periapsis " + (pe < b.Radius ? "underground" : Phys.Km(pe - b.Radius));
                Row(when - ut < 0.5 ? "Now" : "In " + Clock(when - ut), what, esc || pe >= air ? Leaf : Text);
                if (!esc && pe < air && pe > b.Radius) Note("Its low point is in the air: burn prograde at apoapsis to lift it.");
                if (h.Moons().Exists(c => c.bodyName == ride.aim)) Note("Reaches " + ride.aim + "'s orbit; whether " + ride.aim + " is there to meet you depends on the pass. Check the encounter on the map.");
                Row("Costs the hub", Phys.Km(h.SinkFor(ride.tonnes, ride.caughtAt, when)) + " of height", h.sunk + h.SinkFor(ride.tonnes, ride.caughtAt, when) >= Cfg.HookStopKm * 1000 ? Amber : Text);
            }
            bool armed = !double.IsNaN(ride.armedAt);
            if (GUILayout.Button(armed ? "Letting go in " + Clock(ride.armedAt - ut) + " (cancel)" : ride.aim == Skyhook.AimNow ? "LET GO" : "LET GO " + AimLabel(ride.aim).ToUpperInvariant()))
                Do("Letting go", () => ride.Press());
        }

        static string AimLabel(string aim)
        {
            switch (aim)
            {
                case Skyhook.AimNow: return "now";
                case Skyhook.AimOrbit: return "for orbit";
                case Skyhook.AimTop: return "at the top";
            }
            return "for " + aim;
        }
    }
}
