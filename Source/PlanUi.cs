using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>The planning panel: what each job needs, ticked off against the ship on the VAB or SPH floor.</summary>
    public partial class Ui
    {
        static readonly string[] Jobs = { "Survey", "Station parts", "Crew", "Ship to fire", "Elevator", "Ring" };
        int job = -1;
        Load load; float loadNext;
        bool locked;

        /// <summary>What matters about the ship being built.</summary>
        class Load
        {
            public int parts, seats, counters, rings, scanners;
            public double mass, cargo, room, charge;

            public static Load Read()
            {
                object editor = Late.GetStatic(typeof(EditorLogic), "fetch");
                ShipConstruct ship = editor == null ? null : Late.Get(editor, "ship") as ShipConstruct;
                Load l = new Load();
                if (ship == null || ship.parts == null) return l;
                foreach (Part p in ship.parts)
                {
                    if (p == null) continue;
                    l.parts++; l.seats += p.CrewCapacity; l.mass += p.mass + p.GetResourceMass();
                    PartResource r = p.Resources[Phys.Parts];
                    if (r != null) { l.cargo += r.amount * Phys.PartsDensity; l.room += r.maxAmount * Phys.PartsDensity; }
                    r = p.Resources["ElectricCharge"];
                    if (r != null) l.charge += r.amount;
                    string n = p.partInfo == null ? "" : p.partInfo.name;
                    if (n == Phys.ScannerPart) l.scanners++;
                    else if (n == Phys.CounterPart) l.counters++;
                    else if (n == Phys.RingPart) l.rings++;
                }
                return l;
            }
        }

        static bool InEditor { get { return HighLogic.LoadedScene == GameScenes.EDITOR; } }

        /// <summary>Stops clicks on the window from also picking up the part behind it.</summary>
        void EditorLock()
        {
            Vector2 m = Event.current.mousePosition;
            bool want = InEditor && open && m.x >= rect.x && m.x <= rect.xMax && m.y >= rect.y && m.y <= rect.y + rect.height;
            if (want == locked) return;
            locked = want;
            if (want) InputLockManager.SetControlLock(Late.E<ControlTypes>("EDITOR_LOCK"), "MegastructuresWindow");
            else Unlock();
        }
        static void Unlock() { InputLockManager.RemoveControlLock("MegastructuresWindow"); }

        /// <summary>A requirement: ticked against the ship if there is one, otherwise just listed.</summary>
        void Need(bool ok, string what, string got)
        {
            if (load == null || load.parts == 0) { Line("•  " + what); return; }
            Row(what, ok ? "OK" : "Need", ok ? Leaf : Rust);
            if (got != "") Note(got);
        }

        static int JobFor(int step)
        {
            if (step < Stage.Survey) return 1;          // the tower is all station parts deliveries
            if (step == Stage.Survey) return 0;
            if (step == Stage.Station) return 1;
            if (step == Stage.FirstThrow) return 2;
            return step <= Stage.ElevBase ? 4 : 5;
        }

        void PlanPanel()
        {
            if (InEditor && Time.realtimeSinceStartup > loadNext) { load = Load.Read(); loadNext = Time.realtimeSinceStartup + 0.4f; }
            if (!InEditor) load = null;
            if (job < 0) job = MegaScenario.Career ? JobFor(M.stage) : 1;

            if (MegaScenario.Career && M.stage < Stage.Chain)
            {
                Stage s = Stage.All[M.stage];
                Head("Contract " + (M.stage + 1) + ": " + s.title);
                if (!M.Working(M.stage)) Note("Not accepted yet. Look in Mission Control.");
                foreach (string g in s.goals) Line("•  " + Goals.Title(g));
            }
            if (MegaScenario.Career)
                for (int i = Stage.Chain; i < Stage.All.Length; i++)
                {
                    if (!M.OnOffer(i)) continue;
                    Stage s = Stage.All[i];
                    Head("Side contract: " + s.title);
                    if (!M.Working(i)) Note("Not accepted yet. Look in Mission Control.");
                    foreach (string g in s.goals) Line("•  " + Goals.Title(g));
                }

            Head("Ship check: what is it for?", Leaf);
            for (int row = 0; row < 2; row++)
            {
                GUILayout.BeginHorizontal();
                for (int i = row * 3; i < row * 3 + 3; i++)
                    if (GUILayout.Button(i == job ? "<b><color=#8fe08f>" + Jobs[i] + "</color></b>" : Jobs[i])) { int pick = i; Do("Choosing", () => job = pick); }
                GUILayout.EndHorizontal();
            }
            Divider();
            if (load != null)
            {
                if (load.parts == 0) Note("No ship yet. Add a part and this checks it as you build.");
                else Row("This ship", load.mass.ToString("F1") + " t, " + load.seats + " seat" + (load.seats == 1 ? "" : "s"));
            }
            Load l = load ?? new Load();
            switch (job)
            {
                case 0: PlanSurvey(l); break;
                case 1: PlanDelivery(l); break;
                case 2: PlanCrew(l); break;
                case 3: PlanShot(l); break;
                case 4: PlanElevator(l); break;
                default: PlanRing(l); break;
            }
        }

        void PlanSurvey(Load l)
        {
            Need(l.scanners > 0, "Survey scanner, Utility tab", "");
            double min = Cfg.ScanPower <= 0 ? 999 : l.charge / Cfg.ScanPower / 60;
            Need(min >= 5, "Power: the scanner uses " + Cfg.ScanPower + " EC a second", "batteries last " + min.ToString("F0") + " min, longer with solar");
            Note("Fly along each line below " + Phys.Km(Cfg.ScanCeiling) + ". No landing needed.");
            Note("From Kerbin to low Mun orbit takes about 4,600 m/s, and about 300 m/s to come home.");
        }

        void PlanDelivery(Load l)
        {
            Need(l.cargo > 0, "Station parts in SP canisters", l.cargo.ToString("F1") + " t aboard" + (l.room > l.cargo + 0.01 ? ", room for " + l.room.ToString("F1") : ""));
            bool any = false;
            foreach (RailSite s in M.sites)
            {
                if (s.TrackDone) continue;
                any = true;
                Divider(); Row(s.name, s.body, Amber);
                Share(l, Cfg.CoreTonnes - s.core, Cfg.PowerTonnes - s.power, Cfg.RailTonnes - s.track);
            }
            if (!any)
            {
                Divider(); Row("A new station", M.sites.Count == 0 ? "choose a site first" : "yours are all built", Amber);
                Share(l, Cfg.CoreTonnes, Cfg.PowerTonnes, Cfg.RailTonnes);
            }
            Note("Land within 2.5 km of the site. From Kerbin to the Mun's surface takes about 5,200 m/s.");
        }

        /// <summary>What a station still needs, and how far this cargo goes towards it. Parts fill the core first.</summary>
        void Share(Load l, double core, double power, double track)
        {
            double left = l.cargo, all = Math.Max(0, core) + Math.Max(0, power) + Math.Max(0, track);
            string[] names = { "Station core", "Power plant", "Rail" };
            double[] need = { core, power, track };
            for (int i = 0; i < 3; i++)
            {
                if (need[i] < 0.01) { Row(names[i], "Built", Leaf); continue; }
                double give = Math.Min(left, need[i]); left -= give;
                Need(give >= need[i] - 0.01, names[i] + ": " + need[i].ToString("F1") + " t", "this trip brings " + give.ToString("F1"));
            }
            if (l.cargo > 0.01) Line(l.cargo >= all - 0.01 ? "One trip will do it." + (l.cargo > all + 0.1 ? " You have " + (l.cargo - all).ToString("F1") + " t more than you need." : "") : "That is " + Math.Ceiling(all / l.cargo - 0.001).ToString("F0") + " trips like this one.");
            else Line("Total: " + all.ToString("F1") + " t, in as many trips as you like.");
        }

        void PlanCrew(Load l)
        {
            if (!MegaScenario.Career)
            {
                Need(l.seats >= Cfg.Crew, "Seats for " + Cfg.Crew + " Kerbals", l.seats + " seat" + (l.seats == 1 ? "" : "s"));
                Note("Land within 2.5 km of a station that has all its parts, then press Commission.");
                return;
            }
            Need(l.seats >= Cfg.Crew + 1, "Seats for " + Cfg.Crew + " station workers, plus a pilot or probe core", l.seats + " seat" + (l.seats == 1 ? "" : "s"));
            Workers.Tidy();
            Row("Workers waiting", M.workers.Count == 0 ? "none" : M.workers.Count.ToString(), M.workers.Count >= Cfg.Crew ? Leaf : Rust);
            if (M.workers.Count > 0) Note(string.Join(", ", M.workers.ToArray()));
            Note("Add them to the ship in the crew list, like tourists. They cannot fly it.");
            Note("At the station they move in for good. The rest of the crew can fly home.");
        }

        void PlanShot(Load l)
        {
            Need(l.mass <= Cfg.MaxTonnes, "Up to " + Cfg.MaxTonnes + " t when it is loaded", l.mass.ToString("F1") + " t as built, less once fuel is burned");
            Note("It has to land within 2.5 km of an open station, so it needs legs or wheels.");
            Note("It rides nose first with its belly down. Pull the legs in before loading.");
            Note("The launch hall is about 16 m wide inside. Keep some fuel for a correction burn afterwards.");
        }

        void PlanElevator(Load l)
        {
            Need(l.counters > 0, "Counterweight, 30 t, for the slot in stationary orbit above the base", l.counters + " aboard");
            Note("The base itself is built from station parts in canisters, like a launch station: " + Cfg.AnchorTonnes + " t anchor, " + Cfg.GarageTonnes + " t garage, " + Cfg.ElevPowerTonnes + " t power plant. Use the Station parts check for those trips.");
            Note("The counterweight needs enough fuel to reach stationary orbit and then drift round to the base. Worlds where it works, and how high stationary orbit is:");
            string list = "";
            foreach (CelestialBody b in FlightGlobals.Bodies)
            {
                if (b.pqsController == null || Phys.IsStar(b) || Elevators.Problem(b) != null) continue;
                double s = Phys.Sync(b);
                list += (list == "" ? "" : ", ") + b.bodyName + " " + Phys.Km(s - b.Radius) + (M.bases.Exists(x => x.Body == b && x.deployed) ? " (built)" : "");
            }
            Note(list);
        }

        void PlanRing(Load l)
        {
            Need(l.rings > 0, Structure.SegmentsNeeded + " ring segments, 20 t each", l.rings + " aboard");
            foreach (Structure s in M.structures)
                if (s.kind == Structure.Ring && !s.Complete && s.Body != null)
                    Note(s.Body.bodyName + ": " + s.segments.Count + " of " + Structure.SegmentsNeeded + " welded. Match " + Phys.Km(s.radius - s.Body.Radius) + ", within 5 km.");
            foreach (CelestialBody b in FlightGlobals.Bodies)
                if (b.isHomeWorld) Note("At " + b.bodyName + ": a circular equatorial orbit between " + Phys.Km(Phys.LowestSafe(b) - b.Radius) + " and " + Phys.Km(b.Radius * 0.5) + ". The first segment sets the height.");
        }
    }
}
