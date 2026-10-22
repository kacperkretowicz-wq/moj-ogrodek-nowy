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
            int a = 1;
            for (int i = 1; i < stare.Length; i++)
                if ((stare[i] - stare[0]).sqrMagnitude > (stare[a] - stare[0]).sqrMagnitude) a = i;
            float pole = 0f;
            for (int i = 1; i < stare.Length; i++)
            {
                Vector2 x = stare[a] - stare[0], y = stare[i] - stare[0];
                float p = Mathf.Abs(x.x * y.y - x.y * y.x);
                if (p > pole) pole = p;
            }
            if (pole < .00000001f) throw new InvalidOperationException("NPC: źródłowa siatka nie ma powierzchni.");

            Vector2 p0 = obraz.transform.InverseTransformPoint(kosci[0].position);
            Vector2 p1 = kosci.Length > 1 ? (Vector2)obraz.transform.InverseTransformPoint(kosci[1].position) : p0 + Vector2.down;
            Vector2 p2 = kosci.Length > 2 ? (Vector2)obraz.transform.InverseTransformPoint(kosci[2].position) : p1 + Vector2.down;
            Vector2 os = (p2 - p0).normalized;
            float d1 = Vector2.Dot(p1 - p0, os), d2 = Vector2.Dot(p2 - p0, os);
            // Progi w pikselach płótna A5 (ta sama siatka dla A5 i arkusza mapy w 2×).
            float piksel = MapaPostacieMapy.PikselA5(zrodlo);
            float pas = Mathf.Max(1.4f * piksel, Mathf.Min(d1, d2 - d1) * .18f);

            // Dzielimy wyłącznie rzeczywiste trójkąty źródła. Rect Sprite może zawierać wycięty
            // margines atlasu; ekstrapolacja do jego narożników pokazałaby sąsiadujące grafiki.
            var punkty = new List<Vector3>(); var uvs = new List<Vector2>(); var trojkaty = new List<ushort>();
            Zagesc(stare, uv, zrodlo.triangles, kosci.Length == 1 ? 0f : 6f * piksel, punkty, uvs, trojkaty);
            int n = punkty.Count;
            var pozycje = new NativeArray<Vector3>(punkty.ToArray(), Allocator.Temp);
            var tekstura = new NativeArray<Vector2>(uvs.ToArray(), Allocator.Temp);
            var wagi = new NativeArray<BoneWeight>(n, Allocator.Temp);
            var indeksy = new NativeArray<ushort>(trojkaty.ToArray(), Allocator.Temp);
            var bind = new NativeArray<Matrix4x4>(kosci.Length, Allocator.Temp);
            Sprite wynik = null;
            try
            {
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = pozycje[i];
                    wagi[i] = kosci.Length == 1 ? new BoneWeight { boneIndex0 = 0, weight0 = 1f }
                        : Waga(Vector2.Dot(p - p0, os), d1, d2, pas);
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

        // Zagęszczenie zachowuje obrys, orientację i barycentryczne UV każdego źródłowego trójkąta.
        public static void Zagesc(Vector2[] v, Vector2[] uv, ushort[] tri, float maksymalnyBok,
                                  List<Vector3> wynik, List<Vector2> tekstura, List<ushort> indeksy)
        {
            float najdluzszy = 0f;
            for (int k = 0; k < tri.Length; k += 3)
            {
                int a = tri[k], b = tri[k + 1], c = tri[k + 2];
                najdluzszy = Mathf.Max(najdluzszy, Mathf.Max(Vector2.Distance(v[a], v[b]),
                    Mathf.Max(Vector2.Distance(v[a], v[c]), Vector2.Distance(v[b], v[c]))));
            }
            // Jeden podział całej siatki eliminuje T-junctions między sąsiadami. Potęga2 daje
            // identyczne próbki binarne również przy przeciwnym porządku końców wspólnej krawędzi.
            int n = 1;
            if (maksymalnyBok > 0f) while (n < 16 && najdluzszy / n > maksymalnyBok) n *= 2;
            for (int k = 0; k < tri.Length; k += 3)
            {
                int a = tri[k], b = tri[k + 1], c = tri[k + 2];
                int start = wynik.Count;
                if (start + (n + 1) * (n + 2) / 2 > ushort.MaxValue)
                    throw new InvalidOperationException("NPC: siatka przekracza limit wierzchołków Sprite.");
                for (int i = 0; i <= n; i++) for (int j = 0; j <= n - i; j++)
                {
                    float x = i / (float)n, y = j / (float)n, z = 1f - x - y;
                    wynik.Add(v[a] * z + v[b] * x + v[c] * y);
                    tekstura.Add(uv[a] * z + uv[b] * x + uv[c] * y);
                }
                for (int i = 0; i < n; i++) for (int j = 0; j < n - i; j++)
                {
                    ushort p = Indeks(start, i, j, n), q = Indeks(start, i + 1, j, n), r = Indeks(start, i, j + 1, n);
                    indeksy.Add(p); indeksy.Add(q); indeksy.Add(r);
                    if (j < n - i - 1)
                    {
                        indeksy.Add(r); indeksy.Add(q); indeksy.Add(Indeks(start, i + 1, j + 1, n));
                    }
                }
            }
        }

        static ushort Indeks(int start, int i, int j, int n) => (ushort)(start + i * (n + 1) - i * (i - 1) / 2 + j);
    }
}
