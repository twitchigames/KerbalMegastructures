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
        /// <summary>The name of the site being steered to, or null.</summary>
        public static string Current { get; private set; }

        static Type navType;
        static object Nav()
        {
            if (navType == null)
                foreach (System.Reflection.Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type t = a.GetType("NavWaypoint", false); if (t != null) { navType = t; break; }
                }
            return navType == null ? null : Late.GetStatic(navType, "fetch");
        }

        /// <summary>Steers to a place on a world. False if the game's navigation could not be switched on; the waypoint is still on the map.</summary>
        public static bool To(CelestialBody b, double lat, double lon, string name)
        {
            Clear();
            wp = new Waypoint();
            wp.celestialName = b.name; wp.latitude = lat; wp.longitude = lon; wp.altitude = 0; wp.height = Phys.Terrain(b, lat, lon);
            wp.name = name; wp.id = "vessel"; wp.seed = 1203; wp.index = 0;
            wp.isOnSurface = true; wp.isNavigatable = true; wp.visible = true;
            Current = name;
            try { WaypointManager.AddWaypoint(wp); } catch (Exception e) { Debug.LogException(e); }
            try
            {
                object nav = Nav();
                if (nav == null) return false;
                Late.Call(nav, "Setup", wp);
                Late.Call(nav, "Activate");
                return true;
            }
            catch (Exception e) { Debug.Log("[Megastructures] Could not switch on navigation to " + name + ": " + e.Message); return false; }
        }

        /// <summary>Stops steering to our site and takes its waypoint off the map.</summary>
        public static void Clear()
        {
            if (wp == null) { Current = null; return; }
            try { object nav = Nav(); if (nav != null) Late.Call(nav, "Deactivate"); } catch (Exception) { }
            try { WaypointManager.RemoveWaypoint(wp); } catch (Exception) { }
            wp = null; Current = null;
        }
    }
}
