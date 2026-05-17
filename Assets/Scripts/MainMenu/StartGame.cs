using UnityEngine;

/// <summary>
/// Запускает новую игру и при необходимости очищает прежнее сохранение.
/// </summary>
public class StartGame : MonoBehaviour
{
    [SerializeField] private bool clearSaveOnNewGame = true;
    [SerializeField] private string storySceneName = SceneNames.Game;
    [SerializeField] private float fadeOutDuration = 0.22f;

    private bool _isLoading;

    public void LoadNewGame()
    {
        StartNewGame(storySceneName);
    }

    public void LoadSceneByIndex(int sceneIndex)
    {
        StartNewGame(storySceneName);
    }

    public void LoadSceneByName(string sceneName)
    {
        StartNewGame(sceneName);
    }

    private void StartNewGame(string sceneName)
    {
        if (_isLoading)
        {
            return;
        }

        _isLoading = true;

        GameSaveSystem.ResetForNewGame(clearSaveOnNewGame);
        StoryRuntimeFlags.ResetChapterIntro();
        StoryRuntimeFlags.RequestForceStartupFade();
        SceneTransitionFader.LoadScene(SceneNames.NormalizeStoryFallback(sceneName), fadeOutDuration, fadeOutDuration);
    }
}
