import sys; sys.path.insert(0,__import__('os').path.join(__import__('os').path.dirname(__file__),'..'))
from shapes import *
from PIL import ImageDraw, ImageFont
I=np.eye(3); H=120   # the top 120 m of a 20 km tower, deck at z = H
def crook(b, x0, mats=('orange','metal')):
    # rail up the east face, curving out into a ramp tipped 30 degrees up at the end
    pts=[]
    for k in range(13): z=H*k/12-40; pts.append((x0+ (H-z)*0.03 if z<H else x0, z))
    for k in range(1,9): a=math.radians(90-60*k/8); r=40; pts.append((x0+r-r*math.sin(math.radians(90)-math.radians(90-60*k/8)+0) if False else x0+40*(1-math.cos(math.radians(60*k/8))), H+40*math.sin(math.radians(60*k/8))))
    for (x1,z1),(x2,z2) in zip(pts,pts[1:]):
        for y in(-1.6,1.6): b.tube((x1+1.2,y,z1),(x2+1.2,y,z2),.35,mats[0],8)
        a=math.atan2(z2-z1,x2-x1); b.at(((x1+x2)/2+.6,0,(z1+z2)/2),np.array([[math.cos(a),0,-math.sin(a)],[0,1,0],[math.sin(a),0,math.cos(a)]])); b.box((0,0,0),(1.2,4.4,.5),'metal'); b.at()
    for (x,z) in pts[:13:2]: b.tube((x0-8,0,z),(x+1,0,z),.4,'grey',8)
    return pts
def lattice():
    b=B(); A=[math.pi/3*i for i in range(6)]
    rr=lambda z: 26-6*z/H
    Z=list(range(-40,H+1,20))
    for i,a in enumerate(A):
        c,s=math.cos(a),math.sin(a); c2,s2=math.cos(A[(i+1)%6]),math.sin(A[(i+1)%6])
        b.tube((rr(-40)*c,rr(-40)*s,-40),(rr(H)*c,rr(H)*s,H),1.1,'white',10)
        for z0,z1 in zip(Z,Z[1:]):
            b.tube((rr(z0)*c,rr(z0)*s,z0),(rr(z1)*c2,rr(z1)*s2,z1),.35,'orange',6)
            b.tube((rr(z0)*c2,rr(z0)*s2,z0),(rr(z1)*c,rr(z1)*s,z1),.35,'orange',6)
            b.tube((rr(z1)*c,rr(z1)*s,z1),(rr(z1)*c2,rr(z1)*s2,z1),.5,'white',6)
        b.drum(1.2,1.2,H+.5,H+2,'metal','lamp',n=10,c=(rr(H)*c,rr(H)*s),caps=1)
    b.drum(6,6,-40,H,'grey','dark',n=24); 
    for z in range(-30,H,10): b.side(6.05,6.05,z,z+.6,'glow',24)
    b.drum(24,24,H,H+2,'concrete','concrete',n=6,rot=math.pi/6,flat=True)
    for y in(-23.8,23.8): b.box((0,y,H+1),(26,.4,1.8),'hazard')
    for a in ring(4,math.pi/4): b.box((9*math.cos(a),9*math.sin(a),H+6),(2,2,8),'orange',a,top='dark')
    b.drum(3,3,H+2,H+3,'grey','glow',n=16,caps=1)
    crook(b,27)
    return b
def sleek():
    b=B()
    b.drum(17,12,-40,H,'white','grey',n=48)
    for z in range(-30,H,30): b.side(17-5*(z+40)/(H+40)+.05,17-5*(z+40.8)/(H+40)+.05,z,z+.8,'orange',48)
    for k in range(8):
        a=k*math.pi/4+math.pi/8
        for z in range(-35,H-5,10): b.box(((17-5*(z+40)/(H+40)+.05)*math.cos(a),(17-5*(z+40)/(H+40)+.05)*math.sin(a),z+3),(.2,1,5),'glow',a)
    b.drum(12,23,H,H+6,'white','grey',n=48,caps=0); b.drum(23,23,H+6,H+7.5,'grey','concrete',n=48,caps=1)
    b.torus(23.1,.3,H+7,'glow',64,6)
    for a in ring(4,math.pi/4): b.box((9*math.cos(a),9*math.sin(a),H+11.5),(2,2,8),'orange',a,top='dark')
    b.drum(.8,.8,H+7.5,H+9,'metal','lamp',n=10,c=(0,20),caps=1); b.drum(.8,.8,H+7.5,H+9,'metal','lamp',n=10,c=(0,-20),caps=1)
    # the crook rides a fin standing off the east face
    pts=crook(b,27,('orange','metal'))
    b.box((21,0,38),(12,1.2,H+36),'grey',top='grey')
    return b
D={}
for i,(n,m) in enumerate((('lattice',lattice()),('sleek',sleek()))): D[n]=build(m,2048,None,1.5,i+80)
sb=B(); sb.drum(2.5,2.5,0,14,'white','grey',n=20); sb.drum(2.5,.6,14,19,'white','dark',n=20,caps=1); ship=build(sb,256,None,3,90)
def view(n,extra):
    return render([(D[n],(0,0,0),I)]+extra,820,900,.28,.22,5.2,(16,0,92))
W=Image.new('RGB',(1680,1000),(20,23,30))
W.paste(view('lattice',[(ship,(0,0,H+2),I)]),(0,60)); W.paste(view('sleek',[(ship,(0,0,H+7.5),I)]),(860,60))
d=ImageDraw.Draw(W)
try: f=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',30); g=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',20)
except: f=g=None
d.text((30,18),'Lattice',fill=(230,235,240),font=f); d.text((890,18),'Sleek',fill=(230,235,240),font=f)
d.text((30,965),'Top 160 m of a 20 km tower: lift shaft, pad with clamps, the crook on the east face',fill=(150,160,175),font=g)
W.save(ROOT+'/docs/concepts/tower_lattice_vs_sleek.png')
