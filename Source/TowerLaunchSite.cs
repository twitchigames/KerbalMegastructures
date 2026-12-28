using System;
using System.Reflection;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// Makes a finished space tower a launch site of the game's own kind, like the Desert and Woomerang sites: a
    /// SpaceCenterFacility in the planetary system setup, with a spawn point on the lift deck at the tower's foot. It
    /// shows in the editor's launch site list, and a ship launched there appears on the lift, ready to ride up.
    /// Registered the way Kerbal Konstructs registers its sites. All by name, as these are not public API.
    /// </summary>
    public static class TowerLaunchSite
    {
        public const string Facility = "MegastructuresTower";
        static GameObject spawn; static string failed, registeredFor;

        public static string DisplayName(TowerSite t) { return "Space tower (" + t.name + ")"; }

        static Type T(string name)
        {
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = a.GetType(name, false);
                if (t != null) return t;
            }
            return null;
        }

        static Array Facilities(out object setup)
        {
            Type ps = T("PSystemSetup");
            setup = ps == null ? null : Late.GetStatic(ps, "Instance");
            return setup == null ? null : Late.Get(setup, "SpaceCenterFacilities") as Array;
        }

        static object Find(Array all) { if (all != null) foreach (object f in all) if (f != null && Convert.ToString(Late.Get(f, "facilityName")) == Facility) return f; return null; }

        /// <summary>True if the tower is in the game's list of launch sites.</summary>
        public static bool Registered { get { object s; return Find(Facilities(out s)) != null; } }

        /// <summary>
        /// The spawn point: an empty object on the lift deck, parented to the planet's terrain so it turns with the
        /// ground and is there in every scene, like the launch sites of the Space Center itself.
        /// </summary>
        static Transform Spot(TowerSite t)
        {
            CelestialBody b = t.Body;
            if (spawn == null)
            {
                spawn = new GameObject("MegaTowerLaunchSite");
                spawn.transform.SetParent((Transform)Late.Get(b.pqsController, "transform"));
                GameObject point = new GameObject("spawn"); point.transform.SetParent(spawn.transform);
                point.transform.localPosition = new Vector3(0, 0, 0); point.transform.localRotation = Quaternion.identity;
            }
            Vector3d o = b.GetWorldSurfacePosition(t.lat, t.lon, t.Floor + TowerDrawer.LiftDeck), up = Phys.Norm(Phys.Sub(o, Phys.Centre(b)));
            Vector3d n = Phys.Aim(b, t.lat, t.lon, 0, 0);
            spawn.transform.position = o;
            spawn.transform.rotation = Quaternion.LookRotation((Vector3)n, (Vector3)up);
            return spawn.transform;
        }

        /// <summary>Adds the finished tower to the launch sites, once. Safe to call every frame.</summary>
        public static void Register(TowerSite t)
        {
            if (t == null || !t.Open || failed == t.name) return;
            try
            {
                object setup; Array all = Facilities(out setup);
                if (all == null) return;
                // The game keeps its launch sites for the whole session, across saves: replace one left by another tower.
                string key = t.name + "@" + t.lat.ToString("R") + "," + t.lon.ToString("R");
                if (Find(all) != null) { if (registeredFor == key) return; Unregister(); all = Facilities(out setup); }
                registeredFor = key;
                CelestialBody b = t.Body;
                Type ft = T("PSystemSetup+SpaceCenterFacility"), st = T("PSystemSetup+SpaceCenterFacility+SpawnPoint");
                object f = Activator.CreateInstance(ft);
                // At launch the game turns the facility's "name" into one of its own fixed facilities, to check the
                // building's level and damage, and gives up on any name it does not know. So the tower answers to
                // "LaunchPad" there, like Kerbal Konstructs' sites did before it patched that check out; the site
                // is still found by facilityName. It comes after the real pad, so lookups of the pad still find that.
                Late.Set(f, "name", "LaunchPad"); Late.Set(f, "facilityName", Facility); Late.Set(f, "facilityDisplayName", DisplayName(t));
                Late.Set(f, "hostBody", b); Late.Set(f, "facilityPQS", b.pqsController); Late.Set(f, "pqsName", Convert.ToString(Late.Get(b.pqsController, "name")));
                Late.Set(f, "facilityTransform", Spot(t));
                Type ef = T("EditorFacility");
                if (ef != null) Late.Set(f, "editorFacility", Enum.Parse(ef, "VAB"));
                object p = Activator.CreateInstance(st);
                Late.Set(p, "name", Facility); Late.Set(p, "spawnTransformURL", "spawn");
                st.GetMethod("Setup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Invoke(p, new[] { f });
                MethodInfo lla = st.GetMethod("SetSpawnPointLatLonAlt", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (lla != null) lla.Invoke(p, null);
                Array points = Array.CreateInstance(st, 1); points.SetValue(p, 0);
                Late.Set(f, "spawnPoints", points);
                Array more = Array.CreateInstance(ft, all.Length + 1);
                Array.Copy(all, more, all.Length); more.SetValue(f, all.Length);
                Late.Set(setup, "SpaceCenterFacilities", more);
                Debug.Log("[Megastructures] " + DisplayName(t) + " added to the launch sites");
                Refresh();
            }
            catch (Exception e) { failed = t.name; Debug.LogException(e); Debug.Log("[Megastructures] Could not add the tower to the launch sites"); }
        }

        /// <summary>Takes the tower off the launch sites, if it was on them.</summary>
        public static void Unregister()
        {
            try
            {
                object setup; Array all = Facilities(out setup);
                object f = Find(all);
                if (f == null) return;
                Type ft = all.GetType().GetElementType();
                Array less = Array.CreateInstance(ft, all.Length - 1);
                int i = 0; foreach (object x in all) if (x != f) less.SetValue(x, i++);
                Late.Set(setup, "SpaceCenterFacilities", less);
                if (spawn != null) UnityEngine.Object.Destroy(spawn);
                spawn = null; failed = null; registeredFor = null;
                Refresh();
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>In the editor, has it rebuild its list of launch sites.</summary>
        static void Refresh()
        {
            if (HighLogic.LoadedScene != GameScenes.EDITOR) return;
            try
            {
                Type ed = T("EditorDriver");
                MethodInfo m = ed == null ? null : ed.GetMethod("setupValidLaunchSites", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
                if (m != null) m.Invoke(null, null);
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>The launch site the editor will launch from, by facility name.</summary>
        public static string Selected
        {
            get { try { object e = EditorFetch(); return e == null ? "" : Convert.ToString(Late.Get(e, "launchSiteName")); } catch (Exception) { return ""; } }
        }

        static object EditorFetch() { Type t = T("EditorLogic"); return t == null ? null : Late.GetStatic(t, "fetch"); }

        /// <summary>Sets the editor to launch from the tower, or back to the launch pad.</summary>
        public static void Select(bool tower)
        {
            object e = EditorFetch();
            if (e != null) Late.Set(e, "launchSiteName", tower ? Facility : "LaunchPad");
        }
    }
}
