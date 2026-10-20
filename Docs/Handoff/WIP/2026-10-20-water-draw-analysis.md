# Woda: koszt draw calls — przerwane przed implementacją

## Dokładny stan

- Użytkownik zlecił zapis/push/handoff i zatrzymanie dalszego rozwoju.
- Analiza była wyłącznie do odczytu. **Nie edytowałem żadnego pliku źródłowego, prefabu ani sceny. Nie ma własnego WIP patcha do cofnięcia.**
- Checkout: `C:/Users/kretowicz_k/Documents/Codex/2026-10-20/pol-2/work/p1-initial-fix`, branch `codex/p1-initial-fixes`.
- Analizę zaczęto na `b81c742`. Root osobno przygotował `fde400f` doku; nie dotykano jego zmian ani commita.
- Nie uruchamiano Unity, kompilatora offline, testów ani modeli CPU. Nie utworzono commita optymalizacji i nie wykonano push.

## Rzeczywiste wejściowe pomiary operatora

Attribution v2 przekazane przez roota: sama woda Ogród85 / settled76, sadzenie+woda87 /72; Mapa140 /135 i144 /136. Obowiązujące limity79/139. Te wyniki nie potwierdzają jeszcze konkretnej liczby draw calls każdego renderera; wyodrębniają efekt wody jako następny cel.

## Przeczytane pliki i stwierdzona struktura

- `Assets/Scripts/GardenWaterSplash.cs`
- `Assets/Scripts/GardenWaterImpact.cs`
- `Assets/Scripts/GardenCareEffects.cs`
- `Assets/Prefabs/Imported/WaterImpact.prefab`
- `Assets/Materials/GardenSelection.mat`, `Assets/ImportedEmber/drop.png.meta`
- `Assets/Scripts/Mapa/MapaGra.cs` (`UkryjStarySwiat`, `DopasujEfekty`)
- Dotychczasowe kontrole `GardenEvidence` i `GardenConceptEvidence`.

Pool ma12 egzemplarzy prefabu. Każdy impact ma osobny LineRenderer ringu i2 SpriteRenderery kropli. Podlewanie emituje10 cząstek co0,055s; każda po0,36s uruchamia impact trwający0,42s. Jednocześnie może być aktywnych około8 impactów. Wspólny prefab/material nie scala osobnych LineRendererów w jeden mesh.

Ring używa `GardenSelection.mat` (GUID ad5f9dbb26d3ca140a883d9c08a66301, wbudowany shader10753, biała tekstura). Krople używają domyślnego materiału sprite10754 i oryginalnego Sprite `drop.png` (GUID bcafc7aff36d6f241b957516a2f64433). Różne ścieżki/materialy oraz oddzielne renderery są źródłowym powodem rozdrobnienia prezentacji; ostateczną liczbę GPU submissions trzeba sprawdzić w silniku.

## Parametry do zachowania

- Bez redukowania liczby kontaktów, kropli, pierścieni, cząstek ani puli12.
- Czas każdego impactu dokładnie0,42s.
- Ring:16 punktów, loop, radius0,035→0,23 z easingiem `1-(1-k)^2`, projekcja `GardenNavigation.World`, szerokość prefabu0,018, kolor(0,75;0,9;0,95), alfa0,65*(1-k).
- Krople:2, po przeciwnych stronach; x=±k*0,16, y=sin(k*pi)*0,18; skala0,04→0,01; kolor(0,77;0,91;1), alfa1-k; zachować rzeczywiste vertices/UV/pivot/PPU oryginalnego Sprite.
- Wszystkie trajektorie i skale mnożone przez `skala`. Mapa dodatkowo mnoży `ring.widthMultiplier` przez `MapaGra.Skala`; nie naliczyć tego drugi raz.
- Sortowanie: ring na `order`, krople na `order+1`; emitowanie używa soil.sortingOrder+7. Nie połączyć arbitralnie obu warstw w jeden Renderer, jeśli zmieni to wzajemną kolejność z obiektami świata.
- Świat mapy ukrywa nieoznaczone dzieci sceny ogrodu. `UkryjStarySwiat` zachowuje aktualne korzenie GardenWaterSplash. Nowy zbiorczy renderer umieszczony obok nich musi również zachować widoczną warstwę mapy.
- Nie zmieniać MapaDokAktywny — należy do roota. Nie zmieniać T02 ani progów budżetu.

## Kandydat do następnej implementacji — jeszcze nieprzyjęty

Zachować istniejącą pulę i logikę czasu; agregować aktywne geometrie według rzeczywistego sorting layer/order i materiału. Dla zwykłego podlewania wszystkie10 kontaktów mają ten sam order, więc zamiast wielu ringów i par kropli mogą wystarczyć2 ogrzane meshe: jeden dla wszystkich ringów na order, drugi dla wszystkich kropli na order+1. To zachowuje dwie istniejące warstwy. Deszcz na różnych rabatach musi zachować osobne grupy order; nie wolno globalnie spłaszczyć sortowania.

Do zbadania podczas implementacji:

1. `LineRenderer.BakeMesh` do ogrzanego bufora może zachować dokładne łączenia, szerokość i orientację istniejącego ringu. Alternatywą jest zgodna siatka miterów16-punktowego zamkniętego ringu, ale wymaga rzeczywistego A/B.
2. Krople można składać z oryginalnych Sprite.vertices/triangles/uv po macierzy istniejącego Transformu, bez wycinania nowego prostokąta i bez zmiany importera.
3. Wspólny atlas ringu i kropli może pomóc, lecz nie jest samodzielną naprawą wielu LineRendererów. Nie przygotowano atlasu ani nowego shadera.
4. Ogrzać bufor vertex/UV/color/index i meshe; nie tworzyć Material/Mesh/list/ToArray co klatkę. Zwolnić zasoby przy zniszczeniu.
5. Testy: identyczne próbki trajektorii/koloru/skali w0/0,21/0,42s,12-elementowa pula przy ponownym użyciu, wszystkie10 kontaktów zachowane, kolejność order/order+1 i różne ordery deszczu, brak dodatkowych rendererów/materialów podczas Emit, przerwanie/disable.
6. Operator porówna realny render i budżet tej samej sceny: sama woda oraz sadzenie+woda, ogród i mapa. Same2 Renderery w kodzie nie są dowodem draw cost ani zgodnego wyglądu.

## Bezpieczne wznowienie

Najpierw sprawdzić bieżący HEAD/status i najnowszy handoff roota. Ten dokument jest zapisem nieukończonej analizy, nie wdrożoną optymalizacją. Poprawki riga użytkownika są w osobnej kolejce/gałęzi; nie mieszać ich z tym checkoutem. Unity i kompilator pozostają wyłączną własnością validation_setup.
