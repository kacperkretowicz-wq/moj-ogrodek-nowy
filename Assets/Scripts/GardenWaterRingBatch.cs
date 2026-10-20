using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Kręgi i krople wody na ziemi: każdy odprysk ma własny LineRenderer i dwa SpriteRenderery, a osobne
// renderery nie łączą się w jeden draw call. Przy ~8 jednoczesnych kontaktach podlewania to kilkanaście
// draw calls ponad spoczynek (attribution v2: ogród 85 vs 76, limit 79; PM 5ae2c94: aktywne efekty 80).
// Ta klasa składa geometrię aktywnych kręgów i kropel o tej samej warstwie/order/materiale/teksturze
// w ogrzane siatki (kręgi na order, krople na order+1, jak dotąd) i wyłącza tylko ich własne rysowanie
// (forceRenderingOff). Czas, promień, trajektorie, kolor, szerokość, skala i liczba punktów zostają
// w GardenWaterSplash bez zmian.
public sealed class GardenWaterRingBatch : System.IDisposable
{
    public const int Grupy = 8;
    const int MaksPunktow = 32;
    sealed class Grupa
    {
        public GameObject obiekt; public Mesh siatka; public MeshRenderer obraz;
        public int warstwa, order, elementy; public bool zajeta;
        public Material zrodlo; public Texture tekstura;
        public readonly List<Vector3> pozycje = new List<Vector3>(512);
        public readonly List<Color> kolory = new List<Color>(512);
        public readonly List<Vector2> uv = new List<Vector2>(512);
        public readonly List<int> trojkaty = new List<int>(1536);
    }
    sealed class Ksztalt { public Vector2[] v, uv; public ushort[] t; }
    readonly Grupa[] grupy = new Grupa[Grupy];
    readonly Vector3[] punkty = new Vector3[MaksPunktow];
    readonly Dictionary<Sprite, Ksztalt> ksztalty = new Dictionary<Sprite, Ksztalt>();
    readonly Dictionary<(Material, Texture), Material> materialy = new Dictionary<(Material, Texture), Material>();
    readonly Transform rodzic;
    public int AktywneGrupy { get; private set; }
    public int ZlaczoneKregi { get; private set; }
    public int ZlaczoneKrople { get; private set; }
    public int KregiPozaGrupami { get; private set; }

    public GardenWaterRingBatch(Transform rodzic, int pojemnoscKregow)
    {
        this.rodzic = rodzic;
    }

    public MeshRenderer ObrazGrupy(int i) => grupy[i] != null ? grupy[i].obraz : null;

    // Wywoływane w LateUpdate, po Update wszystkich odprysków z puli.
    public void Zbierz(GardenWaterSplash[] pula)
    {
        foreach (var g in grupy)
            if (g != null) { g.zajeta = false; g.elementy = 0; g.pozycje.Clear(); g.kolory.Clear(); g.uv.Clear(); g.trojkaty.Clear(); }
        ZlaczoneKregi = 0; ZlaczoneKrople = 0; KregiPozaGrupami = 0;
        if (pula != null)
            foreach (var s in pula)
            {
                if (!s) continue;
                bool aktywny = s.gameObject.activeInHierarchy;
                var ring = s.ring;
                if (ring)
                {
                    int n = ring.positionCount;
                    var g = aktywny && ring.enabled && n >= 3 && n <= MaksPunktow && ring.loop && !ring.useWorldSpace && ring.sharedMaterial
                        ? Znajdz(ring, ring.sharedMaterial, null) : null;
                    if (g != null) { DodajKrag(g, ring, n); ring.forceRenderingOff = true; ZlaczoneKregi++; }
                    else { ring.forceRenderingOff = false; if (aktywny && ring.enabled) KregiPozaGrupami++; }
                }
                if (s.droplets == null) continue;
                foreach (var kropla in s.droplets)
                {
                    if (!kropla) continue;
                    var sprite = kropla.sprite;
                    var g = aktywny && kropla.enabled && kropla.gameObject.activeInHierarchy && sprite && kropla.sharedMaterial
                        && kropla.drawMode == SpriteDrawMode.Simple && !kropla.flipX && !kropla.flipY
                        ? Znajdz(kropla, kropla.sharedMaterial, sprite.texture) : null;
                    if (g != null) { DodajKrople(g, kropla, sprite); kropla.forceRenderingOff = true; ZlaczoneKrople++; }
                    else kropla.forceRenderingOff = false;
                }
            }
        AktywneGrupy = 0;
        foreach (var g in grupy)
        {
            if (g == null) continue;
            if (g.elementy == 0) { g.obraz.enabled = false; continue; }
            g.siatka.Clear();
            g.siatka.SetVertices(g.pozycje);
            g.siatka.SetColors(g.kolory);
            g.siatka.SetUVs(0, g.uv);
            g.siatka.SetTriangles(g.trojkaty, 0, true);
            g.obraz.enabled = true; AktywneGrupy++;
        }
    }

    Grupa Znajdz(Renderer r, Material material, Texture tekstura)
    {
        int warstwa = r.sortingLayerID, order = r.sortingOrder;
        Grupa wolna = null;
        foreach (var g in grupy)
        {
            if (g == null) continue;
            if (g.zajeta && g.warstwa == warstwa && g.order == order && g.zrodlo == material && g.tekstura == tekstura)
            { g.obiekt.layer = r.gameObject.layer; return g; }
            if (!g.zajeta && wolna == null) wolna = g;
        }
        if (wolna == null)
            for (int i = 0; i < grupy.Length; i++)
                if (grupy[i] == null) { wolna = grupy[i] = Utworz(i); break; }
        if (wolna == null) return null;
        wolna.zajeta = true; wolna.warstwa = warstwa; wolna.order = order; wolna.zrodlo = material; wolna.tekstura = tekstura;
        wolna.obraz.sharedMaterial = tekstura ? MaterialZTekstura(material, tekstura) : material;
        wolna.obraz.sortingLayerID = warstwa; wolna.obraz.sortingOrder = order;
        // Mapa przenosi świat ogrodu na ukrytą warstwę; grupa dziedziczy warstwę widocznego źródła.
        wolna.obiekt.layer = r.gameObject.layer;
        return wolna;
    }

    // SpriteRenderer podaje teksturę sprite'a przez własny blok właściwości; siatka potrzebuje jej w materiale.
    Material MaterialZTekstura(Material zrodlo, Texture tekstura)
    {
        if (materialy.TryGetValue((zrodlo, tekstura), out var m) && m) return m;
        m = new Material(zrodlo) { name = zrodlo.name + " · krople wody", hideFlags = HideFlags.DontSave, mainTexture = tekstura };
        materialy[(zrodlo, tekstura)] = m;
        return m;
    }

    Grupa Utworz(int i)
    {
        var g = new Grupa();
        g.obiekt = new GameObject("Woda na ziemi · grupa " + i, typeof(MeshFilter), typeof(MeshRenderer));
        g.obiekt.transform.SetParent(rodzic, false);
        g.siatka = new Mesh { name = "Woda na ziemi " + i, hideFlags = HideFlags.DontSave };
        g.siatka.MarkDynamic();
        g.obiekt.GetComponent<MeshFilter>().sharedMesh = g.siatka;
        g.obraz = g.obiekt.GetComponent<MeshRenderer>();
        g.obraz.shadowCastingMode = ShadowCastingMode.Off; g.obraz.receiveShadows = false;
        g.obraz.lightProbeUsage = LightProbeUsage.Off; g.obraz.reflectionProbeUsage = ReflectionProbeUsage.Off;
        g.obraz.enabled = false;
        return g;
    }

    // Jak LineRenderer: loop, alignment View (kamera 2D wzdłuż Z), bez wierzchołków narożnych/końców.
    // Punkt i dostaje dwa wierzchołki ±szerokość/2 prostopadle do kierunku (p[i+1] - p[i-1]).
    void DodajKrag(Grupa g, LineRenderer ring, int n)
    {
        var doSwiata = ring.transform.localToWorldMatrix;
        for (int i = 0; i < n; i++) punkty[i] = doSwiata.MultiplyPoint3x4(ring.GetPosition(i));
        var odwrotnosc = g.obiekt.transform.worldToLocalMatrix;
        float pol = ring.startWidth * .5f;
        Color kolor = ring.startColor;
        int baza = g.pozycje.Count;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = punkty[i], kierunek = punkty[(i + 1) % n] - punkty[(i + n - 1) % n];
            kierunek.z = 0f;
            Vector3 normalna = kierunek.sqrMagnitude > 1e-12f ? new Vector3(-kierunek.y, kierunek.x, 0f).normalized * pol : Vector3.zero;
            g.pozycje.Add(odwrotnosc.MultiplyPoint3x4(p + normalna));
            g.pozycje.Add(odwrotnosc.MultiplyPoint3x4(p - normalna));
            g.kolory.Add(kolor); g.kolory.Add(kolor);
            float u = (float)i / n;
            g.uv.Add(new Vector2(u, 1f)); g.uv.Add(new Vector2(u, 0f));
            int a = baza + i * 2, b = a + 1, c = baza + (i + 1) % n * 2, d = c + 1;
            g.trojkaty.Add(a); g.trojkaty.Add(c); g.trojkaty.Add(b);
            g.trojkaty.Add(b); g.trojkaty.Add(c); g.trojkaty.Add(d);
        }
        g.elementy++;
    }

    // Oryginalne wierzchołki/UV/trójkąty Sprite (pivot, PPU, atlas) po macierzy Transformu kropli,
    // kolor SpriteRenderer jako kolor wierzchołka — tak jak rysuje go Sprites-Default.
    void DodajKrople(Grupa g, SpriteRenderer kropla, Sprite sprite)
    {
        if (!ksztalty.TryGetValue(sprite, out var k))
            ksztalty[sprite] = k = new Ksztalt { v = sprite.vertices, uv = sprite.uv, t = sprite.triangles };
        var macierz = g.obiekt.transform.worldToLocalMatrix * kropla.transform.localToWorldMatrix;
        Color kolor = kropla.color;
        int baza = g.pozycje.Count;
        for (int i = 0; i < k.v.Length; i++)
        {
            g.pozycje.Add(macierz.MultiplyPoint3x4(k.v[i]));
            g.kolory.Add(kolor);
            g.uv.Add(k.uv[i]);
        }
        for (int i = 0; i < k.t.Length; i++) g.trojkaty.Add(baza + k.t[i]);
        g.elementy++;
    }

    public void Przywroc(GardenWaterSplash[] pula)
    {
        if (pula != null)
            foreach (var s in pula)
            {
                if (!s) continue;
                if (s.ring) s.ring.forceRenderingOff = false;
                if (s.droplets != null) foreach (var k in s.droplets) if (k) k.forceRenderingOff = false;
            }
        foreach (var g in grupy) if (g != null && g.obraz) g.obraz.enabled = false;
        AktywneGrupy = 0; ZlaczoneKregi = 0; ZlaczoneKrople = 0;
    }

    public void Dispose()
    {
        for (int i = 0; i < grupy.Length; i++)
        {
            var g = grupy[i]; if (g == null) continue;
            Usun(g.siatka); Usun(g.obiekt); grupy[i] = null;
        }
        foreach (var m in materialy.Values) Usun(m);
        materialy.Clear(); ksztalty.Clear();
    }

    static void Usun(Object o)
    {
        if (!o) return;
        if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
    }
}
