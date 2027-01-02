using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>The space tower panels of the main window: choosing a site, building it, and the lift.</summary>
    public partial class Ui
    {
        TowerSite lookingTower, removingTower; CelestialBody towerSearched;

        // ---- choosing a site ----
        static CelestialBody Home { get { foreach (CelestialBody c in FlightGlobals.Bodies) if (c.isHomeWorld) return c; return null; } }

        void TowerSurveyPanel(CelestialBody b)
        {
            if (b == null) return;
            Head("Space tower sites", Sky);
            if (b.isHomeWorld) Note("The sites are the three super alloy deposits the prospectors found: build on one and the alloy never has to travel far.");
            Note("A lattice tower with a lift up the middle and a launch pad on top, " + Phys.Km(Cfg.TowerTop) + " above sea level. The higher the ground, the less tower to build: " + Cfg.TowerTonnesPerKm + " t of station parts for every kilometre, plus " + (Cfg.TowerFootTonnes + Cfg.TowerPowerTonnes) + " t for the foot and power plant.");
            List<TowerSite> list = M.towerCandidates.FindAll(c => c.body == b.bodyName);
            if (list.Count == 0 && !M.TowerSearching && towerSearched != b) { towerSearched = b; M.FindTowerSites(b); }
            if (M.TowerSearching) { Line("Looking for flat high ground" + (b.isHomeWorld ? " near the Space Center" : "") + "... " + (M.TowerSearchProgress * 100).ToString("F0") + "%"); return; }
            NextLine(list.Count == 0 ? "look for sites, or land a ship where you want the tower." : "pick a site. Higher ground needs less tower. The sites are marked on the map.");
            Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            foreach (TowerSite c in list)
            {
                double fromKsc = Towers.FromKsc(c);
                string d = v != null && v.mainBody == b ? ", " + Phys.Km(Phys.GroundDistance(b, v.latitude, v.longitude, c.lat, c.lon)) + " away" : b.isHomeWorld ? ", " + Phys.Km(fromKsc) + " from the Space Center" : "";
                if (lookingTower != c) { if (GUILayout.Button(c.name + d)) lookingTower = c; continue; }
                BeginCard();
                if (GUILayout.Button(c.name + d)) lookingTower = null;
                Row("Ground", c.Floor.ToString("N0") + " m up");
                Row("Tower to build", Phys.Km(c.Height));
                Row("Station parts", (Cfg.TowerFootTonnes + Cfg.TowerPowerTonnes + c.BodyTonnes).ToString("N0") + " t");
                if (b.isHomeWorld) Row("From the Space Center", Phys.Km(fromKsc) + " " + Towers.Compass(Phys.Bearing(b, Elevators.KscLat, Elevators.KscLon, c.lat, c.lon)).ToLowerInvariant());
                GUILayout.Space(3);
                bool pay = TowerPays(b), was = GUI.enabled; GUI.enabled = was && (!pay || Afford(Cfg.TowerPrice));
                if (GoButton("Build the tower here" + (pay ? Price(Cfg.TowerPrice) : ""))) Do("Choosing", () => ChooseTower(c));
                if (v != null && v.mainBody == b) TargetButton(v, b, c.lat, c.lon, c.name, Phys.GroundDistance(b, v.latitude, v.longitude, c.lat, c.lon));
                GUI.enabled = was;
                EndCard();
            }
            if (GUILayout.Button(list.Count == 0 ? "Look for tower sites" : "Look again")) Do("Search", () => M.FindTowerSites(b));
            if (v != null && v.mainBody == b && v.LandedOrSplashed)
            {
                double fromKsc = b.isHomeWorld ? Phys.GroundDistance(b, v.latitude, v.longitude, Elevators.KscLat, Elevators.KscLon) : double.MaxValue;
                if (fromKsc < 5000) Note("A tower can't go where this ship is: too close to the Space Center.");
                else if (GUILayout.Button("Put the tower where this ship is"))
                    Do("Choosing", () => ChooseTower(new TowerSite { name = (b.isHomeWorld ? Towers.Compass(Phys.Bearing(b, Elevators.KscLat, Elevators.KscLon, v.latitude, v.longitude)) + " tower" : b.bodyName + " tower"), body = b.bodyName, lat = v.latitude, lon = v.longitude }));
            }
        }

        /// <summary>In career, a tower after the first on a world is bought; the first comes from a contract.</summary>
        static bool TowerPays(CelestialBody b) { return MegaScenario.Career && Towers.On(b).Count > 0; }

        void ChooseTower(TowerSite c)
        {
            CelestialBody b = c.Body;
            TowerSite near = M.towers.Find(t => t.body == c.body && Phys.GroundDistance(b, t.lat, t.lon, c.lat, c.lon) < 5000);
            if (near != null) { Say("Too close to " + near.name + ". Towers need 5 km between them."); return; }
            if (TowerPays(b) && !Workers.Pay(Cfg.TowerPrice)) { Say("Not enough funds: a space tower costs " + Cfg.TowerPrice.ToString("N0") + "."); return; }
            c.name = Towers.Unique(c.name);
            M.towers.Add(c); M.towerCandidates.RemoveAll(x => x.body == c.body); MegaScenario.Count("towerSitesChosen");
            towerWorld = null; lookingTower = null; towerSearched = null;
            Say(c.name + " it is! Bring station parts in canisters and land inside the circle.");
        }

        /// <summary>
        /// In the VAB and SPH, inside the tower's box: where the next launch goes from. One open tower on Kerbin at a
        /// time is the launch site, and any other open one can be picked instead; an unfinished tower shows the switch
        /// greyed, so you can see what is coming.
        /// </summary>
        void LaunchFrom(TowerSite t)
        {
            TowerSite pad = M.LaunchTower;
            if (t.Open && pad != null && pad != t)
            {
                Note(M.launchToTower ? "Launches go from " + pad.name + "." : "Launches go from the Space Center.");
                if (GUILayout.Button("Launch from this tower")) Do("Launch site", () => { M.launchTower = t.name; M.launchToTower = true; TowerLaunchSite.Select(TowerLaunchSite.Registered); Say("Launching from " + t.name); });
                return;
            }
            if (!t.Open)
            {
                bool was = GUI.enabled; GUI.enabled = false;
                GUILayout.Button("Launch from the tower");
                GUI.enabled = was;
                Note("Once the tower is open, ships can launch straight onto its lift.");
                return;
            }
            bool real = TowerLaunchSite.Registered, from = M.launchToTower;
            Row("Launch from", from ? TowerLaunchSite.DisplayName(t) : "the Space Center", from ? Leaf : Text);
            if (from) Note("Press Launch as usual. The ship ends up on the lift deck at the foot of the tower, ready to ride up: launched there directly where the game takes the tower as a launch site, otherwise rolled out on the pad and carried over.");
            if (GUILayout.Button(from ? "Launch from the Space Center instead" : "Launch from the tower"))
                Do("Launch site", () =>
                {
                    // Both ways at once: the tower's own launch site where the game has taken it, and the move from
                    // the pad wherever the game puts the ship instead. Whichever happens, the ship ends up on the lift.
                    M.launchToTower = !from; TowerLaunchSite.Select(!from && real);
                });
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
            return false;
        }

        /// <summary>Which tab each tower's box shows: the tower itself, its skyhook, or its rail skyhook.</summary>
        static readonly Dictionary<string, int> towerTab = new Dictionary<string, int>();

        /// <summary>The hooks a tower's box has tabs for, in tab order after the tower's own (null).</summary>
        static List<Skyhook> TowerTabs(TowerSite t)
        {
            List<Skyhook> l = new List<Skyhook> { null };
            Skyhook th = Skyhooks.Over(t), rh = Skyhooks.RailOver(t);
            if (th != null) l.Add(th);
            if (rh != null) l.Add(rh);
            return l;
        }

        /// <summary>A tower's box: one line folded, with its state and its hooks' next catches; open, a tab for the tower and one for each of its hooks.</summary>
        void TowerPanel(Vessel v, CelestialBody b, TowerSite t, double far)
        {
            List<Skyhook> hooks = TowerTabs(t);
            Fold(t.name, Sky, TowerSummary(t, hooks, far));
            int tab; towerTab.TryGetValue(t.name, out tab); if (tab >= hooks.Count) tab = 0;
            if (hooks.Count > 1)
            {
                string[] names = new string[hooks.Count];
                for (int i = 0; i < hooks.Count; i++) names[i] = hooks[i] == null ? "Tower" : hooks[i].rail ? "Rail skyhook" : "Skyhook";
                tab = Tabs(tab, names); towerTab[t.name] = tab;
            }
            if (hooks[tab] != null) { HookBody(v, b, hooks[tab]); return; }
            TowerBody(v, b, t, far);
        }

        static string TowerSummary(TowerSite t, List<Skyhook> hooks, double far)
        {
            List<string> l = new List<string>();
            l.Add(!t.Open ? "building, " + (t.Built / Math.Max(1, t.Height) * 100).ToString("F0") + "%" : far < Range ? "in range" : "open");
            foreach (Skyhook h in hooks) if (h != null) l.Add((h.rail ? "rail hook " : "hook ") + HookState(h));
            return string.Join(", ", l.ToArray());
        }

        /// <summary>A hook's state in a few words: its next catch, or how far its building has got.</summary>
        static string HookState(Skyhook h)
        {
            if (h.Spinning) return h.TooLow ? "too low" : Short(h.NextPass(Planetarium.GetUniversalTime()) - Planetarium.GetUniversalTime());
            if (h.SpinningUp) return "spinning up";
            return h.PartsDone ? "needs cable" : "building";
        }

        /// <summary>A wait in one unit: hours, minutes or seconds.</summary>
        static string Short(double s)
        {
            if (s >= 7200) return Math.Floor(s / 3600) + " h";
            if (s >= 60) return Math.Floor(s / 60) + " min";
            return Math.Max(0, Math.Floor(s)) + " s";
        }

        void TowerBody(Vessel v, CelestialBody b, TowerSite t, double far)
        {
            bool here = v != null && far < Range && v.LandedOrSplashed;
            if (InEditor && b.isHomeWorld) LaunchFrom(t);
            if (v == null || far == double.MaxValue) { }
            else if (far < Range) Row("Distance", "In range", Leaf);
            else { Row("Distance", (far < 10000 ? (far / 1000).ToString("F1") + " km" : Phys.Km(far)) + ", bearing " + Phys.Bearing(b, v.latitude, v.longitude, t.lat, t.lon).ToString("000") + "°"); if (v.LandedOrSplashed) Note("Land inside the circle to use it."); }
            if (far != double.MaxValue)
            {
                // The foot for landing and loading, the top for the pad and for meeting a ship there.
                GUILayout.BeginHorizontal();
                TargetButton(v, b, t.lat, t.lon, 0, t.name + " (foot)", "Target the foot", far);
                if (t.Open) TargetButton(v, b, t.lat, t.lon, t.Height, t.name + " (top)", "Target the top", far);
                GUILayout.EndHorizontal();
            }
            if (MegaScenario.Shortcuts)
            {
                GUILayout.BeginHorizontal();
                if (v != null && far > Range && far != double.MaxValue && GUILayout.Button("Shortcut: go there")) Do("Move", () => { double la, lo; TowerDrawer.Parking(t, out la, out lo); Phys.LowerTo(v, la, lo, false); });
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
                NextLine("bring station parts in canisters (Utility tab in the VAB) and land inside the circle. " + t.StillNeeds());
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
            if (TowerLift.Current != null) Line("The lift is busy.");
            else if (HelpButton("Load onto the lift", "The lift carries your ship up the middle of the tower to the pad, " + Phys.Km(Cfg.TowerTop) + " up, standing as it landed.")) Do("Loading", () => { TowerLift.Load(v, t); Say("On the lift"); });
            if (!t.CrookDone) return;
            if (RailRide.Current != null) Line("The launch rail's sled is busy.");
            else if (HelpButton("Load onto the launch rail", "The launch rail throws your ship from the foot of the tower: up the east face and out over the top, leaving at 60° and climbing.")) Do("Loading", () => { RailRide.Load(v, t.Crook); Say("On the launch rail's sled"); });
        }

        // ---- the crook ----
        /// <summary>Building the crook at a finished tower: progress, unloading, and the sandbox shortcut.</summary>
        void CrookBuilding(Vessel v, TowerSite t, bool here)
        {
            if (!t.Open || t.CrookDone) return;
            if (!t.CrookWanted)
            {
                if (MegaScenario.Career && M.OnOffer(Stage.TowerCrook)) Note("Upgrade on offer: a launch rail up the tower. See Mission Control.");
                return;
            }
            Bar("Launch rail", t.crook, Cfg.CrookTonnes, "t");
            Note("A launch rail straight up the tower's east face that swings out at the top, throwing ships east and up at 60°. A long, gentle push the whole way up. Bring station parts to the tower and unload.");
            if (MegaScenario.Shortcuts && GUILayout.Button("Shortcut: build the launch rail now"))
                Do("Building", () => { t.Deliver(Cfg.CrookTonnes); Say("The launch rail is finished. Load a ship onto it at the foot of the tower."); });
            if (!here) return;
            double tons = Phys.PartsAboard(v);
            if (tons < 0.01) Line("No station parts aboard. Bring them in canisters (Utility tab).");
            else if (GUILayout.Button("Unload station parts for the launch rail (" + tons.ToString("F1") + " t aboard)")) Do("Unloading", () => MegaCanister.Unload(v.parts, t));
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
                Bar("Along the rail", ride.along / c.Path.Length * 100, 100, "%");
                return;
            }
            if (RailCatchPanel(ride, t)) return;           // timed for a rail skyhook: the rail fires by itself
            crookSpeed = Slide("Throw speed: " + crookSpeed.ToString("N0") + " m/s", crookSpeed, 50, Cfg.CrookMaxSpeed, 10);
            GUILayout.BeginHorizontal();
            foreach (int d in new[] { -50, -10, 10, 50 }) if (GUILayout.Button((d > 0 ? "+" : "") + d)) crookSpeed = Math.Max(50, Math.Min(Cfg.CrookMaxSpeed, crookSpeed + d));
            GUILayout.EndHorizontal();
            if (crookCast == null || (Math.Abs(crookCastAt - crookSpeed) > 0.5 && Time.realtimeSinceStartup > crookCastNext))
            {
                crookCast = Forecast.Make(c, crookSpeed); crookCastAt = crookSpeed; crookCastNext = Time.realtimeSinceStartup + 0.15f;
            }
            Divider();
            Row("Ride", crookCast.seconds.ToString("F0") + " s");
            Row("Leaves the rail", Phys.Km(t.Floor + t.Height) + " up, " + Phys.Km(c.Reach) + " east of the tower, climbing at " + CrookTrack.Exit.ToString("F0") + "°");
            Row("Apoapsis", double.IsInfinity(crookCast.ap) ? "escapes" : Phys.Km(crookCast.ap - b.Radius) + " without the air");
            Note("The sled carries the ship clamped down the whole way, so the air can't slow it, heat it or turn it over on the rail. Once it lets go, the air slows it, so the real apoapsis is lower. Then the engines take over: turn east and burn.");
            if (ride.Leaving) { Line("Taking the ship off the sled..."); return; }
            if (TowerLift.Current == null && GUILayout.Button("Move across to the lift")) Do("Moving", () => ride.Leave(() => { TowerLift.Load(v, t); Say("On the lift"); }));
            if (GUILayout.Button("Get off: set the ship down at the foot")) Do("Unloading", () => ride.Leave(() => { double la, lo; c.Parking(out la, out lo); Phys.LowerTo(v, la, lo, false); }));
            GUILayout.Space(4);
            if (FireButton("THROW"))
                Do("Launch", () => { ride.Fire(crookSpeed); Say("Hold on to something"); });
        }

        /// <summary>At the foot, a ship on the lift can cross to the crook's sled without being set down first.</summary>
        void ToCrook(Vessel v, TowerLift lift)
        {
            TowerSite t = lift.site;
            if (!t.CrookDone) return;
            if (RailRide.Current != null) { Note("The launch rail's sled is busy."); return; }
            if (GUILayout.Button("Move across to the launch rail")) Do("Moving", () => { lift.Leave(); RailRide.Load(v, t.Crook); Say("On the launch rail's sled"); });
        }

        void LiftPanel(Vessel v, TowerLift lift)
        {
            TowerSite t = lift.site;
            Head(t.name + " lift", Sky);
            Row("Height", Phys.Close(Math.Max(0, lift.r - t.Body.Radius)));
            switch (lift.phase)
            {
                case TowerLift.Phase.Parked:
                    Line("On the lift deck at the foot.");
                    if (GUILayout.Button("Go up")) Do("Lift", () => lift.Go());
                    ToCrook(v, lift);
                    if (GUILayout.Button("Get off: set the ship down beside the tower")) Do("Unloading", () => lift.Unload());
                    break;
                case TowerLift.Phase.Moving:
                    Row("Speed", Math.Abs(lift.speed).ToString("N0") + " m/s " + (lift.down ? "down" : "up"));
                    Row("Arriving in", Math.Ceiling(lift.TimeLeft()).ToString("N0") + " s");
                    Note("Time warp is fine.");
                    break;
                case TowerLift.Phase.Clamped:
                    Line("On the pad. The clamps hold the ship until its engines can lift it: stage when ready.");
                    HookPadInfo(v, t);
                    if (GUILayout.Button("Release the clamps now")) Do("Release", () => lift.Release("Clamps released."));
                    if (GUILayout.Button("Ride back down")) Do("Lift", () => lift.RideDown());
                    break;
                case TowerLift.Phase.Arrived:
                    Line("Back at the foot.");
                    ToCrook(v, lift);
                    if (GUILayout.Button("Get off: set the ship down beside the tower")) Do("Unloading", () => lift.Unload());
                    break;
            }
        }
    }
}
