# Kompilacja offline (bez Unity)

Szybkie sprawdzenie, czy skrypty gry się kompilują, w środowisku bez Unity (np. agent w chmurze).
Nie zastępuje testów EditMode/PlayMode na CI — sprawdza tylko typy, nazwy i składnię C#.

- `przygotuj.sh` — raz: instaluje `dotnet-sdk-8.0` (z archiwum Ubuntu) i pobiera z api.nuget.org
  referencje Unity: `unityengine.modules` 2021.3.33 (moduły UnityEngine) i `unity3d.sdk` (UnityEditor.dll).
  Cache: `~/.cache/ogrodek-kompilacja` (zmienna `KOMPILACJA_CACHE`).
- `kompiluj.sh [repo]` — kompiluje `Assets/Scripts/**` (jak Assembly-CSharp) oraz
  `Assets/Tests/PlayMode/*.cs` i `Assets/Tests/EditMode/*.cs` z NUnit. Wynik `KOMPILACJA OK` albo lista błędów.

Ograniczenia: referencje są z Unity 2021.3, a gra jest na Unity 6. Brakujące API dopisujemy w `stuby/`
(`UGui.cs` — minimalny uGUI, `Unity6.cs` — np. `GetEntityId`), wyłącznie prawdziwe API Unity.
Podfoldery z własnym asmdef (`Assets/Scripts/Ember/*`) kompilują się tu razem z Assembly-CSharp.
