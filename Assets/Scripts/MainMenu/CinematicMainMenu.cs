using TMPro;
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>A quiet, illustrated title screen with a stable, save-aware action hierarchy.</summary>
public sealed class CinematicMainMenu : MonoBehaviour
{
    private static TMP_FontAsset _titleFont;
    private static TMP_FontAsset _bodyFont;
    private readonly Color _gold = new Color(0.87f, 0.72f, 0.45f, 1f);
    private RectTransform _root;
    private RectTransform _safeArea;
    private RectTransform _illustration;
    private RectTransform _violetLight;
    private RectTransform _amberLight;
    private Image _violetImage;
    private Image _amberImage;
    private MainMenuVeilGraphic _veil;
    private IntroStarFieldGraphic _stars;
    private TMP_Text _eyebrow;
    private TMP_Text _title;
    private TMP_Text _tagline;
    private TMP_Text _saveHint;
    private RectTransform _divider;
    private Button _continueButton;
    private Button _newGameButton;
    private Button _loadButton;
    private Button _settingsButton;
    private Button _quitButton;
    private TMP_Text _continueLabel;
    private TMP_Text _newGameLabel;
    private TMP_Text _loadLabel;
    private TMP_Text _settingsLabel;
    private TMP_Text _quitLabel;
    private CanvasGroup _contentGroup;
    private Texture2D _lightTexture;
    private Sprite _lightSprite;
    private Vector2 _lastSize;
    private Vector2 _illustrationPosition;
    private Vector2 _violetPosition;
    private Vector2 _amberPosition;
    private float _lastTextScale;
    private float _elapsed;
    private float _unit = 1f;
    private bool _hasSave;
    private bool _built;
    private bool _initialFocusSet;
    private Func<bool> _modalSource;
    private bool _modalWasOpen;
    private bool _modalKnown;
    private float _openingReveal;

    public static CinematicMainMenu Create(Transform canvasParent, UnityAction newGame, UnityAction continueGame,
        UnityAction openLoadSlots, UnityAction settings, UnityAction quit)
    {
        GameObject root = new GameObject("CinematicMainMenu", typeof(RectTransform), typeof(FullBleedUI), typeof(CinematicMainMenu));
        root.transform.SetParent(canvasParent, false);
        root.transform.SetAsLastSibling();
        CinematicMainMenu menu = root.GetComponent<CinematicMainMenu>();
        menu._root = root.GetComponent<RectTransform>();
        Stretch(menu._root);
        menu.Build(newGame, continueGame, openLoadSlots, settings, quit);
        return menu;
    }

    private void Build(UnityAction newGame, UnityAction continueGame, UnityAction openLoadSlots, UnityAction settings, UnityAction quit)
    {
        ResolveFonts();
        RectTransform backdrop = Rect("MenuInkBackdrop", _root);
        Stretch(backdrop);
        Image ink = backdrop.gameObject.AddComponent<Image>();
        ink.color = new Color(0.025f, 0.027f, 0.052f, 1f);
        ink.raycastTarget = true;

        _illustration = Rect("CoverIllustration", _root);
        Image illustration = _illustration.gameObject.AddComponent<Image>();
        illustration.sprite = GameResourceLoader.LoadSprite("MainMenu/Background");
        illustration.raycastTarget = false;
        illustration.color = new Color(0.95f, 0.91f, 1f, 1f);

        RectTransform veilRect = Rect("CoverReadabilityVeil", _root);
        Stretch(veilRect);
        _veil = veilRect.gameObject.AddComponent<MainMenuVeilGraphic>();
        _veil.raycastTarget = false;

        CreateLightSprite();
        _violetLight = Light("VioletBreath", out _violetImage);
        _amberLight = Light("AmberBreath", out _amberImage);
        RectTransform starsRect = Rect("MenuStars", _root);
        Stretch(starsRect);
        _stars = starsRect.gameObject.AddComponent<IntroStarFieldGraphic>();
        _stars.Reveal = 0.28f;
        _stars.raycastTarget = false;

        _safeArea = Rect("MainMenuSafeArea", _root);
        Stretch(_safeArea);
        _safeArea.gameObject.AddComponent<SafeAreaFitter>();
        _contentGroup = _safeArea.gameObject.AddComponent<CanvasGroup>();
        _eyebrow = Label("MenuEyebrow", _safeArea, _bodyFont, 26f, _gold);
        _eyebrow.characterSpacing = 5f;
        _title = Label("MenuArcConTitle", _safeArea, _titleFont, 160f, new Color(0.97f, 0.93f, 0.84f));
        _title.text = "ArcCon";
        _title.characterSpacing = 3f;
        _tagline = Label("MenuTagline", _safeArea, _bodyFont, 38f, new Color(0.81f, 0.79f, 0.86f));
        _tagline.textWrappingMode = TextWrappingModes.Normal;
        _tagline.lineSpacing = 7f;
        _saveHint = Label("SaveStateHint", _safeArea, _bodyFont, 38f, new Color(0.80f, 0.77f, 0.85f));
        _saveHint.textWrappingMode = TextWrappingModes.Normal;
        _divider = Rect("TitleDivider", _safeArea);
        Image divider = _divider.gameObject.AddComponent<Image>();
        divider.color = new Color(_gold.r, _gold.g, _gold.b, 0.46f);
        divider.raycastTarget = false;

        _continueButton = Action("ContinueButton", continueGame, out _continueLabel);
        _newGameButton = Action("NewGameButton", newGame, out _newGameLabel);
        _loadButton = Action("LoadSlotsButton", openLoadSlots, out _loadLabel);
        _settingsButton = Action("MainSettingsButton", settings, out _settingsLabel);
        _quitButton = Action("QuitButton", quit, out _quitLabel);
        _built = true;
        RefreshSaveState();
        RefreshLocalization();
        GameLocalization.LanguageChanged += RefreshLocalization;
        _elapsed = 0f;
        Animate(0f);
    }

    public void RefreshSaveState()
    {
        if (!_built) return;
        _hasSave = GameSaveSystem.HasAnySave();
        _continueButton.gameObject.SetActive(_hasSave);
        _loadButton.interactable = _hasSave;
        Style(_continueButton, _continueLabel, true, false);
        Style(_newGameButton, _newGameLabel, !_hasSave, false);
        Style(_loadButton, _loadLabel, false, true);
        Style(_settingsButton, _settingsLabel, false, true);
        Style(_quitButton, _quitLabel, false, true);
        RefreshCopy();
        ApplyLayout();
    }

    public void RefreshLocalization()
    {
        if (!_built) return;
        RefreshCopy();
        ApplyLayout();
    }

    public void SetModalSource(Func<bool> query)
    {
        _modalSource = query;
        RefreshModalState();
    }

    public void RefreshModalState()
    {
        if (!_built) return;
        bool modalOpen = _modalSource != null && _modalSource();
        _contentGroup.interactable = !modalOpen;
        _contentGroup.blocksRaycasts = !modalOpen && _openingReveal > 0.25f;
        bool restorePrimaryFocus = _modalKnown && _modalWasOpen && !modalOpen;
        _modalWasOpen = modalOpen;
        _modalKnown = true;
        bool initializeFocus = !modalOpen && !_initialFocusSet && _openingReveal > 0.25f;
        if (initializeFocus) _initialFocusSet = true;
        if ((restorePrimaryFocus || initializeFocus) && EventSystem.current != null)
        {
            Button primary = _hasSave ? _continueButton : _newGameButton;
            if (primary != null && primary.gameObject.activeInHierarchy && primary.IsInteractable())
            {
                EventSystem.current.firstSelectedGameObject = primary.gameObject;
                if (restorePrimaryFocus || EventSystem.current.currentSelectedGameObject == null)
                    EventSystem.current.SetSelectedGameObject(primary.gameObject);
            }
        }
    }

    private void RefreshCopy()
    {
        _eyebrow.text = Localize("ВИЗУАЛЬНАЯ НОВЕЛЛА", "A VISUAL NOVEL", "EINE VISUAL NOVEL");
        _tagline.text = Localize("Некоторые связи меняют всё.", "Some connections change everything.", "Manche Verbindungen verändern alles.");
        _saveHint.text = _hasSave
            ? Localize("История ждёт продолжения.", "Your story is waiting.", "Deine Geschichte wartet.")
            : Localize("Начните свою историю.", "Your story begins here.", "Hier beginnt deine Geschichte.");
        _continueLabel.text = Localize("Продолжить  →", "Continue  →", "Fortsetzen  →");
        _newGameLabel.text = _hasSave
            ? Localize("Новая игра", "New game", "Neues Spiel")
            : Localize("Начать историю  →", "Begin the story  →", "Geschichte beginnen  →");
        _loadLabel.text = Localize("Сохранения", "Saved stories", "Spielstände");
        _settingsLabel.text = Localize("Настройки", "Settings", "Einstellungen");
        _quitLabel.text = Localize("Выйти", "Quit", "Beenden");
    }

    public void ApplyLayout()
    {
        if (!_built) return;
        _safeArea.GetComponent<SafeAreaFitter>().Apply();
        Vector2 size = _safeArea.rect.size;
        if (size.x < 2f || size.y < 2f) size = _root.rect.size;
        if (size.x < 2f || size.y < 2f) size = new Vector2(1080f, 1920f);
        _lastSize = size;
        _lastTextScale = ReadingPreferences.TextScale;
        _unit = Mathf.Min(size.x, size.y) / 1080f;
        bool portrait = size.y >= size.x * 0.9f;
        bool compact = size.y / _unit < 1650f;
        float textScale = Mathf.Clamp(ReadingPreferences.TextScale, 0.9f, 1.3f);
        Vector2 full = _root.rect.size;
        if (full.x < 2f || full.y < 2f) full = size;
        float artHeight = portrait ? Mathf.Max(full.y * 1.08f, full.x * 1920f / 1080f * 1.08f) : full.y * 1.08f;
        Vector2 artSize = new Vector2(artHeight * 1080f / 1920f, artHeight);
        _illustrationPosition = portrait ? new Vector2(0f, full.y * 0.145f) : new Vector2(full.x * 0.265f, 0f);
        Place(_illustration, artSize, _illustrationPosition);
        _veil.ApplyGradient(portrait, 0.5f + (_illustrationPosition.x - artSize.x * 0.5f) / full.x,
            0.5f + (_illustrationPosition.x + artSize.x * 0.5f) / full.x);
        _violetPosition = portrait ? new Vector2(-full.x * 0.12f, full.y * 0.14f) : new Vector2(full.x * 0.20f, full.y * 0.10f);
        _amberPosition = portrait ? new Vector2(full.x * 0.12f, -full.y * 0.20f) : new Vector2(-full.x * 0.21f, -full.y * 0.28f);
        Place(_violetLight, Vector2.one * Mathf.Max(full.x, full.y) * 0.82f, _violetPosition);
        Place(_amberLight, Vector2.one * Mathf.Max(full.x, full.y) * 0.68f, _amberPosition);

        float columnWidth = portrait ? Mathf.Min(size.x - 112f * _unit, 850f * _unit) : Mathf.Min(size.x * 0.43f, 780f * _unit);
        float columnX = portrait ? 0f : -size.x * 0.255f;
        float buttonWidth = portrait ? Mathf.Min(columnWidth, 780f * _unit) : Mathf.Min(columnWidth, 730f * _unit);
        float buttonHeight = 132f * _unit;
        float gap = 18f * _unit;
        float footerY = -size.y * 0.5f + 32f * _unit + buttonHeight * 0.5f;
        float actionTop = footerY + (_hasSave ? 3f : 2f) * (buttonHeight + gap) + buttonHeight * 0.5f;
        float eyebrowOffset = (compact ? 100f : 116f) * _unit;
        float taglineOffset = (compact ? 108f : 116f) * _unit;
        float dividerOffset = (compact ? 169f : 203f) * _unit;
        float hintOffset = (compact ? 222f : 268f) * _unit;
        float hintHeight = (compact ? 60f : 90f) * _unit;
        float titleY = portrait ? size.y * 0.14f : size.y * 0.33f;
        float minimumTitleY = actionTop + 24f * _unit + hintOffset + hintHeight * 0.5f;
        float maximumTitleY = size.y * 0.5f - 32f * _unit - eyebrowOffset - 27.5f * _unit;
        titleY = Mathf.Clamp(titleY, minimumTitleY, maximumTitleY);
        TextAlignmentOptions alignment = portrait ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
        foreach (TMP_Text label in new[] { _eyebrow, _title, _tagline, _saveHint }) label.alignment = alignment;
        Place(_eyebrow.rectTransform, new Vector2(columnWidth, 55f * _unit), new Vector2(columnX, titleY + eyebrowOffset));
        FontSize(_eyebrow, 26f * _unit, 23f * _unit);
        Place(_title.rectTransform, new Vector2(columnWidth, (compact ? 170f : 190f) * _unit), new Vector2(columnX, titleY));
        FontSize(_title, 160f * _unit, 120f * _unit);
        Place(_tagline.rectTransform, new Vector2(columnWidth, (compact ? 92f : 105f) * _unit), new Vector2(columnX, titleY - taglineOffset));
        FontSize(_tagline, 38f * _unit * textScale, 34f * _unit);
        Place(_divider, new Vector2(130f * _unit, 1.4f * _unit), new Vector2(columnX + (portrait ? 0f : -columnWidth * 0.5f + 65f * _unit), titleY - dividerOffset));
        Place(_saveHint.rectTransform, new Vector2(columnWidth, hintHeight), new Vector2(columnX, titleY - hintOffset));
        FontSize(_saveHint, 38f * _unit * textScale, 34f * _unit);

        float footerWidth = (buttonWidth - 24f * _unit) * 0.5f;
        Place(_settingsButton.GetComponent<RectTransform>(), new Vector2(footerWidth, buttonHeight), new Vector2(columnX - (footerWidth + 24f * _unit) * 0.5f, footerY));
        Place(_quitButton.GetComponent<RectTransform>(), new Vector2(footerWidth, buttonHeight), new Vector2(columnX + (footerWidth + 24f * _unit) * 0.5f, footerY));
        float loadY = footerY + buttonHeight + gap;
        Place(_loadButton.GetComponent<RectTransform>(), new Vector2(buttonWidth, buttonHeight), new Vector2(columnX, loadY));
        float newY = loadY + buttonHeight + gap;
        Place(_newGameButton.GetComponent<RectTransform>(), new Vector2(buttonWidth, buttonHeight), new Vector2(columnX, newY));
        Place(_continueButton.GetComponent<RectTransform>(), new Vector2(buttonWidth, buttonHeight), new Vector2(columnX, newY + buttonHeight + gap));
        foreach (TMP_Text label in new[] { _continueLabel, _newGameLabel, _loadLabel, _settingsLabel, _quitLabel })
        {
            bool footer = label == _settingsLabel || label == _quitLabel;
            label.margin = new Vector4(18f * _unit, 12f * _unit, 18f * _unit, 12f * _unit);
            FontSize(label, (footer ? 38f : 44f) * _unit * textScale, (footer ? 34f : 38f) * _unit);
        }
        Animate(_elapsed);
    }

    private void Update()
    {
        if (!_built) return;
        if (_safeArea.rect.size != _lastSize || !Mathf.Approximately(ReadingPreferences.TextScale, _lastTextScale)) ApplyLayout();
        _elapsed += Time.unscaledDeltaTime;
        Animate(_elapsed);
    }

    private void Animate(float time)
    {
        if (!_built) return;
        float reveal = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / 0.5f));
        _openingReveal = reveal;
        _contentGroup.alpha = reveal;
        RefreshModalState();
        // A very slow drift belongs to the illustration alone; action hit areas remain fixed.
        _illustration.anchoredPosition = _illustrationPosition + new Vector2(Mathf.Sin(time * 0.045f) * 4f, Mathf.Sin(time * 0.031f) * 5f) * _unit;
        _violetLight.anchoredPosition = _violetPosition + new Vector2(Mathf.Sin(time * 0.04f) * 12f, Mathf.Cos(time * 0.035f) * 9f) * _unit;
        _amberLight.anchoredPosition = _amberPosition + new Vector2(Mathf.Cos(time * 0.03f) * 9f, Mathf.Sin(time * 0.025f) * 12f) * _unit;
        _violetImage.color = new Color(0.34f, 0.21f, 0.58f, 0.075f + Mathf.Sin(time * 0.12f) * 0.008f);
        _amberImage.color = new Color(0.69f, 0.40f, 0.19f, 0.046f + Mathf.Sin(time * 0.09f) * 0.005f);
        _stars.Phase = time * 0.07f;
        _stars.SetVerticesDirty();
    }

    private Button Action(string name, UnityAction action, out TMP_Text label)
    {
        RectTransform rect = Rect(name, _safeArea);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = ResponsiveSettingsMenuLayout.GetPanelBackgroundSprite();
        image.type = Image.Type.Sliced;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.94f, 0.84f, 1f);
        colors.pressedColor = new Color(0.78f, 0.75f, 0.72f, 1f);
        colors.selectedColor = new Color(1f, 0.94f, 0.84f, 1f);
        colors.disabledColor = new Color(0.53f, 0.50f, 0.57f, 0.52f);
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        if (action != null) button.onClick.AddListener(action);
        label = Label("Label", rect, _bodyFont, 44f, Color.white);
        Stretch(label.rectTransform);
        return button;
    }

    private void Style(Button button, TMP_Text label, bool primary, bool quiet)
    {
        Image image = button.GetComponent<Image>();
        image.color = primary ? new Color(0.87f, 0.72f, 0.46f, 1f)
            : quiet ? new Color(0.13f, 0.115f, 0.20f, button.interactable ? 0.32f : 0.18f)
            : new Color(0.14f, 0.105f, 0.22f, 0.94f);
        label.color = primary ? new Color(0.07f, 0.055f, 0.085f, 1f)
            : button.interactable ? new Color(0.88f, 0.83f, 0.76f, 1f) : new Color(0.51f, 0.48f, 0.56f, 1f);
    }

    private static void ResolveFonts()
    {
        if (_bodyFont == null) _bodyFont = GameResourceLoader.LoadTmpFont("Fonts & Materials/Comorant/Montserrat-Regular SDF");
        if (_titleFont == null)
        {
            Font font = GameResourceLoader.LoadFont("Fonts & Materials/Comorant/CormorantSC-SemiBold");
            if (font != null)
            {
                _titleFont = TMP_FontAsset.CreateFontAsset(font);
                _titleFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            }
            else _titleFont = _bodyFont;
        }
    }

    private void CreateLightSprite()
    {
        const int size = 96;
        _lightTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        _lightTexture.name = "MainMenuSoftLight";
        _lightTexture.wrapMode = TextureWrapMode.Clamp;
        _lightTexture.filterMode = FilterMode.Bilinear;
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float radius = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f).magnitude;
                float alpha = Mathf.Exp(-radius * radius * 4f) * (1f - Mathf.SmoothStep(0.68f, 1f, radius));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha) * 255f));
            }
        }
        _lightTexture.SetPixels32(pixels);
        _lightTexture.Apply(false, true);
        _lightSprite = Sprite.Create(_lightTexture, new UnityEngine.Rect(0, 0, size, size), Vector2.one * 0.5f, 100f);
    }

    private RectTransform Light(string name, out Image image)
    {
        RectTransform rect = Rect(name, _root);
        image = rect.gameObject.AddComponent<Image>();
        image.sprite = _lightSprite;
        image.raycastTarget = false;
        return rect;
    }

    private static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float fontSize, Color tint)
    {
        RectTransform rect = Rect(name, parent);
        TMP_Text text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = fontSize;
        text.color = tint;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }
    private static void FontSize(TMP_Text label, float maximum, float minimum)
    {
        label.enableAutoSizing = true;
        label.fontSizeMax = maximum;
        label.fontSizeMin = minimum;
        label.fontSize = maximum;
    }
    private static string Localize(string ru, string en, string de) => GameLocalization.IsEnglish ? en : GameLocalization.IsGerman ? de : ru;
    private static RectTransform Rect(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj.GetComponent<RectTransform>();
    }
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
    private static void Place(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
        rect.pivot = Vector2.one * 0.5f;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }
    private void OnDestroy()
    {
        GameLocalization.LanguageChanged -= RefreshLocalization;
        _modalSource = null;
        if (_lightSprite != null) Destroy(_lightSprite);
        if (_lightTexture != null) Destroy(_lightTexture);
    }
}

[RequireComponent(typeof(CanvasRenderer))]
internal sealed class MainMenuVeilGraphic : RawImage
{
    public bool Portrait;
    private Texture2D _portraitGradient;
    private Texture2D _wideGradient;
    private float _artLeft;
    private float _artRight;
    private float _cachedWideLeft;
    private float _cachedWideRight;

    public void ApplyGradient(bool portrait, float artLeft, float artRight)
    {
        Portrait = portrait;
        _artLeft = artLeft;
        _artRight = artRight;
        if (portrait && _portraitGradient == null) _portraitGradient = CreateGradient();
        if (!portrait && (_wideGradient == null || Mathf.Abs(_cachedWideLeft - artLeft) > 0.001f ||
            Mathf.Abs(_cachedWideRight - artRight) > 0.001f))
        {
            if (_wideGradient != null) Destroy(_wideGradient);
            _cachedWideLeft = artLeft;
            _cachedWideRight = artRight;
            _wideGradient = CreateGradient();
        }
        texture = portrait ? _portraitGradient : _wideGradient;
    }

    private Texture2D CreateGradient()
    {
        const int width = 96;
        const int height = 192;
        var gradient = new Texture2D(width, height, TextureFormat.RGBA32, false);
        gradient.name = Portrait ? "MainMenuPortraitVeil" : "MainMenuWideVeil";
        gradient.wrapMode = TextureWrapMode.Clamp;
        gradient.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = Tint((x + 0.5f) / width, (y + 0.5f) / height);
        }
        gradient.SetPixels32(pixels);
        gradient.Apply(false, true);
        return gradient;
    }

    protected override void OnDestroy()
    {
        if (_portraitGradient != null) Destroy(_portraitGradient);
        if (_wideGradient != null) Destroy(_wideGradient);
        base.OnDestroy();
    }
    private Color Tint(float x, float y)
    {
        float alpha;
        if (Portrait)
        {
            float copyShade = Mathf.Exp(-Mathf.Pow((y - 0.56f) / 0.19f, 2f)) * 0.74f;
            float footerFade = 1f - Ramp(0.13f, 0.39f, y);
            float edge = Mathf.Pow(Mathf.Abs(x - 0.5f) * 2f, 3f) * 0.12f;
            alpha = Mathf.Lerp(Mathf.Clamp(0.20f + copyShade + edge, 0.20f, 0.96f), 1f, footerFade);
        }
        else
        {
            float edgeWidth = Mathf.Min(0.12f, (_artRight - _artLeft) * 0.30f);
            float sideShade = 1f - Ramp(_artLeft - 0.004f, _artLeft + edgeWidth, x);
            float edgeShade = Ramp(_artRight - edgeWidth, _artRight + 0.004f, x);
            alpha = Mathf.Clamp01(0.13f + (sideShade + edgeShade) * 0.87f);
        }
        return new Color(0.025f, 0.027f, 0.052f, alpha);
    }

    private static float Ramp(float start, float end, float value) =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, value));
}
