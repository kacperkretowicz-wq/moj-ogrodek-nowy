using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using NUnit.Framework;
using UnityEngine;

// Rytm dnia (23.10.2026): świeży plon, dojrzała roślina bez kary za czekanie, prezent dnia co 20 h bez serii.
// Typy gry przez refleksję (asmdef testów bez referencji), czas jawny jak w CzasIPodlewanieTests.
public class RytmDniaTests
{
    const double Teraz = 1792497540000, Godzina = 3600000;
    static Type Typ(string nazwa) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(nazwa)).First(t => t != null);
    static object Pole(object o, string nazwa) => o.GetType().GetField(nazwa).GetValue(o);
    static void Pole(object o, string nazwa, object wartosc) => o.GetType().GetField(nazwa).SetValue(o, wartosc);
    static object Nowy(string typ, params (string pole, object wartosc)[] pola)
    {
        var o = Activator.CreateInstance(Typ(typ));
        foreach (var p in pola) Pole(o, p.pole, p.wartosc);
        return o;
    }
    static object Statyczna(string typ, string nazwa, params object[] args) => Typ(typ).GetMethod(nazwa).Invoke(null, args);
    static object Zapis(double czas, params string[] gatunki)
    {
        var rabaty = Array.CreateInstance(Typ("GardenPlantState"), 6);
        for (int i = 0; i < 6; i++)
            rabaty.SetValue(Nowy("GardenPlantState", ("species", gatunki.Length > 0 ? gatunki[i % gatunki.Length] : "daisy"), ("growth", .4f), ("moisture", 40f)), i);
        var zapis = Nowy("UnityGardenSave", ("plants", rabaty));
        Statyczna("GardenCultivationClock", "Ensure", zapis, czas);
        return zapis;
    }
    static object Rabata(object zapis, int i = 0) => ((Array)Pole(zapis, "plants")).GetValue(i);
    // Func<string, PlantRule> z ceną nasion i czasem wzrostu; gatunek spoza listy = brak reguły.
    static Delegate Reguly(params (string id, int cena, float minuty)[] gatunki)
    {
        var typ = Typ("PlantRule");
        var mapa = new Dictionary<string, object>();
        foreach (var g in gatunki)
            mapa[g.id] = Nowy("PlantRule", ("id", g.id), ("seedPrice", g.cena), ("growMinutes", g.minuty), ("dryRate", 4f), ("moistureMin", 25f), ("moistureMax", 75f));
        Func<string, object> szukaj = s => s != null && mapa.TryGetValue(s, out var r) ? r : null;
        var p = Expression.Parameter(typeof(string));
        var cialo = Expression.Convert(Expression.Invoke(Expression.Constant(szukaj), p), typ);
        return Expression.Lambda(typeof(Func<,>).MakeGenericType(typeof(string), typ), cialo, p).Compile();
    }
    static Delegate Stokrotka() => Reguly(("daisy", 4, 12f));
    static object Rozdzial(int nr) => Nowy("GardenStoryState", ("chapter", nr));
    static int Nasiona(object zapis, string gatunek)
    {
        foreach (var s in (Array)Pole(zapis, "stock")) if ((string)Pole(s, "species") == gatunek) return (int)Pole(s, "seeds");
        return 0;
    }
    static object Odbierz(object zapis, double czas, int stopien, Predicate<string> mozna, Delegate reguly) =>
        Statyczna("GardenDailyGift", "Claim", zapis, czas, stopien, mozna, reguly);

    [Test]
    public void SwiezyPlonTrwaDwieGodzinyTylkoWUprawachOdGodziny()
    {
        bool Swiezy(double gotowa, double zbior, double minuty) => (bool)Statyczna("GardenCultivationRules", "FreshHarvest", gotowa, zbior, minuty);
        Assert.That(Swiezy(Teraz, Teraz, 60), Is.True);
        Assert.That(Swiezy(Teraz, Teraz + 2 * Godzina, 60), Is.True, "granica 2 h włącznie");
        Assert.That(Swiezy(Teraz, Teraz + 2 * Godzina + 1, 60), Is.False);
        Assert.That(Swiezy(Teraz, Teraz - 60000, 300), Is.True, "zegar cofnięty o minutę nie odbiera premii");
        Assert.That(Swiezy(Teraz, Teraz, 59), Is.False, "krótkie uprawy zbiera się w tej samej sesji");
        Assert.That(Swiezy(0, Teraz, 300), Is.False, "stary zapis bez chwili dojrzenia: bez premii");
        Assert.That(Swiezy(double.NaN, Teraz, 300), Is.False);
        string Wyzej(string q) => (string)Statyczna("GardenCultivationRules", "HigherQuality", q);
        Assert.That(new[] { "weak", "plain", "fine", "grand" }.Select(Wyzej), Is.EqualTo(new[] { "plain", "fine", "grand", "grand" }));
    }

    [Test]
    public void DojrzalaRoslinaZapisujeChwileDojrzeniaICzekaBezSchnieciaIStresu()
    {
        var zapis = Zapis(Teraz);
        var p = Rabata(zapis);
        Pole(p, "growth", .999f); Pole(p, "careTracked", true); Pole(p, "cycleId", 1L);
        var wynik = Statyczna("GardenCultivationClock", "Advance", zapis, Stokrotka(), Teraz + 5000, null);
        Assert.That(Pole(wynik, "newlyReady"), Is.EqualTo(1));
        Assert.That((float)Pole(p, "growth"), Is.EqualTo(1f));
        Assert.That(Pole(p, "readyAtMs"), Is.EqualTo(Teraz + 5000), "koniec kroku, w którym roślina dojrzała");
        float wilgotnosc = (float)Pole(p, "moisture");
        Pole(p, "moisture", 5f);   // sucha ziemia: rosnąca roślina zbierałaby stres
        Statyczna("GardenCultivationClock", "Advance", zapis, Stokrotka(), Teraz + 8 * Godzina, null);
        Assert.That(Pole(p, "moisture"), Is.EqualTo(5f), "dojrzała roślina nie schnie");
        Assert.That(Pole(p, "stressTotal"), Is.EqualTo(0.0), "ani nie zbiera stresu, gdy czeka na zbiór");
        Assert.That(Pole(p, "readyAtMs"), Is.EqualTo(Teraz + 5000));
        Assert.That(wilgotnosc, Is.LessThan(40f), "roślina schła, dopóki rosła");
    }

    [Test]
    public void DojrzenieWNieobecnosciMaPrawdziwaChwileBezPremiiPoPowrocie()
    {
        var zapis = Zapis(Teraz);
        var p = Rabata(zapis);
        Pole(p, "growth", .9f);
        Statyczna("GardenCultivationClock", "Advance", zapis, Stokrotka(), Teraz + 10 * Godzina, null);
        double gotowa = (double)Pole(p, "readyAtMs");
        Assert.That(gotowa, Is.GreaterThan(Teraz).And.LessThan(Teraz + Godzina), "dojrzała w pierwszych minutach nieobecności");
        Assert.That((bool)Statyczna("GardenCultivationRules", "FreshHarvest", gotowa, Teraz + 10 * Godzina, 300.0), Is.False);
    }

    [Test]
    public void NaprawaZegaraPrzesuwaChwileDojrzeniaIPrezentDnia()
    {
        const double blad = 5 * Godzina;
        var zapis = Zapis(Teraz + blad);
        var p = Rabata(zapis);
        Pole(p, "readyAtMs", Teraz + blad - 60000);
        Pole(Rabata(zapis, 1), "readyAtMs", Teraz - Godzina);
        Pole(zapis, "lastDailyGiftAtMs", Teraz + blad - 1000);
        var wynik = Statyczna("GardenCultivationClock", "Advance", zapis, Stokrotka(), Teraz, null);
        Assert.That(Pole(wynik, "clockRepaired"), Is.True);
        Assert.That(Pole(p, "readyAtMs"), Is.EqualTo(Teraz), "termin z przyszłości wraca do teraz, okno świeżości zostaje");
        Assert.That(Pole(Rabata(zapis, 1), "readyAtMs"), Is.EqualTo(Teraz - Godzina), "przeszła chwila bez zmian");
        Assert.That(Pole(zapis, "lastDailyGiftAtMs"), Is.EqualTo(Teraz - 1000), "odbiór przesunięty jak u królika");
        Pole(zapis, "story", Rozdzial(1));
        Assert.That((bool)Statyczna("GardenDailyGift", "Available", zapis, Teraz + Godzina), Is.False, "cofnięcie zegara nie daje drugiego prezentu");
        Statyczna("GardenCultivationClock", "Advance", zapis, Stokrotka(), Teraz, null);
        Assert.That(Pole(zapis, "lastDailyGiftAtMs"), Is.EqualTo(Teraz - 1000), "naprawa idempotentna");
    }

    [Test]
    public void NowyCyklUprawyZerujeChwileDojrzenia()
    {
        var zapis = Zapis(Teraz);
        var p = Rabata(zapis);
        Pole(p, "readyAtMs", Teraz - Godzina);
        Statyczna("GardenHarvestState", "Begin", zapis, p, Teraz, true);
        Assert.That(Pole(p, "readyAtMs"), Is.EqualTo(0.0), "wieloletnia odrasta bez starej chwili dojrzenia");
    }

    [Test]
    public void StaryZapisBezNowychPolCzytaSieJakoBrakIPrzechodziZapisIOdczyt()
    {
        var zapis = Zapis(Teraz);
        Pole(zapis, "lastDailyGiftAtMs", Teraz); Pole(zapis, "dailyGifts", 4); Pole(Rabata(zapis), "readyAtMs", Teraz);
        var json = JsonUtility.ToJson(zapis);
        Assert.That(json, Does.Contain("\"lastDailyGiftAtMs\"").And.Contain("\"dailyGifts\"").And.Contain("\"readyAtMs\""));
        // Profil sprzed rytmu dnia: klucze pod inną nazwą (jak MapaStraganTests), JsonUtility je pomija.
        var stary = json.Replace("\"lastDailyGiftAtMs\"", "\"lastDailyGiftAtMsUsuniety\"").Replace("\"dailyGifts\"", "\"dailyGiftsUsuniety\"")
            .Replace("\"readyAtMs\"", "\"readyAtMsUsuniety\"");
        var odczyt = JsonUtility.FromJson(stary, Typ("UnityGardenSave"));
        Assert.That(Pole(odczyt, "lastDailyGiftAtMs"), Is.EqualTo(0.0));
        Assert.That(Pole(odczyt, "dailyGifts"), Is.EqualTo(0));
        Assert.That(Pole(Rabata(odczyt), "readyAtMs"), Is.EqualTo(0.0));

        string katalog = Path.Combine(Path.GetTempPath(), "Ogrodek-RytmDnia-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(katalog);
        try
        {
            string plik = Path.Combine(katalog, "save.json");
            Pole(zapis, "lastDailyGiftAtMs", Teraz - Godzina); Pole(zapis, "dailyGifts", 3);
            Pole(Rabata(zapis), "readyAtMs", Teraz - 60000);
            var repo = Activator.CreateInstance(Typ("GardenSaveRepository"), plik, null);
            repo.GetType().GetMethod("Write").Invoke(repo, new[] { zapis });
            var wczytany = Activator.CreateInstance(Typ("GardenSaveRepository"), plik, null);
            var dane = wczytany.GetType().GetMethod("Load").Invoke(wczytany, null);
            Assert.That(Pole(dane, "lastDailyGiftAtMs"), Is.EqualTo(Teraz - Godzina));
            Assert.That(Pole(dane, "dailyGifts"), Is.EqualTo(3));
            Assert.That(Pole(Rabata(dane), "readyAtMs"), Is.EqualTo(Teraz - 60000));

            File.WriteAllText(plik, new System.Text.RegularExpressions.Regex("\"readyAtMs\":\\s*[0-9.Ee+]+").Replace(File.ReadAllText(plik), "\"readyAtMs\": -5.0", 1));
            Assert.That(File.ReadAllText(plik), Does.Contain("\"readyAtMs\": -5.0"));
            var zly = Activator.CreateInstance(Typ("GardenSaveRepository"), plik, null);
            zly.GetType().GetMethod("Load").Invoke(zly, null);
            Assert.That(zly.GetType().GetProperty("FoundUnreadable").GetValue(zly), Is.True, "ujemna chwila dojrzenia to uszkodzony zapis");
        }
        finally { Directory.Delete(katalog, true); }
    }

    [Test]
    public void PrezentDniaOdRozdzialuJedenRazNaDwadziesciaGodzinBezSerii()
    {
        var zapis = Zapis(Teraz, "tulip", "tulip", "daisy", "radish", "tulip", "daisy");
        var reguly = Reguly(("tulip", 8, 30f), ("daisy", 0, 15f), ("radish", 3, 12f));
        Predicate<string> wszystko = s => true;
        Pole(zapis, "story", Rozdzial(0));
        Assert.That(Odbierz(zapis, Teraz, 1, wszystko, reguly), Is.Null, "samouczek (rozdział 1) bez prezentu");
        Pole(zapis, "story", Rozdzial(1));
        int monety = (int)Pole(zapis, "coins");
        var paragon = Odbierz(zapis, Teraz, 3, wszystko, reguly);
        Assert.That(paragon, Is.Not.Null);
        Assert.That(Pole(paragon, "coins"), Is.EqualTo(30), "15 + 5 × stopień");
        Assert.That(Pole(paragon, "species"), Is.EqualTo("tulip"), "najczęstszy gatunek rabat");
        Assert.That(Pole(paragon, "seeds"), Is.EqualTo(2));
        Assert.That(Pole(paragon, "number"), Is.EqualTo(1));
        Assert.That(Pole(zapis, "coins"), Is.EqualTo(monety + 30));
        Assert.That(Nasiona(zapis, "tulip"), Is.EqualTo(2));
        Assert.That(Pole(zapis, "lastDailyGiftAtMs"), Is.EqualTo(Teraz));
        Assert.That(Odbierz(zapis, Teraz + 20 * Godzina - 1, 3, wszystko, reguly), Is.Null, "przed upływem 20 h");
        Assert.That(Pole(zapis, "coins"), Is.EqualTo(monety + 30));
        var drugi = Odbierz(zapis, Teraz + 3 * 24 * Godzina, 30, wszystko, reguly);
        Assert.That(Pole(drugi, "coins"), Is.EqualTo(65), "monety rosną do stopnia 10");
        Assert.That(Pole(drugi, "number"), Is.EqualTo(2), "przerwa kilku dni niczego nie odbiera");
        Assert.That(Nasiona(zapis, "tulip"), Is.EqualTo(4));
    }

    [Test]
    public void PrezentDniaBezGatunkuDoSadzeniaDajeSameMonety()
    {
        var zapis = Zapis(Teraz, "daisy", "rose");
        Pole(zapis, "story", Rozdzial(2));
        var reguly = Reguly(("daisy", 0, 15f), ("rose", 25, 300f));
        var paragon = Odbierz(zapis, Teraz, 1, s => s != "rose", reguly);
        Assert.That(Pole(paragon, "coins"), Is.EqualTo(20));
        Assert.That(Pole(paragon, "seeds"), Is.EqualTo(0), "stokrotka gratis i zamknięta róża: bez nasion");
        Assert.That((string)Pole(paragon, "species"), Is.Empty);
        Assert.That(Nasiona(zapis, "rose"), Is.EqualTo(0));
        Assert.That(Statyczna("GardenDailyGift", "Species", zapis, (Predicate<string>)(s => true), Reguly(("daisy", 2, 15f), ("rose", 25, 300f))),
            Is.EqualTo("daisy"), "remis 3:3 — pierwszy alfabetycznie");
    }

    // Tablica próśb: prośby Basi i Zdzisława w zapisie (addytywnie), ich terminy wymiany w naprawie zegara i Validate.
    static object ProsbyZBasia(object zapis, double termin)
    {
        var stan = Nowy("GardenNeighborOrderState");
        var inne = Array.CreateInstance(Typ("GardenNeighborOrder"), 1);
        inne.SetValue(Nowy("GardenNeighborOrder", ("id", 1), ("itemId", "tulip"), ("count", 5), ("reward", 60), ("resident", "basia"), ("nextSwapAtMs", termin)), 0);
        Pole(stan, "others", inne);
        Pole(zapis, "neighborOrders", stan);
        return ((Array)Pole(stan, "others")).GetValue(0);
    }

    [Test]
    public void TablicaProsbStaryZapisBezBasiIZdzislawaToPustaTablica()
    {
        var zapis = Zapis(Teraz);
        ProsbyZBasia(zapis, Teraz);
        var json = JsonUtility.ToJson(zapis).Replace("\"others\"", "\"othersUsuniete\"");
        var stan = Pole(JsonUtility.FromJson(json, Typ("UnityGardenSave")), "neighborOrders");
        var inne = (Array)Pole(stan, "others");
        Assert.That(inne, Is.Not.Null);
        Assert.That(inne.Length, Is.EqualTo(0), "stary profil: Ensure dopisze prośby od rozdziału 3");
        var odczyt = JsonUtility.FromJson(JsonUtility.ToJson(zapis), Typ("UnityGardenSave"));
        var basia = ((Array)Pole(Pole(odczyt, "neighborOrders"), "others")).GetValue(0);
        Assert.That(Pole(basia, "resident"), Is.EqualTo("basia"));
        Assert.That(Pole(basia, "count"), Is.EqualTo(5));
    }

    [Test]
    public void NaprawaZegaraPrzesuwaTerminWymianyProsbyBasi()
    {
        const double blad = 2 * Godzina;
        var zapis = Zapis(Teraz + blad);
        var basia = ProsbyZBasia(zapis, Teraz + blad + 10 * 60000);
        Statyczna("GardenCultivationClock", "Advance", zapis, Stokrotka(), Teraz, null);
        Assert.That(Pole(basia, "nextSwapAtMs"), Is.EqualTo(Teraz + 10 * 60000), "zostaje 10 min z 30");
    }

    [Test]
    public void UjemnyTerminWymianyProsbyMieszkancaToUszkodzonyZapis()
    {
        string katalog = Path.Combine(Path.GetTempPath(), "Ogrodek-Tablica-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(katalog);
        try
        {
            string plik = Path.Combine(katalog, "save.json");
            var zapis = Zapis(Teraz);
            ProsbyZBasia(zapis, -5);
            var repo = Activator.CreateInstance(Typ("GardenSaveRepository"), plik, null);
            repo.GetType().GetMethod("Write").Invoke(repo, new[] { zapis });
            var odczyt = Activator.CreateInstance(Typ("GardenSaveRepository"), plik, null);
            Assert.That(odczyt.GetType().GetMethod("Load").Invoke(odczyt, null), Is.Null);
            Assert.That(odczyt.GetType().GetProperty("FoundUnreadable").GetValue(odczyt), Is.True);
        }
        finally { Directory.Delete(katalog, true); }
    }

    [Test]
    public void KartaPrezentuDniaNieLaczySieZPostepemIPokazujeNasiona()
    {
        var typParagonu = Typ("GardenDailyGiftReceipt");
        object Paragon(int nr) => Activator.CreateInstance(typParagonu, nr, 30, "tulip", 2);
        var dane = Typ("Ember.Mapa.MapaNagrodaDane");
        var prezent = dane.GetMethod("PrezentDnia").Invoke(null, new[] { Paragon(1) });
        Assert.That(dane.GetProperty("Prezent").GetValue(prezent), Is.True);
        Assert.That(dane.GetProperty("Nasiona").GetValue(prezent), Is.EqualTo(2));
        Assert.That(dane.GetField("Monety").GetValue(prezent), Is.EqualTo(30));
        var kolejka = Activator.CreateInstance(Typ("Ember.Mapa.MapaKolejkaNagrod"));
        var dodaj = kolejka.GetType().GetMethod("Dodaj");
        Assert.That(dodaj.Invoke(kolejka, new[] { prezent }), Is.True);
        Assert.That(dodaj.Invoke(kolejka, new[] { dane.GetMethod("PrezentDnia").Invoke(null, new[] { Paragon(1) }) }), Is.False, "ten sam prezent raz");
        Assert.That(dodaj.Invoke(kolejka, new[] { dane.GetMethod("PrezentDnia").Invoke(null, new[] { Paragon(2) }) }), Is.True);
        Assert.That(kolejka.GetType().GetProperty("Liczba").GetValue(kolejka), Is.EqualTo(2), "osobne karty, bez łączenia");
    }
}
