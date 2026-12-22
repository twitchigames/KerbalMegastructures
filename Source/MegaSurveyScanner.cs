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
        Material mat;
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
            // Mapping from orbit sees north and south of the ship; a close pass sees either side of its track.
            double across = 0;
            if (status.StartsWith("Scanning") && v.srfSpeed > 1)
            {
                Vector3d north = Phys.Aim(b, v.latitude, v.longitude, 0, 0), east = Phys.Aim(b, v.latitude, v.longitude, 90, 0);
                across = Math.Atan2(Vector3d.Dot(v.srf_velocity, east), Vector3d.Dot(v.srf_velocity, north)) * 180 / Math.PI + 90;
            }
            Transform t = b.scaledBody.transform;
            Func<double, Vector3> ground = side => { double la, lo; ShotMath.Walk(v.latitude, v.longitude, across + side, strip / b.Radius, out la, out lo); return t.InverseTransformPoint(Visuals.Scaled(b.GetWorldSurfacePosition(la, lo, Phys.Terrain(b, la, lo)))); };
            beamMesh.vertices = new[] { t.InverseTransformPoint(Visuals.Scaled(Phys.Pos(v))), ground(0), ground(180) };
            beamMesh.RecalculateBounds();
        }

        /// <summary>
        /// The scanner shows nothing in the flight view. On the map, one see-through triangle from the ship down to the
        /// edges of the strip it is seeing: north and south when mapping from orbit, either side of the track on a close pass.
        /// </summary>
        void Draw()
        {
            Vessel v = part.vessel;
            bool active = on && v != null && v == FlightGlobals.ActiveVessel, map = (bool)Late.GetStatic(typeof(MapView), "MapIsEnabled");
            bool working = active && (status.StartsWith("Mapping") || status.StartsWith("Scanning"));
            if (beam != null) beam.SetActive(working && map);
            if (working && map) Cone(v);
            if (on && dish != null && status != "No power")
            {
                turn = (turn + 90 * Time.deltaTime) % 360;
                dish.localRotation = rest * Quaternion.AngleAxis(turn, new Vector3(1, 0, 0));
            }
        }
    }
}
