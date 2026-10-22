# Postacie 3D: wygląd przy obrocie, chód bez poślizgu, skala — 22.10.2026

Dokończenie pracy z `Docs/Evidence/Postacie3D-2026-10-21/` (gałąź PR #13). Unity nie było dostępne w chmurze: obrazy to
podgląd offline (`Tools/Postacie3D/podglad/`, ta sama matematyka co shader i `MapaPostac3D.Animuj`), odbiór w Unity
robi PlayMode `MapaScenariuszPostacie3D` na runnerze CI.

## Wygląd (`model3d.py --tylko-kolor`, siatka, kości i wagi skóry bez zmian)
- **Przyczyna „podwójnych” twarzy, rąk i nóg przy 3/4:** rysunek z profilu był nałożony na bryłę z przesunięciem
  (kształt Hunyuan3D ma inne proporcje niż rysunek, a rzut skalował cały profil do szerokości kapelusza; w arkuszu
  lewego profilu była też pionowa kreska na brzegu kadru). Do tego przód i profil mieszały się po połowie (cos⁴ normalnej).
- **Poprawki:** sylwetka bryły dopasowana do sylwetki rysunku wiersz po wierszu; widok maluje tylko to, co z niego widać
  (z-bufor) i co leży w sylwetce rysunku; sektory widoków (przód ±62°, tył od 125°, przejście ±9°), na powierzchniach
  patrzących w górę dawne mieszanie; brzeg rysunku w atlasie zastąpiony wnętrzem (bez białej obwódki — kontur rysuje shader).
- `widoki-8-katow-przed-po.jpg` — obrót co 45°, `trzy-czwarte-przed-po.jpg` — kąty 45°, 315°, 135° w powiększeniu.

## Chód (`MapaPostac3D.Animuj`, PR #14)
- Dawniej kąt biodra był sinusem fazy: podparta stopa jechała po ziemi o 19–25% drogi w podparciu w marszu w bok,
  ~41% na skos i 63–75% w pionie kadru i na łuku. Pierwsza poprawka (PR #13) zostawiała ~36% w pionie (limit tempa nóg).
- Teraz stopy żyją w układzie ziemi (x w bok, y w głąb kadru; ekran y / sin 15°): podparta cofa się dokładnie o drogę
  postaci po gruncie, więc w kadrze stoi w miejscu w każdym kierunku, na zakręcie i przy obrocie. Przenoszona idzie od
  punktu oderwania (zostaje na ziemi) do miejsca pół kroku przed biodrem w chwili przyziemienia i siada bez prędkości
  względem ziemi. IK nogi w 3D (odwiedzenie w bok + zgięcie biodra i kolana), stopa pozioma; biodra opadają tyle, ile
  wymaga dalsza podparta stopa (odwrócone wahadło) + 1,5% miękkich kolan.
- Marsz w głąb kadru to ok. 3,9× dłuższa droga po ziemi niż w kadrze, więc nogi nie mogą po prostu „dreptać”: tempo po
  gruncie najwyżej 1,55× naturalnego (krok do 1,15×, kadencja do 1,35×), a `MapaNpc` zwalnia w pionie kadru
  (`SkalaPredkosci`, ok. 0,4× prędkości w bok) i na ciasnych zakrętach drogi (`ZakretDrogi`, obrót najwyżej 60°/s).
- Obrót: najpierw kroki w miejscu (jedna stopa naraz, na zmianę, 0,3 s; stopa siada pod biodrem obróconym tam, gdzie
  będzie pod koniec kroku), marsz rusza, gdy kierunek różni się o mniej niż 40° (`GotowoscDoMarszu`), a faza marszu
  startuje z położenia przedniej stopy (bez szarpnięcia bioder). Przenoszona stopa omija podpartą (w poprzek ciała
  zostaje po swojej stronie o co najmniej 35% rozstawu), więc nogi nie krzyżują się na zakręcie ani w obrocie.
- `poslizg-stopy.txt` (lustro offline `sim.py`, `poslizg.py --stary`): dawny model 19–75% drogi w podparciu, obecny 0%
  na wszystkich trasach — proste w 6 kierunkach, łuk, zawracanie z postojem i 60 s prawdziwych tras NPC ze sceny
  (wygładzenie i prędkość jak `MapaNpc`); opad bioder do 13% nogi, rozstaw stóp co najmniej +0,31 spoczynku,
  nigdy obie stopy w powietrzu.
- Długie klatki: PlayMode na obciążonym runnerze (drugi Unity importował projekt) dał biodro -88…145° i poślizg
  0,077 j. — przy klatce 0,1–0,33 s podparta stopa wyjeżdżała poza zasięg nogi. Teraz nogi liczą się w podkrokach po
  najwyżej 1/30 s (poza, ręce i kontrola raz na klatkę); wiersze `zaciecia` w `poslizg-stopy.txt` (30 kl./s, co 47
  klatek zacięcie do 0,33 s): poślizg 0%, opad do 15%, rozstaw +0,28. Bez podkroków ta sama trasa: biodro -89…145°,
  poślizg 35–43% drogi w podparciu. Test EditMode `MapaPostac3DChodTests` sprawdza to w Unity bez zależności od
  obciążenia komputera.
- Kadry (kropka = kostka, pełna gdy stopa stoi; krzyżyk = miejsce przyziemienia): `chod-basia-obrot-i-w-glab.jpg` —
  Basia przodem do kamery dostaje trasę w górę kadru: obrót krokami w miejscu i marsz w głąb (24 klatki co 0,1 s);
  `chod-zdzislaw-do-kamery.jpg` — marsz w dół kadru; `chod-basia-w-bok.jpg`, `chod-zdzislaw-skos.jpg` — jeden cykl
  kroku przed/po i położenie lewej kostki w czasie (poziome odcinki = stopa stoi).
- PlayMode (`MapaScenariuszPostacie3D`): przeciwfaza nóg jako ujemna korelacja kątów ud; podparta stopa stoi w miejscu
  (≤ 3% drogi w podparciu, w każdym podparciu w marszu — także na zakręcie i w krokach w miejscu); nogi się nie krzyżują
  (najwęższy rozstaw > 0). W `MapaScenariusz` powitanie postaci 3D = obie stopy stoją, bez kroku i obrotu (stopy nie są
  ściągane do pozy), a lustrzana przeciwfaza „starych rigów” nie dotyczy 3D.

## Skala
- FAIL z 21.10 (Zdzisław 0,527 j., Basia 0,458 j. przy wzorcu 0,42 ±15%) wynikał z pomiaru, nie z modelu:
  `Renderer.bounds` skóry Unity liczy granice z pudełek kości, w pochyleniu i obrocie o 10–20% za wysokie.
  `MapaPostac3D.GraniceBryly()` skinuje wierzchołki jak karta graficzna; z niej `ZmierzonaWysokosc` i granice w kontrolach.
- Skalowanie przy wczytaniu liczyło rzut w odwrotnej kolejności obrotów niż hierarchia (Euler(−15, 180, 0)); poprawione
  (różnica do 3% w zależności od postaci).
- Wagi skóry: w pliku Haliny 19 wierzchołków prawej nogi (z tyłu, przy kolanie) miało sumę wag poniżej 1, najmniej 0,68
  (wykładnik w `model3d.py` zerował się daleko od kości), a skóra Unity wag nie normalizuje — te wierzchołki ciągnęło
  do początku świata i pomiar dawał 1,69 j. wzrostu (PlayMode na PR #14).
  `MapaPostac3D.Wczytaj` normalizuje wagi przy wczytaniu, `model3d.py` liczy wagi względem najbliższej kości.
