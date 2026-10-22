import struct, sys, numpy as np
def load(p):
    b=open(p,'rb').read(); o=0
    assert b[:4]==b'MP3D'; ver,nv,nf,nb=struct.unpack_from('<4i',b,4); o=20
    def f(n):
        nonlocal o; a=np.frombuffer(b,'<f4',n,o); o+=4*n; return a
    def i(n):
        nonlocal o; a=np.frombuffer(b,'<i4',n,o); o+=4*n; return a
    V=f(nv*3).reshape(-1,3); N=f(nv*3).reshape(-1,3); UV=[f(nv*2).reshape(-1,2) for _ in range(4)]
    W=f(nv*4).reshape(-1,4); ki=i(nv*4).reshape(-1,4); kw=f(nv*4).reshape(-1,4); T=i(nf*3).reshape(-1,3)
    kw=kw/np.maximum(kw.sum(1,keepdims=True),1e-12)   # jak MapaPostac3D.Wczytaj (stare pliki: suma < 1)
    par=i(nb); bones=f(nb*3).reshape(-1,3)
    return dict(V=V,N=N,UV=UV,W=W,ki=ki,kw=kw,T=T,par=par,bones=bones,rest=len(b)-o)
def Rx(d):
    a=np.radians(d); c,s=np.cos(a),np.sin(a); return np.array([[1,0,0],[0,c,-s],[0,s,c]])
def Ry(d):
    a=np.radians(d); c,s=np.cos(a),np.sin(a); return np.array([[c,0,s],[0,1,0],[-s,0,c]])
