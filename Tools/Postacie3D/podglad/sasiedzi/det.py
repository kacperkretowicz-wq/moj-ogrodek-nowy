import sys; import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, math, npc
from npc import Npc, POSTACIE
from multiprocessing import Pool
def scen(args):
    sh, kh, sb, kb, fps, fix = args
    npc.ODS_GRUNT = fix
    rng = np.random.default_rng(1)
    h = Npc(*POSTACIE[0], rng); b = Npc(*POSTACIE[1], rng)
    for i,(n,s,k) in enumerate(((h,sh,kh),(b,sb,kb))):
        n.sasiedzi=[h,b]; n.priorytet=i; n.s=s; n.kier=k; n.poz=n.punkt(s).copy(); n.kt=n.kierunek_drogi(); n.postoj=0.; n.zbud=True
    t=0; f=0
    while t<10:
        dt=1/fps; t+=dt; f+=1
        h.krok(dt); b.krok(dt)
    return args, h.p3.Poslizg/(h.p3.cyk*.58), b.p3.Poslizg/(b.p3.cyk*.58), h.blok+b.blok, h.p3.Opis, b.p3.Opis
if __name__=='__main__':
    rng=np.random.default_rng(1)
    h=Npc(*POSTACIE[0],rng); b=Npc(*POSTACIE[1],rng)
    print('dlug', h.dlug[-1], b.dlug[-1])
    # punkty tras najbliżej siebie
    best=(9,0,0)
    for sh in np.linspace(0,h.dlug[-1],300):
        for sb in np.linspace(0,b.dlug[-1],300):
            d=np.hypot(*(h.punkt(sh)-b.punkt(sb)))
            if d<best[0]: best=(d,sh,sb)
    print('najbliżej', best, h.punkt(best[1]), b.punkt(best[2]))
    d,sh0,sb0=best
    jobs=[]
    for kh in (1,-1):
        for kb in (1,-1):
            for dh in np.arange(-1.2,1.21,.3):
                for db in np.arange(-1.2,1.21,.3):
                    sh=sh0-kh*abs(dh) if dh!=0 else sh0; sb=sb0-kb*abs(db)
                    sh=min(max(sh0+dh,0),h.dlug[-1]); sb=min(max(sb0+db,0),b.dlug[-1])
                    jobs.append((round(float(sh),3),kh,round(float(sb),3),kb,30,'--poprawka' in sys.argv))
    with Pool(4) as p: res=p.map(scen,jobs)
    res.sort(key=lambda r:-max(r[1],r[2]))
    for r in res[:15]: print(r[0], f'h {r[1]*100:.1f}% b {r[2]*100:.1f}% blok {r[3]}', '|', r[4] if r[1]>r[2] else r[5])
    import json; json.dump([r[0] for r in res[:15]], open('top.json','w'))
