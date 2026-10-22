# P1 A3 — przygotowane do walidacji

Nie uruchomiono kompilatora ani Unity. Operator: validation_setup; root koordynuje slot CI.

## Pliki A3

- Assets/Scripts/Mapa/MapaRabata.cs — detekcja rzeczywistej zmiany fazy, 0,34 s przenikania i wzrost do 4%, dojrzałość/nod/blik, anulowanie A2/A4/zbiór/disable. DefaultExecutionOrder(20) porządkuje odczyt po MapaGra oraz walidację po jego LateUpdate(-weak).
- Assets/Scripts/Mapa/MapaPrzenikanie.cs + .meta — jedna rozgrzana siatka 6 quadów/24 wierzchołków na rabatę. Zastępuje source SR jedynie w czasie efektu przez forceRenderingOff. Zachowuje poprzednią wartość tej flagi i nie dotyka źródłowych sprite/enabled/material/transform/color. Bufory są tworzone przy Wlacz; w Krok nie ma nowych obiektów/tablic. Natywne widoki SpriteDataAccessExtensions unikają kopii Sprite.vertices/uv. Samplowanie UV jest afiniczne, obsługuje inny rect, rozmiar, pivot, flip i prostokątne pakowanie atlasu. Packed Tight ma jawny fallback z licznikiem. Test całego katalogu wymaga braku fallbacków standardowych faz.
- Assets/Resources/MapaPrzenikanie.shader + .meta — jeden przebieg i dwie tekstury, maska granic, interpolacja premultiplied. Ton/pogoda/chmury jak MapaTon. Blik ciepły, maks18%, wyłącznie jaśniejsze piksele i krótki ruchomy pas; nie rozjaśnia ciemnego konturu. Resources gwarantuje obecność w buildzie.
- Assets/Scripts/Mapa/MapaGra.cs — pojedynczy argument p.growth >= 1f w UstawStan.
- Assets/Tests/EditMode/SadzenieIOdzycieTests.cs — jedna linia, piąty argument false w refleksji.
- Assets/Tests/EditMode/MapaWzrostTests.cs + .meta — przygotowane5testów: wszystkie fazy prawdziwego katalogu, przerwania, sort/flip/pivot, blik bez zmiany źródła, faktyczny render czerwony→purpura→niebieski z prostokątnych wycinków tekstury i wykluczeniem zielonego sąsiada. To przygotowane testy, bez wyniku.

## Dokładny adapter PM

W istniejącym bloku przed `05a-pop-fazy` (który już zmienia growth1, moisture50 i RefreshBedVisual):

```csharp
int przenikaniaPrzed = r0.LiczbaPrzenikanFaz;
int fallbackPrzed = r0.LiczbaPominietychPrzenikan;
// istniejące g.state.plants[0].growth=1, moisture=50 i RefreshBedVisual(0)
yield return new WaitForSeconds(0.1f);
Sprawdz(r0.PrzenikanieFazTrwa && r0.PostepPrzenikania > 0f && r0.PostepPrzenikania < 1f
    && r0.ObrazPrzenikania && r0.ObrazPrzenikania.enabled
    && r0.rosliny.All(r => !r || r.forceRenderingOff)
    && r0.LiczbaPrzenikanFaz == przenikaniaPrzed + 1
    && r0.LiczbaPominietychPrzenikan == fallbackPrzed,
    "Rzeczywista faza przenika jednym przebiegiem bez fallbacku: " + r0.PowodPominieciaPrzenikania);
Sprawdz(r0.SkalaPopuRosliny(0) > 1.02f && r0.SkalaPopuRosliny(0) <= 1.041f,
    "Przenikaniu towarzyszy lekki wzrost do4procent");
Kadr(cam, "05a-przenikanie-fazy");
yield return new WaitForSeconds(0.5f);
Sprawdz(!r0.PrzenikanieFazTrwa && Mathf.Abs(r0.SkalaPopuRosliny(0)-1f)<.001f,
    "Przenikanie i skala kończą się poniżej sekundy");
```

Ważne: po dojrzeniu ten sam mesh może na0,55s obsługiwać sam blik; nie wymagaj bezwarunkowo mesh.enabled==false w arbitralnej chwili. Gdy SilaBlikuGotowosci==0 i !PrzenikanieFazTrwa, mesh ma być wyłączony i source.forceRenderingOff wraca do wartości sprzed efektu.

Przed zbiorem próbka dojrzałości: przez6,2s (WaitForSeconds .05 albo yield null) zbierz maxAbs(r0.SklonGotowosci), maxBlik. Wymagaj maxSkłon>0,8 oraz<=1,201, maxBlik>.6 i<=1; co najmniej jedna próbka neutralna (blik0, nieprzenikanie, sourceRenderery przywrócone). Sprawdź, że source color nie staje się biały na skutek bliku; dokładny shader pikselowy i kontur obejrzyj na prawdziwym kadrze/filmie. Podczas suszy lub ukrytego kiełka SilaBlikuGotowosci/SklonGotowosci mają0.

Negatywy: świeży/reloadowany profil nie dodaje LiczbaPrzenikanFaz; silna susza -weak i wyjście po podlewaniu bez nowego przenikania; zbiór w trakcie przenikania oddaje forceRenderingOff i nie zostawia mesha; wyłączenie MapaRabata przywraca kolor/skalę/bazową rotację i forceRenderingOff. Starsze testy A2/A4 pozostają.

## Review / bramki

- Grupowanie6quadów używa sortu źródeł wewnątrz mesha i warstwy/minOrder źródeł. Obejrzeć przód/tył rabaty oraz przejście NPC obok niej; nie dopisywano długu DepthRule ani zmian scen.
- Jedno okno1draw zastępuje6sprite'ów, ale rzeczywisty draw/CPU musi przejść79/139 bez zmiany budżetów. Pomiar aktywnej fazy oraz bliku i wszystkie16rabat włącznie z pogodą; sam spoczynek nie wystarcza.
- NativeSlice/GetVertexAttribute i shader wymagają faktycznej kompilacji Unity. Wyników nie deklarowano.
- Film/kadry faza0→1,1→2,2→3, początek/pół/finał,5,4s cykl gotowości, przerwanie i susza. Porównać z A02/R04 z repo; bez buziek i bez nowej grafiki.
