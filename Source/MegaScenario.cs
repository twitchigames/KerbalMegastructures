using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Contracts;
using UnityEngine;

namespace Megastructures
{
    /// <summary>Save data, contract offers and part unlocks. One of these lives in every scene listed below.</summary>
    [KSPScenario((ScenarioCreationOptions)126 /* AddToAllGames: new and existing; sandbox, science, career */,
        GameScenes.SPACECENTER, GameScenes.EDITOR, GameScenes.FLIGHT, GameScenes.TRACKSTATION)]
    public class MegaScenario : ScenarioModule
    {
        public static MegaScenario Instance { get; private set; }

        public readonly List<Structure> structures = new List<Structure>();
        readonly Dictionary<string, double> stats = new Dictionary<string, double>();
        public readonly List<RailSite> candidates = new List<RailSite>();   // places the survey found
        public readonly List<RailSite> sites = new List<RailSite>();        // launch stations, any number on any airless world
        public readonly List<string> workers = new List<string>();      // hired, not yet moved in
        public readonly List<ElevatorBase> bases = new List<ElevatorBase>();          // elevator bases, chosen and being built or finished
        public readonly List<ElevatorBase> baseCandidates = new List<ElevatorBase>(); // places the base search found
        public readonly Dictionary<string, double> wound = new Dictionary<string, double>();     // Munar cable on each counterweight, by vessel id
        public readonly Dictionary<string, WorldMap> maps = new Dictionary<string, WorldMap>();   // ground mapped from orbit, per world
        public readonly List<TowerSite> towers = new List<TowerSite>(), towerCandidates = new List<TowerSite>();
        public readonly List<LaunchLoop> loops = new List<LaunchLoop>(), loopLines = new List<LaunchLoop>();     // launch loops, and lines the survey offers   // space towers, and places the search found
        public readonly List<Skyhook> hooks = new List<Skyhook>();          // skyhooks, one over each tower that has one
        /// <summary>Worlds a ship has been in the sphere of influence of; folded world sections; broken things hidden from the window.</summary>
        public readonly HashSet<string> visited = new HashSet<string>(), foldedWorlds = new HashSet<string>(), hidden = new HashSet<string>();
        float visitCheck;
        public bool launchToTower;          // ships launched from the VAB go to the tower lift
        public string launchTower = "";     // which tower, when Kerbin has more than one open

        /// <summary>The tower ships launch from: the one picked in the VAB if it is open, else the first open tower on Kerbin.</summary>
        public TowerSite LaunchTower
        {
            get
            {
                List<TowerSite> open = towers.FindAll(x => x.Open && x.Body != null && x.Body.isHomeWorld);
                return open.Find(x => x.name == launchTower) ?? (open.Count > 0 ? open[0] : null);
            }
        }
        public string crookLaunched = "";   // the ship last thrown off a crook, until it reaches orbit
        public string towerLaunched = ""; string liftedAtLaunch = "", settleFor = ""; bool editorChecked; float siteCheck, settleAt;    // the ship last let go from a tower pad, until it reaches orbit
        IEnumerator towerSearch; public bool TowerSearching { get { return towerSearch != null; } }
        public double TowerSearchProgress { get; private set; }
        ConfigNode savedLift;
        readonly List<TowerDrawer> towerDrawers = new List<TowerDrawer>();
        /// <summary>Contract steps finished, in any line.</summary>
        public readonly List<int> done = new List<int>();
        public bool Done(int step) { return done.Contains(step); }
        /// <summary>The first chain step not yet finished: how far the tower-then-Mun story has got, for old checks and tests.</summary>
        public int stage { get { for (int i = 0; i < Stage.Chain; i++) if (!done.Contains(i)) return i; return Stage.Chain; } }
        /// <summary>This step is the next one in its line: the ones before it are done, it is not.</summary>
        public bool Reached(int step) { int b = Stage.Before(step); return !Done(step) && (b < 0 || Done(b)); }
        /// <summary>A line's next step, or -1 when the line is finished.</summary>
        public int Next(int line) { foreach (int s in Stage.Lines[line]) if (!Done(s)) return s; return -1; }
        /// <summary>Whether a line's trip or earlier step has happened, so its contracts can be offered.</summary>
        public bool LineOpen(int line)
        {
            switch (line)
            {
                case Stage.TowerLine: return true;          // the prospecting contract is there from the start
                case Stage.MunLine: return Cfg.Test || BackFromMoon();
                case Stage.RingLine: return Done(Stage.ElevRide);
                case Stage.CrookLine: return Done(Stage.TowerRide);
                case Stage.BoostLine: return Done(Stage.HookRide) && hooks.Exists(h => h.Spinning && h.Low);
                case Stage.RailHookLine: return Done(Stage.HookRide) && towers.Exists(t => t.CrookDone && Skyhooks.Over(t) != null);
                case Stage.LoopLine: return Done(Stage.MagnetCrew);
                case Stage.MinmusLine: return Survey.MagnetTarget != null && (Cfg.Test || BackFrom(Survey.MagnetTarget));
            }
            return false;
        }
        ConfigNode savedRide; float beaconCheck;            // an elevator ride in progress when the game was saved
        float started, nextCheck;
        bool agencyChecked, agencyBroken;
        bool granted, lent, staffed, elevStaffed, magnetStaffed, recruitsBroken; float recruitCheck; float lendCheck;
        Ui ui; Visuals visuals; readonly List<Station> stations = new List<Station>(); SurveyDesk desk; Beacons beacons; ElevatorMarkers markers;
        readonly List<ElevatorStation> elevators = new List<ElevatorStation>();
        readonly List<LoopDrawer> loopDrawers = new List<LoopDrawer>();
        public SurveyDesk Desk { get { return desk; } }

        static bool said;
        public override void OnAwake() { base.OnAwake(); Instance = this; if (!said) { said = true; Debug.Log("[Megastructures] Kerbal Megastructures " + Ui.Version + " loaded from " + Where()); } started = Time.realtimeSinceStartup; }

        /// <summary>Where the running DLL is and when it was written, so a stale copy shows up in the log.</summary>
        static string Where()
        {
            try { string p = typeof(MegaScenario).Assembly.Location; return p + ", built " + System.IO.File.GetLastWriteTime(p).ToString("yyyy-MM-dd HH:mm"); }
            catch (Exception) { return "an unknown place"; }
        }

        void Start()
        {
            try { ui = gameObject.AddComponent<Ui>(); } catch (Exception e) { Debug.LogException(e); }
            Cfg.Read();
            Listen(true);
            try { beacons = gameObject.AddComponent<Beacons>(); } catch (Exception e) { Debug.LogException(e); }
            try { desk = gameObject.AddComponent<SurveyDesk>(); } catch (Exception e) { Debug.LogException(e); }
            try { visuals = gameObject.AddComponent<Visuals>(); } catch (Exception e) { Debug.LogException(e); }
            try { markers = gameObject.AddComponent<ElevatorMarkers>(); } catch (Exception e) { Debug.LogException(e); }
        }

        // ---- events: contracts loaded with the save, and each new contract offered ----
        void Listen(bool on)
        {
            try
            {
                if (on) { GameEvents.Contract.onOffered.Add(Offered); GameEvents.Contract.onContractsLoaded.Add(CheckAgencies); GameEvents.onGameSceneLoadRequested.Add(Leaving); }
                else { GameEvents.Contract.onOffered.Remove(Offered); GameEvents.Contract.onContractsLoaded.Remove(CheckAgencies); GameEvents.onGameSceneLoadRequested.Remove(Leaving); }
            }
            catch (Exception e) { Debug.LogException(e); }
        }
        void Leaving(GameScenes to) { try { if (ElevatorRide.Current != null) ElevatorRide.Current.Park(); if (TowerLift.Current != null) TowerLift.Current.Park(); } catch (Exception e) { Debug.LogException(e); } }

        void Offered(Contract c) { if (!(c is MegaContract)) CheckAgencies(); }
        void CheckAgencies()
        {
            if (!Career || agencyBroken) return;
            try { ReturnStockContracts(); } catch (Exception e) { agencyBroken = true; Debug.LogException(e); }
        }

        void OnDestroy()
        {
            Listen(false);
            if (Instance == this) Instance = null;
            if (ui != null) Destroy(ui);
            if (visuals != null) Destroy(visuals);
            foreach (Station s in stations) if (s != null) Destroy(s);
            foreach (TowerDrawer d in towerDrawers) if (d != null) Destroy(d);
            towerDrawers.Clear();
            foreach (ElevatorStation s in elevators) if (s != null) Destroy(s);
            if (markers != null) Destroy(markers);
            if (desk != null) Destroy(desk);
            if (beacons != null) Destroy(beacons);
            PadWarp.Restore();
        }

        // ---- save data ----
        public double Stat(string key) { double d; return stats.TryGetValue(key, out d) ? d : 0; }
        public void AddStat(string key, double v) { stats[key] = Stat(key) + v; }
        public void MaxStat(string key, double v) { stats[key] = Math.Max(Stat(key), v); }
        /// <summary>Records that something happened, for contract goals.</summary>
        public static void Count(string key, double amount = 1) { if (Instance != null) Instance.AddStat(key, amount); }
        /// <summary>Counts key, and on a magnet world the same again as "magnet" + Key, so the Minmus contracts count only Minmus.</summary>
        public static void CountAt(CelestialBody b, string key)
        {
            Count(key);
            if (Survey.MagnetWorld(b)) Count("magnet" + char.ToUpperInvariant(key[0]) + key.Substring(1));
        }
        static readonly string[] Keys = { "maxThrow", "maxThrowAway", "elevatorUp", "elevatorDown", "ringLift", "ringSling", "railShots",
            "linesMapped", "sitesChosen", "coresBuilt", "powerBuilt", "railsBuilt", "stationsOpened", "heavyThrowsAway",
            "elevatorsBuilt", "elevatorRidesUp", "elevatorRidesDown", "ringsBuilt", "ringLifts", "ringSlings500",
            "elevSitesChosen", "elevAnchors", "elevGarages", "elevPowers", "elevatorsOpened", "cableDelivered", "cableFired",
            "towerSitesChosen", "towerFeet", "towerPowers", "towersBuilt", "towerRidesUp", "towerOrbits", "crooksBuilt", "crookThrows", "crookOrbits",
            "hooksPlanned", "hookHubs", "hookCables", "hooksSpun", "hookCatches", "hookReleases", "hookBoosts", "railHookHubs", "railHooksSpun", "railCatches",
            "magnetLinesMapped", "magnetSitesChosen", "magnetCoresBuilt", "magnetPowerBuilt", "magnetRailsBuilt", "magnetStationsOpened", "magnetMagnetsLoaded", "magnetsLoaded", "magnetsFired", "magnetRailShots", "casksFired", "magnetCasksFired", "loopLinesChosen", "loopWestsBuilt", "loopPowersBuilt", "loopEastsBuilt", "loopMagnets", "loopRotorsFull", "loopsSpun", "loopsOpened", "loopRides", "loopOrbits", "loopBoardings" };

        public Structure Find(string kind, CelestialBody b) { return structures.Find(s => s.kind == kind && s.body == b.bodyName); }

        /// <summary>
        /// Each part of the save is written on its own, so if one ever fails it is logged and skipped: a failure in here
        /// would otherwise stop KSP saving at all, and with it switching ships and changing scenes.
        /// </summary>
        public override void OnSave(ConfigNode node)
        {
            Safe("progress", () => { node.AddValue("version", 6); foreach (int i in done) node.AddValue("done", i); });
            Safe("window", () => { node.AddValue("tools", Tools ? "True" : "False"); foreach (string k in Ui.Collapsed) node.AddValue("collapsed", k); foreach (string k in visited) node.AddValue("visited", k); foreach (string k in foldedWorlds) node.AddValue("foldedWorld", k); foreach (string k in hidden) node.AddValue("hidden", k); });
            Safe("towers", () => { foreach (TowerSite t in towers) t.Save(node.AddNode("TOWER")); foreach (TowerSite t in towerCandidates) t.Save(node.AddNode("TOWER_CANDIDATE")); if (towerLaunched != "") node.AddValue("towerLaunched", towerLaunched); if (crookLaunched != "") node.AddValue("crookLaunched", crookLaunched); if (launchToTower) node.AddValue("launchToTower", 1); if (launchTower != "") node.AddValue("launchTower", launchTower); });
            Safe("skyhooks", () => { foreach (Skyhook h in hooks) h.Save(node.AddNode("SKYHOOK")); });
            Safe("launch loops", () => { foreach (LaunchLoop l in loops) l.Save(node.AddNode("LOOP")); foreach (LaunchLoop l in loopLines) l.Save(node.AddNode("LOOP_LINE")); });
            Safe("tower lift", () => { if (TowerLift.Current != null) TowerLift.Current.Save(node.AddNode("LIFT")); else if (savedLift != null) node.AddNode("LIFT", savedLift); });
            Safe("launch stations", () => { foreach (RailSite s in sites) s.Save(node.AddNode("SITE")); foreach (RailSite c in candidates) c.Save(node.AddNode("CANDIDATE")); });
            Safe("stats", () => { ConfigNode st = node.AddNode("STATS"); foreach (KeyValuePair<string, double> kv in stats) st.AddValue(kv.Key, kv.Value.ToString("R", CultureInfo.InvariantCulture)); });
            Safe("rings", () => { foreach (Structure s in structures) s.Save(node.AddNode(s.kind)); });
            Safe("workers", () => { foreach (string w in workers) node.AddValue("worker", w); if (staffed) node.AddValue("staffed", 1); if (elevStaffed) node.AddValue("elevStaffed", 1); if (magnetStaffed) node.AddValue("magnetStaffed", 1); });
            Safe("elevator bases", () => { foreach (ElevatorBase b in bases) b.Save(node.AddNode("ELEVATOR_BASE")); foreach (ElevatorBase b in baseCandidates) b.Save(node.AddNode("BASE_CANDIDATE")); });
            Safe("maps", () => { foreach (WorldMap w in maps.Values) w.Save(node.AddNode("MAP")); });
            Safe("cable", () => { foreach (KeyValuePair<string, double> kv in wound) { ConfigNode c = node.AddNode("CABLE"); c.AddValue("vessel", kv.Key); c.AddValue("tonnes", kv.Value.ToString("R", CultureInfo.InvariantCulture)); } });
            Safe("elevator ride", () => { if (ElevatorRide.Current != null) ElevatorRide.Current.Save(node.AddNode("RIDE")); else if (savedRide != null) node.AddNode("RIDE", savedRide); });
        }

        static void Safe(string what, Action a)
        {
            try { a(); }
            catch (Exception e) { Debug.LogError("[Megastructures] Could not save the " + what + "; the rest of the game is saved."); Debug.LogException(e); }
        }

        public override void OnLoad(ConfigNode node)
        {
            try { Load(node); }
            catch (Exception e) { Debug.LogError("[Megastructures] Part of the saved data could not be read; the rest is kept."); Debug.LogException(e); }
        }

        void Load(ConfigNode node)
        {
            structures.Clear(); stats.Clear();
            done.Clear();
            int saved = (int)Structure.Num(node, "version");
            if (saved >= 6)
                foreach (string v in node.GetValues("done")) { int i; if (int.TryParse(v, out i) && i >= 0 && i < Stage.All.Length && !done.Contains(i)) done.Add(i); }
            else
            {
                // Before contract lines, one count of chain steps done, and side steps listed apart.
                // Alpha: saves are not kept compatible. Before 0.4 there was no tower; its three steps now come first.
                int old = (int)Structure.Num(node, "stage");
                if (saved < 5 && old > 0) old += Stage.Survey;
                for (int i = 0; i < Math.Min(old, Stage.Chain); i++) done.Add(i);
                foreach (string v in node.GetValues("sideDone")) { int i; if (int.TryParse(v, out i) && i >= Stage.Chain && i < Stage.All.Length && !done.Contains(i)) done.Add(i); }
            }
            // Saves from before prospecting: it counts as done once the tower site is.
            if (done.Contains(Stage.TowerSite) && !done.Contains(Stage.Prospect)) done.Add(Stage.Prospect);
            towers.Clear(); towerCandidates.Clear(); towerSearch = null; loops.Clear(); loopLines.Clear();
            foreach (ConfigNode n in node.GetNodes("LOOP")) { LaunchLoop l = LaunchLoop.Load(n); if (l != null) loops.Add(l); }
            foreach (ConfigNode n in node.GetNodes("LOOP_LINE")) { LaunchLoop l = LaunchLoop.Load(n); if (l != null) loopLines.Add(l); }
            Ui.Collapsed.Clear(); foreach (string k in node.GetValues("collapsed")) Ui.Collapsed.Add(k);
            visited.Clear(); foldedWorlds.Clear(); hidden.Clear();
            foreach (string k in node.GetValues("visited")) visited.Add(k);
            foreach (string k in node.GetValues("foldedWorld")) foldedWorlds.Add(k);
            if (node.HasValue("tools")) Tools = node.GetValue("tools") == "True";
            foreach (string k in node.GetValues("hidden")) hidden.Add(k);
            // Nothing from the save that was loaded before may linger: the window's picks and the markers' target.
            Ui.Forget(); ElevatorMarkers.Target = null;
            foreach (ConfigNode n in node.GetNodes("TOWER")) { TowerSite t = TowerSite.Load(n); if (t != null) towers.Add(t); }
            foreach (ConfigNode n in node.GetNodes("TOWER_CANDIDATE")) { TowerSite t = TowerSite.Load(n); if (t != null) towerCandidates.Add(t); }
            hooks.Clear();
            foreach (ConfigNode n in node.GetNodes("SKYHOOK")) { Skyhook h = Skyhook.Load(n); if (h != null) hooks.Add(h); }
            towerLaunched = node.GetValue("towerLaunched") ?? ""; crookLaunched = node.GetValue("crookLaunched") ?? "";
            launchToTower = Structure.Num(node, "launchToTower") > 0;
            launchTower = node.GetValue("launchTower") ?? "";
            savedLift = node.GetNode("LIFT");
            candidates.Clear(); sites.Clear(); workers.Clear(); bases.Clear(); baseCandidates.Clear();
            workers.AddRange(node.GetValues("worker")); staffed = node.HasValue("staffed"); elevStaffed = node.HasValue("elevStaffed"); magnetStaffed = node.HasValue("magnetStaffed");
            foreach (ConfigNode n in node.GetNodes("ELEVATOR_BASE")) { ElevatorBase b = ElevatorBase.Load(n); if (b != null) bases.Add(b); }
            foreach (ConfigNode n in node.GetNodes("BASE_CANDIDATE")) { ElevatorBase b = ElevatorBase.Load(n); if (b != null) baseCandidates.Add(b); }
            savedRide = node.GetNode("RIDE");
            maps.Clear(); wound.Clear();
            foreach (ConfigNode n in node.GetNodes("CABLE")) { string id = n.GetValue("vessel"); if (id != null) wound[id] = Structure.Num(n, "tonnes"); }
            foreach (ConfigNode n in node.GetNodes("MAP")) { WorldMap w = WorldMap.Load(n); if (w != null) maps[w.body] = w; }
            foreach (ConfigNode n in node.GetNodes("SITE")) { RailSite s = RailSite.Load(n); if (s != null) sites.Add(s); }
            foreach (ConfigNode n in node.GetNodes("CANDIDATE")) { RailSite c = RailSite.Load(n); if (c != null) candidates.Add(c); }
            ConfigNode st = node.GetNode("STATS");
            if (st != null)
                foreach (string key in Keys)
                    if (st.HasValue(key)) stats[key] = Structure.Num(st, key);
            foreach (string kind in new[] { Structure.Ring })
                foreach (ConfigNode n in node.GetNodes(kind))
                {
                    Structure s = Structure.Load(n, kind);
                    if (s != null) structures.Add(s);
                }
        }

        // ---- progression ----
        /// <summary>Buttons that skip the flying: always in sandbox and science, and in career when testMode is on.</summary>
        /// <summary>The test shortcuts: offered in sandbox and in test mode, and shown only while Test tools is on.</summary>
        public static bool Shortcuts { get { return ToolsAllowed && Tools; } }
        public static bool ToolsAllowed { get { return !Career || Cfg.Test; } }
        /// <summary>Test tools switched on in the window's footer. Kept with the save.</summary>
        public static bool Tools;
        public static bool Career { get { return HighLogic.CurrentGame != null && HighLogic.CurrentGame.Mode.ToString() == "CAREER"; } }

        /// <summary>
        /// Puts the contracts back to a given step: withdraws ours that are offered or accepted, and offers that step's afresh.
        /// Finished stations and surveys are kept. Parts already unlocked stay unlocked.
        /// </summary>
        public void SetStep(int step)
        {
            step = Math.Max(0, Math.Min(Stage.Chain, step));
            ContractSystem cs = ContractSystem.Instance;
            if (cs != null)
                foreach (Contract c in cs.Contracts.ToArray())
                {
                    if (!(c is MegaContract)) continue;
                    string st = c.ContractState.ToString();
                    if (st != "Offered" && st != "Active") continue;
                    c.Unregister(); cs.Contracts.Remove(c);
                }
            // Test: every chain step before this one done, the rest not; side steps not yet reached are offered again in their turn.
            List<int> side = done.FindAll(i => Stage.All[i].Side && Stage.All[i].after < step);
            done.Clear(); for (int i = 0; i < step; i++) done.Add(i); done.AddRange(side);
            if (step > Stage.TowerSite) done.Add(Stage.Prospect);      // prospecting comes before the tower site
            if (step > Stage.FirstThrow) done.AddRange(new[] { Stage.HookHub, Stage.HookCable, Stage.HookRide });   // the skyhook comes between the first throw and the elevator
            staffed = step > 2; elevStaffed = step > Stage.ElevRide; lent = false;
            if (step == 0) candidates.Clear();      // a fresh survey, which will not offer craters that already have a station
            nextCheck = 0; started = Time.realtimeSinceStartup - 10;
            if (cs != null) GameEvents.Contract.onContractsListChanged.Fire();
            Debug.Log("[Megastructures] Contract progress set to step " + (step + 1));
        }

        public static void StageCompleted(int done)
        {
            if (Instance == null) { Debug.LogError("[Megastructures] Stage finished with no scenario loaded"); return; }
            if (done >= 0 && done < Stage.All.Length && !Instance.done.Contains(done)) Instance.done.Add(done);
            Instance.GrantParts(true, done);
            Instance.nextCheck = Time.realtimeSinceStartup + 5;
        }

        /// <summary>Career: parts from finished stages. Science and sandbox have no contracts, so everything.</summary>
        void GrantParts(bool announce) { GrantParts(announce, -1); }

        void GrantParts(bool announce, int just)
        {
            if (ResearchAndDevelopment.Instance == null) return;   // sandbox: already available
            for (int i = 0; i < Stage.All.Length; i++)
            {
                if (Career && !Done(i)) continue;
                foreach (string name in Stage.All[i].unlocks)
                {
                    Grant(name, announce && i == just);
                }
            }
        }

        /// <summary>One Station draws each site, one ElevatorStation each base. Keeps the lists in step.</summary>
        void Yard()
        {
            for (int i = towerDrawers.Count - 1; i >= 0; i--)
                if (!towers.Contains(towerDrawers[i].Site)) { Destroy(towerDrawers[i]); towerDrawers.RemoveAt(i); }
            foreach (TowerSite t in towers)
            {
                if (towerDrawers.Exists(x => x.Site == t)) continue;
                TowerDrawer d = gameObject.AddComponent<TowerDrawer>(); d.Site = t; towerDrawers.Add(d);
            }
            for (int i = elevators.Count - 1; i >= 0; i--)
                if (!bases.Contains(elevators[i].Site)) { Destroy(elevators[i]); elevators.RemoveAt(i); }
            foreach (ElevatorBase b in bases)
            {
                if (elevators.Exists(x => x.Site == b)) continue;
                ElevatorStation n = gameObject.AddComponent<ElevatorStation>(); n.Site = b; elevators.Add(n);
            }
            for (int i = loopDrawers.Count - 1; i >= 0; i--)
                if (!loops.Contains(loopDrawers[i].Site)) { Destroy(loopDrawers[i]); loopDrawers.RemoveAt(i); }
            foreach (LaunchLoop l in loops)
            {
                if (loopDrawers.Exists(x => x.Site == l)) continue;
                LoopDrawer d = gameObject.AddComponent<LoopDrawer>(); d.Site = l; loopDrawers.Add(d);
            }
            for (int i = stations.Count - 1; i >= 0; i--)
                if (!sites.Contains(stations[i].Site)) { Destroy(stations[i]); stations.RemoveAt(i); }
            foreach (RailSite s in sites)
            {
                if (stations.Exists(x => x.Site == s)) continue;
                Station n = gameObject.AddComponent<Station>(); n.Site = s; stations.Add(n);
            }
        }

        static void Grant(string name, bool announce)
        {
            if (ResearchAndDevelopment.Instance == null) return;
            AvailablePart p = PartLoader.getPartInfoByName(name);
            if (p == null) { Debug.LogError("[Megastructures] Part not loaded: " + name); return; }
            if (ResearchAndDevelopment.PartTechAvailable(p) && ResearchAndDevelopment.PartModelPurchased(p)) return;
            ResearchAndDevelopment.AddExperimentalPart(p);
            if (announce) Ui.Say("Unlocked: " + p.title);
        }

        void Update()
        {
            if (HighLogic.LoadedSceneIsFlight && Time.realtimeSinceStartup > visitCheck) { visitCheck = Time.realtimeSinceStartup + 1; Visit(FlightGlobals.ActiveVessel); }
            Yard();
            Cables();
            try { Skyhooks.Tick(); } catch (Exception e) { Debug.LogException(e); }
            if (savedRide != null && HighLogic.LoadedSceneIsFlight && ElevatorRide.Current == null) ResumeRide();
            if (savedLift != null && HighLogic.LoadedSceneIsFlight && TowerLift.Current == null) ResumeLift();
            TowerWork();
            if ((HighLogic.LoadedSceneIsFlight || HighLogic.LoadedScene == GameScenes.TRACKSTATION) && Time.realtimeSinceStartup > beaconCheck && Time.realtimeSinceStartup > started + 3)
            {
                beaconCheck = Time.realtimeSinceStartup + 2;
                SlotMarker.Tick(this);
                HubMarker.Tick(this);
            }
            if (!granted && Time.realtimeSinceStartup > started + 2)
            {
                granted = true;    // once per scene, after the tech tree has loaded
                try { GrantParts(false); } catch (Exception e) { Debug.LogException(e); }
            }
            // The scanner is lent out as soon as the survey contract is accepted.
            if (Career && !lent && Time.realtimeSinceStartup > started + 3 && Time.realtimeSinceStartup > lendCheck)
            {
                lendCheck = Time.realtimeSinceStartup + 1;
                try { if (Working(Stage.Survey) || Working(Stage.Prospect) || Working(Stage.MagnetSurvey)) { Grant(Phys.ScannerPart, true); lent = true; } }
                catch (Exception e) { Debug.LogException(e); lent = true; }
            }
            if (Career && !agencyChecked && Time.realtimeSinceStartup > started + 4) { agencyChecked = true; CheckAgencies(); }    // once per scene
            if (!recruitsBroken && Time.realtimeSinceStartup > recruitCheck)
            {
                recruitCheck = Time.realtimeSinceStartup + 5;
                try { Workers.FixRecruits(); } catch (Exception e) { recruitsBroken = true; Debug.LogException(e); }
            }
            // And two operators with the elevator riding contract.
            if (Career && !elevStaffed && Time.realtimeSinceStartup > started + 3 && Working(Stage.ElevRide) && !Done(Stage.ElevRide))
            {
                elevStaffed = true;
                try { if (Workers.Hire(Cfg.Crew).Count > 0) Ui.Say(Cfg.Crew + " climber operators have joined. Fly them to the elevator base as passengers."); }
                catch (Exception e) { Debug.LogException(e); }
            }
            // Two more with the magnet works crew contract.
            if (Career && !magnetStaffed && Time.realtimeSinceStartup > started + 3 && Working(Stage.MagnetCrew) && !Done(Stage.MagnetCrew))
            {
                magnetStaffed = true;
                try { if (Workers.Hire(Cfg.Crew).Count > 0) Ui.Say(Cfg.Crew + " station workers have joined for the magnet works. Fly them to Minmus as passengers."); }
                catch (Exception e) { Debug.LogException(e); }
            }
            // The first two workers come with the commissioning contract.
            if (Career && !staffed && Time.realtimeSinceStartup > started + 3 && Working(Stage.FirstThrow) && !Done(Stage.FirstThrow))
            {
                staffed = true;
                try { if (Workers.Hire(Cfg.Crew).Count > 0) Ui.Say(Cfg.Crew + " station workers have joined. Fly them to the station as passengers."); }
                catch (Exception e) { Debug.LogException(e); }
            }
            if (!Career || HighLogic.LoadedScene != GameScenes.SPACECENTER) return;
            float now = Time.realtimeSinceStartup;
            if (now < started + 6 || now < nextCheck) return;      // give the contract system time to load
            nextCheck = now + 5;
            try { OfferNext(); } catch (Exception e) { Debug.LogException(e); nextCheck = now + 120; }
        }

        /// <summary>
        /// The tower site search, a few milliseconds a frame, and the check for a ship launched off a tower pad
        /// reaching orbit.
        /// </summary>
        void TowerWork()
        {
            if (towerSearch != null)
            {
                System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    while (w.ElapsedMilliseconds < 6)
                    {
                        if (!towerSearch.MoveNext()) { towerSearch = null; Ui.Say(towerCandidates.Count > 0 ? "Found " + towerCandidates.Count + " places for a tower." : "No flat high ground found for a tower."); break; }
                        if (towerSearch.Current is double) TowerSearchProgress = (double)towerSearch.Current;
                    }
                }
                catch (Exception e) { Debug.LogException(e); towerSearch = null; }
            }
            // A finished tower is one of the game's launch sites; a ship launched there goes straight onto the lift.
            TowerSite openTower = LaunchTower;
            if (openTower != null) TowerLaunchSite.Register(openTower);
            if (openTower != null && TowerLaunchSite.Enabled && HighLogic.LoadedScene == GameScenes.EDITOR && !editorChecked) { editorChecked = true; TowerLaunchSite.Refresh(); }
            else if (towers.Count == 0 && Time.realtimeSinceStartup > siteCheck) { siteCheck = Time.realtimeSinceStartup + 2; TowerLaunchSite.Unregister(); }
            // Picking the tower in the editor's own launch site list chooses it too, but the launch itself always goes
            // from the pad: the game's launch code only knows its own facilities.
            if (openTower != null && HighLogic.LoadedSceneIsFlight && TowerLift.Current == null)
            {
                Vessel lv = FlightGlobals.ActiveVessel;
                if (lv != null && lv.loaded && lv.id.ToString() != liftedAtLaunch && Convert.ToString(Late.Get(lv, "situation")) == "PRELAUNCH" && lv.mainBody == openTower.Body)
                {
                    bool atTower = Phys.GroundDistance(lv.mainBody, lv.latitude, lv.longitude, openTower.lat, openTower.lon) < 40;
                    bool onPad = launchToTower && ((lv.landedAt ?? "").Contains("LaunchPad") || Phys.GroundDistance(lv.mainBody, lv.latitude, lv.longitude, Elevators.KscLat, Elevators.KscLon) < 2000);
                    // Wait for the game to finish placing the new ship and let it settle: taken in its first moments,
                    // the game puts it straight back where it launched.
                    if (!atTower && !onPad) settleFor = "";
                    else if (settleFor != lv.id.ToString()) { settleFor = lv.id.ToString(); settleAt = Time.realtimeSinceStartup + 2; }
                    else if (!(bool)Late.Get(lv, "packed") && Time.realtimeSinceStartup >= settleAt)
                    {
                        liftedAtLaunch = lv.id.ToString(); settleFor = "";
                        Debug.Log("[Megastructures] New ship " + (atTower ? "at the tower" : "on the pad") + ": onto the tower lift.");
                        try { Late.Set(lv, "situation", Enum.Parse(Late.Get(lv, "situation").GetType(), "LANDED")); } catch (Exception) { }
                        TowerLift.Load(lv, openTower);
                        Ui.Say("On the tower lift. Press Go up in the Megastructures window (Alt+M).");
                    }
                }
            }
            if (towerLaunched != "" && HighLogic.LoadedSceneIsFlight)
            {
                Vessel v = FlightGlobals.ActiveVessel;
                if (v != null && v.id.ToString() == towerLaunched && Convert.ToString(Late.Get(v, "situation")) == "ORBITING")
                {
                    towerLaunched = ""; Count("towerOrbits");
                    Ui.Say("In orbit, from the top of the tower.");
                }
            }
            if (crookLaunched != "" && HighLogic.LoadedSceneIsFlight)
            {
                Vessel v = FlightGlobals.ActiveVessel;
                if (v != null && v.id.ToString() == crookLaunched && Convert.ToString(Late.Get(v, "situation")) == "ORBITING")
                {
                    crookLaunched = ""; Count("crookOrbits");
                    Ui.Say("In orbit, thrown off the launch rail.");
                }
            }
        }

        /// <summary>Starts looking for tower sites on the home world, replacing any found before.</summary>
        public void FindTowerSites() { CelestialBody home = null; foreach (CelestialBody c in FlightGlobals.Bodies) if (c.isHomeWorld) home = c; FindTowerSites(home); }

        /// <summary>Looks for tower sites on a world: around the Space Center at home, around the ship if it is there, else around the equator's zero mark.</summary>
        public void FindTowerSites(CelestialBody b)
        {
            if (b == null) return;
            double lat = 0, lon = 0;
            Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (b.isHomeWorld) { lat = Elevators.KscLat; lon = Elevators.KscLon; }
            else if (v != null && v.mainBody == b) { lat = v.latitude; lon = v.longitude; }
            towerCandidates.Clear(); TowerSearchProgress = 0;
            towerSearch = Towers.Find(b, towerCandidates, lat, lon).GetEnumerator();
        }

        /// <summary>Marks the ship's world, and every world it is a moon of, as visited.</summary>
        public void Visit(Vessel v)
        {
            if (v == null) return;
            for (CelestialBody b = v.mainBody; b != null && !Phys.IsStar(b); b = b.referenceBody) visited.Add(b.bodyName);
        }

        /// <summary>Puts the saved lift ride back once its ship is loaded.</summary>
        void ResumeLift()
        {
            try
            {
                TowerSite t = towers.Find(x => x.name == savedLift.GetValue("tower") && x.Open);
                if (t == null) { savedLift = null; return; }
                foreach (Vessel v in FlightGlobals.Vessels)
                {
                    if (!v.loaded || v.id.ToString() != savedLift.GetValue("vessel")) continue;
                    ConfigNode n = savedLift; savedLift = null;
                    TowerLift.Resume(v, t, n);
                    return;
                }
            }
            catch (Exception e) { Debug.LogException(e); savedLift = null; }
        }

        /// <summary>Puts the saved ride's ship back on its climber once that ship is loaded.</summary>
        void ResumeRide()
        {
            try
            {
                ElevatorBase b = bases.Find(x => x.name == savedRide.GetValue("base") && x.Open);
                if (b == null) { savedRide = null; return; }
                foreach (Vessel v in FlightGlobals.Vessels)
                {
                    if (!v.loaded || v.id.ToString() != savedRide.GetValue("vessel")) continue;
                    ConfigNode n = savedRide; savedRide = null;
                    ElevatorRide.Resume(v, b, n);
                    return;
                }
            }
            catch (Exception e) { Debug.LogException(e); savedRide = null; }
        }

        /// <summary>Finishes lowering any cable whose time is up. Game time runs on in flight and at the tracking station.</summary>
        void Cables()
        {
            double ut = Planetarium.GetUniversalTime();
            foreach (ElevatorBase b in bases)
                if (b.Deploying && ut >= b.deployStart + Cfg.DeploySeconds)
                {
                    b.deployed = true; Count("elevatorsBuilt");
                    Ui.Say("The cable has reached " + b.name + " and is anchored. " + b.StillNeeds());
                }
        }

        void OfferNext()
        {
            ContractSystem cs = ContractSystem.Instance;
            if (cs == null) return;
            bool rebranded = false;
            foreach (Contract c in cs.Contracts) if (c is MegaContract && ((MegaContract)c).EnsureAgent()) rebranded = true;
            if (rebranded) GameEvents.Contract.onContractsListChanged.Fire();
            // Each line has one contract out at a time.
            List<int> linesOut = new List<int>();
            foreach (Contract c in cs.Contracts.ToArray())
            {
                MegaContract old = c as MegaContract;
                if (old != null && old.Outdated) { old.Unregister(); cs.Contracts.Remove(old); continue; }
                if (old == null) continue;
                string s = c.ContractState.ToString();
                if (s != "Offered" && s != "Active") continue;
                linesOut.Add(Stage.LineOf(old.StageIndex));
            }
            // The boost is offered again each time a hub sinks too far.
            if (Done(Stage.HookBoost) && !linesOut.Contains(Stage.BoostLine) && hooks.Exists(h => h.Spinning && h.Low)) done.Remove(Stage.HookBoost);
            for (int l = 0; l < Stage.Lines.Length; l++)
            {
                int next = Next(l);
                if (next >= 0 && !linesOut.Contains(l) && LineOpen(l)) Offer(cs, next);
            }
        }

        void Offer(ContractSystem cs, int step)
        {
            MegaContract.Offering = step;
            MegaContract made;
            try
            {
                made = Contract.Generate(typeof(MegaContract), Late.E<Contract.ContractPrestige>(Stage.All[step].prestige),
                    new System.Random().Next(), Late.E<Contract.State>("Generated")) as MegaContract;
            }
            finally { MegaContract.Offering = -1; }
            if (made == null) { Debug.LogError("[Megastructures] Could not generate the stage " + step + " contract"); nextCheck += 60; return; }
            cs.Contracts.Add(made);
            made.EnsureOffered();
            GameEvents.Contract.onContractsListChanged.Fire();
            Ui.Say("New megastructure contract at Mission Control");
        }

        /// <summary>True once a ship has made orbit of the home world.</summary>
        public static bool ReachedOrbit()
        {
            ProgressTracking t = ProgressTracking.Instance;
            return t != null && t.celestialBodyHome != null && t.celestialBodyHome.orbit != null && t.celestialBodyHome.orbit.IsComplete;
        }

        /// <summary>True once a ship has come home from orbit of, or a landing on, the survey target.</summary>
        public static bool BackFromMoon() { return BackFrom(Survey.Target); }

        /// <summary>True once a ship has come home from orbit of, or a landing on, this world.</summary>
        public static bool BackFrom(CelestialBody b)
        {
            ProgressTracking t = ProgressTracking.Instance;
            if (t == null || b == null || t.celestialBodyNodes == null) return false;
            foreach (KSPAchievements.CelestialBodySubtree n in t.celestialBodyNodes)
                if (n.Body == b) return n.returnFromOrbit != null && n.returnFromOrbit.IsComplete || n.returnFromSurface != null && n.returnFromSurface.IsComplete;
            return false;
        }

        /// <summary>Is this step's contract on the go? Outside career everything is.</summary>
        static readonly System.Random pick = new System.Random();

        /// <summary>
        /// Backs up the agency's NoRandomContractMentality: any contract that is not ours but carries our agency
        /// is given to a stock agency instead. Stock contracts read their agency fresh, so nothing else changes.
        /// </summary>
        void ReturnStockContracts()
        {
            ContractSystem cs = ContractSystem.Instance; Contracts.Agents.AgentList al = Contracts.Agents.AgentList.Instance;
            if (cs == null || al == null) return;
            Contracts.Agents.Agent ours = al.GetAgent(MegaContract.Agency);
            if (ours == null) return;
            bool changed = false;
            foreach (Contract c in cs.Contracts)
            {
                if (c is MegaContract || Late.Get(c, "agent") != (object)ours) continue;
                Contracts.Agents.Agent other = al.GetSuitableAgentForContract(c);
                if (other == null || other == ours)
                {
                    List<Contracts.Agents.Agent> all = al.Agencies.FindAll(a => a != ours);
                    if (all.Count == 0) return;
                    other = all[pick.Next(all.Count)];
                }
                Late.Set(c, "agent", other);
                changed = true;
                Debug.Log("[Megastructures] Handed a stock contract back to " + other.Name + ": " + c.GetType().Name);
            }
            if (changed) GameEvents.Contract.onContractsListChanged.Fire();
        }

        /// <summary>Whether survey markers and the survey panel should be up: before the first station, while surveying for another, or during the survey contract.</summary>
        public bool SurveyOpen { get { return desk != null && desk.ShowSurvey || Career && (Reached(Stage.Survey) && Working(Stage.Survey) || Reached(Stage.MagnetSurvey) && Working(Stage.MagnetSurvey)); } }
        /// <summary>The contract step that surveys launch sites on this world: the Mun's, or Minmus's for the magnet works.</summary>
        public static int SurveyStage(CelestialBody b) { return Survey.MagnetWorld(b) ? Stage.MagnetSurvey : Stage.Survey; }

        /// <summary>Is this step's contract offered or accepted, and not yet done?</summary>
        public bool OnOffer(int step)
        {
            if (!Career || ContractSystem.Instance == null) return false;
            foreach (Contract c in ContractSystem.Instance.Contracts)
            {
                MegaContract m = c as MegaContract; string st = c.ContractState.ToString();
                if (m != null && m.StageIndex == step && (st == "Offered" || st == "Active")) return true;
            }
            return false;
        }

        public bool Working(int step)
        {
            if (!Career || Done(step)) return true;
            if (ContractSystem.Instance == null) return false;
            foreach (Contract c in ContractSystem.Instance.Contracts)
            {
                MegaContract m = c as MegaContract;
                if (m != null && m.StageIndex == step && m.ContractState.ToString() == "Active") return true;
            }
            return false;
        }
    }
}
