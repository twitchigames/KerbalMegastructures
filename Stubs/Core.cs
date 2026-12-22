// Compile-time stand-ins: signatures only, no game code. Never shipped as a DLL.
using System.Collections; using System;
namespace UnityEngine {
 public struct Vector3 { public float x,y,z; public Vector3(float a,float b,float c){x=a;y=b;z=c;}
  public static Vector3 operator+(Vector3 a,Vector3 b){return a;} public static Vector3 operator*(Vector3 a,float b){return a;}
  public static float Distance(Vector3 a,Vector3 b){return 0;} }
 public struct Quaternion { public static Quaternion FromToRotation(Vector3 a,Vector3 b){return default(Quaternion);} public static Quaternion identity{get{return default(Quaternion);}} public static Quaternion LookRotation(Vector3 f,Vector3 u){return default(Quaternion);} public static Quaternion AngleAxis(float a,Vector3 v){return default(Quaternion);} public static Quaternion Inverse(Quaternion q){return q;} public static Quaternion operator*(Quaternion a,Quaternion b){return a;} }
 public struct Color { public float r,g,b,a; public Color(float r,float g,float b,float a){this.r=r;this.g=g;this.b=b;this.a=a;} }
 public struct Vector2{ public float x,y; }
 public class RectOffset{ public RectOffset(int a,int b,int c,int d){} }
 public struct Rect { public float x{get{return 0;}set{}} public float y{get{return 0;}} public float xMax{get{return 9;}} public Rect(float a,float b,float c,float d){} public float height{get{return 0;}set{}} }
 public struct Bounds { public Vector3 center{get{return default(Vector3);}} public Vector3 extents{get{return default(Vector3);}} }
 public enum HideFlags{None=0,DontUnloadUnusedAsset=32}
 public class Object { public HideFlags hideFlags{get;set;} public string name{get{return null;}set{}} public static void Destroy(Object o){} public static bool operator==(Object a,Object b){return false;} public static bool operator!=(Object a,Object b){return false;} public override bool Equals(object o){return false;} public override int GetHashCode(){return 0;} }
 public class Component:Object { public GameObject gameObject{get{return null;}} public Transform transform{get{return null;}} public T GetComponent<T>(){return default(T);} public T[] GetComponentsInChildren<T>(){return null;} }
 public class Behaviour:Component{} public class MonoBehaviour:Behaviour{}
 public class Transform:Component { public Vector3 position{get{return default(Vector3);}set{}} public Vector3 up{get{return default(Vector3);}} public Vector3 forward{get{return default(Vector3);}} public Quaternion rotation{get{return default(Quaternion);}set{}} public Vector3 localPosition{get{return default(Vector3);}set{}} public Quaternion localRotation{get{return default(Quaternion);}set{}} public Vector3 localScale{get{return default(Vector3);}set{}} public void SetParent(Transform t){} public Vector3 InverseTransformPoint(Vector3 v){return v;} public Vector3 TransformPoint(Vector3 v){return v;} }
 public class GameObject:Object { public GameObject(string n){} public Transform transform{get{return null;}} public T[] GetComponentsInChildren<T>(bool b){return null;} public int layer{get{return 0;}set{}} public bool activeInHierarchy{get{return true;}} public T AddComponent<T>() where T:Component{return null;} public T GetComponent<T>(){return default(T);} public void SetActive(bool b){} }
 public enum LightType{Spot,Directional,Point} public class Light:Behaviour{ public LightType type{get;set;} public float range{get;set;} public float intensity{get;set;} public Color color{get;set;} }
 public class MeshRenderer:Renderer{} public class Mesh:Object{ public Mesh(){} public int[] triangles{get;set;} public Color[] colors{get;set;} public void RecalculateBounds(){} public void Clear(){ V=new Vector3[0]; triangles=null; colors=null; } public Vector3[] V=new Vector3[0]; public bool isReadable{get{return true;}} public Vector3[] vertices{get{return V;}set{V=value;}} public Bounds bounds{get{return default(Bounds);}} } public class MeshFilter:Component{ public Mesh sharedMesh{get;set;} }
 public class Camera:Behaviour{ public static Camera main{get{return null;}} public Vector3 WorldToScreenPoint(Vector3 v){return v;} } public static class Screen{ public static int width{get{return 1920;}} public static int height{get{return 1080;}} }
 public class Shader:Object{ public static Shader Find(string n){return null;} } public class Material:Object{ public Material(Shader s){} }
 public enum FilterMode{Point=0,Bilinear=1,Trilinear=2} public class Texture:Object{ public FilterMode filterMode{get;set;} } public class Texture2D:Texture{ public Texture2D(int a,int b){} public void SetPixel(int x,int y,Color c){} public void Apply(){} }
 public class Renderer:Component{ public bool enabled{get{return true;}} public Material material{get{return null;}set{}} }
 public class LineRenderer:Renderer{ public bool useWorldSpace{get;set;} public int positionCount{get;set;} public Color startColor{get;set;} public Color endColor{get;set;} public float widthMultiplier{get;set;} public float startWidth{get;set;} public float endWidth{get;set;} public void SetPosition(int i,Vector3 p){} }
 public static class Time{ public static float realtimeSinceStartup{get{return 0;}} public static float timeScale{get{return 1;}} public static float deltaTime{get{return 0;}} public static float fixedDeltaTime{get{return 0;}} }
 public static class Debug{ public static void LogException(Exception e){} public static void LogError(object o){} public static void Log(object o){} }
 public enum KeyCode{ M=109, F2=283, LeftAlt=308 }
}
