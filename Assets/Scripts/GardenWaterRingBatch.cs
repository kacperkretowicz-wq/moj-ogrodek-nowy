using UnityEngine;
using UnityEngine.Rendering;

// Kręgi wody na ziemi: każdy odprysk ma własny LineRenderer, a osobne LineRenderery nie łączą się
// w jeden draw call. Przy ~8 jednoczesnych kontaktach podlewania to ~8 draw calls ponad spoczynek
// (pomiar attribution v2: ogród 85 vs 76, limit 79). Ta klasa składa geometrię aktywnych kręgów
// o tej samej warstwie/order w jedną ogrzaną siatkę i wyłącza tylko ich własne rysowanie
// (forceRenderingOff). Czas, promień, kolor, szerokość, liczba punktów i kolejność order/order+1
// kropel zostają w GardenWaterSplash bez zmian. Krople (SpriteRenderer) nie są ruszane.
public sealed class GardenWaterRingBatch : System.IDisposable
{
    public const int Grupy = 4;
    const int MaksPunktow = 32;
    sealed class Grupa
    {
        public GameObject obiekt; public Mesh siatka; public MeshRenderer obraz;
        public int warstwa, order, kregi, wierzcholki, indeksy; public bool zajeta;
        public Vector3[] pozycje; public Color[] kolory; public Vector2[] uv; public int[] trojkaty;
    }
    readonly Grupa[] grupy = new Grupa[Grupy];
    readonly Vector3[] punkty = new Vector3[MaksPunktow];
    readonly Transform rodzic;
    readonly int pojemnosc;
    public int AktywneGrupy { get; private set; }
    public int ZlaczoneKregi { get; private set; }
    public int KregiPozaGrupami { get; private set; }

    public GardenWaterRingBatch(Transform rodzic, int pojemnoscKregow)
    {
        this.rodzic = rodzic; pojemnosc = Mathf.Max(1, pojemnoscKregow);
    }

    public MeshRenderer ObrazGrupy(int i) => grupy[i] != null ? grupy[i].obraz : null;

    // Wywoływane w LateUpdate, po Update wszystkich odprysków z puli.
    public void Zbierz(GardenWaterSplash[] pula)
    {
        foreach (var g in grupy) if (g != null) { g.zajeta = false; g.kregi = g.wierzcholki = g.indeksy = 0; }
        ZlaczoneKregi = 0; KregiPozaGrupami = 0;
        if (pula != null)
            foreach (var s in pula)
            {
                if (!s || !s.ring) continue;
                var ring = s.ring;
                if (!s.gameObject.activeInHierarchy || !ring.enabled) { ring.forceRenderingOff = false; continue; }
                int n = ring.positionCount;
                var g = n >= 3 && n <= MaksPunktow && ring.loop && !ring.useWorldSpace && ring.sharedMaterial ? Znajdz(ring) : null;
                if (g == null) { ring.forceRenderingOff = false; KregiPozaGrupami++; continue; }
                Dodaj(g, ring, n);
                ring.forceRenderingOff = true; ZlaczoneKregi++;
            }
        AktywneGrupy = 0;
        foreach (var g in grupy)
        {
            if (g == null) continue;
            if (g.kregi == 0) { g.obraz.enabled = false; continue; }
            g.siatka.Clear();
            g.siatka.SetVertices(g.pozycje, 0, g.wierzcholki);
            g.siatka.SetColors(g.kolory, 0, g.wierzcholki);
            g.siatka.SetUVs(0, g.uv, 0, g.wierzcholki);
            g.siatka.SetIndices(g.trojkaty, 0, g.indeksy, MeshTopology.Triangles, 0, true);
            g.obraz.enabled = true; AktywneGrupy++;
        }
    }

    Grupa Znajdz(LineRenderer ring)
    {
        int warstwa = ring.sortingLayerID, order = ring.sortingOrder;
        Grupa wolna = null;
        foreach (var g in grupy)
        {
            if (g == null) continue;
            if (g.zajeta && g.warstwa == warstwa && g.order == order && g.obraz.sharedMaterial == ring.sharedMaterial)
            { g.obiekt.layer = ring.gameObject.layer; return g; }
            if (!g.zajeta && wolna == null) wolna = g;
        }
        if (wolna == null)
            for (int i = 0; i < grupy.Length; i++)
                if (grupy[i] == null) { wolna = grupy[i] = Utworz(i); break; }
        if (wolna == null) return null;
        wolna.zajeta = true; wolna.warstwa = warstwa; wolna.order = order;
        wolna.obraz.sharedMaterial = ring.sharedMaterial;
        wolna.obraz.sortingLayerID = warstwa; wolna.obraz.sortingOrder = order;
        // Mapa przenosi świat ogrodu na ukrytą warstwę; grupa dziedziczy warstwę widocznego kręgu.
        wolna.obiekt.layer = ring.gameObject.layer;
        return wolna;
    }

    Grupa Utworz(int i)
    {
        var g = new Grupa();
        g.obiekt = new GameObject("Kręgi wody · grupa " + i, typeof(MeshFilter), typeof(MeshRenderer));
        g.obiekt.transform.SetParent(rodzic, false);
        g.siatka = new Mesh { name = "Kręgi wody " + i, hideFlags = HideFlags.DontSave };
        g.siatka.MarkDynamic();
        g.obiekt.GetComponent<MeshFilter>().sharedMesh = g.siatka;
        g.obraz = g.obiekt.GetComponent<MeshRenderer>();
        g.obraz.shadowCastingMode = ShadowCastingMode.Off; g.obraz.receiveShadows = false;
        g.obraz.lightProbeUsage = LightProbeUsage.Off; g.obraz.reflectionProbeUsage = ReflectionProbeUsage.Off;
        g.obraz.enabled = false;
        int w = pojemnosc * MaksPunktow * 2;
        g.pozycje = new Vector3[w]; g.kolory = new Color[w]; g.uv = new Vector2[w];
        g.trojkaty = new int[pojemnosc * MaksPunktow * 6];
        return g;
    }

    // Jak LineRenderer: loop, alignment View (kamera 2D wzdłuż Z), bez wierzchołków narożnych/końców.
    // Punkt i dostaje dwa wierzchołki ±szerokość/2 prostopadle do kierunku (p[i+1] - p[i-1]).
    void Dodaj(Grupa g, LineRenderer ring, int n)
    {
        if (g.kregi >= pojemnosc) return;
        var doSwiata = ring.transform.localToWorldMatrix;
        for (int i = 0; i < n; i++) punkty[i] = doSwiata.MultiplyPoint3x4(ring.GetPosition(i));
        var odwrotnosc = g.obiekt.transform.worldToLocalMatrix;
        float pol = ring.startWidth * .5f;
        Color kolor = ring.startColor;
        int baza = g.wierzcholki;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = punkty[i], kierunek = punkty[(i + 1) % n] - punkty[(i + n - 1) % n];
            kierunek.z = 0f;
            Vector3 normalna = kierunek.sqrMagnitude > 1e-12f ? new Vector3(-kierunek.y, kierunek.x, 0f).normalized * pol : Vector3.zero;
            int v = baza + i * 2;
            g.pozycje[v] = odwrotnosc.MultiplyPoint3x4(p + normalna);
            g.pozycje[v + 1] = odwrotnosc.MultiplyPoint3x4(p - normalna);
            g.kolory[v] = g.kolory[v + 1] = kolor;
            float u = (float)i / n;
            g.uv[v] = new Vector2(u, 1f); g.uv[v + 1] = new Vector2(u, 0f);
            int a = v, b = v + 1, c = baza + (i + 1) % n * 2, d = c + 1, t = g.indeksy + i * 6;
            g.trojkaty[t] = a; g.trojkaty[t + 1] = c; g.trojkaty[t + 2] = b;
            g.trojkaty[t + 3] = b; g.trojkaty[t + 4] = c; g.trojkaty[t + 5] = d;
        }
        g.wierzcholki += n * 2; g.indeksy += n * 6; g.kregi++;
    }

    public void Przywroc(GardenWaterSplash[] pula)
    {
        if (pula != null) foreach (var s in pula) if (s && s.ring) s.ring.forceRenderingOff = false;
        foreach (var g in grupy) if (g != null && g.obraz) g.obraz.enabled = false;
        AktywneGrupy = 0; ZlaczoneKregi = 0;
    }

    public void Dispose()
    {
        for (int i = 0; i < grupy.Length; i++)
        {
            var g = grupy[i]; if (g == null) continue;
            Usun(g.siatka); Usun(g.obiekt); grupy[i] = null;
        }
    }

    static void Usun(Object o)
    {
        if (!o) return;
        if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
    }
}
