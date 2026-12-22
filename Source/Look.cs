using System;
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

        static GUIStyle box, title, body, note, value, big, fire, fill, done, back, rule;
        static GUIStyle markAmber, markSky, markLeaf, markRust;
        static bool inSection;

        static Texture2D Solid(Color c) { Texture2D t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); t.hideFlags = HideFlags.DontUnloadUnusedAsset; return t; }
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
            if (box != null && fill.normal.background != null && markSky.normal.background != null) return;
            box = new GUIStyle(GUI.skin.box); box.padding = new RectOffset(8, 8, 5, 7);
            title = Font(13, FontStyle.Bold, Amber, TextAnchor.MiddleLeft); title.wordWrap = false;
            body = Font(12, FontStyle.Normal, Text, TextAnchor.UpperLeft);
            note = Font(11, FontStyle.Italic, Grey, TextAnchor.UpperLeft);
            value = Font(12, FontStyle.Bold, Text, TextAnchor.UpperRight); value.wordWrap = false;
            big = Font(22, FontStyle.Bold, Text, TextAnchor.MiddleCenter);
            fire = new GUIStyle(GUI.skin.button); fire.fontSize = 16; fire.fontStyle = FontStyle.Bold; fire.richText = true;
            fill = Block(Sky); done = Block(Leaf); back = Block(new Color(1, 1, 1, 0.08f)); rule = Block(new Color(1, 1, 1, 0.14f));
            markAmber = Block(Amber); markSky = Block(Sky); markLeaf = Block(Leaf); markRust = Block(Rust);
        }

        static GUIStyle Mark(Color c) { return c.Equals(Sky) ? markSky : c.Equals(Leaf) ? markLeaf : c.Equals(Rust) ? markRust : markAmber; }

        static void Close() { if (inSection) { GUILayout.EndVertical(); inSection = false; GUILayout.Space(3); } }

        /// <summary>Starts a new boxed section.</summary>
        static void Head(string s) { Head(s, Amber); }
        static void Head(string s, Color accent)
        {
            Styles(); Close();
            GUILayout.BeginVertical(box); inSection = true;
            GUILayout.BeginHorizontal();
            GUILayout.Label("", Mark(accent), GUILayout.Width(3), GUILayout.Height(17));
            GUILayout.Space(5);
            title.normal.textColor = accent;
            GUILayout.Label(s, title);
            GUILayout.EndHorizontal();
            GUILayout.Space(2);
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
    }
}
