using UnityEngine;

namespace Ember.Mapa
{
    public enum MapaStan { Ogrod, Zablokowane, Wkrotce, DoKupienia, Las }

    // Miejsce na mapie powiązane z wpisami katalogu odblokowań (Tools/SceneLoop/W2/Source/r8).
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
        // Prostokąt dotyku w układzie świata.
        public Rect obszar;
        public SpriteRenderer tabliczka;
        public bool rdzen;

        public MapaStan Stan { get; private set; }

        Transform znacznik;
        float faza;

        public void Ustaw(int poziomGracza, Sprite kropka)
        {
            if (rdzen) Stan = MapaStan.Ogrod;
            else if (stopien < 0) Stan = MapaStan.Wkrotce;
            else if (stopien == 0) Stan = MapaStan.Las;
            else if (poziomGracza >= stopien) Stan = MapaStan.DoKupienia;
            else Stan = MapaStan.Zablokowane;

            // Dostępne miejsce dostaje złotą kropkę nad tabliczką. Tabliczka zostaje
            // bez zmian, bo jej piksele są częścią zdjęcia (nie zmniejszamy jej).
            if (Stan == MapaStan.DoKupienia && tabliczka && kropka && !znacznik)
            {
                var go = new GameObject("Znacznik dostępności");
                go.transform.SetParent(transform, false);
                var b = tabliczka.bounds;
                go.transform.position = new Vector3(b.max.x - 0.04f, b.max.y + 0.06f, 0);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = kropka;
                sr.sortingOrder = 4500;
                znacznik = go.transform;
                faza = Random.value * 6f;
            }
            if (znacznik) znacznik.gameObject.SetActive(Stan == MapaStan.DoKupienia);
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
                case MapaStan.DoKupienia: return monety > 0 ? $"Do kupienia · {monety} monet" : "Dostępne";
                case MapaStan.Zablokowane: return monety > 0 ? $"Od stopnia {stopien} · {monety} monet" : $"Od stopnia {stopien}";
                default: return "";
            }
        }
    }
}
