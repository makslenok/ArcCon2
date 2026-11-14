using UnityEngine;

/// <summary>
/// Хранит общие настройки чтения и доступности, независимые от слотов прохождения.
/// </summary>
public static class ReadingPreferences
{
    public const string TextScaleKey = "settings_reading_text_scale";
    private const string SpeedKey = "settings_reading_speed";
    private const string AutoDelayKey = "settings_reading_auto_delay";
    private const string TimerKey = "settings_timed_minigames";

    public static float CharactersPerSecond
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(SpeedKey, 40f), 0f, 100f);
        set => SetFloat(SpeedKey, Mathf.Clamp(value, 0f, 100f));
    }

    public static float TextScale
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(TextScaleKey, 1f), 0.85f, 1.35f);
        set => SetFloat(TextScaleKey, Mathf.Clamp(value, 0.85f, 1.35f));
    }

    public static float AutoDelayMultiplier
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(AutoDelayKey, 1f), 0.7f, 1.5f);
        set => SetFloat(AutoDelayKey, Mathf.Clamp(value, 0.7f, 1.5f));
    }

    public static bool TimedMiniGames
    {
        get => PlayerPrefs.GetInt(TimerKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(TimerKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    private static void SetFloat(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        PlayerPrefs.Save();
    }
}
