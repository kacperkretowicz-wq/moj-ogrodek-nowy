# Trzy postacie 3D z sąsiadami (22.10.2026)

Port `MapaNpc.Krok` (trasa, `UnikajSasiadow`, `ZblizaZaBardzo`, losowy start, postoje) dla Haliny, Basi i Zdzisława
na trasach ze sceny `MapaOgrodu.unity`, z nogami `cs3d.CS3D` (= `sim.P3D` + powitanie, `Zatrzymaj`, `Kontroluj` jak w C#).
Odtwarza poślizg z PlayMode CI na 7376fee: przy mijaniu `odsuniecie` szło 0,16 j/s w kadrze, czyli w pionie kadru
0,62 j/s po ziemi (2,6× naturalnego tempa); kroki w miejscu nie nadążały, podparta stopa wychodziła poza zasięg nogi.

- `python sweep.py 60 load 20` — 60 losowych startów, profil `load` (6 klatek 0,33 s, potem 25–60 kl./s z zacięciami),
  20 s; wypisuje przypadki poślizgu > 3% drogi w podparciu z opisem stanu nóg. `... stare` — bez poprawki.
  Wynik 22.10: bez poprawki Halina 1, Basia 2 z 60 (do 19%); z poprawką 0, najgorzej 0,0%.
- `python det.py` — deterministyczne spotkanie Haliny i Basi (bez poprawki; `--poprawka` z nią; siatka startów wokół miejsca styku tras,
  30 kl./s, 10 s). Bez poprawki np. Halina s=7,869 k=+1, Basia s=0,0 k=−1: 76%. Kandydat na test EditMode.
- `run.py` — pojedyncze przebiegi z wypisaniem każdej postaci.
