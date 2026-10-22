"""Parallel seed sweep. python sweep.py N prof czas [fix]"""
import sys, os
from multiprocessing import Pool
import numpy as np
N=int(sys.argv[1]); prof=sys.argv[2]; czas=float(sys.argv[3]); fix=sys.argv[4] if len(sys.argv)>4 else ''
os.environ['FIX']=fix
def one(sd):
    import fixes; fixes.apply(fix)
    from run import jedz
    npcs, stat = jedz(sd, prof, czas)
    return sd, [(n.id, n.p3.Poslizg, n.p3.Czyste, n.p3.cyk*.58, stat[n.id]['marsz'], stat[n.id]['chod'], n.blok, n.blok2, stat[n.id]['minDist'], n.p3.Opis) for n in npcs]
if __name__=='__main__':
    with Pool(os.cpu_count()) as p: res=sorted(p.map(one, range(N)))
    fails={}; worst={}
    for sd, r in res:
        for id, sl, cz, stl, m, ch, b1, b2, dm, op in r:
            if sl > stl*.03: fails.setdefault(id, []).append(sd)
            worst[id]=max(worst.get(id,0), sl/stl)
            if sl > stl*.03: print(f'seed {sd:3d} {id:8s} slip {sl:.5f} ({sl/stl*100:4.1f}%) m {m}/{ch} blk {b1}/{b2} dmin {dm:.2f} :: {op}')
    print(f'fix={fix!r} prof={prof} N={N}:', {k: len(v) for k, v in fails.items()}, 'worst %:', {k: round(v*100,1) for k,v in worst.items()})
