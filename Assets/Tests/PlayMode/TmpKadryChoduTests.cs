// Diagnostyka (gałąź boczna, nie do main): kadry chodu postaci 3D, 22.10.2026. Uruchom z -testFilter TmpKadryChoduTests -kadryChoduDir <katalog>.
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class TmpKadryChoduTests
{
    [UnityTest]
    [Timeout(240000)]
    public IEnumerator KadryChoduPostaci3D()
    {
        yield return SceneManager.LoadSceneAsync("MapaOgrodu", LoadSceneMode.Single);
        var typ = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Ember.Mapa.TmpKadryChodu3D")).First(t => t != null);
        var go = new GameObject("Kadry chodu");
        var sc = (MonoBehaviour)go.AddComponent(typ);
        var gotowe = typ.GetProperty("Gotowe");
        float limit = Time.realtimeSinceStartup + 200f;
        while (!(bool)gotowe.GetValue(sc) && Time.realtimeSinceStartup < limit) yield return null;
        Debug.Log("Kadry chodu\n" + (string)typ.GetProperty("Raport").GetValue(sc));
        Assert.That((bool)gotowe.GetValue(sc), Is.True);
        UnityEngine.Object.Destroy(go);
    }
}
