using UnityEngine;

// Player options kept between sessions. Changed from the pause menu.
public static class GameSettings
{
    const string SensitivityKey = "settings.sensitivity";
    const string VolumeKey = "settings.volume";

    public const float MinSensitivity = 0.25f, MaxSensitivity = 3f;

    static float sensitivity = -1f;

    // Multiplier on the controller's look speed (1 = the tuned default).
    public static float Sensitivity
    {
        get
        {
            if (sensitivity < 0f) sensitivity = PlayerPrefs.GetFloat(SensitivityKey, 1f);
            return sensitivity;
        }
        set
        {
            sensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
            PlayerPrefs.SetFloat(SensitivityKey, sensitivity);
        }
    }

    // Master volume, 0..1.
    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 1f);
        set
        {
            float v = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, v);
            AudioListener.volume = v;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
        AudioListener.volume = Volume;
    }
}
