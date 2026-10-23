using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // B1 (decyzja właściciela 19.10): karta wybranej rabatki. Po lewej roślina (albo paczka nasion pustej rabatki)
    // w kółku z pierścieniem wzrostu; obok nazwa gatunku i rząd pigułek: stan (pusta, rośnie, sucho, mokro, do zbioru),
    // wilgotność z paskiem i zakresem „w sam raz” gatunku, cena nasion albo nasiona w koszyku; „Zmień” po prawej.
    // Dane wprost ze stanu NativeGarden (te same reguły co UpdateHud); dawne dwa wiersze tekstu zostają w grze
    // (wypełniane jak dotąd), tylko niewidoczne. Odświeżenie, gdy gra przepisze tamte napisy (każde UpdateHud).
    [DefaultExecutionOrder(2001)]
    public sealed class MapaKartaRabatki : MonoBehaviour
    {
        public const float Wysokosc = 66f, Miniatura = 58f;

        public string Nazwa => nazwa ? nazwa.text : "";
        public string Stan => stan ? stan.text : "";
        public float Wzrost => pierscien ? (pierscien.enabled ? pierscien.fillAmount : 0f) : 0f;
        public float Wilgotnosc => wilgotnosc != null ? Mathf.Max(0f, wilgotnosc.Wartosc) : 0f;

        MapaGra gra;
        NativeGarden g;
        RectTransform karta, rzad;
        Text nazwa, stan, procent, cena;
        Image tloMiniatury, pierscien, roslina, chipStanu, chipCeny, zakres;
        MapaPasek wilgotnosc;
        RectTransform grupaWody;
        string ostatniA, ostatniB;
        float szerSrodka;

        public void Zbuduj(MapaGra gra, NativeGarden g, RectTransform wybrana, MapaUkladStaly uklad)
        {
            this.gra = gra;
            this.g = g;
            karta = wybrana;
            var tytul = MapaCzcionki.Tytul(gra);
            // Karta rośnie w górę (kotwica i pivot u dołu jak w GardenHudFocus.LayoutNow); szerokość bez zmian.
            karta.sizeDelta = new Vector2(karta.sizeDelta.x, Wysokosc);
            uklad.Zapamietaj(karta);
            if (g.bedLabel) g.bedLabel.enabled = false;
            if (g.actionLabel) g.actionLabel.enabled = false;

            // Miniatura: jasne kółko w kolorze sprawy, tor i pierścień wzrostu (wypełnienie radialne), roślina.
            var mini = MapaUi.Miejsce(MapaUi.Wezel("Rabatka · miniatura", karta), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(6f, 0f), Vector2.one * Miniatura);
            tloMiniatury = MapaUi.Obraz("Tło", mini, gra.Ui("kolo"), MapaPaleta.Jasny(MapaSprawa.Ogrod));
            MapaUi.Wypelnij(tloMiniatury.rectTransform, 6f, 6f, 6f, 6f);
            MapaUi.Wypelnij(MapaUi.Obraz("Tor wzrostu", mini, gra.Ui("pierscien_tor"), Color.white).rectTransform);
            pierscien = MapaUi.Obraz("Wzrost", mini, gra.Ui("pierscien"), MapaPaleta.Glowny(MapaSprawa.Ogrod));
            MapaUi.Wypelnij(pierscien.rectTransform);
            pierscien.type = Image.Type.Filled;
            pierscien.fillMethod = Image.FillMethod.Radial360;
            pierscien.fillOrigin = (int)Image.Origin360.Top;
            pierscien.fillClockwise = true;
            roslina = MapaUi.Obraz("Roślina", mini, null, Color.white);
            MapaUi.Wypelnij(roslina.rectTransform, 11f, 11f, 11f, 11f);

            // Środek: nazwa i rząd pigułek. Prawy brzeg zostawia miejsce na „Zmień”.
            float lewa = 6f + Miniatura + 10f, prawa = g.changeSpeciesButton ? 104f : 12f;
            szerSrodka = karta.sizeDelta.x - lewa - prawa;
            nazwa = MapaUi.Napis("Gatunek", karta, tytul, 20, MapaPaleta.Tekst);
            MapaUi.Miejsce(nazwa.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(lewa, -7f), new Vector2(szerSrodka, 24f));
            rzad = MapaUi.Miejsce(MapaUi.Wezel("Stan rabatki", karta), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(lewa, 9f), new Vector2(szerSrodka, 24f));

            chipStanu = MapaUi.Chip("Stan", rzad, gra, tytul, 14, MapaPaleta.Tor, MapaPaleta.TekstDrugi, out stan);
            grupaWody = MapaUi.Wezel("Wilgotność", rzad);
            var kropla = MapaUi.Obraz("Kropla", grupaWody, gra.Ui("ikona_kropla"), Color.white);
            MapaUi.Miejsce(kropla.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(20f, 20f));
            wilgotnosc = new MapaPasek("Pasek", grupaWody, gra, MapaPaleta.Glowny(MapaSprawa.Woda));
            MapaUi.Miejsce(wilgotnosc.Korzen, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(66f, 14f));
            // Zakres „w sam raz” gatunku: jasna pigułka nad torem, pod wypełnieniem.
            zakres = MapaUi.Obraz("W sam raz", wilgotnosc.Korzen, gra.Ui("pasek"), new Color(MapaPaleta.Glowny(MapaSprawa.Woda).r, MapaPaleta.Glowny(MapaSprawa.Woda).g, MapaPaleta.Glowny(MapaSprawa.Woda).b, 0.3f), false);
            zakres.rectTransform.SetAsFirstSibling();
            procent = MapaUi.Napis("Procent", grupaWody, tytul, 14, MapaPaleta.Ciemny(MapaSprawa.Woda));
            MapaUi.Miejsce(procent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(92f, 0f), new Vector2(40f, 20f));
            chipCeny = MapaUi.Chip("Nasiona", rzad, gra, tytul, 14, MapaPaleta.Jasny(MapaSprawa.Plony), MapaPaleta.Ciemny(MapaSprawa.Plony), out cena, gra.Ui("ikona_moneta"));

            // „Zmień” (wybór gatunku) po prawej, na środku wysokości karty.
            if (g.changeSpeciesButton)
            {
                var z = (RectTransform)g.changeSpeciesButton.transform;
                z.anchorMin = z.anchorMax = new Vector2(0.5f, 0.5f);
                z.anchoredPosition = new Vector2(karta.sizeDelta.x * 0.5f - 52f, 0f);
                uklad.Zapamietaj(z);
            }
            Odswiez(true);
        }

        void LateUpdate() => Odswiez(false);

        void Odswiez(bool zawsze)
        {
            if (!g || !nazwa || g.state?.plants == null || g.beds == null) return;
            string a = g.bedLabel ? g.bedLabel.text : null, b = g.actionLabel ? g.actionLabel.text : null;
            if (!zawsze && ReferenceEquals(a, ostatniA) && ReferenceEquals(b, ostatniB)) return;
            ostatniA = a; ostatniB = b;
            int i = g.SelectedBed;
            if (i < 0 || i >= g.beds.Length || i >= g.state.plants.Length) return;
            var p = g.state.plants[i];
            string gatunek = p.planted ? p.species : g.PlantingSpecies(i) ?? p.species;
            var rule = g.RuleForSpecies(gatunek) ?? g.beds[i].rule;
            if (p == null || rule == null) return;

            MapaUi.Zmiesc(nazwa, rule.name, 20, 15, szerSrodka);

            // Stan: te same progi co UpdateHud.
            MapaSprawa sprawa;
            string napis;
            if (!p.planted) { napis = "Pusta rabatka"; sprawa = MapaSprawa.Ogrod; }
            else if (p.growth >= 1f)
            {
                // Świeży plon (uprawy od 60 min): ile jeszcze zbiór da jakość o stopień lepszą; potem zwykłe „Do zbioru”.
                double swiezy = g.FreshHarvestRemainingMs(i);
                napis = swiezy >= 0 ? "Świeży plon · " + CzasSwiezosci(swiezy) : "Do zbioru";
                sprawa = MapaSprawa.Plony;
            }
            else if (p.moisture < rule.moistureMin) { napis = "Sucho · podlej"; sprawa = MapaSprawa.Handel; }
            else if (p.moisture > rule.moistureMax) { napis = "Mokro · odsącz"; sprawa = MapaSprawa.Woda; }
            else { napis = "Rośnie · " + Mathf.RoundToInt(p.growth * 100f) + "%"; sprawa = MapaSprawa.Ogrod; }
            stan.text = napis;
            chipStanu.color = p.planted ? MapaPaleta.Jasny(sprawa) : MapaPaleta.Tor;
            stan.color = p.planted ? MapaPaleta.Ciemny(sprawa) : MapaPaleta.TekstDrugi;

            // Miniatura: faza rośliny albo paczka nasion pustej rabatki; pierścień = wzrost.
            var faza = g.beds[i].phases;
            int nr = p.growth >= 1f ? 3 : p.growth >= 0.62f ? 2 : p.growth >= 0.25f ? 1 : 0;
            Sprite obraz = p.planted && faza != null && faza.Length > nr ? faza[nr] : Paczka(gatunek);
            if (roslina.sprite != obraz) roslina.sprite = obraz;
            roslina.enabled = obraz;
            pierscien.enabled = p.planted;
            pierscien.fillAmount = Mathf.Clamp01(p.growth);
            pierscien.color = MapaPaleta.Glowny(p.growth >= 1f ? MapaSprawa.Plony : MapaSprawa.Ogrod);
            tloMiniatury.color = MapaPaleta.Jasny(p.growth >= 1f && p.planted ? MapaSprawa.Plony : MapaSprawa.Ogrod);

            // Wilgotność i zakres gatunku.
            wilgotnosc.Ustaw(p.moisture / 100f);
            var zr = zakres.rectTransform;
            zr.anchorMin = new Vector2(Mathf.Clamp01(rule.moistureMin / 100f), 0f);
            zr.anchorMax = new Vector2(Mathf.Clamp01(rule.moistureMax / 100f), 1f);
            zr.offsetMin = new Vector2(0f, 2.5f); zr.offsetMax = new Vector2(0f, -2.5f);
            procent.text = Mathf.RoundToInt(p.moisture) + "%";

            // Nasiona: w koszyku albo cena (tylko pusta rabatka).
            int nasiona = g.SeedCount(gatunek);
            bool pokazCene = !p.planted;
            chipCeny.gameObject.SetActive(pokazCene);
            if (pokazCene)
            {
                // Nasiona w koszyku: paczka i liczba; inaczej moneta i cena (stokrotka: „gratis”).
                bool ikona = nasiona > 0 || rule.seedPrice > 0;
                cena.text = nasiona > 0 ? "×" + nasiona : rule.seedPrice > 0 ? rule.seedPrice.ToString() : "gratis";
                var ik = chipCeny.rectTransform.Find("Ikona");
                if (ik)
                {
                    ik.gameObject.SetActive(ikona);
                    var obrazIkony = ik.GetComponent<Image>();
                    var s = nasiona > 0 ? Paczka(gatunek) : gra.Ui("ikona_moneta");
                    if (obrazIkony.sprite != s) obrazIkony.sprite = s;
                }
                chipCeny.color = MapaPaleta.Jasny(nasiona > 0 ? MapaSprawa.Ogrod : MapaSprawa.Plony);
                cena.color = MapaPaleta.Ciemny(nasiona > 0 ? MapaSprawa.Ogrod : MapaSprawa.Plony);
                MapaUi.DopasujChip(chipCeny, cena, 24f, ikona);
            }
            Uloz();
        }

        // Pigułki od lewej z odstępem; wilgotność ma stałą szerokość (kropla, pasek, procent).
        void Uloz()
        {
            MapaUi.DopasujChip(chipStanu, stan, 24f, false);
            float x = 0f;
            foreach (var rt in new[] { chipStanu.rectTransform, grupaWody, chipCeny.rectTransform })
            {
                if (!rt.gameObject.activeSelf) continue;
                float w = rt == grupaWody ? 130f : rt.sizeDelta.x;
                MapaUi.Miejsce(rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(w, 24f));
                x += w + 6f;
            }
        }

        // „1 h 40 min”, „2 h”, „25 min” (zaokrąglone w górę do minuty).
        public static string CzasSwiezosci(double ms)
        {
            int minuty = Mathf.Max(1, Mathf.CeilToInt((float)(ms / 60000.0)));
            int h = minuty / 60, m = minuty % 60;
            return h == 0 ? m + " min" : m == 0 ? h + " h" : h + " h " + m + " min";
        }

        Sprite Paczka(string gatunek)
        {
            if (g.speciesCatalog && g.speciesCatalog.entries != null)
                foreach (var w in g.speciesCatalog.entries)
                    if (w?.rule != null && w.rule.id == gatunek && w.seedPacket) return w.seedPacket;
            var s = gra.Ui("paczka_" + gatunek);
            return s ? s : gra.Ui("ikona_nasiona");
        }
    }
}
