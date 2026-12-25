# The combo's own sounds: ten steps, each fuller than the one before, in D minor like the music; and the pirate's calls.
import sys,os
import numpy as np
sys.argv=['x']
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'sfx.py')).read()
exec(src.split("# D major lift")[0].split("save('cannon_1'")[0])                         # its helpers
exec("import mido,subprocess,os,tempfile\n"+src[src.index("def tune("):src.index("# D major lift")])
D=[62,65,67,69,72,74,77,79,81,84,86,89]                                                 # D minor pentatonic, up from D4
ACC,FID,BASS,BRASS=0,1,2,3
_save=save
def save(n,x,pk=.85):                                                                    # none rings on into the next move
    k=int(1.75*R);x=x[:k].copy();f=int(.5*R)
    if len(x)==k:x[-f:]*=np.linspace(1,0,f)**2
    _save(n,x,pk)
def run(start,n,step,chs,up=0):return [(c,D[start+i]+up,i*step,step*1.1 if i<n-1 else 2.6) for i in range(n) for c in chs]
def chord(t,l,ks,chs):return [(c,k,t,l) for k in ks for c in chs]
def steps():
    tune('combo_2',run(2,2,.5,[ACC]),.42)
    tune('combo_3',run(2,3,.5,[ACC])+[(BASS,38,0,2)],.47)
    tune('combo_4',run(3,3,.5,[ACC,FID])+[(BASS,38,0,1),(BASS,45,1,2)],.52)
    tune('combo_5',run(2,4,.4,[ACC,FID])+chord(1.6,2.4,[50,57,62],[BRASS])+[(BASS,38,0,1.6),(BASS,38,1.6,2)],.6,(.29,))
    tune('combo_6',run(4,4,.4,[ACC,FID])+chord(1.6,2.4,[53,60,65],[BRASS])+[(BASS,41,0,1.6),(BASS,41,1.6,2)],.62)
    tune('combo_7',run(4,5,.35,[ACC,FID])+chord(1.4,2.6,[55,62,67],[BRASS])+[(BASS,43,0,1.4),(BASS,43,1.4,2)],.65,(.25,))
    tune('combo_8',run(5,6,.3,[ACC,FID])+chord(1.5,2.8,[57,62,65,69],[BRASS])+[(BASS,45,0,1.5),(BASS,38,1.5,2.5)],.68,(.27,))
    # From nine on, three that take turns.
    tune('combo_top_1',run(4,7,.25,[ACC,FID])+chord(0,1.4,[50,57,62],[BRASS])+chord(1.5,3,[53,60,65,69],[BRASS])+[(BASS,38,0,1.5),(BASS,41,1.5,3)],.72,(.0,.27))
    tune('combo_top_2',[(c,k,i*.3,.3) for i,k in enumerate([74,77,81,77,81,86]) for c in(ACC,FID)]+[(ACC,89,1.8,2.6),(FID,86,1.8,2.6)]+chord(1.8,3,[55,62,67,70],[BRASS])+[(BASS,43,0,1.8),(BASS,43,1.8,3)],.72,(.32,.45))
    tune('combo_top_3',chord(0,.6,[57,62,65],[BRASS])+chord(.75,.6,[60,65,69],[BRASS])+chord(1.5,3.2,[62,65,69,74],[BRASS])+run(5,6,.25,[FID,ACC])+[(BASS,45,0,.7),(BASS,41,.75,.7),(BASS,38,1.5,3)],.75,(.0,.13,.27))
L={ # the same word as on the screen is always in the call
 'voice_combo_2':("kˈɑːmboʊ, mˈeɪti!",1.0),
 'voice_yoho_1':("jˈoʊ hˈoʊ hˈoʊ!",1.0),'voice_yoho_2':("jˈoʊ hˈoʊ hˈoʊ, mˈeɪti!",1.0),
 'voice_fire_1':("fˈaɪɚ!",.95),'voice_fire_2':("fˈaɪɚ ðə kˈænənz!",1.05),
 'voice_kraken_1':("ɹɪlˈiːs ðə kɹˈækən!",1.05),'voice_kraken_2':("ɪts ðə kɹˈækən!",1.05),
 'voice_legend_1':("lˈɛdʒəndˌɛɹi, kˈæptɪn!",1.0),'voice_legend_2':("ɐ lˈɛdʒənd ʌvðə sˈiː!",1.05)}
if __name__=='__main__':
    from concurrent.futures import ThreadPoolExecutor
    steps()
    if os.path.exists('/tmp/kok/model.onnx'):
        import voice
        for k,(ph,sp) in L.items():
            y=voice.pirate(voice.tts(ph,'bm_lewis',sp*1.05),1.05);wavfile.write(f'/tmp/out/{k}.wav',R,(y*32767).astype('int16'));print(k,round(len(y)/R,2))
