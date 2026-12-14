import sys, os
from PIL import Image
OLD='/mnt/project-files/Uzay/game/assets/sprites/'; NEW='/tmp/bl/out3/'
ids=[('stations','station_'+n) for n in 'trade mining forge farm frontier factory refinery alien'.split()]+[('gates','gate_ring')]
sel=sys.argv[2:] 
if sel: ids=[i for i in ids if i[1] in sel]
Z=float(os.environ.get('Z',1)); BG=(14,16,24,255)
import numpy as np
def ld(p,z=1):
    im=ld0(p,z)
    e=p.replace('@','_emit@')
    if '_emit' in p or '_dmg' in p or not os.path.exists(e): return im
    em=np.asarray(ld0(e,z)).astype(float)/255; a=np.asarray(im).astype(float)/255
    if em.shape!=a.shape: return im
    a[...,:3]=np.clip(a[...,:3]+em[...,:3]*em[...,3:]*0.9,0,1); a[...,3]=np.maximum(a[...,3],em[...,3]*0.8)
    return Image.fromarray((a*255).astype('uint8'))
def ld0(p,z=1):
    if not os.path.exists(p): return Image.new('RGBA',(16,16),BG)
    im=Image.open(p).convert('RGBA')
    return im.resize((int(im.width*z),int(im.height*z)),Image.LANCZOS) if z!=1 else im
rows=[[ld(f'{OLD}{k}/{i}@2x.png',Z) for k,i in ids],[ld(f'{NEW}{k}/{i}@2x.png',Z) for k,i in ids],
      [ld(f'{NEW}{k}/{i}@1x.png') for k,i in ids],[ld(f'{NEW}{k}/{i}_emit@1x.png') for k,i in ids],[ld(f'{NEW}{k}/{i}_dmg@1x.png') for k,i in ids]]
cw=[max(r[c].width for r in rows)+10 for c in range(len(ids))]; rh=[max(i.height for i in r)+10 for r in rows]
s=Image.new('RGBA',(sum(cw),sum(rh)),BG); y=0
for r,h in zip(rows,rh):
    x=0
    for im,w in zip(r,cw): s.alpha_composite(im,(x+(w-im.width)//2,y+(h-im.height)//2)); x+=w
    y+=h
s.save(sys.argv[1]); print(s.size)
