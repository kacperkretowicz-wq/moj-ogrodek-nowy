using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// EditMode sprawdza bramki/przerwania prezentacji. Trajektorie i rzeczywiste
// NativeGarden.Planted/Water wymagaja oddzielnych probek w MapaScenariusz.
public class SadzenieIOdzycieTests
{
    GameObject root;
    Component rabata;
    Transform roslina;
    SpriteRenderer obraz;
    Quaternion obrotBazowy;
    Vector3 skalaBazowa;
    static Type Typ => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Ember.Mapa.MapaRabata")).First(t => t != null);
    object Wlasciwosc(string nazwa) => Typ.GetProperty(nazwa).GetValue(rabata);
    void Wywolaj(string nazwa, params object[] argumenty) => Typ.GetMethod(nazwa).Invoke(rabata, argumenty);
    void Stan(bool posadzona, float wilgoc, bool podczasWody = false) => Wywolaj("UstawStan", posadzona, wilgoc, 30f, podczasWody, false);
    int Odzycia => (int)Wlasciwosc("LiczbaOdzycRoslin");
    void Wylacz()
    {
        root.SetActive(false);
        // Jawna symulacja lifecycle w EditMode; prawdziwe wyłączenie sprawdza osobny PlayMode.
        Typ.GetMethod("OnDisable",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(rabata,null);
    }

    [SetUp]
    public void Przygotuj()
    {
        root = new GameObject("Rabata testu prezentacji");
        root.SetActive(false);
        rabata = root.AddComponent(Typ);
        var go = new GameObject("Roslina");
        roslina = go.transform;
        roslina.SetParent(root.transform, false);
        obrotBazowy = roslina.localRotation = Quaternion.Euler(0f, 0f, 12f);
        skalaBazowa = roslina.localScale = new Vector3(0.8f, 0.9f, 1f);
        obraz = go.AddComponent<SpriteRenderer>();
        Typ.GetField("miejscaRoslin").SetValue(rabata, new[] { roslina });
        Typ.GetField("rosliny").SetValue(rabata, new[] { obraz });
        root.SetActive(true);
        Wywolaj("Wlacz");
    }

    [TearDown]
    public void Posprzataj() { if (root) UnityEngine.Object.DestroyImmediate(root); }

    [Test]
    public void PierwszyOdczytIStalaZdrowaWilgocNieOdtwarzajaOdzycia()
    {
        Stan(true, 38f, true);
        for (int i = 0; i < 20; i++) Stan(true, 38f, true);
        Assert.That(Odzycia, Is.Zero);
        Assert.That(Wlasciwosc("OdzycieRoslinTrwa"), Is.False);
    }

    [Test]
    public void OdzycieWymagaZnanegoPrzejsciaZSuszyPodczasPodlewania()
    {
        Stan(true, 8f);
        Stan(true, 38f); // deszcz/odczyt, bez zaakceptowanej korutyny Water
        Assert.That(Odzycia, Is.Zero);
        Stan(true, 8f);
        Stan(true, 38f, true);
        Assert.That(Odzycia, Is.EqualTo(1));
        Assert.That(Wlasciwosc("OdzycieRoslinTrwa"), Is.True);
        for (int i = 0; i < 20; i++) Stan(true, 38f, true);
        Assert.That(Odzycia, Is.EqualTo(1));
    }

    [Test]
    public void PustaRabataINoweSadzenieNieUdajaOdzycia()
    {
        Stan(false, 8f);
        Stan(true, 38f, true);
        Assert.That(Odzycia, Is.Zero);
        Stan(true, 8f);
        Stan(false, 38f, true);
        Assert.That(Odzycia, Is.Zero);
    }

    [Test]
    public void WylaczenieKasujeOdzycieIAktywnyKielekBezZmianyBazy()
    {
        Stan(true, 8f);
        Stan(true, 38f, true);
        Assert.That(Odzycia, Is.EqualTo(1));
        Wylacz();
        Assert.That(Wlasciwosc("OdzycieRoslinTrwa"), Is.False);
        Assert.That(Quaternion.Angle(roslina.localRotation, obrotBazowy), Is.LessThan(0.001f));
        Assert.That(Vector3.Distance(roslina.localScale, skalaBazowa), Is.LessThan(0.001f));
        root.SetActive(true);
        Stan(true, 38f, true);
        Assert.That(Odzycia, Is.EqualTo(1));

        Wywolaj("ZacznijSadzenie", 0.48f);
        Assert.That(Wlasciwosc("KielekUkryty"), Is.True);
        Assert.That(obraz.color.a, Is.Zero);
        Wylacz();
        Assert.That(Wlasciwosc("KielekUkryty"), Is.False);
        Assert.That(obraz.color.a, Is.EqualTo(1f));
        Assert.That(Wlasciwosc("PopRoslinTrwa"), Is.False);
    }

    [Test]
    public void AnulowaneSadzenieOdkrywaZapisanaRoslineBezDrugiegoPopu()
    {
        Stan(false, 35f);
        Wywolaj("ZacznijSadzenie", 0.48f);
        Assert.That(Wlasciwosc("KielekUkryty"), Is.True);
        Assert.That(obraz.enabled, Is.True);
        Assert.That(obraz.color.a, Is.Zero);
        Wywolaj("AnulujSadzenie");
        Wywolaj("AnulujSadzenie");
        Assert.That(Wlasciwosc("KielekUkryty"), Is.False);
        Assert.That(obraz.color.a, Is.EqualTo(1f));
        Assert.That(Wlasciwosc("LiczbaPopowRoslin"), Is.Zero);
        Assert.That(Quaternion.Angle(roslina.localRotation, obrotBazowy), Is.LessThan(0.001f));
        Assert.That(Vector3.Distance(roslina.localScale, skalaBazowa), Is.LessThan(0.001f));
    }
}
