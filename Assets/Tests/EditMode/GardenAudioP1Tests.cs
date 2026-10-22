using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class GardenAudioP1AssetTests
{
    static Type Runtime(string name) => AppDomain.CurrentDomain.GetAssemblies()
        .Select(a => a.GetType(name)).First(t => t != null);

    [TestCase("plant","682407a0dab10c2428db239d676d6c62")]
    [TestCase("harvest","e740c345bc8fe494d91e06ebd9c46fe4")]
    [TestCase("unlock","1b21d21a85287b9419531bb1f13c4ecc")]
    public void ReplacementEffectsHaveSustainedDecodedSignalAndRetainSceneGuid(string name,string guid)
    {
        string path = "Assets/Audio/Garden/" + name + ".mp3";
        Assert.That(AssetDatabase.AssetPathToGUID(path),Is.EqualTo(guid));
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        Assert.That(clip,Is.Not.Null,path);
        if (clip.loadState == AudioDataLoadState.Unloaded) Assert.That(clip.LoadAudioData(),Is.True,path);
        object[] args = { clip, null };
        bool passed = (bool)Runtime("GardenAudioSignal").GetMethod("ShortEffect").Invoke(null,args);
        Assert.That(passed,Is.True,(string)args[1]);
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        Assert.That(importer.forceToMono,Is.True);
        Assert.That(importer.defaultSampleSettings.compressionFormat,Is.EqualTo(AudioCompressionFormat.PCM));
        Assert.That(Regex.IsMatch(File.ReadAllText(path + ".meta"),@"(?m)^\s*normalize:\s*0\s*$"),Is.True,
            "Importer must retain the prepared RMS mix instead of peak-normalizing the new recording.");
    }

    [TestCase("music",100f,150f)]
    [TestCase("garden",70f,100f)]
    [TestCase("rain",30f,45f)]
    public void BackgroundLoopsAreRealStereoStreamingAssets(string name,float minSeconds,float maxSeconds)
    {
        string path = "Assets/Resources/GardenBackground/" + name + ".ogg";
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        Assert.That(clip,Is.Not.Null,path);
        Assert.That(clip.channels,Is.EqualTo(2));
        Assert.That(clip.frequency,Is.EqualTo(44100));
        Assert.That(clip.length,Is.InRange(minSeconds,maxSeconds));
        Assert.That(clip.loadType,Is.EqualTo(AudioClipLoadType.Streaming));
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        Assert.That(importer.defaultSampleSettings.compressionFormat,Is.EqualTo(AudioCompressionFormat.Vorbis));
        Assert.That(importer.forceToMono,Is.False);
        Assert.That(Resources.Load<AudioClip>("GardenBackground/" + name),Is.SameAs(clip));
    }

    [Test]
    public void PcmGuardRejectsAnIsolatedClickInsideAnOtherwiseSilentClip()
    {
        var clip = AudioClip.Create("Almost silent legacy-shaped fixture",22050,1,44100,false);
        try
        {
            var pcm = new float[22050];
            pcm[100] = .2f;
            clip.SetData(pcm,0);
            object[] args = { clip, null };
            Assert.That((bool)Runtime("GardenAudioSignal").GetMethod("ShortEffect").Invoke(null,args),Is.False,(string)args[1]);
        }
        finally { UnityEngine.Object.DestroyImmediate(clip); }
    }
}

public sealed class GardenAudioP1PreferencesTests
{
    const string SessionKey = "MojOgrodek.ValidationSavePath";
    readonly string[] suffixes = { "AudioEnabled", "HapticsEnabled", "MusicVolume", "AmbientVolume", "BatterySaver" };
    string[] keys;
    bool[] existed;
    float[] floats;
    int[] ints;
    string previousSession;
    int previousFrameRate;
    GameObject owner;
    Component feedback;
    Type type;

    [SetUp]
    public void SetUp()
    {
        keys = new[] { "MojOgrodek.", "MojOgrodek.Validation." }
            .SelectMany(prefix => suffixes.Select(suffix => prefix + suffix)).ToArray();
        existed = keys.Select(PlayerPrefs.HasKey).ToArray();
        floats = keys.Select(key => PlayerPrefs.GetFloat(key,.5f)).ToArray();
        ints = keys.Select(key => PlayerPrefs.GetInt(key,1)).ToArray();
        previousSession = SessionState.GetString(SessionKey,"");
        previousFrameRate = Application.targetFrameRate;
        SessionState.SetString(SessionKey,Path.Combine(Path.GetTempPath(),"Ogrodek-P1-Audio-QA.json"));
        foreach (var key in keys.Skip(suffixes.Length)) PlayerPrefs.DeleteKey(key);
        type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("GardenAudioFeedback")).First(t => t != null);
        NewFeedback();
    }

    void NewFeedback()
    {
        owner = new GameObject("P1 audio preferences fixture");
        feedback = owner.AddComponent(type);
        // Zwykły MonoBehaviour nie wykonuje Awake automatycznie w EditMode.
        type.GetMethod("Awake",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(feedback,null);
    }

    [TearDown]
    public void TearDown()
    {
        if (owner) UnityEngine.Object.DestroyImmediate(owner);
        if (existed != null)
            for (int i=0;i<keys.Length;i++)
                if (!existed[i]) PlayerPrefs.DeleteKey(keys[i]);
                else if (keys[i].EndsWith("Volume",StringComparison.Ordinal)) PlayerPrefs.SetFloat(keys[i],floats[i]);
                else PlayerPrefs.SetInt(keys[i],ints[i]);
        PlayerPrefs.Save();
        Application.targetFrameRate = previousFrameRate;
        SessionState.SetString(SessionKey,previousSession ?? "");
    }

    T Value<T>(string name) => (T)type.GetProperty(name).GetValue(feedback);
    void Call(string name,params object[] args) => type.GetMethod(name).Invoke(feedback,args);

    [Test]
    public void DefaultPresentationUsesSixtyFramesAndQuietIndependentBackgrounds()
    {
        Assert.That(Value<int>("PreferredFrameRate"),Is.EqualTo(60));
        Assert.That(Value<bool>("BatterySaver"),Is.False);
        Assert.That(Value<float>("MusicVolume"),Is.EqualTo(.5f));
        Assert.That(Value<float>("AmbientVolume"),Is.EqualTo(.5f));
        Assert.That(Value<bool>("SoundEnabled"),Is.True);
        Assert.That(Value<bool>("HapticsEnabled"),Is.True);
    }

    [Test]
    public void PreferencesStaySeparateAndLatchQaKeysThroughProfileTeardown()
    {
        Assert.That(Value<string>("MusicPreference"),Is.EqualTo(keys[7]));
        Assert.That(Value<string>("AmbientPreference"),Is.EqualTo(keys[8]));
        Assert.That(Value<string>("BatteryPreference"),Is.EqualTo(keys[9]));
        SessionState.EraseString(SessionKey);
        Call("SetMusicVolume",.15f);
        Call("SetAmbientVolume",.8f);
        Call("SetSoundEnabled",false);
        Call("SetHapticsEnabled",true);
        Call("SetBatterySaver",true);
        Assert.That(Value<float>("MusicVolume"),Is.EqualTo(.15f));
        Assert.That(Value<float>("AmbientVolume"),Is.EqualTo(.8f));
        Assert.That(Value<bool>("SoundEnabled"),Is.False);
        Assert.That(Value<bool>("HapticsEnabled"),Is.True);
        Assert.That(Value<int>("PreferredFrameRate"),Is.EqualTo(30));
        Assert.That(Application.targetFrameRate,Is.EqualTo(30));
        Assert.That(PlayerPrefs.GetFloat(keys[7],-1),Is.EqualTo(.15f));
        Assert.That(PlayerPrefs.GetFloat(keys[8],-1),Is.EqualTo(.8f));
        Assert.That(PlayerPrefs.GetInt(keys[9],-1),Is.EqualTo(1));
        for (int i=0;i<suffixes.Length;i++)
        {
            Assert.That(PlayerPrefs.HasKey(keys[i]),Is.EqualTo(existed[i]),keys[i]);
            if (keys[i].EndsWith("Volume",StringComparison.Ordinal))
                Assert.That(PlayerPrefs.GetFloat(keys[i],.5f),Is.EqualTo(floats[i]),keys[i]);
            else Assert.That(PlayerPrefs.GetInt(keys[i],1),Is.EqualTo(ints[i]),keys[i]);
        }
    }

    [Test]
    public void VolumesAndBatterySettingSurviveComponentRecreation()
    {
        Call("SetMusicVolume",.2f);
        Call("SetAmbientVolume",0f);
        Call("SetBatterySaver",true);
        UnityEngine.Object.DestroyImmediate(owner);
        NewFeedback();
        Assert.That(Value<float>("MusicVolume"),Is.EqualTo(.2f));
        Assert.That(Value<float>("AmbientVolume"),Is.Zero);
        Assert.That(Value<bool>("BatterySaver"),Is.True);
        Call("SetBatterySaver",false);
        Assert.That(Application.targetFrameRate,Is.EqualTo(60));
    }

    [TestCase(-1f,0f)]
    [TestCase(2f,1f)]
    [TestCase(float.NaN,0f)]
    [TestCase(float.PositiveInfinity,0f)]
    public void InvalidVolumeCannotEnterTheMixer(float input,float expected)
    {
        Call("SetMusicVolume",input);
        Call("SetAmbientVolume",input);
        Assert.That(Value<float>("MusicVolume"),Is.EqualTo(expected));
        Assert.That(Value<float>("AmbientVolume"),Is.EqualTo(expected));
    }

    [Test]
    public void PauseRejectsNewHapticsUntilResume()
    {
        Call("SetHapticsEnabled",true);
        type.GetMethod("OnApplicationPause",BindingFlags.Instance | BindingFlags.NonPublic).Invoke(feedback,new object[] { true });
        Call("ConfirmAction");
        Assert.That(Value<int>("HapticRequests"),Is.Zero);
        type.GetMethod("OnApplicationPause",BindingFlags.Instance | BindingFlags.NonPublic).Invoke(feedback,new object[] { false });
        Call("ConfirmAction");
        Assert.That(Value<int>("HapticRequests"),Is.EqualTo(1));
    }
}
