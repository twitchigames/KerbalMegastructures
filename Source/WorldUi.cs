using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// The window, world by world. Top to bottom: in the VAB, the ship check; then a section for each world, Kerbin
    /// first and the other planets outward from the Sun, each moon inside its planet; then anything whose world is
    /// missing; then the things tied to no world (beacons, workers, test mode). Inside a world: its Next line, a box
    /// for each structure or plan, Start something here, and the Built line. A ride takes the whole window.
    /// </summary>
    public partial class Ui
    {
        // Plans opened from Start something here, one world each.
        CelestialBody towerWorld, stationWorld, baseWorld, ringWorld;
        bool unfoldedForFlight;
        static bool forget;

        /// <summary>A save was loaded: drop every pick that belonged to the one before.</summary>
        public static void Forget() { watching = null; forget = true; Navigate.Clear(); }

        void Contents()
        {
            inSection = false; drewMap = false; foldScope = "";
            if (forget)
            {
                forget = false; towerWorld = stationWorld = baseWorld = ringWorld = null;
                looking = null; lookingTower = null; lookingBase = null; removing = null; removingTower = null; removingBase = null; removingBroken = null;
                unfoldedForFlight = false;
            }
            Vessel active = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (active != null && !unfoldedForFlight)
            {
                // A flight scene opens the world the ship is at, and every world it is a moon of.
                unfoldedForFlight = true;
                for (CelestialBody b = active.mainBody; b != null && !Phys.IsStar(b); b = b.referenceBody) M.foldedWorlds.Remove(b.bodyName);
            }
            Vessel v = active != null && !active.isEVA ? active : null;
            if (v != null && Riding(v)) RideView(v);
            else
            {
                if (InEditor) PlanPanel();
                foreach (CelestialBody b in Planets()) if (Shows(b)) World(b, v);
                Missing();
                Footer();
            }
            Close();
            if (error != "") GUILayout.Label("<color=#ff9060>" + error + "</color>", body);
        }

        /// <summary>The whole window's contents; the tests read it by this name.</summary>
        void Status() { Contents(); }

        /// <summary>
        /// In flight, away from a site on the ship's world: Target the site, which steers the navball to it. Pressed
        /// again, it stops.
        /// </summary>
        void TargetButton(Vessel v, CelestialBody b, double lat, double lon, string name, double far) { TargetButton(v, b, lat, lon, 0, name, "Target the site", far); }

        /// <summary>As above, at a height above the ground (a tower's top), with its own label.</summary>
        void TargetButton(Vessel v, CelestialBody b, double lat, double lon, double alt, string name, string label, double far)
        {
            if (v == null || v.mainBody != b || (far < Range && alt <= 0)) return;
            bool on = Navigate.Current == name;
            if (GUILayout.Button(on ? "Stop targeting " + name : label))
                Do("Target", () =>
                {
                    if (on) { Navigate.Clear(); return; }
                    Say(Navigate.To(b, lat, lon, alt, name) ? "Target: " + name : name + " is marked on the map: open it there to steer to it");
                });
        }

        // ---- which worlds, in what order ----
        static double Sma(CelestialBody b) { return b.orbit == null ? 0 : b.orbit.semiMajorAxis; }

        /// <summary>The planets: Kerbin first, then the rest outward from the Sun.</summary>
        static List<CelestialBody> Planets()
        {
            List<CelestialBody> l = FlightGlobals.Bodies.FindAll(b => !Phys.IsStar(b) && Phys.IsStar(b.referenceBody));
            l.Sort((x, y) => x.isHomeWorld != y.isHomeWorld ? (x.isHomeWorld ? -1 : 1) : Sma(x).CompareTo(Sma(y)));
            return l;
        }

        /// <summary>A world's moons, outward.</summary>
        static List<CelestialBody> Moons(CelestialBody p)
        {
            List<CelestialBody> l = FlightGlobals.Bodies.FindAll(b => b != p && b.referenceBody == p);
            l.Sort((x, y) => Sma(x).CompareTo(Sma(y)));
            return l;
        }

        /// <summary>Kerbin always; another world once visited, once something is planned or built there, or while a contract points there.</summary>
        bool Shows(CelestialBody b)
        {
            if (b == null || Phys.IsStar(b)) return false;
            if (b.isHomeWorld || M.visited.Contains(b.bodyName) || Has(b)) return true;
            if (b == towerWorld || b == stationWorld || b == baseWorld || b == ringWorld) return true;
            if (MegaScenario.Career)
                for (int l = 0; l < Stage.Lines.Length; l++) { int st = M.Next(l); if (st >= 0 && StageWorld(st) == b && (M.OnOffer(st) || M.Working(st))) return true; }
            foreach (CelestialBody m in Moons(b)) if (Shows(m)) return true;
            return false;
        }

        bool Has(CelestialBody b)
        {
            string n = b.bodyName;
            return M.towers.Exists(x => x.body == n) || M.hooks.Exists(x => x.body == n) || M.sites.Exists(x => x.body == n) || M.bases.Exists(x => x.body == n)
                || M.structures.Exists(x => x.body == n) || M.candidates.Exists(x => x.body == n) || M.baseCandidates.Exists(x => x.body == n);
        }

        /// <summary>Structures on a world, built or being built, for the folded line.</summary>
        int Count(CelestialBody b)
        {
            string n = b.bodyName;
            return M.towers.FindAll(x => x.body == n).Count + M.hooks.FindAll(x => x.body == n).Count + M.sites.FindAll(x => x.body == n).Count + M.bases.FindAll(x => x.body == n).Count + M.structures.FindAll(x => x.body == n).Count;
        }

        /// <summary>The world a contract step's structure stands on.</summary>
        static CelestialBody StageWorld(int step)
        {
            if (step == Stage.Survey || step == Stage.Station || step == Stage.FirstThrow) return Survey.Target;
            if (step == Stage.MagnetSurvey || step == Stage.MagnetWorks || step == Stage.MagnetCrew) return Survey.MagnetTarget ?? Home;
            return Home;
        }

        // ---- one world ----
        void World(CelestialBody b, Vessel v)
        {
            Styles(); Close();
            GUILayout.BeginVertical(world);
            string n = b.bodyName, outer = foldScope; bool open = !M.foldedWorlds.Contains(n), now = open;
            foldScope = n;
            GUILayout.BeginHorizontal();
            // Plain characters only: KSP's font has no arrows. The name folds the world, as a box heading does.
            if (GUILayout.Toggle(false, n, worldTitle)) now = !now;
            GUILayout.FlexibleSpace();
            int c = Count(b);
            if (!open && c > 0) GUILayout.Label(c + (c == 1 ? " structure" : " structures"), note);
            GUILayout.Label(open ? "-" : "+", value, GUILayout.Width(14));
            GUILayout.EndHorizontal();
            if (now != open) Do("Folding", () => { if (now) M.foldedWorlds.Remove(n); else M.foldedWorlds.Add(n); });
            if (open)
            {
                WorldNext(b);
                Boxes(b, v);
                StartPanel(b);
                Close();
                foreach (CelestialBody m in Moons(b)) if (Shows(m)) World(m, v);
            }
            Close();
            foldScope = outer;
            GUILayout.EndVertical();
            GUILayout.Space(2);
        }

        static void NextLine(string s) { Styles(); GUILayout.Label("Next: " + s, next); }

        /// <summary>The world's own Next line: what Mission Control is offering here, or what this world allows.</summary>
        void WorldNext(CelestialBody b)
        {
            if (MegaScenario.Career)
            {
                // One line for each contract line with something to say about this world.
                HashSet<string> said = new HashSet<string>();
                for (int l = 0; l < Stage.Lines.Length; l++)
                {
                    int st = M.Next(l);
                    if (st < 0) continue;
                    Stage s = Stage.All[st];
                    bool working = M.Working(st), offered = M.OnOffer(st);
                    string line = null;
                    if (working && StageWorld(st) == b) line = "contract " + s.title + ": " + string.Join("; ", Array.ConvertAll(s.goals, g => Goals.Title(g))) + ".";
                    else if (offered && StageWorld(st) == b) line = st == Stage.TowerCrook ? "Mission Control offers a launch rail, an upgrade for the tower, whenever you like." : "Mission Control has a contract: " + s.title + ". Accept it to start.";
                    else if (!working && !offered && b.isHomeWorld) line = LineWaiting(l);
                    if (line != null && said.Add(line)) NextLine(line);
                }
                return;
            }
            if (Has(b) || b == towerWorld || b == stationWorld || b == baseWorld || b == ringWorld) return;
            if (b.isHomeWorld) NextLine("plan something below, or fly to another world.");
            else if (b.pqsController == null) NextLine(b.bodyName + " has no ground to build on.");
            else if (!b.atmosphere && Survey.CanHost(b)) NextLine(b.bodyName + " has no air, so a launch station can work here.");
        }

        /// <summary>Career, home world: what a line with no contract out is waiting for. Null when it need not say.</summary>
        string LineWaiting(int line)
        {
            bool open = M.LineOpen(line);
            switch (line)
            {
                case Stage.TowerLine: return "the next contract will appear in Mission Control in a moment.";
                case Stage.MunLine:
                    if (!M.Done(Stage.Prospect)) return null;
                    return open ? "the next contract will appear in Mission Control in a moment." : "the Mun line opens when a ship comes home from the Mun: fly there, orbit it or land on it, and come back.";
                default: return open ? "the next contract will appear in Mission Control in a moment." : null;
            }
        }

        void Boxes(CelestialBody b, Vessel v)
        {
            bool here = v != null && v.mainBody == b;
            if (Survey.Prospecting(b))
            {
                double cov = Survey.KscCoverage();
                Head("Prospecting around the Space Center", Sky);
                Row("Mapped from orbit", (cov * 100).ToString("F0") + "% of " + (Cfg.MapNeed * 100).ToString("F0") + "%", cov >= Cfg.MapNeed ? Leaf : Text);
                NextLine(cov >= Cfg.MapNeed ? "done: the contract completes in a moment." : "put the survey scanner (Utility tab) on a rocket, reach orbit, switch it on and pass over the Space Center a few times. Time warp is fine.");
            }
            FocusBoxes(b, v);
            foreach (TowerSite t in Towers.On(b))
                TowerPanel(v, b, t, here ? Phys.GroundDistance(b, v.latitude, v.longitude, t.lat, t.lon) : double.MaxValue);
            if (TowerSurveyOn(b)) TowerSurveyPanel(b);
            foreach (Skyhook h in M.hooks.FindAll(x => x.Body == b && x.Tower == null)) HookPanel(v, b, h);

            if (here) RailPanel(v, b);
            else foreach (RailSite s in M.sites.FindAll(x => x.Body == b)) StationSummary(s);
            if (StationSurveyOn(b)) SurveyPanel(here ? v : null, b);

            if (here) ElevatorFlight(v, b);
            else foreach (ElevatorBase e in M.bases.FindAll(x => x.Body == b)) BasePanel(null, b, e, double.MaxValue);
            if (BaseSurveyOn(b)) BaseSurveyPanel(here ? v : null, b);

            Structure ring = M.Find(Structure.Ring, b);
            bool welding = here && Phys.HasPart(v, Phys.RingPart) && (ring == null || !ring.Complete);
            if (welding) BuildRing(v, b, ring);
            else if (ring != null && !ring.Complete) RingSummary(b, ring);
            if (here && ring != null && ring.Complete) RideRing(v, b, ring);
            if (ringWorld == b && ring == null && !welding) RingPlan(b);

            foreach (LaunchLoop l in M.loops.FindAll(x => x.Body == b)) LoopPanel(v, b, l);
            if (LoopSurveyOn(b)) LoopSurveyPanel(b);

            if (here) { DriverPanel(v, b); MappingPanel(v, b); }
        }

        /// <summary>
        /// Which box what the ship is doing points at: a tower it is in range of, or a hook whose slot it is near while
        /// building that hook. That box, and tab, opens by itself when it changes.
        /// </summary>
        void FocusBoxes(CelestialBody b, Vessel v)
        {
            string key = null; int tab = 0;
            if (v != null && v.mainBody == b)
            {
                foreach (TowerSite t in Towers.On(b))
                {
                    List<Skyhook> hooks = TowerTabs(t);
                    for (int i = 1; i < hooks.Count && key == null; i++) if (NearSlot(v, hooks[i])) { key = t.name; tab = i; }
                    if (key == null && Phys.GroundDistance(b, v.latitude, v.longitude, t.lat, t.lon) < Range) { key = t.name; tab = 0; }
                    if (key != null) break;
                }
                if (key == null) foreach (Skyhook h in M.hooks.FindAll(x => x.Body == b && x.Tower == null)) if (NearSlot(v, h)) { key = h.name; break; }
            }
            // The box and its tab together: a change of either opens it at that tab.
            string was; lastTab.TryGetValue(foldScope, out was);
            string now = key == null ? null : key + "/" + tab;
            if (now != was)
            {
                lastTab[foldScope] = now;
                if (key != null) { towerTab[key] = tab; Focus(null); Focus(key); }
            }
        }
        readonly Dictionary<string, string> lastTab = new Dictionary<string, string>();

        /// <summary>A ship in orbit near a hook's slot while the hook still needs building or raising.</summary>
        static bool NearSlot(Vessel v, Skyhook h)
        {
            if (v.LandedOrSplashed || h.PartsDone && h.CableDone && h.sunk <= 1) return false;
            double d, rel; h.FromHub(v, out d, out rel);
            return d < 50000;
        }

        // ---- when each plan shows ----
        bool TowerSurveyOn(CelestialBody b)
        {
            if (b == towerWorld) return true;
            return MegaScenario.Career && b.isHomeWorld && Towers.On(b).Count == 0 && M.Reached(Stage.TowerSite) && M.Working(Stage.TowerSite);
        }

        bool StationSurveyOn(CelestialBody b)
        {
            if (b == stationWorld) return true;
            if (!MegaScenario.Career) return false;
            int st = MegaScenario.SurveyStage(b);
            return M.Reached(st) && (b == Survey.Target || Survey.MagnetWorld(b)) && (M.Working(st) || M.OnOffer(st));
        }

        bool BaseSurveyOn(CelestialBody b)
        {
            if (b == baseWorld) return true;
            return MegaScenario.Career && b.isHomeWorld && M.Reached(Stage.ElevStudy) && M.Working(Stage.ElevStudy) && !M.bases.Exists(x => x.Body == b);
        }

        // ---- start something here ----
        static bool Afford(double price) { Funding f = Funding.Instance; return f == null || f.Funds >= price; }
        static string Price(double price) { return " (" + price.ToString("N0") + " funds)"; }

        void StartPanel(CelestialBody b)
        {
            bool career = MegaScenario.Career, surface = b.pqsController != null;
            List<string> labels = new List<string>(); List<Action> acts = new List<Action>(); List<bool> can = new List<bool>();
            CelestialBody w = b;
            if (surface)
            {
                int n = Towers.On(b).Count;
                // In career the first tower comes from a contract; once that is done, more can be bought.
                if (!career || b.isHomeWorld && M.Done(Stage.TowerRide) && n > 0)
                {
                    labels.Add(towerWorld == b ? "Hide the space tower survey" : (n > 0 ? "Plan another space tower" : "Plan a space tower") + (career ? Price(Cfg.TowerPrice) : ""));
                    acts.Add(() => { towerWorld = towerWorld == w ? null : w; lookingTower = null; }); can.Add(towerWorld == b || !career || Afford(Cfg.TowerPrice));
                }
            }
            if (b.isHomeWorld && !career && !M.bases.Exists(x => x.Body == b))
            {
                labels.Add(baseWorld == b ? "Hide the space elevator survey" : "Plan a space elevator");
                acts.Add(() => { baseWorld = baseWorld == w ? null : w; lookingBase = null; }); can.Add(true);
            }
            if (surface && !b.atmosphere && Survey.CanHost(b))
            {
                int n = M.sites.FindAll(x => x.Body == b).Count;
                if (!career || (b == Survey.Target && M.Done(Stage.Station) || Survey.MagnetWorld(b) && M.Done(Stage.MagnetCrew)) && n > 0)
                {
                    labels.Add(stationWorld == b ? "Hide the launch station survey" : (n > 0 ? "Plan another launch station" : "Plan a launch station") + (career ? Price(Cfg.StationPrice) : ""));
                    acts.Add(() => { stationWorld = stationWorld == w ? null : w; looking = null; if (M.Desk != null) M.Desk.ShowSurvey = stationWorld != null; });
                    can.Add(stationWorld == b || !career || Afford(Cfg.StationPrice));
                }
            }
            if ((b.isHomeWorld || surface && !b.atmosphere) && !career && M.Find(Structure.Ring, b) == null)
            {
                labels.Add(ringWorld == b ? "Hide the orbital ring plan" : "Plan an orbital ring");
                acts.Add(() => { ringWorld = ringWorld == w ? null : w; }); can.Add(true);
            }
            LoopStart(b, labels, acts, can);
            HookStart(b, labels, acts, can);
            RailHookStart(b, labels, acts, can);
            if (labels.Count == 0) return;
            Fold("Start something here", Leaf, labels.Count + (labels.Count == 1 ? " thing to plan" : " things to plan"));
            for (int i = 0; i < labels.Count; i++)
            {
                bool was = GUI.enabled; GUI.enabled = was && can[i];
                if (GUILayout.Button(labels[i])) Do("Planning", acts[i]);
                GUI.enabled = was;
            }
        }

        void RingPlan(CelestialBody b)
        {
            Head("Orbital ring plan: " + b.bodyName, Sky);
            NextLine("fly " + Structure.SegmentsNeeded + " ring segments (20 t each) into one circular orbit over the equator, between " + Phys.Km(Phys.LowestSafe(b) - b.Radius) + " and " + Phys.Km(b.Radius * 0.5) + " up, and weld each one from this window. The first segment sets the height.");
        }

        void RingSummary(CelestialBody b, Structure ring)
        {
            Head(b.bodyName + " orbital ring", Sky);
            Row("Segments welded", ring.segments.Count + " of " + Structure.SegmentsNeeded);
            Row("Height", Phys.Km(ring.radius - b.Radius));
            NextLine("fly a ring segment into a circular equatorial orbit within 5 km of " + Phys.Km(ring.radius - b.Radius) + " and weld it.");
        }

        void StationSummary(RailSite s)
        {
            Head(s.name + " station");
            if (!s.PartsDone || !s.CoreDone || !s.PowerDone)
            {
                Bar("Station core", s.core, Cfg.CoreTonnes, "t");
                Bar("Power plant", s.power, Cfg.PowerTonnes, "t");
                Bar("Rail", s.track, Cfg.RailTonnes, "t");
                NextLine("land station parts inside the circle. " + s.StillNeeds());
            }
            else if (!s.crewed) NextLine("land " + Cfg.Crew + " station workers inside the circle and commission it.");
            else Row("State", "open", Leaf);
            if (MegaScenario.Shortcuts && GUILayout.Button(removing == s ? "Really remove it?" : "Shortcut: remove station"))
            {
                if (removing != s) removing = s;
                else Do("Removing", () => { M.sites.Remove(s); removing = null; });
            }
        }

        void BuiltLine(CelestialBody b)
        {
            List<string> l = new List<string>();
            foreach (TowerSite t in Towers.On(b))
                l.Add(t.name + ": " + (t.Open ? "open, " + Phys.Km(t.Height) + (t.CrookDone ? ", with its launch rail" : "") : "building, " + Phys.Km(t.Built) + " of " + Phys.Km(t.Height)));
            foreach (Skyhook h in M.hooks.FindAll(x => x.Body == b)) l.Add(h.name + ": " + (h.Spinning ? (h.TooLow ? "spinning, too low" : "spinning") : h.SpinningUp ? "spinning up" : h.PartsDone ? "hub built, needs cable" : "building"));
            foreach (RailSite s in M.sites.FindAll(x => x.Body == b)) l.Add(s.name + " station: " + (s.Open ? "open" : s.PartsDone && s.CoreDone && s.PowerDone ? "built, no crew" : "building"));
            foreach (ElevatorBase e in M.bases.FindAll(x => x.Body == b)) l.Add(e.name + " elevator: " + (e.Open ? "open" : e.deployed ? "cable down" : e.PartsDone ? "waiting for its cable" : "building"));
            Structure r = M.Find(Structure.Ring, b);
            if (r != null) l.Add("orbital ring: " + (r.Complete ? "complete" : r.segments.Count + " of " + Structure.SegmentsNeeded + " segments"));
            Note("Built: " + (l.Count == 0 ? "nothing yet" : string.Join("; ", l.ToArray())));
        }

        // ---- broken data ----
        object removingBroken;

        /// <summary>Everything the save holds whose world this game does not have.</summary>
        List<KeyValuePair<string, object>> Broken()
        {
            List<KeyValuePair<string, object>> l = new List<KeyValuePair<string, object>>();
            foreach (TowerSite t in M.towers) if (t.Body == null) l.Add(new KeyValuePair<string, object>("tower:" + t.name, t));
            foreach (Skyhook h in M.hooks) if (h.Body == null) l.Add(new KeyValuePair<string, object>("skyhook:" + h.name, h));
            foreach (RailSite s in M.sites) if (s.Body == null) l.Add(new KeyValuePair<string, object>("station:" + s.name, s));
            foreach (ElevatorBase e in M.bases) if (e.Body == null) l.Add(new KeyValuePair<string, object>("elevator:" + e.name, e));
            foreach (Structure r in M.structures) if (r.Body == null) l.Add(new KeyValuePair<string, object>("ring:" + r.body, r));
            return l;
        }

        static string WorldOf(object o)
        {
            TowerSite t = o as TowerSite; if (t != null) return t.body;
            Skyhook h = o as Skyhook; if (h != null) return h.body;
            RailSite s = o as RailSite; if (s != null) return s.body;
            ElevatorBase e = o as ElevatorBase; if (e != null) return e.body;
            Structure r = o as Structure; return r == null ? "" : r.body;
        }

        void Missing()
        {
            List<KeyValuePair<string, object>> l = Broken().FindAll(k => !M.hidden.Contains(k.Key));
            if (l.Count == 0) return;
            Styles(); Close();
            GUILayout.BeginVertical(world);
            GUILayout.Label("Missing worlds", worldTitle);
            foldScope = "Missing worlds";
            foreach (KeyValuePair<string, object> k in l)
            {
                string key = k.Key; object o = k.Value;
                Head(key.Substring(key.IndexOf(':') + 1) + " (" + key.Substring(0, key.IndexOf(':')) + ")", Grey);
                NextLine("its world, " + WorldOf(o) + ", is not in this game. It stays in the save, untouched, in case the world comes back.");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Hide")) Do("Hiding", () => M.hidden.Add(key));
                if (MegaScenario.Shortcuts && GUILayout.Button(removingBroken == o ? "Really remove it?" : "Shortcut: remove"))
                {
                    if (removingBroken != o) removingBroken = o;
                    else Do("Removing", () => { M.towers.Remove(o as TowerSite); M.hooks.Remove(o as Skyhook); M.sites.Remove(o as RailSite); M.bases.Remove(o as ElevatorBase); M.structures.Remove(o as Structure); M.hidden.Remove(key); removingBroken = null; });
                }
                GUILayout.EndHorizontal();
            }
            Close();
            foldScope = "";
            GUILayout.EndVertical();
        }

        // ---- tied to no world ----
        void Footer()
        {
            Close();
            if (HighLogic.LoadedSceneIsFlight && (M.sites.Count > 0 || M.candidates.Count > 0 || M.towers.Count > 0 || M.bases.Count > 0))
                if (GUILayout.Button(Beacons.On ? "Site beacons: on" : "Site beacons: off")) Do("Beacons", () => Beacons.On = !Beacons.On);
            if (MegaScenario.Career && HighLogic.LoadedScene == GameScenes.SPACECENTER && (M.sites.Count > 0 || M.bases.Count > 0))
            {
                Workers.Tidy();
                int needed = (M.sites.FindAll(x => !x.crewed).Count + M.bases.FindAll(x => !x.crewed).Count) * Cfg.Crew;
                Row("Station workers waiting", M.workers.Count + (needed > 0 ? ", need " + needed : ""), needed > M.workers.Count ? Rust : Text);
                if (needed > M.workers.Count && GUILayout.Button("Hire " + Cfg.Crew + " station workers (" + (Workers.Wage * Cfg.Crew).ToString("N0") + " funds)"))
                    Do("Hiring", () => { if (!Workers.Pay(Workers.Wage * Cfg.Crew)) Say("Not enough funds"); else Say("Hired " + string.Join(" and ", Workers.Hire(Cfg.Crew).ToArray())); });
            }
            int hiddenCount = Broken().FindAll(k => M.hidden.Contains(k.Key)).Count;
            if (hiddenCount > 0)
            {
                GUILayout.BeginHorizontal();
                Note(hiddenCount + (hiddenCount == 1 ? " broken thing hidden" : " broken things hidden"));
                if (GUILayout.Button("Show")) Do("Showing", () => M.hidden.Clear());
                GUILayout.EndHorizontal();
            }
            if (MegaScenario.Career && Cfg.Test && HighLogic.LoadedScene == GameScenes.SPACECENTER) ResetPanel();
            if (MegaScenario.ToolsAllowed && GUILayout.Button(MegaScenario.Tools ? "Test tools: shown" : "Test tools: hidden")) Do("Tools", () => MegaScenario.Tools = !MegaScenario.Tools);
        }

        // ---- rides ----
        static bool Riding(Vessel v)
        {
            return v.GetComponent<DriverShot>() != null || v.GetComponent<TetherBrake>() != null || v.GetComponent<ElevatorRide>() != null
                || v.GetComponent<TowerLift>() != null || v.GetComponent<RailRide>() != null || v.GetComponent<HookRide>() != null || v.GetComponent<RailCoast>() != null || v.GetComponent<LoopRide>() != null;
        }

        /// <summary>On a ride the window shows the worlds down to the one ridden in, and the ride's box.</summary>
        void RideView(Vessel v)
        {
            CelestialBody b = v.mainBody;
            foldScope = b.bodyName;
            List<string> path = new List<string>();
            for (CelestialBody c = b; c != null && !Phys.IsStar(c); c = c.referenceBody) path.Insert(0, c.bodyName);
            Styles(); GUILayout.Label(string.Join(" > ", path.ToArray()), worldTitle);
            if (v.GetComponent<DriverShot>() != null || v.GetComponent<TetherBrake>() != null) { Line("In transit..."); return; }
            if (v.GetComponent<ElevatorRide>() != null) { ElevatorFlight(v, b); return; }
            HookRide hr = v.GetComponent<HookRide>();
            if (hr != null) { HookFlight(v, hr); return; }
            LoopRide lr = v.GetComponent<LoopRide>();
            if (lr != null) { LoopFlight(v, lr); return; }
            RailCoast rc = v.GetComponent<RailCoast>();
            if (rc != null) { CoastFlight(v, rc); return; }
            if (TowerFlight(v, b)) return;
            RailPanel(v, b);
        }
    }
}
