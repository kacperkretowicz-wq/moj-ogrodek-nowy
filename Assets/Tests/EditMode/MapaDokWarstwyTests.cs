using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class MapaDokWarstwyTests
{
    GameObject root;
    static MethodInfo UmiescPod => AppDomain.CurrentDomain.GetAssemblies()
        .Select(a => a.GetType("Ember.Mapa.MapaDokAktywny"))
        .First(t => t != null).GetMethod("UmiescPod", BindingFlags.Static | BindingFlags.NonPublic);

    [TearDown]
    public void Posprzataj() { if (root) UnityEngine.Object.DestroyImmediate(root); }

    [TestCase(0, 0)]
    [TestCase(0, 4)]
    [TestCase(5, 0)]
    [TestCase(5, 4)]
    public void PodkladZawszeBezposrednioPodIkona(int start, int cel)
    {
        root = new GameObject("Dok testu");
        var wejscia = new Transform[5];
        for (int i = 0; i < wejscia.Length; i++)
        {
            wejscia[i] = new GameObject("Wejście " + i).transform;
            wejscia[i].SetParent(root.transform, false);
        }
        var tlo = new GameObject("Podkład").transform;
        tlo.SetParent(root.transform, false);
        tlo.SetSiblingIndex(start);
        // Kolejne powroty z obu stron ujawniają błąd przesunięcia indeksu.
        foreach (int i in new[] { cel, 4 - cel, cel, cel })
        {
            UmiescPod.Invoke(null, new object[] { tlo, wejscia[i] });
            Assert.That(tlo.parent, Is.SameAs(wejscia[i].parent));
            Assert.That(tlo.GetSiblingIndex(), Is.EqualTo(wejscia[i].GetSiblingIndex() - 1));
        }
    }
}
