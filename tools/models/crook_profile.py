"""Side view of a space tower and its crook, to scale, from the same numbers as CrookTrack: python3 tools/models/crook_profile.py"""
import math, os
from PIL import Image, ImageDraw, ImageFont
ROOT=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
H=18000; GAP=16; BEND=20000; EXIT=math.radians(60)
hw=lambda h:20+0.009*(H-h); face=lambda h:hw(h)*math.cos(math.pi/6)
lean=face(H)-face(0); a0=math.atan2(H,lean); r=BEND; rise=r*(math.cos(EXIT)-math.cos(a0))
if rise>0.6*H: r=0.6*H/(math.cos(EXIT)-math.cos(a0)); rise=0.6*H
bend=H-rise; f0=face(0)+GAP; run=(bend-1.5)/math.sin(a0)
pts=[(f0+k*math.cos(a0),1.5+k*math.sin(a0)) for k in [run*i/50 for i in range(51)]]
cf=f0+run*math.cos(a0)+r*math.sin(a0); cu=bend-r*math.cos(a0)
pts+=[(cf-r*math.sin(a),cu+r*math.cos(a)) for a in [a0-(a0-EXIT)*i/80 for i in range(81)]]
W,Hh=1100,1300; S=(Hh-200)/24000; ox,oy=330,Hh-60
P=lambda x,y:(ox+x*S,oy-y*S)
im=Image.new('RGB',(W,Hh),(20,23,30)); d=ImageDraw.Draw(im)
try: F=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',22); Fs=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',18)
except Exception: F=Fs=None
d.line([P(-2000,0),P(6000,0)],(90,80,60),3)
for s in(-1,1): d.line([P(s*face(0),0),P(s*face(H),H)],(230,230,235),3)
d.rectangle([P(-30,H+40),P(30,H)],fill=(200,200,205)); d.text((P(-40,H)[0]-190,P(0,H)[1]-12),'top deck and pad',(200,200,205),font=Fs)
d.line([P(*p) for p in pts],(240,140,40),5)
for at in range(int(bend+700),int(H+1),1000):
    u=min(at,H-30); x=min(pts,key=lambda p:abs(p[1]-u))[0]; d.line([P(face(u),u),P(x-10,u)],(200,200,205),2)
ex,ey=pts[-1]
for k in range(6): d.line([P(ex+(250+500*k)*math.cos(EXIT),ey+(250+500*k)*math.sin(EXIT)),P(ex+(450+500*k)*math.cos(EXIT),ey+(450+500*k)*math.sin(EXIT))],(150,100,60),2)
for y in range(0,22001,4000): d.text((20,P(0,y)[1]-11),f'{y//1000} km',(150,155,165),font=Fs)
d.text((ox+face(0)*S+40,P(0,bend/2)[1]),'the rail runs straight up\nthe east face',(240,140,40),font=F)
d.text((P(ex,ey)[0]+40,P(ex,ey)[1]+260),f'swings out from {bend/1000:.1f} km,\n{r/1000:.0f} km radius, struts\nback to the tower',(240,140,40),font=F)
d.text((P(ex,ey)[0]+30,P(ex,ey)[1]+10),f'leaves at {math.degrees(EXIT):.0f}° climbing,\n{ex/1000:.1f} km east of the tower',(240,140,40),font=F)
L=sum(math.dist(pts[i],pts[i+1]) for i in range(len(pts)-1))
for i,v in enumerate((800,1000,1200)):
    a=v*v/(2*(L-60)); felt=math.hypot(a*math.cos(EXIT)+v*v/r*math.sin(EXIT),a*math.sin(EXIT)-v*v/r*math.cos(EXIT)+9.8)
    d.text((100,30+30*i),f'{v} m/s: {L/1000:.1f} km of rail, {2*L/v:.0f} s, about {max(felt,a+9.8)/9.81:.1f} g at worst',(220,225,230),font=F)
im.save(ROOT+'/docs/crook_profile.png'); print(round(L),round(bend),round(ex))
