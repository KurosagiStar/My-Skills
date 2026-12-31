"""vid.py <config.json>: monta el showcase con la toma de Director.cs y exporta las capturas.
Va por pasos cortos a proposito: un unico filtro gigante o audio en silencio digital cuelgan ffmpeg 9.1."""
import sys,json,wave,subprocess,os,numpy as np
from concurrent.futures import ThreadPoolExecutor
from PIL import Image,ImageDraw,ImageFont,ImageFilter
C=json.load(open(sys.argv[1],encoding='utf-8')); F,V,O=C['take'],C['work'],C['out']; W,H=1920,1080
os.makedirs(V,exist_ok=True); os.makedirs(O+'/Screenshots',exist_ok=True)
f=lambda p,s:ImageFont.truetype(p,s); SB='C:/Windows/Fonts/seguisb.ttf'
def cap(i,t):
    im=Image.new('RGBA',(W,H)); d=ImageDraw.Draw(im); ft=f(SB,40); w=d.textlength(t,font=ft)
    d.rounded_rectangle([W/2-w/2-28,952,W/2+w/2+28,1020],10,fill=(18,20,24,215)); d.text((W/2,985),t,font=ft,fill='white',anchor='mm'); im.save(f'{V}/c{i}.png')
bg=Image.open(f"{F}/{C.get('background','01_waiting')}.png").convert('RGB').resize((W,H),Image.LANCZOS).filter(ImageFilter.GaussianBlur(10)).point(lambda v:int(v*.42))
a=bg.copy(); d=ImageDraw.Draw(a); d.text((W/2,500),C['title'],font=f(SB,130),fill='white',anchor='mm'); d.text((W/2,615),C['subtitle'],font=f(SB,46),fill=(215,220,228),anchor='mm'); a.save(V+'/intro.png')
b=bg.copy(); d=ImageDraw.Draw(b); d.text((W/2,330),C['title'],font=f(SB,100),fill='white',anchor='mm')
for i,t in enumerate(C['end_lines']): d.text((W/2,480+i*72),t,font=f(SB,44),fill=(225,229,235),anchor='mm')
d.text((W/2,1010),C['note'],font=f(SB,28),fill=(180,186,196),anchor='mm'); b.save(V+'/end.png')
ev=[l.split(' ',1) for l in open(F+'/events.txt') if l[0].isdigit()]; ev=[(float(x),y.strip()) for x,y in ev]
caps=C['captions']
for i,c in enumerate(caps): cap(i,c[2])
I=2.0; RAW=[x for x,y in ev if y=='end'][0]; Z=2.5; E=3.5; ST=C['extra_stills']; total=I+RAW+len(ST)*Z+E
# audio: the prefab's own turn sounds, a click and a quiet generated pad
sr=44100; A=np.zeros(int(sr*(total+1)),np.float32)
def wav(p):
    w=wave.open(p); n=np.frombuffer(w.readframes(w.getnframes()),{1:np.uint8,2:np.int16}[w.getsampwidth()]).astype(np.float32)/32768; n=n.reshape(-1,w.getnchannels()).mean(1); return np.interp(np.arange(0,len(n),w.getframerate()/sr),np.arange(len(n)),n)
snd={k:wav(p) for k,p in C['sounds'].items()}; t=np.arange(int(.05*sr))/sr; ck=np.sin(2*np.pi*1300*t)*np.exp(-t*110)*.5
def put(s,at,g):
    k=int(at*sr); A[k:k+len(s)]+=s[:len(A)-k]*g
for at,s in [(x,snd[y]) for x,y in ev if y in snd]+[(x,ck) for x,y in ev if y=='click']: put(s,I+at,.8)
A=A[:int(total*sr)]; A[-sr:]*=np.linspace(1,0,sr); A=A/max(1,abs(A).max()); A=A*.98+np.random.default_rng(1).normal(0,1.2e-4,len(A))
w=wave.open(V+'/a.wav','wb'); w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes((A*32000).astype(np.int16).tobytes());w.close()
from concurrent.futures import ThreadPoolExecutor
def ff(*a): subprocess.run(['ffmpeg','-nostdin','-v','error','-y',*a],check=True,stdin=subprocess.DEVNULL,timeout=50)
X=['-an','-r','30','-c:v','libx264','-preset','veryfast','-crf','12','-pix_fmt','yuv420p']; N='scale=1920:1080:flags=lanczos,setsar=1,format=yuv420p'
def still(src,n,l,extra=''): 
    q=f'{V}/{n}_s.png'; Image.open(src).convert('RGB').resize((W,H),Image.LANCZOS).save(q); ff('-loop','1','-framerate','30','-i',q,'-t',str(l),'-vf',N+extra,*X,f'{V}/{n}.mp4')
with ThreadPoolExecutor(3) as ex:
    r=[ex.submit(still,V+'/intro.png','s0',I,',fade=in:0:12'),ex.submit(ff,'-i',F+'/raw.mp4','-vf',N,*X,V+'/s1.mp4'),*[ex.submit(still,f'{F}/{p}.png',f's{k+2}',Z) for k,p in enumerate(ST)],ex.submit(still,V+'/end.png',f's{len(ST)+2}',E,f',fade=out:st={E-.5}:d=0.5')]
    [x.result() for x in r]
open(V+'/l.txt','w').write(''.join(f"file 's{i}.mp4'\n" for i in range(len(ST)+3)))
ff('-f','concat','-i',V+'/l.txt','-c','copy',V+'/j.mp4')
fc='';ins=[]
for i,c in enumerate(caps): ins+=['-i',f'{V}/c{i}.png']; fc+=(';' if i else '')+f"[{'0' if i==0 else 'v%d'%i}][{i+1}]overlay=enable='between(t,{c[0]+I},{c[1]+I})'[v{i+1}]"
ff('-i',V+'/j.mp4',*ins,'-filter_complex',fc,'-map',f'[v{len(caps)}]','-c:v','libx264','-preset','medium','-crf',str(C.get('crf',17)),'-pix_fmt','yuv420p',V+'/k.mp4')
ff('-i',V+'/k.mp4','-i',V+'/a.wav','-c:v','copy','-c:a','aac','-b:a','192k','-shortest','-movflags','+faststart',O+f"/{C['title']} - Showcase.mp4")
names=C['screenshots']
for a,b in names.items(): Image.open(f'{F}/{a}.png').convert('RGB').resize((2560,1440),Image.LANCZOS).save(f'{O}/Screenshots/{b}.png',optimize=False)
