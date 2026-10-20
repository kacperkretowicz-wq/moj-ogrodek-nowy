#!/bin/bash
# Sprawdza kompilację C# gry bez Unity: Assets/Scripts + Assets/Tests/{PlayMode,EditMode}/*.cs.
# Użycie: Tools/KompilacjaOffline/kompiluj.sh [repo]   (najpierw raz: przygotuj.sh)
TU=$(cd "$(dirname "$0")" && pwd)
REPO=${1:-$(cd "$TU/../.." && pwd)}
CACHE=${KOMPILACJA_CACHE:-$HOME/.cache/ogrodek-kompilacja}
[ -d "$CACHE/unityengine.modules" ] || { echo "Brak referencji: uruchom $TU/przygotuj.sh"; exit 2; }
OUT=$(dotnet build "$TU/testy/Testy.csproj" -p:Repo="$REPO" -p:Cache="$CACHE" -v q -nologo 2>&1 | grep -E " error " | sed "s|$REPO/||;s| \[/.*||" | sort -u)
if [ -z "$OUT" ]; then echo "KOMPILACJA OK (runtime + testy)"; exit 0; else echo "$OUT"; echo "BLEDOW: $(echo "$OUT" | wc -l)"; exit 1; fi
