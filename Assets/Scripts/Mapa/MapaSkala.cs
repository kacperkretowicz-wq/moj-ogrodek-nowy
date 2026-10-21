using UnityEngine;

namespace Ember.Mapa
{
    // Skala świata mapy wg zdjęcia (1 piksel zdjęcia = 0,01 j.). Zdjęcie nie ma ludzi ani zwierząt, więc ich
    // rozmiar wynika z obiektów w skali człowieka zmierzonych na wzorcu x4 (21.10.2026, linijka skilla ogrodek-skala-assetow,
    // Docs/Evidence/Skala-2026-10-21): łukowe drzwi domu 0,40 j., drzwi domku rybaka 0,275 j., ganek 0,54 j.,
    // okna 0,30 j., słupki płotu 0,21 j. Mediana to ok. 4,95 m na jednostkę. Budynki na zdjęciu są ściśnięte, a rekwizyty
    // (lada straganu, beczki) powiększone, jak w grach farmerskich; postać mierzymy drzwiami i płotem, po których chodzi.
    public static class MapaSkala
    {
        public const float MetrowNaJednostke = 4.95f;
        // Dorosły 1,65 m ≈ 0,33 j.: wzrost drzwi, ok. 1,6 płotu (wcześniej 0,25–0,28 przy założeniu „drzwi ~0,2 j.”).
        public const float WzrostDoroslego = 1.65f / MetrowNaJednostke;
        // Wzrost postaci w grze: właściciel 21.10 „postacie są za małe” — jak w grach farmerskich postać jest większa niż
        // w skali zdjęcia, ok. wysokości drzwi z kapeluszem (0,40 j.), dla czytelności na telefonie: ×1,26 → ok. 0,42 j.
        public const float WzrostPostaciWGrze = WzrostDoroslego * 1.26f;
        // Motyl ok. 0,55 m w skali mapy (8× więcej niż w naturze, żeby był czytelny na telefonie): ok. 1/4 wzrostu postaci,
        // mniejszy od dojrzałej róży. Kopia motyla ogrodu miała skalę rabat T02: ~0,26 j., tyle co człowiek; 0,09 j. ginęło na kadrze.
        public const float RozpietoscMotyla = 0.11f;

        // Szerokość w świecie bez animowanej skali dzieci (np. skrzydeł motyla w trakcie machnięcia):
        // sprite'y bezpośrednich dzieci w ich pozycjach spoczynkowych, przemnożone przez skalę korzenia.
        public static float SzerokoscSpoczynku(Transform korzen, SpriteRenderer[] czesci)
        {
            if (!korzen || czesci == null) return 0f;
            float min = float.MaxValue, max = float.MinValue;
            foreach (var c in czesci)
            {
                if (!c || !c.sprite) continue;
                var b = c.sprite.bounds;
                float x = c.transform.parent == korzen ? c.transform.localPosition.x : korzen.InverseTransformPoint(c.transform.position).x;
                min = Mathf.Min(min, x + b.min.x);
                max = Mathf.Max(max, x + b.max.x);
            }
            return max > min ? (max - min) * Mathf.Abs(korzen.lossyScale.x) : 0f;
        }

        // Skaluje korzeń tak, żeby szerokość spoczynkowa wynosiła cel; zwraca szerokość przed zmianą.
        public static float DopasujSzerokosc(Transform korzen, SpriteRenderer[] czesci, float cel)
        {
            float teraz = SzerokoscSpoczynku(korzen, czesci);
            if (teraz > 0.0001f) korzen.localScale *= cel / teraz;
            return teraz;
        }
    }
}
