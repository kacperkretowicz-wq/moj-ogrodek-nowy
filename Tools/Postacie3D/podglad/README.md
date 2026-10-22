# Podgląd postaci 3D bez Unity (22.10.2026)

Narzędzia do oceny `Assets/Resources/Postacie3D/<id>/{model.bytes, atlas.png}` w chmurze, bez Edytora:

- `rend.py` — rasteryzacja jak shader `MojOgrodek/Mapa Postac3D` (4 rzuty atlasu × wagi widoków, kontur odwróconą bryłą,
  pochylenie 15°, obrót jak `MapaPostac3D`). `widoki.py <katalog> out.png` — obrót co 45° (0° = przodem do kamery).
- `sim.py` — lustro `MapaPostac3D.Animuj` (fazy podparcia/wymachu, IK nóg, opad bioder, tułów, ręce), FK i skinning.
  `stary.py` — dawny model kroku (sinus kąta biodra, 74e38ec) do porównań.
- `poslizg.py` — przesuw podpartej stopy w kadrze w marszu w bok, na skos i w pionie (dawny i obecny model).

Liczby z podglądu to model, nie pomiar z Unity: odbiór robi `MapaScenariuszPostacie3D` (PlayMode na runnerze CI).
Zależności: numpy, Pillow (scipy tylko dla `model3d.py`).
