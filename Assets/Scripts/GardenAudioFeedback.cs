using UnityEngine;
using UnityEngine.UI;

public enum GardenAudioMaterial { Wood, Foliage, Water }

/// <summary>Presentation only: retained sounds follow successful gameplay events.
/// Material variants reuse the four installed clips and the same bounded voice pool.</summary>
[DisallowMultipleComponent]
public sealed class GardenAudioFeedback : MonoBehaviour
{
    public NativeGarden garden;
    public AudioClip plantClip, waterClip, harvestClip, unlockClip;
    public AudioSource[] voices;
    public Text soundLabel, hapticsLabel;
    [Range(0,1)] public float volume = .5f;
    public bool SoundEnabled { get; private set; } = true;
    public bool HapticsEnabled { get; private set; } = true;
    public bool HapticsSupported { get; private set; }
    public int PlayedEffects { get; private set; }
    public int SkippedEffects { get; private set; }
    public string LastEffect { get; private set; }
    // Requests count accepted presentation events, including the Editor's silent adapter.
    // PerformedHaptics counts successful Android API calls, not physical motor movement.
    public int HapticRequests { get; private set; }
    public int PerformedHaptics { get; private set; }
    public int SkippedHaptics { get; private set; }
    public int LastHapticDurationMs { get; private set; }
    public string HapticFailure { get; private set; }
    public const int HapticDurationMs = 12;
    const float MaterialCooldown = .08f, HapticCooldown = .08f;
    public static string SoundPreferenceKey => GardenPresentationSettings.Key("AudioEnabled");
    public static string HapticPreferenceKey => GardenPresentationSettings.Key("HapticsEnabled");
    public float MusicVolume { get; private set; } = .5f;
    public float AmbientVolume { get; private set; } = .5f;
    public bool BatterySaver { get; private set; }
    public int PreferredFrameRate => GardenPresentationSettings.FrameRate(BatterySaver);
    public GardenBackgroundAudio Background { get; private set; }
    NativeGarden subscribed;
    string preferenceKey, hapticPreferenceKey, musicPreference, ambientPreference, batteryPreference;
    public string PreferenceKey => preferenceKey ??= SoundPreferenceKey;
    public string HapticPreference => hapticPreferenceKey ??= HapticPreferenceKey;
    public string MusicPreference => musicPreference ??= GardenPresentationSettings.Key("MusicVolume");
    public string AmbientPreference => ambientPreference ??= GardenPresentationSettings.Key("AmbientVolume");
    public string BatteryPreference => batteryPreference ??= GardenPresentationSettings.Key("BatterySaver");
    float nextPlant, nextWater, nextDrain, nextHarvest, nextUnlock, nextTouch;
    float nextWood, nextFoliage, nextWaterTouch, nextHaptic;
    bool paused;

#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidJavaObject vibrator, vibrationEffect;
    System.IntPtr vibrateMethod, cancelMethod;
    readonly jvalue[] pulseArguments = new jvalue[1];
    readonly jvalue[] noArguments = new jvalue[0];
#endif

    void Awake() {
        preferenceKey = SoundPreferenceKey;
        hapticPreferenceKey = HapticPreferenceKey;
        musicPreference = GardenPresentationSettings.Key("MusicVolume");
        ambientPreference = GardenPresentationSettings.Key("AmbientVolume");
        batteryPreference = GardenPresentationSettings.Key("BatterySaver");
        SoundEnabled = PlayerPrefs.GetInt(PreferenceKey,1) != 0;
        HapticsEnabled = PlayerPrefs.GetInt(HapticPreference,1) != 0;
        MusicVolume = GardenPresentationSettings.Volume(PlayerPrefs.GetFloat(MusicPreference,.5f));
        AmbientVolume = GardenPresentationSettings.Volume(PlayerPrefs.GetFloat(AmbientPreference,.5f));
        BatterySaver = PlayerPrefs.GetInt(BatteryPreference,0) != 0;
        if (Application.isPlaying) Application.targetFrameRate = PreferredFrameRate;
        PrepareHaptics();
        RefreshLabel();
    }
    void OnEnable() { Subscribe(); RefreshLabel(); if (Background) Background.enabled = true; }
    void Start() {
        Subscribe();
        if (!Application.isPlaying || Background) return;
        var go = new GameObject("Tło ogrodu");
        go.transform.SetParent(transform, false);
        Background = go.AddComponent<GardenBackgroundAudio>();
        Background.feedback = this;
        Background.SetSuspended(paused);
    }
    void Subscribe() {
        if (garden == subscribed) return;
        Unsubscribe(); subscribed = garden;
        if (!subscribed) return;
        subscribed.Planted += Planted; subscribed.Watered += Watered; subscribed.Drained += Drained;
        subscribed.Harvested += Harvested; subscribed.ProgressionChanged += Progressed;
    }
    void Unsubscribe() {
        if (subscribed) {
            subscribed.Planted -= Planted; subscribed.Watered -= Watered; subscribed.Drained -= Drained;
            subscribed.Harvested -= Harvested; subscribed.ProgressionChanged -= Progressed;
        }
        subscribed = null;
    }
    void OnDisable() { Unsubscribe(); StopVoices(); CancelHaptics(); if (Background) Background.enabled = false; }
    void OnApplicationPause(bool paused) {
        this.paused = paused;
        if (paused) { StopVoices(); CancelHaptics(); }
        if (Background) Background.SetSuspended(paused);
    }
    void OnDestroy() {
        CancelHaptics(); ReleaseHaptics();
        if (Background) { Background.Stop(); Destroy(Background.gameObject); }
    }
    public void ToggleSound() => SetSoundEnabled(!SoundEnabled);
    public void SetSoundEnabled(bool enabled) {
        SoundEnabled = enabled;
        PlayerPrefs.SetInt(PreferenceKey,enabled ? 1 : 0); PlayerPrefs.Save();
        if (!enabled) StopVoices(); RefreshLabel();
    }
    public void ToggleHaptics() => SetHapticsEnabled(!HapticsEnabled);
    public void SetHapticsEnabled(bool enabled) {
        HapticsEnabled = enabled;
        PlayerPrefs.SetInt(HapticPreference,enabled ? 1 : 0); PlayerPrefs.Save();
        if (!enabled) CancelHaptics(); RefreshLabel();
    }
    public void SetMusicVolume(float value) {
        MusicVolume = GardenPresentationSettings.Volume(value);
        PlayerPrefs.SetFloat(MusicPreference,MusicVolume); PlayerPrefs.Save();
        if (Background) Background.RefreshVolumes();
    }
    public void SetAmbientVolume(float value) {
        AmbientVolume = GardenPresentationSettings.Volume(value);
        PlayerPrefs.SetFloat(AmbientPreference,AmbientVolume); PlayerPrefs.Save();
        if (Background) Background.RefreshVolumes();
    }
    public void SetBatterySaver(bool enabled) {
        BatterySaver = enabled;
        PlayerPrefs.SetInt(BatteryPreference,enabled ? 1 : 0); PlayerPrefs.Save();
        Application.targetFrameRate = PreferredFrameRate;
    }
    void RefreshLabel() {
        if (soundLabel) soundLabel.text = "Dźwięk: " + (SoundEnabled ? "włączony" : "wyłączony");
        if (hapticsLabel) hapticsLabel.text = "Wibracje: " + (HapticsEnabled ? "włączone" : "wyłączone");
    }
    void StopVoices() { if (voices != null) foreach (var voice in voices) if (voice) voice.Stop(); }
    // The legacy neutral tap remains available to the existing HUD.
    public void Touch() => Play(plantClip,.16f,"touch",ref nextTouch);
    public void TouchMaterial(GardenAudioMaterial material) {
        // These are restrained timbre variants of installed clips, not new recordings.
        switch (material) {
            case GardenAudioMaterial.Wood:
                Play(plantClip,.16f,"touch-wood",ref nextWood,.78f,MaterialCooldown); break;
            case GardenAudioMaterial.Foliage:
                Play(harvestClip,.12f,"touch-foliage",ref nextFoliage,1.35f,MaterialCooldown); break;
            case GardenAudioMaterial.Water:
                Play(waterClip,.22f,"touch-water",ref nextWaterTouch,1.08f,MaterialCooldown); break;
        }
    }
    void Planted(int bed) { Play(plantClip,.36f,"plant",ref nextPlant); ConfirmAction(); }
    void Watered(int bed) { Play(waterClip,.55f,"water",ref nextWater); ConfirmAction(); }
    void Drained(int bed) { Play(waterClip,.35f,"drain",ref nextDrain); ConfirmAction(); }
    void Harvested(int bed,int count) { Play(harvestClip,.4f,"harvest",ref nextHarvest); ConfirmAction(); }
    void Progressed(GardenProgressionChange change) {
        if (change != null && change.Changed) Play(unlockClip,.4f,"unlock",ref nextUnlock);
    }
    public void PurchaseConfirmed() { Play(unlockClip,.4f,"unlock",ref nextUnlock); ConfirmAction(); }

    // Called after an accepted action, independently of audio mute or occupied voices.
    // Ordinary object taps and camera gestures deliberately do not call this method.
    public void ConfirmAction() {
        if (!HapticsEnabled || paused || !isActiveAndEnabled || Time.unscaledTime < nextHaptic) { SkippedHaptics++; return; }
        nextHaptic = Time.unscaledTime + HapticCooldown;
        HapticRequests++;
        LastHapticDurationMs = HapticDurationMs;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (HapticsSupported && CallHapticMethod(vibrateMethod,pulseArguments)) PerformedHaptics++;
#endif
    }

    void Play(AudioClip clip,float gain,string kind,ref float next,float pitch=1f,float cooldown=.08f) {
        if (!SoundEnabled || paused || !isActiveAndEnabled || !clip || Time.unscaledTime < next || voices == null) { SkippedEffects++; return; }
        // An 80 ms guard applies to action confirmations and ordinary material taps.
        next = Time.unscaledTime + cooldown;
        AudioSource selected = null;
        for (int i=0;i<voices.Length && i<4;i++) {
            var voice=voices[i];
            if (voice && voice.isActiveAndEnabled && !voice.mute && !voice.isPlaying) { selected=voice; break; }
        }
        if (!selected) { SkippedEffects++; return; } // occupied pool never cuts off an existing sound
        selected.clip=clip; selected.volume=Mathf.Clamp01(volume*gain); selected.pitch=pitch;
        selected.Play(); PlayedEffects++; LastEffect=kind;
    }

    void PrepareHaptics() {
#if UNITY_ANDROID && !UNITY_EDITOR
        try {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            int sdk = version.GetStatic<int>("SDK_INT");
            if (sdk < 26) return; // This project's Android minimum is API 26.
            if (sdk >= 31) {
                using var manager = activity.Call<AndroidJavaObject>("getSystemService","vibrator_manager");
                if (manager != null) vibrator = manager.Call<AndroidJavaObject>("getDefaultVibrator");
            }
            else vibrator = activity.Call<AndroidJavaObject>("getSystemService","vibrator");
            if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) { ReleaseHaptics(); return; }
            int amplitude = vibrator.Call<bool>("hasAmplitudeControl") ? 110 : -1;
            using var effectClass = new AndroidJavaClass("android.os.VibrationEffect");
            vibrationEffect = effectClass.CallStatic<AndroidJavaObject>("createOneShot",(long)HapticDurationMs,amplitude);
            vibrateMethod = AndroidJNI.GetMethodID(vibrator.GetRawClass(),"vibrate","(Landroid/os/VibrationEffect;)V");
            cancelMethod = AndroidJNI.GetMethodID(vibrator.GetRawClass(),"cancel","()V");
            if (ClearHapticException() || vibrationEffect == null || vibrateMethod == System.IntPtr.Zero || cancelMethod == System.IntPtr.Zero) {
                HapticFailure = "Android haptic initialization failed."; ReleaseHaptics(); return;
            }
            // The Java wrappers retain global references for the cached jvalue argument.
            pulseArguments[0] = new jvalue { l = vibrationEffect.GetRawObject() };
            HapticsSupported = true;
        }
        catch (AndroidJavaException error) { HapticFailure=error.Message; ReleaseHaptics(); }
#endif
    }
    void CancelHaptics() {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (HapticsSupported) CallHapticMethod(cancelMethod,noArguments);
#endif
    }
    void ReleaseHaptics() {
        HapticsSupported = false;
#if UNITY_ANDROID && !UNITY_EDITOR
        vibrationEffect?.Dispose(); vibrationEffect=null;
        vibrator?.Dispose(); vibrator=null;
        vibrateMethod=cancelMethod=System.IntPtr.Zero;
        pulseArguments[0]=default;
#endif
    }
#if UNITY_ANDROID && !UNITY_EDITOR
    bool CallHapticMethod(System.IntPtr method,jvalue[] arguments) {
        // Cached handles and argument arrays avoid params arrays, boxing and JNI arg
        // conversion on the action path. No Update polling or coroutine is needed.
        AndroidJNI.CallVoidMethod(vibrator.GetRawObject(),method,arguments);
        if (!ClearHapticException()) return true;
        HapticFailure="Android rejected a haptic request.";
        HapticsSupported=false;
        return false;
    }
    static bool ClearHapticException() {
        var error=AndroidJNI.ExceptionOccurred();
        if (error==System.IntPtr.Zero) return false;
        AndroidJNI.ExceptionClear();
        AndroidJNI.DeleteLocalRef(error);
        return true;
    }
#endif
}
