"""Assemble the editor's preview with an offline mix of the procedural sound set."""
from pathlib import Path
import subprocess, imageio_ffmpeg, numpy as np
from scipy.io import wavfile
base=Path(__file__).resolve().parents[1]
temp=base/'Library'/'DrawPreview'
out=base/'Preview'
out.mkdir(exist_ok=True)
sr=44100
events=[line.split() for line in (temp/'sound.txt').read_text().splitlines()]
frames=1+int(events[-1][0])
mix=np.zeros(sr*frames//30)
from functools import lru_cache
@lru_cache(None)
def load(name):
    rate,x=wavfile.read(base/'Assets'/'Resources'/(name+'.wav'))
    assert rate==sr
    return x/32768.
def play(at,name,vol,pitch=1):
    clip=load(name)
    clip=np.interp(np.arange(0,len(clip),pitch),np.arange(len(clip)),clip)
    k=int(at*sr)
    mix[k:k+len(clip)]+=clip[:len(mix)-k]*vol
levels=np.zeros(frames)
for frame,name,vol,pitch in events:
    if name=='Blower':
        levels[int(frame)]=float(vol)
    else:
        play(int(frame)/30,name,float(vol),float(pitch))
mix+=np.resize(load('Blower'),len(mix))*np.interp(np.arange(len(mix))*30/sr,np.arange(frames),levels)
wavfile.write(temp/'mix.wav',sr,(np.clip(mix,-1,1)*32000).astype(np.int16))
subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),'-y','-loglevel','error','-framerate','30','-i',str(temp/'%04d.jpg'),'-i',str(temp/'mix.wav'),'-frames:v',str(frames),'-c:v','libx264','-threads','6','-preset','veryfast','-crf','17','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k','-movflags','+faststart',str(out/'MarkSix.mp4')],check=True)
