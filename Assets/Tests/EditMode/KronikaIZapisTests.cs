using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// B1: Kronika 1.0 używa tylko rodzajów zadań, które gra liczy; rozdział z innym zadaniem pokazuje
// „Kronika: ciąg dalszy wkrótce” bez wyjątku i bez nagrody. B2: nieczytelny zapis zostaje skopiowany przed
// pierwszym nadpisaniem, nieznany gatunek na rabacie staje się pustą rabatką stokrotek. B8: nowy profil losuje seed.
// Typy gry leżą w Assembly-CSharp, więc test woła je po nazwie (jak MapaStraganTests). Pliki tylko w katalogu tymczasowym.
public class KronikaIZapisTests
{
    static Type Typ(string nazwa) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(nazwa)).FirstOrDefault(t => t != null);
    static object Pole(object o, string nazwa) => o.GetType().GetField(nazwa).GetValue(o);
    static void Pole(object o, string nazwa, object w) => o.GetType().GetField(nazwa).SetValue(o, w);
    static object Wlasciwosc(object o, string nazwa) => o.GetType().GetProperty(nazwa).GetValue(o);
    static object Wywolaj(object o, string nazwa, params object[] argumenty) => o.GetType().GetMethod(nazwa).Invoke(o, argumenty);
    static bool Liczone(object zadanie) => (bool)Typ("GardenStory").GetMethod("Supported").Invoke(null, new[] { zadanie });

    static Array Tablica(string typ, params object[] elementy)
    {
        var t = Array.CreateInstance(Typ(typ), elementy.Length);
        for (int i = 0; i < elementy.Length; i++) t.SetValue(elementy[i], i);
        return t;
    }

    static object Nowy(string typ, params (string pole, object w)[] pola)
    {
        var o = Activator.CreateInstance(Typ(typ));
        foreach (var p in pola) Pole(o, p.pole, p.w);
        return o;
    }

    static object Repozytorium(string sciezka, Predicate<string> znane = null) => Activator.CreateInstance(Typ("GardenSaveRepository"), sciezka, znane);

    static object PoprawnyZapis(int monety, params string[] gatunki)
    {
        if (gatunki.Length == 0) gatunki = new[] { "rose", "daisy", "sunflower", "lavender", "pansy", "tulip" };
        var zapis = Nowy("UnityGardenSave", ("coins", monety), ("plants", Tablica("GardenPlantState", gatunki.Select(g => Nowy("GardenPlantState", ("species", g))).ToArray())));
        Typ("GardenProgressionRules").GetMethod("Ensure").Invoke(null, new[] { zapis });
        return zapis;
    }

    static object Rosliny(object zapis, int i) => ((Array)Pole(zapis, "plants")).GetValue(i);
    string[] Kopie() => Directory.GetFiles(katalog, "*.nieczytelny-*");

    string katalog;
    GameObject ogrod;
    ScriptableObject ksiegaTestu;

    [SetUp]
    public void SetUp()
    {
        katalog = Path.Combine(Path.GetTempPath(), "Ogrodek-Kronika-Zapis-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(katalog);
    }

    [TearDown]
    public void TearDown()
    {
        if (ogrod) UnityEngine.Object.DestroyImmediate(ogrod);
        if (ksiegaTestu) UnityEngine.Object.DestroyImmediate(ksiegaTestu);
        if (Directory.Exists(katalog)) Directory.Delete(katalog, true);
    }

    [Test]
    public void KronikaUzywaTylkoZadanLiczonychWTejWersji()
    {
        var ksiega = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/GardenStoryBook.asset");
        Assert.That(ksiega, Is.Not.Null, "GardenStoryBook.asset (tę księgę czyta GardenStory w scenie)");
        var rozdzialy = (Array)Pole(ksiega, "chapters");
        var zrodlo = JsonUtility.FromJson(File.ReadAllText("Assets/Data/GardenStorySource.json"), Typ("GardenStorySource"));
        var wzory = (Array)Pole(zrodlo, "chapters");
        Assert.That(rozdzialy.Length, Is.EqualTo(14), "liczba rozdziałów bez zmian");
        Assert.That(wzory.Length, Is.EqualTo(rozdzialy.Length), "asset i JSON mają te same rozdziały");
        string kod = string.Join("\n", Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
        for (int r = 0; r < rozdzialy.Length; r++)
        {
            object rozdzial = rozdzialy.GetValue(r), wzor = wzory.GetValue(r);
            string id = (string)Pole(rozdzial, "id");
            foreach (var pole in new[] { "id", "title", "teller", "letter" }) Assert.That(Pole(rozdzial, pole), Is.EqualTo(Pole(wzor, pole)), id + "/" + pole);
            object nagroda = Pole(rozdzial, "reward"), nagrodaWzor = Pole(wzor, "reward");
            foreach (var pole in new[] { "coins", "wisdom", "dew", "text" }) Assert.That(Pole(nagroda, pole), Is.EqualTo(Pole(nagrodaWzor, pole)), id + "/reward." + pole);
            Array zadania = (Array)Pole(rozdzial, "tasks"), zadaniaWzor = (Array)Pole(wzor, "tasks");
            Assert.That(zadania.Length, Is.EqualTo(zadaniaWzor.Length), id);
            for (int z = 0; z < zadania.Length; z++)
            {
                object zadanie = zadania.GetValue(z);
                foreach (var pole in new[] { "kind", "text", "icon", "count", "stateCheck" }) Assert.That(Pole(zadanie, pole), Is.EqualTo(Pole(zadaniaWzor.GetValue(z), pole)), id + "/" + pole);
                string rodzaj = (string)Pole(zadanie, "kind");
                int ile = (int)Pole(zadanie, "count");
                Assert.That(Liczone(zadanie), Is.True, id + ": rodzaj „" + rodzaj + "” liczony w tej wersji");
                if (!(bool)Pole(zadanie, "stateCheck")) StringAssert.Contains("Record(\"" + rodzaj + "\"", kod, id + ": gra nagrywa „" + rodzaj + "”");
                Assert.That(ile, Is.GreaterThan(0), id);
                Assert.That(rodzaj, Is.Not.EqualTo("decor"), id + ": ozdoby wracają dopiero z T26");
                if (rodzaj == "plots") Assert.That(ile, Is.LessThanOrEqualTo(16), id + ": mapa ma najwyżej 16 rabat");
                if (rodzaj == "species") Assert.That(ile, Is.LessThanOrEqualTo(22), id + ": wersja 1.0 ma 22 gatunki");
            }
        }
    }

    [Test]
    public void ZadanieSpozaWersjiPokazujeCiagDalszyWkrotce()
    {
        ogrod = new GameObject("Kronika testu");
        ogrod.SetActive(false);   // bez Awake i bez dostępu do profilu gracza
        var garden = ogrod.AddComponent(Typ("NativeGarden"));
        var story = ogrod.AddComponent(Typ("GardenStory"));
        var zapis = Nowy("UnityGardenSave", ("coins", 40), ("plants", Tablica("GardenPlantState")));
        Pole(garden, "state", zapis);
        var posadz = Nowy("GardenStoryTask", ("kind", "plant"), ("count", 1), ("text", "Posadź 1 roślinę"));
        var ozdoby = Nowy("GardenStoryTask", ("kind", "decor"), ("count", 2), ("text", "Postaw 2 ozdoby w ogrodzie"), ("stateCheck", true));
        var rozdzial = Nowy("GardenStoryChapter", ("id", "proba"), ("title", "Próba"),
            ("tasks", Tablica("GardenStoryTask", posadz, ozdoby)), ("reward", Nowy("GardenStoryReward", ("coins", 50), ("wisdom", 10))));
        ksiegaTestu = ScriptableObject.CreateInstance(Typ("GardenStoryBook"));
        Pole(ksiegaTestu, "chapters", Tablica("GardenStoryChapter", rozdzial));
        Pole(story, "garden", garden);
        Pole(story, "book", ksiegaTestu);

        Assert.That(Liczone(ozdoby), Is.False);
        Assert.That(Wlasciwosc(story, "Waiting"), Is.True);
        Assert.That(Wlasciwosc(story, "ProgressHint"), Is.EqualTo("Kronika: ciąg dalszy wkrótce"));
        Assert.DoesNotThrow(() => { Wywolaj(story, "Record", "plant", 1); Wywolaj(story, "Record", "decor", 2); });
        Assert.That(Wywolaj(story, "TaskProgress", 0), Is.EqualTo(1), "liczone zadanie dalej się liczy");
        Assert.That(Wywolaj(story, "TaskProgress", 1), Is.EqualTo(0), "ozdoby nie dostają sztucznego postępu");
        Assert.That(Wlasciwosc(story, "CanClaim"), Is.False);
        Assert.That(Wywolaj(story, "Claim"), Is.False);
        Assert.That(Pole(zapis, "coins"), Is.EqualTo(40), "bez nagrody za niewykonalny rozdział");
        Assert.That(Pole(zapis, "wisdom"), Is.EqualTo(0));

        // Ten sam rozdział z rodzajem, który gra liczy (prośby Haliny), pokazuje zwykłe zadanie.
        Pole(ozdoby, "kind", "order"); Pole(ozdoby, "stateCheck", false); Pole(ozdoby, "text", "Spełnij 2 prośby Pani Haliny");
        Assert.That(Wlasciwosc(story, "Waiting"), Is.False);
        Assert.That(Wlasciwosc(story, "ProgressHint"), Is.EqualTo("Kronika: Spełnij 2 prośby Pani Haliny · 0/2"));
    }

    [Test]
    public void NieczytelnyZapisZostajeSkopiowanyPrzedPierwszymNadpisaniem()
    {
        string plik = Path.Combine(katalog, "zapis.json");
        File.WriteAllText(plik, "{ zepsuty zapis");
        File.WriteAllText(plik + ".bak", "{ zepsuta kopia");
        var repo = Repozytorium(plik);
        Assert.That(Wywolaj(repo, "Load"), Is.Null, "oba pliki nieczytelne: gra startuje od nowa");
        Assert.That(Wlasciwosc(repo, "FoundUnreadable"), Is.True);
        Assert.That(Kopie(), Is.Empty, "sam odczyt niczego nie kopiuje");

        Wywolaj(repo, "Write", PoprawnyZapis(77));
        string kopia = (string)Wlasciwosc(repo, "PreservedCopy");
        StringAssert.StartsWith(plik + ".nieczytelny-", kopia);
        Assert.That(File.ReadAllText(kopia), Is.EqualTo("{ zepsuty zapis"), "kopia pliku głównego sprzed nadpisania");
        Assert.That(File.ReadAllText(kopia + ".bak"), Is.EqualTo("{ zepsuta kopia"), "kopia pliku zapasowego");
        Assert.That(File.ReadAllText(plik + ".bak"), Is.EqualTo("{ zepsuta kopia"), "zły plik główny nie trafia do .bak");

        Wywolaj(repo, "Write", PoprawnyZapis(78));
        Assert.That(Kopie().Length, Is.EqualTo(2), "kopia powstaje raz, nie przy każdym zapisie");
        Assert.That(Pole(Wywolaj(Repozytorium(plik + ".bak"), "Load"), "coins"), Is.EqualTo(77), "dopiero poprawny zapis trafia do .bak");
        Assert.That(Pole(Wywolaj(Repozytorium(plik), "Load"), "coins"), Is.EqualTo(78));
    }

    [Test]
    public void OdzyskanieZKopiiZapasowejZachowujeNieczytelnyPlikGlowny()
    {
        string plik = Path.Combine(katalog, "zapis.json");
        var pierwszy = Repozytorium(plik);
        Wywolaj(pierwszy, "Write", PoprawnyZapis(30));
        Wywolaj(pierwszy, "Write", PoprawnyZapis(31));
        File.WriteAllText(plik, "{ uszkodzony");
        string kopiaZapasowa = File.ReadAllText(plik + ".bak");

        var repo = Repozytorium(plik);
        var wczytany = Wywolaj(repo, "Load");
        Assert.That(Pole(wczytany, "coins"), Is.EqualTo(30), "odczyt z .bak");
        Assert.That(Wlasciwosc(repo, "FoundUnreadable"), Is.True);
        Wywolaj(repo, "Write", wczytany);
        string kopia = (string)Wlasciwosc(repo, "PreservedCopy");
        Assert.That(File.ReadAllText(kopia), Is.EqualTo("{ uszkodzony"));
        Assert.That(File.Exists(kopia + ".bak"), Is.False, "czytelny .bak nie wymaga kopii");
        Assert.That(File.ReadAllText(plik + ".bak"), Is.EqualTo(kopiaZapasowa), "uszkodzony plik nie nadpisuje dobrego .bak");
    }

    [Test]
    public void ZapisNowszejWersjiNieJestNadpisywanyBezKopii()
    {
        string plik = Path.Combine(katalog, "zapis.json");
        var nowszy = PoprawnyZapis(90);
        Pole(nowszy, "schema", 99);
        string tresc = JsonUtility.ToJson(nowszy);
        File.WriteAllText(plik, tresc);
        var repo = Repozytorium(plik);
        var blad = Assert.Throws<TargetInvocationException>(() => Wywolaj(repo, "Load"));
        Assert.That(blad.InnerException, Is.TypeOf<NotSupportedException>(), "nowszy schemat dalej jest jawnie odrzucany");
        Assert.That(File.ReadAllText(plik), Is.EqualTo(tresc));
        // NativeGarden.Awake: zamiast awarii nowa gra, a nowszy plik zostaje w kopii.
        Wywolaj(repo, "MarkUnreadable");
        Wywolaj(repo, "Write", PoprawnyZapis(5));
        Assert.That(File.ReadAllText((string)Wlasciwosc(repo, "PreservedCopy")), Is.EqualTo(tresc));
    }

    [Test]
    public void NieznanyGatunekNaRabacieToPustaRabatkaStokrotek()
    {
        string plik = Path.Combine(katalog, "zapis.json");
        var zapis = PoprawnyZapis(55, "rose", "daisy", "wycofany", "rose", "daisy", "tulip");
        var rabata = Rosliny(zapis, 2);
        Pole(rabata, "growth", 0.5f); Pole(rabata, "cycleId", 9L); Pole(rabata, "careTracked", true);
        Pole(zapis, "stock", Tablica("GardenStock", Nowy("GardenStock", ("species", "wycofany"), ("seeds", 2))));
        Pole(zapis, "unlockedSpecies", new[] { "rose", "daisy", "tulip", "wycofany" });
        File.WriteAllText(plik, JsonUtility.ToJson(zapis));

        var repo = Repozytorium(plik, id => id != "wycofany");
        var wczytany = Wywolaj(repo, "Load");
        Assert.That(wczytany, Is.Not.Null, "zapis nie jest odrzucany przez jeden nieznany gatunek");
        Assert.That(Wlasciwosc(repo, "FoundUnreadable"), Is.False);
        Assert.That(Wlasciwosc(repo, "MigratedPlots"), Is.EqualTo(1));
        Assert.That(Pole(wczytany, "coins"), Is.EqualTo(55), "reszta postępu zostaje");
        var po = Rosliny(wczytany, 2);
        Assert.That(Pole(po, "species"), Is.EqualTo("daisy"));
        Assert.That(Pole(po, "planted"), Is.False);
        Assert.That(Pole(po, "growth"), Is.EqualTo(0f));
        Assert.That(Pole(po, "careTracked"), Is.False);
        Assert.That(Pole(Rosliny(wczytany, 0), "species"), Is.EqualTo("rose"), "znane rabaty bez zmian");
        Assert.That(Pole(Rosliny(wczytany, 5), "species"), Is.EqualTo("tulip"));
        var zapas = ((Array)Pole(wczytany, "stock")).GetValue(0);
        Assert.That(Pole(zapas, "species"), Is.EqualTo("wycofany"), "nieznany zapas zostaje (może wrócić z katalogiem)");
        Assert.That(Pole(zapas, "seeds"), Is.EqualTo(2));
        Assert.That(Kopie(), Is.Empty);

        // Bez stokrotki w katalogu nie ma do czego migrować: zapis odrzucany jak dotąd.
        Assert.That(Wywolaj(Repozytorium(plik, id => id == "rose"), "Load"), Is.Null);
    }

    [Test]
    public void NowyProfilLosujeSeedAWalidacjaZostajePrzyStalym()
    {
        var losuj = Typ("NativeGarden").GetMethod("NewProfileSeed", BindingFlags.NonPublic | BindingFlags.Static);
        var seedy = Enumerable.Range(0, 8).Select(_ => (uint)losuj.Invoke(null, null)).ToArray();
        Assert.That(seedy.All(s => s > 0 && s <= int.MaxValue), Is.True);
        Assert.That(seedy.Distinct().Count(), Is.GreaterThan(1), "każdy nowy profil dostaje własny seed");
        Assert.That(Pole(Activator.CreateInstance(Typ("UnityGardenSave")), "seed"), Is.EqualTo(31051987u), "stan autorski i ResetState: stały seed");
        const string klucz = "MojOgrodek.ValidationSavePath";
        string poprzedni = SessionState.GetString(klucz, "");
        try
        {
            SessionState.SetString(klucz, Path.Combine(katalog, "walidacja.json"));
            Assert.That(Typ("GardenSaveRepository").GetProperty("ValidationRun").GetValue(null), Is.True, "profil walidacyjny zostaje przy stałym seedzie");
        }
        finally
        {
            if (string.IsNullOrEmpty(poprzedni)) SessionState.EraseString(klucz); else SessionState.SetString(klucz, poprzedni);
        }
    }
}
