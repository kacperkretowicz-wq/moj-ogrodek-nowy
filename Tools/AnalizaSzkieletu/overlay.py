"""Renders composite of the 6 skinned parts per NPC (+ optional extra renderers) with MapaNpcSzkielet anchors."""
import json, sys, os, math
from PIL import Image, ImageDraw
repo='/home/claude/moj-ogrodek-nowy'
HERE=os.path.dirname(os.path.abspath(__file__))
d=json.load(open(os.path.join(HERE,'dane','rig-data.json')))
S=5
COL={'Spine':(255,0,255),'Head':(255,0,255),'L':(0,160,255),'R':(255,80,0)}
def part_sr(node):
    return next((c for c in node['components'] if c['type']=='SpriteRenderer'),None)
for prof,n in d['npcs'].items():
    nodes={x['path']:x for x in n['nodes']}
    arts=[]
    for path,node in nodes.items():
        sr=part_sr(node)
        if sr and path in n['skinnedRenderers']:
            arts.append((sr['sortingOrder'],path,sr))
    arts.sort()
    canvas=Image.new('RGBA',(160,160),(235,235,235,255))
    for o,path,sr in arts:
        im=Image.open(os.path.join(repo,sr['sprite']['path'])).convert('RGBA')
        canvas.alpha_composite(im)
    big=canvas.resize((160*S,160*S),Image.NEAREST)
    dr=ImageDraw.Draw(big)
    for b,a in n['anchors'].items():
        side='Spine' if b in('Spine','Head') else b[-1]
        c=COL[side]; x,y=a['pixel']
        cx,cy=(x+.5)*S,(y+.5)*S
        r=3 if a.get('opaque') else 5
        dr.ellipse([cx-r,cy-r,cx+r,cy+r],outline=c if a.get('opaque') else (0,0,0),fill=c,width=1)
        dr.text((cx+5,cy-6),b,fill=c)
    # chains
    def P(b): x,y=n['anchors'][b]['pixel']; return ((x+.5)*S,(y+.5)*S)
    for s in 'LR':
        dr.line([P('Hip'+s),P('Knee'+s),P('AnkleFoot'+s),P('Contact'+s)],fill=COL[s],width=1)
        dr.line([P('Shoulder'+s),P('Elbow'+s),P('Hand'+s)],fill=COL[s],width=1)
    big.save(os.path.join(HERE,'overlay',prof+'-composite.png'))
    # per part sheets
    sheet=Image.new('RGBA',(160*S//2*len(arts),160*S//2),(255,255,255,255))
    for i,(o,path,sr) in enumerate(arts):
        im=Image.open(os.path.join(repo,sr['sprite']['path'])).convert('RGBA')
        bg=Image.new('RGBA',(160,160),(200,200,200,255)); bg.alpha_composite(im)
        bb=bg.resize((160*S//2,160*S//2),Image.NEAREST)
        dd=ImageDraw.Draw(bb)
        part=path.split('/')[-2]
        for b,a in n['anchors'].items():
            if a['source']!=path: continue
            x,y=a['pixel']; cx,cy=(x+.5)*S/2,(y+.5)*S/2
            c=(0,170,0) if a.get('opaque') else (255,0,0)
            dd.ellipse([cx-2,cy-2,cx+2,cy+2],fill=c)
            dd.text((cx+4,cy-5),b,fill=c)
        dd.text((4,4),part,fill=(0,0,0))
        sheet.paste(bb,(i*160*S//2,0))
    sheet.save(os.path.join(HERE,'overlay',prof+'-parts.png'))
print('ok')
