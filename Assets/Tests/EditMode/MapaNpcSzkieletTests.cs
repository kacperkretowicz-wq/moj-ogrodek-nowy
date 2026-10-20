using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Prawdziwe Transforms/Sprite/SpriteSkin, bez sceny ogrodu i bez profilu gracza.
public class MapaNpcSzkieletTests
{
    static Type Typ(string n) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n)).First(t => t != null);
    const BindingFlags Pola = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static object Czytaj(object o, string p) => o.GetType().GetProperty(p).GetValue(o);
    static object Wywolaj(object o, string m, params object[] args) => o.GetType().GetMethod(m).Invoke(o, args);
    static object Statycznie(string m, params object[] args) => Typ("Ember.Mapa.MapaNpcSkora").GetMethod(m).Invoke(null, args);
    static void Pole(object o, string p, object v) => o.GetType().GetField(p, Pola).SetValue(o, v);

    GameObject korzen;
    Transform aktor;
    Component npc, szkielet;
    Texture2D tekstura;
    readonly List<Sprite> oryginaly = new List<Sprite>();
    readonly List<Transform> zrodloweStawy = new List<Transform>();
    readonly List<Matrix4x4> zrodlowePozy = new List<Matrix4x4>();

    [SetUp]
    public void Przygotuj()
    {
        korzen = new GameObject("Szkielet NPC testu");
        npc = korzen.AddComponent(Typ("Ember.Mapa.MapaNpc"));
        Pole(npc, "wzor", "Basia"); Pole(npc, "wysokosc", .25f);
        aktor = Wezel("Kopia Basi", korzen.transform, Vector3.zero);
        aktor.localScale = Vector3.one * .2f;
        Pole(npc, "<Postac>k__BackingField", aktor);
        tekstura = new Texture2D(160, 160, TextureFormat.RGBA32, false);
        tekstura.Apply();
        var visuals = Wezel("Visuals", aktor, Vector3.zero);
        var rig = Wezel("SourceResidentCutout", visuals, Vector3.zero);
        var upper = Wezel("UpperBody", rig, new Vector3(0f, .6f, 0f));
        Grafika(upper);
        Grafika(Wezel("head", upper, new Vector3(0f, .42f, 0f)));
        Grafika(Wezel("left-arm", upper, new Vector3(-.14f, .32f, 0f)));
        Grafika(Wezel("right-arm", upper, new Vector3(.14f, .32f, 0f)));
        Grafika(Wezel("left-leg", rig, new Vector3(-.08f, .48f, 0f)));
        Grafika(Wezel("right-leg", rig, new Vector3(.08f, .48f, 0f)));
        foreach (var t in zrodloweStawy) zrodlowePozy.Add(Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale));
        szkielet = korzen.AddComponent(Typ("Ember.Mapa.MapaNpcSzkielet"));
        Assert.That(Wywolaj(szkielet, "Podlacz", npc), Is.True);
    }

    Transform Wezel(string n, Transform p, Vector3 pos)
    {
        var t = new GameObject(n).transform; t.SetParent(p, false); t.localPosition = pos; return t;
    }

    void Grafika(Transform kosc)
    {
        zrodloweStawy.Add(kosc);
        var art = Wezel("art", kosc, Vector3.zero); art.position = aktor.position;
        var r = art.gameObject.AddComponent<SpriteRenderer>();
        var s = Sprite.Create(tekstura, new Rect(0, 0, 160, 160), new Vector2(.5f, 0f), 100f, 0, SpriteMeshType.FullRect);
        oryginaly.Add(s); r.sprite = s;
    }

    [TearDown]
    public void Posprzataj()
    {
        if (korzen) UnityEngine.Object.DestroyImmediate(korzen);
        foreach (var s in oryginaly) if (s) UnityEngine.Object.DestroyImmediate(s);
        oryginaly.Clear(); zrodloweStawy.Clear(); zrodlowePozy.Clear();
        if (tekstura) UnityEngine.Object.DestroyImmediate(tekstura);
    }

    [Test]
    public void SzkieletMaPrawdziweLancuchyISzescSkorBezNowychRendererow()
    {
        Assert.That(Czytaj(szkielet, "LiczbaSkor"), Is.EqualTo(6));
        Assert.That(Czytaj(szkielet, "LiczbaKosci"), Is.EqualTo(15));
        Assert.That(aktor.GetComponentsInChildren<SpriteRenderer>(true).Length, Is.EqualTo(6));
        var knee = aktor.GetComponentsInChildren<Transform>(true).Single(t => t.name == "KneeL");
        Assert.That(knee.parent.name, Is.EqualTo("HipL"));
        Assert.That(knee.Find("AnkleFootL"), Is.Not.Null);
        var skinType = Typ("UnityEngine.U2D.Animation.SpriteSkin");
        var skins = aktor.GetComponentsInChildren(skinType, true);
        Assert.That(skins.Length, Is.EqualTo(6));
        foreach (var skin in skins)
        {
            var bones = (Array)Czytaj(skin, "boneTransforms");
            Assert.That(bones.Length == 1 || bones.Length == 3, Is.True);
            Assert.That(bones.Cast<Transform>().All(t => t), Is.True);
        }
    }

    [TestCase(1f)]
    [TestCase(-1f)]
    public void NeutralnyBindposeOdtwarzaWszystkieWierzcholkiZrodla(float znak)
    {
        aktor.localScale = new Vector3(.2f * znak, .2f, .2f);
        Wywolaj(szkielet, "Krok", 1f / 60f, Vector2.zero, false, false);
        Assert.That((float)Wywolaj(szkielet, "BladPozyZrodlowej"), Is.LessThan(.00001f));
        foreach (var r in aktor.GetComponentsInChildren<SpriteRenderer>(true))
        {
            Assert.That(r.sprite.texture, Is.SameAs(tekstura));
            Assert.That(r.sprite.pixelsPerUnit, Is.EqualTo(100f));
            Assert.That(r.sprite.pivot, Is.EqualTo(new Vector2(80f, 0f)));
        }
    }

    [Test]
    public void PozaAnimatoraJestKopiowanaRazBezPodwojnegoZgiecia()
    {
        var upper = zrodloweStawy[0];
        upper.localRotation = Quaternion.Euler(0f, 0f, 3f);
        upper.localScale = new Vector3(1f, 1.006f, 1f);
        zrodloweStawy[1].localRotation = Quaternion.Euler(0f, 0f, -7f);
        Wywolaj(szkielet, "Krok", 1f / 60f, Vector2.zero, false, false);
        Assert.That((float)Wywolaj(szkielet, "BladPozyZrodlowej"), Is.LessThan(.00001f));
    }

    [Test]
    public void WagiSaSkonczoneNieujemneIZnormalizowane()
    {
        for (int i = -200; i <= 200; i++)
        {
            var w = (BoneWeight)Statycznie("Waga", i * .001f, .04f, .08f, .008f);
            var wartosci = new[] { w.weight0, w.weight1, w.weight2, w.weight3 };
            Assert.That(wartosci.All(v => !float.IsNaN(v) && !float.IsInfinity(v) && v >= 0f && v <= 1f), Is.True);
            Assert.That(wartosci.Sum(), Is.EqualTo(1f).Within(.000001f));
            Assert.That(w.boneIndex0, Is.InRange(0, 2)); Assert.That(w.boneIndex1, Is.InRange(0, 2));
        }
    }

    [Test]
    public void UvZachowujeObrotIPolozenieSpriteWAtlasie()
    {
        var wynik = (Vector2)Statycznie("Uv", new Vector2(.25f, .75f), Vector2.zero, Vector2.right, Vector2.up,
            new Vector2(.8f, .2f), new Vector2(.8f, .4f), new Vector2(.5f, .2f));
        Assert.That(wynik.x, Is.EqualTo(.575f).Within(.000001f));
        Assert.That(wynik.y, Is.EqualTo(.25f).Within(.000001f));
    }

    [Test]
    public void ZageszczenieNieWychodziPozaZrodloPrzycieteWAtlasie()
    {
        var v = new[] { new Vector2(.2f, .3f), new Vector2(.4f, .7f), new Vector2(.9f, .4f) };
        var uv = new[] { new Vector2(.82f, .61f), new Vector2(.8f, .65f), new Vector2(.75f, .62f) };
        var pozycje = new List<Vector3>(); var tekstura = new List<Vector2>(); var indeksy = new List<ushort>();
        Statycznie("Zagesc", v, uv, new ushort[] { 0, 1, 2 }, .12f, pozycje, tekstura, indeksy);
        Assert.That(pozycje.Count, Is.GreaterThan(3));
        float pole = 0f;
        for (int i = 0; i < pozycje.Count; i++)
        {
            Vector2 p = pozycje[i];
            float abc = Cross(v[1] - v[0], v[2] - v[0]);
            float a = Cross(v[1] - p, v[2] - p) / abc;
            float b = Cross(v[2] - p, v[0] - p) / abc;
            float c = Cross(v[0] - p, v[1] - p) / abc;
            Assert.That(Mathf.Min(a, Mathf.Min(b, c)), Is.GreaterThanOrEqualTo(-.00001f));
            Vector2 celUv = uv[0] * a + uv[1] * b + uv[2] * c;
            Assert.That(Vector2.Distance(tekstura[i], celUv), Is.LessThan(.00001f));
        }
        for (int i = 0; i < indeksy.Count; i += 3)
            pole += Mathf.Abs(Cross(pozycje[indeksy[i + 1]] - pozycje[indeksy[i]], pozycje[indeksy[i + 2]] - pozycje[indeksy[i]])) * .5f;
        Assert.That(pole, Is.EqualTo(Mathf.Abs(Cross(v[1] - v[0], v[2] - v[0])) * .5f).Within(.00001f));
    }

    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    [Test]
    public void SasiednieRozneTrojkatyMajaIdentyczneProbkiWspolnejKrawedzi()
    {
        var v = new[] { Vector2.zero, new Vector2(.5f, 0f), new Vector2(-.6f, 1.2f), new Vector2(.2f, -.1f) };
        var uv = new[] { new Vector2(.1f, .1f), new Vector2(.3f, .1f), new Vector2(.2f, .6f), new Vector2(.4f, .8f) };
        var pozycje = new List<Vector3>(); var tekstura = new List<Vector2>(); var indeksy = new List<ushort>();
        Statycznie("Zagesc", v, uv, new ushort[] { 0, 1, 2, 1, 0, 3 }, .09f, pozycje, tekstura, indeksy);
        int polowa = pozycje.Count / 2;
        var pierwsza = new Dictionary<Vector2, Vector2>(); var druga = new Dictionary<Vector2, Vector2>();
        for (int i = 0; i < pozycje.Count; i++)
        {
            Vector2 p = pozycje[i];
            if (p.y == 0f && p.x >= 0f && p.x <= .5f) (i < polowa ? pierwsza : druga)[p] = tekstura[i];
        }
        Assert.That(pierwsza.Count, Is.GreaterThan(4));
        Assert.That(druga.Count, Is.EqualTo(pierwsza.Count));
        foreach (var para in pierwsza)
        {
            Assert.That(druga.ContainsKey(para.Key), Is.True, "brak T-junction na wspólnej krawędzi");
            Assert.That(druga[para.Key], Is.EqualTo(para.Value));
            var a = (BoneWeight)Statycznie("Waga", para.Key.x, .2f, .4f, .03f);
            var b = (BoneWeight)Statycznie("Waga", druga.Keys.Single(p => p == para.Key).x, .2f, .4f, .03f);
            Assert.That(b.weight0, Is.EqualTo(a.weight0)); Assert.That(b.weight1, Is.EqualTo(a.weight1));
        }
    }

    [TestCase(30)]
    [TestCase(60)]
    public void ChodZginaKolanaIMaNieruchomePodparcieStopy(int fps)
    {
        float minK = float.PositiveInfinity, maxK = float.NegativeInfinity;
        float minH = float.PositiveInfinity, maxH = float.NegativeInfinity;
        int podpory = 0;
        bool poprzedniaPodpora = false;
        Vector2 poprzedniaStopa = Vector2.zero;
        for (int f = 1; f <= fps * 4; f++)
        {
            var p = new Vector2(f * .22f / fps, 0f);
            aktor.position = p;
            Wywolaj(szkielet, "Krok", 1f / fps, p, true, false);
            float k = (float)Czytaj(szkielet, "KatLewegoKolana"), h = (float)Czytaj(szkielet, "KatLewejNogi");
            minK = Mathf.Min(minK, k); maxK = Mathf.Max(maxK, k);
            minH = Mathf.Min(minH, h); maxH = Mathf.Max(maxH, h);
            Assert.That(float.IsNaN(k) || float.IsInfinity(k), Is.False);
            foreach (var nazwa in new[] { "RozciagniecieLewegoUda", "RozciagniecieLewegoPodudzia", "RozciagnieciePrawegoUda", "RozciagnieciePrawegoPodudzia" })
                Assert.That((float)Czytaj(szkielet, nazwa), Is.EqualTo(1f).Within(.00001f), nazwa);
            Assert.That((float)Czytaj(szkielet, "ZgiecieLewegoKolana"), Is.LessThanOrEqualTo(115.1f));
            Assert.That((float)Czytaj(szkielet, "ZgieciePrawegoKolana"), Is.LessThanOrEqualTo(115.1f));
            Assert.That((float)Czytaj(szkielet, "PrzesuniecieLewejStopy"), Is.LessThan(.25f * 3.5f / fps));
            bool podpora = (bool)Czytaj(szkielet, "LewaStopaPodparta");
            Vector2 stopa = (Vector2)Czytaj(szkielet, "LewaStopa");
            if (podpora)
            {
                podpory++;
                Assert.That((float)Czytaj(szkielet, "BladLewejKotwicy"), Is.LessThan(.0001f));
                if (poprzedniaPodpora) Assert.That(Vector2.Distance(stopa, poprzedniaStopa), Is.LessThan(.0001f));
            }
            poprzedniaPodpora = podpora; poprzedniaStopa = stopa;
        }
        Assert.That(maxK - minK, Is.GreaterThan(8f), "kolano rzeczywiście się zgina, nie tylko rodzic grafiki");
        Assert.That(maxH - minH, Is.GreaterThan(2f));
        Assert.That(podpory, Is.GreaterThan(fps / 2));
    }

    [Test]
    public void ProceduraNieZapisujeKosciAnimatoraAPoZatrzymaniuWracaDoIchPozy()
    {
        for (int f = 1; f <= 90; f++)
        {
            var p = new Vector2(f * .22f / 60f, 0f); aktor.position = p;
            Wywolaj(szkielet, "Krok", 1f / 60f, p, true, false);
            for (int i = 0; i < zrodloweStawy.Count; i++)
            {
                var t = zrodloweStawy[i]; var teraz = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale);
                for (int j = 0; j < 16; j++) Assert.That(teraz[j], Is.EqualTo(zrodlowePozy[i][j]).Within(.000001f));
            }
        }
        // Po zatrzymaniu szkielet kończy krok i dostawia stopy (bez poślizgu), dopiero potem wraca do pozy Animatora.
        for (int f = 0; f < 90; f++) Wywolaj(szkielet, "Krok", 1f / 60f, new Vector2(.33f, 0f), false, false);
        Assert.That(Czytaj(szkielet, "NogiAktywne"), Is.False);
        Assert.That(Czytaj(szkielet, "UdzialChodu"), Is.EqualTo(0f));
        Assert.That((float)Wywolaj(szkielet, "BladPozyZrodlowej"), Is.LessThan(.00001f));
    }

    [Test]
    public void WylaczenieSamegoKontroleraNeutralizujeChodIZrzucaStareKotwice()
    {
        for (int f = 1; f <= 30; f++)
        {
            var p = new Vector2(f * .22f / 60f, 0f); aktor.position = p;
            Wywolaj(szkielet, "Krok", 1f / 60f, p, true, false);
        }
        Assert.That((float)Czytaj(szkielet, "UdzialChodu"), Is.GreaterThan(.99f));
        ((Behaviour)npc).enabled = false;
        // Guard jest prawdziwym odczytem enabled. Nie wywołujemy ręcznie callbacku OnDisable w EditMode.
        Wywolaj(szkielet, "Krok", 1f / 60f, new Vector2(.11f, 0f), true, false);
        Assert.That(Czytaj(szkielet, "UdzialChodu"), Is.EqualTo(0f));
        Assert.That(Czytaj(szkielet, "LewaStopaPodparta"), Is.False);
        Assert.That(Czytaj(szkielet, "PrawaStopaPodparta"), Is.False);
        Assert.That((float)Wywolaj(szkielet, "BladPozyZrodlowej"), Is.LessThan(.00001f));
        ((Behaviour)npc).enabled = true;
        aktor.position = new Vector2(.117f, 0f);
        Wywolaj(szkielet, "Krok", 1f / 60f, new Vector2(.117f, 0f), true, false);
        Assert.That((float)Czytaj(szkielet, "UdzialChodu"), Is.GreaterThan(0f));
        Assert.That((float)Czytaj(szkielet, "UdzialChodu"), Is.LessThan(.2f));
    }
}
