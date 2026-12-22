"""Synthesises every sound the mod uses. Nothing is sampled, so there are no licences to worry about.
python3 tools/sounds/make.py   (numpy and scipy)"""
import os, numpy as np
from scipy.signal import butter, sosfilt
ROOT=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT=ROOT+'/GameData/Megastructures/Sounds/'; os.makedirs(OUT,exist_ok=True)
R=44100; rng=np.random.default_rng(7)
def t(sec): return np.arange(int(R*sec))/R
def band(x,lo,hi,o=4): return sosfilt(butter(o,[lo,hi],'band',fs=R,output='sos'),x)
def low(x,f,o=4): return sosfilt(butter(o,f,'low',fs=R,output='sos'),x)
def high(x,f,o=4): return sosfilt(butter(o,f,'high',fs=R,output='sos'),x)
def phase(freq): return 2*np.pi*np.cumsum(freq)/R
def saw(ph): return 2*((ph/(2*np.pi))%1)-1
def square(ph,duty=.5): return np.where((ph/(2*np.pi))%1<duty,1.,-1.)
def env(n,a,d,s=1.0,r=0.05):
    e=np.ones(n)*s; A=int(a*R); D=int(d*R); Rr=int(r*R)
    e[:A]=np.linspace(0,1,A); e[A:A+D]=np.linspace(1,s,D)[:max(0,min(D,n-A))]; e[n-Rr:]*=np.linspace(1,0,Rr); return e
def echo(x,delays=((0.07,.35),(0.13,.22),(0.21,.12)),loop=False):
    y=x.copy()
    for d,g in delays:
        k=int(d*R); y[k:]+=g*x[:-k]
        if loop: y[:k]+=g*x[-k:]
    return y
def save(name,x,peak=.9):
    x=x/np.max(np.abs(x))*peak; d=(x*32767).astype('<i2')
    import wave; w=wave.open(OUT+name+'.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes(d.tobytes()); w.close()
    print('%-10s %.2f s'%(name,len(x)/R))
    return x

# ---- klaxon: an airlock alarm. One harsh blast a second, two voices a little apart so they growl,
#      through a horn-shaped filter, with a sag in pitch as each blast dies and the ring of a steel room. Seamless loop ----
def klaxon():
    cyc=1.0; T=t(cyc); n=len(T); on=0.58
    bend=np.where(T<on-.08,1.0,1-.06*np.clip((T-(on-.08))/.08,0,1))          # pitch sags as the blast cuts off
    x=np.zeros(n)
    for f0,g in((174,1.0),(181,.8),(348,.35)):
        ph=phase(f0*bend); x+=g*(.55*square(ph,.5)+.45*saw(ph))
    x=band(x,380,2600,2)+.6*band(x,700,1100,2)                                # the horn's nasal honk
    x=np.tanh(3.5*x)                                                          # driven hard, like a cheap speaker
    gate=np.clip(np.minimum(T/.012,(on-T)/.03),0,1); x*=gate
    x=echo(x,((0.045,.4),(0.11,.3),(0.19,.22),(0.29,.15),(0.41,.09)),loop=True)  # long steel echo, wrapped so it loops
    return x
# ---- doors: hydraulic hiss, a motor grinding under it, a clunk at each end ----
def doors():
    T=t(3.3); n=len(T)
    hiss=band(rng.normal(size=n),1800,7000)*env(n,.05,.3,.35,.4)
    grind=np.tanh(3*saw(phase(55+3*np.sin(2*np.pi*.7*T))))*.18; grind=low(grind,900)*env(n,.2,.1,1,.3)
    def clunk(at,g):
        y=np.zeros(n); k=int(at*R); m=int(.35*R); tt=np.arange(m)/R
        m=min(m,n-k); tt=tt[:m]; y[k:k+m]=g*(np.sin(2*np.pi*70*tt)*np.exp(-tt*18)+.5*band(rng.normal(size=m),200,2500)*np.exp(-tt*40)); return y
    return echo(hiss+grind+clunk(0.02,1.2)+clunk(3.0,1.5))
# ---- charge: capacitor banks charging, a rising whine with harmonics, over the three seconds the doors take ----
def charge():
    T=t(3.2); n=len(T); f=180*np.exp(np.log(2400/180)*(T/3.2)**1.6)
    ph=phase(f); x=np.sin(ph)+.35*np.sin(2*ph)+.15*np.sin(3*ph)+.08*saw(ph*.5)
    x+=.15*band(rng.normal(size=n),3000,9000)*(T/3.2)**2
    return x*env(n,.3,.1,1,.03)*(.4+.6*T/3.2)
# ---- dump: the banks let go. A deep thump, an electric crack, then a fizzing tail ----
def dump():
    T=t(1.6); n=len(T)
    thump=np.sin(2*np.pi*(38+40*np.exp(-T*12))*T)*np.exp(-T*4.5)
    crack=high(rng.normal(size=n),1500)*np.exp(-T*28)*1.4
    fizz=band(rng.normal(size=n)*(1+.8*square(phase(np.full(n,120.)))),2500,9000)*np.exp(-T*3)*.45
    return echo(np.tanh(1.6*(1.3*thump+crack+fizz)),((0.09,.3),(0.17,.18)))
# ---- motor: the linear motor. A buzzy chord pulsed by the stator coils, looped; the game raises its pitch with speed ----
def motor():
    cyc=2.0; T=t(cyc); n=len(T); base=110                         # whole cycles in two seconds, so it loops cleanly
    x=sum(g*np.sin(2*np.pi*base*k*T) for k,g in((1,1),(2,.55),(3,.4),(4,.25),(6,.18),(8,.1)))
    x+=.3*saw(2*np.pi*base*1.5*T)
    puls=.65+.35*square(2*np.pi*24*T,.55)                         # coils switching as the sled passes
    roar=band(rng.normal(size=n),300,2500)*.35; roar[:int(.05*R)]*=np.linspace(0,1,int(.05*R)); roar=roar*0.5+np.roll(roar,n//2)*0.5
    return np.tanh(1.5*x*puls)+roar
# ---- release: the sled lets go at the rim. A magnetic clank and a rush of air dropping away ----
def release():
    T=t(1.8); n=len(T)
    clank=np.tanh(4*(np.sin(2*np.pi*190*T)+.6*np.sin(2*np.pi*413*T)))*np.exp(-T*9)
    rush=band(rng.normal(size=n),400,4000)*np.exp(-T*2.2)*.7
    zap=np.sin(phase(1800*np.exp(-T*6)+80))*np.exp(-T*5)*.4
    return echo(clank+rush+zap)

made={}
for k,f in(('klaxon',klaxon),('doors',doors),('charge',charge),('dump',dump),('motor',motor),('release',release)): made[k]=save(k,f())
# a preview of a whole launch, for listening outside the game
L=int(R*12); mix=np.zeros(L)
def put(x,at,g=1): k=int(at*R); m=min(len(x),L-k); mix[k:k+m]+=g*x[:m]
for i in range(4): put(made['klaxon'],i*1.0,.75)
put(made['doors'],0,.6); put(made['charge'],.1,.5); put(made['dump'],3.3,1.0)
m=made['motor']; seg=np.tile(m,6); speed=np.clip((np.arange(int(R*6.5))/R)/6.5,0,1); pitch=.5+1.5*speed
pos=np.cumsum(pitch); src=np.interp(pos%len(seg),np.arange(len(seg)),seg); vol=np.minimum(1,np.arange(len(src))/(R*.3))*(.5+.5*speed)
put(src*vol,3.35,.55); put(made['release'],9.85,.9)
x=mix/np.max(np.abs(mix))*.9; import wave; w=wave.open(ROOT+'/obj/launch_preview.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x*32767).astype('<i2').tobytes()); w.close()
