using UnityEngine;

public static class GameSettings
{
    public const float DefaultMusic = .35f;
    const string MusicKey = "Utrenik.Music";
    public static float Music => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, DefaultMusic));

    const string VolumeKey = "Utrenik.Volume";
    const string SensitivityKey = "Utrenik.MouseSpeed";
    const string InvertKey = "Utrenik.InvertY";

    public static float Volume => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
    public static float MouseSpeed => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), .25f, 2.5f);
    public static bool InvertY => PlayerPrefs.GetInt(InvertKey, 0) != 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplyVolume() => AudioListener.volume = Volume;

    public static void Save(float volume, float music, float mouseSpeed, bool invertY)
    {
        PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(music));
        PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(volume));
        PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(mouseSpeed, .25f, 2.5f));
        PlayerPrefs.SetInt(InvertKey, invertY ? 1 : 0);
        PlayerPrefs.Save();
        ApplyVolume();
    }
}
