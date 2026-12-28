using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>The space tower panels of the main window: choosing a site, building it, and the lift.</summary>
    public partial class Ui
    {
        TowerSite lookingTower, removingTower; bool towerSurvey, towerSearchStarted;

        // ---- status and choosing a site ----
        void TowerStatus()
        {
            foreach (TowerSite t in M.towers)
            {
                if (t.Body == null) continue;
                Row(t.name, t.Open ? "open, " + Phys.Km(t.Height) + " tall" + (t.CrookDone ? ", with the crook" : "") : "building, " + Phys.Km(t.Built) + " of " + Phys.Km(t.Height), t.Open ? Leaf : Text);
            }
            TowerSite open = M.towers.Find(x => x.Open);
            if (open != null && InEditor)
            {
                bool real = TowerLaunchSite.Registered;
                bool from = M.launchToTower;
                Row("Launch from", from ? TowerLaunchSite.DisplayName(open) : "the Space Center", from ? Leaf : Text);
                if (from) Note("Press Launch as usual. The ship ends up on the lift deck at the foot of the tower, ready to ride up: launched there directly where the game takes the tower as a launch site, otherwise rolled out on the pad and carried over.");
                if (GUILayout.Button(from ? "Launch from the Space Center instead" : "Launch from the tower"))
                    Do("Launch site", () =>
                    {
                        // Both ways at once: the tower's own launch site where the game has taken it, and the move from
                        // the pad wherever the game puts the ship instead. Whichever happens, the ship ends up on the lift.
                        M.launchToTower = !from; TowerLaunchSite.Select(!from && real);
                    });
            }
            if (M.towers.Count == 0 && !MegaScenario.Career && GUILayout.Button(towerSurvey ? "Hide the space tower survey" : "Plan a space tower")) towerSurvey = !towerSurvey;
            if (TowerSurveyOpen) TowerSurveyPanel();
        }

        bool TowerSurveyOpen
        {
            get
            {
                if (MegaScenario.Career) return M.towers.Count == 0 && M.stage == Stage.TowerSite && M.Working(Stage.TowerSite);
                return towerSurvey && M.towers.Count == 0;
            }
        }

        static CelestialBody Home { get { foreach (CelestialBody c in FlightGlobals.Bodies) if (c.isHomeWorld) return c; return null; } }

        void TowerSurveyPanel()
        {
            CelestialBody b = Home;
            if (b == null) return;
            Head("Space tower sites", Sky);
            Note("A lattice tower with a lift up the middle and a launch pad on top, " + Phys.Km(Cfg.TowerTop) + " above sea level. The higher the ground, the less tower to build: " + Cfg.TowerTonnesPerKm + " t of station parts for every kilometre, plus " + (Cfg.TowerFootTonnes + Cfg.TowerPowerTonnes) + " t for the foot and power plant.");
            List<TowerSite> list = M.towerCandidates;
            if (list.Count == 0 && !M.TowerSearching && !towerSearchStarted) { towerSearchStarted = true; M.FindTowerSites(); }
            if (M.TowerSearching) { Line("Looking for flat high ground near the Space Center... " + (M.TowerSearchProgress * 100).ToString("F0") + "%"); return; }
            Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            foreach (TowerSite c in list)
            {
                double fromKsc = Towers.FromKsc(c);
                string d = v != null && v.mainBody == b ? ", " + Phys.Km(Phys.GroundDistance(b, v.latitude, v.longitude, c.lat, c.lon)) + " away" : ", " + Phys.Km(fromKsc) + " from the Space Center";
                if (lookingTower != c) { if (GUILayout.Button(c.name + d)) lookingTower = c; continue; }
                BeginCard();
                if (GUILayout.Button(c.name + d)) lookingTower = null;
                Row("Ground", c.Floor.ToString("N0") + " m up");
                Row("Tower to build", Phys.Km(c.Height));
                Row("Station parts", (Cfg.TowerFootTonnes + Cfg.TowerPowerTonnes + c.BodyTonnes).ToString("N0") + " t");
                Row("From the Space Center", Phys.Km(fromKsc) + " " + Towers.Compass(Phys.Bearing(b, Elevators.KscLat, Elevators.KscLon, c.lat, c.lon)).ToLowerInvariant());
                GUILayout.Space(3);
                if (GoButton("Build the tower here")) Do("Choosing", () => ChooseTower(c));
                EndCard();
            }
            if (GUILayout.Button(list.Count == 0 ? "Look for tower sites" : "Look again")) Do("Search", () => M.FindTowerSites());
            if (v != null && v.mainBody == b && v.LandedOrSplashed)
            {
                double fromKsc = Phys.GroundDistance(b, v.latitude, v.longitude, Elevators.KscLat, Elevators.KscLon);
                if (fromKsc < 5000) Note("A tower can't go where this ship is: too close to the Space Center.");
                else if (GUILayout.Button("Put the tower where this ship is"))
                    Do("Choosing", () => ChooseTower(new TowerSite { name = Towers.Compass(Phys.Bearing(b, Elevators.KscLat, Elevators.KscLon, v.latitude, v.longitude)) + " tower", body = b.bodyName, lat = v.latitude, lon = v.longitude }));
            }
        }

        void ChooseTower(TowerSite c)
        {
            if (Towers.On(c.Body) != null) { Say("There is already a tower on " + c.body + "."); return; }
            M.towers.Add(c); M.towerCandidates.Clear(); MegaScenario.Count("towerSitesChosen");
            towerSurvey = false; lookingTower = null;
            Say(c.name + " it is! Bring station parts in canisters and land inside the circle.");
        }

        // ---- in flight ----
        /// <summary>The tower panels in flight. True if the lift owns the window.</summary>
        bool TowerFlight(Vessel v, CelestialBody b)
        {
            RailRide sled = v.GetComponent<RailRide>();
            CrookTrack crook = sled == null ? null : sled.track as CrookTrack;
            if (crook != null) { CrookPanel(v, crook, sled); return true; }
            TowerLift lift = v.GetComponent<TowerLift>();
            if (lift != null) { LiftPanel(v, lift); return true; }
            TowerSite t = Towers.On(b);
            if (t == null) return false;
            double far = Phys.GroundDistance(b, v.latitude, v.longitude, t.lat, t.lon);
            if (!t.Open || v.LandedOrSplashed && far < 50000) TowerPanel(v, b, t, far);
            return false;
        }

        void TowerPanel(Vessel v, CelestialBody b, TowerSite t, double far)
        {
            Head(t.name, Sky);
            bool here = far < Range && v.LandedOrSplashed;
            if (far < Range) Row("Distance", "In range", Leaf);
            else { Row("Distance", (far < 10000 ? (far / 1000).ToString("F1") + " km" : Phys.Km(far)) + ", bearing " + Phys.Bearing(b, v.latitude, v.longitude, t.lat, t.lon).ToString("000") + "°"); if (v.LandedOrSplashed) Note("Land inside the circle to use it."); }
            if (MegaScenario.Shortcuts)
            {
                GUILayout.BeginHorizontal();
                if (far > Range && GUILayout.Button("Shortcut: go there")) Do("Move", () => { double la, lo; TowerDrawer.Parking(t, out la, out lo); Phys.LowerTo(v, la, lo, false); });
                if (GUILayout.Button(removingTower == t ? "Really remove it?" : "Shortcut: remove tower"))
                {
                    if (removingTower != t) removingTower = t;
                    else Do("Removing", () => { M.towers.Remove(t); removingTower = null; });
                }
                GUILayout.EndHorizontal();
            }
            if (!t.Open)
            {
                Bar("Foot and lift house", t.foot, Cfg.TowerFootTonnes, "t");
                Bar("Power plant", t.power, Cfg.TowerPowerTonnes, "t");
                Bar("Tower, " + Phys.Km(t.Built) + " of " + Phys.Km(t.Height), t.segments, t.BodyTonnes, "t");
                Note("Next: bring station parts in canisters and land inside the circle. " + t.StillNeeds());
                if (MegaScenario.Shortcuts && GUILayout.Button("Shortcut: deliver all the tower parts now"))
                    Do("Building", () => { t.Deliver(t.TowerTonnesLeft); Say("The tower stands " + Phys.Km(t.Height) + " tall. The lift is running."); });
                if (!here) return;
                double tons = Phys.PartsAboard(v);
                if (tons < 0.01) Line("No station parts aboard. Bring them in canisters (Utility tab).");
                else if (GUILayout.Button("Unload station parts (" + tons.ToString("F1") + " t aboard)")) Do("Unloading", () => MegaCanister.Unload(v.parts, t));
                return;
            }
            CrookBuilding(v, t, here);
            if (!here) return;
            Line("The lift carries your ship up the middle of the tower to the pad, " + Phys.Km(Cfg.TowerTop) + " up, standing as it landed.");
            if (TowerLift.Current != null) Line("The lift is busy.");
            else if (GUILayout.Button("Load onto the lift")) Do("Loading", () => { TowerLift.Load(v, t); Say("On the lift"); });
            if (!t.CrookDone) return;
            Line("The crook throws your ship from the foot of the tower: up the east face and out over the top, leaving at 60° and climbing.");
            if (RailRide.Current != null) Line("The crook's sled is busy.");
            else if (GUILayout.Button("Load onto the crook")) Do("Loading", () => { RailRide.Load(v, t.Crook); Say("On the crook's sled"); });
        }

        // ---- the crook ----
        /// <summary>Building the crook at a finished tower: progress, unloading, and the sandbox shortcut.</summary>
        void CrookBuilding(Vessel v, TowerSite t, bool here)
        {
            if (!t.Open || t.CrookDone) return;
            if (!t.CrookWanted)
            {
                if (MegaScenario.Career && M.OnOffer(Stage.TowerCrook)) Note("Upgrade on offer: the crook, a launch rail from the pad. See Mission Control.");
                return;
            }
            Bar("The crook", t.crook, Cfg.CrookTonnes, "t");
            Note("A launch rail straight up the tower's east face that swings out at the top, throwing ships east and up at 60°. A long, gentle push the whole way up. Bring station parts to the tower and unload.");
            if (MegaScenario.Shortcuts && GUILayout.Button("Shortcut: build the crook now"))
                Do("Building", () => { t.Deliver(Cfg.CrookTonnes); Say("The crook is finished. Load a ship onto it at the foot of the tower."); });
            if (!here) return;
            double tons = Phys.PartsAboard(v);
            if (tons < 0.01) Line("No station parts aboard. Bring them in canisters (Utility tab).");
            else if (GUILayout.Button("Unload station parts for the crook (" + tons.ToString("F1") + " t aboard)")) Do("Unloading", () => MegaCanister.Unload(v.parts, t));
        }

        double crookSpeed = 600; Forecast crookCast; double crookCastAt = -1; float crookCastNext;

        void CrookPanel(Vessel v, CrookTrack c, RailRide ride)
        {
            TowerSite t = c.site; CelestialBody b = t.Body;
            Head(c.Name, Sky);
            if (ride.armed && !ride.fired) { Big("Sled locking..."); return; }
            if (ride.fired)
            {
                Big(ride.now.ToString("N0") + " m/s");
                Bar("Along the crook", ride.along / c.Path.Length * 100, 100, "%");
                return;
            }
            crookSpeed = Slide("Throw speed: " + crookSpeed.ToString("N0") + " m/s", crookSpeed, 50, Cfg.CrookMaxSpeed, 10);
            GUILayout.BeginHorizontal();
            foreach (int d in new[] { -50, -10, 10, 50 }) if (GUILayout.Button((d > 0 ? "+" : "") + d)) crookSpeed = Math.Max(50, Math.Min(Cfg.CrookMaxSpeed, crookSpeed + d));
            GUILayout.EndHorizontal();
            if (crookCast == null || (Math.Abs(crookCastAt - crookSpeed) > 0.5 && Time.realtimeSinceStartup > crookCastNext))
            {
                crookCast = Forecast.Make(c, crookSpeed); crookCastAt = crookSpeed; crookCastNext = Time.realtimeSinceStartup + 0.15f;
            }
            Divider();
            Row("Ride", crookCast.seconds.ToString("F0") + " s, up to " + crookCast.peakG.ToString("F1") + " g", crookCast.peakG > 15 ? Rust : Text);
            Row("Leaves the rail", Phys.Km(t.Floor + t.Height) + " up, " + Phys.Km(c.Reach) + " east of the tower, climbing at " + CrookTrack.Exit.ToString("F0") + "°");
            Row("Apoapsis", double.IsInfinity(crookCast.ap) ? "escapes" : Phys.Km(crookCast.ap - b.Radius) + " without the air");
            Note("The air slows it, so the real apoapsis is lower, and fast throws heat the ship on the way up through the thick air. Then the engines take over: turn east and burn.");
            if (GUILayout.Button("Get off: set the ship down at the foot")) Do("Unloading", () => { ride.Stop(); double la, lo; c.Parking(out la, out lo); Phys.LowerTo(v, la, lo, false); });
            GUILayout.Space(4);
            if (FireButton("THROW"))
                Do("Launch", () => { ride.Fire(crookSpeed); Say("Hold on to something"); });
        }

        void LiftPanel(Vessel v, TowerLift lift)
        {
            TowerSite t = lift.site;
            Head(t.name + " lift", Sky);
            Row("Height", Phys.Km(Math.Max(0, lift.r - t.Body.Radius)));
            switch (lift.phase)
            {
                case TowerLift.Phase.Parked:
                    Line("On the lift deck at the foot.");
                    if (GUILayout.Button("Go up")) Do("Lift", () => lift.Go());
                    if (GUILayout.Button("Get off: set the ship down beside the tower")) Do("Unloading", () => lift.Unload());
                    break;
                case TowerLift.Phase.Moving:
                    Row("Speed", Math.Abs(lift.speed).ToString("N0") + " m/s " + (lift.down ? "down" : "up"));
                    Row("Arriving in", Math.Ceiling(lift.TimeLeft()).ToString("N0") + " s");
                    Note("Time warp is fine.");
                    break;
                case TowerLift.Phase.Clamped:
                    Line("On the pad. The clamps hold the ship until its engines can lift it: stage when ready.");
                    if (GUILayout.Button("Release the clamps now")) Do("Release", () => lift.Release("Clamps released."));
                    if (GUILayout.Button("Ride back down")) Do("Lift", () => lift.RideDown());
                    break;
                case TowerLift.Phase.Arrived:
                    Line("Back at the foot.");
                    if (GUILayout.Button("Get off: set the ship down beside the tower")) Do("Unloading", () => lift.Unload());
                    break;
            }
        }
    }
}
