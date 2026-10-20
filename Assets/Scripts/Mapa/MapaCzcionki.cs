using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Zestaw czcionek „Polecana” (decyzja właściciela 19.10): tytuły, przyciski i liczby Baloo 2 ExtraBold, opisy
    // i komunikaty Nunito, słowa Pani Haliny Playpen Sans. Pliki z licencją OFL w Assets/Fonts. Stara Baloo 2 Bold
    // jest podmieniana wszędzie na ExtraBold (jedna tekstura czcionki na ekranie — bez dodatkowych batchy);
    // Nunito tylko w dłuższych opisach, Playpen Sans tylko w dymku Haliny.
    public static class MapaCzcionki
    {
        public static Font Tytul(MapaGra g) => g && g.czcionkaTytul ? g.czcionkaTytul : g ? g.czcionka : null;
        public static Font Opis(MapaGra g) => g && g.czcionkaOpis ? g.czcionkaOpis : Tytul(g);
        public static Font Halina(MapaGra g) => g && g.czcionkaHalina ? g.czcionkaHalina : Opis(g);

        static bool StaraBaloo(Font f) => f && (f.name.StartsWith("Baloo2-Bold") || f.name == "Baloo 2");

        // Wszystkie napisy w scenach (HUD T02, mapa, stragan): Baloo 2 Bold -> ExtraBold. Zwraca liczbę podmienionych.
        public static int PodmienBaloo(MapaGra g)
        {
            var nowa = g ? g.czcionkaTytul : null;
            if (!nowa) return 0;
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.font != nowa && StaraBaloo(t.font)) { t.font = nowa; n++; }
            return n;
        }

        // Opis (komunikat, list, wyjaśnienie w oknie): Nunito. Nunito ma niższą linię niż Baloo 2, więc ten sam
        // rozmiar wygląda na mniejszy — +1 pkt i odstęp wierszy jak w makiecie (1,1).
        public static void JakoOpis(MapaGra g, Text t)
        {
            var f = Opis(g);
            if (!t || !f || t.font == f) return;
            t.font = f;
            t.fontSize += 1;
            t.lineSpacing = 1.1f;
        }
    }
}
