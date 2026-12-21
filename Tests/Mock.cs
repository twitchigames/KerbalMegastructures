using System; using System.Collections; using System.Collections.Generic; using UnityEngine;
// Compile-time stand-ins: signatures only, no game code. Never shipped as a DLL.

namespace UnityEngine {
 public struct Vector3 { public float x,y,z; public Vector3(float a,float b,float c){x=a;y=b;z=c;}
  public static Vector3 operator+(Vector3 a,Vector3 b){return new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);} public static Vector3 operator*(Vector3 a,float b){return new Vector3(a.x*b,a.y*b,a.z*b);}
  public static float Distance(Vector3 a,Vector3 b){return 0;} }
 public struct Quaternion { public static Quaternion FromToRotation(Vector3 a,Vector3 b){return default(Quaternion);} public static Quaternion operator*(Quaternion a,Quaternion b){return a;} }
 public struct Color { public float r,g,b,a; public Color(float r,float g,float b,float a){this.r=r;this.g=g;this.b=b;this.a=a;} }
 public struct Rect { public Rect(float a,float b,float c,float d){} }
 public class Object { public static void Destroy(Object o){} public static bool operator==(Object a,Object b){return ReferenceEquals(a,b);} public static bool operator!=(Object a,Object b){return !ReferenceEquals(a,b);} public override bool Equals(object o){return false;} public override int GetHashCode(){return 0;} }
 public class Component:Object { GameObject g; public GameObject gameObject{get{return g??(g=new GameObject(""));}set{g=value;}} Transform t; public virtual Transform transform{get{return t??(t=new Transform());}} public T GetComponent<T>(){return gameObject.GetComponent<T>();} }
 public class Behaviour:Component{} public class MonoBehaviour:Behaviour{}
 public class Transform:Component { public Vector3 position{get;set;} public Vector3 up{get{return default(Vector3);}} public Vector3 forward{get{return default(Vector3);}} public Quaternion rotation{get{return default(Quaternion);}set{}} }
 public class GameObject:Object { public GameObject(string n){} public int layer{get{return 0;}set{}} public System.Collections.Generic.List<Component> all=new System.Collections.Generic.List<Component>(); public T AddComponent<T>() where T:Component{var x=(T)Activator.CreateInstance(typeof(T)); x.gameObject=this; all.Add(x); return x;} public T GetComponent<T>(){foreach(var x in all) if(x is T) return (T)(object)x; return default(T);} public void SetActive(bool b){} }
 public class Shader:Object{ public static Shader Find(string n){return null;} } public class Material:Object{ public Material(Shader s){} }
 public class Texture:Object{} public class Texture2D:Texture{ public Texture2D(int a,int b){} }
 public class Renderer:Component{ public Material material{get{return null;}set{}} }
 public class LineRenderer:Renderer{ public bool useWorldSpace{get;set;} public int positionCount{get;set;} public Color startColor{get;set;} public Color endColor{get;set;} public float widthMultiplier{get;set;} public void SetPosition(int i,Vector3 p){} }
 public static class Time{ public static float realtimeSinceStartup{get{return Now;}} public static float Now; public static float fixedDeltaTime{get{return 0.02f;}} }
 public static class Debug{ public static void LogException(Exception e){Errors++;Console.WriteLine("EXC "+e);} public static int Errors; public static void LogError(object o){Errors++;Console.WriteLine("ERR "+o);} }
 public enum KeyCode{ M=109, LeftAlt=308 }
}
namespace UnityEngine {
 public class GUISkin:Object{} public class GUILayoutOption{}
 public class GUI{ public delegate void WindowFunction(int id); public static GUISkin skin{get;set;} public static void DragWindow(){} }
 public class GUILayout{ public static void Label(string s,params GUILayoutOption[] o){} public static bool Button(string s,params GUILayoutOption[] o){return false;} public static bool Toggle(bool b,string s,params GUILayoutOption[] o){return b;} public static float HorizontalSlider(float v,float a,float b,params GUILayoutOption[] o){return v;} public static Rect Window(int id,Rect r,GUI.WindowFunction f,string t,params GUILayoutOption[] o){return r;} public static GUILayoutOption Width(float w){return null;} }
}
namespace UnityEngine{ public class Input{ public static bool GetKeyDown(KeyCode k){return false;} public static bool GetKey(KeyCode k){return false;} } }

public enum GameScenes{SPACECENTER=5,EDITOR=6,FLIGHT=7,TRACKSTATION=8}
[Flags] public enum ScenarioCreationOptions{None=0}
public enum ScreenMessageStyle{UPPER_CENTER=0}
public class KSPScenario:Attribute{ public KSPScenario(ScenarioCreationOptions o,params GameScenes[] s){} }
public delegate void Callback();
public class ScenarioModule:MonoBehaviour{ public virtual void OnAwake(){} public virtual void OnLoad(ConfigNode n){} public virtual void OnSave(ConfigNode n){} }
public class ConfigNode{ List<KeyValuePair<string,string>> v=new List<KeyValuePair<string,string>>(); List<KeyValuePair<string,ConfigNode>> n=new List<KeyValuePair<string,ConfigNode>>();
 public string GetValue(string s){foreach(var p in v) if(p.Key==s) return p.Value; return null;} public string[] GetValues(string s){return v.FindAll(p=>p.Key==s).ConvertAll(p=>p.Value).ToArray();} public bool HasValue(string s){return GetValue(s)!=null;} public void AddValue(string a,string b){v.Add(new KeyValuePair<string,string>(a,b));} public void AddValue(string a,int b){AddValue(a,b.ToString());} public ConfigNode AddNode(string s){var x=new ConfigNode();n.Add(new KeyValuePair<string,ConfigNode>(s,x));return x;} public ConfigNode GetNode(string s){foreach(var p in n) if(p.Key==s) return p.Value; return null;} public ConfigNode[] GetNodes(string s){return n.FindAll(p=>p.Key==s).ConvertAll(p=>p.Value).ToArray();} }
public struct Vector3d{ public double x,y,z; public Vector3d(double a,double b,double c){x=a;y=b;z=c;} public double magnitude{get{return Math.Sqrt(x*x+y*y+z*z);}} public static double Dot(Vector3d a,Vector3d b){return a.x*b.x+a.y*b.y+a.z*b.z;}
 public static Vector3d operator+(Vector3d a,Vector3d b){return new Vector3d(a.x+b.x,a.y+b.y,a.z+b.z);} public static Vector3d operator*(Vector3d a,double b){return new Vector3d(a.x*b,a.y*b,a.z*b);}
 public static implicit operator Vector3d(Vector3 v){return new Vector3d(v.x,v.y,v.z);} public static implicit operator Vector3(Vector3d v){return new Vector3((float)v.x,(float)v.y,(float)v.z);} }
public class PQS{ public double GetSurfaceHeight(Vector3d v){return 600070;} }
public class CelestialBody:MonoBehaviour{ public string bodyName; public double Radius,rotationPeriod,sphereOfInfluence,atmosphereDepth,GeeASL; public bool atmosphere,ocean,isHomeWorld; public PQS pqsController; public double Mu; public Vector3d C=new Vector3d(0,0,0); public CelestialBody parent; public CelestialBody referenceBody{get{return parent;}}
 public Vector3d GetWorldSurfacePosition(double a,double b,double c){double d=Math.PI/180,r=Radius+c;return C+new Vector3d(r*Math.Cos(a*d)*Math.Cos(b*d),r*Math.Sin(a*d),r*Math.Cos(a*d)*Math.Sin(b*d));} public Vector3d GetRelSurfaceNVector(double a,double b){return default(Vector3d);} public Vector3d getRFrmVel(Vector3d p){double w=2*Math.PI/rotationPeriod;Vector3d q=p+C*-1;return new Vector3d(-w*q.z,0,w*q.x);} }
public class Orbit{ public Orbit(double a,double b,double c,double d,double e,double f,double g,CelestialBody h){inclination=a;eccentricity=b;semiMajorAxis=c;referenceBody=h;period=2*Math.PI*Math.Sqrt(c*c*c/h.Mu);} public Vector3d pos,vel; public int inits; public void Init(){inits++;} public void UpdateFromUT(double t){pos=Last.pos;vel=Last.vel;} public static Orbit Last; public Vector3d getOrbitalVelocityAtUT(double t){return vel;} public double inclination,eccentricity,semiMajorAxis,LAN,argumentOfPeriapsis,meanAnomalyAtEpoch,epoch,period; public CelestialBody referenceBody; public void UpdateFromStateVectors(Vector3d p,Vector3d v,CelestialBody c,double d){ pos=p;vel=v;Last=this; double r=p.magnitude,s=v.magnitude,m=c.Mu; semiMajorAxis=1/(2/r-s*s/m); double hx=p.y*v.z-p.z*v.y,hy=p.z*v.x-p.x*v.z,hz=p.x*v.y-p.y*v.x,h=Math.Sqrt(hx*hx+hy*hy+hz*hz); eccentricity=Math.Sqrt(Math.Max(0,1-h*h/m/semiMajorAxis)); inclination=Math.Acos(hz/h)*180/Math.PI; } public Vector3d getPositionAtUT(double d){return referenceBody.C+new Vector3d(pos.x,pos.z,pos.y);} }
public class AvailablePart{ public string name,title; }
public class PartResource{ public double amount,maxAmount; }
public class PartResourceList{ public PartResource ec; public PartResource this[string s]{get{return ec;}} }
public class Part:MonoBehaviour{ public AvailablePart partInfo; public uint flightID; PartResourceList rl=new PartResourceList(); public PartResourceList Resources{get{return rl;}} }
public class ProtoPartSnapshot{ public string partName; public uint flightID; }
public class ProtoVessel{ public List<ProtoPartSnapshot> protoPartSnapshots; }
public class Vessel:MonoBehaviour{ public bool loaded,Landed,Splashed; public string landedAt,vesselName; public double altitude,latitude,longitude,srfSpeed; public float heightFromTerrain; public Vector3d srf_velocity; public List<Part> parts; public ProtoVessel protoVessel;
 public bool LandedOrSplashed{get{return Landed||Splashed;}} public bool isEVA{get{return false;}} public CelestialBody mainBody{get{return Bd;}} public CelestialBody Bd; public class OD{public Vector3d pos,vel;} OD orbitDriver=new OD(); public Orbit O; public Orbit orbit{get{return O;}} public float M; public float GetTotalMass(){return M;} public int rails; void GoOnRails(){rails++;} bool packed=false; public Vector3d nudged; public void ChangeWorldVelocity(Vector3d d){srf_velocity=srf_velocity+d;nudged=d;} public void SetRotation(Quaternion q,bool setPos=true){}  }
public class FlightGlobals:MonoBehaviour{ public static Vessel ActiveVessel{get{return A;}} public static Vessel A; public static List<CelestialBody> B=new List<CelestialBody>(); public static List<Vessel> V=new List<Vessel>(); public static List<CelestialBody> Bodies{get{return B;}} public static List<Vessel> Vessels{get{return V;}} }
public class OrbitPhysicsManager:MonoBehaviour{ public static int held; public static void HoldVesselUnpack(int releaseAfter=1){held=releaseAfter;} } public class ScaledSpace:MonoBehaviour{}
public class PlanetariumCamera:MonoBehaviour{} public class MapView:MonoBehaviour{ public static PlanetariumCamera MapCamera{get{return null;}} }
public class Planetarium:MonoBehaviour{ public static double GetUniversalTime(){return 0;} }
public class Game{ public enum Modes{SANDBOX,CAREER} public Modes Mode; }
public class HighLogic:MonoBehaviour{ public static GameScenes LoadedScene; public static bool LoadedSceneIsFlight; public static Game G; public static Game CurrentGame{get{return G;}} public static GUISkin Skin{get{return null;}} }
public class ScreenMessage{} public class ScreenMessages:MonoBehaviour{ public static ScreenMessage PostScreenMessage(string s,float f,ScreenMessageStyle t){Console.WriteLine("   msg: "+s);return null;} }
public class PartLoader{ public static AvailablePart getPartInfoByName(string s){AvailablePart p;if(!All.TryGetValue(s,out p))All[s]=p=new AvailablePart{name=s,title=s};return p;} public static Dictionary<string,AvailablePart> All=new Dictionary<string,AvailablePart>(); }
public class GameDatabase:MonoBehaviour{ public static GameDatabase Instance{get{return null;}} public Texture2D GetTexture(string s,bool b){return null;} }
public class ResearchAndDevelopment:ScenarioModule{ public static ResearchAndDevelopment Instance; public static bool PartTechAvailable(AvailablePart p){return Exp.Contains(p.name);} public static HashSet<string> Exp=new HashSet<string>(); public static bool PartModelPurchased(AvailablePart p){return Exp.Contains(p.name);} public static void AddExperimentalPart(AvailablePart p){Exp.Add(p.name);} }
public class EventVoid{ public void Fire(){} }
public static class GameEvents{ public static class Contract{ public static EventVoid onContractsListChanged=new EventVoid(); } }
public class ProgressNode{ public bool Done; public bool IsComplete{get{return Done;}} }
namespace KSPAchievements{ public class CelestialBodyOrbit:ProgressNode{} public class CelestialBodySubtree:ProgressNode{ public CelestialBodyOrbit orbit; } }
public class ProgressTracking:ScenarioModule{ public static ProgressTracking I=new ProgressTracking{celestialBodyHome=new KSPAchievements.CelestialBodySubtree{orbit=new KSPAchievements.CelestialBodyOrbit()}}; public static ProgressTracking Instance{get{return I;}} public KSPAchievements.CelestialBodySubtree celestialBodyHome; }
namespace KSP.UI.Screens{ public class ApplicationLauncherButton:MonoBehaviour{} public class ApplicationLauncher:MonoBehaviour{ [Flags] public enum AppScenes{NEVER=0} public static ApplicationLauncher Instance{get{return null;}} public ApplicationLauncherButton AddModApplication(Callback a,Callback b,Callback c,Callback d,Callback e,Callback f,AppScenes s,Texture t){return null;} public void RemoveModApplication(ApplicationLauncherButton b){} } }
namespace Contracts.Agents{ public class Agent{} public class AgentList:MonoBehaviour{ public static AgentList Instance{get{return I;}} static AgentList I=new AgentList(); public Agent GetSuitableAgentForContract(Contract c){return null;} } }
namespace Contracts{
 public enum ParameterState{Incomplete,Complete}
 public interface IContractParameterHost{}
 public class ContractParameter:IContractParameterHost{ ParameterState st; public Contract owner; public void Tick(){OnUpdate();} public void SaveIt(ConfigNode n){OnSave(n);} public void LoadIt(ConfigNode n){OnLoad(n);} public string T{get{return GetTitle();}} public ParameterState State{get{return st;}} protected virtual string GetHashString(){return null;} protected virtual string GetTitle(){return null;} protected virtual void OnSave(ConfigNode n){} protected virtual void OnLoad(ConfigNode n){} protected virtual void OnUpdate(){} protected void SetComplete(){st=ParameterState.Complete; owner.Check();} }
 public class Contract:IContractParameterHost{ public enum State{Generated,Offered,Active,Completed} public enum ContractPrestige{Trivial,Significant,Exceptional} public enum DeadlineType{None}
  protected Agents.Agent agent; protected DeadlineType expiryType,deadlineType; public bool IgnoresWeight; public State st; public List<ContractParameter> ps=new List<ContractParameter>(); public void Check(){if(ps.TrueForAll(p=>p.State==ParameterState.Complete)){st=State.Completed;OnCompleted();}} public string Title{get{return GetTitle();}} public void SaveIt(ConfigNode n){OnSave(n);} public void LoadIt(ConfigNode n){OnLoad(n);} public State ContractState{get{return st;}} public int MissionSeed{get{return 0;}}
  public static Contract Generate(Type t,ContractPrestige p,int s,State st){var c=(Contract)Activator.CreateInstance(t);c.st=st;return c.Generate()?c:null;} public bool Offer(){st=State.Offered;return true;}
  protected virtual bool Generate(){return false;} public virtual bool MeetRequirements(){return false;} public virtual bool CanBeCancelled(){return false;} public virtual bool CanBeDeclined(){return false;}
  protected virtual string GetHashString(){return null;} protected virtual string GetTitle(){return null;} protected virtual string GetSynopsys(){return null;} protected virtual string GetDescription(){return null;} protected virtual string MessageCompleted(){return null;}
  protected virtual void OnSave(ConfigNode n){} protected virtual void OnLoad(ConfigNode n){} protected virtual void OnCompleted(){}
  protected void SetExpiry(){} protected void SetFunds(float a,float b,float c,CelestialBody d){} protected void SetScience(float a,CelestialBody b){} protected void SetReputation(float a,float b,CelestialBody c){} protected void SetState(State s){}
  public ContractParameter AddParameter(ContractParameter p,string id){p.owner=this;ps.Add(p);return p;} }
 public class ContractSystem:ScenarioModule{ public static ContractSystem Instance{get{return I;}} static ContractSystem I=new ContractSystem(); List<Contract> cl=new List<Contract>(); public List<Contract> Contracts{get{return cl;}} }
}
