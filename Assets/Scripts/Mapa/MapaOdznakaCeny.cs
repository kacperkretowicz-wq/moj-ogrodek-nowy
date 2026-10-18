using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Odznaka ceny karty nasion (GardenSeedShop) jako pigułka R07. Gra przy każdym odświeżeniu ustawia kolor
    // odznaki (zieleń: można kupić, szarość: nie) — komponent odczytuje ten kolor, przywraca biel sprite'a
    // i dobiera pigułkę: zieloną z białym napisem albo nieaktywną ze stonowanym.
    [DisallowMultipleComponent]
    public sealed class MapaOdznakaCeny : MonoBehaviour
    {
        static readonly Color NapisWylaczony = new Color(0.47f, 0.42f, 0.37f, 1f);

        Image obraz;
        Text napis;
        Outline obwodka;
        Sprite aktywna, nieaktywna;
        Color obwodkaKolor;

        public bool Dostepna { get; private set; } = true;

        public void Ustaw(Text napis, Sprite aktywna, Sprite nieaktywna, Color obwodkaKolor)
        {
            obraz = GetComponent<Image>();
            this.napis = napis;
            this.aktywna = aktywna;
            this.nieaktywna = nieaktywna;
            this.obwodkaKolor = obwodkaKolor;
            if (napis && !napis.TryGetComponent(out obwodka)) obwodka = napis.gameObject.AddComponent<Outline>();
            if (obwodka) obwodka.effectDistance = new Vector2(2f, -2f);
            obraz.type = Image.Type.Sliced;
            if (!TryGetComponent(out MapaSkalaObramowania skala)) skala = gameObject.AddComponent<MapaSkalaObramowania>();
            skala.Ustaw(false);
            Odczytaj();
        }

        void LateUpdate() => Odczytaj();

        void Odczytaj()
        {
            if (!obraz) return;
            var c = obraz.color;
            if (c == Color.white && obraz.sprite) return;        // bez nowego koloru od gry
            Color.RGBToHSV(c, out _, out float s, out _);
            Dostepna = s > 0.2f;
            obraz.sprite = Dostepna ? aktywna : nieaktywna;
            obraz.color = Color.white;
            if (napis) napis.color = Dostepna ? Color.white : NapisWylaczony;
            if (obwodka) obwodka.effectColor = Dostepna ? obwodkaKolor : new Color(0, 0, 0, 0);
        }
    }
}
