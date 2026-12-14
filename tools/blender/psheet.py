"""Gezegen önizleme levhası: equirect albedo + normal -> ışıklı küre (numpy) + küçük equirect."""
import sys, os, math, numpy as np
from PIL import Image, ImageDraw
def sphere(base, S=360, lon0=0.6, L=(0.75,0.25,0.6)):
    A=np.asarray(Image.open(base+'.jpg').convert('RGB'),np.float32)/255
    Nn=np.asarray(Image.open(base+'_n.png').convert('RGB'),np.float32)/255
    E=np.asarray(Image.open(base+'_emit.jpg').convert('RGB'),np.float32)/255 if os.path.exists(base+'_emit.jpg') else None
    y,x=np.mgrid[0:S,0:S]; x=(x+.5)/S*2-1; y=1-(y+.5)/S*2; r2=x*x+y*y; m=r2<1; z=np.sqrt(np.clip(1-r2,0,1))
    c,s=math.cos(lon0),math.sin(lon0); bx=c*x+s*z; bz=-s*x+c*z; by=y
    u=(np.arctan2(bx,bz)/(2*math.pi)+.5)%1; v=.5-np.arcsin(np.clip(by,-1,1))/math.pi
    def samp(T): h,w=T.shape[:2]; return T[np.clip((v*h).astype(int),0,h-1),np.clip((u*w).astype(int),0,w-1)]
    a=samp(A)**2.2; n=samp(Nn); nx=n[...,0]*2-1; ny=n[...,1]*2-1
    b=np.stack([bx,by,bz],-1); east=np.stack([bz,0*bx,-bx],-1); east/=np.maximum(np.linalg.norm(east,axis=-1,keepdims=True),1e-5); north=np.cross(b,east)
    nb=b+east*nx[...,None]*1.0+north*ny[...,None]*1.0; nb/=np.linalg.norm(nb,axis=-1,keepdims=True)
    Lv=np.array(L)/np.linalg.norm(L); Lb=np.array([c*Lv[0]+s*Lv[2],Lv[1],-s*Lv[0]+c*Lv[2]])
    d0=np.clip((b*Lb).sum(-1),0,1); d=np.clip((nb*Lb).sum(-1),0,1)
    lit=np.clip(d*np.clip(d0*6,0,1),0,1)
    col=a*(0.012+lit[...,None]*1.15)
    if E is not None: col+=samp(E)**2.2*(1-np.clip(d0*4,0,1))[...,None]*1.2+samp(E)**2.2*0.25
    col=np.clip(col,0,1)**(1/2.2); col[~m]=0.02
    return Image.fromarray((col*255).astype(np.uint8))
d=sys.argv[1]; out=sys.argv[2]; names=sorted(f[:-4] for f in os.listdir(d) if f.endswith('.jpg') and not f.endswith('_emit.jpg'))
if len(sys.argv)>3: names=[n for n in names if any(k in n for k in sys.argv[3:])]
S=360; cols=3; rows=(len(names)+cols-1)//cols
sheet=Image.new('RGB',(cols*(S*2+20),rows*(S+24)),(5,6,10)); dr=ImageDraw.Draw(sheet)
for i,n in enumerate(names):
    X=(i%cols)*(S*2+20); Y=(i//cols)*(S+24)
    sheet.paste(sphere(f'{d}/{n}',S),(X,Y+20)); sheet.paste(sphere(f'{d}/{n}',S,lon0=3.4,L=(-0.5,0.3,0.7)),(X+S,Y+20)); dr.text((X+4,Y+4),n,fill=(220,220,220))
sheet.save(out)
