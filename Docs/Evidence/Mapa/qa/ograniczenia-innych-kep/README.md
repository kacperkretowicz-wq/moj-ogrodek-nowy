# Pozostale ograniczenia wyciec mapy (18.10.2026)

Przeglad tylko do odczytu, poza lokalna korekta fizycznego iglaka 074/075.
Kolaż kazdej kepy pokazuje zrodlo 3x, rzeczywiste podloze produkcyjne,
wskazowke ciemnych pikseli raw->clean0 i piksele podloza identyczne ze zrodlem.
Magenta jest kolorem diagnostycznym; obrazy nie sa retuszowanymi klatkami Unity.

- Iglak 086: w podlozu widac fragmenty konturu. Przyklady texeli zrodla 3x:
  (2588,1977) RGB(0,24,14), (2673,1799) RGB(32,73,44).
- Gorne lisciaste 053, 051 i 018 takze zachowuja drobne fragmenty konturu/wyspy.
- W kepie 018 pozostaja w podlozu takze jasne fragmenty lisci. Nie mieszcza sie
  w liczniku ciemnych pikseli, wiec ten licznik nie opisuje calego problemu.

Metryki licza konserwatywnie piksele pierwotnej kepy oddane podlozu w masce1x,
a potem identyczne RGB w produkcyjnym podlozu3x przy luma<110. Wynik jest
wskazowka do przegladu: czesc tych pikseli moze byc prawdziwym podlozem.
Nie obejmuje obrysu, ktory juz segmentacja zrodlowa przypisala innemu obiektowi
albo podlozu. Brak flagi koloru/zgodnosc atlasu z cache nie potwierdza fizycznej
kompletnosci sylwetki ani poprawnego ruchu. Cztery kepy nie byly naprawiane.
Odbior lokalnej 074/075 i trzech produkcyjnych drzew lasu nie jest odbiorem
wszystkich masek mapy.
