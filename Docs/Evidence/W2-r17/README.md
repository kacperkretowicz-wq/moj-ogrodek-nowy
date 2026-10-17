# W2 r17 — dowody (17.10.2026)

Podgląd PIL z danych `Tools/SceneLoop/W2/Composition/*` i prawdziwych sprite'ów gry
(ta sama kotwica, pivot, skala, cień multiply i sortowanie po Y co w `W2FarmGenerator`).
**To nie jest render Unity** — Unity nie było uruchamiane.

| Plik | Co pokazuje |
|---|---|
| `porownanie.png` | było (W2 r16 WIP) / zdjęcie właściciela / jest (r17) |
| `calosc.png` | cała mapa w kadrze telefonu 1080×2340 |
| `start-zoom1.png` | kadr telefonu przy zoomie 1,0 wokół rdzenia |
| `zblizenie-*.png` | zbliżenia polan: rdzeń z targiem i mostem, Łąka sąsiadki z Pasieką i Herbaciarnią, Zagajnik z Oranżerią, Pole z Łowiskiem i Przystanią, Polana i Sad, Bukiety i zagroda |

Kontrole offline: `verify17.py` 0 błędów; port reguł L3/L4/L8 0 FAIL; `scene_logic_lint`
— tylko reguły straganu W1 „przy domu” (r17 ma własną gałąź C# `VillageMarket`).
Szczegóły i ograniczenia: `Tools/SceneLoop/W2/r17/README.md`.
