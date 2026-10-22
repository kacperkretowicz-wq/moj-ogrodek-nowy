# Podgląd postaci 3D bez Unity (22.10.2026)

Narzędzia do oceny `Assets/Resources/Postacie3D/<id>/{model.bytes, atlas.png}` w chmurze, bez Edytora:

- `rend.py` — rasteryzacja jak shader `MojOgrodek/Mapa Postac3D` (4 rzuty atlasu × wagi widoków, kontur odwróconą bryłą,
  pochylenie 15°, obrót jak `MapaPostac3D`). `widoki.py <katalog> out.png` — obrót co 45° (0° = przodem do kamery).
- `sim.py` — lustro `MapaPostac3D.Animuj` (stopy w układzie ziemi, marsz i kroki w miejscu, IK nóg, opad bioder,
  tułów, ręce), FK i skinning. `stary.py` — dawny model kroku (sinus kąta biodra, 74e38ec) do porównań.
- `poslizg.py [--stary]` — poślizg podpartej stopy w kadrze, opad bioder, najwęższy rozstaw stóp i klatki bez podparcia
  na prostych w 6 kierunkach, łuku, zawracaniu i 60 s prawdziwych tras NPC ze sceny (prędkość jak `MapaNpc.Krok`),
  także przy 30 kl./s z zacięciami klatki do 0,33 s (wiersze `zaciecia`; nogi w podkrokach jak w Unity).
- `kadry.py <id> <wysokość> <kierunek x,y> <wyjście.png> [start s] [co klatek] [liczba]` — klatki marszu w stałym
  oknie kadru z miejscami przyziemienia stóp (np. obrót w miejscu i marsz w głąb: `basia .4 0,1 out.png 0 6 24`).

Liczby z podglądu to model, nie pomiar z Unity: odbiór robi `MapaScenariuszPostacie3D` (PlayMode na runnerze CI).
Zależności: numpy, Pillow (scipy tylko dla `model3d.py`).
