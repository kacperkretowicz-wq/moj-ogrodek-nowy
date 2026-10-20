#!/bin/bash
# Jednorazowo: .NET SDK z archiwum Ubuntu i referencje Unity z api.nuget.org do katalogu cache.
set -e
CACHE=${KOMPILACJA_CACHE:-$HOME/.cache/ogrodek-kompilacja}
SUDO=; [ "$(id -u)" = 0 ] || SUDO=sudo
command -v dotnet >/dev/null || { $SUDO apt-get update -q && DEBIAN_FRONTEND=noninteractive $SUDO apt-get install -y -q dotnet-sdk-8.0; }
mkdir -p "$CACHE"
pobierz() { # id wersja
  [ -d "$CACHE/$1/lib" ] && return
  curl -fsSL -o "$CACHE/$1.nupkg" "https://api.nuget.org/v3-flatcontainer/$1/$2/$1.$2.nupkg"
  mkdir -p "$CACHE/$1" && (cd "$CACHE/$1" && unzip -q -o "../$1.nupkg")
}
pobierz unityengine.modules 2021.3.33
pobierz unity3d.sdk 2021.1.14.1
echo "Gotowe: $CACHE"
