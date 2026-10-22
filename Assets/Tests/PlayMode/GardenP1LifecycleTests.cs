using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Rzeczywiste Awake/OnDisable w PlayMode, bez ładowania sceny i zapisu gracza.
public class GardenP1LifecycleTests
{
    const string SessionKey = "MojOgrodek.ValidationSavePath";
    GameObject root;
    string session;
    int fps;
    readonly string[] keys = { "MojOgrodek.Validation.MusicVolume", "MojOgrodek.Validation.AmbientVolume", "MojOgrodek.Validation.BatterySaver" };
    readonly bool[] existed = new bool[3];
    readonly float[] volumes = new float[2];
    int battery;
    static Type TypeOf(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
    static T Value<T>(Component c,string name) => (T)c.GetType().GetProperty(name).GetValue(c);
    static void Call(Component c,string name,params object[] args) => c.GetType().GetMethod(name).Invoke(c,args);

    [SetUp]
    public void Prepare()
    {
        fps=Application.targetFrameRate;
#if UNITY_EDITOR
        session=UnityEditor.SessionState.GetString(SessionKey, "");
        UnityEditor.SessionState.SetString(SessionKey,System.IO.Path.Combine(System.IO.Path.GetTempPath(),"Ogrodek-P1-lifecycle.json"));
#endif
        for(int i=0;i<keys.Length;i++) existed[i]=PlayerPrefs.HasKey(keys[i]);
        for(int i=0;i<2;i++) volumes[i]=PlayerPrefs.GetFloat(keys[i]);
        battery=PlayerPrefs.GetInt(keys[2]);
        foreach(string key in keys)PlayerPrefs.DeleteKey(key);
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        if(root)UnityEngine.Object.Destroy(root);
        yield return null;
        for(int i=0;i<keys.Length;i++)
            if(!existed[i])PlayerPrefs.DeleteKey(keys[i]);
            else if(i<2)PlayerPrefs.SetFloat(keys[i],volumes[i]);
            else PlayerPrefs.SetInt(keys[i],battery);
        PlayerPrefs.Save();Application.targetFrameRate=fps;
#if UNITY_EDITOR
        UnityEditor.SessionState.SetString(SessionKey,session??"");
#endif
    }

    Component Feedback()
    {
        root=new GameObject("P1 runtime audio preferences");
        var c=root.AddComponent(TypeOf("GardenAudioFeedback"));
        // Awake już wykonane przez silnik. Ten test nie uruchamia pętli tła bez ogrodu.
        ((Behaviour)c).enabled=false;
        return c;
    }

    [UnityTest]
    public IEnumerator ActualAwakeRestoresSavedPresentationPreferences()
    {
        var c=Feedback();
        Assert.That(Value<string>(c,"MusicPreference"),Is.EqualTo(keys[0]));
        Call(c,"SetMusicVolume",.2f);Call(c,"SetAmbientVolume",0f);Call(c,"SetBatterySaver",true);
        UnityEngine.Object.Destroy(root);yield return null;
        c=Feedback();
        Assert.That(Value<float>(c,"MusicVolume"),Is.EqualTo(.2f));
        Assert.That(Value<float>(c,"AmbientVolume"),Is.Zero);
        Assert.That(Value<bool>(c,"BatterySaver"),Is.True);
        Assert.That(Application.targetFrameRate,Is.EqualTo(30));
    }

    [UnityTest]
    public IEnumerator ActualDisableCancelsRevivalAndRevealsThePlantedSprout()
    {
        root=new GameObject("P1 runtime bed lifecycle");
        var c=root.AddComponent(TypeOf("Ember.Mapa.MapaRabata"));
        var flower=new GameObject("Plant");flower.transform.SetParent(root.transform,false);
        var renderer=flower.AddComponent<SpriteRenderer>();
        c.GetType().GetField("miejscaRoslin").SetValue(c,new[]{flower.transform});
        c.GetType().GetField("rosliny").SetValue(c,new[]{renderer});
        Call(c,"Wlacz");yield return null;
        State(c,8f,false);State(c,38f,true);
        Assert.That(Value<bool>(c,"OdzycieRoslinTrwa"),Is.True);
        root.SetActive(false);
        Assert.That(Value<bool>(c,"OdzycieRoslinTrwa"),Is.False);
        Assert.That(flower.transform.localScale,Is.EqualTo(Vector3.one));
        root.SetActive(true);State(c,38f,true);
        Assert.That(Value<int>(c,"LiczbaOdzycRoslin"),Is.EqualTo(1));
        Call(c,"ZacznijSadzenie",.48f);
        Assert.That(renderer.color.a,Is.Zero);
        root.SetActive(false);
        Assert.That(Value<bool>(c,"KielekUkryty"),Is.False);
        Assert.That(renderer.color.a,Is.EqualTo(1f));
        Assert.That(Value<bool>(c,"PopRoslinTrwa"),Is.False);
    }

    static void State(Component c,float moisture,bool watering)
    {
        var method=c.GetType().GetMethod("UstawStan");
        // A3 dodaje opcjonalny argument dojrzałości; ten sam test działa przed i po A3.
        method.Invoke(c,method.GetParameters().Length==5
            ?new object[]{true,moisture,30f,watering,false}:new object[]{true,moisture,30f,watering});
    }
}
