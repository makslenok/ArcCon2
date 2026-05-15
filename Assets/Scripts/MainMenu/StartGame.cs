using UnityEngine;

/// <summary>
/// Запускает новую игру и при необходимости очищает прежнее сохранение.
/// </summary>
public class StartGame : MonoBehaviour
{
    private const string ForceStartupFadeKey = "force_startup_fade_once";
    private const string ChapterIntroShownKey = "chapter_intro_shown_1";
    [SerializeField] private bool clearSaveOnNewGame = true;
    [SerializeField] private float fadeOutDuration = 0.22f;

    private bool _isLoading;

    public void LoadSceneByIndex(int sceneIndex)
    {
        if (_isLoading)
        {
            return;
        }

        _isLoading = true;

        GameSaveSystem.ResetForNewGame(clearSaveOnNewGame);
        PlayerPrefs.DeleteKey(ChapterIntroShownKey);
        PlayerPrefs.SetInt(ForceStartupFadeKey, 1);
        PlayerPrefs.Save();
        SceneTransitionFader.LoadScene(sceneIndex, fadeOutDuration, fadeOutDuration);
    }
}
