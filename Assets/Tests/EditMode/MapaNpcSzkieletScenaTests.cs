using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Test korzysta z rzeczywistych starych pivotów/skal A5. Zmienia wyłącznie kopię w PreviewScene.
public class MapaNpcSzkieletScenaTests
{
    static Type Typ(string nazwa) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(nazwa)).First(t => t != null);
    const BindingFlags Pola = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static void Pole(object o, string n, object v) => o.GetType().GetField(n, Pola).SetValue(o, v);
    static object Wywolaj(object o, string n, params object[] args) => o.GetType().GetMethod(n).Invoke(o, args);

    [TestCase("Basia", 65f, 68f, 64f, 83f, 76f, 110f)]
    [TestCase("Pani Halina", 64f, 68f, 61f, 85f, 75f, 117f)]
    [TestCase("Pan Zdzisław", 56f, 65f, 51f, 78f, 65f, 104f)]
    public void AnatomiaPochodziZPikseliA5ANieZHistorycznegoPivota(string wzor, float barkX, float barkY,
        float lokiecX, float lokiecY, float hipX, float hipY)
    {
        const string sciezka = "Assets/Scenes/MojOgrodekSprite.unity";
        Scene previous = SceneManager.GetActiveScene(), opened = default, preview = default;
        GameObject holder = null;
        try
        {
            var scene = SceneManager.GetSceneByPath(sciezka);
            if (!scene.IsValid() || !scene.isLoaded) scene = opened = EditorSceneManager.OpenScene(sciezka, OpenSceneMode.Additive);
            var zrodlo = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Animator>(true))
                .Single(a => a.name.StartsWith(wzor, StringComparison.Ordinal) && a.transform.Find("Visuals"));
            preview = EditorSceneManager.NewPreviewScene();
            holder = new GameObject("Kopia rzeczywistego NPC do odbioru");
            holder.SetActive(false); SceneManager.MoveGameObjectToScene(holder, preview);
            var owner = new GameObject("Kontroler kopii"); owner.transform.SetParent(holder.transform, false);
            var kopia = UnityEngine.Object.Instantiate(zrodlo.gameObject, owner.transform);
            foreach (var m in kopia.GetComponentsInChildren<MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(m);
            foreach (var c in kopia.GetComponentsInChildren<Collider2D>(true)) UnityEngine.Object.DestroyImmediate(c);
            kopia.transform.localPosition = Vector3.zero; kopia.transform.localRotation = Quaternion.identity;
            kopia.transform.localScale = Vector3.one * .2f;
            kopia.GetComponent<Animator>().enabled = false;
            holder.SetActive(true);
            int renderery = kopia.GetComponentsInChildren<SpriteRenderer>(true).Length;
            var npc = owner.AddComponent(Typ("Ember.Mapa.MapaNpc"));
            Pole(npc, "wzor", wzor); Pole(npc, "wysokosc", .25f); Pole(npc, "<Postac>k__BackingField", kopia.transform);
            var skin = owner.AddComponent(Typ("Ember.Mapa.MapaNpcSzkielet"));
            Assert.That(Wywolaj(skin, "Podlacz", npc), Is.True);
            Wywolaj(skin, "Krok", 1f / 60f, Vector2.zero, false, false);
            Assert.That(kopia.GetComponentsInChildren<SpriteRenderer>(true).Length, Is.EqualTo(renderery));
            var sourceArm = kopia.GetComponentsInChildren<Transform>(true).Single(t => t.name == "left-arm");
            var art = sourceArm.Find("art").GetComponent<SpriteRenderer>();
            var shoulder = kopia.GetComponentsInChildren<Transform>(true).Single(t => t.name == "ShoulderL");
            var elbow = shoulder.Find("ElbowL");
            Assert.That(Vector3.Distance(shoulder.position, Piksel(art, barkX, barkY)), Is.LessThan(.000001f));
            Assert.That(Vector3.Distance(elbow.position, Piksel(art, lokiecX, lokiecY)), Is.LessThan(.000001f));
            if (wzor != "Pani Halina")
                Assert.That(Vector3.Distance(shoulder.position, sourceArm.position),
                    Is.GreaterThan(Vector3.Distance(Piksel(art, barkX, barkY), Piksel(art, barkX, barkY + 15f))),
                    "rzeczywisty historyczny pivot leży przy głowie i nie jest użyty jako bark");
            var sourceLeg = kopia.GetComponentsInChildren<Transform>(true).Single(t => t.name == "left-leg");
            var legArt = sourceLeg.Find("art").GetComponent<SpriteRenderer>();
            var hip = kopia.GetComponentsInChildren<Transform>(true).Single(t => t.name == "HipL");
            Assert.That(Vector3.Distance(hip.position, Piksel(legArt, hipX, hipY)), Is.LessThan(.000001f));
            Assert.That((float)Wywolaj(skin, "BladPozyZrodlowej"), Is.LessThan(.00001f));
            // Rzeczywista zmiana oryginalnego kanału Animatora na kopii zachowuje anatomiczny offset.
            sourceArm.localRotation = Quaternion.Euler(0f, 0f, 6f);
            Wywolaj(skin, "Krok", 1f / 60f, Vector2.zero, false, false);
            Assert.That(Vector3.Distance(shoulder.position, Piksel(art, barkX, barkY)), Is.LessThan(.000001f));
            Assert.That(Vector3.Distance(elbow.position, Piksel(art, lokiecX, lokiecY)), Is.LessThan(.000001f));
            Assert.That((float)Wywolaj(skin, "BladPozyZrodlowej"), Is.LessThan(.00001f));
        }
        finally
        {
            if (holder) UnityEngine.Object.DestroyImmediate(holder);
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            if (opened.IsValid() && opened.isLoaded) EditorSceneManager.CloseScene(opened, true);
        }
    }

    static Vector3 Piksel(SpriteRenderer r, float x, float y) => r.transform.TransformPoint(new Vector3(
        (x - r.sprite.pivot.x) / r.sprite.pixelsPerUnit,
        (r.sprite.rect.height - y - r.sprite.pivot.y) / r.sprite.pixelsPerUnit, 0f));
}
