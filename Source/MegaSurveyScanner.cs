using System;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// The survey scanner part. While it is on, has power and is low enough, it sweeps a strip of ground either side
    /// of the ship's path. SurveyDesk does the book-keeping; this does the switch, the spinning dish and the beam.
    /// </summary>
    public class MegaSurveyScanner : PartModule
    {
        const int Points = 17;
        public bool on;
        public string status = "Off";
        public float busyUntil;              // lit up while finding something new
        public double strip = 8000;          // metres either side of the track it is seeing
        Transform dish; Quaternion rest; float turn;
        LineRenderer sweep, fan; Material mat;
        bool broken;

        public static MegaSurveyScanner On(Vessel v)
        {
            MegaSurveyScanner any = null;
            foreach (Part p in v.parts)
            {
                MegaSurveyScanner s = p.GetComponent<MegaSurveyScanner>();
                if (s != null && (any == null || s.on)) any = s;
            }
            return any;
        }

        [KSPEvent]
        public void ToggleScan() { on = !on; status = on ? "Starting" : "Off"; Label(); }

        // For action groups, so the scanner can go on a key with the solar panels.
        [KSPAction("Survey scanner: toggle")]
        public void ToggleAction(KSPActionParam p) { ToggleScan(); }
        [KSPAction("Survey scanner: switch on")]
        public void OnAction(KSPActionParam p) { if (!on) ToggleScan(); }
        [KSPAction("Survey scanner: switch off")]
        public void OffAction(KSPActionParam p) { if (on) ToggleScan(); }

        // Button settings are applied by name, not in the attribute, so they do not depend on how KSP declares them.
        void Label()
        {
            BaseEvent e = Events["ToggleScan"];
            Late.Set(e, "guiActive", true);
            Late.Set(e, "guiName", on ? "Survey scanner: switch off" : "Survey scanner: switch on");
        }

        public override void OnStart(StartState state)
        {
            try
            {
                Label();
                foreach (Transform t in gameObject.GetComponentsInChildren<Transform>(true)) if (t.name == "dish") { dish = t; rest = t.localRotation; }
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        public override void OnSave(ConfigNode node) { node.AddValue("scanning", on ? 1 : 0); }
        public override void OnLoad(ConfigNode node) { on = Structure.Num(node, "scanning") > 0; }
        public override string GetInfo()
        {
            return "Maps worlds from orbit, then launch sites up close.\nIn orbit: maps a strip about " + (Cfg.MapWidth * 100).ToString("F0") + "% of your height each side\nUp close: " + Cfg.ScanSwath / 1000 + " km each side, below " + Cfg.ScanCeiling / 1000 + " km\nPower: " + Cfg.ScanPower + " EC a second";
        }

        LineRenderer Make(string name, int points)
        {
            if (mat == null) mat = new Material(Visuals.LineShader());
            GameObject g = new GameObject(name);
            LineRenderer l = g.AddComponent<LineRenderer>();
            l.material = mat; l.useWorldSpace = true; l.positionCount = points;
            return l;
        }

        void OnDestroy()
        {
            if (sweep != null) Destroy(sweep.gameObject);
            if (fan != null) Destroy(fan.gameObject);
            if (beam != null) Destroy(beam);
        }

        /// <summary>A steady draw of electric charge while it is working, scaled by time warp like any other part.</summary>
        void FixedUpdate()
        {
            if (broken || !on || !HighLogic.LoadedSceneIsFlight || !(status.StartsWith("Mapping") || status.StartsWith("Scanning"))) return;
            try
            {
                double dt = Convert.ToDouble(Late.GetStatic(typeof(TimeWarp), "fixedDeltaTime")), want = Cfg.ScanPower * dt;
                if (want > 0 && part.RequestResource("ElectricCharge", want) < want * 0.9) status = "No power";
            }
            catch (Exception e) { broken = true; Debug.LogException(e); }
        }

        void LateUpdate()
        {
            if (broken || !HighLogic.LoadedSceneIsFlight) return;
            try { Draw(); }
            catch (Exception e) { broken = true; Debug.LogException(e); OnDestroy(); }
        }

        GameObject beam; Mesh beamMesh; CelestialBody beamOn;

        /// <summary>
        /// On the map: a flat see-through triangle from the ship down to the north and south edges of the strip being
        /// mapped. It hangs off the planet's map model, so it does not swing or lag when the camera moves.
        /// </summary>
        void Cone(Vessel v)
        {
            CelestialBody b = v.mainBody;
            if (b.scaledBody == null) return;
            if (beam == null || beamOn != b)
            {
                if (beam != null) Destroy(beam);
                beam = new GameObject("MegaMapBeam"); beam.layer = 10; beamOn = b;      // scaled space, where the map is drawn
                beam.transform.SetParent(b.scaledBody.transform);
                beam.transform.localPosition = new Vector3(0, 0, 0); beam.transform.localRotation = Quaternion.identity; beam.transform.localScale = new Vector3(1, 1, 1);
                beamMesh = new Mesh();
                beam.AddComponent<MeshFilter>().sharedMesh = beamMesh;
                if (mat == null) mat = new Material(Visuals.LineShader());
                beam.AddComponent<MeshRenderer>().material = mat;
                Color top = new Color(0.35f, 0.8f, 1f, 0.1f), foot = new Color(0.35f, 0.8f, 1f, 0.32f);
                beamMesh.vertices = new Vector3[3];
                beamMesh.colors = new[] { top, foot, foot };
                beamMesh.triangles = new[] { 0, 1, 2, 0, 2, 1 };       // both sides
            }
            double edge = strip / b.Radius * 180 / Math.PI;
            Transform t = b.scaledBody.transform;
            Func<double, Vector3> ground = dl => { double la = Math.Max(-89.9, Math.Min(89.9, v.latitude + dl)); return t.InverseTransformPoint(Visuals.Scaled(b.GetWorldSurfacePosition(la, v.longitude, Phys.Terrain(b, la, v.longitude)))); };
            beamMesh.vertices = new[] { t.InverseTransformPoint(Visuals.Scaled(Phys.Pos(v))), ground(edge), ground(-edge) };
            beamMesh.RecalculateBounds();
        }

        void Draw()
        {
            Vessel v = part.vessel;
            bool active = on && v != null && v == FlightGlobals.ActiveVessel, map = (bool)Late.GetStatic(typeof(MapView), "MapIsEnabled");
            bool mapping = active && status.StartsWith("Mapping");
            // From orbit: nothing in the flight view, and on the map one see-through cone down to the strip being mapped.
            if (beam != null) beam.SetActive(mapping && map);
            if (mapping && map) Cone(v);
            bool show = active && !map && status.StartsWith("Scanning");
            if (on && dish != null && status != "No power")
            {
                turn = (turn + 90 * Time.deltaTime) % 360;
                dish.localRotation = rest * Quaternion.AngleAxis(turn, new Vector3(1, 0, 0));
            }
            if (!show)
            {
                if (sweep != null) { sweep.gameObject.SetActive(false); fan.gameObject.SetActive(false); }
                return;
            }
            if (sweep == null) { sweep = Make("MegaScanSweep", Points); fan = Make("MegaScanFan", 9); }
            sweep.gameObject.SetActive(true); fan.gameObject.SetActive(true);

            CelestialBody b = v.mainBody;
            Vector3d north = Phys.Aim(b, v.latitude, v.longitude, 0, 0), east = Phys.Aim(b, v.latitude, v.longitude, 90, 0), me = part.transform.position;
            double way = v.srfSpeed < 1 ? 90 : Math.Atan2(Vector3d.Dot(v.srf_velocity, east), Vector3d.Dot(v.srf_velocity, north)) * 180 / Math.PI;
            double high = Math.Max(20, v.altitude - Phys.Terrain(b, v.latitude, v.longitude));
            bool found = Time.realtimeSinceStartup < busyUntil;
            float pulse = 0.65f + 0.35f * (float)Math.Sin(Time.realtimeSinceStartup * 6);
            Color c = found ? new Color(0.4f, 1f, 0.5f, 0.8f * pulse) : new Color(0.35f, 0.8f, 1f, 0.45f * pulse), dim = new Color(c.r, c.g, c.b, c.a * 0.35f);
            sweep.startColor = c; sweep.endColor = c; fan.startColor = dim; fan.endColor = dim;
            sweep.widthMultiplier = (float)Math.Max(1.5, Math.Min(400, high * 0.006)); fan.widthMultiplier = (float)Math.Max(0.3, Math.Min(80, high * 0.0012));
            for (int i = 0; i < Points; i++)
            {
                double la, lo; ShotMath.Walk(v.latitude, v.longitude, way + 90, strip * (i - 8) / 8.0 / b.Radius, out la, out lo);
                Vector3d p = b.GetWorldSurfacePosition(la, lo, Phys.Terrain(b, la, lo) + 8);
                sweep.SetPosition(i, p);
                if (i % 4 == 0) { fan.SetPosition(i / 2, p); if (i > 0) fan.SetPosition(i / 2 - 1, me); }
            }
        }
    }
}
