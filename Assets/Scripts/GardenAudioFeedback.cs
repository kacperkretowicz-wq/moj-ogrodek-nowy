using UnityEngine;
using UnityEngine.UI;

/// <summary>Presentation only: source CC0 sounds follow successful gameplay events.
/// A fixed pool keeps repeated input from creating unbounded voices or objects.</summary>
[DisallowMultipleComponent]
public sealed class GardenAudioFeedback : MonoBehaviour
{
    public NativeGarden garden;
    public AudioClip plantClip, waterClip, harvestClip, unlockClip;
    public AudioSource[] voices;
    public Text soundLabel;
    [Range(0,1)] public float volume = .5f;
    public bool SoundEnabled { get; private set; } = true;
    public int PlayedEffects { get; private set; }
    public int SkippedEffects { get; private set; }
    public string LastEffect { get; private set; }
    public static string SoundPreferenceKey {
        get {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(UnityEditor.SessionState.GetString(GardenSaveRepository.ValidationSavePathKey,"")))
                return "MojOgrodek.Validation.AudioEnabled";
#endif
            return "MojOgrodek.AudioEnabled";
        }
    }
    NativeGarden subscribed;
    string preferenceKey;
    public string PreferenceKey => preferenceKey ??= SoundPreferenceKey;
    float nextPlant, nextWater, nextHarvest, nextUnlock, nextTouch;

    void Awake() { preferenceKey=SoundPreferenceKey; SoundEnabled = PlayerPrefs.GetInt(PreferenceKey,1) != 0; RefreshLabel(); }
    void OnEnable() { Subscribe(); RefreshLabel(); }
    void Start() => Subscribe();
    void Subscribe() {
        if (garden == subscribed) return;
        Unsubscribe(); subscribed = garden;
        if (!subscribed) return;
        subscribed.Planted += Planted; subscribed.Watered += Watered;
        subscribed.Harvested += Harvested; subscribed.ProgressionChanged += Progressed;
    }
    void Unsubscribe() {
        if (subscribed) {
            subscribed.Planted -= Planted; subscribed.Watered -= Watered;
            subscribed.Harvested -= Harvested; subscribed.ProgressionChanged -= Progressed;
        }
        subscribed = null;
    }
    void OnDisable() { Unsubscribe(); StopVoices(); }
    public void ToggleSound() => SetSoundEnabled(!SoundEnabled);
    public void SetSoundEnabled(bool enabled) {
        SoundEnabled = enabled;
        PlayerPrefs.SetInt(PreferenceKey,enabled ? 1 : 0); PlayerPrefs.Save();
        if (!enabled) StopVoices(); RefreshLabel();
    }
    void RefreshLabel() { if (soundLabel) soundLabel.text = "Dźwięk: " + (SoundEnabled ? "włączony" : "wyłączony"); }
    void StopVoices() { if (voices != null) foreach (var voice in voices) if (voice) voice.Stop(); }
    // Lekki dźwięk dotyku obiektu (mapa wg zdjęcia): ten sam klip co sadzenie, ciszej.
    public void Touch() => Play(plantClip,.16f,"touch",ref nextTouch);
    void Planted(int bed) => Play(plantClip,.36f,"plant",ref nextPlant);
    void Watered(int bed) => Play(waterClip,.55f,"water",ref nextWater);
    void Harvested(int bed,int count) => Play(harvestClip,.4f,"harvest",ref nextHarvest);
    void Progressed(GardenProgressionChange change) {
        if (change != null && change.Changed) Play(unlockClip,.4f,"unlock",ref nextUnlock);
    }
    void Play(AudioClip clip,float gain,string kind,ref float next) {
        if (!SoundEnabled || !isActiveAndEnabled || !clip || Time.unscaledTime < next || voices == null) { SkippedEffects++; return; }
        // Per-kind 45 ms guard matches the retained source touch feedback.
        next = Time.unscaledTime + .045f;
        AudioSource selected = null;
        foreach (var voice in voices) if (voice && voice.isActiveAndEnabled && !voice.mute && !voice.isPlaying) { selected=voice; break; }
        if (!selected) { SkippedEffects++; return; } // occupied pool never cuts off an existing sound
        selected.clip=clip; selected.volume=Mathf.Clamp01(volume*gain); selected.pitch=1;
        selected.Play(); PlayedEffects++; LastEffect=kind;
    }
}
