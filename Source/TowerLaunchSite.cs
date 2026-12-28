using System;
using System.Reflection;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// Makes a finished space tower a launch site. With Making History installed it becomes a real one, of the same
    /// kind as the Desert and Woomerang sites: a LaunchSite on a PQSCity2 object at the tower's foot, added through
    /// PSystemSetup.AddLaunchSite, as Squad's notes for modders describe. It is listed in the editor, and the game
    /// launches the ship there itself. Without Making History the game will not take a mod's launch site, so the ship
    /// launches from the pad and the mod moves it to the tower once it has settled.
    /// All by name, as none of this is in the public API the mod builds against.
    /// </summary>
    public static class TowerLaunchSite
    {
        public const string Facility = "MegastructuresTower";
        /// <summary>
        /// Off until issue #1 is fixed: the game accepts the site but it is broken (its PQSCity2 is not attached to the
        /// planet, so the spawn point has no position, and the editor does not list it). Launches go by way of the pad.
        /// </summary>
        public static bool Enabled = false;
        static GameObject anchor; static string failed, registeredFor;
        static bool tried;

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

        static object Setup() { Type ps = T("PSystemSetup"); return ps == null ? null : Late.GetStatic(ps, "Instance"); }

        static object Find(object setup)
        {
            if (setup == null) return null;
            System.Collections.IEnumerable all = Late.Get(setup, "LaunchSites") as System.Collections.IEnumerable;
            if (all != null) foreach (object s in all) if (s != null && Convert.ToString(Late.Get(s, "name")) == Facility) return s;
            return null;
        }

        /// <summary>True once the tower is one of the game's own launch sites (needs Making History).</summary>
        public static bool Registered { get { try { return Find(Setup()) != null; } catch (Exception) { return false; } } }

        static void SetIf(object o, string name, object value) { try { Late.Set(o, name, value); } catch (MissingMemberException) { } }
        static void CallIf(object o, string name) { MethodInfo m = o.GetType().GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null); if (m != null) m.Invoke(o, null); }

        /// <summary>Adds the finished tower to the launch sites, once. Safe to call every frame.</summary>
        public static void Register(TowerSite t)
        {
            if (!Enabled || t == null || !t.Open || failed == t.name) return;
            try
            {
                object setup = Setup();
                if (setup == null) return;
                // The game keeps its launch sites for the whole session, across saves: replace one left by another tower.
                string key = t.name + "@" + t.lat.ToString("R") + "," + t.lon.ToString("R");
                if (Find(setup) != null) { if (registeredFor == key) return; Unregister(); }
                if (tried && registeredFor == key) return;
                tried = true; registeredFor = key;

                CelestialBody b = t.Body; object pqs = b.pqsController;
                Transform pqsT = (Transform)Late.Get(pqs, "transform");
                // The anchor: a PQSCity2 at the foot of the tower, parented to the planet's terrain like the stock sites.
                anchor = new GameObject(Facility);
                anchor.transform.SetParent(pqsT);
                GameObject point = new GameObject("spawn"); point.transform.SetParent(anchor.transform);
                point.transform.localPosition = new Vector3(0, 0, 0); point.transform.localRotation = Quaternion.identity;
                Type cityT = T("PQSCity2");
                object city = typeof(GameObject).GetMethod("AddComponent", new[] { typeof(Type) }).Invoke(anchor, new object[] { cityT });
                SetIf(city, "sphere", pqs); SetIf(city, "modEnabled", true);
                SetIf(city, "lat", t.lat); SetIf(city, "lon", t.lon); SetIf(city, "alt", t.Floor + TowerDrawer.LiftDeck);
                SetIf(city, "up", new Vector3(0, 1, 0)); SetIf(city, "rotation", 0.0); SetIf(city, "snapToSurface", false);
                SetIf(city, "objectName", Facility); SetIf(city, "displayobjectName", DisplayName(t));
                Type lod = T("PQSCity2+LodObject");
                if (lod != null) SetIf(city, "objects", Array.CreateInstance(lod, 0));
                CallIf(city, "OnSetup"); CallIf(city, "Orientate");

                Type siteT = T("LaunchSite"), spawnT = T("LaunchSite+SpawnPoint"), ef = T("EditorFacility");
                object sp = Activator.CreateInstance(spawnT);
                Late.Set(sp, "name", Facility); Late.Set(sp, "spawnTransformURL", "spawn");
                Array points = Array.CreateInstance(spawnT, 1); points.SetValue(sp, 0);
                ConstructorInfo make = null;
                foreach (ConstructorInfo c in siteT.GetConstructors()) if (c.GetParameters().Length == 6) make = c;
                object site = make.Invoke(new object[] { Facility, Convert.ToString(Late.Get(pqs, "name")), DisplayName(t), points, Facility, Enum.Parse(ef, "VAB") });
                Array pqsList = Array.CreateInstance(pqs.GetType(), 1); pqsList.SetValue(pqs, 0);
                object ok = siteT.GetMethod("Setup", BindingFlags.Public | BindingFlags.Instance).Invoke(site, new[] { city, pqsList });
                CallIf(site, "SetSpawnPointsLatLonAlt");
                bool added = (bool)setup.GetType().GetMethod("AddLaunchSite", BindingFlags.Public | BindingFlags.Instance).Invoke(setup, new[] { site });
                if (!added)
                {
                    UnityEngine.Object.Destroy(anchor); anchor = null;
                    Debug.Log("[Megastructures] The game did not take the tower as a launch site (Making History not installed?). Launches will go by way of the pad.");
                    return;
                }
                Debug.Log("[Megastructures] " + DisplayName(t) + " added to the launch sites" + (Equals(ok, false) ? ", though its setup reported a problem" : ""));
                Refresh();
            }
            catch (Exception e)
            {
                failed = t.name; Debug.LogException(e);
                Debug.Log("[Megastructures] Could not add the tower to the launch sites. Launches will go by way of the pad.");
                if (anchor != null) { UnityEngine.Object.Destroy(anchor); anchor = null; }
            }
        }

        /// <summary>Takes the tower off the launch sites, if it was on them.</summary>
        public static void Unregister()
        {
            try
            {
                object setup = Setup();
                if (Find(setup) != null) setup.GetType().GetMethod("RemoveLaunchSite", new[] { typeof(string) }).Invoke(setup, new object[] { Facility });
                if (anchor != null) UnityEngine.Object.Destroy(anchor);
                anchor = null; failed = null; registeredFor = null; tried = false;
                Refresh();
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>In the editor, has it rebuild its list of launch sites. Also called on entering the editor.</summary>
        public static void Refresh()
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

        /// <summary>The launch site the editor will launch from.</summary>
        public static string Selected
        {
            get { try { object e = EditorFetch(); return e == null ? "" : Convert.ToString(Late.Get(e, "launchSiteName")); } catch (Exception) { return ""; } }
        }

        static object EditorFetch() { Type t = T("EditorLogic"); return t == null ? null : Late.GetStatic(t, "fetch"); }

        /// <summary>Sets the editor to launch from the tower's own launch site, or back to the launch pad.</summary>
        public static void Select(bool tower)
        {
            object e = EditorFetch();
            if (e != null) Late.Set(e, "launchSiteName", tower ? Facility : "LaunchPad");
        }
    }
}
