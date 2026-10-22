import sys, numpy as np
from PIL import Image
base = sys.argv[1]
for who in ["basia","halina","zdzislaw"]:
    rows=[]
    for part in ["whole","torso","head","left-arm","right-arm","left-leg","right-leg"]:
        a = np.array(Image.open(f"{base}/a5-{who}-{part}.png").convert("RGBA"))[:,:,3]
        ys,xs = np.nonzero(a>16)
        if len(ys)==0: rows.append((part,None)); continue
        rows.append((part,(xs.min(),xs.max(),ys.min(),ys.max())))
    print(who)
    for r in rows: print("  ",r)
