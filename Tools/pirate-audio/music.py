import mido,subprocess
T=480;E=T//2
N={'C':0,'D':2,'E':4,'F':5,'G':7,'A':9,'B':11}
def p(s):
    k=N[s[0]];s=s[1:]
    if s[0]=='#':k+=1;s=s[1:]
    elif s[0]=='b':k-=1;s=s[1:]
    return 12*(int(s)+1)+k
def mel(t):return [(None if a[0]=='r' else p(a.split(':')[0]),int(a.split(':')[1])) for a in t.split()]
A="D5:2 A4:1 F4:2 A4:1 D5:1 E5:1 F5:1 E5:2 D5:1 C5:2 G4:1 E4:2 G4:1 C5:1 D5:1 E5:1 D5:2 C5:1 D5:2 Bb4:1 F4:2 Bb4:1 A4:1 Bb4:1 C5:1 A4:2 F4:1 E4:2 G4:1 A4:1 G4:1 E4:1 "
A1=mel(A+"D4:3 D4:2 A4:1");A2=mel(A+"D4:5 r:1")
B=mel("F5:3 F5:2 E5:1 G5:2 E5:1 C5:3 F5:2 E5:1 D5:2 A4:1 C5:3 A4:3 Bb4:2 C5:1 D5:2 F5:1 C5:2 A4:1 F4:2 A4:1 G4:1 A4:1 Bb4:1 A4:2 C#5:1 D5:5 r:1")
C=mel("D4:3 D4:2 F4:1 E4:3 C4:3 D4:2 E4:1 F4:2 G4:1 A4:6 Bb4:3 A4:2 G4:1 A4:3 F4:3 G4:2 F4:1 E4:2 C#4:1 D4:6")
cA=['D-','D-','C','C','Bb','F','A','D-'];cB=['F','C','D-','A-','Bb','F','A','D-'];cC=['D-','C','D-','A-','G-','F','A','D-']
def ch(c):
    m=c.endswith('-');r=p(c.rstrip('-')+'3')
    if r>57:r-=12
    return [r,r+(3 if m else 4),r+7]
ev=[]
def note(c,n,t,d,v):
    ev.append((t,1,c,n,v));ev.append((t+d,0,c,n,0))
import random;random.seed(3)
def play(c,m,t0,v,tr=0):
    t=t0
    for n,d in m:
        if n:note(c,n+tr,t+random.randint(0,8),int(d*E*.88),v+(8 if (t-t0)%(3*E)==0 else 0)+random.randint(-4,4))
        t+=d*E
# channel: program,pan,vol
P={0:(21,54,84),1:(40,78,80),2:(78,88,62),3:(43,64,112),4:(24,34,84),5:(52,64,96),6:(48,64,60),7:(116,60,100),8:(105,96,60)}
def back(t0,ch8,strum=1,drum=1,taiko=1,pad=0):
    for b,c in enumerate(ch8):
        t=t0+b*6*E;x=ch(c)
        note(3,x[0]-12,t,int(2.6*E),104);note(3,x[2]-24 if x[2]-24>=28 else x[2]-12,t+3*E,int(2.4*E),92)
        if strum:
            for o in (2,5):
                for i,n in enumerate(x):note(4,n+12 if i==0 else n,t+o*E+i*10,E,74)
            for i,n in enumerate(x):note(4,n,t+i*10,E,62)
        if pad:
            for n in x:note(6,n+12,t,6*E-20,60)
        if taiko:
            note(7,45,t,E,104);note(7,50,t+3*E,E,74)
            if b%4==3:note(7,50,t+4*E,E,70);note(7,50,t+5*E,E,84)
        if drum:
            note(9,54,t+2*E,60,54);note(9,54,t+5*E,60,62)
            note(9,39,t+3*E,60,44)
def song(t):
    L=8*6*E
    secs=[]
    play(0,A1,t,86);back(t,cA,taiko=0);t+=L
    play(0,A2,t,88);play(8,A2,t,60);back(t,cA);t+=L
    play(2,B,t,84);play(0,B,t,58,-12);back(t,cB,pad=1);t+=L
    play(2,B,t,84);play(1,B,t,80);back(t,cB,pad=1);t+=L
    play(5,C,t,100,-12);play(5,C,t,84);back(t,cC,strum=0,drum=0);t+=L
    play(5,C,t,100,-12);play(1,C,t,84,12);back(t,cC,drum=1,pad=1);t+=L
    play(1,A1,t,92);play(0,A1,t,76);back(t,cA,pad=1);t+=L
    play(1,A2,t,92);play(2,A2,t,66,12);play(0,A2,t,76);back(t,cA,pad=1);t+=L
    return t
end=song(0);end2=song(end)
mf=mido.MidiFile(ticks_per_beat=T);tr=mido.MidiTrack();mf.tracks.append(tr)
bpm=152 # quarter; dotted quarter ~101
tr.append(mido.MetaMessage('set_tempo',tempo=mido.bpm2tempo(bpm)))
for c,(g,pan,vol) in P.items():
    tr.append(mido.Message('program_change',channel=c,program=g))
    for k,v in((10,pan),(7,vol),(91,60)):tr.append(mido.Message('control_change',channel=c,control=k,value=v))
last=0
for t,on,c,n,v in sorted(ev):
    tr.append(mido.Message('note_on',channel=c,note=n,velocity=max(0,min(127,v)),time=t-last));last=t
mf.save('m.mid')
sec=end/T*60/bpm;print('loop',sec)
subprocess.run(['fluidsynth','-ni','-q','-g','0.5','-r','44100','-F','m.wav','/usr/share/sounds/sf2/FluidR3_GM.sf2','m.mid'],check=True,stdout=subprocess.DEVNULL)
import numpy as np;from scipy.io import wavfile
r,x=wavfile.read('m.wav');n=round(sec*r);y=x[n:2*n].astype(float)/32768;y=np.tanh(y/np.abs(y).max()*1.5);y*=.8/np.abs(y).max()
wavfile.write('/tmp/out/music.wav',r,(y*32767).astype('int16'));print(len(y)/r,20*np.log10(np.sqrt((y**2).mean())))
