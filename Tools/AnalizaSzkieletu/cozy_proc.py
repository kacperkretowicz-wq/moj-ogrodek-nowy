import sys, os, re
sys.path.insert(0, os.path.dirname(__file__))
from unityyaml import load_docs, field, ref, decode_name
docs, order = load_docs('/home/claude/moj-ogrodek-nowy/Assets/Scenes/MojOgrodekSprite.unity')
GUID = None
for l in open('/home/claude/moj-ogrodek-nowy/Assets/Scripts/CozyProceduralAnimator.cs.meta'):
    if l.startswith('guid:'): GUID = l.split()[1]
names = {fid: decode_name(field(d['text'], 'm_Name')) for fid, d in docs.items() if d['cls'] == 1}
trgo = {fid: (ref(d['text'], 'm_GameObject') or ('?',))[0] for fid, d in docs.items() if d['cls'] in (4, 224)}
for fid, d in docs.items():
    if d['cls'] == 114:
        s = ref(d['text'], 'm_Script')
        if s and s[1] == GUID:
            t = d['text']; g = ref(t, 'm_GameObject')[0]
            v = ref(t, 'visuals')[0]
            print('line', d['line'], 'GO', names.get(g), 'enabled', field(t, 'm_Enabled'), 'visuals->', names.get(trgo.get(v)), 'joints', ref(t,'joints'), 'idleHop', field(t,'idleHop'), 'hop', field(t,'hopHeight'), 'breathing', field(t,'breathing'), 'work', field(t,'work'))
