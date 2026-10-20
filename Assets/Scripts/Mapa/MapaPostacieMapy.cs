using System.Collections.Generic;
using UnityEngine;

namespace Ember.Mapa
{
    // Grafiki postaci w stylu mapy (21.10.2026, Tools/Mapa/postacie.py): Basia, Halina i Zdzisław z A5 wyostrzeni tym samym
    // modelem co zdjęcie mapy, z konturem #5c3d2e jak obiekty mapy, ciepłymi bielami, światłem z lewej u góry,
    // zakładką na stawach i dopełnieniem pod kończynami (bez szwów i dziur w ruchu). Arkusz ma te same nazwy sprite'ów
    // co A5 i to samo płótno w 2× (PPU 200, pivot dół-środek), więc geometria w jednostkach się nie zmienia.
    // Podmieniamy tylko na kopii postaci na mapie (MapaNpc.Zbuduj); scena ogrodu T02 i pliki A5 zostają bez zmian.
    public static class MapaPostacieMapy
    {
        public const string Sciezka = "MapaPostacie/postacie_mapy";
        // Płótno A5: w jego pikselach MapaNpcSzkielet zapisuje stawy, a MapaNpcSkora progi siatki.
        public const float PlotnoA5 = 160f;
        static Dictionary<string, Sprite> grafiki;

        // Jednostki lokalne na piksel płótna A5 (1/100 dla A5 i dla arkusza mapy).
        public static float PikselA5(Sprite s) => s.rect.width / PlotnoA5 / s.pixelsPerUnit;

        public static bool Ma(string nazwa)
        {
            Wczytaj();
            return grafiki.ContainsKey(nazwa);
        }

        // Zwraca liczbę podmienionych rendererów (0, gdy arkusza nie ma w buildzie: zostają grafiki A5).
        public static int Podmien(Transform postac)
        {
            if (!postac) return 0;
            Wczytaj();
            int n = 0;
            foreach (var r in postac.GetComponentsInChildren<SpriteRenderer>(true))
                if (r.sprite && grafiki.TryGetValue(r.sprite.name, out var s) && r.sprite != s) { r.sprite = s; n++; }
            return n;
        }

        static void Wczytaj()
        {
            if (grafiki != null) return;
            grafiki = new Dictionary<string, Sprite>();
            foreach (var s in Resources.LoadAll<Sprite>(Sciezka)) grafiki[s.name] = s;
            if (grafiki.Count == 0) Debug.LogWarning("Mapa: brak arkusza postaci " + Sciezka + " — zostają grafiki A5.");
        }
    }
}
