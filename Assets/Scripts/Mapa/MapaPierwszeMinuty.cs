#if UNITY_EDITOR || DEVELOPMENT_BUILD
// Pierwsze minuty nowego gracza (22.10.2026): bot na świeżym profilu robi tylko to, co pokazuje samouczek (strzałka
// Kroniki, etykieta nad przyciskiem, okno nagrody), z czasem reakcji człowieka i w prawdziwym czasie gry (wzrost roślin
// liczy zegar, nie Time.timeScale). Gdy nic nie jest wskazane, po chwili robi to, co widać na rabatach (Zbierz, Podlej,
// Odsącz), a dopiero potem sadzi z ciekawości. Zapisuje oś czasu, kadry i podsumowanie: kiedy pierwsze sadzenie, zbiór,
// sprzedaż i zakup, ile czasu gracz nie ma nic do zrobienia i czy samouczek gdzieś się zatrzymał.
// Uruchamia go MapaPierwszeMinutyTests (PlayMode, Explicit): -pierwszeMinutyDir <katalog> -pierwszeMinutyCzas <s>.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Ember.Mapa
{
    public sealed class MapaPierwszeMinuty : MonoBehaviour
    {
        public bool Gotowe { get; private set; }
        public string Podsumowanie { get; private set; } = "";
        // Do kontroli w teście: sekunda pierwszego zdarzenia („pierwsza sprzedaż”, „Rabaty 7–8 kupione”, „rozdział: …”)
        // albo -1; panele otwarte bez wskazówki; czekanie bez wskazówki i bez akcji przed `CzasDo("pierwsza sprzedaż")`.
        public float CzasDo(string co) => pierwsze.TryGetValue(co, out var t) ? t : -1f;
        public int Problemy { get; private set; }
        public float CzekaniePrzedSprzedaza { get; private set; }
        public string katalog = "Logs/pierwsze-minuty";
        public float czas = 300f;
        // Czas reakcji: przeczytanie wskazówki i dotyk (gracz 30–65+), odstęp między kolejnymi dotykami.
        const float Reakcja = 1.5f, MiedzyDotykami = 0.45f, BezWskazowkiDoAkcji = 4f, BezWskazowkiDoSadzenia = 10f;
        const int W = 1080, H = 2340;

        readonly StringBuilder os = new StringBuilder();
        readonly Dictionary<string, float> pierwsze = new Dictionary<string, float>();
        readonly Dictionary<string, int> akcje = new Dictionary<string, int>();
        MapaGra gra;
        NativeGarden g;
        MapaRoot root;
        Camera cam;
        RenderTexture ekran;
        float t0, ostatniKadr = -99f, kadrKomunikatu = -1f, bezWskazowkiOd = -1f, czekanie, najdluzszeCzekanie, czekanieOd = -1f;
        int kadry;
        string ostatniCel = "?", ostatniStatus, ostatniRozdzial, ostatnieZadania;

        float T => Time.realtimeSinceStartup - t0;

        IEnumerator Start()
        {
            var arg = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < arg.Length; i++)
            {
                if (arg[i] == "-pierwszeMinutyDir") katalog = arg[i + 1];
                if (arg[i] == "-pierwszeMinutyCzas" && float.TryParse(arg[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var c)) czas = c;
            }
            Directory.CreateDirectory(katalog);
            float limit = Time.realtimeSinceStartup + 40f;
            while ((!MapaGra.Instancja || !MapaGra.Instancja.Gotowa) && Time.realtimeSinceStartup < limit) yield return null;
            gra = MapaGra.Instancja;
            if (!gra || !gra.Gotowa) { Podsumowanie = "MapaGra nie wystartowała"; Gotowe = true; yield break; }
            g = gra.Ogrod;
            root = FindAnyObjectByType<MapaRoot>();
            var kam = FindAnyObjectByType<MapaKamera>();
            cam = kam.GetComponent<Camera>();
            ekran = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = ekran;
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f;
                c.sortingOrder = 32000 + Mathf.Clamp(c.sortingOrder, 0, 700);
            }
            kam.UstawOgrod(true);
            t0 = Time.realtimeSinceStartup;
            Zapisz($"start: monety {g.state.coins}, rabaty {g.beds.Length}, stopień {g.WisdomLevel}, nowy profil {!g.LoadedProfile}");
            float reakcjaOd = 0f;
            while (T < czas)
            {
                Obserwuj();
                string cel = gra.NagrodaOtwarta ? "nagroda" : gra.WskazanyCel;
                if (cel != ostatniCel)
                {
                    Zapisz("wskazanie: " + (cel ?? "brak"));
                    ostatniCel = cel;
                    reakcjaOd = T;
                    if (T - ostatniKadr > 3f) Kadr("wskazanie-" + (cel ?? "brak"));
                }
                if (T - ostatniKadr > 30f) Kadr("co-30-s");
                if (kadrKomunikatu > 0f && T >= kadrKomunikatu) { kadrKomunikatu = -1f; Kadr("komunikat-czekanie"); }
                bool cosZrobiono = false;
                if (cel != null && !g.IsWorking && T - reakcjaOd >= Reakcja)
                {
                    yield return Wykonaj(cel);
                    cosZrobiono = true;
                    reakcjaOd = T;
                }
                if (cel == null)
                {
                    if (bezWskazowkiOd < 0f) bezWskazowkiOd = T;
                    if (!g.IsWorking && T - bezWskazowkiOd >= BezWskazowkiDoAkcji)
                    {
                        bool zrobione = false;
                        yield return ZrobWidoczne(T - bezWskazowkiOd >= BezWskazowkiDoSadzenia, z => zrobione = z);
                        cosZrobiono = zrobione;
                        if (zrobione) bezWskazowkiOd = T;
                    }
                }
                else bezWskazowkiOd = -1f;
                // Czekanie: nic wskazane i nic do zrobienia na rabatach (rośliny rosną, panel zamknięty).
                bool czeka = cel == null && !cosZrobiono && !g.IsWorking && !MaCoZrobic();
                if (czeka && czekanieOd < 0f) czekanieOd = T;
                if (!czeka && czekanieOd >= 0f) { KoniecCzekania(); }
                yield return new WaitForSecondsRealtime(0.25f);
            }
            if (czekanieOd >= 0f) KoniecCzekania();
            Kadr("koniec");
            ZapiszPodsumowanie();
            cam.targetTexture = null;
            Destroy(ekran);
            Gotowe = true;
        }

        void KoniecCzekania()
        {
            float d = T - czekanieOd;
            czekanie += d;
            if (!pierwsze.ContainsKey("pierwsza sprzedaż")) CzekaniePrzedSprzedaza += d;
            najdluzszeCzekanie = Mathf.Max(najdluzszeCzekanie, d);
            if (d >= 5f) Zapisz($"czekanie {d:F0} s bez wskazówki i bez akcji na rabatach");
            czekanieOd = -1f;
        }

        // Rabata z akcją widoczną na dymku/ikonie (Zbierz, Podlej, Odsącz), bez sadzenia.
        bool MaCoZrobic()
        {
            for (int i = 0; i < g.beds.Length; i++)
            {
                if (!gra.Rabata(i) || !gra.Rabata(i).Aktywna) continue;
                string n = gra.NapisNadRabata(i);
                if (n.StartsWith("Zbierz") || n.StartsWith("Podlej") || n.StartsWith("Odsącz")) return true;
            }
            return false;
        }

        IEnumerator ZrobWidoczne(bool sadz, System.Action<bool> wynik)
        {
            // Otwarty panel zasłania rabaty: człowiek najpierw go zamyka (bez wskazówki to problem samouczka, w osi czasu).
            if (gra.StraganOtwarty || g.sheet && g.sheet.activeSelf)
            {
                bool stragan = gra.StraganOtwarty;
                Problemy++;
                Licz("bez wskazówki: zamyka " + (stragan ? "stragan" : "Koszyk"));
                Zapisz("PROBLEM: " + (stragan ? "stragan" : "Koszyk") + " otwarty bez wskazówki — gracz sam go zamyka");
                Kadr("panel-bez-wskazowki");
                gra.ZglosAktywnosc();
                if (stragan) gra.Stragan.PrzyciskZamknij.onClick.Invoke(); else g.CloseSheet();
                yield return new WaitForSecondsRealtime(MiedzyDotykami);
                wynik(true);
                yield break;
            }
            int najlepsza = -1, priorytet = 0;
            for (int i = 0; i < g.beds.Length; i++)
            {
                var r = gra.Rabata(i);
                if (!r || !r.Aktywna) continue;
                string n = gra.NapisNadRabata(i);
                int p = n.StartsWith("Zbierz") ? 4 : n.StartsWith("Odsącz") ? 3 : n.StartsWith("Podlej") ? 2 : sadz && n.StartsWith("Posadź") ? 1 : 0;
                if (p > priorytet) { priorytet = p; najlepsza = i; }
            }
            if (najlepsza < 0) { wynik(false); yield break; }
            Licz("bez wskazówki: " + gra.NapisNadRabata(najlepsza).Split(':')[0]);
            Zapisz($"bez wskazówki gracz robi to, co widać: rabata {najlepsza} „{gra.NapisNadRabata(najlepsza)}”");
            yield return DotknijRabaty(najlepsza);
            wynik(true);
        }

        IEnumerator DotknijRabaty(int i)
        {
            var r = gra.Rabata(i);
            gra.ZglosAktywnosc();
            gra.ObsluzDotyk(r.Srodek);
            yield return new WaitForSecondsRealtime(MiedzyDotykami);
            gra.ZglosAktywnosc();
            gra.ObsluzDotyk(r.Srodek);
            yield return new WaitForSecondsRealtime(MiedzyDotykami);
        }

        IEnumerator Wykonaj(string cel)
        {
            Licz(cel.StartsWith("rabata-") ? "rabata" : cel);
            if (cel.StartsWith("rabata-") && int.TryParse(cel.Substring(7), out int i))
            {
                Zapisz($"gracz: rabata {i} „{gra.NapisNadRabata(i)}”");
                yield return DotknijRabaty(i);
                yield break;
            }
            gra.ZglosAktywnosc();
            switch (cel)
            {
                case "nagroda":
                {
                    var n = gra.Nagroda;
                    var przycisk = n.PrzyciskAkcji && n.PrzyciskAkcji.gameObject.activeInHierarchy && n.PrzyciskAkcji.interactable ? n.PrzyciskAkcji : n.PrzyciskZamkniecia;
                    Kadr("nagroda");
                    Zapisz($"gracz: okno nagrody (rozdział {n.OstatniRozdzial}, stopień {n.OstatniStopien}) → „{(przycisk == n.PrzyciskAkcji ? n.NapisAkcji : "zamknij")}”");
                    if (przycisk) przycisk.onClick.Invoke();
                    break;
                }
                case "koszyk": Zapisz("gracz: Koszyk"); g.journal.basketButton.onClick.Invoke(); break;
                case "sprzedaj": Zapisz("gracz: „" + Napis(g.sellButton) + "”"); g.sellButton.onClick.Invoke(); break;
                case "stragan-zakladka": Zapisz("gracz: zakładka Sprzedaj"); gra.Stragan.ZakladkaSprzedaj.onClick.Invoke(); break;
                case "stragan-wybierz":
                    Zapisz("gracz: karta plonów");
                    var karta = gra.Stragan.Karta(0);
                    if (karta) karta.onClick.Invoke(); else { Problemy++; Zapisz("BŁĄD: wskazanie karty plonów bez karty"); }
                    break;
                case "stragan-sprzedaj":
                    Zapisz("gracz: „" + Napis(gra.Stragan.PrzyciskSprzedaj) + "”");
                    gra.Stragan.PrzyciskSprzedaj.onClick.Invoke();
                    break;
                case "stragan-zamknij": Zapisz("gracz: × straganu"); gra.Stragan.PrzyciskZamknij.onClick.Invoke(); break;
                case "kronika": Zapisz("gracz: rozeta Kroniki"); gra.Wyglad.SkrotKronikiPrzycisk.onClick.Invoke(); break;
                case "kronika-odbierz": Kadr("kronika-odbierz"); Zapisz("gracz: „" + Napis(g.journal.claimButton) + "” w Kronice"); g.journal.claimButton.onClick.Invoke(); break;
                case "arkusz-zamknij": Zapisz("gracz: „Do ogrodu”"); gra.PrzyciskDoOgrodu.onClick.Invoke(); break;
                case "m01":
                {
                    MapaMiejsce m = null;
                    foreach (var x in FindObjectsByType<MapaMiejsce>(FindObjectsSortMode.None)) if (x.id == "m01") m = x;
                    root.Pokaz(m);
                    yield return new WaitForSecondsRealtime(0.8f);
                    Kadr("panel-m01");
                    var kup = root.PrzyciskKupna;
                    bool mozna = kup && kup.gameObject.activeInHierarchy && kup.interactable;
                    Zapisz($"gracz: tabliczka Rabat 7–8 → panel „{(m ? m.Etykieta() : "brak")}”, „{(kup ? Napis(kup) : "")}” {(mozna ? "" : "(nieaktywne)")}");
                    if (mozna) kup.onClick.Invoke();
                    yield return new WaitForSecondsRealtime(1f);
                    root.Pokaz(null);
                    break;
                }
                default: Problemy++; Zapisz("BŁĄD: nieznane wskazanie " + cel); break;
            }
            yield return new WaitForSecondsRealtime(MiedzyDotykami);
        }

        static string Napis(UnityEngine.UI.Button b)
        {
            var t = b ? b.GetComponentInChildren<UnityEngine.UI.Text>(true) : null;
            return t ? t.text : "";
        }

        void Obserwuj()
        {
            var s = g.state;
            string status = g.statusLabel ? g.statusLabel.text.Replace("\n", " / ") : "";
            if (status != ostatniStatus)
            {
                ostatniStatus = status;
                if (status.Length > 0) Zapisz("komunikat: " + status);
                if (status.Contains("Najbliższy zbiór")) kadrKomunikatu = T + 1f;   // baner wjeżdża przez chwilę
            }
            var rozdzial = g.story ? g.story.Current : null;
            string tytul = rozdzial != null ? rozdzial.title : "(koniec Kroniki)";
            if (tytul != ostatniRozdzial) { if (ostatniRozdzial != null) Pierwsze("rozdział: " + tytul); ostatniRozdzial = tytul; Zapisz("Kronika: " + tytul); }
            var zad = new StringBuilder();
            if (rozdzial?.tasks != null)
                for (int i = 0; i < rozdzial.tasks.Length; i++)
                    zad.Append(i > 0 ? ", " : "").Append(rozdzial.tasks[i].text).Append(' ').Append(g.story.TaskProgress(i)).Append('/').Append(rozdzial.tasks[i].count);
            if (zad.ToString() != ostatnieZadania) { ostatnieZadania = zad.ToString(); Zapisz("zadania: " + ostatnieZadania); }
            bool posadzone = false;
            foreach (var p in s.plants) posadzone |= p.planted;
            if (posadzone) Pierwsze("pierwsze sadzenie");
            if (s.harvests > 0) Pierwsze("pierwszy zbiór");
            if (gra.PierwszaSprzedaz) Pierwsze("pierwsza sprzedaż");
            if (g.beds.Length > 6) Pierwsze("Rabaty 7–8 kupione");
            if (gra.StraganOtwarty) Pierwsze("stragan otwarty");
            if (g.WisdomLevel > 1) Pierwsze("stopień " + g.WisdomLevel);
        }

        void Pierwsze(string co)
        {
            if (pierwsze.ContainsKey(co)) return;
            pierwsze[co] = T;
            Zapisz("PIERWSZE: " + co);
            Kadr(co.Replace(' ', '-').Replace("–", "-").Replace(":", ""));
        }

        void Licz(string co) => akcje[co] = akcje.TryGetValue(co, out var n) ? n + 1 : 1;

        void Zapisz(string co)
        {
            var s = g ? g.state : null;
            os.AppendLine(System.FormattableString.Invariant($"{T,6:F1} s | monety {(s != null ? s.coins : 0),4} | zbiory {(s != null ? s.harvests : 0),2} | {co}"));
        }

        void Kadr(string nazwa)
        {
            if (!ekran || kadry > 80) return;
            ostatniKadr = T;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            var akt = RenderTexture.active;
            try
            {
                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active = ekran;
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
            }
            finally { RenderTexture.active = akt; }
            // Pół rozdzielczości: kilkadziesiąt kadrów na przebieg bez gigabajta na dysku.
            var mniejszy = new RenderTexture(W / 2, H / 2, 0);
            Graphics.Blit(tex, mniejszy);
            var maly = new Texture2D(W / 2, H / 2, TextureFormat.RGB24, false);
            RenderTexture.active = mniejszy;
            maly.ReadPixels(new Rect(0, 0, W / 2, H / 2), 0, 0);
            RenderTexture.active = akt;
            File.WriteAllBytes(Path.Combine(katalog, System.FormattableString.Invariant($"{kadry:00}-{T:000}s-{nazwa}.png")), maly.EncodeToPNG());
            Destroy(tex); Destroy(maly); mniejszy.Release(); Destroy(mniejszy);
            kadry++;
        }

        void ZapiszPodsumowanie()
        {
            var p = new StringBuilder();
            p.AppendLine(System.FormattableString.Invariant($"Pierwsze {czas:F0} s nowego gracza (bot według wskazówek samouczka, reakcja {Reakcja} s)"));
            foreach (var kv in pierwsze) p.AppendLine(System.FormattableString.Invariant($"  {kv.Value,6:F1} s  {kv.Key}"));
            foreach (var co in new[] { "pierwsze sadzenie", "pierwszy zbiór", "pierwsza sprzedaż", "Rabaty 7–8 kupione" })
                if (!pierwsze.ContainsKey(co)) p.AppendLine("  —        " + co + ": nie w tym czasie");
            p.AppendLine(System.FormattableString.Invariant($"Czekanie bez wskazówki i bez akcji na rabatach: {czekanie:F0} s ({100f * czekanie / czas:F0}%), najdłużej {najdluzszeCzekanie:F0} s"));
            p.AppendLine("Akcje: " + string.Join(", ", ListaAkcji()));
            p.AppendLine($"Koniec: monety {g.state.coins}, zbiory {g.state.harvests}, rabaty {g.beds.Length}, stopień {g.WisdomLevel}, Kronika: {ostatniRozdzial} ({ostatnieZadania})");
            Podsumowanie = p.ToString();
            File.WriteAllText(Path.Combine(katalog, "podsumowanie.txt"), Podsumowanie);
            File.WriteAllText(Path.Combine(katalog, "os-czasu.txt"), os.ToString());
        }

        IEnumerable<string> ListaAkcji()
        {
            foreach (var kv in akcje) yield return kv.Key + " ×" + kv.Value;
        }
    }
}
#endif
