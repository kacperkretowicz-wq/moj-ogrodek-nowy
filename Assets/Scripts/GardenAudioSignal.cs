using System;
using UnityEngine;

// Evidence helper, called once by validation rather than on the audio event path.
// The same PCM checks are available to EditMode and the real PlayMode scenario.
public static class GardenAudioSignal
{
    public static bool ShortEffect(AudioClip clip, out string evidence)
    {
        evidence = "missing clip";
        if (!clip || clip.channels != 1 || clip.frequency < 8000 || clip.length < .05f || clip.length > 3f
            || clip.loadType != AudioClipLoadType.DecompressOnLoad || clip.loadState != AudioDataLoadState.Loaded)
        {
            if (clip) evidence = $"{clip.name}: {clip.channels}ch {clip.length:F3}s {clip.loadType} {clip.loadState}";
            return false;
        }
        var samples = new float[clip.samples];
        if (!clip.GetData(samples,0) || samples.Length == 0) { evidence = clip.name + ": GetData failed"; return false; }
        double sum = 0, windowSum = 0;
        float peak = 0;
        int active = 0, windows = 0, windowLength = Math.Max(1,clip.frequency / 100);
        bool finite = true;
        for (int i=0;i<samples.Length;i++)
        {
            float value = samples[i];
            if (!float.IsFinite(value)) { finite = false; break; }
            float magnitude = Mathf.Abs(value);
            peak = Mathf.Max(peak,magnitude);
            sum += (double)value * value;
            windowSum += (double)value * value;
            if (magnitude > .01f) active++;
            if ((i+1) % windowLength == 0)
            {
                if (Math.Sqrt(windowSum / windowLength) > .01) windows++;
                windowSum = 0;
            }
        }
        double db = 20 * Math.Log10(Math.Max(1e-20,Math.Sqrt(sum / samples.Length)));
        double activeMs = 1000.0 * active / clip.frequency;
        evidence = $"{clip.name}: {clip.length:F3}s RMS={db:F2}dBFS peak={peak:F5} active={activeMs:F1}ms windows={windows} finite={finite}";
        return finite && peak >= .1f && peak <= 1.0001f && db >= -26 && db <= -14 && activeMs >= 20 && windows >= 3;
    }
}
