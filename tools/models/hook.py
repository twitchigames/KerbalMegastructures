"""The skyhook's hub and its claw: python3 tools/models/hook.py (builds only these two, plus docs/skyhook.png).
Metres, z up = away from the world, along the cable towards the hub; y = the way the hook is moving (prograde)."""
from shapes import *

def hook_hub():   # a working station. Origin where the cable leaves its underside
    b=B()
    b.drum(.9,.9,-1.6,0,'metal','dark',n=20,caps=2); b.torus(1.0,.1,-1.6,'glow',28,6)          # the cable socket
    Q=np.array([[0,0,1],[0,1,0],[-1,0,0]],float)                                                 # the reel turns about x
    b.at((0,0,5.5),Q); b.drum(4.5,4.5,-5,5,'white','grey',n=36); b.side(4.56,4.56,-3.6,3.6,'cable',36)
    for z in(-3.9,3.9): b.side(4.6,4.6,z-.3,z+.3,'orange',36)
    b.at()
    for x in(-5.6,5.6): b.box((x,0,5.5),(1.2,3,11),'grey')                                       # reel cheeks
    b.box((0,0,12.6),(7,11,4),'white',top='grey'); b.box((0,0,12.6),(7.06,1.2,4.06),'orange')     # core module
    b.box((3.52,2.5,13),(.06,1.6,1.2),'glow'); b.box((-3.52,-2.5,13),(.06,1.6,1.2),'glow')
    b.drum(1.6,1.2,14.6,16.2,'white','dark',n=20,caps=1); b.drum(.25,.25,16.2,17.6,'metal','lamp',n=10,caps=1)
    for x in(-1.4,1.4):                                                                           # the spine truss, fore and aft
        for z in(11.2,14):
            b.tube((x,-30,z),(x,30,z),.18,'grey',6)
    for y in range(-30,31,5):
        b.tube((-1.4,y,11.2),(1.4,y,14),.1,'metal',6); b.tube((1.4,y,11.2),(-1.4,y,14),.1,'metal',6)
        b.tube((-1.4,y,11.2),(1.4,y,11.2),.1,'metal',6); b.tube((-1.4,y,14),(1.4,y,14),.1,'metal',6)
    for y in(-22,22):                                                                             # solar wings
        b.tube((-1.4,y,12.6),(-26,y,12.6),.16,'metal',6); b.tube((1.4,y,12.6),(26,y,12.6),.16,'metal',6)
        for s in(-1,1):
            for k in range(3): b.box((s*(5+7.2*k),y,12.6),(7,8,.12),'foil',top='foil')
    for s in(-1,1): b.box((0,s*12,19),(.15,7,9),'white',top='grey'); b.tube((0,s*12,14),(0,s*12,14.6),.3,'metal',6)   # radiators
    b.box((0,27,12.6),(4,4,4),'white',top='grey'); b.box((0,29.1,12.6),(1.6,.2,1.6),'dark')       # forward docking module
    Ry=np.array([[1,0,0],[0,0,-1],[0,1,0]],float)                                                 # aft engines: local z to -y
    for x in(-1.8,1.8):
        b.at((x,-30.5,12.6),Ry); b.drum(.9,.9,-1,0,'grey','dark',n=16,caps=2); b.drum(.5,1.15,0,2.2,'dark','dark',n=20,caps=0); b.at()
    b.grp=1                                                                                       # the flames, shown while boosting
    for x in(-1.8,1.8):
        b.at((x,-30.5,12.6),Ry); b.drum(1.05,.15,2.2,9,'glow','glow',n=16,caps=0); b.at()
    b.grp=0
    return b

FINGERS=3
def claw_points(i):
    a=2*math.pi*i/FINGERS; c,s=math.cos(a),math.sin(a)
    return a,(1.3*c,1.3*s,-2.3),(2.9*c,2.9*s,-3.7),(2.5*c,2.5*s,-6.0)

def hook_claw():   # the grapple at the tip. Origin at the top of the cable socket; the head hangs below, three jointed fingers below that
    b=B()
    b.drum(.35,.35,-.7,0,'metal','grey',n=14,caps=1); b.torus(.45,.08,-.7,'dark',20,6)
    b.drum(1.45,1.45,-2.4,-.7,'orange','dark',n=30); b.side(1.47,1.47,-1.3,-1.0,'white',30); b.drum(1.45,1.1,-.7,-.4,'white','grey',n=30,caps=1)
    b.torus(1.15,.08,-2.42,'glow',36,6); b.disc(1.1,-2.42,'dark',False,30)
    for k in range(FINGERS):
        a=2*math.pi*(k+.5)/FINGERS; b.box((1.47*math.cos(a),1.47*math.sin(a),-1.6),(.08,.4,.3),'lamp',a)
    moving={}
    for i in range(FINGERS):
        a,K,J,T=claw_points(i); c,s=math.cos(a),math.sin(a); t=np.array((-s,c,0.)); Kp,Jp,Tp=map(np.array,(K,J,T))
        b.grp=1+2*i                                                                                # upper finger
        b.tube(Kp-t*.32,Kp+t*.32,.28,'metal',10); b.tube(Kp,Jp,.24,'grey',8)
        b.tube(Kp+(0,0,.5)+np.array((c,s,0))*-.2,(Kp+Jp)/2+np.array((c,s,0))*.3,.09,'metal',6)    # the ram that drives it
        b.grp=2+2*i                                                                                # lower finger
        b.tube(Jp-t*.3,Jp+t*.3,.26,'metal',10); b.tube(Jp,Tp,.2,'grey',8); b.tube(Tp,Tp-np.array((c,s,0))*.5+(0,0,.1),.26,'dark',8)   # grip pad, facing in
        b.box(tuple((Jp+Tp)/2+np.array((c,s,0))*.21),(.05,.24,1.4),'orange',a)
        moving[1+2*i]=('finger%d_a'%i,K); moving[2+2*i]=('finger%d_b'%i,J)
    b.grp=0
    return b,moving

if __name__=='__main__':
    hb=hook_hub(); H=build(hb,1024,None,3.5,71); save('hook_hub',H,'Station',[],{1:('flame',(0,-32,12.6))})
    cb,mv=hook_claw(); C=build(cb,512,None,1.5,72); save('hook_claw',C,'Station',[],mv)
    W=Image.new('RGB',(1680,700),(20,23,30))
    W.paste(render([(H,(0,0,0),np.eye(3))],1100,700,.75,.32,11,(0,0,12)),(0,0))
    W.paste(render([(C,(0,0,0),np.eye(3))],580,700,.4,.15,60,(0,0,-3)),(1100,0))
    W.save(ROOT+'/docs/skyhook.png'); print('docs/skyhook.png')
