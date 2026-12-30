using System;
using FinePrint;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// Target the site: KSP cannot set a place on the ground as the target, but its waypoint navigation can steer to
    /// one, with a marker on the navball and the distance. One waypoint of our own at a time.
    /// </summary>
    public static class Navigate
    {
        static Waypoint wp;
        static object target;               // the game's own PositionTarget, when it has one
        static CelestialBody tBody; static double tLat, tLon, tAlt; static float nextUpdate;
        /// <summary>The name of the site being steered to, or null.</summary>
        public static string Current { get; private set; }

        static object Fetch() { try { return Late.GetStatic(typeof(FlightGlobals), "fetch"); } catch (Exception) { return null; } }

        static Type Find(string name)
        {
            foreach (System.Reflection.Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = a.GetType(name, false); if (t != null) return t;
            }
            return null;
        }

        /// <summary>
        /// Targets a place: the game's own position target where it has one, so the navball shows the target marker
        /// and target speed, as for a ship; otherwise a waypoint, which steers there. Alt is metres above the ground.
        /// </summary>
        /// <summary>Makes a vessel the target, as clicking it on the map would.</summary>
        public static bool Ship(Vessel v)
        {
            try
            {
                Clear();
                foreach (System.Reflection.MethodInfo m in typeof(FlightGlobals).GetMethods())
                    if (m.Name == "SetVesselTarget" && m.GetParameters().Length >= 1 && m.GetParameters()[0].ParameterType.IsAssignableFrom(v.GetType()))
                    {
                        object[] args = new object[m.GetParameters().Length]; args[0] = v;
                        for (int i = 1; i < args.Length; i++) args[i] = m.GetParameters()[i].ParameterType == typeof(bool) ? (object)false : null;
                        m.Invoke(m.IsStatic ? null : Fetch(), args);
                        return true;
                    }
            }
            catch (Exception e) { Debug.LogException(e); }
            return false;
        }

        public static bool To(CelestialBody b, double lat, double lon, double alt, string name)
        {
            Clear();
            Current = name; tBody = b; tLat = lat; tLon = lon; tAlt = alt;
            if (AsTarget(name)) return true;
            target = null;
            return AsWaypoint(b, lat, lon, alt, name);
        }

        /// <summary>The game's PositionTarget, set as the ship's target.</summary>
        static bool AsTarget(string name)
        {
            try
            {
                Type pt = Find("PositionTarget");
                if (pt == null || Fetch() == null) return false;
                target = Activator.CreateInstance(pt, name);
                if (!Place()) { target = null; return false; }
                foreach (System.Reflection.MethodInfo m in typeof(FlightGlobals).GetMethods())
                    if (m.Name == "SetVesselTarget" && m.GetParameters().Length >= 1 && m.GetParameters()[0].ParameterType.IsAssignableFrom(pt))
                    {
                        object[] args = new object[m.GetParameters().Length]; args[0] = target;
                        for (int i = 1; i < args.Length; i++) args[i] = m.GetParameters()[i].ParameterType == typeof(bool) ? (object)false : null;
                        m.Invoke(m.IsStatic ? null : Fetch(), args);
                        return true;
                    }
                target = null; return false;
            }
            catch (Exception e) { Debug.Log("[Megastructures] Could not set a position target: " + e.Message); target = null; return false; }
        }

        /// <summary>Moves the position target onto the place, at its height where the game allows a height.</summary>
        static bool Place()
        {
            if (target == null || tBody == null) return false;
            Type pt = target.GetType();
            // With a height, if there is such an Update; else by world position; else on the ground.
            System.Reflection.MethodInfo m4 = pt.GetMethod("Update", new[] { typeof(CelestialBody), typeof(double), typeof(double), typeof(double) });
            if (m4 != null) { m4.Invoke(target, new object[] { tBody, tLat, tLon, tAlt }); return true; }
            System.Reflection.MethodInfo mv = pt.GetMethod("Update", new[] { typeof(Vector3d) });
            if (mv != null && tAlt > 0) { mv.Invoke(target, new object[] { tBody.GetWorldSurfacePosition(tLat, tLon, Phys.Terrain(tBody, tLat, tLon) + tAlt) }); return true; }
            System.Reflection.MethodInfo m3 = pt.GetMethod("Update", new[] { typeof(CelestialBody), typeof(double), typeof(double) });
            if (m3 != null) { m3.Invoke(target, new object[] { tBody, tLat, tLon }); return true; }
            return false;
        }

        /// <summary>Called every frame in flight: keeps the target on its place as the world turns.</summary>
        public static void Tick()
        {
            if (target == null || Time.realtimeSinceStartup < nextUpdate) return;
            nextUpdate = Time.realtimeSinceStartup + 0.5f;
            try { Place(); } catch (Exception) { }
        }

        static bool AsWaypoint(CelestialBody b, double lat, double lon, double alt, string name)
        {
            wp = new Waypoint();
            wp.celestialName = b.name; wp.latitude = lat; wp.longitude = lon; wp.altitude = alt; wp.height = Phys.Terrain(b, lat, lon);
            wp.name = name; wp.id = "vessel"; wp.seed = 1203; wp.index = 0;
            wp.isOnSurface = alt <= 0; wp.isNavigatable = true; wp.visible = true;
            try { WaypointManager.AddWaypoint(wp); } catch (Exception e) { Debug.LogException(e); }
            try
            {
                Type nt = Find("NavWaypoint");
                object nav = nt == null ? null : Late.GetStatic(nt, "fetch");
                if (nav == null) return false;
                Late.Call(nav, "Setup", wp);
                Late.Call(nav, "Activate");
                return true;
            }
            catch (Exception e) { Debug.Log("[Megastructures] Could not switch on navigation to " + name + ": " + e.Message); return false; }
        }

        /// <summary>Stops targeting our site.</summary>
        public static void Clear()
        {
            if (target != null)
            {
                try
                {
                    Vessel v = FlightGlobals.ActiveVessel;
                    object now = v == null ? null : Late.Get(v, "targetObject");
                    if (now == target)
                        foreach (System.Reflection.MethodInfo m in typeof(FlightGlobals).GetMethods())
                            if (m.Name == "SetVesselTarget") { object[] a = new object[m.GetParameters().Length]; for (int i = 1; i < a.Length; i++) a[i] = m.GetParameters()[i].ParameterType == typeof(bool) ? (object)false : null; m.Invoke(m.IsStatic ? null : Fetch(), a); break; }
                }
                catch (Exception) { }
                target = null;
            }
            if (wp != null)
            {
                try { Type nt = Find("NavWaypoint"); object nav = nt == null ? null : Late.GetStatic(nt, "fetch"); if (nav != null) Late.Call(nav, "Deactivate"); } catch (Exception) { }
                try { WaypointManager.RemoveWaypoint(wp); } catch (Exception) { }
                wp = null;
            }
            Current = null; tBody = null;
        }
    }
}
