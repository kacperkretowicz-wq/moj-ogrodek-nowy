using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Prawdziwe LineRenderer/Mesh w Unity. Kręgi odprysków wody o tym samym order składają się
// w jedną siatkę bez zmiany trajektorii, koloru, szerokości ani sortowania kropel.
public class GardenWaterRingBatchTests
{
    GameObject root;
    Material material;
    Type splashTyp, batchTyp;
    Array pula;
    object batch;
    static Type Znajdz(string n) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n)).First(t => t != null);
    object Czytaj(string p) => batchTyp.GetProperty(p).GetValue(batch);
    void Zbierz() => batchTyp.GetMethod("Zbierz").Invoke(batch, new object[] { pula });
    MeshRenderer Grupa(int i) => (MeshRenderer)batchTyp.GetMethod("ObrazGrupy").Invoke(batch, new object[] { i });
    Component Odprysk(int i) => (Component)pula.GetValue(i);
    LineRenderer Krag(int i) => (LineRenderer)splashTyp.GetField("ring").GetValue(Odprysk(i));
    SpriteRenderer[] Krople(int i) => (SpriteRenderer[])splashTyp.GetField("droplets").GetValue(Odprysk(i));
    void Zagraj(int i, Vector3 p, int order) => splashTyp.GetMethod("Play").Invoke(Odprysk(i), new object[] { p, order });

    [SetUp]
    public void Przygotuj()
    {
        splashTyp = Znajdz("GardenWaterSplash"); batchTyp = Znajdz("GardenWaterRingBatch");
        root = new GameObject("Woda testu");
        material = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.DontSave };
        pula = Array.CreateInstance(splashTyp, 12);
        for (int i = 0; i < 12; i++)
        {
            var go = new GameObject("Odprysk " + i); go.transform.SetParent(root.transform, false);
            var s = go.AddComponent(splashTyp);
            var krag = new GameObject("Krąg").AddComponent<LineRenderer>();
            krag.transform.SetParent(go.transform, false);
            krag.useWorldSpace = false; krag.loop = true; krag.positionCount = 16;
            krag.widthMultiplier = .018f; krag.sharedMaterial = material;
            var krople = new SpriteRenderer[2];
            for (int k = 0; k < 2; k++) { krople[k] = new GameObject("Kropla").AddComponent<SpriteRenderer>(); krople[k].transform.SetParent(go.transform, false); }
            splashTyp.GetField("ring").SetValue(s, krag);
            splashTyp.GetField("droplets").SetValue(s, krople);
            go.SetActive(false);
            pula.SetValue(s, i);
        }
        batch = Activator.CreateInstance(batchTyp, root.transform, 12);
    }

    [TearDown]
    public void Posprzataj()
    {
        if (batch != null) ((IDisposable)batch).Dispose();
        if (root) UnityEngine.Object.DestroyImmediate(root);
        if (material) UnityEngine.Object.DestroyImmediate(material);
    }

    [Test]
    public void KregiPodlewaniaTegoSamegoOrderSaJednaSiatka()
    {
        for (int i = 0; i < 8; i++) Zagraj(i, new Vector3(i * .3f, i * .1f, 0f), 17);
        Zbierz();
        Assert.That(Czytaj("AktywneGrupy"), Is.EqualTo(1));
        Assert.That(Czytaj("ZlaczoneKregi"), Is.EqualTo(8));
        Assert.That(Czytaj("KregiPozaGrupami"), Is.EqualTo(0));
        var g = Grupa(0);
        Assert.That(g.enabled, Is.True);
        Assert.That(g.sortingOrder, Is.EqualTo(17));
        Assert.That(g.sharedMaterial, Is.SameAs(material));
        Assert.That(g.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.EqualTo(8 * 32));
        for (int i = 0; i < 8; i++)
        {
            Assert.That(Krag(i).forceRenderingOff, Is.True);
            Assert.That(Krag(i).enabled, Is.True);
            // Krople zostają nad kręgiem: order+1, własne SpriteRenderery.
            Assert.That(Krople(i).All(k => k.sortingOrder == 18 && !k.forceRenderingOff), Is.True);
        }
        Assert.That(root.GetComponentsInChildren<MeshRenderer>(true).Length, Is.EqualTo(1));
    }

    [Test]
    public void KropleTegoSamegoOrderSaDrugaSiatkaNadKregami()
    {
        var tekstura = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        var sprite = Sprite.Create(tekstura, new Rect(0, 0, 8, 8), new Vector2(.5f, .5f), 16, 0, SpriteMeshType.FullRect);
        try
        {
            for (int i = 0; i < 12; i++) foreach (var k in Krople(i)) { k.sprite = sprite; k.sharedMaterial = material; }
            for (int i = 0; i < 8; i++) Zagraj(i, new Vector3(i * .3f, 0f, 0f), 17);
            var render = splashTyp.GetMethod("RenderSplash", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            render.Invoke(Odprysk(0), new object[] { .5f });
            Zbierz();
            Assert.That(Czytaj("AktywneGrupy"), Is.EqualTo(2));
            Assert.That(Czytaj("ZlaczoneKrople"), Is.EqualTo(16));
            var grupy = Enumerable.Range(0, 8).Select(Grupa).Where(g => g && g.enabled).OrderBy(g => g.sortingOrder).ToArray();
            Assert.That(grupy.Select(g => g.sortingOrder), Is.EqualTo(new[] { 17, 18 }));
            var krople = grupy[1];
            Assert.That(krople.sharedMaterial.mainTexture, Is.SameAs(tekstura));
            Assert.That(krople.sharedMaterial.shader, Is.SameAs(material.shader));
            var siatka = krople.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(siatka.vertexCount, Is.EqualTo(16 * sprite.vertices.Length));
            for (int i = 0; i < 8; i++) Assert.That(Krople(i).All(k => k.forceRenderingOff && k.sortingOrder == 18), Is.True);
            // Pierwsza kropla odprysku 0 w k=0,5: te same wierzchołki świata i kolor co SpriteRenderer.
            var k0 = Krople(0)[0];
            var v = siatka.vertices; var c = siatka.colors; var uv = siatka.uv;
            var doSwiata = krople.transform.localToWorldMatrix;
            for (int i = 0; i < sprite.vertices.Length; i++)
            {
                Assert.That((doSwiata.MultiplyPoint3x4(v[i]) - k0.transform.TransformPoint(sprite.vertices[i])).magnitude, Is.LessThan(1e-5f));
                Assert.That(uv[i], Is.EqualTo(sprite.uv[i]));
                Assert.That(c[i].a, Is.EqualTo(k0.color.a).Within(1f / 255f));
            }
            Odprysk(0).gameObject.SetActive(false);
            Zbierz();
            Assert.That(Krople(0).All(k => !k.forceRenderingOff), Is.True);
            Assert.That(Czytaj("ZlaczoneKrople"), Is.EqualTo(14));
        }
        finally
        {
            batchTyp.GetMethod("Przywroc").Invoke(batch, new object[] { pula });
            UnityEngine.Object.DestroyImmediate(sprite); UnityEngine.Object.DestroyImmediate(tekstura);
        }
    }

    [Test]
    public void GeometriaOdpowiadaPunktomSzerokosciIKolorowiKregu()
    {
        Zagraj(0, new Vector3(.4f, -.2f, 0f), 9);
        var render = Odprysk(0).GetType().GetMethod("RenderSplash", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        render.Invoke(Odprysk(0), new object[] { .5f });
        Zbierz();
        var krag = Krag(0);
        var siatka = Grupa(0).GetComponent<MeshFilter>().sharedMesh;
        var v = siatka.vertices; var c = siatka.colors;
        var doGrupy = Grupa(0).transform.localToWorldMatrix;
        for (int i = 0; i < 16; i++)
        {
            Vector3 p = krag.transform.TransformPoint(krag.GetPosition(i));
            Vector3 a = doGrupy.MultiplyPoint3x4(v[i * 2]), b = doGrupy.MultiplyPoint3x4(v[i * 2 + 1]);
            Assert.That(((a + b) * .5f - p).magnitude, Is.LessThan(1e-5f), "środek punktu " + i);
            Assert.That((a - b).magnitude, Is.EqualTo(krag.startWidth).Within(1e-5f), "szerokość " + i);
            Assert.That(c[i * 2], Is.EqualTo(krag.startColor));
        }
        // Kolor wierzchołka (także w samym LineRenderer) jest 8-bitowy: 0,325 -> 83/255.
        Assert.That(c[0].a, Is.EqualTo(krag.startColor.a));
        Assert.That(c[0].a, Is.EqualTo(.5f * .65f).Within(1f / 255f));
    }

    [Test]
    public void DeszczNaRoznychRabatachZachowujeOsobneOrdery()
    {
        Zagraj(0, Vector3.zero, 7); Zagraj(1, Vector3.right, 27); Zagraj(2, Vector3.left, 7);
        Zbierz();
        Assert.That(Czytaj("AktywneGrupy"), Is.EqualTo(2));
        var ordery = Enumerable.Range(0, 8).Select(Grupa).Where(g => g && g.enabled).Select(g => g.sortingOrder).OrderBy(o => o).ToArray();
        Assert.That(ordery, Is.EqualTo(new[] { 7, 27 }));
    }

    [Test]
    public void WygaszonyOdpryskIPrzywrocenieOddajaWlasneRysowanie()
    {
        Zagraj(0, Vector3.zero, 3); Zagraj(1, Vector3.one, 3);
        Zbierz();
        Odprysk(0).gameObject.SetActive(false);
        Zbierz();
        Assert.That(Krag(0).forceRenderingOff, Is.False);
        Assert.That(Czytaj("ZlaczoneKregi"), Is.EqualTo(1));
        Odprysk(1).gameObject.SetActive(false);
        Zbierz();
        Assert.That(Grupa(0).enabled, Is.False);
        Zagraj(2, Vector3.zero, 3);
        Zbierz();
        batchTyp.GetMethod("Przywroc").Invoke(batch, new object[] { pula });
        Assert.That(Krag(2).forceRenderingOff, Is.False);
        Assert.That(Grupa(0).enabled, Is.False);
    }
}
