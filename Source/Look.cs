using System;
using System.Collections.Generic;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// How the window looks: boxed sections with a coloured marker, label and value rows, progress bars and dividers.
    /// Every section opened by Head is closed by the next Head or at the end of the window.
    /// </summary>
    public partial class Ui
    {
        public static readonly Color Amber = new Color(1f, 0.78f, 0.29f, 1f), Sky = new Color(0.45f, 0.78f, 1f, 1f), Leaf = new Color(0.55f, 0.88f, 0.55f, 1f),
            Rust = new Color(1f, 0.6f, 0.35f, 1f), Grey = new Color(0.66f, 0.68f, 0.72f, 1f), Text = new Color(0.9f, 0.92f, 0.95f, 1f);

        static GUIStyle box, title, body, note, value, big, fire, fill, done, back, rule, card, go, world, worldTitle, next, tabOn, tabOff;
        static GUIStyle markAmber, markSky, markLeaf, markRust;
        static bool inSection;

        static Texture2D Solid(Color c) { Texture2D t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); t.hideFlags = HideFlags.DontUnloadUnusedAsset; return t; }
        /// <summary>An 8 by 8 picture with a 2 pixel edge, stretched by its middle so the edge stays sharp at any size.</summary>
        static Texture2D Framed(Color fill, Color edge)
        {
            Texture2D t = new Texture2D(8, 8);
            for (int x = 0; x < 8; x++) for (int y = 0; y < 8; y++) t.SetPixel(x, y, x < 2 || y < 2 || x > 5 || y > 5 ? edge : fill);
            t.Apply(); t.hideFlags = HideFlags.DontUnloadUnusedAsset; return t;
        }
        static GUIStyle Block(Color c) { GUIStyle s = new GUIStyle(GUI.skin.label); s.normal.background = Solid(c); s.padding = new RectOffset(0, 0, 0, 0); return s; }
        static GUIStyle Font(int size, FontStyle f, Color c, TextAnchor a)
        {
            GUIStyle s = new GUIStyle(GUI.skin.label);
            s.fontSize = size; s.fontStyle = f; s.alignment = a; s.wordWrap = true; s.richText = true; s.normal.textColor = c;
            return s;
        }

        /// <summary>Built once, after KSP's skin is in place.</summary>
        static void Styles()
        {
            // KSP unloads unused textures when the scene changes, which takes ours with them. Build again if so.
            if (box != null && fill.normal.background != null && markSky.normal.background != null && card.normal.background != null && go.normal.background != null && next.normal.background != null && tabOn != null && tabOn.normal.background != null) return;
            box = new GUIStyle(GUI.skin.box); box.padding = new RectOffset(8, 8, 5, 7);
            title = Font(13, FontStyle.Bold, Amber, TextAnchor.MiddleLeft); title.wordWrap = false;
            body = Font(12, FontStyle.Normal, Text, TextAnchor.UpperLeft);
            note = Font(11, FontStyle.Italic, Grey, TextAnchor.UpperLeft);
            value = Font(12, FontStyle.Bold, Text, TextAnchor.UpperRight); value.wordWrap = false;
            big = Font(22, FontStyle.Bold, Text, TextAnchor.MiddleCenter);
            // A world's section: a faint frame round everything on that world, its name in large type.
            world = new GUIStyle(GUI.skin.box); world.normal.background = Framed(new Color(1, 1, 1, 0.03f), new Color(1, 1, 1, 0.16f));
            world.border = new RectOffset(3, 3, 3, 3); world.padding = new RectOffset(6, 6, 4, 6); world.margin = new RectOffset(0, 0, 2, 2);
            worldTitle = Font(15, FontStyle.Bold, Text, TextAnchor.MiddleLeft); worldTitle.wordWrap = false;
            // A Next line: the one step to do now, on an amber strip so it stands out from everything else.
            next = Font(12, FontStyle.Bold, new Color(1f, 0.9f, 0.6f, 1f), TextAnchor.UpperLeft); next.normal.background = Solid(new Color(1f, 0.78f, 0.29f, 0.16f)); next.padding = new RectOffset(5, 5, 3, 3);
            // Tabs: buttons, the picked one lit in sky blue.
            tabOff = new GUIStyle(GUI.skin.button); tabOff.fontSize = 11; tabOff.padding = new RectOffset(4, 4, 3, 3);
            tabOn = new GUIStyle(tabOff); tabOn.normal.background = Framed(new Color(0.45f, 0.78f, 1f, 0.22f), Sky); tabOn.border = new RectOffset(3, 3, 3, 3); tabOn.normal.textColor = Sky; tabOn.fontStyle = FontStyle.Bold;
            tabOn.hover.background = tabOn.normal.background; tabOn.hover.textColor = Sky;
            fire = new GUIStyle(GUI.skin.button); fire.fontSize = 16; fire.fontStyle = FontStyle.Bold; fire.richText = true;
            fill = Block(Sky); done = Block(Leaf); back = Block(new Color(1, 1, 1, 0.08f)); rule = Block(new Color(1, 1, 1, 0.14f));
            markAmber = Block(Amber); markSky = Block(Sky); markLeaf = Block(Leaf); markRust = Block(Rust);
            // A picked option: everything about it inside one sky-blue outline.
            card = new GUIStyle(GUI.skin.box); card.normal.background = Framed(new Color(0.45f, 0.78f, 1f, 0.07f), Sky);
            card.border = new RectOffset(3, 3, 3, 3); card.padding = new RectOffset(6, 6, 6, 7); card.margin = new RectOffset(0, 0, 2, 4);
            // The button that commits to it: solid green, dark bold lettering, unlike any list button.
            go = new GUIStyle(GUI.skin.button); go.fontSize = 15; go.fontStyle = FontStyle.Bold; go.alignment = TextAnchor.MiddleCenter;
            go.border = new RectOffset(3, 3, 3, 3);
            Color ink = new Color(0.06f, 0.14f, 0.07f, 1f);
            go.normal.background = Framed(new Color(0.42f, 0.78f, 0.42f, 1f), new Color(0.75f, 0.98f, 0.72f, 1f)); go.normal.textColor = ink;
            go.hover.background = Framed(new Color(0.52f, 0.88f, 0.5f, 1f), new Color(0.88f, 1f, 0.85f, 1f)); go.hover.textColor = ink;
            go.active.background = Framed(new Color(0.3f, 0.62f, 0.32f, 1f), new Color(0.6f, 0.85f, 0.58f, 1f)); go.active.textColor = ink;
        }

        static void BeginCard() { Styles(); GUILayout.BeginVertical(card); }
        static void EndCard() { GUILayout.EndVertical(); }
        static bool GoButton(string s) { Styles(); return GUILayout.Button(s, go, GUILayout.Height(34)); }

        static GUIStyle Mark(Color c) { return c.Equals(Sky) ? markSky : c.Equals(Leaf) ? markLeaf : c.Equals(Rust) ? markRust : markAmber; }

        static void Close()
        {
            if (folded) { GUILayout.EndArea(); GUI.enabled = wasEnabled; folded = false; }
            if (inSection) { GUILayout.EndVertical(); inSection = false; GUILayout.Space(3); }
        }

        /// <summary>Box headings folded away by the player, by the part of the heading before any colon.</summary>
        public static readonly HashSet<string> Collapsed = new HashSet<string>();
        static bool folded, wasEnabled = true;
        static void Unfold() { if (folded) { GUI.enabled = wasEnabled; folded = false; } }
        /// <summary>The world whose section is being drawn: boxes of the same name in different worlds fold apart.</summary>
        static string foldScope = "";
        static string FoldKey(string s) { int c = s.IndexOf(':'); string k = (c > 0 ? s.Substring(0, c) : s).Trim(); return foldScope == "" ? k : foldScope + "/" + k; }

        /// <summary>Starts a new boxed section.</summary>
        static void Head(string s) { Head(s, Amber); }
        static void Head(string s, Color accent)
        {
            Styles(); Close();
            GUILayout.BeginVertical(box); inSection = true;
            // The bar and the heading both fold the box away, or open it again.
            string key = FoldKey(s); bool open = !Collapsed.Contains(key), now = open;
            GUILayout.BeginHorizontal();
            // Drawn as toggles that are always off, so they keep their normal look; a click turns one on for a moment.
            if (GUILayout.Toggle(false, "", Mark(accent), GUILayout.Width(open ? 3 : 7), GUILayout.Height(17))) now = !now;
            GUILayout.Space(open ? 5 : 1);
            title.normal.textColor = open ? accent : new Color(accent.r * 0.7f, accent.g * 0.7f, accent.b * 0.7f, accent.a);
            if (GUILayout.Toggle(false, s, title)) now = !now;
            GUILayout.Label(open ? "-" : "+", value, GUILayout.Width(14));
            GUILayout.EndHorizontal();
            if (now != open) { if (now) Collapsed.Remove(key); else Collapsed.Add(key); open = now; }
            if (!open)
            {
                // Folded: the box shows its heading and nothing else. Its contents are still drawn, as the code that
                // draws them does not know, but in an area of their own far above the window, where nothing shows and
                // nothing can be clicked. (A scroll view of no height still showed a line.)
                GUILayout.BeginArea(new Rect(0, -100000, 360, 50000));
                wasEnabled = GUI.enabled; GUI.enabled = false; folded = true;
                return;
            }
            GUILayout.Space(2);
        }

        // ---- one box open at a time ----
        // Structure boxes and Start something here fold to a single line, with a short summary, and only one in each
        // world is open at a time. When what the ship is doing points at a box (near a tower, at a hook's slot), that box
        // opens by itself; the player can still open another.
        static readonly Dictionary<string, string> openBox = new Dictionary<string, string>(), lastFocus = new Dictionary<string, string>();

        /// <summary>The box in this world that what the ship is doing points at, or null. When it changes, that box opens. True if it just changed.</summary>
        static bool Focus(string key)
        {
            string was; lastFocus.TryGetValue(foldScope, out was);
            if (key == was) return false;
            lastFocus[foldScope] = key;
            if (key != null) openBox[foldScope] = key;
            return key != null;
        }

        static bool IsOpen(string key) { string o; return openBox.TryGetValue(foldScope, out o) && o == key; }
        public static void ForgetOpen() { openBox.Clear(); lastFocus.Clear(); }

        /// <summary>Starts a box that is one of the world's one-open-at-a-time boxes. Folded, it shows its name, the summary, and nothing else.</summary>
        static void Fold(string s, Color accent, string summary)
        {
            Styles(); Close();
            GUILayout.BeginVertical(box); inSection = true;
            bool open = IsOpen(s), now = open;
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(false, "", Mark(accent), GUILayout.Width(open ? 3 : 7), GUILayout.Height(17))) now = !now;
            GUILayout.Space(open ? 5 : 1);
            title.normal.textColor = open ? accent : new Color(accent.r * 0.7f, accent.g * 0.7f, accent.b * 0.7f, accent.a);
            if (GUILayout.Toggle(false, s, title)) now = !now;
            if (!open && !string.IsNullOrEmpty(summary)) GUILayout.Label(summary, note);
            GUILayout.Label(open ? "-" : "+", value, GUILayout.Width(14));
            GUILayout.EndHorizontal();
            if (now != open) { if (now) openBox[foldScope] = s; else openBox.Remove(foldScope); open = now; }
            if (!open)
            {
                GUILayout.BeginArea(new Rect(0, -100000, 360, 50000));
                wasEnabled = GUI.enabled; GUI.enabled = false; folded = true;
                return;
            }
            GUILayout.Space(2);
        }

        /// <summary>A row of tabs inside a box; returns the one picked.</summary>
        static int Tabs(int picked, string[] names)
        {
            Styles();
            GUILayout.BeginHorizontal();
            for (int i = 0; i < names.Length; i++)
                if (GUILayout.Toggle(i == picked, names[i], i == picked ? tabOn : tabOff)) picked = i;
            GUILayout.EndHorizontal();
            GUILayout.Space(3);
            return picked;
        }

        // ---- explanations on request ----
        static readonly HashSet<string> helpOpen = new HashSet<string>();
        /// <summary>A button with a small ? beside it, which shows or hides a line explaining it. True when the button is pressed.</summary>
        static bool HelpButton(string label, string help)
        {
            Styles();
            GUILayout.BeginHorizontal();
            bool pressed = GUILayout.Button(label);
            bool open = helpOpen.Contains(label);
            if (GUILayout.Button(open ? "x" : "?", GUILayout.Width(24))) { if (open) helpOpen.Remove(label); else helpOpen.Add(label); }
            GUILayout.EndHorizontal();
            if (helpOpen.Contains(label)) Note(help);
            return pressed;
        }

        static void Line(string s) { Styles(); GUILayout.Label(s, body); }
        static void Note(string s) { Styles(); GUILayout.Label(s, note); }
        static void Big(string s) { Styles(); GUILayout.Label(s, big); }
        static void Divider() { Styles(); GUILayout.Space(3); GUILayout.Label("", rule, GUILayout.Height(1), GUILayout.ExpandWidth(true)); GUILayout.Space(3); }

        /// <summary>A label on the left and a value on the right.</summary>
        static void Row(string label, string val) { Row(label, val, Text); }
        static void Row(string label, string val, Color c)
        {
            Styles();
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, body);
            GUILayout.FlexibleSpace();
            value.normal.textColor = c;
            GUILayout.Label(val, value);
            GUILayout.EndHorizontal();
        }

        /// <summary>A row with a progress bar under it.</summary>
        static void Bar(string label, double have, double need, string unit)
        {
            double f = need <= 0 ? 1 : Math.Max(0, Math.Min(1, have / need));
            Row(label, f >= 0.999 ? "Done" : have.ToString("F1") + " / " + need.ToString("0.#") + " " + unit, f >= 0.999 ? Leaf : Text);
            const float W = 340;
            GUILayout.BeginHorizontal();
            if (f > 0) GUILayout.Label("", f >= 0.999 ? done : fill, GUILayout.Width(W * (float)f), GUILayout.Height(5));
            if (f < 1) GUILayout.Label("", back, GUILayout.Width(W * (float)(1 - f)), GUILayout.Height(5));
            GUILayout.EndHorizontal();
            GUILayout.Space(3);
        }

        static bool FireButton(string s) { Styles(); return GUILayout.Button(s, fire, GUILayout.Height(34)); }

        // ---- the orbital map: a small picture of the world, mapped ground lit, the belt that matters marked ----
        Texture2D mapPicture; CelestialBody mapOf; float mapNext; bool drewMap;

        /// <summary>While the scanner is mapping from orbit: its map, unless a survey panel is already showing one.</summary>
        void MappingPanel(Vessel v, CelestialBody b)
        {
            MegaSurveyScanner s = MegaSurveyScanner.On(v);
            if (s == null || !s.on || !s.status.StartsWith("Mapping") || drewMap) return;
            if (!Survey.CanHost(b) && BaseSurveyOpen(HomeOrHere(b)) && HomeOrHere(b) == b) return;      // the elevator survey below has it
            double south, north; SurveyDesk.Belt(b, out south, out north);
            Head("Mapping " + b.bodyName + " from orbit", Sky);
            MapPanel(b, south, north, M.candidates.FindAll(c => c.Body == b));
            Note("A " + Phys.Km(s.strip) + " strip each side of your path. " + (north > 10 ? "Inclined orbits reach more of the crater belt." : "An equatorial orbit covers the equator in one go.") + " Time warp is fine.");
        }

        void MapPanel(CelestialBody b, double south, double north, List<RailSite> marks)
        {
            const int W = WorldMap.W, H = WorldMap.H;
            bool near = Survey.Rule(b) != null, ksc = Survey.Prospecting(b);
            double cov = ksc ? Survey.KscCoverage() : near ? Survey.MapCoverage(b) : Mapping.Coverage(b, south, north);
            Row("Mapped from orbit", (cov * 100).ToString("F0") + "%" + (ksc ? " around the Space Center" : near ? " of the near side patch" : north > 10 ? " of the crater belt" : " of the equator"), cov >= Cfg.MapNeed ? Leaf : Text);
            // In flight, only the map of the world you are at: any other world's map, empty or not, just confuses.
            Vessel here = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (here != null && here.mainBody != b) { Note("The map of " + b.bodyName + " shows when you are there."); return; }
            drewMap = true;
            if (mapPicture == null || mapPicture.Equals(null)) { mapPicture = new Texture2D(W, H); mapPicture.hideFlags = HideFlags.DontUnloadUnusedAsset; mapPicture.filterMode = FilterMode.Point; mapOf = null; }
            if (mapOf != b || Time.realtimeSinceStartup > mapNext)
            {
                mapOf = b; mapNext = Time.realtimeSinceStartup + 1;
                WorldMap w = Mapping.For(b, false);
                for (int y = 0; y < H; y++)
                {
                    double lat = (y + 0.5) * WorldMap.Cell - 90;
                    bool belt = lat >= south && lat <= north, edge = Math.Abs(Math.Abs(lat) - north) < WorldMap.Cell;
                    for (int x = 0; x < W; x++)
                    {
                        bool have = w != null && w.cells[y * W + x];
                        Color c = have ? (belt ? new Color(0.3f, 0.68f, 0.78f, 1f) : new Color(0.2f, 0.42f, 0.5f, 1f)) : (belt ? new Color(0.12f, 0.13f, 0.17f, 1f) : new Color(0.07f, 0.08f, 0.1f, 1f));
                        if (edge && x % 3 == 0) c = new Color(1f, 0.72f, 0.25f, 1f);
                        mapPicture.SetPixel(x, y, c);
                    }
                }
                Action<double, double, Color> dot = (la, lo, c) =>
                {
                    int x = (int)((MegaMath.WrapDegrees(lo) + 180) / WorldMap.Cell), y = (int)((la + 90) / WorldMap.Cell);
                    for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) mapPicture.SetPixel(Math.Max(0, Math.Min(W - 1, x + i)), Math.Max(0, Math.Min(H - 1, y + j)), c);
                };
                if (marks != null) foreach (RailSite s in marks) dot(s.lat, s.lon, new Color(1f, 0.72f, 0.25f, 1f));
                foreach (RailSite s in M.sites) if (s.Body == b) dot(s.lat, s.lon, new Color(0.55f, 0.88f, 0.55f, 1f));
                double ula, ulo;
                if (Survey.Rule(b) != null && Survey.Under(b, out ula, out ulo)) dot(ula, ulo, new Color(1f, 0.35f, 0.3f, 1f));      // the point under the planet
                if (Survey.Prospecting(b)) dot(Elevators.KscLat, Elevators.KscLon, new Color(1f, 0.35f, 0.3f, 1f));                  // the Space Center
                foreach (ElevatorBase e in M.bases) if (e.Body == b) dot(e.lat, e.lon, new Color(0.55f, 0.88f, 0.55f, 1f));
                foreach (ElevatorBase e in M.baseCandidates) if (e.Body == b) dot(e.lat, e.lon, new Color(1f, 0.72f, 0.25f, 1f));
                Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
                if (v != null && v.mainBody == b) dot(v.latitude, v.longitude, new Color(1f, 1f, 1f, 1f));
                mapPicture.Apply();
            }
            // The whole world for the crater belt; for the equator, a strip 12° either side, stretched to fit.
            double span = north > 10 ? 90 : 12;
            float y0 = (float)((90 - span) / 180), h = (float)(span * 2 / 180);
            Rect r = GUILayoutUtility.GetRect(360, north > 10 ? 180 : 72, GUILayout.ExpandWidth(true));
            GUI.DrawTextureWithTexCoords(r, mapPicture, new Rect(0, y0, 1, h));
        }
    }
}
