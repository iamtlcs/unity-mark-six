"""Run with Python, Pillow, numpy, scipy. All sounds synthesized here."""
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from pathlib import Path
import wave, numpy as np
from scipy.signal import butter, sosfilt
dest=Path(__file__).resolve().parents[1]/'Assets'/'Resources'
fonts=Path('/mnt/c/Windows/Fonts')
if not fonts.exists(): fonts=Path('C:/Windows/Fonts')
def label(im,xy,txt,face,size,ink=255,spacing=0,stroke=0):
    d=ImageDraw.Draw(im)
    f=ImageFont.truetype(str(fonts/face),size)
    if spacing:
        for i,c in enumerate(txt):
            d.text((xy[0]+(i-(len(txt)-1)/2)*spacing,xy[1]),c,font=f,fill=ink,anchor='mm')
    else:
        b=d.textbbox((0,0),txt,font=f)
        d.text((xy[0]-(b[0]+b[2])/2,xy[1]-(b[1]+b[3])/2),txt,font=f,fill=ink,stroke_width=stroke)
a=Image.new('L',(2048,2048),255)
for n in range(1,50):
    x,y=(n-1)%8*256,(n-1)//8*256
    label(a,(x+128,y+121),str(n),'arialbd.ttf',166,0,stroke=4)
    if n in (6,9): ImageDraw.Draw(a).rectangle((x+87,y+196,x+169,y+206),fill=0)
a.save(dest/'Digits.png')
s=Image.new('L',(1024,1024))
d=ImageDraw.Draw(s)
for i in range(6):
    ang=np.deg2rad(200+i*28)
    x,y=512+350*np.cos(ang),568+350*np.sin(ang)
    r=16+5*i
    d.ellipse((x-r,y-r,x+r,y+r),fill=255)
label(s,(512,547),'六合彩','msjhbd.ttc',249,stroke=2)
d.rectangle((144,696,880,701),fill=245)
label(s,(512,768),'MARK SIX','arial.ttf',88,255,96)
Image.fromarray(np.minimum(255,np.array(s,dtype=float)+np.array(s.filter(ImageFilter.GaussianBlur(14)))*.27).astype('uint8')).save(dest/'Medallion.png')
b=Image.new('L',(2048,1024))
for x,y,k in [(524,236,1),(1536,741,.84)]:
    label(b,(x,y),'MARK SIX','arial.ttf',120,255,120*k)
    label(b,(x+980 if x<1000 else x-1024,y),'六合彩','msjh.ttc',142)
f=np.array(b,dtype=float)
def offset(r,x,y):return np.roll(np.array(b.filter(ImageFilter.GaussianBlur(r)),dtype=float),(y,x),(0,1))
v=128+(offset(3,4,5)-offset(3,-4,-5))*.32-offset(12,9,13)*.22+f*.16
Image.fromarray(np.clip(v,0,255).astype('uint8')).save(dest/'Relief.png')
sr=44100
rng=np.random.default_rng(131)
def clock(d):return np.arange(round(sr*d))/sr
def tone(t,hz):return np.sin(2*np.pi*hz*t)
def noise(t,lo,hi):
    s=sosfilt(butter(3,[lo,hi],'bandpass',fs=sr,output='sos'),rng.normal(size=len(t)))
    return s/np.std(s)
def save(name,s):
    with wave.open(str(dest/(name+'.wav')),'wb') as w:
        w.setparams((1,2,sr,0,'NONE','NONE'))
        w.writeframes((s/np.max(abs(s))*29000).astype('<i2').tobytes())
t=clock(5)
s=.46*noise(t,125,850)+.17*noise(t,850,4700)+.38*tone(t,97)+.24*tone(t,194)+.1*tone(t,591)
s*=.93+.04*tone(t,3)+.03*tone(t,12)
h=sr//2
s[:h]=np.linspace(0,1,h)*s[:h]+np.linspace(1,0,h)*s[-h:]
save('Blower',s[:-h])
for i in range(4):
    t=clock(.105)
    v=noise(t,1100,9600)*np.exp(-t*490)
    for j,hz in enumerate([720,1760,3202,5630]):
        v+=tone(t,hz*(1+i*.085))*np.exp(-t*(88+j*34))/(j+1)
    save('Click'+str(i),v)
t=clock(.53)
save('Latch',noise(t,200,3300)*np.exp(-t*9)*.28+sum((tone(t,350)+tone(t,1160)*.6)*np.exp(-np.maximum(t-x,0)*60)*(t>x) for x in [0,.083,.32]))
t=clock(1.1)
save('Lift',(.35*noise(t,1100,6700)+tone(t,260+110*t)+.3*tone(t,520+220*t))*np.sin(np.pi*t/1.1)**.8)
t=clock(2.7)
save('Chime',(1-np.exp(-t*300))*sum(tone(t,880*m)*np.exp(-t*(2.6+i))/(i+1) for i,m in enumerate([1,2.01,3,4.18])))
