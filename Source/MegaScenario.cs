using System;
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
        public int stage;                // contract steps finished
        float started, nextCheck;
        bool granted;
        Ui ui; Visuals visuals;

        public override void OnAwake() { base.OnAwake(); Instance = this; started = Time.realtimeSinceStartup; }

        void Start()
        {
            try { ui = gameObject.AddComponent<Ui>(); } catch (Exception e) { Debug.LogException(e); }
            try { visuals = gameObject.AddComponent<Visuals>(); } catch (Exception e) { Debug.LogException(e); }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (ui != null) Destroy(ui);
            if (visuals != null) Destroy(visuals);
        }

        // ---- save data ----
        public double Stat(string key) { double d; return stats.TryGetValue(key, out d) ? d : 0; }
        public void AddStat(string key, double v) { stats[key] = Stat(key) + v; }
        public void MaxStat(string key, double v) { stats[key] = Math.Max(Stat(key), v); }

        public Structure Find(string kind, CelestialBody b) { return structures.Find(s => s.kind == kind && s.body == b.bodyName); }

        public override void OnSave(ConfigNode node)
        {
            node.AddValue("stage", stage);
            ConfigNode st = node.AddNode("STATS");
            foreach (KeyValuePair<string, double> kv in stats) st.AddValue(kv.Key, kv.Value.ToString("R", CultureInfo.InvariantCulture));
            foreach (Structure s in structures) s.Save(node.AddNode(s.kind));
        }

        public override void OnLoad(ConfigNode node)
        {
            structures.Clear(); stats.Clear();
            stage = (int)Structure.Num(node, "stage");
            ConfigNode st = node.GetNode("STATS");
            if (st != null)
                foreach (string key in new[] { "maxThrow", "maxThrowAway", "elevatorUp", "elevatorDown", "ringLift", "ringSling" })
                    if (st.HasValue(key)) stats[key] = Structure.Num(st, key);
            foreach (string kind in new[] { Structure.Elevator, Structure.Ring })
                foreach (ConfigNode n in node.GetNodes(kind))
                {
                    Structure s = Structure.Load(n, kind);
                    if (s != null) structures.Add(s);
                }
        }

        // ---- progression ----
        public static bool Career { get { return HighLogic.CurrentGame != null && HighLogic.CurrentGame.Mode.ToString() == "CAREER"; } }

        public static void StageCompleted(int done)
        {
            if (Instance == null) { Debug.LogError("[Megastructures] Stage finished with no scenario loaded"); return; }
            Instance.stage = Math.Max(Instance.stage, done + 1);
            Instance.GrantParts(true);
            Instance.nextCheck = Time.realtimeSinceStartup + 5;
        }

        /// <summary>Career: parts from finished stages. Science and sandbox have no contracts, so everything.</summary>
        void GrantParts(bool announce)
        {
            if (ResearchAndDevelopment.Instance == null) return;   // sandbox: already available
            for (int i = 0; i < Stage.All.Length; i++)
            {
                if (Career && i >= stage) break;
                foreach (string name in Stage.All[i].unlocks)
                {
                    AvailablePart p = PartLoader.getPartInfoByName(name);
                    if (p == null) { Debug.LogError("[Megastructures] Part not loaded: " + name); continue; }
                    if (ResearchAndDevelopment.PartTechAvailable(p) && ResearchAndDevelopment.PartModelPurchased(p)) continue;
                    ResearchAndDevelopment.AddExperimentalPart(p);
                    if (announce && i == stage - 1) Ui.Say("Unlocked: " + p.title);
                }
            }
        }

        void Update()
        {
            if (!granted && Time.realtimeSinceStartup > started + 2)
            {
                granted = true;    // once per scene, after the tech tree has loaded
                try { GrantParts(false); } catch (Exception e) { Debug.LogException(e); }
            }
            if (!Career || HighLogic.LoadedScene != GameScenes.SPACECENTER) return;
            float now = Time.realtimeSinceStartup;
            if (now < started + 6 || now < nextCheck) return;      // give the contract system time to load
            nextCheck = now + 5;
            try { OfferNext(); } catch (Exception e) { Debug.LogException(e); nextCheck = now + 120; }
        }

        void OfferNext()
        {
            ContractSystem cs = ContractSystem.Instance;
            if (cs == null || stage >= Stage.All.Length) return;
            foreach (Contract c in cs.Contracts)
            {
                if (!(c is MegaContract)) continue;
                string s = c.ContractState.ToString();
                if (s == "Offered" || s == "Active") return;
            }
            if (stage == 0 && !HomeOrbitDone()) return;

            MegaContract.Offering = stage;
            MegaContract made;
            try
            {
                made = Contract.Generate(typeof(MegaContract), Late.E<Contract.ContractPrestige>(Stage.All[stage].prestige),
                    new System.Random().Next(), Late.E<Contract.State>("Generated")) as MegaContract;
            }
            finally { MegaContract.Offering = -1; }
            if (made == null) { Debug.LogError("[Megastructures] Could not generate the stage " + stage + " contract"); nextCheck += 60; return; }
            cs.Contracts.Add(made);
            made.EnsureOffered();
            GameEvents.Contract.onContractsListChanged.Fire();
            Ui.Say("New megastructure contract at Mission Control");
        }

        static bool HomeOrbitDone()
        {
            ProgressTracking t = ProgressTracking.Instance;
            return t != null && t.celestialBodyHome != null && t.celestialBodyHome.orbit != null && t.celestialBodyHome.orbit.IsComplete;
        }
    }
}
