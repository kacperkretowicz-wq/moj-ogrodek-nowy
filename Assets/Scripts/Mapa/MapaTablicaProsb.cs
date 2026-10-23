using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Tablica 3 próśb (rytm dnia): zakładki Halina · Basia · Zdzisław nad kartą prośby w „Okolicy”. Karta, przyciski
    // i zapis to dalej GardenJournalView i GardenNeighborOrders (scena T02 bez zmian); zakładka wybiera tylko mieszkańca
    // (GardenNeighborOrders.Selected). Od rozdziału 3 Kroniki — wcześniej karta pokazuje samą Halinę, jak dotąd.
    // Zakładka mieszkańca, któremu można już oddać kwiaty, ma zielone tło. Portret jest tylko dla Haliny (zmniejszony,
    // żeby zmieścić zakładki); przy Basi i Zdzisławie list zajmuje całą szerokość.
    public sealed class MapaTablicaProsb : MonoBehaviour
    {
        public const float ZakladkaY = 62f, ZakladkaW = 142f, ZakladkaH = 38f;
        public RectTransform Zakladki => korzen;
        public Button Zakladka(int slot) => slot >= 0 && slot < przyciski.Length ? przyciski[slot] : null;
        public bool Widoczne => korzen && korzen.gameObject.activeSelf;

        MapaGra gra;
        NativeGarden g;
        RectTransform korzen, portret, list;
        Vector2 portretPoz, portretRozmiar, listPoz, listRozmiar;
        readonly Button[] przyciski = new Button[3];
        readonly Image[] tla = new Image[3];
        readonly Text[] napisy = new Text[3];
        string ostatni;

        public void Zbuduj(MapaGra gra, NativeGarden g)
        {
            this.gra = gra;
            this.g = g;
            var journal = g ? g.journal : null;
            if (!journal || !journal.orderRoot || !gra.Ui("zakladka")) return;
            var rodzic = journal.orderRoot.transform.parent;
            portret = rodzic.Find("Portret Haliny") as RectTransform;
            list = journal.letterScroll ? (RectTransform)journal.letterScroll.transform : null;
            if (portret) { portretPoz = portret.anchoredPosition; portretRozmiar = portret.sizeDelta; }
            if (list) { listPoz = list.anchoredPosition; listRozmiar = list.sizeDelta; }
            korzen = MapaUi.Wezel("Tablica próśb · zakładki", rodzic);
            MapaUi.Miejsce(korzen, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(0f, ZakladkaY), new Vector2(3 * ZakladkaW + 12f, ZakladkaH));
            var czcionka = MapaCzcionki.Tytul(gra);
            for (int i = 0; i < przyciski.Length; i++)
            {
                int slot = i;
                tla[i] = MapaUi.Obraz("Zakładka " + GardenNeighborOrders.ResidentName(i), korzen, gra.Ui("zakladka"), Color.white);
                tla[i].raycastTarget = true;
                MapaUi.Miejsce(tla[i].rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2((i - 1) * (ZakladkaW + 6f), 0f), new Vector2(ZakladkaW, ZakladkaH));
                napisy[i] = MapaUi.Napis("Napis", tla[i].rectTransform, czcionka, 19, MapaPaleta.Tekst, TextAnchor.MiddleCenter);
                MapaUi.Wypelnij(napisy[i].rectTransform);
                MapaUi.Zmiesc(napisy[i], i == 2 ? "Zdzisław" : GardenNeighborOrders.ResidentName(i), 19, 14, ZakladkaW - 12f);
                przyciski[i] = tla[i].gameObject.AddComponent<Button>();
                przyciski[i].targetGraphic = tla[i];
                przyciski[i].transition = Selectable.Transition.None;
                przyciski[i].onClick.AddListener(() => Wybierz(slot));
                tla[i].gameObject.AddComponent<GardenButtonPress>();
                MapaStrefaDotyku.Dodaj(tla[i].rectTransform);
            }
            korzen.gameObject.SetActive(false);
        }

        public void Wybierz(int slot)
        {
            if (!g || !g.neighborOrders) return;
            g.neighborOrders.Selected = slot;
            gra.ZglosAktywnosc();
            gra.Dzwieki?.Touch();
            g.journal.Refresh();
            Odswiez(true);
        }

        void LateUpdate() => Odswiez(false);

        void Odswiez(bool zawsze)
        {
            if (!korzen || !g || !g.journal || !g.neighborOrders) return;
            var orders = g.neighborOrders;
            bool widac = g.journal.ActiveTab == 4 && g.journal.orderRoot.activeInHierarchy && orders.BoardOpen;
            int slot = widac ? orders.Selected : 0;
            // Klucz stanu bez alokacji w zwykłej klatce: widoczność, wybór i to, komu można oddać kwiaty.
            int gotowe = widac ? (orders.CanFulfillSlot(0) ? 1 : 0) | (orders.CanFulfillSlot(1) ? 2 : 0) | (orders.CanFulfillSlot(2) ? 4 : 0) : 0;
            string klucz = widac ? StanKlucz(slot, gotowe) : null;
            if (!zawsze && ReferenceEquals(klucz, ostatni)) return;
            ostatni = klucz;
            if (korzen.gameObject.activeSelf != widac) korzen.gameObject.SetActive(widac);
            // Portret Haliny zmniejszony nad zakładkami; przy Basi i Zdzisławie bez portretu, list na całą szerokość.
            if (portret)
            {
                portret.gameObject.SetActive(!widac || slot == 0);
                portret.sizeDelta = widac ? portretRozmiar * 0.74f : portretRozmiar;
                portret.anchoredPosition = widac ? new Vector2(portretPoz.x + 14f, portretPoz.y + 18f) : portretPoz;
            }
            if (list)
            {
                // Szeroki list zaczyna się pod końcem wstęgi nagłówka (pierwsza linijka wchodziła pod jej lewy koniec).
                bool szeroki = widac && slot != 0;
                list.sizeDelta = szeroki ? new Vector2(440f, listRozmiar.y - 24f) : listRozmiar;
                list.anchoredPosition = szeroki ? new Vector2(0f, listPoz.y - 12f) : listPoz;
            }
            if (!widac) return;
            for (int i = 0; i < przyciski.Length; i++)
            {
                bool aktywna = i == slot, mozna = (gotowe & (1 << i)) != 0;
                var s = gra.Ui(aktywna ? "zakladka_aktywna" : "zakladka");
                if (s && tla[i].sprite != s) tla[i].sprite = s;
                tla[i].color = mozna && !aktywna ? MapaPaleta.Jasny(MapaSprawa.Ogrod) : Color.white;
                napisy[i].color = mozna ? MapaPaleta.Ciemny(MapaSprawa.Ogrod) : MapaPaleta.Tekst;
            }
        }

        // Interning klucza: 3 wybory × 8 stanów gotowości, bez nowego napisu co klatkę.
        static readonly string[] klucze = new string[24];
        static string StanKlucz(int slot, int gotowe) => klucze[slot * 8 + gotowe] ??= slot + ":" + gotowe;
    }
}
