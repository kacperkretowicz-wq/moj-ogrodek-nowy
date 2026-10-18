# Korekta fizycznego iglaka 074/075

Korona miala dziury przypisane do plot-8, pien nalezal do lisciastego179,
a nieruchome podloze i zakladki sasiednich sprite zachowywaly kopie obrysu.
To byly bledy wlasnosci obrazu, niezalezne od wspolnej afinicznej deformacji.

Zaakceptowany po przegladzie kontur V3 obejmuje 25 292 texele korony i pnia.
Regula sprawdza identyfikatory i boxy szesciu zrodel oraz hash kolorow ROI;
nie edytuje zrodel AI. Stopa 074/075 = [465.67,572]. Ich alfa jest zamknieta
do konturu, a sasiedzi nie kopiuja drzewa przez over/halo. Ta sama maska
obowiazuje biblioteczny swierk_01. Dowody po eksporcie:

- `kontur-v3-zaakceptowany.png`: zrodlo, obrys, magenta i piksele poza maska.
- `swierk_01.png`: rzeczywisty eksport RGBA; `swierk_01-magenta-1to1.png`: 1:1.
- `actual-alpha-check.json`: 0 brakow/0 alfy poza/0 kopii w sasiadach.
- `library-check.json`: 95/95 wycinkow obu stron atlasu i poprawna tabliczka 13.
- `biblioteka15-magenta-1to1.png`: wszystkie 15 istniejacych masek; brak retuszu.
- `biblioteka15-metryki.json`: hashe, pivoty, 3 odebrane i 12 niezatwierdzonych.
- `grabcut-powtarzalnosc.json`: ponowny GrabCut przy seed 17, 14/14 zgodnych.
- `raport.json`: faktyczne wyniki pipeline, 31 testow, max 0 i zaslony 4/5/0.

Do produkcyjnego lasu dopuszczono swierk_01/04/07 (wagi 3/3/2), pozostawiajac
pozostale PNG jako referencje. 447 obiektow korzysta z jednego atlasu1024x512.
Korekta jednego drzewa nie stanowi odbioru wszystkich wyciec mapy.
Pelny raport QA masek i odbior ruchu/wydajnosci w Unity sa osobnymi kontrolami.
