using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// Draws an elevator base as parts arrive: the anchor pad, the climber garage with its sliding roof, the power
    /// plant, crew quarters, the climber, and the two cable ribbons rising out of the roof.
    /// </summary>
    public class ElevatorStation : MonoBehaviour
    {
        public const double DeckHeight = 2, RibbonGap = 8, ShowWithin = 150000, NearCable = 60000;
        const int RibbonPoints = 41;
        const float RoofSlide = 7.2f;
        const string Models = "Megastructures/Station/";
        public ElevatorBase Site;
        GameObject root, climber, roofA, roofB;
        Light beacon;
        readonly Dictionary<string, GameObject> pieces = new Dictionary<string, GameObject>();
        readonly LineRenderer[] ribbons = new LineRenderer[2];
        readonly ClimberSounds sounds = new ClimberSounds();
        ElevatorBase built; int errors;
        static Material mat;

        static GameObject Model(string name)
        {
            GameObject g = Late.Call(GameDatabase.Instance, "GetModel", Models + name) as GameObject;
            if (g == null) throw new InvalidOperationException("Model missing: " + name);
            g.SetActive(true);
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 15;
            return g;
        }

        GameObject Put(string name, double x, double y, double z)
        {
            GameObject g = Model(name);
            g.transform.SetParent(root.transform);
            g.transform.localPosition = new Vector3((float)x, (float)y, (float)z); g.transform.localRotation = Quaternion.identity; g.transform.localScale = new Vector3(1, 1, 1);
            return g;
        }

        void Clear()
        {
            if (root != null) Destroy(root);
            if (climber != null) Destroy(climber);
            foreach (LineRenderer l in ribbons) if (l != null) Destroy(l.gameObject);
            ribbons[0] = ribbons[1] = null;
            sounds.Stop();
            root = climber = roofA = roofB = null; beacon = null; built = null; pieces.Clear();
        }

        void OnDestroy() { Clear(); }

        void LateUpdate()
        {
            if (errors > 3) return;
            try { Tick(); }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (++errors > 3) { Clear(); Debug.LogError("[Megastructures] Elevator base drawing switched off after repeated errors."); }
            }
        }

        ElevatorRide Ride { get { return ElevatorRide.Current != null && ElevatorRide.Current.site == Site ? ElevatorRide.Current : null; } }

        /// <summary>The base's own axes: x east, y up, z north, origin on the garage floor.</summary>
        void Frame(out Vector3d origin, out Vector3d north, out Vector3d up)
        {
            CelestialBody b = Site.Body;
            origin = b.GetWorldSurfacePosition(Site.lat, Site.lon, Site.Floor);
            up = Phys.Norm(Phys.Sub(origin, Phys.Centre(b)));
            north = Phys.Aim(b, Site.lat, Site.lon, 0, 0);
        }

        void Tick()
        {
            ElevatorBase s = MegaScenario.Instance == null ? null : Site;
            Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (s == null || v == null || s.Body == null || v.mainBody != s.Body) { if (root != null) Clear(); return; }
            Vector3d o, n, u; Frame(out o, out n, out u);
            ElevatorRide ride = Ride;
            double away = Phys.Sub(Phys.Pos(v), o).magnitude;
            if (away > ShowWithin && ride == null) { if (root != null) Clear(); return; }

            if (root == null || built != s) { Clear(); built = s; root = new GameObject("MegaElevatorBase"); }
            root.transform.position = o;
            root.transform.rotation = Quaternion.LookRotation((Vector3)n, (Vector3)u);

            Piece("marker", true, 30, 0, 30, 0, 0);
            Piece("anchor", s.AnchorDone, 0, 0, 0, 36, 36);
            Piece("garage", s.GarageDone, 0, 0, 0, 0, 0);
            Piece("power", s.PowerDone, 0, 0, -46, 40, 26);
            Piece("crew", s.crewed, 0, 0, 42, 26, 18);
            if (s.GarageDone && roofA == null) Roof();
            if (s.GarageDone && climber == null)
            {
                // Not a child of the base: thousands of kilometres up, a position measured from the ground in single
                // precision shakes. Placed in the world each frame instead, where the numbers near the camera are small.
                climber = Model("climber");
                climber.transform.localScale = new Vector3(1, 1, 1);
            }

            double doors = ride == null ? 0 : ride.DoorsOpen;
            if (roofA != null)
            {
                float slide = (float)(doors * doors * (3 - 2 * doors) * RoofSlide);
                roofA.transform.localPosition = new Vector3(0, (float)GarageRoof, 3.6f + slide);
                roofB.transform.localPosition = new Vector3(0, (float)GarageRoof, -3.6f - slide);
                beacon.intensity = doors > 0.001 && doors < 0.999 || ride != null && ride.phase == ElevatorRide.Phase.Doors ? ((int)(Time.realtimeSinceStartup * 4) % 2 == 0 ? 2.5f : 0) : 0;
            }
            if (climber != null)
            {
                // Under the ship as KSP draws it this frame, not where the climb says it should be: under heavy time warp
                // the ship moves kilometres each physics step, and the two would drift apart on screen.
                Vector3d at = ride == null ? o + u * DeckHeight : (Vector3d)ride.transform.position + u * (ride.Bottom + 0.15);
                climber.transform.position = at;
                climber.transform.rotation = root.transform.rotation;
            }
            Ribbons(s, o, u, n, v);
            Vector3d ship = ride == null ? o : (Vector3d)ride.transform.position;
            if (roofA != null) sounds.Tick(roofA.transform, ride, ship);
        }

        public const double GarageRoof = 24;

        void Piece(string key, bool show, double x, double y, double z, double wide, double deep)
        {
            if (!show || pieces.ContainsKey(key)) return;
            string model = key == "power" ? "station_power" : key == "crew" ? "station_crew" : key == "marker" ? "marker" : "elev_" + key;
            double floor = Site.Floor, top = 0;
            if (wide > 0)
            {
                // Lift side buildings to the highest ground under them, like the launch station does.
                top = Ground(x, z) - floor;
                for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) top = Math.Max(top, Ground(x + i * wide / 2, z + j * deep / 2) - floor);
                if (key == "anchor") top = 0;
            }
            else if (key == "marker") top = Ground(x, z) - floor;
            GameObject g = pieces[key] = Put(model, x, y + top, z);
            if (wide <= 0) return;
            Footings(x, z, wide, deep, top - 1);
            Lamp(g, 0, 22, 0, 70, 1.6f, new Color(1f, 0.9f, 0.72f, 1f));
        }

        /// <summary>Ground height above datum at metres east and north of the base.</summary>
        double Ground(double east, double north)
        {
            CelestialBody b = Site.Body; double la, lo;
            double d = Math.Sqrt(east * east + north * north), bearing = Math.Atan2(east, north) * 180 / Math.PI;
            ShotMath.Walk(Site.lat, Site.lon, bearing, d / b.Radius, out la, out lo);
            return Phys.Terrain(b, la, lo);
        }

        void Footings(double x0, double z0, double wide, double deep, double top)
        {
            int nx = (int)Math.Ceiling(wide / 10), nz = (int)Math.Ceiling(deep / 10);
            double w = wide / nx, d = deep / nz, floor = Site.Floor;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    double x = x0 - wide / 2 + w * (i + 0.5), z = z0 - deep / 2 + d * (j + 0.5), low = Ground(x, z) - floor;
                    for (int k = 0; k < 4; k++) low = Math.Min(low, Ground(x + (k % 2 - 0.5) * w, z + (k / 2 - 0.5) * d) - floor);
                    int n = Math.Min(20, (int)Math.Ceiling((top - low + 1.5) / 5));
                    for (int k = 0; k < n; k++)
                        Put("footing", x, top - k * 5, z).transform.localScale = new Vector3((float)(w / 10), 1, (float)(d / 10));
                }
        }

        static Light Lamp(GameObject on, float x, float y, float z, float range, float power, Color c)
        {
            GameObject lamp = new GameObject("MegaLight");
            lamp.transform.SetParent(on.transform); lamp.transform.localPosition = new Vector3(x, y, z);
            Light l = lamp.AddComponent<Light>();
            l.type = LightType.Point; l.range = range; l.intensity = power; l.color = c;
            return l;
        }

        void Roof()
        {
            roofA = Put("elev_roof", 0, GarageRoof, 3.6);
            roofB = Put("elev_roof", 0, GarageRoof, -3.6); roofB.transform.localRotation = Quaternion.AngleAxis(180, new Vector3(0, 1, 0));
            beacon = Lamp(pieces["garage"], 0, (float)GarageRoof + 3, 0, 60, 0, new Color(1f, 0.5f, 0.1f, 1f));
            Lamp(pieces["garage"], 0, 14, 0, 40, 1.4f, new Color(1f, 0.93f, 0.8f, 1f));
        }

        /// <summary>Two cable ribbons from the anchor blocks up into the sky, or down from the sky while the cable is being lowered.</summary>
        void Ribbons(ElevatorBase s, Vector3d o, Vector3d u, Vector3d n, Vessel v)
        {
            double top = s.tail - s.Body.Radius - s.Floor;
            double tip = s.radius <= 0 ? double.MaxValue : s.radius - s.Lowered(Planetarium.GetUniversalTime()) * (s.radius - s.Body.Radius - s.Floor) - s.Body.Radius - s.Floor;
            // Only the stretch near the camera: from a little below the viewer's height to a little above.
            double eye = Math.Max(0, Vector3d.Dot(Phys.Sub(Phys.Pos(v), o), u)), from = Math.Max(Math.Max(0, tip), eye - NearCable), to = Math.Min(top, eye + NearCable);
            bool show = (s.deployed || s.Deploying) && to > from && Phys.Sub(Phys.Pos(v), o + u * eye).magnitude < NearCable && !(bool)Late.GetStatic(typeof(MapView), "MapIsEnabled");
            Vector3d east = Phys.Cross(u, n);
            for (int i = 0; i < 2; i++)
            {
                if (ribbons[i] == null)
                {
                    if (!show) continue;
                    if (mat == null) mat = new Material(Visuals.LineShader());
                    ribbons[i] = new GameObject("MegaRibbon").AddComponent<LineRenderer>();
                    ribbons[i].material = mat; ribbons[i].useWorldSpace = true; ribbons[i].positionCount = RibbonPoints;
                    ribbons[i].startColor = new Color(0.75f, 0.85f, 0.95f, 1f); ribbons[i].endColor = new Color(0.55f, 0.85f, 1f, 0.25f);
                }
                ribbons[i].gameObject.SetActive(show);
                if (!show) continue;
                Vector3d foot = o + east * (i == 0 ? -RibbonGap : RibbonGap) + u * 3;
                double seen = Phys.Sub(Phys.Sub(Phys.Pos(v), foot), u * eye).magnitude + 30;      // across from the cable, not along it
                ribbons[i].widthMultiplier = (float)Math.Max(0.6, seen * 0.0012);
                // Many short pieces, close together near the camera and spreading out with distance. One long piece would
                // be turned to face the camera from its far-off ends only, and twists into a wedge where it passes close by.
                double c = Math.Max(from, Math.Min(to, eye)), last = double.NaN;
                List<double> at = new List<double>();
                for (int k = 0; k < RibbonPoints; k++)
                {
                    double f = (k - (RibbonPoints - 1) / 2.0) / ((RibbonPoints - 1) / 2.0), along = Math.Max(from, Math.Min(to, c + f * f * f * NearCable));
                    if (!(Math.Abs(along - last) < 0.5)) at.Add(along);        // no zero-length pieces where it is cut off at the ends
                    last = along;
                }
                ribbons[i].positionCount = at.Count;
                for (int k = 0; k < at.Count; k++) ribbons[i].SetPosition(k, foot + u * at[k]);
            }
        }

        /// <summary>The flattest place to set a ship down beside the base, clear of the buildings.</summary>
        public static void Parking(ElevatorBase s, out double lat, out double lon)
        {
            CelestialBody b = s.Body; double best = double.MaxValue; lat = s.lat; lon = s.lon;
            for (double d = 120; d <= 800; d += 60)
                for (double a = 50; a <= 130; a += 20)
                {
                    double la, ln; ShotMath.Walk(s.lat, s.lon, a, d / b.Radius, out la, out ln);
                    double q = Survey.Spread(b, la, ln, 12) + d / 1000;
                    if (q < best) { best = q; lat = la; lon = ln; }
                }
        }
    }

    /// <summary>
    /// The climber's sounds: the launch klaxon and the roof grinding open, a rolling hum that climbs in pitch with
    /// speed, and a clank when the clamps let go.
    /// </summary>
    public class ClimberSounds
    {
        const string Path = "Megastructures/Sounds/";
        GameObject roofSpot, shipSpot;
        AudioSource klaxon, doors, hum, release;
        bool broken, paused, wasDoors, wasMoving;
        Vector3d lastShip;

        static float Volume
        {
            get { try { return Convert.ToSingle(Late.GetStatic(typeof(GameSettings), "SHIP_VOLUME")); } catch (Exception) { return 1; } }
        }

        static AudioSource Make(GameObject on, string clip, bool loop, float near)
        {
            AudioClip c = GameDatabase.Instance.GetAudioClip(Path + clip);
            if (c == null) throw new InvalidOperationException("Sound missing: " + clip);
            AudioSource s = on.AddComponent<AudioSource>();
            s.clip = c; s.loop = loop; s.playOnAwake = false;
            s.spatialBlend = 1; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = near; s.maxDistance = near * 25; s.dopplerLevel = 0;
            return s;
        }

        public void Tick(Transform roof, ElevatorRide ride, Vector3d ship)
        {
            if (broken || roof == null) return;
            try { Step(roof, ride, ship); }
            catch (Exception e) { broken = true; Debug.LogError("[Megastructures] Climber sounds switched off."); Debug.LogException(e); Stop(); }
        }

        void Step(Transform roof, ElevatorRide ride, Vector3d ship)
        {
            if (roofSpot == null)
            {
                roofSpot = new GameObject("MegaRoofSounds"); roofSpot.transform.SetParent(roof); roofSpot.transform.localPosition = new Vector3(0, 2, 0);
                shipSpot = new GameObject("MegaClimberSounds");
                klaxon = Make(roofSpot, "klaxon", true, 40); doors = Make(roofSpot, "doors", false, 30);
                hum = Make(shipSpot, "climber", true, 40); release = Make(shipSpot, "release", false, 40);
            }
            bool pause = Time.timeScale == 0;
            if (pause != paused)
            {
                paused = pause;
                foreach (AudioSource s in new[] { klaxon, doors, hum, release }) { if (pause) s.Pause(); else s.UnPause(); }
            }
            if (pause) return;
            float v = Volume;
            bool inDoors = ride != null && ride.phase == ElevatorRide.Phase.Doors, moving = ride != null && ride.phase == ElevatorRide.Phase.Moving;
            if (ride != null) { shipSpot.transform.position = ship; lastShip = ship; }
            if (inDoors && !wasDoors) { klaxon.volume = 0.7f * v; klaxon.Play(); doors.volume = 0.6f * v; doors.Play(); }
            if (moving && !wasMoving) { hum.volume = 0; hum.pitch = 0.5f; hum.Play(); }
            if (moving)
            {
                double f = Math.Min(1, Math.Abs(ride.speed) / Cfg.ClimbSpeed);
                hum.pitch = (float)(0.5 + 1.3 * f);
                hum.volume = (float)(0.35 + 0.45 * f) * v;
                if (klaxon.isPlaying && ride.Height - ride.site.Floor > 150) klaxon.Stop();
            }
            if (wasMoving && !moving)
            {
                hum.Stop(); klaxon.Stop();
                if (ride == null) { shipSpot.transform.position = lastShip; release.volume = 0.9f * v; release.Play(); }      // let go
            }
            wasDoors = inDoors; wasMoving = moving;
        }

        public void Stop()
        {
            if (roofSpot != null) UnityEngine.Object.Destroy(roofSpot);
            if (shipSpot != null) UnityEngine.Object.Destroy(shipSpot);
            roofSpot = shipSpot = null; wasDoors = wasMoving = false;
        }
    }
}
