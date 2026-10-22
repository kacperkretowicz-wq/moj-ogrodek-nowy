using UnityEngine;

// Device presentation preferences are independent of the garden save/economy.
// Components latch their keys in Awake so a later validation teardown cannot
// redirect their writes into the player's preferences.
public static class GardenPresentationSettings
{
    public static string Key(string suffix) =>
        (GardenSaveRepository.ValidationRun ? "MojOgrodek.Validation." : "MojOgrodek.") + suffix;

    public static int FrameRate(bool batterySaver) => batterySaver ? 30 : 60;

    public static void ApplyFrameRate() =>
        Application.targetFrameRate = FrameRate(PlayerPrefs.GetInt(Key("BatterySaver"), 0) != 0);

    public static float Volume(float value) => float.IsFinite(value) ? Mathf.Clamp01(value) : 0f;
}
