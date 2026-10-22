import os, sys
from PIL import Image, ImageDraw
repo='/home/claude/moj-ogrodek-nowy/Assets/ImportedEmber'
HERE=os.path.dirname(os.path.abspath(__file__))
for npc in ('basia','halina','zdzislaw'):
    parts=['left-leg','right-leg','torso','left-arm','right-arm']
    crops=[]
    for p in parts:
        im=Image.open(f'{repo}/a5-{npc}-{p}.png').convert('RGBA')
        bg=Image.new('RGBA',im.size,(255,0,255,255)); bg.alpha_composite(im)
        c=bg.crop((36,52,124,150)).resize((88*4,98*4),Image.NEAREST)
        ImageDraw.Draw(c).text((3,3),p,fill=(0,0,0))
        crops.append(c)
    W=sum(c.width for c in crops)+4*len(crops)
    sheet=Image.new('RGBA',(W,crops[0].height),(255,255,255,255))
    x=0
    for c in crops: sheet.paste(c,(x,0)); x+=c.width+4
    sheet.save(os.path.join(HERE,'overlay',f'{npc}-parts-zoom.png'))
