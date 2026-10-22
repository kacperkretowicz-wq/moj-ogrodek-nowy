#if UNITY_EDITOR || DEVELOPMENT_BUILD
// Diagnostyka (gałąź boczna, nie do main): kadry chodu postaci 3D do oceny wzrokowej i lista sprite’ów zasłaniających bryłę, 22.10.2026.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ember.Mapa
{
    public sealed class TmpKadryChodu3D : MonoBehaviour
    {
        public bool Gotowe { get; private set; }
        public string Raport => raport.ToString();
        readonly StringBuilder raport = new StringBuilder();
        const int W = 1080, H = 2340, Klatek = 24;

        IEnumerator Start()
        {
            string katalog = "Logs/postacie3d-2026-10-22/kadry";
            var arg = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < arg.Length; i++) if (arg[i] == "-kadryChoduDir") katalog = arg[i + 1];
            Directory.CreateDirectory(katalog);
            float limit = Time.realtimeSinceStartup + 40f;
            while ((!MapaGra.Instancja || !MapaGra.Instancja.Gotowa) && Time.realtimeSinceStartup < limit) yield return null;
            var kam = FindAnyObjectByType<MapaKamera>();
            var cam = kam.GetComponent<Camera>();
            var ekran = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = ekran;
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f;
                c.sortingOrder = 32000 + Mathf.Clamp(c.sortingOrder, 0, 700);
            }
            kam.UstawOgrod(true);
            yield return new WaitForSeconds(3f);
            var postacie = new List<MapaNpc>();
            foreach (var n in FindObjectsByType<MapaNpc>(FindObjectsSortMode.None)) if (n.Postac3D) postacie.Add(n);
            postacie.Sort((a, b) => string.CompareOrdinal(a.wzor, b.wzor));
            raport.AppendLine($"Postaci 3D: {postacie.Count}");
            foreach (var n in postacie) raport.AppendLine(System.FormattableString.Invariant($"Przed nagraniem (t={Time.time:F2}): {n.wzor} PoslizgStopy={n.Postac3D.PoslizgStopy:F5} CzystePodparcia={n.Postac3D.CzystePodparcia}"));
            var sprite = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
            foreach (var npc in postacie)
            {
                float czekaj = Time.realtimeSinceStartup + 12f;
                while (!npc.Idzie && Time.realtimeSinceStartup < czekaj) yield return null;
                kam.PokazPunkt(npc.PozycjaPodstawy + Vector2.up * npc.wysokosc * .5f, kam.najblizej);
                yield return new WaitForSeconds(.8f);
                raport.AppendLine(System.FormattableString.Invariant($"{npc.wzor} przed serią (t={Time.time:F2}): PoslizgStopy={npc.Postac3D.PoslizgStopy:F5}"));
                var grupa = npc.Postac3D.GetComponent<SortingGroup>();
                var zaslony = new SortedDictionary<string, List<int>>();
                var klatki = new List<Color32[]>();
                var srodki = new List<Vector2>();
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                raport.AppendLine($"== {npc.wzor} (orthoSize {cam.orthographicSize:F2}, piks./j. {H / (2f * cam.orthographicSize):F0})");
                for (int k = 0; k < Klatek; k++)
                {
                    var p = npc.Postac3D;
                    var akt = RenderTexture.active;
                    Canvas.ForceUpdateCanvases();
                    cam.Render();
                    RenderTexture.active = ekran;
                    tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                    RenderTexture.active = akt;
                    klatki.Add(tex.GetPixels32());
                    var s = cam.WorldToScreenPoint(new Vector3(npc.PozycjaPodstawy.x, npc.PozycjaPodstawy.y + npc.wysokosc * .5f, cam.transform.position.z + 10f));
                    srodki.Add(s);
                    if (grupa)
                    {
                        var gb = p.GraniceBryly();
                        foreach (var sr in sprite)
                        {
                            if (!sr || !sr.enabled || !sr.gameObject.activeInHierarchy || sr.transform.IsChildOf(npc.transform)) continue;
                            if (sr.sortingLayerID != grupa.sortingLayerID || sr.sortingOrder < grupa.sortingOrder) continue;
                            var b = sr.bounds;
                            if (b.max.x < gb.min.x || b.min.x > gb.max.x || b.max.y < gb.min.y || b.min.y > gb.max.y) continue;
                            var ob = sr.GetComponentInParent<MapaObiekt>();
                            string klucz = System.FormattableString.Invariant($"{sr.gameObject.name} | obiekt {(ob ? ob.id : "-")} / {(ob ? ob.kategoria : "-")} | order {sr.sortingOrder} (grupa {grupa.sortingOrder}) | bounds x {b.min.x:F3}..{b.max.x:F3} y {b.min.y:F3}..{b.max.y:F3}");
                            // bounds i order mogą się zmieniać; klucz z nazwą bez liczb zmiennych zbiera klatki
                            string nazwa = $"{sr.gameObject.name} | obiekt {(ob ? ob.id : "-")} / {(ob ? ob.kategoria : "-")}";
                            if (!zaslony.TryGetValue(nazwa, out var lista)) { zaslony[nazwa] = lista = new List<int>(); raport.AppendLine($"{npc.wzor} ZASLONA pierwsza k{k:00}: {klucz}; bryła x {gb.min.x:F3}..{gb.max.x:F3} y {gb.min.y:F3}..{gb.max.y:F3}"); }
                            lista.Add(k);
                        }
                    }
                    else raport.AppendLine($"{npc.wzor}: brak SortingGroup na Postac3D");
                    raport.AppendLine(System.FormattableString.Invariant(
                        $"{npc.wzor} k{k:00} t={Time.time:F2} Idzie={npc.Idzie} Maszeruje={p.Maszeruje} Kierunek={p.Kierunek:F1} PoslizgStopy={p.PoslizgStopy:F5} CzystePodparcia={p.CzystePodparcia} MinRozstawStop={p.MinRozstawStop:F3} KatL={p.KatLewejNogi:F1} KatP={p.KatPrawejNogi:F1} Wita={p.Wita} Obraca={p.Obraca} poz=({npc.PozycjaPodstawy.x:F3},{npc.PozycjaPodstawy.y:F3}) ekran=({s.x:F0},{s.y:F0})"));
                    yield return new WaitForSeconds(.1f);
                }
                // Stały wycinek dla całej serii (kamera stoi), żeby poślizg stopy był widoczny względem tła.
                float ppu = H / (2f * cam.orthographicSize);
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                foreach (var s in srodki) { minX = Mathf.Min(minX, s.x); maxX = Mathf.Max(maxX, s.x); minY = Mathf.Min(minY, s.y); maxY = Mathf.Max(maxY, s.y); }
                float pol = npc.wysokosc * ppu * .85f;
                int x0 = Mathf.Clamp(Mathf.FloorToInt(minX - pol), 0, W - 2), x1 = Mathf.Clamp(Mathf.CeilToInt(maxX + pol), x0 + 1, W);
                int y0 = Mathf.Clamp(Mathf.FloorToInt(minY - pol), 0, H - 2), y1 = Mathf.Clamp(Mathf.CeilToInt(maxY + pol), y0 + 1, H);
                int cw = x1 - x0, ch = y1 - y0;
                raport.AppendLine($"{npc.wzor} wycinek x {x0}..{x1}, y {y0}..{y1} ({cw}x{ch})");
                var wyc = new Texture2D(cw, ch, TextureFormat.RGB24, false);
                var bufor = new Color32[cw * ch];
                for (int k = 0; k < klatki.Count; k++)
                {
                    var px = klatki[k];
                    for (int y = 0; y < ch; y++) System.Array.Copy(px, (y0 + y) * W + x0, bufor, y * cw, cw);
                    wyc.SetPixels32(bufor); wyc.Apply();
                    File.WriteAllBytes(Path.Combine(katalog, $"{npc.wzor}-{k:00}.png"), wyc.EncodeToPNG());
                }
                Destroy(wyc); Destroy(tex);
                raport.AppendLine($"{npc.wzor} ZASLONY (sortingOrder >= grupy, ta sama warstwa, nachodzą na bryłę): {zaslony.Count}");
                foreach (var z in zaslony) raport.AppendLine($"  {z.Key}: klatki {string.Join(",", z.Value)}");
                kam.UstawOgrod(true);
                yield return new WaitForSeconds(.5f);
            }
            File.WriteAllText(Path.Combine(katalog, "kadry.txt"), raport.ToString());
            cam.targetTexture = null;
            Destroy(ekran);
            Gotowe = true;
        }
    }
}
#endif
