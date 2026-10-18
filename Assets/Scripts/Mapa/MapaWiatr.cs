using System.Collections.Generic;
using UnityEngine;

namespace Ember.Mapa
{
    // Wspolny material wycinkow i lasu (trzy warianty szyb). Kolor przenosi dane calej kepy:
    // R,G = podstawa + wysokość, B = jasność, A = faza + amplituda (0 = bez wiatru).
    [DefaultExecutionOrder(-20)]
    public sealed class MapaWiatr : MonoBehaviour
    {
        public Material material;
        // Zwykłe sprite'y mapy (podłoże, rośliny rabat, postacie, efekty): ten sam ton (MojOgrodek/Mapa Ton).
        public Material materialTon;
        // Stonowanie kolorów całej mapy: 0 = kolory zdjęcia, 0,25 = o 25% mniej nasycone (prośba właściciela 17.10).
        [Range(0f, 1f)] public float odbarwienie = 0.25f;
        // Przesunięcie czubka korony (świat; 0,01 = 1 px zdjęcia).
        public float sila = 0.011f;
        // Wysokość odniesienia starych obiektów bez danych kępy.
        public float wysokosc = 0.9f;
        public Transform las;
        // Dwa szerokie cienie w przestrzeni swiata; bez nowych rendererow i tekstur.
        [Range(0f, 0.08f)] public float silaChmur = 0.07f;

        static readonly int ChmuryId = Shader.PropertyToID("_MapaChmurySila");
        static readonly int SzkloRectId = Shader.PropertyToID("_MapaSzkloRect");
        static readonly int SzkloOknoId = Shader.PropertyToID("_MapaSzkloOkno");
        static readonly int SzkloCyklId = Shader.PropertyToID("_MapaSzkloCykl");
        static readonly int EfektyCzasQAId = Shader.PropertyToID("_MapaEfektyCzasQA");
        static readonly int SzkloCzasId = Shader.PropertyToID("_MapaSzkloCzas");
        readonly Material[] szkloMaterialy = new Material[3];
        readonly SpriteRenderer[] szkloObrazy = new SpriteRenderer[3];
        Camera.CameraCallback szkloPrzedRenderem;
        public int LiczbaAktywnychWariantowSzkla { get; private set; }
        public int LiczbaSzklanychBudowli { get; private set; }
        public int LiczbaGornychAnimacji { get; private set; }
        public Material MaterialSzkla(int indeks) => indeks >= 0 && indeks < 3 ? szkloMaterialy[indeks] : null;
        public SpriteRenderer ObrazSzkla(int indeks) => indeks >= 0 && indeks < 3 ? szkloObrazy[indeks] : null;
        // Ten sam lagodny poryw co shader, bez zaleznosci od liczby czastek dymu.
        public float PodmuchDymu => 0.035f + Podmuch(Time.time) * 0.025f;
        public static float Podmuch(float czas) => (Mathf.Sin(czas * 1.6f) + 0.35f * Mathf.Sin(czas * 2.9f)) *
            (0.65f + 0.35f * Mathf.Sin(czas * 0.37f));

        static readonly HashSet<string> Kolyszace = new HashSet<string>
        { "drzewo_lisciaste", "drzewo_iglaste", "krzew_kwitnacy", "trzcina", "jablon" };

        public static MapaWiatr Instancja { get; private set; }
        readonly Dictionary<SpriteRenderer, Color32> dane = new Dictionary<SpriteRenderer, Color32>();
        readonly Dictionary<SpriteRenderer, float> ton = new Dictionary<SpriteRenderer, float>();
        Color pogoda = Color.white, pogodaCel = Color.white;

        public static bool Kolysze(MapaObiekt o) => o && Kolyszace.Contains(o.kategoria);

        void Awake()
        {
            Instancja = this;
            Shader.SetGlobalVector("_MapaPogoda", Vector4.one);
            Shader.SetGlobalFloat("_MapaWiatrSila", sila);
            Shader.SetGlobalFloat("_MapaWiatrWysokosc", wysokosc);
            Shader.SetGlobalFloat("_MapaOdbarwienie", odbarwienie);
            UstawChmury(silaChmur);
            LiczbaGornychAnimacji = 0;
            LiczbaSzklanychBudowli = 0;
            if (!material || !material.shader || !material.shader.isSupported) return;
            foreach (var o in GetComponentsInChildren<MapaObiekt>(true))
            {
                if (!o.obraz) continue;
                bool kepa = !string.IsNullOrEmpty(o.kepaWiatru) && o.wysokoscKepy > 0f;
                bool gora = o.typ == "pole_kwiatow" || o.typ == "tabliczka";
                var bounds = o.obraz.bounds;
                Dodaj(o.obraz, 1f, kepa ? o.fazaKepy : Faza(o.transform.position),
                    kepa ? o.podstawaWiatru : (gora ? bounds.min.y : o.transform.position.y),
                    kepa ? o.wysokoscKepy : (gora ? bounds.size.y : wysokosc),
                    Kolysze(o) ? (kepa ? o.amplitudaKepy : 1f) : (gora ? (o.typ == "tabliczka" ? 0.25f : 0.5f) : 0f));
                if (gora) LiczbaGornychAnimacji++;
                PrzygotujSzklo(o);
            }
            if (las)
                foreach (var sr in las.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (!sr.sprite || sr.sortingOrder <= -1000) continue;
                    // Całe drzewa poza zdjęciem mają własną podstawę i wysokość.
                    // Zachowaj ton także przy ponownym Awake używanym w podglądzie QA.
                    float jasnosc = ton.TryGetValue(sr, out var poprzedniTon) ? poprzedniTon : sr.color.r;
                    Dodaj(sr, jasnosc, Faza(sr.transform.position), sr.transform.position.y, sr.bounds.size.y, 1f);
                }
            // QA may invoke Awake repeatedly; retain one delegate and one subscription.
            if (szkloPrzedRenderem == null)
            {
                szkloPrzedRenderem = AktualizujSzkloPrzedRenderem;
                Camera.onPreCull += szkloPrzedRenderem;
            }
        }

        void OnValidate()
        {
            Shader.SetGlobalFloat("_MapaOdbarwienie", odbarwienie);
            UstawChmury(silaChmur);
        }

        public void UstawChmury(float silaCienia)
        {
            silaChmur = Mathf.Clamp(silaCienia, 0f, 0.08f);
            Shader.SetGlobalFloat(ChmuryId, silaChmur);
        }

        void PrzygotujSzklo(MapaObiekt o)
        {
            int i;
            Vector4 okno;
            // Kazda elipsa miesci sie wewnatrz jednej szyby z >=4 texelami marginesu.
            // Zmierzone na rzeczywistych wycinkach 3x; osobna maska koloru odrzuca ramy.
            if (o.id == "szklarnia-drewniana") { i = 0; okno = new Vector4(0.47153f, 0.52750f, 22.8f, 19.9f); }
            else if (o.id == "tunel-foliowy") { i = 1; okno = new Vector4(0.29487f, 0.63687f, 16.0f, 12.25f); }
            else if (o.id == "oranzeria") { i = 2; okno = new Vector4(0.44698f, 0.44485f, 44.68f, 40.31f); }
            else return;
            if (!o.obraz || !o.obraz.sprite) return;
            var sprite = o.obraz.sprite;
            var r = sprite.rect;
            var tex = sprite.texture;
            if (!szkloMaterialy[i])
                szkloMaterialy[i] = new Material(material) { name = "Szklo mapy " + i, hideFlags = HideFlags.HideAndDontSave };
            var m = szkloMaterialy[i];
            m.SetVector(SzkloRectId, new Vector4(r.x / tex.width, r.y / tex.height, tex.width / r.width, tex.height / r.height));
            m.SetVector(SzkloOknoId, okno);
            m.SetVector(SzkloCyklId, new Vector4(14f + i * 2f, i * 4.1f, 0.85f, 0f));
            szkloObrazy[i] = o.obraz;
            LiczbaSzklanychBudowli++;
        }

        void AktualizujSzkloPrzedRenderem(Camera kamera)
        {
            // Recznie zainicjalizowany podglad EditMode moze nie otrzymac OnDestroy.
            // Najpierw sprawdz wrapper, zanim dotkniemy wlasciwosci obiektu native.
            if (!this) { ZwolnijZasoby(); return; }
            if (!isActiveAndEnabled || !material) return;
            var qa = Shader.GetGlobalVector(EfektyCzasQAId);
            float czas = Mathf.LerpUnclamped(Time.time, qa.y, qa.x);
            // CPU selection and the glass fragment consume exactly the same clock.
            Shader.SetGlobalFloat(SzkloCzasId, czas);
            LiczbaAktywnychWariantowSzkla = 0;
            for (int i = 0; i < szkloObrazy.Length; i++)
            {
                var sr = szkloObrazy[i];
                var wariant = szkloMaterialy[i];
                if (!sr || !wariant) continue;
                var obecny = sr.sharedMaterial;
                // MapaDotyk temporarily owns its highlight material, including glass data.
                if (obecny != material && obecny != wariant) continue;
                float cykl = 14f + i * 2f;
                float faza = (czas + i * 4.1f) / cykl;
                faza = (faza - Mathf.Floor(faza) - 0.5f) * cykl;
                // Shader puls is exactly zero at and beyond this strict boundary.
                var docelowy = Mathf.Abs(faza) < 0.32f ? wariant : material;
                if (obecny != docelowy) sr.sharedMaterial = docelowy;
                if (docelowy == wariant) LiczbaAktywnychWariantowSzkla++;
            }
        }

        void PrzywrocWspolneSzklo()
        {
            LiczbaAktywnychWariantowSzkla = 0;
            for (int i = 0; i < szkloObrazy.Length; i++)
                if (szkloObrazy[i] && szkloMaterialy[i] && szkloObrazy[i].sharedMaterial == szkloMaterialy[i])
                    szkloObrazy[i].sharedMaterial = material;
        }

        void OnDisable() => PrzywrocWspolneSzklo();

        // Sprite'y z domyślnym materiałem pod `korzen` (kopie postaci, efekty życia) dostają ton mapy.
        public void Tonuj(GameObject korzen)
        {
            if (!korzen || !materialTon || !materialTon.shader || !materialTon.shader.isSupported) return;
            foreach (var sr in korzen.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.sharedMaterial == null || sr.sharedMaterial.shader.name == "Sprites/Default") sr.sharedMaterial = materialTon;
        }

        void OnDestroy() => ZwolnijZasoby();

        // Podglady inicjalizowane przez refleksje musza wywolac to jawnie w finally.
        // Metoda jest idempotentna, takze dla wrappera po zamknieciu sceny EditMode.
        public void ZwolnijZasoby()
        {
            if (szkloPrzedRenderem != null) Camera.onPreCull -= szkloPrzedRenderem;
            szkloPrzedRenderem = null;
            PrzywrocWspolneSzklo();
            if (ReferenceEquals(Instancja, this)) { Instancja = null; Shader.SetGlobalFloat(ChmuryId, 0f); }
            for (int i = 0; i < szkloMaterialy.Length; i++)
            {
                var kopia = szkloMaterialy[i];
                szkloMaterialy[i] = null;
                szkloObrazy[i] = null;
                if (!kopia) continue;
                if (Application.isPlaying) Destroy(kopia);
                else DestroyImmediate(kopia);
            }
            LiczbaSzklanychBudowli = 0;
            // Zachowaj dane/ton: ponowny Awake musi odczytac jasnosc lasu sprzed kodowania sr.color.
        }

        // Gładka fala przestrzenna całej mapy; ten sam wzór w Tools/Mapa/kepy.py.
        static float Faza(Vector3 p) => Mathf.Repeat((p.x * 0.6f + p.y * 0.25f) / (Mathf.PI * 2f), 1f);

        void Dodaj(SpriteRenderer sr, float jasnosc, float faza, float podstawa, float wysokoscKepy, float amplituda)
        {
            var kolor = Koduj(jasnosc, faza, podstawa, wysokoscKepy, amplituda);
            var obecny = sr.sharedMaterial;
            bool nasz = !dane.ContainsKey(sr) || obecny == material ||
                obecny == szkloMaterialy[0] || obecny == szkloMaterialy[1] || obecny == szkloMaterialy[2];
            dane[sr] = kolor;
            ton[sr] = jasnosc;
            // Reflective QA initialization must not replace another effect owner.
            if (nasz) sr.sharedMaterial = material;
            sr.color = kolor;
        }

        static Color32 Koduj(float jasnosc, float faza, float podstawa, float wysokoscKepy, float amplituda)
        {
            // 12 bit podstawy (-20..20: krok < 1 px zdjęcia) + 4 bit wysokości (0,2..3,2).
            int y = Mathf.RoundToInt(Mathf.Clamp01((podstawa + 20f) / 40f) * 4095f);
            int h = Mathf.Clamp(Mathf.RoundToInt(wysokoscKepy / 0.2f) - 1, 0, 15);
            int rg = (y << 4) | h;
            // 5 bit fazy okresowej + 3 bit amplitudy co 0,25; amplituda 0 wyłącza deformację.
            int f = Mathf.RoundToInt(Mathf.Repeat(faza, 1f) * 32f) & 31;
            int a = amplituda > 0f ? Mathf.Clamp(Mathf.RoundToInt(amplituda * 4f), 1, 7) : 0;
            return new Color32((byte)(rg >> 8), (byte)(rg & 255),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(jasnosc) * 255f), (byte)((f << 3) | a));
        }

        // Jasność obiektu (np. przygaszone miejsca do odblokowania) zmienia tylko kanał B.
        // Podstawa, wysokość, faza i amplituda pozostają identyczne w całej kępie.
        public void UstawJasnosc(SpriteRenderer sr, float mnoznik)
        {
            if (!sr) return;
            if (!dane.TryGetValue(sr, out var kolor))
            {
                var c = sr.color;
                sr.color = new Color(mnoznik, mnoznik, mnoznik, c.a);
                return;
            }
            kolor.b = (byte)Mathf.RoundToInt(Mathf.Clamp01(ton[sr] * mnoznik) * 255f);
            sr.color = kolor;
        }

        // Deszcz: lekkie przyciemnienie i chłodniejszy ton całej mapy.
        public void Pogoda(bool deszcz) => pogodaCel = deszcz ? new Color(0.8f, 0.85f, 0.93f, 1f) : Color.white;
        public Color KolorPogody => pogoda;

        void Update()
        {
            if (pogoda != pogodaCel)
            {
                pogoda = Color.Lerp(pogoda, pogodaCel, Time.deltaTime * 1.2f);
                if (Mathf.Abs(pogoda.r - pogodaCel.r) < 0.002f) pogoda = pogodaCel;
                Shader.SetGlobalVector("_MapaPogoda", pogoda);
            }
        }
    }
}
