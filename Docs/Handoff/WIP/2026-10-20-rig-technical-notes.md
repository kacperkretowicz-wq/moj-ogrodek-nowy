# Szkielet NPC — stan roboczy 20.10.2026

## Potwierdzone źródła

Repo: `kacperkretowicz-wq/moj-ogrodek-nowy`, robocze `work/moj-ogrodek`.
Rigi sceny T02 są wycinankami: Transform + SpriteRenderer. Basia i Zdzisław mają SourceResidentCutout/UpperBody, dwie pojedyncze nogi i pojedyncze maski ramion. Halina ma płaskie Visuals z torso/head/left-arm/right-arm/left-leg/right-leg. Żaden z tych trzech rigów nie miał SpriteSkin. SpriteSkin w tej scenie należy do wycofanego awatara i nie jest źródłem nowej postaci.

Pakiet `com.unity.2d.animation` 16.0.1 jest już zainstalowany. W kodzie pakietu potwierdzono SpriteSkin : MonoBehaviour, SetRootBone, SetBoneTransforms, forceCpuDeformation, SetBones/SetBindPoses/BlendWeight. SpriteSkin deformuje w LateUpdate order 10. Nowy helper kości ma order 5.

`Halina_Water.anim` i `Halina_Walk.anim` w repo są puste: brak krzywych, brak bindingów, ustawienie długości 1 s. Nie wolno ich przedstawiać jako gotowych animacji.

`CozyDirector/Pan_Zdzisław.controller` ma BlendTree wskazujący źródłowe klipy SourceResidentCutout/... bez Visuals/...; builder retargetuje tylko AnimationClip, pomija BlendTree. Natywny ObserveButterfly nie wiąże obecnej hierarchii.

Otworzono A5 whole/leg/torso/arm źródła, BasiaArmSegments, after-basia.png, after-zdzislaw.png, R04-panel2, 07-owner-ref i R07. Zaakceptowane maski mają ostre granice podziału, bez zapasu pod ubraniem. Duże gesty barków wymagają ostrożnej oceny szwu.

## Pierwszy checkpoint: sam rig/chód (jeszcze bez wyniku Unity)

Nowe pliki w repo:
- Assets/Scripts/Mapa/MapaNpcSkora.cs
- Assets/Scripts/Mapa/MapaNpcSzkielet.cs
- Assets/Tests/EditMode/MapaNpcSzkieletTests.cs
- ich .meta

Adapter: MapaNpc.cs. Oryginalne 19 linii poprawki unikania P0 zachowano. Statystyki KatLewejNogi/KatPrawejNogi czytają nowe deformujące kości; dawny chód działa tylko przy braku gotowego nowego riga.

Na NPC jest 15 nowych kości i 6 SpriteSkin na istniejących rendererach. Pelvis → Spine → Head / Shoulder → Elbow → Hand; Pelvis → Hip → Knee → AnkleFoot. Brak nowych rendererów, materiałów i tekstur. Runtime kopia Sprite zachowuje źródłową teksturę/atlas, pivot i PPU. Siatka ma zagęszczenie przy stawach, wagi są rozdzielone pomiędzy dwie sąsiednie kości, a bindpose wynosi bone.worldToLocalMatrix * renderer.localToWorldMatrix. UV wyliczane z faktycznych vertices/uv źródła, z obsługą obrotu w atlasie. Cache żyje raz na kopię i jest zwalniany przy zniszczeniu NPC; brak alokacji w kroku chodu.

Animator nadal zapisuje stare ścieżki. Helper tylko odczytuje ich aktualną pozę i zapisuje nowe kości. Renderer transform nie otrzymuje dodatkowej delty. W pozie neutralnej pomiar BladPozyZrodlowej sprawdza wszystkie wierzchołki po wagach/bindpose; odbiór musi także porównać rzeczywisty render GPU źródła i skóry (editor-only WidokZrodlowyDoOdbioru).

Faza chodu zależy od faktycznego przemieszczenia, także podczas odsuwania od sąsiada. Stopy mają kotwicę w podparciu, kolano jest rozwiązane z dwóch odcinków, a lot stopy ma unoszenie i roll buta. Ramiona pracują w przeciwfazie, łokcie i nadgarstki mają osobny ruch; miednica/tułów/głowa mają małe przeciwne obroty. Stary skok, squash i obrót całej wycinanki są pomijane dla gotowego riga. Zwrot używa maksymalnie 10% zwężenia; faza nóg wygasa przed odbiciem, a po zmianie znaku resetuje kotwice. Środek dwóch rzeczywistych podeszw wyznacza odsunięcie od przezroczystego marginesu A5 do cienia kontaktowego.

Ograniczenie projekcji 2D: podczas ruchu w górę obrazu podparcie kończy się, gdy cel wychodzi poza zasięg łańcucha; nie przesuwamy zakotwiczonej stopy. Ten wariant wymaga oceny na nagraniu dla tras pionowych i ukośnych — same liczniki nie dowodzą naturalności.

Fixture przygotowany: 9 przypadków (liczba kości/skór/rendererów; dwa neutralne bindpose z odbiciem; pojedyncza źródłowa poza Animatora; wagi; obrócone UV; dwa chody 30/60 FPS; brak zapisów kości źródła i powrót). Nie uruchomiony w momencie notatki. Nie deklarujemy PASS.

Chroniona scena T02 nadal SHA256 a8d5597e5ae990a94c66ad2f3083ee182b2f64e3306d1950dd9f9950af8dfc50.

## Konieczna walidacja operatora

1. Offline kompilator z rzeczywistymi Unity.2D.Animation.Runtime.dll i Unity.Collections.dll.
2. EditMode MapaNpcSzkieletTests; następnie pełne EM/PM.
3. Prawdziwa mapa: każde NPC ma Gotowy=true, LiczbaSkor=6, LiczbaKosci=15; brak ostrzeżeń fallback i SpriteSkin.
4. Prawdziwe kolana i ruch obu nóg podczas autonomicznego patrolu; pomiar kotwicy tylko w rzeczywistej fazie podparcia.
5. Neutralny render źródło/skóra, identyczny seed, kadr i zamrożona poza Animatora. WidokZrodlowyDoOdbioru przełącza istniejące renderery, więc porównanie nie dodaje draw calls. Po przełączeniu skóry odczekać jej faktyczny LateUpdate przed GPU capture.
6. Draw calls ogród ≤79 / mapa ≤139 bez podnoszenia progów. SpriteSkin może zmienić batching mimo tej samej liczby rendererów — trzeba zmierzyć rzeczywisty wynik.
7. Nagrania rzeczywistego chodu i zwrotu Basi, Haliny i Zdzisława, przy ruchu poziomym, ukośnym oraz pionowym; ocena kolan, butów i szwów w 1× oraz zbliżeniu. Wyłącznie batchmode w kopii, operator validation_setup. Istniejący async GPU capture można rozszerzyć do 6–9 s / 720×1280.

## Oddzielny kolejny krok A8

Wstrzymany do zweryfikowanego checkpointu riga. Basia: istniejący klip 5.8 s, pełny postój do powrotu, rekwizyt łodygi przy realnym straganie/stacji. Halina: nowe własne fazy w nowych kościach i rzeczywista widoczna konewka przy widocznej pobliskiej roślinie, brak celu oznacza idle. Zdzisław: rzeczywisty widoczny motyl z MapaZycie, poprawna własna poza bez użycia błędnego tree.

Root zatwierdził minimalny read-only query MapaZycie oraz łącznie maksymalnie dwa nowe renderery lub ogrzane UI Images dla konewki i trzymanego kwiatu, dopiero po pomiarze. Maksymalnie dwie mocne czynności naraz. Żaden gest nie nalicza wody, roślin, plonu, monet ani nagrody. Trzy pełne pętle każdej czynności oraz przerwania w przygotowaniu/kontakcie/powrocie, powrót kości i zwolnienie rekwizytu przy disable.

## Aktualizacja checkpointu — c90620c

Po review zmieniono siatkę: jest teraz barycentrycznym zagęszczeniem WYŁĄCZNIE źródłowych trójkątów Sprite, bez geometrii ani UV w przyciętych marginesach atlasu. Test sprawdza pokrycie całego źródłowego trójkąta bez wyjścia na zewnątrz i poprawne UV.

Usunięto bezpośrednie ustawienie world position kostki po IK. Długości uda i podudzia są stałe; cel poza zasięgiem kończy podparcie, a cel lotu jest ograniczony do osiągalnej strefy. Maksymalne ugięcie to 115°. Diagnostyki RozciagniecieLewegoUda/Podudzia oraz prawe odpowiedniki czytają faktyczne długości względem bindpose. ZgiecieLewegoKolana/PrawegoKolana mierzą kąt obu realnych segmentów. PrzesuniecieLewejStopy/PrawejStopy mierzy rzeczywistą zmianę punktu kontaktu.

MapaNpc.OnDisable jawnie zeruje Idzie/v/Walking i neutralizuje szkielet. Sam Krok riga również sprawdza rzeczywiste npc.isActiveAndEnabled, nawet przy dt=0. Resume rozpoczyna gait od zera i bez poprzednich kotwic. Fixture zawiera 11 przypadków, w tym wyłączenie samego MapaNpc bez ręcznego wywoływania callbacku w EditMode.

Checkpointy: dd00793 (pierwszy), d8b02bb (siatka/IK), 0c6fab3 (typy lokalnych deklaracji C#), c90620c (lifecycle). W 0c6fab3 rodzic zawiera już scalone poprawki bazowego P1 i nagrody roota. Nadal bez własnego uruchomienia Unity/kompilatora. Root przygotowuje render GPU A/B w docelowym scenariuszu.

Osobny WIP A8: MapaZycie ma już niecommitowany odczyt NajblizszyWidocznyMotyl/CzyMotylWidoczny, oparty o rzeczywistą pulę oraz cache rendererów. Odczyt nie tworzy ani nie przestawia motyla. Rekwizyty/gesty/kontekst nie są jeszcze wdrożone.
