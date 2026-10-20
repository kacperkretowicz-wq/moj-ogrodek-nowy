"""Composite where each skinned part is tinted a distinct color -> shows the disjoint mask split."""
import json, os
from PIL import Image, ImageDraw
import numpy as np
repo='/home/claude/moj-ogrodek-nowy'
HERE=os.path.dirname(os.path.abspath(__file__))
d=json.load(open(os.path.join(HERE,'dane','rig-data.json')))
TINT={'left-leg':(0,90,255),'right-leg':(255,120,0),'UpperBody':(0,180,0),'torso':(0,180,0),'left-arm':(0,220,255),'right-arm':(255,0,0),'head':(200,0,200)}
S=5; X0,Y0,X1,Y1=30,15,130,150
for prof,n in d['npcs'].items():
    nodes={x['path']:x for x in n['nodes']}
    out=np.zeros((160,160,3),np.float32)+235
    owner=np.full((160,160),'',dtype=object)
    arts=[]
    for path in n['skinnedRenderers']:
        sr=next(c for c in nodes[path]['components'] if c['type']=='SpriteRenderer')
        arts.append((sr['sortingOrder'],path,sr))
    arts.sort()
    for o,path,sr in arts:
        a=np.array(Image.open(os.path.join(repo,sr['sprite']['path'])).convert('RGBA')).astype(np.float32)
        part=path.split('/')[-2]
        t=np.array(TINT[part],np.float32)
        rgb=a[...,:3]*.45+t*.55
        al=a[...,3:4]/255
        out=out*(1-al)+rgb*al
    img=Image.fromarray(out.clip(0,255).astype(np.uint8)).crop((X0,Y0,X1,Y1)).resize(((X1-X0)*S,(Y1-Y0)*S),Image.NEAREST)
    dr=ImageDraw.Draw(img)
    for b,a in n['anchors'].items():
        x,y=a['pixel']; cx,cy=(x-X0+.5)*S,(y-Y0+.5)*S
        dr.ellipse([cx-3,cy-3,cx+3,cy+3],fill=(255,255,255) if a.get('opaque') else (0,0,0),outline=(0,0,0))
        dr.text((cx+5,cy-6),b,fill=(0,0,0))
    img.save(os.path.join(HERE,'overlay',prof+'-masks.png'))
print('ok')
