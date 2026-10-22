"""Warianty do porównań: python sweep.py N profil czas [stare] — 'stare' = odsuniecie 0,16 j/s w kadrze (przed poprawką)."""
def apply(fix):
    import npc
    if not fix: return
    for f in fix.split(','):
        if f == 'stare': npc.ODS_GRUNT = False
        elif f == 'odsGrunt': npc.ODS_GRUNT = True
        else: raise ValueError(f)
