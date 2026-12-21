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

  // whole career, driven through the real classes
  HighLogic.G=new Game{Mode=Game.Modes.CAREER}; HighLogic.LoadedScene=GameScenes.SPACECENTER; ResearchAndDevelopment.Instance=new ResearchAndDevelopment();
  var m=new MegaScenario(); m.OnAwake(); var cs=ContractSystem.Instance; float t=0;
  Action wait=()=>{ t+=70; UnityEngine.Time.Now=t; Call(m,"Update"); };
  Is("stock generator gets nothing",Contract.Generate(typeof(MegaContract),0,1,Contract.State.Generated)==null);
  wait(); Is("no offer before first orbit",cs.Contracts.Count==0);
  ProgressTracking.I.celestialBodyHome.orbit.Done=true; wait(); Is("first contract offered",cs.Contracts.Count==1&&cs.Contracts[0].ContractState==Contract.State.Offered);
  wait(); Is("only one at a time",cs.Contracts.Count==1);
  HighLogic.LoadedSceneIsFlight=true;
  Action tick=()=>{ t+=1; UnityEngine.Time.Now=t; foreach(var c in cs.Contracts.ToArray()) foreach(var p in c.ps) p.Tick(); };
  Func<int> done=()=>cs.Contracts.FindAll(c=>c.ContractState==Contract.State.Completed).Count;

  var a=Ship(Mun,1,5,6,null,2500); FlightGlobals.A=a; tick(); Is("one goal is not enough",done()==0);
  var f=Ship(K,0,0,6,null); f.Landed=false; f.altitude=9000; f.srfSpeed=850; FlightGlobals.A=f; tick();
  Is("stage 1 done, mass driver unlocked",done()==1&&ResearchAndDevelopment.Exp.Contains("megaMassDriver")&&ResearchAndDevelopment.Exp.Count==1);
  FlightGlobals.V.Clear();
  // mass driver shot
  var drv=Ship(K,0,-74.5,14,Phys.DriverPart,40000); var pay=Ship(K,0,-74.499,10,null); pay.parts[0].flightID=999;
  Is("driver found in range",new DriverList().Nearest(pay)==drv);
  Phys.Drain(drv,12500); Near("drained",Phys.Charge(drv),27500,1e-6);
  var sh=pay.gameObject.AddComponent<DriverShot>(); sh.dir=Phys.Aim(K,0,-74.499,90,20); sh.speed=500; sh.accel=150; pay.srf_velocity=new Vector3d(0,0,0);
  Near("one 0.02 s push = 3 m/s along track, gravity cancelled",0,0,0); Call(sh,"FixedUpdate"); Near("  push",Vector3d.Dot(pay.srf_velocity,sh.dir),3+9.8*.02*Math.Sin(20*Math.PI/180),.01);
  for(int i=0;i<400;i++){ pay.srf_velocity=pay.srf_velocity+Phys.Up(pay)*(-Phys.Gravity(pay)*.02); Call(sh,"FixedUpdate"); if(Vector3d.Dot(pay.srf_velocity,sh.dir)>=499.99)break; }
  Near("  muzzle speed",Vector3d.Dot(pay.srf_velocity,sh.dir),500,2);
  m.MaxStat("maxThrow",10); wait(); tick(); Is("stage 2 done",done()==2); m.MaxStat("maxThrowAway",12); wait(); tick(); Is("stage 3 waits for stationary goal",done()==2);

  // elevator
  FlightGlobals.V.Clear(); double sync=Phys.Sync(K);
  var cw=Ship(K,0,-60,30,Phys.CounterPart); cw.Landed=false; cw.loaded=false; cw.protoVessel=new ProtoVessel{protoPartSnapshots=new List<ProtoPartSnapshot>{new ProtoPartSnapshot{partName=Phys.CounterPart,flightID=7}}}; cw.O=new Orbit(.5,.001,sync,0,0,0,0,K);
  FlightGlobals.A=cw; Is("counterweight counts as stationary",Phys.IsStationary(cw)); cw.loaded=true; tick(); cw.loaded=false; Is("stage 3 done, tether parts unlocked",done()==3&&ResearchAndDevelopment.Exp.Count==3);
  var el=new Structure{kind=Structure.Elevator,body="Kerbin",lat=-.1,lon=-74.56,radius=sync}; m.structures.Add(el);
  Vector3d tp=K.GetWorldSurfacePosition(el.lat,el.lon,sync-K.Radius); Phys.Teleport(cw,tp,K.getRFrmVel(tp));
  Near("counterweight orbit: ecc",cw.O.eccentricity,0,1e-3); Near("  inc",cw.O.inclination,.1,.01); Near("  sma/sync",cw.O.semiMajorAxis/sync,1,1e-5);
  var r=Ship(K,-.1,-74.56,20,null); r.landedAt="KSC"; Phys.ReleaseFromElevator(r,el,sync);
  Is("on rails, held, landed flag cleared",r.rails==1&&OrbitPhysicsManager.held==60&&!r.Landed&&r.landedAt==""&&r.O.inits==1);
  Near("arrives 300 m from the station",Phys.Sub(r.O.getPositionAtUT(0),cw.O.getPositionAtUT(0)).magnitude,300,1); Near("  same velocity",Phys.Sub(r.O.vel,cw.O.vel).magnitude,0,1e-6);
  r.Landed=true; Phys.ReleaseFromElevator(r,el,lo); Near("low release periapsis",r.O.semiMajorAxis*(1-r.O.eccentricity)-6e5,75000,200);
  r.transform.position=tp; r.O=new Orbit(.1,0,sync,0,0,0,0,K); Is("at the top",Phys.AtElevatorTop(r,el));
  Phys.LowerTo(r,el.lat,el.lon,false); Is("brake attached",r.GetComponent<TetherBrake>()!=null);
  Near("  starts 300 m up, turning with the ground",Phys.Sub(r.O.getPositionAtUT(0),K.C).magnitude-600000,370,1); 
  // brake physics
  var br=r.GetComponent<TetherBrake>(); double h=300,vy=0; r.altitude=370; r.srf_velocity=new Vector3d(0,0,0); r.transform.position=K.GetWorldSurfacePosition(-.1,-74.56,370); Vector3d u=Phys.Up(r); double tt=0;
  while(h>0&&tt<200){ r.srf_velocity=r.srf_velocity+u*(-Phys.Gravity(r)*.02); r.heightFromTerrain=(float)h; r.altitude=70+h; Call(br,"FixedUpdate"); vy=Vector3d.Dot(r.srf_velocity,u); h+=vy*.02; tt+=.02; }
  Near("  touchdown speed",-vy,1.2,.3); Console.WriteLine("     descent took "+tt.ToString("F0")+" s");
  m.AddStat("elevatorUp",20); m.AddStat("elevatorDown",20); wait(); tick(); Is("stage 4 done",done()==4);

  // ring
  m.AddStat("elevatorUp",85); var g=Ship(K,0,10,35,null); g.Landed=false; g.O=new Orbit(.3,.002,700000,0,0,0,0,K); FlightGlobals.A=g; wait(); tick(); Is("stage 5 done, ring part unlocked",done()==5&&ResearchAndDevelopment.Exp.Contains("megaRingSegment"));
  Is("ring orbit rejects inclined",Phys.RingOrbitProblem(new Vessel{Bd=K,O=new Orbit(6,0,700000,0,0,0,0,K)},null)!=null); Is("rejects in atmosphere",Phys.RingOrbitProblem(new Vessel{Bd=K,O=new Orbit(0,0,660000,0,0,0,0,K)},null)!=null);
  var ring=new Structure{kind=Structure.Ring,body="Kerbin",radius=700000}; for(uint i=1;i<=6;i++){Is("  ring complete with "+(i-1)+"?",ring.Complete==false);ring.segments.Add(i);} m.structures.Add(ring); Is("ring complete with 6",ring.Complete);
  Is("rejects mismatched altitude",Phys.RingOrbitProblem(new Vessel{Bd=K,O=new Orbit(0,0,710000,0,0,0,0,K)},ring)!=null);
  g.Landed=true; g.longitude=120; Phys.ToRingOrbit(g,ring); Near("ring lift orbit altitude",g.O.semiMajorAxis-6e5,101000,5); Near("  circular",g.O.eccentricity,0,1e-3); Near("  inclination (prograde)",g.O.inclination,.01,.01); Is("  at ring",Phys.AtRing(g,ring));
  double s0=g.O.vel.magnitude; Phys.Sling(g,900); Near("sling adds",g.O.vel.magnitude-s0,900,1e-3);
  m.MaxStat("ringLift",35); m.MaxStat("ringSling",900); wait(); tick(); Is("stage 6 done",done()==6&&m.stage==6); wait(); Is("no seventh contract",cs.Contracts.Count==6);

  // save and load
  var node=new ConfigNode(); m.OnSave(node); var m2=new MegaScenario(); m2.OnLoad(node);
  Is("save round trip",m2.stage==6&&m2.structures.Count==2&&m2.structures[1].segments.Count==6&&m2.structures[0].lon==el.lon&&m2.structures[0].Body==K&&Math.Abs(m2.Stat("elevatorUp")-105)<1e-9);
  var cn=new ConfigNode(); cs.Contracts[3].SaveIt(cn); var c2=new MegaContract(); c2.LoadIt(cn); Is("contract round trip",c2.StageIndex==3&&c2.Title==cs.Contracts[3].Title);
  foreach(var st in Stage.All) foreach(var gl in st.goals) if(Goals.Title(gl)==gl) Is("goal has a title: "+gl,false);
  Is("no logged errors",Debug.Errors==0);
  Console.WriteLine(bad==0?"ALL PASS":bad+" FAILED"); return bad;
 }
}
