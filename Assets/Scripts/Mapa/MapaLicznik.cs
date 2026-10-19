using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Liczba w kapsule paska „dolicza się” do nowej wartości (jak w grach R04/R07) zamiast skakać.
    // NativeGarden dalej wpisuje prawdziwą wartość do napisu; komponent wykrywa zmianę po LateUpdate gry,
    // zapamiętuje cel i przez krótki czas pokazuje wartości pośrednie, kończąc dokładnie na tekście gry.
    // Napisy nieliczbowe (np. „10 tys.”) przechodzą bez animacji.
    [DefaultExecutionOrder(1000)]
    public sealed class MapaLicznik : MonoBehaviour
    {
        const float Czas = 0.45f;

        Text napis;
        string tekstGry, wypisany;
        long od, cel;
        float t = 1f;

        void Awake()
        {
            napis = GetComponent<Text>();
            tekstGry = wypisany = napis ? napis.text : null;
        }

        void LateUpdate()
        {
            if (!napis) return;
            string teraz = napis.text;
            if (teraz != wypisany)
            {
                // Gra wpisała nową wartość: start od tego, co widać, do nowej liczby.
                bool liczby = long.TryParse(teraz, out long nowy);
                liczby &= long.TryParse(wypisany, out long widac);
                tekstGry = teraz;
                if (!liczby) { wypisany = teraz; t = 1f; return; }
                if (nowy != cel || t >= 1f)
                {
                    od = widac;
                    cel = nowy;
                    t = 0f;
                }
                // ta sama wartość wpisana ponownie w trakcie doliczania: animacja biegnie dalej
            }
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime / Czas);
            float k = 1f - (1f - t) * (1f - t) * (1f - t);   // szybki start, miękkie dojście
            wypisany = t >= 1f ? tekstGry : Mathf.RoundToInt(Mathf.Lerp(od, cel, k)).ToString();
            napis.text = wypisany;
        }

        void OnDisable()
        {
            if (napis && tekstGry != null) napis.text = wypisany = tekstGry;
            t = 1f;
        }
    }
}
