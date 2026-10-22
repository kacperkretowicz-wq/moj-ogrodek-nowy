#!/bin/bash
# Sprawdza kompilację C# gry bez Unity: Assets/Scripts + Assets/Tests/{PlayMode,EditMode}/*.cs.
# Użycie: Tools/KompilacjaOffline/kompiluj.sh [repo]   (najpierw raz: przygotuj.sh)
set -uo pipefail
TU=$(cd "$(dirname "$0")" && pwd)
REPO=${1:-$(cd "$TU/../.." && pwd)}
CACHE=${KOMPILACJA_CACHE:-$HOME/.cache/ogrodek-kompilacja}
PROJECT=${KOMPILACJA_PROJEKT:-$TU/testy/Testy.csproj}
DOTNET=${KOMPILACJA_DOTNET:-dotnet}
[ -f "$PROJECT" ] || { echo "Brak projektu kompilacji: $PROJECT" >&2; exit 2; }
[ -f "$CACHE/unityengine.modules/lib/netstandard2.0/UnityEngine.CoreModule.dll" ] || { echo "Brak referencji Unity: uruchom $TU/przygotuj.sh" >&2; exit 2; }
[ -f "$CACHE/unity3d.sdk/lib/UnityEditor.dll" ] || { echo "Brak referencji UnityEditor: uruchom $TU/przygotuj.sh" >&2; exit 2; }
command -v "$DOTNET" >/dev/null 2>&1 || { echo "Brak .NET SDK: $DOTNET" >&2; exit 2; }
"$DOTNET" build "$PROJECT" -p:Repo="$REPO" -p:Cache="$CACHE" -v minimal -nologo
STATUS=$?
if [ "$STATUS" -ne 0 ]; then
  echo "KOMPILACJA NIEUDANA (exit=$STATUS)" >&2
  exit "$STATUS"
fi
echo "KOMPILACJA OK (runtime + testy; sprawdzenie typow offline)"
