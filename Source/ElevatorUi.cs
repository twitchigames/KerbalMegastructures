using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>The elevator panels of the main window: choosing a base, building it, placing the counterweight and riding.</summary>
    public partial class Ui
    {
        ElevatorBase lookingBase, removingBase; bool baseSurvey; double stopAt = -1;

        /// <summary>The elevator panels shown in flight. True if a ride owns the window.</summary>
        bool ElevatorFlight(Vessel v, CelestialBody b)
        {
            ElevatorRide ride = v.GetComponent<ElevatorRide>();
            if (ride != null) { RidePanel(v, ride); return true; }
            if (!v.LandedOrSplashed && Phys.HasPart(v, Phys.CounterPart)) CounterweightPanel(v, b);
            List<ElevatorBase> here = M.bases.FindAll(x => x.Body == b);
            Func<ElevatorBase, double> away = x => Phys.GroundDistance(b, v.latitude, v.longitude, x.lat, x.lon);
            here.Sort((x, y) => away(x).CompareTo(away(y)));
            foreach (ElevatorBase e in here) if (e.Open && Phys.AtElevatorTop(v, e)) TopPanel(v, e);
            // The nearest base, at any height while it is still being built; once it is open, only near the ground where it can be used.
            if (here.Count > 0 && (!here[0].Open || v.LandedOrSplashed || v.altitude < 70000)) BasePanel(v, b, here[0], away(here[0]));
            return false;
        }

        // ---- choosing a base ----
        bool BaseSurveyOpen(CelestialBody b)
        {
            if (MegaScenario.Career && (M.stage < Stage.ElevStudy || M.stage == Stage.ElevStudy && !M.Working(Stage.ElevStudy))) return false;
            return baseSurvey || !M.bases.Exists(x => x.Body == b) && (MegaScenario.Career ? M.stage <= Stage.ElevStudy : true) && b == HomeOrHere(b);
        }

        static CelestialBody HomeOrHere(CelestialBody b)
        {
            if (b != null && Elevators.Problem(b) == null) return b;
            foreach (CelestialBody c in FlightGlobals.Bodies) if (c.isHomeWorld) return c;
            return b;
        }

        void ElevatorStatus()
        {
            foreach (ElevatorBase e in M.bases)
            {
                if (e.Body == null) continue;
                string state = e.Open ? "open" : e.Deploying ? "lowering cable " + (e.Lowered(Planetarium.GetUniversalTime()) * 100).ToString("F0") + "%" : !e.PartsDone ? "under construction" : !e.deployed ? "waiting for the cable" : "waiting for a crew";
                Row(e.name + " elevator", state, e.Open ? Leaf : Text);
            }
            Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            CelestialBody b = HomeOrHere(v == null ? null : v.mainBody);
            if (b == null) return;
            if (M.bases.Count > 0 && (!MegaScenario.Career || M.stage > Stage.ElevStudy))
                if (GUILayout.Button(baseSurvey ? "Hide the elevator base survey" : "Look for another elevator base")) baseSurvey = !baseSurvey;
            if (BaseSurveyOpen(b)) BaseSurveyPanel(v, b);
        }

        void BaseSurveyPanel(Vessel v, CelestialBody b)
        {
            Head("Elevator base survey: " + b.bodyName, Sky);
            string problem = Elevators.Problem(b);
            if (problem != null) { Line(problem); return; }
            Row("Stationary orbit", Phys.Km(Phys.Sync(b) - b.Radius));
            Row("Cable reaches", Phys.Km(Elevators.Tail(b) - b.Radius));
            List<ElevatorBase> list = M.baseCandidates.FindAll(c => c.Body == b);
            double cov = Mapping.Coverage(b, -Phys.ElevatorMaxLat, Phys.ElevatorMaxLat), lo, hi;
            Mapping.Band(b, out lo, out hi);
            MapPanel(b, -Phys.ElevatorMaxLat, Phys.ElevatorMaxLat, null);
            if (M.Desk != null && M.Desk.SearchingBases) Line("Studying maps... " + (M.Desk.Progress * 100).ToString("F0") + "%");
            else
            {
                Note("Bases need flat, dry ground within " + Phys.ElevatorMaxLat + "° of the equator. " + (b.isHomeWorld ? "The western annex, just past the mountains west of the Space Center, is known already. For more sites, map" : "Map") + " the equator from orbit with the survey scanner: an equatorial orbit between " + Phys.Km(lo) + " and " + Phys.Km(hi) + " up covers it in one go.");
                if ((cov > 0 || b.isHomeWorld) && GUILayout.Button(list.Count == 0 ? "Find base sites on " + b.bodyName : "Search again, with " + (cov * 100).ToString("F0") + "% of the equator mapped")) Do("Search", () => M.Desk.BeginBases(b));
            }
            if (MegaScenario.Shortcuts && cov < 1 && GUILayout.Button("Shortcut: map the equator now")) Do("Mapping", () => { WorldMap w = Mapping.For(b, true); for (double ln = -179; ln < 180; ln += 2) w.Mark(0, ln, 3); });
            foreach (ElevatorBase c in list)
            {
                string d = v != null && v.mainBody == b ? ", " + Phys.Km(Phys.GroundDistance(b, v.latitude, v.longitude, c.lat, c.lon)) + " away" : "";
                if (lookingBase != c) { if (GUILayout.Button(c.name + d)) lookingBase = c; continue; }
                BeginCard();
                if (GUILayout.Button(c.name + d)) lookingBase = null;
                Line(c.lat.ToString("F2") + "°, " + c.lon.ToString("F2") + "°. Ground " + Phys.Terrain(b, c.lat, c.lon).ToString("N0") + " m up, " + Survey.Spread(b, c.lat, c.lon, 150).ToString("F0") + " m from highest to lowest across 300 m.");
                if (c.name == Elevators.Annex) Note(Phys.Km(Phys.GroundDistance(b, c.lat, c.lon, Elevators.KscLat, Elevators.KscLon)) + " west of the Space Center, just past the mountains on the same land. Known without mapping; the parts will need flying or a long drive over the top.");
                GUILayout.Space(3);
                if (GoButton("Build the elevator base here")) Do("Choosing", () => ChooseBase(c));
                EndCard();
            }
            string here = v != null && v.mainBody == b && v.LandedOrSplashed ? Elevators.SpotProblem(b, v.latitude, v.longitude) : "";
            if (here != null && here != "") Note("A base can't go where this ship is. " + here);
            if (here == null && GUILayout.Button("Put the base where this ship is"))
                Do("Choosing", () =>
                {
                    int n = 1; string name;
                    do name = b.bodyName + " base " + n++; while (M.bases.Exists(x => x.name == name) || M.baseCandidates.Exists(x => x.name == name));
                    ChooseBase(new ElevatorBase { name = name, body = b.bodyName, lat = v.latitude, lon = v.longitude });
                });
        }

        void ChooseBase(ElevatorBase c)
        {
            string problem = c.name == Elevators.Annex ? null : Elevators.SpotProblem(c.Body, c.lat, c.lon);
            if (problem != null) { Say(problem); return; }
            ElevatorBase near = Elevators.Neighbour(c);
            if (near != null) { Say("Too close to " + near.name + ". Elevators need 5° of longitude between them."); return; }
            M.bases.Add(c); M.baseCandidates.RemoveAll(x => x.body == c.body); MegaScenario.Count("elevSitesChosen");
            baseSurvey = false; lookingBase = null; ElevatorMarkers.Target = c;
            Say(c.name + " it is! The base site is marked. Bring station parts in canisters.");
        }

        // ---- building the base ----
        void BasePanel(Vessel v, CelestialBody b, ElevatorBase e, double far)
        {
            Head(e.name + " elevator base", Sky);
            bool here = far < Range && v.LandedOrSplashed;
            if (far < Range) Row("Distance", "In range", Leaf);
            else { Row("Distance", (far < 10000 ? (far / 1000).ToString("F1") + " km" : Phys.Km(far))); if (v.LandedOrSplashed) Note("Land inside the circle to use it."); }
            if (MegaScenario.Shortcuts)
            {
                GUILayout.BeginHorizontal();
                if (far > Range && GUILayout.Button("Shortcut: go there")) Do("Move", () => { double la, lo; ElevatorStation.Parking(e, out la, out lo); Phys.LowerTo(v, la, lo, false); });
                if (GUILayout.Button(removingBase == e ? "Really remove it?" : "Shortcut: remove base"))
                {
                    if (removingBase != e) removingBase = e;
                    else Do("Removing", () => { M.bases.Remove(e); removingBase = null; });
                }
                GUILayout.EndHorizontal();
            }
            if (!e.Open)
            {
                Bar("Cable anchor", e.anchor, Cfg.AnchorTonnes, "t");
                Bar("Climber garage", e.garage, Cfg.GarageTonnes, "t");
                Bar("Power plant", e.power, Cfg.ElevPowerTonnes, "t");
                double wound; bool slotted; Counterweights(e, out wound, out slotted);
                bool cableDone = e.deployed || e.Deploying;
                Row("Cable wound on a counterweight", cableDone ? "Done" : wound.ToString("F1") + " of " + Cfg.CableTonnes + " t", cableDone || wound >= Cfg.CableTonnes - 0.001 ? Leaf : Text);
                Row("Counterweight in the slot", cableDone ? "Done" : slotted ? "Yes" : "Not yet", cableDone || slotted ? Leaf : Text);
                Row("Cable", e.deployed ? "Anchored" : e.Deploying ? "Coming down, " + (e.Lowered(Planetarium.GetUniversalTime()) * 100).ToString("F0") + "%" : "Not yet", e.deployed ? Leaf : Text);
                Row("Climber operators", e.crewed ? "Moved in" : Cfg.Crew + " needed", e.crewed ? Leaf : Text);
                Note("Next: " + NextStep(e, wound, slotted));
                Divider();
                // Builds the base only. The cable still has to come down from a counterweight in the slot, and the crew still have to move in.
                if (MegaScenario.Shortcuts && !e.PartsDone && GUILayout.Button("Shortcut: deliver all the base parts now"))
                    Do("Building", () => { e.Deliver(1000); Say("Base built. Next: a counterweight with its cable wound on, in the slot overhead."); });
                if (MegaScenario.Shortcuts && e.PartsDone && !e.deployed && !e.Deploying && GUILayout.Button("Shortcut: lower the cable now, no counterweight needed"))
                    Do("Lowering", () => { Hang(e); e.deployStart = Planetarium.GetUniversalTime(); Say("Cable coming down to " + e.name + ". It takes " + Hours(Cfg.DeploySeconds / 3600) + "; time warp is fine."); });
                if (MegaScenario.Shortcuts && e.Deploying && GUILayout.Button("Shortcut: finish lowering the cable now"))
                    Do("Lowering", () => { e.deployed = true; MegaScenario.Count("elevatorsBuilt"); Say("The cable has reached " + e.name + " and is anchored."); });
                if (MegaScenario.Shortcuts && e.deployed && !e.crewed && GUILayout.Button("Shortcut: move the operators in now"))
                    Do("Commissioning", () => { e.crewed = true; MegaScenario.Count("elevatorsOpened"); Say("The elevator is open!"); });
                if (!here) return;
                double t = Phys.PartsAboard(v);
                if (!e.PartsDone)
                {
                    if (t < 0.01) Line("No station parts aboard. Bring them in canisters (Utility tab).");
                    else if (GUILayout.Button("Unload station parts (" + t.ToString("F1") + " t aboard)")) Do("Unloading", () => MegaCanister.Unload(v.parts, e));
                    return;
                }
                if (!e.deployed) Line(e.StillNeeds());
                else if (!e.crewed) Commission(v, e);
                return;
            }
            if (!here) return;
            Line("The garage crane lifts your ship onto the climber deck, standing up as it landed.");
            if (ElevatorRide.Current != null) { Line("The climber is busy."); return; }
            if (GUILayout.Button("Load into the climber")) Do("Loading", () => { ElevatorRide.Load(v, e); stopAt = -1; Say("On the climber"); });
        }

        /// <summary>The most cable on any counterweight on this world, and whether one is sitting in the slot over this base.</summary>
        static void Counterweights(ElevatorBase e, out double wound, out bool slotted)
        {
            wound = 0; slotted = false;
            foreach (Vessel o in FlightGlobals.Vessels)
            {
                if (o.mainBody != e.Body || !Phys.HasPart(o, Phys.CounterPart)) continue;
                wound = Math.Max(wound, ElevatorBase.Wound(o));
                if (!o.LandedOrSplashed && Elevators.Slot(o, e).Ok) slotted = true;
            }
        }

        /// <summary>What to do next for this base, in a line.</summary>
        static string NextStep(ElevatorBase e, double wound, bool slotted)
        {
            if (!e.PartsDone) return "bring station parts in canisters and land inside the circle. " + e.StillNeeds();
            if (e.Deploying) return "wait for the cable to come down. Time warp is fine.";
            if (!e.deployed)
            {
                if (wound < Cfg.CableTonnes - 0.001) return "fill cable casks at a Mun launch station, fire them into orbit, catch them with a counterweight and wind " + Cfg.CableTonnes + " t on.";
                if (!slotted) return "fly the counterweight into the slot " + Phys.Km(Phys.Sync(e.Body) - e.Body.Radius) + " up, over the base. It is marked on the map.";
                return "switch to the counterweight and press LOWER THE CABLE.";
            }
            return "fly " + Cfg.Crew + " climber operators to the base and commission it.";
        }

        void Commission(Vessel v, ElevatorBase e)
        {
            if (!MegaScenario.Career)
            {
                if (v.GetCrewCount() < Cfg.Crew) Line("Land a ship with at least " + Cfg.Crew + " Kerbals aboard to commission the elevator.");
                else if (GUILayout.Button("Commission the elevator")) Do("Commissioning", () => { e.crewed = true; MegaScenario.Count("elevatorsOpened"); Say("The elevator is open!"); });
                return;
            }
            Workers.Tidy();
            int aboard = Workers.Aboard(v).Count;
            if (aboard < Cfg.Crew)
            {
                Line("Needs " + Cfg.Crew + " climber operators, who move in for good. " + aboard + " aboard.");
                Line(M.workers.Count >= Cfg.Crew ? "Yours are waiting at the Space Center: put them in a ship as passengers." : "Hire them from the Megastructures window at the Space Center.");
            }
            else if (GUILayout.Button("Commission: " + Cfg.Crew + " operators move in"))
                Do("Commissioning", () =>
                {
                    List<string> moved = Workers.MoveIn(v, Cfg.Crew);
                    e.crewed = true; e.staff.AddRange(moved); MegaScenario.Count("elevatorsOpened");
                    Say(string.Join(" and ", moved.ToArray()) + " have moved in. The elevator is open!");
                });
        }

        /// <summary>Sets the cable's size for this world.</summary>
        static void Hang(ElevatorBase e) { e.radius = Phys.Sync(e.Body); e.tail = Elevators.Tail(e.Body); }

        // ---- the counterweight ----
        void CounterweightPanel(Vessel v, CelestialBody b)
        {
            Head("Counterweight", Amber);
            string problem = Elevators.Problem(b);
            if (problem != null) { Line(problem); return; }
            ElevatorBase e = ElevatorMarkers.SlotFor(b);
            if (e == null) { Line(M.bases.Exists(x => x.Body == b && x.deployed) ? "Every base on " + b.bodyName + " already has its cable." : "No elevator base on " + b.bodyName + " yet. Choose one first."); return; }
            List<ElevatorBase> waiting = M.bases.FindAll(x => x.Body == b && !x.deployed && !x.Deploying);
            GUILayout.BeginHorizontal();
            Line("Slot over " + e.name);
            if (waiting.Count > 1 && GUILayout.Button("Next base")) ElevatorMarkers.Target = waiting[(waiting.IndexOf(e) + 1) % waiting.Count];
            GUILayout.EndHorizontal();
            // The cable: spun at the Mun, fired into orbit in casks, caught, and wound onto the counterweight's drum.
            double wound = ElevatorBase.Wound(v), cask = Phys.CableAboard(v);
            Bar("Munar cable wound on", wound, Cfg.CableTonnes, "t");
            if (wound < Cfg.CableTonnes - 0.001)
            {
                if (cask >= 0.01 && GUILayout.Button("Wind cable onto the counterweight (" + Math.Min(cask, Cfg.CableTonnes - wound).ToString("F1") + " t from the casks)"))
                    Do("Winding", () => { double w = ElevatorBase.Wind(v); Say(w.ToString("F1") + " t of cable wound on. " + (ElevatorBase.Wound(v) >= Cfg.CableTonnes - 0.001 ? "The drum is full." : (Cfg.CableTonnes - ElevatorBase.Wound(v)).ToString("F1") + " t to go.")); });
                if (cask < 0.01) Note("Fill cable casks at a Mun launch station and fire them into " + b.bodyName + " orbit. Catch them with this counterweight, or dock a ship carrying them to it.");
                if (MegaScenario.Shortcuts && GUILayout.Button("Shortcut: wind the cable on now")) Do("Winding", () => { M.wound[v.id.ToString()] = Cfg.CableTonnes; MegaScenario.Count("cableDelivered", Cfg.CableTonnes); });
            }
            SlotCheck c = Elevators.Slot(v, e);
            Row("Altitude", Phys.Km(c.alt) + " (need " + Phys.Km(c.altNeed) + " ± " + Phys.Km(c.altTol) + ")", c.altOk ? Leaf : Rust);
            Row("Eccentricity", c.ecc.ToString("F3") + " (under " + Elevators.EccTol + ")", c.eccOk ? Leaf : Rust);
            Row("Inclination", c.inc.ToString("F2") + "° (under " + Elevators.IncTol + "°)", c.incOk ? Leaf : Rust);
            Row("Longitude", (Math.Abs(c.dLon) < 0.01 ? "overhead" : Math.Abs(c.dLon).ToString("F2") + "° " + (c.dLon > 0 ? "east" : "west")) + " (within " + Cfg.SlotLon + "°)", c.lonOk ? Leaf : Rust);
            Row("Drift", Math.Abs(c.drift).ToString("F2") + "°/h " + (c.drift >= 0 ? "east" : "west") + (c.eta > 0 && !c.lonOk ? ", there in " + Hours(c.eta) : ""));
            if (!c.altOk) Note(c.alt < c.altNeed ? "Raise the orbit." : "Lower the orbit.");
            else if (!c.lonOk)
            {
                bool wantEast = c.dLon < 0;
                if (c.eta < 0 || c.eta > 48) Note("To drift " + (wantEast ? "east" : "west") + ", sit a little " + (wantEast ? "below" : "above") + " stationary altitude. Lower drifts east, higher drifts west.");
                else Note("Coast until the slot comes round, then circularise at stationary altitude to stop the drift.");
            }
            if (MegaScenario.Shortcuts && GUILayout.Button("Shortcut: put me in the slot"))
                Do("Move", () => { Vector3d p = b.GetWorldSurfacePosition(e.lat, e.lon, Phys.Sync(b) - b.Radius); Phys.Teleport(v, p, b.getRFrmVel(p)); });
            if (!e.Ready) { Line("The base needs all its parts before the cable can come down. " + e.StillNeeds()); return; }
            if (wound < Cfg.CableTonnes - 0.001) { Line("Wind " + Cfg.CableTonnes + " t of cable on before lowering it."); return; }
            if (!c.Ok) return;
            GUILayout.Space(4);
            if (FireButton("LOWER THE CABLE"))
                Do("Lowering", () =>
                {
                    // The cable pulls the counterweight the last little way, so it ends up exactly overhead.
                    Hang(e); M.wound.Remove(v.id.ToString());       // the cable is on its way down
                    Vector3d p = b.GetWorldSurfacePosition(e.lat, e.lon, e.radius - b.Radius);
                    Phys.Teleport(v, p, b.getRFrmVel(p));
                    e.deployStart = Planetarium.GetUniversalTime();
                    Say("Cable going down to " + e.name + ". It takes " + Hours(Cfg.DeploySeconds / 3600) + "; time warp is fine.");
                });
        }

        static string Hours(double h)
        {
            if (h < 1) return (h * 60).ToString("F0") + " min";
            return h < 48 ? h.ToString("F1") + " h" : (h / 24).ToString("F0") + " days";
        }

        // ---- riding ----
        void TopPanel(Vessel v, ElevatorBase e)
        {
            Head("Space elevator: top floor", Sky);
            Line("The climber docks under the counterweight and takes your ship down to " + e.name + ".");
            if (ElevatorRide.Current != null) { Line("The climber is busy."); return; }
            if (GUILayout.Button("Board the climber")) Do("Boarding", () => { ElevatorRide.Board(v, e); Say("On the climber. Press GO DOWN when ready."); });
        }

        void RidePanel(Vessel v, ElevatorRide ride)
        {
            ElevatorBase e = ride.site; CelestialBody b = e.Body;
            Head(e.name + " elevator", Sky);
            double lo = MegaMath.MinReleaseRadius(Phys.Mu(b), Phys.Omega(b), Phys.LowestSafe(b), e.radius);
            if (stopAt < 0) stopAt = e.radius;
            switch (ride.phase)
            {
                case ElevatorRide.Phase.Doors: Big("Roof opening..."); return;
                case ElevatorRide.Phase.Arrived:
                    Big("Ground floor");
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Unload")) Do("Unloading", () => ride.Unload());
                    if (GUILayout.Button("Ride back up")) Do("Turning", () => { ride.down = false; ride.stop = e.radius; ride.phase = ElevatorRide.Phase.Parked; stopAt = e.radius; });
                    GUILayout.EndHorizontal();
                    return;
                case ElevatorRide.Phase.Parked:
                    if (ride.down)
                    {
                        Row("Ride", Phys.Km(ride.r - e.DeckRadius) + " down, about " + Hours(MegaMath.ClimbTime(ride.r - e.DeckRadius, Cfg.ClimbSpeed, Cfg.ClimbAccel) / 3600) + " of game time");
                        Note("Time warp up to " + Cfg.MaxWarp + "× is fine. It slows down by itself before arriving.");
                        GUILayout.BeginHorizontal();
                        if (GUILayout.Button("Step off here")) Do("Stepping off", () => ride.LetGo());
                        GUILayout.EndHorizontal();
                        GUILayout.Space(4);
                        if (FireButton("GO DOWN")) Do("Departing", () => { ride.Go(); Say("Going down."); });
                        return;
                    }
                    StopSlider(ride, e, b, lo);
                    Row("Ride", Phys.Km(stopAt - e.DeckRadius) + " up, about " + Hours(MegaMath.ClimbTime(stopAt - ride.r, Cfg.ClimbSpeed, Cfg.ClimbAccel) / 3600) + " of game time");
                    Note("Time warp up to " + Cfg.MaxWarp + "× is fine. It slows down by itself before arriving.");
                    if (GUILayout.Button("Unload")) Do("Unloading", () => ride.Unload());
                    GUILayout.Space(4);
                    if (FireButton("GO UP")) Do("Departing", () => { ride.StopAt(stopAt); ride.Go(); Say("Doors closing. Going up."); });
                    return;
            }
            // moving
            Big(Phys.Km(ride.r - b.Radius));
            Row("Speed", Math.Abs(ride.speed).ToString("N0") + " m/s " + (ride.speed >= 0 ? "up" : "down"));
            double from = ride.down ? e.radius - ElevatorRide.DockBelow : e.DeckRadius;
            Bar(ride.down ? "Down the cable" : "Up to the stop", Math.Abs(ride.r - from) / Math.Max(1, Math.Abs(ride.stop - from)) * 100, 100, "%");
            Row("Arriving in", Hours(ride.TimeLeft() / 3600));
            if (ride.down) return;
            StopSlider(ride, e, b, lo);
            if (Math.Abs(stopAt - ride.stop) > 500 && GUILayout.Button("Change the stop to " + Phys.Km(stopAt - b.Radius))) Do("Changing", () => ride.StopAt(stopAt));
            double pe, ap; ride.IfLetGo(out pe, out ap);
            Divider();
            Row("Let go now", pe < b.Radius ? "falls back" : Phys.Km(pe - b.Radius) + " by " + (double.IsInfinity(ap) || ap > b.sphereOfInfluence ? "escape" : Phys.Km(ap - b.Radius)), pe < Phys.LowestSafe(b) ? Rust : Leaf);
            if (pe < Phys.LowestSafe(b)) Note("Too low to stay up yet: you would fall back" + (b.atmosphere ? " into the air." : "."));
            GUILayout.Space(4);
            if (FireButton("LET GO NOW")) Do("Letting go", () => ride.LetGo());
        }

        void StopSlider(ElevatorRide ride, ElevatorBase e, CelestialBody b, double lo)
        {
            stopAt = Math.Max(lo, Math.Min(e.tail, stopAt));
            stopAt = Slide("Stop and let go at " + Phys.Km(stopAt - b.Radius), stopAt, lo, e.tail, 1000);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("The top: stationary orbit") || Math.Abs(stopAt / e.radius - 1) < 0.004) stopAt = e.radius;
            if (GUILayout.Button("Lowest safe orbit")) stopAt = lo;
            if (GUILayout.Button("End of the cable")) stopAt = e.tail;
            GUILayout.EndHorizontal();
            double pe, ap, w = Phys.Omega(b);
            MegaMath.Apsides(Phys.Mu(b), stopAt, w * stopAt, 0, out pe, out ap);
            Line(Math.Abs(stopAt - e.radius) < 1 ? "Arrive 300 m from the counterweight, in stationary orbit." : "Orbit after letting go: " + Phys.Km(pe - b.Radius) + " by " + (double.IsInfinity(ap) || ap > b.sphereOfInfluence ? "escape" : Phys.Km(ap - b.Radius)) + ".");
        }
    }
}
