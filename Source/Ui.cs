using System;
using System.Collections.Generic;
using KSP.UI.Screens;
using UnityEngine;

namespace Megastructures
{
    public partial class Ui : MonoBehaviour
    {
        ApplicationLauncherButton button;
        bool open, buttonFailed, placed;
        Rect rect = new Rect(80, 120, 380, 10);
        string error = "", pendingName;
        Action pending;

        // mass driver settings, also read by Visuals to draw the track
        public static bool ShowTrack;
        public static double Speed = 400, Heading = 90, Elevation = 20, Accel = 15;
        public static Vessel Driver;
        double slingDv = 900, dropLon = -74.9;
        bool bellyDown;
        DriverList drivers = new DriverList();
        static MegaScenario M { get { return MegaScenario.Instance; } }

        static bool openForMap;
        /// <summary>Opens the window, for the map, when mapping from orbit starts.</summary>
        public static void OpenForMap() { openForMap = true; }

        public static void Say(string s) { ScreenMessages.PostScreenMessage("[Megastructures] " + s, 6f, ScreenMessageStyle.UPPER_CENTER); }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.M) && Input.GetKey(KeyCode.LeftAlt)) open = !open;
            if (openForMap) { openForMap = false; open = true; }
            if (!open) ShowTrack = false;
            RideCamera.Tick();
            if (pending != null)
            {
                Action a = pending; pending = null;
                try { a(); }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    error = pendingName + " failed: " + (e.InnerException ?? e).Message;
                }
            }
            if (button != null || buttonFailed || ApplicationLauncher.Instance == null) return;
            try { if ((bool)Late.GetStatic(typeof(ApplicationLauncher), "Ready")) AddButton(); }
            catch (Exception e) { buttonFailed = true; Debug.LogException(e); }   // Alt+M still opens the window
        }

        void AddButton()
        {
            Texture2D icon = GameDatabase.Instance.GetTexture("Megastructures/Icons/toolbar", false) ?? new Texture2D(38, 38);
            button = ApplicationLauncher.Instance.AddModApplication(Toggle, Toggle, null, null, null, null,
                Late.E<ApplicationLauncher.AppScenes>("SPACECENTER, FLIGHT, MAPVIEW, VAB, SPH"), icon);
        }

        void Toggle() { open = !open; }

        void OnDestroy()
        {
            ShowTrack = false; Driver = null;
            if (locked) { locked = false; Unlock(); }
            if (button != null && ApplicationLauncher.Instance != null) ApplicationLauncher.Instance.RemoveModApplication(button);
        }

        void OnGUI()
        {
            if (!open || M == null) { if (locked) { locked = false; Unlock(); } return; }
            if (InEditor && !placed) { placed = true; rect.x = 460; }      // clear of the parts list
            GUI.skin = HighLogic.Skin;
            Styles();
            // Shrink to fit whatever is showing, but never while the mouse is holding a slider or button:
            // resizing in the middle of a drag makes the window collapse.
            if (Event.current.type == EventType.Layout && GUIUtility.hotControl == 0) rect.height = 10;
            rect = GUILayout.Window(0x4D454741, rect, Draw, Title, GUILayout.Width(380));
            if (InEditor || locked) EditorLock();
        }

        static readonly string Title = "Kerbal Megastructures " + Version;
        public static string Version { get { Version v = typeof(Ui).Assembly.GetName().Version; return v.Major + "." + v.Minor + "." + v.Build; } }

        void Draw(int id)
        {
            try
            {
                inSection = false; drewMap = false;
                if (HighLogic.LoadedSceneIsFlight && FlightGlobals.ActiveVessel != null && !FlightGlobals.ActiveVessel.isEVA) Flight(FlightGlobals.ActiveVessel);
                if (InEditor) PlanPanel();
                Status();
                Close();
                if (error != "") GUILayout.Label("<color=#ff9060>" + error + "</color>", body);
            }
            catch (ArgumentException) { inSection = false; Unfold(); }   // contents changed between Unity's layout and repaint passes; next frame is fine
            catch (Exception e)
            {
                if (error != e.Message) Debug.LogException(e);
                error = e.Message; inSection = false; Unfold();
            }
            GUI.DragWindow();
        }

        static double Slide(string label, double v, double lo, double hi, double step)
        {
            GUILayout.Label(label, body);
            v = GUILayout.HorizontalSlider((float)v, (float)lo, (float)Math.Max(lo, hi));
            return Math.Round(v / step) * step;
        }

        void Do(string what, Action a)
        {
            // Run outside OnGUI: changing the world half way through drawing a window confuses Unity.
            pending = a; pendingName = what; error = "";
        }

        void Status()
        {
            Head("Programme", Sky);
            if (MegaScenario.Career)
            {
                if (InEditor) { }      // the contract has its own box above
                else if (M.stage >= Stage.Chain) Line("All contracts complete.");
                else if (M.Working(M.stage)) { Row("Contract", (M.stage + 1) + " of " + Stage.Chain); Note(Stage.All[M.stage].title); }
                else if (M.OnOffer(M.stage)) { Row("Contract", (M.stage + 1) + " of " + Stage.Chain); Note(Stage.All[M.stage].title + ". Waiting in Mission Control: accept it to begin."); }
                else Note(Waiting());
            }
            if (M.sites.Count > 0)
            {
                Dictionary<string, int[]> per = new Dictionary<string, int[]>();
                foreach (RailSite s in M.sites) { int[] n; if (!per.TryGetValue(s.body, out n)) per[s.body] = n = new int[2]; n[0]++; if (s.Open) n[1]++; }
                foreach (KeyValuePair<string, int[]> k in per) Row(k.Key + " launch stations", k.Value[1] + " open of " + k.Value[0]);
            }
            foreach (Structure s in M.structures)
            {
                CelestialBody b = s.Body;
                if (b == null) continue;
                Row(b.bodyName + " ring at " + Phys.Km(s.radius - b.Radius), s.Complete ? "complete" : s.segments.Count + " of " + Structure.SegmentsNeeded);
            }
            if (M.structures.Count == 0 && M.sites.Count == 0 && M.bases.Count == 0 && M.towers.Count == 0) Note("Nothing built yet.");
            TowerStatus();
            ElevatorStatus();
            if (MegaScenario.Career && HighLogic.LoadedScene == GameScenes.SPACECENTER && (M.sites.Count > 0 || M.bases.Count > 0))
            {
                Workers.Tidy();
                int needed = (M.sites.FindAll(x => !x.crewed).Count + M.bases.FindAll(x => !x.crewed).Count) * Cfg.Crew;
                Row("Station workers waiting", M.workers.Count + (needed > 0 ? ", need " + needed : ""), needed > M.workers.Count ? Rust : Text);
                if (needed > M.workers.Count && GUILayout.Button("Hire " + Cfg.Crew + " station workers (" + (Workers.Wage * Cfg.Crew).ToString("N0") + " funds)"))
                    Do("Hiring", () => { if (!Workers.Pay(Workers.Wage * Cfg.Crew)) Say("Not enough funds"); else Say("Hired " + string.Join(" and ", Workers.Hire(Cfg.Crew).ToArray())); });
            }
            if (HighLogic.LoadedSceneIsFlight && (M.sites.Count > 0 || M.candidates.Count > 0))
            {
                Divider();
                if (GUILayout.Button(Beacons.On ? "Site beacons: on" : "Site beacons: off")) Do("Beacons", () => Beacons.On = !Beacons.On);
            }
            if (MegaScenario.Career && Cfg.Test && HighLogic.LoadedScene == GameScenes.SPACECENTER) ResetPanel();
        }

        /// <summary>Career, with no contract of ours out yet: what the next one is waiting for.</summary>
        string Waiting()
        {
            if (M.stage == Stage.TowerSite && !MegaScenario.ReachedOrbit()) return "No megastructure contracts yet. Reach orbit, and the first one appears in Mission Control.";
            if (M.stage == Stage.Survey && !MegaScenario.BackFromMoon()) return "The next contract comes once you have been to the Mun and back: orbit it or land on it, then come home.";
            return "The next contract will appear in Mission Control in a moment.";
        }

        int pickStep = -1;

        /// <summary>Test mode only: move contract progress to any step.</summary>
        void ResetPanel()
        {
            if (pickStep < 0) pickStep = M.stage;
            Head("Test mode: contract progress", Rust);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<")) pickStep = Math.Max(0, pickStep - 1);
            Line(pickStep >= Stage.Chain ? "All done" : (pickStep + 1) + ": " + Stage.All[pickStep].title);
            if (GUILayout.Button(">")) pickStep = Math.Min(Stage.Chain, pickStep + 1);
            GUILayout.EndHorizontal();
            if (pickStep != M.stage && GUILayout.Button("Set progress to step " + (pickStep + 1)))
                Do("Resetting", () => { M.SetStep(pickStep); Say("Contracts set to step " + (pickStep + 1) + ". The new one appears in Mission Control in a few seconds."); });
            Note("Stations and surveys are kept. Contracts on offer or accepted are withdrawn without penalty.");
        }

        void Flight(Vessel v)
        {
            if (v.GetComponent<DriverShot>() != null || v.GetComponent<TetherBrake>() != null) { Line("In transit..."); return; }
            CelestialBody b = v.mainBody;
            Structure ring = M.Find(Structure.Ring, b);
            if (v.GetComponent<ElevatorRide>() != null) { ElevatorFlight(v, b); return; }
            if (TowerFlight(v, b)) return;
            RailPanel(v, b);
            if (v.GetComponent<RailRide>() != null) return;
            DriverPanel(v, b);
            ElevatorFlight(v, b);
            MappingPanel(v, b);
            if (Phys.HasPart(v, Phys.RingPart)) BuildRing(v, b, ring);
            if (ring != null && ring.Complete) RideRing(v, b, ring);
        }

        // ---- mass driver ----
        void DriverPanel(Vessel v, CelestialBody b)
        {
            Driver = null; ShowTrack = false;
            if (Phys.HasPart(v, Phys.DriverPart))
            {
                Head("Mass driver");
                Line("Charge: " + Phys.Charge(v).ToString("N0") + " EC. Park a ship within 1 km, then switch to that ship to fire it.");
                return;
            }
            if (!v.LandedOrSplashed) return;
            Driver = drivers.Nearest(v);
            if (Driver == null) return;

            double t = v.GetTotalMass(), charge = Phys.Charge(Driver);
            Head("Mass driver in range");
            Speed = Slide("Muzzle speed: " + Speed.ToString("N0") + " m/s", Speed, 50, 4000, 10);
            Heading = Slide("Heading: " + Heading.ToString("N0") + "°", Heading, 0, 359, 1);
            Elevation = Slide("Elevation: " + Elevation.ToString("N0") + "°", Elevation, 5, 90, 1);
            Accel = Slide("Acceleration: " + Accel.ToString("N0") + " g", Accel, 3, 50, 1);
            ShowTrack = true;

            double a = Accel * 9.81, need = MegaMath.DriverCharge(t, Speed);
            Line("Track " + MegaMath.TrackLength(Speed, a).ToString("N0") + " m. Needs " + need.ToString("N0") + " of " + charge.ToString("N0")
                + " EC (enough for " + MegaMath.DriverMaxSpeed(t, charge).ToString("N0") + " m/s at " + t.ToString("F1") + " t).");

            Vector3d dir = Phys.Aim(b, v.latitude, v.longitude, Heading, Elevation);
            Vector3d pos = Phys.Pos(v), up = Phys.Up(v), vel = dir * Speed + b.getRFrmVel(pos);
            double vv = Vector3d.Dot(vel, up), vh = Phys.Sub(vel, up * vv).magnitude, pe, ap;
            MegaMath.Apsides(Phys.Mu(b), Phys.Sub(pos, Phys.Centre(b)).magnitude, vh, vv, out pe, out ap);
            Line("Coasts to " + (double.IsInfinity(ap) ? "escape" : Phys.Km(ap - b.Radius)) + (b.atmosphere ? " before air drag." : "."));

            string no = null;
            if (need > charge) no = "Not enough charge in the driver.";
            foreach (Part p in v.parts) if (p.partInfo != null && p.partInfo.name.ToLower().Contains("launchclamp")) no = "Release the launch clamps first.";
            if (no != null) { Line(no); return; }
            if (GUILayout.Button("FIRE"))
                Do("Launch", () =>
                {
                    DriverShot s = v.gameObject.AddComponent<DriverShot>();
                    s.dir = dir; s.speed = Speed; s.accel = a;
                    Phys.Drain(Driver, need);
                    M.MaxStat("maxThrow", t);
                    if (!b.isHomeWorld) { M.MaxStat("maxThrowAway", t); if (t >= 10) MegaScenario.Count("heavyThrowsAway"); }
                });
        }

        // ---- ring ----
        void BuildRing(Vessel v, CelestialBody b, Structure ring)
        {
            if (ring != null && ring.Complete) return;
            Head("Ring construction");
            Line(b.bodyName + ": " + (ring == null ? 0 : ring.segments.Count) + " of " + Structure.SegmentsNeeded + " segments welded");
            uint part = Phys.FindPart(v, Phys.RingPart, ring == null ? null : ring.segments);
            if (part == 0) { Line("This ship's segment is already part of the ring."); return; }
            string problem = Phys.RingOrbitProblem(v, ring);
            if (problem != null) { Line(problem); return; }
            if (ring == null) Line("The first segment fixes the altitude for the whole ring: " + Phys.Km(v.orbit.semiMajorAxis - b.Radius) + ".");
            if (GUILayout.Button("Weld segment"))
                Do("Welding", () =>
                {
                    if (ring == null) M.structures.Add(ring = new Structure { kind = Structure.Ring, body = b.bodyName, radius = v.orbit.semiMajorAxis });
                    ring.segments.Add(part);
                    if (ring.Complete && ring.segments.Count == Structure.SegmentsNeeded) MegaScenario.Count("ringsBuilt");
                    Say(ring.Complete ? b.bodyName + " has an orbital ring!" : "Segment " + ring.segments.Count + " of " + Structure.SegmentsNeeded + " welded");
                });
        }

        void RideRing(Vessel v, CelestialBody b, Structure ring)
        {
            if (v.LandedOrSplashed)
            {
                Head("Orbital ring: lift");
                if (Math.Abs(v.latitude) > Phys.RingMaxLat) { Line("Get within " + Phys.RingMaxLat + "° of the equator to reach a ring tether (now " + Math.Abs(v.latitude).ToString("F1") + "°)."); return; }
                if (GUILayout.Button("Ride up to the ring"))
                    Do("Lift", () => { double t = v.GetTotalMass(); Phys.ToRingOrbit(v, ring); M.AddStat("ringLift", t); MegaScenario.Count("ringLifts"); Say("Welcome to the ring."); });
                return;
            }
            if (!Phys.AtRing(v, ring)) return;

            Head("Orbital ring: sling");
            slingDv = Slide("Boost: " + slingDv.ToString("N0") + " m/s prograde", slingDv, 10, 5000, 5);
            double mu = Phys.Mu(b), r = v.orbit.semiMajorAxis, s = MegaMath.CircularSpeed(mu, r) + slingDv, pe, ap, ex = MegaMath.ExcessSpeed(mu, r, s);
            MegaMath.Apsides(mu, r, s, 0, out pe, out ap);
            Line(ex >= 0 ? "Escapes with " + ex.ToString("N0") + " m/s to spare." : "Apoapsis: " + (ap > b.sphereOfInfluence ? "escape" : Phys.Km(ap - b.Radius)));
            if (GUILayout.Button("Sling"))
                Do("Sling", () => { Phys.Sling(v, slingDv); M.MaxStat("ringSling", slingDv); if (slingDv >= 500) MegaScenario.Count("ringSlings500"); Say("Released at +" + slingDv.ToString("N0") + " m/s"); });

            Head("Orbital ring: drop");
            dropLon = Slide("Longitude: " + dropLon.ToString("F1") + "° (ground at " + Phys.Terrain(b, 0, dropLon).ToString("N0") + " m)", dropLon, -180, 180, 0.1);
            bellyDown = GUILayout.Toggle(bellyDown, "Plane or rover: land belly down");
            if (GUILayout.Button("Ride down to the equator there"))
                Do("Drop", () => Phys.LowerTo(v, 0.01, dropLon, bellyDown));
        }
    }

    /// <summary>Finds the closest mass driver, checking twice a second and not on every GUI event.</summary>
    public class DriverList
    {
        float next; Vessel last, forShip;
        public Vessel Nearest(Vessel v)
        {
            if (Time.realtimeSinceStartup < next && forShip == v && last != null) return last;
            next = Time.realtimeSinceStartup + 0.5f; forShip = v; last = null;
            double best = Phys.DriverRange;
            foreach (Vessel o in FlightGlobals.Vessels)
            {
                if (o == v || !o.loaded || !o.LandedOrSplashed || !Phys.HasPart(o, Phys.DriverPart)) continue;
                double d = Phys.Sub(Phys.Pos(o), Phys.Pos(v)).magnitude;
                if (d < best) { best = d; last = o; }
            }
            return last;
        }
    }
}
