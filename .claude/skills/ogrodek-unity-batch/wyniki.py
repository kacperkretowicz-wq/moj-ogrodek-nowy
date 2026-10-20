"""Podsumowanie wyników NUnit z Unity (-testResults): liczby i treść każdego FAIL.

Użycie: python .claude/skills/ogrodek-unity-batch/wyniki.py Logs/UnityBatch/em.xml [pm.xml ...]
Kod wyjścia 1, gdy jest FAIL albo plik nie istnieje (np. Unity padło przed testami).
"""
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

sys.stdout.reconfigure(encoding="utf-8")
zly = False
for sciezka in sys.argv[1:] or ['Logs/UnityBatch/em.xml']:
    p = Path(sciezka)
    if not p.exists():
        print(f'{p}: brak pliku (sprawdź log Unity)')
        zly = True
        continue
    r = ET.parse(p).getroot()
    print(f"{p}: {r.get('total')} testów, {r.get('passed')} PASS, {r.get('failed')} FAIL, {r.get('skipped')} SKIP, {float(r.get('duration', '0').replace(',', '.')):.0f} s")
    for tc in r.iter('test-case'):
        if tc.get('result') == 'Failed':
            zly = True
            m = tc.find('failure/message')
            print(f"  FAIL {tc.get('fullname')}\n       {(m.text or '').strip()[:800] if m is not None else ''}")
sys.exit(1 if zly else 0)
