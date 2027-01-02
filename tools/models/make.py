"""Regenerates every model, texture and preview picture: python3 tools/models/make.py"""
from shapes import *
import time; t0=time.time(); I=np.eye(3)
P=dict(massdriver=(driver(),1024),counterweight=(counter(),1024),ringsegment=(segment(),1024),canister=(can(1.25,2.6),1024),canistersmall=(can(.625,1.4),512),scanner=(scanner(),512),cablecask=(cask(),512),magnetcask=(magnetcask(),512),slotmarker=(beacon(),256)); D={}
DOCK=((('dockingNode',(0,0,1.36),(math.cos(math.pi/4),math.sin(math.pi/4),0,0))),)   # faces up out of the cask: local +y turned onto +z
for i,(n,((b,c),S)) in enumerate(P.items()): D[n]=build(b,S,None,1.2,i+1); save(n,D[n],'Parts',c,{1:('dish',(-.34,0,0))} if n=='scanner' else None,DOCK if n in('cablecask','magnetcask') else ())
Q=dict(station_core=(core(),2048,.3),station_power=(power(),2048,.3),station_crew=(crew(),2048,.3),marker=(marker(),256,0),rail=(rail(),1024,None),mast=(mast(),512,None),sled=(sled(),512,None),sled_plate=(sled_plate(),256,None),hall=(hall(),2048,None),hall_door=(door(),512,None),footing=(footing(),512,None),elev_anchor=(elev_anchor(),2048,.3),elev_garage=(elev_garage(),2048,None),elev_roof=(elev_roof(),512,None),climber=(climber(),1024,None),elev_top=(elev_top(),2048,None),elev_tail=(elev_tail(),1024,None),tower_bay=(tower_bay(),1024,None),tower_rail=(tower_rail(),256,None),tower_liftdeck=(tower_liftdeck(),256,None),tower_pad=(tower_pad(),1024,None),tower_foot=(tower_foot(),1024,None),tower_shoe=(tower_shoe(),256,None),tower_spoke=(tower_spoke(),256,None),crook_truss=(crook_truss(),512,None))
for i,(n,(b,S,g)) in enumerate(Q.items()): D[n]=build(b,S,-.5 if g is not None else None,3.5,i+20); save(n,D[n],'Station',[])
W=Image.new('RGB',(280*(len(P)-1),480),(20,23,30))
for i,n in enumerate([q for q in P if q!='slotmarker']): W.paste(render([(D[n],(0,0,0),I)],280,480,.6 if n!='scanner' else 2.3,.35,{'canistersmall':110,'scanner':230,'cablecask':110,'magnetcask':110}.get(n,62)),(i*280,0))
W.save(ROOT+'/docs/parts.png')
F=[]
def foot(x,y,w,d,top):
    nx,ny=math.ceil(w/10),math.ceil(d/10)
    for i in range(nx):
        for j in range(ny):
            X=x-w/2+w/nx*(i+.5); Y=y-d/2+d/ny*(j+.5)
            for k in range(max(1,math.ceil((top+9+Y*.09-X*.05)/5))): F.append((D['footing'],(X,Y,top-5*k),np.diag([w/nx/10,d/ny/10,1.])))
for n,x,y,w,d,z in(('station_core',-30,5,24,20,-3),('station_power',-36,42,40,26,-5),('station_crew',30,15,26,18,-4)): F.append((D[n],(x,y,z),I)); foot(x,y,w,d,z-1)
F.append((D['hall'],(0,30,0),I)); foot(0,30,22,90,-2)
for s,q in((1,I),(-1,rz(math.pi))): F.append((D['hall_door'],(s*8.6,75.7,0),q))
for k in range(5): F.append((D['rail'],(0,20+40*k,0),I))
for y in(100,180): F.append((D['mast'],(0,y,-1.2),np.diag([1.3,1.3,1.])))
F+=[(D['sled'],(0,93+3*i,.02),I) for i in(0,1,2)]+[(D['sled_plate'],(0,90.8,.02),I)]; F.append((D['massdriver'],(0,96,3.0),rx(-math.pi/2)))
W=Image.new('RGB',(1680,760),(20,23,30)); W.paste(render(F,1680,760,2.5,.42,8.6,(0,60,-2)),(0,0)); W.save(ROOT+'/docs/hall.png')
W=Image.new('RGB',(1680,1100),(20,23,30))
for i,(n,s) in enumerate((('station_core',21),('station_power',14),('station_crew',21))): W.paste(render([(D[n],(0,0,0),I)],560,500,.7,.5,s,(0,0,4)),(i*560,0))
f=[]
for k in range(5):
    y=k*40; z=.0016*y*y; a=math.atan(.0032*y); f.append((D['rail'],(0,y,z),rx(a)))
    for j in range(1+k//2): f.append((D['mast'],(0,y,z-1.2-20*j*.9),np.diag([1+.25*j,1+.25*j,.9])))
f+=[(D['sled'],(0,-11+3*i,.02),I) for i in(0,1,2)]+[(D['sled_plate'],(0,-13.2,.02),I)]; f.append((D['massdriver'],(0,-8,3.0),rx(-math.pi/2)))
W.paste(render(f,1100,600,1.15,.3,6.5,(0,70,2)),(0,500)); W.paste(render(f,580,600,.75,.45,26,(0,-6,1)),(1100,500)); W.save(ROOT+'/docs/station.png'); 
E=[(D['elev_anchor'],(0,0,0),I),(D['elev_garage'],(0,0,0),I),(D['elev_roof'],(0,3.6+7.2,24),I),(D['elev_roof'],(0,-3.6-7.2,24),rz(math.pi)),(D['climber'],(0,0,34),I),(D['station_power'],(0,-46,-.5),I),(D['station_crew'],(0,42,-.5),I)]
W=Image.new('RGB',(1680,900),(20,23,30)); W.paste(render(E,1680,900,.9,.38,9.5,(0,0,14)),(0,0)); W.save(ROOT+'/docs/elevator.png')
T=[(D['elev_top'],(0,0,0),I),(D['climber'],(0,0,-22),I)]
W=Image.new('RGB',(1680,900),(20,23,30)); W.paste(render(T,1680,900,.8,.3,13,(0,0,10)),(0,0)); W.save(ROOT+'/docs/elevator_top.png'); 
# the space tower: the top few bays with the pad, and the foot
KB=1-0.009; T=[]; z=0; sc=1/KB; H=200
bays=[]; top=H; s_=1
while top>0: h=20*s_/KB; bays.append((top-h,s_/KB)); top-=h; s_/=KB
for z0,sc in bays: T.append((D['tower_bay'],(0,0,z0),np.diag([sc,sc,sc])))
for z0 in range(0,H,20): T.append((D['tower_rail'],(0,0,z0),I))
T+=[(D['tower_pad'],(0,0,H),np.diag([1,1,1.])),(D['tower_liftdeck'],(0,0,H+2),I)]
W=Image.new('RGB',(1680,1000),(20,23,30)); W.paste(render(T,1100,1000,.55,.2,3.3,(0,0,H-110)),(0,0))
F2=[(D['tower_foot'],(0,0,0),I),(D['tower_liftdeck'],(0,0,1.5),I)]
r0=20+0.009*600
for i in range(6):
    a=math.radians(30+60*i); F2.append((D['tower_shoe'],(r0*math.cos(a),r0*math.sin(a),0),np.diag([r0/20]*3)))
for z0,sc in [(0,r0/20)]: F2.append((D['tower_bay'],(0,0,0),np.diag([sc,sc,sc])))
W.paste(render(F2,580,1000,.6,.3,5.5,(0,0,20)),(1100,0)); W.save(ROOT+'/docs/tower.png')
# the crook at the foot: the rail starting up the east face of the bottom bay, on its girder, with the sled
r0=20+0.009*18000; fx=r0*math.cos(math.pi/6)+16; Rm=np.array([[0,0,1.],[1,0,0],[0,1,0]])   # model y (along) up, model z (the ship's side) east
C=[(D['tower_bay'],(0,0,0),np.diag([r0/20]*3))]
for i in range(6): C.append((D['rail'],(fx,0,1.5+20+40*i),Rm)); C.append((D['crook_truss'],(fx,0,1.5+20+40*i),Rm))
C+=[(D['sled'],(fx+.02,0,34+3*i),Rm) for i in range(5)]+[(D['sled_plate'],(fx+.02,0,31.3),Rm)]
W=Image.new('RGB',(1680,900),(20,23,30)); W.paste(render(C,1680,900,-.6,.15,6,(fx-10,0,70)),(0,0)); W.save(ROOT+'/docs/crook.png'); print(round(time.time()-t0),'s')
