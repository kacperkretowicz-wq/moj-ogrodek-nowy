import sys, os, re, glob
sys.path.insert(0, os.path.dirname(__file__))
from unityyaml import load_docs, field, ref, decode_name
REPO='/home/claude/moj-ogrodek-nowy'
g2p={}
for m in glob.glob(REPO+'/Assets/**/*.meta', recursive=True):
    for l in open(m, encoding='utf-8', errors='replace'):
        if l.startswith('guid:'): g2p[l.split()[1]]=os.path.relpath(m[:-5],REPO); break
for c in sorted(glob.glob(REPO+'/Assets/Animations/CozyDirector/*.controller')):
    docs,_=load_docs(c); print('=== '+os.path.relpath(c,REPO))
    names={f:decode_name(field(d['text'],'m_Name')) for f,d in docs.items()}
    for f,d in docs.items():
        t=d['text']
        if d['cls']==91:
            print('  params:',re.findall(r'- m_Name: (\S+)\n\s+m_Type: (\d+)',t), '(1=Float,3=Int,4=Bool,9=Trigger)')
        if d['cls']==1102:
            mo=ref(t,'m_Motion'); print('  state %-16s line %d WD=%s motion=%s'%(names[f],d['line'],field(t,'m_WriteDefaultValues'), g2p.get(mo[1]) if mo[1] else 'local:'+names.get(mo[0],mo[0])))
            for tr in re.findall(r'- \{fileID: (-?\d+)\}', t.split('m_Transitions:')[1].split('m_StateMachineBehaviours')[0]):
                td=docs[tr]['text']; print('     -> %s cond=%s exit=%s hasExit=%s dur=%s'%(names.get(ref(td,'m_DstState')[0]),re.findall(r'm_ConditionEvent: (\S+)',td),field(td,'m_ExitTime'),field(td,'m_HasExitTime'),field(td,'m_TransitionDuration')))
        if d['cls']==1107:
            for tr in re.findall(r'- \{fileID: (-?\d+)\}', t.split('m_AnyStateTransitions:')[1].split('m_EntryTransitions')[0]):
                td=docs[tr]['text']; print('  AnyState -> %s cond=%s dur=%s toSelf=%s'%(names.get(ref(td,'m_DstState')[0]),re.findall(r'm_ConditionEvent: (\S+)',td),field(td,'m_TransitionDuration'),field(td,'m_CanTransitionToSelf')))
            print('  default:',names.get(ref(t,'m_DefaultState')[0]))
        if d['cls']==206:
            print('  BlendTree',names[f],'param',field(t,'m_BlendParameter'),'children',[(g2p.get(g),th) for g,th in re.findall(r'guid: ([0-9a-f]+), type: 2\}\n\s+m_Threshold: (\S+)',t)])
