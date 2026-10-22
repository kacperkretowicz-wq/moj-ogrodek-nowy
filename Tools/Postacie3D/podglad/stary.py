import sys; sys.path.insert(0,'.')
from sim import *
class Stary(P3D):
    """MapaPostac3D.Animuj z 74e38ec (sinus kąta biodra, kolano w wymachu, biodra bob/yaw/roll)."""
    def __init__(s,m,wys):
        super().__init__(m,wys); noga=(s.rest[UpperLegL][1]+s.rest[UpperLegR][1])*.5*s.skala
        s.cyk=2*W*noga/B; s.vn=s.cyk*Kad*.5; s.ud=0; s.f=0; s.hipsrot=np.eye(3)
    def animuj(s,v,ruch,dt):
        k=min(1,v/s.vn) if s.vn>0 else 0; s.ud=s.ud+np.clip(k-s.ud,-dt*4,dt*4)
        if np.hypot(*ruch)>1e-8 and v>.005: s.kier,s.vk=smoothdampangle(s.kier,s.katk(ruch),s.vk,.22,540,dt)
        s.f=(s.f+2*math.pi*v*dt/max(.001,s.cyk))%(2*math.pi)
        c=s.ud; sn,cs=math.sin(s.f),math.cos(s.f); wah=math.degrees(math.asin(W))*c
        s.kL=sn*wah; s.kP=-sn*wah
        for ku,kp,kf,kb,kk in [(UpperLegL,LowerLegL,FootL,s.kL,max(0,cs)*38*c),(UpperLegR,LowerLegR,FootR,s.kP,max(0,-cs)*38*c)]:
            s.rot[ku]=E(-kb,0,0); s.rot[kp]=E(kk,0,0); s.rot[kf]=E(kb-kk,0,0)
        s.opad=-(abs(cs)-.5)*.018*c; s.rot[Hips]=E(0,-sn*5*c,sn*2.5*c)
        s.st[0]['pod']=cs<0; s.st[1]['pod']=cs>=0   # podparcie = noga cofa się (cos<0 dla lewej)
        s.wymiar=1
