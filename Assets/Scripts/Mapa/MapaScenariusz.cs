#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Ember.Mapa
{
    // Scenariusz gracza na mapie (test PlayMode MapaGraTests i podgląd w Edytorze).
    // Wykonuje akcje przez te same ścieżki co dotyk (MapaGra.ObsluzDotyk / Akcja / Kup),
    // zapisuje kadry z HUD i wynik JSON. Nie dotyka zapisu gracza: test ustawia profil walidacyjny.
    public sealed class MapaScenariusz : MonoBehaviour
    {
        public string katalog = "Docs/Evidence/Mapa/play";
        public int szerokosc = 1080, wysokosc = 2340;

        public bool Gotowe { get; private set; }
        public bool Sukces { get; private set; }
        public string Raport => raport.ToString();
        readonly StringBuilder raport = new StringBuilder();
        readonly List<string> bledy = new List<string>();

        void Sprawdz(bool warunek, string opis)
        {
            raport.AppendLine((warunek ? "PASS " : "FAIL ") + opis);
            if (!warunek) bledy.Add(opis);
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(katalog);
            float limit = Time.realtimeSinceStartup + 40f;
            while ((!MapaGra.Instancja || !MapaGra.Instancja.Gotowa) && Time.realtimeSinceStartup < limit) yield return null;
            var gra = MapaGra.Instancja;
            Sprawdz(gra && gra.Gotowa, "MapaGra podłączyła NativeGarden ze sceny ogrodu");
            if (!gra || !gra.Gotowa) { Koniec(); yield break; }
            var g = gra.Ogrod;
            var root = FindAnyObjectByType<MapaRoot>();
            var kam = FindAnyObjectByType<MapaKamera>();
            var cam = kam.GetComponent<Camera>();
            // Ekran telefonu: kamera renderuje do tekstury 1080x2340, UI na tę samą kamerę.
            ekran = new RenderTexture(szerokosc, wysokosc, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = ekran;
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = 1f;
                c.sortingOrder = 32000 + Mathf.Clamp(c.sortingOrder, 0, 700);
            }
            kam.UstawOgrod(true);
            raport.AppendLine($"skala {gra.Skala:F3}, rabaty {g.beds.Length}, monety {g.state.coins}, stopień {g.WisdomLevel}");
            Sprawdz(g.beds.Length >= 6 && gra.Rabata(0) && g.beds[0].soil == gra.Rabata(0).ziemia, "6 rabat NativeGarden podpiętych pod rabaty mapy");
            Sprawdz(g.gardenCamera == cam, "Kamera mapy jest kamerą gry");
            Sprawdz(g.cozyPlayerWork == null, "Bez awatara (konewka jako narzędzie dotyku)");
            for (int i = 0; i < 6; i++) Sprawdz(gra.Rabata(i).ziemia.enabled && gra.Rabata(i).ziemia.sprite, $"rabata {i}: ziemia z assetów gry ({gra.Rabata(i).ziemia.sprite?.name})");
            yield return new WaitForSeconds(1.5f);
            Kadr(cam, "01-start");

            // Dotyk rabaty 0: wybór, bujnięcie, dymek akcji.
            var r0 = gra.Rabata(0);
            var p = g.state.plants[0];
            p.planted = true; p.growth = 0.5f; p.moisture = 8f;
            g.RefreshBedVisual(0);
            gra.ObsluzDotyk(r0.Srodek);
            Sprawdz(g.SelectedBed == 0, "Dotyk rabaty wybiera ją w NativeGarden");
            yield return new WaitForSeconds(0.8f);
            Sprawdz(r0.rosliny[0].sprite && r0.rosliny[0].sprite.name.EndsWith("-weak"), "Sucha roślina pokazuje sprite -weak gatunku (" + r0.rosliny[0].sprite?.name + ")");
            Kadr(cam, "02-sucha-rabata-i-dymek");

            // Drugi dotyk: podlewanie (konewka z animacją, krople, rozbryzg).
            float przed = p.moisture;
            gra.ObsluzDotyk(r0.Srodek);
            yield return new WaitForSeconds(0.55f);
            Kadr(cam, "03-podlewanie");
            limit = Time.realtimeSinceStartup + 6f;
            while (g.IsWorking && Time.realtimeSinceStartup < limit) yield return null;
            Sprawdz(g.state.plants[0].moisture > przed + 20f, $"Podlewanie: wilgotność {przed:F0} → {g.state.plants[0].moisture:F0}");
            yield return new WaitForSeconds(0.6f);
            Sprawdz(r0.rosliny[0].sprite && !r0.rosliny[0].sprite.name.EndsWith("-weak"), "Po podlaniu roślina wraca do fazy wzrostu");
            Kadr(cam, "04-po-podlaniu");

            // Przelanie → „Odsącz”.
            var rule = g.beds[0].rule;
            g.state.plants[0].moisture = Mathf.Min(100, rule.moistureMax + 5);
            g.RefreshBedVisual(0);
            yield return null;
            gra.ObsluzDotyk(r0.Srodek);
            yield return null;
            Sprawdz(g.state.plants[0].moisture <= rule.moistureMax, $"Odsączanie po przelaniu: wilgotność {g.state.plants[0].moisture:F0} ≤ {rule.moistureMax}");

            // Dojrzała roślina → „Zbierz” (lot plonu i monet przez NativeGarden).
            g.state.plants[0].growth = 1f; g.state.plants[0].moisture = 50f;
            g.RefreshBedVisual(0);
            yield return new WaitForSeconds(0.3f);
            Kadr(cam, "05-dojrzala");
            int zbiory = g.state.harvests;
            gra.ObsluzDotyk(r0.Srodek);
            yield return new WaitForSeconds(0.35f);
            Kadr(cam, "06-zbior");
            Sprawdz(g.state.harvests == zbiory + 1, "Zbiór liczy się w stanie gry");
            yield return new WaitForSeconds(1.2f);

            // Pusta rabata → „Posadź” (nasiona/monety jak w NativeGarden).
            if (!g.state.plants[0].planted)
            {
                g.state.coins = Mathf.Max(g.state.coins, 200);
                gra.ObsluzDotyk(r0.Srodek);
                yield return null;
                Sprawdz(g.state.plants[0].planted && g.state.plants[0].growth == 0f, "Sadzenie na pustej rabacie");
            }

            // Zakup miejsca 1 (Rabaty 7–8): monety ze stanu gry, rozbudowa przez GardenExpansion.
            MapaMiejsce m01 = null;
            foreach (var m in FindObjectsByType<MapaMiejsce>(FindObjectsSortMode.None)) if (m.id == "m01") m01 = m;
            g.state.coins = Mathf.Max(g.state.coins, 300);
            root.OdswiezMiejsca();
            Sprawdz(m01 && m01.Stan == MapaStan.DoKupienia, "Miejsce 1 do kupienia (" + (m01 ? m01.Etykieta() : "brak") + ")");
            int monety = g.state.coins;
            bool kupiono = gra.Kup(m01, out var kom);
            raport.AppendLine("zakup m01: " + kom);
            root.OdswiezMiejsca();
            gra.Odblokowano(m01);
            Sprawdz(kupiono && g.beds.Length == 8 && g.state.coins == monety - 40, $"Zakup Rabat 7–8: rabaty {g.beds.Length}, monety {monety} → {g.state.coins}");
            Sprawdz(gra.Rabata(6) && gra.Rabata(6).Aktywna && g.beds[6].soil == gra.Rabata(6).ziemia, "Nowe rabaty działają na mapie");
            kam.PokazPunkt(new Vector2(-2.6f, -3.2f), 2.6f);
            yield return new WaitForSeconds(0.7f);
            Kadr(cam, "07-zakup-rabat-7-8");

            // Jabłoń: potrząśnięcie i jabłko (mały bonus).
            MapaObiekt jablon = null;
            foreach (var o in FindObjectsByType<MapaObiekt>(FindObjectsSortMode.None)) if (o.kategoria == "jablon") { jablon = o; break; }
            monety = g.state.coins;
            var dotyk = gra.GetComponent<MapaDotyk>();
            bool trafione = jablon && dotyk.Obsluz(jablon.obraz.bounds.center);
            yield return new WaitForSeconds(1.6f);
            Sprawdz(trafione && g.state.coins == monety + dotyk.monetyZaJablko, $"Jabłoń: potrząśnięcie i jabłko (+{g.state.coins - monety} monet)");

            // Postacie.
            foreach (var n in FindObjectsByType<MapaNpc>(FindObjectsSortMode.None))
                Sprawdz(n.Postac, "Postać na mapie: " + n.wzor);

            // Deszcz z systemu pogody.
            kam.UstawOgrod(true);
            g.ToggleWeather();
            yield return new WaitForSeconds(2.2f);
            Sprawdz(g.IsRaining, "Deszcz włączony z HUD");
            Kadr(cam, "08-deszcz");
            var zycie = gra.GetComponent<MapaZycie>();
            if (g.visitor && g.visitor.gameObject.activeSelf)
            {
                monety = g.state.coins;
                bool krolik = zycie && zycie.Krolik && zycie.Krolik.gameObject.activeSelf && gra.ObsluzDotyk(zycie.Krolik.position + Vector3.up * 0.06f);
                yield return new WaitForSeconds(1.2f);
                Sprawdz(krolik && g.state.coins == monety + 12, $"Królik z deszczu na mapie: dotyk daje prezent (+{g.state.coins - monety})");
            }
            g.ToggleWeather();

            // Cała mapa.
            kam.UstawMape(true);
            yield return new WaitForSeconds(0.5f);
            Kadr(cam, "09-mapa");
            // Wydajność (Edytor, nie telefon): czas klatki i liczba rendererów.
            kam.UstawOgrod(true);
            int klatki = 0; float t0 = Time.realtimeSinceStartup;
            while (klatki < 120) { klatki++; yield return null; }
            float ms = (Time.realtimeSinceStartup - t0) * 1000f / klatki;
            int sr = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Length;
            raport.AppendLine($"czas klatki {ms:F2} ms (Edytor batchmode), SpriteRenderer {sr}");
            Koniec();
        }

        void Koniec()
        {
            Sukces = bledy.Count == 0;
            raport.AppendLine(Sukces ? "WYNIK: PASS" : $"WYNIK: FAIL ({bledy.Count})");
            File.WriteAllText(Path.Combine(katalog, "wynik.txt"), raport.ToString());
            Gotowe = true;
        }

        RenderTexture ekran;

        // Kadr ekranu telefonu (świat + HUD) z tekstury, do której renderuje kamera.
        void Kadr(Camera cam, string nazwa)
        {
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var akt = RenderTexture.active;
            RenderTexture.active = ekran;
            var tex = new Texture2D(szerokosc, wysokosc, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, szerokosc, wysokosc), 0, 0);
            tex.Apply();
            RenderTexture.active = akt;
            File.WriteAllBytes(Path.Combine(katalog, nazwa + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }
    }
}
#endif
