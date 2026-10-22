# Dźwięki czynności — źródła i naprawa 20.10.2026

Cztery nazwy i mapowanie zdarzeń pochodzą z `public/assets/audio` snapshotu
`ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff`. Trzy pliki webowe były prawie
nieme (plant/harvest/unlock); 20.10.2026 zastąpiono je ponownie pobranymi
oryginałami Kenney CC0. Zachowano istniejące GUID i mapowanie sceny.

- `plant.mp3`: Kenney RPG Audio `dropLeather.ogg`.
- `harvest.mp3`: Kenney RPG Audio `cloth1.ogg`.
- `unlock.mp3`: Kenney Interface Sounds `confirmation_004.ogg`.
- `water.mp3`: `touch/water.mp3`, istniejący plik dotykowej reakcji podlewania.

Autor i pierwotne strony: [Kenney RPG Audio](https://kenney.nl/assets/rpg-audio),
[Kenney Interface Sounds](https://kenney.nl/assets/interface-sounds).
Obie dołączone licencje to CC0. Pobranie bez konta/zakupu; koszt0.

Przygotowanie trzech efektów: ffmpeg, jawne mono44100Hz → gain → limiter →
libmp3lame q2, bez metadanych. Filtr po `aformat=channel_layouts=mono,aresample=44100`:
`volume=<gain>dB,alimiter=limit=0.630957:level=false:attack=0.1:release=15`.
Gains: plant +2.146186dB; harvest +4.361876dB; unlock −7.524238dB.

| Efekt | SHA256 oryginalnego OGG | SHA256 MP3 po przygotowaniu | RMS/peak float PCM dBFS |
|---|---|---|---|
| plant | 097e1d3b74949b0145fda0519d40b7e0773ab82ec4858727f95be830927e1a45 | 6062d44850849af96bcc8b91ae2ea870853a624d1342f944e1b728e5aaf978fc | −19.54 / −3.89 |
| harvest | ddb93a3671233f95da0e0b10367f082f7eb42fa6caaddcf776410aa8833c747d | 7a3223c5bda194a0b90be97a25d56e76be1bc656d7ad8210a4e065c4c8368859 | −20.21 / −3.87 |
| unlock | 568967a3d9f8a8f6af54ea01729c4882284308f2a27d78c07ffd7ee0d6951661 | b53127c2727eb690c25defbd9e637837e580fb38a637eb4e4c13f17f27ace6da | −19.30 / −8.44 |

Unity używa mono, Decompress On Load i PCM. Nowe3 mają normalize wyłączone:
ich miks ma zachować zmierzone RMS zamiast ponownej normalizacji do szczytu.
PCM unika ponownej stratnej kompresji już stratnego MP3. Pool czterech głosów
nie przerywa zajętych efektów; dźwięk można wyciszyć. Normalne i QA preferencje
są osobne. Nie zmieniono DSP buffer ani globalnej głośności komputera.

Muzyka/ptaki/deszcz to osobne pętle w `Resources/GardenBackground` z własnym
SOURCE.md i CC0. SFX, muzyka, odgłosy ogrodu i haptyka mają osobne ustawienia.

Sam poprawny import/AudioSource nie dowodzi odbioru słuchowego na telefonie.
