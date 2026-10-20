# Kompilacja offline (bez Unity)

Szybkie sprawdzenie, czy skrypty gry się kompilują, w środowisku bez Unity (np. agent w chmurze).
Nie zastępuje testów EditMode/PlayMode na CI — sprawdza tylko typy, nazwy i składnię C#.

- `przygotuj.sh` — raz: instaluje `dotnet-sdk-8.0` (z archiwum Ubuntu) i pobiera z api.nuget.org
  referencje Unity: `unityengine.modules` 2021.3.33 (moduły UnityEngine) i `unity3d.sdk` (UnityEditor.dll).
  Cache: `~/.cache/ogrodek-kompilacja` (zmienna `KOMPILACJA_CACHE`).
- `kompiluj.sh [repo]` — kompiluje `Assets/Scripts/**` (jak Assembly-CSharp) oraz
  `Assets/Tests/PlayMode/*.cs` i `Assets/Tests/EditMode/*.cs` z NUnit. Wynik `KOMPILACJA OK` albo lista błędów.

## Windows z zainstalowaną Unity 6

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/KompilacjaOffline/kompiluj.ps1
```

Skrypt korzysta z SDK .NET i prawdziwych DLL dostarczonych z Unity **6000.6.5f1**,
bez uruchamiania Editora. Inna lokalizacja: `-UnityData '<Editor>/Data'`.
uGUI i TestRunner pochodzą z lokalnego cache szablonu Unity, a NUnit z wbudowanego
pakietu. Ścieżkę do tych DLL można podać przez `-UnityTemplateAssemblies`.
W tym wariancie istniejące stuby nie są kompilowane. `-Repo` pozwala sprawdzić
osobny checkout; `-Cache` ustawia katalog wyników poza repo.

Szkielety P1 i natywne dane Sprite wymagają również prawdziwych
`Unity.2D.Animation.Runtime.dll` oraz `Unity.Collections.dll` z zaimportowanego
projektu o tych samych wersjach pakietów. Domyślnie skrypt szuka ich w
`<Repo>/Library/ScriptAssemblies`; osobną ciepłą kopię można wskazać przez
`-UnityProjectAssemblies '<snapshot>/Library/ScriptAssemblies'`.
Brak tych plików zgłasza błąd. Skrypt nie uruchamia Unity ani nie wytwarza
zastępczych definicji `SpriteSkin`.

Oba skrypty wypisują `KOMPILACJA OK` dopiero po kodzie zakończenia 0 z `dotnet build`.
Brak projektu, SDK albo referencji kończy uruchomienie błędem. Pełny log kompilatora
pozostaje widoczny, także dla błędów MSBuild i przywracania zależności.
W Bash można wskazać SDK przez `KOMPILACJA_DOTNET`, a projekt przez
`KOMPILACJA_PROJEKT` (np. do sprawdzenia obsługi brakującego projektu).

Ograniczenia: referencje są z Unity 2021.3, a gra jest na Unity 6. Brakujące API dopisujemy w `stuby/`
(`UGui.cs` — minimalny uGUI, `Unity6.cs` — np. `GetEntityId`), wyłącznie prawdziwe API Unity.
Podfoldery z własnym asmdef (`Assets/Scripts/Ember/*`) kompilują się tu razem z Assembly-CSharp.
W stanie z 20.10 wariant z referencjami 2021.3 zgłasza również nieobsługiwane tu
`Object.FindObjectsByType<T>()` bez parametrów w `GardenAudioFeedbackEvidence`
oraz brak deklaracji `ExecuteEvents.initializePotentialDrag` w istniejącym stubie.
Są dostępne w lokalnych DLL Unity 6; wariant Windows sprawdza je bez stubów.
Nie należy uznawać błędu tego starszego zestawu referencji za wynik testu Unity.
To sprawdzenie składni i typów; nie wykonuje testów, importu assetów, kompilacji
shaderów ani walidacji granic asmdef. Pełne wyniki EditMode/PlayMode nadal wymagają Unity.
