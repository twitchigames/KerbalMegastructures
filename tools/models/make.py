"""Regenerates every model, texture and preview picture: python3 tools/models/make.py"""
from shapes import *
import time; t0=time.time(); I=np.eye(3)
P=dict(massdriver=(driver(),1024),anchor=(anchor(),1024),counterweight=(counter(),1024),ringsegment=(segment(),1024),canister=(can(1.25,2.6),1024),canistersmall=(can(.625,1.4),512)); D={}
for i,(n,((b,c),S)) in enumerate(P.items()): D[n]=build(b,S,None,1.2,i+1); save(n,D[n],'Parts',c)
Q=dict(station_core=(core(),2048,.3),station_power=(power(),2048,.3),station_crew=(crew(),2048,.3),marker=(marker(),256,0),rail=(rail(),1024,None),mast=(mast(),512,None),sled=(sled(),512,None))
for i,(n,(b,S,g)) in enumerate(Q.items()): D[n]=build(b,S,-.5 if g is not None else None,3.5,i+20); save(n,D[n],'Station',[])
W=Image.new('RGB',(1680,480),(20,23,30))
for i,n in enumerate(P): W.paste(render([(D[n],(0,0,0),I)],280,480,.6,.35,62 if n!='canistersmall' else 110),(i*280,0))
W.save(ROOT+'/docs/parts.png')
W=Image.new('RGB',(1680,1100),(20,23,30))
for i,(n,s) in enumerate((('station_core',21),('station_power',14),('station_crew',21))): W.paste(render([(D[n],(0,0,0),I)],560,500,.7,.5,s,(0,0,4)),(i*560,0))
f=[]
for k in range(5):
    y=k*40; z=.0016*y*y; a=math.atan(.0032*y); f.append((D['rail'],(0,y,z),rx(a)))
    for j in range(1+k//2): f.append((D['mast'],(0,y,z-1.2-20*j*.9),np.diag([1+.25*j,1+.25*j,.9])))
f.append((D['sled'],(0,-8,.02),I)); f.append((D['massdriver'],(0,-8,3.0),rx(-math.pi/2)))
W.paste(render(f,1100,600,1.15,.3,6.5,(0,70,2)),(0,500)); W.paste(render(f,580,600,.75,.45,26,(0,-6,1)),(1100,500)); W.save(ROOT+'/docs/station.png'); print(round(time.time()-t0),'s')
