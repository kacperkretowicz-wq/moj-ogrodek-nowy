import sys, os, yaml, re, json
repo='/home/claude/moj-ogrodek-nowy'
L=getattr(yaml,'CSafeLoader',yaml.SafeLoader)
def gm():
    out={}
    for dp,dn,fn in os.walk(repo+'/Assets'):
        for f in fn:
            if f.endswith('.meta'):
                with open(os.path.join(dp,f),errors='replace') as h:
                    for _ in range(3):
                        l=h.readline()
                        if l.startswith('guid:'): out[l.split()[1]]=os.path.relpath(os.path.join(dp,f[:-5]),repo)
    return out
def load_multi(p):
    txt=open(p,encoding='utf-8').read()
    parts=re.split(r'^--- !u!(\d+) &(-?\d+).*$',txt,flags=re.M)
    docs={}
    for i in range(1,len(parts),3):
        d=yaml.load(parts[i+2],Loader=L)
        docs[int(parts[i+1])]=(int(parts[i]),d)
    return docs
def clip_summary(c):
    out=[]
    for key in ('m_PositionCurves','m_EulerCurves','m_ScaleCurves','m_RotationCurves'):
        for cv in c.get(key) or []:
            ks=cv['curve']['m_Curve']
            vals=[(k['time'],[round(float(k['value'][a]),4) for a in 'xyz']) for k in ks]
            out.append((key,cv['path'],'',vals[:1]+vals[-1:] if len(vals)>2 else vals,len(vals)))
    for cv in c.get('m_FloatCurves') or []:
        ks=cv['curve']['m_Curve']
        vals=[(round(k['time'],3),round(float(k['value']),4)) for k in ks]
        out.append(('float',cv['path'],cv['attribute']+' cls'+str(cv['classID']),vals,len(vals)))
    for cv in c.get('m_PPtrCurves') or []:
        vals=[(round(k['time'],3),k['value']) for k in cv['curve']]
        out.append(('pptr',cv['path'],cv['attribute']+' cls'+str(cv['classID']),vals,len(vals)))
    return out
g=gm()
for ctrl in sys.argv[1:]:
    docs=load_multi(ctrl)
    print('########',ctrl)
    for fid,(cls,d) in docs.items():
        if cls==1102:
            st=d['AnimatorState']; m=st.get('m_Motion') or {}
            print(' state',st['m_Name'],'motion',g.get(m.get('guid'),m), 'speed',st.get('m_Speed'))
            for t in st.get('m_Transitions') or []: pass
    paths=set()
    for fid,(cls,d) in docs.items():
        if cls==1102:
            m=d['AnimatorState'].get('m_Motion') or {}
            if m.get('guid'): paths.add(g[m['guid']])
        if cls==206:
            for ch in d['BlendTree'].get('m_Childs') or []:
                m=ch.get('m_Motion') or {}
                if m.get('guid'): paths.add(g[m['guid']])
    for p in sorted(paths):
        cd=load_multi(os.path.join(repo,p))
        for fid,(cls,d) in cd.items():
            if cls!=74: continue
            c=d['AnimationClip']
            st=c.get('m_AnimationClipSettings',{})
            print('  CLIP',p,'loop',st.get('m_LoopTime'),'stop',st.get('m_StopTime'))
            for row in clip_summary(c):
                print('    ',row[0],repr(row[1]),row[2],'n=%d'%row[4],str(row[3])[:200])
