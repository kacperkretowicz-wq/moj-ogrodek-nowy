using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;

namespace Ember.Mapa
{
    // Jedna rozgrzana siatka zastepuje maksymalnie szesc sprite'ow rabaty tylko
    // podczas przejscia/bliku. Dwie fazy sa probkowane w jednym draw call.
    // Nie zmienia sprite, enabled, materialu ani transformacji zrodlowych roslin.
    public sealed class MapaPrzenikanie : IDisposable
    {
        public const float Czas = 0.34f;
        const int Pojemnosc = 6;
        readonly SpriteRenderer[] zrodla;
        readonly bool[] ukryte = new bool[Pojemnosc];
        readonly int[] kolejnosc = new int[Pojemnosc];
        readonly Vector3[] wierzcholki = new Vector3[Pojemnosc * 4];
        readonly Color[] kolory = new Color[Pojemnosc * 4];
        readonly Vector2[] uvNowe = new Vector2[Pojemnosc * 4], uvStare = new Vector2[Pojemnosc * 4];
        readonly Vector2[] maskaNowa = new Vector2[Pojemnosc * 4], maskaStara = new Vector2[Pojemnosc * 4];
        readonly Vector2[] narozniki = new Vector2[4];
        readonly MaterialPropertyBlock parametry = new MaterialPropertyBlock();
        readonly GameObject korzen;
        readonly Mesh siatka;
        readonly MeshRenderer obraz;
        readonly Material material;
        Sprite nowa;
        float wiek = 1f;
        bool wzrost;
        public bool Trwa => obraz && obraz.enabled;
        public bool WzrostTrwa => Trwa && wzrost;
        public float Przejscie => WzrostTrwa ? Mathf.Clamp01(wiek / Czas) : 1f;
        public float SilaBliku { get; private set; }
        public MeshRenderer Obraz => obraz;
        public int LiczbaPrzejsc { get; private set; }
        public enum Odmowa { BrakShadera, Pojemnosc, NieprawidlowySprite, AtlasTight, NiezgodneZrodla }
        readonly int[] odmowy = new int[5];
        public int LiczbaOdmow { get; private set; }
        public string PowodOdmowy { get; private set; } = "";
        public int LiczbaOdmowDla(Odmowa powod) => odmowy[(int)powod];
        bool Odrzuc(Odmowa powod, string opis) { odmowy[(int)powod]++; LiczbaOdmow++; PowodOdmowy = opis; return false; }
        static readonly int StaraId = Shader.PropertyToID("_PreviousTex"), NowaId = Shader.PropertyToID("_MainTex");
        static readonly int PrzejscieId = Shader.PropertyToID("_Blend"), BlikId = Shader.PropertyToID("_Glint");
        static readonly int BlikPozycjaId = Shader.PropertyToID("_GlintPosition");

        struct Wyglad
        {
            public Rect granice;
            public Vector2 u, v, poczatek;
            public Vector2 Uv(Vector2 p) => poczatek + u * p.x + v * p.y;
            public Vector2 Maska(Vector2 p) => new Vector2((p.x - granice.xMin) / granice.width, (p.y - granice.yMin) / granice.height);
        }

        public MapaPrzenikanie(Transform rodzic, SpriteRenderer[] rosliny)
        {
            zrodla = rosliny;
            if (!rodzic || rosliny == null || rosliny.Length == 0 || rosliny.Length > Pojemnosc) { Odrzuc(Odmowa.Pojemnosc, "Pojemnosc siatki: 1-6 roslin"); return; }
            var shader = Resources.Load<Shader>("MapaPrzenikanie");
            if (!shader || !shader.isSupported) { Odrzuc(Odmowa.BrakShadera, "Shader niedostepny lub nieobslugiwany"); return; }
            material = new Material(shader) { name = "Przenikanie faz rabaty", hideFlags = HideFlags.DontSave };
            korzen = new GameObject("Przenikanie faz roslin", typeof(MeshFilter), typeof(MeshRenderer));
            korzen.transform.SetParent(rodzic, false);
            korzen.layer = rodzic.gameObject.layer;
            siatka = new Mesh { name = "Szesc roslin podczas przenikania", hideFlags = HideFlags.DontSave };
            siatka.MarkDynamic();
            var indeksy = new int[rosliny.Length * 6];
            for (int i = 0; i < rosliny.Length; i++)
            {
                int n = i * 4, t = i * 6;
                indeksy[t] = n; indeksy[t + 1] = n + 1; indeksy[t + 2] = n + 2;
                indeksy[t + 3] = n; indeksy[t + 4] = n + 2; indeksy[t + 5] = n + 3;
            }
            siatka.vertices = wierzcholki;
            siatka.triangles = indeksy;
            korzen.GetComponent<MeshFilter>().sharedMesh = siatka;
            obraz = korzen.GetComponent<MeshRenderer>();
            obraz.sharedMaterial = material;
            obraz.shadowCastingMode = ShadowCastingMode.Off;
            obraz.receiveShadows = false;
            obraz.lightProbeUsage = LightProbeUsage.Off;
            obraz.reflectionProbeUsage = ReflectionProbeUsage.Off;
            obraz.enabled = false;
        }

        // Czyta natywne widoki danych Sprite: bez sprite.vertices/uv, ktore kopiuja
        // tablice przy kazdej zmianie. Afiniczne UV zachowuje atlasowy rect i obrot.
        // Kolejne GetVertexAttribute na tym samym Sprite moze zwolnic uchwyt poprzedniego
        // widoku (ObjectDisposedException w EditMode na ebdb82e), wiec pozycje sa w pelni
        // odczytane przed pobraniem UV, a po nim czytamy juz tylko widok UV.
        static bool Odczytaj(Sprite s, out Wyglad wynik)
        {
            wynik = default;
            if (!s || !s.texture || s.packed && s.packingMode == SpritePackingMode.Tight) return false;
            var punkty = s.GetVertexAttribute<Vector3>(VertexAttribute.Position);
            int liczba = punkty.Length;
            if (liczba < 3) return false;
            Vector2 p0 = punkty[0], p1 = default, p2 = default;
            int j = -1, k = -1;
            Vector2 min = p0, max = p0;
            for (int i = 1; i < liczba; i++)
            {
                Vector2 p = punkty[i]; min = Vector2.Min(min, p); max = Vector2.Max(max, p);
                if (j < 0 && (p - p0).sqrMagnitude > 0.00000001f) { j = i; p1 = p; }
                if (j >= 0 && Mathf.Abs((p1.x - p0.x) * (p.y - p0.y) - (p1.y - p0.y) * (p.x - p0.x)) > 0.00000001f) { k = i; p2 = p; }
            }
            if (j < 0 || k < 0 || max.x - min.x < 0.00001f || max.y - min.y < 0.00001f) return false;
            var uv = s.GetVertexAttribute<Vector2>(VertexAttribute.TexCoord0);
            if (uv.Length != liczba) return false;
            Vector2 uv0 = uv[0], uvJ = uv[j], uvK = uv[k];
            var a = p1 - p0; var b = p2 - p0;
            float det = a.x * b.y - a.y * b.x;
            var ua = uvJ - uv0; var ub = uvK - uv0;
            wynik.u = (ua * b.y - ub * a.y) / det;
            wynik.v = (ub * a.x - ua * b.x) / det;
            wynik.poczatek = uv0 - wynik.u * p0.x - wynik.v * p0.y;
            wynik.granice = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return true;
        }

        bool Przygotuj(Sprite stara, Sprite nastepna, bool czyWzrost)
        {
            Anuluj();
            if (!obraz) return Odrzuc(Odmowa.BrakShadera, "Siatka nie zostala rozgrzana");
            if (stara && stara.packed && stara.packingMode == SpritePackingMode.Tight || nastepna && nastepna.packed && nastepna.packingMode == SpritePackingMode.Tight)
                return Odrzuc(Odmowa.AtlasTight, "Atlas Tight wymaga maski wielokata");
            if (!Odczytaj(stara, out var a) || !Odczytaj(nastepna, out var b))
                return Odrzuc(Odmowa.NieprawidlowySprite, "Brak sprite lub niepoprawna geometria/UV");
            int warstwa = 0;
            for (int i = 0; i < zrodla.Length; i++)
            {
                var r = zrodla[i];
                if (!r || !r.enabled || !r.gameObject.activeInHierarchy || r.sprite != nastepna || r.drawMode != SpriteDrawMode.Simple)
                    return Odrzuc(Odmowa.NiezgodneZrodla, "Rozne fazy lub nieaktywne zrodlo");
                if (i == 0) warstwa = r.sortingLayerID;
                else if (r.sortingLayerID != warstwa) return Odrzuc(Odmowa.NiezgodneZrodla, "Rozne warstwy sortowania");
                kolejnosc[i] = i;
            }
            // Zapis quad'ow jest w tej samej kolejnosci tyl->przod co zrodla.
            for (int i = 1; i < zrodla.Length; i++)
            {
                int x = kolejnosc[i], j = i - 1;
                while (j >= 0 && zrodla[kolejnosc[j]].sortingOrder > zrodla[x].sortingOrder)
                { kolejnosc[j + 1] = kolejnosc[j]; j--; }
                kolejnosc[j + 1] = x;
            }
            obraz.sortingLayerID = warstwa;
            obraz.sortingOrder = zrodla[kolejnosc[0]].sortingOrder;
            float xmin = Mathf.Min(a.granice.xMin, b.granice.xMin), xmax = Mathf.Max(a.granice.xMax, b.granice.xMax);
            float ymin = Mathf.Min(a.granice.yMin, b.granice.yMin), ymax = Mathf.Max(a.granice.yMax, b.granice.yMax);
            narozniki[0] = new Vector2(xmin, ymin); narozniki[1] = new Vector2(xmax, ymin);
            narozniki[2] = new Vector2(xmax, ymax); narozniki[3] = new Vector2(xmin, ymax);
            for (int i = 0; i < zrodla.Length; i++)
                for (int k = 0; k < 4; k++)
                {
                    int n = i * 4 + k; var p = narozniki[k];
                    uvNowe[n] = b.Uv(p); uvStare[n] = a.Uv(p);
                    maskaNowa[n] = b.Maska(p); maskaStara[n] = a.Maska(p);
                }
            siatka.SetUVs(0, uvNowe); siatka.SetUVs(1, uvStare);
            siatka.SetUVs(2, maskaNowa); siatka.SetUVs(3, maskaStara);
            parametry.SetTexture(NowaId, nastepna.texture); parametry.SetTexture(StaraId, stara.texture);
            nowa = nastepna; wzrost = czyWzrost; wiek = 0f;
            for (int i = 0; i < zrodla.Length; i++) { ukryte[i] = zrodla[i].forceRenderingOff; zrodla[i].forceRenderingOff = true; }
            obraz.enabled = true;
            Zastosuj(0f, 0f);
            return true;
        }

        public bool Zacznij(Sprite stara, Sprite nastepna)
        {
            if (!Przygotuj(stara, nastepna, true)) return false;
            LiczbaPrzejsc++;
            return true;
        }

        public void PokazBlik(Sprite sprite, float sila, float pozycja)
        {
            if (WzrostTrwa) return;
            if (sila <= 0f) { if (Trwa) Anuluj(); return; }
            if (!Trwa && !Przygotuj(sprite, sprite, false)) return;
            Zastosuj(sila, pozycja);
        }

        public void Krok(float dt)
        {
            if (!Trwa) return;
            for (int i = 0; i < zrodla.Length; i++)
                if (!zrodla[i] || !zrodla[i].enabled || !zrodla[i].gameObject.activeInHierarchy || zrodla[i].sprite != nowa) { Anuluj(); return; }
            if (wzrost)
            {
                wiek += Mathf.Max(0f, dt);
                if (wiek >= Czas) { Anuluj(); return; }
            }
            Zastosuj(SilaBliku, 0f, false);
        }

        void Zastosuj(float blik, float pozycja, bool ustawBlik = true)
        {
            if (ustawBlik) { SilaBliku = blik; parametry.SetFloat(BlikId, blik); parametry.SetFloat(BlikPozycjaId, pozycja); }
            parametry.SetFloat(PrzejscieId, wzrost ? Mathf.SmoothStep(0f, 1f, Przejscie) : 1f);
            obraz.SetPropertyBlock(parametry);
            var odwrotna = korzen.transform.worldToLocalMatrix;
            for (int i = 0; i < zrodla.Length; i++)
            {
                var r = zrodla[kolejnosc[i]];
                var macierz = odwrotna * r.transform.localToWorldMatrix;
                for (int k = 0; k < 4; k++)
                {
                    var p = narozniki[k]; if (r.flipX) p.x = -p.x; if (r.flipY) p.y = -p.y;
                    int n = i * 4 + k;
                    wierzcholki[n] = macierz.MultiplyPoint3x4(p); kolory[n] = r.color;
                }
            }
            siatka.SetVertices(wierzcholki); siatka.SetColors(kolory); siatka.RecalculateBounds();
        }

        public void Anuluj()
        {
            if (Trwa)
                for (int i = 0; i < zrodla.Length; i++) if (zrodla[i]) zrodla[i].forceRenderingOff = ukryte[i];
            if (obraz) obraz.enabled = false;
            wiek = Czas; wzrost = false; nowa = null; SilaBliku = 0f;
        }

        static void Usun(UnityEngine.Object o) { if (!o) return; if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }
        public void Dispose() { Anuluj(); Usun(korzen); Usun(siatka); Usun(material); }
    }
}
