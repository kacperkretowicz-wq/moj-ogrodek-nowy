using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Prawdziwe Sprite/Mesh/Material/Camera w Unity. Bez wykonywania kodu gry ani
// przyznawania wzrostu, plonow lub nagrod przez prezentacje.
public class MapaWzrostTests
{
    GameObject root;
    SpriteRenderer[] kwiaty;
    object efekt;
    Type typ;
    Texture2D tekstura;
    Sprite stara, nowa;
    static Type Znajdz(string nazwa) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(nazwa)).First(t => t != null);
    object Wlasciwosc(string nazwa) => typ.GetProperty(nazwa).GetValue(efekt);
    object Wywolaj(string nazwa, params object[] args) => typ.GetMethod(nazwa).Invoke(efekt, args);
    MeshRenderer Obraz => (MeshRenderer)Wlasciwosc("Obraz");
    void Zmien(Sprite s) { foreach (var r in kwiaty) r.sprite = s; }

    [SetUp]
    public void Przygotuj()
    {
        root = new GameObject("Test przenikania faz"); root.layer = 31;
        kwiaty = new SpriteRenderer[6];
        for (int i = 0; i < kwiaty.Length; i++)
        {
            var go = new GameObject("Kwiat " + i); go.layer = 31;
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(i * 0.01f, 0, 0);
            kwiaty[i] = go.AddComponent<SpriteRenderer>(); kwiaty[i].sortingOrder = 10 + i;
        }
        tekstura = new Texture2D(64, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var piksele = new Color[64 * 32];
        for (int y = 0; y < 32; y++) for (int x = 0; x < 64; x++)
            piksele[y * 64 + x] = x < 16 ? Color.red : x >= 32 && x < 48 ? Color.blue : Color.green;
        tekstura.SetPixels(piksele); tekstura.Apply();
        stara = Sprite.Create(tekstura, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0), 16, 0, SpriteMeshType.FullRect);
        nowa = Sprite.Create(tekstura, new Rect(32, 0, 16, 16), new Vector2(0.5f, 0), 16, 0, SpriteMeshType.FullRect);
        Zmien(nowa);
        typ = Znajdz("Ember.Mapa.MapaPrzenikanie");
        efekt = Activator.CreateInstance(typ, root.transform, kwiaty);
    }

    [TearDown]
    public void Posprzataj()
    {
        if (efekt != null) ((IDisposable)efekt).Dispose();
        if (root) UnityEngine.Object.DestroyImmediate(root);
        if (stara) UnityEngine.Object.DestroyImmediate(stara);
        if (nowa) UnityEngine.Object.DestroyImmediate(nowa);
        if (tekstura) UnityEngine.Object.DestroyImmediate(tekstura);
    }

    [Test]
    public void WszystkieRzeczywisteFazyKataloguPrzenikajaBezFallbacku()
    {
        var katalog = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Data/GardenSpeciesCatalog.asset");
        Assert.That(katalog, Is.Not.Null);
        var wpisy = (Array)katalog.GetType().GetField("entries").GetValue(katalog);
        int przejscia = 0;
        foreach (object wpis in wpisy)
        {
            var fazy = (Sprite[])wpis.GetType().GetField("phases").GetValue(wpis);
            var rule = wpis.GetType().GetField("rule").GetValue(wpis);
            string id = (string)rule.GetType().GetField("id").GetValue(rule);
            Assert.That(fazy.Length, Is.GreaterThanOrEqualTo(4), id);
            for (int f = 1; f < fazy.Length; f++)
            {
                Zmien(fazy[f]);
                Assert.That((bool)Wywolaj("Zacznij", fazy[f - 1], fazy[f]), Is.True, id + " faza " + f + ": " + Wlasciwosc("PowodOdmowy"));
                Assert.That(Obraz.enabled && kwiaty.All(r => r.forceRenderingOff), Is.True, id);
                Wywolaj("Krok", 0.17f);
                Assert.That((float)Wlasciwosc("Przejscie"), Is.EqualTo(0.5f).Within(0.001f), id);
                Wywolaj("Krok", 0.18f);
                Assert.That((bool)Wlasciwosc("Trwa"), Is.False, id);
                Assert.That(kwiaty.All(r => !r.forceRenderingOff && r.enabled && r.sprite == fazy[f]), Is.True, id);
                przejscia++;
            }
        }
        Assert.That(przejscia, Is.GreaterThan(100));
        Assert.That(Wlasciwosc("LiczbaPrzejsc"), Is.EqualTo(przejscia));
        Assert.That(Wlasciwosc("LiczbaOdmow"), Is.EqualTo(0));
    }

    [Test]
    public void WygaszenieZbiorINowaFazaPrzywracajaWidocznoscZrodel()
    {
        kwiaty[1].forceRenderingOff = true;
        var kolor = kwiaty[0].color = new Color(0.6f, 0.7f, 0.8f, 0.9f);
        var skala = kwiaty[0].transform.localScale = new Vector3(0.7f, 0.8f, 1f);
        Assert.That((bool)Wywolaj("Zacznij", stara, nowa), Is.True);
        Wywolaj("Krok", 0.1f);
        Assert.That(kwiaty[0].color, Is.EqualTo(kolor));
        Assert.That(kwiaty[0].transform.localScale, Is.EqualTo(skala));
        Zmien(stara); // zmiana cyklu/fazy w trakcie poprzedniego efektu
        Wywolaj("Krok", 0.01f);
        Assert.That((bool)Wlasciwosc("Trwa"), Is.False);
        Assert.That(kwiaty[0].forceRenderingOff, Is.False);
        Assert.That(kwiaty[1].forceRenderingOff, Is.True);
        Zmien(nowa);
        Assert.That((bool)Wywolaj("Zacznij", stara, nowa), Is.True);
        kwiaty[0].enabled = false; // zbior NativeGarden
        Wywolaj("Krok", 0.01f);
        Assert.That((bool)Wlasciwosc("Trwa"), Is.False);
        Assert.That(kwiaty[0].enabled, Is.False);
        Assert.That(kwiaty[0].forceRenderingOff, Is.False);
        Assert.That(kwiaty[1].forceRenderingOff, Is.True);
    }

    [Test]
    public void SiatkaZachowujePivotyObrotyOdbiciaIKolejnoscKwiatow()
    {
        kwiaty[0].sortingOrder = 30; kwiaty[1].sortingOrder = 5;
        kwiaty[1].transform.localPosition = Vector3.left * 2f;
        kwiaty[1].transform.localRotation = Quaternion.Euler(0, 0, 18);
        kwiaty[1].flipX = true;
        var skala = kwiaty[1].transform.localScale;
        Assert.That((bool)Wywolaj("Zacznij", stara, nowa), Is.True);
        Assert.That(Obraz.sortingOrder, Is.EqualTo(5));
        var mesh = Obraz.GetComponent<MeshFilter>().sharedMesh;
        Assert.That(mesh.vertexCount, Is.EqualTo(24));
        var p = mesh.vertices[0];
        var oczekiwany = kwiaty[1].transform.TransformPoint(new Vector3(0.5f, 0f, 0f));
        Assert.That(Vector3.Distance(Obraz.transform.TransformPoint(p), oczekiwany), Is.LessThan(0.0001f));
        Assert.That(kwiaty[1].transform.localScale, Is.EqualTo(skala));
        Wywolaj("Anuluj");
        Assert.That(kwiaty.All(r => !r.forceRenderingOff), Is.True);
    }

    [Test]
    public void BlikWygasaIOddajeTeSameRendereryBezZmianyKoloru()
    {
        var kolor = kwiaty[0].color = new Color(0.8f, 0.7f, 0.5f, 1f);
        Wywolaj("PokazBlik", nowa, 0.7f, 0.8f);
        Assert.That((bool)Wlasciwosc("Trwa"), Is.True);
        Assert.That((bool)Wlasciwosc("WzrostTrwa"), Is.False);
        Assert.That((float)Wlasciwosc("SilaBliku"), Is.EqualTo(0.7f));
        Assert.That(kwiaty[0].color, Is.EqualTo(kolor));
        Wywolaj("PokazBlik", nowa, 0f, 0f);
        Assert.That((bool)Wlasciwosc("Trwa"), Is.False);
        Assert.That(kwiaty.All(r => !r.forceRenderingOff), Is.True);
        Assert.That(kwiaty[0].color, Is.EqualTo(kolor));
    }

    [Test]
    public void RzeczywistyRenderProbkujeAtlasoweRectIPlynnieMieszaFazy()
    {
        var go = new GameObject("Kamera testu faz");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = new Vector3(0, 0.5f, -10);
        cam.orthographic = true; cam.orthographicSize = 1f; cam.cullingMask = 1 << 31;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear;
        var cel = new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32);
        var piksele = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        var poprzedni = RenderTexture.active;
        var pogoda = Shader.GetGlobalVector("_MapaPogoda");
        float ton = Shader.GetGlobalFloat("_MapaOdbarwienie"), chmury = Shader.GetGlobalFloat("_MapaChmurySila");
        try
        {
            // Jedna roslina w kadrze; pozostale nalezace do tej samej siatki poza nim.
            for (int i = 1; i < kwiaty.Length; i++) kwiaty[i].transform.localPosition = new Vector3(20 + i, 0, 0);
            Shader.SetGlobalVector("_MapaPogoda", Vector4.one);
            Shader.SetGlobalFloat("_MapaOdbarwienie", 0); Shader.SetGlobalFloat("_MapaChmurySila", 0);
            cam.targetTexture = cel;
            Assert.That((bool)Wywolaj("Zacznij", stara, nowa), Is.True);
            Color a = Probka(cam, cel, piksele);
            Wywolaj("Krok", 0.17f);
            Color b = Probka(cam, cel, piksele);
            Wywolaj("Krok", 0.18f);
            Color c = Probka(cam, cel, piksele);
            Assert.That(a.r, Is.GreaterThan(0.8f)); Assert.That(a.b, Is.LessThan(0.1f));
            Assert.That(b.r, Is.GreaterThan(0.25f)); Assert.That(b.b, Is.GreaterThan(0.25f));
            Assert.That(b.g, Is.LessThan(0.1f), "Zielony sasiad rect w atlasie nie moze przeciekac");
            Assert.That(c.b, Is.GreaterThan(0.8f)); Assert.That(c.r, Is.LessThan(0.1f));
        }
        finally
        {
            Shader.SetGlobalVector("_MapaPogoda", pogoda); Shader.SetGlobalFloat("_MapaOdbarwienie", ton); Shader.SetGlobalFloat("_MapaChmurySila", chmury);
            cam.targetTexture = null; RenderTexture.active = poprzedni;
            UnityEngine.Object.DestroyImmediate(piksele); UnityEngine.Object.DestroyImmediate(cel); UnityEngine.Object.DestroyImmediate(go);
        }
    }

    static Color Probka(Camera cam, RenderTexture cel, Texture2D piksele)
    {
        cam.Render(); RenderTexture.active = cel;
        piksele.ReadPixels(new Rect(0, 0, 64, 64), 0, 0); piksele.Apply();
        return piksele.GetPixel(32, 32);
    }
}
