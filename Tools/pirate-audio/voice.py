import json,sys,numpy as np,onnxruntime as ort
from scipy.io import wavfile
from scipy.signal import resample_poly,butter,sosfilt,fftconvolve
K='/tmp/kok/';V=json.load(open(K+'tokenizer.json'))['model']['vocab']
so=ort.SessionOptions();so.intra_op_num_threads=4
S=ort.InferenceSession(K+'model.onnx',so)
R=44100;g=np.random.default_rng(1)
L={'combo':"ˈɑːɹɹ, kˈɑːmbˌoʊ!",'great':"ˈɑːɹɹ, ɡɹˈeɪːt!",'amazing':"ˈɑːɹɹ, ɐmˈeɪːzɪŋ!",'clean_sweep':"klˈiːn swˈiːp — mˈeɪti!",'new_best':"njˈuː bˈɛst, kˈæptɪn!"}
def tts(ph,v,sp):
    ids=[V[c] for c in ph if c in V];st=np.fromfile(K+f'voices/{v}.bin','<f4').reshape(-1,1,256)[len(ids)]
    return S.run(None,{'input_ids':np.array([[0,*ids,0]],np.int64),'style':st,'speed':np.array([sp],np.float32)})[0].ravel()
def pirate(x,down):
    # lower and bigger: slowed down by `down`, so the speech is made faster to match
    a=int(round(100*down));x=resample_poly(x,44100//300*a,24000//300*100).astype(float)
    e=np.abs(x)>.02*np.abs(x).max();i=np.nonzero(e)[0];x=x[max(0,i[0]-400):i[-1]+2500];x/=np.abs(x).max()
    q=np.arange(len(x))/R
    n=sosfilt(butter(2,55,fs=R,output='sos'),g.normal(size=len(x)));n/=np.abs(n).max()
    gr=1-.38*(.5+.5*np.sin(2*np.pi*(62*q+1.5*np.cumsum(n)/R*20)))          # gravel
    y=np.tanh(x*gr*2.6)
    y+=.5*sosfilt(butter(2,[90,260],'band',fs=R,output='sos'),y)             # chest
    y+=.25*sosfilt(butter(2,[2200,4500],'band',fs=R,output='sos'),y)         # bite
    d=int(.35*R);ir=sosfilt(butter(2,3000,fs=R,output='sos'),g.normal(size=d))*np.exp(-np.arange(d)/R*13);ir/=np.sqrt((ir**2).sum())
    w=fftconvolve(y,ir)*.22;w[:len(y)]+=y;w=np.tanh(w/np.abs(w).max()*1.7);w*=.92/np.abs(w).max();w[-400:]*=np.linspace(1,0,400);return w
if __name__=='__main__':
    for v,d in(('am_fenrir',1.14),('bm_george',1.12),('bm_lewis',1.05),('am_santa',1.08)):
        for k,ph in L.items():
            y=pirate(tts(ph,v,1.0*d),d);wavfile.write(f'/tmp/kok/{v}_{k}.wav',R,(y*32767).astype('int16'));print(v,k,round(len(y)/R,2))
