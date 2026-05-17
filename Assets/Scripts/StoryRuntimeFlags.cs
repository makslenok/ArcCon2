using UnityEngine;

/// <summary>
/// Инкапсулирует временные флаги запуска главы, чтобы UI и меню не работали с PlayerPrefs напрямую.
/// </summary>
public static class StoryRuntimeFlags
{
    private const string ForceStartupFadeKey = "force_startup_fade_once";
    private const string ChapterIntroShownKey = "chapter_intro_shown_1";

    public static bool ConsumeForceStartupFade()
    {
        bool shouldForce = IsForceStartupFadeRequested();
        if (shouldForce)
        {
            PlayerPrefs.DeleteKey(ForceStartupFadeKey);
            PlayerPrefs.Save();
        }

        return shouldForce;
    }

    public static bool IsForceStartupFadeRequested()
    {
        return PlayerPrefs.GetInt(ForceStartupFadeKey, 0) == 1;
    }

    public static void RequestForceStartupFade()
    {
        PlayerPrefs.SetInt(ForceStartupFadeKey, 1);
        PlayerPrefs.Save();
    }

    public static bool IsChapterIntroShown()
    {
        return PlayerPrefs.GetInt(ChapterIntroShownKey, 0) == 1;
    }

    public static void MarkChapterIntroShown()
    {
        PlayerPrefs.SetInt(ChapterIntroShownKey, 1);
        PlayerPrefs.Save();
    }

    public static void ResetChapterIntro()
    {
        PlayerPrefs.DeleteKey(ChapterIntroShownKey);
        PlayerPrefs.Save();
    }
}
