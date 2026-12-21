using System;
using System.Collections.Generic;
using Contracts;
using Contracts.Agents;

namespace Megastructures
{
    /// <summary>One step of the programme. Steps run in order; some of them unlock parts.</summary>
    public class Stage
    {
        public string title, synopsis, description, done, prestige;
        public float advance, funds, science, reputation;
        public string[] goals, unlocks;

        public static readonly Stage[] All =
        {
            new Stage { title = "Magnetic attraction: prove a mass driver could work", prestige = "Trivial",
                synopsis = "Show that a lunar power plant and very fast low flying are both survivable.",
                description = "Our engineers want to fire ships off the ground with magnets. Accounting wants proof that you can land a serious power supply on a moon, and that a ship can go extremely fast near the ground without becoming a crater.",
                done = "The data is in and nobody important exploded. The mass driver is now available in the VAB and SPH.",
                advance = 30000, funds = 90000, science = 20, reputation = 12,
                goals = new[] { "moonpower", "fastlow" }, unlocks = new[] { Phys.DriverPart } },
            new Stage { title = "First throw: launch a ship from a mass driver", prestige = "Trivial",
                synopsis = "Fire a ship of at least 5 t from a mass driver, anywhere.",
                description = "Park a mass driver, charge it, park something you are fond of within a kilometre of it, and press the button. Then watch the something leave.",
                done = "It left. Spectacularly. The board would like to discuss much taller things.",
                advance = 25000, funds = 100000, science = 15, reputation = 12,
                goals = new[] { "throw5" }, unlocks = new string[0] },
            new Stage { title = "Going up: space elevator feasibility", prestige = "Significant",
                synopsis = "Park 10 t in stationary orbit and throw 10 t off another world.",
                description = "A space elevator hangs from stationary orbit. Before we order several thousand kilometres of cable, show us you can park real mass up there, and that you can move heavy cargo off another world with a mass driver.",
                done = "Cable ordered. The tether anchor and counterweight are now available.",
                advance = 60000, funds = 180000, science = 40, reputation = 20,
                goals = new[] { "stationary10", "throwoff10" }, unlocks = new[] { Phys.AnchorPart, Phys.CounterPart } },
            new Stage { title = "The penthouse button: build a space elevator", prestige = "Significant",
                synopsis = "Link an anchor to a counterweight, then ride up and back down.",
                description = "Put the counterweight in stationary orbit, land the anchor near the equator below it, and link the two. Then ride the thing. Both ways, please. Last time we forgot to ask for the second half.",
                done = "Ground floor to orbit without a rocket. This changes things.",
                advance = 100000, funds = 300000, science = 60, reputation = 30,
                goals = new[] { "elevbuilt", "elevup", "elevdown" }, unlocks = new string[0] },
            new Stage { title = "Freight and foundations: orbital ring survey", prestige = "Exceptional",
                synopsis = "Lift 100 t in total by elevator and place 30 t in low equatorial orbit.",
                description = "The next idea wraps all the way around a planet. Show us that you can handle the tonnage, and that you can hold a heavy ship in the low, round, equatorial orbit a ring would sit in.",
                done = "Survey accepted. Orbital ring segments are now available. You will need six.",
                advance = 150000, funds = 400000, science = 80, reputation = 35,
                goals = new[] { "elevtons100", "ringorbit30" }, unlocks = new[] { Phys.RingPart } },
            new Stage { title = "If you like it: complete an orbital ring", prestige = "Exceptional",
                synopsis = "Weld six segments into a ring, lift a ship to it and sling one off it.",
                description = "Six segments, one altitude, one ring. Once it closes, any ship near the equator can ride up to it, and the ring can throw ships at the rest of the solar system.",
                done = "You put a ring on it. There is nothing left to build here but history.",
                advance = 250000, funds = 1500000, science = 200, reputation = 100,
                goals = new[] { "ringbuilt", "ringlift", "ringsling" }, unlocks = new string[0] },
        };
    }

    public class MegaContract : Contract
    {
        internal static int Offering = -1;   // set only while MegaScenario is making an offer
        int stage = -1;

        public int StageIndex { get { return stage; } }
        Stage S { get { return Stage.All[Math.Max(0, Math.Min(stage, Stage.All.Length - 1))]; } }

        public MegaContract() { IgnoresWeight = true; }

        protected override bool Generate()
        {
            if (Offering < 0 || Offering >= Stage.All.Length) return false; // the stock generator does not get to pick these
            stage = Offering;
            agent = AgentList.Instance.GetSuitableAgentForContract(this);
            SetExpiry();
            expiryType = Late.E<DeadlineType>("None");
            deadlineType = Late.E<DeadlineType>("None");
            foreach (string g in S.goals) AddParameter(new MegaGoal(g), null);
            SetFunds(S.advance, S.funds, S.advance, null);
            SetScience(S.science, null);
            SetReputation(S.reputation, S.reputation / 2, null);
            return true;
        }

        /// <summary>Makes sure the contract really ends up on the offers board.</summary>
        internal void EnsureOffered()
        {
            if (ContractState.ToString() == "Offered") return;
            try { Late.Call(this, "Offer"); } catch (MissingMethodException) { }
            if (ContractState.ToString() != "Offered") SetState(Late.E<State>("Offered"));
        }

        public override bool MeetRequirements() { return stage >= 0 || Offering >= 0; }
        public override bool CanBeCancelled() { return true; }
        public override bool CanBeDeclined() { return true; }
        protected override string GetHashString() { return "Megastructures" + stage + "_" + MissionSeed; }
        protected override string GetTitle() { return S.title; }
        protected override string GetSynopsys() { return S.synopsis; }
        protected override string GetDescription() { return S.description; }
        protected override string MessageCompleted() { return S.done; }
        protected override void OnSave(ConfigNode node) { node.AddValue("megaStage", stage); }
        protected override void OnLoad(ConfigNode node) { stage = (int)Structure.Num(node, "megaStage"); }
        protected override void OnCompleted()
        {
            base.OnCompleted();
            MegaScenario.StageCompleted(stage);
        }
    }

    public class MegaGoal : ContractParameter
    {
        string goal = "";
        float next;
        public MegaGoal() { }
        public MegaGoal(string goal) { this.goal = goal; }
        protected override string GetHashString() { return "MegaGoal_" + goal; }
        protected override string GetTitle() { return Goals.Title(goal); }
        protected override void OnSave(ConfigNode node) { node.AddValue("goal", goal); }
        protected override void OnLoad(ConfigNode node) { goal = node.GetValue("goal") ?? ""; }
        protected override void OnUpdate()
        {
            if (State.ToString() != "Incomplete" || UnityEngine.Time.realtimeSinceStartup < next) return;
            next = UnityEngine.Time.realtimeSinceStartup + 0.5f;
            if (Goals.Met(goal)) SetComplete();
        }
    }

    public static class Goals
    {
        public static string Title(string g)
        {
            switch (g)
            {
                case "moonpower": return "Land a ship with 2,000 stored electric charge on a moon of the home world";
                case "fastlow": return "Reach 800 m/s surface speed below 12 km at the home world";
                case "throw5": return "Fire a ship of 5 t or more from a mass driver";
                case "stationary10": return "Put 10 t in stationary equatorial orbit of the home world";
                case "throwoff10": return "Fire a ship of 10 t or more from a mass driver on another world";
                case "elevbuilt": return "Link a tether anchor to a counterweight";
                case "elevup": return "Ride a space elevator up";
                case "elevdown": return "Ride a space elevator down";
                case "elevtons100": return "Lift 100 t in total by space elevator";
                case "ringorbit30": return "Put 30 t in a circular equatorial orbit low enough for a ring";
                case "ringbuilt": return "Weld six ring segments into a complete orbital ring";
                case "ringlift": return "Lift a ship from the ground to the ring";
                case "ringsling": return "Sling a ship from the ring at 500 m/s or more";
            }
            return g;
        }

        public static bool Met(string g)
        {
            MegaScenario m = MegaScenario.Instance;
            if (m == null) return false;
            switch (g)
            {
                case "throw5": return m.Stat("maxThrow") >= 5;
                case "throwoff10": return m.Stat("maxThrowAway") >= 10;
                case "elevbuilt": return m.structures.Exists(s => s.kind == Structure.Elevator);
                case "elevup": return m.Stat("elevatorUp") > 0;
                case "elevdown": return m.Stat("elevatorDown") > 0;
                case "elevtons100": return m.Stat("elevatorUp") >= 100;
                case "ringbuilt": return m.structures.Exists(s => s.kind == Structure.Ring && s.Complete);
                case "ringlift": return m.Stat("ringLift") > 0;
                case "ringsling": return m.Stat("ringSling") >= 500;
            }
            if (!HighLogic.LoadedSceneIsFlight) return false;
            Vessel v = FlightGlobals.ActiveVessel;
            if (v == null || !v.loaded || v.isEVA) return false;
            CelestialBody b = v.mainBody;
            switch (g)
            {
                case "moonpower":
                    return v.LandedOrSplashed && !b.isHomeWorld && b.referenceBody != null && b.referenceBody.isHomeWorld && Phys.Charge(v) >= 2000;
                case "fastlow": return b.isHomeWorld && v.altitude < 12000 && v.srfSpeed >= 800;
                case "stationary10": return b.isHomeWorld && Phys.IsStationary(v) && v.GetTotalMass() >= 10;
                case "ringorbit30": return v.GetTotalMass() >= 30 && Phys.RingOrbitProblem(v, null) == null;
            }
            return false;
        }
    }
}
