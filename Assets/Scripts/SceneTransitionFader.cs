using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SceneTransitionFader
{
    private const float DefaultFadeOutDuration = 0.22f;
    private const float DefaultFadeInDuration = 0.22f;
    private static Runner _runner;

    public static void LoadScene(int sceneBuildIndex)
    {
        EnsureRunner().StartTransition(sceneBuildIndex, null, DefaultFadeOutDuration, DefaultFadeInDuration);
    }

    public static void LoadScene(string sceneName)
    {
        EnsureRunner().StartTransition(-1, sceneName, DefaultFadeOutDuration, DefaultFadeInDuration);
    }

    public static void LoadScene(int sceneBuildIndex, float fadeOutDuration, float fadeInDuration)
    {
        EnsureRunner().StartTransition(sceneBuildIndex, null, fadeOutDuration, fadeInDuration);
    }

    public static void LoadScene(string sceneName, float fadeOutDuration, float fadeInDuration)
    {
        EnsureRunner().StartTransition(-1, sceneName, fadeOutDuration, fadeInDuration);
    }

    private static Runner EnsureRunner()
    {
        if (_runner != null)
        {
            return _runner;
        }

        GameObject runnerObject = new GameObject("SceneTransitionFader");
        Object.DontDestroyOnLoad(runnerObject);
        _runner = runnerObject.AddComponent<Runner>();
        return _runner;
    }

    private sealed class Runner : MonoBehaviour
    {
        private Canvas _canvas;
        private Image _overlay;
        private Coroutine _transitionCoroutine;

        public void StartTransition(int sceneBuildIndex, string sceneName, float fadeOutDuration, float fadeInDuration)
        {
            EnsureOverlay();

            if (_transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
            }

            _transitionCoroutine = StartCoroutine(TransitionCoroutine(sceneBuildIndex, sceneName, fadeOutDuration, fadeInDuration));
        }

        private IEnumerator TransitionCoroutine(int sceneBuildIndex, string sceneName, float fadeOutDuration, float fadeInDuration)
        {
            EnsureOverlay();
            _canvas.gameObject.SetActive(true);
            _canvas.sortingOrder = short.MaxValue;
            _overlay.raycastTarget = true;

            yield return FadeTo(1f, fadeOutDuration);

            if (string.IsNullOrEmpty(sceneName))
            {
                SceneManager.LoadScene(sceneBuildIndex);
            }
            else
            {
                SceneManager.LoadScene(sceneName);
            }

            yield return null;
            yield return null;

            yield return FadeTo(0f, fadeInDuration);
            _overlay.raycastTarget = false;
            _canvas.gameObject.SetActive(false);
            _transitionCoroutine = null;
        }

        private IEnumerator FadeTo(float targetAlpha, float duration)
        {
            EnsureOverlay();

            Color startColor = _overlay.color;
            float startAlpha = startColor.a;
            float safeDuration = Mathf.Max(0f, duration);

            if (safeDuration <= 0f)
            {
                SetAlpha(targetAlpha);
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < safeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                SetAlpha(Mathf.Lerp(startAlpha, targetAlpha, t));
                yield return null;
            }

            SetAlpha(targetAlpha);
        }

        private void EnsureOverlay()
        {
            if (_overlay != null)
            {
                return;
            }

            GameObject canvasObject = new GameObject("SceneTransitionCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Object.DontDestroyOnLoad(canvasObject);
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = short.MaxValue;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject overlayObject = new GameObject("BlackOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlayObject.transform.SetParent(canvasObject.transform, false);
            RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            overlayRect.localScale = Vector3.one;

            _overlay = overlayObject.GetComponent<Image>();
            _overlay.color = new Color(0f, 0f, 0f, 0f);
            _overlay.raycastTarget = false;
            _canvas.gameObject.SetActive(false);
        }

        private void SetAlpha(float alpha)
        {
            Color color = _overlay.color;
            color.r = 0f;
            color.g = 0f;
            color.b = 0f;
            color.a = Mathf.Clamp01(alpha);
            _overlay.color = color;
        }
    }
}
