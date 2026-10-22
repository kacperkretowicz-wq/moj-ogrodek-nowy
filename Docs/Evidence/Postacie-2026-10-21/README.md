# Postacie w stylu mapy — 21.10.2026 (Claude, gałąź `claude/postacie-styl`)

Zgłoszenie Kacpra: postacie „nie pasują pod względem całości, jakby były z innej bajki, mało jakościowe wycięte obrazki”.

## Diagnoza

| Co | Pomiar | Skutek |
|---|---|---|
| Rozdzielczość A5 | płótno 160×160, postać ~125 px, PPU 100 | przy przybliżeniu miękkie, klasycznie skalowane piksele obok wyostrzonej AI mapy |
| Podział na części | 6 części = dokładny podział całej postaci, **0 px zakładki** | jasne szwy na cięciach już w spoczynku (biodra, fartuch, pasek), dziury przy ruchu ręki i nogi |
| Kontur | postacie ~0,0065 j.; domy, stragan, ławki, beczki 0,010–0,015 j. | cienka „naklejka” obok grubo obrysowanych obiektów |
| Kolor | czyste biele #fff, płaskie wypełnienia | chłodniej niż kremowe, cieniowane obiekty mapy |

## Co zmieniono

`Tools/Mapa/postacie.py` → `Assets/Resources/MapaPostacie/postacie_mapy.png` (1920×1280, 24 sprite'y, PPU 200, płótno 2×):
1. cała postać przez Real-ESRGAN x4plus-anime, ten sam model co piksele mapy (`wyostrz.py`), potem 2× z premultiplied alpha;
2. kontur #5c3d2e pogrubiony do środka (1,3 px źródła) + 0,5 px gładkiej krawędzi, więc sylwetka i szczeliny przy rękach zostają;
3. ciepłe biele (#faf0dc), światło z lewej u góry, lekki cień przy stopach;
4. części z zakładką 1,5 px (piksele całej postaci) i dopełnieniem pod częściami z przodu (inpainting; nogi < tułów < ręce < głowa).

W grze `MapaNpc.Zbuduj` podmienia sprite'y tylko na kopii postaci na mapie (`MapaPostacieMapy`). Pliki A5 i chroniona
scena T02 są bez zmian. Stawy szkieletu i progi siatki skóry liczone są w pikselach płótna A5, więc rig działa tak samo.

Odrzucona wersja 1: kontur dołożony pierścieniem na zewnątrz dawał jednolitą obwódkę naklejki i zalewał szczeliny między ręką a tułowiem.

## Dowody

- `stawy.jpg`: ręka i noga obrócone sztywno o 25°/18° wokół barku i biodra (punkty z `MapaNpcSzkielet`), stare części A5 vs nowe.
  To więcej niż w chodzie, gdzie skóra dodatkowo wygina siatkę przy stawie.
- `przed-po.jpg`: kadry z gry (PlayMode, widok na każdą postać) przed i po.

## Wyniki

- EditMode: 409 / 326 PASS / 0 FAIL / 83 SKIP (bez zmian).
- PlayMode: 6/6 PASS. Nowa kontrola `Styl:`: Halina 7/7, Basia 8/8, Zdzisław 8/8 rendererów z arkusza.
  A/B źródło/skóra w pozie Idle: 0 różnic u wszystkich trzech; bindpose i kontakt stóp jak wcześniej.
- Budżety bez zmiany limitów: Ogród max 76 draw calls (≤ 79; wcześniej 69–73), Mapa max 137 (≤ 139),
  aktywne efekty Ogród 78 / Mapa 135, czasy klatek w limitach.
- `zblizenie.jpg`: render z silnika przed i po. Na A5 widać jasne linie szwów na biodrach, fartuchu Haliny i pasku Zdzisława;
  nowe są bez szwów, z konturem jak obiekty mapy.

## Do oceny i dalej

- Ocena Kacpra na oko (`przed-po.jpg`, `zblizenie.jpg`). Za mocny lub za słaby kontur: `OBWODKA` w `postacie.py`.
- Dłonie są małe (ok. 4 px źródła), więc kontur do środka mocno je przyciemnia. Przy przybliżeniu dłoń Zdzisława w ruchu
  wygląda ciemniej. Gdyby to raziło: mniejsza `OBWODKA` tylko dla dłoni (maska po punktach nadgarstków).
- Arkusz zwiększa pamięć o ok. 3,3 MB (1920×1280, ASTC 4×4 na Androidzie, z mipmapami). Telefon (T17) nie był dostępny.
- Docelowo lepsze byłyby postacie narysowane od nowa w stylu zdjęcia i w większym płótnie. Ten arkusz poprawia
  istniejące A5 bez nowych grafik i bez kredytów.
