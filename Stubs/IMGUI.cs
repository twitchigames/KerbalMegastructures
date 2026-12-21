namespace UnityEngine {
 public class GUISkin:Object{} public class GUILayoutOption{}
 public class GUI{ public delegate void WindowFunction(int id); public static GUISkin skin{get;set;} public static void DragWindow(){} }
 public class GUILayout{ public static void Label(string s,params GUILayoutOption[] o){} public static void Label(Texture s,params GUILayoutOption[] o){} public static void BeginHorizontal(params GUILayoutOption[] o){} public static void EndHorizontal(){} public static bool Button(string s,params GUILayoutOption[] o){return false;} public static bool Toggle(bool b,string s,params GUILayoutOption[] o){return b;} public static float HorizontalSlider(float v,float a,float b,params GUILayoutOption[] o){return v;} public static Rect Window(int id,Rect r,GUI.WindowFunction f,string t,params GUILayoutOption[] o){return r;} public static GUILayoutOption Width(float w){return null;} }
}
