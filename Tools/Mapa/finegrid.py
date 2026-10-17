import sys, cv2, numpy as np
from common import *
def fine(x0,y0,x1,y1,out,z=3):
    im=load_ref(); c=im[y0:y1,x0:x1]
    c=cv2.resize(c,((x1-x0)*z,(y1-y0)*z),interpolation=cv2.INTER_CUBIC)
    for x in range((x0//10)*10,x1,10):
        if x<x0: continue
        col=(255,255,255) if x%50==0 else (170,170,170); th=2 if x%50==0 else 1
        cv2.line(c,((x-x0)*z,0),((x-x0)*z,c.shape[0]),col,th)
        if x%50==0:
            cv2.putText(c,str(x),((x-x0)*z+2,14),cv2.FONT_HERSHEY_SIMPLEX,0.5,(0,0,0),3);cv2.putText(c,str(x),((x-x0)*z+2,14),cv2.FONT_HERSHEY_SIMPLEX,0.5,(0,255,255),1)
    for y in range((y0//10)*10,y1,10):
        if y<y0: continue
        col=(255,255,255) if y%50==0 else (170,170,170); th=2 if y%50==0 else 1
        cv2.line(c,(0,(y-y0)*z),(c.shape[1],(y-y0)*z),col,th)
        if y%50==0:
            cv2.putText(c,str(y),(2,(y-y0)*z-3),cv2.FONT_HERSHEY_SIMPLEX,0.5,(0,0,0),3);cv2.putText(c,str(y),(2,(y-y0)*z-3),cv2.FONT_HERSHEY_SIMPLEX,0.5,(0,255,255),1)
    cv2.imwrite(out,c)
if __name__=='__main__':
    a=list(map(int,sys.argv[1:5])); fine(*a,sys.argv[5],int(sys.argv[6]) if len(sys.argv)>6 else 3)
