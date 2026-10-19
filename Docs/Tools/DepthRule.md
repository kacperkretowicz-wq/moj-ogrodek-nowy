# DepthRule — jedna reguła głębi i audyt

## Reguła

`Ember.Quality.DepthRule.DepthRule.Order(feetWorldY, band, footOffset)` liczy
`sortingOrder` z pozycji stóp w świecie:

```text
Actor = 5000 - RoundToInt((feetWorldY + footOffset) / Sin(0,72) * 100)
wynik = Actor + offset pasma
```

Pasmo `Actor` jest bajtowo zgodne obliczeniowo z formułą używaną przez
`CozyWorldDepth`: te same stałe, kolejność działań, `Mathf.Sin` i
`Mathf.RoundToInt`.

| Pasmo | Offset | Zastosowanie |
|---|---:|---|
| `Ground` | -3 | ziemia i ścieżki |
| `Shadow` | -2 | cień kontaktowy właściciela |
| `Back` | -1 | tył stacji, np. tył stołu |
| `Actor` | 0 | postać, roślina lub obiekt |
| `Front` | +1 | front stacji, np. blat przed postacią |
| `Fx` | +2 | efekt nad właścicielem |
| `Ui` | +3 | świat-UI i bąbelki |

Przykład dla `feetWorldY = 1` i `footOffset = 0`: `Actor = 4848`.
Wyniki pasm od `Ground` do `Ui` to `4845…4851`.

Deklarowana rozdzielczość Y wynosi `0,1` jednostki świata. Zmiana efektywnego
Y o `0,1` zmienia bazę o co najmniej 15 orderów. Całe pasmo zajmuje 7 orderów,
więc pasma obiektów odległych o co najmniej `0,1` nie nakładają się.
Udokumentowany zakres efektywnego `feetWorldY + footOffset` to `-180…245`.
W tym zakresie wszystkie pasma mieszczą się z zapasem w zakresie renderera
`-32768…32767`. Reguła nie klamruje wyniku, aby zachować zgodność `Actor`.

## Uruchomienie audytu

Jedyny wspierany runner tego worktree:

```bash
/workspace/koordynacja/asystent-narzedzi/depth-rule/unity-run.sh exec \
  -executeMethod Ember.Quality.DepthRule.DepthRuleCli.Run \
  -drOut /workspace/koordynacja/asystent-narzedzi/depth-rule/proba/ \
  -drRoot /workspace/wt-tools-depth \
  -drBaseline /workspace/wt-tools-depth/Assets/Editor/Quality/DepthRule/depth-baseline.json
```

`-drRoot` i `-drBaseline` są opcjonalne. Domyślnie wskazują otwarty projekt
oraz baseline dostarczony z narzędziem. `-drOut` jest wymagany.

Kody wyjścia:

- `0` — brak nowych wpisów względem baseline;
- `1` — raport powstał, ale zawiera nowe ręczne ustawienia;
- `2` — błąd argumentu, katalogu lub baseline.

W Editorze ten sam audyt uruchamia menu
`Tools/Ember/Quality/Depth Audit`. Wynik trafia wtedy do
`Library/DepthRule/`.

## Wyniki

`depth-audit.json` zawiera stabilne klucze, pełne wpisy kodu i YAML oraz
liczniki. `raport.md` podaje liczby, klasyfikacje, pliki z największym długiem,
nowe wpisy i przykłady nazw zawierających Basia/Table/Stol/Stragan/Stall.

Klasyfikacje kodu:

- `ZGodne` — wyrażenie wywołuje `DepthRule`;
- `FormułaY` — wyrażenie liczy order z Y lub `footOffset`;
- `Stała` — literał liczbowy, tekstowy, logiczny albo `null`;
- `Względne` — `+=`, `-=` albo order wyprowadzony przez `+`/`-`;
- `Inne` — pozostałe przypisanie.

Skaner nie ładuje scen. Czyta tekstowo:

- `Assets/Scripts/**/*.cs` i `Assets/Editor/**/*.cs`;
- wszystkie `*.unity` i `*.prefab` pod `Assets/` poza wyjściem generatorów (niżej);
- komponenty YAML `SpriteRenderer`, `SortingGroup`,
  `ParticleSystemRenderer`, `Canvas`, `MeshRenderer`, `LineRenderer`,
  `TrailRenderer` i `SkinnedMeshRenderer`.

Pomija własny folder `DepthRule` oraz katalogi `Tests`. Komentarze i literały
tekstowe C# nie tworzą fałszywych przypisań.

Skan YAML pomija też wyjście generatorów (`GeneratedYaml` w `DepthAudit.cs`).
Ręczna edycja tych plików i tak znika przy przebudowie, a baseline po `fileID`
nie nadąża za przebudową:

- folder `Assets/Scenes/W2/` — scenę i prefab `W2Farma` (oraz
  `Generated/Session-*.unity`) pisze `W2FarmGenerator`: `DepthRule.ActorBaseOrder`
  + ranga Y stóp, kontrola w CI: `W2LayoutValidator` i `W2FarmGeneratorTests`.
  Każda przebudowa, także ta w `W2FarmGeneratorTests`, nadaje wszystkim obiektom
  nowe `fileID`.
- tylko plik `Assets/Scenes/Mapa/MapaOgrodu.unity` — pisze go Python
  (`Tools/Mapa/unity.py`), którego skaner C# nie czyta. `sortingOrder` to wiersz
  podstawy obiektu na zdjęciu (`MapaObiekt.Kolejnosc`), więc każdy obiekt ma
  niezerowy order z założenia, a dodanie obiektu przenumerowuje dalsze `fileID`.
  Kolejności zapisanej w tej scenie nie sprawdza żaden test CI; sprawdzają ją
  tylko narzędzia offline (`podglad.py`, `qa_wyciecia.py`). Inne sceny w
  `Assets/Scenes/Mapa/` są skanowane normalnie.

Kod C# generatorów i skryptów mapy (`Assets/Editor/W2Farm`, `Assets/Scripts/Mapa`)
nadal przechodzi przez skaner i baseline.

## Baseline i guard

Baseline przechowuje znany dług. Klucz C# składa się z pliku i
znormalizowanego przypisania. Klucz YAML składa się z pliku i `fileID`.
Numery linii nie należą do klucza. Powtórzenia są liczone jako wielozbiór,
więc drugi identyczny wpis w tym samym pliku nadal jest nowy.

Świadome odświeżenie baseline:

1. Uruchom CLI z obecnym baseline. Kod `1` jest oczekiwany przy nowym długu.
2. Przejrzyj cały `raport.md` i `depth-audit.json`.
3. Potwierdź, że każdy nowy wpis jest zamierzony i nie powinien używać
   `DepthRule.Order`.
4. Dopiero wtedy skopiuj wynik:

```bash
cp /workspace/koordynacja/asystent-narzedzi/depth-rule/proba/depth-audit.json \
  /workspace/wt-tools-depth/Assets/Editor/Quality/DepthRule/depth-baseline.json
```

`DepthRuleGuardTests` skanuje prawdziwy projekt. Nie blokuje długu zapisanego
w baseline, ale blokuje każdy nowy wpis.

## Plan migracji produkcji

To kolejność ograniczająca ryzyko. Ten etap nie zmienia żadnego z tych plików.

1. Rdzeń zgodności: `CozyWorldDepth.cs`, potem `GardenResidentDepth.cs`.
2. Stacje i rigi: `CozyStationLayerBuilder.cs`,
   `CozyRigAndAnimationBuilder.cs`, `CozyLayeredRigBuilder.cs`,
   `ImproveMainResidents.cs`.
3. Cienie: `GardenContactShadow.cs`; cień właściciela przechodzi do `Shadow`.
4. Efekty: `GardenWaterSplash.cs`, `GardenWaterImpact.cs`,
   `GardenCareEffects.cs`, `GardenActionReactions.cs`,
   `CozyVFXAndBubbleFactory.cs`, `CozyPlayerWork.cs`.
5. Warstwy interakcji i ekspozycji: `GardenSelection.cs`,
   `GardenBouquetDisplay.cs`.
6. Narzędzia historyczne i asercje: `SceneAutoFixer.cs`,
   `GardenVisualFocusEvidence.cs`.
7. `NativeGarden.cs` dopiero po osobnym planie rozbicia i testach regresji.
8. Na końcu sceny i prefaby: migracja po `fileID`, z osobnym diffem YAML,
   renderem Basi przy stole i testem guard.

## Ograniczenia

Skaner C# jest leksykalny, nie semantyczny. Nie śledzi wartości przez zmienne,
metody ani refleksję. Skan YAML rozpoznaje tylko wymienione identyfikatory
typów Unity i jawne pola liczbowe. Nie skanuje `Packages`, `Library`, kodu
wygenerowanego poza wskazanymi katalogami ani ustawień tworzonych wyłącznie
w runtime bez przypisania do badanych właściwości.
