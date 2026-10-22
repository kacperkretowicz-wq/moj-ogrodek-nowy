using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Chód postaci 3D (MapaPostac3D) przy nierównych klatkach: 30 kl./s z zacięciami 0,1–0,33 s (obciążony komputer,
// wczytywanie; Unity daje do 0,33 s). Nogi liczą się w podkrokach, więc podparta stopa stoi, a biodra zostają w zakresie
// spaceru (bez podkroków stopa wyjeżdżała poza zasięg nogi: biodro -89…145°). Lustro: Tools/Postacie3D/podglad/sim.py.
public class MapaPostac3DChodTests
{
    static Type Typ(string nazwa) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(nazwa)).First(t => t != null);
    static T Czytaj<T>(object o, string n) => (T)o.GetType().GetProperty(n).GetValue(o);
    static object Wywolaj(object o, string n, params object[] args) => o.GetType().GetMethod(n).Invoke(o, args);
    const float Wysokosc = .3f;
    // Zgięcie biodra w spacerze (symulacja, także z zacięciami): ok. -33…44°.
    const float MaxKatBiodra = 60f;

    GameObject korzen;

    [TearDown]
    public void Posprzataj()
    {
        if (korzen) UnityEngine.Object.DestroyImmediate(korzen);
    }

    // Co 47 klatek zacięcie 0,1…0,33 s (jak jitter w symulacji), poza tym 30 kl./s.
    static float Klatka(int f) => f % 47 == 23 ? .1f + .23f * (f * 37 % 11) / 10f : 1f / 30f;

    [TestCase("Pani Halina")]
    [TestCase("Basia")]
    [TestCase("Pan Zdzisław")]
    public void PodpartaStopaStoiPrzyZacieciachKlatek(string wzor)
    {
        korzen = new GameObject("Postać 3D testu");
        var p = (Component)Typ("Ember.Mapa.MapaPostac3D").GetMethod("Zbuduj").Invoke(null, new object[] { wzor, korzen.transform, Wysokosc });
        Assert.That(p, Is.Not.Null, $"{wzor}: brak modelu 3D w Resources/Postacie3D");
        float vn = Mathf.Min(.22f, Czytaj<float>(p, "PredkoscNaturalna"));
        // W bok, skosem w głąb, w głąb i z powrotem w dół: marsz, zwrot krokami w miejscu i ruszanie po zwrocie.
        Vector2[] trasa = { new Vector2(1f, 0f), new Vector2(1f, .36f).normalized, new Vector2(0f, 1f), new Vector2(-1f, -1f).normalized };
        Vector2 poz = Vector2.zero;
        float v = 0f, t = 0f, minKat = float.MaxValue, maxKat = float.MinValue;
        int zaciecia = 0;
        for (int f = 0; t < 20f; f++)
        {
            float dt = Klatka(f);
            if (dt > .05f) zaciecia++;
            t += dt;
            var kier = trasa[Mathf.Min(trasa.Length - 1, (int)(t / 5f))];
            // Prędkość jak MapaNpc.Krok: wolniej w głąb kadru, ruszanie dopiero po zwrocie w stronę trasy.
            float pred = vn * (float)Wywolaj(p, "SkalaPredkosci", kier, vn, 0f) * (float)Wywolaj(p, "GotowoscDoMarszu", kier);
            v = Mathf.MoveTowards(v, pred, vn / .35f * dt);
            var poprzednia = poz;
            poz += kier * v * dt;
            Wywolaj(p, "UstawPozycje", poz);
            Wywolaj(p, "Animuj", v, poz - poprzednia, dt, kier);
            if (v <= .01f) continue;
            foreach (var kat in new[] { Czytaj<float>(p, "KatLewejNogi"), Czytaj<float>(p, "KatPrawejNogi") })
            {
                minKat = Mathf.Min(minKat, kat); maxKat = Mathf.Max(maxKat, kat);
            }
        }
        float poslizg = Czytaj<float>(p, "PoslizgStopy"), podparcie = Czytaj<float>(p, "DlugoscPodparcia");
        int podparcia = Czytaj<int>(p, "CzystePodparcia");
        string opis = $"{wzor}: {zaciecia} zacięć klatki, poślizg {poslizg:F5} j. w {podparcia} podparciach (podparcie {podparcie:F3} j.), "
            + $"biodro {minKat:F1}…{maxKat:F1}°, najwęższy rozstaw stóp {Czytaj<float>(p, "MinRozstawStop"):F2}";
        TestContext.WriteLine(opis);
        Assert.That(zaciecia, Is.GreaterThan(5), opis);
        Assert.That(podparcia, Is.GreaterThan(10), opis);
        Assert.That(poslizg, Is.LessThanOrEqualTo(podparcie * .03f), opis);   // próg odbioru PlayMode (MapaScenariuszPostacie3D)
        Assert.That(minKat, Is.GreaterThan(-MaxKatBiodra), opis);
        Assert.That(maxKat, Is.LessThan(MaxKatBiodra), opis);
        Assert.That(Czytaj<float>(p, "MinRozstawStop"), Is.GreaterThan(0f), opis);
    }
}
