using UnityEngine;

namespace Ember.Mapa
{
    // Sprawy gry i ich kolory (REKOMENDACJE_2026-10-19: jeden kolor na jedną sprawę — ten sam w pasku, w oknie
    // i na przycisku). Odcienie ocieplone i złagodzone jak stragan Pana Jana (decyzja właściciela 19.10):
    // słomkowy kapelusz, szałwiowy fartuch, koralowa markiza, kremowy papier — pastel zamiast czystej zieleni i błękitu.
    public enum MapaSprawa { Ogrod, Woda, Plony, Handel, Kronika, Urzadz }

    public static class MapaPaleta
    {
        // Wspólne: kontur gry, tekst, tekst drugi, papier okien, tor paska.
        public static readonly Color Kontur = Hex(0x5c3d2e), Tekst = Hex(0x4a3123), TekstDrugi = Hex(0x8a6a55),
            Papier = Hex(0xfff8e9), Tor = Hex(0xf3e4c8);
        // Wskazówka samouczka: miodowa żółć z ciemnym napisem (nie przycisk).
        public static readonly Color Wskazowka = Hex(0xffe08a), WskazowkaTekst = Hex(0x6b4a00);
        // Przyciemnienie pod oknem: ciepły brąz zamiast szarości.
        public static readonly Color Przyciemnienie = new Color(0.27f, 0.17f, 0.10f, 0.42f);

        static readonly Color[] glowny = { Hex(0x86b35a), Hex(0x6aaed6), Hex(0xf0b04e), Hex(0xec8a6a), Hex(0xab8dcf), Hex(0x5bb5a0) };
        static readonly Color[] ciemny = { Hex(0x4f7a2c), Hex(0x2f6a96), Hex(0xa5641a), Hex(0xa44a32), Hex(0x6a4f98), Hex(0x2a786a) };
        static readonly Color[] jasny = { Hex(0xeaf2d6), Hex(0xe0eff8), Hex(0xfdeccd), Hex(0xfde3d8), Hex(0xefe7f8), Hex(0xdbf1eb) };

        public static Color Glowny(MapaSprawa s) => glowny[(int)s];
        public static Color Ciemny(MapaSprawa s) => ciemny[(int)s];
        public static Color Jasny(MapaSprawa s) => jasny[(int)s];

        // Rozeta medalu (A1): cztery oryginały z Inbox — mięta i koral dzielą rozetę z najbliższą sprawą.
        public static string Rozeta(MapaSprawa s) => s == MapaSprawa.Ogrod || s == MapaSprawa.Urzadz ? "rozeta_zielona"
            : s == MapaSprawa.Woda ? "rozeta_niebieska" : s == MapaSprawa.Plony || s == MapaSprawa.Handel ? "rozeta_zlota" : "rozeta_fioletowa";

        // Rodzaj zadania Kroniki (GardenStoryTask.kind) -> sprawa i ikona z atlasu UI.
        public static MapaSprawa ZadaniaSprawa(string rodzaj)
        {
            switch (rodzaj)
            {
                case "plant": case "species": case "plots": case "land": case "orchard": case "greenhouse": case "extension":
                    return MapaSprawa.Ogrod;
                case "water": case "dew": return MapaSprawa.Woda;
                case "harvest": case "cook": return MapaSprawa.Plony;
                case "sell": case "market": case "serve": return MapaSprawa.Handel;
                case "decor": case "exhibition": return MapaSprawa.Urzadz;
                default: return MapaSprawa.Kronika;
            }
        }

        public static string ZadaniaIkona(string rodzaj)
        {
            switch (rodzaj)
            {
                case "plant": case "species": return "ikona_nasiona";
                case "water": case "dew": return "ikona_konewka";
                case "harvest": case "cook": return "ikona_lopatka";
                case "sell": case "market": case "serve": return "ikona_moneta";
                case "plots": case "land": case "orchard": case "greenhouse": case "extension": return "ikona_ogrod";
                case "decor": case "exhibition": return "ikona_urzadz";
                default: return "ikona_kronika";
            }
        }

        static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }
}
