"""glow.py <salida.png> R,G,B(izquierda) R,G,B(derecha) R,G,B(arriba): fondo de color para la portada (se pone en modo Trama)."""
import sys,numpy as np
from PIL import Image
c=[np.array([int(v) for v in a.split(',')]) for a in sys.argv[2:5]]; y,x=np.mgrid[0:1024,0:1024]/1024.
g=lambda cx,cy,r:np.exp(-((x-cx)**2+(y-cy)**2)/r**2)[...,None]
b=g(.08,.62,.55)*c[0]+g(.92,.62,.55)*c[1]+g(.5,.25,.5)*c[2]
Image.fromarray(np.clip(b+np.random.rand(1024,1024,1),0,255).astype(np.uint8)).resize((4096,4096),Image.BICUBIC).save(sys.argv[1])
