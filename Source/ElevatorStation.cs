using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// Draws an elevator base as parts arrive: the anchor pad, the climber garage with its sliding roof, the power
    /// plant, crew quarters, the climber, the two cable ribbons rising out of the roof, the terminal at the top in
    /// stationary orbit and the weight at the far end of the cable.
    /// </summary>
    public class ElevatorStation : MonoBehaviour
    {
        public const double DeckHeight = 2, RibbonGap = 8, ShowWithin = 150000, NearCable = 60000, TopGap = 40;
        const int RibbonPoints = 41;
        const float RoofSlide = 7.2f;
        const string Models = "Megastructures/Station/";
        public ElevatorBase Site;
        GameObject root, climber, roofA, roofB, top, tail;
        Light beacon;
        readonly Dictionary<string, GameObject> pieces = new Dictionary<string, GameObject>();
        readonly GameObject[] ribbons = new GameObject[2];
        readonly Mesh[] ribbonMesh = new Mesh[2];
        readonly ClimberSounds sounds = new ClimberSounds();
        ElevatorBase built; int errors;
        static Material mat;

        internal static GameObject Model(string name)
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
            if (top != null) Destroy(top);
            if (tail != null) Destroy(tail);
            foreach (GameObject l in ribbons) if (l != null) Destroy(l);
            ribbons[0] = ribbons[1] = null; ribbonMesh[0] = ribbonMesh[1] = null;
            sounds.Stop();
            root = climber = roofA = roofB = top = tail = null; beacon = null; built = null; pieces.Clear();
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
            // Shown near the base, and anywhere along the cable once it is up: at the top terminal as much as at the bottom.
            double height = s.tail - s.Body.Radius - s.Floor, along = Math.Max(0, Math.Min(height, Vector3d.Dot(Phys.Sub(Phys.Pos(v), o), u)));
            bool byCable = (s.deployed || s.Deploying) && Phys.Sub(Phys.Pos(v), o + u * along).magnitude < ShowWithin;
            if (away > ShowWithin && ride == null && !byCable) { if (root != null) Clear(); return; }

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
            Ends(s, u, v);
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

        /// <summary>
        /// The terminal in stationary orbit, just above where the climber stops, and the weight at the far end of the
        /// cable. Both placed in the world each frame, like the climber: far from the base, so not its children.
        /// </summary>
        void Ends(ElevatorBase s, Vector3d u, Vessel v)
        {
            bool up = s.deployed || s.Deploying;
            Vector3d centre = Phys.Centre(s.Body), me = Phys.Pos(v);
            Vector3d topAt = centre + u * (s.radius + TopGap), tailAt = centre + u * s.tail;
            bool showTop = up && s.radius > 0 && Phys.Sub(me, topAt).magnitude < ShowWithin;
            bool showTail = up && s.tail > 0 && Phys.Sub(me, tailAt).magnitude < ShowWithin;
            if (showTop && top == null) top = Model("elev_top");
            if (showTail && tail == null) tail = Model("elev_tail");
            if (top != null) { top.SetActive(showTop); if (showTop) { top.transform.position = topAt; top.transform.rotation = root.transform.rotation; } }
            if (tail != null) { tail.SetActive(showTail); if (showTail) { tail.transform.position = tailAt; tail.transform.rotation = root.transform.rotation; } }
        }

        /// <summary>
        /// Two cable ribbons from the anchor blocks up into the sky, or down from the sky while the cable is being lowered.
        /// Each is a fixed cross of two thin strips, not a line turned to face the camera: looked at along its length a
        /// line twists into wedges and triangles, and a cross just shrinks away. Where it is cut off, a long way above
        /// or below the camera, it fades out instead of ending.
        /// </summary>
        void Ribbons(ElevatorBase s, Vector3d o, Vector3d u, Vector3d n, Vessel v)
        {
            double top = s.tail - s.Body.Radius - s.Floor;
            double tip = s.radius <= 0 ? double.MaxValue : s.radius - s.Lowered(Planetarium.GetUniversalTime()) * (s.radius - s.Body.Radius - s.Floor) - s.Body.Radius - s.Floor;
            // Only the stretch near the camera: from a little below the viewer's height to a little above.
            Vector3d me = Phys.Pos(v);
            double eye = Math.Max(0, Vector3d.Dot(Phys.Sub(me, o), u)), from = Math.Max(Math.Max(0, tip), eye - NearCable), to = Math.Min(top, eye + NearCable);
            bool show = (s.deployed || s.Deploying) && to > from && Phys.Sub(me, o + u * Math.Min(eye, top)).magnitude < NearCable && !(bool)Late.GetStatic(typeof(MapView), "MapIsEnabled");
            Vector3d east = Phys.Cross(u, n);
            bool cutLow = from > Math.Max(0, tip) + 1, cutHigh = to < top - 1;
            for (int i = 0; i < 2; i++)
            {
                if (ribbons[i] == null)
                {
                    if (!show) continue;
                    ribbons[i] = new GameObject("MegaRibbon"); ribbons[i].layer = 15;
                    ribbonMesh[i] = new Mesh();
                    ribbons[i].AddComponent<MeshFilter>().sharedMesh = ribbonMesh[i];
                    ribbons[i].AddComponent<MeshRenderer>().material = Visuals.LatticeMaterial();      // the same Hoytether net as the skyhook
                }
                ribbons[i].SetActive(show);
                if (!show) continue;
                Vector3d foot = o + east * (i == 0 ? -RibbonGap : RibbonGap) + u * 3;
                // Points close together near the camera, spreading out with distance.
                double c = Math.Max(from, Math.Min(to, eye)), last = double.NaN;
                List<double> at = new List<double>();
                for (int k = 0; k < RibbonPoints; k++)
                {
                    double f = (k - (RibbonPoints - 1) / 2.0) / ((RibbonPoints - 1) / 2.0), al = Math.Max(from, Math.Min(to, c + f * f * f * NearCable));
                    if (!(Math.Abs(al - last) < 0.5)) at.Add(al);        // no zero-length pieces where it is cut off at the ends
                    last = al;
                }
                // Built around the point level with the camera, so the numbers stay small where precision shows.
                Vector3d mid = foot + u * c;
                ribbons[i].transform.position = mid; ribbons[i].transform.rotation = Quaternion.identity;
                int m = at.Count;
                Vector3[] verts = new Vector3[m * 4]; Color[] cols = new Color[m * 4]; Vector2[] uvs = new Vector2[m * 4];
                // The net's pattern counts from a whole number of diamonds below the camera, so the numbers stay small
                // and the pattern stays put on the cable as the camera moves.
                double tile = Visuals.LatticeTile, start = Math.Floor(c / tile) * tile;
                float lit = Visuals.Lit(Visuals.SunDot(s.Body, o), s.Body.Radius, c + s.Floor);
                double fade = NearCable * 0.35;
                for (int k = 0; k < m; k++)
                {
                    Vector3d p = foot + u * at[k];
                    double w = Math.Max(Visuals.CableWidth, (Phys.Sub(p, me).magnitude + 30) * 0.0012) * 0.5;      // its real width close by, about the same size on screen far off
                    double a = 1;
                    if (cutLow) a = Math.Min(a, (at[k] - from) / fade);
                    if (cutHigh) a = Math.Min(a, (to - at[k]) / fade);
                    a = Math.Max(0, Math.Min(1, a));
                    Vector3d l = u * (at[k] - c);
                    verts[k * 4] = (Vector3)(l + east * -w); verts[k * 4 + 1] = (Vector3)(l + east * w);
                    verts[k * 4 + 2] = (Vector3)(l + n * -w); verts[k * 4 + 3] = (Vector3)(l + n * w);
                    Color col = Visuals.Dim(Visuals.LatticeColour, lit); col.a = (float)a;
                    for (int j = 0; j < 4; j++) cols[k * 4 + j] = col;
                    float along = (float)(at[k] - start);       // metres: the material repeats the net every LatticeTile metres
                    uvs[k * 4] = new Vector2 { x = along, y = 0 }; uvs[k * 4 + 1] = new Vector2 { x = along, y = 1 };
                    uvs[k * 4 + 2] = new Vector2 { x = along, y = 0 }; uvs[k * 4 + 3] = new Vector2 { x = along, y = 1 };
                }
                List<int> tris = new List<int>();
                for (int k = 0; k + 1 < m; k++)
                    for (int j = 0; j < 4; j += 2)
                    {
                        int a0 = k * 4 + j, a1 = a0 + 1, b0 = a0 + 4, b1 = b0 + 1;
                        tris.AddRange(new[] { a0, a1, b1, a0, b1, b0, a0, b1, a1, a0, b0, b1 });     // both sides
                    }
                Mesh mesh = ribbonMesh[i];
                mesh.Clear();
                mesh.vertices = verts; mesh.colors = cols; mesh.uv = uvs; mesh.triangles = tris.ToArray();
                mesh.RecalculateBounds();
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
