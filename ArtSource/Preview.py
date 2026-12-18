"""Assemble the editor's preview with an offline mix of the procedural sound set."""
from pathlib import Path
import subprocess, imageio_ffmpeg, numpy as np
from scipy.io import wavfile
base=Path(__file__).resolve().parents[1]
temp=base/'Library'/'DrawPreview'
out=base/'Preview'
out.mkdir(exist_ok=True)
sr=44100
mix=np.zeros(sr*20)
rng=np.random.default_rng(131)
def load(name):
    rate,x=wavfile.read(base/'Assets'/'Resources'/(name+'.wav'))
    assert rate==sr
    return x/32768.
def play(at,name,vol,pitch=1):
    clip=load(name)
    clip=np.interp(np.arange(0,len(clip),pitch),np.arange(len(clip)),clip)
    k=int(at*sr)
    mix[k:k+len(clip)]+=clip[:len(mix)-k]*vol
t=np.arange(len(mix))/sr
mix+=np.resize(load('Blower'),len(mix))*.31*np.clip((t-1.5)/.85,0,1)*np.clip((19.2-t)/2,0,1)
play(1,'Latch',.62)
for s in (6.7,14.2):
    play(s,'Lift',.32)
    play(s+4.39,'Latch',.41)
    play(s+5.2,'Chime',.38,1 if s<10 else 1.5)
time=1.47
while time<19.35:
    play(time,'Click'+str(rng.integers(0,4)),rng.uniform(.07,.27)*min(1,19.35-time),rng.uniform(.83,1.14))
    time+=rng.uniform(.022,.048)
# Two seconds of loaded-tube close-up before the latch opens.
mix=np.pad(mix,(2*sr,0))
wavfile.write(temp/'mix.wav',sr,(np.clip(mix,-1,1)*32000).astype(np.int16))
subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),'-y','-loglevel','error','-framerate','30','-i',str(temp/'%04d.jpg'),'-i',str(temp/'mix.wav'),'-c:v','libx264','-threads','6','-preset','veryfast','-crf','17','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k','-movflags','+faststart',str(out/'MarkSix.mp4')],check=True)
