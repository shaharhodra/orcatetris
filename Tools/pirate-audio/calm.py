# Three calm background tunes, written for this game and played on the FluidR3 GM soundfont (MIT).
import mido,subprocess,tempfile,random,sys,numpy as np
from multiprocessing import Pool
from scipy.io import wavfile
from scipy.signal import butter,sosfiltfilt
R=44100;SF='/usr/share/sounds/sf2/FluidR3_GM.sf2'
N={'C':0,'D':2,'E':4,'F':5,'G':7,'A':9,'B':11}
def p(s):
    k=N[s[0]];s=s[1:]
    if s[0] in '#b':k+=1 if s[0]=='#' else -1;s=s[1:]
    return 12*(int(s)+1)+k
Q={'':(0,4,7),'m':(0,3,7),'2':(0,2,7),'M7':(0,4,11),'m7':(0,3,10)}
def chord(c):
    i=2 if len(c)>1 and c[1] in '#b' else 1
    r=p(c[:i]+'3');r-=12 if r>55 else 0
    return r,Q[c[i:]]
def mel(t):return [(None if a[0]=='r' else p(a.split(':')[0]),float(a.split(':')[1])) for a in t.split()]
class Song:
    def __init__(s,seed):s.ev=[];s.g=random.Random(seed)
    def n(s,c,k,t,d,v):
        t+=s.g.uniform(0,.03);s.ev+=[(t,1,c,k,int(max(1,min(127,v+s.g.randint(-5,5))))),(t+d,0,c,k,0)]
    def play(s,c,m,t,v,tr=0):
        for k,d in m:
            if k:s.n(c,k+tr,t,d*.96,v)
            t+=d
    def arp(s,c,ch,t,bar,v,pat,step,up=0):
        r,q=chord(ch);tones=[r,r+q[2],r+12,r+12+q[1],r+12+q[2],r+24]
        for i,j in enumerate(pat):
            if j>=0 and i*step<bar:s.n(c,tones[j]+up,t+i*step,step*2.6,v+(7 if i==0 else 0))
    def pad(s,c,ch,t,bar,v,up=12):
        r,q=chord(ch)
        for i in q:s.n(c,r+i+up,t,bar*1.02,v)
    def bass(s,c,ch,t,bar,v):
        r=chord(ch)[0]-12;s.n(c,r if r>=33 else r+12,t,bar*.95,v)
def render(name,s,length,bpm,prog,wave,rms=-20.):
    # A note still sounding when the same key comes again ends just before it, or its "off" would cut the new one.
    notes=sorted((s.ev[i][0],s.ev[i][2],s.ev[i][3],s.ev[i+1][0],s.ev[i][4]) for i in range(0,len(s.ev),2));first={};ev=[]
    for t,c,k,e,v in reversed(notes):
        nxt=first.get((c,k),length+min(q[0] for q in notes if q[1:3]==(c,k)));first[c,k]=t
        ev+=[(t,1,c,k,v),(max(t+.05,min(e,nxt-.04)),0,c,k,0)]
    s.ev=ev
    mf=mido.MidiFile(ticks_per_beat=480);tr=mido.MidiTrack();mf.tracks.append(tr)
    tr.append(mido.MetaMessage('set_tempo',tempo=mido.bpm2tempo(bpm)))
    for c,(g,pan,vol,rev) in prog.items():
        tr.append(mido.Message('program_change',channel=c,program=g))
        for k,v in((10,pan),(7,vol),(91,rev),(93,20)):tr.append(mido.Message('control_change',channel=c,control=k,value=v))
    last=0
    for t,on,c,k,v in sorted([(int((e[0]+o)*480),*e[1:]) for o in(0,length) for e in s.ev],key=lambda e:(e[0],e[1])):
        tr.append(mido.Message('note_on',channel=c,note=k,velocity=v,time=t-last));last=t
    d=tempfile.mkdtemp();mf.save(d+'/a.mid')
    subprocess.run(['fluidsynth','-ni','-q','-g','0.5','-r',str(R),'-o','synth.reverb.room-size=0.75','-o','synth.reverb.level=0.7','-F',d+'/a.wav',SF,d+'/a.mid'],check=True,stdout=subprocess.DEVNULL)
    x=wavfile.read(d+'/a.wav')[1].astype(float)/32768;n=round(length*60/bpm*R)
    lo=lambda f:sosfiltfilt(butter(1,f,fs=R,output='sos'),x,axis=0)
    x=.6*x+.4*lo(2600)-.55*lo(170)                          # softer on top, and less of the bass that phones can't play
    y=x[n:2*n].copy()                                       # second time round: the tails of the first are in it
    k=R//10;f=np.linspace(0,1,k)[:,None];y[-k:]=y[-k:]*(1-f)+x[n-k:n]*f   # end as the first pass did, right into the start
    y/=np.sqrt((y**2).mean())
    if wave:                                                # surf, made periodic so the loop has no seam
        g=np.random.default_rng(5);f=np.fft.rfftfreq(n,1/R);w=np.zeros((n,2));q=np.arange(n)/n
        sh=1/np.maximum(f,120)**.9*(f>90)/(1+(f/1800)**2);k=round(n/R/9.5)
        for ch in(0,1):
            z=np.fft.irfft(np.fft.rfft(g.normal(size=n))*sh,n);z/=z.std()
            w[:,ch]=z*(.25+.75*(.5+.5*np.sin(2*np.pi*(k*q+.06*ch)+1.1*np.sin(2*np.pi*3*q)))**2)
        y+=wave*w
    y*=10**(rms/20)/np.sqrt((y**2).mean());pk=np.abs(y).max()
    if pk>.8:y=np.where(np.abs(y)>.5,np.sign(y)*(.5+.4*np.tanh((np.abs(y)-.5)/.4)),y)
    wavfile.write(f'/tmp/out/{name}.wav',R,(y*32767).astype('int16'))
    print(name,'len',round(n/R,1),'peak',round(np.abs(y).max(),2),'seam',round(float(np.abs(y[0]-y[-1]).max()),4),'notes/s',round(len(s.ev)/2/(n/R),2),flush=True)

def harbour():      # 1: a slow 6/8 in D, harp and guitar, a soft flute that comes and goes
    s=Song(1);B=3   # a bar is 3 beats (6 eighths)
    A=['D','G','D','A2','Bm','G','Em','A'];C=['G','D','Em','Bm','G','D','A2','D'];E=['Bm7','GM7','D','A2','Bm7','GM7','A2','D']
    m1=mel("F#4:1.5 A4:1.5 B4:2 A4:1 F#4:3 E4:3 D4:1.5 F#4:1.5 G4:2 F#4:1 E4:3 r:3")
    m2=mel("F#4:1.5 A4:1.5 D5:2 B4:1 A4:3 E4:1.5 F#4:1.5 D4:3 r:3 E4:1.5 G4:1.5 E4:3")
    m3=mel("B4:2 D5:1 A4:3 G4:1.5 B4:1.5 F#4:3 B4:1.5 D5:1.5 A4:2 F#4:1 E4:3 D4:3")
    t=0
    for ch,m,c,pad in((A,None,0,0),(A,m1,2,0),(A,m2,2,1),(C,m3,3,1),(E,None,0,1),(A,m1,3,1),(C,m3,2,1),(E,None,0,0)):
        for b,x in enumerate(ch):
            s.arp(0,x,t+b*B,B,50,[0,1,2,3,2,1] if b%2==0 else [0,1,2,4,3,1],.5)
            if pad:s.pad(4,x,t+b*B,B,38)
            s.bass(5,x,t+b*B,B,56)
            if m is None and b%4==3:s.n(1,chord(x)[0]+24,t+b*B+1.5,1.5,46);s.n(1,chord(x)[0]+31,t+b*B+2,1.5,40)
        if m:s.play(c,m,t,58 if c==2 else 52)
        t+=8*B
    render('calm_1',s,t,84,{0:(46,54,88,75),1:(46,84,70,85),2:(73,72,66,85),3:(24,44,92,60),4:(49,64,52,80),5:(32,64,80,40)},0)
def nightwatch():   # 2: a quiet dorian waltz, finger-picked guitar and a far concertina
    s=Song(2);B=3
    A=['Dm','C','Dm','Am','F','C','Dm','Dm'];C=['F','C','G','Dm','Bb','F','Am','Dm'];E=['Dm7','G','Dm7','G','Bb','C','Dm','Dm']
    m1=mel("D4:2 F4:1 E4:3 A4:2 G4:1 E4:3 F4:2 A4:1 G4:2 E4:1 D4:3 r:3")
    m2=mel("A4:3 G4:2 E4:1 G4:2 B4:1 A4:3 F4:2 D4:1 F4:3 E4:2 C4:1 D4:3")
    m3=mel("r:3 r:3 A4:2 G4:1 F4:1 G4:2 D4:3 E4:3 D4:3 r:3")
    t=0
    for ch,m,c,pad in((A,None,0,0),(A,m1,1,0),(C,m2,1,1),(E,m3,2,1),(A,None,0,1),(A,m1,2,1),(C,m2,1,1),(E,m3,2,0)):
        for b,x in enumerate(ch):
            s.arp(0,x,t+b*B,B,56,[0,2,3,1,3,2] if b%2==0 else [0,2,4,3,2,-1],.5)
            if pad:s.pad(4,x,t+b*B,B,36)
            if b%2==0:s.bass(5,x,t+b*B,B*1.8 if ch[b+1]==x else B,54)
        if m:s.play(c,m,t,50)
        t+=8*B
    render('calm_2',s,t,92,{0:(24,58,98,60),1:(23,76,56,85),2:(42,50,70,80),4:(48,64,46,85),5:(32,64,82,40)},.22)
def opensea():      # 3: hardly a tune at all: long chords, surf and a few drops of harp and kalimba
    s=Song(3);B=4;g=random.Random(11);pent=[62,64,66,69,71,74,76,78]
    ch=['D','D','GM7','GM7','Bm7','Bm7','A2','A2','Em7','Em7','GM7','GM7','D','D','A2','A2']
    t=0
    for part in range(3):
        for b,x in enumerate(ch):
            T=t+b*B;r,q=chord(x)
            if b%2==0:s.pad(4,x,T,B*2,44);s.bass(5,x,T,B*1.9,50)
            s.arp(0,x,T,B,42,[0,-1,1,-1,2,-1,3,-1] if b%2==0 else [4,-1,3,-1,2,-1,-1,-1],.5)
            if (b+part)%4 in(1,2):                            # drops: two or three notes that fit the chord
                ok=[k for k in pent if min((k-r-i)%12 for i in q)==0 or (k-r)%12 in(2,9)]
                i=g.randrange(len(ok))
                for j in range(g.choice((2,3))):
                    s.n(1 if part!=1 else 2,ok[i],T+1+j*1.0,2.4,46-4*j);i=max(0,min(len(ok)-1,i+g.choice((-1,1))))
        t+=len(ch)*B
    render('calm_3',s,t,76,{0:(46,50,74,85),1:(108,82,52,95),2:(46,84,76,90),4:(89,64,58,80),5:(32,64,76,40)},.4)
if __name__=='__main__':
    with Pool(3) as P:[r.get() for r in [P.apply_async(f) for f in(harbour,nightwatch,opensea)]]
