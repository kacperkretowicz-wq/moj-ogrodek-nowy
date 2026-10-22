using System;
using UnityEngine;

namespace Ember.Mapa
{
    public enum MapaStan { Ogrod, Zablokowane, Wkrotce, DoKupienia, Las, Odblokowane }

    // Jeden wpis katalogu odblokowań r8 (Tools/SceneLoop/W2/Source/r8/katalog-odblokowan-r8.json).
    [Serializable]
    public sealed class MapaOferta
    {
        public string id;
        public string nazwa;
        public string rodzaj;
        // W tej wersji działają tylko pary rabat; pozostałe miejsca czekają na swoje systemy.
        public bool Dziala => rodzaj == "para";
        public int stopien;
        public int monety;
        // Para rabat: liczba rabat po zakupie (8, 10, …); 0 dla budynków i miejsc.
        public int rabatyPoZakupie;
        public string[] wymaga = new string[0];
    }

    // Miejsce na mapie powiązane z wpisami katalogu odblokowań.
    // Liczba na tabliczce = stopień Mądrości, od którego miejsce można kupić.
    [DisallowMultipleComponent]
    public sealed class MapaMiejsce : MonoBehaviour
    {
        public string id;
        public string nazwa;
        [TextArea] public string opis;
        // -1 = „Wkrótce” (zwierzęta, T31); 0 = ogród gracza albo las.
        public int stopien;
        public int monety;
        public string[] katalog = new string[0];
        public MapaOferta[] oferty = new MapaOferta[0];
        // Miejsca, które trzeba mieć wcześniej (np. pasieka wymaga Łąki sąsiadki).
        public string[] wymagaMiejsc = new string[0];
        // Prostokąt dotyku w układzie świata.
        public Rect obszar;
        public SpriteRenderer tabliczka;
        // Wlasny pusty wariant: identyczna geometria i alfa jak tabliczka ze zdjecia.
        public Sprite tabliczkaBezLiczby;
        public bool rdzen;

        public MapaStan Stan { get; private set; }
        // Następny wpis do kupienia (null, gdy wszystko kupione albo brak wpisów).
        public MapaOferta Nastepna { get; private set; }
        public string Powod { get; private set; } = "";

        Transform znacznik, odznaka;
        SpriteRenderer znacznikSr;
        Sprite tabliczkaZdjecia;
        TextMesh liczbaTabliczki;
        MeshRenderer liczbaObraz;
        int dopasowaniaLiczby;
        float faza;
        MapaObiekt[] obiekty;

        public MapaObiekt[] Obiekty => obiekty ??= GetComponentsInChildren<MapaObiekt>(true);

        // Stan z gry: stopień gracza, kupione wpisy (para = liczba rabat) i miejsca.
        // rabaty: obecna liczba rabat gracza (-1 = nieznana, mapa bez NativeGarden).
        public void Ustaw(int poziomGracza, Func<MapaOferta, bool> kupione, Func<string, bool> miejsceKupione, Sprite kropka,
                          Sprite tabliczkaPusta = null, Sprite znakOdblokowane = null, int rabaty = -1)
        {
            Nastepna = null;
            Powod = "";
            if (rdzen) Stan = MapaStan.Ogrod;
            else if (stopien < 0) Stan = MapaStan.Wkrotce;
            else if (stopien == 0) Stan = MapaStan.Las;
            else
            {
                bool wPrzyszlosci = false;
                foreach (var o in oferty)
                {
                    if (o == null) continue;
                    if (!o.Dziala) { wPrzyszlosci = true; continue; }
                    if (Nastepna == null && !kupione(o)) Nastepna = o;
                }
                if (Nastepna == null && wPrzyszlosci) Stan = MapaStan.Wkrotce;
                else if (oferty.Length > 0 && Nastepna == null) Stan = MapaStan.Odblokowane;
                else if (Nastepna == null) Stan = poziomGracza >= stopien ? MapaStan.DoKupienia : MapaStan.Zablokowane;
                else
                {
                    string brak = null;
                    foreach (var w in wymagaMiejsc)
                        if (!miejsceKupione(w)) { brak = w; break; }
                    if (poziomGracza < Nastepna.stopien) { Stan = MapaStan.Zablokowane; Powod = "Od stopnia " + Nastepna.stopien; }
                    // Pary rabat idą po kolei, jak w MapaGra.Kup (B10.5): dalsza para czeka i podaje parę do kupienia teraz.
                    else if (Nastepna.rodzaj == "para" && rabaty >= 0 && rabaty < Nastepna.rabatyPoZakupie - 2)
                    { Stan = MapaStan.Zablokowane; Powod = $"Najpierw: Rabaty {rabaty + 1}–{rabaty + 2}"; }
                    else if (brak != null && Nastepna.rodzaj != "para") { Stan = MapaStan.Zablokowane; Powod = "Najpierw: " + brak; }
                    else Stan = MapaStan.DoKupienia;
                }
            }

            if (tabliczka && !tabliczkaZdjecia) tabliczkaZdjecia = tabliczka.sprite;

            // Dostępne miejsce dostaje złotą kropkę nad tabliczką. Tabliczka zostaje
            // bez zmian, bo jej piksele są częścią zdjęcia (nie zmniejszamy jej).
            if (Stan == MapaStan.DoKupienia && tabliczka && kropka && !znacznik)
            {
                var go = new GameObject("Znacznik dostępności");
                go.transform.SetParent(transform, false);
                var b = tabliczka.bounds;
                go.transform.position = new Vector3(b.max.x - 0.04f, b.max.y + 0.06f, 0);
                znacznikSr = go.AddComponent<SpriteRenderer>();
                znacznikSr.sprite = kropka;
                znacznikSr.sortingOrder = 4500;
                znacznik = go.transform;
                faza = UnityEngine.Random.value * 6f;
            }
            if (znacznik) znacznik.gameObject.SetActive(Stan == MapaStan.DoKupienia);

            // Wlasny wariant zachowuje obrys tej tabliczki; argument pozostaje dla zgodnosci.
            var pusta = tabliczkaBezLiczby ? tabliczkaBezLiczby : tabliczkaPusta;
            bool odblok = Stan == MapaStan.Odblokowane && tabliczka && pusta;
            if (odblok && !odznaka)
            {
                tabliczka.sprite = pusta;
                var go = new GameObject("Odblokowane");
                go.transform.SetParent(tabliczka.transform, false);
                var b = tabliczka.bounds;
                go.transform.position = new Vector3(b.center.x, b.min.y + b.size.y * 0.66f, 0);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = znakOdblokowane;
                sr.sortingOrder = tabliczka.sortingOrder + 1;
                odznaka = go.transform;
            }
            else if (!odblok && odznaka)
            {
                if (tabliczkaZdjecia) tabliczka.sprite = tabliczkaZdjecia;
                Destroy(odznaka.gameObject);
                odznaka = null;
            }

            // Zdjęcie ma tu cyfrę 10; własny pusty wariant zachowuje geometrię, tekst pokazuje aktualny stopień 7.
            UstawLiczbeTabliczki(id == "m10" && stopien == 7 && Stan != MapaStan.Odblokowane, tabliczkaPusta);

            // Miejsca zamknięte są lekko przygaszone (dane wiatru w kolorze zostają).
            float jasnosc = Stan == MapaStan.Zablokowane ? 0.84f : 1f;
            var wiatr = MapaWiatr.Instancja;
            foreach (var o in Obiekty)
            {
                if (!o.obraz || o.typ == "tabliczka" || o.typ == "drogowskaz") continue;
                if (wiatr) wiatr.UstawJasnosc(o.obraz, jasnosc);
            }
        }

        void UstawLiczbeTabliczki(bool widoczna, Sprite ogolnaPusta)
        {
            if (liczbaTabliczki) liczbaTabliczki.gameObject.SetActive(widoczna);
            var pusta = tabliczkaBezLiczby ? tabliczkaBezLiczby : ogolnaPusta;
            if (!widoczna || !tabliczka || !pusta) return;
            tabliczka.sprite = pusta;
            if (!liczbaTabliczki)
            {
                var go = new GameObject("Stopień na tabliczce");
                go.transform.SetParent(tabliczka.transform, false);
                liczbaTabliczki = go.AddComponent<TextMesh>();
                var gra = MapaGra.Instancja;
                var font = gra && gra.czcionka ? gra.czcionka : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                liczbaTabliczki.font = font;
                liczbaTabliczki.fontSize = 100;
                liczbaTabliczki.characterSize = 1f;
                liczbaTabliczki.anchor = TextAnchor.MiddleCenter;
                liczbaTabliczki.alignment = TextAlignment.Center;
                liczbaTabliczki.color = new Color(0.36f, 0.24f, 0.18f);
                liczbaObraz = go.GetComponent<MeshRenderer>();
                liczbaObraz.sharedMaterial = font.material;
                liczbaObraz.sortingLayerID = tabliczka.sortingLayerID;
                liczbaObraz.sortingOrder = tabliczka.sortingOrder + 1;
                liczbaObraz.enabled = false;
            }
            liczbaTabliczki.text = stopien.ToString();
            // Tekst otrzymuje geometrię po utworzeniu komponentu; nie pokazuj niedopasowanej wielkiej cyfry.
            dopasowaniaLiczby = 2;
        }

        void LateUpdate()
        {
            if (dopasowaniaLiczby <= 0 || !liczbaTabliczki || !liczbaTabliczki.gameObject.activeSelf || !liczbaObraz || !tabliczka) return;
            if (liczbaObraz.bounds.size.y <= 0f) return;
            var b = tabliczka.bounds;
            // ROI starej liczby ze źródła tabliczki (Tools/Mapa/tabliczki.py, tab-10).
            var srodek = new Vector3(b.min.x + b.size.x * (116f / 238f), b.min.y + b.size.y * (191.5f / 259f), tabliczka.transform.position.z);
            liczbaTabliczki.transform.localScale *= b.size.y * (103f / 259f) / liczbaObraz.bounds.size.y;
            liczbaTabliczki.transform.position += srodek - liczbaObraz.bounds.center;
            liczbaObraz.enabled = true;
            dopasowaniaLiczby--;
        }

        void Update()
        {
            if (!znacznik || !znacznik.gameObject.activeSelf) return;
            faza += Time.deltaTime * 3f;
            float s = 0.9f + 0.12f * Mathf.Sin(faza);
            znacznik.localScale = new Vector3(s, s, 1);
        }

        public string Etykieta()
        {
            switch (Stan)
            {
                case MapaStan.Ogrod: return "Twój ogród";
                case MapaStan.Wkrotce: return "Wkrótce";
                case MapaStan.Odblokowane: return "Odblokowane";
                case MapaStan.DoKupienia:
                    return Nastepna != null ? $"Do kupienia: {Nastepna.nazwa} · {Nastepna.monety} monet" : (monety > 0 ? $"Do kupienia · {monety} monet" : "Dostępne");
                case MapaStan.Zablokowane:
                    if (Nastepna != null) return $"{Powod} · {Nastepna.nazwa} · {Nastepna.monety} monet";
                    return monety > 0 ? $"Od stopnia {stopien} · {monety} monet" : $"Od stopnia {stopien}";
                default: return "";
            }
        }
    }
}
