using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;

namespace Ember.Mapa
{
    // Dane siatki powstają raz na kopii NPC. Źródłowe Sprite/tekstura/importer pozostają nietknięte.
    // Te same renderery, atlas i materiał: nie dokładamy osobnej grafiki na każdy odcinek kończyny.
    public static class MapaNpcSkora
    {
        public static BoneWeight Waga(float odleglosc, float staw1, float staw2, float pas)
        {
            pas = Mathf.Max(.00001f, pas);
            if (odleglosc < staw1 - pas) return new BoneWeight { boneIndex0 = 0, weight0 = 1f };
            if (odleglosc < staw1 + pas)
            {
                float t = Mathf.SmoothStep(0f, 1f, (odleglosc - staw1 + pas) / (2f * pas));
                return new BoneWeight { boneIndex0 = 0, boneIndex1 = 1, weight0 = 1f - t, weight1 = t };
            }
            if (odleglosc < staw2 - pas) return new BoneWeight { boneIndex0 = 1, weight0 = 1f };
            if (odleglosc < staw2 + pas)
            {
                float t = Mathf.SmoothStep(0f, 1f, (odleglosc - staw2 + pas) / (2f * pas));
                return new BoneWeight { boneIndex0 = 1, boneIndex1 = 2, weight0 = 1f - t, weight1 = t };
            }
            return new BoneWeight { boneIndex0 = 2, weight0 = 1f };
        }

        // Zwraca rozwiązanie w płaszczyźnie źródłowej grafiki. Ruch rootu nie jest wynikiem IK.
        public static Vector2 Kolano(Vector2 biodro, Vector2 cel, float udo, float podudzie, float strona)
        {
            Vector2 d = cel - biodro;
            float dist = Mathf.Max(.000001f, d.magnitude);
            Vector2 os = d / dist;
            float x = (udo * udo - podudzie * podudzie + dist * dist) / (2f * dist);
            x = Mathf.Clamp(x, -udo, udo);
            float y = Mathf.Sqrt(Mathf.Max(0f, udo * udo - x * x));
            return biodro + os * x + new Vector2(-os.y, os.x) * y * (strona < 0f ? -1f : 1f);
        }

        // Affine UV pochodzi z rzeczywistego Sprite (także obróconego/przepakowanego w atlasie).
        // Nie czytamy tekstury ani nie zakładamy, że źródło nadal zajmuje prostokąt 160x160 atlasu.
        public static Vector2 Uv(Vector2 punkt, Vector2 p0, Vector2 p1, Vector2 p2,
                                 Vector2 uv0, Vector2 uv1, Vector2 uv2)
        {
            Vector2 a = p1 - p0, b = p2 - p0, d = punkt - p0;
            float det = a.x * b.y - a.y * b.x;
            if (Mathf.Abs(det) < .00000001f) throw new InvalidOperationException("NPC: zdegenerowane UV źródła.");
            float u = (d.x * b.y - d.y * b.x) / det;
            float v = (a.x * d.y - a.y * d.x) / det;
            return uv0 + (uv1 - uv0) * u + (uv2 - uv0) * v;
        }

        public static Sprite Zbuduj(SpriteRenderer obraz, Transform[] kosci, out SpriteSkin skora)
        {
            skora = null;
            if (!obraz || !obraz.sprite || kosci == null || kosci.Length < 1)
                throw new ArgumentException("NPC: brak grafiki albo kości.");
            Sprite zrodlo = obraz.sprite;
            Vector2[] stare = zrodlo.vertices, uv = zrodlo.uv;
            if (stare.Length < 3 || stare.Length != uv.Length)
                throw new InvalidOperationException("NPC: źródłowy Sprite nie ma poprawnej siatki/UV.");
            int a = 1, b = 2;
            for (int i = 1; i < stare.Length; i++)
                if ((stare[i] - stare[0]).sqrMagnitude > (stare[a] - stare[0]).sqrMagnitude) a = i;
            float pole = 0f;
            for (int i = 1; i < stare.Length; i++)
            {
                Vector2 x = stare[a] - stare[0], y = stare[i] - stare[0];
                float p = Mathf.Abs(x.x * y.y - x.y * y.x);
                if (p > pole) { pole = p; b = i; }
            }
            if (pole < .00000001f) throw new InvalidOperationException("NPC: źródłowa siatka nie ma powierzchni.");

            Vector2 p0 = obraz.transform.InverseTransformPoint(kosci[0].position);
            Vector2 p1 = kosci.Length > 1 ? (Vector2)obraz.transform.InverseTransformPoint(kosci[1].position) : p0 + Vector2.down;
            Vector2 p2 = kosci.Length > 2 ? (Vector2)obraz.transform.InverseTransformPoint(kosci[2].position) : p1 + Vector2.down;
            Vector2 os = (p2 - p0).normalized;
            float d1 = Vector2.Dot(p1 - p0, os), d2 = Vector2.Dot(p2 - p0, os);
            float pas = Mathf.Max(1.4f / zrodlo.pixelsPerUnit, Mathf.Min(d1, d2 - d1) * .18f);

            // Siatka z dodatkowymi wierszami dokładnie przy stawach, nie tylko cztery narożniki.
            var xs = new List<float>(); var ys = new List<float>();
            Vector2 min = -zrodlo.pivot / zrodlo.pixelsPerUnit;
            Vector2 max = (zrodlo.rect.size - zrodlo.pivot) / zrodlo.pixelsPerUnit;
            for (int i = 0; i <= 8; i++)
            {
                xs.Add(Mathf.Lerp(min.x, max.x, i / 8f));
                ys.Add(Mathf.Lerp(min.y, max.y, i / 8f));
            }
            foreach (var p in new[] { p0, p1, p2 })
            {
                xs.Add(Mathf.Clamp(p.x, min.x, max.x));
                ys.Add(Mathf.Clamp(p.y, min.y, max.y));
                ys.Add(Mathf.Clamp(p.y - pas, min.y, max.y));
                ys.Add(Mathf.Clamp(p.y + pas, min.y, max.y));
            }
            Porzadkuj(xs); Porzadkuj(ys);
            int n = xs.Count * ys.Count;
            var pozycje = new NativeArray<Vector3>(n, Allocator.Temp);
            var tekstura = new NativeArray<Vector2>(n, Allocator.Temp);
            var wagi = new NativeArray<BoneWeight>(n, Allocator.Temp);
            var indeksy = new NativeArray<ushort>((xs.Count - 1) * (ys.Count - 1) * 6, Allocator.Temp);
            var bind = new NativeArray<Matrix4x4>(kosci.Length, Allocator.Temp);
            Sprite wynik = null;
            try
            {
                for (int y = 0; y < ys.Count; y++) for (int x = 0; x < xs.Count; x++)
                {
                    int i = y * xs.Count + x;
                    Vector2 p = new Vector2(xs[x], ys[y]);
                    pozycje[i] = p;
                    tekstura[i] = Uv(p, stare[0], stare[a], stare[b], uv[0], uv[a], uv[b]);
                    wagi[i] = kosci.Length == 1 ? new BoneWeight { boneIndex0 = 0, weight0 = 1f }
                        : Waga(Vector2.Dot(p - p0, os), d1, d2, pas);
                }
                int j = 0;
                for (int y = 0; y < ys.Count - 1; y++) for (int x = 0; x < xs.Count - 1; x++)
                {
                    ushort i = (ushort)(y * xs.Count + x), r = (ushort)(i + 1), u = (ushort)(i + xs.Count), ur = (ushort)(u + 1);
                    indeksy[j++] = i; indeksy[j++] = u; indeksy[j++] = r;
                    indeksy[j++] = r; indeksy[j++] = u; indeksy[j++] = ur;
                }
                var opis = new SpriteBone[kosci.Length];
                for (int i = 0; i < kosci.Length; i++)
                {
                    bind[i] = kosci[i].worldToLocalMatrix * obraz.transform.localToWorldMatrix;
                    opis[i] = new SpriteBone { name = kosci[i].name, parentId = i - 1, position = kosci[i].localPosition,
                        rotation = kosci[i].localRotation, length = i + 1 < kosci.Length ? Vector3.Distance(kosci[i].position, kosci[i + 1].position) : .01f };
                }
                wynik = UnityEngine.Object.Instantiate(zrodlo);
                wynik.name = zrodlo.name + " · szkielet mapy";
                wynik.hideFlags = HideFlags.DontSave;
                wynik.SetVertexCount(n);
                wynik.SetVertexAttribute(VertexAttribute.Position, pozycje);
                wynik.SetVertexAttribute(VertexAttribute.TexCoord0, tekstura);
                wynik.SetVertexAttribute(VertexAttribute.BlendWeight, wagi);
                wynik.SetIndices(indeksy);
                wynik.SetBindPoses(bind);
                wynik.SetBones(opis);
                obraz.sprite = wynik;
                skora = obraz.gameObject.AddComponent<SpriteSkin>();
                skora.autoRebind = false;
                skora.alwaysUpdate = true;
                skora.forceCpuDeformation = true;
                skora.SetRootBone(kosci[0]);
                SpriteSkinState stan = skora.SetBoneTransforms(kosci);
                if (stan != SpriteSkinState.Ready)
                    throw new InvalidOperationException("NPC: SpriteSkin niegotowy: " + stan);
                return wynik;
            }
            catch
            {
                obraz.sprite = zrodlo;
                if (skora)
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(skora);
                    else UnityEngine.Object.DestroyImmediate(skora);
                }
                if (wynik)
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(wynik);
                    else UnityEngine.Object.DestroyImmediate(wynik);
                }
                throw;
            }
            finally { pozycje.Dispose(); tekstura.Dispose(); wagi.Dispose(); indeksy.Dispose(); bind.Dispose(); }
        }

        static void Porzadkuj(List<float> lista)
        {
            lista.Sort();
            for (int i = lista.Count - 1; i > 0; i--)
                if (Mathf.Abs(lista[i] - lista[i - 1]) < .00001f) lista.RemoveAt(i);
        }
    }
}
