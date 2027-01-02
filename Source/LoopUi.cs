using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>The launch loop's boxes: the line survey, building both stations, filling the rotor and spinning it up.</summary>
    public partial class Ui
    {
        CelestialBody loopWorld; LaunchLoop lookingLoop, removingLoop;

        bool LoopSurveyOn(CelestialBody b)
        {
            if (b == loopWorld) return true;
            return MegaScenario.Career && b.isHomeWorld && M.Reached(Stage.LoopSite) && (M.Working(Stage.LoopSite) || M.OnOffer(Stage.LoopSite)) && !M.loops.Exists(x => x.Body == b);
        }

        /// <summary>"Plan a launch loop" in Start something here: any world with ground outside career; in career, more once the first is open.</summary>
        void LoopStart(CelestialBody b, List<string> labels, List<Action> acts, List<bool> can)
        {
            if (b.pqsController == null) return;
            bool career = MegaScenario.Career;
            int n = M.loops.FindAll(x => x.Body == b).Count;
            if (career && !(M.Done(Stage.LoopSpin) && n > 0)) return;
            CelestialBody w = b;
            labels.Add(loopWorld == b ? "Hide the launch loop survey" : (n > 0 ? "Plan another launch loop" : "Plan a launch loop") + (career ? Price(Cfg.LoopPrice) : ""));
            acts.Add(() => { loopWorld = loopWorld == w ? null : w; lookingLoop = null; });
            can.Add(loopWorld == b || !career || Afford(Cfg.LoopPrice));
        }

        void LoopSurveyPanel(CelestialBody b)
        {
            Head("Launch loop lines: " + b.bodyName, Sky);
            List<LaunchLoop> lines = M.loopLines.FindAll(x => x.Body == b);
            double h = b.atmosphere ? b.atmosphereDepth + 5000 : 30000;
            NextLine("pick a line. The west station stands on dry ground on the equator" + (b.isHomeWorld ? ", within " + Phys.Km(Loops.FromKsc) + " of the Space Center" : "") + "; from it a ramp climbs to " + Phys.Km(h) + ", the track runs " + Cfg.LoopTrackKm.ToString("F0") + " km east along the top, and a ramp comes down to the east station. Over the sea, the east station floats.");
            if (lines.Count == 0)
            {
                if (GUILayout.Button("Find lines on " + b.bodyName)) Do("Searching", () => { M.loopLines.RemoveAll(x => x.Body == b); M.loopLines.AddRange(Loops.FindLines(b)); if (!M.loopLines.Exists(x => x.Body == b)) Say("No flat, dry ground on the equator there."); });
                return;
            }
            foreach (LaunchLoop l in lines)
            {
                bool sel = lookingLoop == l;
                string from = b.isHomeWorld ? ", " + Phys.Km(Phys.GroundDistance(b, l.lat, l.lon, Elevators.KscLat, Elevators.KscLon)) + " from the Space Center" : "";
                if (GUILayout.Toggle(sel, l.name + from, sel ? tabOn : tabOff)) lookingLoop = l;
                if (!sel) continue;
                double ew = Phys.Terrain(b, l.East.Lat, l.East.Lon);
                Row("West station", "on the equator at " + l.lon.ToString("F2") + "°");
                Row("East station", Phys.Km(l.Span) + " east, " + (b.ocean && ew < 5 ? "on the sea" : "on land"));
                Row("Track", Phys.Km(l.Height) + " up, " + Cfg.LoopTrackKm.ToString("F0") + " km level");
                Row("Station parts", (Cfg.LoopWestTonnes + Cfg.LoopPowerTonnes + Cfg.LoopEastTonnes).ToString("F0") + " t, and " + Cfg.LoopMagnets.ToString("F0") + " t of magnets");
                if (GUILayout.Button("Build the loop here")) Do("Planning", () => Choose(b, l));
            }
            if (GUILayout.Button("Look again")) Do("Searching", () => { M.loopLines.RemoveAll(x => x.Body == b); M.loopLines.AddRange(Loops.FindLines(b)); lookingLoop = null; });
        }

        void Choose(CelestialBody b, LaunchLoop l)
        {
            bool paid = MegaScenario.Career && M.loops.Exists(x => x.body == l.body);
            if (paid && !Workers.Pay(Cfg.LoopPrice)) { Say("Not enough funds: a launch loop costs " + Cfg.LoopPrice.ToString("N0") + "."); return; }
            int n = M.loops.FindAll(x => x.body == l.body).Count + 1;
            LaunchLoop made = new LaunchLoop { name = (b.isHomeWorld && n == 1 ? "Equator" : b.bodyName + (n > 1 ? " " + n : "")) + " launch loop", body = l.body, lat = l.lat, lon = l.lon };
            M.loops.Add(made); M.loopLines.RemoveAll(x => x.Body == b);
            MegaScenario.Count("loopLinesChosen");
            loopWorld = null; lookingLoop = null; Focus(made.name);
            Say(made.name + " planned. Bring station parts to both ends: the west station first.");
        }

        static string LoopSummary(LaunchLoop l)
        {
            if (!l.PartsDone) return "building";
            if (!l.RotorFull) return "rotor " + (l.magnets / Cfg.LoopMagnets * 100).ToString("F0") + "%";
            if (!l.Spinning) return "ready to spin up";
            if (!l.Open) return "rising, " + (l.Risen(Planetarium.GetUniversalTime()) * 100).ToString("F0") + "%";
            return "open";
        }

        void LoopPanel(Vessel v, CelestialBody b, LaunchLoop l)
        {
            Fold(l.name, Sky, LoopSummary(l));
            bool here = v != null && v.mainBody == b;
            double fw = here ? Phys.GroundDistance(b, v.latitude, v.longitude, l.West.Lat, l.West.Lon) : double.MaxValue;
            double fe = here ? Phys.GroundDistance(b, v.latitude, v.longitude, l.East.Lat, l.East.Lon) : double.MaxValue;
            LoopEnd at = !here || !v.LandedOrSplashed ? null : fw < Range ? l.West : fe < Range ? l.East : null;
            if (here)
            {
                Row("West station", fw < Range ? "In range" : Phys.Km(fw) + ", bearing " + Phys.Bearing(b, v.latitude, v.longitude, l.West.Lat, l.West.Lon).ToString("000") + "°", fw < Range ? Leaf : Text);
                Row("East station", fe < Range ? "In range" : Phys.Km(fe) + ", bearing " + Phys.Bearing(b, v.latitude, v.longitude, l.East.Lat, l.East.Lon).ToString("000") + "°", fe < Range ? Leaf : Text);
                GUILayout.BeginHorizontal();
                TargetButton(v, b, l.West.Lat, l.West.Lon, 0, l.West.Name, "Target the west station", fw);
                TargetButton(v, b, l.East.Lat, l.East.Lon, 0, l.East.Name, "Target the east station", fe);
                GUILayout.EndHorizontal();
            }
            if (MegaScenario.Shortcuts)
            {
                GUILayout.BeginHorizontal();
                if (here && fw > Range && GUILayout.Button("Shortcut: go to the west station")) Do("Move", () => { double la, lo; ShotMath.Walk(l.West.Lat, l.West.Lon, 180, 400 / b.Radius, out la, out lo); Phys.LowerTo(v, la, lo, false); });
                if (GUILayout.Button(removingLoop == l ? "Really remove it?" : "Shortcut: remove loop"))
                {
                    if (removingLoop != l) removingLoop = l;
                    else Do("Removing", () => { M.loops.Remove(l); removingLoop = null; });
                }
                GUILayout.EndHorizontal();
            }
            double ut = Planetarium.GetUniversalTime();
            if (!l.PartsDone)
            {
                Bar("West station", l.west, Cfg.LoopWestTonnes, "t");
                Bar("Its power plant", l.power, Cfg.LoopPowerTonnes, "t");
                Bar("East station", l.east, Cfg.LoopEastTonnes, "t");
                NextLine("bring station parts in canisters and land inside the circle at either end. " + l.StillNeeds());
                if (MegaScenario.Shortcuts && GUILayout.Button("Shortcut: build both stations now"))
                    Do("Building", () => { l.West.Deliver(1000); l.East.Deliver(1000); Say("Both stations built."); });
                if (at == null) return;
                double tons = Phys.PartsAboard(v);
                if (tons < 0.01) Line("No station parts aboard. Bring them in canisters (Utility tab).");
                else if (at.PartsDone) Line("This station is finished: take the parts to the " + (at.east ? "west" : "east") + " station.");
                else if (GUILayout.Button("Unload station parts (" + tons.ToString("F1") + " t aboard)")) Do("Unloading", () => MegaCanister.Unload(v.parts, at));
                return;
            }
            if (!l.RotorFull)
            {
                Bar("Rotor magnets", l.magnets, Cfg.LoopMagnets, "t");
                NextLine("fill the rotor with Minmus magnets at either station: fire casks from a Minmus station, dock with them and bring them down, or carry them, then land inside the circle and unload.");
                if (MegaScenario.Shortcuts && GUILayout.Button("Shortcut: fill the rotor now")) Do("Filling", () => { l.West.DeliverMagnets(1000); Say("The rotor is full."); });
                if (at == null) return;
                double mt = Phys.MagnetsAboard(v);
                if (mt < 0.01) Line("No magnets aboard.");
                else if (GUILayout.Button("Unload magnets into the rotor (" + mt.ToString("F1") + " t aboard)")) Do("Unloading", () => MegaCanister.Unload(v.parts, at));
                return;
            }
            if (!l.Spinning)
            {
                Bar("Rotor magnets", l.magnets, Cfg.LoopMagnets, "t");
                NextLine("spin the rotor up. As it speeds up it lifts the sheath off the ground, and the track rises to " + Phys.Km(l.Height) + " over " + Phys.Duration(Cfg.LoopSpinSeconds) + ". Time warp is fine, and you can fly elsewhere.");
                GUILayout.Space(4);
                if (FireButton("SPIN UP THE ROTOR")) Do("Spinning up", () => { l.spinStart = Planetarium.GetUniversalTime(); MegaScenario.Count("loopsSpun"); Say(l.name + "'s rotor is spinning up. The track is lifting off."); });
                return;
            }
            if (!l.Open)
            {
                double r = l.Risen(ut);
                Bar("Track rising, " + Phys.Km(l.Height * r) + " of " + Phys.Km(l.Height), r * 100, 100, "%");
                Note("Up in " + Phys.Duration(Cfg.LoopSpinSeconds * (1 - r)) + ". Time warp is fine.");
                if (MegaScenario.Shortcuts && GUILayout.Button("Shortcut: finish rising now")) Do("Rising", () => { l.spinStart = Planetarium.GetUniversalTime() - Cfg.LoopSpinSeconds - 1; });
                return;
            }
            Row("Track", Phys.Km(l.Height) + " up, " + Cfg.LoopTrackKm.ToString("F0") + " km level", Leaf);
            Line("Riding the loop comes in the next build: board at the west station, climb the ramp, and the rotor takes you.");
        }

    }
}
