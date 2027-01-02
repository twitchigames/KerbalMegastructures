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
        /// <summary>
        /// A side step is not part of the chain: it is offered once its chain step is done, alongside the next one,
        /// and nothing waits for it. -1 for chain steps.
        /// </summary>
        public int after = -1;
        public bool Side { get { return after >= 0; } }
        public const int TowerSite = 0, TowerBuild = 1, TowerRide = 2, Survey = 3, Station = 4, FirstThrow = 5, ElevStudy = 6, ElevBase = 7, ElevCable = 8, ElevRide = 9, RingStudy = 10, Ring = 11;
        /// <summary>Steps in the chain. Side steps come after them in the list.</summary>
        public const int Chain = 12;
        public const int TowerCrook = 12;
        /// <summary>The very first contract: map the ground around the Space Center from orbit. It finds the alloy.</summary>
        public const int Prospect = 13;
        /// <summary>The skyhook, between the first throw and the elevator: the cable's test before the big one.</summary>
        public const int HookHub = 14, HookCable = 15, HookRide = 16;
        /// <summary>Offered whenever a skyhook's hub has sunk too far, as often as it does.</summary>
        public const int HookBoost = 17;
        /// <summary>Side step after the skyhook ride, once the tower has its launch rail: a second hook that catches ships off the rail.</summary>
        public const int HookRail = 18;
        /// <summary>The Minmus line, opened by coming home from Minmus: survey, deliver and crew a launch station there, which grows magnets.</summary>
        public const int MagnetSurvey = 19, MagnetWorks = 20, MagnetCrew = 21;
        /// <summary>The launch loop line, opened once the magnet works is crewed: choose a line, build both stations, fill the rotor and spin it up.</summary>
        public const int LoopSite = 22, LoopEnds = 23, LoopSpin = 24, LoopRide = 25;

        /// <summary>
        /// Contract lines. Each runs at its own pace, one contract out at a time, and opens with a trip or with
        /// another line's step: the tower once in orbit, the Mun once home from the Mun, the ring after the elevator,
        /// the crook after the tower. Lines overlap.
        /// </summary>
        public static readonly int[][] Lines = {
            new[] { Prospect, TowerSite, TowerBuild, TowerRide },
            new[] { Survey, Station, FirstThrow, HookHub, HookCable, HookRide, ElevStudy, ElevBase, ElevCable, ElevRide },
            new[] { RingStudy, Ring },
            new[] { TowerCrook },
            new[] { HookBoost },
            new[] { HookRail },
            new[] { MagnetSurvey, MagnetWorks, MagnetCrew },
            new[] { LoopSite, LoopEnds, LoopSpin, LoopRide } };
        public const int TowerLine = 0, MunLine = 1, RingLine = 2, CrookLine = 3, BoostLine = 4, RailHookLine = 5, MinmusLine = 6, LoopLine = 7;

        public static int LineOf(int step) { for (int l = 0; l < Lines.Length; l++) if (Array.IndexOf(Lines[l], step) >= 0) return l; return -1; }

        /// <summary>The step before this one in its line, or -1 for a line's first.</summary>
        public static int Before(int step) { int l = LineOf(step); if (l < 0) return -1; int i = Array.IndexOf(Lines[l], step); return i > 0 ? Lines[l][i - 1] : -1; }

        public static readonly Stage[] All =
        {
            new Stage { title = "Tall order: choose a space tower site", prestige = "Trivial",
                synopsis = "Prospectors have found a super alloy near the Space Center. Build a 20 km tower on one of the three deposits.",
                description = "Now that you have reached orbit, the prospectors have news: deposits of a super alloy, light and absurdly strong, at three places a short flight from the Space Center. The engineers point out that most of the trouble getting to orbit was the first 20 kilometres of air, and that a lattice of this stuff could simply stand over it. Build the tower right on a deposit, so the alloy never has to travel far, put a pad on top, and launch from up there. The three deposits are marked in the Megastructures window. A deposit on high ground needs less tower.",
                done = "Site chosen. Station parts canisters are now available: you will need a lot of them.",
                advance = 8000, funds = 30000, science = 10, reputation = 5,
                goals = new[] { "towersite" }, unlocks = new[] { Phys.BigCanister, Phys.SmallCanister } },
            new Stage { title = "Up and up: build the space tower", prestige = "Significant",
                synopsis = "Deliver station parts to the tower site: the foot, the power plant, then the tower itself, a little taller with every load.",
                description = "Load station parts into canisters, fly or drive them to the tower site and unload inside the circle. The foot goes in first, then the power plant, then the lattice, which rises with every delivery until its top deck reaches 20 kilometres. Planes, rovers and suborbital hops all count. Nobody said it would be quick.",
                done = "The top deck is at 20 km and the lift is running. Mind the step.",
                advance = 40000, funds = 160000, science = 25, reputation = 20,
                goals = new[] { "towerfoot", "towerpower", "towerbuilt" }, unlocks = new string[0] },
            new Stage { title = "Top floor: launch from the tower", prestige = "Significant",
                synopsis = "Launch from the tower in the VAB (or load a rocket at its foot), ride the lift to the pad, then launch from there into orbit.",
                description = "Get a rocket onto the tower's lift and ride it to the top. The easy way: in the VAB, press Launch from the tower in the tower's box in the Megastructures window, then launch as usual, and the rocket starts on the lift at the foot. You can also drive or fly one to the foot and load it there. At the top the pad's clamps hold it until its engines can lift it. From there it is only the last 50 km to space, through air a few percent as thick as at the bottom.",
                done = "Orbit, from the top of a tower. The engineers are already talking about the Mun.",
                advance = 30000, funds = 140000, science = 30, reputation = 20,
                goals = new[] { "towerup", "towerorbit" }, unlocks = new string[0] },
            new Stage { title = "Wall to wall: survey launch sites on the Mun", prestige = "Trivial",
                synopsis = "Map the Mun's near side around the point under Kerbin, scan three rail lines there up close, then pick one.",
                description = "Now that you have been to the Mun and, against several forecasts, come back, the engineers have a proposal. Build a station on the Mun, run a rail across a crater floor, curve it up the east wall, and throw ships off the rim. There is one condition. The elevator we will want later needs Munar cable, and the best cable only grows on the near side, close to the equator, where Kerbin hangs straight overhead. So the station goes there: within 15 degrees of the point directly under Kerbin. As luck would have it, a rail there pointing east throws ships backwards along the Mun's orbit, and they fall towards home, which is exactly where the cable will need to go. We are lending you a survey scanner. Bolt it to a ship and switch it on in orbit to map the near side: about half of that patch will do, and time warp is fine. The likeliest lines are then marked. Fly along each, low enough for a good look, and choose your favourite.",
                done = "Site confirmed. Keep the scanner. Station parts and the canisters to carry them are now available.",
                advance = 25000, funds = 70000, science = 25, reputation = 10,
                goals = new[] { "mapmun", "survey3", "sitechosen" }, unlocks = new[] { Phys.ScannerPart, Phys.BigCanister, Phys.SmallCanister } },
            new Stage { title = "Some assembly required: deliver the station", prestige = "Significant",
                synopsis = "Land 20 t of station parts at the site: the core, the power plant and the rail.",
                description = "Every great railway starts with a shed. Load station parts into canisters, land inside the circle around the site, and unload. Parts go to the core first, then the power plant, then the rail, which climbs the wall section by section as they arrive. Take as many trips as you like, and please do not land on the rail.",
                done = "The rail reaches the rim. Nobody has said what happens after the rim.",
                advance = 80000, funds = 300000, science = 35, reputation = 35, goals = new[] { "core", "power", "track" }, unlocks = new string[0] },
            new Stage { title = "First throw: crew the station and test the rail", prestige = "Significant",
                synopsis = "Fly two station workers to the station to live there, then fire a ship off the rim.",
                description = "Two station workers have signed up to run the place. They are not pilots, they are not scientists, and they are definitely not coming back. Fly them to the site as passengers, land inside the circle and commission the station, and they will move in. Then load a ship onto the sled and press the big button. Any ship parked nearby will do. It does not have to be one you like.",
                done = "It left. Spectacularly. The mass driver is open, and there is now a portable version for places without a convenient wall.",
                advance = 50000, funds = 200000, science = 40, reputation = 25, goals = new[] { "crewed", "railshot" }, unlocks = new[] { Phys.DriverPart } },
            new Stage { title = "Going up: space elevator feasibility", prestige = "Significant",
                synopsis = "Park 10 t in stationary orbit, fire 10 t off another world, and choose a base on the equator.",
                description = "A space elevator hangs from stationary orbit. Before we order several thousand kilometres of cable, show us you can park real mass up there, and that you can move heavy cargo off another world with a mass driver. Then pick somewhere flat on the equator for the ground floor. Our surveyors have marked a few spots in the Megastructures window.",
                done = "Cable ordered from the Mun station. The counterweight and cable casks are now available, and the base site is marked.",
                advance = 60000, funds = 180000, science = 40, reputation = 20,
                goals = new[] { "stationary10", "throwoff10", "elevsite" }, unlocks = new[] { Phys.CounterPart, Phys.CablePart, Phys.CablePart + "2", Phys.CablePart + "3" } },
            new Stage { title = "Ground floor: deliver the elevator base", prestige = "Significant",
                synopsis = "Land 20 t of station parts at the base: the anchor, the climber garage and the power plant.",
                description = "The cable has to be tied to something heavy. Bring station parts in canisters, land inside the circle round the base and unload. The anchor goes in first, then the garage the climber parks in, then the power plant that drives it.",
                done = "The anchor is set, the garage is up, the lights are on. Now we need something to hang from.",
                advance = 80000, funds = 280000, science = 35, reputation = 30,
                goals = new[] { "elevanchor", "elevgarage", "elevpower" }, unlocks = new string[0] },
            new Stage { title = "Hang the cable: place the counterweight", prestige = "Significant",
                synopsis = "Wind 10 t of Munar cable onto a counterweight, fly it into the slot above the base, then lower the cable.",
                description = "The counterweight carries the cable, and the cable can only be spun in the Mun's low gravity. Fill cable casks at the Mun launch station, fire them off the rail into Kerbin orbit, and catch them with the counterweight, or with a ship that docks to it. Wind the cable on, then park the counterweight in stationary orbit right over the base, inside the marked slot, and let the cable down. Getting there is the hard part: match the altitude, then drift round to the right longitude. The slot is marked on the map.",
                done = "Ribbon from the ground to the sky. Engineers report the view from the garage roof is now mostly cable.",
                advance = 100000, funds = 300000, science = 50, reputation = 30,
                goals = new[] { "elevcable", "elevbuilt" }, unlocks = new string[0] },
            new Stage { title = "The penthouse button: crew the elevator and ride it", prestige = "Significant",
                synopsis = "Fly two climber operators to the base, then ride up the cable and back down.",
                description = "Two climber operators have signed up. Like the station workers, they live on site for good. Fly them in as passengers and commission the base. Then ride the thing. Both ways, please. Last time we forgot to ask for the second half.",
                done = "Ground floor to orbit without a rocket. This changes things.",
                advance = 100000, funds = 300000, science = 60, reputation = 30,
                goals = new[] { "elevcrewed", "elevup", "elevdown" }, unlocks = new string[0] },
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

            // ---- side steps ----
            new Stage { title = "Fast track: the tower's launch rail", prestige = "Significant", after = TowerRide,
                synopsis = "Deliver station parts for a launch rail up the tower's east face that swings out at the top, then throw a ship off it into orbit.",
                description = "The pad works, but everything on it starts at a standstill. The engineers' upgrade: a rail straight up the east face of the tower that swings out in a long curve near the top. A sled pushes the ship up the whole 20 kilometres and lets go at the top, climbing hard and heading east at up to 1,200 m/s. The push is gentle because it is long. Bring the parts to the tower as before.",
                done = "The launch rail is open. Ships now leave the top of the tower already moving. Please keep arms and solar panels inside the sled.",
                advance = 40000, funds = 180000, science = 30, reputation = 20,
                goals = new[] { "crookbuilt", "crookorbit" }, unlocks = new string[0] },

            // ---- the first contract, first in the tower line ----
            new Stage { title = "Prospecting: map the ground around the Space Center", prestige = "Trivial",
                synopsis = "Reach orbit with the survey scanner and map the ground within 150 km of the Space Center.",
                description = "The company's geologists are sure there is something worth having under the hills around the Space Center, and equally sure they will not find it on foot. They would like a look from above. We are lending you a survey scanner (Utility tab in the VAB). Put it on any rocket that can reach orbit, switch it on, and let it sweep the land around the Space Center: about half of it will do, and time warp is fine. Pass over it a few times; an orbit that is not quite over the equator covers more.",
                done = "The scans show three deposits of something nobody can quite name: light, cold and absurdly strong. The engineers have stopped laughing at the geologists.",
                advance = 8000, funds = 30000, science = 15, reputation = 5,
                goals = new[] { "mapksc" }, unlocks = new[] { Phys.ScannerPart } },

            // ---- the skyhook, in the Mun line after the first throw ----
            new Stage { title = "Hanging by a thread: build a skyhook hub", prestige = "Significant",
                synopsis = "Plan a skyhook over your space tower, then unload " + (Cfg.HookCoreTonnes + Cfg.HookPowerTonnes + Cfg.HookReelTonnes) + " t of station parts in its slot: the core, the power plant and the reel.",
                description = "Before we hang several thousand kilometres of cable off the sky, the engineers want to try a short one. A skyhook is a hub in low orbit with a cable that turns like the spoke of a wheel rolling along the orbit. At the bottom of each turn the tip comes down to the top of the space tower moving with the ground, so a ship waiting on the pad can simply be picked up; half a turn later it is at the top, going faster than anything we have launched. Plan it in the Megastructures window, over your tower. The hub's slot is a circular orbit over the equator about 220 km up. Fly station parts into it and unload them there. Where in the orbit does not matter.",
                done = "The hub is up. It looks like a very expensive bobbin. Cable casks are now available.",
                advance = 60000, funds = 220000, science = 35, reputation = 25,
                goals = new[] { "hookplan", "hookhub" }, unlocks = new[] { Phys.CablePart, Phys.CablePart + "2", Phys.CablePart + "3" } },
            new Stage { title = "Paying out: reel down the skyhook cable", prestige = "Significant",
                synopsis = "Bring " + Cfg.HookCableTonnes + " t of Munar cable to the hub in cable casks, then lower the tip and spin it up.",
                description = "The hub needs cable, and the cable comes from the Mun. Fill cable casks at the Mun station and carry them up, or fire them off the rail towards Kerbin and catch them in the slot, then unload them at the hub. When the reel is full, let the cable down and spin it up. It takes a couple of hours; you need not wait around.",
                done = "The tip now brushes the top of the tower on every pass. The tower crew have started ducking.",
                advance = 60000, funds = 220000, science = 40, reputation = 25,
                goals = new[] { "hookcable", "hookspun" }, unlocks = new string[0] },
            new Stage { title = "Catch a ride: up the skyhook from the tower top", prestige = "Significant",
                synopsis = "Ride the tower lift to the pad, let the skyhook's tip take the ship, then let go of it.",
                description = "Ride the lift to the top of the tower and wait on the pad. As the tip comes down it all but stops overhead, and its grapple pulls the ship in, like docking. Then you are on the hook. Let go whenever you like: early for a low orbit, at the top of the turn for something a great deal faster.",
                done = "From the top of a tower to the far side of orbit, on a piece of string. The elevator people are taking notes.",
                advance = 60000, funds = 240000, science = 50, reputation = 30,
                goals = new[] { "hookcatch", "hookrelease" }, unlocks = new string[0] },
            new Stage { title = "Keep it up: boost the skyhook", prestige = "Trivial",
                synopsis = "Unload propellant at the skyhook's hub to raise it back to its height.",
                description = "Every ship the skyhook throws takes some of its speed, and the hub sinks a little. It has sunk far enough that the tip will soon hit the tower. Fly propellant into the hub's slot, liquid fuel, oxidiser or monopropellant, and unload it there; the hub's engines will raise it back up.",
                done = "Back up where it belongs. The tower crew have stopped ducking, for now.",
                advance = 10000, funds = 60000, science = 5, reputation = 5,
                goals = new[] { "hookboost" }, unlocks = new string[0] },
            new Stage { title = "Hand off: a skyhook for the launch rail", prestige = "Significant", after = HookRide,
                synopsis = "Plan a second skyhook in the first one's orbit, build its hub, cable and spin, then catch a ship thrown up off the tower's launch rail.",
                description = "The tower hook picks ships off the pad, standing still, and has to give them every metre a second it throws them with. The launch rail has already given a ship a good part of that by the time it lets go. A second hook, in the same orbit as the first and half an orbit behind it, can come down to meet ships at the top of their arc off the rail, moving level and as fast as they are. It needs a shorter cable, and every catch costs its hub less. Plan it in the Megastructures window, build it like the first, then load a ship onto the launch rail and fire for the catch: the rail picks the speed and the moment.",
                done = "Rail to hook without touching an engine. The tower crew have asked whether anything still needs a rocket.",
                advance = 50000, funds = 200000, science = 40, reputation = 25,
                goals = new[] { "railhookhub", "railhookspun", "railcatch" }, unlocks = new string[0] },

            // ---- the Minmus line: the magnet works ----
            new Stage { title = "Pole position: survey a magnet works on Minmus", prestige = "Significant",
                synopsis = "Map Minmus from orbit, scan three rail lines up close, then pick one for a launch station.",
                description = "Now that you have been to Minmus and back, the engineers would like to know why every compass on the ship pointed at it the whole way. The answer is in the ice: Minmus grows magnet crystal, slowly, the way the Mun grows cable. A launch station there would farm it, and its rail could fire it home. The launch loop we are dreaming of will need hundreds of tonnes. Take the survey scanner to Minmus, map about half of it from orbit, then fly low along the lines it marks and choose a site. Minmus is kind to rails: it is flat, and it barely pulls.",
                done = "Site chosen. The flats have never looked so useful.",
                advance = 30000, funds = 90000, science = 30, reputation = 10,
                goals = new[] { "mapminmus", "minmussurvey3", "minmussite" }, unlocks = new[] { Phys.ScannerPart, Phys.BigCanister, Phys.SmallCanister } },
            new Stage { title = "Attractive offer: deliver the magnet works", prestige = "Significant",
                synopsis = "Land " + (Cfg.CoreTonnes + Cfg.PowerTonnes + Cfg.RailTonnes) + " t of station parts at the Minmus site: the core, the power plant and the rail.",
                description = "Same shed, different moon. Load station parts into canisters, land inside the circle around the Minmus site and unload: the core first, then the power plant, then the rail. Landing on Minmus is gentle; stopping on it can take a while.",
                done = "The works is built. Magnet casks are now available: cable casks would only stick to each other.",
                advance = 70000, funds = 260000, science = 35, reputation = 30,
                goals = new[] { "minmuscore", "minmuspower", "minmustrack" }, unlocks = new[] { Phys.MagnetPart, Phys.MagnetPart + "2", Phys.MagnetPart + "3" } },
            new Stage { title = "Pull together: crew the works and make magnets", prestige = "Significant",
                synopsis = "Fly two station workers to the magnet works to live there, then load its first magnets into a magnet cask.",
                description = "Two more station workers have signed up, on the condition that they are issued plastic cutlery. Fly them to Minmus as passengers, land inside the circle and commission the works, and they will move in and start growing magnets. When there is some in store, land a ship with a magnet cask and load it. Where the magnets go next is a question for the launch loop.",
                done = "The first magnets are in a cask. Every loose bolt within a kilometre is now in the cask too.",
                advance = 50000, funds = 200000, science = 40, reputation = 25,
                goals = new[] { "minmuscrewed", "magnetsloaded" }, unlocks = new string[0] },

            // ---- the launch loop ----
            new Stage { title = "Loop the loop: choose a line for a launch loop", prestige = "Significant",
                synopsis = "Choose a line on the equator for a launch loop, its west station within " + Phys.Km(Loops.FromKsc) + " of the Space Center.",
                description = "With magnets coming off Minmus, the engineers can finally build the thing they keep sketching on napkins. A launch loop is an iron belt, a rotor, racing round inside a sheath faster than it would need to orbit. Spun up, it pushes its own sheath up into the sky and holds it there. A ramp climbs from a station on the ground to a track above the air; ships ride up the ramp, the rotor grabs them at the top and throws them to orbit at a comfortable three gees. It runs east along the equator, starting close to home. Pick the line in the Megastructures window.",
                done = "Line chosen. Survey pegs now run two hundred kilometres east, most of them into the sea.",
                advance = 40000, funds = 120000, science = 30, reputation = 15,
                goals = new[] { "looplinechosen" }, unlocks = new string[0] },
            new Stage { title = "Two ends make a loop: build both end stations", prestige = "Significant",
                synopsis = "Deliver " + (Cfg.LoopWestTonnes + Cfg.LoopPowerTonnes) + " t of station parts to the west station and " + Cfg.LoopEastTonnes + " t to the east station.",
                description = "The west station is where ships board and where the ramp starts: the sled hall, the ramp's foot and a power plant. The east station, at the far end of the line, turns the rotor round and sends it back. Bring station parts in canisters to each and unload them inside the circle. If the east end is out at sea, it floats; land beside it.",
                done = "Both ends stand. Between them lies a very long, very flat, very expensive hose.",
                advance = 90000, funds = 320000, science = 40, reputation = 30,
                goals = new[] { "loopwest", "looppower", "loopeast" }, unlocks = new string[0] },
            new Stage { title = "Spin cycle: fill the rotor and spin it up", prestige = "Exceptional",
                synopsis = "Unload " + Cfg.LoopMagnets + " t of Minmus magnets into the rotor at either station, then spin it up until the track stands above the air.",
                description = "The rotor is made of Minmus magnets, and a lot of them. Fire casks off a Minmus station, dock with them in orbit, bring them down and unload them at either end. When the rotor is full, spin it up. It takes a few hours to come up to speed, and as it does the whole track lifts off the ground and climbs into the sky. You do not have to watch, but you will want to.",
                done = "The track stands above the air. Somewhere under it, the fish are confused.",
                advance = 120000, funds = 450000, science = 60, reputation = 40,
                goals = new[] { "looprotor", "loopup" }, unlocks = new string[0] },
            new Stage { title = "Round trip: ride the loop into orbit", prestige = "Exceptional",
                synopsis = "Board the sled at the west station, ride up the ramp, let the rotor throw you along the top, and let go into orbit.",
                description = "Land any ship at the west station and board the sled. It climbs the ramp to the track above the air, and at the crest the rotor takes it and throws it east at three gees. Let go when you are fast enough: the window shows the orbit you would get. Let go a little early and you will need your engines; a little late and you will need them more.",
                done = "Orbit without burning a drop. The rocket engineers have taken up gardening.",
                advance = 100000, funds = 400000, science = 80, reputation = 50,
                goals = new[] { "loopride", "looporbit" }, unlocks = new string[0] },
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
            EnsureAgent();
            if (agent == null) agent = AgentList.Instance.GetSuitableAgentForContract(this);
            SetExpiry();
            expiryType = Late.E<DeadlineType>("None");
            deadlineType = Late.E<DeadlineType>("None");
            foreach (string g in S.goals) AddParameter(new MegaGoal(g), null);
            SetFunds(S.advance, S.funds, S.advance, null);
            SetScience(S.science, null);
            SetReputation(S.reputation, S.reputation / 2, null);
            return true;
        }

        public const string Agency = "Kerbal Megastructures";

        /// <summary>Puts our own agency on the contract, including ones an earlier version gave to somebody else.</summary>
        internal bool EnsureAgent()
        {
            Agent ours = AgentList.Instance == null ? null : AgentList.Instance.GetAgent(Agency);
            if (ours == null || agent == ours) return false;
            agent = ours; return true;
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
        /// <summary>
        /// Contracts from older versions, where the steps were numbered differently. Most are renumbered.
        /// The old single deliveries, and anything from 0.1, are withdrawn and the right contract offered afresh.
        /// </summary>
        public bool Outdated { get; private set; }
        const int Plan = 9;      // alpha: saves are not kept compatible. A contract from an older plan is withdrawn and the right one offered afresh.
        protected override void OnSave(ConfigNode node)
        {
            node.AddValue("step", stage); node.AddValue("plan", Plan);
        }
        protected override void OnLoad(ConfigNode node)
        {
            stage = (int)Structure.Num(node, "step");
            Outdated = (int)Structure.Num(node, "plan") != Plan;
        }
        protected override void OnCompleted()
        {
            base.OnCompleted();
            // An old contract still uses the old numbering, so it must not move progress on. It is replaced at the Space Center.
            if (Outdated) { UnityEngine.Debug.Log("[Megastructures] Old-style contract completed; progress left where it is"); return; }
            MegaScenario.StageCompleted(stage);
        }
    }

    /// <summary>
    /// One goal. Goals that count things only count what happens after the contract was offered, so a reset,
    /// or a second station, never finishes a contract by itself.
    /// </summary>
    public class MegaGoal : ContractParameter
    {
        string goal = "";
        double start;      // the counter when the contract was made
        float next;
        public MegaGoal() { }
        public MegaGoal(string goal)
        {
            this.goal = goal;
            string key; double need;
            if (Goals.Counts(goal, out key, out need) && MegaScenario.Instance != null) start = MegaScenario.Instance.Stat(key);
        }
        protected override string GetHashString() { return "MegaGoal_" + goal; }
        protected override string GetTitle() { return Goals.Title(goal); }
        protected override void OnSave(ConfigNode node) { node.AddValue("goal", goal); node.AddValue("start", start.ToString("R", System.Globalization.CultureInfo.InvariantCulture)); }
        protected override void OnLoad(ConfigNode node) { goal = node.GetValue("goal") ?? ""; start = Structure.Num(node, "start"); }
        protected override void OnUpdate()
        {
            if (State.ToString() != "Incomplete" || UnityEngine.Time.realtimeSinceStartup < next) return;
            next = UnityEngine.Time.realtimeSinceStartup + 0.5f;
            if (Goals.Met(goal, start)) SetComplete();
        }
    }

    public static class Goals
    {
        public static string Title(string g)
        {
            switch (g)
            {
                case "towersite": return "Choose a space tower site in the Megastructures window";
                case "towerfoot": return "Unload " + Cfg.TowerFootTonnes + " t of station parts for the tower's foot";
                case "towerpower": return "Unload " + Cfg.TowerPowerTonnes + " t of station parts for its power plant";
                case "towerbuilt": return "Deliver the rest of the tower, until its top deck reaches " + Phys.Km(Cfg.TowerTop);
                case "towerup": return "Ride the tower lift to the pad on top";
                case "towerorbit": return "Launch from the tower pad into orbit";
                case "crookbuilt": return "Unload " + Cfg.CrookTonnes + " t of station parts at the tower for the launch rail";
                case "crookorbit": return "Throw a ship off the launch rail, then reach orbit";
                case "mapksc": return "Map " + (Cfg.MapNeed * 100).ToString("F0") + "% of the ground within 150 km of the Space Center, from orbit, with the survey scanner";
                case "mapmun": return "Map " + (Cfg.MapNeed * 100).ToString("F0") + "% of the Mun's near side within " + Survey.NearSide + "° of the point under Kerbin, from orbit, with the survey scanner";
                case "survey3": return "Map three possible launch sites up close with a survey scanner";
                case "sitechosen": return "Choose a launch site within " + Survey.NearSide + "° of the point under Kerbin, in the Megastructures window";
                case "core": return "Unload " + Cfg.CoreTonnes + " t of station parts for the core";
                case "power": return "Unload " + Cfg.PowerTonnes + " t of station parts for the power plant";
                case "track": return "Unload " + Cfg.RailTonnes + " t of station parts for the rail";
                case "crewed": return "Commission the station: fly " + Cfg.Crew + " station workers there to move in";
                case "railshot": return "Fire a ship off the end of the rail";
                case "stationary10": return "Put 10 t in stationary equatorial orbit of the home world";
                case "throwoff10": return "Fire a ship of 10 t or more from a mass driver on another world";
                case "elevsite": return "Choose an elevator base in the Megastructures window";
                case "elevanchor": return "Unload " + Cfg.AnchorTonnes + " t of station parts for the cable anchor";
                case "elevgarage": return "Unload " + Cfg.GarageTonnes + " t of station parts for the climber garage";
                case "elevpower": return "Unload " + Cfg.ElevPowerTonnes + " t of station parts for the power plant";
                case "elevcable": return "Wind " + Cfg.CableTonnes + " t of Munar cable onto a counterweight: fill casks at the Mun station, fire them into Kerbin orbit and catch them";
                case "elevbuilt": return "Park a counterweight in the slot over the base and lower the cable";
                case "elevcrewed": return "Commission the elevator: fly " + Cfg.Crew + " climber operators there to move in";
                case "elevup": return "Ride a space elevator up";
                case "elevdown": return "Ride a space elevator down";
                case "elevtons100": return "Lift 100 t in total by space elevator";
                case "ringorbit30": return "Put 30 t in a circular equatorial orbit low enough for a ring";
                case "ringbuilt": return "Weld six ring segments into a complete orbital ring";
                case "ringlift": return "Lift a ship from the ground to the ring";
                case "ringsling": return "Sling a ship from the ring at 500 m/s or more";
                case "hookplan": return "Plan a skyhook over your space tower in the Megastructures window";
                case "hookhub": return "Unload " + (Cfg.HookCoreTonnes + Cfg.HookPowerTonnes + Cfg.HookReelTonnes) + " t of station parts in the hub's slot";
                case "hookcable": return "Unload " + Cfg.HookCableTonnes + " t of Munar cable at the hub";
                case "hookspun": return "Lower the tip and spin the skyhook up";
                case "hookcatch": return "Wait on the tower pad and let the skyhook's tip catch the ship";
                case "hookrelease": return "Let go of the skyhook";
                case "hookboost": return "Raise the skyhook's hub back to its height with propellant";
                case "railhookhub": return "Plan a rail skyhook and unload " + (Cfg.HookCoreTonnes + Cfg.HookPowerTonnes + Cfg.HookReelTonnes) + " t of station parts in its slot";
                case "railhookspun": return "Wind on its cable, lower the tip and spin it up";
                case "railcatch": return "Fire a ship off the launch rail for the catch, and let the rail skyhook take it";
                case "mapminmus": return "Map " + (Cfg.MapNeed * 100).ToString("F0") + "% of Minmus from orbit with the survey scanner";
                case "minmussurvey3": return "Map three possible launch sites on Minmus up close with a survey scanner";
                case "minmussite": return "Choose a launch site on Minmus in the Megastructures window";
                case "minmuscore": return "Unload " + Cfg.CoreTonnes + " t of station parts for the core";
                case "minmuspower": return "Unload " + Cfg.PowerTonnes + " t of station parts for the power plant";
                case "minmustrack": return "Unload " + Cfg.RailTonnes + " t of station parts for the rail";
                case "minmuscrewed": return "Commission the magnet works: fly " + Cfg.Crew + " station workers there to move in";
                case "magnetsloaded": return "Load magnets from the works into a magnet cask";
                case "looplinechosen": return "Choose a launch loop line in the Megastructures window";
                case "loopwest": return "Unload " + Cfg.LoopWestTonnes + " t of station parts at the west station";
                case "looppower": return "Unload " + Cfg.LoopPowerTonnes + " t more there for its power plant";
                case "loopeast": return "Unload " + Cfg.LoopEastTonnes + " t of station parts at the east station";
                case "looprotor": return "Unload " + Cfg.LoopMagnets + " t of Minmus magnets into the rotor";
                case "loopup": return "Spin the rotor up until the track stands above the air";
                case "loopride": return "Ride a ship off the launch loop";
                case "looporbit": return "Let go of the loop into an orbit";
            }
            return g;
        }

        /// <summary>Goals met by counting events, and the counter for each. Counters only ever go up.</summary>
        public static bool Counts(string g, out string key, out double need)
        {
            need = 1;
            switch (g)
            {
                case "towersite": key = "towerSitesChosen"; return true;
                case "towerfoot": key = "towerFeet"; return true;
                case "towerpower": key = "towerPowers"; return true;
                case "towerbuilt": key = "towersBuilt"; return true;
                case "towerup": key = "towerRidesUp"; return true;
                case "towerorbit": key = "towerOrbits"; return true;
                case "crookbuilt": key = "crooksBuilt"; return true;
                case "crookorbit": key = "crookOrbits"; return true;
                case "survey3": key = "linesMapped"; need = 3; return true;
                case "sitechosen": key = "sitesChosen"; return true;
                case "core": key = "coresBuilt"; return true;
                case "power": key = "powerBuilt"; return true;
                case "track": key = "railsBuilt"; return true;
                case "crewed": key = "stationsOpened"; return true;
                case "railshot": key = "railShots"; return true;
                case "throwoff10": key = "heavyThrowsAway"; return true;
                case "elevsite": key = "elevSitesChosen"; return true;
                case "elevanchor": key = "elevAnchors"; return true;
                case "elevgarage": key = "elevGarages"; return true;
                case "elevpower": key = "elevPowers"; return true;
                case "elevcrewed": key = "elevatorsOpened"; return true;
                case "elevcable": key = "cableDelivered"; need = Cfg.CableTonnes; return true;
                case "elevbuilt": key = "elevatorsBuilt"; return true;
                case "elevup": key = "elevatorRidesUp"; return true;
                case "elevdown": key = "elevatorRidesDown"; return true;
                case "elevtons100": key = "elevatorUp"; need = 100; return true;
                case "ringbuilt": key = "ringsBuilt"; return true;
                case "ringlift": key = "ringLifts"; return true;
                case "ringsling": key = "ringSlings500"; return true;
                case "hookplan": key = "hooksPlanned"; return true;
                case "hookhub": key = "hookHubs"; return true;
                case "hookcable": key = "hookCables"; return true;
                case "hookspun": key = "hooksSpun"; return true;
                case "hookcatch": key = "hookCatches"; return true;
                case "hookrelease": key = "hookReleases"; return true;
                case "hookboost": key = "hookBoosts"; return true;
                case "railhookhub": key = "railHookHubs"; return true;
                case "railhookspun": key = "railHooksSpun"; return true;
                case "railcatch": key = "railCatches"; return true;
                case "minmussurvey3": key = "magnetLinesMapped"; need = 3; return true;
                case "minmussite": key = "magnetSitesChosen"; return true;
                case "minmuscore": key = "magnetCoresBuilt"; return true;
                case "minmuspower": key = "magnetPowerBuilt"; return true;
                case "minmustrack": key = "magnetRailsBuilt"; return true;
                case "minmuscrewed": key = "magnetStationsOpened"; return true;
                case "magnetsloaded": key = "magnetMagnetsLoaded"; return true;
                case "looplinechosen": key = "loopLinesChosen"; return true;
                case "loopwest": key = "loopWestsBuilt"; return true;
                case "looppower": key = "loopPowersBuilt"; return true;
                case "loopeast": key = "loopEastsBuilt"; return true;
                case "looprotor": key = "loopRotorsFull"; return true;
                case "loopride": key = "loopRides"; return true;
                case "looporbit": key = "loopOrbits"; return true;
            }
            key = null; return false;
        }

        public static bool Met(string g, double start)
        {
            MegaScenario m = MegaScenario.Instance;
            if (m == null) return false;
            string key; double need;
            if (Counts(g, out key, out need))
            {
                return m.Stat(key) - start >= need - 1e-9;
            }
            if (g == "mapmun") return Survey.MapCoverage(Survey.Target) >= Cfg.MapNeed - 1e-9;
            if (g == "loopup") return m.loops.Exists(l => l.Open);
            if (g == "mapminmus") { CelestialBody mb = Survey.MagnetTarget; return mb != null && Survey.MapCoverage(mb) >= Cfg.MapNeed - 1e-9; }
            if (g == "mapksc") return Survey.KscCoverage() >= Cfg.MapNeed - 1e-9;
            if (!HighLogic.LoadedSceneIsFlight) return false;
            Vessel v = FlightGlobals.ActiveVessel;
            if (v == null || !v.loaded || v.isEVA) return false;
            CelestialBody b = v.mainBody;
            switch (g)
            {
                case "stationary10": return b.isHomeWorld && Phys.IsStationary(v) && v.GetTotalMass() >= 10;
                case "ringorbit30": return v.GetTotalMass() >= 30 && Phys.RingOrbitProblem(v, null) == null;
            }
            return false;
        }
    }
}
