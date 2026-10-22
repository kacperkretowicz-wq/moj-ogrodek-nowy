using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ember.Mapa
{
    // Postać 3D na mapie (21.10.2026, decyzja właściciela: „nie płaskie obrazki ze szkieletem, tylko postacie, które
    // pasują i zachowują się naturalnie, 360°”). Model z Tools/Postacie3D (koncept Gemini → kształt Hunyuan3D-2 →
    // kolor z 4 widoków konceptu, szkielet 17 kości, wagi) leży w Resources/Postacie3D/<id>/{model.bytes, atlas.png}.
    // Rysowana bezpośrednio w kadrze mapy (shader MojOgrodek/Mapa Postac3D), pochylona do kamery jak obiekty zdjęcia,
    // obraca się płynnie w kierunku marszu w pełnym kole i chodzi tym samym modelem kroku co MapaNpcSzkielet
    // (kadencja, udział podparcia, wysięg nogi), z ruchem rąk, kołysaniem tułowia, oddechem i powitaniem.
    // Krok (22.10.2026): stopy w układzie gruntu — podparta stoi w miejscu na ziemi w każdym kierunku marszu (także
    // w głąb kadru i na zakręcie), przenoszona idzie łukiem na pół kroku przed biodrem — a noga z IK (odwiedzenie,
    // zgięcie biodra i kolana); biodra opadają jak odwrócone wahadło. Dawniej sinus kąta biodra: stopa jechała po ziemi.
    public sealed class MapaPostac3D : MonoBehaviour
    {
        public const string Katalog = "Postacie3D/";
        static readonly Dictionary<string, string> Modele = new Dictionary<string, string>
        {
            { "Pani Halina", "halina" }, { "Basia", "basia" }, { "Pan Zdzisław", "zdzislaw" },
        };
        // Postać pochylona do kamery jak obiekty zdjęcia, ale łagodniej niż teren (ok. 30°): przy 30° rondo kapelusza
        // zasłaniało twarz. 15° pokazuje twarz spod ronda i trochę czubka głowy (jak postacie w grach farmerskich).
        public const float KatKamery = 15f;
        // Model kroku jak MapaNpcSzkielet (krok 3 planu szkieletu): spacer, nigdy obie stopy w powietrzu.
        public const float Kadencja = 2.1f, UdzialPodparcia = .58f, Wysieg = .38f;
        // Przenoszona stopa unosi się do 11% długości nogi; kolana lekko miękkie (biodra 1,5% nogi niżej przy pełnym kroku).
        const float Uniesienie = .11f, MiekkieKolana = .015f;
        // Krok poniżej 40% pełnego tylko na chwilę ruszania i hamowania (tempo fazy jak przy 40%: bez dreptania w miejscu).
        const float MinAmplituda = .4f;
        // Ruch w pionie kadru to marsz w głąb: droga po gruncie = ekran y / sin(kąta kamery) (jak KatKierunku), w pionie
        // 3,9× dłuższa niż w kadrze. Ponad naturalne tempo krok wydłuża się do MaxWydluzenia, a kadencja rośnie do
        // MaxKadencji; szybciej postać nie idzie po gruncie (MapaNpc zwalnia ją w kadrze, SkalaPredkosci): w pionie ok. połowy.
        public const float MaxKadencji = 1.35f, MaxWydluzenia = 1.15f;
        // Kroki w miejscu (postój, obrót w miejscu, ostry zakręt): stopy na zmianę, 0,3 s, gdy odjechała od miejsca pod
        // biodrem o więcej niż 5% nogi; obrót wtedy najwyżej 240°/s, żeby kroki nadążały (nogi się nie krzyżują).
        // Marsz fazą kroku, dopóki postać patrzy w stronę ruchu (histereza 40°/70°); MapaNpc rusza dopiero, gdy postać
        // jest zwrócona w stronę trasy (GotowoscDoMarszu: pełna do 35°, zero od 100°).
        const float CzasKrokuWMiejscu = .3f, ProgKrokuWMiejscu = .05f, WysokoscKrokuWMiejscu = .6f, ObrotWMiejscu = 240f,
            KatMarszu = 40f, KatKrokowWMiejscu = 70f, KatGotowosci = 35f, KatBezRuchu = 100f, GotowoscWMiejscu = .5f;
        // Faza kroku dogania podpartą stopę, która odjechała od biodra dalej, niż wynika z fazy (zakręt, przyspieszenie):
        // najwyżej 3 cykle/s szybciej — stopa odrywa się wcześniej, zamiast ciągnąć biodra w dół.
        const float KorektaFazy = 3f;
        // Przenoszona stopa omija podpartą: w poprzek ciała zostaje po swojej stronie o co najmniej taki ułamek rozstawu
        // stóp w spoczynku (na ciasnym zakręcie i w obrocie podparta stopa przesuwa się względem bioder pod drugą nogę).
        const float RozstawOminiecia = .35f;
        // Najszybszy obrót postaci w marszu (°/s): na ciaśniejszym zakręcie drogi (w układzie ziemi) MapaNpc zwalnia.
        public const float MaxObrotWMarszu = 60f;
        // Obrót do gracza przy powitaniu: żwawszy niż przed ruszeniem — do 480°/s, wygładzenie 0,12 s: zwrot o 55° (półprofil
        // z jednej strony na drugą) uspokaja się w ok. 0,35 s, pół obrotu w ok. 0,6 s. Przy 0,18 s zwrot o 55° miał po
        // 0,45 s jeszcze ok. 20°/s (granica Obraca), więc kontrola zwrotu wypadała raz w lewo, raz w prawo.
        const float ObrotPowitania = 480f, WygladzeniePowitania = .12f;
        // Długa klatka (zacięcie, wczytywanie, obciążony komputer; Unity daje do 0,33 s): nogi liczone w podkrokach po
        // najwyżej 1/30 s, żeby podparta stopa nie wyjechała poza zasięg nogi, a wymach nie przeskoczył przyziemienia.
        const float KrokNog = 1f / 30f;
        const int MaxKrokowNog = 12;
        // Głębia w kadrze: dalsze (wyżej na mapie) głębiej; zawsze za sprite'ami mapy (z = 0), więc korony drzew zasłaniają.
        public const float GlebiaBazowa = 20f, GlebiaNaJednostke = 1.2f;
        const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, UpperArmL = 5, LowerArmL = 6, UpperArmR = 8, LowerArmR = 9,
            UpperLegL = 11, LowerLegL = 12, FootL = 13, UpperLegR = 14, LowerLegR = 15, FootR = 16;

        public static string Id(string wzor) => wzor != null && Modele.TryGetValue(wzor, out var id) ? id : null;
        public static bool Ma(string wzor) { var id = Id(wzor); return id != null && Resources.Load<TextAsset>(Katalog + id + "/model"); }

        Transform obrot, model;
        Transform[] kosci;
        Vector3[] pozSpoczynku;
        float[] rozlozenieRak = new float[2];
        SkinnedMeshRenderer skora;
        // Do dokładnych granic bryły (GraniceBryly): wierzchołki, wagi i bindpose jak w siatce skóry.
        Vector3[] wierzcholkiModelu;
        BoneWeight[] wagiSkory;
        Matrix4x4[] bindpose;
        float dlugoscCyklu = 0.2f, faza, udzialChodu, kierunek, predkoscKierunku, powitanie = -1f, czas, glowaCel, glowa, celPowitania;
        float dlugoscNogi = .45f, udo = .22f, podudzie = .22f, wydluzenie = 1f;   // j. modelu (przed skalą): biodro → kostka
        float celKierunku;
        float ostatnieDt, ostatnieV;   // do opisu poślizgu
        int ostatniePodkroki;
        bool krokiWMiejscu = true;
        Stopa ostatniKrok;
        readonly Stopa[] stopy = { new Stopa(FootL), new Stopa(FootR) };

        // Kostka na gruncie w układzie pochylenia (x w bok, y w głąb), j. modelu względem korzenia postaci: podparta
        // cofa się dokładnie o drogę korzenia po gruncie, więc w kadrze stoi w miejscu niezależnie od obrotu postaci.
        sealed class Stopa
        {
            public readonly int kosc;
            public Vector2 p, pOderwania;
            public float h, hOderwania, t0, krok;   // uniesienie; w marszu początek wymachu, w miejscu postęp kroku
            public bool podparta, gotowa;
            public int oderwania;
            public Stopa(int kosc) => this.kosc = kosc;
            // kontrola poślizgu (MapaScenariuszPostacie3D)
            public bool czysta, liczona;
            public int widzianeOderwania;
            public Vector3 start;
            public float poslizg, czasPodparcia;
            public string opis;
        }
        float czynnosc = -1f;
        string id;

        public float Wysokosc { get; private set; }
        public float PredkoscNaturalna { get; private set; }
        public float KatLewejNogi { get; private set; }
        public float KatPrawejNogi { get; private set; }
        public float Kierunek => kierunek;           // stopnie; 0 = przodem do kamery, ±180 = tyłem
        public int LiczbaKosci => kosci?.Length ?? 0;
        public Renderer Obraz => skora;
        // Największy przesuw podpartej stopy w kadrze (j. świata) w marszu (prosta, zakręt, kroki w miejscu); liczba podparć.
        public float PoslizgStopy { get; private set; }
        // Stan nóg w klatce, w której najgorsza (dotąd) podparta stopa odjechała najdalej; pusty, gdy stopy stoją.
        public string OpisPoslizgu { get; private set; } = "";
        public int CzystePodparcia { get; private set; }
        // Najwęższy rozstaw stóp w poprzek ciała jako ułamek rozstawu w spoczynku (< 0: nogi skrzyżowane).
        public float MinRozstawStop { get; private set; } = 1f;
        // Długość kroku w świecie (droga postaci w jednym podparciu); do progu poślizgu.
        public float DlugoscPodparcia => dlugoscCyklu * UdzialPodparcia;
        public bool Wita => powitanie >= 0f;
        // Obraca się, gdy kąt zmienia się szybciej niż 20°/s (koniec obrotu = spokojna poza).
        public bool Obraca => Mathf.Abs(predkoscKierunku) > 20f;
        // Nogi w ruchu: marsz wygasa, krok w toku albo obrót jeszcze się nie uspokoił (spoczynek = obie stopy stoją).
        public bool NogiAktywne => udzialChodu > 1e-3f || !stopy[0].podparta || !stopy[1].podparta || Obraca;
        // Marsz (fazy podparcia i wymachu obu nóg), nie kroki w miejscu przy obrocie i ruszaniu.
        public bool Maszeruje => !krokiWMiejscu;
        public const float CzasPowitania = 1.6f;

        // Buduje postać 3D pod rodzicem; wysokość = wysokość postaci w kadrze (j. świata, jak MapaNpc.wysokosc).
        public static MapaPostac3D Zbuduj(string wzor, Transform rodzic, float wysokosc)
        {
            var id = Id(wzor);
            var dane = id != null ? Resources.Load<TextAsset>(Katalog + id + "/model") : null;
            var atlas = id != null ? Resources.Load<Texture2D>(Katalog + id + "/atlas") : null;
            var shader = Shader.Find("MojOgrodek/Mapa Postac3D");
            if (!dane || !atlas || !shader) return null;
            var go = new GameObject(wzor + " · 3D");
            go.transform.SetParent(rodzic, false);
            var p = go.AddComponent<MapaPostac3D>();
            p.id = id;
            p.Wczytaj(dane.bytes, new Material(shader) { mainTexture = atlas, name = "Postać 3D · " + id }, wysokosc);
            return p;
        }

        void Wczytaj(byte[] b, Material material, float wysokosc)
        {
            using var r = new BinaryReader(new MemoryStream(b));
            if (new string(r.ReadChars(4)) != "MP3D" || r.ReadInt32() != 1) throw new InvalidDataException("Postać 3D: zły format");
            int nv = r.ReadInt32(), nf = r.ReadInt32(), nb = r.ReadInt32();
            Vector3[] V(int n) { var a = new Vector3[n]; for (int i = 0; i < n; i++) a[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); return a; }
            Vector2[] U(int n) { var a = new Vector2[n]; for (int i = 0; i < n; i++) a[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); return a; }
            var wierzcholki = V(nv); var normalne = V(nv);
            var uv = new Vector2[4][]; for (int k = 0; k < 4; k++) uv[k] = U(nv);
            var wagiWidokow = new Color[nv];
            for (int i = 0; i < nv; i++) wagiWidokow[i] = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            var ki = new int[nv * 4]; for (int i = 0; i < ki.Length; i++) ki[i] = r.ReadInt32();
            var kw = new float[nv * 4]; for (int i = 0; i < kw.Length; i++) kw[i] = r.ReadSingle();
            var tri = new int[nf * 3]; for (int i = 0; i < tri.Length; i++) tri[i] = r.ReadInt32();
            var rodzic = new int[nb]; for (int i = 0; i < nb; i++) rodzic[i] = r.ReadInt32();
            pozSpoczynku = V(nb);

            // Hierarchia: korzeń (stopy w poz) → Pochylenie (kąt kamery) → Obrót (kierunek) → Model (skala) → kości.
            var pochylenie = new GameObject("Pochylenie").transform; pochylenie.SetParent(transform, false);
            pochylenie.localRotation = Quaternion.Euler(-KatKamery, 0, 0);
            obrot = new GameObject("Obrót").transform; obrot.SetParent(pochylenie, false);
            model = new GameObject("Model").transform; model.SetParent(obrot, false);
            obrot.localRotation = Quaternion.Euler(0, 180f, 0);   // przód modelu (+z) do kamery (−z)
            kosci = new Transform[nb];
            for (int i = 0; i < nb; i++)
            {
                kosci[i] = new GameObject("Kość " + i).transform;
                kosci[i].SetParent(rodzic[i] < 0 ? model : kosci[rodzic[i]], false);
                kosci[i].localPosition = pozSpoczynku[i] - (rodzic[i] < 0 ? Vector3.zero : pozSpoczynku[rodzic[i]]);
            }
            var bind = new Matrix4x4[nb];
            for (int i = 0; i < nb; i++) bind[i] = kosci[i].worldToLocalMatrix * model.localToWorldMatrix;
            // Wagi normalizowane do sumy 1: skóra Unity ich nie normalizuje, a wierzchołek z sumą 0,7 (stare pliki
            // Haliny: kolana) ciągnie się do początku świata i rozdyma bryłę.
            var wagi = new BoneWeight[nv];
            for (int i = 0; i < nv; i++)
            {
                float s = kw[i * 4] + kw[i * 4 + 1] + kw[i * 4 + 2] + kw[i * 4 + 3];
                float k = s > 1e-12f ? 1f / s : 0f;
                wagi[i] = new BoneWeight { boneIndex0 = ki[i * 4], weight0 = s > 1e-12f ? kw[i * 4] * k : 1f, boneIndex1 = ki[i * 4 + 1], weight1 = kw[i * 4 + 1] * k,
                    boneIndex2 = ki[i * 4 + 2], weight2 = kw[i * 4 + 2] * k, boneIndex3 = ki[i * 4 + 3], weight3 = kw[i * 4 + 3] * k };
            }
            var mesh = new Mesh { name = "Postać 3D" };
            mesh.SetVertices(wierzcholki); mesh.SetNormals(normalne); mesh.SetColors(wagiWidokow);
            for (int k = 0; k < 4; k++) mesh.SetUVs(k, uv[k]);
            mesh.SetTriangles(tri, 0);
            mesh.boneWeights = wagi; mesh.bindposes = bind;
            wierzcholkiModelu = wierzcholki; wagiSkory = wagi; bindpose = bind;
            mesh.RecalculateBounds();
            skora = model.gameObject.AddComponent<SkinnedMeshRenderer>();
            skora.sharedMesh = mesh; skora.bones = kosci; skora.rootBone = kosci[Hips];
            skora.sharedMaterial = material;
            skora.updateWhenOffscreen = true;
            skora.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; skora.receiveShadows = false;

            // Skala: wysokość w kadrze po pochyleniu = wysokosc (rzut wierzchołków na oś y kamery). Kolejność jak w
            // hierarchii: najpierw obrót przodem do kamery, potem pochylenie (Euler(−15, 180, 0) to odwrotna kolejność).
            var rzut = Quaternion.Euler(-KatKamery, 0, 0) * Quaternion.Euler(0, 180f, 0);
            float min = float.MaxValue, max = float.MinValue;
            foreach (var w in wierzcholki) { float y = (rzut * w).y; min = Mathf.Min(min, y); max = Mathf.Max(max, y); }
            float skala = wysokosc / Mathf.Max(0.01f, max - min);
            model.localScale = Vector3.one * skala;
            Wysokosc = wysokosc;
            // Noga: biodro → kolano → kostka (kości w spoczynku w jednej pionowej linii).
            udo = (pozSpoczynku[UpperLegL] - pozSpoczynku[LowerLegL]).magnitude;
            podudzie = (pozSpoczynku[LowerLegL] - pozSpoczynku[FootL]).magnitude;
            dlugoscNogi = udo + podudzie;
            float noga = dlugoscNogi * skala;
            // Podparta stopa przechodzi pod biodrem od +Wysieg do −Wysieg długości nogi: tyle droga w jednym podparciu.
            dlugoscCyklu = 2f * Wysieg * noga / UdzialPodparcia;
            PredkoscNaturalna = dlugoscCyklu * Kadencja * .5f;
            // Ręce z pozy A opuszczamy do ~1/3 rozstawu (naturalnie wzdłuż tułowia).
            for (int s = 0; s < 2; s++)
            {
                var bark = pozSpoczynku[s == 0 ? UpperArmL : UpperArmR];
                var dlon = pozSpoczynku[s == 0 ? UpperArmL + 2 : UpperArmR + 2];
                rozlozenieRak[s] = Mathf.Atan2(Mathf.Abs(dlon.x - bark.x), Mathf.Max(0.01f, bark.y - dlon.y)) * Mathf.Rad2Deg;
            }
            czas = UnityEngine.Random.value * 10f;
        }

        // Czynność na postoju (jak klipy A8 płaskich postaci): Halina podlewa, Basia układa bukiet,
        // Zdzisław wypatruje ryb spod dłoni. Zwraca czas trwania (MapaNpc wydłuża postój).
        public string Czynnosc => czynnosc >= 0f ? id : null;
        public float ZacznijCzynnosc()
        {
            czynnosc = 0f;
            return CzasCzynnosci;
        }
        public const float CzasCzynnosci = 3.4f;

        // Pozycja stóp w kadrze i głębia (dalsze głębiej, zawsze za sprite'ami mapy).
        public void UstawPozycje(Vector2 poz) => transform.position = new Vector3(poz.x, poz.y, GlebiaBazowa + poz.y * GlebiaNaJednostke);

        // Kierunek w kadrze → kąt obrotu: ekran y to głębia × sin(kąta kamery), więc ruch „w górę” mapy to marsz w głąb.
        public static float KatKierunku(Vector2 ruch)
        {
            float gz = ruch.y / Mathf.Sin(KatKamery * Mathf.Deg2Rad);
            return Mathf.Atan2(-ruch.x, -gz) * Mathf.Rad2Deg;
        }

        // Powitanie: zatrzymuje marsz, postać obraca się półprofilem do gracza (strona punktu) i macha prawą ręką.
        public void Przywitaj(Vector2 doGracza)
        {
            powitanie = 0f;
            celPowitania = Mathf.Abs(doGracza.x) > 0.001f ? KatKierunku(new Vector2(Mathf.Sign(doGracza.x), -0.5f)) : 0f;
        }

        // Spoczynek (wyłączenie kontrolera): nogi i ręce w pozie stojącej, bez fazy kroku.
        public void Zatrzymaj()
        {
            udzialChodu = 0f; faza = 0f; powitanie = -1f; predkoscKierunku = 0f;
            KatLewejNogi = KatPrawejNogi = 0f;
            foreach (var st in stopy) { st.gotowa = st.podparta = st.liczona = st.czysta = false; }
            wydluzenie = 1f; krokiWMiejscu = true; ostatniKrok = null;
            if (!model) return;
            Animuj(0f, Vector2.zero, 1e-4f);
            KatLewejNogi = KatPrawejNogi = 0f;
        }

        // Droga po gruncie na jednostkę drogi w kadrze dla ruchu w kierunku `kierunekWKadrze` (1 w bok, 3,9 w pionie).
        public static float WspolczynnikGruntu(Vector2 kierunekWKadrze)
        {
            float m = kierunekWKadrze.magnitude;
            if (m < 1e-8f) return 1f;
            return new Vector2(kierunekWKadrze.x, kierunekWKadrze.y / Mathf.Sin(KatKamery * Mathf.Deg2Rad)).magnitude / m;
        }

        // Najszybszy marsz po gruncie (j/s): krok wydłużony do MaxWydluzenia i kadencja do MaxKadencji naturalnych.
        public float MaxPredkoscGruntu => PredkoscNaturalna * MaxKadencji * MaxWydluzenia;

        // Ułamek prędkości w kadrze `v` w kierunku `kierunekWKadrze`, przy którym marsz po gruncie mieści się
        // w MaxPredkoscGruntu (w bok 1, w pionie kadru ok. 0,5): stopy nadążają za postacią bez poślizgu i dreptania.
        // `zajete`: tempo po gruncie, które w tej klatce bierze już odsunięcie od sąsiada (MapaNpc) — razem z marszem.
        public float SkalaPredkosci(Vector2 kierunekWKadrze, float v, float zajete)
        {
            float grunt = v * WspolczynnikGruntu(kierunekWKadrze), wolne = Mathf.Max(0f, MaxPredkoscGruntu - zajete);
            return grunt > wolne ? wolne / grunt : 1f;
        }

        // Najszybsze odsunięcie od sąsiada po gruncie (j/s): połowa tempa, za którym nadążą stopy (w krokach w miejscu
        // tyle, ile GotowoscDoMarszu daje marszowi). Odsunięcie i marsz po trasie składają się w jeden ruch, a stopy liczą
        // się z całości: 22.10.2026 przy mijaniu Haliny i Basi suma dochodziła do 0,5 j/s przy 0,38 j/s marszu i 0,3 j/s
        // w krokach w miejscu — podparta stopa wychodziła poza zasięg nogi.
        public float MaxOdsunieciaGruntu => .5f * MaxPredkoscGruntu * (krokiWMiejscu ? GotowoscWMiejscu : 1f);

        // 0…1: na ile postać może już iść w kierunku `kierunekWKadrze` — pełny marsz, gdy patrzy w tę stronę (do 35°), bez
        // ruchu przy obrocie o ponad 100° (najpierw kroki w miejscu, potem marsz); w krokach w miejscu najwyżej połowa.
        public float GotowoscDoMarszu(Vector2 kierunekWKadrze)
        {
            if (kierunekWKadrze.sqrMagnitude < 1e-10f) return 1f;
            float blad = Mathf.Abs(Mathf.DeltaAngle(kierunek, KatKierunku(kierunekWKadrze)));
            float g = Mathf.Clamp01((KatBezRuchu - blad) / (KatBezRuchu - KatGotowosci));
            return krokiWMiejscu ? Mathf.Min(g, GotowoscWMiejscu) : g;   // kroki w miejscu nadążają tylko za wolnym ruchem
        }

        // Krok animacji: prędkość (j/s), przesunięcie postaci w kadrze w tej klatce (zerowe na postoju), opcjonalnie
        // kierunek trasy, w który postać ma się zwrócić przed ruszeniem.
        public void Animuj(float v, Vector2 ruch, float dt, Vector2 zamiar = default)
        {
            if (!model || dt <= 0f) return;
            czas += dt;
            int n = Mathf.Clamp(Mathf.CeilToInt(dt / KrokNog - 1e-3f), 1, MaxKrokowNog);
            ostatnieDt = dt; ostatnieV = v; ostatniePodkroki = n;
            bool idzie = false;
            for (int i = 0; i < n; i++) idzie = Nogi(v, ruch / n, dt / n, zamiar);
            float c = udzialChodu;
            // Biodra: tak nisko, jak wymaga najdalsza w poziomie podparta stopa (odwrócone wahadło), plus miękkie kolana.
            float opad = Mathf.Max(OpadBioder(stopy[0], UpperLegL), OpadBioder(stopy[1], UpperLegR)) + MiekkieKolana * dlugoscNogi * c;
            kosci[Hips].localPosition = pozSpoczynku[Hips] - new Vector3(0, opad, 0);
            kosci[Hips].localRotation = Quaternion.identity;
            KatLewejNogi = NogaIK(UpperLegL, LowerLegL, FootL, stopy[0].p, stopy[0].h, opad);
            KatPrawejNogi = NogaIK(UpperLegR, LowerLegR, FootR, stopy[1].p, stopy[1].h, opad);
            float rozstaw = pozSpoczynku[FootL].x - pozSpoczynku[FootR].x;
            if (Mathf.Abs(rozstaw) > 1e-4f)
                MinRozstawStop = Mathf.Min(MinRozstawStop, (ZGruntu(stopy[0].p).x - ZGruntu(stopy[1].p).x) / rozstaw);
            // Kontrola: każde podparcie w marszu (także na zakręcie i w krokach w miejscu).
            Kontroluj(stopy[0], FootL, idzie);
            Kontroluj(stopy[1], FootR, idzie);

            float sin = Mathf.Sin(faza * Mathf.PI * 2f);
            // Tułów: lekki skręt i przechył w rytmie kroku (biodra stoją, żeby stopy nie jechały); oddech w klatce.
            kosci[Spine].localRotation = Quaternion.Euler(3f * c, sin * 7f * c, sin * 2f * c);
            float oddech = Mathf.Sin(czas * 1.7f) * (1f - c);
            kosci[Chest].localRotation = Quaternion.Euler(oddech * 1.2f, -sin * 3f * c, 0);
            kosci[Chest].localScale = new Vector3(1f + oddech * 0.006f, 1f + oddech * 0.01f, 1f + oddech * 0.008f);
            // Głowa: spokojne rozglądanie się na postoju, przeciwny skręt w marszu.
            if (Mathf.Repeat(czas, 3.7f) < dt) glowaCel = UnityEngine.Random.Range(-14f, 14f);
            glowa = Mathf.Lerp(glowa, glowaCel * (1f - c), dt * 1.5f);
            kosci[Head].localRotation = Quaternion.Euler(Mathf.Sin(czas * 0.9f) * 2f, glowa - sin * 4f * c, 0);
            // Ręce: opuszczone z pozy A, wahadło przeciwne do nogi tej samej strony; powitanie prawą ręką.
            Reka(0, UpperArmL, LowerArmL, -KatLewejNogi * 0.8f, 1f);
            float machanie = 0f;
            if (powitanie >= 0f)
            {
                powitanie += dt;
                float t = powitanie / CzasPowitania;
                machanie = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                if (t >= 1f) powitanie = -1f;
            }
            Reka(1, UpperArmR, LowerArmR, -KatPrawejNogi * 0.8f, 1f, machanie);
            if (czynnosc >= 0f) Czynnosci(dt);
        }

        // Nogi w jednym (pod)kroku: tempo, obrót, kroki w miejscu albo marsz. Zwraca, czy postać idzie.
        bool Nogi(float v, Vector2 ruch, float dt, Vector2 zamiar)
        {
            // Tempo nóg z prawdziwego przesunięcia (z omijaniem sąsiadów) po gruncie: kadr y / sin(kąta kamery).
            float skala = model.localScale.x;
            var ruchGruntu = new Vector2(ruch.x, ruch.y / Mathf.Sin(KatKamery * Mathf.Deg2Rad)) / Mathf.Max(1e-4f, skala);
            float u = v > 0.005f ? ruchGruntu.magnitude * skala / dt : 0f;
            float k = PredkoscNaturalna > 0f ? u / PredkoscNaturalna : 0f;
            udzialChodu = Mathf.MoveTowards(udzialChodu, u > 0.005f ? Mathf.Max(Mathf.Min(k, 1f), MinAmplituda) : 0f, dt * 3f);
            // Ponad naturalne tempo: dłuższy krok (do MaxWydluzenia), resztę daje szybsza kadencja.
            wydluzenie = Mathf.MoveTowards(wydluzenie, k > 1f ? Mathf.Clamp(Mathf.Sqrt(k), 1f, MaxWydluzenia) : 1f, dt * 2f);
            if (ruch.sqrMagnitude > 1e-8f && v > 0.005f)
            {
                // Pełne koło: krytycznie tłumiony obrót (bez przeskoku przez 0/360).
                celKierunku = KatKierunku(ruch);
                float roznica = Mathf.DeltaAngle(kierunek, celKierunku);
                kierunek = Mathf.SmoothDampAngle(kierunek, kierunek + roznica, ref predkoscKierunku, 0.22f, krokiWMiejscu ? ObrotWMiejscu : 540f, dt);
            }
            else if (zamiar.sqrMagnitude > 1e-10f)
            {
                // Obrót w miejscu przed ruszeniem (MapaNpc czeka, GotowoscDoMarszu).
                celKierunku = KatKierunku(zamiar);
                kierunek = Mathf.SmoothDampAngle(kierunek, kierunek + Mathf.DeltaAngle(kierunek, celKierunku), ref predkoscKierunku, 0.22f, ObrotWMiejscu, dt);
            }
            else if (powitanie >= 0f)
            {
                celKierunku = celPowitania;
                kierunek = Mathf.SmoothDampAngle(kierunek, celPowitania, ref predkoscKierunku, WygladzeniePowitania, ObrotPowitania, dt);   // półprofilem do gracza
            }
            else
                predkoscKierunku = Mathf.MoveTowards(predkoscKierunku, 0f, 2000f * dt);
            obrot.localRotation = Quaternion.Euler(0, 180f + kierunek, 0);

            // Faza lewej nogi 0…1 (prawa +0,5): podparcie [0, UdzialPodparcia), wymach do końca. Podparta stopa stoi na
            // gruncie (cofa się o drogę korzenia), przenoszona idzie łukiem na pół kroku przed biodro w kierunku twarzy.
            // Na postoju i przy obrocie bez marszu w stronę twarzy — kroki w miejscu.
            float c = udzialChodu;
            bool idzie = u > 0.005f;
            float blad = Mathf.Abs(Mathf.DeltaAngle(kierunek, celKierunku));
            foreach (var st in stopy)
                if (!st.gotowa) { st.p = NaGrunt(pozSpoczynku[st.kosc]); st.h = 0f; st.gotowa = st.podparta = true; }
            float polKroku = Wysieg * dlugoscNogi * c * wydluzenie;
            float drogaCyklu = dlugoscCyklu * Mathf.Max(c, MinAmplituda) * wydluzenie / Mathf.Max(1e-4f, skala);   // j. modelu
            if (krokiWMiejscu && idzie && blad < KatMarszu && stopy[0].podparta && stopy[1].podparta)
            {
                // Do marszu: stopa z przodu dostaje fazę podparcia z położenia (z końcem podparcia będzie pół kroku za
                // biodrem), tylna rusza (wymach skrócony, gdy faza już w nim jest).
                var przod = ruchGruntu.normalized;
                float zL = Vector2.Dot(stopy[0].p - NaGrunt(pozSpoczynku[FootL]), przod);
                float zP = Vector2.Dot(stopy[1].p - NaGrunt(pozSpoczynku[FootR]), przod);
                float podparcie = Mathf.Clamp(UdzialPodparcia - (Mathf.Max(zL, zP) + polKroku) / Mathf.Max(1e-4f, drogaCyklu), 0f, .42f);
                faza = Mathf.Repeat(podparcie - (zL >= zP ? 0f : .5f), 1f);
                krokiWMiejscu = false;
            }
            else if (!krokiWMiejscu && (!idzie || blad > KatKrokowWMiejscu))
            {
                krokiWMiejscu = true;
                foreach (var st in stopy) if (!st.podparta) ZacznijKrok(st);   // wymach kończy się krokiem w miejscu
            }
            if (krokiWMiejscu) KrokiWMiejscu(ruchGruntu, dt);
            else
            {
                faza = Mathf.Repeat(faza + u * dt / Mathf.Max(1e-4f, dlugoscCyklu * Mathf.Max(c, MinAmplituda) * wydluzenie), 1f);
                // Podparta stopa w drugiej połowie podparcia, odsunięta od miejsca pod biodrem o `e`, ma fazę co najmniej
                // B·(pół kroku + e)/krok — po prostej to dokładnie jej faza, na zakręcie faza ją dogania.
                float dogon = 0f;
                for (int i = 0; i < 2; i++)
                {
                    var st = stopy[i];
                    float p = i == 0 ? faza : Mathf.Repeat(faza + .5f, 1f);
                    if (!st.podparta || p < UdzialPodparcia * .5f || p >= UdzialPodparcia) continue;
                    float e = (st.p - NaGrunt(pozSpoczynku[st.kosc])).magnitude;
                    dogon = Mathf.Max(dogon, UdzialPodparcia * (polKroku + e) / (2f * Mathf.Max(1e-4f, polKroku)) - p);
                }
                faza = Mathf.Repeat(faza + Mathf.Min(dogon, KorektaFazy * dt), 1f);
                var cykl = ruchGruntu.normalized * drogaCyklu;
                KrokMarszu(stopy[0], faza, polKroku, ruchGruntu, cykl, c);
                KrokMarszu(stopy[1], Mathf.Repeat(faza + .5f, 1f), polKroku, ruchGruntu, cykl, c);
            }
            return idzie;
        }

        // Model (obrót postaci) ↔ grunt w układzie pochylenia: obrót wokół pionu o 180° + kierunek.
        Vector2 NaGrunt(Vector3 lokalnie) { var w = Quaternion.Euler(0, 180f + kierunek, 0) * lokalnie; return new Vector2(w.x, w.z); }
        Vector3 ZGruntu(Vector2 g) => Quaternion.Euler(0, -(180f + kierunek), 0) * new Vector3(g.x, 0f, g.y);

        // Stopa w marszu w tej klatce (p: faza tej nogi). `cykl`: droga korzenia po gruncie w pełnym cyklu kroku
        // (j. modelu, w kierunku ruchu).
        void KrokMarszu(Stopa st, float p, float polKroku, Vector2 ruchGruntu, Vector2 cykl, float c)
        {
            if (p < UdzialPodparcia)
            {
                st.p -= ruchGruntu;   // stoi na ziemi tam, gdzie postawił ją wymach: korzeń odjeżdża
                st.podparta = true;
                st.h = 0f;
                return;
            }
            float t = (p - UdzialPodparcia) / (1f - UdzialPodparcia);
            if (st.podparta) { st.pOderwania = st.p; st.t0 = t; st.podparta = false; st.oderwania++; }
            st.pOderwania -= ruchGruntu;   // punkt oderwania zostaje na ziemi: stopa rusza bez szarpnięcia
            float w = Mathf.Clamp01((t - st.t0) / Mathf.Max(1e-4f, 1f - st.t0));
            float e = w * w * (3f - 2f * w);
            // Cel: pół kroku przed biodrem w chwili przyziemienia, czyli teraz dalej o drogę korzenia do końca wymachu;
            // stopa siada bez prędkości względem ziemi.
            var ladowanie = NaGrunt(pozSpoczynku[st.kosc] + new Vector3(0f, 0f, polKroku)) + cykl * (1f - p);
            st.p = Vector2.Lerp(st.pOderwania, ladowanie, e);
            st.h = Mathf.Sin(w * Mathf.PI) * c;
            OminPodparta(st);
        }

        void OminPodparta(Stopa st)
        {
            var druga = st == stopy[0] ? stopy[1] : stopy[0];
            float strona = pozSpoczynku[st.kosc].x - pozSpoczynku[druga.kosc].x;
            if (Mathf.Abs(strona) < 1e-4f) return;
            var l = ZGruntu(st.p);
            float o = ZGruntu(druga.p).x;
            if ((l.x - o) / strona >= RozstawOminiecia) return;
            l.x = o + RozstawOminiecia * strona;
            st.p = NaGrunt(l);
        }

        // Kroki w miejscu: podparte stoją, a jedna stopa naraz przestawia się pod biodro (tam, gdzie będzie ono pod koniec
        // kroku), gdy odjechała od tego miejsca o więcej niż próg.
        void KrokiWMiejscu(Vector2 ruchGruntu, float dt)
        {
            var naSekunde = ruchGruntu / dt;
            Stopa krokuje = null;
            foreach (var st in stopy)
            {
                if (!st.podparta) { krokuje = st; continue; }
                st.p -= ruchGruntu;
                st.h = 0f;
            }
            if (krokuje == null)
            {
                // Na zmianę: najpierw stopa, która nie szła ostatnio, jeśli odjechała ponad próg; inaczej ta sama.
                float prog = ProgKrokuWMiejscu * dlugoscNogi;
                var druga = ostatniKrok == stopy[0] ? stopy[1] : stopy[0];
                if ((MiejsceStopy(druga, naSekunde, 1f) - druga.p).magnitude > prog) krokuje = druga;
                else if ((MiejsceStopy(ostatniKrok ?? stopy[1], naSekunde, 1f) - (ostatniKrok ?? stopy[1]).p).magnitude > prog) krokuje = ostatniKrok ?? stopy[1];
                if (krokuje == null) return;
                krokuje.h = 0f;
                ZacznijKrok(krokuje);
                ostatniKrok = krokuje;
            }
            krokuje.krok = Mathf.Min(1f, krokuje.krok + dt / CzasKrokuWMiejscu);
            krokuje.pOderwania -= ruchGruntu;
            float e = krokuje.krok * krokuje.krok * (3f - 2f * krokuje.krok);
            krokuje.p = Vector2.Lerp(krokuje.pOderwania, MiejsceStopy(krokuje, naSekunde, 1f - krokuje.krok), e);
            krokuje.h = krokuje.hOderwania * (1f - e) + Mathf.Sin(krokuje.krok * Mathf.PI) * WysokoscKrokuWMiejscu;
            OminPodparta(krokuje);
            if (krokuje.krok >= 1f) { krokuje.podparta = true; krokuje.h = 0f; }
        }

        // Miejsce stopy za `zaIle` kroku w miejscu: pod biodrem obróconym dalej w stronę celu, a w ruchu (korzeń z
        // prędkością `naSekunde`) pół kroku przed nim — w podparciu przejdzie pod biodrem na drugą stronę.
        Vector2 MiejsceStopy(Stopa st, Vector2 naSekunde, float zaIle)
        {
            float t = zaIle * CzasKrokuWMiejscu, zostalo = Mathf.Abs(Mathf.DeltaAngle(kierunek, celKierunku));
            float kat = 180f + kierunek + Mathf.Clamp(predkoscKierunku * t, -zostalo, zostalo);
            var w = Quaternion.Euler(0, kat, 0) * pozSpoczynku[st.kosc];
            return new Vector2(w.x, w.z) + naSekunde * (t + .5f * CzasKrokuWMiejscu);
        }

        // Krok w miejscu od bieżącego położenia i uniesienia stopy.
        static void ZacznijKrok(Stopa st)
        {
            st.pOderwania = st.p; st.hOderwania = st.h; st.krok = 0f; st.podparta = false; st.oderwania++;
        }

        // Opad bioder, przy którym prosta noga sięga podpartej stopy odsuniętej w poziomie od stawu biodrowego.
        float OpadBioder(Stopa st, int kUdo)
        {
            if (!st.podparta) return 0f;
            var l = ZGruntu(st.p) - pozSpoczynku[kUdo];
            float poziomo2 = l.x * l.x + l.z * l.z;
            return dlugoscNogi - Mathf.Sqrt(Mathf.Max(0f, dlugoscNogi * dlugoscNogi - poziomo2));
        }

        // IK nogi: kostka w punkcie gruntu (+ uniesienie) przy biodrach obniżonych o opad. Udo odwodzi się w bok (oś
        // przód) i zgina w przód, kolano zgina się do przodu, stopa zostaje pozioma i zwrócona jak biodra.
        // Zwraca zgięcie biodra (stopnie, + do przodu).
        float NogaIK(int kUdo, int kPodudzie, int kStopa, Vector2 grunt, float uniesienie, float opad)
        {
            var cel = ZGruntu(grunt);
            cel.y = pozSpoczynku[kStopa].y + uniesienie * Uniesienie * dlugoscNogi;
            var d = cel - (pozSpoczynku[kUdo] - new Vector3(0f, opad, 0f));
            float odwiedzenie = Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg;
            float wPionie = Mathf.Sqrt(d.x * d.x + d.y * d.y);
            float r = Mathf.Clamp(Mathf.Sqrt(d.z * d.z + wPionie * wPionie), Mathf.Abs(udo - podudzie) + 1e-4f, udo + podudzie - 1e-5f);
            float katKolana = 180f - Mathf.Acos(Mathf.Clamp((udo * udo + podudzie * podudzie - r * r) / (2f * udo * podudzie), -1f, 1f)) * Mathf.Rad2Deg;
            float alfa = Mathf.Acos(Mathf.Clamp((udo * udo + r * r - podudzie * podudzie) / (2f * udo * r), -1f, 1f)) * Mathf.Rad2Deg;
            float katBiodra = Mathf.Atan2(d.z, wPionie) * Mathf.Rad2Deg + alfa;
            var qUdo = Quaternion.AngleAxis(odwiedzenie, Vector3.forward) * Quaternion.Euler(-katBiodra, 0f, 0f);
            var qKolano = Quaternion.Euler(katKolana, 0f, 0f);
            kosci[kUdo].localRotation = qUdo;
            kosci[kPodudzie].localRotation = qKolano;
            kosci[kStopa].localRotation = Quaternion.Inverse(qUdo * qKolano);
            return katBiodra;
        }

        // Kontrola poślizgu: przesuw podpartej stopy w kadrze od przyziemienia, liczony w każdym podparciu w marszu (po
        // prostej, na zakręcie, w krokach w miejscu) — stopa ma stać w miejscu co do błędu klatki.
        void Kontroluj(Stopa st, int kosc, bool idzie)
        {
            Vector3 p = kosci[kosc].position;
            if (st.oderwania != st.widzianeOderwania)
            {
                // W długiej klatce stopa mogła się oderwać i znów stanąć: to już następne podparcie.
                st.widzianeOderwania = st.oderwania;
                if (st.liczona && st.czysta) ZaliczPodparcie(st);
                st.liczona = false;
            }
            if (st.podparta && !st.liczona) { st.start = p; st.czysta = idzie; st.poslizg = 0f; st.czasPodparcia = czas; st.opis = null; }
            else if (st.podparta)
            {
                st.czysta &= idzie;
                float d = ((Vector2)(p - st.start)).magnitude;
                if (d > st.poslizg)
                {
                    st.poslizg = d;
                    if (d > PoslizgStopy && d > DlugoscPodparcia * .01f) st.opis = OpisStopy(st, kosc);
                }
            }
            else if (st.liczona && st.czysta) ZaliczPodparcie(st);
            st.liczona = st.podparta && idzie;
        }

        void ZaliczPodparcie(Stopa st)
        {
            if (st.poslizg > PoslizgStopy) { PoslizgStopy = st.poslizg; OpisPoslizgu = st.opis ?? ""; }
            CzystePodparcia++;
        }

        // Do raportu odbioru: stan nóg w klatce największego przesuwu podpartej stopy (odległość od stawu biodrowego
        // w poziomie > 1 nogi = stopa poza zasięgiem).
        string OpisStopy(Stopa st, int kosc)
        {
            var l = ZGruntu(st.p) - pozSpoczynku[kosc == FootL ? UpperLegL : UpperLegR];
            float poziomo = Mathf.Sqrt(l.x * l.x + l.z * l.z) / Mathf.Max(1e-4f, dlugoscNogi);
            return $"{(kosc == FootL ? "lewa" : "prawa")} stopa po {czas:F1} s, klatka {ostatnieDt * 1000f:F0} ms ({ostatniePodkroki} podkr.), "
                + $"v {ostatnieV:F3}, {(krokiWMiejscu ? "kroki w miejscu" : "marsz")}, c {udzialChodu:F2}, faza {faza:F2}, "
                + $"od kierunku celu {Mathf.DeltaAngle(kierunek, celKierunku):F0}°, obrót {predkoscKierunku:F0}°/s, "
                + $"stopa od biodra {poziomo:F2} nogi, podparcie od {czas - st.czasPodparcia:F2} s";
        }

        // Granice tego, co widać w kadrze: wierzchołki skóry w bieżącej pozie (to samo skinowanie co karta graficzna).
        // Renderer.bounds skóry Unity liczy z pudełek kości, a te w pochyleniu i obrocie są o 10–20% za wysokie.
        public Bounds GraniceBryly()
        {
            if (wierzcholkiModelu == null) return new Bounds(transform.position, Vector3.zero);
            var mac = new Matrix4x4[kosci.Length];
            for (int i = 0; i < kosci.Length; i++) mac[i] = kosci[i].localToWorldMatrix * bindpose[i];
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            for (int i = 0; i < wierzcholkiModelu.Length; i++)
            {
                var w = wagiSkory[i]; var v = wierzcholkiModelu[i];
                var p = mac[w.boneIndex0].MultiplyPoint3x4(v) * w.weight0 + mac[w.boneIndex1].MultiplyPoint3x4(v) * w.weight1
                      + mac[w.boneIndex2].MultiplyPoint3x4(v) * w.weight2 + mac[w.boneIndex3].MultiplyPoint3x4(v) * w.weight3;
                min = Vector3.Min(min, p); max = Vector3.Max(max, p);
            }
            var b = new Bounds();
            b.SetMinMax(min, max);
            return b;
        }

        // Czynność nakładana na pozę postoju; wejście i wyjście 0,4 s, przerywa ją marsz albo powitanie.
        void Czynnosci(float dt)
        {
            czynnosc += dt;
            if (czynnosc >= CzasCzynnosci || udzialChodu > 0.05f || powitanie >= 0f) { czynnosc = -1f; return; }
            float w = Mathf.Clamp01(Mathf.Min(czynnosc, CzasCzynnosci - czynnosc) / 0.4f);
            w = w * w * (3f - 2f * w);
            float t = czynnosc;
            switch (id)
            {
                case "halina":   // pochyla się i podlewa: obie ręce przed sobą, delikatne przechylanie „konewki”
                    Dodaj(Spine, new Vector3(14f * w, 0, 0));
                    Dodaj(Head, new Vector3(10f * w, 0, 0));
                    Dodaj(UpperArmL, new Vector3(-55f * w, 0, -10f * w));
                    Dodaj(UpperArmR, new Vector3(-55f * w + Mathf.Sin(t * 2.2f) * 6f * w, 0, 10f * w));
                    break;
                case "basia":    // układa bukiet: dłonie przed piersią, naprzemienne ruchy przedramion
                    Dodaj(Head, new Vector3(12f * w, 0, 0));
                    Dodaj(UpperArmL, new Vector3(-40f * w, 0, -15f * w));
                    Dodaj(UpperArmR, new Vector3(-40f * w, 0, 15f * w));
                    Dodaj(LowerArmL, new Vector3(-35f * w + Mathf.Sin(t * 5f) * 10f * w, 0, 0));
                    Dodaj(LowerArmR, new Vector3(-35f * w + Mathf.Sin(t * 5f + 2f) * 10f * w, 0, 0));
                    break;
                default:         // Zdzisław: dłoń nad oczami, powolne rozglądanie się
                    Dodaj(UpperArmR, new Vector3(-30f * w, 0, 95f * w));
                    Dodaj(LowerArmR, new Vector3(-70f * w, 0, 0));
                    Dodaj(Head, new Vector3(-6f * w, Mathf.Sin(t * 0.9f) * 25f * w, 0));
                    break;
            }
        }

        void Dodaj(int kosc, Vector3 euler) => kosci[kosc].localRotation *= Quaternion.Euler(euler);

        void Reka(int strona, int ramie, int przedramie, float wahniecie, float opuszczenie, float machanie = 0f)
        {
            float znak = strona == 0 ? -1f : 1f;                  // lewa ręka (+x) opuszczana obrotem −z, prawa +z
            float opusc = rozlozenieRak[strona] * 0.65f * opuszczenie;
            float unies = machanie * (rozlozenieRak[strona] * 0.65f + 125f);
            var q = Quaternion.Euler(-wahniecie, 0, 0) * Quaternion.Euler(0, 0, znak * (opusc - unies));
            kosci[ramie].localRotation = q;
            float fala = machanie > 0f ? Mathf.Sin(czas * 11f) * 25f * machanie : 0f;
            kosci[przedramie].localRotation = Quaternion.Euler(-8f * Mathf.Abs(wahniecie) / 20f, 0, znak * fala);
        }
    }
}
