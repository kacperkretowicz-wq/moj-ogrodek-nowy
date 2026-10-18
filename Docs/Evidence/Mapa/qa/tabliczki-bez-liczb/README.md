# Puste tabliczki po zakupie: lokalna korekta geometrii

Dotychczasowy globalny blank byl kopia tab1. Tab8 ma inny rect i pivot,
a tab12 jest znacznie wyzsza i ma silnie przesuniety pivot. Swap przy tym
samym Transform zmienial odpowiednio 8874 i33590 texeli alfy na worldgrid300.
Nawet tab1 tracila swoje2190 texeli halo128 przy eksporcie biblioteki.
To wyjasnia zielone slady starej geometrii po rzeczywistym zakupie PMv6.
Szczegoly i zrodla z hashami: independent-sign-geometry.json oraz overlay.

Generator tworzy jeden dodatkowy atlas Polana/tabliczki_bez_liczb.png:
1024x1024,9 sprite'ow SpriteMultiple,PPU300,limit2048,stale GUID/fileID.
Kazde liczbowe miejsce ma binding MapaMiejsce.tabliczkaBezLiczby.
Kazdy wariant zachowuje caly rectw/h,pivot,PPU oraz dokladna alfe runtime
zrodla z halo i istniejacymi ubytkami maski. Tab13 pochodzi z osobnego PNG.
Nie poprawiano przy tym source wyciec papieru ani ground.

Zmieniono wylacznie lokalny glif na papier: atrament, AA/poswiate oraz
zamkniete oczka cyfr. Ramy,gwozdzie,slupki i piksele poza maska sa identyczne.
Pierwszy Telea zachowywal jasny ksztalt oczek8/10/12; finalna maska wypelnia
oczka i obejmuje raster glifu. Dawne prototypy pozostaja w Logs v1/v2.

Kontrola rzeczywistego wygenerowanego atlasu: 9/9 PASS,0 zmian alfy,
0 RGB poza maska glifu,pivot/rect/PPU identyczne,bindingi9/9 w scenie.
Dwa testy fixture8/12 przechodza przez eksport PNG/meta; caly zestaw38/38 PASS.
Checker kontroluje nowy Multiple tak jak pozostale atlasy: PASS.
Generated-check.json zawiera wszystkie9 wariantow i hashe alfy.
Arkusz source/blank jest 1:1 i zostal potwierdzony zgodny z gotowym atlasem.
Alpha source/blank/diffx4 pokazano dla dwoch roznych geometrii8/12.
Odbior zakupu i wydajnosci po imporcie Unity jest osobna kontrola.