using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Napis na pigułce R07: biały z obwódką w kolorze obręczy, a gdy przycisk jest wyłączony — ciepła szarość
    // bez obwódki (nie udaje aktywnego). Opcjonalnie ikona zależna od napisu, który ustawia gra
    // (np. NativeGarden zmienia „Zbierz”/„Posadź” na tym samym przycisku).
    [DisallowMultipleComponent]
    public sealed class MapaStanPrzycisku : MonoBehaviour
    {
        static readonly Color NapisWylaczony = new Color(0.47f, 0.42f, 0.37f, 1f);

        Button przycisk;
        Text[] napisy = new Text[0];
        Outline[] obwodki = new Outline[0];
        Color obwodka;
        Image ikona;
        string[] napisyIkon = new string[0];
        Sprite[] spriteIkon = new Sprite[0];
        bool? aktywny;
        string ostatni;

        public bool Aktywny => aktywny ?? true;
        public Sprite Ikona => ikona ? ikona.sprite : null;

        public void Ustaw(Color kolorObwodki)
        {
            przycisk = GetComponent<Button>();
            obwodka = kolorObwodki;
            napisy = GetComponentsInChildren<Text>(true);
            obwodki = new Outline[napisy.Length];
            for (int i = 0; i < napisy.Length; i++)
            {
                obwodki[i] = napisy[i].GetComponent<Outline>() ?? napisy[i].gameObject.AddComponent<Outline>();
                obwodki[i].effectDistance = new Vector2(2.5f, -2.5f);
            }
            aktywny = null;
            Odswiez();
        }

        // Ikona wg napisu: pary (napis, sprite); napis spoza listy zostawia bieżącą ikonę.
        public void IkonaWedlugNapisu(Image obraz, string[] napisy, Sprite[] sprite)
        {
            ikona = obraz;
            napisyIkon = napisy;
            spriteIkon = sprite;
            ostatni = null;
            Odswiez();
        }

        void LateUpdate() => Odswiez();

        void Odswiez()
        {
            bool teraz = !przycisk || przycisk.IsInteractable();
            if (aktywny != teraz)
            {
                aktywny = teraz;
                for (int i = 0; i < napisy.Length; i++)
                {
                    if (!napisy[i]) continue;
                    napisy[i].color = teraz ? Color.white : NapisWylaczony;
                    if (obwodki[i]) obwodki[i].effectColor = teraz ? obwodka : new Color(0, 0, 0, 0);
                }
            }
            if (ikona && napisy.Length > 0 && napisy[0] && napisy[0].text != ostatni)
            {
                ostatni = napisy[0].text;
                for (int i = 0; i < napisyIkon.Length; i++)
                    if (napisyIkon[i] == ostatni && spriteIkon[i]) { ikona.sprite = spriteIkon[i]; break; }
            }
        }
    }
}
