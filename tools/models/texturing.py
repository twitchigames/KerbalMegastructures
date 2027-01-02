"""Paints and writes the mod's models: unwrap, bake shading, then save .mu files and textures."""
import sys, math, os, ctypes, subprocess, numpy as np
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(os.path.dirname(HERE))
# taniwha's .mu library: git clone https://github.com/taniwha/io_object_mu, then point IO_OBJECT_MU at it
sys.path.insert(0,os.environ.get('IO_OBJECT_MU',os.path.join(ROOT,'io_object_mu')))
import mu as M
from PIL import Image
from scipy.ndimage import gaussian_filter, zoom
G=ROOT+'/GameData/Megastructures/'; os.makedirs(G+'Station',exist_ok=True)
os.makedirs(ROOT+'/obj',exist_ok=True); SO=ROOT+'/obj/rt.so'; subprocess.check_call(['gcc','-O3','-march=native','-ffast-math','-fopenmp','-shared','-fPIC','-o',SO,HERE+'/rt.c','-lm'])
RT=ctypes.CDLL(SO); fp=lambda a:a.ctypes.data_as(ctypes.POINTER(ctypes.c_float)); ip=lambda a:a.ctypes.data_as(ctypes.POINTER(ctypes.c_int)); cf=ctypes.c_float
def rx(a): c,s=math.cos(a),math.sin(a); return np.array([[1,0,0],[0,c,-s],[0,s,c]])
def rz(a): c,s=math.cos(a),math.sin(a); return np.array([[c,-s,0],[s,c,0],[0,0,1]])
class B:
    """Surfaces are kept as flat 'charts' so each one gets its own patch of texture to paint on."""
    def __init__(s): s.grp=0; s.ch=[]; s.R=np.eye(3); s.O=np.zeros(3)
    def at(s,o=(0,0,0),R=None): s.O=np.array(o,float); s.R=np.eye(3) if R is None else R; return s
    def add(s,P,N,w,h,mat,share=None,uv=None,tris=None,seed=None):
        P=np.array(P,float)@s.R.T+s.O; N=np.array(N,float)@s.R.T; s.ch.append(dict(P=P,N=N,w=max(w,.02),h=max(h,.02),mat=mat,share=share,uv=uv,tris=tris,grp=s.grp))
    def grid(s,f,nu,nv,w,h,mat,share=None):
        P=[[f(i/nu,j/nv)[0] for i in range(nu+1)] for j in range(nv+1)]; N=[[f(i/nu,j/nv)[1] for i in range(nu+1)] for j in range(nv+1)]
        s.add(P,N,w,h,mat,share)
    def side(s,r0,r1,z0,z1,mat,n=24,c=(0,0),rot=0,flat=False,share=None):
        sl=math.hypot(r1-r0,z1-z0); nz=(r0-r1)/sl; nr=(z1-z0)/sl
        if flat:
            for i in range(n):
                a,b=rot+2*math.pi*i/n,rot+2*math.pi*(i+1)/n; m=(a+b)/2; Nn=(math.cos(m)*nr,math.sin(m)*nr,nz)
                s.grid(lambda u,v:((c[0]+(r0+(r1-r0)*v)*((1-u)*math.cos(a)+u*math.cos(b)),c[1]+(r0+(r1-r0)*v)*((1-u)*math.sin(a)+u*math.sin(b)),z0+(z1-z0)*v),Nn),1,1,2*max(r0,r1)*math.sin(math.pi/n),sl,mat,share)
            return
        def f(u,v):
            a=rot+2*math.pi*u; r=r0+(r1-r0)*v; return (c[0]+r*math.cos(a),c[1]+r*math.sin(a),z0+(z1-z0)*v),(math.cos(a)*nr,math.sin(a)*nr,nz)
        s.grid(f,n,1,2*math.pi*max(r0,r1),sl,mat,share)
    def disc(s,r,z,mat,up=True,n=24,r0=0,c=(0,0),rot=0):
        k=1 if up else -1; A=[rot+2*math.pi*i/n for i in range(n)]; pts=[(c[0]+r*math.cos(a),c[1]+r*math.sin(a),z) for a in A]; uv=[(.5+k*.5*math.cos(a),.5+.5*math.sin(a)) for a in A]; t=[]
        if r0>0:
            q=r0/r; pts+=[(c[0]+r0*math.cos(a),c[1]+r0*math.sin(a),z) for a in A]; uv+=[(.5+k*.5*q*math.cos(a),.5+.5*q*math.sin(a)) for a in A]
            for i in range(n): j=(i+1)%n; t+=[(i,j,n+j),(i,n+j,n+i)]
        else:
            pts.append((c[0],c[1],z)); uv.append((.5,.5)); t=[(i,(i+1)%n,n) for i in range(n)]
        if not up: t=[(a,c_,b) for a,b,c_ in t]
        s.add([pts],[[(0,0,k)]*len(pts)],2*r,2*r,mat,None,uv,t)
    def drum(s,r0,r1,z0,z1,mat,cap='grey',n=24,c=(0,0),rot=0,caps=3,flat=False):
        s.side(r0,r1,z0,z1,mat,n,c,rot,flat)
        if caps&1: s.disc(r1,z1,cap,True,n,0,c,rot)
        if caps&2: s.disc(r0,z0,cap,False,n,0,c,rot)
    def dome(s,r,z,h,mat,n=24,m=6,c=(0,0)):
        def f(u,v):
            a=2*math.pi*u; b=v*math.pi/2*.999; N=np.array([math.cos(a)*math.cos(b)/r,math.sin(a)*math.cos(b)/r,math.sin(b)/h]); return (c[0]+r*math.cos(b)*math.cos(a),c[1]+r*math.cos(b)*math.sin(a),z+h*math.sin(b)),tuple(N/np.linalg.norm(N))
        s.grid(f,n,m,2*math.pi*r,math.pi/2*(r+h)/2,mat)
    def torus(s,Rr,r,z,mat,n=32,m=10):
        def f(u,v):
            a,b=2*math.pi*u,2*math.pi*v; return ((Rr+r*math.cos(b))*math.cos(a),(Rr+r*math.cos(b))*math.sin(a),z+r*math.sin(b)),(math.cos(b)*math.cos(a),math.cos(b)*math.sin(a),math.sin(b))
        s.grid(f,n,m,2*math.pi*Rr,2*math.pi*r,mat,share=('t',round(Rr,2),round(r,2),mat))
    def tube(s,p,q,r,mat,n=8):
        p=np.array(p,float);q=np.array(q,float);L=np.linalg.norm(q-p);d=(q-p)/L;a=np.cross(d,[0,0,1] if abs(d[2])<.9 else [1,0,0]);a/=np.linalg.norm(a);b=np.cross(d,a)
        def f(u,v): t=2*math.pi*u; N=math.cos(t)*a+math.sin(t)*b; return tuple(p+d*L*v+r*N),tuple(N)
        s.grid(f,n,1,2*math.pi*r,min(L,4),mat,share=('p',round(r,3),round(min(L,4)),mat))
    def box(s,c,sz,mat,rot=0,top=None,skip=''):
        x,y,z=[k/2 for k in sz]; Q=rz(rot)
        F=[('+z',(0,0,1),(1,0,0),(0,1,0),x,y,z),('-z',(0,0,-1),(-1,0,0),(0,1,0),x,y,z),('+x',(1,0,0),(0,1,0),(0,0,1),y,z,x),('-x',(-1,0,0),(0,-1,0),(0,0,1),y,z,x),('+y',(0,1,0),(-1,0,0),(0,0,1),x,z,y),('-y',(0,-1,0),(1,0,0),(0,0,1),x,z,y)]
        for k,n,u,v,a,b,d in F:
            if k in skip: continue
            n,u,v=[np.array(q,float) for q in(n,u,v)]
            s.grid(lambda i,j:(tuple(Q@(np.array(c)+n*d+u*a*(2*i-1)+v*b*(2*j-1))),tuple(Q@n)),1,1,2*a,2*b,(top or mat) if k=='+z' else mat)
# ---- painting ----
rng=np.random.default_rng(11); NZ=rng.normal(size=(1024,1024)); LO=sum(gaussian_filter(NZ,sg,mode='wrap')*sg*k for sg,k in((3,.3),(12,.6),(45,1.2))); LO/=LO.std()
STREAK=gaussian_filter(rng.normal(size=(1024,1024)),(60,1.6),mode='wrap'); STREAK/=STREAK.std(); FINE=gaussian_filter(NZ,.8,mode='wrap'); FINE/=FINE.std()
def tilen(a,h,w,o): return np.roll(a,(o[0],o[1]),(0,1))[np.ix_(np.arange(h)%1024,np.arange(w)%1024)]
BASE=dict(white=(203,200,192),grey=(118,120,122),dark=(58,60,64),metal=(150,150,148),black=(30,31,34),orange=(186,104,44),hazard=(205,160,40),copper=(150,92,56),glow=(150,215,255),window=(196,193,185),solar=(24,32,62),foil=(188,142,62),radiator=(214,212,206),concrete=(128,124,116),cable=(46,48,54),grille=(84,86,90),red=(160,48,40),lamp=(255,226,170),magnet=(62,56,74),violet=(196,128,255))
def paint(mat,w,h,W,H,seed):
    o=((seed*97)%1024,(seed*331)%1024); X,Y=np.meshgrid((np.arange(w)+.5)/w*W,(np.arange(h)+.5)/h*H); px=W/w
    lo,fi,st=tilen(LO,h,w,o),tilen(FINE,h,w,o),tilen(STREAK,h,w,o); ht=np.zeros((h,w)); c=np.ones((h,w,3))*np.array(BASE[mat],float); gl=np.full((h,w),.22); em=np.zeros((h,w,3)); r=np.random.default_rng(seed)
    def lines(X,step,wd,off=0): d=np.abs((X-off+step/2)%step-step/2); return np.clip(1.4-d/max(wd,px*.7),0,1)
    if mat in('white','grey','dark','orange','window','metal','concrete','foil','red'):
        nx=max(1,round(W/(.62 if W<12 else 1.6))); ny=max(1,round(H/(.62 if H<6 else 1.4))); sx,sy=W/nx,H/ny; i=np.clip((X/sx).astype(int),0,nx-1); j=np.clip((Y/sy).astype(int),0,ny-1)
        jit=r.normal(0,.035 if mat!='concrete' else .02,(ny,nx)); c*=(1+jit[j,i])[...,None]
        g=np.maximum(lines(X,sx,.008),lines(Y,sy,.008)); ht-=g*1.0; c*=(1-.45*g)[...,None]
        if mat in('white','grey','dark','metal','window') and min(sx,sy)>.3 and px<.03:
            for (u,s1,v,s2) in((X,sx,Y,sy),(Y,sy,X,sx)):
                e=np.abs(np.abs((v+s2/2)%s2-s2/2)-.035); a=np.abs((u+.05)%.1-.05); rv=np.clip(1.6-np.hypot(e,a)/.009,0,1); ht+=rv*.8; c*=(1-.12*rv)[...,None]
        k=r.random((ny,nx)); dk=(k<.10)[j,i]&(mat=='white'); c=np.where(dk[...,None],c*.62,c)
    if mat=='window':
        n=max(1,round(W/1.1)); s=W/n; cy=H*.55; ww,wh=min(.3,s*.3),min(.26,H*.2); dx=np.abs((X%s)-s/2); dy=np.abs(Y-cy); on=(dx<ww)&(dy<wh); fr=(dx<ww+.06)&(dy<wh+.06)&~on; lit=(r.random(n)<.72)[np.clip((X/s).astype(int),0,n-1)]
        c[fr]=(60,62,66); c[on]=(28,32,40); gl[on]=.9; em[on&lit]=np.array((255,206,130))*.85; ht[fr]+=1.5; ht[on]-=1.5
    if mat=='hazard': k=((X+Y)%.44)<.22; c[k]=(38,38,40)
    if mat=='copper': g=(np.sin(Y*2*math.pi/.05)+1)/2 if px<.02 else 0; c*=(.8+.25*np.asarray(g))[...,None] if px<.02 else 1; ht+=np.asarray(g)*1.2; gl[:]=.5
    if mat=='cable': g=(np.sin(Y*2*math.pi/.07)+1)/2; c*=(.65+.5*g)[...,None]; ht+=g*1.5
    if mat=='magnet': g=(np.sin(Y*2*math.pi/.11)+1)/2; c*=(.75+.35*g)[...,None]; ht+=g*1.2; gl[:]=.6
    if mat=='grille': g=((Y%.12)<.06); c[g]*=.4; ht-=g*1.5
    if mat=='radiator': g=lines(X,.25,.02); c*=(1-.25*g)[...,None]; ht-=g; gl[:]=.4
    if mat=='solar':
        g=np.maximum(lines(X,.32,.008),lines(Y,.32,.008)); c+=g[...,None]*np.array((70,76,90)); f=np.maximum(lines(X,W,.05,0),lines(Y,H,.05,0)); c=np.where((f>.5)[...,None],np.array((150,150,150)),c); gl[:]=.75; c*=(1+.12*np.sin(np.floor(X/.32)*7.1+np.floor(Y/.32)*3.7))[...,None]
    if mat=='foil': ht+=tilen(gaussian_filter(np.abs(LO),2),h,w,o)*2.2; gl[:]=.7; c*=(1+.18*np.sign(fi)*np.abs(lo).clip(0,1))[...,None]
    if mat in('glow','lamp','violet'): em[:]=c*.72; c=c*.22; gl[:]=.3
    if mat=='metal': gl[:]=.55
    if mat not in('glow','lamp','violet','solar'):
        c*=(1+.045*lo+.02*fi)[...,None]; c*=(1-.05*np.clip(st,0,2.5))[...,None]
        d=np.minimum(np.minimum(X,W-X),np.minimum(Y,H-Y)); wear=np.clip((.035+.02*lo-d)/.02,0,1)*np.clip(fi+.9,0,1)*(min(W,H)>.15); wc=np.array((176,176,174)) if mat not in('concrete',) else np.array((150,146,138)); c=c*(1-.55*wear[...,None])+wc*.55*wear[...,None]; gl+=.25*wear
        ch=np.clip((lo*.7+fi*.5-2.35)*3,0,1)*(mat in('orange','hazard','red','white')); c=c*(1-.6*ch[...,None])+np.array((112,112,114))*.6*ch[...,None]
    return c,gl,ht,em
def pack(sizes,S):
    lo,hi=2.,900.
    def tryp(d):
        items=sorted(range(len(sizes)),key=lambda i:-min(sizes[i][1]*d,S-8)); x=y=2; row=0; out={}
        for i in items:
            w=max(4,min(S-6,int(sizes[i][0]*d))); h=max(4,min(S-6,int(sizes[i][1]*d)))
            if x+w+3>S: x=2; y+=row+4; row=0
            if y+h+3>S: return None
            out[i]=(x,y,w,h); x+=w+4; row=max(row,h)
        return out
    for _ in range(24):
        m=(lo+hi)/2
        if tryp(m): lo=m
        else: hi=m
    return tryp(lo),lo
def build(b,S,ground=None,reach=2.5,seed=1):
    keys={}; sizes=[]
    for c in b.ch:
        k=c['share'] or id(c)
        if k not in keys: keys[k]=len(sizes); sizes.append((c['w'],c['h']))
        c['slot']=keys[k]
    rects,dens=pack(sizes,S); V=[];N=[];U=[];T=[];Bt=[];tri=[]; first={}; grp=[]
    for c in b.ch:
        x,y,w,h=rects[c['slot']]; P=c['P'];nv,nu=P.shape[:2]; o=len(V); grp+=[c['grp']]*(nv*nu)
        if c['uv']: uv=np.array(c['uv'])[None]
        else: uv=np.stack(np.meshgrid(np.linspace(0,1,nu),np.linspace(0,1,nv)),-1)
        c['uvg']=uv
        for j in range(nv):
            for i in range(nu):
                V.append(P[j,i]);N.append(c['N'][j,i]);U.append(((x+uv[j,i,0]*w)/S,1-(y+h-uv[j,i,1]*h)/S))
        if c['tris']:
            tri+=[(o+p,o+q,o+r) for p,q,r in c['tris']]
            p0,p1,p2=[P[0,k] for k in c['tris'][0]]; q0,q1,q2=[uv[0,k] for k in c['tris'][0]]; m=np.linalg.inv(np.array([q1-q0,q2-q0]))@np.array([p1-p0,p2-p0]); T+=[m[0]/np.linalg.norm(m[0])]*nu; Bt+=[m[1]/np.linalg.norm(m[1])]*nu
        else:
            for j in range(nv-1):
                for i in range(nu-1): a=o+j*nu+i; tri+=[(a,a+1,a+nu+1),(a,a+nu+1,a+nu)]
            for j in range(nv):
                for i in range(nu):
                    t=P[j,min(i+1,nu-1)]-P[j,max(i-1,0)]; n=c['N'][j,i]; t=t-n*(t@n); t=t/(np.linalg.norm(t)+1e-9); bb=P[min(j+1,nv-1),i]-P[max(j-1,0),i]; bb=np.cross(n,t)*(1 if np.cross(n,t)@bb>=0 else -1); T.append(t);Bt.append(bb)
        first.setdefault(c['slot'],c)
    V,N,U,T,Bt=[np.array(q,dtype=np.float32) for q in(V,N,U,T,Bt)]; tri=np.array(tri,dtype=np.int32)
    fl=np.einsum('ij,ij->i',np.cross(V[tri[:,1]]-V[tri[:,0]],V[tri[:,2]]-V[tri[:,0]]),N[tri[:,0]])<0; tri[fl]=tri[fl][:,[0,2,1]]
    ed=np.concatenate([V[tri[:,0]],V[tri[:,1]]-V[tri[:,0]],V[tri[:,2]]-V[tri[:,0]]],1).astype(np.float32).copy()
    alb=np.zeros((S,S,4),np.float32); alb[...,:3]=90; hm=np.zeros((S,S)); em=np.zeros((S,S,3),np.float32); nm=np.zeros((S,S,3),np.float32); nm[...,2]=1
    for sl,(x,y,w,h) in rects.items():
        c=first[sl]; a,gl,ht,e=paint(c['mat'],w,h,c['w'],c['h'],seed*131+sl*7)
        a,gl,ht,e=a[::-1],gl[::-1],ht[::-1],e[::-1]
        if not c['share'] and w>6 and h>6:
            gw,gh=max(3,w//6),max(3,h//6); P=c['P']; uu,vv=np.meshgrid(np.linspace(.02,.98,gw),np.linspace(.02,.98,gh)); 
            if c['uv']:
                t=c['tris'][0]; q0,q1,q2=[np.array(c['uv'][k]) for k in t]; m=np.linalg.inv(np.array([q1-q0,q2-q0]))@np.array([P[0,t[1]]-P[0,t[0]],P[0,t[2]]-P[0,t[0]]]); pt=P[0,t[0]]+np.stack([uu-q0[0],vv-q0[1]],-1)@m; nn=np.broadcast_to(c['N'][0,0],pt.shape)
            else:
                nv,nu=P.shape[:2]; fu,fv=uu*(nu-1),vv*(nv-1); i=np.minimum(fu.astype(int),nu-2);j=np.minimum(fv.astype(int),nv-2); du,dv=(fu-i)[...,None],(fv-j)[...,None]; I=lambda Q:Q[j,i]*(1-du)*(1-dv)+Q[j,i+1]*du*(1-dv)+Q[j+1,i]*(1-du)*dv+Q[j+1,i+1]*du*dv; pt=I(P);nn=I(c['N']); nn=nn/np.linalg.norm(nn,axis=-1,keepdims=True)
            pt=pt.reshape(-1,3).astype(np.float32).copy(); nn=nn.reshape(-1,3).astype(np.float32).copy(); out=np.zeros(len(pt),np.float32)
            RT.ao(fp(ed),len(ed),fp(pt),fp(nn),len(pt),48,cf(reach),cf(-1e9 if ground is None else ground),fp(out)); ao=gaussian_filter(out.reshape(gh,gw),.8)[::-1]; ao=zoom(ao,(h/gh,w/gw),order=1)[:h,:w]; ao=np.pad(ao,((0,h-ao.shape[0]),(0,w-ao.shape[1])),'edge').clip(0,1)
            a=a*(.34+.66*ao**.9)[...,None]; gl=gl*(.4+.6*ao)
        X0,Y0=x-2,y-2; pad=lambda q,cv=None:np.pad(q,((2,2),(2,2))+((0,0),)*(q.ndim-2),'edge')
        g=pad(ht); gy,gx=np.gradient(g); k=.55; n=np.stack([-gx*k,gy*k,np.ones_like(g)],-1); n/=np.linalg.norm(n,axis=-1,keepdims=True)
        s=np.s_[max(0,Y0):Y0+h+4,max(0,X0):X0+w+4]; alb[s][...,:3]=pad(a); alb[s][...,3]=pad(gl)*255; nm[s]=n; em[s]=pad(e)
    return dict(V=V,N=N,U=U,T=T,B=Bt,tri=tri,alb=alb,nm=nm,em=em,S=S,dens=dens,grp=np.array(grp))
def save(name,m,folder,cols,moving=None,empties=()):   # moving: {group: (name, pivot)}. empties: [(name, position, wxyz rotation)], e.g. a docking node
    p=G+folder+'/'; Image.fromarray(m['alb'].clip(0,255).astype('uint8'),'RGBA').save(p+name+'_d.png'); Image.fromarray(((m['nm']*.5+.5)*255).round().astype('uint8')).save(p+name+'_NRM.png'); e=m['em'].clip(0,255).astype('uint8'); Image.fromarray(e).resize((m['S']//2,)*2,Image.BOX).save(p+name+'_e.png')
    def obj(n):
        o=M.MuObject(n); t=M.MuTransform(); t.name=n; t.localPosition=(0,0,0); t.localRotation=(1,0,0,0); t.localScale=(1,1,1); o.transform=t; g=M.MuTagLayer(); g.tag='Untagged'; g.layer=0; o.tag_and_layer=g; return o
    root=obj(name); L=lambda a:[tuple(map(float,r)) for r in a]; w=np.sign(np.einsum('ij,ij->i',np.cross(m['N'],m['T']),m['B'])); w[w==0]=1; q=None
    for g,(n,piv) in {0:('body',(0,0,0)),**(moving or {})}.items():
        k=np.where(m['grp']==g)[0]; new=-np.ones(len(m['V']),int); new[k]=np.arange(len(k)); tr=m['tri'][m['grp'][m['tri'][:,0]]==g]; vis=obj(n); vis.transform.localPosition=tuple(map(float,piv)); q=M.MuMesh(); q.verts=L(m['V'][k]-np.array(piv)); q.normals=L(m['N'][k]); q.uvs=L(m['U'][k]); q.uv2s=[]; q.tangents=L(np.concatenate([m['T'][k],w[k][:,None]],1)); q.submeshes=[[tuple(int(new[i]) for i in t) for t in tr]]
        assert len(q.verts)<65000; vis.shared_mesh=q; r=M.MuRenderer(); r.materials=[0]; vis.renderer=r; root.children.append(vis)
    for n,pos,rot in empties: e=obj(n); e.transform.localPosition=tuple(map(float,pos)); e.transform.localRotation=tuple(map(float,rot)); root.children.append(e)
    for i,(rad,z0,z1,*cx) in enumerate(cols):
        cx=cx[0] if cx else 0; c=obj('collider%d'%i); n=16; v=[(cx+rad*math.cos(2*math.pi*j/n),rad*math.sin(2*math.pi*j/n),z) for z in(z0,z1) for j in range(n)]; t=[]
        for j in range(n): k=(j+1)%n; t+=[(j,k,n+k),(j,n+k,n+j)]
        for j in range(1,n-1): t+=[(n,n+j,n+j+1),(0,j+1,j)]
        cm=M.MuMesh(); cm.verts=v; cm.submeshes=[t]; cm.uv2s=[]; mc=M.MuColliderMesh(True); mc.isTrigger=0; mc.convex=1; mc.mesh=cm; c.collider=mc; root.children.append(c)
    f=M.Mu(name); f.obj=root; mt=M.MuMaterial(); mt.name=name; mt.shaderName='KSP/Emissive/Bumped Specular'
    def mtx(i): x=M.MuMatTex(); x.index=i; x.scale=(1.0,1.0); x.offset=(0.0,0.0); return x
    mt.textureProperties={'_MainTex':mtx(0),'_BumpMap':mtx(1),'_Emissive':mtx(2)}; mt.colorProperties={'_SpecColor':(.45,.45,.45,1.0),'_EmissiveColor':(1.0,1.0,1.0,1.0)}; mt.floatProperties3={'_Shininess':.35}
    tx=[]
    for n,k in((name+'_d',0),(name+'_NRM',1),(name+'_e',0)): t=M.MuTexture(); t.name=n; t.type=k; tx.append(t)
    f.materials=[mt]; f.textures=tx; f.write(p+name+'.mu'); q2=M.Mu().read(p+name+'.mu'); assert sum(len(c.shared_mesh.verts) for c in q2.obj.children if hasattr(c,'shared_mesh'))==len(m['V']) and q2.materials[0].textureProperties['_Emissive'].index==2
    print('%-15s %5d verts %5d tris  %4d px/m'%(name,len(m['V']),len(m['tri']),m['dens']))
def render(ms,W,H,yaw,pitch,scale,centre=(0,0,0),bg=(20,23,30),SS=2):
    img=np.zeros((H*SS,W*SS,3),np.float32)+np.array(bg,np.float32); zb=np.full((H*SS,W*SS),-1e9,np.float32); cy,sy,cp,sp=math.cos(yaw),math.sin(yaw),math.cos(pitch),math.sin(pitch); R=np.array([[1,0,0],[0,sp,cp],[0,-cp,sp]])@np.array([[cy,-sy,0],[sy,cy,0],[0,0,1]]); L=np.array([-.5,.55,.67],np.float32); L/=np.linalg.norm(L)
    for m,off,Q in ms:
        P=((m['V']@Q.T+np.array(off)-np.array(centre))@R.T)*scale*SS; sv=np.stack([P[:,0]+W*SS/2,H*SS/2-P[:,1],P[:,2]],1).astype(np.float32).copy(); g=lambda a:((a@Q.T)@R.T).astype(np.float32).copy(); n,t,b=g(m['N']),g(m['T']),g(m['B']); al=m['alb'].copy(); al[...,3]/=1.0; al=al.copy()
        RT.rast(fp(sv),fp(m['U'].copy()),fp(n),fp(t),fp(b),ip(m['tri'].copy()),len(m['tri']),fp(al),fp(m['nm'].astype(np.float32).copy()),fp(m['em'].copy()),m['S'],fp(img),fp(zb),W*SS,H*SS,fp(L))
    return Image.fromarray(img.clip(0,255).astype('uint8')).resize((W,H),Image.LANCZOS)
