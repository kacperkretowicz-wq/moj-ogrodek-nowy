using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;

namespace Ember.Mapa
{
    // Animator odczytywany po ewaluacji jest źródłem gestów. Wyłącznie ta klasa zapisuje nowe kości.
    // SpriteSkin deformuje po nas: pakiet 2D Animation ma LateUpdate order=10.
    [DefaultExecutionOrder(5)]
    [DisallowMultipleComponent]
    public sealed class MapaNpcSzkielet : MonoBehaviour
    {
        sealed class Powiazanie
        {
            public Transform zrodlo, kosc;
            public Vector3 offsetZrodla;
        }

        sealed class Konczyna
        {
            public Transform gora, staw, koniec, zrodlo;
            public Vector3 stawSpoczynek, koniecSpoczynek, kontaktLokalny;
            public Vector3 offsetZrodla;
            public Quaternion goraBaza, stopaSpoczynek;
            // W przestrzeni postaci: biodro–kostka w pozie spoczynkowej i suma obu odcinków (granica IK).
            public float dlugosc, zasiegIk;
            // Z pozy spoczynkowej tej klatki: kontakt z ziemią, wektor kostka→kontakt i boczne przesunięcie,
            // które stawia kostkę pod biodrem.
            public Vector2 ziemia, kontaktOffset, poprzedniKontakt;
            public float podBiodrem, poprzedniaZiemia;
            // Podparta stopa stoi w świecie w osi X (kotwica). W osi Y idzie z ziemią postaci: w widoku z przodu
            // ruch w górę i w dół ekranu to głębia, więc nie rozciąga nogi.
            public float kotwicaX, startX, celX, zostaloX, x, h, wysokoscStartu, uniesienie;
            public float fazaOderwania, fazaPoprzednia, lot, czasLotu;
            public float bladKotwicy, skokStopy, poslizg;
            public bool podparcie = true, bylaPodparta;
        }

        struct Skora
        {
            public SpriteRenderer obraz;
            public Sprite oryginal, kopia;
            public SpriteSkin skora;
        }

        MapaNpc npc;
        Transform aktor, szkielet, miednica, tulow, glowa;
        // Rodzic kości Head i Shoulder: Spine, gdy w źródle głowa jest dzieckiem tułowia (Basia, Zdzisław),
        // albo Pelvis, gdy jest jego rodzeństwem (Halina: Visuals/head, Visuals/*-arm obok Visuals/torso).
        // Pod Spine z animowaną skalą Y torso obrót głowy dawał ścinanie, którego TRS nie odtwarza
        // (~2e-5 świata w Greeting; plan szkieletu 20.10, pkt 6). Wymach tułowia dostaje wtedy obrót wokół Spine.
        Transform gornaCzesc;
        readonly List<Powiazanie> powiazania = new List<Powiazanie>(8);
        readonly List<Skora> skory = new List<Skora>(6);
        Konczyna lewaNoga, prawaNoga, lewaReka, prawaReka;
        Konczyna[] nogi = new Konczyna[0];
        Vector2 poprzedniaPodstawa, kierunek = Vector2.right;
        Vector3 punktStopLokalnie;
        float dystansKroku, udzial, faza, wzrostSwiata, dlugoscKroku;
        int poprzedniZwrot;
        bool podstawaZnana, gotowy;

        // Chód (krok 3 planu szkieletu, 20.10.2026; model i strojenie: Tools/AnalizaSzkieletu/gait_v2.py).
        // Faza z przebytej drogi, długość cyklu z zasięgu prawdziwych nóg, miednica jak odwrócone wahadło:
        // opada tylko tyle, by podparte stopy były w zasięgu. Podparcie przez 58% cyklu daje zawsze chwilę
        // podwójnego podparcia, więc nigdy obie stopy nie są w powietrzu. MapaNpc nie przekracza prędkości naturalnej.
        public const float Kadencja = 2.1f;          // kroki na sekundę przy prędkości naturalnej
        const float UdzialPodparcia = .58f;
        const float Wysieg = .38f;                   // podparta stopa od +Wysieg do −Wysieg długości nogi względem biodra
        const float Zasieg = .99f;                   // najdalszy cel podpartej stopy; IK obcina dopiero przy .999
        const float ZasiegWymachu = .995f;
        const float Uniesienie = .06f;               // stopa w wymachu, w długościach nogi (kolano ~45°)
        const float Wznoszenie = 1.2f;               // długości nogi na sekundę: miednica wraca w górę płynnie
        const float Ladowanie = .85f, Puszczanie = .3f;
        const float CzasDostawienia = .26f;          // krok dostawiający po zatrzymaniu
        const float CzasWygaszenia = .4f;            // z IK do pozy Animatora, gdy stopy już stoją w pozie spoczynkowej
        const float CzasWymachu = (1f - UdzialPodparcia) * 2f / Kadencja;
        const float NajnizejMiednica = -.3f;         // w długościach nogi; głębiej noga odrywa się wcześniej
        float dlugoscNogi, dlugoscNogiSwiata, predkoscNaturalna, opad, wagaNog;
        bool nogiAktywne, chodzi, ustalone;
        int przyziemienia, wczesneOderwania;

        public bool Gotowy => gotowy;
        public float PredkoscNaturalna => predkoscNaturalna;
        public float DlugoscKroku => dlugoscKroku;
        // Nogi pod IK: w chodzie i w dostawianiu po zatrzymaniu. Poza tym kości nóg mają pozę Animatora.
        public bool NogiAktywne => nogiAktywne;
        public bool ObieStopyWPowietrzu => nogiAktywne && !lewaNoga.podparcie && !prawaNoga.podparcie;
        public int Przyziemienia => przyziemienia;
        public int WczesneOderwania => wczesneOderwania;
        // Ruch podpartej stopy w tej klatce poza ruchem ziemi postaci w osi Y; przy zwrocie w odbitym układzie.
        public float PoslizgStop => lewaNoga != null ? Mathf.Max(lewaNoga.poslizg, prawaNoga.poslizg) : 0f;
        public float OpadMiednicy => aktor ? opad * Mathf.Abs(aktor.lossyScale.y) : 0f;
        public int LiczbaSkor => skory.Count;
        public int LiczbaKosci => szkielet ? szkielet.GetComponentsInChildren<Transform>(true).Length - 1 : 0;
        public float FazaKroku => faza;
        public float UdzialChodu => udzial;
        public Vector3 OdsuniecieStop => aktor ? aktor.TransformVector(punktStopLokalnie) : Vector3.zero;
        // Odczyty dotyczą nowych, rzeczywiście deformujących grafikę kości.
        public float KatLewejNogi => Kat(lewaNoga);
        public float KatPrawejNogi => Kat(prawaNoga);
        public float KatLewegoKolana => lewaNoga != null ? Mathf.DeltaAngle(0f, lewaNoga.staw.localEulerAngles.z) : 0f;
        public float KatPrawegoKolana => prawaNoga != null ? Mathf.DeltaAngle(0f, prawaNoga.staw.localEulerAngles.z) : 0f;
        public bool LewaStopaPodparta => lewaNoga != null && lewaNoga.podparcie && udzial > .98f;
        public bool PrawaStopaPodparta => prawaNoga != null && prawaNoga.podparcie && udzial > .98f;
        public Vector2 LewaStopa => Kontakt(lewaNoga);
        public Vector2 PrawaStopa => Kontakt(prawaNoga);
        public float BladLewejKotwicy => lewaNoga != null ? lewaNoga.bladKotwicy : 0f;
        public float BladPrawejKotwicy => prawaNoga != null ? prawaNoga.bladKotwicy : 0f;
        public float RozciagniecieLewegoUda => ProporcjaDlugosci(lewaNoga, true);
        public float RozciagniecieLewegoPodudzia => ProporcjaDlugosci(lewaNoga, false);
        public float RozciagnieciePrawegoUda => ProporcjaDlugosci(prawaNoga, true);
        public float RozciagnieciePrawegoPodudzia => ProporcjaDlugosci(prawaNoga, false);
        public float ZgiecieLewegoKolana => ZgiecieKolana(lewaNoga);
        public float ZgieciePrawegoKolana => ZgiecieKolana(prawaNoga);
        public float PrzesuniecieLewejStopy => lewaNoga != null ? lewaNoga.skokStopy : 0f;
        public float PrzesunieciePrawejStopy => prawaNoga != null ? prawaNoga.skokStopy : 0f;

        static float Kat(Konczyna k) => k != null ? Mathf.DeltaAngle(0f, (Quaternion.Inverse(k.goraBaza) * k.gora.localRotation).eulerAngles.z) : 0f;
        static Vector2 Kontakt(Konczyna k) => k != null ? (Vector2)k.koniec.TransformPoint(k.kontaktLokalny) : Vector2.zero;
        static float ProporcjaDlugosci(Konczyna k, bool gora) => k == null ? 1f
            : gora ? k.staw.localPosition.magnitude / Mathf.Max(.000001f, k.stawSpoczynek.magnitude)
            : k.koniec.localPosition.magnitude / Mathf.Max(.000001f, k.koniecSpoczynek.magnitude);
        static float ZgiecieKolana(Konczyna k) => k == null ? 0f
            : Vector2.Angle(k.staw.position - k.gora.position, k.koniec.position - k.staw.position);

        public bool Podlacz(MapaNpc wlasciciel)
        {
            if (gotowy) return true;
            if (!wlasciciel || !wlasciciel.Postac) return false;
            npc = wlasciciel; aktor = npc.Postac; wzrostSwiata = npc.wysokosc;
            string profil = npc.wzor.Contains("Halina") ? "halina" : npc.wzor.Contains("Basia") ? "basia"
                : npc.wzor.Contains("Zdzis") ? "zdzislaw" : null;
            if (profil == null) return false;
            Transform l = Znajdz("left-leg"), r = Znajdz("right-leg");
            Transform a = Znajdz("left-arm"), b = Znajdz("right-arm");
            Transform h = Znajdz("head"), t = Znajdz("UpperBody");
            if (!t) t = Znajdz("torso");
            if (!MaGrafike(l) || !MaGrafike(r) || !MaGrafike(a) || !MaGrafike(b) || !MaGrafike(h) || !MaGrafike(t))
                return false;
            try
            {
                szkielet = Wezel("Szkielet NPC · biodra i stawy", aktor, Vector3.zero);
                miednica = Wezel("Pelvis", szkielet, szkielet.InverseTransformPoint((l.position + r.position) * .5f));
                tulow = Powiaz("Spine", miednica, t, Punkt(t.Find("art").GetComponent<SpriteRenderer>(),
                    profil == "zdzislaw" ? new Vector2(80, 83) : new Vector2(80, 88)));
                gornaCzesc = h.parent == t ? tulow : miednica;
                glowa = Powiaz("Head", gornaCzesc, h, Punkt(h.Find("art").GetComponent<SpriteRenderer>(),
                    profil == "zdzislaw" ? new Vector2(76, 54) : new Vector2(81, 58)));
                SkoraDla(t.Find("art").GetComponent<SpriteRenderer>(), new[] { tulow });
                SkoraDla(h.Find("art").GetComponent<SpriteRenderer>(), new[] { glowa });

                // Punkty odnoszą się do zaakceptowanych A5, w ich oryginalnym canvasie 160x160.
                // Nie zmieniamy pivota ani PPU. Lokalne współrzędne przelicza prawdziwy Sprite.
                if (profil == "halina")
                {
                    lewaNoga = Noga("L", l, new Vector2(75, 117), new Vector2(75, 125), new Vector2(76, 136), new Vector2(77, 144));
                    prawaNoga = Noga("R", r, new Vector2(92, 117), new Vector2(91, 125), new Vector2(92, 135), new Vector2(92, 143));
                    lewaReka = Reka("L", a, new Vector2(64, 68), new Vector2(61, 85), new Vector2(60, 102));
                    prawaReka = Reka("R", b, new Vector2(97, 68), new Vector2(102, 83), new Vector2(107, 102));
                }
                else if (profil == "basia")
                {
                    lewaNoga = Noga("L", l, new Vector2(76, 110), new Vector2(76, 124), new Vector2(76, 136), new Vector2(76, 144));
                    prawaNoga = Noga("R", r, new Vector2(93, 110), new Vector2(93, 124), new Vector2(95, 136), new Vector2(96, 143));
                    lewaReka = Reka("L", a, new Vector2(65, 68), new Vector2(64, 83), new Vector2(62, 99));
                    prawaReka = Reka("R", b, new Vector2(96, 68), new Vector2(105, 82), new Vector2(110, 98));
                }
                else
                {
                    lewaNoga = Noga("L", l, new Vector2(65, 104), new Vector2(65, 122), new Vector2(61, 135), new Vector2(60, 142));
                    prawaNoga = Noga("R", r, new Vector2(86, 104), new Vector2(86, 122), new Vector2(86, 136), new Vector2(86, 144));
                    lewaReka = Reka("L", a, new Vector2(56, 65), new Vector2(51, 78), new Vector2(49, 94));
                    prawaReka = Reka("R", b, new Vector2(97, 66), new Vector2(100, 81), new Vector2(100, 95));
                }
                // Pełny cykl obu nóg wiąże się z dystansem, a nie liczbą Update ani deklarowaną prędkością.
                // Długość cyklu wynika z zasięgu nogi: podparta stopa przechodzi pod biodrem od +Wysieg do −Wysieg.
                nogi = new[] { lewaNoga, prawaNoga };
                dlugoscNogi = (Dlugosc(lewaNoga) + Dlugosc(prawaNoga)) * .5f;
                dlugoscNogiSwiata = dlugoscNogi * Mathf.Abs(aktor.lossyScale.y);
                dlugoscKroku = 2f * Wysieg * dlugoscNogiSwiata / UdzialPodparcia;
                predkoscNaturalna = dlugoscKroku * Kadencja * .5f;
                punktStopLokalnie = aktor.InverseTransformPoint((Kontakt(lewaNoga) + Kontakt(prawaNoga)) * .5f);
                poprzedniaPodstawa = npc.PozycjaPodstawy; podstawaZnana = true;
                poprzedniZwrot = aktor.localScale.x < 0f ? -1 : 1;
                gotowy = true;
                KopiujPoze();
                foreach (var n in nogi) { n.poprzedniKontakt = Kontakt(n); n.poprzedniaZiemia = n.poprzedniKontakt.y; }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Mapa: szkielet " + npc.wzor + " nie został podłączony: " + e.Message, this);
                Zwolnij();
                return false;
            }
        }

        Transform Znajdz(string nazwa)
        {
            foreach (var t in aktor.GetComponentsInChildren<Transform>(true)) if (t.name == nazwa) return t;
            return null;
        }

        static bool MaGrafike(Transform t) => t && t.Find("art") && t.Find("art").GetComponent<SpriteRenderer>()
            && t.Find("art").GetComponent<SpriteRenderer>().sprite;

        static Transform Wezel(string nazwa, Transform rodzic, Vector3 punkt)
        {
            var t = new GameObject(nazwa).transform; t.SetParent(rodzic, false); t.localPosition = punkt;
            return t;
        }

        Transform Powiaz(string nazwa, Transform rodzic, Transform zrodlo, Vector3 punktSwiata)
        {
            var k = Wezel(nazwa, rodzic, rodzic.InverseTransformPoint(punktSwiata));
            var p = new Powiazanie { zrodlo = zrodlo, kosc = k, offsetZrodla = zrodlo.InverseTransformPoint(punktSwiata) };
            powiazania.Add(p); Kopiuj(p); return k;
        }

        static Vector3 Punkt(SpriteRenderer r, Vector2 piksel)
        {
            var s = r.sprite;
            // Piksele płótna A5; arkusz mapy (MapaPostacieMapy) ma to samo płótno w wyższej rozdzielczości.
            piksel *= s.rect.width / MapaPostacieMapy.PlotnoA5;
            return r.transform.TransformPoint(new Vector3((piksel.x - s.pivot.x) / s.pixelsPerUnit,
                (s.rect.height - piksel.y - s.pivot.y) / s.pixelsPerUnit, 0f));
        }

        Konczyna Noga(string strona, Transform zrodlo, Vector2 biodro, Vector2 kolano, Vector2 kostka, Vector2 kontakt)
        {
            return KonczynaDla("Hip" + strona, "Knee" + strona, "AnkleFoot" + strona, miednica,
                zrodlo, biodro, kolano, kostka, kontakt);
        }

        Konczyna Reka(string strona, Transform zrodlo, Vector2 bark, Vector2 lokiec, Vector2 nadgarstek)
        {
            return KonczynaDla("Shoulder" + strona, "Elbow" + strona, "Hand" + strona, gornaCzesc,
                zrodlo, bark, lokiec, nadgarstek, nadgarstek);
        }

        Konczyna KonczynaDla(string gora, string staw, string koniec, Transform rodzic,
                            Transform zrodlo, Vector2 pixelPoczatek, Vector2 pixelStaw, Vector2 pixelKoniec, Vector2 pixelKontakt)
        {
            var r = zrodlo.Find("art").GetComponent<SpriteRenderer>();
            var k = new Konczyna { zrodlo = zrodlo };
            Vector3 poczatek = Punkt(r, pixelPoczatek);
            k.gora = Powiaz(gora, rodzic, zrodlo, poczatek);
            k.offsetZrodla = zrodlo.InverseTransformPoint(poczatek);
            Vector3 jointWorld = Punkt(r, pixelStaw), endWorld = Punkt(r, pixelKoniec), contactWorld = Punkt(r, pixelKontakt);
            k.staw = Wezel(staw, k.gora, k.gora.InverseTransformPoint(jointWorld));
            k.koniec = Wezel(koniec, k.staw, k.staw.InverseTransformPoint(endWorld));
            k.stawSpoczynek = k.staw.localPosition; k.koniecSpoczynek = k.koniec.localPosition;
            k.kontaktLokalny = k.koniec.InverseTransformPoint(contactWorld);
            k.goraBaza = k.gora.localRotation;
            SkoraDla(r, new[] { k.gora, k.staw, k.koniec });
            return k;
        }

        // Długości w przestrzeni postaci: tam liczymy też zasięg nogi przy obniżaniu miednicy.
        float Dlugosc(Konczyna k)
        {
            Vector3 biodro = aktor.InverseTransformPoint(k.gora.position), kolano = aktor.InverseTransformPoint(k.staw.position);
            Vector3 kostka = aktor.InverseTransformPoint(k.koniec.position);
            k.dlugosc = Vector3.Distance(biodro, kostka);
            k.zasiegIk = Vector3.Distance(biodro, kolano) + Vector3.Distance(kolano, kostka);
            return k.dlugosc;
        }

        void SkoraDla(SpriteRenderer r, Transform[] kosci)
        {
            var s = new Skora { obraz = r, oryginal = r.sprite };
            s.kopia = MapaNpcSkora.Zbuduj(r, kosci, out s.skora);
            skory.Add(s);
        }

        static void Kopiuj(Powiazanie p)
        {
            // Nie kopiujemy delty jeszcze raz do renderer.transform: skin korzysta z jawnego bindpose.
            // Lokalna macierz kosci = rodzic^-1 * zrodlo * T(offset). Gdy rodzic kosci odpowiada rodzicowi
            // zrodla (Spine/UpperBody, Shoulder/arm, Head/head), wynik jest dokladnym TRS takze przy
            // obrocie pod niejednorodnie skalowanym rodzicem. Dawny iloraz lossyScale gubil to scinanie
            // (2,3e-5 w PozaAnimatoraJestKopiowanaRazBezPodwojnegoZgiecia).
            var lokalna = p.kosc.parent.worldToLocalMatrix * p.zrodlo.localToWorldMatrix * Matrix4x4.Translate(p.offsetZrodla);
            p.kosc.localPosition = lokalna.GetColumn(3);
            Vector3 x = lokalna.GetColumn(0), y = lokalna.GetColumn(1), z = lokalna.GetColumn(2);
            float sx = x.magnitude, sy = y.magnitude, sz = z.magnitude;
            if (sx < .000001f || sy < .000001f || sz < .000001f) { p.kosc.localRotation = Quaternion.identity; p.kosc.localScale = Vector3.one; return; }
            if (Vector3.Dot(Vector3.Cross(x, y), z) < 0f) { sx = -sx; x = -x; }
            p.kosc.localRotation = Quaternion.LookRotation(z / sz, y / sy);
            p.kosc.localScale = new Vector3(sx, sy, sz);
        }

        // Odczyt diagnostyczny na żądanie odbioru; nie wykonuje się w pętli gry.
        // W pozie neutralnej wynik ma być bliski zeru: każdy wierzchołek trafia w ten sam punkt źródła.
        public float BladPozyZrodlowej()
        {
            float max = 0f;
            foreach (var s in skory)
            {
                var v = s.kopia.GetVertexAttribute<Vector3>(VertexAttribute.Position);
                var w = s.kopia.GetVertexAttribute<BoneWeight>(VertexAttribute.BlendWeight);
                var bind = s.kopia.GetBindPoses();
                var bones = s.skora.boneTransforms;
                for (int i = 0; i < v.Length; i++)
                {
                    var bw = w[i]; Vector3 p = Vector3.zero;
                    if (bw.weight0 > 0f) p += bones[bw.boneIndex0].TransformPoint(bind[bw.boneIndex0].MultiplyPoint3x4(v[i])) * bw.weight0;
                    if (bw.weight1 > 0f) p += bones[bw.boneIndex1].TransformPoint(bind[bw.boneIndex1].MultiplyPoint3x4(v[i])) * bw.weight1;
                    if (bw.weight2 > 0f) p += bones[bw.boneIndex2].TransformPoint(bind[bw.boneIndex2].MultiplyPoint3x4(v[i])) * bw.weight2;
                    if (bw.weight3 > 0f) p += bones[bw.boneIndex3].TransformPoint(bind[bw.boneIndex3].MultiplyPoint3x4(v[i])) * bw.weight3;
                    max = Mathf.Max(max, Vector3.Distance(p, s.obraz.transform.TransformPoint(v[i])));
                }
            }
            return max;
        }

#if UNITY_EDITOR
        // Wyłącznie odbiór A/B w batchmode. Pozwala porównać GPU źródła i neutralnej skóry
        // w tym samym kadrze, bez nadpisania assetu ani dokładania kopii renderera do sceny.
        public void WidokZrodlowyDoOdbioru(bool zrodlo)
        {
            foreach (var s in skory)
            {
                if (zrodlo) { s.skora.enabled = false; s.obraz.sprite = s.oryginal; }
                else { s.obraz.sprite = s.kopia; s.skora.enabled = true; }
            }
        }
#endif

        void KopiujPoze()
        {
            miednica.localRotation = Quaternion.identity; miednica.localScale = Vector3.one;
            miednica.position = (lewaNoga.zrodlo.TransformPoint(lewaNoga.offsetZrodla)
                + prawaNoga.zrodlo.TransformPoint(prawaNoga.offsetZrodla)) * .5f;
            foreach (var p in powiazania) Kopiuj(p);
            ResetujLancuch(lewaNoga); ResetujLancuch(prawaNoga); ResetujLancuch(lewaReka); ResetujLancuch(prawaReka);
        }

        static void ResetujLancuch(Konczyna k)
        {
            k.goraBaza = k.gora.localRotation;
            k.staw.localPosition = k.stawSpoczynek; k.staw.localRotation = Quaternion.identity;
            k.koniec.localPosition = k.koniecSpoczynek; k.koniec.localRotation = Quaternion.identity;
        }

        void LateUpdate()
        {
            if (!gotowy || !npc || !aktor) return;
            Krok(Time.deltaTime, npc.PozycjaPodstawy, npc.Idzie, npc.Obraca);
        }

        // Jawny krok umożliwia rzeczywiste testy kości przy 30/60 FPS bez zmiany globalnego zegara.
        public void Krok(float dt, Vector2 podstawa, bool idzie, bool obraca)
        {
            if (!gotowy) return;
            if (!npc || !npc.isActiveAndEnabled) { Wstrzymaj(); return; }
            if (dt <= 0f) return;
            Vector2 delta = podstawaZnana ? podstawa - poprzedniaPodstawa : Vector2.zero;
            poprzedniaPodstawa = podstawa; podstawaZnana = true;
            float odleglosc = delta.magnitude;
            // Teleport/reload nie odgrywa setek kroków ani nie zachowuje starej kotwicy stopy.
            if (odleglosc > wzrostSwiata * .75f)
            {
                odleglosc = 0f; udzial = 0f; WyzerujStopy();
            }
            if (odleglosc > .00001f) kierunek = delta / Mathf.Max(.00001f, delta.magnitude);
            int zwrot = aktor.localScale.x < 0f ? -1 : 1;
            // Zwrot odbija obraz kopii wokół punktu stóp (MapaNpc: Postac = poz − OdsuniecieStop). Kotwice i wymach
            // odbijamy tak samo, więc poza nóg w przestrzeni postaci trwa dalej, bez zerowania i przeskoku do spoczynku.
            if (zwrot != poprzedniZwrot && nogiAktywne) { OdbijStope(lewaNoga, podstawa.x); OdbijStope(prawaNoga, podstawa.x); }
            poprzedniZwrot = zwrot;
            // Odsunięcie podczas mijania też jest ruchem, nawet gdy patrol chwilowo stoi.
            bool chod = idzie || odleglosc / dt > wzrostSwiata * .035f;
            udzial = Mathf.MoveTowards(udzial, chod ? 1f : 0f, dt * 7f);
            KopiujPoze();
            Spoczynek(lewaNoga); Spoczynek(prawaNoga);
            if (chod)
            {
                if (!chodzi) Synchronizuj();
                dystansKroku += odleglosc;
            }
            faza = Mathf.Repeat(dystansKroku / Mathf.Max(.00001f, dlugoscKroku), 1f);

            // Miednica i tułów pracują niezależnie od nieruchomego punktu gruntu/rootu.
            float rytm = Mathf.Sin(faza * Mathf.PI * 2f);
            miednica.localRotation *= Quaternion.Euler(0f, 0f, rytm * .8f * udzial);
            var wymach = Quaternion.Euler(0f, 0f, -rytm * 1.1f * udzial);
            tulow.localRotation *= wymach;
            if (gornaCzesc != tulow)
            {
                ObrocZTulowiem(glowa, wymach); ObrocZTulowiem(lewaReka.gora, wymach); ObrocZTulowiem(prawaReka.gora, wymach);
            }
            glowa.localRotation *= Quaternion.Euler(0f, 0f, rytm * .3f * udzial);

            if (chod)
            {
                if (ustalone) opad *= wagaNog;
                chodzi = nogiAktywne = true; ustalone = false; wagaNog = 1f;
                NogaWChodzie(lewaNoga, prawaNoga, faza);
                NogaWChodzie(prawaNoga, lewaNoga, Mathf.Repeat(faza + .5f, 1f));
            }
            else if (nogiAktywne)
            {
                if (chodzi) { chodzi = false; PrzejdzWCzas(lewaNoga); PrzejdzWCzas(prawaNoga); }
                Dostawiaj(dt);
            }
            if (nogiAktywne)
            {
                UstawMiednice(dt);
                Ik(lewaNoga); Ik(prawaNoga);
            }
            RekaWKroku(lewaReka, rytm, 1f);
            RekaWKroku(prawaReka, -rytm, -1f);
            Zapisz(lewaNoga); Zapisz(prawaNoga);
        }

        // Kość pod Pelvis obraca się wokół Spine tak, jak dziecko tułowia (w przestrzeni miednicy, więc lustro działa).
        void ObrocZTulowiem(Transform k, Quaternion obrot)
        {
            Vector3 os = tulow.localPosition;
            k.localPosition = os + obrot * (k.localPosition - os);
            k.localRotation = obrot * k.localRotation;
        }

        void RekaWKroku(Konczyna r, float rytm, float strona)
        {
            r.gora.localRotation *= Quaternion.Euler(0f, 0f, -rytm * 5.5f * udzial);
            r.staw.localRotation = Quaternion.Euler(0f, 0f, strona * (3f + Mathf.Max(0f, rytm) * 6f) * udzial);
            r.koniec.localRotation = Quaternion.Euler(0f, 0f, -strona * Mathf.Max(0f, rytm) * 2f * udzial);
        }

        // Z pozy Animatora tej klatki, przed kołysaniem: stopa podparta nie obraca się z miednicą.
        void Spoczynek(Konczyna n)
        {
            n.ziemia = Kontakt(n);
            n.kontaktOffset = n.koniec.TransformVector(n.kontaktLokalny);
            n.podBiodrem = n.gora.position.x - n.koniec.position.x;
            n.stopaSpoczynek = n.koniec.rotation;
        }

        // Ruszenie, także po krótkim postoju lub w trakcie dostawiania: faza wynika z bieżącego układu stóp.
        void Synchronizuj()
        {
            Konczyna l = lewaNoga, p = prawaNoga;
            if (!nogiAktywne)
            {
                WyzerujStopy();
                l.kotwicaX = l.x = l.ziemia.x; p.kotwicaX = p.x = p.ziemia.x;
            }
            float fazaL;
            if (l.podparcie && p.podparcie)
            {
                // Stopa z tyłu (względem kierunku ruchu) odrywa się pierwsza; z miejsca pierwszy jest pół kroku.
                float znak = kierunek.x < 0f ? -1f : 1f;
                float ol = (l.kotwicaX - l.ziemia.x - l.podBiodrem) * znak, op = (p.kotwicaX - p.ziemia.x - p.podBiodrem) * znak;
                float tyl = Mathf.Clamp((dlugoscKroku * UdzialPodparcia * .5f - Mathf.Min(ol, op)) / dlugoscKroku,
                    0f, UdzialPodparcia - .001f);
                fazaL = ol <= op ? tyl : Mathf.Repeat(tyl + .5f, 1f);
            }
            else
            {
                // Stopa w wymachu leci dalej z bieżącego miejsca; podparta zostaje w podparciu.
                var lot = l.podparcie ? p : l;
                float stoi = Mathf.Min(Mathf.Repeat(UdzialPodparcia + lot.lot * (1f - UdzialPodparcia) - .5f, 1f), UdzialPodparcia - .001f);
                float leci = stoi + .5f;
                lot.startX = lot.x; lot.wysokoscStartu = lot.h; lot.fazaOderwania = leci; lot.lot = 0f;
                fazaL = lot == l ? leci : stoi;
            }
            dystansKroku = fazaL * dlugoscKroku;
            l.fazaPoprzednia = fazaL; p.fazaPoprzednia = Mathf.Repeat(fazaL + .5f, 1f);
        }

        // Faza nogi: podparcie w [0, UdzialPodparcia), wymach do końca cyklu; zawinięcie fazy to przyziemienie.
        void NogaWChodzie(Konczyna n, Konczyna inna, float p)
        {
            float poprzednia = n.fazaPoprzednia;
            bool zawiniecie = p < poprzednia - .5f;
            n.fazaPoprzednia = p;
            if (n.podparcie)
            {
                // Odrywa się dopiero, gdy druga stopa stoi: nigdy obie w powietrzu.
                if (!inna.podparcie || zawiniecie) return;
                // Wymach liczy się od chwili przekroczenia fazy podparcia, nie od klatki, w której to widać:
                // przy rzadkich klatkach stopa nie nadrabia spóźnienia szybszym lotem.
                if (p >= UdzialPodparcia) Oderwij(n, Mathf.Max(UdzialPodparcia, poprzednia), Uniesienie);
                else if (Obnizenie(n, new Vector2(n.kotwicaX, n.ziemia.y), Zasieg * n.dlugosc) < NajnizejMiednica * dlugoscNogi)
                {
                    // Bezpiecznik (start z dziwnego układu, ostry zakręt): zamiast głębokiego przysiadu krok wcześniej.
                    Oderwij(n, p, Uniesienie); wczesneOderwania++;
                }
                if (n.podparcie) return;
            }
            n.lot = zawiniecie ? 1f : Mathf.Clamp01((p - n.fazaOderwania) / Mathf.Max(.0001f, 1f - n.fazaOderwania));
            float zostalo = zawiniecie ? 0f : (1f - p) * dlugoscKroku;
            // Ląduje tam, gdzie po przejściu biodra stopa będzie +Wysieg przed nim (w osi X; Y to głębia).
            n.zostaloX = kierunek.x * zostalo;
            n.celX = n.ziemia.x + n.podBiodrem + kierunek.x * (zostalo + dlugoscKroku * UdzialPodparcia * .5f);
            if (n.lot >= 1f) { Przyziemienie(n); przyziemienia++; }
        }

        void Oderwij(Konczyna n, float p, float uniesienie)
        {
            n.podparcie = false; n.startX = n.kotwicaX; n.wysokoscStartu = 0f; n.lot = 0f;
            n.fazaOderwania = p; n.uniesienie = uniesienie * dlugoscNogiSwiata;
        }

        void Przyziemienie(Konczyna n)
        {
            n.podparcie = true; n.kotwicaX = n.x = n.celX; n.h = 0f; n.lot = 0f;
        }

        // Po zatrzymaniu wymach trwa w czasie, z bieżącego miejsca stopy.
        void PrzejdzWCzas(Konczyna n)
        {
            if (n.podparcie) return;
            n.czasLotu = Mathf.Max(.12f, (1f - n.lot) * CzasWymachu);
            n.startX = n.x; n.wysokoscStartu = n.h; n.lot = 0f;
        }

        // Postój: stopy w wymachu lądują pod biodrem, a potem po jednej dostawiamy stopy do pozy spoczynkowej.
        // Podparte stopy stoją cały czas; dopiero w pozie spoczynkowej miednica wraca i IK nóg się wygasza.
        void Dostawiaj(float dt)
        {
            bool stoja = true;
            foreach (var n in nogi)
            {
                if (n.podparcie) continue;
                n.lot = Mathf.Clamp01(n.lot + dt / Mathf.Max(.0001f, n.czasLotu));
                n.celX = n.ziemia.x; n.zostaloX = 0f;
                if (n.lot >= 1f) Przyziemienie(n);
                else stoja = false;
            }
            if (!stoja) return;
            Konczyna dalsza = Mathf.Abs(lewaNoga.kotwicaX - lewaNoga.ziemia.x) >= Mathf.Abs(prawaNoga.kotwicaX - prawaNoga.ziemia.x)
                ? lewaNoga : prawaNoga;
            if (!ustalone && Mathf.Abs(dalsza.kotwicaX - dalsza.ziemia.x) > dlugoscNogiSwiata * .01f)
            {
                Oderwij(dalsza, 0f, Uniesienie * .6f); dalsza.czasLotu = CzasDostawienia;
                return;
            }
            // Poza spoczynkowa: IK nóg i obniżenie miednicy wygaszają się razem do pozy Animatora. Prawe kolano
            // Basi i Haliny jest w grafice lekko ugięte do tyłu, a IK zgina je do przodu: przejście trwa 0,4 s,
            // żeby ta różnica nie przesuwała stopy o więcej niż ~0,05 teksela na klatkę.
            ustalone = true;
            wagaNog = Mathf.MoveTowards(wagaNog, 0f, dt / CzasWygaszenia);
            if (wagaNog <= 0f) WyzerujStopy();
        }

        // Odwrócone wahadło: miednica opada tylko tyle, ile trzeba, by stopy sięgnęły celów; w górę wraca płynnie.
        void UstawMiednice(float dt)
        {
            float zasieg = ustalone ? 1f : Zasieg;
            float cel = Mathf.Min(0f, Mathf.Min(Ograniczenie(lewaNoga, zasieg), Ograniczenie(prawaNoga, zasieg)));
            cel = Mathf.Max(cel, NajnizejMiednica * dlugoscNogi);
            opad = cel < opad ? cel : Mathf.MoveTowards(opad, cel, Wznoszenie * dlugoscNogi * dt);
            miednica.localPosition += Vector3.up * (ustalone ? opad * wagaNog : opad);
        }

        float Ograniczenie(Konczyna n, float zasieg)
        {
            if (n.podparcie) return Obnizenie(n, new Vector2(n.kotwicaX, n.ziemia.y), zasieg * n.dlugosc);
            // Pod koniec wymachu miednica zapowiada lądowanie (względem biodra w chwili przyziemienia).
            float ladowanie = Mathf.SmoothStep(0f, 1f, (n.lot - Ladowanie) / (1f - Ladowanie))
                * Obnizenie(n, new Vector2(n.celX - n.zostaloX, n.ziemia.y), zasieg * n.dlugosc);
            // Na początku wymachu stopa ma być w zasięgu IK: miednica nie podrywa jej do biodra po oderwaniu.
            float oderwanie = (1f - Mathf.SmoothStep(0f, 1f, (n.lot - Puszczanie) / Puszczanie))
                * Obnizenie(n, CelKontaktu(n), ZasiegWymachu * n.zasiegIk);
            return Mathf.Min(ladowanie, oderwanie);
        }

        // Ile (w przestrzeni postaci) miednica może się podnieść (> 0) albo musi obniżyć (< 0), by kostka sięgnęła celu.
        float Obnizenie(Konczyna n, Vector2 kontakt, float promien)
        {
            Vector2 biodro = aktor.InverseTransformPoint(n.gora.position);
            Vector2 kostka = aktor.InverseTransformPoint(kontakt - n.kontaktOffset);
            float dx = kostka.x - biodro.x, dy = biodro.y - kostka.y;
            return Mathf.Abs(dx) < promien ? Mathf.Sqrt(promien * promien - dx * dx) - dy : -dy;
        }

        Vector2 CelKontaktu(Konczyna n)
        {
            if (n.podparcie) { n.x = n.kotwicaX; n.h = 0f; }
            else
            {
                n.x = n.startX + (n.celX - n.startX) * Mathf.SmoothStep(0f, 1f, n.lot);
                n.h = Mathf.Max((1f - n.lot) * n.wysokoscStartu, Mathf.Sin(n.lot * Mathf.PI) * n.uniesienie);
            }
            return new Vector2(n.x, n.ziemia.y + n.h);
        }

        void Ik(Konczyna n)
        {
            Vector2 cel = CelKontaktu(n) - n.kontaktOffset;
            float zgiecieStopy = n.podparcie ? 0f : Mathf.Sin(n.lot * Mathf.PI) * 7f;
            Vector2 lokalny = n.gora.InverseTransformPoint(cel);
            float dlugosc = n.stawSpoczynek.magnitude + n.koniecSpoczynek.magnitude;
            float minDystans = Mathf.Sqrt(n.stawSpoczynek.sqrMagnitude + n.koniecSpoczynek.sqrMagnitude
                + 2f * n.stawSpoczynek.magnitude * n.koniecSpoczynek.magnitude * Mathf.Cos(115f * Mathf.Deg2Rad));
            // Rzeczywiste długości obu segmentów są stałe. Ograniczamy cel, zamiast przesuwać kostkę
            // po rozwiązaniu IK i pozornie zaliczać nieruchomą stopę kosztem rozciągnięcia podudzia.
            float zasieg = Mathf.Clamp(lokalny.magnitude, minDystans, dlugosc * .999f);
            lokalny = lokalny.sqrMagnitude > .000000001f ? lokalny.normalized * zasieg : Vector2.down * minDystans;
            Vector2 staw = MapaNpcSkora.Kolano(Vector2.zero, lokalny, n.stawSpoczynek.magnitude,
                n.koniecSpoczynek.magnitude, 1f);
            // atan2 zamiast Vector2.SignedAngle (acos): przy prawie prostej nodze acos gubi ~0,02°, czyli ~1e-5 świata.
            float a = KatOd(n.stawSpoczynek, staw);
            float b = KatOd(n.koniecSpoczynek, lokalny - staw) - a;
            n.gora.localRotation *= Quaternion.Euler(0f, 0f, a * wagaNog);
            n.staw.localRotation = Quaternion.Euler(0f, 0f, b * wagaNog);
            n.koniec.rotation = Quaternion.Slerp(n.koniec.rotation, n.stopaSpoczynek * Quaternion.Euler(0f, 0f, zgiecieStopy), wagaNog);
        }

        static float KatOd(Vector2 a, Vector2 b) => Mathf.Atan2(a.x * b.y - a.y * b.x, a.x * b.x + a.y * b.y) * Mathf.Rad2Deg;

        void OdbijStope(Konczyna n, float os)
        {
            n.kotwicaX = 2f * os - n.kotwicaX; n.startX = 2f * os - n.startX; n.x = 2f * os - n.x;
            n.poprzedniKontakt.x = 2f * os - n.poprzedniKontakt.x;
        }

        void Zapisz(Konczyna n)
        {
            Vector2 kontakt = Kontakt(n);
            bool stoi = nogiAktywne && n.podparcie;
            n.skokStopy = Vector2.Distance(kontakt, n.poprzedniKontakt);
            n.poslizg = stoi && n.bylaPodparta
                ? Vector2.Distance(kontakt - n.poprzedniKontakt, new Vector2(0f, n.ziemia.y - n.poprzedniaZiemia)) : 0f;
            n.bladKotwicy = stoi ? Vector2.Distance(kontakt, new Vector2(n.kotwicaX, n.ziemia.y)) : 0f;
            n.poprzedniKontakt = kontakt; n.poprzedniaZiemia = n.ziemia.y; n.bylaPodparta = stoi;
        }

        void WyzerujStopy()
        {
            nogiAktywne = chodzi = ustalone = false; opad = 0f; wagaNog = 0f;
            foreach (var n in nogi)
            {
                n.podparcie = true; n.bylaPodparta = false; n.lot = 0f; n.h = 0f;
                n.bladKotwicy = n.poslizg = 0f;
            }
        }

        public void Wstrzymaj()
        {
            udzial = 0f; podstawaZnana = false; WyzerujStopy();
            if (gotowy && aktor) KopiujPoze();
        }

        void OnDisable() => Wstrzymaj();

        void OnDestroy() => Zwolnij();

        void Zwolnij()
        {
            gotowy = false;
            foreach (var s in skory)
            {
                if (s.obraz) s.obraz.sprite = s.oryginal;
                if (s.skora) Usun(s.skora);
                if (s.kopia) Usun(s.kopia);
            }
            skory.Clear(); powiazania.Clear();
            if (szkielet) Usun(szkielet.gameObject);
            szkielet = null;
        }

        static void Usun(UnityEngine.Object o)
        {
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }
    }
}
