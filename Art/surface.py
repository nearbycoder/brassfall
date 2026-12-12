"""Tileable alloy data. R = weathering, G = grit, B = scored paint, A = fracture distance."""
import numpy as np
from pathlib import Path
def bake(out):
    rng=np.random.default_rng(18556)
    n=1024
    v,u=np.indices((n,n),dtype='f')/n
    def field(res,aspect=1):
        w,h=res,res*aspect
        x,y=u*w,v*h
        i,j=x.astype(int),y.astype(int)
        x-=i;y-=j;x*=x*(3-2*x);y*=y*(3-2*y)
        d=rng.normal(size=(h,w)).astype('f')
        return ((1-x)*d[j,i]+x*d[j,(i+1)%w])*(1-y)+((1-x)*d[(j+1)%h,i]+x*d[(j+1)%h,(i+1)%w])*y
    alloy=sum(field(2**i)*.85**(i-2) for i in range(2,10))
    grain=rng.normal(size=(n,n)).astype('f')
    scuff=np.maximum(field(18,49)*.18+alloy*.045-.24,0)
    for _ in range(2800):
        x,y=rng.integers(0,n,2);a=rng.uniform(0,np.pi);l=int(rng.exponential(11)+3)
        t=np.arange(l)
        scuff[(y+t*np.sin(a)).astype(int)%n,(x+t*np.cos(a)).astype(int)%n]=rng.uniform(.26,1)*(1-t/l)
    x=u*7+field(14)*.046+field(64)*.017+field(320)*.009
    y=v*7+field(14)*.046+field(64)*.017+field(320)*.009
    a,b=np.floor(x).astype(int),np.floor(y).astype(int)
    sites=rng.uniform(.12,.88,(7,7,2))
    d1=d2=np.ones_like(x)*6
    for i in (-1,0,1):
        for j in (-1,0,1):
            centers=sites[(a+i)%7,(b+j)%7]
            dist=np.hypot(x-a-i-centers[:,:,0],y-b-j-centers[:,:,1])
            d2=np.minimum(d2,np.maximum(d1,dist));d1=np.minimum(d1,dist)
    data=np.stack([.48+.123*alloy,.5+.19*grain,scuff,(d2-d1)*6],axis=2)
    (Path(out)/'wear.bytes').write_bytes(np.clip(data*255,0,255).astype('u1').tobytes())
if __name__=='__main__':bake(Path(__file__).resolve().parents[1]/'Game/Assets/Resources')
