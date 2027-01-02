"""The shape of every part and building. Metres, z up."""
from texturing import *
ring=lambda n,off=0:[off+2*math.pi*i/n for i in range(n)]; R=1.875; cs=lambda a,r=1:(r*math.cos(a),r*math.sin(a))
def driver():
    b=B(); b.drum(R,R,-3,-2.75,'metal','dark'); b.side(R*.985,R*.985,-2.75,-2.5,'hazard'); b.drum(R,R*.9,-2.5,-1.5,'white','dark',caps=1)
    for a in ring(4,math.pi/4): c,s=cs(a); b.box((1.62,0,.65),(.22,.34,4.3),'grey',a); b.box((1.66,0,-.95),(.42,.72,1.1),'dark',a); b.box((1.89,0,-.95),(.06,.5,.8),'grille',a)
    for k in range(5): b.torus(1.42,.15,-.9+k*.85,'copper'); b.side(1.62,1.62,-.98+k*.85,-.82+k*.85,'dark',32); b.disc(1.62,-.82+k*.85,'dark',True,32,1.42); b.disc(1.62,-.98+k*.85,'dark',False,32,1.42)
    b.torus(1.42,.09,2.78,'glow'); b.drum(1.05,1.0,-1.5,-1.3,'metal','glow',caps=1); b.side(1.75,1.75,2.7,3,'white'); b.side(1.55,1.55,2.7,3,'dark',24); b.disc(1.75,3,'white',True,24,1.55); b.disc(1.75,2.7,'dark',False,24,1.55)
    return b,[(R,-3,-1.5),(1.75,-1.5,3)]
def anchor():
    b=B(); b.drum(R,R,-2,-1.75,'metal','dark'); b.side(R*.985,R*.985,-1.75,-1.55,'hazard'); b.drum(R,1.25,-1.55,-.3,'white','dark',caps=1)
    for a in ring(6): b.tube((*cs(a,R*.95),-1.55),(*cs(a,.62),1.15),.075,'orange'); b.box((1.66,0,-1.3),(.34,.46,.42),'dark',a)
    b.torus(.98,.27,.05,'cable'); b.drum(.52,.44,-.3,1.25,'grey','dark'); b.torus(.56,.07,1.2,'glow',24); b.drum(.42,.12,1.25,2,'white','metal',caps=1)
    return b,[(R,-2,-1.0),(1.3,-1.0,.4),(.65,.4,2)]
def counter():
    b=B(); b.drum(R,R,-2.5,-2.1,'white','grey'); b.side(1.5,1.5,-2.1,1.5,'cable',32); b.drum(R,R,1.5,1.9,'white','grey')
    for z in(-1.3,-.3,.7): b.side(1.62,1.62,z-.07,z+.07,'metal',32); b.disc(1.62,z+.07,'metal',True,32,1.5); b.disc(1.62,z-.07,'metal',False,32,1.5)
    # 12 posts, 30 degrees apart and square to the part's axes, so radial parts placed with angle snap and 2, 3, 4, 6 or 12x symmetry land on them
    for a in ring(12): b.box((1.72,0,-.3),(.16,.2,3.6),'orange',a)
    b.drum(1.3,1.1,1.9,2.3,'foil','dark',caps=1); b.torus(1.1,.05,2.3,'glow',24); b.drum(1.0,.95,2.3,2.5,'grey','dark',caps=1)
    return b,[(R,-2.5,1.9),(1.3,1.9,2.5)]
def segment():
    b=B(); r=1.68; A=ring(6,math.pi/6); Z=[-3.25,-1.08,1.08,3.25]
    for z in(-3.5,3.25): b.drum(R,R,z,z+.25,'white','grey',n=6,rot=math.pi/6,flat=True)
    for i,a in enumerate(A):
        P=lambda k,z:(*cs(A[k%6],r),z); b.tube(P(i,-3.25),P(i,3.25),.1,'grey')
        for j in range(3): b.tube(P(i,Z[j]),P(i+1,Z[j+1]),.045,'metal',6)
        for z in Z[1:3]: b.tube(P(i,z),P(i+1,z),.06,'metal',6)
        m=a+math.pi/6
        if i%2==0: b.box((1.36,0,0),(.08,1.3,6.3),'solar',m)
        else: b.box((1.36,0,0),(.3,.55,6.4),'copper',m); b.box((1.56,0,0),(.12,.3,6.4),'dark',m)
    b.side(.75,.75,-3.25,3.25,'foil',16)
    for z in(-2.2,0,2.2): b.torus(.8,.12,z,'glow',24)
    return b,[(R,-3.5,3.5)]
def can(r,h,seed=0):
    b=B(); e=h/2; b.drum(r*.96,r,-e,-e+.12,'metal','grey',caps=2); b.side(r,r,-e+.12,-e+.3,'grey'); b.side(r*.97,r*.97,-e+.3,e-.3,'white'); b.side(r,r,e-.3,e-.12,'grey'); b.drum(r,r*.96,e-.12,e,'metal','grey',caps=1)
    b.disc(r,-e+.3,'grey',True,24,r*.97); b.disc(r,e-.3,'grey',False,24,r*.97); b.side(r*.985,r*.985,-.09,.09,'orange')
    for a in ring(4,math.pi/4): b.box((r*.985,0,0),(r*.09,r*.2,h-.6),'dark',a)
    for a in ring(4): b.box((r*.98,0,0),(r*.08,r*.55,h*.42),'grey',a); b.box((r*1.02,0,h*.1),(r*.03,r*.3,.05),'metal',a)
    return b,[(r,-e,e+.16)]
def skirt(b,x,y,w,l): b.box((x,y,-.5),(w,l,1.6),'concrete',top='concrete',skip='-z')   # footings go underneath
def core():
    b=B(); skirt(b,0,0,24,20); b.drum(6.2,6.0,.3,1,'grey',caps=0,n=32); b.side(6,6,1,4.4,'window',32); b.side(6.2,6.2,4.4,4.8,'orange',32); b.disc(6.2,4.4,'grey',False,32,6); b.dome(6.2,4.8,2.6,'white',32); b.drum(1.6,1.5,7.1,7.9,'grey','dark',n=16,caps=1); b.torus(1.5,.09,7.9,'glow',24)
    b.box((8.6,0,1.8),(6,3.4,3),'white',top='grey'); b.box((11.65,0,1.55),(.25,2.4,2.4),'hazard'); b.box((11.75,0,1.45),(.2,1.8,2.1),'dark')
    b.box((-7.6,5.6,1.5),(5,5,2.4),'grey',top='grille'); b.box((-7.6,5.6,6.2),(3.2,3.2,7),'white'); b.box((-7.6,5.6,10.6),(4.8,4.8,.3),'dark'); b.box((-7.6,5.6,11.7),(4.4,4.4,1.9),'window'); b.box((-7.6,5.6,12.8),(4.9,4.9,.3),'orange'); b.tube((-7.6,5.6,12.9),(-7.6,5.6,18),.09,'metal'); b.box((-7.6,5.6,18.1),(.3,.3,.3),'red'); b.tube((-8.8,6.6,12.9),(-8.8,6.6,15.5),.05,'metal')
    b.box((-7.5,-5.5,1.3),(6,4,2),'white',top='radiator'); b.box((4,-8,1.1),(3.2,2.2,1.6),'orange'); b.box((7.6,-7.6,1.1),(2.2,2.2,1.6),'grey')
    for y in(-9,9):
        for x in(-10,0,10): b.box((x,y,.65),(.35,.35,.7),'dark'); b.box((x,y,1.08),(.4,.4,.16),'lamp')
    return b
def power():
    b=B(); skirt(b,0,0,40,26); b.drum(4,4,.3,5.5,'white','grey',n=32,caps=1,c=(-13,0)); b.side(4.15,4.15,2.6,3.1,'hazard',32,(-13,0)); b.dome(3.2,5.5,1.8,'foil',24,5,(-13,0)); b.torus(3,.12,0,'glow') if 0 else None
    for i in range(4): b.box((-5.5+i*3,-8,1.9),(2.2,4.6,3.2),'dark',top='grille'); b.box((-5.5+i*3,-10.4,1.9),(1.5,.25,2.2),'copper'); b.box((-5.5+i*3,-5.6,3.1),(1.4,.12,.18),'glow')
    for i in range(3):
        x=-3+i*8; b.tube((x,5,.3),(x,5,4.2),.2,'metal'); b.at((x,5,4.6),rx(-.5)); b.box((0,0,0),(7.2,9,.16),'solar',skip=''); b.box((0,0,-.18),(7.2,.4,.2),'metal'); b.at()
    for i in range(5): b.box((8+i*2.1,-8.5,3),(.18,5.5,5.2),'radiator')
    b.box((12.2,-8.5,.7),(10.4,1.2,.8),'grey'); b.tube((-9,-3,.8),(8,-3,.8),.28,'orange',10); b.tube((-9,-3.8,.8),(8,-3.8,.8),.28,'grey',10)
    for x in(-19,19): b.box((x,-12,.65),(.35,.35,.7),'dark'); b.box((x,-12,1.08),(.4,.4,.16),'lamp')
    return b
def crew():
    b=B(); skirt(b,0,0,26,18); Q=np.array([[0,0,1],[1,0,0],[0,1,0]],float)
    for y in(-4.2,4.2):
        b.at((0,y,3),Q); b.side(2.2,2.2,-8,8,'white',24); 
        for z in(-8.1,-2.7,2.7,7.7): b.side(2.32,2.32,z,z+.4,'orange' if abs(z)>7 else 'grey',24); b.disc(2.32,z+.4,'grey',True,24,2.1); b.disc(2.32,z,'grey',False,24,2.1)
        b.disc(2.2,8,'grey'); b.disc(2.2,-8,'grey',False); b.drum(1.1,1.1,8,8.5,'metal','dark',n=20,caps=1); b.at()
        for s in(-1,1): b.box((0,y+s*2.12,3.5),(14.5,.22,1),'window')
        for x in(-6,0,6): b.box((x,y,.7),(1.2,3.2,1),'dark')
    b.box((0,0,2.6),(3.4,4.6,2.6),'white',top='grey'); b.box((0,0,4.6),(2,2,1.4),'grey',top='solar'); b.tube((0,0,5.2),(0,0,10),.07,'metal'); b.at((1.2,0,9.2)); b.box((0,0,0),(2.4,.06,1.5),'orange'); b.at()
    b.box((10.6,0,1.2),(3,5,1.8),'foil'); b.box((-10.8,0,1.1),(2.4,3,1.6),'white',top='radiator')
    for x in(-11,11):
        for y in(-8,8): b.box((x,y,.65),(.35,.35,.7),'dark'); b.box((x,y,1.08),(.4,.4,.16),'lamp')
    return b
def marker():
    b=B(); b.drum(.9,.7,-1.5,.25,'concrete','grey',n=12,caps=1); b.tube((0,0,.2),(0,0,5),.07,'metal'); b.box((.75,0,4.3),(1.4,.05,.9),'orange'); b.drum(.16,.16,5,5.3,'lamp','lamp',n=10,caps=1)
    for a in ring(3): b.tube((*cs(a,.65),.2),(0,0,2.2),.04,'grey',6)
    return b
def rail():   # 40 m along +y, running surface at z = 0
    b=B()
    for x in(-1.6,1.6): b.box((x,0,-.18),(.5,40.1,.36),'metal'); b.box((x,0,-.75),(.28,40.1,.8),'white'); b.box((x*1.1,0,-.62),(.06,40.1,.14),'glow',skip='+z-z')
    b.box((0,0,-.55),(1.6,40.1,.25),'copper'); b.box((0,0,-.4),(.18,40.1,.06),'glow',skip='-z')
    for i in range(5): y=-16+i*8; b.box((0,y,-.85),(4.4,.6,.35),'grey')
    for y in(-10,10):
        for s in(-1,1): b.at((0,y,0),rz(0 if s>0 else math.pi)); b.box((3.1,0,-.8),(4,1,.5),'white'); b.box((5.3,0,.9),(.8,1.2,4),'white'); b.box((4.85,0,1.1),(.14,.8,3.2),'copper'); b.box((5.3,0,3),(.9,1.3,.25),'orange'); b.box((5.3,.62,1.2),(.2,.06,2),'glow') ; b.box((5.3,-.62,1.2),(.2,.06,2),'glow'); b.at()
    return b
def mast():   # hangs from z = 0 down to -20
    b=B(); w=1.5; C=[(w,w),(-w,w),(-w,-w),(w,-w)]; Z=[0,-5,-10,-15,-20]
    for i,(x,y) in enumerate(C):
        b.box((x,y,-10),(.34,.34,20),'grey',skip='+z-z'); X,Y=C[(i+1)%4]
        for j in range(4): b.tube((x,y,Z[j+1]),(X,Y,Z[j]),.07,'metal',5); b.tube((x,y,Z[j]-.2),(X,Y,Z[j]-.2),.09,'metal',5)
    b.box((0,0,-.15),(4,4,.3),'dark'); return b
def sled():   # one 3 m piece; deck top at 0.7, saddle blocks up to 1.2
    b=B(); b.box((0,0,.45),(3.6,2.94,.5),'white',top='grey')
    for x in(-1.6,1.6): b.box((x,0,.05),(.8,1.6,.5),'dark'); b.box((x*1.14,0,.45),(.06,2.6,.14),'glow')
    for s in(-1,1): b.box((s*1.35,0,.95),(.7,.9,.5),'orange'); b.box((s*.98,0,1.0),(.06,.7,.4),'dark')
    return b
def sled_plate():   # blast plate, faces the engines (+y side)
    b=B(); b.box((0,-.3,.45),(3.6,1.6,.5),'white',top='grey'); b.at((0,-.55,1.9),rx(.22)); b.box((0,0,0),(3.4,.3,3),'hazard'); b.box((0,.18,0),(3,.08,2.6),'dark'); b.at()
    for x in(-1.2,1.2): b.tube((x,-1.0,.7),(x,-.85,2.6),.09,'metal')
    return b
def arc(b,r,y0,y1,z,mat,inward,n=20):   # half pipe along y
    k=-1 if inward else 1
    b.grid(lambda u,v:((r*math.cos(math.pi*u),y0+(y1-y0)*v,z+r*math.sin(math.pi*u)),(k*math.cos(math.pi*u),0,k*math.sin(math.pi*u))),n,1,math.pi*r,y1-y0,mat)
def hall():   # launch hall, 90 m along y, centred. Rail surface is z = 0
    b=B(); W,H,L=8.6,2.6,45.
    b.box((0,0,-1.65),(22,90,.7),'concrete',top='concrete')
    for s in(-1,1): b.at((0,0,0),rz(0 if s>0 else math.pi)); b.box((W+.45,0,(H-1.3)/2),(.9,90,H+1.3),'white',skip='+z-z'); b.box((W+1.6,0,-.3),(1.6,90,2),'concrete'); b.box((W-.08,0,1.6),(.12,86,.22),'glow'); b.box((W-.1,0,.1),(.16,86,.7),'hazard'); b.at()
    arc(b,W+.9,-L,L,H,'white',False); arc(b,W,-L,L,H,'grey',True)
    for y in range(-40,45,10): b.at((0,y,0)); arc(b,W+1.25,-.5,.5,H,'grey',False); arc(b,W-.25,-.35,.35,H,'orange' if y%20==0 else 'dark',True); b.at()
    for x in(-3,3): b.box((x,0,H+W*.93-.35),(.5,80,.18),'lamp')
    # back wall, seen from both sides
    for y,ny in((-L,-1),(-L+.6,1)):
        A=[math.pi*i/20 for i in range(21)]; P=[((W+.9)*math.cos(a),y,H+(W+.9)*math.sin(a)) for a in A]+[(-(W+.9),y,-1.3),(W+.9,y,-1.3)]; w,h=2*(W+.9),H+W+2.2
        uv=[(p[0]/w+.5 if ny<0 else .5-p[0]/w,(p[2]+1.3)/h) for p in P]; b.add([P],[[(0,ny,0)]*len(P)],w,h,'white',None,uv,[(0,i,i+1) for i in range(1,len(P)-1)])
    b.box((0,-L+.75,7.6),(8,.3,1.5),'window'); b.box((0,-L-.2,4),(5,.5,6),'grille')
    # portal frame around the doors
    for s in(-1,1): b.box((s*(W+2.9),L+.2,5),(4,2.4,13.4),'white'); b.box((s*(W+2.9),L+1.45,5),(2.6,.12,10),'hazard'); b.box((s*(W+.75),L+1.45,5),(.25,.12,11),'glow')
    b.box((0,L+.2,12.9),(W*2+9.8,2.4,2.6),'white'); b.box((0,L+1.45,12.9),(W*2,.12,1.1),'orange'); b.box((0,L+1.52,11.75),(W*2,.1,.2),'glow')
    for s in(-1,1): b.drum(.45,.4,14.2,15,'lamp','lamp',n=12,c=(s*(W+2.9),L+.2),caps=1)
    return b
def door():   # one leaf, hinge line at x = 0, slides towards +x
    b=B(); b.box((4.35,0,5.1),(8.7,.5,13),'grey'); b.box((4.35,.3,3.2),(8.7,.12,1.2),'hazard'); b.box((4.35,-.3,3.2),(8.7,.12,1.2),'hazard')
    for z in(-.6,7,10.8): b.box((4.35,0,z),(8.7,.8,.5),'dark')
    for y in(-.31,.31): b.box((4.35,y,8.9),(5.5,.1,.9),'window')
    b.box((.12,0,5.1),(.24,.7,13),'orange'); return b
def footing(): b=B(); b.box((0,0,-2.5),(10,10,5),'concrete',skip='-z'); return b

def scanner():   # bolts on at x = 0 and sticks out towards -x; the dish spins about x
    b=B(); b.box((-.03,0,0),(.06,.62,.72),'metal'); b.box((-.15,0,0),(.2,.5,.6),'white'); b.box((-.15,.27,-.02),(.14,.05,.42),'grille'); b.box((-.15,-.27,-.02),(.14,.05,.42),'grille')
    b.box((-.15,0,.33),(.12,.3,.06),'orange'); b.box((-.255,.17,.22),(.02,.08,.05),'glow'); b.box((-.255,.17,.12),(.02,.08,.05),'lamp')
    Q=np.array([[0,0,-1],[0,1,0],[1,0,0]],float)   # local z -> -x
    b.at((-.25,0,0),Q); b.drum(.11,.09,0,.08,'dark','metal',n=20,caps=1); b.at()
    b.grp=1; b.at((-.34,0,0),Q); b.drum(.05,.05,-.02,.05,'metal','metal',n=14); b.drum(.10,.30,.05,.13,'white','dark',n=28,caps=0); b.side(.29,.09,.128,.06,'grey',28); b.torus(.30,.018,.13,'orange',28,8); b.tube((0,0,.05),(0,0,.24),.018,'metal'); b.drum(.035,.02,.24,.28,'glow','glow',n=12)
    for s in(-1,1): b.box((0,s*.40,.09),(.16,.22,.05),'foil'); b.box((0,s*.30,.07),(.05,.1,.03),'metal')
    b.grp=0; b.at(); return b,[(.27,-.33,.33,-.2)]

# ---- space elevator base. Origin on the garage floor, x east, y north, z up ----
def elev_anchor():   # the pad and the two anchor blocks the cable ribbons are tied to, 8 m either side of centre
    b=B(); skirt(b,0,0,36,36)
    b.disc(5,.31,'dark',True,32); b.torus(5,.12,.31,'orange',48,6)
    for s in(-1,1):
        x=s*8; b.box((x,0,.9),(4.4,6,1.2),'concrete',top='hazard'); b.drum(1.1,1.0,1.5,2.6,'metal','dark',c=(x,0),caps=1)
        b.at((x,0,0)); b.torus(1.15,.12,1.6,'orange',24,8); b.at(); b.box((x,0,3.1),(.7,.25,1.1),'cable')
        for y in(-2.4,2.4): b.box((x,y,1.7),(3.4,.5,.4),'grey')
        b.box((s*17.75,0,.6),(.5,36,.6),'hazard'); b.box((0,s*17.75,.6),(35,.5,.6),'hazard')
    for x in(-16,16):
        for y in(-16,16): b.box((x,y,.95),(.35,.35,1.3),'dark'); b.box((x,y,1.65),(.45,.45,.18),'lamp')
    return b
def elev_garage():   # 30 m square, roof at 24 m with a 20 by 14 m opening the climber goes through
    b=B(); W=15.; H=24.; t=.8
    for s in(-1,1):
        b.box((s*(W-t/2),0,H/2+.3),(t,2*W,H-.6),'white',skip='-z'); b.box((0,s*(W-t/2),H/2+.3),(2*W-2*t,t,H-.6),'white',skip='-z')
        b.box((s*(W+.03),0,2.2),(.06,2*W,.7),'hazard'); b.box((0,s*(W+.03),2.2),(2*W,.06,.7),'hazard')
        b.box((s*(W+.04),0,H-1.4),(.06,2*W,.35),'glow'); b.box((0,s*(W+.04),H-1.4),(2*W,.06,.35),'glow')
        for y in(-10,0,10): b.box((s*(W+.25),y,H/2),(.5,1,H),'grey')
    b.box((W+.1,0,8),(.12,14,15),'grey'); b.box((W+.18,0,15.7),(.06,14.4,.5),'hazard'); b.box((W+.18,0,8),(.05,.25,15),'dark')
    th=.6; z=H+th/2
    for s in(-1,1):
        b.box((s*12.5,0,z),(5,30,th),'grey',top='grille'); b.box((0,s*11.1,z),(20,7.8,th),'grey',top='solar')
        b.box((s*10.3,0,H+th+.15),(.3,30,.3),'metal'); b.box((s*10.06,0,H+th+.02),(.1,14.4,.06),'hazard')
        for y in(-1.8,1.8): b.box((s*8,y,H/2+.3),(.4,.4,H-.6),'metal')
        b.box((s*(8-1.4),0,H/2),(.06,1.2,H-3),'glow')
        b.box((s*13.5,0,H-2),(1.6,26,.5),'dark')
        for y in(-13,13): b.drum(.35,.3,H+th,H+th+.5,'lamp','lamp',n=10,c=(s*14,y),caps=1)
    b.box((0,0,H-2.5),(20,1.2,1.2),'orange')
    return b
def elev_roof():   # one roof leaf, 20.4 by 7.2 m, sitting on the roof rails; its inner edge is at -y
    b=B(); b.box((0,0,1.0),(20.4,7.2,.5),'grey',top='white'); b.box((0,-3.48,1.27),(20.4,.3,.05),'hazard')
    for x in(-6,0,6): b.box((x,.2,1.33),(.4,6.6,.2),'dark')
    for s in(-1,1): b.box((s*10.3,0,.82),(.5,6.8,.3),'metal')
    return b
def climber():   # deck top at z = 0; the towers at x = +-8 grip the two ribbons
    b=B(); b.box((0,0,-.45),(14,10,.9),'white',top='grey'); b.disc(4.2,.01,'dark',True,32); b.torus(4.2,.08,.02,'orange',48,6)
    for s in(-1,1):
        x=s*8; b.box((x,0,2.5),(3,3,7),'orange'); b.box((x-s*1.52,0,2.5),(.06,1.6,5.6),'glow'); b.box((x,0,6.3),(3.4,3.4,.6),'white',top='grey')
        for zz in(-.7,5.4): b.at((x,0,zz)); b.torus(1.25,.28,0,'dark',24,8); b.at()
        b.box((x+s*1.55,0,2.5),(.1,2.2,4),'grille')
        b.tube((s*6.4,-4.8,0),(s*6.4,4.8,0),.07,'metal',6)
    for y in(-4.85,4.85):
        b.tube((-6.4,y,1.1),(6.4,y,1.1),.06,'metal',6)
        for x in(-6.4,-2,2,6.4): b.tube((x,y,0),(x,y,1.1),.05,'metal',6)
    for s in(-1,1): b.tube((-6,s*4,-.9),(6,-s*4,-.9),.12,'grey',8)
    return b
def elev_top():   # the top terminal in stationary orbit. Underside at z = 0; the ribbons run up through sleeves at x = +-8
    b=B(); b.box((0,0,1),(40,24,2),'white',top='grey')
    for y in(-11.9,11.9): b.box((0,y,1),(40,.25,1.6),'hazard')
    for s in(-1,1):
        x=s*8; b.box((x,0,22),(3.4,3.4,40),'orange'); b.box((x-s*1.72,0,22),(.06,1.6,36),'glow'); b.box((x,0,42.3),(4,4,.6),'white',top='grey')
        b.drum(.3,.3,42.6,43.4,'metal','lamp',n=10,c=(x,0),caps=1)
        for yy in(-1.4,1.4): b.tube((x,yy,0),(x,yy,-16),.18,'metal',8)       # guide rails the climber's towers slide up into
        b.at((x,0,-16)); b.torus(2.2,.25,0,'orange',24,8); b.at()
        b.at((x,0,-6)); b.torus(1.9,.18,0,'dark',24,8); b.at()
    b.drum(7,7,2,22,'white','grey',n=32); b.side(7.05,7.05,11,13,'dark',32); b.torus(7.15,.12,12,'glow',48,6); b.drum(5,3,22,26,'white','dark',n=24,caps=1)
    b.torus(22,.6,12,'grey',64,8)
    for a in ring(8,math.pi/8): b.tube((7*math.cos(a),7*math.sin(a),12),(21.5*math.cos(a),21.5*math.sin(a),12),.3,'metal',8)
    for x,y in((-16,-10),(16,-10),(-16,10),(16,10)):
        b.drum(3,3,3,15,'white','grey',n=20,c=(x,y)); b.side(3.03,3.03,8.5,9.5,'orange',20,c=(x,y)); b.tube((x*.45,y*.6,9),(x,y,9),.5,'grey',8)
    for s in(-1,1):
        b.tube((s*7,0,30),(s*26,0,30),.25,'metal',8)
        for k in range(4): b.box((s*(30+14*k),0,30),(13,10,.2),'foil',top='dark')
    return b
def elev_tail():   # the weight at the very top of the cable, far above stationary orbit. The ribbons end in its underside, x = +-8
    b=B(); b.drum(14,14,0,22,'grey','dark',n=40); b.drum(14,10,22,26,'grey','dark',n=40,caps=1); b.drum(10,14,-4,0,'grey','dark',n=40,caps=2)
    for z in(4,11,18): b.side(14.05,14.05,z-.8,z+.8,'orange',40)
    for a in ring(12): b.box((14.1,0,11),(.3,1.2,20),'metal',a)
    for s in(-1,1): b.box((s*8,0,-8),(3.4,3.4,8),'orange'); b.drum(.3,.3,26,27,'metal','lamp',n=10,c=(s*6,0),caps=1)
    b.torus(10.2,.2,26,'glow',48,6)
    return b
K_BAY=1-0.009
def tower_bay():   # one bay of the space tower lattice: legs 20 m out at the bottom, 20 m tall, a scaled copy of the bay above
    b=B(); A=[math.radians(30+60*i) for i in range(6)]; r0,r1=20,20*K_BAY
    P=lambda a,r,z:(r*math.cos(a),r*math.sin(a),z)
    for i,a in enumerate(A):
        a2=A[(i+1)%6]
        b.tube(P(a,r0,0),P(a,r1,20),.9,'white',10)
        b.tube(P(a,r0,0),P(a2,r0,0),.45,'white',8)
        b.tube(P(a,r0,0),P(a2,r1,20),.3,'orange',6); b.tube(P(a2,r0,0),P(a,r1,20),.3,'orange',6)
        b.box(((r0+r1)/2,0,10),(2.1,2.1,1.2),'hazard',a)        # a marker band round each leg, halfway up
    return b
def tower_rail():  # the lift's four guide rails, 20 m of them, the same size all the way up
    b=B()
    for a in ring(4): x,y=7.4*math.cos(a),7.4*math.sin(a); b.tube((x,y,0),(x,y,20),.3,'metal',8); b.box((7.4*1.04,0,10),(.5,.5,1.2),'grey',a)
    return b
def tower_liftdeck():   # the lift platform: its top is the ship's floor, z = 0
    b=B(); b.drum(6.6,6.6,-1,0,'grey','grey',n=6,rot=math.pi/6); b.side(6.62,6.62,-.9,-.1,'orange',6,rot=math.pi/6)
    for a in ring(4): b.box((7,0,-.5),(.9,.9,1.6),'metal',a)
    return b
def tower_pad():   # the deck on top, its surface at z = 2, a square hole in the middle for the lift
    b=B()
    for c,sz in(((0,15.5,1),(48,17,2)),((0,-15.5,1),(48,17,2)),((15.5,0,1),(17,14,2)),((-15.5,0,1),(17,14,2))): b.box(c,sz,'grey',top='concrete')
    for c,sz in(((0,7.2,2.02),(14.8,.4,.05)),((0,-7.2,2.02),(14.8,.4,.05)),((7.2,0,2.02),(.4,14.8,.05)),((-7.2,0,2.02),(.4,14.8,.05))): b.box(c,sz,'hazard')
    for x in(-8.6,8.6):
        for y in(-8.6,8.6): b.box((x,y,6),(1.4,1.4,8),'orange',top='dark'); b.box((x*.93,y*.93,8.5),(1.6,1.6,.8),'metal')
    for x,y in((-23.4,0),(23.4,0)): b.box((x,y,2.5),(.15,48,1),'metal')
    for x,y in((0,-23.4),(0,23.4)): b.box((x,y,2.5),(48,.15,1),'metal')
    for x in(-23,23):
        for y in(-23,23): b.drum(.35,.35,2,3,'metal','lamp',n=8,c=(x,y),caps=1)
    b.tube((22,-22,2),(22,-22,14),.25,'metal',8); b.drum(.5,.5,14,15,'metal','lamp',n=10,c=(22,-22),caps=1)
    return b
def tower_foot():  # the lift house at the bottom: a platform at lift height (z = 1.5) inside low walls
    b=B(); b.drum(16,16,0,1.5,'concrete','concrete',n=6,rot=math.pi/6,flat=True)
    for i in range(6):
        a=math.radians(60*i); 
        if i==0: continue                                   # open to the east, where ships come in
        b.box((13.5,0,5),(1.2,13,7),'white',a,top='grey')
    for i in range(6):
        a=math.radians(30+60*i); b.box((15.6,0,5.5),(1.6,1.6,8),'orange',a,top='dark')
    for a in(math.radians(-30),math.radians(30)): b.drum(.3,.3,9.5,10.4,'metal','lamp',n=8,c=(15.6*math.cos(a),15.6*math.sin(a)),caps=1)
    b.box((14,0,.8),(4,10,.6),'hazard')
    return b
def tower_spoke():  # a ground beam 1 m long along x, stretched to reach from the lift house to a leg. Top at z = 0
    b=B(); b.box((.5,0,-1),(1,2.4,2),'grey',top='concrete'); b.box((.5,0,.02),(1,.5,.04),'orange'); return b
def crook_truss():   # 40 m of the crook's girder along y, centred: two top chords under the rail, a bottom chord 10 m down, white with orange bracing
    b=B(); T,Bz=-1.3,-10; X=3.2
    for x in(-X,X): b.tube((x,-20,T),(x,20,T),.42,'white',8)
    b.tube((0,-20,Bz),(0,20,Bz),.6,'white',10)
    for i in range(4):
        y0,y1=-20+i*10,-10+i*10
        b.tube((-X,y0,T),(X,y0,T),.22,'white',6)
        for x in(-X,X): b.tube((x,y0,T),(0,y1,Bz),.26,'orange',6); b.tube((0,y1,Bz),(x,y1,T),.26,'orange',6)
    for y in(-20,0): b.box((0,y,Bz),(1.8,1.2,1.8),'hazard')
    return b
def tower_shoe():   # the block each leg stands on; stacked down to the ground on a slope. Top at z = 0
    b=B(); b.box((0,0,-3),(8,8,6),'concrete'); b.box((0,0,-.6),(8.1,8.1,.5),'hazard'); return b
def port(b,e,big,glow):   # a Clamp-O-Tron style docking port on top of a cask at height e: size 1, or size 2 (Sr) when big
    k=2 if big else 1; t=e+.16*k
    b.drum(.6*k,.6*k,e,t-.04*k,'grey','grey',n=32,caps=0); b.drum(.6*k,.57*k,t-.04*k,t,'metal','metal',n=32,caps=0); b.disc(.57*k,t,'metal',True,32,.44*k)
    b.side(.44*k,.44*k,t,t-.06*k,'dark',32); b.disc(.44*k,t-.06*k,'dark',True,32,.2*k); b.drum(.2*k,.18*k,t-.06*k,t-.02*k,'grey','grey',n=20,caps=1); b.torus(.5*k,.022*k,t+.005,glow,40,6)
    for a in ring(3,math.pi/6): b.box((.52*k,0,t+.01),(.1*k,.06*k,.04*k),'hazard',a)
    for a in ring(8): b.box((.61*k,0,e+.06*k),(.04*k,.08*k,.1*k),'dark',a)
    return t
def cask(r=.625,e=1.2,big=False):   # cable casks, Mk1 1.25 m, Mk2 2.5 m, Mk3 3.75 m: a white can with the wound ribbon showing through three bands, and a docking port on top
    s=r/.625; b=B(); b.drum(r*.96,r,-e,-e+.1*s,'metal','grey',caps=2); b.side(r,r,-e+.1*s,e-.1*s,'white',28+4*int(s))
    for f in(-.52,.02,.55): z=f*e; b.side(r*1.006,r*1.006,z-.17*e,z+.17*e,'cable',28+4*int(s)); b.side(r*1.012,r*1.012,z-.2*e,z-.17*e,'grey',28+4*int(s)); b.side(r*1.012,r*1.012,z+.17*e,z+.2*e,'grey',28+4*int(s))
    b.side(r*1.01,r*1.01,-.82*e,-.75*e,'hazard',28+4*int(s))
    top=e
    if r>1.3: b.drum(r,1.3,e-.1*s,e+.35,'metal','grey',n=36,caps=0); b.disc(1.3,e+.35,'grey',True,36,1.2); top=e+.35     # Mk3: a shoulder up to the size 2 port
    else: b.drum(r,r*.96,e-.1*s,e,'metal','grey',caps=1)
    port(b,top,big,'glow')
    for a in ring(4,math.pi/4): b.box((r*1.01,0,0),(r*.06,r*.18,1.75*e),'orange',a)
    return b,[(r,-e,top)]
def magnetcask(r=.625,e=1.2,big=False):   # magnet casks, Mk1 to Mk3: a dark can of stacked magnet plates with violet glowing seams, orange braces, and a docking port on top
    s=r/.625; n=28+4*int(s); b=B(); b.drum(r*.96,r,-e,-e+.1*s,'metal','grey',caps=2); b.side(r,r,-e+.1*s,e-.1*s,'dark',n)
    for f in(-.65,-.325,0,.325,.65): z=f*e; b.side(r*1.008,r*1.008,z-.125*e,z+.125*e,'magnet',n); b.side(r*1.014,r*1.014,z+.125*e,z+.1625*e,'violet',n)
    b.side(r*1.01,r*1.01,-.9*e,-.83*e,'hazard',n); b.side(r*1.01,r*1.01,.83*e,.9*e,'hazard',n)
    top=e
    if r>1.3: b.drum(r,1.3,e-.1*s,e+.35,'metal','grey',n=36,caps=0); b.disc(1.3,e+.35,'grey',True,36,1.2); top=e+.35
    else: b.drum(r,r*.96,e-.1*s,e,'metal','grey',caps=1)
    port(b,top,big,'violet')
    for a in ring(4,math.pi/4): b.box((r*1.02,0,0),(r*.07,r*.16,1.75*e),'orange',a)
    return b,[(r,-e,top)]
def beacon():   # the counterweight slot beacon: a small white body with a glowing ring and lamps, easy to spot with the lights on
    b=B(); b.drum(.35,.35,-.3,.3,'white','grey',n=20,caps=3); b.torus(.42,.06,0,'glow',28,8); b.drum(.08,.08,.3,.6,'metal','lamp',n=10,caps=1); b.drum(.08,.08,-.6,-.3,'metal','lamp',n=10,caps=2)
    for a in ring(4): b.box((.36,0,0),(.04,.18,.5),'orange',a)
    return b,[(.42,-.6,.6)]
