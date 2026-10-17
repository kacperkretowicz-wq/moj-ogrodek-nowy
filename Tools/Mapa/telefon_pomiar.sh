#!/usr/bin/env bash
# Użycie (Git Bash): bash Tools/Mapa/telefon_pomiar.sh   — APK z MapaBuildAndroid.PomiarFps; wynik w Docs/Evidence/Mapa/telefon/*-v2.*
# Huawei: po instalacji USB potrafi wrócić do trybu HiSuite (bez ADB) — wtedy na telefonie wyłącz/włącz Debugowanie USB i wybierz „Przesyłanie plików”.
# Czeka na telefon w adb (do 2 h), instaluje APK pomiarowy, uruchamia, robi zrzut ogrodu i zbiera wynik.
ADB="/c/Program Files/Unity/Hub/Editor/6000.6.6f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe"
WT="$(cd "$(dirname "$0")/../.." && pwd)"
APK="${APK:-$WT/../builds-android/MojOgrodek-pomiar-fps.apk}"
OUT="$WT/Docs/Evidence/Mapa/telefon"
PKG=com.emberisles.mojogrodek
mkdir -p "$OUT"
end=$((SECONDS + 7200))
until "$ADB" devices | grep -qE "\sdevice$" || [ $SECONDS -ge $end ]; do sleep 5; done
"$ADB" devices | grep -qE "\sdevice$" || { echo "BRAK TELEFONU po 2 h"; exit 1; }
echo "telefon: $("$ADB" shell getprop ro.product.model | tr -d '\r')"
echo "bateria: $("$ADB" shell dumpsys battery | grep -i 'level' | head -1 | tr -d '\r')"
"$ADB" install -r "$APK" || { echo "INSTALACJA NIEUDANA"; exit 1; }
"$ADB" logcat -c
"$ADB" shell monkey -p $PKG -c android.intent.category.LAUNCHER 1 >/dev/null 2>&1
# Zrzut ogrodu w rozgrzewce pierwszej fazy (zaraz po wpisie o SpriteRendererach).
timeout 120 "$ADB" logcat -v time -s Unity 2>/dev/null | grep --line-buffered -m1 "MAPA_FPS SpriteRenderer" >/dev/null
sleep 1.2
"$ADB" exec-out screencap -p > "$OUT/p30pro-ogrod-v2.png"
# Koniec pomiaru (~75 s).
timeout 240 "$ADB" logcat -v time -s Unity 2>/dev/null | grep --line-buffered -m1 "KONIEC POMIARU\|BŁĄD" >/dev/null
sleep 1
MSYS_NO_PATHCONV=1 "$ADB" pull /sdcard/Android/data/$PKG/files/pomiar-fps.txt "$OUT/pomiar-fps-p30pro-v2.txt" >/dev/null
"$ADB" exec-out screencap -p > "$OUT/p30pro-wynik-v2.png"
cat "$OUT/pomiar-fps-p30pro-v2.txt"
