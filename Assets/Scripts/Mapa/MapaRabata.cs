using UnityEngine;

namespace Ember.Mapa
{
    // Rabata zdjęcia, która naprawdę działa: rama ze zdjęcia, ziemia i rośliny z assetów gry.
    // Stan (gatunek, wzrost, wilgotność) należy do NativeGarden — MapaGra podpina tu jego
    // GardenBed (root/soil/flowers), a NativeGarden.UpdateBed ustawia sprite'y faz i ziemi.
    // Ta klasa dokłada tylko wygląd zależny od stanu: przyciemnienie mokrej ziemi, suchą roślinę,
    // „bujnięcie” po dotyku i obrys wybranej rabaty.
    [DisallowMultipleComponent]
    // Stan i wariant -weak z MapaGra sa rozstrzygniete przed prezentacja/kamera.
    [DefaultExecutionOrder(20)]
    public sealed class MapaRabata : MonoBehaviour
    {
        // Indeks w NativeGarden.beds (= kolejność w zapisie gracza).
        public int indeks;
        public string miejsce;
        public MapaObiekt obiekt;
        public Sprite rama;
        // Wnętrze rabaty w świecie: lewy, górny, prawy, dolny róg.
        public Vector2[] wnetrze = new Vector2[4];
        // Punkt odniesienia dla efektów NativeGarden (środek wnętrza).
        public Transform logika;
        public Transform ziemiaUklad;
        public SpriteRenderer ziemia;
        public Transform[] miejscaRoslin = new Transform[0];
        public SpriteRenderer[] rosliny = new SpriteRenderer[0];
        // Mnożnik skali roślin względem proporcji starego ogrodu (rabaty pary są węższe).
        public float skalaRosliny = 1f;

        public bool Aktywna { get; private set; }

        Sprite oryginal;
        float bujniecie = 1f, susza, suszaCel, wilgoc = 0.5f, wilgocCel = 0.5f, wybor;
        bool wybrana;
        LineRenderer obrys;
        // Animujemy rodzicow roslin; skala dzieci SpriteRenderer nalezy do MapaGra.Przypnij.
        Quaternion[] bazoweRotacje = new Quaternion[0];
        Vector3[] bazoweSkale = new Vector3[0];
        Sprite[] poprzednieSprite = new Sprite[0];
        Color[] bazoweKolory = new Color[0];
        MapaPrzenikanie przenikanie;
        bool dojrzala, popFazy;
        float sklonGotowosci, blikGotowosci, pozycjaBliku;
        bool posadzona, poprzednioPosadzona, stanAnimacjiZnany, silnaSusza;
        float popWiek = 1f;
        const float CzasPopu = 0.44f;
        bool oczekujeNaKielek, popSadzenia, stanWilgociZnany, poprzedniaSusza;
        int pomijajFazePoSuszy;
        float doKielka, odzycieWiek = 1f;
        const float CzasOdzycia = 0.65f;

        public int LiczbaPopowRoslin { get; private set; }
        public bool PopRoslinTrwa => popWiek < 1f;
        public bool KielekUkryty => oczekujeNaKielek;
        public int LiczbaOdzycRoslin { get; private set; }
        public bool OdzycieRoslinTrwa => odzycieWiek < 1f;
        public bool PrzenikanieFazTrwa => przenikanie != null && przenikanie.WzrostTrwa;
        public float PostepPrzenikania => przenikanie != null ? przenikanie.Przejscie : 1f;
        public int LiczbaPrzenikanFaz => przenikanie != null ? przenikanie.LiczbaPrzejsc : 0;
        public int LiczbaPominietychPrzenikan => przenikanie != null ? przenikanie.LiczbaOdmow : 0;
        public string PowodPominieciaPrzenikania => przenikanie != null ? przenikanie.PowodOdmowy : "";
        public MeshRenderer ObrazPrzenikania => przenikanie != null ? przenikanie.Obraz : null;
        public float SklonGotowosci => sklonGotowosci;
        public float SilaBlikuGotowosci => przenikanie != null ? przenikanie.SilaBliku : 0f;
        static Material materialObrysu;
        static readonly Color ZiemiaSucha = new Color(0.86f, 0.78f, 0.7f, 1f);
        static readonly Color ZiemiaMokra = new Color(0.42f, 0.33f, 0.28f, 1f);
        static readonly Color RoslinaSucha = new Color(0.86f, 0.82f, 0.6f, 1f);

        public Vector2 Srodek => (wnetrze[0] + wnetrze[1] + wnetrze[2] + wnetrze[3]) * 0.25f;
        public float Gora => Mathf.Max(Mathf.Max(wnetrze[0].y, wnetrze[1].y), Mathf.Max(wnetrze[2].y, wnetrze[3].y)) + 0.12f;
        public int Kolejnosc => obiekt && obiekt.obraz ? obiekt.obraz.sortingOrder : 0;

        // Diagnostyka odczytuje faktyczny Transform, a nie tylko stan animacji.
        public float KatRosliny(int i)
        {
            if (i < 0 || i >= miejscaRoslin.Length || i >= bazoweRotacje.Length || !miejscaRoslin[i]) return 0f;
            var obrot = Quaternion.Inverse(bazoweRotacje[i]) * miejscaRoslin[i].localRotation;
            return Mathf.DeltaAngle(0f, obrot.eulerAngles.z);
        }

        public float SkalaPopuRosliny(int i)
        {
            if (i < 0 || i >= miejscaRoslin.Length || i >= bazoweSkale.Length || !miejscaRoslin[i] || Mathf.Abs(bazoweSkale[i].x) < 0.0001f) return 1f;
            return miejscaRoslin[i].localScale.x / bazoweSkale[i].x;
        }

        public float WysokoscRosliny(int i)
        {
            if (i < 0 || i >= miejscaRoslin.Length || i >= bazoweSkale.Length || !miejscaRoslin[i] || Mathf.Abs(bazoweSkale[i].y) < 0.0001f) return 1f;
            return miejscaRoslin[i].localScale.y / bazoweSkale[i].y;
        }

        // Wywolywane tylko przez potwierdzone NativeGarden.Planted. Sam odczyt zapisu
        // nie odgrywa narzedzia ani nie chowa zapisanych roslin.
        public void ZacznijSadzenie(float kontakt)
        {
            if (!Aktywna || !isActiveAndEnabled) return;
            przenikanie?.Anuluj();
            popFazy = false;
            posadzona = true; // zdarzenie Planted moze przyjsc po Update warstwy MapaGra
            oczekujeNaKielek = true;
            popSadzenia = false;
            doKielka = Mathf.Clamp(kontakt, 0f, 0.55f);
            popWiek = 1f;
            odzycieWiek = 1f;
            foreach (var r in rosliny)
                if (r) { var c = r.color; c.a = 0f; r.color = c; }
        }

        public void AnulujSadzenie()
        {
            if (!oczekujeNaKielek && !popSadzenia) return;
            oczekujeNaKielek = false;
            popSadzenia = false;
            doKielka = 0f;
            popWiek = 1f;
            foreach (var r in rosliny)
                if (r) { var c = r.color; c.a = 1f; r.color = c; }
            for (int i = 0; i < miejscaRoslin.Length && i < bazoweSkale.Length; i++)
                if (miejscaRoslin[i])
                {
                    miejscaRoslin[i].localRotation = bazoweRotacje[i];
                    miejscaRoslin[i].localScale = bazoweSkale[i];
                }
        }

        // Dotyk rabaty: wnętrze powiększone o deskę ramy.
        public bool Zawiera(Vector2 p)
        {
            Vector2 c = Srodek;
            // Inverse of the enlarged frame: no temporary polygon during input Update.
            p = c + (p - c) / 1.28f;
            bool w = false;
            for (int i = 0, j = 3; i < 4; j = i++)
                if ((wnetrze[i].y > p.y) != (wnetrze[j].y > p.y) && p.x < (wnetrze[j].x - wnetrze[i].x) * (p.y - wnetrze[i].y) / (wnetrze[j].y - wnetrze[i].y) + wnetrze[i].x) w = !w;
            return w;
        }

        // Włącza wygląd „działającej” rabaty: rama bez namalowanego wnętrza.
        public void Wlacz()
        {
            if (Aktywna) return;
            ZapamietajUkladRoslin();
            Aktywna = true;
            if (obiekt && obiekt.obraz)
            {
                oryginal = obiekt.obraz.sprite;
                if (rama) obiekt.obraz.sprite = rama;
            }
            if (ziemia) ziemia.enabled = true;
        }

        // Rabata jeszcze nie kupiona: zostaje obrazek ze zdjęcia (z namalowanymi roślinami).
        public void Wylacz()
        {
            Aktywna = false;
            ZerujAnimacjeRoslin();
            if (obiekt && obiekt.obraz && oryginal) obiekt.obraz.sprite = oryginal;
            if (ziemia) ziemia.enabled = false;
            foreach (var r in rosliny) if (r) r.enabled = false;
            Wybierz(false);
        }

        public void Bujnij(float sila = 1f)
        {
            bujniecie = 0f;
            amplituda = 0.07f * sila;
        }
        float amplituda = 0.07f;

        public void Wybierz(bool tak)
        {
            wybrana = tak;
            if (tak && !obrys) ZbudujObrys();
        }

        // Stan z NativeGarden: wilgotność 0–100 i próg suszy gatunku.
        public void UstawStan(bool posadzona, float wilgotnosc, float minimum, bool podlewanie = false, bool dojrzala = false)
        {
            bool sucha = posadzona && wilgotnosc < minimum;
            // WorkingBed jest ustawione jedynie w zaakceptowanej korutynie Water.
            // Deszcz, pierwszy odczyt/reload i odrzucone polecenie nie daja impulsu.
            if (stanWilgociZnany && this.posadzona && posadzona && poprzedniaSusza && !sucha && podlewanie)
            {
                odzycieWiek = 0f;
                LiczbaOdzycRoslin++;
            }
            else if (!posadzona || sucha) odzycieWiek = 1f;
            poprzedniaSusza = sucha;
            stanWilgociZnany = true;
            this.posadzona = posadzona;
            this.dojrzala = posadzona && dojrzala;
            bool nowaSilnaSusza = posadzona && wilgotnosc < minimum * 0.5f;
            // MapaGra oddaje sprite fazy w LateUpdate. Dwie kolejki Update obejmuja
            // wyjscie z -weak bez udawania dodatkowego wzrostu/pop po podlaniu.
            if (stanAnimacjiZnany && silnaSusza && !nowaSilnaSusza) pomijajFazePoSuszy = 2;
            silnaSusza = nowaSilnaSusza;
            wilgocCel = Mathf.Clamp01(wilgotnosc / 100f);
            suszaCel = posadzona && wilgotnosc < minimum ? Mathf.Clamp01((minimum - wilgotnosc) / Mathf.Max(8f, minimum) + 0.45f) : 0f;
        }

        void ZapamietajUkladRoslin()
        {
            if (bazoweRotacje.Length != miejscaRoslin.Length)
            {
                bazoweRotacje = new Quaternion[miejscaRoslin.Length];
                bazoweSkale = new Vector3[miejscaRoslin.Length];
            }
            if (poprzednieSprite.Length != rosliny.Length) poprzednieSprite = new Sprite[rosliny.Length];
            if (bazoweKolory.Length != rosliny.Length)
            {
                bazoweKolory = new Color[rosliny.Length];
                for (int i = 0; i < rosliny.Length; i++) bazoweKolory[i] = rosliny[i] ? rosliny[i].color : Color.white;
            }
            if (przenikanie == null) przenikanie = new MapaPrzenikanie(transform, rosliny);
            for (int i = 0; i < miejscaRoslin.Length; i++)
            {
                var t = miejscaRoslin[i];
                bazoweRotacje[i] = t ? t.localRotation : Quaternion.identity;
                bazoweSkale[i] = t ? t.localScale : Vector3.one;
            }
            // Pierwsze podpiecie zapisu i RefreshBedVisual nie sa sadzeniem ani wzrostem.
            stanAnimacjiZnany = false;
            popWiek = 1f;
            stanWilgociZnany = false;
            odzycieWiek = 1f;
            pomijajFazePoSuszy = 0;
        }

        void ZerujAnimacjeRoslin()
        {
            AnulujSadzenie();
            przenikanie?.Anuluj();
            popFazy = dojrzala = false;
            sklonGotowosci = blikGotowosci = 0f;
            popWiek = 1f;
            odzycieWiek = 1f;
            stanAnimacjiZnany = false;
            stanWilgociZnany = false;
            pomijajFazePoSuszy = 0;
            for (int i = 0; i < miejscaRoslin.Length && i < bazoweSkale.Length; i++)
            {
                var t = miejscaRoslin[i];
                if (!t) continue;
                t.localRotation = bazoweRotacje[i];
                t.localScale = bazoweSkale[i];
            }
            for (int i = 0; i < rosliny.Length && i < bazoweKolory.Length; i++)
                if (rosliny[i]) rosliny[i].color = bazoweKolory[i];
        }

        void OnDisable() => ZerujAnimacjeRoslin();
        void OnDestroy() { przenikanie?.Dispose(); przenikanie = null; }

        // Po MapaGra.LateUpdate sprite moze zostac zastapiony wariantem -weak.
        // Helper anuluje wtedy siatke i oddaje oryginalny renderer przed kamera.
        void LateUpdate() { if (Aktywna) przenikanie?.Krok(Time.deltaTime); }

        void AktualizujPop(float dt)
        {
            bool zmianaPosadzenia = stanAnimacjiZnany && posadzona != poprzednioPosadzona;
            bool zmianaFazy = false;
            Sprite staraFaza = null, nowaFaza = null;
            for (int i = 0; i < rosliny.Length && i < poprzednieSprite.Length; i++)
            {
                var r = rosliny[i];
                var s = r ? r.sprite : null;
                // Silna susza podmienia fazy na -weak w LateUpdate. Nie traktujemy tego
                // jako nowego wzrostu przy kazdym odswiezeniu zegara NativeGarden.
                if (stanAnimacjiZnany && posadzona && !silnaSusza && pomijajFazePoSuszy == 0 && r && r.enabled && s && poprzednieSprite[i] && s != poprzednieSprite[i])
                { zmianaFazy = true; staraFaza = poprzednieSprite[i]; nowaFaza = s; }
                poprzednieSprite[i] = s;
            }
            if (!posadzona || silnaSusza || pomijajFazePoSuszy > 0) { przenikanie?.Anuluj(); popFazy = false; }
            if (zmianaPosadzenia && !posadzona)
            {
                // Plon leci do koszyka w NativeGarden. Pusta rabata dostaje reakcje ramy,
                // a ukryte rosliny wracaja do bazy, bez pozostalosci animacji po zbiorze.
                popWiek = 1f;
                Bujnij(1.4f);
            }
            else if ((zmianaPosadzenia || zmianaFazy) && !oczekujeNaKielek)
            {
                popWiek = 0f;
                LiczbaPopowRoslin++;
                popFazy = zmianaFazy && !zmianaPosadzenia && przenikanie != null && przenikanie.Zacznij(staraFaza, nowaFaza);
            }
            poprzednioPosadzona = posadzona;
            stanAnimacjiZnany = true;
            if (pomijajFazePoSuszy > 0) pomijajFazePoSuszy--;
            if (posadzona) popWiek = Mathf.Min(1f, popWiek + dt / CzasPopu);
            else popWiek = 1f;
            if (popWiek >= 1f) popSadzenia = false;
            if (oczekujeNaKielek)
            {
                if (!posadzona) AnulujSadzenie();
                else
                {
                    doKielka -= dt;
                    if (doKielka <= 0f)
                    {
                        oczekujeNaKielek = false;
                        popSadzenia = true;
                        popWiek = 0f;
                        LiczbaPopowRoslin++;
                        Bujnij(0.45f);
                    }
                }
            }
        }

        void ZbudujObrys()
        {
            if (!materialObrysu) materialObrysu = new Material(Shader.Find("Sprites/Default"));
            var go = new GameObject("Obrys wybranej rabaty", typeof(LineRenderer));
            go.transform.SetParent(transform, false);
            obrys = go.GetComponent<LineRenderer>();
            obrys.sharedMaterial = materialObrysu;
            obrys.useWorldSpace = true;
            obrys.loop = true;
            obrys.positionCount = 4;
            obrys.widthMultiplier = 0.022f;
            obrys.numCornerVertices = 3;
            obrys.sortingOrder = (obiekt && obiekt.obraz ? obiekt.obraz.sortingOrder : 0) + 9;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            // „Bujnięcie”: krótkie sprężyste przeskalowanie od podstawy rabaty.
            if (bujniecie < 1f)
            {
                bujniecie = Mathf.Min(1f, bujniecie + dt / 0.42f);
                float e = Mathf.Sin(bujniecie * Mathf.PI * 2.5f) * (1f - bujniecie);
                var s = new Vector3(1f + amplituda * e, 1f - amplituda * 0.7f * e, 1f);
                if (obiekt) obiekt.transform.localScale = s;
            }
            else if (obiekt && obiekt.transform.localScale != Vector3.one) obiekt.transform.localScale = Vector3.one;

            if (!Aktywna) return;
            wilgoc = Mathf.MoveTowards(wilgoc, wilgocCel, dt * 0.6f);
            susza = Mathf.MoveTowards(susza, suszaCel, dt * 0.8f);
            AktualizujPop(dt);
            float suszaPozy = susza, sprezyna = 0f;
            if (odzycieWiek < 1f)
            {
                odzycieWiek = Mathf.Min(1f, odzycieWiek + dt / CzasOdzycia);
                // Najpierw prostuje sie lodyga, potem male, wygaszane odbicie.
                suszaPozy *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(odzycieWiek / 0.38f));
                float k = Mathf.Clamp01((odzycieWiek - 0.25f) / 0.75f);
                sprezyna = Mathf.Sin(k * Mathf.PI * 2f) * (1f - k) * (1f - k);
                if (odzycieWiek >= 1f) susza = suszaCel;
            }
            // Krotki sinus ze slabnacym odbiciem, konczacy sie dokladnie skala bazowa.
            float wygaszenie = 1f - popWiek;
            float pop = 1f + 0.22f * Mathf.Sin(popWiek * Mathf.PI * 2f) * wygaszenie * wygaszenie;
            if (popFazy)
            {
                pop = PrzenikanieFazTrwa ? 1f + 0.04f * Mathf.Sin(PostepPrzenikania * Mathf.PI) : 1f;
                if (!PrzenikanieFazTrwa) { popFazy = false; popWiek = 1f; }
            }
            // Raz na kilka sekund krotki, spokojny sklon i cieply blik. Susza,
            // sadzenie i odzycie maja pierwszenstwo, bez podmieniania koloru konturu.
            float fazaGotowosci = Mathf.Repeat(Time.time + indeks * 0.61f, 5.4f);
            bool gotowa = dojrzala && posadzona && susza < 0.01f && !silnaSusza && !oczekujeNaKielek && !PopRoslinTrwa && !OdzycieRoslinTrwa;
            sklonGotowosci = gotowa && fazaGotowosci < 1.2f ? Mathf.Sin(fazaGotowosci / 1.2f * Mathf.PI * 2f) * 1.2f : 0f;
            float blikT = (fazaGotowosci - 0.25f) / 0.55f;
            blikGotowosci = gotowa && blikT > 0f && blikT < 1f ? Mathf.Sin(blikT * Mathf.PI) : 0f;
            pozycjaBliku = Mathf.Lerp(-0.2f, 1.5f, Mathf.Clamp01(blikT));
            // Po podlaniu ziemia ciemnieje, potem z wysychaniem jaśnieje.
            var pogoda = MapaWiatr.Instancja ? MapaWiatr.Instancja.KolorPogody : Color.white;
            if (ziemia) ziemia.color = Color.Lerp(ZiemiaSucha, ZiemiaMokra, Mathf.SmoothStep(0f, 1f, wilgoc)) * pogoda;
            for (int i = 0; i < rosliny.Length; i++)
            {
                var r = rosliny[i];
                if (!r) continue;
                var kolorRosliny = Color.Lerp(Color.white, RoslinaSucha, susza * 0.5f) * pogoda;
                kolorRosliny.a = oczekujeNaKielek ? 0f : 1f;
                r.color = kolorRosliny;
                if (i < miejscaRoslin.Length && i < bazoweSkale.Length && miejscaRoslin[i])
                {
                    var t = miejscaRoslin[i];
                    if (!posadzona || !r.enabled)
                    {
                        t.localRotation = bazoweRotacje[i];
                        t.localScale = bazoweSkale[i];
                        continue;
                    }
                    // Wiatr jest lagodny i ma stala faze na rosline; susza ogranicza ruch.
                    float kat = Mathf.Sin(Time.time * 1.6f + indeks * 0.73f + i * 1.91f) * 2f * (1f - 0.7f * susza);
                    float strona = (i % 2 == 0) ? 1f : -1f;
                    t.localRotation = bazoweRotacje[i] * Quaternion.Euler(0, 0, -7f * suszaPozy * strona + kat + sklonGotowosci + 2.2f * sprezyna * strona);
                    t.localScale = Vector3.Scale(bazoweSkale[i], new Vector3(pop * (1f - 0.02f * sprezyna), (1f - 0.08f * suszaPozy) * pop * (1f + 0.055f * sprezyna), 1f));
                }
            }
            if (przenikanie != null) przenikanie.PokazBlik(rosliny.Length > 0 && rosliny[0] ? rosliny[0].sprite : null, blikGotowosci, pozycjaBliku);
            wybor = Mathf.MoveTowards(wybor, wybrana ? 1f : 0f, dt / 0.18f);
            if (obrys)
            {
                obrys.enabled = wybor > 0.01f;
                if (obrys.enabled)
                {
                    Vector2 c = Srodek;
                    float puls = 1.06f + 0.025f * Mathf.Sin(Time.unscaledTime * 4f);
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2 p = c + (wnetrze[i] - c) * (1.22f * puls);
                        obrys.SetPosition(i, new Vector3(p.x, p.y, 0));
                    }
                    var kolor = new Color(1f, 0.93f, 0.69f, 0.9f * wybor);
                    obrys.startColor = obrys.endColor = kolor;
                }
            }
        }
    }
}
