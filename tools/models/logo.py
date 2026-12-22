"""Draws the agency logo: 256x160 for Mission Control and a simpler 64x40 for the lists.
The .truecolor files are PNGs. KSP loads that extension without compressing it, which keeps small logos crisp."""
import math, os
import cairocffi as C
ROOT=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT=ROOT+'/GameData/Megastructures/Agencies/'
NAVY,DEEP,SEA,LAND,GOLD,ICE=(.055,.10,.19),(.03,.055,.11),(.24,.50,.80),(.36,.68,.52),(1,.76,.30),(.90,.95,1)
def draw(W,H,small,flag=False):
    s=C.ImageSurface(C.FORMAT_ARGB32,W,H); c=C.Context(s); k=W/256; c.scale(k,k)
    g=C.LinearGradient(0,0,0,160); g.add_color_stop_rgb(0,*NAVY); g.add_color_stop_rgb(1,*DEEP); c.set_source(g); c.paint()
    if not small:
        c.set_source_rgba(1,1,1,.55)
        for x,y,r in((22,24,1.1),(52,60,.8),(206,22,1.2),(236,58,.9),(226,104,.8),(18,98,1),(84,18,.8),(176,44,.7)): c.arc(x,y,r,0,7); c.fill()
    cx,cy,R=128,(84 if small else 72),(44 if small else 34); tilt=-.32; rx,ry=(104 if small else 82),(24 if small else 18); lw=11 if small else 6
    if flag: cy,R,rx,ry,lw=88,46,110,25,8                                         # a flag has no lettering: the emblem fills it
    def ring(a,b,w,col):
        c.save(); c.translate(cx,cy); c.rotate(tilt); c.scale(rx,ry); c.new_path(); c.arc(0,0,1,a,b); c.restore(); c.set_source_rgb(*col); c.set_line_width(w); c.set_line_cap(C.LINE_CAP_BUTT); c.stroke()
    ring(math.pi,2*math.pi,lw,tuple(v*.62 for v in GOLD))                      # far side of the ring
    top=6 if small else (14 if flag else 8)                                                         # the elevator, straight up from the pole
    c.set_source_rgb(*ICE); c.set_line_width(7 if small else 3.2); c.move_to(cx,cy); c.line_to(cx,top+6); c.stroke()
    c.arc(cx,top+(7 if small else 5),10 if small else (7 if flag else 5.5),0,7); c.fill()
    g=C.RadialGradient(cx-R*.4,cy-R*.45,R*.1,cx,cy,R*1.05); g.add_color_stop_rgb(0,.55,.78,.98); g.add_color_stop_rgb(.55,*SEA); g.add_color_stop_rgb(1,.10,.24,.48); c.arc(cx,cy,R,0,7); c.set_source(g); c.fill()
    if not small:
        c.save(); c.arc(cx,cy,R,0,7); c.clip(); c.set_source_rgba(*LAND,.9)
        for pts in(((-26,-14),(-10,-24),(2,-14),(-8,-2),(-20,4)),((6,2),(22,-4),(30,8),(16,22),(4,14)),((-18,16),(-6,12),(-4,26),(-16,28))):
            f=R/34; pts=[(x*f,y*f) for x,y in pts]; c.move_to(cx+pts[0][0],cy+pts[0][1]); n=len(pts)
            for i in range(n): p,q=pts[i],pts[(i+1)%n]; c.curve_to(cx+p[0],cy+p[1],cx+(p[0]+q[0])/2+3*f,cy+(p[1]+q[1])/2-3*f,cx+q[0],cy+q[1])
            c.fill()
        c.restore()
    c.save(); c.translate(cx,cy); c.rotate(tilt); c.restore()
    ring(0,math.pi,lw+(5 if small else 3),NAVY); ring(0,math.pi,lw,GOLD)          # near side, with a dark edge so it reads over the planet
    if not small and not flag:
        c.select_font_face('Montserrat',C.FONT_SLANT_NORMAL,C.FONT_WEIGHT_BOLD)
        for t,size,y,sp,col in(('KERBAL',15,125,7,GOLD),('MEGASTRUCTURES',19.5,148,1.6,ICE)):
            c.set_font_size(size); w=sum(c.text_extents(ch)[4]+sp for ch in t)-sp; x=128-w/2; c.set_source_rgb(*col)
            for ch in t: c.move_to(x,y); c.show_text(ch); x+=c.text_extents(ch)[4]+sp
    return s
os.makedirs(OUT,exist_ok=True)
draw(256,160,False).write_to_png(OUT+'megastructures.truecolor'); draw(64,40,True).write_to_png(OUT+'megastructures_scaled.truecolor')
# The same logo as a flag. KSP finds any picture in a Flags folder; 512x320 keeps it sharp on flagpoles and decals.
FLAGS=ROOT+'/GameData/Megastructures/Flags/'; os.makedirs(FLAGS,exist_ok=True)
draw(512,320,False,True).write_to_png(FLAGS+'megastructures.png')
