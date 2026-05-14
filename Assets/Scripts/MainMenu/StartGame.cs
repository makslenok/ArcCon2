using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Запускает новую игру и при необходимости очищает прежнее сохранение.
/// </summary>
public class StartGame : MonoBehaviour
{
    private const string ForceStartupFadeKey = "force_startup_fade_once";
    [SerializeField] private bool clearSaveOnNewGame = true;
    [SerializeField] private Image transitionOverlay;
    [SerializeField] private float fadeOutDuration = 0.22f;
    [SerializeField] private Color fadeColor = Color.black;

    private bool _isLoading;

    public void LoadSceneByIndex(int sceneIndex)
    {
        if (_isLoading)
        {
            return;
        }

        StartCoroutine(LoadSceneWithFade(sceneIndex));
    }

    private IEnumerator LoadSceneWithFade(int sceneIndex)
    {
        _isLoading = true;

        if (transitionOverlay != null)
        {
            transitionOverlay.gameObject.SetActive(true);
            transitionOverlay.raycastTarget = true;
            Color baseColor = fadeColor;
            baseColor.a = 0f;
            transitionOverlay.color = baseColor;

            float duration = Mathf.Max(0f, fadeOutDuration);
            if (duration > 0f)
            {
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    Color c = fadeColor;
                    c.a = t;
                    transitionOverlay.color = c;
                    yield return null;
                }
            }

            Color finalColor = fadeColor;
            finalColor.a = 1f;
            transitionOverlay.color = finalColor;
        }

        GameSaveSystem.ResetForNewGame(clearSaveOnNewGame);
        PlayerPrefs.SetInt(ForceStartupFadeKey, 1);
        PlayerPrefs.Save();
        SceneManager.LoadScene(sceneIndex);
    }
}
