"""Offline mastering for a single bank of ElevenLabs generations. No network calls."""
import json
from pathlib import Path
import subprocess
import sys
import wave
import numpy as np

root=Path(__file__).resolve().parents[1]
source=Path(sys.argv[1])
out=root/'Game/Assets/Resources/Sound'
out.mkdir(exist_ok=True)
spec=json.loads((root/'Art/audio.json').read_text())
rate=44100

def load(name,channels):
    f=source/(name+'.mp3')
    data=subprocess.check_output(['ffmpeg','-v','error','-i',str(f),'-ac',str(channels),
                                  '-ar',str(rate),'-f','f32le','-'])
    return np.frombuffer(data,dtype='<f4').reshape(-1,channels).copy()

def target(x,rms):
    x-=np.mean(x,axis=0)
    x*=rms/max(np.std(x),1e-6)
    return x

def write(name,x):
    y=np.tanh(x)*.925
    assert np.isfinite(y).all() and np.std(y)>.011, name
    print('%-10s %6.2fs   %5.1f dB RMS  %5.1f dB peak'%(name,len(x)/rate,20*np.log10(np.std(y)),20*np.log10(np.max(abs(y)))),flush=True)
    with wave.open(str(out/(name+'.wav')),'wb') as f:
        f.setnchannels(x.shape[1])
        f.setsampwidth(2)
        f.setframerate(rate)
        f.writeframes((y*32767).astype('<i2').tobytes())

# Each layer is a cut of another clip from this same session.
layers={
    'Rook':('Hit',.5,.91),'Harrier':('Atlas',.38,1.55),
    'Jackal':('Hit',.32,1.2),'Click':('Dry',.36,1.94),
    'Osprey':('Bull',.18,.62),'Mammoth':('Open',.18,1.42)
}
lengths={'Hit':.24,'Click':.132,'Rook':.33,'Jackal':.148,'Harrier':.26,
         'Atlas':.165,'Mammoth':.57,'Bull':.29,'Osprey':.81}
sounds={}
for name in spec['effects']:
    x=load(name,1)
    start=np.flatnonzero(abs(x[:,0])>np.max(abs(x))*.09)[0]
    if name!='Air':x=x[max(0,start-72):]
    x=x[:int(rate*lengths.get(name,10))]
    sounds[name]=target(x,.16)
for name,orig in sounds.items():
    x=orig.copy()
    if name in layers:
        part,vol,speed=layers[name]
        extra=sounds[part][:,0]
        times=np.arange(len(x))*speed
        x[:,0]+=vol*np.interp(times,np.arange(len(extra)),extra,right=0)
    if name=='Air':
        n=rate//2
        a=np.linspace(0,np.pi/2,n)[:,None]
        x[-n:]=x[-n:]*np.cos(a)+x[:n]*np.sin(a)
        x=x[n:]
    else:
        n=min(len(x)//2,int(.09*rate))
        x[-n:]*=np.linspace(1,0,n)[:,None]
        x[:35]*=np.linspace(0,1,35)[:,None]
    write(name,x)
# The shared 4s bridge runs under the overlapping tracks. The ambient source
# continues across the midpoint while the incoming player fades up.
for i,title in enumerate(spec['songs']):
    name='Shift'+str(i)
    x=target(load(name,2),.136)
    n=4*rate
    assert len(x)>60*rate
    a=np.linspace(0,1,n,dtype='f')[:,None]
    bed=sounds['Air'][:n]*.245
    x[:n]=x[:n]*(.4+.6*a)+bed*(1-a)
    x[-n:]=x[-n:]*(1-.6*a)+bed*a
    write(name,x)
