"""Lustro MapaPostac3D.Animuj (nogi, biodra, tułów, ręce) + FK/skinning do pomiaru poślizgu i klatek."""
import numpy as np, math
from m3d import load, Rx, Ry
def Rz(d):
    a=np.radians(d); c,s=np.cos(a),np.sin(a); return np.array([[c,-s,0],[s,c,0],[0,0,1]])
def E(x,y,z): return Ry(y)@Rx(x)@Rz(z)   # Quaternion.Euler
Hips,Spine,Chest,Neck,Head,UpperArmL,LowerArmL,UpperArmR,LowerArmR,UpperLegL,LowerLegL,FootL,UpperLegR,LowerLegR,FootR=0,1,2,3,4,5,6,8,9,11,12,13,14,15,16
KAT=15.; Kad=2.1; B=.58; W=.38; Unies=.11; Miek=.015; MinA=.4; MaxKad=1.35; MaxWyd=1.15
CzasKW=.3; ProgKW=.05; WysKW=.6; KatM=40; KatKW=70; KorF=3.; GotKW=.5; OMAX=60.; ObrotKW=240.; GotA=100.; GotB=35.; MinRoz=.35; KrokA=1/30.; MaxKrokow=12
SIN=math.sin(math.radians(KAT))
def smoothdampangle(cur,target,vel,st,maxs,dt):
    target=cur+((target-cur+180)%360-180)
    st=max(1e-4,st); om=2/st; x=om*dt; ex=1/(1+x+.48*x*x+.235*x*x*x)
    ch=cur-target; orig=target; mx=maxs*st; ch=np.clip(ch,-mx,mx); target=cur-ch
    tmp=(vel+om*ch)*dt; vel=(vel-om*tmp)*ex; out=target+(ch+tmp)*ex
    if (orig-cur>0)==(out>orig): out=orig; vel=(out-orig)/dt
    return out,vel
def mt(a,b,d):
    """Mathf/Vector2.MoveTowards"""
    a=np.asarray(a,float); b=np.asarray(b,float); r=b-a; n=np.linalg.norm(r)
    return b if n<=d or n==0 else a+r/n*d
class P3D:
    def __init__(s,m,wys):
        s.m=m; s.rest=m['bones'].astype(float); s.par=m['par']
        V=m['V']; R=Rx(-KAT)@Ry(180); y=(V@R.T)[:,1]; s.skala=wys/(y.max()-y.min())
        s.udo=np.linalg.norm(s.rest[UpperLegL]-s.rest[LowerLegL]); s.pod=np.linalg.norm(s.rest[LowerLegL]-s.rest[FootL]); s.L=s.udo+s.pod
        s.cyk=2*W*s.L*s.skala/B; s.vn=s.cyk*Kad*.5
        s.faza=0; s.c=0; s.kier=0; s.vk=0; s.wyd=1
        s.st=[dict(k=k,got=False,pod=False,p=np.zeros(2),po=np.zeros(2),h=0,ho=0,t0=0,krok=0,odr=0) for k in (FootL,FootR)]; s.kwm=True; s.celk=0; s.ostatnia=None
        s.rot={i:np.eye(3) for i in range(17)}; s.lpos={}
        bark=s.rest[UpperArmL]; dl=s.rest[UpperArmL+2]; s.roz=[math.degrees(math.atan2(abs(dl[0]-bark[0]),max(.01,bark[1]-dl[1]))) for _ in range(2)]
        bark=s.rest[UpperArmR]; dl=s.rest[UpperArmR+2]; s.roz[1]=math.degrees(math.atan2(abs(dl[0]-bark[0]),max(.01,bark[1]-dl[1])))
    @staticmethod
    def wg(r):
        m=np.hypot(*r)
        if m<1e-8: return 1
        return np.hypot(r[0],r[1]/SIN)/m
    @property
    def maxgr(s): return s.vn*MaxKad*MaxWyd
    def skala_predkosci(s,kier,v,zajete=0.):   # zajete: tempo po gruncie odsunięcia od sąsiada (MapaNpc), jak C#
        g=v*s.wg(kier); wolne=max(0.,s.maxgr-zajete); return wolne/g if g>wolne else 1
    @property
    def max_ods(s): return .5*s.maxgr*(GotKW if s.kwm else 1)   # MapaPostac3D.MaxOdsunieciaGruntu
    @staticmethod
    def katk(r):
        gz=r[1]/SIN; return math.degrees(math.atan2(-r[0],-gz))
    def na_grunt(s,l,kat=None): w=Ry(180+(s.kier if kat is None else kat))@l; return np.array([w[0],w[2]])
    def gotowosc(s,kier):
        b=abs((s.katk(kier)-s.kier+180)%360-180); g=float(np.clip((GotA-b)/(GotA-GotB),0,1))
        return min(g,GotKW) if s.kwm else g
    def z_gruntu(s,g): return Ry(-(180+s.kier))@np.array([g[0],0,g[1]])
    def krok_marszu(s,st,p,pk,rg,cykl,c):
        if p<B: st['p']=st['p']-rg; st['pod']=True; st['h']=0; return
        t=(p-B)/(1-B)
        if st['pod']: st['po']=st['p'].copy(); st['t0']=t; st['pod']=False; st['odr']+=1
        st['po']=st['po']-rg
        w=np.clip((t-st['t0'])/max(1e-4,1-st['t0']),0,1); e=w*w*(3-2*w)
        lad=s.na_grunt(s.rest[st['k']]+np.array([0,0,pk]))+cykl*(1-p)
        st['p']=st['po']+(lad-st['po'])*e; st['h']=math.sin(w*math.pi)*c
        s.omin(st)
    def omin(s,st):
        # przenoszona stopa omija podpartą: w poprzek ciała zostaje po swojej stronie o co najmniej MinRoz spoczynku
        dr=s.st[1] if st is s.st[0] else s.st[0]
        strona=s.rest[st['k']][0]-s.rest[dr['k']][0]
        l=s.z_gruntu(st['p']); o=s.z_gruntu(dr['p'])[0]
        if (l[0]-o)/strona<MinRoz: l[0]=o+MinRoz*strona; st['p']=s.na_grunt(l)
    def miejsce(s,st,ns,za):
        T=za*CzasKW; d=(s.celk-s.kier+180)%360-180
        return s.na_grunt(s.rest[st['k']],s.kier+np.clip(s.vk*T,-abs(d),abs(d)))+ns*(T+.5*CzasKW)
    @staticmethod
    def zacznij(st): st['po']=st['p'].copy(); st['ho']=st['h']; st['krok']=0; st['pod']=False; st['odr']+=1
    def kroki_w_miejscu(s,rg,dt):
        ns=rg/dt; kr=None
        for st in s.st:
            if not st['pod']: kr=st; continue
            st['p']=st['p']-rg; st['h']=0
        if kr is None:
            # na zmianę: najpierw stopa, która nie szła ostatnio (gdy odjechała ponad próg), inaczej ta sama
            for st in sorted(s.st,key=lambda x: x is s.ostatnia):
                if np.linalg.norm(s.miejsce(st,ns,1)-st['p'])>ProgKW*s.L: kr=st; break
            if kr is None: return
            kr['h']=0; s.zacznij(kr); s.ostatnia=kr
        kr['krok']=min(1,kr['krok']+dt/CzasKW); kr['po']=kr['po']-rg
        k=kr['krok']; e=k*k*(3-2*k)
        kr['p']=kr['po']+(s.miejsce(kr,ns,1-k)-kr['po'])*e
        kr['h']=kr['ho']*(1-e)+math.sin(k*math.pi)*WysKW
        s.omin(kr)
        if k>=1: kr['pod']=True; kr['h']=0
    def opad_bioder(s,st,ku):
        if not st['pod']: return 0
        l=s.z_gruntu(st['p'])-s.rest[ku]; return s.L-math.sqrt(max(0,s.L**2-l[0]**2-l[2]**2))
    def noga(s,ku,kp,kf,g,h,opad):
        cel=s.z_gruntu(g); cel[1]=s.rest[kf][1]+h*Unies*s.L
        d=cel-(s.rest[ku]-np.array([0,opad,0]))
        odw=math.degrees(math.atan2(d[0],-d[1])); wp=math.hypot(d[0],d[1])
        r=np.clip(math.hypot(d[2],wp),abs(s.udo-s.pod)+1e-4,s.udo+s.pod-1e-5)
        kol=180-math.degrees(math.acos(np.clip((s.udo**2+s.pod**2-r*r)/(2*s.udo*s.pod),-1,1)))
        al=math.degrees(math.acos(np.clip((s.udo**2+r*r-s.pod**2)/(2*s.udo*r),-1,1)))
        kb=math.degrees(math.atan2(d[2],wp))+al
        qu=Rz(odw)@E(-kb,0,0); qk=E(kol,0,0)
        s.rot[ku]=qu; s.rot[kp]=qk; s.rot[kf]=(qu@qk).T; return kb
    def reka(s,strona,ram,prz,wah,mach=0):
        zn=-1 if strona==0 else 1; op=s.roz[strona]*.65; un=mach*(s.roz[strona]*.65+125)
        s.rot[ram]=E(-wah,0,0)@E(0,0,zn*(op-un)); s.rot[prz]=E(-8*abs(wah)/20,0,0)
    def animuj(s,v,ruch,dt,zamiar=None):
        # długa klatka: nogi w krokach po najwyżej KrokA (jak MapaPostac3D.Animuj), poza raz na końcu
        n=int(min(MaxKrokow,max(1,math.ceil(dt/KrokA-1e-3))))
        for _ in range(n): s.nogi(v,np.asarray(ruch,float)/n,dt/n,zamiar)
        s.poza(ruch)
    def nogi(s,v,ruch,dt,zamiar=None):
        s.dt=dt
        rg=np.array([ruch[0],ruch[1]/SIN])/s.skala
        u=np.linalg.norm(rg)*s.skala/dt if v>.005 else 0
        k=u/s.vn; cel=max(min(k,1),MinA) if u>.005 else 0
        s.c=float(mt(s.c,cel,dt*3)); s.wyd=float(mt(s.wyd,np.clip(math.sqrt(k),1,MaxWyd) if k>1 else 1,dt*2))
        if np.hypot(*ruch)>1e-4 and v>.005: s.celk=s.katk(ruch); s.kier,s.vk=smoothdampangle(s.kier,s.celk,s.vk,.22,ObrotKW if s.kwm else 540,dt)
        elif zamiar is not None and np.hypot(*zamiar)>1e-6: s.celk=s.katk(zamiar); s.kier,s.vk=smoothdampangle(s.kier,s.celk,s.vk,.22,ObrotKW,dt)
        else: s.vk=float(mt(s.vk,0,2000*dt))
        c=s.c; idzie=u>.005; blad=abs((s.celk-s.kier+180)%360-180)
        for st in s.st:
            if not st['got']: st['p']=s.na_grunt(s.rest[st['k']]); st['h']=0; st['got']=st['pod']=True
        if s.kwm and idzie and blad<KatM and s.st[0]['pod'] and s.st[1]['pod']:
            # faza z położenia stopy z przodu: dojdzie do pół kroku za biodro z końcem podparcia; tylna rusza
            kr=rg/np.linalg.norm(rg); dl=s.cyk*max(c,MinA)*s.wyd/s.skala; pk=W*s.L*c*s.wyd
            z=[np.dot(st['p']-s.na_grunt(s.rest[st['k']]),kr) for st in s.st]
            i=0 if z[0]>=z[1] else 1
            pS=float(np.clip(B-(z[i]+pk)/max(1e-4,dl),0,.42))
            s.faza=(pS-(0 if i==0 else .5))%1; s.kwm=False
        elif not s.kwm and (not idzie or blad>KatKW):
            s.kwm=True
            for st in s.st:
                if not st['pod']: s.zacznij(st)
        pk=W*s.L*c*s.wyd
        if s.kwm: s.kroki_w_miejscu(rg,dt)
        else:
            s.faza=(s.faza+u*dt/max(1e-4,s.cyk*max(c,MinA)*s.wyd))%1
            if KorF:
                dop=0
                for st,ph in ((s.st[0],s.faza),(s.st[1],(s.faza+.5)%1)):
                    if st['pod'] and B/2<=ph<B:
                        e=np.linalg.norm(st['p']-s.na_grunt(s.rest[st['k']])); dop=max(dop,B*(pk+e)/(2*max(pk,1e-4))-ph)
                s.faza=(s.faza+min(dop,KorF*dt))%1
            n=np.linalg.norm(rg); cykl=(rg/n if n>0 else rg)*(s.cyk*max(c,MinA)*s.wyd/s.skala)
            s.krok_marszu(s.st[0],s.faza,pk,rg,cykl,c); s.krok_marszu(s.st[1],(s.faza+.5)%1,pk,rg,cykl,c)
    def poza(s,ruch):
        c=s.c; hL=s.st[0]['h']; hP=s.st[1]['h']
        s.opad=max(s.opad_bioder(s.st[0],UpperLegL),s.opad_bioder(s.st[1],UpperLegR))+Miek*s.L*c
        s.kL=s.noga(UpperLegL,LowerLegL,FootL,s.st[0]['p'],hL,s.opad); s.kP=s.noga(UpperLegR,LowerLegR,FootR,s.st[1]['p'],hP,s.opad)
        sn=math.sin(s.faza*2*math.pi)
        s.rot[Spine]=E(3*c,sn*7*c,sn*2*c); s.rot[Chest]=E(0,-sn*3*c,0); s.rot[Head]=E(0,-sn*4*c,0)
        s.reka(0,UpperArmL,LowerArmL,-s.kL*.8); s.reka(1,UpperArmR,LowerArmR,-s.kP*.8)
        s.wymiar=s.wg(ruch)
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
