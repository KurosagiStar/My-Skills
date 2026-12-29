# python bake.py <nombre> <carpeta>  ->  <nombre>.bc4 (atlas 3D de 8x8 fotogramas), <nombre>.json, <nombre>_preview.png
import json, sys
import numpy as np
from PIL import Image
n, out = sys.argv[1:3]
def bc4(v): # v: (D,H,W) uint8
    D,H,W=v.shape; b=v.reshape(D,H//4,4,W//4,4).transpose(0,1,3,2,4).reshape(-1,16).astype(np.int32)
    hi=b.max(1); lo=b.min(1); r=np.maximum(hi-lo,1)
    q=((hi[:,None]-b)*7+r[:,None]//2)//r[:,None]            # 0=hi .. 7=lo
    idx=np.where(q==0,0,np.where(q==7,1,q+1)).astype(np.uint64)
    bits=(idx<<(np.arange(16,dtype=np.uint64)*3)).sum(1,dtype=np.uint64)
    return (hi.astype(np.uint64)|(lo.astype(np.uint64)<<np.uint64(8))|(bits<<np.uint64(16))).astype('<u8').tobytes()
def ramp(x,w): return np.clip(x/w,0,1)

a=np.load(f'{out}/{n}_3d.npy').astype(np.float32); T,Z,Y,X=a.shape
assert (Z,Y,X)==(96,48,48) and T>=88, f'se esperaba >=88 x 96 x 48 x 48 y hay {a.shape}'
p=a.sum(2)/Y; norm=np.percentile(p[p>p.max()*.02],97)
o=T-76; b=a[o:o+64].copy(); w=np.linspace(0,1,12)[:,None,None,None]; b[-12:]=b[-12:]*(1-w)+a[o-12:o]*w  # bucle sin salto
u=1-np.abs(np.linspace(-1,1,48)); h=np.linspace(0,1,96)
b*=(ramp(1-h,.12)*ramp(h-.02,.1))[None,:,None,None]*ramp(u-.03,.15)[None,None,:,None]*ramp(u-.03,.15)[None,None,None,:]
top=np.percentile(b[b>0.01],99.8); v=(np.clip(b/top,0,1)*255+.5).astype(np.uint8)
atlas=np.zeros((48,768,384),np.uint8)
for f in range(64): atlas[:,f//8*96:f//8*96+96,f%8*48:f%8*48+48]=v[f].transpose(1,0,2)
data=bc4(atlas); assert len(data)==384*768*48//2
open(f'{out}/{n}.bc4','wb').write(data); json.dump({'density':round(float(top/norm),3)},open(f'{out}/{n}.json','w'))
I=np.clip(b[::6].sum(2)/Y/norm-.45*np.clip((h-.2)/.75,0,1)[None,:,None]**1.3,0,None)
c=(1-np.exp(-(I[...,None]**1.8)*np.array([2.6,.55,.06])*1.9))**(1/2.2)
Image.fromarray((np.concatenate(list(c[:,::-1]),1)*255).astype('uint8')).resize((48*11*3,96*3)).save(f'{out}/{n}_preview.png')
print('density',round(float(top/norm),3))
