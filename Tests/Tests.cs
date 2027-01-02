using System; using System.Collections.Generic; using System.Reflection; using Megastructures; using UnityEngine; using Contracts;
static class T {
 static int bad;
 static void Near(string n,double a,double b,double tol){ bool ok=Math.Abs(a-b)<=tol; if(!ok)bad++; Console.WriteLine((ok?"ok   ":"FAIL ")+n+": "+a.ToString("G7")+" (expect "+b.ToString("G7")+")"); }
 static void Is(string n,bool ok){ if(!ok)bad++; Console.WriteLine((ok?"ok   ":"FAIL ")+n); }
 static void Call(object o,string m){ o.GetType().GetMethod(m,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(o,null); }
 static Vessel Ship(CelestialBody b,double lat,double lon,float mass,string part,double ec=0){
  var v=new Vessel{Bd=b,M=mass,loaded=true,Landed=true,latitude=lat,longitude=lon,altitude=75,vesselName=part??"ship",parts=new List<Part>(),O=new Orbit(0,0,7e5,0,0,0,0,b)};
  v.gameObject.all.Add(v); var p=new Part{partInfo=new AvailablePart{name=part??"pod"},flightID=(uint)(FlightGlobals.V.Count+100)}; p.Resources.ec=new PartResource{amount=ec,maxAmount=ec}; v.parts.Add(p);
  v.transform.position=b.GetWorldSurfacePosition(lat,lon,75); FlightGlobals.V.Add(v); return v; }
 static int Main(){
  var K=new CelestialBody{bodyName="Kerbin",Radius=600000,rotationPeriod=21549.425,sphereOfInfluence=84159286,atmosphereDepth=70000,atmosphere=true,ocean=true,isHomeWorld=true,GeeASL=1,Mu=3.5316e12,pqsController=new PQS(),C=new Vector3d(1000,-600500,300)};
  var Mun=new CelestialBody{bodyName="Mun",Radius=200000,rotationPeriod=138984.38,sphereOfInfluence=2429559,GeeASL=.166,Mu=6.5138398e10,pqsController=new PQS(),parent=K};
  K.parent=new CelestialBody{bodyName="Sun",Radius=2.6e8,Mu=1.1723328e18,rotationPeriod=432000,sphereOfInfluence=double.PositiveInfinity};   // Kerbin goes round the Sun
  FlightGlobals.B.Add(K);FlightGlobals.B.Add(Mun);
  Near("mu",Phys.Mu(K),3.5316e12,1e6);
  Near("Kerbin stationary altitude (wiki 2,863,334 m)",Phys.Sync(K)-K.Radius,2863334,200);
  Is("Mun stationary orbit is outside its SOI",Phys.Sync(Mun)>Mun.sphereOfInfluence);
  Near("circular speed at 100 km (wiki 2246)",MegaMath.CircularSpeed(K.Mu,700000),2246.1,1);
  double lo=MegaMath.MinReleaseRadius(K.Mu,Phys.Omega(K),675000,Phys.Sync(K)),pe,ap; MegaMath.Apsides(K.Mu,lo,Phys.Omega(K)*lo,0,out pe,out ap);
  Near("lowest elevator release has periapsis 75 km",pe-600000,75000,5); Console.WriteLine("     release altitude "+(lo-6e5)/1000+" km");
  MegaMath.Apsides(K.Mu,1.27*Phys.Sync(K),Phys.Omega(K)*1.27*Phys.Sync(K),0,out pe,out ap); Is("release above 1.26 sync escapes",double.IsInfinity(ap));
  MegaMath.Apsides(K.Mu,1.25*Phys.Sync(K),Phys.Omega(K)*1.25*Phys.Sync(K),0,out pe,out ap); Is("release at 1.25 sync does not",!double.IsInfinity(ap));
  Near("driver charge 10 t at 500 m/s",MegaMath.DriverCharge(10,500),12500,1e-6); Near("and back",MegaMath.DriverMaxSpeed(10,12500),500,1e-6);
  Near("wrap",MegaMath.WrapDegrees(359.5),-0.5,1e-9);

  Vector3d e=Phys.Aim(K,0,0,90,0),n=Phys.Aim(K,0,0,0,0),up=Phys.Aim(K,0,0,0,90);
  Is("aim: east follows rotation",Vector3d.Dot(e,Phys.Norm(K.getRFrmVel(K.GetWorldSurfacePosition(0,0,0))))>.9999); Is("aim: north",n.y>.9999); Is("aim: up",up.x>.9999);

  // ---- a made-up Mun: rolling ground and three craters, each with floor, 1 km walls and a rim ----
  double mw=2*Math.PI/138984.38; Mun.Ob=new Orbit(0,0,12000000,0,0,0,0,K){W=mw}; Mun.C=Mun.Ob.getPositionAtUT(0);
  double[][] cr={new double[]{3,178,8},new double[]{-6,60,9},new double[]{10,-100,7}}; string[] crn={"East Crater","Farside Crater","Northwest Crater"};
  Func<double,double,int,double> cd=(la,ln,i)=>{double x=MegaMath.WrapDegrees(ln-cr[i][1])*Math.Cos(la*Math.PI/180),y=la-cr[i][0];return Math.Sqrt(x*x+y*y)/cr[i][2];};
  Mun.pqsController.F=v=>{ double la=v.x,ln=v.y,hh=1500+60*Math.Sin(la*9)*Math.Cos(ln*7)+12*Math.Sin(ln*60+la*31); for(int i=0;i<3;i++){double d=cd(la,ln,i); if(d<1.25){ double w=d<.55?0:d<1?(.5-.5*Math.Cos(Math.PI*(d-.55)/.45)):1-(d-1); hh=600+(hh-600)*w*.95; } } return 200000+hh; };
  Mun.BiomeMap=new CBAttributeMapSO{F=(la,ln)=>{for(int i=0;i<3;i++) if(cd(la,ln,i)<1) return crn[i]; return "Highland Craters";}};
  Is("survey target is the Mun",Survey.Target==Mun);

  HighLogic.G=new Game{Mode=Game.Modes.CAREER}; HighLogic.LoadedScene=GameScenes.SPACECENTER; ResearchAndDevelopment.Instance=new ResearchAndDevelopment();
  var m=new MegaScenario(); m.OnAwake(); Call(m,"Start"); var cs=ContractSystem.Instance; float t=0;
  var desk=m.Desk; Station stn=null; var ui=m.gameObject.GetComponent<Ui>();
  Action wait=()=>{ t+=70; UnityEngine.Time.Now=t; var sc=HighLogic.LoadedScene; HighLogic.LoadedScene=GameScenes.SPACECENTER; Call(m,"Update"); HighLogic.LoadedScene=sc; };
  Action accept=()=>{ foreach(var c in cs.Contracts) if(c.ContractState==Contract.State.Offered) c.st=Contract.State.Active; };
  Action tick=()=>{ t+=1; UnityEngine.Time.Now=t; foreach(var c in cs.Contracts.ToArray()) if(c.ContractState==Contract.State.Active) foreach(var p in c.ps) p.Tick(); };
  Func<int> done=()=>cs.Contracts.FindAll(c=>c.ContractState==Contract.State.Completed).Count;
  MegaScenario.Tools=true;  // the test shortcuts, as with Test tools shown
  Action<string> press=q=>{ GUILayout.Press=q; Call(ui,"DrawTest"); if(GUILayout.Press!=null){Is("button exists: "+q,false);GUILayout.Press=null;} Call(ui,"Update"); };
  Is("stock generator gets nothing",Contract.Generate(typeof(MegaContract),0,1,Contract.State.Generated)==null);
  var mt=new KSPAchievements.CelestialBodySubtree{Body=Mun}; ProgressTracking.I.celestialBodyNodes=new[]{new KSPAchievements.CelestialBodySubtree{Body=K},mt};
  // ---- the space tower: the first three contracts ----
  wait(); Is("from the start, before orbit: only the prospecting contract on offer",cs.Contracts.Count==1&&cs.Contracts[0].Title.Contains("Prospecting"));
  { var sw0=new System.IO.StringWriter(); var ow0=Console.Out; GUILayout.Show=true; Console.SetOut(sw0); Call(ui,"Status"); Console.SetOut(ow0); GUILayout.Show=false;
    Is("  the window says Mission Control has it",sw0.ToString().Contains("Mission Control has a contract: Prospecting")); }
  accept(); wait();
  { var sw1=new System.IO.StringWriter(); var ow1=Console.Out; GUILayout.Show=true; Console.SetOut(sw1); Call(ui,"Status"); Console.SetOut(ow1); GUILayout.Show=false;
    Is("  accepted: a prospecting box with the share mapped, and the scanner lent",sw1.ToString().Contains("Prospecting around the Space Center")&&sw1.ToString().Contains("0% of 50%")); }
  { var kw=Mapping.For(K,true); for(int i=0;i<kw.cells.Length;i++) kw.cells[i]=true; tick(); tick();
    Is("  the ground round the Space Center mapped: prospecting complete, the tower line moves on",cs.Contracts[0].ContractState==Contract.State.Completed&&m.Done(Stage.Prospect));
    for(int i=0;i<kw.cells.Length;i++) kw.cells[i]=false; cs.Contracts.Clear(); }
  ProgressTracking.I.celestialBodyHome.orbit.Done=true; wait(); Is("tower site contract offered after first orbit",cs.Contracts.Count==1&&cs.Contracts[0].Title.Contains("tower"));
  { var sw0=new System.IO.StringWriter(); var ow0=Console.Out; GUILayout.Show=true; Console.SetOut(sw0); Call(ui,"Status"); Console.SetOut(ow0); GUILayout.Show=false;
    Is("  offered: the window says to accept it in Mission Control",sw0.ToString().Contains("Accept it to start")); }
  accept();
  { K.pqsController.F=pv=>{ double pla=pv.x, plo=pv.y, dd=Math.Sqrt((pla+0.1)*(pla+0.1)+(plo+76.0)*(plo+76.0)); return 600000+70+(dd<0.15?1930:dd<0.4?1930*(0.4-dd)/0.25:0); };      // a plateau 2 km up, 15 km west of the Space Center
    Action survey=()=>typeof(Ui).GetMethod("TowerSurveyPanel",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(ui,new object[]{K});
    var sc0=HighLogic.LoadedScene; HighLogic.LoadedScene=GameScenes.SPACECENTER; survey(); Is("  the tower survey starts by itself",m.TowerSearching);
    for(int i=0;i<4000&&m.TowerSearching;i++) Call(m,"Update"); HighLogic.LoadedScene=sc0;
    Is("  tower sites found: "+string.Join("; ",m.towerCandidates.ConvertAll(c=>c.name+" "+c.Floor.ToString("F0")+" m, "+(Towers.FromKsc(c)/1000).ToString("F0")+" km").ToArray()),m.towerCandidates.Count==3);
    var best=m.towerCandidates[0]; Is("  first pick is on the plateau, so the tower is shorter",best.Floor>1900&&best.Height<18200&&best.BodyTonnes==Math.Ceiling(2.5*best.Height/1000));
    Is("  the others keep 20 km apart",m.towerCandidates.TrueForAll(c=>c==best||Phys.GroundDistance(K,c.lat,c.lon,best.lat,best.lon)>=20000)&&m.towerCandidates.TrueForAll(c=>Towers.FromKsc(c)>=Cfg.TowerMinKm*1000-1));
    var cap=new System.IO.StringWriter(); var old=Console.Out; GUILayout.Show=true; Console.SetOut(cap); GUILayout.Press=best.name; survey(); GUILayout.Press=null; survey(); Console.SetOut(old); GUILayout.Show=false;
    Is("  picking a site shows what it needs",cap.ToString().Contains("Tower to build")&&cap.ToString().Contains("Build the tower here"));
    GUILayout.Press="Build the tower here"; survey(); Is("  the build button is there",GUILayout.Press==null); GUILayout.Press=null; Call(ui,"Update"); Is("  tower chosen",m.towers.Count==1&&m.towers[0]==best&&m.towerCandidates.Count==0);
    tick(); Is("  site contract complete",done()==1&&m.stage==Stage.TowerBuild); Is("  canisters unlocked",ResearchAndDevelopment.Exp.Contains(Phys.BigCanister));
    wait(); Is("build contract offered",cs.Contracts[cs.Contracts.Count-1].Title.Contains("build the space tower")); accept();
    var tw=m.towers[0]; double half=Cfg.TowerFootTonnes+Cfg.TowerPowerTonnes+tw.BodyTonnes/2;
    Is("  nothing stands before the foot",tw.Built==0); tw.Deliver(Cfg.TowerFootTonnes+Cfg.TowerPowerTonnes); Is("  foot and power, no tower yet",tw.FootDone&&tw.PowerDone&&tw.Built==0);
    tw.Deliver(tw.BodyTonnes/2); Near("  half the parts, half the height",tw.Built,tw.Height/2,1); Is("  not open yet",!tw.Open);
    // the drawing, from the ground near the foot
    { bool wf=HighLogic.LoadedSceneIsFlight; var ws=HighLogic.LoadedScene; HighLogic.LoadedSceneIsFlight=true; HighLogic.LoadedScene=GameScenes.FLIGHT; var gv=Ship(K,tw.lat,tw.lon+0.004,5,null); gv.Landed=true; FlightGlobals.A=gv;
      Call(m,"Update"); var td=m.gameObject.GetComponent<TowerDrawer>(); Call(td,"LateUpdate"); var fl=BindingFlags.NonPublic|BindingFlags.Instance;
      var bays=(List<GameObject>)typeof(TowerDrawer).GetField("bays",fl).GetValue(td); int shown=bays.FindAll(bg=>bg.activeSelf).Count; Is("  bays drawn near the camera: "+shown,shown>3&&shown<200);
      var stack=(List<double[]>)typeof(TowerDrawer).GetField("stack",fl).GetValue(td); Near("  the bay stack reaches the top deck",stack[stack.Count-1][0]+20*stack[stack.Count-1][1],tw.Height,0.01); Near("  and starts at the foot, as wide as the legs there",stack[0][1]*20,tw.HalfWidth(Math.Max(0,stack[0][0])),3);
      var pad=(GameObject)typeof(TowerDrawer).GetField("pad",fl).GetValue(td); Is("  the working deck sits on top of what is built",pad!=null&&Math.Abs(pad.transform.localPosition.y-tw.Built)<0.01);
      bool over=bays.Exists(bg=>bg.activeSelf&&bg.transform.localPosition.y>=tw.Built); Is("  no bays above what is built",!over);
      Func<GameObject,int> solids=go=>go.transform.GetComponentsInChildren<MeshCollider>().Length+go.transform.GetComponentsInChildren<BoxCollider>().Length;
      Is("  every bay drawn is solid",bays.TrueForAll(bg=>solids(bg)==1)); Is("  so is the deck on top, round the lift hole",solids(pad)==4);
      var hull=(Mesh)typeof(TowerDrawer).GetField("bayHull",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null); Is("  the bay's solid frame: 24 bars",hull!=null&&hull.vertices.Length==24*8&&hull.triangles.Length==24*36);
      { bool openShaft=true; foreach(var hv in hull.vertices) if(Math.Sqrt(hv.x*hv.x+hv.z*hv.z)<15) openShaft=false; Is("  with the lift shaft left open",openShaft); }
      var faded=bays.FindAll(bg=>{ var rrs=bg.transform.GetComponentsInChildren<Renderer>(); return rrs.Length>0&&rrs[0].Block!=null&&rrs[0].Block.F.ContainsKey("_Opacity"); }); Is("  bays fade in by distance",faded.Count==shown);
      var lm=(Mesh)typeof(TowerDrawer).GetField("legMesh",fl).GetValue(td); Is("  legs drawn the full height",lm!=null&&lm.vertices.Length==6*25*4);
      HighLogic.LoadedSceneIsFlight=false; HighLogic.LoadedScene=GameScenes.SPACECENTER; Camera.Main.transform.position=(Vector3)K.GetWorldSurfacePosition(Elevators.KscLat,Elevators.KscLon,100); Call(td,"LateUpdate");
      Is("  drawn at the Space Center too, from its camera",typeof(TowerDrawer).GetField("root",fl).GetValue(td)!=null&&((Mesh)typeof(TowerDrawer).GetField("legMesh",fl).GetValue(td)).vertices.Length==6*25*4);
      { var stale=m.gameObject.AddComponent<TowerDrawer>(); stale.Site=TowerSite.Load(new Func<ConfigNode>(()=>{ var sn2=new ConfigNode(); tw.Save(sn2); return sn2; })()); HighLogic.LoadedSceneIsFlight=true; HighLogic.LoadedScene=GameScenes.FLIGHT; Call(stale,"LateUpdate");
        Is("  a drawer left from another scene's copy of the tower stops drawing",typeof(TowerDrawer).GetField("root",fl).GetValue(stale)==null); }
      FlightGlobals.V.Remove(gv); HighLogic.LoadedSceneIsFlight=wf; HighLogic.LoadedScene=ws; }
    tw.Deliver(1000); Is("  finished: open, full height",tw.Open&&Math.Abs(tw.Built-tw.Height)<1e-6);
    // a launch site of the game's own kind
    // a launch site of the game's own kind, as the Desert and Woomerang sites, when Making History is there (switched off for now: issue #1)
    Call(m,"Update"); Is("  switched off: not a launch site",PSystemSetup.Instance.LaunchSites.Count==0); TowerLaunchSite.Enabled=true; Call(m,"Update"); var lsite=PSystemSetup.Instance.LaunchSites.Find(l=>l.name==TowerLaunchSite.Facility);
    Is("  finished tower added to the launch sites",lsite!=null&&PSystemSetup.Instance.LaunchSites.Count==1&&lsite.editorFacility==EditorFacility.VAB&&lsite.launchSiteName.Contains(tw.name)&&lsite.pqsName=="Kerbin");
    Is("  on a PQSCity2 at the foot of the tower",lsite!=null&&lsite.setUp&&lsite.placed&&lsite.pqsCity2.lat==tw.lat&&lsite.pqsCity2.lon==tw.lon&&Math.Abs(lsite.pqsCity2.alt-(tw.Floor+TowerDrawer.LiftDeck))<1e-9&&lsite.pqsCity2.setUp&&lsite.pqsCity2.orientated&&lsite.pqsCity2.sphere==K.pqsController);
    Is("  with its spawn point",lsite!=null&&lsite.spawnPoints.Length==1&&lsite.spawnPoints[0].host==lsite&&lsite.spawnPoints[0].spawnTransformURL=="spawn"&&lsite.launchSiteTransformURL==TowerLaunchSite.Facility);
    Call(m,"Update"); Is("  only once",PSystemSetup.Instance.LaunchSites.Count==1);
    { double wl=tw.lon; tw.lon+=0.5; Call(m,"Update"); var ls2=PSystemSetup.Instance.LaunchSites.Find(l=>l.name==TowerLaunchSite.Facility); Is("  a different tower (another save) replaces it",PSystemSetup.Instance.LaunchSites.Count==1&&ls2!=lsite); tw.lon=wl; Call(m,"Update"); }
    Action status2=()=>typeof(Ui).GetMethod("Contents",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(ui,null);
    { var ws=HighLogic.LoadedScene; HighLogic.LoadedScene=GameScenes.EDITOR; EditorLogic.fetch=new EditorLogic{ship=new ShipConstruct{parts=new List<Part>()}};
      GUILayout.Press="Launch from the tower"; status2(); Call(ui,"Update"); Is("  in the editor: launch from the tower's own launch site, with the move from the pad armed too",EditorLogic.fetch.launchSiteName==TowerLaunchSite.Facility&&m.launchToTower);
      GUILayout.Press="Launch from the Space Center"; status2(); Call(ui,"Update"); Is("  and back to the launch pad",EditorLogic.fetch.launchSiteName=="LaunchPad");
      HighLogic.LoadedScene=ws; EditorLogic.fetch=null; }
    Action settle=()=>{ Call(m,"Update"); UnityEngine.Time.Now+=3; Call(m,"Update"); };
    { bool wf=HighLogic.LoadedSceneIsFlight; var ws=HighLogic.LoadedScene; HighLogic.LoadedSceneIsFlight=true; HighLogic.LoadedScene=GameScenes.FLIGHT;
      var nv=Ship(K,tw.lat,tw.lon,2,null); nv.situation="PRELAUNCH"; nv.Landed=true; nv.loaded=true; FlightGlobals.A=nv; Call(m,"Update");
      Is("  a ship launched at the tower is left to settle first",nv.GetComponent<TowerLift>()==null);
      nv.packed=true; UnityEngine.Time.Now+=3; Call(m,"Update"); Is("  and not taken while the game still has it on rails",nv.GetComponent<TowerLift>()==null);
      nv.packed=false; Call(m,"Update"); Is("  then goes onto the lift",nv.GetComponent<TowerLift>()!=null&&nv.GetComponent<TowerLift>().phase==TowerLift.Phase.Parked);
      nv.GetComponent<TowerLift>().Unload(); settle(); Is("  once only: unloading it does not put it back",nv.GetComponent<TowerLift>()==null);
      FlightGlobals.V.Remove(nv); HighLogic.LoadedSceneIsFlight=wf; HighLogic.LoadedScene=ws; }
    // without Making History: the game takes no new launch sites, so launches go by way of the pad
    PSystemSetup.MakingHistory=false; TowerLaunchSite.Unregister(); Call(m,"Update");
    Is("  without Making History: not a launch site",PSystemSetup.Instance.LaunchSites.Count==0);
    { var ws=HighLogic.LoadedScene; HighLogic.LoadedScene=GameScenes.EDITOR; EditorLogic.fetch=new EditorLogic{ship=new ShipConstruct{parts=new List<Part>()}};
      GUILayout.Press="Launch from the tower"; status2(); Call(ui,"Update"); Is("  launch from the tower by way of the pad",m.launchToTower&&EditorLogic.fetch.launchSiteName=="LaunchPad");
      HighLogic.LoadedScene=ws; EditorLogic.fetch=null; }
    { bool wf=HighLogic.LoadedSceneIsFlight; var ws=HighLogic.LoadedScene; HighLogic.LoadedSceneIsFlight=true; HighLogic.LoadedScene=GameScenes.FLIGHT;
      var pv=Ship(K,Elevators.KscLat,Elevators.KscLon,2,null); pv.situation="PRELAUNCH"; pv.Landed=true; pv.loaded=true; pv.landedAt="LaunchPad"; FlightGlobals.A=pv; settle();
      Is("  a ship launched on the pad goes to the tower lift once it has settled",pv.GetComponent<TowerLift>()!=null&&pv.GetComponent<TowerLift>().site==tw);
      pv.GetComponent<TowerLift>().Unload(); FlightGlobals.V.Remove(pv);
      m.launchToTower=false; var qv=Ship(K,Elevators.KscLat,Elevators.KscLon,2,null); qv.situation="PRELAUNCH"; qv.Landed=true; qv.loaded=true; qv.landedAt="LaunchPad"; FlightGlobals.A=qv; settle();
      Is("  not when launching from the Space Center",qv.GetComponent<TowerLift>()==null); FlightGlobals.V.Remove(qv);
      HighLogic.LoadedSceneIsFlight=wf; HighLogic.LoadedScene=ws; }
    PSystemSetup.MakingHistory=true; TowerLaunchSite.Unregister(); TowerLaunchSite.Enabled=false; Call(m,"Update");
    tick(); Is("  build contract complete",done()==2&&m.stage==Stage.TowerRide);
    wait(); Is("launch contract offered",cs.Contracts[cs.Contracts.Count-1].Title.Contains("launch from the tower")); accept();
    { // the lift measures a ship from its centre of mass, which KSP places it by; rockets stand up, planes stay level
      var nv2=Ship(K,0,20,5,null); var np=nv2.parts[0]; np.transform.position=nv2.transform.position; var nmf=np.gameObject.AddComponent<MeshFilter>(); np.gameObject.AddComponent<Renderer>();
      var nvs=new List<Vector3>(); for(int i=0;i<24;i++){ double an=i*Math.PI/12; nvs.Add(new Vector3((float)Math.Cos(an),0,(float)Math.Sin(an))); nvs.Add(new Vector3((float)Math.Cos(an),-8,(float)Math.Sin(an))); } nmf.sharedMesh=new Mesh{V=nvs.ToArray()};
      nv2.ComOffset=new Vector3d(0,-4,0); Vector3d yup=new Vector3d(0,1,0);
      Near("  a ship with its root at the nose: 4 m of it below its centre of mass (m)",Phys.Underside(nv2,yup,nv2.CoMD),-4.15,0.01);
      Near("  (8 m below the root, which the lift measured from before) (m)",Phys.Underside(nv2,yup),-8.15,0.01);
      Is("  a rocket stands nose up on the lift, whichever way it lay",Phys.Sub(TowerLift.Stand(nv2),Phys.Norm((Vector3d)nv2.transform.up)).magnitude<1e-9&&!TowerLift.OnWheels(nv2));
      np.Modules.Add(new WheelStub{moduleName="ModuleWheelBase"});
      Is("  a ship on wheels rides as it stands on them, a plane level",TowerLift.OnWheels(nv2)&&Phys.Sub(TowerLift.Stand(nv2),Phys.Up(nv2)).magnitude<1e-9);
      FlightGlobals.V.Remove(nv2); }
    // the lift
    { bool wf=HighLogic.LoadedSceneIsFlight; var ws=HighLogic.LoadedScene; HighLogic.LoadedSceneIsFlight=true; HighLogic.LoadedScene=GameScenes.FLIGHT;
      var lv=Ship(K,tw.lat,tw.lon+0.004,8,null); lv.Landed=true; FlightGlobals.A=lv;
      var cap2=new System.IO.StringWriter(); var old2=Console.Out; GUILayout.Show=true; Console.SetOut(cap2); Call(ui,"DrawTest"); Console.SetOut(old2); GUILayout.Show=false;
      Is("  beside the tower: the lift offered",cap2.ToString().Contains("Load onto the lift"));
      press("Load onto the lift"); var lift=lv.GetComponent<TowerLift>();
      Is("  turned first, then placed, so standing it up does not move its centre of mass off the deck",lv.TurnedAt>0&&Orbit.Last!=null&&Orbit.Last.PlacedAt>lv.TurnedAt);
      { var tdl=m.gameObject.GetComponent<TowerDrawer>(); Call(tdl,"LateUpdate");
        var dk=(GameObject)typeof(TowerDrawer).GetField("deck",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(tdl);
        Vector3d foot=K.GetWorldSurfacePosition(tw.lat,tw.lon,tw.Floor), fu=Phys.Norm(Phys.Sub(foot,Phys.Centre(K)));
        Near("  the lift deck is drawn at the lift's own height, where the ship stands on it, wherever the ship's root part is (m)",Vector3d.Dot(Phys.Sub((Vector3d)dk.transform.position,foot),fu),TowerDrawer.LiftDeck+TowerLift.Spare,0.05); } Is("  on the lift at the foot",lift!=null&&lift.phase==TowerLift.Phase.Parked&&Math.Abs(lift.r-TowerLift.FootDeck(tw))<1e-6);
      lv.packed=true; Call(lift,"FixedUpdate"); Is("  waiting at the foot it counts as landed, so ships can be switched and time warped",lv.Landed&&lv.situation=="LANDED"&&lv.parts[0].GroundContact&&lv.landedAt==tw.name);
      press("Go up"); double ut0=Planetarium.UT, secs=0; lv.packed=true; Planetarium.UT+=0.1; Call(lift,"FixedUpdate"); Is("  moving: flying again",!lv.Landed&&lv.situation=="FLYING"&&!lv.parts[0].GroundContact);
      for(int i=0;i<20000&&lift.phase==TowerLift.Phase.Moving;i++){ Planetarium.UT+=0.1; Call(lift,"FixedUpdate"); }
      secs=Planetarium.UT-ut0;
      Is("  at the top in "+secs.ToString("F0")+" s, clamped",lift.phase==TowerLift.Phase.Clamped&&secs>60&&secs<200&&Math.Abs(lift.r-TowerLift.TopDeck(tw))<1e-3);
      Call(lift,"FixedUpdate"); Is("  clamped on the pad: landed again",lv.Landed&&lv.situation=="LANDED");
      Is("  and KSP is told how it stands now, so time warp keeps it so",lv.posvel>0&&lv.srfRelRotation.Equals(Quaternion.Inverse(K.bodyTransform.rotation)*lv.transform.rotation));
      var lsn=new ConfigNode(); m.OnSave(lsn); Is("  the ride is saved with the game",lsn.GetNode("LIFT")!=null&&lsn.GetNode("LIFT").GetValue("phase")=="Clamped");
      lv.packed=false; lv.srf_velocity=new Vector3d(0,-3,0); TowerLift.ThrustOf=x=>0; Call(lift,"FixedUpdate"); Call(lift,"FixedUpdate");
      Is("  off rails, the clamps hold it: still on the pad",lv.GetComponent<TowerLift>()!=null&&lv.srf_velocity.magnitude<0.5);
      TowerLift.ThrustOf=x=>x.GetTotalMass()*9.81*1.5; Call(lift,"FixedUpdate");
      Is("  engines lit: clamps let go",lv.GetComponent<TowerLift>()==null&&m.towerLaunched==lv.id.ToString());
      Is("  and it is flying, no longer touching anything",!lv.Landed&&lv.situation=="FLYING"&&!lv.parts[0].GroundContact);
      TowerLift.ThrustOf=x=>0;
      lv.situation="ORBITING"; Call(m,"Update"); Is("  orbit from the tower counted",m.Stat("towerOrbits")>=1&&m.towerLaunched=="");
      FlightGlobals.V.Remove(lv); HighLogic.LoadedSceneIsFlight=wf; HighLogic.LoadedScene=ws; }
    tick(); Is("  launch contract complete",done()==3&&m.stage==Stage.Survey);
    // ---- the crook: a side contract, offered alongside the chain ----
    { wait(); var ck=cs.Contracts.Find(c=>c.Title.Contains("launch rail"));
      Is("crook side contract offered after the tower ride",ck!=null&&ck.ContractState==Contract.State.Offered);
      Is("  the Mun survey still waits for the Mun",cs.Contracts.FindAll(c=>c.ContractState==Contract.State.Offered).Count==1);
      Is("  parts go nowhere before it is accepted",!tw.CrookWanted&&tw.Deliver(5)==0);
      accept(); Is("  accepted: the tower takes crook parts",tw.CrookWanted&&Math.Abs(tw.Deliver(5)-5)<1e-9&&!tw.CrookDone);
      Is("  and only what it needs",Math.Abs(tw.Deliver(100)-(Cfg.CrookTonnes-5))<1e-9&&tw.CrookDone&&m.Stat("crooksBuilt")>=1);
      tick(); Is("  built: first goal met",ck.ps[0].State.ToString()=="Complete");
      var ct=tw.Crook; var cp=ct.Path; double pf,pu,df,du;
      cp.At(0,out pf,out pu,out df,out du); Is("  starts at the foot, just out from the east face, going straight up",Math.Abs(pu-TowerDrawer.LiftDeck)<0.01&&Math.Abs(pf-ct.Face(0)-CrookTrack.Gap)<0.01&&du>0.999);
      cp.At(cp.Length,out pf,out pu,out df,out du); double exitA=Math.Atan2(du,df)*180/Math.PI;
      Is("  ends level with the top deck at "+exitA.ToString("F1")+"°, "+(pf/1000).ToString("F1")+" km out",Math.Abs(pu-tw.Height)<1&&Math.Abs(exitA-CrookTrack.Exit)<0.5&&pf>2000&&pf<3500);
      Is("  swings out from "+(ct.BendsAt/1000).ToString("F1")+" km, gently: tightest "+(cp.TightestRadius()/1000).ToString("F1")+" km",ct.BendsAt>5000&&ct.BendsAt<11000&&cp.TightestRadius()>18000);
      var st=ct.Struts(); Is("  struts back to the tower: "+st.Count,st.Count>=8&&st.TrueForAll(se=>se[2]>se[0]&&Math.Abs(se[1]-se[3])<1e-9));
      var cfc=Forecast.Make(ct,1000); Is("  1000 m/s: "+cfc.seconds.ToString("F0")+" s, "+cfc.peakG.ToString("F1")+" g, apoapsis "+((cfc.ap-K.Radius)/1000).ToString("F0")+" km",cfc.peakG>4&&cfc.peakG<8&&cfc.ap-K.Radius>40000&&cfc.seconds>30);
      bool wf=HighLogic.LoadedSceneIsFlight; var ws=HighLogic.LoadedScene; HighLogic.LoadedSceneIsFlight=true; HighLogic.LoadedScene=GameScenes.FLIGHT;
      var cv=Ship(K,tw.lat,tw.lon+0.004,8,null); cv.Landed=true; FlightGlobals.A=cv; cv.gameObject.AddComponent<Rigidbody>(); cv.parts[0].gameObject=cv.gameObject;
      GUILayout.Show=true; var capc=new System.IO.StringWriter(); var oldc=Console.Out; Console.SetOut(capc); Call(ui,"DrawTest"); Console.SetOut(oldc); GUILayout.Show=false;
      Is("  beside the tower: the crook offered",capc.ToString().Contains("Load onto the launch rail"));
      press("Load onto the launch rail"); var cride=cv.GetComponent<RailRide>(); Is("  on the crook's sled",cride!=null&&cride.track==ct&&cride.site==null&&RailRide.Current==cride&&cride.startAt>=RailRide.Start);
      capc=new System.IO.StringWriter(); GUILayout.Show=true; Console.SetOut(capc); Call(ui,"DrawTest"); Console.SetOut(oldc); GUILayout.Show=false;
      Is("  the throw panel: speed, g and apoapsis",capc.ToString().Contains("THROW")&&capc.ToString().Contains("Apoapsis")&&capc.ToString().Contains(" g"));
      { Vector3d fo,ff,fu; ct.Frame(out fo,out ff,out fu); Is("  the crook's east and up are exactly square, so the drawing matches the path",Math.Abs(Vector3d.Dot(ff,fu))<1e-9); }
      press("Move across to the lift"); Is("  crook to lift: off the sled, onto the lift deck at the foot",cv.GetComponent<RailRide>()==null&&RailRide.Current==null&&cv.GetComponent<TowerLift>()!=null&&TowerLift.Current.phase==TowerLift.Phase.Parked);
      press("Move across to the launch rail"); Is("  and back: off the lift, onto the sled",cv.GetComponent<TowerLift>()==null&&TowerLift.Current==null&&cv.GetComponent<RailRide>()!=null&&RailRide.Current.track==ct);
      press("Get off: set the ship down at the foot"); Is("  get off: off the sled, lowered to the ground",cv.GetComponent<RailRide>()==null&&RailRide.Current==null&&cv.GetComponent<TetherBrake>()!=null);
      UnityEngine.Object.Destroy(cv.GetComponent<TetherBrake>()); cv.Landed=true;
      press("Load onto the launch rail"); cride=cv.GetComponent<RailRide>();
      Vector3d co,cfw,cup; ct.Frame(out co,out cfw,out cup);
      Vector3d cP=cv.O.getPositionAtUT(0); cv.transform.position=cP; cv.srf_velocity=new Vector3d(0,0,0); double cdt=.02; var crb=cv.GetComponent<Rigidbody>();
      Vector3d dd0=Phys.Sub(cP,co); Is("  loaded up the face, on its outside: "+Vector3d.Dot(dd0,cup).ToString("F0")+" m up",Vector3d.Dot(dd0,cup)>20&&Vector3d.Dot(dd0,cfw)>ct.Face(0)+CrookTrack.Gap);
      Is("  nose up the rail, back to the tower",Vector3d.Dot(cv.transform.up,cup)>0.99&&Vector3d.Dot(cv.transform.forward,cfw)<-0.99);
      FlightCamera.fetch=new FlightCamera(); RideCamera.Tick(); Is("  the camera sticks to the ship on the crook",FlightCamera.fetch.pivotTranslateSharpness>=1000);
      Call(m.gameObject.GetComponent<TowerDrawer>(),"LateUpdate"); Is("  the tower's solids are off while it rides, so the camera isn't pushed about",Solids.Off);
      double secs=0; bool cleared=false, held=true, standing=false; OrbitPhysicsManager.held=0;
      for(int k=0;k<20000;k++){
        if(k==100) cride.Fire(1000);
        Planetarium.UT+=cdt; Call(cride,"FixedUpdate"); if(cride.fired) secs+=cdt;
        if(cv.GetComponent<RailRide>()==null){ cleared=true; break; }
        if(k==99) standing=cv.Landed&&OrbitPhysicsManager.held==0;
        if(OrbitPhysicsManager.held==0&&cride.armed) held=false; OrbitPhysicsManager.held=0; }
      Is("  waiting, it stands on the shelf under its tail in ordinary physics, counted as landed",standing);
      Is("  held on rails the whole ride",held);
      RideCamera.Tick(); Is("  and lets go of it after",Math.Abs(FlightCamera.fetch.pivotTranslateSharpness-.5f)<1e-6);
      Call(m.gameObject.GetComponent<TowerDrawer>(),"LateUpdate"); Is("  solids back on",!Solids.Off);
      Vector3d endP=Phys.Swap(cv.O.pos)+K.C, endV=Phys.Swap(cv.O.vel); double pf2,pu2,df2,du2; cp.At(cp.Length,out pf2,out pu2,out df2,out du2);
      Vector3d railEnd=co+cfw*pf2+cup*pu2; double cExitV=Vector3d.Dot(Phys.Sub(endV,K.getRFrmVel(endP)),cfw*df2+cup*du2);
      Is("  thrown: off the end at "+cExitV.ToString("F0")+" m/s after "+secs.ToString("F0")+" s, "+Phys.Sub(endP,railEnd).magnitude.ToString("F1")+" m from the rail's end",cleared&&Math.Abs(cride.now-1000)<1&&Math.Abs(cExitV-1000)<5&&secs>30&&secs<45&&Phys.Sub(endP,railEnd).magnitude<20);
      Is("  counted, and watched for orbit",m.Stat("crookThrows")>=1&&m.crookLaunched==cv.id.ToString()&&RailRide.Current==null);
      cv.situation="ORBITING"; Call(m,"Update"); Is("  orbit after the crook counted",m.Stat("crookOrbits")>=1&&m.crookLaunched=="");
      tick(); Is("  crook contract complete, the chain where it was",ck.ContractState==Contract.State.Completed&&m.done.Contains(Stage.TowerCrook)&&m.stage==Stage.Survey);
      wait(); Is("  not offered again",cs.Contracts.FindAll(c=>c.Title.Contains("launch rail")&&c.ContractState==Contract.State.Offered).Count==0);
      var ccn=new ConfigNode(); m.OnSave(ccn); Is("  saved: side step done, crook built",new List<string>(ccn.GetValues("done")).Contains(Stage.TowerCrook.ToString())&&ccn.GetNode("TOWER").GetValue("crook")!=null);
      var cdraw=new CrookDrawing(); cdraw.Tick(tw,co+cfw*200+cup*500); var pools=(Dictionary<string,List<GameObject>>)typeof(CrookDrawing).GetField("pools",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(cdraw);
      int trusses=pools.ContainsKey("crook_truss")?pools["crook_truss"].FindAll(pg=>pg.activeSelf).Count:0, rails=pools.ContainsKey("rail")?pools["rail"].FindAll(pg=>pg.activeSelf).Count:0;
      Is("  drawn near the camera from a small pool: "+trusses+" girder, "+rails+" rail pieces",trusses>20&&trusses<250&&rails>10&&rails<120);
      cdraw.Tick(tw,co+cup*200000); trusses=pools["crook_truss"].FindAll(pg=>pg.activeSelf).Count; Is("  and none from far away",trusses==0); cdraw.Clear();
      FlightGlobals.V.Remove(cv); HighLogic.LoadedSceneIsFlight=wf; HighLogic.LoadedScene=ws; }
    m.towers.Clear(); Call(m,"Update"); System.Threading.Thread.Sleep(10); typeof(MegaScenario).GetField("siteCheck",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(m,0f); Call(m,"Update"); Is("  no tower, no launch site",PSystemSetup.Instance.LaunchSites.Count==0);
    K.pqsController.F=null; cs.Contracts.RemoveAll(c=>c.ContractState==Contract.State.Completed); GameDatabase.Count.Clear(); m.towers.Clear(); Call(m,"Update"); }      // the rest counts the Mun and later contracts from zero
  wait(); Is("no offer before coming home from the Mun",cs.Contracts.Count==0);
  mt.returnFromOrbit.Done=true; wait(); Is("survey offered",cs.Contracts.Count==1&&cs.Contracts[0].Title.Contains("survey"));
  { var af=typeof(Contract).GetField("agent",BindingFlags.NonPublic|BindingFlags.Instance); var al=Contracts.Agents.AgentList.Instance; Is("contract carries our agency",ReferenceEquals(af.GetValue(cs.Contracts[0]),al.Ours)); af.SetValue(cs.Contracts[0],new Contracts.Agents.Agent()); wait(); Is("older contract rebranded",ReferenceEquals(af.GetValue(cs.Contracts[0]),al.Ours)); }
  { var af=typeof(Contract).GetField("agent",BindingFlags.NonPublic|BindingFlags.Instance); var al=Contracts.Agents.AgentList.Instance; var rescue=new Contract(); af.SetValue(rescue,al.Ours); cs.Contracts.Add(rescue); t+=10; UnityEngine.Time.Now=t; Call(m,"Update"); Is("no polling: left alone until an event",ReferenceEquals(af.GetValue(rescue),al.Ours)); GameEvents.Contract.onOffered.Fire(rescue);
    Is("a stock contract with our agency is handed back when offered",ReferenceEquals(af.GetValue(rescue),al.Stock)&&ReferenceEquals(af.GetValue(cs.Contracts[0]),al.Ours)); af.SetValue(rescue,al.Ours); GameEvents.Contract.onContractsLoaded.Fire(); Is("  and when the save's contracts load",ReferenceEquals(af.GetValue(rescue),al.Stock)); cs.Contracts.Remove(rescue); }
  wait(); Is("only one at a time",cs.Contracts.Count==1); Call(desk,"Update"); Is("no search until accepted",!desk.Searching);
  Is("the scanner is already lent from prospecting",ResearchAndDevelopment.Exp.Contains(Phys.ScannerPart)); accept(); wait(); Is("scanner lent on accepting",ResearchAndDevelopment.Exp.Contains(Phys.ScannerPart)); t+=1; UnityEngine.Time.Now=t; Call(desk,"Update"); Is("no search before mapping from orbit",!desk.Searching);
  // ---- mapping the Mun from orbit ----
  { bool wasFlight=HighLogic.LoadedSceneIsFlight; var wasScene=HighLogic.LoadedScene; HighLogic.LoadedSceneIsFlight=true; HighLogic.LoadedScene=GameScenes.FLIGHT; var mv=Ship(Mun,0,0,5,Phys.ScannerPart,1e9); mv.Landed=false; double ma=250000; mv.O=new Orbit(40,0,ma,0,0,0,0,Mun){W=Math.Sqrt(Mun.Mu/(ma*ma*ma))}; var sc=mv.parts[0].gameObject.AddComponent<MegaSurveyScanner>(); sc.part=mv.parts[0]; sc.on=true; FlightGlobals.A=mv;
    Func<double,double,double> orbitMap=(mdt,until)=>{ m.maps.Clear(); Planetarium.UT=0; for(double ut=0;ut<=until;ut+=mdt){ Planetarium.UT=ut; var q=mv.O.getRelativePositionAtUT(ut); double rr=q.magnitude; mv.latitude=Math.Asin(q.z/rr)*180/Math.PI; mv.longitude=MegaMath.WrapDegrees(Math.Atan2(q.y,q.x)*180/Math.PI-360/Mun.rotationPeriod*ut+17); mv.altitude=rr-Mun.Radius; t+=.6f; UnityEngine.Time.Now=t; Call(desk,"Update"); } return Mapping.Coverage(Mun,-45,45); };
    cs.Contracts[0].st=Contract.State.Offered; double fine=orbitMap(20,40000), warp=orbitMap(2000,40000); cs.Contracts[0].st=Contract.State.Active; Is("  no search while the contract is not accepted",!desk.Searching); Near("  time warp leaves no gaps: coverage at 100x vs 1x steps",warp,fine,.02); Console.WriteLine("     status: "+sc.status);
    double hrs=0; m.maps.Clear(); { Planetarium.UT=0; for(double ut=0;ut<4e5;ut+=500){ Planetarium.UT=ut; var q=mv.O.getRelativePositionAtUT(ut); double rr=q.magnitude; mv.latitude=Math.Asin(q.z/rr)*180/Math.PI; mv.longitude=MegaMath.WrapDegrees(Math.Atan2(q.y,q.x)*180/Math.PI-360/Mun.rotationPeriod*ut+17); mv.altitude=rr-Mun.Radius; t+=.6f; UnityEngine.Time.Now=t; tick(); Call(desk,"Update"); if(desk.Searching){hrs=ut/3600;break;} } }
    Is("half the near side patch under Kerbin mapped from a 50 km orbit in "+hrs.ToString("F1")+" game hours, then the search starts by itself",desk.Searching&&hrs>0.05&&hrs<30&&Survey.MapCoverage(Mun)>=.5);
    { var pr=mv.parts[0].Resources.ec; pr.amount=100; Call(sc,"FixedUpdate"); Near("  steady power draw: one physics step",100-pr.amount,Cfg.ScanPower*.02,1e-6); TimeWarp.CurrentRate=100; pr.amount=100; Call(sc,"FixedUpdate"); Near("  and scaled by time warp",100-pr.amount,Cfg.ScanPower*2,1e-4); TimeWarp.CurrentRate=1; pr.amount=1e9; }
    sc.OffAction(null); Is("  action group: off",!sc.on); sc.OnAction(null); sc.OnAction(null); Is("  action group: on, and on again stays on",sc.on); sc.ToggleAction(null); sc.ToggleAction(null); Is("  action group: toggle twice",sc.on); sc.status="Mapping";
    { var of=typeof(Ui).GetField("open",BindingFlags.NonPublic|BindingFlags.Instance); Call(ui,"Update"); Is("  window opened for the map the first time",(bool)of.GetValue(ui)); of.SetValue(ui,false);
      var cap=new System.IO.StringWriter(); var old=Console.Out; GUILayout.Show=true; Console.SetOut(cap); Call(ui,"DrawTest"); Console.SetOut(old); GUILayout.Show=false; Is("  map shown once while mapping",System.Text.RegularExpressions.Regex.Matches(cap.ToString(),"Mapped from orbit").Count==1); }
    tick(); Is("  map goal met",cs.Contracts[0].ps[0].State==ParameterState.Complete);
    { var full=new WorldMap{body="Full"}; for(int i=0;i<full.cells.Length;i++) full.cells[i]=true; var fn=new ConfigNode(); full.Save(fn); string cells=fn.GetValue("cells");
      Is("  saved map has no // for KSP to take as a comment",!cells.Contains("/")&&!cells.Contains("="));
      var back=WorldMap.Load(fn); Is("  and loads back whole",Array.TrueForAll(back.cells,c=>c));
      var old=new ConfigNode(); old.AddValue("body","Old"); old.AddValue("cells",Convert.ToBase64String(new byte[]{1,2,3,4,5,6,7,8,255,255,255}).Substring(0,13)); var ob=WorldMap.Load(old); Is("  a map cut short by an older version keeps what it can",ob!=null&&ob.cells[0]&&ob.cells[9]); }
    var saveMap=new ConfigNode(); m.OnSave(saveMap); var msv=new MegaScenario(); msv.OnLoad(saveMap); Is("  map saved",msv.maps.ContainsKey("Mun")&&Math.Abs(msv.maps["Mun"].Coverage(-45,45)-Mapping.Coverage(Mun,-45,45))<1e-9); typeof(MegaScenario).GetProperty("Instance").GetSetMethod(true).Invoke(null,new object[]{m});
    // the rest of the tests want the same sites as before: map everything
    foreach(var w in m.maps.Values) for(int i=0;i<w.cells.Length;i++) w.cells[i]=true;
    { var keepC=new List<RailSite>(m.candidates); m.candidates.Clear(); mv.latitude=5; mv.longitude=20; double gT=Phys.Terrain(Mun,5,20); mv.altitude=gT+12000; t+=.6f; UnityEngine.Time.Now=t; Call(desk,"Update"); Is("  12 km above the ground is a close survey, whatever the height above sea level: "+sc.status,sc.status.StartsWith("Scanning"));
      mv.altitude=Math.Max(gT+20000,16000); t+=.6f; UnityEngine.Time.Now=t; Call(desk,"Update"); Is("  20 km above it maps",sc.status.StartsWith("Mapping")); m.candidates.AddRange(keepC); }
    FlightGlobals.V.Remove(mv); Planetarium.UT=0; HighLogic.LoadedSceneIsFlight=wasFlight; HighLogic.LoadedScene=wasScene; }
  var sw=System.Diagnostics.Stopwatch.StartNew(); int fr=0; while(desk.Searching&&fr<200000){ Call(desk,"Work2"); fr++; } Console.WriteLine("     search took "+sw.ElapsedMilliseconds+" ms");
  foreach(var c in m.candidates) Console.WriteLine("     "+c.name+": score "+c.score.ToString("F0")+", dip "+c.dip.ToString("F0")+" m");
  { var rl=Survey.Rule(Mun); double ula,ulo; Survey.Under(Mun,out ula,out ulo); Is("  the contract rule allows the point under Kerbin and turns down a site 40 deg away",rl!=null&&rl(ula,ulo)&&!rl(ula,ulo+40)); } Is("career: at least three sites, all within 15 deg of the point under Kerbin: "+m.candidates.Count,m.candidates.Count>=3&&m.candidates.TrueForAll(c=>Survey.FromUnder(Mun,c.lat,c.lon)<=Survey.NearSide+0.5)); { double gp=1e9; foreach(var c in m.candidates) for(int i=0;i<c.rail.Length;i++){ double la,ln; ShotMath.Walk(c.lat,c.lon,c.heading,i*c.step/2e5,out la,out ln); gp=Math.Min(gp,c.rail[i]-Phys.Terrain(Mun,la,ln)); } Is("rails clear the ground by "+gp.ToString("F1")+" m",gp>4); } foreach(var c in m.candidates.FindAll(x=>Array.IndexOf(crn,x.name)>=0)) Is("  "+c.name+" start is inside it",cd(c.lat,c.lon,Array.IndexOf(crn,c.name))<1&&c.score>30&&c.tallest<320);
  { var flat=new double[110]; var bumpy=new double[110]; for(int i=0;i<110;i++){ double x=i*150.0, wl=x<7000?0:x<12000?900*(.5-.5*Math.Cos(Math.PI*(x-7000)/5000)):900; flat[i]=wl; bumpy[i]=wl+(x<2500?140*(.5+.5*Math.Cos(Math.PI*x/2500)):0); }
    var pf0=RailProfile.Solve(flat,150,6,8000,3000,12000,1.63); var pb=RailProfile.Solve(bumpy,150,6,8000,3000,12000,1.63); Is("strict search turns down a 100 m drop",pb==null);
    RailProfile.Loose=true; pb=RailProfile.Solve(bumpy,150,6,8000,3000,12000,1.63); var pfl=RailProfile.Solve(flat,150,6,8000,3000,12000,1.63); RailProfile.Loose=false;
    Console.WriteLine("     flat floor "+pf0.score.ToString("F0")+", plateau then drop (loose) "+pb.score.ToString("F0")+" (dip "+pb.dip.ToString("F0")+" m)"); Is("  and the loose one marks it down hard",pb.dip>90&&pf0.dip<10&&pfl.score-pb.score>45);
    var wash=new double[110]; for(int i=0;i<110;i++){ double x=i*150.0; wash[i]=flat[i]+(x<6000?25*(.5-.5*Math.Cos(2*Math.PI*x/1500)):0); }
    var pwash=RailProfile.Solve(wash,150,6,8000,3000,12000,1.63); Console.WriteLine("     washboard of 25 m dips: "+(pwash==null?"none":pwash.score.ToString("F0")+" (dip "+pwash.dip.ToString("F0")+", downhill "+pwash.descent.ToString("F0")+" m)")); Is("  several small dips add up",pwash==null||pf0.score-pwash.score>15); }
  Is("equator preferred but not required",RailProfile.EquatorFactor(3)>.95&&RailProfile.EquatorFactor(-30)<.75&&RailProfile.EquatorFactor(-30)>.5);
  foreach(var c in m.candidates){ double la,ln; Survey.Parking(c,out la,out ln); double dd=Phys.GroundDistance(Mun,la,ln,c.lat,c.lon); Is("  parking "+dd.ToString("F0")+" m away, tilt "+Survey.Spread(Mun,la,ln,12).ToString("F1")+" m in 24",dd>150&&dd<1500&&Survey.Spread(Mun,la,ln,12)<3); }
  HighLogic.LoadedSceneIsFlight=true; HighLogic.LoadedScene=GameScenes.FLIGHT; GUILayout.Show=false;
  var sv=Ship(Mun,0,0,5,null); sv.Landed=false; FlightGlobals.A=sv;
  t+=1; UnityEngine.Time.Now=t; Call(desk,"Update"); Is("waypoints up",FinePrint.WaypointManager.On.Count==m.candidates.Count);
  // scanning: needs the part, switched on, powered, low, and flown along the whole line
  Action beat=()=>{ t+=.6f; UnityEngine.Time.Now=t; Call(desk,"Update"); };
  Action<RailSite,double,double,double> fly=(c,alt,side,upto)=>{ double len=(c.rail.Length-1)*c.step; sv.altitude=alt; for(double d=-12000;d<len*upto;d+=330){ double la,ln; ShotMath.Walk(c.lat,c.lon,c.heading,d/Mun.Radius,out la,out ln); double l2,n2; ShotMath.Walk(la,ln,c.heading+90,side/Mun.Radius,out l2,out n2); sv.latitude=l2; sv.longitude=n2; beat(); } };
  var c0=m.candidates[0]; sv.parts[0].Resources.ec.amount=400; fly(c0,9000,0,1.1); Is("no scanner, no survey",c0.Swept==0);
  var sc1=sv.parts[0].gameObject.AddComponent<MegaSurveyScanner>(); sc1.part=sv.parts[0]; sv.parts[0].vessel=sv; sc1.OnStart(PartModule.StartState.None); Is("button named",sc1.Events["x"].guiName.Contains("switch on")&&sc1.Events["x"].guiActive);
  fly(c0,9000,0,1.1); Is("switched off does nothing",c0.Swept==0); sc1.ToggleScan();
  fly(c0,20000,0,1.1); Is("too high for a close look, so it maps instead: "+sc1.status,c0.Swept==0&&sc1.status.StartsWith("Mapping"));
  fly(c0,9000,9000,1.1); Is("9 km off to the side misses",c0.Swept==0);
  sv.srf_velocity=new Vector3d(10,0,500); sv.srfSpeed=500; fly(c0,9000,7400,.12); Is("part way: "+c0.Swept+" of 24 strips, "+RailSite.Needed+" needed",c0.Swept>4&&c0.Swept<RailSite.Needed&&!c0.scanned); GUILayout.Show=false; Call(ui,"DrawTest"); Call(sc1,"LateUpdate");
  sc1.status="Scanning"; for(int k=0;k<50;k++) Call(sc1,"FixedUpdate"); double pw=sv.parts[0].Resources.ec.amount; Is("uses power steadily: "+pw.ToString("F1"),pw<400); sv.parts[0].Resources.ec.amount=0; int w0=c0.Swept; fly(c0,9000,0,1.1); Is("no power, no survey",c0.Swept==w0&&sc1.status=="No power"); sv.parts[0].Resources.ec.amount=2000;
  { var sn0=new ConfigNode(); c0.Save(sn0); Is("half a survey survives saving",RailSite.Load(sn0).Swept==w0); }
  fly(c0,9000,0,1.1); Is("second pass finishes it",c0.scanned);
  foreach(var c in m.candidates.ToArray()) fly(c,9000,-4000,1.1); Is("all three mapped",m.candidates.TrueForAll(c=>c.scanned)); Call(ui,"DrawTest");
  tick(); Is("not done until a site is chosen",done()==0);
  var pick=m.candidates.Find(c=>c.AlongOrbit()<-.35)??m.candidates[0]; foreach(var c in m.candidates) Console.WriteLine("     "+c.name+": along orbit "+c.AlongOrbit().ToString("F2")+"  "+c.Side());
  GUILayout.Show=true; press(pick.name); GUILayout.Show=true; press("Build the station here"); GUILayout.Show=false;
  tick(); Is("survey complete, canisters unlocked",done()==1&&m.sites.Count==1&&ResearchAndDevelopment.Exp.Contains(Phys.BigCanister)&&ResearchAndDevelopment.Exp.Count==3);
  var st0=m.sites[0]; Console.WriteLine("     built on 50 m grid: "+st0.Path.Length.ToString("F0")+" m, tightest "+st0.Path.TightestRadius().ToString("F0")+" m, exit "+st0.angle.ToString("F1"));
  t+=1; UnityEngine.Time.Now=t; Call(desk,"Update"); Is("survey markers cleared, only the station site left",FinePrint.WaypointManager.On.Count==1&&FinePrint.WaypointManager.On[0].EndsWith("station site")); wait(); stn=m.gameObject.GetComponent<Station>(); Is("one station drawer",stn!=null&&stn.Site==st0);

  // ---- the planning panel in the VAB ----
  { var sc=HighLogic.LoadedScene; HighLogic.LoadedScene=GameScenes.EDITOR; HighLogic.LoadedSceneIsFlight=false; Action plan=()=>{ t+=1; UnityEngine.Time.Now=t; Call(ui,"PlanPanel"); Call(ui,"Update"); };
    var cap=new System.IO.StringWriter(); var old=Console.Out; Func<string> read=()=>{ cap.GetStringBuilder().Length=0; GUILayout.Show=true; Console.SetOut(cap); plan(); Console.SetOut(old); GUILayout.Show=false; return cap.ToString(); };
    EditorLogic.fetch=new EditorLogic{ship=new ShipConstruct{parts=new List<Part>()}}; string q=read(); Is("empty VAB: lists needs without judging",q.Contains("No ship yet")&&q.Contains("Station core: 6.0 t")&&!q.Contains("| Need")&&!q.Contains("| OK"));
    var cn1=new Part{mass=.5f,partInfo=new AvailablePart{name=Phys.BigCanister}}; cn1.Resources.parts=new PartResource{amount=400,maxAmount=400}; var cn2=new Part{mass=.5f,CrewCapacity=3,partInfo=new AvailablePart{name=Phys.BigCanister}}; cn2.Resources.parts=new PartResource{amount=400,maxAmount=400}; EditorLogic.fetch.ship.parts.Add(cn1); EditorLogic.fetch.ship.parts.Add(cn2);
    q=read(); Is("8 t of cargo: core covered, power short, three trips",q.Contains("| Station core: 6.0 t\n  | OK")&&q.Contains("| Power plant: 5.0 t\n  | Need\n  | this trip brings 2.0")&&q.Contains("3 trips like this")); Console.Write(q);
    foreach(var j in new[]{"Survey","Crew","Ship to fire","Elevator","Ring"}){ GUILayout.Press=j; plan(); q=read(); Is("  "+j+" panel",q.Length>200); if(j=="Survey")Is("  scanner missing",q.Contains("| Survey scanner, Utility tab\n  | Need")); if(j=="Crew")Is("  seats fine",System.Text.RegularExpressions.Regex.IsMatch(q,"\\| Seats[^\\n]*\\n  \\| OK")); if(j=="Elevator")Is("  lists Kerbin and not the Mun",q.Contains("Kerbin 2,863 km")&&!q.Contains("Mun ")); }
    EditorLogic.fetch=null; HighLogic.LoadedScene=sc; HighLogic.LoadedSceneIsFlight=true; }

  // ---- finding the site from the cockpit ----
  { var be=m.gameObject.GetComponent<Beacons>(); var setsF=typeof(Beacons).GetField("sets",BindingFlags.NonPublic|BindingFlags.Instance); Func<int> shown=()=>((System.Collections.IDictionary)setsF.GetValue(be)).Count;
    var ln0=Ship(Mun,st0.lat,st0.lon-2,8,null); ln0.Landed=false; ln0.altitude=9000; ln0.transform.position=Mun.GetWorldSurfacePosition(ln0.latitude,ln0.longitude,9000); FlightGlobals.A=ln0;
    Near("bearing to a site due east",Beacons.Bearing(ln0,st0),90,1); ln0.latitude=st0.lat+1; ln0.longitude=st0.lon; Near("bearing from the north",Beacons.Bearing(ln0,st0),180,1); ln0.latitude=st0.lat; ln0.longitude=st0.lon-2;
    Call(be,"LateUpdate"); Is("station marked, finished survey lines not",shown()==1); Event.Now=EventType.Repaint; Call(be,"OnGUI"); string lb=GUI.Labels[GUI.Labels.Count-1]; Is("label: "+lb.Replace("\n"," / "),lb.Contains("11 km, bearing 090")&&lb.Contains("4.5 km to the circle"));
    ln0.longitude=st0.lon-.5; Call(be,"LateUpdate"); Call(be,"OnGUI"); Is("says when you are inside it",GUI.Labels[GUI.Labels.Count-1].Contains("In range")); int lc=GUI.Labels.Count; ln0.Landed=true; Call(be,"OnGUI"); Is("label goes once landed",GUI.Labels.Count==lc);
    MapView.MapIsEnabled=true; Call(be,"LateUpdate"); Is("hidden on the map",shown()==0); MapView.MapIsEnabled=false; m.Desk.ShowSurvey=true; m.candidates[0].scanned=false; ln0.latitude=m.candidates[0].lat; ln0.longitude=m.candidates[0].lon-3; Call(be,"LateUpdate"); Is("unfinished survey line drawn while surveying",shown()>=1); m.candidates[0].scanned=true; m.Desk.ShowSurvey=false; Event.Now=EventType.Layout;
    float ex,ey; Beacons.Place(500,400,10,1920,1080,out ex,out ey); Is("on screen: in place",ex==500&&ey==680); Beacons.Place(5000,400,10,1920,1080,out ex,out ey); Is("off to the right: pinned right",ex==1690); Beacons.Place(300,400,-10,1920,1080,out ex,out ey); Is("behind: pinned to an edge",ex==1690&&ey==990);
    FlightGlobals.V.Remove(ln0); }

  // deliveries
  var hl=Ship(Mun,st0.lat,st0.lon-.1,12,null); hl.Crew=2; hl.parts[0].Resources.parts=new PartResource{amount=800,maxAmount=800}; FlightGlobals.A=hl;
  Action draw=()=>{Call(stn,"LateUpdate");}; draw(); Func<string,int> cnt=q=>{int z;return GameDatabase.Count.TryGetValue("Megastructures/Station/"+q,out z)?z:0;};
  Is("site marker shown, no core yet",cnt("marker")==1&&cnt("station_core")==0);
  { var cm=hl.parts[0].gameObject.AddComponent<MegaCanister>(); cm.part=hl.parts[0]; hl.parts[0].vessel=hl; cm.OnStart(PartModule.StartState.None); Action poke=()=>{ t+=1; UnityEngine.Time.Now=t; Call(cm,"Update"); }; var ev=cm.Events["x"];
    double keep=hl.longitude; hl.longitude=st0.lon-1; poke(); Is("canister button hidden 3.5 km away",!ev.guiActive&&!ev.active); hl.longitude=keep; hl.Landed=false; poke(); Is("hidden while flying",!ev.guiActive); hl.Landed=true; poke(); Is("shows in range: "+ev.guiName,ev.guiActive&&ev.active&&ev.guiName=="Unload 8.0 t at "+st0.name);
    hl.parts[0].Resources.parts.amount=100; cm.UnloadParts(); poke(); Is("unloads this canister, then hides",Math.Abs(st0.core-1)<1e-9&&hl.parts[0].Resources.parts.amount<1e-9&&!ev.guiActive); st0.core=0; hl.parts[0].Resources.parts.amount=800; }
  press("Unload station parts"); Near("8 t: core full, power 2",st0.core+st0.power*10,26,1e-9); Near("  hold emptied",hl.parts[0].Resources.parts.amount,0,1e-9);
  wait(); accept(); tick(); Is("one delivery contract with three goals, core ticked",done()==1&&cs.Contracts[1].ps.Count==3&&cs.Contracts[1].ps[0].State==ParameterState.Complete&&cs.Contracts[1].ps[1].State!=ParameterState.Complete); draw(); Is("core built",cnt("station_core")==1&&cnt("station_power")==0);
  hl.parts[0].Resources.parts.amount=600; press("Unload station parts"); tick(); Is("power ticked, contract still open",done()==1&&cs.Contracts[1].ps[1].State==ParameterState.Complete); draw(); int r1=cnt("rail"); Near("a third of the rail",r1*40/st0.Path.Length,.333,.02);
  hl.parts[0].Resources.parts.amount=700; press("Unload station parts"); Near("only takes what it needs",hl.parts[0].Resources.parts.amount,100,1e-6); draw(); Near("whole rail",cnt("rail")*40/st0.Path.Length,1,.02); Console.WriteLine("     "+cnt("rail")+" rail pieces, "+cnt("mast")+" mast pieces");
  tick(); Is("delivery contract done",done()==2);
  { var ro=HighLogic.G.CrewRoster; Is("no workers yet",m.workers.Count==0); wait(); accept(); wait(); Is("two tourist workers hired on accepting",m.workers.Count==2&&ro.all.Count==2&&ro.all.TrueForAll(k=>k.type==ProtoCrewMember.KerbalType.Tourist)); Is("  with the Station Worker job",ro.all.TrueForAll(k=>k.trait==Workers.Trait));
    var stray=new ProtoCrewMember{name="Bob",type=ProtoCrewMember.KerbalType.Applicant,trait=Workers.Trait}; ro.all.Add(stray); Workers.FixRecruits(); Is("  a recruit KSP gave our job gets an ordinary one: "+stray.trait,stray.trait!=Workers.Trait&&ro.all[0].trait==Workers.Trait); ro.all.Remove(stray);
    hl.Crew=3; var pilot=new ProtoCrewMember{name="Jeb"}; ro.all.Add(pilot); hl.parts[0].protoModuleCrew.Add(pilot); hl.parts[0].protoModuleCrew.Add(ro.all[0]); GUILayout.Show=true; Call(ui,"DrawTest"); GUILayout.Show=false; Is("one worker is not enough, even with a pilot",!st0.crewed);
    hl.parts[0].protoModuleCrew.Add(ro.all[1]); press("Commission: 2 workers move in"); Is("open",st0.Open); Is("workers gone from ship and game, pilot stays",hl.parts[0].protoModuleCrew.Count==1&&hl.parts[0].protoModuleCrew[0]==pilot&&ro.all.Count==1&&m.workers.Count==0&&st0.staff.Count==2);
    var sv2=new ConfigNode(); m.OnSave(sv2); var mwk=new MegaScenario(); mwk.OnLoad(sv2); Is("staff and hiring saved",mwk.sites[0].staff.Count==2&&(bool)typeof(MegaScenario).GetField("staffed",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(mwk));
    Funding.Instance=new Funding(); Is("hiring costs funds",Workers.Pay(50000)&&Funding.Instance.f==50000&&!Workers.Pay(60000)); Funding.Instance=null; ro.all.Remove(pilot); } tick(); Is("needs a shot too",done()==2);

  // ---- the ride, with every part simulated ----
  var rs=hl; rs.gameObject.AddComponent<Rigidbody>(); rs.parts[0].gameObject=rs.gameObject; rs.gameObject.AddComponent<Collider>();
  var p2=new Part{partInfo=new AvailablePart{name="pod"}}; p2.gameObject.AddComponent<Rigidbody>(); rs.parts.Add(p2);
  Mun.C=Mun.C+Mun.GetWorldSurfacePosition(st0.lat,st0.lon,st0.rail[0])*-1;   // keep the origin near the ship, as KSP does
  rs.transform.position=Mun.GetWorldSurfacePosition(rs.latitude,rs.longitude,700);
  // a 2.5 m tank 7 m long with an engine bell behind: the root part is 2 m from the nose
  { var mf=rs.gameObject.AddComponent<MeshFilter>(); rs.gameObject.AddComponent<Renderer>(); var vs=new List<Vector3>(); for(int i=0;i<72;i++){ double an=i*Math.PI/36; vs.Add(new Vector3((float)(1.25*Math.Cos(an)),2,(float)(1.25*Math.Sin(an)))); vs.Add(new Vector3((float)(1.25*Math.Cos(an)),-5,(float)(1.25*Math.Sin(an)))); vs.Add(new Vector3((float)(.6*Math.Cos(an)),-7,(float)(.6*Math.Sin(an)))); } mf.sharedMesh=new Mesh{V=vs.ToArray()}; }
  rs.transform.rotation=Quaternion.AngleAxis(37,new Vector3(.6f,0,.8f));
  rs.M=20; Call(ui,"DrawTest"); rs.M=12;
  GUILayout.Show=true; press("Load onto the rail"); var ride=rs.GetComponent<RailRide>(); Is("on the sled",ride!=null); Near("  length",ride.Length,9,.01); Near("  middle",ride.Middle,-2.5,.01); Near("  sled centre",ride.SledAt,40,.01);
  Vector3d o,fw,ru; st0.Frame(out o,out fw,out ru);
  // mock Teleport only rewrites the orbit, so put the ship where the orbit says, tail-ru and spinning to be awkward
  Vector3d wp=rs.O.getPositionAtUT(0)+new Vector3d(0,0,0); Near("  placed at the sled",Phys.Sub(wp,o).magnitude,43,8);
  Near("  nose along rail",Vector3d.Dot(rs.transform.up,fw),1,.01); Near("  belly down",Vector3d.Dot(rs.transform.forward,ru),-1,.01);
  Call(ui,"DrawTest"); GUILayout.Show=false;
  FlightCamera.fetch=new FlightCamera(); RideCamera.Tick(); Is("camera held in Free mode and above the ground",FlightCamera.fetch.mode==FlightCamera.Modes.FREE&&FlightCamera.fetch.camPitch>.1f);
  double sledGap=0; var sledF=typeof(Station).GetField("sled",BindingFlags.NonPublic|BindingFlags.Instance);
  // simulate in rail axes with doubles; transform is float so keep the origin near the ship
  Vector3d C0=Mun.C; Vector3d P=wp; rs.srf_velocity=new Vector3d(0,0,0); double dt=.02; var rb=rs.GetComponent<Rigidbody>(); rb.angularVelocity=new Vector3(.2f,.1f,0);
  double restH=0,maxOff=0,maxTilt=0,peak=0,T0=0; bool shot=false; Vector3d last=rs.srf_velocity; double exitV=0,exitAng=0; int k2=0;
  AudioSource.Log.Clear();
  for(;k2<20000;k2++){
    if(k2==150){ press("FIRE"); shot=true; T0=0; }
    rs.srf_velocity=rs.srf_velocity+Phys.Up(rs)*(-Phys.Gravity(rs)*dt);           // gravity, as KSP applies it
    Vector3d before=rs.srf_velocity; Call(ride,"FixedUpdate"); if(rs.GetComponent<RailRide>()==null) break;
    P=P+rs.srf_velocity*dt; if(P.magnitude>1500){ Mun.C=Mun.C+P*-1; P=new Vector3d(0,0,0); st0.Frame(out o,out fw,out ru); } rs.transform.position=P; T0+=dt;
    var w=rb.angularVelocity; double wm=Math.Sqrt(w.x*w.x+w.y*w.y+w.z*w.z)*dt; if(wm>1e-9){double q=Math.Sin(wm/2)/wm*dt; rs.transform.rotation=new Quaternion(w.x*q,w.y*q,w.z*q,Math.Cos(wm/2))*rs.transform.rotation;}
    if(shot&&ride.fired&&k2%25==0){ Call(stn,"LateUpdate"); Vector3d dd=Phys.Sub(P,o); double at=st0.Path.Nearest(Vector3d.Dot(dd,fw),Vector3d.Dot(dd,ru))+ride.Middle; if(at<st0.Path.Length){ double pf,pu,df,du; st0.Path.At(at,out pf,out pu,out df,out du); sledGap=Math.Max(sledGap,Math.Abs(((GameObject)sledF.GetValue(stn)).transform.localPosition.z-pf)); } }
    if(k2>140){ double pf,pu,df,du; Vector3d d=Phys.Sub(P,o); double s1=st0.Path.Nearest(Vector3d.Dot(d,fw),Vector3d.Dot(d,ru)); st0.Path.At(s1,out pf,out pu,out df,out du); Vector3d nr=ru*df+fw*-du,dr=fw*df+ru*du; double off=Phys.Sub(d,fw*pf+ru*pu).magnitude; if(k2==141)restH=off; if(k2==145)Near("     root above rail: 1.25 m tank resting between the blocks",off,1.97+0.0,.06);
      maxOff=Math.Max(maxOff,Math.Abs(off-restH)); if(shot){maxTilt=Math.Max(maxTilt,Math.Acos(Math.Min(1,Vector3d.Dot(rs.transform.up,dr)))*180/Math.PI); peak=Math.Max(peak,Phys.Sub(rs.srf_velocity,last).magnitude/dt/9.81);} exitV=Vector3d.Dot(rs.srf_velocity,dr); exitAng=Math.Asin(Vector3d.Dot(dr,Phys.Up(rs)))*180/Math.PI; }
    last=rs.srf_velocity; }
  Console.WriteLine("     ride "+T0.ToString("F1")+" s, exit "+exitV.ToString("F0")+" m/s at "+exitAng.ToString("F1")+" deg, worst drift off the rail "+maxOff.ToString("F2")+" m, worst nose error "+maxTilt.ToString("F1")+" deg, peak "+peak.ToString("F1")+" g");
  Call(stn,"LateUpdate"); Console.WriteLine("     sounds: "+string.Join(", ",AudioSource.Log.ToArray())); Is("launch sounds in order",string.Join(",",AudioSource.Log.ToArray()).StartsWith("play klaxon,play doors,play dump,play motor")&&AudioSource.Log.Contains("stop klaxon")&&AudioSource.Log.Contains("stop motor")&&AudioSource.Log[AudioSource.Log.Count-1]=="play release");
  Is("sled stays under the ship (worst "+sledGap.ToString("F2")+" m)",sledGap<.1);
  RideCamera.Tick(); Is("camera still held just after launch",FlightCamera.fetch.mode==FlightCamera.Modes.FREE); t+=11; UnityEngine.Time.Now=t; RideCamera.Tick(); Is("then handed back",FlightCamera.fetch.mode==FlightCamera.Modes.AUTO); FlightCamera.fetch=null;
  var fc=Forecast.Make(st0,exitV); Is("drift under 1 m",maxOff<1); Is("nose within 6 deg",maxTilt<6); Near("peak g matches the forecast",peak,fc.peakG,fc.peakG*.3+.5);
  Near("home periapsis from the default speed (km)",fc.homePe/1000-600,31.5,12); Is("sled freed, capacitors charging",RailRide.Current==null&&st0.readyAt>0);
  tick(); Is("first throw done, portable driver unlocked",done()==3&&ResearchAndDevelopment.Exp.Contains(Phys.DriverPart));
  var sn=new ConfigNode(); m.OnSave(sn); var ms=new MegaScenario(); ms.OnLoad(sn); Is("station save round trip",ms.sites.Count==1&&ms.sites[0].Open&&ms.sites[0].rail.Length==st0.rail.Length&&Math.Abs(ms.sites[0].Path.Length-st0.Path.Length)<.5&&ms.candidates.Count==m.candidates.Count);
  { var oc=new ConfigNode(); oc.AddValue("step",2); var old=new MegaContract(); old.LoadIt(oc); old.AddParameter(new MegaGoal("core"),null); int before=m.stage; old.Check(); Is("an old delivery contract finishing does not skip ahead",m.stage==before); }
  { int before=m.stage; wait(); m.SetStep(Stage.Station); Is("reset to the station step",m.stage==Stage.Station); wait(); var nw=cs.Contracts[cs.Contracts.Count-1]; Is("  delivery contract offered again: "+nw.Title,nw.Title.Contains("assembly")&&nw.ContractState==Contract.State.Offered); cs.Contracts.Remove(nw); m.SetStep(before); cs.Contracts.RemoveAll(c=>c.ContractState==Contract.State.Offered); }
  { var g1=new MegaGoal("sitechosen"); var g2=new MegaGoal("survey3"); Is("goals made now are not met by old stations",m.sites.Count>0&&!Goals.Met("sitechosen",m.Stat("sitesChosen"))); MegaScenario.Count("sitesChosen"); MegaScenario.Count("linesMapped",2); var gs=typeof(MegaGoal).GetField("start",BindingFlags.NonPublic|BindingFlags.Instance); Is("  but are by a new one",Goals.Met("sitechosen",(double)gs.GetValue(g1))&&!Goals.Met("survey3",(double)gs.GetValue(g2))); }
  { var keep=m.maps["Mun"]; m.maps.Clear(); var none=new List<RailSite>(); foreach(var so in Survey.Search(Mun,none)){} Is("nothing mapped, nothing found",none.Count==0); m.maps["Mun"]=keep; }
  { var ghost=Survey.Refine(st0); ghost.name=st0.name; ghost.lat+=1; Is("a second site in a crater with a station counts as taken",Survey.Neighbour(ghost)==st0); }
  { var ov=new ConfigNode(); ov.AddValue("version",4); ov.AddValue("stage",3); var mo=new MegaScenario(); mo.OnLoad(ov); Is("a save from before the tower moves on past the three tower steps",mo.stage==3+Stage.Survey); typeof(MegaScenario).GetProperty("Instance").GetSetMethod(true).Invoke(null,new object[]{m}); }
  foreach(var oc in new[]{0,3,4,8}){ var cn5=new ConfigNode(); cn5.AddValue("step",2); if(oc>0)cn5.AddValue("plan",oc); var c5=new MegaContract(); c5.LoadIt(cn5); Is("  a contract from older plan "+oc+" is withdrawn",c5.Outdated); }
  { var cn6=new ConfigNode(); cn6.AddValue("step",2); cn6.AddValue("plan",9); var c6=new MegaContract(); c6.LoadIt(cn6); Is("  one from this plan is kept",!c6.Outdated&&c6.StageIndex==2); }
  MegaScenario mm=m; typeof(MegaScenario).GetProperty("Instance").GetSetMethod(true).Invoke(null,new object[]{m});
  wait(); accept(); Is("elevator study offered",cs.Contracts[3].Title.Contains("feasibility"));
  // ---- a second station on the Mun, and a third on another airless world ----
  { Cfg.Test=true; var two=Ship(Mun,0,0,8,null); two.Crew=2; two.Landed=true; FlightGlobals.A=two; GUILayout.Press=null; press("Plan another launch station"); t+=1; UnityEngine.Time.Now=t; Call(desk,"Update"); Is("markers return for a new survey, open station renamed",FinePrint.WaypointManager.On.Count==m.candidates.Count+1&&FinePrint.WaypointManager.On.Exists(x=>x.EndsWith("launch station"))); var spot2=m.candidates[0]; press(spot2.name); press("Build the station here");
    t+=1; UnityEngine.Time.Now=t; Call(desk,"Update"); Is("two station markers, no survey ones",FinePrint.WaypointManager.On.Count==2); Is("two stations",m.sites.Count==2&&!m.candidates.Contains(spot2)); var s2=m.sites[1]; Is("first is untouched",st0.Open&&!s2.Open);
    two.latitude=s2.lat; two.longitude=s2.lon-.1; press("Shortcut: build it all now"); Is("nearest one was built",s2.Open); wait(); Is("each has a drawer",m.gameObject.GetComponents().FindAll(x=>x is Station).Count==2);
    var close=Survey.Refine(s2); m.candidates.Add(close); close.scanned=true; close.name="Too near"; press("Plan another launch station"); press("Too near"); press("Build the station here"); Is("refuses one on top of another",m.sites.Count==2); m.candidates.Remove(close);
    var Dres=new CelestialBody{bodyName="Dres",Radius=138000,rotationPeriod=34800,sphereOfInfluence=32832840,Mu=2.1484489e10,GeeASL=.115,pqsController=new PQS{F=v=>138000+800+500*Math.Sin(v.y*6)*Math.Cos(v.x*2)},parent=new CelestialBody{bodyName="Sun",Radius=2.6e8,Mu=1.1723328e18,rotationPeriod=432000,sphereOfInfluence=double.PositiveInfinity}};
    Dres.BiomeMap=new CBAttributeMapSO{F=(la,ln)=>"Ridges"}; Dres.Ob=new Orbit(0,0,4.0839e10,0,0,0,0,Dres.parent){W=Math.Sqrt(1.1723328e18/Math.Pow(4.0839e10,3))}; Dres.C=Dres.Ob.getPositionAtUT(0); FlightGlobals.B.Add(Dres);
    Is("Kerbin cannot host a rail, Dres can",!Survey.CanHost(K)&&Survey.CanHost(Dres)&&Survey.CanHost(Mun));
    { var dm=Mapping.For(Dres,true); for(int i=0;i<dm.cells.Length;i++) dm.cells[i]=true; }
    desk.Begin(Dres); int gd=0; while(desk.Searching&&gd++<100000) Call(desk,"Work2"); var dc=m.candidates.FindAll(c=>c.body=="Dres"); Is("sites found without named craters: "+dc.Count,dc.Count>0);
    if(dc.Count>0){ var f3=Forecast.Make(dc[0],700); Is("leaves for a solar orbit near Dres's own ("+Phys.Km(f3.homePe)+" by "+Phys.Km(f3.homeAp)+")",f3.escapes&&f3.homePe<4.1e10&&f3.homeAp>4.0e10&&f3.homePe>3e10); Console.WriteLine("     "+dc[0].Side()); }
    var n2=new ConfigNode(); m.OnSave(n2); var m3=new MegaScenario(); m3.OnLoad(n2); Is("both stations saved",m3.sites.Count==2&&m3.sites[1].Open);
    press("Shortcut: remove station"); Is("asks first",m.sites.Count==2); press("Really remove"); Is("removed only that one",m.sites.Count==1&&m.sites[0]==st0); wait(); Cfg.Test=false; }
  FlightGlobals.V.Clear();

  // ---- elevator: feasibility and choosing a base ----
  FlightGlobals.V.Clear(); double sync=Phys.Sync(K); Func<string,object[],object> ucall=(mn,ma)=>{ foreach(var mi in typeof(Ui).GetMethods(BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static)) if(mi.Name==mn&&mi.GetParameters().Length==ma.Length) return mi.Invoke(mi.IsStatic?null:ui,ma); throw new Exception("no "+mn); };
  Is("Kerbin can hold an elevator",Elevators.Problem(K)==null); Is("the Mun cannot: "+Elevators.Problem(Mun),Elevators.Problem(Mun).Contains("too slowly")); Near("Kerbin cable reaches 1.5 times stationary",Elevators.Tail(K)/sync,1.5,1e-6);
  { var Duna=new CelestialBody{bodyName="Duna",Radius=320000,rotationPeriod=65517.859,sphereOfInfluence=47921949,Mu=3.0136321e11,atmosphere=true,atmosphereDepth=50000,pqsController=new PQS(),parent=K.parent}; var Ike=new CelestialBody{bodyName="Ike",Radius=130000,Mu=1.8568369e10,parent=Duna}; Ike.Ob=new Orbit(.2,.03,3200000,0,0,0,0,Duna); FlightGlobals.B.Add(Duna); FlightGlobals.B.Add(Ike);
    Is("Duna cannot: "+Elevators.Problem(Duna),Elevators.Problem(Duna)!=null&&Elevators.Problem(Duna).Contains("Ike")); FlightGlobals.B.Remove(Duna); FlightGlobals.B.Remove(Ike); }
  { desk.BeginBases(K); int g0=0; while(desk.SearchingBases&&g0++<100000) Call(desk,"Work2"); Is("Kerbin unmapped: only the Space Center annex",m.baseCandidates.Count==1&&m.baseCandidates[0].name==Elevators.Annex);
    var km=Mapping.For(K,true); for(double ln=-179;ln<0;ln+=2) km.Mark(0,ln,3); desk.BeginBases(K); g0=0; while(desk.SearchingBases&&g0++<100000) Call(desk,"Work2"); Is("  half the equator mapped: sites only there",m.baseCandidates.Count>1&&m.baseCandidates.TrueForAll(c=>c.lon<0)); for(double ln=-179;ln<180;ln+=2) km.Mark(0,ln,3); }
  { // mountains 80 km west of the Space Center, the sea 240 km west: the annex goes just past the ridge, on the same land
    K.pqsController.F=pv=>{ double plo=pv.y, ph=70+3000*Math.Exp(-Math.Pow((plo+82.2)/.5,2)); return 600000+(plo<-97.5?-200:ph); };
    double[] an=null; foreach(var ao in Elevators.AnnexSearch(K,ar=>an=ar)){} double ad=an==null?0:Phys.GroundDistance(K,an[0],an[1],Elevators.KscLat,Elevators.KscLon);
    Is("annex just past the mountains: "+(ad/1000).ToString("F0")+" km west",an!=null&&ad>85000&&ad<130000&&an[1]>-97.5); K.pqsController.F=null; }
  desk.BeginBases(K); int gb=0; while(desk.SearchingBases&&gb++<100000) Call(desk,"Work2"); var bc=m.baseCandidates.FindAll(c=>c.Body==K);
  foreach(var c in bc) Console.WriteLine("     base site "+c.name+" at "+c.lat.ToString("F2")+", "+c.lon.ToString("F2"));
  Is("three base sites and the western annex",bc.Count==4&&bc[0].name==Elevators.Annex); { double d=Phys.GroundDistance(K,bc[0].lat,bc[0].lon,Elevators.KscLat,Elevators.KscLon); Is("  annex "+(d/1000).ToString("F1")+" km west of the pad",d>=Cfg.BaseFromKsc-100&&bc[0].lon<Elevators.KscLon); }
  Is("  all near the equator and spread out",bc.TrueForAll(c=>Math.Abs(c.lat)<=1)&&bc.FindAll(c=>c.name!=Elevators.Annex).TrueForAll(c=>bc.FindAll(x=>x!=c&&x.name!=Elevators.Annex).TrueForAll(x=>Math.Abs(MegaMath.WrapDegrees(x.lon-c.lon))>=30)));
  var cw=Ship(K,0,-60,30,Phys.CounterPart); cw.Landed=false; cw.O=new Orbit(.5,.001,sync,0,0,0,0,K);
  FlightGlobals.A=cw; Is("counterweight counts as stationary",Phys.IsStationary(cw)); MegaScenario.Count("heavyThrowsAway"); tick(); Is("not done until a base is chosen",done()==3);
  var eb=bc[0]; ucall("ChooseBase",new object[]{eb}); Is("base chosen, other candidates cleared",m.bases.Count==1&&m.bases[0]==eb&&m.baseCandidates.Count==0);
  { var ksc=Ship(K,-.1,-74.6,10,null); FlightGlobals.A=ksc; var cap=new System.IO.StringWriter(); var old=Console.Out; GUILayout.Show=true; Console.SetOut(cap); ucall("BaseSurveyPanel",new object[]{ksc,K}); Console.SetOut(old); GUILayout.Show=false;
    Is("no base on the runway",!cap.ToString().Contains("Put the base where this ship is")&&cap.ToString().Contains("Too close to the Space Center")); int nb=m.bases.Count; ucall("ChooseBase",new object[]{new ElevatorBase{name="Runway",body="Kerbin",lat=-.1,lon=-74.6}}); Is("  and choosing one there is refused",m.bases.Count==nb);
    ksc.longitude=-74.6-8; cap=new System.IO.StringWriter(); GUILayout.Show=true; Console.SetOut(cap); ucall("BaseSurveyPanel",new object[]{ksc,K}); Console.SetOut(old); GUILayout.Show=false; Is("  80 km west is fine",cap.ToString().Contains("Put the base where this ship is")); FlightGlobals.V.Remove(ksc); }
  { var close=new ElevatorBase{name="Near",body="Kerbin",lat=0,lon=eb.lon+2}; ucall("ChooseBase",new object[]{close}); Is("  refuses a second base 2° away",m.bases.Count==1); }
  tick(); Is("feasibility done, counterweight unlocked",done()==4&&ResearchAndDevelopment.Exp.Contains(Phys.CounterPart));
  t+=1; UnityEngine.Time.Now=t; Call(desk,"Update"); Is("base waypoint placed",FinePrint.WaypointManager.On.Exists(x=>x==eb.name+" elevator base"));

  // ---- deliveries ----
  wait(); accept(); Is("base delivery offered",cs.Contracts[4].Title.Contains("Ground floor"));
  var tr=Ship(K,eb.lat,eb.lon+.005,25,Phys.BigCanister); tr.parts[0].Resources.parts=new PartResource{amount=2500,maxAmount=2500}; FlightGlobals.A=tr;
  Is("canister sees the base",MegaCanister.Dock(tr)==(IBuildSite)eb); press("Unload station parts"); Is("all three parts in, 5 t left over",eb.PartsDone&&Math.Abs(tr.parts[0].Resources.parts.amount-500)<1e-6);
  List<Part> casks=null;
  // ---- Munar cable: spun at the Mun station, fired into Kerbin orbit, caught, brought down ----
  { Planetarium.UT=1000; Near("  no cable the moment a store starts",st0.Cable(1000),0,1e-9); Planetarium.UT=1000+21600; Near("  5 t after six hours",st0.Cable(Planetarium.UT),5,1e-6); Planetarium.UT+=1e6; Near("  stops at the limit",st0.Cable(Planetarium.UT),Cfg.CableCap,1e-6);
    var cc=Ship(Mun,st0.lat,st0.lon+.01,8,Phys.CablePart); for(int i=0;i<4;i++){ var cp=new Part{partInfo=new AvailablePart{name=Phys.CablePart}}; cc.parts.Add(cp); } foreach(var cp in cc.parts) cp.Resources.cable=new PartResource{amount=0,maxAmount=200};
    FlightGlobals.A=cc; press("Load cable into the casks"); Near("  five casks filled",Phys.CableAboard(cc),10,1e-6); Near("  store down to",st0.Cable(Planetarium.UT),Cfg.CableCap-10,1e-6);
    Planetarium.UT=0; double cpe=Phys.LowestSafe(K)+25000, csp=Forecast.SpeedForHome(st0,cpe,Cfg.MaxSpeed); var cf=Forecast.Make(st0,csp); Console.WriteLine("     catch-orbit shot: "+csp.ToString("F0")+" m/s gives Kerbin "+Phys.Km(cf.homePe-K.Radius)+" by "+Phys.Km(cf.homeAp-K.Radius));
    Is("  aimed into a Kerbin orbit above the air, to be caught",csp>0&&cf.escapes&&cf.homePe>Phys.LowestSafe(K)&&cf.homePe<cpe+5000&&cf.homeAp<K.sphereOfInfluence);
    { // the station fires its own cask, from anywhere: packed from the store, on its way to the catch orbit
      Planetarium.UT=5e6; st0.readyAt=0; double have0=st0.Cable(Planetarium.UT); var far=Ship(Mun,st0.lat+20,st0.lon,8,null); FlightGlobals.A=far; int sp0=Game.Spawned;
      double csp2=CaskShot.Speed(st0); Is("  a cask speed for the catch orbit",csp2>0&&Math.Abs(csp2-Forecast.SpeedForHome(st0,CaskShot.CatchPe(st0),Cfg.MaxSpeed))<1e-6);
      double f0=Funding.Instance==null?0:Funding.Instance.Funds; bool car=MegaScenario.Career;
      press("Fire Mk2"); Is("  fired from far off: one cask made",Game.Spawned==sp0+1);
      Is("  career pays for the empty cask, not the goods: "+CaskShot.Price(false,1),!car||Funding.Instance==null||Math.Abs(f0-Funding.Instance.Funds-CaskShot.Price(false,1))<1e-6&&CaskShot.Price(false,1)==9800);
      Is("  the cask's low point round Kerbin comes a few days later: "+Phys.Duration(CaskShot.LastArrival-Planetarium.UT),CaskShot.LastArrival-Planetarium.UT>21600&&CaskShot.LastArrival-Planetarium.UT<21600*10);
      var cv=FlightGlobals.V[FlightGlobals.V.Count-1]; Is("  it is a Mk2 cable cask: "+cv.vesselName,cv.parts[0].partInfo.name==Phys.CablePart+"2"&&cv.vesselName.Contains("cable cask"));
      var pn=Game.LastNode.GetNode("PART"); var rn=pn==null?null:pn.GetNode("RESOURCE");
      Is("  holding 8 t of cable",rn!=null&&rn.GetValue("name")==Phys.Cable&&Math.Abs(double.Parse(rn.GetValue("amount"),System.Globalization.CultureInfo.InvariantCulture)-800)<1e-6);
      Near("  taken from the store",st0.Cable(Planetarium.UT),have0-8,1e-6); Is("  around the Mun, on its way out",cv.O.referenceBody==Mun&&cv.O.eccentricity>1);
      Is("  the rail recharges",st0.readyAt>Planetarium.UT&&CaskShot.Problem(st0,Planetarium.UT).Contains("recharging"));
      FlightGlobals.V.RemoveAll(x=>ReferenceEquals(x,cv)||ReferenceEquals(x,far)); st0.readyAt=0; FlightGlobals.A=cc; Planetarium.UT=0; }
    casks=new List<Part>(cc.parts); Is("  the base does not want cable: it goes on the counterweight",MegaCanister.Dock(cc)==null); FlightGlobals.V.Remove(cc); Planetarium.UT=0; FlightGlobals.A=tr; }
  // ---- Minmus magnets: any station on Minmus grows magnets instead of cable, into magnet casks ----
  { var Minmus=new CelestialBody{bodyName="Minmus",Radius=60000,rotationPeriod=40400,sphereOfInfluence=2247428,GeeASL=.05,Mu=1.7658e9,pqsController=new PQS(),parent=K}; Minmus.Ob=new Orbit(.1,0,47000000,0,0,0,0,K); FlightGlobals.B.Add(Minmus);
    Is("Minmus grows magnets",Survey.MagnetWorld(Minmus)); Is("the Mun does not",!Survey.MagnetWorld(Mun)); Is("Kerbin does not",!Survey.MagnetWorld(K)); Is("Minmus is the magnet target",Survey.MagnetTarget==Minmus);
    var mws=new RailSite{name="Great Flats",body="Minmus",lat=1,lon=20,core=100,power=100,track=100,crewed=true,rail=st0.rail,step=st0.step,heading=90}; m.sites.Add(mws);
    Planetarium.UT=1000; Near("  no magnets the moment a store starts",mws.Magnets(1000),0,1e-9); Planetarium.UT=1000+21600; Near("  5 t after six hours",mws.Magnets(Planetarium.UT),Cfg.MagnetRate,1e-6); Near("  and no cable there",mws.Cable(Planetarium.UT),0,1e-9);
    Near("  a Mun station grows no magnets",st0.Magnets(Planetarium.UT),0,1e-9);
    double ml0=m.Stat("magnetMagnetsLoaded"), ms0=m.Stat("magnetSitesChosen"), ls0=m.Stat("sitesChosen");
    MegaScenario.CountAt(Minmus,"sitesChosen"); Is("  counting on Minmus counts for the Minmus contracts too",m.Stat("magnetSitesChosen")==ms0+1&&m.Stat("sitesChosen")==ls0+1);
    MegaScenario.CountAt(Mun,"sitesChosen"); Is("  counting on the Mun does not",m.Stat("magnetSitesChosen")==ms0+1);
    var mc=Ship(Minmus,mws.lat,mws.lon+.01,8,Phys.CablePart); mc.parts[0].Resources.cable=new PartResource{amount=0,maxAmount=200}; FlightGlobals.A=mc;
    Func<string> screen=()=>{ var msw=new System.IO.StringWriter(); var mow=Console.Out; GUILayout.Show=true; Console.SetOut(msw); Call(ui,"DrawTest"); Console.SetOut(mow); GUILayout.Show=false; return msw.ToString(); };
    string scr=screen(); Is("  the works shows magnets in store",scr.Contains("Magnets in store"));
    Is("  cable casks get no magnets",!scr.Contains("[Load magnets into the casks")&&scr.Contains("Magnets go in magnet casks"));
    var mp=new Part{partInfo=new AvailablePart{name=Phys.MagnetPart}}; mp.Resources.magnets=new PartResource{amount=0,maxAmount=200}; mc.parts.Add(mp);
    press("Load magnets into the casks"); Near("  the magnet cask is filled",Phys.MagnetsAboard(mc),2,1e-6); Near("  store down by 2 t",mws.Magnets(Planetarium.UT),Cfg.MagnetRate-2,1e-6); Near("  none went in the cable cask",Phys.CableAboard(mc),0,1e-9);
    Is("  loading counts for the crew contract",m.Stat("magnetMagnetsLoaded")==ml0+1);
    { mws.readyAt=0; Planetarium.UT=1000+4*21600; double mh=mws.Magnets(Planetarium.UT); string mcn=CaskShot.Fire(mws,0,CaskShot.Speed(mws)>0?CaskShot.Speed(mws):300);
      Is("  the works fires a magnet cask: "+mcn,mcn!=null&&mcn.Contains("magnet cask")&&Game.LastNode.GetValue("part")==Phys.MagnetPart); Near("  2 t from the store",mws.Magnets(Planetarium.UT),mh-2,1e-6);
      FlightGlobals.V.RemoveAt(FlightGlobals.V.Count-1); mws.readyAt=0; }
    { double[] pp={700000,0,0}, vv={0,2246.1*1.2,0}; double tpe=CaskShot.TimeToPe(K.Mu,pp,vv); Near("  at periapsis, the next one is a whole orbit away",tpe,2*Math.PI*Math.Sqrt(Math.Pow(1/(2/700000.0-Math.Pow(2246.1*1.2,2)/K.Mu),3)/K.Mu),1);
      double[] vo={0,2246.1*2,0}; Is("  no periapsis time on an escape",double.IsNaN(CaskShot.TimeToPe(K.Mu,pp,vo)));
      Is("  sandbox fires for free",(MegaScenario.Career||CaskShot.Price(true,2)==0)); Is("  Minmus: 2 d 3 h reads right",Phys.Duration(2*21600+3*3600)=="2 d 3 h"); }
    string mgk; double mgn; Is("  the Minmus goals count Minmus",Goals.Counts("minmussite",out mgk,out mgn)&&mgk=="magnetSitesChosen"&&Goals.Counts("magnetsloaded",out mgk,out mgn)&&mgk=="magnetMagnetsLoaded");
    Is("  three contracts in the Minmus line",Stage.Lines[Stage.MinmusLine].Length==3&&Stage.All[Stage.MagnetWorks].unlocks[0]==Phys.MagnetPart);
    Is("  Minmus has its own survey step",MegaScenario.SurveyStage(Minmus)==Stage.MagnetSurvey&&MegaScenario.SurveyStage(Mun)==Stage.Survey);
    m.sites.RemoveAll(x=>ReferenceEquals(x,mws)); FlightGlobals.V.RemoveAll(x=>ReferenceEquals(x,mc)); FlightGlobals.B.RemoveAll(x=>ReferenceEquals(x,Minmus)); Planetarium.UT=0; FlightGlobals.A=tr; }
  // ---- launch loop: a line east along the equator, two stations, a rotor of magnets, spun up until the track stands above the air ----
  { var ll=Loops.FindLines(K); Is("loop lines found near the Space Center: "+ll.Count,ll.Count==3&&ll.TrueForAll(x=>Phys.GroundDistance(K,x.lat,x.lon,Elevators.KscLat,Elevators.KscLon)<=Loops.FromKsc+1000&&x.lat==0));
    var lp=new LaunchLoop{name="Test loop",body="Kerbin",lat=0,lon=ll[0].lon}; m.loops.Add(lp);
    Near("  the track stands 5 km above the air",lp.Height,75000,1e-6); Near("  the whole line is two ramps and the track",lp.Span,(2*LaunchLoop.RampKm+Cfg.LoopTrackKm)*1000,1e-6);
    Near("  profile: on the ground at the west station",lp.Profile(0,70,0),70,1e-6); Near("  up at the top in the middle",lp.Profile(lp.Span/2,70,0),75000,1e-6); Near("  halfway up the west ramp",lp.Profile(lp.TrackStart/2,0,0),37500,1e-6); Near("  down at the east station",lp.Profile(lp.Span,70,12),12,1e-6);
    Is("  the east station is east along the equator",Math.Abs(lp.East.Lat)<1e-6&&lp.East.Lon>lp.West.Lon);
    double lz_w0=m.Stat("loopWestsBuilt"), lz_p0=m.Stat("loopPowersBuilt"), lz_e0=m.Stat("loopEastsBuilt");
    Near("  the west station takes its parts and its power plant's",lp.West.Deliver(100),Cfg.LoopWestTonnes+Cfg.LoopPowerTonnes,1e-6); Is("  but not the east's",!lp.EastDone&&lp.West.PartsDone);
    Near("  the east station takes its own",lp.East.Deliver(100),Cfg.LoopEastTonnes,1e-6); Is("  all counted",m.Stat("loopWestsBuilt")==lz_w0+1&&m.Stat("loopPowersBuilt")==lz_p0+1&&m.Stat("loopEastsBuilt")==lz_e0+1&&lp.PartsDone);
    var lc=Ship(K,lp.West.Lat,lp.West.Lon+.002,8,Phys.MagnetPart); var lmp=lc.parts[0]; lmp.Resources.magnets=new PartResource{amount=2000,maxAmount=2000}; lc.Landed=true;
    Is("  a ship with magnets at the west station finds it",MegaCanister.Dock(lc)==(IBuildSite)lp.West);
    double lz_rf0=m.Stat("loopRotorsFull"); MegaCanister.Unload(lc.parts,lp.West); Near("  20 t of magnets go into the rotor",lp.magnets,20,1e-6);
    lp.East.DeliverMagnets(1000); Is("  filled at the other end too, and counted full once",lp.RotorFull&&m.Stat("loopRotorsFull")==lz_rf0+1&&lp.magnets==Cfg.LoopMagnets);
    Is("  full rotor: nowhere wants magnets",MegaCanister.Dock(lc)==null);
    Planetarium.UT=1000; lp.spinStart=1000; Planetarium.UT=1000+Cfg.LoopSpinSeconds/2; Near("  halfway through spinning up, the track is half risen",lp.Risen(Planetarium.UT),.5,1e-6); Is("  not open yet",!lp.Open&&!Goals.Met("loopup",0));
    Planetarium.UT=1000+Cfg.LoopSpinSeconds+1; Is("  risen: open, and the contract's goal met",lp.Open&&Goals.Met("loopup",0));
    var ln2=new ConfigNode(); lp.Save(ln2); var lq=LaunchLoop.Load(ln2); Is("  saved and loaded",lq.name=="Test loop"&&lq.magnets==lp.magnets&&lq.spinStart==1000&&lq.PartsDone&&Math.Abs(lq.lon-lp.lon)<1e-12);
    { FlightGlobals.A=lc; var lsw=new System.IO.StringWriter(); var low=Console.Out; GUILayout.Show=true; Console.SetOut(lsw); GUILayout.Press="head:Test loop"; Call(ui,"DrawTest"); GUILayout.Press=null; Call(ui,"DrawTest"); Console.SetOut(low); GUILayout.Show=false;
      Is("  the window shows the open loop",lsw.ToString().Contains("Test loop")&&lsw.ToString().Contains("75 km up")); }
    { var ld=m.gameObject.AddComponent<LoopDrawer>(); ld.Site=lp; bool fl=HighLogic.LoadedSceneIsFlight; HighLogic.LoadedSceneIsFlight=true; FlightGlobals.A=lc;
      Call(ld,"LateUpdate"); var ch=(System.Collections.IList)typeof(LoopDrawer).GetField("chunks",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(ld);
      Is("  drawn in "+ch.Count+" pieces of track",ch.Count==(int)Math.Ceiling(lp.Span/(LoopDrawer.ChunkKm*1000)));
      UnityEngine.Object.Destroy(ld); HighLogic.LoadedSceneIsFlight=fl; }
    { // the ride: board at the west station, climb, the handover, the run, let go
      Near("  circular orbit at the track wants about 2,090 m/s over the ground",LoopRide.SpeedFor(lp,K.Radius+lp.Height+6),2090,25);
      Is("  the track throws fast enough for the Mun: "+LoopRide.MaxSpeed(lp).ToString("F0")+" against "+LoopRide.SpeedFor(lp,12000000).ToString("F0"),LoopRide.MaxSpeed(lp)>LoopRide.SpeedFor(lp,12000000));
      var q_rs=Ship(K,lp.West.Lat,lp.West.Lon+.002,20,null); q_rs.Landed=true; FlightGlobals.A=q_rs; Planetarium.UT=50000; double q_br0=m.Stat("loopRides"), q_bo0=m.Stat("loopOrbits");
      GUILayout.Press="head:Test loop"; Call(ui,"DrawTest"); GUILayout.Press=null; press("Board the sled");
      var q_lr=q_rs.GetComponent<LoopRide>(); Is("  boarded: on the sled at the foot of the ramp",q_lr!=null&&q_lr.phase==LoopRide.Phase.Climb&&LoopRide.Current==q_lr);
      Planetarium.UT+=60; Call(q_lr,"FixedUpdate"); Is("  a minute in, climbing at speed: "+q_lr.speed.ToString("F0")+" m/s",q_lr.phase==LoopRide.Phase.Climb&&q_lr.speed>200&&q_lr.s>0);
      Planetarium.UT+=3000; Call(q_lr,"FixedUpdate"); Is("  at the crest: the handover",q_lr.phase==LoopRide.Phase.Hitch&&Math.Abs(q_lr.s-q_lr.crestArc)<1);
      Vector3d q_ca,q_cd,q_cu; q_lr.Place(q_lr.s,out q_ca,out q_cd,out q_cu); Near("  up at the track's height",Phys.Sub(q_ca,Phys.Centre(K)).magnitude-K.Radius,lp.Height+40,40);
      Planetarium.UT+=LoopRide.HitchSeconds+.1; Call(q_lr,"FixedUpdate"); Is("  the rotor takes it",q_lr.phase==LoopRide.Phase.Run);
      q_lr.mode=LoopRide.Mode.Speed; q_lr.setSpeed=2200; double q_t0=Planetarium.UT;
      for(int i=0;i<200&&LoopRide.Current==q_lr;i++){ Planetarium.UT+=0.5; Call(q_lr,"FixedUpdate"); }
      Is("  let go at the set speed, in orbit, after about "+(Planetarium.UT-q_t0).ToString("F0")+" s at 3 g",LoopRide.Current==null&&m.Stat("loopRides")==q_br0+1&&m.Stat("loopOrbits")==q_bo0+1&&Math.Abs(Planetarium.UT-q_t0-2200/LoopRide.Accel)<1);
      Is("  the ship is settled off the loop",q_rs.GetComponent<ReleaseSettle>()!=null);
      // never let go: it brakes, and is set down at the east station
      var q_rb=Ship(K,lp.West.Lat,lp.West.Lon+.002,20,null); q_rb.Landed=true; var q_lb=LoopRide.Board(q_rb,lp); q_lb.phase=LoopRide.Phase.Run; q_lb.phaseStart=Planetarium.UT; q_lb.runFrom=q_lb.crestArc;
      for(int i=0;i<600&&LoopRide.Current==q_lb;i++){ Planetarium.UT+=0.5; Call(q_lb,"FixedUpdate"); }
      Is("  not let go: braked before the end of the track and set down",LoopRide.Current==null&&m.Stat("loopRides")==q_br0+1);
      FlightGlobals.V.RemoveAll(x=>ReferenceEquals(x,q_rs)||ReferenceEquals(x,q_rb)); }
    Is("  four contracts in the loop line, opened by the magnet works",Stage.Lines[Stage.LoopLine].Length==4&&Stage.All[Stage.LoopSpin].goals[1]=="loopup");
    m.loops.RemoveAll(x=>ReferenceEquals(x,lp)); FlightGlobals.V.RemoveAll(x=>ReferenceEquals(x,lc)); Planetarium.UT=0; FlightGlobals.A=tr; }
  { var sb=new ElevatorBase{name="Shortcut test",body="Kerbin",lat=0,lon=60}; m.bases.Add(sb); var sv2=Ship(K,0,60.003,5,null); FlightGlobals.A=sv2; bool was=Cfg.Test; Cfg.Test=true; press("Shortcut: deliver all the base parts now"); Cfg.Test=was;
    Is("the build shortcut builds the base and nothing else",sb.PartsDone&&!sb.deployed&&!sb.Deploying&&!sb.crewed&&!sb.Open); m.bases.Remove(sb); FlightGlobals.V.Remove(sv2); FlightGlobals.A=tr; }
  tick(); Is("deliveries done",done()==5); wait(); var es=m.gameObject.GetComponents().Find(x=>x is ElevatorStation) as ElevatorStation; Is("base drawer made",es!=null&&es.Site==eb);
  GameDatabase.Count.Clear(); Call(es,"LateUpdate"); Func<string,int> ec=q=>{int z;return GameDatabase.Count.TryGetValue("Megastructures/Station/"+q,out z)?z:0;};
  Is("anchor, garage, two roof leaves, power, climber drawn",ec("elev_anchor")==1&&ec("elev_garage")==1&&ec("elev_roof")==2&&ec("station_power")==1&&ec("climber")==1&&ec("station_crew")==0);

  { var orb=Ship(K,0,eb.lon+30,5,null); orb.Landed=false; orb.altitude=200000; FlightGlobals.A=orb; var cap=new System.IO.StringWriter(); var old=Console.Out; GUILayout.Show=true; Console.SetOut(cap); Call(ui,"DrawTest"); Console.SetOut(old); GUILayout.Show=false;
    Is("from orbit, the base panel shows the steps and what to do next",cap.ToString().Contains("Counterweight in the slot")&&cap.ToString().Contains("Next: fill cable casks"));
    var sb=new ElevatorBase{name="Shortcut base",body="Kerbin",lat=0,lon=eb.lon+60}; sb.Deliver(1000); m.bases.Add(sb); orb.longitude=sb.lon+1; bool was=Cfg.Test; Cfg.Test=true;
    press("Shortcut: lower the cable now"); Is("  sandbox shortcut lowers the cable",sb.Deploying); press("Shortcut: finish lowering"); Is("  and finishes it",sb.deployed); press("Shortcut: move the operators in"); Is("  and moves the crew in",sb.Open); Cfg.Test=was; m.bases.Remove(sb); m.AddStat("elevatorsBuilt",-1); m.AddStat("elevatorsOpened",-1);
    var stray=new FinePrint.Waypoint{name="Somewhere old elevator base"}; FinePrint.WaypointManager.AddWaypoint(stray); typeof(SurveyDesk).GetField("shown",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(desk,"x"); t+=1; UnityEngine.Time.Now=t; Call(desk,"Update");
    Is("an old marker KSP brought back from the save is taken down",!FinePrint.WaypointManager.On.Contains("Somewhere old elevator base")&&FinePrint.WaypointManager.On.Contains(eb.name+" elevator base")); FlightGlobals.V.Remove(orb); FlightGlobals.A=tr; }
  { var hi=Ship(K,eb.lat,eb.lon,5,null); hi.Landed=false; hi.altitude=2800000; hi.transform.position=K.GetWorldSurfacePosition(eb.lat,eb.lon,2800000); Is("high overhead: in range, without land here, and the real distance",Beacons.InRange(hi)=="In range"&&Beacons.Far(hi,K.GetWorldSurfacePosition(eb.lat,eb.lon,eb.Floor)).StartsWith("2,")); hi.altitude=5000; Is("  low: land here",Beacons.InRange(hi)=="In range: land here"); FlightGlobals.V.RemoveAll(x=>ReferenceEquals(x,hi)); }
  { var kv=Ship(K,0,-100,5,Phys.ScannerPart,1e9); kv.Landed=false; kv.altitude=150000; var ksc2=kv.parts[0].gameObject.AddComponent<MegaSurveyScanner>(); ksc2.part=kv.parts[0]; ksc2.on=true; ksc2.status="Mapping from orbit: 5% of the equator"; FlightGlobals.A=kv; var keepSites=new List<RailSite>(m.sites); m.sites.Clear(); typeof(Ui).GetField("drewMap",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(ui,false);
    var cap=new System.IO.StringWriter(); var old=Console.Out; GUILayout.Show=true; Console.SetOut(cap); Call(ui,"DrawTest"); Console.SetOut(old); GUILayout.Show=false; m.sites.AddRange(keepSites);
    Is("mapping Kerbin with no station anywhere: Kerbin's map shows, and no Mun survey comes back by itself",cap.ToString().Contains("Mapping Kerbin from orbit")&&System.Text.RegularExpressions.Regex.Matches(cap.ToString(),"Mapped from orbit").Count==1&&!cap.ToString().Contains("Launch site survey")); FlightGlobals.V.RemoveAll(x=>ReferenceEquals(x,kv)); FlightGlobals.A=tr; }
  { var mkr=m.gameObject.GetComponent<ElevatorMarkers>(); FlightGlobals.A=tr; MapView.MapIsEnabled=true; bool wf=HighLogic.LoadedSceneIsFlight; HighLogic.LoadedSceneIsFlight=true;
    for(int i=0;i<5;i++) Call(mkr,"LateUpdate"); var ef=typeof(ElevatorMarkers).GetField("errors",BindingFlags.NonPublic|BindingFlags.Instance); var bx=(LineRenderer)typeof(ElevatorMarkers).GetField("box",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(mkr);
    Is("map view in an ordinary ship: the slot box draws without errors",(int)ef.GetValue(mkr)==0&&bx!=null); MapView.MapIsEnabled=false; HighLogic.LoadedSceneIsFlight=wf; }
  // ---- the counterweight ----
  wait(); accept(); Is("cable contract offered",cs.Contracts[5].Title.Contains("Hang the cable"));
  { bool wf=HighLogic.LoadedSceneIsFlight; HighLogic.LoadedSceneIsFlight=true; Action beat2=()=>{ t+=3; UnityEngine.Time.Now=t; Call(m,"Update"); };
    Vector3d slotP=K.GetWorldSurfacePosition(eb.lat,eb.lon,sync-K.Radius); cw.O=new Orbit(.3,.002,sync*1.2,0,0,0,0,K); Phys.Teleport(cw,slotP+new Vector3d(0,0,300000),K.getRFrmVel(slotP)); beat2(); var slotMk=SlotMarker.Find(eb);
    Is("a beacon is placed in the slot, to target",slotMk!=null&&Math.Abs(slotMk.O.semiMajorAxis/sync-1)<1e-4&&slotMk.O.eccentricity<1e-4&&slotMk.vesselName=="Counterweight slot: "+eb.name); int sp=Game.Spawned; beat2(); Is("  just one",Game.Spawned==sp);
    Phys.Teleport(cw,slotP+new Vector3d(0,800,0),K.getRFrmVel(slotP)+new Vector3d(0,3,0)); beat2(); Is("  a counterweight arrives close and slow: it packs itself away",slotMk.Dead&&SlotMarker.Find(eb)==null&&eb.markerAway);
    beat2(); Is("  and stays away while it is there",SlotMarker.Find(eb)==null); Phys.Teleport(cw,slotP+new Vector3d(0,0,90000),K.getRFrmVel(slotP)); beat2(); Is("  it wanders off: the beacon comes back",SlotMarker.Find(eb)!=null&&!eb.markerAway);
    HighLogic.LoadedSceneIsFlight=wf; }
  FlightGlobals.A=cw; cw.O=new Orbit(.3,.002,sync*1.03,0,0,0,0,K); cw.longitude=eb.lon+10;
  var sl=Elevators.Slot(cw,eb); Is("too high: drifting west, ten degrees east, not in the slot",!sl.altOk&&sl.drift<0&&!sl.lonOk&&sl.eta>0&&!sl.Ok); Console.WriteLine("     drift "+sl.drift.ToString("F2")+" deg/h, there in "+sl.eta.ToString("F1")+" h");
  { var cap=new System.IO.StringWriter(); var old=Console.Out; GUILayout.Show=true; Console.SetOut(cap); Call(ui,"DrawTest"); Console.SetOut(old); GUILayout.Show=false; Is("no lower button out of the slot",!cap.ToString().Contains("LOWER THE CABLE")&&cap.ToString().Contains("Lower the orbit")); }
  cw.O=new Orbit(.3,.002,sync*1.004,0,0,0,0,K); cw.longitude=eb.lon+.6; sl=Elevators.Slot(cw,eb); Is("in the slot",sl.Ok);
  var mk=m.gameObject.GetComponent<ElevatorMarkers>(); cw.transform.position=K.GetWorldSurfacePosition(0,eb.lon+3,sync-K.Radius); Call(mk,"LateUpdate"); Event.Now=EventType.Repaint; int gl0=GUI.Labels.Count; Call(mk,"OnGUI"); Event.Now=EventType.Layout;
  Is("slot ring and label in flight: "+(GUI.Labels.Count>gl0?GUI.Labels[GUI.Labels.Count-1].Replace("\n"," / "):""),GUI.Labels.Count>gl0&&GUI.Labels[GUI.Labels.Count-1].Contains("Counterweight slot")&&GUI.Labels[GUI.Labels.Count-1].Contains("Lower the cable"));
  { var cap=new System.IO.StringWriter(); var old=Console.Out; GUILayout.Show=true; Console.SetOut(cap); Call(ui,"DrawTest"); Console.SetOut(old); GUILayout.Show=false; Is("in the slot but no cable wound: cannot lower",!cap.ToString().Contains("LOWER THE CABLE")&&cap.ToString().Contains("Wind 10 t")); }
  cw.parts.AddRange(casks); press("Wind cable onto the counterweight"); Is("casks docked and wound on: 10 t, casks empty",Math.Abs(ElevatorBase.Wound(cw)-10)<1e-6&&Phys.CableAboard(cw)<1e-6); tick(); Is("  cable goal met, contract waits for the lowering",done()==5);
  press("LOWER THE CABLE"); Is("cable on its way, counterweight pulled overhead",eb.Deploying&&Math.Abs(cw.O.semiMajorAxis/sync-1)<1e-5&&Math.Abs(eb.radius-sync)<1);
  Planetarium.UT+=Cfg.DeploySeconds/2; Near("  half way down",eb.Lowered(Planetarium.UT),.5,1e-9); wait(); Is("  still lowering",!eb.deployed);
  Planetarium.UT+=Cfg.DeploySeconds/2+1; wait(); Is("  anchored, the cable has left the drum",eb.deployed&&ElevatorBase.Wound(cw)==0); { bool wf=HighLogic.LoadedSceneIsFlight; HighLogic.LoadedSceneIsFlight=true; t+=3; UnityEngine.Time.Now=t; Call(m,"Update"); HighLogic.LoadedSceneIsFlight=wf; Is("  slot beacon gone for good",SlotMarker.Find(eb)==null); } tick(); Is("cable contract done",done()==6);

  // ---- crew and eride ----
  wait(); accept(); wait(); Is("eride contract offered, two operators hired",cs.Contracts[6].Title.Contains("penthouse")&&m.workers.Count>=2);
  var r=Ship(K,eb.lat,eb.lon+.004,20,null); foreach(var w in m.workers.ToArray()) r.parts[0].protoModuleCrew.Add(new ProtoCrewMember{name=w,type=ProtoCrewMember.KerbalType.Tourist}); FlightGlobals.A=r;
  press("Commission: 2 operators"); Is("operators moved in",eb.crewed&&eb.Open&&r.parts[0].protoModuleCrew.Count==0);
  press("Load into the climber"); var eride=r.GetComponent<ElevatorRide>(); Is("on the climber, on rails",eride!=null&&ElevatorRide.Current==eride&&r.rails==1&&!r.Landed);
  Near("  deck height above the floor",eride.r-K.Radius-eb.Floor,ElevatorStation.DeckHeight,1e-6);
  Call(eride,"FixedUpdate"); Is("  held still: turning with the ground",Phys.Sub(r.O.vel,new Vector3d(0,0,0)).magnitude>0&&OrbitPhysicsManager.held>0);
  { var bo=K.GetWorldSurfacePosition(eb.lat,eb.lon,eb.Floor); var bu=Phys.Norm(Phys.Sub(bo,K.C)); var keep=r.transform.position; r.transform.position=bo+bu*40; Call(es,"LateUpdate");
    var cl=(GameObject)typeof(ElevatorStation).GetField("climber",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(es); Near("  climber drawn under the ship where KSP draws it",Vector3d.Dot(Phys.Sub(cl.transform.position,bo),bu),40+eride.Bottom+.15,.05); r.transform.position=keep; }
  press("GO UP"); Is("roof opens first",eride.phase==ElevatorRide.Phase.Doors);
  double maxV=0,stepT=0,airUp=0; bool eased=false; TimeWarp.CurrentRate=1; AudioSource.Log.Clear(); bool warned=false; int guard=0;
  while(r.GetComponent<ElevatorRide>()!=null&&guard++<100000){ double sdt=eride.phase==ElevatorRide.Phase.Doors?.25:7; Planetarium.UT+=sdt; stepT+=sdt; Call(eride,"FixedUpdate"); if(r.GetComponent<ElevatorRide>()==null) break; maxV=Math.Max(maxV,eride.speed); if(eride.r<K.Radius+K.atmosphereDepth) airUp=Math.Max(airUp,eride.speed); Call(es,"LateUpdate");
    if(!warned&&eride.r-K.Radius>500000){ warned=true; TimeWarp.CurrentRate=1000; TimeWarp.CurrentRateIndex=5; Call(eride,"FixedUpdate"); Is("  time warp held to 100x",TimeWarp.Asked==4); TimeWarp.Asked=-1; }
    if(warned&&eride.speed>0){ double slft=eride.stop-eride.r; if(slft<80000&&slft>60000&&!eased){ eased=true; int ix=TimeWarp.CurrentRateIndex; Is("  eases down near the stop, not straight to normal: "+TimeWarp.CurrentRate+"x with "+(slft/1000).ToString("F0")+" km to go",TimeWarp.CurrentRate>1&&TimeWarp.CurrentRate<100); } } }
  Call(es,"LateUpdate");
  Console.WriteLine("     climb took "+(stepT/60).ToString("F0")+" min of game time, top speed "+maxV.ToString("F0")+" m/s; sounds: "+string.Join(", ",AudioSource.Log.ToArray()));
  Is("  warp dropped before arriving",TimeWarp.Asked==0);
 TimeWarp.CurrentRate=1; TimeWarp.CurrentRateIndex=0;
  Is("  about 55 minutes, slower through the air: "+(stepT/60).ToString("F0"),stepT/60>MegaMath.ClimbTime(sync-eb.DeckRadius,Cfg.ClimbSpeed,Cfg.ClimbAccel)/60&&stepT/60<62); Is("  below the speed of sound in the air going up: "+airUp.ToString("F0")+" m/s",airUp<=Cfg.AirSpeed+1); Near("  never faster than the top speed",maxV,Cfg.ClimbSpeed,1e-6);
  Near("  arrives 300 m from the counterweight",Phys.Sub(r.O.getPositionAtUT(0),cw.O.getPositionAtUT(0)).magnitude,300,1); Is("  counted",m.Stat("elevatorRidesUp")>=1&&m.Stat("elevatorUp")>=20);
  Is("  klaxon, roof, hum, clank",string.Join(",",AudioSource.Log.ToArray()).StartsWith("play klaxon,play doors,play climber")&&AudioSource.Log.Contains("stop klaxon")&&AudioSource.Log[AudioSource.Log.Count-1]=="play release");
  r.transform.position=K.GetWorldSurfacePosition(eb.lat,eb.lon,sync-K.Radius-300); r.O=new Orbit(.1,0,sync,0,0,0,0,K); Is("at the top",Phys.AtElevatorTop(r,eb)); r.transform.position=K.GetWorldSurfacePosition(eb.lat,eb.lon,sync-K.Radius-2000); Is("2 km off the dock is not at the top",!Phys.AtElevatorTop(r,eb)); r.transform.position=K.GetWorldSurfacePosition(eb.lat,eb.lon,sync-K.Radius-300);
  { Call(es,"LateUpdate"); var fl=BindingFlags.NonPublic|BindingFlags.Instance; var tp=(GameObject)typeof(ElevatorStation).GetField("top",fl).GetValue(es); var rbn=(GameObject[])typeof(ElevatorStation).GetField("ribbons",fl).GetValue(es); var rm=(Mesh[])typeof(ElevatorStation).GetField("ribbonMesh",fl).GetValue(es);
    Is("  the top terminal is drawn at the top, just above the climber's stop",tp!=null&&tp.activeSelf&&Math.Abs(Phys.Sub(tp.transform.position,K.C).magnitude-(eb.radius+ElevatorStation.TopGap))<1);
    Is("  and so are the ribbons, 36,000 km from the base",rbn[0]!=null&&rbn[0].activeSelf&&rm[0].vertices.Length>8);
    var cc=rm[0].colors; float alo=1,ahi=0; foreach(var q in cc){ alo=Math.Min(alo,q.a); ahi=Math.Max(ahi,q.a); } Is("  fading to nothing where they are cut off, not ending in a hard edge: "+alo+" to "+ahi,alo<0.01&&ahi>0.3);
    int bad=0; var vs=rm[0].vertices; foreach(var q in vs) if(float.IsNaN(q.x)||Math.Sqrt(q.x*q.x+q.y*q.y+q.z*q.z)>80000) bad++; Is("  built around the camera, small numbers",bad==0); }
  press("Board the climber"); eride=r.GetComponent<ElevatorRide>(); Is("boarded for the eride down",eride!=null&&eride.down&&eride.phase==ElevatorRide.Phase.Parked); press("GO DOWN");
  guard=0; double airDown=0,edge=0; while(eride.phase!=ElevatorRide.Phase.Arrived&&guard++<100000){ Planetarium.UT+=7; Call(eride,"FixedUpdate"); if(eride.r<K.Radius+K.atmosphereDepth){ airDown=Math.Max(airDown,-eride.speed); if(edge==0) edge=-eride.speed; } }
  Is("  coming down, it reaches the air at "+edge.ToString("F0")+" m/s and stays below "+Cfg.AirSpeed+" m/s in it",airDown<=Cfg.AirSpeed+6);
  Is("ground floor reached, gently",eride.phase==ElevatorRide.Phase.Arrived&&Math.Abs(eride.r-eb.DeckRadius)<1e-3&&eride.speed==0&&m.Stat("elevatorRidesDown")>=1);
  press("Unload"); Is("set down beside the garage",r.GetComponent<ElevatorRide>()==null&&r.GetComponent<TetherBrake>()!=null);
  tick(); Is("elevator contract done",done()==7);
  // let go part way up, and the orbit matches what the window promised
  UnityEngine.Object.Destroy(r.GetComponent<TetherBrake>()); r.Landed=true; press("Load into the climber"); eride=r.GetComponent<ElevatorRide>(); press("GO UP"); guard=0; double lo2=MegaMath.MinReleaseRadius(K.Mu,Phys.Omega(K),Phys.LowestSafe(K),sync);
  while(eride.r<lo2+300000&&guard++<100000){ Planetarium.UT+=3; Call(eride,"FixedUpdate"); }
  { var svr=new ConfigNode(); m.OnSave(svr); double hr=eride.r, hs=eride.speed, hstop=eride.stop; GameEvents.onGameSceneLoadRequested.Fire(GameScenes.SPACECENTER); Is("leaving mid-climb parks the ship",r.Landed);
    UnityEngine.Object.Destroy(eride); Is("  ride gone with the scene",ElevatorRide.Current==null); Planetarium.UT+=600;
    typeof(MegaScenario).GetField("savedRide",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(m,svr.GetNode("RIDE")); Call(m,"ResumeRide"); eride=r.GetComponent<ElevatorRide>();
    double hh=hr,ss=hs; MegaMath.Climb(ref hh,ref ss,hstop,Cfg.ClimbSpeed,Cfg.ClimbAccel,600);
    Is("  back on the climber ten minutes further up",eride!=null&&!r.Landed&&Math.Abs(eride.r-hh)<1&&eride.r>hr+400000); }
  double fpe,fap; eride.IfLetGo(out fpe,out fap); double spd=eride.speed; press("LET GO NOW"); Is("let go mid-climb",r.GetComponent<ElevatorRide>()==null);
  Near("  periapsis as forecast (km)",r.O.semiMajorAxis*(1-r.O.eccentricity)/1000,fpe/1000,5); Console.WriteLine("     let go at "+spd.ToString("F0")+" m/s: "+Phys.Km(fpe-K.Radius)+" by "+Phys.Km(fap-K.Radius));
  { var o4=new ConfigNode(); m.OnSave(o4); var m4=new MegaScenario(); m4.OnLoad(o4); Is("base save round trip",m4.bases.Count==1&&m4.bases[0].deployed&&m4.bases[0].crewed&&m4.bases[0].PartsDone&&Math.Abs(m4.bases[0].radius-sync)<1&&m4.bases[0].name==eb.name); }
  { var o5=new ConfigNode(); o5.AddValue("version",3); o5.AddValue("stage",4); var on=o5.AddNode("ELEVATOR"); on.AddValue("body","Kerbin"); on.AddValue("lat","-0.1"); on.AddValue("lon","-74.5"); on.AddValue("radius",sync.ToString("R",System.Globalization.CultureInfo.InvariantCulture)); var m5=new MegaScenario(); m5.OnLoad(o5);
    Is("an elevator from 0.2 is not carried over: saves are not kept during the alpha",m5.bases.Count==0);
    typeof(MegaScenario).GetProperty("Instance").GetSetMethod(true).Invoke(null,new object[]{m}); }

  { var mun=Ship(Mun,0,0,5,null); mun.Landed=true; var wasA=FlightGlobals.A; FlightGlobals.A=mun; HighLogic.LoadedSceneIsFlight=true; HighLogic.LoadedScene=GameScenes.FLIGHT;
    typeof(Ui).GetField("drewMap",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(ui,false);
    var cap=new System.IO.StringWriter(); var old=Console.Out; GUILayout.Show=true; Console.SetOut(cap); typeof(Ui).GetMethod("MapPanel",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(ui,new object[]{K,-Phys.ElevatorMaxLat,Phys.ElevatorMaxLat,null}); Console.SetOut(old); GUILayout.Show=false;
    Is("on the Mun, a Kerbin map is not drawn, just where it will show",cap.ToString().Contains("The map of Kerbin shows when you are there")&&!(bool)typeof(Ui).GetField("drewMap",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(ui));
    FlightGlobals.V.Remove(mun); FlightGlobals.A=wasA; }
  { var tv=Ship(K,0,-80,5,null); tv.Landed=false; tv.altitude=Phys.Terrain(K,0,-80)+300; tv.srf_velocity=new Vector3d(2200,0,0); var tb=tv.gameObject.AddComponent<TetherBrake>(); Call(tb,"FixedUpdate");
    Is("  a ship put down with orbital speed still on it is caught on the first step, not left to burn: "+tv.srf_velocity.magnitude.ToString("F0")+" m/s left",tv.srf_velocity.magnitude<60);
    Call(tb,"FixedUpdate"); Is("  then eased down as before",tv.srf_velocity.magnitude<60); FlightGlobals.V.Remove(tv); }
  // ring
  var g=Ship(K,0,10,35,null); g.Landed=false; g.O=new Orbit(.3,.002,700000,0,0,0,0,K); FlightGlobals.A=g; wait(); accept(); m.AddStat("elevatorUp",100); tick(); Is("ring part unlocked",done()==8&&ResearchAndDevelopment.Exp.Contains("megaRingSegment"));
  Is("ring orbit rejects inclined",Phys.RingOrbitProblem(new Vessel{Bd=K,O=new Orbit(6,0,700000,0,0,0,0,K)},null)!=null); Is("rejects in atmosphere",Phys.RingOrbitProblem(new Vessel{Bd=K,O=new Orbit(0,0,660000,0,0,0,0,K)},null)!=null);
  var ring=new Structure{kind=Structure.Ring,body="Kerbin",radius=700000}; for(uint i=1;i<=6;i++){Is("  ring complete with "+(i-1)+"?",ring.Complete==false);ring.segments.Add(i);} m.structures.Add(ring); Is("ring complete with 6",ring.Complete);
  Is("rejects mismatched altitude",Phys.RingOrbitProblem(new Vessel{Bd=K,O=new Orbit(0,0,710000,0,0,0,0,K)},ring)!=null);
  g.Landed=true; g.longitude=120; Phys.ToRingOrbit(g,ring); Near("ring lift orbit altitude",g.O.semiMajorAxis-6e5,101000,5); Near("  circular",g.O.eccentricity,0,1e-3); Near("  inclination (prograde)",g.O.inclination,.01,.01); Is("  at ring",Phys.AtRing(g,ring));
  double s0=g.O.vel.magnitude; Phys.Sling(g,900); Near("sling adds",g.O.vel.magnitude-s0,900,1e-3);
  wait(); accept(); foreach(var k in new[]{"ringsBuilt","ringLifts","ringSlings500"}) MegaScenario.Count(k); tick(); Is("ring done",done()==9&&m.stage==Stage.Chain); wait(); Is("no tenth contract",cs.Contracts.Count==9);

  // save and load
  var node=new ConfigNode(); m.OnSave(node); var m2=new MegaScenario(); m2.OnLoad(node);
  Is("save round trip",m2.stage==Stage.Chain&&m2.structures.Count==1&&m2.structures[0].segments.Count==6&&m2.bases.Count==1&&m2.bases[0].Body==K&&m2.Stat("elevatorUp")>=120&&m2.Stat("ringsBuilt")>=1);
  { // contract lines run side by side: the tower and the Mun at once, the ring once the elevator is done, whatever the tower's state
    var keep=new List<Contract>(cs.Contracts); cs.Contracts.Clear(); bool wasT=Cfg.Test; Cfg.Test=true;
    var lm=new MegaScenario(); lm.OnLoad(new ConfigNode()); typeof(MegaScenario).GetProperty("Instance").GetSetMethod(true).Invoke(null,new object[]{lm});
    Func<List<int>> offered=()=>cs.Contracts.FindAll(c=>c is MegaContract&&c.ContractState==Contract.State.Offered).ConvertAll(c=>((MegaContract)c).StageIndex);
    Call(lm,"OfferNext"); var o1=offered();
    Is("a new career: prospecting and the Mun survey on offer together, nothing else",o1.Contains(Stage.Prospect)&&o1.Contains(Stage.Survey)&&o1.Count==2);
    Call(lm,"OfferNext"); Is("  one contract per line, not offered twice",offered().Count==2);
    { var mn2=new CelestialBody{bodyName="Minmus",Radius=60000,Mu=1.7658e9,pqsController=new PQS(),parent=K}; mn2.Ob=new Orbit(.1,0,47000000,0,0,0,0,K); FlightGlobals.B.Add(mn2);
      Call(lm,"OfferNext"); var om=offered(); Is("  with a Minmus (test mode): the magnet works survey on offer too, in its own line",om.Contains(Stage.MagnetSurvey)&&om.Count==3);
      cs.Contracts.RemoveAll(c=>c is MegaContract&&((MegaContract)c).StageIndex==Stage.MagnetSurvey); FlightGlobals.B.RemoveAll(x=>ReferenceEquals(x,mn2)); }
    cs.Contracts.Clear(); for(int i=Stage.Survey;i<=Stage.ElevRide;i++) lm.done.Add(i); Call(lm,"OfferNext"); var o2=offered();
    Is("  Mun line done, tower line untouched: the ring survey and prospecting on offer",o2.Contains(Stage.RingStudy)&&o2.Contains(Stage.Prospect)&&!o2.Contains(Stage.TowerCrook));
    var ln=new ConfigNode(); lm.OnSave(ln); var lm2=new MegaScenario(); lm2.OnLoad(ln); Is("  steps done are saved by line",lm2.Done(Stage.ElevRide)&&!lm2.Done(Stage.TowerSite)&&lm2.stage==Stage.TowerSite);
    var oldn=new ConfigNode(); oldn.AddValue("version",5); oldn.AddValue("stage",4); oldn.AddValue("sideDone",Stage.TowerCrook); var lm3=new MegaScenario(); lm3.OnLoad(oldn);
    Is("  a save from before lines keeps its progress",lm3.Done(3)&&!lm3.Done(4)&&lm3.Done(Stage.TowerCrook));
    cs.Contracts.Clear(); cs.Contracts.AddRange(keep); Cfg.Test=wasT; typeof(MegaScenario).GetProperty("Instance").GetSetMethod(true).Invoke(null,new object[]{m}); }
  var cn=new ConfigNode(); cs.Contracts[3].SaveIt(cn); var c2=new MegaContract(); c2.LoadIt(cn); Is("contract round trip",c2.StageIndex==((MegaContract)cs.Contracts[3]).StageIndex&&c2.Title==cs.Contracts[3].Title);
  foreach(var st in Stage.All) foreach(var gl in st.goals) if(Goals.Title(gl)==gl) Is("goal has a title: "+gl,false);
  Is("version "+Ui.Version+" matches VERSION",Ui.Version==System.IO.File.ReadAllText("VERSION").Trim());
  { var dr=typeof(Ui).GetMethod("Draw",BindingFlags.NonPublic|BindingFlags.Instance); foreach(var sc in new[]{GameScenes.SPACECENTER,GameScenes.EDITOR,GameScenes.FLIGHT}){ HighLogic.LoadedScene=sc; HighLogic.LoadedSceneIsFlight=sc==GameScenes.FLIGHT; GUILayout.Depth=0; dr.Invoke(ui,new object[]{0}); Is("window boxes balanced in "+sc,GUILayout.Depth==0); }
    var er=typeof(Ui).GetField("error",BindingFlags.NonPublic|BindingFlags.Instance); Is("  and drew without errors: '"+er.GetValue(ui)+"'",(string)er.GetValue(ui)==""); }
  { Action status=()=>typeof(Ui).GetMethod("Status",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(ui,null);
    Func<string> look=()=>{ var fcap=new System.IO.StringWriter(); var fo=Console.Out; GUILayout.Show=true; Console.SetOut(fcap); status(); typeof(Ui).GetMethod("Close",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null); Console.SetOut(fo); GUILayout.Show=false; return fcap.ToString(); };
    HighLogic.LoadedScene=GameScenes.SPACECENTER; HighLogic.LoadedSceneIsFlight=false;      // a flight scene opens the ship's world by itself after a load
    string before=look(); GUILayout.Press="head:Kerbin"; look(); Call(ui,"Update"); string after=look();
    Is("worlds fold: Kerbin folds to its name",m.foldedWorlds.Contains("Kerbin")&&before.Contains("Western annex")&&after.Contains("2 structures")&&!after.Contains("Western annex")&&!after.Contains("East Crater")&&GUILayout.Clipped==0&&GUI.enabled);
    var fsn=new ConfigNode(); m.OnSave(fsn); var fm=new MegaScenario(); fm.OnLoad(fsn); Is("  and stays folded in the save",fm.foldedWorlds.Contains("Kerbin")); typeof(MegaScenario).GetProperty("Instance").GetSetMethod(true).Invoke(null,new object[]{m});
    GUILayout.Press="head:Kerbin"; look(); Call(ui,"Update"); Is("  and opens again",!m.foldedWorlds.Contains("Kerbin")&&look().Contains("Western annex"));
    var lost=new TowerSite{name="Lost tower",body="Planet X"}; m.towers.Add(lost); string miss=look();
    Is("a tower on a world this game lacks: its own box under Missing worlds, with Hide",miss.Contains("Missing worlds")&&miss.Contains("Lost tower")&&miss.Contains("[Hide]"));
    GUILayout.Press="Hide"; look(); Call(ui,"Update"); string hid=look();
    Is("  hidden: gone from the window, one line says so",m.hidden.Contains("tower:Lost tower")&&!hid.Contains("Missing worlds")&&hid.Contains("1 broken thing hidden"));
    var hsn=new ConfigNode(); m.OnSave(hsn); var hm=new MegaScenario(); hm.OnLoad(hsn); Is("  hiding is kept in the save, and so is the tower",hm.hidden.Contains("tower:Lost tower")&&hm.towers.Exists(x=>x.name=="Lost tower")); typeof(MegaScenario).GetProperty("Instance").GetSetMethod(true).Invoke(null,new object[]{m});
    GUILayout.Press="Show"; look(); Call(ui,"Update"); Is("  Show brings it back",m.hidden.Count==0&&look().Contains("Missing worlds")); m.towers.Remove(lost);
    m.towers.Add(new TowerSite{name="Twin",body="Kerbin"}); Is("a second tower of the same name gets a number",Towers.Unique("Twin")=="Twin 2"); m.towers.RemoveAll(x=>x.name=="Twin"); }
  { // a reload drops what the window and the markers held from the save before
    var wf=typeof(Ui).GetField("watching",BindingFlags.NonPublic|BindingFlags.Static); Ui.Watch(new RailSite{name="Old pick",body="Mun"}); ElevatorMarkers.Target=new ElevatorBase{name="Old base",body="Kerbin"};
    var rsn=new ConfigNode(); m.OnSave(rsn); var rm=new MegaScenario(); rm.OnLoad(rsn); typeof(MegaScenario).GetProperty("Instance").GetSetMethod(true).Invoke(null,new object[]{m});
    Is("loading a save forgets the counterweight's target and the watched survey site",ElevatorMarkers.Target==null&&wf.GetValue(null)==null); }
  { // sandbox, new save: only Kerbin, with start buttons and no Mun survey
    var mode=HighLogic.CurrentGame.Mode; HighLogic.CurrentGame.Mode=Game.Modes.SANDBOX; var sc=HighLogic.LoadedScene; var fl=HighLogic.LoadedSceneIsFlight; HighLogic.LoadedScene=GameScenes.SPACECENTER; HighLogic.LoadedSceneIsFlight=false;
    var nsn=new ConfigNode(); var sm=new MegaScenario(); sm.OnLoad(nsn); typeof(MegaScenario).GetProperty("Instance").GetSetMethod(true).Invoke(null,new object[]{sm});
    var nsw=new System.IO.StringWriter(); var so=Console.Out; GUILayout.Show=true; Console.SetOut(nsw); Call(ui,"Status"); typeof(Ui).GetMethod("Close",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null); Console.SetOut(so); GUILayout.Show=false; string w=nsw.ToString();
    Is("sandbox new save: Kerbin with Plan a space tower, elevator and ring; no Mun, no survey",w.Contains("Kerbin")&&w.Contains("[Plan a space tower]")&&w.Contains("[Plan a space elevator]")&&w.Contains("[Plan an orbital ring]")&&!w.Contains("Mun")&&!w.Contains("survey"));
    sm.visited.Add("Mun"); nsw=new System.IO.StringWriter(); GUILayout.Show=true; Console.SetOut(nsw); Call(ui,"Status"); typeof(Ui).GetMethod("Close",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null); Console.SetOut(so); GUILayout.Show=false; w=nsw.ToString();
    Is("  once a ship has been to the Mun: the Mun, with its own tower, launch station and ring buttons",w.Contains("Mun")&&w.Contains("[Plan a launch station]")&&System.Text.RegularExpressions.Regex.Matches(w,"Plan a space tower").Count==2&&System.Text.RegularExpressions.Regex.Matches(w,"Plan an orbital ring").Count==2);
    GUILayout.Press="head:Start something here"; Call(ui,"Status"); typeof(Ui).GetMethod("Close",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
    { var ob=(Dictionary<string,string>)typeof(Ui).GetField("openBox",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null); string ko; ob.TryGetValue("Kerbin",out ko);
      Is("  Start something here is one line until opened; opening it opens only that world's",ko=="Start something here"&&!ob.ContainsKey("Mun"));
      var sw2=new System.IO.StringWriter(); GUILayout.Show=true; Console.SetOut(sw2); Call(ui,"Status"); typeof(Ui).GetMethod("Close",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null); Console.SetOut(so); GUILayout.Show=false;
      Is("  folded, it says how many things there are to plan",sw2.ToString().Contains("things to plan")); Ui.ForgetOpen(); }
    HighLogic.CurrentGame.Mode=mode; HighLogic.LoadedScene=sc; HighLogic.LoadedSceneIsFlight=fl; typeof(MegaScenario).GetProperty("Instance").GetSetMethod(true).Invoke(null,new object[]{m}); }
  { // several open towers on Kerbin: the VAB picks which one ships launch from
    var keepT=new List<TowerSite>(m.towers); m.towers.Clear(); string keepL=m.launchTower; bool keepTo=m.launchToTower;
    var ta=new TowerSite{name="Alpha tower",body="Kerbin",lat=-0.2,lon=-74.8}; ta.Deliver(1e6); var tb=new TowerSite{name="Beta tower",body="Kerbin",lat=0.3,lon=-74.2}; tb.Deliver(1e6); m.towers.Add(ta); m.towers.Add(tb);
    m.launchTower=""; Is("two open towers: the first is the launch tower until another is picked",ta.Open&&tb.Open&&m.LaunchTower==ta);
    var sc=HighLogic.LoadedScene; var fl=HighLogic.LoadedSceneIsFlight; HighLogic.LoadedScene=GameScenes.EDITOR; HighLogic.LoadedSceneIsFlight=false;
    GUILayout.Press="Launch from this tower"; Call(ui,"Status"); typeof(Ui).GetMethod("Close",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null); Call(ui,"Update");
    Is("  Launch from this tower in the other tower's box picks it",m.LaunchTower==tb&&m.launchToTower);
    var ltn=new ConfigNode(); m.OnSave(ltn); var ltm=new MegaScenario(); ltm.OnLoad(ltn); Is("  and the pick is saved",ltm.launchTower=="Beta tower"&&ltm.LaunchTower!=null&&ltm.LaunchTower.name=="Beta tower");
    typeof(MegaScenario).GetProperty("Instance").GetSetMethod(true).Invoke(null,new object[]{m});
    m.towers.Remove(tb); Is("  if the picked tower goes, the first open one takes over",m.LaunchTower==ta);
    HighLogic.LoadedScene=sc; HighLogic.LoadedSceneIsFlight=fl; m.towers.Clear(); m.towers.AddRange(keepT); m.launchTower=keepL; m.launchToTower=keepTo; }
  { bool nav=Navigate.To(K,-0.2,-74.8,0,"Test site"); Is("target the site: a waypoint of our own, steered to where the game allows (not in the mock)",Navigate.Current=="Test site"&&!nav);
    Navigate.To(K,0.3,-74.2,0,"Other site"); Is("  one at a time",Navigate.Current=="Other site"); Navigate.Clear(); Is("  and cleared",Navigate.Current==null);
    var tsv=FlightGlobals.ActiveVessel; var tt=new TowerSite{name="Far tower",body="Kerbin",lat=tsv.latitude+2,lon=tsv.longitude}; m.towers.Add(tt); var lsc=HighLogic.LoadedScene; var lfl=HighLogic.LoadedSceneIsFlight; HighLogic.LoadedScene=GameScenes.FLIGHT; HighLogic.LoadedSceneIsFlight=true;
    m.foldedWorlds.Clear(); GUILayout.Press="Target the foot"; Call(ui,"DrawTest"); bool pressed=GUILayout.Press==null; GUILayout.Press=null; Call(ui,"Update");
    Is("  a far tower's box has Target the foot, and it targets there",pressed&&Navigate.Current=="Far tower (foot)"); Navigate.Clear(); m.towers.Remove(tt); HighLogic.LoadedScene=lsc; HighLogic.LoadedSceneIsFlight=lfl; }
  { double R=600000; Is("far lines by day: full brightness",Visuals.Lit(0.8,R,0)>0.99); Is("  at night: a faint glow",Visuals.Lit(-0.5,R,20000)<0.08);
    double dusk=Math.Sin(-3*Math.PI/180); Is("  just after sunset the top of a 20 km tower is still lit, the foot is not",Visuals.Lit(dusk,R,20000)>0.9&&Visuals.Lit(dusk,R,0)<0.1); }
  { // the skyhook: its sums, building it, the catch, the hride and the boost
    double mu=3.5316e12, om=2*Math.PI/21549.425, rt=620000, hr,sp,hn2; int kk;
    Is("skyhook: a hub height is found for a tip at the top of a 20 km tower",SkyMath.Solve(mu,om,rt,0,200000,695000,out hr,out kk,out sp,out hn2));
    Console.WriteLine("     hub "+((hr-600000)/1000).ToString("F0")+" km, cable "+((hr-rt)/1000).ToString("F0")+" km, "+kk+" turns a pass, a turn every "+(2*Math.PI/(sp+hn2)).ToString("F0")+" s, pass every "+SkyMath.PassSeconds(hn2,om).ToString("F0")+" s");
    Near("  cable near the length asked for (km)",(hr-rt)/1000,200,60); Near("  tip all but still against the ground at the bottom (m/s)",SkyMath.CatchSpeed(hr,hr-rt,sp,hn2,om),0,0.01);
    double rho,east; SkyMath.Tip(hr,hr-rt,sp,hn2,om,0,out rho,out east); Near("  tip at the pad at the pass (m)",rho-rt,0,1e-6);
    SkyMath.Tip(hr,hr-rt,sp,hn2,om,SkyMath.PassSeconds(hn2,om),out rho,out east); Is("  and again over the tower on the next pass",Math.Abs(rho-rt)<1e-3&&Math.Abs(east-2*Math.PI)<1e-6);
    SkyMath.Tip(hr,hr-rt,sp,hn2,om,1,out rho,out east); Is("  a second later it is rising, barely moved along",rho>rt&&Math.Abs(east*rt)<20);
    double vtop=hr*hn2+(hr-rt)*(sp+hn2); Is("  at the top it moves faster than escape speed there ("+vtop.ToString("F0")+" m/s)",vtop>Math.Sqrt(2*mu/(hr+(hr-rt))));

    var keepT=new List<TowerSite>(m.towers); var keepH=new List<Skyhook>(m.hooks); m.towers.Clear(); m.hooks.Clear();
    var ht=new TowerSite{name="Hook tower",body="Kerbin",lat=0.1,lon=-74.5}; ht.Deliver(1e6); m.towers.Add(ht);
    var mode=HighLogic.CurrentGame.Mode; HighLogic.CurrentGame.Mode=Game.Modes.SANDBOX; var sc=HighLogic.LoadedScene; var fl=HighLogic.LoadedSceneIsFlight; HighLogic.LoadedScene=GameScenes.SPACECENTER; HighLogic.LoadedSceneIsFlight=false;
    m.foldedWorlds.Clear(); Ui.Collapsed.Clear(); GUILayout.Press="Plan a skyhook over Hook tower"; Call(ui,"Status"); typeof(Ui).GetMethod("Close",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null); bool pl=GUILayout.Press==null; GUILayout.Press=null; Call(ui,"Update");
    var h=m.hooks.Count==1?m.hooks[0]:null; Is("  sandbox: Start something here plans a skyhook over an open tower",pl&&h!=null&&h.tower=="Hook tower"&&h.name=="Hook tower skyhook");
    Planetarium.UT=1000; Vector3d top=K.GetWorldSurfacePosition(ht.lat,ht.lon,TowerLift.TopDeck(ht)-K.Radius);
    Near("  its tip meets the tower top at a pass (m)",Phys.Sub(h.TipAt(h.epoch),top).magnitude,0,1);
    Near("  moving with the ground there (m/s)",Phys.Sub(h.TipVelocity(h.epoch),K.getRFrmVel(top)).magnitude,0,2);
    Near("  next pass found",h.NextPass(h.epoch+1)-h.epoch,h.PassSeconds,1e-6);
    var hv=Ship(K,0,0,8,null); hv.Landed=false; hv.O=new Orbit(0.2,0.001,h.radius,0,0,0,0,K); hv.parts[0].Resources.parts=new PartResource{amount=1500,maxAmount=2000};
    Action<double,double> meet=(off,dv)=>{ double u=Planetarium.UT; var ho=new Orbit(0,0,h.radius,0,0,0,0,K); ho.UpdateFromStateVectors(Phys.Swap(Phys.Sub(h.HubAt(u),Phys.Centre(K))+new Vector3d(off,0,0)),Phys.Swap(h.HubVelocity(u)+new Vector3d(0,dv,0)),K,u); hv.O=ho; };
    meet(0,0); Is("  a ship alongside the hub is in the slot",h.SlotProblem(hv)==null);
    Near("  the hub moves at orbital speed for its height (m/s)",h.HubVelocity(1000).magnitude,Math.Sqrt(K.Mu/h.radius),0.5);
    meet(1500,4); Is("  1.5 km off, drifting 4 m/s: still in",h.SlotProblem(hv)==null); meet(5000,0); Is("  5 km off: not, and it says to target the hub",h.SlotProblem(hv)!=null&&h.SlotProblem(hv).Contains("Skyhook hub: Hook tower skyhook"));
    meet(500,30); Is("  alongside but 30 m/s fast: match speed",h.SlotProblem(hv)!=null&&h.SlotProblem(hv).Contains("match speed"));
    meet(0,0); MegaCanister.Unload(hv.parts,h); Is("  15 t unloaded: core and power done, reel waiting",h.CoreDone&&h.PowerDone&&!h.ReelDone&&!h.WantsCable);
    hv.parts[0].Resources.parts.amount=1000; MegaCanister.Unload(hv.parts,h); Is("  then the reel: hub built, wants cable",h.PartsDone&&h.WantsCable&&Math.Abs(hv.parts[0].Resources.parts.amount-500)<1e-6);
    hv.parts[0].Resources.cable=new PartResource{amount=1200,maxAmount=1200}; MegaCanister.Unload(hv.parts,h); Is("  cable wound on, the rest stays in the casks",h.CableDone&&Math.Abs(hv.parts[0].Resources.cable.amount-200)<1e-6);
    h.StartSpin(2000); Is("  spinning up",h.SpinningUp&&!h.Spinning); h.Tick(2000+Cfg.HookSpinSeconds-1); Is("  not yet",!h.Spinning); h.Tick(2000+Cfg.HookSpinSeconds); Is("  then spinning",h.Spinning);
    var hn=new ConfigNode(); m.OnSave(hn); var hm=new MegaScenario(); hm.OnLoad(hn); typeof(MegaScenario).GetProperty("Instance").GetSetMethod(true).Invoke(null,new object[]{m});
    Is("  skyhook save round trip",hm.hooks.Count==1&&hm.hooks[0].Spinning&&Math.Abs(hm.hooks[0].radius-h.radius)<1e-6&&hm.hooks[0].k==h.k&&Math.Abs(hm.hooks[0].epoch-h.epoch)<1e-6);

    { bool square=true; for(double tq=h.NextPass(5000);tq<h.NextPass(5000)+500;tq+=37){ var tqr=HookModels.YokeTurn(h,tq); Vector3d px=(Vector3d)(tqr*new Vector3(1,0,0)), py=(Vector3d)(tqr*new Vector3(0,1,0));
        Vector3d nrm=Phys.Norm(Phys.Cross(Phys.Sub(h.HubAt(tq),Phys.Centre(K)),h.HubVelocity(tq))), cup=Phys.Norm(Phys.Sub(h.HubAt(tq),h.TipAt(tq)));
        square&=Math.Abs(Math.Abs(Vector3d.Dot(px,nrm))-1)<1e-3&&Vector3d.Dot(py,cup)>0.999; }
      Is("  the yoke points up the cable with its pins along the axis the hook turns about, all the way round",square); }
    { // the cable cuts what it sweeps through
      double t0=h.NextPass(5000)+100; Planetarium.UT=t0; Vector3d hub0=h.HubAt(t0), tip0=h.TipAt(t0), cdir=Phys.Norm(Phys.Sub(tip0,hub0));
      Vector3d axis=Phys.Norm(Phys.Cross(Phys.Sub(hub0,Phys.Centre(K)),h.HubVelocity(t0)));
      Vector3d ahead=Phys.Norm(Phys.Cross(axis,cdir));                     // the way the cable is about to swing
      var cut=Ship(K,0,0,3,null); cut.loaded=true; cut.parts[0].partInfo=new AvailablePart{title="test tank"};
      var safe=Ship(K,0,0,3,null); safe.loaded=true; safe.parts[0].partInfo=new AvailablePart{title="test tank"};
      Action<double> place=(tt)=>{ Vector3d hb=h.HubAt(tt); Vector3d spot=hub0+cdir*100000+ahead*300; cut.transform.position=(Vector3)(hb+Phys.Sub(spot,hub0)); safe.transform.position=(Vector3)(hb+Phys.Sub(spot,hub0)+axis*5); cut.parts[0].transform.position=cut.transform.position; safe.parts[0].transform.position=safe.transform.position; };
      place(t0); Skyhooks.Sweep(h,t0); bool early=cut.parts[0].exploded;
      double t1=t0+0.5; Planetarium.UT=t1; place(t1); Skyhooks.Sweep(h,t1);
      Is("  the cable cuts a part it sweeps through, and not one 5 m clear of its plane",!early&&cut.parts[0].exploded&&!safe.parts[0].exploded);
      var frs=Ship(K,0,0,3,null); frs.loaded=true; frs.parts[0].partInfo=new AvailablePart{title="test tank"}; Planetarium.UT=t0; Skyhooks.Freed(frs,h);
      Action<double> place2=(tt)=>{ Vector3d hb=h.HubAt(tt); Vector3d spot=hub0+cdir*100000+ahead*300; frs.transform.position=(Vector3)(hb+Phys.Sub(spot,hub0)); frs.parts[0].transform.position=frs.transform.position; };
      place2(t0); Skyhooks.Sweep(h,t0); Planetarium.UT=t1; place2(t1); Skyhooks.Sweep(h,t1);
      Is("  but not the ship it has just let go, leaving from the tip",!frs.parts[0].exploded); FlightGlobals.V.Remove(frs);
      FlightGlobals.V.Remove(cut); FlightGlobals.V.Remove(safe); Planetarium.UT=0; }
    double pass=h.NextPass(5000); Planetarium.UT=pass; var rv=Ship(K,ht.lat,ht.lon,10,null); rv.transform.position=top; double hc0=m.Stat("hookCatches");
    rv.parts[0].GroundContact=true; var hride=HookRide.Grab(rv,h); Is("  the catch clears any ground-contact mark left from the pad, once",!rv.parts[0].GroundContact); Is("  the grapple takes the ship: on the hook, counted, nothing spent yet",rv.GetComponent<HookRide>()==hride&&m.Stat("hookCatches")==hc0+1&&h.sunk==0&&!rv.Landed&&hride.aim=="Now");
    Planetarium.UT=pass+5; Call(hride,"FixedUpdate"); Is("  held on rails and moved with the tip",OrbitPhysicsManager.held>0&&Orbit.Last!=null);
    double hpe,hap; bool esc; h.Forecast(h.NextTop(pass+5),out hpe,out hap,out esc); Is("  let go at the top: escapes Kerbin",esc);
    h.Forecast(pass+60,out hpe,out hap,out esc); Is("  let go a minute in: falls back to Kerbin",!esc&&hpe<K.Radius);
    bool mun=false; for(double tq=pass+100;tq<h.NextTop(pass+5)&&!mun;tq+=0.5){ h.Forecast(tq,out hpe,out hap,out esc); mun=!esc&&hap>K.Radius+11000000&&hap<K.Radius+13000000; } Is("  somewhere on the way up, a release that reaches out to the Mun's orbit",mun);
    Mun.Ob=new Orbit(0,0,12000000,0,0,0,0,K);
    Is("  aims step through now, orbit, the Mun, the top",string.Join(",",hride.Aims().ToArray())=="Now,Orbit,Mun,Top");
    double tm=h.AimTime("Mun",pass+5); h.Forecast(tm,out hpe,out hap,out esc); Near("  aiming for the Mun: lets go where apoapsis reaches its orbit (km)",(hap-12000000)/1000,0,1);
    double to=h.AimTime("Orbit",pass+5),hpe2,hap2; h.Forecast(to,out hpe,out hap,out esc); h.Forecast(to+3,out hpe2,out hap2,out esc); bool esc2; double hpe3,hap3; h.Forecast(to-3,out hpe3,out hap3,out esc2);
    Is("  aiming for orbit: the highest low point that stays bound ("+((hpe-K.Radius)/1000).ToString("F0")+" km)",!esc2&&hpe>=hpe3&&(esc||hpe>=hpe2)&&hpe>K.Radius);
    Is("  too late for the Mun once past it on this turn",double.IsNaN(h.AimTime("Mun",h.NextTop(pass+5)-1)));
    double sinkTop=h.SinkFor(hride.tonnes,hride.caughtAt,h.NextTop(pass+5)), sinkOrbit=h.SinkFor(hride.tonnes,hride.caughtAt,to);
    Is("  a fling off the top costs the hub more than a throw for orbit ("+(sinkTop/1000).ToString("F1")+" km against "+(sinkOrbit/1000).ToString("F1")+")",sinkTop>sinkOrbit*1.3&&sinkOrbit>0);
    Is("  a few flings with a 10 t ship before it stops catching",sinkTop*4<Cfg.HookStopKm*1000&&sinkTop*6>Cfg.HookStopKm*1000);
    hride.aim="Top"; Planetarium.UT=pass+5; hride.Press(); Is("  LET GO at the top arms it for then",Math.Abs(hride.armedAt-h.NextTop(pass+5))<1e-6&&rv.GetComponent<HookRide>()==hride);
    Planetarium.UT=hride.armedAt-0.5; Call(hride,"FixedUpdate"); double rl=m.Stat("hookReleases"); Planetarium.UT+=1; double atRel=Planetarium.UT; Call(hride,"FixedUpdate");
    Is("  and lets go there, charging the hub for the speed given",rv.GetComponent<HookRide>()==null&&m.Stat("hookReleases")==rl+1&&Math.Abs(h.sunk-h.SinkFor(hride.tonnes,hride.caughtAt,atRel))<1);
    Mun.Ob=null;
    h.sunk=0; h.Throw(10,10000); Is("  half the budget spent: low, still catching",h.Low&&!h.TooLow); h.Throw(10,10000); Is("  all of it: too low to catch",h.TooLow);
    hv.parts[0].Resources.fuel=new PartResource{amount=3000,maxAmount=3000}; meet(0,0); Is("  a sunk hub can still be met",h.SlotProblem(hv)==null);
    double b0=m.Stat("hookBoosts"); double used=h.UnloadPropellant(hv); Is("  propellant raises it back: 10 t used for 10 km, the rest left, counted",Math.Abs(used-10)<1e-6&&Math.Abs(hv.parts[0].Resources.fuel.amount-1000)<1e-6&&h.sunk==0&&m.Stat("hookBoosts")==b0+1);

    Is("close-in distances: km, then m, then cm",Phys.Close(154000)=="154 km"&&Phys.Close(2400)=="2.4 km"&&Phys.Close(340)=="340 m"&&Phys.Close(3.46)=="3.5 m"&&Phys.Close(-0.45)=="45 cm"&&Phys.CloseSpeed(2.3)=="2.3 m/s"&&Phys.CloseSpeed(0.08)=="8 cm/s");
    { // the rail skyhook: same orbit, half a turn behind, meeting ships off the launch rail at the top of their arc
      h.sunk=0; double kcrook=ht.crook; ht.crook=Cfg.CrookTonnes; var rh=Skyhook.ForRail(ht,h);
      Is("rail skyhook: one fits the tower's launch rail, in the tower hook's orbit",rh!=null&&rh.rail&&rh.radius==h.radius&&rh.n==h.n&&rh.k>0&&rh.name=="Hook tower rail skyhook");
      double topV=rh.radius*rh.n+rh.length*(rh.spin+rh.n), towerTop=h.radius*h.n+h.length*(h.spin+h.n);
      Console.WriteLine("     rail "+rh.railSpeed.ToString("F0")+" m/s, catch "+(rh.TipHeight/1000).ToString("F0")+" km up after "+rh.coast.ToString("F0")+" s, cable "+(rh.length/1000).ToString("F0")+" km, "+rh.k+" turns a pass, top speed "+topV.ToString("F0")+" m/s (tower hook "+towerTop.ToString("F0")+")");
      Is("  the rail speed it asks for is in range, the catch above the air",rh.railSpeed>=200&&rh.railSpeed<=Cfg.HookRailMaxSpeed&&rh.TipHeight>K.atmosphereDepth+5000);
      double re,dup,dea,gr,elon; Skyhook.RailExit(ht,out re,out dup,out dea,out gr,out elon); double ra,va,secs,rsw;
      SkyMath.Apex(K.Mu,re,rh.railSpeed*dup,rh.railSpeed*dea+gr,out ra,out va,out secs,out rsw);
      Near("  the tip comes down to the top of the arc (m)",rh.radius-rh.length-ra,0,1); Near("  moving as fast as the ship there (m/s)",rh.radius*rh.n-rh.length*(rh.spin+rh.n),va,0.5);
      double arho,asw,aur,auh; SkyMath.Arc(K.Mu,re,rh.railSpeed*dup,rh.railSpeed*dea+gr,secs,out arho,out asw,out aur,out auh);
      Is("  the coast and the arc's top agree",Math.Abs(arho-ra)<1&&Math.Abs(aur)<0.05&&Math.Abs(asw-rsw)<1e-6&&Math.Abs(auh-va)<0.05);
      Is("  shorter cable, so less of it",rh.length<h.length&&rh.CableNeed<h.CableNeed);
      Is("  career: its contract is a side step after the skyhook ride, in a line of its own",Stage.All[Stage.HookRail].after==Stage.HookRide&&Stage.LineOf(Stage.HookRail)==Stage.RailHookLine&&Goals.Title("railcatch")!="railcatch");
      { double tq=5000; Vector3d a1=Phys.Sub(h.HubAt(tq),Phys.Centre(K)), a2=Phys.Sub(rh.HubAt(tq),Phys.Centre(K)); double ang=Math.Acos(Vector3d.Dot(a1,a2)/a1.magnitude/a2.magnitude)*180/Math.PI;
        Near("  its hub half an orbit from the tower hook's (deg)",ang,180,0.5); }
      rh.core=rh.power=rh.reel=100; rh.cable=rh.CableNeed; rh.spun=true; m.hooks.Add(rh);
      Is("  found as the tower's rail hook, not its pad hook",Skyhooks.RailOver(ht)==rh&&Skyhooks.Over(ht)==h);
      // thrown off the rail at the planned moment, it flies up freely; the window forecasts how close the tip will pass
      double rpass=rh.NextPass(20000), exitUT=rpass-rh.coast; Planetarium.UT=exitUT;
      Vector3d ex=K.GetWorldSurfacePosition(ht.lat,elon,re-K.Radius), upE=Phys.Norm(Phys.Sub(ex,Phys.Centre(K))), eaE=Phys.Norm(Phys.Sub(K.GetWorldSurfacePosition(ht.lat,elon+1e-4,re-K.Radius),ex));
      var cvs=Ship(K,ht.lat,elon,8,null); cvs.Landed=false; cvs.transform.position=ex; Vector3d exv=upE*(rh.railSpeed*dup)+eaE*(rh.railSpeed*dea+gr); cvs.O.vel=Phys.Swap(exv);
      var coast=RailCoast.Start(cvs,rh,rpass); double fm,fa,fh,fs,fv;
      Is("  forecast from the end of the rail: it passes right by the tip, moving with it",coast.Forecast(exitUT,out fm,out fa,out fh,out fs,out fv)&&fm<50&&fv<3);
      Console.WriteLine("     forecast at the rail's end: "+fm.ToString("F1")+" m off, "+fv.ToString("F2")+" m/s against the tip");
      cvs.O.vel=Phys.Swap(exv*0.99); coast.Forecast(exitUT,out fm,out fa,out fh,out fs,out fv);
      Is("  1% slow off the rail: forecast to pass low and behind, kilometres off",fm>1000&&fa<0&&fh<0);
      Console.WriteLine("     1% slow: "+(fm/1000).ToString("F1")+" km off ("+(fa/1000).ToString("F1")+" up, "+(fh/1000).ToString("F1")+" along, "+(fs/1000).ToString("F2")+" side)");
      Planetarium.UT=exitUT+10; OrbitPhysicsManager.held=0; Call(coast,"FixedUpdate"); Is("  flies freely meanwhile: not held on rails, still waiting",cvs.GetComponent<RailCoast>()==coast&&OrbitPhysicsManager.held==0);
      { var ka=FlightGlobals.A; FlightGlobals.A=cvs; bool same=true; for(double tq2=h.NextPass(rpass)-Skyhooks.Early-14;tq2<h.NextPass(rpass)-Skyhooks.Early;tq2+=0.5) if(Phys.Sub(HookModels.DrawnTip(h,tq2),h.TipAt(tq2)).magnitude>1e-6) same=false;
        Is("  the two catches are told apart by the hook: the tower hook's is the pad catch, drawn straight down where the tip really is",HookModels.Kind(h)==HookModels.CatchKind.Pad&&HookModels.Kind(rh)==HookModels.CatchKind.Rail&&same); FlightGlobals.A=ka; }
      { double tq=rpass-Skyhooks.Early-10; Planetarium.UT=tq; Vector3d yk=rh.TipAt(tq)+Phys.Norm(Phys.Sub(rh.HubAt(tq),rh.TipAt(tq)))*rh.clawAlong, off=upE*400;
        cvs.transform.position=(Vector3)(yk+off); cvs.O.vel=Phys.Swap(rh.TipVelocity(tq)); var actWas=FlightGlobals.A; FlightGlobals.A=cvs; Vector3d jx; bool st=HookModels.Steer(rh,tq,out jx);
        Is("  the yoke's jets blow away from the ship as it closes in on it",st&&Vector3d.Dot(jx,off)<0);
        Is("  and are quiet well before the catch",!HookModels.Steer(rh,rpass-60,out jx));
        double t5=rpass-Skyhooks.Early-5; Planetarium.UT=t5; Vector3d u5=Phys.Norm(Phys.Sub(rh.HubAt(t5),rh.TipAt(t5))), f5=Phys.Norm(Phys.Cross(HookModels.PinAxis(rh,t5),u5));
        Vector3d yk5=HookModels.DrawnTip(rh,t5)+u5*rh.clawAlong, rel5=Phys.Sub(yk5,HookRide.Com(cvs));
        Is("  drawn coming in level from behind the ship, along its way, 20 m back at 5 s",Math.Abs(Vector3d.Dot(rel5,f5)+20)<0.5&&Math.Abs(Vector3d.Dot(rel5,u5))<0.5);
        Is("  braking on its run in: jets blow forward",HookModels.Steer(rh,t5,out jx)&&Vector3d.Dot(jx,f5)>0.5);
        Is("  far off, drawn where the tip really is",Phys.Sub(HookModels.DrawnTip(rh,rpass-60),rh.TipAt(rpass-60)).magnitude<1e-6);
        double pp,pa,ps,pr; HookModels.Pose(rh,rpass-Skyhooks.Early-1,out pp,out pa,out ps,out pr); double spreadEarly=ps, reachEarly=pr;
        HookModels.Pose(rh,rpass-Skyhooks.Early-0.1,out pp,out pa,out ps,out pr);
        Is("  the arms swing in first, then the locking rods shoot in as it catches",reachEarly==0&&pr>0.5&&pr<1&&ps<spreadEarly&&Math.Abs(ps-(rh.clawRadius+0.15))<0.2);
        FlightGlobals.A=actWas; }
      Vector3d catchVel=rh.TipVelocity(rpass)+new Vector3d(5,0,0); cvs.O.vel=Phys.Swap(catchVel);
      double rc0=m.Stat("railCatches"), hc1=m.Stat("hookCatches"); Planetarium.UT=rpass-0.4; cvs.transform.position=(Vector3)(rh.TipAt(rpass-0.4)+upE*800); Call(coast,"FixedUpdate"); var rride=cvs.GetComponent<HookRide>();
      Is("  within reach as the tip comes down: the grapple takes it, counted as a rail catch",rride!=null&&cvs.GetComponent<RailCoast>()==null&&m.Stat("railCatches")==rc0+1&&m.Stat("hookCatches")==hc1);
      Near("  charged only for the speed it adds: caught moving at (m/s)",rride.caughtAt.magnitude,catchVel.magnitude,0.01);
      { double pp,pa,ps,pr; HookModels.Pose(rh,rpass-0.4,out pp,out pa,out ps,out pr); Vector3d u0=Phys.Norm(Phys.Sub(rh.HubAt(rpass-0.4),rh.TipAt(rpass-0.4)));
        Is("  as it catches, drawn round the ship where it is, to go to the tip together",Phys.Sub(HookModels.DrawnTip(rh,rpass-0.4)+u0*pp,HookRide.Com(cvs)).magnitude<1); }
      { double pp,pa,ps,pr; HookModels.Pose(rh,rpass,out pp,out pa,out ps,out pr); Is("  held: rods all the way in, arms round the ship as before",pr==1&&Math.Abs(ps-(rh.clawRadius+0.15))<0.2); }
      { Vector3d jx; Vector3d ro=rride.Offset(rpass-0.3); Is("  drawing the ship in, they blow towards it, against the pull",HookModels.Steer(rh,rpass-0.3,out jx)&&ro.magnitude>0.05&&Vector3d.Dot(jx,ro)>0); }
      double railSink=rh.SinkFor(8,rride.caughtAt,rh.NextTop(rpass)), padSink=h.SinkFor(8,h.TipVelocity(h.NextPass(rpass)),h.NextTop(h.NextPass(rpass)));
      Console.WriteLine("     8 t flung off the top: rail hook sinks "+(railSink/1000).ToString("F2")+" km, tower hook "+(padSink/1000).ToString("F2")+" km");
      Is("  a fling off the top costs the rail hook less than the tower hook",railSink<padSink);
      { var mv=Ship(K,ht.lat,elon,8,null); mv.Landed=false; var mc=RailCoast.Start(mv,rh,rpass); Planetarium.UT=rpass+RailCoast.After+0.5; mv.transform.position=(Vector3)(rh.TipAt(Planetarium.UT)+upE*10000); Call(mc,"FixedUpdate");
        Is("  10 km off when the tip goes by: no catch, it flies on",mv.GetComponent<RailCoast>()==null&&mv.GetComponent<HookRide>()==null); FlightGlobals.V.Remove(mv); }
      UnityEngine.Object.Destroy(rride); var rn=new ConfigNode(); m.OnSave(rn); var rm=new MegaScenario(); rm.OnLoad(rn); typeof(MegaScenario).GetProperty("Instance").GetSetMethod(true).Invoke(null,new object[]{m});
      var rl2=rm.hooks.Find(x=>x.rail); Is("  saved and loaded",rl2!=null&&Math.Abs(rl2.railSpeed-rh.railSpeed)<1e-6&&Math.Abs(rl2.coast-rh.coast)<1e-6&&Math.Abs(rl2.lon-rh.lon)<1e-9);
      // on the sled: timed so the ship leaves the rail one coast before the pass
      var rsv=Ship(K,ht.lat,ht.lon,8,null); Planetarium.UT=30000; var sr=RailRide.Load(rsv,ht.Crook); sr.TimeFor(rh);
      { var hv2=Ship(K,ht.lat,ht.lon,8,null); Planetarium.UT=28000; var hr2=RailRide.Load(hv2,ht.Crook); for(int i=0;i<40;i++){ Planetarium.UT+=0.02; Call(hr2,"FixedUpdate"); }
        int sets=hv2.orbitDriver.Sets; hr2.Stop(true);
        Is("  moved across to the lift from the shelf: handed over as it stands, not told to follow its orbit",hr2.resting==false&&hv2.orbitDriver.Sets==sets);
        var hv4=Ship(K,ht.lat,ht.lon,8,null); var hr4=RailRide.Load(hv4,ht.Crook); for(int i=0;i<40;i++){ Planetarium.UT+=0.02; Call(hr4,"FixedUpdate"); }
        int rails4=hv4.rails; bool handed=false; hr4.Leave(()=>handed=true);
        Is("  leaving the sled from the shelf: not handed on at once",!handed&&hr4.Leaving);
        Planetarium.UT+=0.02; Call(hr4,"FixedUpdate"); Is("  first back onto rails, flying again",hv4.rails==rails4+1&&!hv4.Landed);
        for(int i=0;i<RailRide.LeaveSteps+2&&!handed;i++){ Planetarium.UT+=0.02; Call(hr4,"FixedUpdate"); }
        Is("  held on the sled a few steps, then handed on and off the sled",handed&&hv4.GetComponent<RailRide>()==null||handed&&!hr4.Leaving);
        FlightGlobals.V.Remove(hv4);
        var hv3=Ship(K,ht.lat,ht.lon,8,null); var hr3=RailRide.Load(hv3,ht.Crook); for(int i=0;i<40;i++){ Planetarium.UT+=0.02; Call(hr3,"FixedUpdate"); } int sets3=hv3.orbitDriver.Sets; hr3.Stop();
        Is("  (got off the sled any other way, it is marked flying as before)",hv3.orbitDriver.Sets==sets3+1&&!hv3.Landed);
        FlightGlobals.V.Remove(hv2); FlightGlobals.V.Remove(hv3); }
      { var lv=Ship(K,ht.lat,ht.lon,8,null); Planetarium.UT=29000; var lr=RailRide.Load(lv,ht.Crook); lv.Landed=false; for(int i=0;i<40;i++){ Planetarium.UT+=0.02; Call(lr,"FixedUpdate"); }
        Is("  waiting on the sled: counted as landed, so ordinary time warp runs",lv.Landed);
        { Vector3d p0=Orbit.Last.pos, keep=lv.transform.position; lv.transform.position=(Vector3)(keep+new Vector3d(0,3,0)); Orbit.Last=null; Planetarium.UT+=0.02; Call(lr,"FixedUpdate");
          Is("  slid off the shelf: flying, and put back on the sled every step instead",!lv.Landed&&Orbit.Last!=null&&Phys.Sub(Orbit.Last.pos,p0).magnitude<0.5); }
        int rails0=(int)typeof(Vessel).GetField("rails").GetValue(lv); lr.Fire(500); Planetarium.UT+=0.02; Call(lr,"FixedUpdate"); Is("  and flying again once the sled locks to fire, put on rails for the ride",!lv.Landed&&lv.rails==rails0+1); lr.Stop(); FlightGlobals.V.Remove(lv); }
      Is("  firing for the catch: set for a pass far enough ahead",sr.catchFor==rh&&sr.armAt>30000&&Math.Abs(sr.armAt+RailRide.DoorSeconds+0.3+sr.ClearSeconds(rh.railSpeed)+rh.coast-sr.catchPass)<1e-6);
      double tt=sr.armAt-0.01; double left=-1; for(int i=0;i<20000&&rsv.GetComponent<RailRide>()!=null;i++){ Planetarium.UT=tt; Call(sr,"FixedUpdate"); tt+=0.02; }
      var sc2=rsv.GetComponent<RailCoast>(); if(sc2!=null) left=sc2.pass-Planetarium.UT;
      Near("  and leaves the rail on time, coasting for the pass (s)",left,rh.coast,0.1);
      { // the twin: the tower's box folds to one line; tnear it, it opens, with a tab for each of its hooks
        bool twf=HighLogic.LoadedSceneIsFlight; var tws=HighLogic.LoadedScene; HighLogic.LoadedSceneIsFlight=true; HighLogic.LoadedScene=GameScenes.FLIGHT; var tact=FlightGlobals.A;
        Ui.ForgetOpen(); m.foldedWorlds.Clear(); var tfar=Ship(K,ht.lat+5,ht.lon,5,null); tfar.Landed=true; FlightGlobals.A=tfar;
        Func<string> twin=()=>{ var tsw=new System.IO.StringWriter(); var tso=Console.Out; GUILayout.Show=true; Console.SetOut(tsw); Call(ui,"Status"); typeof(Ui).GetMethod("Close",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null); Console.SetOut(tso); GUILayout.Show=false; return tsw.ToString(); };
        string tw0=twin(); var tob=(Dictionary<string,string>)typeof(Ui).GetField("openBox",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
        Is("  far off: the tower's box is one line, with its hooks' next catches",!tob.ContainsKey("Kerbin")&&tw0.Contains("hook ")&&tw0.Contains("rail hook "));
        var tnear=Ship(K,ht.lat,ht.lon+0.001,5,null); tnear.Landed=true; FlightGlobals.A=tnear; string tw1=twin(); string tko; tob.TryGetValue("Kerbin",out tko);
        Is("  in range: it opens by itself, at the tower's tab, with tabs for both hooks",tko==ht.name&&tw1.Contains("(+) Tower")&&tw1.Contains("Skyhook")&&tw1.Contains("Rail skyhook")&&tw1.Contains("[Load onto the lift]"));
        GUILayout.Press="head:Rail skyhook"; Call(ui,"Status"); typeof(Ui).GetMethod("Close",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null); GUILayout.Press=null; string tw2=twin();
        Is("  the rail skyhook's tab shows it, under the same box",tw2.Contains("Catches off")&&tw2.Contains("(+) Rail skyhook"));
        Is("  explanations only on asking: a ? beside the button",!tw1.Contains("The lift carries your ship")&&tw1.Contains("[?]"));
        FlightGlobals.V.Remove(tfar); FlightGlobals.V.Remove(tnear); FlightGlobals.A=tact; HighLogic.LoadedSceneIsFlight=twf; HighLogic.LoadedScene=tws; Ui.ForgetOpen(); }
      FlightGlobals.V.Remove(cvs); FlightGlobals.V.Remove(rsv); m.hooks.Remove(rh); ht.crook=kcrook; Planetarium.UT=0; }
    PadWarp.Allow(K,true); Is("  waiting on the pad: the warp height limits drop so full warp works",K.timeWarpAltitudeLimits[1]<=1000&&K.timeWarpAltitudeLimits[7]<=1000);
    PadWarp.Allow(K,false); Is("  and are put back afterwards",K.timeWarpAltitudeLimits[1]==30000&&K.timeWarpAltitudeLimits[7]==600000);
    HighLogic.CurrentGame.Mode=mode; HighLogic.LoadedScene=sc; HighLogic.LoadedSceneIsFlight=fl;
    Is("career: after the first throw the Mun line offers the skyhook, then the elevator",Stage.Before(Stage.HookHub)==Stage.FirstThrow&&Stage.Before(Stage.ElevStudy)==Stage.HookRide&&Stage.LineOf(Stage.HookBoost)==Stage.BoostLine);
    bool open0=m.LineOpen(Stage.BoostLine); h.Throw(10,10000); bool open1=m.LineOpen(Stage.BoostLine);
    Is("  the boost line opens only when a hub has sunk, after the hride contract",!open0&&open1==m.Done(Stage.HookRide));
    FlightGlobals.V.Remove(hv); FlightGlobals.V.Remove(rv); m.towers.Clear(); m.towers.AddRange(keepT); m.hooks.Clear(); m.hooks.AddRange(keepH); Planetarium.UT=0; }
  { // far lines keep an even width on screen instead of a long thin triangle
    var a0=new Vector3d(0,0,0); var b0=new Vector3d(200000,0,0); var eye=new Vector3d(-10,5,0);
    var pts=Visuals.Along(a0,b0,eye); var lr=new GameObject("t").AddComponent<LineRenderer>(); Visuals.Even(lr,pts,eye,3,0.0015);
    var ks=lr.widthCurve.keys; double wNear=ks[0].value*lr.widthMultiplier, wFar=ks[ks.Length-1].value*lr.widthMultiplier;
    Is("a 200 km line seen from its end: many points, closer together near the eye",pts.Count>10&&Phys.Sub(pts[1],pts[0]).magnitude<100);
    Near("  real width up close (m)",wNear,3,1e-3); Near("  a couple of pixels wide far off (m)",wFar,200010*0.0015,5);
    bool rising=true; for(int i=1;i<ks.Length;i++) if(ks[i].value<ks[i-1].value-1e-6) rising=false; Is("  widening smoothly with distance",rising); }
  { // the yoke: a fork whose pins close on the ship's sides at its centre of mass
    var hh=new Skyhook{clawAlong=3,clawTop=4,clawRadius=1.5}; double pins,arms,sp; hh.grabUT=100; double yopen=1.5+HookModels.Open, yshut=1.5+HookModels.Grip;
    HookModels.Pose(hh,100,out pins,out arms,out sp); double yk0=sp; HookModels.Pose(hh,100.17,out pins,out arms,out sp); double yk1=sp; HookModels.Pose(hh,101,out pins,out arms,out sp); double yk2=sp;
    Is("yoke: already shut on the hull as it takes the ship, a little bump as the pins lock, then holding",Math.Abs(yk0-yshut)<1e-9&&yk1<yshut&&Math.Abs(yk2-yshut)<1e-9);
    Is("  its pins at the ship's centre of mass, its crown clear above the ship's top",pins==3&&Math.Abs(arms-(4+HookModels.Clearance))<1e-9);
    Near("  the cable ends at the crown (m above the tip)",HookModels.Lift(hh),3+4+HookModels.Clearance+0.5,1e-9);
    hh.releaseUT=110; HookModels.Pose(hh,110.3,out pins,out arms,out sp); double yr1=sp; HookModels.Pose(hh,111,out pins,out arms,out sp);
    Is("  let go: it swings open again",yr1>yshut&&yr1<yopen&&Math.Abs(sp-yopen)<1e-9); Planetarium.UT=0; }
  { // a ship on rails turned half way round keeps its shape
    var tv=Ship(K,0,0,5,null); var tp2=new GameObject("tp2").AddComponent<Part>(); tv.parts.Add(tp2);
    tv.transform.position=new Vector3(10,0,0); tv.transform.rotation=Quaternion.identity; tp2.transform.position=new Vector3(10,2,0); tp2.transform.rotation=Quaternion.identity;
    Phys.TurnPacked(tv,Quaternion.AngleAxis(180,new Vector3(1,0,0)));
    var rel=tp2.transform.position; Is("ship on rails turned 180 deg: the part above the root is now below it, and turned too",Math.Abs(rel.x-10)<1e-4&&Math.Abs(rel.y+2)<1e-4&&Math.Abs(rel.z)<1e-4&&Math.Abs(tp2.transform.rotation.w)<1e-6&&Math.Abs(Math.Abs(tp2.transform.rotation.x)-1)<1e-6);
    FlightGlobals.V.Remove(tv); }
  Is("skyhook lattice: solid rails along both edges",Visuals.LatticeAlpha(0,0.3,128)==1&&Visuals.LatticeAlpha(1,0.7,128)==1);
  Is("  diagonal links cross in the middle of each tile, open gaps between",Visuals.LatticeAlpha(0.5,0.5,128)>0.8&&Visuals.LatticeAlpha(0.25,0.75,128)>0.8&&Visuals.LatticeAlpha(0.3,0.1,128)==0&&Visuals.LatticeAlpha(0.7,0.1,128)==0);
  Is("  strand edges fade over a pixel instead of stepping",Visuals.LatticeAlpha(0.07+5.0/128,0.5-0.07-5.0/128+0.25,128)<1);
  Is("no logged errors",Debug.Errors==0);
  Console.WriteLine(bad==0?"ALL PASS":bad+" FAILED"); return bad;
 }
}
