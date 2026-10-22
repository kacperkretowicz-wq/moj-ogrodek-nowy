using UnityEngine;

// Three bounded presentation voices: music, dry garden and rain. They are
// separate from the existing four transient SFX voices and own no gameplay state.
[DisallowMultipleComponent]
public sealed class GardenBackgroundAudio : MonoBehaviour
{
    public const float WeatherFadeSeconds = 2f;
    public GardenAudioFeedback feedback;
    public AudioSource Music { get; private set; }
    public AudioSource Garden { get; private set; }
    public AudioSource Rain { get; private set; }
    public float RainBlend { get; private set; }
    public bool Suspended { get; private set; }
    public int VoiceCount => Music ? 3 : 0;
    public int PlayingVoices => (Music && Music.isPlaying ? 1 : 0)
        + (Garden && Garden.isPlaying ? 1 : 0) + (Rain && Rain.isPlaying ? 1 : 0);
    bool prepared;

    void Start() => Prepare();

    void Prepare()
    {
        if (prepared || !Application.isPlaying || !feedback) return;
        prepared = true;
        Music = Voice("Muzyka", "music");
        Garden = Voice("Ptaki i wiatr", "garden");
        Rain = Voice("Deszcz", "rain");
        RainBlend = feedback.garden && feedback.garden.IsRaining ? 1f : 0f;
    }

    AudioSource Voice(string label, string asset)
    {
        var go = new GameObject(label);
        go.transform.SetParent(transform, false);
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
        source.priority = 192; // Accepted gameplay accents have priority over background loops.
        source.clip = Resources.Load<AudioClip>("GardenBackground/" + asset);
        return source;
    }

    void Update()
    {
        if (!prepared) Prepare();
        if (!prepared || !feedback || !feedback.isActiveAndEnabled || Suspended) { Stop(); return; }
        bool raining = feedback.garden && feedback.garden.IsRaining;
        RainBlend = Mathf.MoveTowards(RainBlend, raining ? 1f : 0f, Time.unscaledDeltaTime / WeatherFadeSeconds);
        // Conservative initial mix, measured from the original CC0 recordings.
        // Default preference .5 gives .06 / .25 / .35 source gains respectively.
        Play(Music, feedback.MusicVolume * .12f);
        Play(Garden, feedback.AmbientVolume * .5f * (1f - RainBlend));
        Play(Rain, feedback.AmbientVolume * .7f * RainBlend);
    }

    static void Play(AudioSource source, float gain)
    {
        if (!source) return;
        if (!Mathf.Approximately(source.volume,gain)) source.volume = gain;
        if (gain <= .0001f || !source.clip) { if (source.isPlaying) source.Stop(); return; }
        // Streaming clips may complete their asynchronous import/load later.
        if (source.clip.loadState == AudioDataLoadState.Failed) return;
        if (!source.isPlaying) source.Play();
    }

    public void RefreshVolumes()
    {
        // Slider zero stops its own group immediately, independently of SFX/haptics.
        if (!feedback || feedback.MusicVolume <= 0f) StopVoice(Music);
        if (!feedback || feedback.AmbientVolume <= 0f) { StopVoice(Garden); StopVoice(Rain); }
    }

    public void SetSuspended(bool value)
    {
        Suspended = value;
        if (value) Stop();
    }

    void OnApplicationPause(bool paused) => SetSuspended(paused);
    void OnDisable() => Stop();
    public void Stop() { StopVoice(Music); StopVoice(Garden); StopVoice(Rain); }
    static void StopVoice(AudioSource source) {
        if (!source) return;
        if (source.isPlaying) source.Stop();
        if (source.volume != 0f) source.volume = 0f;
    }
}
