# Parsuje GardenSpeciesCatalog.asset (YAML Unity) i GardenRulesSource.json, porównuje reguły.
import json, re, sys, os
ROOT=os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', '..'))  # korzeń repo
def parse_asset(path):
    txt=open(path,encoding='utf-8').read()
    entries=[]; cur=None
    for line in txt.splitlines():
        m=re.match(r'^  - rule:\s*$',line)
        if m:
            cur={}; entries.append(cur); continue
        m=re.match(r'^      (\w+): (.*)$',line)
        if m and cur is not None:
            k,v=m.group(1),m.group(2).strip()
            if v.startswith('"'): v=json.loads(v.replace("\\x","\\u00"))
            else:
                try: v=float(v) if '.' in v else int(v)
                except: pass
            cur[k]=v
        m=re.match(r'^    phases:',line)
        if m and cur is not None: cur['_phases']=0
        if cur is not None and re.match(r'^    - \{fileID',line): cur['_phases']=cur.get('_phases',0)+1
        m=re.match(r'^    seedPacket: (.*)$',line)
        if m and cur is not None: cur['_packet']= 'guid' in m.group(1)
    return entries
cat=parse_asset(ROOT+'/Assets/Data/GardenSpeciesCatalog.asset')
src=json.load(open(ROOT+'/Assets/Data/GardenRulesSource.json'))['rules']
srcd={r['id']:r for r in src}
if __name__=='__main__':
    print('catalog entries',len(cat),'source rules',len(src))
    keys=['growMinutes','dryRate','moistureMin','moistureMax','tolerance','seedPrice','productPrice','yieldMin','yieldMax','unlockHarvests','reqLevel','dewPrice']
    diffs=0
    for c in cat:
        s=srcd.get(c['id'])
        if not s: print('not in source',c['id']); continue
        for k in keys:
            if float(c.get(k,0))!=float(s.get(k,0)): print('DIFF',c['id'],k,c.get(k),s.get(k)); diffs+=1
    print('diffs',diffs)
    print('%-16s %-6s %5s %4s %5s %5s %4s %4s %4s %3s %3s %4s %3s %3s'%('id','group','grow','dry','mMin','mMax','tol','seed','prod','yMn','yMx','unlH','lvl','ph'))
    for c in cat:
        print('%-16s %-6s %5s %4s %5s %5s %4s %4s %4s %3s %3s %4s %3s %3s %s'%(c['id'],c['group'],c['growMinutes'],c['dryRate'],c['moistureMin'],c['moistureMax'],c['tolerance'],c['seedPrice'],c['productPrice'],c['yieldMin'],c['yieldMax'],c['unlockHarvests'],c['reqLevel'],c.get('_phases'),c['family']))
