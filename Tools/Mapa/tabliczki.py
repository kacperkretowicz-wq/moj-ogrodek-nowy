"""Puste warianty dziewieciu tabliczek: ten sam rect/pivot/PPU i alfa z halo.

ROI obejmuja wylacznie glify wraz z AA/poswiata i zamknietymi oczkami.
Ramy, gwozdzie, slupki i inne piksele nie sa zmieniane.
"""
import cv2
import numpy as np
from scipy import ndimage

ROZMIARY={'tab-1':(211,252),'tab-4':(219,253),'tab-5':(217,244),
          'tab-8':(213,248),'tab-9':(225,295),'tab-10':(238,259),
          'tab-12':(226,313),'tab-13':(219,253),'tab-15':(219,238)}

ROIS={'tab-1':(76,20,125,114),'tab-4':(65,30,140,126),'tab-5':(70,16,136,112),'tab-8':(74,18,141,116),'tab-9':(70,50,144,154),'tab-10':(58,16,174,119),'tab-12':(57,44,159,150),'tab-13':(39,28,164,127),'tab-15':(45,14,154,118)}
def bez_liczby(source,identifier):
    """Zachowuje geometrie/alpha; usuwa lokalny glif z AA i jego zamknietymi oczkami."""
    number=identifier.split("-")[-1]
    expected=ROZMIARY.get(identifier)
    if source.ndim != 3 or source.shape[2] != 4 or source.dtype != np.uint8 or expected != source.shape[1::-1]:
        raise ValueError(f"Tabliczka {identifier}: geometria wymaga ponownego przegladu")
    x0,y0,x1,y1=ROIS[identifier];bgr=source[...,:3];a=source[...,3];hsv=cv2.cvtColor(bgr,cv2.COLOR_BGR2HSV)
    roi=np.zeros(a.shape,bool);roi[y0:y1,x0:x1]=True
    core=roi&(a>0)&(hsv[...,2]<140)
    n,lab,st,_=cv2.connectedComponentsWithStats(core.astype(np.uint8),8)
    chosen=sorted(range(1,n),key=lambda k:-st[k,cv2.CC_STAT_AREA])[:len(str(number))]
    if len(chosen)!=len(str(number)) or min(st[k,cv2.CC_STAT_AREA] for k in chosen)<=120:
        raise ValueError(f"Tabliczka {identifier}: zmienil sie atrament cyfr")
    ink=np.isin(lab,chosen)
    # Kontury cyfr zawieraja jasny raster/poswiate i zamkniete oczka.
    # Wypelniamy oczka i margines glifu, nadal z dala od ramy i slupka.
    glyph=ndimage.binary_fill_holes(ink)
    mask=cv2.dilate(glyph.astype(np.uint8),np.ones((15,15),np.uint8)).astype(bool)&roi&(a>0)
    nearest=ndimage.distance_transform_edt(a==0,return_distances=False,return_indices=True)
    temporary=bgr.copy();temporary[a==0]=bgr[tuple(nearest[:,a==0])]
    fixed=cv2.inpaint(temporary,mask.astype(np.uint8),11,cv2.INPAINT_TELEA)
    result=source.copy();result[mask,:3]=fixed[mask]
    assert np.array_equal(result[...,3],a)
    assert np.array_equal(result[~mask],source[~mask])
    return result,mask
