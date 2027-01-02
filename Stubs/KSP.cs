using System; using System.Collections.Generic; using UnityEngine;
public enum GameScenes{SPACECENTER=5,EDITOR=6,FLIGHT=7,TRACKSTATION=8}
[Flags] public enum ScenarioCreationOptions{None=0}
public enum ScreenMessageStyle{UPPER_CENTER=0}
public class KSPScenario:Attribute{ public KSPScenario(ScenarioCreationOptions o,params GameScenes[] s){} }
public delegate void Callback();
public class ScenarioModule:MonoBehaviour{ public virtual void OnAwake(){} public virtual void OnLoad(ConfigNode n){} public virtual void OnSave(ConfigNode n){} }
public class ConfigNode{ public string GetValue(string s){return null;} public string[] GetValues(string s){return null;} public bool HasValue(string s){return false;} public void AddValue(string a,string b){} public void AddValue(string a,int b){} public ConfigNode AddNode(string s){return null;} public ConfigNode AddNode(string s,ConfigNode n){return null;} public ConfigNode GetNode(string s){return null;} public ConfigNode[] GetNodes(string s){return null;} public bool SetValue(string a,string b,bool c){return false;} }
public struct Vector3d{ public double x,y,z; public Vector3d(double a,double b,double c){x=a;y=b;z=c;} public double magnitude{get{return 0;}} public static double Dot(Vector3d a,Vector3d b){return 0;}
 public static Vector3d operator+(Vector3d a,Vector3d b){return a;} public static Vector3d operator*(Vector3d a,double b){return a;}
 public static implicit operator Vector3d(Vector3 v){return default(Vector3d);} public static implicit operator Vector3(Vector3d v){return default(Vector3);} }
public class CBAttributeMapSO{ public class MapAttribute{ public string name; } public MapAttribute GetAtt(double a,double b){return null;} }
public class PQS{ public double GetSurfaceHeight(Vector3d v){return 0;} }
public class CelestialBody:MonoBehaviour{ public GameObject scaledBody; public string bodyName; public double Radius,rotationPeriod,sphereOfInfluence,atmosphereDepth,GeeASL; public bool atmosphere,ocean,isHomeWorld; public PQS pqsController; public CBAttributeMapSO BiomeMap; public Orbit orbit{get{return null;}} public CelestialBody referenceBody{get{return null;}}
 public Vector3d GetWorldSurfacePosition(double a,double b,double c){return default(Vector3d);} public Vector3d GetRelSurfaceNVector(double a,double b){return default(Vector3d);} public Vector3d getRFrmVel(Vector3d v){return v;} }
public class Orbit{ public Orbit(double a,double b,double c,double d,double e,double f,double g,CelestialBody h){} public double inclination,eccentricity,semiMajorAxis,LAN,argumentOfPeriapsis,meanAnomalyAtEpoch,epoch,period; public CelestialBody referenceBody; public void UpdateFromStateVectors(Vector3d a,Vector3d b,CelestialBody c,double d){} public Vector3d getPositionAtUT(double d){return default(Vector3d);} }
public class KSPEvent:Attribute{} public class KSPAction:Attribute{ public KSPAction(string guiName){} } public class KSPActionParam{} public class BaseEvent{ public bool guiActive{get;set;} public string guiName{get;set;} } public class BaseEventList{ public BaseEvent this[string s]{get{return null;}} }
public class PartModule:MonoBehaviour{ public enum StartState{None} public Part part{get{return null;}} public BaseEventList Events{get{return null;}} public virtual void OnStart(StartState s){} public virtual void OnSave(ConfigNode n){} public virtual void OnLoad(ConfigNode n){} public virtual string GetInfo(){return "";} }
[Flags] public enum ControlTypes:ulong{ None=0 } public class InputLockManager:MonoBehaviour{ public static ControlTypes SetControlLock(ControlTypes c,string s){return c;} public static void RemoveControlLock(string s){} } public class ShipConstruct{ public List<Part> parts; } public class EditorLogic:MonoBehaviour{  }
public class ProtoCrewMember{ public enum KerbalType{Crew} public string name{get{return null;}} public string trait; public KerbalType type{get{return 0;}} } public class KerbalRoster{ public ProtoCrewMember GetNewKerbal(ProtoCrewMember.KerbalType t){return null;} public bool Remove(string n){return false;} public static void SetExperienceTrait(ProtoCrewMember k,string t){} public IEnumerable<ProtoCrewMember> Crew{get{return null;}} } public class Funding:MonoBehaviour{ public static Funding Instance; public double Funds{get{return 0;}} }
public class AvailablePart{ public string name,title; }
public class PartResource{ public double amount,maxAmount; }
public class PartResourceList{ public PartResource this[string s]{get{return null;}} }
public class Part:MonoBehaviour{ public double RequestResource(string n,double d){return 0;} public List<ProtoCrewMember> protoModuleCrew; public void RemoveCrewmember(ProtoCrewMember c){} public int CrewCapacity; public float mass; public float GetResourceMass(){return 0;} public Vessel vessel; public AvailablePart partInfo; public uint flightID; public PartResourceList Resources{get{return null;}} }
public class ProtoPartSnapshot{ public string partName; public uint flightID; }
public class ProtoVessel{ public List<ProtoPartSnapshot> protoPartSnapshots; public static ConfigNode CreatePartNode(string n,uint id,params ProtoCrewMember[] c){return null;} public static ConfigNode CreateVesselNode(string n,VesselType t,Orbit o,int s,ConfigNode[] p,params ConfigNode[] a){return null;} public static ConfigNode CreateDiscoveryNode(DiscoveryLevels l,UntrackedObjectClass c,double a,double b){return null;} }
public enum VesselType{Debris,Probe} public enum DiscoveryLevels{None,Owned} public enum UntrackedObjectClass{A} public class FlightState{} public class ShipConstruction{ public static uint GetUniqueFlightID(FlightState f){return 0;} }
public class Vessel:MonoBehaviour{ public void Die(){} public System.Guid id; public bool loaded,Landed,Splashed; public string landedAt,vesselName; public double altitude,latitude,longitude,srfSpeed; public float heightFromTerrain; public Vector3d srf_velocity; public List<Part> parts; public ProtoVessel protoVessel;
 public bool LandedOrSplashed{get{return false;}} public bool isEVA{get{return false;}} public CelestialBody mainBody{get{return null;}} public Orbit orbit{get{return null;}} public float GetTotalMass(){return 0;} public int GetCrewCount(){return 0;} }
public class FlightGlobals:MonoBehaviour{ public static Vessel ActiveVessel{get{return null;}} public static List<CelestialBody> Bodies{get{return null;}} public static List<Vessel> Vessels{get{return null;}} }
public class OrbitPhysicsManager:MonoBehaviour{} public class ScaledSpace:MonoBehaviour{} public class TimeWarp:MonoBehaviour{}
public class PlanetariumCamera:MonoBehaviour{} public class MapView:MonoBehaviour{ public static PlanetariumCamera MapCamera{get{return null;}} }
public class FlightCamera:MonoBehaviour{ public static FlightCamera fetch; }
public class GameSettings{ public static float SHIP_VOLUME; }
public class Planetarium:MonoBehaviour{ public static double GetUniversalTime(){return 0;} }
public class Game{ public FlightState flightState; public ProtoVessel AddVessel(ConfigNode n){return null;} public KerbalRoster CrewRoster; public enum Modes{SANDBOX,CAREER} public Modes Mode; }
public class HighLogic:MonoBehaviour{ public static GameScenes LoadedScene; public static bool LoadedSceneIsFlight; public static Game CurrentGame{get{return null;}} public static GUISkin Skin{get{return null;}} }
public class ScreenMessage{} public class ScreenMessages:MonoBehaviour{ public static ScreenMessage PostScreenMessage(string s,float f,ScreenMessageStyle t){return null;} }
public class PartLoader{ public static AvailablePart getPartInfoByName(string s){return null;} }
public class GameDatabase:MonoBehaviour{ public static GameDatabase Instance{get{return null;}} public Texture2D GetTexture(string s,bool b){return null;} public AudioClip GetAudioClip(string s){return null;} public ConfigNode[] GetConfigNodes(string s){return null;} }
public class ResearchAndDevelopment:ScenarioModule{ public static ResearchAndDevelopment Instance; public static bool PartTechAvailable(AvailablePart p){return false;} public static bool PartModelPurchased(AvailablePart p){return false;} public static void AddExperimentalPart(AvailablePart p){} }
public class EventVoid{ public delegate void OnEvent(); public void Fire(){} public void Add(OnEvent e){} public void Remove(OnEvent e){} } public class EventData<T>{ public delegate void OnEvent(T t); public void Add(OnEvent e){} public void Remove(OnEvent e){} }
public static class GameEvents{ public static EventData<GameScenes> onGameSceneLoadRequested; public static class Contract{ public static EventVoid onContractsListChanged, onContractsLoaded; public static EventData<Contracts.Contract> onOffered; } }
public class ProgressNode{ public bool IsComplete{get{return false;}} }
namespace KSPAchievements{ public class CelestialBodyOrbit:ProgressNode{} public class CelestialBodySubtree:ProgressNode{ public CelestialBodyOrbit orbit; public CelestialBodyReturn returnFromOrbit,returnFromSurface; public CelestialBody Body; } public class CelestialBodyReturn:ProgressNode{} }
public class ProgressTracking:ScenarioModule{ public static ProgressTracking Instance{get{return null;}} public KSPAchievements.CelestialBodySubtree celestialBodyHome; public KSPAchievements.CelestialBodySubtree[] celestialBodyNodes; }
namespace KSP.UI.Screens{ public class ApplicationLauncherButton:MonoBehaviour{} public class ApplicationLauncher:MonoBehaviour{ [Flags] public enum AppScenes{NEVER=0} public static ApplicationLauncher Instance{get{return null;}} public ApplicationLauncherButton AddModApplication(Callback a,Callback b,Callback c,Callback d,Callback e,Callback f,AppScenes s,Texture t){return null;} public void RemoveModApplication(ApplicationLauncherButton b){} } }
namespace FinePrint{ public class Waypoint{ public string celestialName,name,id; public double latitude,longitude,altitude,height; public int seed,index; public bool isOnSurface,isNavigatable,visible; } public class WaypointManager:MonoBehaviour{ public static void AddWaypoint(Waypoint w){} public static void RemoveWaypoint(Waypoint w){} } }
namespace Contracts.Agents{ public class Agent{ public string Name{get{return null;}} } public class AgentList:MonoBehaviour{ public static AgentList Instance{get{return null;}} public System.Collections.Generic.List<Agent> Agencies{get{return null;}} public Agent GetAgent(string s){return null;} public Agent GetSuitableAgentForContract(Contract c){return null;} } }
namespace Contracts{
 public enum ParameterState{Incomplete}
 public interface IContractParameterHost{}
 public class ContractParameter:IContractParameterHost{ public ParameterState State{get{return 0;}} protected virtual string GetHashString(){return null;} protected virtual string GetTitle(){return null;} protected virtual void OnSave(ConfigNode n){} protected virtual void OnLoad(ConfigNode n){} protected virtual void OnUpdate(){} protected void SetComplete(){} }
 public class Contract:IContractParameterHost{ public enum State{Generated} public enum ContractPrestige{Trivial} public enum DeadlineType{None}
  protected Agents.Agent agent; protected DeadlineType expiryType,deadlineType; public bool IgnoresWeight; public State ContractState{get{return 0;}} public int MissionSeed{get{return 0;}}
  public static Contract Generate(Type t,ContractPrestige p,int s,State st){return null;}
  protected virtual bool Generate(){return false;} public virtual bool MeetRequirements(){return false;} public virtual bool CanBeCancelled(){return false;} public virtual bool CanBeDeclined(){return false;}
  protected virtual string GetHashString(){return null;} protected virtual string GetTitle(){return null;} protected virtual string GetSynopsys(){return null;} protected virtual string GetDescription(){return null;} protected virtual string MessageCompleted(){return null;}
  protected virtual void OnSave(ConfigNode n){} protected virtual void OnLoad(ConfigNode n){} protected virtual void OnCompleted(){}
  public void Unregister(){} protected void SetExpiry(){} protected void SetFunds(float a,float b,float c,CelestialBody d){} protected void SetScience(float a,CelestialBody b){} protected void SetReputation(float a,float b,CelestialBody c){} protected void SetState(State s){}
  public ContractParameter AddParameter(ContractParameter p,string id){return p;} }
 public class ContractSystem:ScenarioModule{ public static ContractSystem Instance{get{return null;}} public List<Contract> Contracts{get{return null;}} }
}
