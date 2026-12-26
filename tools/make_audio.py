"""Generates every sound effect, so no third-party audio licence is needed. Run: python tools/make_audio.py"""
import numpy as np, wave, os
R=44100; rng=np.random.default_rng(7); OUT=os.path.join(os.path.dirname(__file__),'..','Assets','_Project','Audio')
t=lambda s: np.arange(int(R*s))/R
def env(n,a,d): x=np.arange(n)/R; return np.minimum(1,x/max(a,1e-4))*np.exp(-x/d)
def noise(n,lo,hi):
    f=np.fft.rfft(rng.standard_normal(n)); q=np.fft.rfftfreq(n,1/R); f*=((q>lo)&(q<hi)); x=np.fft.irfft(f,n); return x/np.abs(x).max()
def save(name,x,peak=.8,loop=False):
    x=np.asarray(x,float); k=min(len(x),int(.004*R))
    if not loop: x[-k:]*=np.linspace(1,0,k)               # a loop must not fade at its end
    x=x/np.abs(x).max()*peak
    w=wave.open(os.path.join(OUT,name+'.wav'),'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x*32767).astype('<i2').tobytes()); w.close()
def glass(s,n,lo,hi,d):
    x=np.zeros(int(R*s)); T=t(s)
    for _ in range(n):
        o=int(rng.uniform(0,.35*s)*R) if n>8 else 0; f=rng.uniform(lo,hi); L=len(x)-o; x[o:]+=rng.uniform(.3,1)*np.sin(2*np.pi*f*T[:L]+rng.uniform(0,6))*np.exp(-T[:L]/rng.uniform(d*.4,d))
    return x
T=t(.25); save('Hit',glass(.25,7,1800,6500,.05)+2.5*noise(len(T),1500,9000)*env(len(T),.001,.02)+1.5*np.sin(2*np.pi*140*T)*env(len(T),.001,.04))
T=t(.45); save('HeavyHit',glass(.45,8,1200,5000,.08)+3*noise(len(T),700,7000)*env(len(T),.001,.04)+4*np.sin(2*np.pi*(70+60*np.exp(-T/.04))*T)*env(len(T),.002,.12))
T=t(1.3); save('Shatter',glass(1.3,60,1500,8000,.18)+5*noise(len(T),1200,10000)*env(len(T),.001,.09)+3*np.sin(2*np.pi*75*T)*env(len(T),.002,.12))
T=t(.5); ph=2*np.pi*np.cumsum(1400+2600*(T/.5)**1.5)/R; save('Telegraph',(np.sin(ph)+.5*np.sin(1.51*ph)+.3*noise(len(T),3000,9000))*np.minimum(1,T/.35)*np.exp(-np.maximum(0,T-.4)/.04),.6)
T=t(.9); save('Parry',sum(a*np.sin(2*np.pi*f*T)*np.exp(-T/d) for f,a,d in((1180,1,.3),(1770,.8,.25),(2630,.7,.2),(3950,.5,.14),(5300,.3,.1)))+2*noise(len(T),2000,11000)*env(len(T),.001,.015))
T=t(.9); save('Wisp',sum(np.sin(2*np.pi*f*T)*np.minimum(1,np.maximum(0,T-o)/.02)*np.exp(-np.maximum(0,T-o)/.25)*(T>=o) for f,o in((523,0),(784,.08),(1047,.16),(1568,.24))),.6)
T=t(1.4); save('Blast',3*np.sin(2*np.pi*(38+70*np.exp(-T/.12))*T)*env(len(T),.004,.45)+1.4*noise(len(T),60,900)*env(len(T),.004,.25)+.5*noise(len(T),900,5000)*env(len(T),.02,.2),.95)
T=t(.3); save('Hurt',np.sin(2*np.pi*(65+70*np.exp(-T/.03))*T)*env(len(T),.002,.09)+.5*noise(len(T),100,700)*env(len(T),.002,.04))
T=t(1.8); save('Clear',sum(np.sin(2*np.pi*f*T)*np.minimum(1,np.maximum(0,T-o)/.03)*np.exp(-np.maximum(0,T-o)/.6)*(T>=o) for f,o in((392,0),(494,.12),(587,.24),(784,.36))),.6)
T=t(.28); n=noise(len(T),500,4500); save('Swing',n*np.sin(np.pi*T/.28)**2,.5)
T=t(8); a=noise(len(T),60,420)*(.6+.4*np.sin(2*np.pi*T/8)); b=noise(len(T),300,1100)*(.5+.5*np.sin(2*np.pi*T/4+1))*.35; x=a+b; k=R; x[:k]=x[:k]*np.linspace(0,1,k)+x[-k:]*np.linspace(1,0,k); save('Wind',x[:-k],.45)
T=t(2); save('WispHum',sum(a*np.sin(2*np.pi*f*T) for f,a in((220,1),(330,.6),(441,.4),(660,.2)))*(.8+.2*np.sin(2*np.pi*2*T)),.4)
print(sorted(os.listdir(OUT)))

# ---- music: two loops of exactly the same length, so the drums can fade in over the pad
T=24.; N=int(T*R); t=np.arange(N)/R
def cyc(f): return max(1,round(f*T))/T                      # whole number of cycles = no click at the loop point
def tone(f,a,lfo,ph): return a*np.sin(2*np.pi*cyc(f)*t+ph)*(.6+.4*np.sin(2*np.pi*lfo/T*t+ph))
def air(lo,hi):                                             # noise built from whole cycles, so it loops too
    F=np.fft.rfftfreq(N,1/R); m=np.exp(-((np.log(np.maximum(F,1))-np.log((lo*hi)**.5))/np.log(hi/lo))**2*4)
    x=np.fft.irfft(m*np.exp(2j*np.pi*rng.random(len(F))),N); return x/abs(x).max()
rng=np.random.default_rng(11); pad=np.zeros(N)
for i,(f,a) in enumerate([(73.42,1.),(110.,.7),(146.83,.55),(220.,.32),(261.63,.2),(329.63,.16),(440.,.08)]):
    for d in (-.35,.35): pad+=tone(f+d,a,1+i%3,i*1.7+d)
save('Music_Calm',pad/abs(pad).max()+.10*air(300,1800)*(.6+.4*np.sin(2*np.pi*2/T*t)),.7,True)
drum=np.zeros(N); beat=T/40                                 # 100 beats a minute, ten bars
def put(at,x):
    i=int(at*R); k=np.arange(i,i+len(x))%N; drum[k]+=x      # a tail past the end wraps to the start
def low(a): n=int(.55*R); u=np.arange(n)/R; return a*np.sin(2*np.pi*(52*u+4.5*(1-np.exp(-u*22))))*np.exp(-u*7.5)
def tick(a): n=int(.06*R); return a*rng.standard_normal(n)*np.exp(-np.arange(n)/R*85)
for bar in range(10):
    b=bar*4
    for at,a in ((0,1.),(1.5,.55),(2.5,.75)): put((b+at)*beat,low(a))
    if bar%2: put((b+3.5)*beat,low(.6))
    for k in range(8): put((b+k/2)*beat,tick(.05 if k%2 else .09))
save('Music_Fight',drum,.8,True)

# Block, counter and Soul Blast (added later; its own random numbers keep the sounds above unchanged)
rng=np.random.default_rng(11)
t=lambda s: np.arange(int(R*s))/R
def thump(T,at,f): u=np.maximum(0,T-at); return (T>=at)*np.sin(2*np.pi*(f*u+3*(1-np.exp(-u*30))))*np.exp(-u/.07)
T=t(.55); save('Heartbeat',thump(T,0,48)+.7*thump(T,.2,42),.9)
T=t(3); ph=2*np.pi*np.cumsum(180+420*(T/3)**2)/R; save('SoulCharge',(np.sin(ph)+.6*np.sin(1.5*ph)+.35*np.sin(2.01*ph))*(.7+.3*np.sin(2*np.pi*(3+5*T/3)*T))*np.minimum(1,T/1.2)*np.minimum(1,(3-T)/.4),.55)
T=t(.16); save('Step',noise(len(T),80,900)*env(len(T),.004,.035)+.8*np.sin(2*np.pi*70*T)*env(len(T),.002,.03),.6)

# ---- the opening story: its own loop, a low rumble and the distant voices of the people
rng=np.random.default_rng(23); T=48.; N=int(T*R); song=np.zeros(N)
def place(at,x):
    i=int(at*R); np.add.at(song,np.arange(i,i+len(x))%N,x)
def note(m): return 440*2**((m-69)/12)
def pad(m,s,a):                                             # soft strings: a few falling harmonics, slowly swelling, slightly out of tune
    u=np.arange(int((s+2.5)*R))/R; e=np.minimum(1,u/1.6)*np.minimum(1,np.maximum(0,(s+2.5-u)/2.5)); f=note(m)
    return a*e*sum(np.sin(2*np.pi*f*d*k*u+rng.uniform(0,6)+.25*np.sin(2*np.pi*4.6*u))/k**1.9 for d in (.997,1.003) for k in range(1,6))
def piano(m,a):
    u=np.arange(int(3.2*R))/R; f=note(m); return a*np.minimum(1,u/.004)*sum(np.sin(2*np.pi*f*k*(1+.0004*k*k)*u)*np.exp(-u*(1.1+.9*k))/k**1.4 for k in range(1,7))
chords=[(38,[50,57,62,65]),(34,[53,58,62,65]),(41,[53,57,60,65]),(36,[52,55,60,64]),(43,[50,55,58,62]),(38,[50,57,62,65]),(33,[52,57,61,64]),(38,[50,57,62,65])]
melody=[[(0,74),(2,77),(4,76)],[(0,74),(3,72),(4.5,70)],[(0,72),(2,77),(4,81)],[(0,79),(3,76)],[(0,74),(1.5,79),(4,77)],[(0,77),(2,74),(4,69)],[(0,73),(2,76),(4,81)],[(0,74),(3.5,69)]]
for i,(bass,ch) in enumerate(chords):
    place(i*6,pad(bass,6,.9))
    for m in ch: place(i*6,pad(m,6,.24))
    for k in range(8): place(i*6+k*.75,piano(ch[[0,1,2,3,2,1,3,2][k]]+(12 if k%4==3 else 0),.16))
    for at,m in melody[i]: place(i*6+at,piano(m,.42))
tail=rng.standard_normal(N)*np.exp(-np.arange(N)/R/.75); tail[int(4*R):]=0
wet=np.fft.irfft(np.fft.rfft(song)*np.fft.rfft(tail),N); song=song/abs(song).max()+.45*wet/abs(wet).max()
save('Music_Story',song,.8,True)
T=6.; N=int(T*R); t=np.arange(N)/R; save('Rumble',air(28,90)+.35*air(70,240)*(.6+.4*np.sin(2*np.pi*3/T*t)),.85,True)
T=7.; N=int(T*R); t=np.arange(N)/R; crowd=np.zeros(N)
for i in range(16):                                         # many far voices, each a falling "ah"
    at=rng.uniform(0,4.6); u=np.maximum(0,t-at); L=rng.uniform(1.1,2.2); f=rng.uniform(260,620)*(1+.16*np.exp(-u/.18)-.22*u/L); ph=2*np.pi*np.cumsum(f*(1+.012*np.sin(2*np.pi*5.5*u)))/R
    e=(t>=at)*np.sin(np.pi*np.clip(u/L,0,1))**1.2; crowd+=rng.uniform(.4,1)*e*sum(np.sin(k*ph)*np.exp(-((k*f-900)/700)**2) for k in range(1,6))
tail=rng.standard_normal(N)*np.exp(-t/.9); wet=np.fft.irfft(np.fft.rfft(crowd)*np.fft.rfft(tail),N); save('Voices',.25*crowd/abs(crowd).max()+wet/abs(wet).max(),.6)
