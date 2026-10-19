using System.Collections.Generic;
using UnityEngine;

namespace Ember.Mapa
{
    // Utrzymuje układ HUD mapy (dok 5 wejść, skrót Kroniki, zwężona etykieta zadania) po GardenHudFocus.LayoutNow,
    // który przy zmianie safe area układa elementy starego HUD od nowa. Działa po nim (kolejność 2000) i tylko
    // przywraca zapamiętane pozycje/rozmiary, gdy ktoś je zmienił.
    [DefaultExecutionOrder(2000)]
    public sealed class MapaUkladStaly : MonoBehaviour
    {
        readonly List<(RectTransform rt, Vector2 poz, Vector2 rozmiar)> elementy = new List<(RectTransform, Vector2, Vector2)>();

        public void Zapamietaj(RectTransform rt)
        {
            if (!rt) return;
            elementy.RemoveAll(e => e.rt == rt);
            elementy.Add((rt, rt.anchoredPosition, rt.sizeDelta));
        }

        void LateUpdate()
        {
            foreach (var (rt, poz, rozmiar) in elementy)
            {
                if (!rt) continue;
                if (rt.anchoredPosition != poz) rt.anchoredPosition = poz;
                if (rt.sizeDelta != rozmiar) rt.sizeDelta = rozmiar;
            }
        }
    }
}
