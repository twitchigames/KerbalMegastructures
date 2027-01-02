using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>The survey, building and launch panels of the main window.</summary>
    public partial class Ui
    {
        public const double Range = 2500;
        RailSite looking, removing; Texture2D graph; RailSite graphed; int graphedAt = -1; double[] graphGround;
        double railSpeed = 600; Forecast forecast; double forecastAt = -1; float forecastNext;

        void RailPanel(Vessel v, CelestialBody b)
        {
            RailRide ride = v.GetComponent<RailRide>();
            if (ride != null) { if (ride.site != null) { Head(ride.site.name + " station"); FirePanel(v, b, ride.site, ride); } return; }

            List<RailSite> here = M.sites.FindAll(x => x.Body == b);
            Func<RailSite, double> away = x => Phys.GroundDistance(b, v.latitude, v.longitude, x.lat, x.lon);
            here.Sort((x, y) => away(x).CompareTo(away(y)));
            if (here.Count > 0) StationPanel(v, b, here[0], away(here[0]));
            if (here.Count > 1)
            {
                Head("Other stations on " + b.bodyName);
                for (int i = 1; i < Math.Min(here.Count, 6); i++) Line(here[i].name + ", " + Phys.Km(away(here[i])) + " away, " + (here[i].Open ? "open" : "under construction"));
                if (here.Count > 6) Line("and " + (here.Count - 6) + " more");
            }
        }

        void StationPanel(Vessel v, CelestialBody b, RailSite s, double far)
        {
            Head(s.name + " station");
            if (far < Range) Row("Distance", "In range", Leaf);
            else { Row("Distance", (far < 10000 ? (far / 1000).ToString("F1") + " km" : Phys.Km(far)) + ", bearing " + Beacons.Bearing(v, s).ToString("000") + "°"); Note("Land inside the circle to use it."); }
            TargetButton(v, b, s.lat, s.lon, s.name + " station", far);
            if (MegaScenario.Shortcuts)
            {
                GUILayout.BeginHorizontal();
                if (far > Range && GUILayout.Button("Shortcut: go there")) Do("Move", () => Park(v, s));
                if (GUILayout.Button(removing == s ? "Really remove it?" : "Shortcut: remove station"))
                {
                    if (removing != s) removing = s;
                    else Do("Removing", () => { M.sites.Remove(s); removing = null; });
                }
                GUILayout.EndHorizontal();
            }
            if (!s.Open) { BuildPanel(v, b, s, far < Range && v.LandedOrSplashed); return; }
            CablePanel(v, s, far < Range && v.LandedOrSplashed);
            BoardPanel(v, s, far);
        }

        // ---- survey ----
        /// <summary>The launch site survey for world t. The ship, if any, is at t; with none, only what to do there.</summary>
        void SurveyPanel(Vessel v, CelestialBody t)
        {
            CelestialBody b = v == null ? null : v.mainBody;
            if (t == null) return;
            List<RailSite> list = M.candidates.FindAll(c => c.Body == t);
            Head("Launch site survey: " + t.bodyName);
            int stage = MegaScenario.SurveyStage(t);
            if (!M.Working(stage))
            {
                bool offered = !MegaScenario.Career || M.Done(stage) || Cfg.Test || MegaScenario.BackFrom(t);
                NextLine(offered ? "accept the survey contract in Mission Control to begin." : "the survey contract comes once you have been to " + t.bodyName + " and back: orbit it or land on it, then come home.");
                return;
            }
            double cov = Survey.MapCoverage(t), ula, ulo;
            bool rule = Survey.Rule(t) != null && Survey.Under(t, out ula, out ulo);
            string patch = rule ? "the near side within " + Survey.NearSide + "° of the point under " + t.referenceBody.bodyName : t.bodyName;
            if (rule)
            {
                Survey.Under(t, out ula, out ulo);
                Row("Point under " + t.referenceBody.bodyName, ula.ToString("F1") + "°, " + ulo.ToString("F1") + "°");
                Note("The best cable grows here, so the contract's station must stand within " + Survey.NearSide + "° of this point. It is marked on the map.");
            }
            if (b != t)
            {
                // Away from the world being surveyed: just where to go. Its map shows when you get there.
                NextLine("fly to " + t.bodyName + " with the survey scanner (Utility tab) and map " + patch + " from orbit; then fly low along the lines it marks. " + (cov * 100).ToString("F0") + "% mapped so far.");
                foreach (RailSite s in list) Row(s.name, s.scanned ? "score " + s.score.ToString("F0") : s.Percent + "% surveyed");
                return;
            }
            MapPanel(t, rule ? -Survey.NearSide : -Mapping.CraterBand, rule ? Survey.NearSide : Mapping.CraterBand, list);
            if (M.Desk != null && M.Desk.Searching) Line("Studying maps... " + (M.Desk.Progress * 100).ToString("F0") + "%");
            else
            {
                double lo, hi; Mapping.Band(t, out lo, out hi);
                if (cov < Cfg.MapNeed) Note("Map " + patch + " from orbit first: the survey scanner, switched on between " + Phys.Km(lo) + " and " + Phys.Km(hi) + " up. An inclined orbit covers the most. Time warp is fine. Only mapped ground is searched" + (MegaScenario.Career && M.Working(stage) && !M.Done(stage) ? ", and the search starts by itself at " + (Cfg.MapNeed * 100).ToString("F0") + "%." : "."));
                if (cov > 0 && GUILayout.Button(list.Count == 0 ? "Search the mapped ground of " + t.bodyName : "Search again, with " + (cov * 100).ToString("F0") + "% mapped")) Do("Search", () => M.Desk.Begin(t));
                if (list.Count == 0 && cov > 0) Line("No sites yet.");
            }
            if (MegaScenario.Shortcuts && cov < 1 && GUILayout.Button("Shortcut: map it all now")) Do("Mapping", () => { WorldMap w = Mapping.For(t, true); for (int i = 0; i < w.cells.Length; i++) w.cells[i] = true; });
            ScannerPanel(v);
            // Sandbox and science: no scanner needed to try the sites out.
            List<RailSite> unscanned = list.FindAll(x => !x.scanned);
            if (MegaScenario.Shortcuts && unscanned.Count > 0 && GUILayout.Button("Shortcut: scan " + (unscanned.Count == 1 ? "the marked line" : "all " + unscanned.Count + " marked lines") + " now"))
                Do("Scan", () => { foreach (RailSite x in unscanned) { x.scanned = true; x.Count("linesMapped"); } Say(unscanned.Count == 1 ? unscanned[0].name + " scores " + unscanned[0].score.ToString("F0") + " out of 100" : unscanned.Count + " lines scanned"); });
            foreach (RailSite s in list)
            {
                string d = b == s.Body ? Phys.Km(Phys.GroundDistance(b, v.latitude, v.longitude, s.lat, s.lon)) : "";
                if (GUILayout.Button(s.name + (s.scanned ? ": score " + s.score.ToString("F0") : ": " + s.Percent + "% mapped") + (d == "" ? "" : ", " + d + " away"))) looking = looking == s ? null : s;
                if (looking == s) SiteDetails(v, b, s);
            }
            if (b != t) return;
            Line("Got your own spot in mind? Mark a line due east of the ship, then scan it.");
            if (GUILayout.Button("Mark a line east from here"))
                Do("Survey", () =>
                {
                    if (!v.LandedOrSplashed && v.altitude - Phys.Terrain(b, v.latitude, v.longitude) > 15000) { Say("Get below 15 km first"); return; }
                    int n = 1; string name;
                    do name = b.bodyName + " site " + n++; while (M.candidates.Exists(c => c.name == name) || M.sites.Exists(c => c.name == name));
                    Func<double, double, bool> ok = Survey.Rule(b);
                    if (ok != null && !ok(v.latitude, v.longitude)) { Say("Too far from the point under " + b.referenceBody.bodyName + ": the contract wants the station within " + Survey.NearSide + "°."); return; }
                    RailSite s = Survey.Try(b, name, v.latitude, v.longitude, 90, Survey.ScanStep);
                    if (s == null) { Say("Nothing usable here. The ground needs 3 to 12 km of run and then a climb."); return; }
                    M.candidates.Add(s); looking = s; Say(name + " marked. " + (MegaScenario.Shortcuts ? "Scan it, or use the shortcut." : "Now scan it."));
                });
        }

        /// <summary>Opens the site being scanned, so its profile fills in as you fly.</summary>
        public static void Watch(RailSite s) { watching = s; }
        static RailSite watching;

        void ScannerPanel(Vessel v)
        {
            if (watching != null) { looking = watching; watching = null; }
            MegaSurveyScanner s = MegaSurveyScanner.On(v);
            if (s == null) { Line("No survey scanner aboard. It is in the Utility tab."); return; }
            GUILayout.BeginHorizontal();
            Line("Scanner: " + (s.on ? s.status : "off"));
            if (GUILayout.Button(s.on ? "Switch off" : "Switch on")) Do("Scanner", () => s.ToggleScan());
            GUILayout.EndHorizontal();
        }

        void SiteDetails(Vessel v, CelestialBody b, RailSite s)
        {
            if (v != null && v.mainBody == b) TargetButton(v, b, s.lat, s.lon, s.name, Phys.GroundDistance(b, v.latitude, v.longitude, s.lat, s.lon));
            if (!s.scanned)
            {
                Graph(s);
                Line("Fly along the line with the scanner on, within " + Phys.Km(Cfg.ScanSwath) + " either side and below " + Phys.Km(Cfg.ScanCeiling) + ". Several passes are fine, and " + (Cfg.LineNeed * 100).ToString("F0") + "% of it is enough. It starts at " + s.lat.ToString("F1") + "°, " + s.lon.ToString("F1") + "° and runs " + (s.Path.Length / 1000).ToString("F0") + " km on heading " + s.heading.ToString("F0") + "°.");
                if (MegaScenario.Shortcuts && GUILayout.Button("Shortcut: scan it now")) Do("Scan", () => { s.scanned = true; s.Count("linesMapped"); Say(s.name + " scores " + s.score.ToString("F0") + " out of 100"); });
            }
            else
            {
                Graph(s);
                Line("Rail " + (s.Path.Length / 1000).ToString("F1") + " km, leaving at " + s.angle.ToString("F0") + "° up. Tallest support " + s.tallest.ToString("F0") + " m."
                    + (s.dip > 15 ? " Dips " + s.dip.ToString("F0") + " m on the way." : ""));
                Line("Latitude " + s.lat.ToString("F1") + "°. " + (Math.Abs(s.lat) < 8 ? "Close to the equator, easy to reach." : Math.Abs(s.lat) < 20 ? "A bit off the equator." : "Well off the equator, so visits need an inclined orbit."));
                Line(s.Side());
                if (GUILayout.Button("Build the station here")) Do("Choosing", () => Choose(s));
            }
            if (MegaScenario.Shortcuts && b == s.Body)
                if (GUILayout.Button("Shortcut: set this ship down at the site")) Do("Move", () => Park(v, s));
        }

        static void Park(Vessel v, RailSite s)
        {
            double la, lo; Survey.Parking(s, out la, out lo);
            Phys.LowerTo(v, la, lo, false);
        }

        void Choose(RailSite s)
        {
            RailSite near = Survey.Neighbour(s);
            if (near != null) { Say("Too close to " + near.name + ". Stations need 5 km between them."); return; }
            Func<double, double, bool> rule = Survey.Rule(s.Body);
            if (rule != null && !rule(s.lat, s.lon)) { Say(s.name + " is " + Survey.FromUnder(s.Body, s.lat, s.lon).ToString("F0") + "° from the point under " + s.Body.referenceBody.bodyName + ". The contract wants the station within " + Survey.NearSide + "°, where the best cable grows."); return; }
            // In career, a station after the first on a world is bought; the first comes from a contract.
            if (MegaScenario.Career && M.sites.Exists(x => x.body == s.body) && !Workers.Pay(Cfg.StationPrice)) { Say("Not enough funds: a launch station costs " + Cfg.StationPrice.ToString("N0") + "."); return; }
            RailSite fine = Survey.Refine(s);
            fine.scanned = true; M.sites.Add(fine); M.candidates.Remove(s); fine.Count("sitesChosen");
            M.candidates.RemoveAll(c => Survey.Neighbour(c) != null);      // nothing else left in that crater graphed = null; looking = null;
            stationWorld = null; if (M.Desk != null) M.Desk.ShowSurvey = false;      // job done: take the survey markers down
            Say(s.name + " it is! Survey markers cleared, station site marked.");
        }

        void Graph(RailSite s)
        {
            int stamp = s.scanned ? 999 : s.Swept;
            if (graphed != s || graph == null || graphedAt != stamp)
            {
                const int W = 340, H = 80;
                if (graph == null) graph = new Texture2D(W, H);
                double len = (s.rail.Length - 1) * s.step * 1.1, lo = double.MaxValue, hi = double.MinValue;
                bool same = graphed == s && graphGround != null;
                double[] g = same ? graphGround : new double[W];
                for (int x = 0; x < W; x++)
                {
                    if (same) { lo = Math.Min(lo, g[x]); hi = Math.Max(hi, g[x]); continue; }
                    double la, lo2; ShotMath.Walk(s.lat, s.lon, s.heading, len * x / (W - 1) / s.Body.Radius, out la, out lo2);
                    g[x] = Phys.Terrain(s.Body, la, lo2); lo = Math.Min(lo, g[x]); hi = Math.Max(hi, g[x]);
                }
                foreach (double r in s.rail) hi = Math.Max(hi, r);
                double k = (H - 8) / Math.Max(50, hi - lo);
                for (int x = 0; x < W; x++)
                {
                    double at = len * x / (W - 1) / s.step; int i = (int)at;
                    int rail = i < s.rail.Length - 1 ? (int)((s.rail[i] + (s.rail[i + 1] - s.rail[i]) * (at - i) - lo) * k) + 3 : -9, ground = (int)((g[x] - lo) * k) + 1;
                    if (!s.scanned)
                    {
                        // Only show ground the scanner has seen. The rest is static, and the rail waits until the end.
                        rail = -9;
                        if (!s.swept[Math.Min(RailSite.Strips - 1, (int)(at / (s.rail.Length - 1) * RailSite.Strips))])
                        {
                            for (int y = 0; y < H; y++) { float n = 0.05f + 0.10f * (((x * 7919 + y * 104729) ^ (x * y)) % 97 + 97) % 97 / 97f; graph.SetPixel(x, y, new Color(n, n, n * 1.2f, 1f)); }
                            continue;
                        }
                    }
                    for (int y = 0; y < H; y++)
                        graph.SetPixel(x, y, Math.Abs(y - rail) <= 1 ? new Color(1f, 0.78f, 0.3f, 1f) : y <= ground ? new Color(0.5f, 0.5f, 0.52f, 1f)
                            : y < rail && x % 12 == 0 ? new Color(0.6f, 0.45f, 0.25f, 1f) : new Color(0.06f, 0.07f, 0.1f, 1f));
                }
                graph.Apply(); graphed = s; graphedAt = stamp; graphGround = g;
            }
            GUILayout.Label(graph);
        }

        // ---- building ----
        static string Part(string n, double have, double need, bool done) { return (done ? "<color=#8fe08f>Done</color>  " : have.ToString("F1") + " of " + need + " t  ") + n; }

        void BuildPanel(Vessel v, CelestialBody b, RailSite s, bool here)
        {
            Bar("Station core", s.core, Cfg.CoreTonnes, "t");
            Bar("Power plant", s.power, Cfg.PowerTonnes, "t");
            Bar("Rail", s.track, Cfg.RailTonnes, "t");
            Row("Station workers", s.crewed ? "Moved in" : Cfg.Crew + " needed", s.crewed ? Leaf : Text);
            Divider();
            if (MegaScenario.Shortcuts)
            {
                if (GUILayout.Button("Shortcut: build it all now")) Do("Building", () => { s.Deliver(1000); s.crewed = true; s.Count("stationsOpened"); Say("Station complete. That was quick."); });
            }
            if (!here) return;
            double t = Phys.PartsAboard(v);
            if (!s.TrackDone)
            {
                if (t < 0.01) Line("No station parts aboard. Bring them in canisters (Utility tab).");
                else if (GUILayout.Button("Unload station parts (" + t.ToString("F1") + " t aboard)"))
                    Do("Unloading", () => MegaCanister.Unload(v.parts, s));
            }
            else if (!s.crewed)
            {
                if (!MegaScenario.Career)
                {
                    if (v.GetCrewCount() < Cfg.Crew) Line("Land a ship with at least " + Cfg.Crew + " Kerbals aboard to commission the station.");
                    else if (GUILayout.Button("Commission the station")) Do("Commissioning", () => { s.crewed = true; s.Count("stationsOpened"); Say("The station is open for launches!"); });
                    return;
                }
                Workers.Tidy();
                int aboard = Workers.Aboard(v).Count;
                if (aboard < Cfg.Crew)
                {
                    Line("Needs " + Cfg.Crew + " station workers, who move in for good. " + aboard + " aboard.");
                    Line(M.workers.Count >= Cfg.Crew ? "Yours are waiting at the Space Center: put them in a ship as passengers." : "Hire them from the Megastructures window at the Space Center.");
                }
                else if (GUILayout.Button("Commission: " + Cfg.Crew + " workers move in"))
                    Do("Commissioning", () =>
                    {
                        List<string> moved = Workers.MoveIn(v, Cfg.Crew);
                        s.crewed = true; s.staff.AddRange(moved); s.Count("stationsOpened");
                        Say(string.Join(" and ", moved.ToArray()) + " have moved in. The station is open for launches!");
                    });
            }
        }

        // ---- what the station makes: Munar cable, or Minmus magnets on a magnet world ----
        void CablePanel(Vessel v, RailSite s, bool here)
        {
            if (s.MakesMagnets) { MagnetPanel(v, s, here); return; }
            double ut = Planetarium.GetUniversalTime(), have = s.Cable(ut);
            Row("Munar cable in store", have.ToString("F1") + " of " + Cfg.CableCap + " t", have >= Cfg.CableCap - 0.05 ? Leaf : Text);
            double rate = s.CableRate;
            if (have < Cfg.CableCap - 0.05) Note("Spun at " + rate.ToString("0.#") + " t every six hours, for skyhooks and elevators." + (rate < Cfg.CableRate - 0.05 ? " Cable grows best near the point under " + s.Body.referenceBody.bodyName + ": " + Cfg.CableRate + " t there." : ""));
            CaskPanel(s);
            if (!here) return;
            LoadCableButton(v, s);
        }

        void MagnetPanel(Vessel v, RailSite s, bool here)
        {
            double ut = Planetarium.GetUniversalTime(), have = s.Magnets(ut);
            Row("Magnets in store", have.ToString("F1") + " of " + Cfg.MagnetCap + " t", have >= Cfg.MagnetCap - 0.05 ? Leaf : Text);
            if (have < Cfg.MagnetCap - 0.05) Note("Grown at " + Cfg.MagnetRate.ToString("0.#") + " t every six hours, for the launch loop to come.");
            CaskPanel(s);
            if (!here) return;
            LoadCableButton(v, s);
        }

        // The rail speed for a catch-orbit cask, per station, worked out now and then: it takes a search.
        readonly Dictionary<RailSite, double> caskSpeed = new Dictionary<RailSite, double>(), caskSpeedAt = new Dictionary<RailSite, double>(), caskSpeedUt = new Dictionary<RailSite, double>();
        double CaskSpeed(RailSite s)
        {
            double now = Time.realtimeSinceStartup, ut = Planetarium.GetUniversalTime(), at, atUt;
            if (!caskSpeedAt.TryGetValue(s, out at) || !caskSpeedUt.TryGetValue(s, out atUt) || now > at + 10 || Math.Abs(ut - atUt) > 600)
            { caskSpeed[s] = CaskShot.Speed(s); caskSpeedAt[s] = now; caskSpeedUt[s] = ut; }
            return caskSpeed[s];
        }

        /// <summary>Fire a cask: the station packs its goods into a cask and fires it into the catch orbit, from anywhere.</summary>
        void CaskPanel(RailSite s)
        {
            double ut = Planetarium.GetUniversalTime(), have = s.MakesMagnets ? s.Magnets(ut) : s.Cable(ut);
            double sp = CaskSpeed(s);
            if (sp <= 0) return;
            CelestialBody h = s.Body.referenceBody;
            Note("Fire a cask: the station packs what is in store and fires it into a long orbit round " + h.bodyName + ", " + Phys.Km(CaskShot.CatchPe(s) - h.Radius) + " up at its low point. Go and dock with it there. Or land a ship with your own casks and load them here.");
            if (GUILayout.Button("Alarm at each cask's low point: " + (s.alarm ? "on" : "off"))) s.alarm = !s.alarm;
            string no = CaskShot.Problem(s, ut);
            if (no != null) { Line(no); return; }
            GUILayout.BeginHorizontal();
            for (int i = 0; i < CaskShot.Tonnes.Length; i++)
            {
                int size = i;
                double t = Math.Min(CaskShot.Tonnes[i], have), price = CaskShot.Price(s.MakesMagnets, i);
                bool can = Afford(price);
                bool was = GUI.enabled; GUI.enabled = was && can;
                if (GUILayout.Button("Fire " + CaskShot.Mk[i] + " (" + t.ToString("F1") + " t" + (price > 0 ? ", " + price.ToString("N0") + " funds" : "") + ")") && can)
                    Do("Firing a cask", () =>
                    {
                        string name = CaskShot.Fire(s, size, sp);
                        double when = CaskShot.LastArrival - Planetarium.GetUniversalTime();
                        Say(name == null ? "The cask could not be fired." : name + " is away. It reaches its low point round " + h.bodyName + (double.IsNaN(when) ? " in a few days" : " in " + Phys.Duration(when)) + (s.alarm ? "; an alarm is set." : ": find it in the Tracking Station and dock with it."));
                    });
                GUI.enabled = was;
                if (i < CaskShot.Tonnes.Length - 1 && have <= CaskShot.Tonnes[i] + 0.05) break;     // a bigger cask would carry no more
            }
            GUILayout.EndHorizontal();
        }

        /// <summary>Loads the station's cable, or its magnets, into the ship's casks of that kind.</summary>
        void LoadCableButton(Vessel v, RailSite s)
        {
            bool mag = s.MakesMagnets;
            string res = mag ? Phys.Magnets : Phys.Cable, what = mag ? "magnets" : "cable";
            double ut0 = Planetarium.GetUniversalTime(), room = Phys.Room(v, res), have = mag ? s.Magnets(ut0) : s.Cable(ut0);
            if (room < 0.01) { if (Phys.HasCask(v, res)) Note("This ship's " + what + " casks are full."); else if (mag && Phys.HasCask(v, Phys.Cable)) Note("Magnets go in magnet casks, not cable casks."); return; }
            if (have < 0.01) { Line("No " + what + " in store yet."); return; }
            if (GUILayout.Button("Load " + what + " into the casks (" + Math.Min(room, have).ToString("F1") + " t)"))
                Do("Loading " + what, () =>
                {
                    double ut = Planetarium.GetUniversalTime(), r = Phys.Room(v, res);
                    double t = mag ? s.TakeMagnets(Math.Min(r, s.Magnets(ut)), ut) : s.TakeCable(Math.Min(r, s.Cable(ut)), ut);
                    Phys.Load(v, res, t);
                    if (mag) s.Count("magnetsLoaded");
                    Say(t.ToString("F1") + " t of " + what + " loaded." + (mag ? "" : " Fire it into Kerbin orbit, then catch it."));
                });
        }

        // ---- launching ----
        void BoardPanel(Vessel v, RailSite s, double far)
        {
            if (far > Range || !v.LandedOrSplashed) return;
            double t = v.GetTotalMass(), wait = s.readyAt - Planetarium.GetUniversalTime();
            string no = t > Cfg.MaxTonnes ? "This ship is " + t.ToString("F1") + " t. The sled carries up to " + Cfg.MaxTonnes + " t."
                : wait > 0 ? "Capacitors recharging: " + wait.ToString("F0") + " s."
                : RailRide.Current != null ? "The sled is busy." : null;
            if (no != null) { Line(no); return; }
            Line("A crawler will carry the ship to the sled and lay it nose first along the rail.");
            if (GUILayout.Button("Load onto the rail"))
                Do("Loading", () =>
                {
                    RailRide.Load(v, s); forecastAt = -1;
                    double best = Phys.IsStar(s.Body.referenceBody) ? 0 : Forecast.SpeedForHome(s, HomePe(s), Cfg.MaxSpeed);
                    railSpeed = best > 0 ? Math.Ceiling(best) : Math.Min(Cfg.MaxSpeed, Math.Ceiling(1.5 * Math.Sqrt(2 * Phys.Mu(s.Body) / s.Body.Radius)));
                    Say("On the sled");
                });
        }

        /// <summary>Safely above the parent's air, so a cargo shot stays in orbit to be caught: 30 km above the edge.</summary>
        static double CatchPe(RailSite s) { return Phys.LowestSafe(s.Body.referenceBody) + 25000; }

        /// <summary>Just inside the parent's air, for a ship going home. Above the ground if there is no air.</summary>
        static double HomePe(RailSite s)
        {
            CelestialBody h = s.Body.referenceBody;
            return h.Radius + (h.atmosphere ? h.atmosphereDepth * 0.45 : 10000);
        }

        void FirePanel(Vessel v, CelestialBody b, RailSite s, RailRide ride)
        {
            if (ride.armed && !ride.fired) { Big("Doors opening..."); return; }
            if (!ride.fired) LoadCableButton(v, s);
            if (ride.fired)
            {
                Big(ride.now.ToString("N0") + " m/s");
                Bar("Along the rail", ride.along / s.Path.Length * 100, 100, "%");
                return;
            }
            railSpeed = Slide("Launch speed: " + railSpeed.ToString("N0") + " m/s", railSpeed, 10, Cfg.MaxSpeed, 1);
            GUILayout.BeginHorizontal();
            foreach (int d in new[] { -10, -1, 1, 10 }) if (GUILayout.Button((d > 0 ? "+" : "") + d)) railSpeed = Math.Max(10, Math.Min(Cfg.MaxSpeed, railSpeed + d));
            GUILayout.EndHorizontal();
            if (forecast == null || (Math.Abs(forecastAt - railSpeed) > 0.5 && Time.realtimeSinceStartup > forecastNext))
            {
                forecast = Forecast.Make(s, railSpeed); forecastAt = railSpeed; forecastNext = Time.realtimeSinceStartup + 0.15f;
            }
            Divider();
            Row("Ride", forecast.seconds.ToString("F0") + " s, up to " + forecast.peakG.ToString("F1") + " g", forecast.peakG > 15 ? Rust : Text);
            CelestialBody h = b.referenceBody;
            if (!forecast.escapes) Line("Rises to " + (double.IsInfinity(forecast.ap) ? "the edge of " + b.bodyName + "'s gravity" : Phys.Km(forecast.ap - b.Radius)) + ". Burn near the top to stay in orbit.");
            else
            {
                if (Phys.IsStar(h)) Line("Leaves " + b.bodyName + " for an orbit of " + Phys.Km(forecast.homePe) + " by " + Phys.Km(forecast.homeAp) + " round " + h.bodyName + ".");
                else
                {
                    double pe = forecast.homePe - h.Radius;
                    Line("Leaves " + b.bodyName + ". " + h.bodyName + " periapsis: " + (pe < 0 ? "hits the ground" : Phys.Km(pe)) + (pe >= 0 && h.atmosphere && pe < h.atmosphereDepth ? ", in the air" : "") + (double.IsInfinity(forecast.homeAp) || forecast.homeAp > h.sphereOfInfluence ? ". Escapes " + h.bodyName + " too." : "."));
                    if (forecast.homePe > Phys.LowestSafe(h) && forecast.homeAp < h.sphereOfInfluence)
                        Row("Stays in " + h.bodyName + " orbit", Phys.Km(pe) + " by " + Phys.Km(forecast.homeAp - h.Radius), Leaf);
                }
            }
            GUILayout.BeginHorizontal();
            if (!Phys.IsStar(h) && GUILayout.Button("Set to drop towards " + h.bodyName))
                Do("Aiming", () =>
                {
                    double best = Forecast.SpeedForHome(s, HomePe(s), Cfg.MaxSpeed);
                    if (best > 0) { railSpeed = Math.Ceiling(best); forecastAt = -1; } else Say("This rail points the wrong way to reach " + h.bodyName + " in one shot");
                });
            if (GUILayout.Button("Unload")) Do("Unloading", () => { Destroy(ride); Park(v, s); });
            GUILayout.EndHorizontal();
            if (!Phys.IsStar(h) && GUILayout.Button("Set for an orbit of " + h.bodyName + ", to catch later"))
                Do("Aiming", () =>
                {
                    double best = Forecast.SpeedForHome(s, CatchPe(s), Cfg.MaxSpeed);
                    if (best > 0) { railSpeed = Math.Ceiling(best); forecastAt = -1; } else Say("This rail points the wrong way to reach " + h.bodyName + " in one shot");
                });
            GUILayout.Space(4);
            if (FireButton("FIRE"))
                Do("Launch", () => { ride.Fire(railSpeed); s.readyAt = Planetarium.GetUniversalTime() + Cfg.RechargeSeconds; Say("Hold on to something"); });
        }
    }
}
