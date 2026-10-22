using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// T14: stragan i pierwsza sprzedaż. Typy gry leżą w Assembly-CSharp, więc test woła je po nazwie
// (jak MapaOgroduTests). Sprawdza transakcję wybranej partii co do monety, odrzucenie podwójnej
// i nieaktualnej oferty, zmianę ceny, limit monet, zapis/odczyt oraz układ panelu (LayoutValidator).
public class MapaStraganTests
{
    static Type Typ(string nazwa) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(nazwa)).FirstOrDefault(t => t != null);
    static object Pole(object o, string nazwa) => o.GetType().GetField(nazwa).GetValue(o);
    static void Pole(object o, string nazwa, object w) => o.GetType().GetField(nazwa).SetValue(o, w);

    readonly Dictionary<string, object> reguly = new Dictionary<string, object>();
    Delegate funkcjaRegul;
    object wizyta;

    [SetUp]
    public void PrzygotujWizyte() { wizyta = Activator.CreateInstance(Typ("GardenStallVisit"), "basia"); }

    object Regula(string id, string nazwa, int cena)
    {
        var r = Activator.CreateInstance(Typ("PlantRule"));
        Pole(r, "id", id); Pole(r, "name", nazwa); Pole(r, "productPrice", cena);
        reguly[id] = r;
        return r;
    }

    Delegate Reguly()
    {
        if (funkcjaRegul != null) return funkcjaRegul;
        var typRegul = Typ("PlantRule");
        Func<string, object> szukaj = id => id != null && reguly.TryGetValue(id, out var r) ? r : null;
        var p = Expression.Parameter(typeof(string), "id");
        var cialo = Expression.Convert(Expression.Invoke(Expression.Constant(szukaj), p), typRegul);
        return funkcjaRegul = Expression.Lambda(typeof(Func<,>).MakeGenericType(typeof(string), typRegul), cialo, p).Compile();
    }

    object Zapis(int monety, params (string gatunek, string jakosc, int ile)[] partie)
    {
        var zapis = Activator.CreateInstance(Typ("UnityGardenSave"));
        Pole(zapis, "coins", monety);
        Pole(zapis, "plants", Array.CreateInstance(Typ("GardenPlantState"), 0));
        var gatunki = partie.Select(p => p.gatunek).Distinct().ToArray();
        var stocki = Array.CreateInstance(Typ("GardenStock"), gatunki.Length);
        for (int i = 0; i < gatunki.Length; i++)
        {
            var s = Activator.CreateInstance(Typ("GardenStock"));
            Pole(s, "species", gatunki[i]);
            var moje = partie.Where(p => p.gatunek == gatunki[i]).ToArray();
            var loty = Array.CreateInstance(Typ("GardenCropLot"), moje.Length);
            int suma = 0;
            for (int k = 0; k < moje.Length; k++)
            {
                var lot = Activator.CreateInstance(Typ("GardenCropLot"));
                Pole(lot, "quality", moje[k].jakosc); Pole(lot, "count", moje[k].ile);
                loty.SetValue(lot, k); suma += moje[k].ile;
            }
            Pole(s, "lots", loty); Pole(s, "inventory", suma); Pole(s, "lotsInitialized", true);
            stocki.SetValue(s, i);
        }
        Pole(zapis, "stock", stocki);
        return zapis;
    }

    static object Wybor(string gatunek, string jakosc) => Activator.CreateInstance(Typ("GardenCropSelection"), gatunek, jakosc, null);

    object Oferta(object zapis, string gatunek, string jakosc, int ile) =>
        Typ("GardenStall").GetMethod("Quote").Invoke(null, new[] { zapis, Reguly(), Wybor(gatunek, jakosc), (object)ile, "basia" });

    bool Sprzedaj(object zapis, object oferta, out object paragon)
    {
        var args = new[] { zapis, Reguly(), oferta, null, wizyta };
        bool ok = (bool)Typ("GardenStall").GetMethod("Sell").Invoke(null, args);
        paragon = args[3];
        return ok;
    }

    static int Ile(object zapis, string gatunek, string jakosc) =>
        (int)Typ("GardenCropInventory").GetMethod("Count").Invoke(null, new[] { zapis, Wybor(gatunek, jakosc) });

    static int Cena(int baza, string jakosc) =>
        (int)(double)Typ("GardenCultivationRules").GetMethod("ItemUnitPrice").Invoke(null, new object[] { (double)baza, jakosc, 1.0 });

    static object Stragan(object zapis) => Pole(zapis, "stall");

    [Test]
    public void SprzedazWybranejPartiiPlaciRazCoDoMonety()
    {
        Regula("daisy", "Stokrotka", 4); Regula("rose", "Róża", 16);
        var zapis = Zapis(10, ("daisy", "plain", 4), ("daisy", "fine", 2), ("rose", "plain", 3));
        int cenaFine = Cena(4, "fine");
        var oferta = Oferta(zapis, "daisy", "fine", 2);
        Assert.That(Pole(oferta, "unitPrice"), Is.EqualTo(cenaFine), "cena za sztukę = katalog × jakość");
        Assert.That(Pole(oferta, "total"), Is.EqualTo((long)cenaFine * 2), "kwota widoczna przed potwierdzeniem");
        Assert.That((int)Pole(zapis, "coins"), Is.EqualTo(10), "sama oferta (anulowanie) nie zmienia monet");
        Assert.That(Ile(zapis, "daisy", "fine"), Is.EqualTo(2), "sama oferta nie zabiera plonów");

        Assert.That(Sprzedaj(zapis, oferta, out var paragon), Is.True);
        Assert.That((int)Pole(zapis, "coins"), Is.EqualTo(10 + cenaFine * 2), "monety zgadzają się co do monety");
        Assert.That(Ile(zapis, "daisy", "fine"), Is.EqualTo(0));
        Assert.That(Ile(zapis, "daisy", "plain"), Is.EqualTo(4), "inne partie tego gatunku nietknięte");
        Assert.That(Ile(zapis, "rose", "plain"), Is.EqualTo(3), "inne gatunki nietknięte");
        Assert.That(Pole(paragon, "firstSale"), Is.True, "pierwsza sprzedaż (zadanie samouczka) zaliczona");
        var stan = Stragan(zapis);
        Assert.That(Pole(stan, "firstSale"), Is.True);
        Assert.That(Pole(stan, "served"), Is.EqualTo(1));
        Assert.That(Pole(stan, "seq"), Is.EqualTo(1));

        // Podwójne dotknięcie: ta sama (już przyjęta) oferta nie płaci drugi raz.
        Assert.That(Sprzedaj(zapis, oferta, out _), Is.False);
        Assert.That((int)Pole(zapis, "coins"), Is.EqualTo(10 + cenaFine * 2));
        Assert.That(Pole(stan, "served"), Is.EqualTo(1));

        // Więcej niż w koszyku: oferta nieważna, sprzedaż odrzucona bez zmian.
        var zaDuzo = Oferta(zapis, "daisy", "plain", 5);
        Assert.That(Pole(zaDuzo, "available"), Is.EqualTo(4));
        Assert.That(Sprzedaj(zapis, zaDuzo, out _), Is.False);
        Assert.That(Ile(zapis, "daisy", "plain"), Is.EqualTo(4));

        // Druga sprzedaż: zwykła transakcja, bez drugiej „pierwszej sprzedaży”.
        int przed = (int)Pole(zapis, "coins");
        Assert.That(Sprzedaj(zapis, Oferta(zapis, "daisy", "plain", 3), out var drugi), Is.True);
        Assert.That((int)Pole(zapis, "coins"), Is.EqualTo(przed + 3 * Cena(4, "plain")));
        Assert.That(Pole(drugi, "firstSale"), Is.False, "nagroda/zadanie pierwszej sprzedaży tylko raz");
        Assert.That(Ile(zapis, "daisy", "plain"), Is.EqualTo(1));
        Assert.That(Pole(stan, "served"), Is.EqualTo(1), "kolejna partia w tej samej wizycie nie tworzy kolejnego klienta");
        Assert.That(Pole(drugi, "servedCustomer"), Is.False, "Kronika dostaje serve tylko raz na wizytę");
        wizyta = Activator.CreateInstance(Typ("GardenStallVisit"), "basia");
        Assert.That(Sprzedaj(zapis, Oferta(zapis, "daisy", "plain", 1), out var trzeci), Is.True);
        Assert.That(Pole(stan, "served"), Is.EqualTo(2), "zamknięcie i ponowne otwarcie zaczyna nową wizytę");
        Assert.That(Pole(trzeci, "servedCustomer"), Is.True);
        Assert.That(Pole(trzeci, "firstSale"), Is.False);
    }

    [Test]
    public void ZmienionaCenaILimitMonetNieSprzedajaPoCichu()
    {
        var roza = Regula("rose", "Róża", 16);
        var zapis = Zapis(100, ("rose", "plain", 3));
        var oferta = Oferta(zapis, "rose", "plain", 2);
        Pole(roza, "productPrice", 20);
        Assert.That(Sprzedaj(zapis, oferta, out var paragon), Is.False, "zmieniona cena wymaga nowej wyceny");
        StringAssert.Contains("Cena", (string)Pole(paragon, "message"));
        Assert.That((int)Pole(zapis, "coins"), Is.EqualTo(100));
        Assert.That(Ile(zapis, "rose", "plain"), Is.EqualTo(3));

        Pole(zapis, "coins", int.MaxValue - 5);
        Assert.That(Sprzedaj(zapis, Oferta(zapis, "rose", "plain", 3), out _), Is.False, "limit monet");
        Assert.That(Ile(zapis, "rose", "plain"), Is.EqualTo(3), "odrzucona sprzedaż nie zabiera plonów");
        Assert.That(Pole(Stragan(zapis), "seq"), Is.EqualTo(0));
        Assert.That(Pole(Stragan(zapis), "served"), Is.EqualTo(0), "odrzucone oferty nie zużywają wizyty");
        Assert.That(wizyta.GetType().GetProperty("served").GetValue(wizyta), Is.False);
    }

    [Test]
    public void SprzedazBezWizytyNieTworzyKlientaAZlyKlientNieKupuje()
    {
        Regula("daisy", "Stokrotka", 4);
        var zapis = Zapis(0, ("daisy", "plain", 3));
        wizyta = Activator.CreateInstance(Typ("GardenStallVisit"), "inny");
        Assert.That(Sprzedaj(zapis, Oferta(zapis, "daisy", "plain", 1), out _), Is.False);
        Assert.That(Pole(zapis, "coins"), Is.EqualTo(0));
        Assert.That(Ile(zapis, "daisy", "plain"), Is.EqualTo(3));
        wizyta = null;
        Assert.That(Sprzedaj(zapis, Oferta(zapis, "daisy", "plain", 1), out var paragon), Is.True);
        Assert.That(Pole(zapis, "coins"), Is.EqualTo(4));
        Assert.That(Pole(Stragan(zapis), "served"), Is.EqualTo(0));
        Assert.That(Pole(paragon, "servedCustomer"), Is.False);
    }

    [Test]
    public void NativeGardenLiczyKronikeRazNaWizytePrzyPelnejZaplacieZaKazdaPartie()
    {
        var go = new GameObject("Wizyty straganu testu"); go.SetActive(false);
        ScriptableObject ksiega = null;
        try
        {
            var ogrod = go.AddComponent(Typ("NativeGarden"));
            var status = new GameObject("Status", typeof(RectTransform), typeof(UnityEngine.UI.Text)); status.transform.SetParent(go.transform);
            Pole(ogrod, "statusLabel", status.GetComponent<UnityEngine.UI.Text>());
            var zapis = Zapis(0, ("daisy", "plain", 5)); Pole(ogrod, "state", zapis);
            var rabata = Activator.CreateInstance(Typ("GardenBed")); Pole(rabata, "rule", Regula("daisy", "Stokrotka", 4));
            var rabaty = Array.CreateInstance(Typ("GardenBed"), 1); rabaty.SetValue(rabata, 0); Pole(ogrod, "beds", rabaty);
            var kronika = go.AddComponent(Typ("GardenStory")); Pole(kronika, "garden", ogrod); Pole(ogrod, "story", kronika);
            ksiega = ScriptableObject.CreateInstance(Typ("GardenStoryBook")); Pole(kronika, "book", ksiega);
            var zadania = Array.CreateInstance(Typ("GardenStoryTask"), 2);
            for (int i = 0; i < 2; i++)
            {
                var zadanie = Activator.CreateInstance(Typ("GardenStoryTask"));
                Pole(zadanie, "kind", i == 0 ? "serve" : "sell"); Pole(zadanie, "count", 100); zadania.SetValue(zadanie, i);
            }
            var rozdzial = Activator.CreateInstance(Typ("GardenStoryChapter")); Pole(rozdzial, "id", "wizyty"); Pole(rozdzial, "tasks", zadania);
            var rozdzialy = Array.CreateInstance(Typ("GardenStoryChapter"), 1); rozdzialy.SetValue(rozdzial, 0); Pole(ksiega, "chapters", rozdzialy);
            Typ("GardenStory").GetMethod("Ensure").Invoke(kronika, null);
            Func<bool> sprzedaj = () => (bool)Typ("NativeGarden").GetMethod("SellAtStall").Invoke(ogrod, new[] { Oferta(zapis, "daisy", "plain", 1), null, null });
            Func<int, int> postep = i => (int)Typ("GardenStory").GetMethod("TaskProgress").Invoke(kronika, new object[] { i });
            Assert.That(sprzedaj(), Is.True, "transakcja bez panelu płaci, ale nie tworzy wizyty");
            Assert.That(postep(0), Is.EqualTo(0));
            Typ("NativeGarden").GetMethod("BeginStallVisit").Invoke(ogrod, new object[] { "basia" });
            Assert.That(postep(0), Is.EqualTo(0), "samo otwarcie bez sprzedaży nie nalicza");
            Assert.That(sprzedaj(), Is.True);
            Typ("NativeGarden").GetMethod("BeginStallVisit").Invoke(ogrod, new object[] { "basia" });
            Assert.That(sprzedaj(), Is.True);
            Assert.That(Pole(Stragan(zapis), "served"), Is.EqualTo(1));
            Assert.That(postep(0), Is.EqualTo(1), "dwie partie i ponowne pokazanie otwartego panelu to jedno serve");
            Typ("NativeGarden").GetMethod("EndStallVisit").Invoke(ogrod, null);
            Typ("NativeGarden").GetMethod("BeginStallVisit").Invoke(ogrod, new object[] { "basia" });
            Assert.That(sprzedaj(), Is.True);
            Assert.That(postep(0), Is.EqualTo(2));
            Assert.That(postep(1), Is.EqualTo(16), "sell nadal liczy pełną kwotę każdej z czterech transakcji");
            Assert.That(Pole(zapis, "coins"), Is.EqualTo(16));
            Assert.That(Pole(zapis, "carePoints"), Is.EqualTo(0));
        }
        finally { UnityEngine.Object.DestroyImmediate(go); if (ksiega) UnityEngine.Object.DestroyImmediate(ksiega); }
    }

    [Test]
    public void StanStraganuPrzetrwaZapisIStaryProfil()
    {
        Regula("daisy", "Stokrotka", 4);
        var zapis = Zapis(10, ("daisy", "plain", 5));
        Assert.That(Sprzedaj(zapis, Oferta(zapis, "daisy", "plain", 2), out _), Is.True);
        var typZapisu = Typ("UnityGardenSave");
        var json = JsonUtility.ToJson(zapis);
        var wczytany = JsonUtility.FromJson(json, typZapisu);
        Assert.That((int)Pole(wczytany, "coins"), Is.EqualTo(10 + 2 * Cena(4, "plain")));
        Assert.That(Ile(wczytany, "daisy", "plain"), Is.EqualTo(3));
        var stan = Stragan(wczytany);
        Assert.That(Pole(stan, "firstSale"), Is.True);
        Assert.That(Pole(stan, "served"), Is.EqualTo(1));
        Assert.That(Pole(stan, "seq"), Is.EqualTo(1));
        // Oferta sprzed przeładowania (seq 0) jest nieaktualna także po wczytaniu.
        var stara = Activator.CreateInstance(Typ("GardenStallOffer"), 0, Wybor("daisy", "plain"), 1, 3, Cena(4, "plain"), "basia");
        Assert.That(Sprzedaj(wczytany, stara, out _), Is.False);

        // Profil sprzed T14 (bez pola stall) dostaje pusty stan; licznik obsłużonych > 0 oznacza zaliczoną sprzedaż.
        var stary = JsonUtility.FromJson(json.Replace("\"stall\"", "\"stallUsuniety\""), typZapisu);
        var ensure = Typ("GardenStall").GetMethod("Ensure");
        var nowy = ensure.Invoke(null, new[] { stary });
        Assert.That(Pole(nowy, "firstSale"), Is.False);
        Pole(nowy, "served", 2); Pole(nowy, "firstSale", false);
        Assert.That(Pole(ensure.Invoke(null, new[] { stary }), "firstSale"), Is.True);
    }

    // LayoutValidator T14 (wygląd R04): karta oferty ≥ 52 dp, przyciski ≥ 48 dp, tekst ≥ 11 dp, arkusz nie
    // zasłania obrazu straganu, nic nie wychodzi poza panel. Kanwy jak CanvasScaler (1080x2340, match 0,5)
    // dla trzech ekranów, obie zakładki (Kup, Sprzedaj), 0/1/4 karty, sprite'y atlasu Assets/Art/Mapa/UI/ui_atlas.png.
    [Test]
    public void UkladStraganuSpelniaWalidator()
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Baloo2-Bold.ttf");
        var typSprite = Typ("Ember.Mapa.MapaUiSprite");
        var sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Mapa/UI/ui_atlas.png").OfType<Sprite>().ToArray();
        var zestaw = Array.CreateInstance(typSprite, sprite.Length);
        for (int i = 0; i < sprite.Length; i++)
        {
            var w = Activator.CreateInstance(typSprite);
            Pole(w, "nazwa", sprite[i].name);
            Pole(w, "sprite", sprite[i]);
            zestaw.SetValue(w, i);
        }
        var nazwy = sprite.Select(s => s.name).ToArray();
        foreach (var n in new[] { "stragan", "arkusz", "karta", "karta_wybrana", "kafel", "zamknij", "zakladka", "zakladka_aktywna", "linia", "przycisk_zielony" })
            Assert.That(nazwy, Does.Contain(n), "zestaw UI ma sprite " + n);
        var arkusz = sprite.FirstOrDefault(s => s.name == "arkusz");
        Assert.That(font && arkusz && arkusz.border.x > 0, Is.True, "czcionka gry i arkusz 9-slice z obramowaniem");
        Assert.That(sprite.Select(s => s.texture).Distinct().Count(), Is.EqualTo(1), "cały zestaw UI w jednym atlasie (batching HUD)");
        var ekrany = new[] { (w: 1080f, h: 2340f, dp: 2.625f), (w: 1080f, h: 1920f, dp: 2.625f), (w: 720f, h: 1600f, dp: 2f) };
        var typ = Typ("Ember.Mapa.MapaStragan");
        var metoda = typ.GetMethod("UkladTestowy");
        var bledy = new List<string>();
        foreach (var e in ekrany)
            foreach (bool sprzedaz in new[] { true, false })
                foreach (int kart in new[] { 0, 1, 4 })
                {
                    float skala = Mathf.Sqrt(e.w / 1080f * (e.h / 2340f));
                    var go = new GameObject("Test straganu");
                    try
                    {
                        var komponent = go.AddComponent(typ);
                        var wynik = (string[])metoda.Invoke(komponent, new object[] { font, zestaw, new Vector2(e.w / skala, e.h / skala), kart, e.dp / skala, sprzedaz });
                        bledy.AddRange(wynik.Select(b => $"{e.w}x{e.h}, {(sprzedaz ? "Sprzedaj" : "Kup")}, kart {kart}: {b}"));
                    }
                    finally { UnityEngine.Object.DestroyImmediate(go); }
                }
        Assert.That(bledy, Is.Empty, string.Join("\n", bledy));
    }
}
