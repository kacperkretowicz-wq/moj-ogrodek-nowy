# Lokalna korekta fizycznego iglaka 074/075: V5

Pierwotnie dziury dolnej korony nalezaly do plot-8, pien do lisciaste179
(inna kepa wiatru), a known i zakladki sasiadow zachowywaly obrys drzewa.
Regula V5 obejmuje 25 522 texele, sprawdza boxy szesciu zrodel oraz hash
kolorow ROI. Stopa 074/075 = [465.67,572], sortowanie 572. Finalna alfa obu
segmentow jest zamknieta do maski; inne sprite nie kopiuja jej przez over/halo.
Te same source kolory, maska i stopa obowiazuja biblioteczny swierk_01.

Aktualne dowody:

- `source-maska-ground-v5.png`: source 3x / finalna maska / faktyczne podloze.
- `swierk_01.png` i `swierk_01-magenta-1to1.png`: rzeczywisty finalny eksport.
- `actual-alpha-check.json`: 25 522 texele, 0 brakow / 0 poza / 0 kopii u sasiadow.
- `library-check.json`: 95/95 wycinkow obu stron oraz tabliczka 13 zgodne.
- `biblioteka15-magenta-1to1.png`: wszystkie 15 aktualnych PNG, bez retuszu.
- `biblioteka15-metryki.json`: aktualne hashe/pivoty; pozostale 14 PNG bez zmian.
- `grabcut-powtarzalnosc.json`: historyczne powtorzenie GrabCut seed17, 14/14.
- `raport.json`: koncowy pipeline offline, max0, zaslony4/5/0, 36 testow PASS.
- `ograniczenie-podmalowania/`: rzeczywiste rendery V5 i konkretne pomiary RGB.

V3 i V4 zachowano w podkatalogach wraz z wykrytymi defektami. Obraz
kontur-v5-review pokazuje kandydat z 152 dodatkami AA; finalna maska usuwa
jeden sporny teksel trawy (1472,1589), zostawiajac 151 dodatkow wobec V4.
Biezace liczby i rzeczywisty eksport maja pierwszenstwo przed kandydatem.

Duza szczelina i obcy pien sa naprawione, ale cienka kremowa obwodka po
odsunieciu nadal istnieje w podmalowaniu ground. Zgodnosc odsłonietych
pikseli z tonedground: prawo895/895, lewo772/866 przy tolerancji3RGB.
Nie uznajemy tego ograniczenia za naprawione ani za brakujaca wlasnosc
source; nie poszerzano ponownie maski i nie ukrywano amplitudy ruchu.

Las produkcyjny: swierk_01/04/07, wagi3/3/2; 447 obiektow w atlasie1024x512.
12 innych masek biblioteki jest referencjami, nie klonami produkcyjnymi.
Dodatkowo przywrocono lokalne jasne liscie018/024/026 i66 texeli obrysu086;
nie stanowi to odbioru wszystkich kep. 086 nadal zawiera obce elementy,
iglaste050/052 maja niepelne wlasnosci SLIC, luki lisciaste051/053 odrzucono.
Pelny raport QA wyciec jest w ../wyciecia-po; finalne Unity osobno.
