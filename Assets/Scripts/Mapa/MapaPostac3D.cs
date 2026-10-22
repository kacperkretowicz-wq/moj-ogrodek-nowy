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
        float dlugoscCyklu = 0.2f, faza, udzialChodu, kierunek, predkoscKierunku, powitanie = -1f, czas, glowaCel, glowa, celPowitania;
        float czynnosc = -1f;
        string id;

        public float Wysokosc { get; private set; }
        public float PredkoscNaturalna { get; private set; }
        public float KatLewejNogi { get; private set; }
        public float KatPrawejNogi { get; private set; }
        public float Kierunek => kierunek;           // stopnie; 0 = przodem do kamery, ±180 = tyłem
        public int LiczbaKosci => kosci?.Length ?? 0;
        public Renderer Obraz => skora;
        public bool Wita => powitanie >= 0f;
        // Obraca się, gdy kąt zmienia się szybciej niż 20°/s (koniec obrotu = spokojna poza).
        public bool Obraca => Mathf.Abs(predkoscKierunku) > 20f;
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
            var wagi = new BoneWeight[nv];
            for (int i = 0; i < nv; i++)
                wagi[i] = new BoneWeight { boneIndex0 = ki[i * 4], weight0 = kw[i * 4], boneIndex1 = ki[i * 4 + 1], weight1 = kw[i * 4 + 1],
                    boneIndex2 = ki[i * 4 + 2], weight2 = kw[i * 4 + 2], boneIndex3 = ki[i * 4 + 3], weight3 = kw[i * 4 + 3] };
            var mesh = new Mesh { name = "Postać 3D" };
            mesh.SetVertices(wierzcholki); mesh.SetNormals(normalne); mesh.SetColors(wagiWidokow);
            for (int k = 0; k < 4; k++) mesh.SetUVs(k, uv[k]);
            mesh.SetTriangles(tri, 0);
            mesh.boneWeights = wagi; mesh.bindposes = bind;
            mesh.RecalculateBounds();
            skora = model.gameObject.AddComponent<SkinnedMeshRenderer>();
            skora.sharedMesh = mesh; skora.bones = kosci; skora.rootBone = kosci[Hips];
            skora.sharedMaterial = material;
            skora.updateWhenOffscreen = true;
            skora.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; skora.receiveShadows = false;

            // Skala: wysokość w kadrze po pochyleniu = wysokosc (rzut wierzchołków na oś y kamery).
            var rzut = Quaternion.Euler(-KatKamery, 180f, 0);
            float min = float.MaxValue, max = float.MinValue;
            foreach (var w in wierzcholki) { float y = (rzut * w).y; min = Mathf.Min(min, y); max = Mathf.Max(max, y); }
            float skala = wysokosc / Mathf.Max(0.01f, max - min);
            model.localScale = Vector3.one * skala;
            Wysokosc = wysokosc;
            float noga = (pozSpoczynku[UpperLegL].y + pozSpoczynku[UpperLegR].y) * .5f * skala;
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
            if (!model) return;
            Animuj(0f, Vector2.zero, 1e-4f);
            KatLewejNogi = KatPrawejNogi = 0f;
        }

        // Krok animacji: prędkość (j/s), kierunek marszu w kadrze (może być zerowy na postoju).
        public void Animuj(float v, Vector2 ruch, float dt)
        {
            if (!model || dt <= 0f) return;
            czas += dt;
            float k = PredkoscNaturalna > 0f ? Mathf.Clamp01(v / PredkoscNaturalna) : 0f;
            udzialChodu = Mathf.MoveTowards(udzialChodu, k, dt * 4f);
            if (ruch.sqrMagnitude > 1e-8f && v > 0.005f)
            {
                // Pełne koło: krytycznie tłumiony obrót (bez przeskoku przez 0/360).
                float cel = KatKierunku(ruch);
                float roznica = Mathf.DeltaAngle(kierunek, cel);
                kierunek = Mathf.SmoothDampAngle(kierunek, kierunek + roznica, ref predkoscKierunku, 0.22f, 540f, dt);
            }
            else if (powitanie >= 0f)
                kierunek = Mathf.SmoothDampAngle(kierunek, celPowitania, ref predkoscKierunku, 0.18f, 720f, dt);   // półprofilem do gracza
            else
                predkoscKierunku = Mathf.MoveTowards(predkoscKierunku, 0f, 2000f * dt);
            obrot.localRotation = Quaternion.Euler(0, 180f + kierunek, 0);
            faza = Mathf.Repeat(faza + Mathf.PI * 2f * v * dt / Mathf.Max(0.001f, dlugoscCyklu), Mathf.PI * 2f);

            float c = udzialChodu;
            float sin = Mathf.Sin(faza), cos = Mathf.Cos(faza);
            float wahniecie = Mathf.Asin(Wysieg) * Mathf.Rad2Deg * c;        // ~22° przy pełnym kroku
            KatLewejNogi = sin * wahniecie;
            KatPrawejNogi = -sin * wahniecie;
            // Nogi: biodro w przód/tył, kolano zgina się w fazie przenoszenia (stopa w powietrzu), stopa poziomo.
            Noga(UpperLegL, LowerLegL, FootL, KatLewejNogi, Mathf.Max(0f, cos) * 38f * c);
            Noga(UpperLegR, LowerLegR, FootR, KatPrawejNogi, Mathf.Max(0f, -cos) * 38f * c);
            // Tułów: odwrócone wahadło (najwyżej w pół kroku), lekki skręt i przechył; oddech w klatce.
            float bob = (Mathf.Abs(cos) - 0.5f) * 0.018f * c;
            kosci[Hips].localPosition = pozSpoczynku[Hips] + new Vector3(0, bob, 0);
            kosci[Hips].localRotation = Quaternion.Euler(0, -sin * 5f * c, sin * 2.5f * c);
            kosci[Spine].localRotation = Quaternion.Euler(3f * c, sin * 7f * c, 0);
            float oddech = Mathf.Sin(czas * 1.7f) * (1f - c);
            kosci[Chest].localRotation = Quaternion.Euler(oddech * 1.2f, 0, 0);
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

        void Noga(int udo, int podudzie, int stopa, float katBiodra, float katKolana)
        {
            kosci[udo].localRotation = Quaternion.Euler(-katBiodra, 0, 0);
            kosci[podudzie].localRotation = Quaternion.Euler(katKolana, 0, 0);
            kosci[stopa].localRotation = Quaternion.Euler(katBiodra - katKolana, 0, 0);
        }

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
