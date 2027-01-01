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
    b.at((0,0,0),Q); b.drum(1.1,1.1,-5.2,5.2,'dark','dark',n=24); b.at()                          # the axle, through the reel to both halves
    for s_ in(-1,1): b.at((s_*3.2,0,0),Q); b.drum(1.6,1.6,-.25,.25,'grey','metal',n=24); b.at()     # hub plates where the reel meets the axle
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

ARM=6.0; HALF=2.5   # the yoke is built with 6 m arms and a 5 m wide crown; the code stretches each a little to fit the ship
def hook_yoke():   # the trunnion yoke at the tip. Origin at the pivot, where its pins grip the ship (at its centre of mass); the pins run along x (the hook's turning axis), up the cable is z.
    # Parts the code places separately: each arm (pin end at z=0, crown end at z=ARM, stretched along its length only),
    # each pin (never stretched), the crown bar (stretched across only) and the cable socket.
    b=B(); b.box((0,0,0),(.02,.02,.02),'dark')                     # the root holds nothing visible
    Rin=lambda s_: np.array([[0,0,1],[0,1,0],[-1,0,0]],float) if s_<0 else np.array([[0,0,-1],[0,1,0],[1,0,0]],float)   # local z to the middle
    moving={}
    for g,(name,s_) in enumerate((('arm_l',-1),('arm_r',1)),1):
        b.grp=g
        b.box((0,0,ARM/2+.2),(.36,.9,ARM-.4),'orange'); b.box((0,0,ARM/2+.2),(.38,.45,ARM-.38),'white')
        for z in(1.2,ARM-1):  b.box((0,0,z),(.42,1.0,.25),'grey')
        moving[g]=(name,(0,0,0))
    for g,(name,s_) in enumerate((('pin_l',-1),('pin_r',1)),3):
        b.grp=g
        b.at((0,0,0),Rin(s_)); b.drum(.6,.6,-.25,.15,'grey','metal',n=24); b.drum(.34,.34,.15,.45,'metal','dark',n=16); b.torus(.56,.05,-.25,'glow',24,6); b.at()
        moving[g]=(name,(0,0,0))
    for g,(name,s_) in enumerate((('rod_l',-1),('rod_r',1)),7):     # the locking rods: run in from each pin to the middle, into the ship. 1 m long, stretched along x by the code.
        b.grp=g; x0=-s_*.45; x1=-s_*1.45
        b.tube((x0,0,0),(x1,0,0),.15,'metal',12); b.tube((x1+s_*.08,0,0),(x1,0,0),.19,'glow',12)
        moving[g]=(name,(x0,0,0))
    b.grp=5                                                          # the crown bar
    b.tube((-HALF-.3,0,0),(HALF+.3,0,0),.3,'grey',12); b.box((0,0,0),(HALF*2,.34,.14),'orange')
    for x in(-HALF,HALF): b.box((x,0,0),(.6,.7,.7),'grey')
    moving[5]=('crown',(0,0,0))
    b.grp=6                                                          # the cable socket on the crown
    b.drum(.6,.6,0,.5,'dark','grey',n=20); b.drum(.3,.3,.5,1.2,'metal','grey',n=14,caps=1); b.torus(.62,.06,.25,'glow',20,6)
    moving[6]=('socket',(0,0,0))
    b.grp=0
    return b,moving

def yoke_preview(half=1.8,length=4):   # the yoke as it looks round a 3.6 m wide ship, for docs/skyhook.png
    b=B(); Rx=np.array([[0,0,1],[0,1,0],[-1,0,0]],float)
    for s_ in(-1,1):
        x=s_*half
        b.box((x,0,length*.55),(.32,.9,length*.9),'orange'); b.box((x,0,length*.55),(.34,.5,length*.92),'white')
        b.at((x,0,0),Rx if s_<0 else np.array([[0,0,-1],[0,1,0],[1,0,0]],float)); b.drum(.55,.55,-.2,.2,'grey','metal',n=20); b.drum(.32,.32,.2,.5,'metal','dark',n=16); b.at()
    b.tube((-half,0,length),(half,0,length),.28,'grey',10); b.drum(.6,.6,length,length+.5,'dark','grey',n=20); b.drum(.3,.3,length+.5,length+1.2,'metal','grey',n=14,caps=1)
    b.drum(1.3,1.3,-2.5,1.5,'grey','dark',n=24); b.dome(1.3,1.5,1.4,'white')     # a stand-in ship, for scale
    return b

if __name__=='__main__':
    hb=hook_hub(); H=build(hb,1024,None,3.5,71); save('hook_hub',H,'Station',[],{1:('flame',(0,-6,0)),2:('reel',(0,0,0))})
    yb,mv=hook_yoke(); Y=build(yb,256,None,1.5,72); save('hook_yoke',Y,'Station',[],mv)
    C=build(yoke_preview(),512,None,1.5,73)
    W=Image.new('RGB',(1680,700),(20,23,30))
    W.paste(render([(H,(0,0,0),np.eye(3))],1100,700,.5,.35,13,(0,0,0)),(0,0))
    W.paste(render([(C,(0,0,0),np.eye(3))],580,700,.5,.2,55,(0,0,1.5)),(1100,0))
    W.save(ROOT+'/docs/skyhook.png'); print('docs/skyhook.png')
