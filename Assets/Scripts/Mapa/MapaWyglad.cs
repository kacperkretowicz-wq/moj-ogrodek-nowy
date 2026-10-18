using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Wygląd interfejsu na mapie w stylu wzorców R04/R07 (decyzja właściciela 18.10): podmienia w czasie gry
    // tła i ikony HUD ogrodu, paneli mapy i dymka na sprite'y zestawu UI (Tools/Mapa/ui.py, jeden atlas).
    // Scena MojOgrodekSprite (T02) zostaje bez zmian; logika, układ i treść HUD też — zmienia się grafika,
    // ikony i kolor napisów na kolorowych przyciskach (biały z obwódką jak „Odbierz wszystko” w R07,
    // stonowany, gdy przycisk jest wyłączony).
    public sealed class MapaWyglad : MonoBehaviour
    {
        public int Podmienione { get; private set; }
        public readonly List<string> Dziennik = new List<string>();

        MapaGra gra;
        readonly HashSet<Graphic> zrobione = new HashSet<Graphic>();

        public void Zastosuj(MapaGra gra, NativeGarden g)
        {
            this.gra = gra;
            if (!g || !g.hud || gra.Ui("arkusz") == null) { Dziennik.Add("brak zestawu UI — wygląd bez zmian"); return; }
            var hud = g.hud.transform;

            // Ikona podlewania gry (dymek nad rabatą, reakcja „Podlane”, panele): konewka z R04 panel 3.
            if (gra.Ui("ikona_konewka")) g.waterIcon = gra.Ui("ikona_konewka");

            // Górny pasek: kapsuły z ikonami wzorca (osobne stare ikony ukryte), liczby na środku kapsuł.
            Kapsula(hud, "Monety · kapsuła", "kapsula_moneta", "coin");
            Kapsula(hud, "Mądrość · kapsuła", "kapsula_gwiazda", "drop");
            Kapsula(hud, "Krople Rosy · kapsuła", "kapsula_kropla", "Rosa · oryginalna kropla");
            if (g.journal && g.journal.basketButton)
            {
                Tlo(g.journal.basketButton.targetGraphic, "kapsula_okragla", false);
                var ikona = Znajdz(g.journal.basketButton.transform, "Ikona źródłowa")?.GetComponent<Image>();
                Ikona(ikona, "ikona_plecak", 1.15f);
            }

            // Dolny dok: tło jak arkusz wzorca; ikony R04 (Sklep, Sąsiedzi), domek „Mój Ogród” z R07, notatnik Kroniki.
            var dok = Znajdz(hud, "Nawigacja z oryginalnymi ikonami");
            if (dok)
            {
                Tlo(dok.GetComponent<Graphic>(), "arkusz", true);
                foreach (var (nazwa, sprite) in new[] { ("Sklep", "ikona_sklep"), ("Okolica", "ikona_sasiedzi"), ("Kronika", "ikona_kronika"), ("Ogród", "ikona_ogrod") })
                {
                    var p = Znajdz(dok, nazwa);
                    if (!p) continue;
                    var tlo = p.GetComponent<Graphic>();
                    if (tlo && tlo != dok.GetComponent<Graphic>()) { tlo.color = new Color(1, 1, 1, 0); zrobione.Add(tlo); }
                    Ikona(Znajdz(p, "Ikona źródłowa")?.GetComponent<Image>(), sprite, 1.3f);
                }
            }

            // Przyciski akcji: pigułki R07 i narzędzia R04 (konewka; łopatka przy „Zbierz”, torebka nasion przy „Posadź”).
            var podlej = Znajdz(hud, "Podlej");
            Przycisk(podlej, "przycisk_niebieski", "przycisk_niebieski_wcisniety");
            Ikona(Znajdz(podlej, "Ikona źródłowa")?.GetComponent<Image>(), "ikona_konewka", 1.35f);
            var zbierz = Znajdz(hud, "Zbierz");
            Przycisk(zbierz, "przycisk_zielony", "przycisk_zielony_wcisniety");
            var ikonaZbierz = Znajdz(zbierz, "Ikona źródłowa")?.GetComponent<Image>();
            Ikona(ikonaZbierz, "ikona_lopatka", 1.35f);
            if (zbierz && ikonaZbierz && zbierz.TryGetComponent(out MapaStanPrzycisku stanZbierz))
                stanZbierz.IkonaWedlugNapisu(ikonaZbierz, new[] { "Zbierz", "Posadź" }, new[] { gra.Ui("ikona_lopatka"), gra.Ui("ikona_nasiona") });
            Przycisk(Znajdz(hud, "Deszcz"), "kafel", null);
            var etykieta = Znajdz(hud, "Śledzone zadanie · etykieta");
            Tlo(etykieta?.GetComponent<Graphic>(), "kafel", false);
            IkonaKroniki(etykieta);
            Tlo(Znajdz(hud, "Wiadomość")?.GetComponent<Graphic>(), "arkusz", true);
            Tlo(Znajdz(hud, "Wybrana rabatka")?.GetComponent<Graphic>(), "arkusz", true);

            // Arkusz HUD (Kronika, Koszyk, Sklep, Halina): tło R04, nagłówki jako kafle, wiersze Koszyka jak karty, X.
            var tresc = Znajdz(hud, "Kronika · treść");
            if (tresc)
            {
                Tlo(tresc.GetComponent<Graphic>(), "arkusz", true);
                foreach (var t in tresc.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name.ToLowerInvariant();
                    if (n.Contains("nagłówek") || t.name.StartsWith("Zasoby · ")) Tlo(t.GetComponent<Graphic>(), "kafel", true);
                }
                var x = Znajdz(tresc, "Zamknij");
                if (x) Zamknij(x);
            }

            // Niskie pola jednowierszowe (np. nazwa gatunku w wierszu Koszyka): Baloo 2 ma wysoką linię, a Unity przy
            // VerticalWrapMode.Truncate nie rysuje wiersza, który się nie mieści — napis znikał zupełnie.
            int odkryte = 0;
            foreach (var t in hud.GetComponentsInChildren<Text>(true))
                if (t.verticalOverflow == VerticalWrapMode.Truncate && t.rectTransform.rect.height < t.fontSize * 1.8f)
                {
                    t.verticalOverflow = VerticalWrapMode.Overflow;
                    odkryte++;
                }
            Dziennik.Add($"niskie pola tekstu bez przycinania: {odkryte}");

            // Odznaki cen w kartach nasion: pigułka R07 (kolor „stać / nie stać” nadal ustawia GardenSeedShop).
            foreach (var sklep in FindObjectsByType<GardenSeedShop>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                for (int i = 0; sklep.priceBadges != null && i < sklep.priceBadges.Length; i++)
                {
                    var odznaka = sklep.priceBadges[i];
                    if (!odznaka || zrobione.Contains(odznaka) || !gra.Ui("przycisk_zielony")) continue;
                    var napis = sklep.priceLabels != null && i < sklep.priceLabels.Length ? sklep.priceLabels[i] : null;
                    Komponent<MapaOdznakaCeny>(odznaka.gameObject).Ustaw(napis, gra.Ui("przycisk_zielony"), gra.Ui("przycisk_nieaktywny"), ObwodkaZielona);
                    zrobione.Add(odznaka);
                    Podmienione++;
                }

            // Pozostałe przyciski HUD i paneli mapy: sprite wg dotychczasowego koloru tła.
            Wszystkie(hud);
            var mapaUi = gra.GetComponent<MapaRoot>();
            if (mapaUi)
            {
                foreach (var c in mapaUi.GetComponentsInChildren<Canvas>(true))
                    if (c.isRootCanvas)
                    {
                        var info = Znajdz(c.transform, "Informacja");
                        if (info) { Tlo(info.GetComponent<Graphic>(), "arkusz", true); var x = Znajdz(info, "Zamknij"); if (x) Zamknij(x); }
                        Wszystkie(c.transform);
                    }
            }
            // Dymek akcji nad rabatą i etykieta wskaźnika samouczka.
            foreach (var c in gra.GetComponentsInChildren<Canvas>(true))
            {
                if (!c.isRootCanvas || c.transform.parent != gra.transform) continue;
                var dymek = Znajdz(c.transform, "Dymek");
                if (dymek) Tlo(dymek.GetComponent<Graphic>(), "arkusz", true);
                var wskaznik = Znajdz(c.transform, "Wskaznik");
                if (wskaznik) Tlo(wskaznik.GetComponent<Graphic>(), "przycisk_zloty", false);
            }
            Dziennik.Add($"podmienione grafiki: {Podmienione}");
        }

        // --- reguły ---

        void Kapsula(Transform hud, string nazwa, string sprite, string staraIkona)
        {
            var t = Znajdz(hud, nazwa);
            if (!t) { Dziennik.Add("brak " + nazwa); return; }
            Tlo(t.GetComponent<Graphic>(), sprite, false);
            if (!t.parent) return;
            var ikona = Znajdz(t.parent, staraIkona);
            if (!ikona) ikona = Znajdz(t, staraIkona);
            var obraz = ikona ? ikona.GetComponent<Image>() : null;
            if (obraz) { obraz.enabled = false; zrobione.Add(obraz); }
            // Liczba na środku wysokości kapsuły (w scenie liczba Mądrości jest przesunięta pod dawną etykietę „pkt opieki”).
            var rt = (RectTransform)t;
            float x0 = rt.anchoredPosition.x - rt.sizeDelta.x * 0.5f, x1 = rt.anchoredPosition.x + rt.sizeDelta.x * 0.5f;
            foreach (Transform s in t.parent)
            {
                if (s == t || !s.TryGetComponent(out Text liczba) || !(s is RectTransform srt)) continue;
                // Dawna etykieta „pkt opieki” nad liczbą: w R04 kapsuła ma tylko ikonę i liczbę.
                if (s.name.StartsWith("Opieka · ")) { liczba.enabled = false; continue; }
                if (srt.anchorMin != rt.anchorMin || srt.anchorMax != rt.anchorMax) continue;
                if (srt.anchoredPosition.x < x0 || srt.anchoredPosition.x > x1) continue;
                srt.anchoredPosition = new Vector2(srt.anchoredPosition.x, rt.anchoredPosition.y);
                liczba.alignment = TextAnchor.MiddleCenter;
            }
        }

        void Przycisk(Transform t, string sprite, string wcisniety)
        {
            if (!t) return;
            var b = t.GetComponent<Button>();
            var tlo = b ? b.targetGraphic : t.GetComponent<Graphic>();
            Tlo(tlo, sprite, false);
            if (b && wcisniety != null && gra.Ui(wcisniety))
            {
                var stany = b.spriteState;
                stany.pressedSprite = gra.Ui(wcisniety); stany.disabledSprite = gra.Ui("przycisk_nieaktywny");
                b.spriteState = stany;
                b.transition = Selectable.Transition.SpriteSwap;
            }
        }

        // Notatnik Kroniki (ten sam co w doku) przy etykiecie śledzonego zadania; napis przesunięty w prawo.
        void IkonaKroniki(Transform etykieta)
        {
            var s = gra.Ui("ikona_kronika");
            if (!etykieta || !s || Znajdz(etykieta, "Ikona Kroniki")) return;
            var r = ((RectTransform)etykieta).rect;
            float bok = Mathf.Max(24f, r.height * 0.9f);
            var go = new GameObject("Ikona Kroniki", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(etykieta, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 0.5f);
            rt.anchoredPosition = new Vector2(bok * 0.2f, 0);
            rt.sizeDelta = new Vector2(bok, bok);
            var img = go.GetComponent<Image>();
            img.sprite = s; img.preserveAspect = true; img.raycastTarget = false;
            foreach (Transform c in etykieta)
                if (c.TryGetComponent(out Text tekst))
                {
                    var trt = tekst.rectTransform;
                    trt.anchoredPosition += new Vector2(bok * 0.55f, 0);
                    trt.sizeDelta -= new Vector2(bok * 1.1f, 0);
                }
            Podmienione++;
        }

        // Kolorowa pigułka R07: biały napis z ciemną obwódką w kolorze obręczy (czytelny na zieleni i błękicie).
        public static readonly Color ObwodkaZielona = new Color(0.19f, 0.33f, 0.13f), ObwodkaNiebieska = new Color(0.10f, 0.26f, 0.42f),
            ObwodkaZlota = new Color(0.46f, 0.27f, 0.07f);

        static void Napisy(Image tlo, string sprite)
        {
            if (!tlo || !sprite.StartsWith("przycisk_") || sprite == "przycisk_nieaktywny") return;
            var obwodka = sprite.Contains("niebieski") ? ObwodkaNiebieska : sprite.Contains("zloty") ? ObwodkaZlota : ObwodkaZielona;
            Komponent<MapaStanPrzycisku>(tlo.gameObject).Ustaw(obwodka);
        }

        void Zamknij(Transform x)
        {
            var b = x.GetComponent<Button>();
            var tlo = b ? b.targetGraphic as Image : x.GetComponent<Image>();
            if (!tlo || !gra.Ui("zamknij")) return;
            UstawSprite(tlo, gra.Ui("zamknij"), Image.Type.Simple);
            tlo.preserveAspect = true;
            foreach (var t in x.GetComponentsInChildren<Text>(true)) if (t.text.Trim() == "×" || t.text.Trim() == "x") t.enabled = false;
        }

        // Każdy przycisk ze zwykłym tłem (RoundedGardenPanel bez sprite'a) dostaje sprite wg koloru: krem → kafel R04,
        // zieleń/złoto/błękit → pigułka R07. Karty list przewijanych też (GardenDrawerTouchLayout pomija tło karty,
        // szukając jej ikony).
        void Wszystkie(Transform korzen)
        {
            foreach (var b in korzen.GetComponentsInChildren<Button>(true))
            {
                var img = b.targetGraphic as Image;
                if (!img || zrobione.Contains(img) || img.sprite) continue;
                if (img.rectTransform.rect.height < 40f) continue;
                Color.RGBToHSV(img.color, out float h, out float s, out float v);
                string sprite = s < 0.3f && v > 0.72f ? "kafel"
                    : h >= 0.19f && h <= 0.45f ? "przycisk_zielony"
                    : h >= 0.06f && h < 0.19f && s >= 0.3f ? "przycisk_zloty"
                    : h >= 0.48f && h <= 0.7f ? "przycisk_niebieski" : null;
                if (sprite == null) continue;
                Tlo(img, sprite, false);
            }
        }

        // Pigułki (przyciski, kapsuły) skalują obramowanie do wysokości; kafel, arkusz i karta mają stałe
        // narożniki wzorca (bez grubych ram na wysokich kafelkach), zmniejszane tylko, gdy się nie mieszczą.
        void Tlo(Graphic g, string sprite, bool staleObramowanie)
        {
            var img = g as Image;
            var s = gra.Ui(sprite);
            if (!img || !s || zrobione.Contains(img)) return;
            UstawSprite(img, s, s.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple);
            bool pigulka = sprite.StartsWith("przycisk_") || sprite.StartsWith("kapsula_");
            if (img.type == Image.Type.Sliced) Komponent<MapaSkalaObramowania>(img.gameObject).Ustaw(staleObramowanie || !pigulka);
            Napisy(img, sprite);
        }

        void UstawSprite(Image img, Sprite s, Image.Type typ)
        {
            img.sprite = s;
            img.type = typ;
            img.color = Color.white;
            img.pixelsPerUnitMultiplier = 1f;
            img.SetAllDirty();
            zrobione.Add(img);
            Podmienione++;
        }

        void Ikona(Image ikona, string sprite, float skala)
        {
            var s = gra.Ui(sprite);
            if (!ikona || !s) return;
            ikona.sprite = s;
            ikona.preserveAspect = true;
            ikona.color = Color.white;
            ikona.rectTransform.localScale = Vector3.one * skala;
            zrobione.Add(ikona);
            Podmienione++;
        }

        // TryGetComponent zamiast „GetComponent ?? AddComponent” (w Edytorze brak komponentu to „fałszywy null”).
        static T Komponent<T>(GameObject go) where T : Component => go.TryGetComponent(out T c) ? c : go.AddComponent<T>();

        static Transform Znajdz(Transform korzen, string nazwa)
        {
            if (!korzen) return null;
            foreach (var t in korzen.GetComponentsInChildren<Transform>(true)) if (t.name == nazwa) return t;
            return null;
        }
    }
}
