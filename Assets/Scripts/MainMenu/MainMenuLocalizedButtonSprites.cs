using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Switches main menu button images to the prepared localized sprites.
/// </summary>
public sealed class MainMenuLocalizedButtonSprites : MonoBehaviour
{
    private const string ResourceFolder = "MainMenu";
    private const string SettingsObjectName = "Setting";
    private const float ReferenceWidth = 1080f;
    private const float ReferenceHeight = 1920f;

    private Image _startImage;
    private Image _loadImage;
    private Image _settingsImage;
    private Image _exitImage;
    private RectTransform _startRect;
    private RectTransform _loadRect;
    private RectTransform _settingsRect;
    private RectTransform _exitRect;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitializeForLoadedScene()
    {
        InstallIfMainMenu(SceneManager.GetActiveScene());
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        InstallIfMainMenu(scene);
    }

    private static void InstallIfMainMenu(Scene scene)
    {
        if (!scene.IsValid() || scene.name != SceneNames.MainMenu)
        {
            return;
        }

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].GetComponentInChildren<CinematicMainMenu>(true) != null) return;
        }

        for (int i = 0; i < roots.Length; i++)
        {
            MainMenuLocalizedButtonSprites existing = roots[i].GetComponentInChildren<MainMenuLocalizedButtonSprites>(true);
            if (existing != null)
            {
                existing.RefreshReferences();
                existing.ApplyCurrentLanguage();
                return;
            }
        }

        if (roots.Length == 0 || roots[0] == null)
        {
            return;
        }

        MainMenuLocalizedButtonSprites localizer = roots[0].AddComponent<MainMenuLocalizedButtonSprites>();
        localizer.RefreshReferences();
        localizer.ApplyCurrentLanguage();
    }

    private void OnEnable()
    {
        GameLocalization.LanguageChanged += HandleLanguageChanged;
        RefreshReferences();
        ApplyCurrentLanguage();
    }

    private void OnDisable()
    {
        GameLocalization.LanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged()
    {
        ApplyCurrentLanguage();
    }

    private void RefreshReferences()
    {
        _startImage = FindButtonImage("Start");
        _loadImage = FindButtonImage("Load");
        _settingsImage = FindButtonImage(SettingsObjectName);
        _exitImage = FindButtonImage("Exit");
    }

    private void ApplyCurrentLanguage()
    {
        string suffix = GetLanguageSuffix();
        SetSprite(_startImage, "Start", suffix);
        SetSprite(_loadImage, "Load", suffix);
        SetSprite(_settingsImage, "Settings", suffix);
        SetSprite(_exitImage, "Exit", suffix);
        ApplyUniformLayout();
    }

    private static string GetLanguageSuffix()
    {
        if (GameLocalization.IsEnglish)
        {
            return "English";
        }

        if (GameLocalization.IsGerman)
        {
            return "Deutsch";
        }

        return "Russian";
    }

    private static void SetSprite(Image image, string assetName, string languageSuffix)
    {
        if (image == null)
        {
            return;
        }

        Sprite sprite = LoadButtonSprite(assetName, languageSuffix);
        if (sprite == null)
        {
            return;
        }

        image.sprite = sprite;
        image.preserveAspect = false;
        image.SetAllDirty();
    }

    private void ApplyUniformLayout()
    {
        RefreshRects();

        RectTransform[] buttons =
        {
            _startRect,
            _loadRect,
            _settingsRect,
            _exitRect
        };

        RectTransform root = ResolveCanvasRect();
        Vector2 rootSize = root != null && root.rect.size.x > 1f && root.rect.size.y > 1f
            ? root.rect.size
            : new Vector2(ReferenceWidth, ReferenceHeight);

        float referenceScale = Mathf.Max(0.55f, Mathf.Min(rootSize.x / ReferenceWidth, rootSize.y / ReferenceHeight));
        float buttonWidth = Mathf.Min(rootSize.x * 0.72f, 620f * referenceScale);
        float buttonHeight = Mathf.Min(rootSize.y * 0.085f, 132f * referenceScale);
        float minButtonWidth = Mathf.Min(rootSize.x * 0.82f, 300f * referenceScale);
        float minButtonHeight = 56f * referenceScale;
        buttonWidth = Mathf.Max(minButtonWidth, buttonWidth);
        buttonHeight = Mathf.Max(minButtonHeight, buttonHeight);

        float gap = Mathf.Clamp(buttonHeight * 0.34f, 14f * referenceScale, 42f * referenceScale);
        float maxStackHeight = rootSize.y * 0.72f;
        float totalHeight = (buttons.Length * buttonHeight) + ((buttons.Length - 1) * gap);
        if (totalHeight > maxStackHeight)
        {
            float scale = maxStackHeight / totalHeight;
            buttonHeight *= scale;
            gap *= scale;
            totalHeight = maxStackHeight;
        }

        float startY = (totalHeight * 0.5f) - (buttonHeight * 0.5f);
        for (int i = 0; i < buttons.Length; i++)
        {
            RectTransform button = buttons[i];
            if (button == null)
            {
                continue;
            }

            button.anchorMin = new Vector2(0.5f, 0.5f);
            button.anchorMax = new Vector2(0.5f, 0.5f);
            button.pivot = new Vector2(0.5f, 0.5f);
            button.anchoredPosition = new Vector2(0f, startY - (i * (buttonHeight + gap)));
            button.sizeDelta = new Vector2(buttonWidth, buttonHeight);
            button.localScale = Vector3.one;
        }
    }

    private void RefreshRects()
    {
        _startRect = _startImage != null ? _startImage.rectTransform : null;
        _loadRect = _loadImage != null ? _loadImage.rectTransform : null;
        _settingsRect = _settingsImage != null ? _settingsImage.rectTransform : null;
        _exitRect = _exitImage != null ? _exitImage.rectTransform : null;
    }

    private RectTransform ResolveCanvasRect()
    {
        Canvas canvas = null;
        Image[] images = { _startImage, _loadImage, _settingsImage, _exitImage };
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i] == null)
            {
                continue;
            }

            canvas = images[i].GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                break;
            }
        }

        return canvas != null ? canvas.transform as RectTransform : null;
    }

    private static Sprite LoadButtonSprite(string assetName, string languageSuffix)
    {
        string resourcePath = $"{ResourceFolder}/{assetName}({languageSuffix})";
        Sprite sprite = Resources.Load<Sprite>(resourcePath);
        if (sprite != null)
        {
            return sprite;
        }

        Sprite[] sprites = Resources.LoadAll<Sprite>(resourcePath);
        return sprites != null && sprites.Length > 0 ? sprites[0] : null;
    }

    private Image FindButtonImage(string objectName)
    {
        Transform target = FindSceneObjectByName(objectName);
        if (target == null)
        {
            return null;
        }

        return target.GetComponent<Image>();
    }

    private Transform FindSceneObjectByName(string objectName)
    {
        Scene scene = gameObject.scene;
        if (!scene.IsValid())
        {
            return null;
        }

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Transform result = FindDescendantByName(roots[i].transform, objectName);
            if (result != null)
            {
                return result;
            }
        }

        return null;
    }

    private static Transform FindDescendantByName(Transform root, string objectName)
    {
        if (root == null || string.IsNullOrWhiteSpace(objectName))
        {
            return null;
        }

        if (root.name == objectName)
        {
            return root;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            Transform result = FindDescendantByName(root.GetChild(i), objectName);
            if (result != null)
            {
                return result;
            }
        }

        return null;
    }
}
