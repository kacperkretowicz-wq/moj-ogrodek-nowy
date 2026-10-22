"""Podgląd offline postaci 3D (jak shader MojOgrodek/Mapa Postac3D): ortho, pochylenie 15°, z-bufor, kontur odwróconą bryłą."""
import numpy as np
from PIL import Image
from m3d import Rx, Ry

def raster(P, T, attrs, H, Wd, zbuf, out, cull):
    # P: (n,3) ekran x,y w px, z głębia (mniejsza = bliżej); attrs (n,k)
    tri = P[T]
    e = (tri[:,1,0]-tri[:,0,0])*(tri[:,2,1]-tri[:,0,1]) - (tri[:,1,1]-tri[:,0,1])*(tri[:,2,0]-tri[:,0,0])
    keep = (e*cull > 0) if cull else np.abs(e) > 1e-9
    for t in np.nonzero(keep)[0]:
        a,b,c = tri[t]
        x0=int(max(0,np.floor(min(a[0],b[0],c[0])))); x1=int(min(Wd-1,np.ceil(max(a[0],b[0],c[0]))))
        y0=int(max(0,np.floor(min(a[1],b[1],c[1])))); y1=int(min(H-1,np.ceil(max(a[1],b[1],c[1]))))
        if x1<x0 or y1<y0: continue
        xs,ys=np.meshgrid(np.arange(x0,x1+1)+.5,np.arange(y0,y1+1)+.5)
        d=e[t]
        w0=((b[0]-xs)*(c[1]-ys)-(b[1]-ys)*(c[0]-xs))/d
        w1=((c[0]-xs)*(a[1]-ys)-(c[1]-ys)*(a[0]-xs))/d
        w2=1-w0-w1
        m=(w0>=-1e-6)&(w1>=-1e-6)&(w2>=-1e-6)
        if not m.any(): continue
        z=w0*a[2]+w1*b[2]+w2*c[2]
        zb=zbuf[y0:y1+1,x0:x1+1]
        m&=z<zb
        if not m.any(): continue
        zb[m]=z[m]
        i0,i1,i2=T[t]
        if out is not None:
            o=out[y0:y1+1,x0:x1+1]
            o[m]=(w0[m,None]*attrs[i0]+w1[m,None]*attrs[i1]+w2[m,None]*attrs[i2])

def sample(tex, uv):
    h,w=tex.shape[:2]
    x=np.clip(uv[...,0]*w-.5,0,w-1.001); y=np.clip((1-uv[...,1])*h-.5,0,h-1.001)
    x0=x.astype(int); y0=y.astype(int); fx=(x-x0)[...,None]; fy=(y-y0)[...,None]
    return (tex[y0,x0]*(1-fx)*(1-fy)+tex[y0,x0+1]*fx*(1-fy)+tex[y0+1,x0]*(1-fx)*fy+tex[y0+1,x0+1]*fx*fy)

def render(V, N, UV, Wv, T, tex, kat, size=420, kontur=0.009, pochylenie=15, odbarw=0.0, tlo=(244,244,244)):
    R = Rx(-pochylenie) @ Ry(180+kat)
    def ekran(Vx):
        Q = Vx @ R.T
        s = size*0.85
        return np.stack([size/2 + Q[:,0]*s, size*0.95 - Q[:,1]*s, Q[:,2]],1)   # kamera patrzy w +z świata (−z do kamery)
    H=Wd=size
    zbuf=np.full((H,Wd),np.inf); img=np.zeros((H,Wd,3)); img[:]=tlo
    attrs=np.concatenate([UV[0],UV[1],UV[2],UV[3],Wv, N@R.T],1)
    buf=np.zeros((H,Wd,attrs.shape[1])); 
    P=ekran(V)
    # kamera w −z ekranu: przód modelu po obrocie 180° patrzy do kamery; trójkąty przednie mają e<0 w układzie y w dół?
    raster(P,T,attrs,H,Wd,zbuf,buf,cull=0)
    pok = np.isfinite(zbuf)
    # kontur: odsunięta bryła, tylko tylne ściany, offset głębi
    zb2=np.full((H,Wd),np.inf)
    nN=N/np.maximum(1e-9,np.linalg.norm(N,axis=1,keepdims=True))
    P2=ekran(V+nN*kontur); P2[:,2]+=0.004
    raster(P2,T,None,H,Wd,zb2,None,cull=0)
    kont = np.isfinite(zb2) & ~pok
    w=buf[...,8:12]; w=w/np.maximum(1e-4,w.sum(-1,keepdims=True))
    c=sum(sample(tex,buf[...,2*k:2*k+2])*w[...,k:k+1] for k in range(4))
    n=buf[...,12:15]; n=n/np.maximum(1e-6,np.linalg.norm(n,axis=-1,keepdims=True))
    L=np.array([-0.55,0.7,-0.45]); L/=np.linalg.norm(L)
    # kamera: x ekranu w prawo; normal w świecie po R (y w górę, z od kamery dodatnie w głąb? ) – przybliżenie
    d=np.clip((n*np.array([1,1,-1]))@L,0,1)[...,None]
    c=c*(1+(0.82+0.3*d-1)*0.28)
    img[pok]=c[pok]
    img[kont]=(92,61,46)
    return np.clip(img,0,255).astype(np.uint8)

def render_swiat(Vw, Nw, UV, Wv, T, tex, cx, cy, skala_px, size=(300,300), kontur_sw=0.0035, tlo=(244,244,244)):
    """Wierzchołki już w świecie (x, y w kadrze, z głębia: mniejsza bliżej)."""
    Wd,H=size
    def ekran(X): return np.stack([Wd/2+(X[:,0]-cx)*skala_px, H*0.92-(X[:,1]-cy)*skala_px, X[:,2]],1)
    zbuf=np.full((H,Wd),np.inf); img=np.zeros((H,Wd,3)); img[:]=tlo
    attrs=np.concatenate([UV[0],UV[1],UV[2],UV[3],Wv,Nw],1); buf=np.zeros((H,Wd,attrs.shape[1]))
    raster(ekran(Vw),T,attrs,H,Wd,zbuf,buf,cull=0); pok=np.isfinite(zbuf)
    nN=Nw/np.maximum(1e-9,np.linalg.norm(Nw,axis=1,keepdims=True)); P2=ekran(Vw+nN*kontur_sw); P2[:,2]+=0.004
    zb2=np.full((H,Wd),np.inf); raster(P2,T,None,H,Wd,zb2,None,cull=0); kont=np.isfinite(zb2)&~pok
    w=buf[...,8:12]; w=w/np.maximum(1e-4,w.sum(-1,keepdims=True))
    c=sum(sample(tex,buf[...,2*k:2*k+2])*w[...,k:k+1] for k in range(4))
    img[pok]=c[pok]; img[kont]=(92,61,46)
    # linia ziemi
    return np.clip(img,0,255).astype(np.uint8)
