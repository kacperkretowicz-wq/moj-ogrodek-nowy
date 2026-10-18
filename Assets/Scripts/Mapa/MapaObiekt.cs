using UnityEngine;

namespace Ember.Mapa
{
    // Jeden obiekt mapy wycięty ze zdjęcia wzorca (budynek, tabliczka, rabata, drzewo...).
    // Sprite'y obiektów tworzą rozbicie zdjęcia: złożone razem odtwarzają je co do piksela,
    // a każdy obiekt pozostaje osobnym GameObjectem do logiki i edycji.
    [DisallowMultipleComponent]
    public sealed class MapaObiekt : MonoBehaviour
    {
        // 1 piksel zdjęcia wzorca = 0,01 jednostki świata (sprite'y 2x, 200 PPU).
        public const float PikselZdjecia = 0.01f;

        public string id;
        public string typ;
        public string kategoria;
        public string miejsce;
        public bool chroniony;
        public bool przod;
        public SpriteRenderer obraz;

        // Dane wspólnej kępy (Tools/Mapa/kepy.py). Puste id / wysokość 0 zachowują
        // obsługę starszych scen i samodzielnych drzew bez danych segmentacji.
        public string kepaWiatru;
        public float podstawaWiatru;
        [Range(0f, 1f)] public float fazaKepy;
        public float amplitudaKepy = 1f;
        public float wysokoscKepy;

        // Kolejność rysowania dla obiektów ruchomych (np. NPC): ta sama skala co obiekty mapy,
        // czyli numer wiersza zdjęcia, w którym obiekt dotyka ziemi.
        public static int Kolejnosc(float swiatY, float gornaKrawedzMapy)
        {
            return Mathf.RoundToInt((gornaKrawedzMapy - swiatY) / PikselZdjecia);
        }
    }
}
