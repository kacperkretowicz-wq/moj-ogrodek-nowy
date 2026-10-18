# 1c — porównanie lokalnych modeli na małych kadrach

18.10.2026. Wynik: **pozostawić obecny x4plus-anime; v3 nie daje jednoznacznej poprawy.**

Plansza: `porownanie-1c.png`. Dwa kadry zdjęcia 128×128 px: kwiaty `(435,165,128,128)` i fiolet korony
nad domem gracza `(300,540,128,128)`. Wszystkie panele przedstawiają te same obszary w rozmiarze 512×512.

- Oryginał pokazano przez nearest 4×, aby zachować jego piksele. Kolumna klasyczna stosuje dotychczasowe
  odszumienie, interpolację cubic, filtr bilateralny i unsharp z `common.upscale`, bez źródła AI.
- Obecne AI wycięto bezpośrednio z pełnego `wzorzec_mapy_ai_x4.png`. Alternatywę `realesr-animevideov3`
  uruchomiono lokalnym, istniejącym Real-ESRGAN tylko na kadrach z 24 px kontekstu. Bez pobrań i kredytów.
- **Kwiaty:** obecne AI tworzy ostre, częściowo płaskie płatki i nieregularną fakturę w środku. V3 upraszcza
  ten sam fragment do rombów/kółek oraz ciemnej kratki łodyg. Górne drobne kwiaty są w v3 miększe.
  Wygląd zmienia się, ale v3 nie odzyskuje wiarygodnej struktury brakującej w małym zdjęciu.
- **Korona:** v3 ma łagodniejsze kontury, lecz traci ostrość iglaków i szczegóły pnia. Obecne AI daje
  mocniejsze kontury. **Fiolet istnieje już w zdjęciu 1×**; oba modele go zachowują. To nie jest dowód
  nowego artefaktu AI ani powód do zastępowania koloru.
- Wniosek dotyczy tych dwóch kadrów. Nie jest oceną całej mapy, importu Unity ani jakości na telefonie.

Nie wykonano mieszanki źródła ani nie podmieniono `REF_AI`. SHA-256 obu źródeł przed/po identyczne
(`receipt.json`). Pipeline i jego cache pozostały nietknięte. Same wyniki v3 są wyłącznie dowodami QA.

`Tools/Mapa/wyostrz.py` obsługuje teraz opcjonalne mieszanie **istniejących** obrazów przez
`--base / --alternate / --mask / --output`. Ten tryb nie uruchamia modelu, wymaga nowego wyniku PNG,
chroni źródła/REF/REF_AI i odrzuca niezgodne rozmiary oraz wartości maski spoza 0..1.
Maska PNG jest szara 8-bitowa 0..255; `.npy` zawiera wartości 0..1. Nie ma automatycznego skalowania maski.
Dotychczasowy tryb bez argumentów pozostaje bez zmian.

Weryfikacja: `python Docs/Evidence/Mapa/qa/ai/test_maska.py` — 7 testów PASS; wynik w `test_maska-wynik.txt`.
Testy obejmują maskę zero/one/lokalną, zakres/NaN/Inf, rozdzielczość, niemutowanie wejść, brak wywołania
modelu w trybie mieszania i ochronę wejść/REF/REF_AI/istniejącego wyniku.
