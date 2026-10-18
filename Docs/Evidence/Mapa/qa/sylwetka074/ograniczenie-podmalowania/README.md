# Pozostaly jasny slad podmalowania przy ruchu 074 (V5)

Pomiary dotycza prawdziwych renderow DiagnostykaKep z Logs/MapaKepy-v5,
po zaakceptowanej lokalnej masce V5 (25 522 texele). To ograniczenie pozostaje
widoczne; naprawa wlasnosci korony i pnia nie jest deklaracja idealnego tla.

W dodatniej pozie 895/895 odslonietych pikseli wewnatrz nieruchomej maski
odpowiada faktycznemu mapa_podloze.png po tonie 0.25 z bledem <= 3 RGB.
W ujemnej pozie zgodnych jest 772/866; pozostale piksele moga byc zaslaniane
przez inne poruszane sprite'y. Zadna z 14 wybranych probek w kazdej pozie
nie jest kopia oryginalnego source w ground. Konkretne RGB i wspolrzedne
zapisano w real-pixel-ground-check.json, a lokalizacje w obrazach z markerami.
Obrazy z markerami to powiekszone rzeczywiste rendery, bez retuszu.

Przyklady (RGB; source3 oznacza teksel roboczego obrazu 3x):

| Poza / screen | source3 | Render | Ground przed tonem | Ground po tonie | Source |
|---|---|---|---|---|---|
| prawo (25,190) | (1310,1629) | 183,196,113 | 183,200,90 | 183,196,113 | 34,82,36 |
| prawo (65,235) | (1350,1674) | 162,178,106 | 161,182,87 | 162,178,106 | 53,90,48 |
| lewo (145,75) | (1430,1514) | 200,185,130 | 205,186,112 | 200,185,130 | 55,97,70 |
| lewo (183,170) | (1468,1609) | 169,188,119 | 167,193,100 | 169,188,119 | 29,74,58 |

Odwzorowanie renderu 230x302 na zrodlo ma poczatek (1285,1439), PPU 300
(dokladnie 1 piksel renderu na teksel 3x). Model uwzglednia wspolne przesuniecie
kepy oraz GPU wiatr przy czasie QA 10; wybrane piksele maja nowa alfe rowna 0.
Ton: 0.75 * RGB + 0.25 * luminancja (0.299,0.587,0.114).

Wniosek: zmierzona kremowa obwodka jest juz w proceduralnym wypelnieniu
podloza, ktore miesza push_pull i syntetyczne kolory klas przy granicy maski.
Nie uzasadnia kolejnego przejmowania trawy ani poszerzania konturu V5.
Nie zmieniono ground_layer ani amplitudy ruchu w celu ukrycia tego sladu.
To potwierdzone ograniczenie podmalowania po odslonieciu; oddzielamy je od
naprawionych dziur, obcej wlasnosci pnia i kopii alfy w sasiednich sprite'ach.
