using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Editor production types are in Assembly-CSharp-Editor; use the same reflection
// boundary as the existing map tests instead of adding an assembly dependency.
public sealed class MapaAndroidPermissionsTests
{
    const string AndroidNamespace = "http://schemas.android.com/apk/res/android";
    const string Permission = "android.permission.VIBRATE";
    string directory, path;
    MethodInfo ensure;

    [SetUp]
    public void SetUp()
    {
        var type = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("Ember.Mapa.Edytor.MapaAndroidPermissions")).First(t => t != null);
        ensure = type.GetMethod("EnsureVibratePermission",BindingFlags.Public | BindingFlags.Static);
        Assert.That(ensure, Is.Not.Null);
        directory = Path.Combine(Path.GetTempPath(),"Ogrodek-Mapa-Manifest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        path = Path.Combine(directory,"AndroidManifest.xml");
    }

    [TearDown]
    public void TearDown()
    {
        if (path != null && File.Exists(path)) File.Delete(path);
        if (directory != null && Directory.Exists(directory)) Directory.Delete(directory);
    }

    bool Ensure() => (bool)ensure.Invoke(null,new object[] { path });
    XmlDocument Read() { var document = new XmlDocument(); document.Load(path); return document; }
    static int CountPermission(XmlDocument document,string value) => document.DocumentElement.SelectNodes("uses-permission")
        .Cast<XmlElement>().Count(e => e.GetAttribute("name",AndroidNamespace) == value);

    [Test]
    public void AddsVibrateOnceAndPreservesExistingPermissionsAndActivity()
    {
        File.WriteAllText(path,"<?xml version='1.0'?><manifest xmlns:android='" + AndroidNamespace + "' package='com.example.garden'>" +
            "<uses-permission android:name='android.permission.INTERNET'/><application android:label='Ogrodek'>" +
            "<activity android:name='com.unity3d.player.UnityPlayerActivity' android:exported='true'/></application></manifest>");
        Assert.That(Ensure(), Is.True);
        var document = Read();
        Assert.That(CountPermission(document,Permission), Is.EqualTo(1));
        Assert.That(CountPermission(document,"android.permission.INTERNET"), Is.EqualTo(1));
        Assert.That(document.DocumentElement.GetAttribute("package"), Is.EqualTo("com.example.garden"));
        var activity = (XmlElement)document.SelectSingleNode("/manifest/application/activity");
        Assert.That(activity.GetAttribute("name",AndroidNamespace), Is.EqualTo("com.unity3d.player.UnityPlayerActivity"));
        Assert.That(activity.GetAttribute("exported",AndroidNamespace), Is.EqualTo("true"));
        byte[] before = File.ReadAllBytes(path);
        Assert.That(Ensure(), Is.False);
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(before), "Repeated hook must not rewrite the manifest.");
        Assert.That(CountPermission(Read(),Permission), Is.EqualTo(1));
    }

    [Test]
    public void ExistingPermissionWithAnotherNamespacePrefixIsLeftByteForByte()
    {
        const string xml = "<manifest xmlns:a='http://schemas.android.com/apk/res/android'><uses-permission a:name='android.permission.VIBRATE'/><application/></manifest>";
        File.WriteAllText(path,xml);
        Assert.That(Ensure(), Is.False);
        Assert.That(File.ReadAllText(path), Is.EqualTo(xml));
    }

    [Test]
    public void MissingApplicationStillReceivesARootPermission()
    {
        File.WriteAllText(path,"<manifest xmlns:android='" + AndroidNamespace + "'/>");
        Assert.That(Ensure(), Is.True);
        Assert.That(CountPermission(Read(),Permission), Is.EqualTo(1));
        Assert.That(Ensure(), Is.False);
    }

    [Test]
    public void InvalidRootFailsInsteadOfWritingAnUnusableManifest()
    {
        const string xml = "<application/>";
        File.WriteAllText(path,xml);
        var error = Assert.Throws<TargetInvocationException>(() => Ensure());
        Assert.That(error.InnerException, Is.TypeOf<InvalidDataException>());
        Assert.That(File.ReadAllText(path), Is.EqualTo(xml));
    }
}

public sealed class MapaAudioPreferencesTests
{
    const string SessionKey = "MojOgrodek.ValidationSavePath";
    readonly string[] keys = {
        "MojOgrodek.AudioEnabled", "MojOgrodek.HapticsEnabled",
        "MojOgrodek.Validation.AudioEnabled", "MojOgrodek.Validation.HapticsEnabled"
    };
    bool[] existed;
    int[] values;
    string previousSession;
    GameObject owner;
    Component feedback;
    Type type;

    [SetUp]
    public void SetUp()
    {
        existed = keys.Select(PlayerPrefs.HasKey).ToArray();
        values = keys.Select(key => PlayerPrefs.GetInt(key,1)).ToArray();
        previousSession = SessionState.GetString(SessionKey,"");
        SessionState.SetString(SessionKey,Path.Combine(Path.GetTempPath(),"Ogrodek-Mapa-Audio-QA.json"));
        type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("GardenAudioFeedback")).First(t => t != null);
        owner = new GameObject("Audio preference test");
        feedback = owner.AddComponent(type);
        Assert.That(Property<string>("PreferenceKey"), Is.EqualTo(keys[2]));
        Assert.That(Property<string>("HapticPreference"), Is.EqualTo(keys[3]));
        // A profile switch elsewhere cannot redirect this component to player prefs.
        SessionState.EraseString(SessionKey);
    }

    [TearDown]
    public void TearDown()
    {
        if (owner) UnityEngine.Object.DestroyImmediate(owner);
        if (existed != null)
            for (int i=0;i<keys.Length;i++)
                if (existed[i]) PlayerPrefs.SetInt(keys[i],values[i]); else PlayerPrefs.DeleteKey(keys[i]);
        PlayerPrefs.Save();
        SessionState.SetString(SessionKey,previousSession ?? "");
    }

    T Property<T>(string name) => (T)type.GetProperty(name).GetValue(feedback);
    void Call(string name,params object[] args) => type.GetMethod(name).Invoke(feedback,args);

    [Test]
    public void SoundAndHapticsPersistIndependentlyWithoutWritingPlayerPreferences()
    {
        Call("SetSoundEnabled",false);
        Call("SetHapticsEnabled",true);
        Assert.That(Property<bool>("SoundEnabled"), Is.False);
        Assert.That(Property<bool>("HapticsEnabled"), Is.True);
        Assert.That(PlayerPrefs.GetInt(keys[2],-1), Is.EqualTo(0));
        Assert.That(PlayerPrefs.GetInt(keys[3],-1), Is.EqualTo(1));
        Call("SetHapticsEnabled",false);
        Call("SetSoundEnabled",true);
        Assert.That(Property<bool>("HapticsEnabled"), Is.False);
        Assert.That(Property<bool>("SoundEnabled"), Is.True);
        Assert.That(PlayerPrefs.GetInt(keys[2],-1), Is.EqualTo(1));
        Assert.That(PlayerPrefs.GetInt(keys[3],-1), Is.EqualTo(0));
        for (int i=0;i<2;i++) {
            Assert.That(PlayerPrefs.HasKey(keys[i]), Is.EqualTo(existed[i]));
            Assert.That(PlayerPrefs.GetInt(keys[i],1), Is.EqualTo(values[i]));
        }
    }

    [Test]
    public void AcceptedPulseIsTwelveMillisecondsWhileEditorNeverClaimsHardwareFeedback()
    {
        Call("SetSoundEnabled",false);
        Call("SetHapticsEnabled",true);
        int before = Property<int>("HapticRequests");
        Call("ConfirmAction");
        Assert.That(Property<int>("HapticRequests"), Is.EqualTo(before+1), "Audio mute must not mute haptics.");
        Assert.That(Property<int>("LastHapticDurationMs"), Is.EqualTo(12));
        Assert.That(Property<bool>("HapticsSupported"), Is.False);
        Assert.That(Property<int>("PerformedHaptics"), Is.Zero);
        Call("ConfirmAction");
        Assert.That(Property<int>("HapticRequests"), Is.EqualTo(before+1), "An immediate repeat is guarded.");
        Call("SetHapticsEnabled",false);
        Call("ConfirmAction");
        Assert.That(Property<int>("HapticRequests"), Is.EqualTo(before+1));
        Assert.That(Property<int>("SkippedHaptics"), Is.GreaterThanOrEqualTo(2));
    }
}
