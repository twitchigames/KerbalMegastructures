"""The skyhook's hub and its claw: python3 tools/models/hook.py (builds only these two, plus docs/skyhook.png).
Metres, z up = away from the world, along the cable towards the hub; y = the way the hook is moving (prograde)."""
from shapes import *

def hook_hub():   # the station sits north and south of the reel, on its axle (x), leaving the orbit plane (y-z), where the cable sweeps round, clear. Origin at the middle of the reel
    b=B()
    Q=np.array([[0,0,1],[0,1,0],[-1,0,0]],float)                                                 # local z to x: along the axle
    for s_ in(-1,1):
        X=lambda x:s_*x
        b.at((X(3.6),0,0),Q if s_>0 else np.array([[0,0,-1],[0,1,0],[1,0,0]],float))
        b.drum(2.6,2.6,0,.8,'grey','metal',n=28)                                                  # bearing collar
        b.drum(2.2,2.2,.8,1.4,'metal','grey',n=24,caps=0)
        b.at()
        b.box((X(8.4),0,0),(8,6,6),'white',top='grey'); b.box((X(8.4),0,0),(1.2,6.06,6.06),'orange')    # core module
        b.box((X(8.4),3.04,1.2),(2.4,.06,1.2),'glow'); b.box((X(8.4),-3.04,-1.2),(2.4,.06,1.2),'glow')
        for z in(-1,1): b.box((X(9.2),0,z*4.6),(3.6,.15,3.2),'white',top='grey'); b.tube((X(9.2),0,z*3),(X(9.2),0,z*3.1),.3,'metal',6)   # radiators above and below
        for z in(-1.6,1.6):                                                                       # boost engines, firing back along the orbit
            b.at((X(7),-3,z),np.array([[1,0,0],[0,0,-1],[0,1,0]],float)); b.drum(.75,.75,-.6,0,'grey','dark',n=14,caps=2); b.drum(.4,.95,0,1.6,'dark','dark',n=16,caps=0); b.at()
        for y in(-1.2,1.2):                                                                       # truss out to the wings and the port
            for z in(-1.2,1.2): b.tube((X(12.4),y,z),(X(27),y,z),.15,'grey',6)
        for x in range(13,27,3):
            b.tube((X(x),-1.2,-1.2),(X(x),1.2,1.2),.08,'metal',6); b.tube((X(x),1.2,-1.2),(X(x),-1.2,1.2),.08,'metal',6)
        for k in range(3):                                                                         # solar wings along the orbit
            for y in(-1,1): b.box((X(20),y*(3+5.6*k),0),(6,5.4,.12),'foil',top='foil')
        b.tube((X(20),-19.6,0),(X(20),19.6,0),.12,'metal',6)
        b.box((X(28),0,0),(2,3,3),'white',top='grey')                                             # docking module and port at the end
        b.at((X(29),0,0),Q if s_>0 else np.array([[0,0,-1],[0,1,0],[1,0,0]],float)); b.drum(1.1,1.1,0,.5,'grey','dark',n=20); b.torus(1.0,.08,.5,'glow',24,6); b.at()
        b.box((X(28),1.55,1.1),(.3,.1,.3),'lamp'); b.box((X(28),-1.55,-1.1),(.3,.1,.3),'lamp')
    b.grp=2                                                                                       # the reel, turned to follow the cable round
    b.at((0,0,0),Q); b.drum(4.5,4.5,-3,3,'white','grey',n=40); b.side(4.56,4.56,-2.2,2.2,'cable',40)
    for z in(-2.5,2.5): b.side(4.62,4.62,z-.25,z+.25,'orange',40)
    b.at()
    b.box((0,0,-4.9),(1.6,1.6,1),'dark'); b.box((0,0,-5.5),(.8,.8,.4),'metal')                    # fairlead: where the cable leaves the reel, facing down at rest
    b.grp=1                                                                                       # the flames, while boosting
    for s_ in(-1,1):
        for z in(-1.6,1.6):
            b.at((s_*7,-3,z),np.array([[1,0,0],[0,0,-1],[0,1,0]],float)); b.drum(.9,.12,1.6,7,'glow','glow',n=14,caps=0); b.at()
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
    hb=hook_hub(); H=build(hb,1024,None,3.5,71); save('hook_hub',H,'Station',[],{1:('flame',(0,-6,0)),2:('reel',(0,0,0))})
    cb,mv=hook_claw(); C=build(cb,512,None,1.5,72); save('hook_claw',C,'Station',[],mv)
    W=Image.new('RGB',(1680,700),(20,23,30))
    W.paste(render([(H,(0,0,0),np.eye(3))],1100,700,.5,.35,13,(0,0,0)),(0,0))
    W.paste(render([(C,(0,0,0),np.eye(3))],580,700,.4,.15,60,(0,0,-3)),(1100,0))
    W.save(ROOT+'/docs/skyhook.png'); print('docs/skyhook.png')
