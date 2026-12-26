"""alpha.py <carpeta de la toma> <nombre>: une <nombre>_k.png (fondo negro) y <nombre>_w.png (blanco) en un PNG recortado con alfa."""
import sys,numpy as np
from PIL import Image
d,n=sys.argv[1:3]; L=lambda s:np.asarray(Image.open(f'{d}/{n}_{s}.png').convert('RGB')).astype(np.float32)
k,w=L('k'),L('w'); a=np.clip(1-(w-k).mean(2)/255,0,1); c=np.clip(k/np.maximum(a,1/255)[...,None],0,255)
im=Image.fromarray(np.dstack([c,a*255]).astype(np.uint8),'RGBA'); b=im.getbbox(); im.crop(b).save(f'{d}/{n}.png'); print(b)
