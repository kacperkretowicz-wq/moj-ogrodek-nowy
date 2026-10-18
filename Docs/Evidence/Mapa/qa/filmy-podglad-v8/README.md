# Podgląd filmów V8 (18.10.2026)

Wygenerowane z `Logs/MapaFilm-20261018-v8-final` (PlayMode V8 final):
`python Tools/Mapa/qa_filmy.py --frames Logs/MapaFilm-20261018-v8-final --output Docs/Evidence/Mapa/qa/filmy-podglad-v8 --npc-crop 500 1210 770 1410`
(kadr NPC wybrany po oględzinach wszystkich 90 klatek klipu 02 — Halina idzie w prawo-dół).
Filmy WebM i manifesty: `../filmy-v8/`.

Dodatkowe zbliżenia (operator, NEAREST 3x, bez retuszu), do oceny zwrotu klatka po klatce:
- `02-zwrot-52-67-3x.png` — V8, kl. 52–67, wycinek (655, 1275)–(755, 1405): powitanie w kl. 55,
  zmiana strony między kl. 59 a 60, szerokość postaci zachowana (bez wąskiej pozy);
- `02-zwrot-v7-50-65-3x.png` — V7 (`Logs/MapaFilm-20261018-v7`), kl. 50–65, wycinek (525, 900)–(635, 1065),
  do porównania szwów części postaci (cienkie jasne linie były już w V7).

Klip 02 nie zawiera autonomicznego zawracania (chód 0–54 w jednym kierunku); zwrot w obie strony
dla trzech NPC sprawdza PlayMode (`qa/play-v8-final/wynik.txt`, `SprawdzObrotNpc`).
