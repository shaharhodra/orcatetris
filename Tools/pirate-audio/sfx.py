import numpy as np
from scipy.io import wavfile
from scipy.signal import butter,sosfilt,fftconvolve
R=44100;g=np.random.default_rng(7)
def t(d):return np.arange(int(d*R))/R
def lp(x,f):return sosfilt(butter(2,f,fs=R,output='sos'),x)
def hp(x,f):return sosfilt(butter(2,f,'high',fs=R,output='sos'),x)
def bp(x,a,b):return sosfilt(butter(2,[a,b],'band',fs=R,output='sos'),x)
def slide(a,b,k,d):
    q=t(d);return np.sin(2*np.pi*np.cumsum(b+(a-b)*np.exp(-q*k))/R)
def verb(x,d,wet,f=3500):
    q=t(d);ir=lp(g.normal(size=len(q)),f)*np.exp(-q*5/d);ir[:int(.012*R)]=0;ir/=np.sqrt((ir**2).sum())
    y=fftconvolve(x,ir);y[:len(x)]*=1;o=wet*y;o[:len(x)]+=x;return o
def boom(size=1.,crack=1.):
    d=1.5*size;q=t(d);n=g.normal(size=len(q))
    body=lp(n,900)*np.exp(-q*9/size)*3+lp(n,240)*np.exp(-q*3.6/size)*4.5
    sub=slide(150,36,16/size,d)*np.exp(-q*5/size)*1.5
    c=hp(g.normal(size=len(q)),1500)*np.exp(-q*70)*.8*crack
    return np.tanh((body+sub+c)*1.5)
def mix(*p):
    L=max(int(a*R)+len(x) for a,x,_ in p);o=np.zeros(L)
    for a,x,v in p:o[int(a*R):int(a*R)+len(x)]+=x*v
    return o
def wood(f,d=.16):
    q=t(d);return sum(np.sin(2*np.pi*f*m*q)*np.exp(-q*k)*v for m,k,v in((1,32,1),(2.42,55,.5),(4.1,90,.25)))+lp(g.normal(size=len(q)),1800)*np.exp(-q*110)*1.2
def coin(f):
    q=t(.5);return sum(np.sin(2*np.pi*f*m*q)*np.exp(-q*k)*v for m,k,v in((1,9,.6),(1.51,12,.45),(2.76,16,.35),(4.2,26,.2)))
def splash(d=1.):
    q=t(d);return bp(g.normal(size=len(q)),500,5000)*np.minimum(q/.03,1)*np.exp(-q*5)*1.4
def save(n,x,pk=.85):
    x=x-x.mean();x=x/np.abs(x).max()*pk;f=int(.03*R);x[-f:]*=np.linspace(1,0,f)
    e=np.abs(x)>.002;x=x[:np.nonzero(e)[0][-1]+1];x[-200:]*=np.linspace(1,0,200)
    wavfile.write(f'/tmp/out/{n}.wav',R,(x*32767).astype('int16'));print(n,round(len(x)/R,2))
save('cannon_1',verb(boom(.8),1.4,.35))
save('cannon_2',verb(mix((0,boom(.8),1),(.17,boom(.95),.95)),1.6,.4))
save('cannon_3',verb(mix((0,boom(.8),.9),(.13,boom(.9),.95),(.29,boom(1.15),1.1)),1.9,.45))
save('broadside',verb(mix((0,boom(.8),.8),(.11,boom(.8),.85),(.2,boom(.9),.85),(.33,boom(.9),.9),(.47,boom(1.3),1.2),(.8,splash(),.25)),2.2,.5))
save('cannon_far',lp(verb(boom(1.1,.2),2.,.9,1200),900))
save('place',verb(mix((0,wood(170),1),(.018,wood(250,.1),.4)),.25,.2),.7)
save('pick',verb(wood(420,.09),.15,.12),.45)
save('button',verb(mix((0,wood(300,.1),.9),(.03,coin(2100),.12)),.2,.15),.55)
save('coins',verb(mix(*[(i*.055+g.random()*.02,coin(1700+g.random()*1500),.6) for i in range(9)]),.4,.2),.55)
save('splash',verb(splash(),.6,.3),.6)
def bell(f=620):
    q=t(1.8);return sum(np.sin(2*np.pi*f*m*q)*np.exp(-q*k)*v for m,k,v in((1,2.4,.8),(2.0,3.4,.5),(2.74,4.5,.45),(5.4,9,.25),(.5,2,.3)))
save('bell',verb(mix((0,bell(),1),(.28,bell(),.9)),1.,.25),.6)
save('game_over',verb(mix((0,bell(310),1),(.9,bell(310),.8),(1.0,boom(1.2,.2),.5)),1.8,.4),.75)
# small cues, and two short tunes on the soundfont
save('hint',verb(mix((0,coin(1900),.7),(.07,coin(2500),.6)),.4,.25),.4)
save('symbol_grow',verb(mix((0,wood(520,.09),.6),(0,coin(1500),.35)),.2,.15),.45)
save('symbol_reached',verb(mix((0,coin(2300),.8),(.02,wood(260,.1),.5)),.25,.15),.55)
import mido,subprocess,os,tempfile
def tune(name,notes,pk,guns=()):
    d=tempfile.mkdtemp();mf=mido.MidiFile(ticks_per_beat=480);tr=mido.MidiTrack();mf.tracks.append(tr);ev=[]
    tr.append(mido.MetaMessage('set_tempo',tempo=mido.bpm2tempo(168)))
    for c,p in((0,21),(1,40),(2,43),(3,61)):tr.append(mido.Message('program_change',channel=c,program=p))
    for c,n,t,l in notes:ev+=[(int(t*240),1,c,n),(int((t+l*.92)*240),0,c,n)]
    last=0
    for t,on,c,n in sorted(ev):tr.append(mido.Message('note_on',channel=c,note=n,velocity=104*on,time=t-last));last=t
    mf.save(d+'/a.mid')
    subprocess.run(['fluidsynth','-ni','-q','-g','0.6','-r','44100','-F',d+'/a.wav','/usr/share/sounds/sf2/FluidR3_GM.sf2',d+'/a.mid'],check=True,stdout=subprocess.DEVNULL)
    x=wavfile.read(d+'/a.wav')[1].astype(float).mean(1);x/=np.abs(x).max();x=x[:int(3.4*R)]
    save(name,mix((0,x,1),*[(t,boom(.9),.6) for t in guns]),pk)
# D major lift: win; two bars of the same, shorter, for the next level and the good-news popup
W=[(62,0,1),(66,1,1),(69,2,1),(74,3,2),(69,5,1),(74,6,1),(76,7,1),(78,8,4)]
tune('level_complete',[(c,n+o,t,l) for n,t,l in W for c,o in((0,0),(1,0))]+[(2,38,0,3),(2,45,3,3),(2,38,6,2),(2,38,8,4),(3,62,8,4),(3,66,8,4),(3,69,8,4)],.75,(1.43,))
N=[(69,0,1),(74,1,1),(78,2,2)]
tune('next_level',[(0,n,t,l) for n,t,l in N]+[(2,38,0,2),(2,45,2,2)],.6)
tune('good_news',[(c,n,t,l) for n,t,l in[(66,0,1),(69,1,1),(74,2,1),(78,3,3)] for c in(0,1)]+[(2,38,0,3),(2,38,3,3),(3,62,3,3),(3,66,3,3),(3,69,3,3)],.7)
