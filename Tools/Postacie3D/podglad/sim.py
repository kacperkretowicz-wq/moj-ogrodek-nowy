"""Lustro MapaPostac3D.Animuj (nogi, biodra, tułów, ręce) + FK/skinning do pomiaru poślizgu i klatek."""
import numpy as np, math
from m3d import load, Rx, Ry
def Rz(d):
    a=np.radians(d); c,s=np.cos(a),np.sin(a); return np.array([[c,-s,0],[s,c,0],[0,0,1]])
def E(x,y,z): return Ry(y)@Rx(x)@Rz(z)   # Quaternion.Euler
Hips,Spine,Chest,Neck,Head,UpperArmL,LowerArmL,UpperArmR,LowerArmR,UpperLegL,LowerLegL,FootL,UpperLegR,LowerLegR,FootR=0,1,2,3,4,5,6,8,9,11,12,13,14,15,16
KAT=15.; Kad=2.1; B=.58; W=.38; Unies=.11; Miek=.015; MinA=.4; MaxG=1.6
def smoothdampangle(cur,target,vel,st,maxs,dt):
    target=cur+((target-cur+180)%360-180)
    st=max(1e-4,st); om=2/st; x=om*dt; ex=1/(1+x+.48*x*x+.235*x*x*x)
    ch=cur-target; orig=target; mx=maxs*st; ch=np.clip(ch,-mx,mx); target=cur-ch
    tmp=(vel+om*ch)*dt; vel=(vel-om*tmp)*ex; out=target+(ch+tmp)*ex
    if (orig-cur>0)==(out>orig): out=orig; vel=(out-orig)/dt
    return out,vel
class P3D:
    def __init__(s,m,wys):
        s.m=m; s.rest=m['bones'].astype(float); s.par=m['par']
        V=m['V']; R=Rx(-KAT)@Ry(180); y=(V@R.T)[:,1]; s.skala=wys/(y.max()-y.min())
        s.udo=np.linalg.norm(s.rest[UpperLegL]-s.rest[LowerLegL]); s.pod=np.linalg.norm(s.rest[LowerLegL]-s.rest[FootL]); s.L=s.udo+s.pod
        s.cyk=2*W*s.L*s.skala/B; s.vn=s.cyk*Kad*.5
        s.faza=0; s.c=0; s.kier=0; s.vk=0
        s.st=[dict(z=0,zo=0,pod=False),dict(z=0,zo=0,pod=False)]
        s.rot={i:np.eye(3) for i in range(17)}; s.lpos={}
        bark=s.rest[UpperArmL]; dl=s.rest[UpperArmL+2]; s.roz=[math.degrees(math.atan2(abs(dl[0]-bark[0]),max(.01,bark[1]-dl[1]))) for _ in range(2)]
        bark=s.rest[UpperArmR]; dl=s.rest[UpperArmR+2]; s.roz[1]=math.degrees(math.atan2(abs(dl[0]-bark[0]),max(.01,bark[1]-dl[1])))
    @staticmethod
    def wg(r):
        m=np.hypot(*r)
        if m<1e-8: return 1
        return min(np.hypot(r[0],r[1]/math.sin(math.radians(KAT)))/m,MaxG)
    @staticmethod
    def katk(r):
        gz=r[1]/math.sin(math.radians(KAT)); return math.degrees(math.atan2(-r[0],-gz))
    def krok_stopy(s,st,p,pk,droga,c,dt):
        if droga<=0: st['z']=np.sign(st['z'])*max(0,abs(st['z'])-dt*.6*s.L); st['pod']=True; return 0
        if p<B:
            if not st['pod']: st['z']=pk
            st['z']-=droga; st['pod']=True; return 0
        if st['pod']: st['zo']=st['z']
        st['pod']=False; t=(p-B)/(1-B); e=t*t*(3-2*t); st['z']=st['zo']+(pk-st['zo'])*e; return math.sin(t*math.pi)*c
    def noga(s,ku,kp,kf,z,h,opad):
        dy=(s.rest[kf][1]+h*Unies*s.L)-(s.rest[ku][1]-opad)
        r=np.clip(math.hypot(z,dy),abs(s.udo-s.pod)+1e-4,s.udo+s.pod-1e-5)
        kol=180-math.degrees(math.acos(np.clip((s.udo**2+s.pod**2-r*r)/(2*s.udo*s.pod),-1,1)))
        al=math.degrees(math.acos(np.clip((s.udo**2+r*r-s.pod**2)/(2*s.udo*r),-1,1)))
        kb=math.degrees(math.atan2(z,-dy))+al
        s.rot[ku]=E(-kb,0,0); s.rot[kp]=E(kol,0,0); s.rot[kf]=E(kb-kol,0,0); return kb
    def reka(s,strona,ram,prz,wah,mach=0):
        zn=-1 if strona==0 else 1; op=s.roz[strona]*.65; un=mach*(s.roz[strona]*.65+125)
        s.rot[ram]=E(-wah,0,0)@E(0,0,zn*(op-un)); s.rot[prz]=E(-8*abs(wah)/20,0,0)
    def animuj(s,v,ruch,dt):
        g=s.wg(ruch); u=np.hypot(*ruch)/dt*g if v>.005 else 0
        k=min(1,u/s.vn); cel=max(k,MinA) if u>.005 else 0
        s.c=s.c+np.clip(cel-s.c,-dt*3,dt*3)
        if np.hypot(*ruch)>1e-4 and v>.005: s.kier,s.vk=smoothdampangle(s.kier,s.katk(ruch),s.vk,.22,540,dt)
        else: s.vk=s.vk+np.clip(-s.vk,-2000*dt,2000*dt)
        c=s.c; s.faza=(s.faza+u*dt/max(1e-4,s.cyk*max(c,MinA)))%1
        pk=W*s.L*c; droga=u*dt/s.skala
        hL=s.krok_stopy(s.st[0],s.faza,pk,droga,c,dt); hP=s.krok_stopy(s.st[1],(s.faza+.5)%1,pk,droga,c,dt)
        opad=0
        for st in s.st:
            if st['pod']: opad=max(opad,s.L-math.sqrt(max(0,s.L**2-st['z']**2)))
        opad+=Miek*s.L*c; s.opad=opad
        s.kL=s.noga(UpperLegL,LowerLegL,FootL,s.st[0]['z'],hL,opad); s.kP=s.noga(UpperLegR,LowerLegR,FootR,s.st[1]['z'],hP,opad)
        sn=math.sin(s.faza*2*math.pi)
        s.rot[Spine]=E(3*c,sn*7*c,sn*2*c); s.rot[Chest]=E(0,-sn*3*c,0); s.rot[Head]=E(0,-sn*4*c,0)
        s.reka(0,UpperArmL,LowerArmL,-s.kL*.8); s.reka(1,UpperArmR,LowerArmR,-s.kP*.8)
        s.wymiar=g
    def swiat(s,poz):
        """macierze 4x4 kości w świecie"""
        M=np.eye(4); M[:3,3]=[poz[0],poz[1],0]
        R=np.eye(4); R[:3,:3]=Rx(-KAT)@Ry(180+s.kier); Sc=np.eye(4)*s.skala; Sc[3,3]=1
        root=M@R@Sc; out=[None]*17
        for i in range(17):
            p=s.par[i]; lp=s.rest[i]-(s.rest[p] if p>=0 else 0)
            if i==Hips: lp=s.rest[i]-np.array([0,s.opad,0])
            T=np.eye(4); T[:3,:3]=s.rot[i]; T[:3,3]=lp
            out[i]=(root if p<0 else out[p])@T
        return out
    def bind(s):
        out=[]
        for i in range(17):
            T=np.eye(4); T[:3,3]=-s.rest[i]; out.append(T)   # kości bez obrotu w spoczynku
        return out
    def skin(s,poz):
        Mw=s.swiat(poz); Bd=s.bind(); V=np.c_[s.m['V'],np.ones(len(s.m['V']))]
        out=np.zeros((len(V),3))
        for j in range(4):
            idx=s.m['ki'][:,j]; w=s.m['kw'][:,j]
            for b in range(17):
                sel=idx==b
                if sel.any(): out[sel]+=w[sel,None]*((Mw[b]@Bd[b])@V[sel].T).T[:,:3]
        return out
