using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Wygląd interfejsu na mapie w stylu wzorców R04/R07 (decyzja właściciela 18.10): podmienia w czasie gry
    // tła i ikony HUD ogrodu, paneli mapy i dymka na sprite'y zestawu UI (Tools/Mapa/ui.py, jeden atlas).
    // Scena MojOgrodekSprite (T02) zostaje bez zmian; logika, układ i treść HUD też — zmienia się grafika
    // i kolor napisów na kolorowych przyciskach (biały z obwódką jak „Odbierz wszystko” w R07).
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

            // Górny pasek: kapsuły z ikonami wzorca (osobne stare ikony ukryte).
            Kapsula(hud, "Monety · kapsuła", "kapsula_moneta", "coin");
            Kapsula(hud, "Mądrość · kapsuła", "kapsula_gwiazda", "drop");
            Kapsula(hud, "Krople Rosy · kapsuła", "kapsula_kropla", "Rosa · oryginalna kropla");
            if (g.journal && g.journal.basketButton)
            {
                Tlo(g.journal.basketButton.targetGraphic, "kapsula_okragla", false);
                var ikona = Znajdz(g.journal.basketButton.transform, "Ikona źródłowa")?.GetComponent<Image>();
                Ikona(ikona, "ikona_plecak", 1.15f);
            }

            // Dolny dok: tło jak arkusz wzorca, ikony R04 (Sklep, Sąsiedzi) i notatnik Kroniki z R01/Inbox.
            var dok = Znajdz(hud, "Nawigacja z oryginalnymi ikonami");
            if (dok)
            {
                Tlo(dok.GetComponent<Graphic>(), "arkusz", true);
                foreach (var (nazwa, sprite) in new[] { ("Sklep", "ikona_sklep"), ("Okolica", "ikona_sasiedzi"), ("Kronika", "ikona_kronika"), ("Ogród", null) })
                {
                    var p = Znajdz(dok, nazwa);
                    if (!p) continue;
                    var tlo = p.GetComponent<Graphic>();
                    if (tlo && tlo != dok.GetComponent<Graphic>()) { tlo.color = new Color(1, 1, 1, 0); zrobione.Add(tlo); }
                    var ikona = Znajdz(p, "Ikona źródłowa")?.GetComponent<Image>();
                    if (sprite != null) Ikona(ikona, sprite, 1.25f);
                    else if (ikona) ikona.rectTransform.localScale = Vector3.one * 1.15f;
                }
            }

            // Przyciski akcji i małe elementy.
            Przycisk(Znajdz(hud, "Podlej"), "przycisk_niebieski", "przycisk_niebieski_wcisniety");
            Przycisk(Znajdz(hud, "Zbierz"), "przycisk_zielony", "przycisk_zielony_wcisniety");
            Przycisk(Znajdz(hud, "Deszcz"), "kafel", null);
            Tlo(Znajdz(hud, "Śledzone zadanie · etykieta")?.GetComponent<Graphic>(), "kafel", false);
            Tlo(Znajdz(hud, "Wiadomość")?.GetComponent<Graphic>(), "arkusz", true);
            Tlo(Znajdz(hud, "Wybrana rabatka")?.GetComponent<Graphic>(), "arkusz", true);

            // Arkusz HUD (Kronika, Koszyk, Sklep, Halina) i jego X.
            var tresc = Znajdz(hud, "Kronika · treść");
            if (tresc)
            {
                Tlo(tresc.GetComponent<Graphic>(), "arkusz", true);
                var x = Znajdz(tresc, "Zamknij");
                if (x) Zamknij(x);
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
            if (t.parent)
            {
                var ikona = Znajdz(t.parent, staraIkona);
                if (!ikona) ikona = Znajdz(t, staraIkona);
                var obraz = ikona ? ikona.GetComponent<Image>() : null;
                if (obraz) { obraz.enabled = false; zrobione.Add(obraz); }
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

        // Kolorowa pigułka R07: biały napis z ciemną obwódką w kolorze obręczy (czytelny na zieleni i błękicie).
        static readonly Color ObwodkaZielona = new Color(0.19f, 0.33f, 0.13f), ObwodkaNiebieska = new Color(0.10f, 0.26f, 0.42f),
            ObwodkaZlota = new Color(0.46f, 0.27f, 0.07f);

        void Napisy(Image tlo, string sprite)
        {
            if (!tlo || !sprite.StartsWith("przycisk_") || sprite == "przycisk_nieaktywny") return;
            var obwodka = sprite.Contains("niebieski") ? ObwodkaNiebieska : sprite.Contains("zloty") ? ObwodkaZlota : ObwodkaZielona;
            foreach (var t in tlo.GetComponentsInChildren<Text>(true))
            {
                t.color = Color.white;
                var o = t.GetComponent<Outline>() ?? t.gameObject.AddComponent<Outline>();
                o.effectColor = obwodka; o.effectDistance = new Vector2(2.5f, -2.5f);
            }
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

        // Każdy przycisk ze zwykłym tłem (RoundedGardenPanel bez sprite'a) dostaje sprite wg koloru.
        // Karty i wiersze list przewijanych zostają: GardenDrawerTouchLayout rozpoznaje w nich ikonę po tym,
        // że Image ma sprite (tło ze sprite'em przestawiłby jak ikonę), a ich zaokrąglone kremowe panele
        // z brązową obwódką już odpowiadają kartom R04.
        void Wszystkie(Transform korzen)
        {
            foreach (var b in korzen.GetComponentsInChildren<Button>(true))
            {
                var img = b.targetGraphic as Image;
                if (!img || zrobione.Contains(img) || img.sprite || b.GetComponentInParent<ScrollRect>(true)) continue;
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
        // narożniki wzorca (bez grubych ram na wysokich kafelkach). Małe elementy: narożniki o połowę mniejsze.
        void Tlo(Graphic g, string sprite, bool staleObramowanie)
        {
            var img = g as Image;
            var s = gra.Ui(sprite);
            if (!img || !s || zrobione.Contains(img)) return;
            UstawSprite(img, s, s.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple);
            bool pigulka = sprite.StartsWith("przycisk_") || sprite.StartsWith("kapsula_");
            if (img.type == Image.Type.Sliced)
            {
                var skala = img.GetComponent<MapaSkalaObramowania>() ?? img.gameObject.AddComponent<MapaSkalaObramowania>();
                skala.Ustaw(staleObramowanie || !pigulka);
            }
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

        static Transform Znajdz(Transform korzen, string nazwa)
        {
            if (!korzen) return null;
            foreach (var t in korzen.GetComponentsInChildren<Transform>(true)) if (t.name == nazwa) return t;
            return null;
        }
    }
}
