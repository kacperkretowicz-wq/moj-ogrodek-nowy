#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;

namespace Ember.Mapa
{
    public sealed partial class MapaScenariusz
    {
        // Odbiór postaci 3D (21.10.2026): bryła z 17 kośćmi, nogi pracują w przeciwfazie, kadencja spaceru,
        // obrót w pełnym kole bez skoków kąta, powitanie z ręką w górze; kadry „widok gry” i obrót co 45° (8 kadrów).
        IEnumerator SprawdzPostacie3D(MapaNpc[] postacie, MapaKamera kam, Camera cam)
        {
            int n = postacie.Length;
            var minL = new float[n]; var maxL = new float[n]; var probki = new int[n];
            var minKat = new float[n]; var maxKat = new float[n]; var skokKata = new float[n]; var poprzedniKat = new float[n];
            var przeciwfaza = new bool[n];
            for (int i = 0; i < n; i++)
            {
                var p = postacie[i].Postac3D;
                Sprawdz(p.LiczbaKosci == 17 && p.Obraz && p.PredkoscNaturalna > 0.02f,
                    $"{postacie[i].wzor}: postać 3D ma 17 kości i naturalną prędkość chodu {p.PredkoscNaturalna:F3} j/s");
                minL[i] = float.MaxValue; maxL[i] = float.MinValue; poprzedniKat[i] = p.Kierunek; przeciwfaza[i] = true;
                minKat[i] = float.MaxValue; maxKat[i] = float.MinValue;
            }
            float koniec = Time.realtimeSinceStartup + 12f;
            while (Time.realtimeSinceStartup < koniec)
            {
                yield return null;
                for (int i = 0; i < n; i++)
                {
                    var npc = postacie[i]; var p = npc.Postac3D;
                    float d = Mathf.Abs(Mathf.DeltaAngle(poprzedniKat[i], p.Kierunek));
                    skokKata[i] = Mathf.Max(skokKata[i], d / Mathf.Max(Time.deltaTime, 1e-3f));
                    poprzedniKat[i] = p.Kierunek;
                    minKat[i] = Mathf.Min(minKat[i], p.Kierunek); maxKat[i] = Mathf.Max(maxKat[i], p.Kierunek);
                    if (!npc.Idzie) continue;
                    probki[i]++;
                    minL[i] = Mathf.Min(minL[i], p.KatLewejNogi); maxL[i] = Mathf.Max(maxL[i], p.KatLewejNogi);
                    przeciwfaza[i] &= Mathf.Abs(p.KatLewejNogi + p.KatPrawejNogi) < 0.05f;
                }
            }
            for (int i = 0; i < n; i++)
            {
                var npc = postacie[i];
                raport.AppendLine($"Postać 3D {npc.wzor}: próbek chodu {probki[i]}, zakres biodra {minL[i]:F1}…{maxL[i]:F1}°, kąt {minKat[i]:F0}…{maxKat[i]:F0}°, najszybszy obrót {skokKata[i]:F0}°/s");
                Sprawdz(probki[i] >= 10 && maxL[i] - minL[i] > 15f && przeciwfaza[i],
                    $"{npc.wzor}: nogi 3D pracują w przeciwfazie podczas chodu (zakres biodra {maxL[i] - minL[i]:F1}°)");
                Sprawdz(skokKata[i] <= 900f, $"{npc.wzor}: obrót płynny, bez przeskoku kąta ({skokKata[i]:F0}°/s)");
            }
            foreach (var npc in postacie)
            {
                kam.PokazPunkt(npc.PozycjaPodstawy + Vector2.up * npc.wysokosc * .5f, kam.najblizej);
                yield return new WaitForSeconds(.5f);
                Kadr(cam, "npc-" + npc.wzor + "-widok-gry");
                // Obrót 360°: kontroler wyłączony, sami ustawiamy kierunek (przód, półprofile, profile, tył).
                bool wl = npc.enabled;
                npc.enabled = false;
                var obr = npc.Postac3D.transform.Find("Pochylenie/Obrót");
                var zachowany = obr.localRotation;
                try
                {
                    for (int k = 0; k < 8; k++)
                    {
                        obr.localRotation = Quaternion.Euler(0, 180f + k * 45f, 0);
                        yield return null;
                        Kadr(cam, $"npc-{npc.wzor}-360-{k * 45:000}");
                    }
                }
                finally { obr.localRotation = zachowany; npc.enabled = wl; }
                npc.Przywitaj(npc.PozycjaPodstawy + Vector2.left);
                yield return new WaitForSeconds(.6f);
                Sprawdz(npc.Postac3D.Wita && npc.KierunekPatrzenia == -1 && !npc.Idzie,
                    $"{npc.wzor}: powitanie zatrzymuje marsz, obraca półprofilem do gracza i macha ręką");
                Kadr(cam, "npc-" + npc.wzor + "-powitanie");
            }
        }
    }
}
#endif
