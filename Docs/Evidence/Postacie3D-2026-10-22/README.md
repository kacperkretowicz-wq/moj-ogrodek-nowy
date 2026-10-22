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

## Chód (`MapaPostac3D.Animuj`)
- Dawniej kąt biodra był sinusem fazy: podparta stopa jechała po ziemi o ~10% kroku w marszu w bok i ~60% w pionie kadru.
- Teraz stopy liczone wprost: podparta cofa się pod biodrem dokładnie o drogę postaci (stoi w miejscu), przenoszona idzie
  łukiem (uniesienie 11% nogi); udo i podudzie z IK dwóch kości, kolano do przodu, stopa pozioma; biodra opadają jak
  odwrócone wahadło (najwyżej w połowie podparcia) + 1,5% miękkich kolan. Na postoju stopy wracają pod biodra.
- Marsz w pionie kadru to marsz w głąb (ekran y / sin 15°, jak obrót postaci), ale tempo nóg ograniczone do 1,6× drogi
  w kadrze (`MaxGlebiaKroku`), żeby postać nie dreptała 4× szybciej: do ok. 20° od poziomu stopa stoi, w pionie jedzie ~35%.
- `poslizg-stopy.txt` (lustro offline): w bok 10% → 0%, skos 20° 41% → 0,5%, pion 63% → 36%.
- `chod-basia-w-bok.jpg`, `chod-zdzislaw-skos.jpg` — jeden cykl kroku przed/po i położenie lewej kostki w czasie
  (poziome odcinki = stopa stoi).
- PlayMode: przeciwfaza nóg jako ujemna korelacja kątów ud (podparcie 58% nie jest lustrem wymachu) i nowa kontrola
  „podparta stopa stoi w miejscu” (≤ 25% drogi w podparciu, tylko proste podparcia w pełnym marszu bez limitu tempa).

## Skala
- FAIL z 21.10 (Zdzisław 0,527 j., Basia 0,458 j. przy wzorcu 0,42 ±15%) wynikał z pomiaru, nie z modelu:
  `Renderer.bounds` skóry Unity liczy granice z pudełek kości, w pochyleniu i obrocie o 10–20% za wysokie.
  `MapaPostac3D.GraniceBryly()` skinuje wierzchołki jak karta graficzna; z niej `ZmierzonaWysokosc` i granice w kontrolach.
- Skalowanie przy wczytaniu liczyło rzut w odwrotnej kolejności obrotów niż hierarchia (Euler(−15, 180, 0)); poprawione
  (różnica do 3% w zależności od postaci).
