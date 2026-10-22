using System;
using System.Collections;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// P0 grupa 2: granica naprawy zegara, zachowanie terminów i zapisów oraz blokada
// rzeczywistej komendy i coroutine podlewania. Bez otwierania sceny i profilu gracza.
public class CzasIPodlewanieTests
{
    const double Teraz = 1792497540000;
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
    static object Zapis(double czas)
    {
        var rabaty = Array.CreateInstance(Typ("GardenPlantState"), 6);
        for (int i = 0; i < 6; i++) rabaty.SetValue(Nowy("GardenPlantState", ("species", "daisy"), ("growth", .4f), ("moisture", 40f)), i);
        var zapis = Nowy("UnityGardenSave", ("plants", rabaty));
        Statyczna("GardenCultivationClock", "Ensure", zapis, czas);
        return zapis;
    }
    static object Rabata(object zapis) => ((Array)Pole(zapis, "plants")).GetValue(0);
    static Delegate Reguly()
    {
        var regula = Nowy("PlantRule", ("id", "daisy"), ("growMinutes", 12f), ("moistureMin", 25f), ("moistureMax", 75f));
        return Expression.Lambda(typeof(Func<,>).MakeGenericType(typeof(string), Typ("PlantRule")), Expression.Constant(regula, Typ("PlantRule")), Expression.Parameter(typeof(string))).Compile();
    }

    [TestCase(599999.0, false)]
    [TestCase(600000.0, false)]
    [TestCase(600001.0, true)]
    [TestCase(604800000.0, true)]
    public void CofnieciePonadDziesiecMinutNaprawiaZegarBezWzrostu(double cofniecie, bool naprawa)
    {
        var plan = Statyczna("GardenCultivationRules", "PlanAdvance", Teraz, Teraz - cofniecie, false);
        Assert.That(Pole(plan, "repairFutureClock"), Is.EqualTo(naprawa));
        Assert.That(Pole(plan, "steps"), Is.EqualTo(0));
        Assert.That(Pole(plan, "settledUntilMs"), Is.EqualTo(naprawa ? Teraz - cofniecie : Teraz));
    }

    [Test]
    public void NaprawaPrzesuwaStudnieKrolikaIRoslineZachowujacPozostalyCzas()
    {
        const double blad = 660000;
        var zapis = Zapis(Teraz + blad);
        var rabata = Rabata(zapis);
        Pole(zapis, "wellReadyAtMs", Teraz + blad + 60000);
        Pole(zapis, "lastGuestAtMs", Teraz + blad - 60000);
        Pole(rabata, "plantedAtMs", Teraz + blad - 5000);
        var wynik = Statyczna("GardenCultivationClock", "Advance", zapis, Reguly(), Teraz, null);
        Assert.That(Pole(wynik, "clockRepaired"), Is.True);
        Assert.That(Pole(wynik, "steps"), Is.EqualTo(0));
        Assert.That(Pole(rabata, "growth"), Is.EqualTo(.4f));
        Assert.That(Pole(rabata, "moisture"), Is.EqualTo(40f));
        Assert.That(Pole(zapis, "wellReadyAtMs"), Is.EqualTo(Teraz + 60000));
        Assert.That(Pole(zapis, "lastGuestAtMs"), Is.EqualTo(Teraz - 60000));
        Assert.That(Pole(rabata, "plantedAtMs"), Is.EqualTo(Teraz));
        Assert.That(Pole(Pole(zapis, "clock"), "lastSimAtMs"), Is.EqualTo(Teraz));
        Assert.That(Pole(Pole(zapis, "clock"), "lastSeenAtMs"), Is.EqualTo(Teraz));
        Statyczna("GardenCultivationClock", "Advance", zapis, Reguly(), Teraz, null);
        Assert.That(Pole(zapis, "lastGuestAtMs"), Is.EqualTo(Teraz - 60000), "naprawa idempotentna");
        wynik = Statyczna("GardenCultivationClock", "Advance", zapis, Reguly(), Teraz + 5000, null);
        Assert.That(Pole(wynik, "steps"), Is.EqualTo(1), "ogród rusza po pierwszych nowych 5 sekundach");
        Assert.That((float)Pole(rabata, "growth"), Is.GreaterThan(.4f));
    }

    [Test]
    public void KrolikCzekaDwieGodzinyOdOdbioruNiezaleznieOdSiatkiUtc()
    {
        const double godzina = 3600000;
        double przedGranica = Math.Floor(Teraz / (2 * godzina)) * 2 * godzina + 2 * godzina - 60000;
        Assert.That(Statyczna("GardenCultivationRules", "GuestAvailable", 0.0, przedGranica), Is.True);
        Assert.That(Statyczna("GardenCultivationRules", "GuestAvailable", przedGranica, przedGranica + 60000), Is.False, "11:59 i 12:00 nie dają dwóch nagród");
        Assert.That(Statyczna("GardenCultivationRules", "GuestAvailable", przedGranica, przedGranica + 2 * godzina - 1), Is.False);
        Assert.That(Statyczna("GardenCultivationRules", "GuestAvailable", przedGranica, przedGranica + 2 * godzina), Is.True);
        Assert.That(Statyczna("GardenCultivationRules", "GuestAvailable", przedGranica, przedGranica - 1), Is.False);
    }

    [Test]
    public void NaprawaZegaraZachowujePozostalyCzasWymianyHaliny()
    {
        const double blad=3600000, pozostalo=1200000;
        var zapis=Zapis(Teraz+blad);
        var prosby=Nowy("GardenNeighborOrderState",("nextSwapAtMs",Teraz+blad+pozostalo));
        Pole(zapis,"neighborOrders",prosby);
        var wynik=Statyczna("GardenCultivationClock","Advance",zapis,Reguly(),Teraz,null);
        Assert.That(Pole(wynik,"clockRepaired"),Is.True);
        Assert.That(Pole(prosby,"nextSwapAtMs"),Is.EqualTo(Teraz+pozostalo));
        Assert.That(Statyczna("GardenNeighborOrders","SwapWaitMs",prosby,Teraz),Is.EqualTo(pozostalo));
        Assert.That(Statyczna("GardenNeighborOrders","SwapWaitMs",prosby,Teraz+pozostalo-1),Is.EqualTo(1d));
        Assert.That(Statyczna("GardenNeighborOrders","SwapWaitMs",prosby,Teraz+pozostalo),Is.EqualTo(0d));
        Statyczna("GardenCultivationClock","Advance",zapis,Reguly(),Teraz,null);
        Assert.That(Pole(prosby,"nextSwapAtMs"),Is.EqualTo(Teraz+pozostalo),"naprawa nie wydluza ani nie skraca terminu ponownie");
    }

    [Test]
    public void DawnyZapisProsbyHalinyMaDarmowaPierwszaWymianeANowyZachowujeTermin()
    {
        var dawny=JsonUtility.FromJson("{\"seq\":3,\"done\":1,\"giftIds\":[]}",Typ("GardenNeighborOrderState"));
        Assert.That(Pole(dawny,"nextSwapAtMs"),Is.EqualTo(0d));
        Assert.That(Statyczna("GardenNeighborOrders","SwapWaitMs",dawny,Teraz),Is.EqualTo(0d));
        Pole(dawny,"nextSwapAtMs",Teraz+1800000);
        var nowy=JsonUtility.FromJson(JsonUtility.ToJson(dawny),Typ("GardenNeighborOrderState"));
        Assert.That(Pole(nowy,"seq"),Is.EqualTo(3));Assert.That(Pole(nowy,"done"),Is.EqualTo(1));
        Assert.That(Pole(nowy,"nextSwapAtMs"),Is.EqualTo(Teraz+1800000));
        Assert.That(Statyczna("GardenNeighborOrders","SwapWaitMs",nowy,Teraz+1),Is.EqualTo(1799999d));
    }

    [Test]
    public void StareOknoKrolikaMigrujeRazKonserwatywnieIZostajeWJson()
    {
        const double okno = 7200000;
        double poczatek = Math.Floor(Teraz / okno) * okno;
        var zapis = Zapis(poczatek + okno - 60000);
        Pole(zapis, "rainRewardWindow", (long)(poczatek / okno));
        // Brak nowego pola w JSON starego profilu ma dokładnie tę samą wartość domyślną.
        string json = JsonUtility.ToJson(zapis).Replace("\"lastGuestAtMs\":0.0,", "").Replace("\"lastGuestAtMs\":0,", "");
        zapis = JsonUtility.FromJson(json, Typ("UnityGardenSave"));
        Assert.That(Pole(zapis, "lastGuestAtMs"), Is.EqualTo(0.0));
        Statyczna("GardenCultivationClock", "Ensure", zapis, poczatek + okno + 60000);
        Assert.That(Pole(zapis, "lastGuestAtMs"), Is.EqualTo(poczatek + okno));
        Assert.That(Pole(zapis, "rainRewardWindow"), Is.EqualTo(-1L));
        Statyczna("GardenCultivationClock", "Ensure", zapis, poczatek + okno + 120000);
        Assert.That(Pole(zapis, "lastGuestAtMs"), Is.EqualTo(poczatek + okno));
        var odczyt = JsonUtility.FromJson(JsonUtility.ToJson(zapis), Typ("UnityGardenSave"));
        Assert.That(Pole(odczyt, "lastGuestAtMs"), Is.EqualTo(poczatek + okno));
        Assert.That(Statyczna("GardenCultivationRules", "GuestAvailable", Pole(odczyt, "lastGuestAtMs"), poczatek + okno + 60000), Is.False);
        var nowy = Zapis(Teraz);
        Assert.That(Pole(nowy, "lastGuestAtMs"), Is.EqualTo(0.0), "profil bez poprzedniej nagrody jest dostępny od razu");
    }

    [TestCase(3600000.0)]
    [TestCase(10800000.0)]
    public void StaryZapisKrolikaINaprawaZegaraNieOdnawiajaNagrody(double cofniecie)
    {
        const double okno = 7200000;
        double staryCzas = Math.Floor(Teraz / okno) * okno + okno - 60000;
        double nowyCzas = staryCzas - cofniecie;
        var zapis = Zapis(staryCzas);
        Pole(zapis, "rainRewardWindow", (long)Math.Floor(staryCzas / okno));
        Statyczna("GardenCultivationClock", "Ensure", zapis, nowyCzas);
        Assert.That(Pole(zapis, "lastGuestAtMs"), Is.EqualTo(staryCzas), "migracja używa starej osi czasu przed naprawą");
        var wynik = Statyczna("GardenCultivationClock", "Advance", zapis, Reguly(), nowyCzas, null);
        Assert.That(Pole(wynik, "clockRepaired"), Is.True);
        Assert.That(Pole(wynik, "steps"), Is.EqualTo(0));
        Assert.That(Pole(zapis, "lastGuestAtMs"), Is.EqualTo(nowyCzas));
        Assert.That(Statyczna("GardenCultivationRules", "GuestAvailable", Pole(zapis, "lastGuestAtMs"), nowyCzas), Is.False);
        Assert.That(Statyczna("GardenCultivationRules", "GuestAvailable", Pole(zapis, "lastGuestAtMs"), nowyCzas + okno - 1), Is.False);
        Assert.That(Statyczna("GardenCultivationRules", "GuestAvailable", Pole(zapis, "lastGuestAtMs"), nowyCzas + okno), Is.True);
        Statyczna("GardenCultivationClock", "Ensure", zapis, nowyCzas + 1000);
        Assert.That(Pole(zapis, "lastGuestAtMs"), Is.EqualTo(nowyCzas), "ponowne Ensure nie uruchamia ponownie migracji");
    }

    [TestCase(0f)]
    [TestCase(100f)]
    public void DojrzalaRoslinaNieDostajeWodyPunktowAniAkcji(float wilgotnosc)
    {
        var go = new GameObject("Blokada podlewania testu");
        go.SetActive(false);
        try
        {
            var ogrod = go.AddComponent(Typ("NativeGarden"));
            var status = new GameObject("Status", typeof(RectTransform), typeof(Text));
            status.transform.SetParent(go.transform);
            Pole(ogrod, "statusLabel", status.GetComponent<Text>());
            var zapis = Zapis(Teraz);
            var p = Rabata(zapis);
            Pole(p, "growth", 1f); Pole(p, "moisture", wilgotnosc);
            Pole(ogrod, "state", zapis);
            var kronika = go.AddComponent(Typ("GardenStory"));
            Pole(kronika, "garden", ogrod); Pole(ogrod, "story", kronika);
            Pole(kronika, "book", AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/GardenStoryBook.asset"));
            Typ("GardenStory").GetMethod("Ensure").Invoke(kronika, null);
            var postep = Typ("GardenStory").GetMethod("TaskProgress");
            int wodaPrzed = (int)postep.Invoke(kronika, new object[] { 1 });
            foreach (string komenda in new[] { "WaterSelected", "DrainSelected" })
                Typ("NativeGarden").GetMethod(komenda).Invoke(ogrod, null);
            var cykl = (IEnumerator)Typ("NativeGarden").GetMethod("Water", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ogrod, new object[] { 0 });
            Assert.That(cykl.MoveNext(), Is.False, "coroutine ma własną blokadę dojrzałości");
            Assert.That(Pole(p, "moisture"), Is.EqualTo(wilgotnosc));
            Assert.That(Pole(p, "watered"), Is.EqualTo(0));
            Assert.That(Pole(zapis, "carePoints"), Is.EqualTo(0));
            Assert.That(postep.Invoke(kronika, new object[] { 1 }), Is.EqualTo(wodaPrzed), "zablokowana akcja nie nagrywa water w Kronice");
            Assert.That(ogrod.GetType().GetProperty("CompletedActions").GetValue(ogrod), Is.EqualTo(0));
            Assert.That(ogrod.GetType().GetProperty("IsWorking").GetValue(ogrod), Is.False);
            Assert.That(status.GetComponent<Text>().text, Is.EqualTo("Roślina jest gotowa do zbioru — zbierz ją."));
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }
}
