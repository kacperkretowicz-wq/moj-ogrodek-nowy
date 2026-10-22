# Postacie 3D z konceptu — 21.10.2026 (gałąź `claude/postacie-styl`)

Zgłoszenie Kacpra: postacie za małe, dziwny kontur, „zwykłe”; mają być stworzone jako osoby, nie obrazki ze szkieletem, nie płaskie, 360°.

## Droga
Gemini (arkusz 4 widoków: przód, profil, tył, profil) → Real-ESRGAN → Hunyuan3D-2 (kształt) → rzut koloru z 4 widoków (atlas 2×2, wagi widoków)
→ szkielet 17 kości i wagi → `Assets/Resources/Postacie3D/<id>/{model.bytes,atlas.png}` → `MapaPostac3D` (SkinnedMeshRenderer, shader
`MojOgrodek/Mapa Postac3D` z konturem #5c3d2e). Chód tym samym modelem kroku co `MapaNpcSzkielet`, obrót 360°, powitanie, czynności na postoju.
Narzędzia: `Tools/Postacie3D/` (`zrob.py arkusz.png <id>`). Źródła (arkusze, widoki, kształty .glb) w `Tools/Postacie3D/koncepty/`.

## Wersje
- A: te same osoby (Halina, Basia, Zdzisław) — wdrożone na mapie.
- B: nowe osoby (Zofia, Ola, Józef) — arkusze i modele zbudowane w koncepty/, **niewdrożone**; porównanie arkuszy: `arkusze-A-vs-B.png`.

## Wyniki (stan na koniec dnia)
- EditMode: 409 / 326 PASS / 0 FAIL / 83 SKIP.
- PlayMode: 5/6 PASS. **FAIL** `ScenariuszGraczaNaMapie`: kontrola skali — wzrost postaci w grze Zdzisław 0,527 j., Basia 0,458 j.
  (wzorzec 0,420 ±15%); Halina 0,480 przechodzi. Pomiar bryły 3D jest ok. 10–20% większy niż docelowa wysokość
  (skalowanie w `MapaPostac3D.Wczytaj` liczy rzut przy pochyleniu 15°, a bounds skóry obejmują pozę/kontur) — do poprawy jutro.
- Do zrobienia: poprawka skali, dopracowanie animacji (poślizg stóp, obrót, powitanie), ocena A vs B przez Kacpra.
