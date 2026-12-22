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

# ---- klaxon: an 80s sci-fi airlock buzzer, not a horn. One electronic voice, chopped at 32 Hz so it rasps,
#      ring-modulated for a metallic synth edge, short clean blasts, steel-room echo. Seamless loop ----
def klaxon():
    cyc=1.0; T=t(cyc); n=len(T); on=0.45
    f0=311.0
    ph=phase(np.full(n,f0)); x=.7*square(ph,.5)+.3*square(phase(np.full(n,f0*2.01)),.5)
    x*=np.sin(2*np.pi*523*T)*.5+.6                                            # ring mod: metallic, inhuman
    chop=(np.sin(2*np.pi*32*T)>-.2).astype(float); chop=low(chop,900,1)   # the electronic rasp
    x*=.35+.65*chop
    x=band(x,250,4500,2); x=np.tanh(2.2*x)
    gate=np.clip(np.minimum(T/.004,(on-T)/.006),0,1); x*=gate                 # hard electronic on/off, no horn swell
    x=echo(x,((0.05,.35),(0.12,.25),(0.21,.17),(0.33,.1)),loop=True)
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
# ---- dump: the banks let go, a huge high-voltage discharge into the rail. No pitch sweeps (those sound like a toy).
#      A lightning-crack transient, a sub-bass slam, a violent mains-frequency arc buzz that flickers out, the steel rail
#      ringing with inharmonic modes, and a long rumble in a big hall ----
def dump():
    T=t(2.8); n=len(T)
    crack=rng.normal(size=n)*np.exp(-T*70)
    crack=1.6*low(crack,7000)+1.2*band(crack,300,2500,2)                         # broadband clap with body
    slam=np.sin(2*np.pi*(34+14*np.exp(-T*20))*T)*np.exp(-T*3.2)*1.5            # chest hit, settles to 34 Hz
    slam+=.6*np.sin(2*np.pi*68*T)*np.exp(-T*6)
    flick=np.clip(1+.6*low(rng.normal(size=n),18,2)*3,0,2)                         # arc flickers as it dies
    mains=saw(phase(np.full(n,100.)))+.5*square(phase(np.full(n,150.)),.3)
    arc=np.tanh(4*(mains+.8*rng.normal(size=n)*(square(phase(np.full(n,100.)),.15)*.5+.5)))
    arc=band(arc,70,3500,2)*flick*np.exp(-T*2.6)*.75                               # the BRRRZZT
    ring=sum(g*np.sin(2*np.pi*f*T+i)*np.exp(-T*d) for i,(f,g,d) in enumerate(((187,.25,2.2),(463,.2,3),(891,.14,4.5),(1420,.09,6),(2210,.05,9))))
    rumble=low(rng.normal(size=n),160,3)*np.exp(-T*1.4)*1.8
    x=np.tanh(1.4*(crack+slam+arc+ring+rumble))
    return echo(x,((0.06,.32),(0.13,.26),(0.23,.2),(0.37,.14),(0.55,.09),(0.8,.05)))
# ---- motor: the linear motor. A buzzy chord pulsed by the stator coils, looped; the game raises its pitch with speed ----
def motor():
    cyc=2.0; T=t(cyc); n=len(T); base=110                         # whole cycles in two seconds, so it loops cleanly
    x=sum(g*np.sin(2*np.pi*base*k*T) for k,g in((1,1),(2,.55),(3,.4),(4,.25),(6,.18),(8,.1)))
    x+=.3*saw(2*np.pi*base*1.5*T)
    puls=.65+.35*square(2*np.pi*24*T,.55)                         # coils switching as the sled passes
    roar=band(rng.normal(size=n),300,2500)*.35; roar[:int(.05*R)]*=np.linspace(0,1,int(.05*R)); roar=roar*0.5+np.roll(roar,n//2)*0.5
    return np.tanh(1.5*x*puls)+roar
# ---- climber: the elevator climber gripping the cable. A deep electric drive hum, rollers rumbling over the ribbon
#      with a soft rhythmic thump from the seams, and a thin whine on top. Seamless loop; the game raises its pitch with speed ----
def climber():
    cyc=2.0; T=t(cyc); n=len(T); base=55
    hum=sum(g*np.sin(2*np.pi*base*k*T+k) for k,g in((1,1),(2,.7),(3,.35),(4,.3),(5,.12),(7,.08)))
    hum=np.tanh(1.3*hum)*.8
    roll=low(rng.normal(size=n),220,3)*2.2; roll=roll*.5+np.roll(roll,n//2)*.5                 # cross-faded so it loops
    seam=np.zeros(n); k=int(R/8)
    for i in range(16):
        a=i*k; m=min(int(.06*R),n-a); seam[a:a+m]+=np.sin(2*np.pi*70*T[:m])*np.exp(-T[:m]*60)
    whine=np.sin(2*np.pi*880*T)*.05+np.sin(2*np.pi*1320*T)*.03
    return hum+roll*.6+seam*.8+whine
# ---- release: the sled lets go at the rim. A magnetic clank and a rush of air dropping away ----
def release():
    T=t(1.8); n=len(T)
    clank=np.tanh(4*(np.sin(2*np.pi*190*T)+.6*np.sin(2*np.pi*413*T)))*np.exp(-T*9)
    rush=band(rng.normal(size=n),400,4000)*np.exp(-T*2.2)*.7
    zap=np.sin(phase(1800*np.exp(-T*6)+80))*np.exp(-T*5)*.4
    return echo(clank+rush+zap)

made={}
for k,f in(('klaxon',klaxon),('doors',doors),('dump',dump),('motor',motor),('climber',climber),('release',release)): made[k]=save(k,f())
# a preview of a whole launch, for listening outside the game
L=int(R*12); mix=np.zeros(L)
def put(x,at,g=1): k=int(at*R); m=min(len(x),L-k); mix[k:k+m]+=g*x[:m]
for i in range(4): put(made['klaxon'],i*1.0,.75)
put(made['doors'],0,.6); put(made['dump'],3.3,1.0)
m=made['motor']; seg=np.tile(m,6); speed=np.clip((np.arange(int(R*6.5))/R)/6.5,0,1); pitch=.5+1.5*speed
pos=np.cumsum(pitch); src=np.interp(pos%len(seg),np.arange(len(seg)),seg); vol=np.minimum(1,np.arange(len(src))/(R*.3))*(.5+.5*speed)
put(src*vol,3.35,.55); put(made['release'],9.85,.9)
x=mix/np.max(np.abs(mix))*.9; import wave; w=wave.open(ROOT+'/obj/launch_preview.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x*32767).astype('<i2').tobytes()); w.close()

# a preview of an elevator departure: klaxon and roof, then the climber winding up to speed
L=int(R*14); mix=np.zeros(L)
for i in range(5): put(made['klaxon'],i*1.0,.75)
put(made['doors'],0,.6)
c=made['climber']; seg=np.tile(c,8); speed=np.clip((np.arange(int(R*9.5))/R)/9.5,0,1); pitch=.5+1.3*speed
pos=np.cumsum(pitch); src=np.interp(pos%len(seg),np.arange(len(seg)),seg); vol=np.minimum(1,np.arange(len(src))/(R*.6))*(.35+.45*speed)
put(src*vol,4.5,.7)
x=mix/np.max(np.abs(mix))*.9; w=wave.open(ROOT+'/obj/climb_preview.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x*32767).astype('<i2').tobytes()); w.close()
