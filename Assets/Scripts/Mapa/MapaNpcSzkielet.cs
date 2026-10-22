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
            public Quaternion goraBaza;
            public Vector2 kotwica, startLotu, ostatniKoniec;
            public float fazaPoprzednia, lotWiek, bladKotwicy, przesuniecieFazy, skokStopy;
            public Vector2 poprzedniKontakt;
            public bool podparcie, znana, wczesnyLot;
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
        Vector2 poprzedniaPodstawa, kierunek = Vector2.right;
        Vector3 punktStopLokalnie;
        float dystansKroku, udzial, faza, wzrostSwiata, dlugoscKroku;
        int poprzedniZwrot;
        bool podstawaZnana, gotowy;

        public bool Gotowy => gotowy;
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
                float noga = Vector3.Distance(lewaNoga.gora.position, lewaNoga.koniec.position);
                dlugoscKroku = Mathf.Clamp(noga * 2.25f, wzrostSwiata * .32f, wzrostSwiata * .5f);
                punktStopLokalnie = aktor.InverseTransformPoint((Kontakt(lewaNoga) + Kontakt(prawaNoga)) * .5f);
                poprzedniaPodstawa = npc.PozycjaPodstawy; podstawaZnana = true;
                poprzedniZwrot = aktor.localScale.x < 0f ? -1 : 1;
                gotowy = true;
                KopiujPoze();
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
            if (zwrot != poprzedniZwrot) { udzial = 0f; WyzerujStopy(); }
            poprzedniZwrot = zwrot;
            // Odsunięcie podczas mijania też jest ruchem, nawet gdy patrol chwilowo stoi.
            bool chod = (idzie || odleglosc / dt > wzrostSwiata * .035f) && !obraca;
            udzial = Mathf.MoveTowards(udzial, chod ? 1f : 0f, dt * 7f);
            if (chod) dystansKroku += odleglosc;
            faza = Mathf.Repeat(dystansKroku / Mathf.Max(.00001f, dlugoscKroku), 1f);
            KopiujPoze();
            if (udzial <= .0001f) { WyzerujStopy(); return; }

            // Miednica i tułów pracują niezależnie od nieruchomego punktu gruntu/rootu.
            float rytm = Mathf.Sin(faza * Mathf.PI * 2f);
            float odbicie = Mathf.Sin(faza * Mathf.PI * 4f);
            miednica.position += Vector3.up * (wzrostSwiata * (-.013f + .004f * odbicie) * udzial);
            miednica.localRotation *= Quaternion.Euler(0f, 0f, rytm * .8f * udzial);
            var wymach = Quaternion.Euler(0f, 0f, -rytm * 1.1f * udzial);
            tulow.localRotation *= wymach;
            if (gornaCzesc != tulow)
            {
                ObrocZTulowiem(glowa, wymach); ObrocZTulowiem(lewaReka.gora, wymach); ObrocZTulowiem(prawaReka.gora, wymach);
            }
            glowa.localRotation *= Quaternion.Euler(0f, 0f, rytm * .3f * udzial);

            RekaWKroku(lewaReka, rytm, 1f);
            RekaWKroku(prawaReka, -rytm, -1f);
            StopaWKroku(lewaNoga, faza, dt);
            StopaWKroku(prawaNoga, Mathf.Repeat(faza + .5f, 1f), dt);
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

        void StopaWKroku(Konczyna n, float p, float dt)
        {
            p = Mathf.Repeat(p + n.przesuniecieFazy, 1f);
            Vector2 spoczynek = n.koniec.position;
            Quaternion stopaRot = n.koniec.rotation;
            Vector2 kontaktOffset = n.koniec.TransformVector(n.kontaktLokalny);
            bool nowyCykl = n.znana && p < n.fazaPoprzednia - .5f;
            if (nowyCykl) n.wczesnyLot = false;
            bool podparcie = p < .56f && !n.wczesnyLot;
            if (!n.znana)
            {
                n.znana = true; n.kotwica = spoczynek + kontaktOffset;
                n.startLotu = spoczynek; n.ostatniKoniec = spoczynek;
                n.poprzedniKontakt = n.kotwica;
            }
            if (podparcie && !n.podparcie) n.kotwica = n.ostatniKoniec + kontaktOffset;
            Vector2 cel = podparcie ? n.kotwica - kontaktOffset : spoczynek;
            Vector2 lokalny = n.gora.InverseTransformPoint(cel);
            float dlugosc = n.stawSpoczynek.magnitude + n.koniecSpoczynek.magnitude;
            float minDystans = Mathf.Sqrt(n.stawSpoczynek.sqrMagnitude + n.koniecSpoczynek.sqrMagnitude
                + 2f * n.stawSpoczynek.magnitude * n.koniecSpoczynek.magnitude * Mathf.Cos(115f * Mathf.Deg2Rad));
            // W projekcji z góry stopa kończy podparcie przy granicy zasięgu. Nigdy nie ciągniemy jej po ziemi.
            if (podparcie && (lokalny.magnitude > dlugosc * .995f || lokalny.magnitude < minDystans))
            {
                n.wczesnyLot = true; podparcie = false; n.lotWiek = 0f;
            }
            float zgiecieStopy = 0f;
            bool ladowanieWczesne = false;
            if (!podparcie)
            {
                if (n.podparcie) { n.startLotu = n.ostatniKoniec; n.lotWiek = 0f; }
                n.lotWiek += dt;
                float u = n.wczesnyLot ? Mathf.Clamp01(n.lotWiek / .19f) : Mathf.Clamp01((p - .56f) / .44f);
                Vector2 ladowanie = spoczynek + kierunek * (dlugoscKroku * .14f);
                cel = Vector2.Lerp(n.startLotu, ladowanie, Mathf.SmoothStep(0f, 1f, u));
                cel += Vector2.up * (Mathf.Sin(u * Mathf.PI) * wzrostSwiata * .032f);
                zgiecieStopy = Mathf.Sin(u * Mathf.PI) * 7f * udzial;
                ladowanieWczesne = n.wczesnyLot && u >= 1f;
            }
            lokalny = n.gora.InverseTransformPoint(cel);
            // Rzeczywiste długości obu segmentów są stałe. Ograniczamy cel, zamiast przesuwać kostkę
            // po rozwiązaniu IK i pozornie zaliczać nieruchomą stopę kosztem rozciągnięcia podudzia.
            float zasieg = Mathf.Clamp(lokalny.magnitude, minDystans, dlugosc * .999f);
            lokalny = lokalny.sqrMagnitude > .000000001f ? lokalny.normalized * zasieg : Vector2.down * minDystans;
            Vector2 staw = MapaNpcSkora.Kolano(Vector2.zero, lokalny, n.stawSpoczynek.magnitude,
                n.koniecSpoczynek.magnitude, 1f);
            float a = Vector2.SignedAngle(n.stawSpoczynek, staw);
            float b = Vector2.SignedAngle(n.koniecSpoczynek, lokalny - staw) - a;
            n.gora.localRotation *= Quaternion.Euler(0f, 0f, a * udzial);
            n.staw.localRotation = Quaternion.Euler(0f, 0f, b * udzial);
            n.koniec.rotation = stopaRot * Quaternion.Euler(0f, 0f, zgiecieStopy);
            n.ostatniKoniec = n.koniec.position;
            if (ladowanieWczesne)
            {
                // Krótszy krok po osiągnięciu granicy zasięgu: natychmiast nowe podparcie,
                // nie przeciąganie opuszczonego buta do odległego końca globalnego cyklu.
                n.przesuniecieFazy = Mathf.Repeat(n.przesuniecieFazy - p, 1f);
                p = 0f; n.wczesnyLot = false; podparcie = true;
                n.kotwica = Kontakt(n);
            }
            n.podparcie = podparcie; n.fazaPoprzednia = p;
            n.bladKotwicy = podparcie ? Vector2.Distance(Kontakt(n), n.kotwica) : 0f;
            Vector2 kontakt = Kontakt(n);
            n.skokStopy = Vector2.Distance(kontakt, n.poprzedniKontakt);
            n.poprzedniKontakt = kontakt;
        }

        void WyzerujStopy()
        {
            if (lewaNoga != null) { lewaNoga.znana = lewaNoga.podparcie = lewaNoga.wczesnyLot = false; lewaNoga.bladKotwicy = 0f; lewaNoga.przesuniecieFazy = 0f; }
            if (prawaNoga != null) { prawaNoga.znana = prawaNoga.podparcie = prawaNoga.wczesnyLot = false; prawaNoga.bladKotwicy = 0f; prawaNoga.przesuniecieFazy = 0f; }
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
