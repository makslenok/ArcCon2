using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
/// <summary>
/// Собирает единое меню паузы: продолжение игры, настройки звука, музыки, языка и выход в главное меню.
/// </summary>
public class ResponsiveSettingsMenuLayout : MonoBehaviour
{
    public const string SoundVolumeKey = "settings_sound_volume";
    public const string MusicVolumeKey = "settings_music_volume";

    private const string TextPause = "\u041f\u0430\u0443\u0437\u0430";
    private const string TextSettings = "\u041d\u0430\u0441\u0442\u0440\u043e\u0439\u043a\u0438";
    private const string TextContinue = "\u041f\u0440\u043e\u0434\u043e\u043b\u0436\u0438\u0442\u044c \u0438\u0433\u0440\u0443";
    private const string TextSound = "\u0417\u0432\u0443\u043a";
    private const string TextMusic = "\u041c\u0443\u0437\u044b\u043a\u0430";
    private const string TextLanguage = "\u042f\u0437\u044b\u043a";
    private const string TextRussian = "\u0420\u0443\u0441\u0441\u043a\u0438\u0439";
    private const string TextMainMenu = "\u0413\u043b\u0430\u0432\u043d\u043e\u0435 \u043c\u0435\u043d\u044e";
    private const string UnifiedRootName = "UnifiedPauseMenu";
    private const string SoundSourceMarker = "SettingsManagedSound";
    private const string SliderHandleSpritePath = "Pause menu/Star 3";

    private static readonly HashSet<int> MusicSourceIds = new HashSet<int>();
    private static readonly HashSet<int> SoundSourceIds = new HashSet<int>();
    private static TMP_FontAsset _titleFont;
    private static TMP_FontAsset _labelFont;
    private static Sprite _roundedSprite;
    private static Sprite _sliderHandleSprite;

    private RectTransform _root;
    private RectTransform _menuRoot;
    private RectTransform _panel;
    private TMP_Text _titleText;
    private RectTransform[] _rows;
    private TMP_Text _languageValue;
    private RectTransform _languageDropdownPanel;
    private TMP_Text _continueLabel;
    private TMP_Text _soundLabel;
    private TMP_Text _musicLabel;
    private TMP_Text _languageLabel;
    private TMP_Text _mainMenuLabel;
    private TMP_Text _russianOptionLabel;
    private TMP_Text _englishOptionLabel;
    private TMP_Text _germanOptionLabel;
    private Slider _soundSlider;
    private Slider _musicSlider;
    private ScriptReader _reader;
    private Slider _draggedSlider;
    private Button _mainMenuSettingsButton;
    private bool _mainMenuMode;

    public void Initialize(ScriptReader reader)
    {
        _reader = reader;
        _mainMenuMode = false;
        _root = transform as RectTransform;
        if (_reader == null)
        {
            return;
        }

        EnsureBuilt();
        HideLegacyPauseChildren();
        ApplyValues();
        Apply();
        GameLocalization.ApplyToScene();
    }

    public void InitializeMainMenu()
    {
        _reader = null;
        _mainMenuMode = true;
        _root = transform as RectTransform;
        EnsureBuilt();
        ApplyValues();
        ConfigureMainMenuSettingsButton();
        CloseMainMenuSettings();
        GameLocalization.ApplyToScene();
    }

    private void OnEnable()
    {
        GameLocalization.LanguageChanged += HandleLanguageChanged;
        if (_reader == null && !_mainMenuMode)
        {
            return;
        }

        EnsureBuilt();
        if (_mainMenuMode)
        {
            ConfigureMainMenuSettingsButton();
        }
        else
        {
            HideLegacyPauseChildren();
        }

        ApplyValues();
        Apply();
    }

    private void OnDisable()
    {
        GameLocalization.LanguageChanged -= HandleLanguageChanged;
    }

    private void LateUpdate()
    {
        if (_reader == null && !_mainMenuMode)
        {
            return;
        }

        Apply();
        if (HandleOutsidePointerClose())
        {
            return;
        }

        HandleSliderPointerInput();
    }

    private void EnsureBuilt()
    {
        if (_root == null)
        {
            _root = transform as RectTransform;
        }

        if (_root == null || _menuRoot != null)
        {
            return;
        }

        GameObject menuObject = new GameObject(UnifiedRootName, typeof(RectTransform), typeof(Image));
        _menuRoot = menuObject.GetComponent<RectTransform>();
        _menuRoot.SetParent(_root, false);
        StretchToParent(_menuRoot);
        Image blocker = menuObject.GetComponent<Image>();
        blocker.color = new Color(0f, 0f, 0f, 0.01f);
        blocker.raycastTarget = true;

        _panel = CreateImage("PausePanel", _menuRoot, new Color(0.42f, 0.06f, 0.55f, 0.62f)).rectTransform;
        Image titlePlate = CreateImage("PauseTitlePlate", _menuRoot, new Color(0.05f, 0.06f, 0.34f, 0.82f));
        _titleText = CreateLabel(_mainMenuMode ? TextSettings : TextPause, titlePlate.rectTransform, TextAlignmentOptions.Center, true);

        int rowOffset = _mainMenuMode ? 0 : 1;
        _rows = new RectTransform[_mainMenuMode ? 3 : 5];
        if (!_mainMenuMode)
        {
            _rows[0] = CreateButtonRow("ContinueRow", TextContinue, ContinueGame, out _continueLabel);
        }

        _rows[rowOffset] = CreateSliderRow("SoundRow", TextSound, out _soundSlider, OnSoundChanged, out _soundLabel);
        _rows[rowOffset + 1] = CreateSliderRow("MusicRow", TextMusic, out _musicSlider, OnMusicChanged, out _musicLabel);
        _rows[rowOffset + 2] = CreateLanguageRow();
        if (!_mainMenuMode)
        {
            _rows[4] = CreateButtonRow("MainMenuRow", TextMainMenu, GoToMainMenu, out _mainMenuLabel);
        }
    }

    private RectTransform CreateButtonRow(string name, string label, UnityEngine.Events.UnityAction action, out TMP_Text labelText)
    {
        Image image = CreateImage(name, _menuRoot, new Color(0.05f, 0.06f, 0.34f, 0.82f));
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        labelText = CreateLabel(label, image.rectTransform, TextAlignmentOptions.MidlineLeft, false);
        return image.rectTransform;
    }

    private RectTransform CreateSliderRow(string name, string label, out Slider slider, UnityEngine.Events.UnityAction<float> action, out TMP_Text labelText)
    {
        Image image = CreateImage(name, _menuRoot, new Color(0.05f, 0.06f, 0.34f, 0.82f));
        image.raycastTarget = false;
        labelText = CreateLabel(label, image.rectTransform, TextAlignmentOptions.MidlineLeft, false);

        GameObject sliderObject = new GameObject("Slider", typeof(RectTransform), typeof(Image), typeof(Slider));
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.SetParent(image.rectTransform, false);
        Image hitArea = sliderObject.GetComponent<Image>();
        hitArea.color = new Color(1f, 1f, 1f, 0.01f);
        hitArea.raycastTarget = true;

        Image track = CreateImage("Track", sliderRect, new Color(0.14f, 0.11f, 0.27f, 0.88f));
        RectTransform fillArea = CreateRect("FillArea", sliderRect);
        Image fill = CreateImage("Fill", fillArea, new Color(0.78f, 0.52f, 0.86f, 0.92f));
        RectTransform handleArea = CreateRect("HandleSlideArea", sliderRect);
        Image handle = CreateImage("Handle", handleArea, new Color(0.95f, 0.86f, 1f, 1f));
        ConfigureSliderFill(fill.rectTransform);
        ConfigureSliderHandleImage(handle);
        track.raycastTarget = false;
        fill.raycastTarget = false;
        handle.raycastTarget = true;

        slider = sliderObject.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.interactable = true;
        slider.direction = Slider.Direction.LeftToRight;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.onValueChanged.AddListener(action);
        return image.rectTransform;
    }

    private RectTransform CreateLanguageRow()
    {
        Image image = CreateImage("LanguageRow", _menuRoot, new Color(0.05f, 0.06f, 0.34f, 0.82f));
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(ToggleLanguageDropdown);
        _languageLabel = CreateLabel(TextLanguage, image.rectTransform, TextAlignmentOptions.MidlineLeft, false);
        TMP_Text arrow = CreateLabel("v", image.rectTransform, TextAlignmentOptions.Center, false);
        arrow.name = "DropdownArrow";
        _languageValue = CreateLabel(TextRussian, image.rectTransform, TextAlignmentOptions.MidlineLeft, false);
        _languageDropdownPanel = CreateLanguageDropdownPanel(_menuRoot);
        return image.rectTransform;
    }

    private RectTransform CreateLanguageDropdownPanel(RectTransform parent)
    {
        Image panel = CreateImage("LanguageDropdownPanel", parent, new Color(0.05f, 0.06f, 0.34f, 0.96f));
        panel.gameObject.SetActive(false);
        CreateLanguageOption("RussianOption", TextRussian, panel.rectTransform, GameLocalization.Russian);
        CreateLanguageOption("EnglishOption", "English", panel.rectTransform, GameLocalization.English);
        CreateLanguageOption("GermanOption", "Deutsch", panel.rectTransform, GameLocalization.German);
        return panel.rectTransform;
    }

    private void CreateLanguageOption(string name, string label, RectTransform parent, string language)
    {
        Image option = CreateImage(name, parent, new Color(0.08f, 0.08f, 0.22f, 0.94f));
        Button button = option.gameObject.AddComponent<Button>();
        button.targetGraphic = option;
        button.onClick.AddListener(() => SelectLanguage(language));
        TMP_Text optionLabel = CreateLabel(label, option.rectTransform, TextAlignmentOptions.MidlineLeft, false);
        if (language == GameLocalization.Russian)
        {
            _russianOptionLabel = optionLabel;
        }
        else if (language == GameLocalization.English)
        {
            _englishOptionLabel = optionLabel;
        }
        else
        {
            _germanOptionLabel = optionLabel;
        }
    }

    public void Apply()
    {
        if (_menuRoot == null || !_menuRoot.gameObject.activeInHierarchy)
        {
            return;
        }

        Vector2 rootSize = GetRootSize();
        float panelWidth = Mathf.Clamp(rootSize.x * 0.94f, 380f, 900f);
        float panelHeight = Mathf.Clamp(rootSize.y * 0.9f, 440f, 900f);
        float titleHeight = Mathf.Clamp(panelHeight * 0.14f, 58f, 104f);
        float titleWidth = Mathf.Clamp(panelWidth * 0.52f, 220f, 420f);
        float rowWidth = panelWidth * 0.94f;
        int rowCount = _rows != null ? _rows.Length : 0;
        float verticalPadding = Mathf.Clamp(panelHeight * 0.045f, 18f, 34f);
        float rowGap = Mathf.Clamp(panelHeight * 0.018f, 6f, 14f);
        float rowsHeight = panelHeight - titleHeight - verticalPadding * 2f - Mathf.Max(0, rowCount - 1) * rowGap;
        float rowHeight = Mathf.Clamp(rowsHeight / Mathf.Max(1, rowCount), 60f, 128f);

        Place(_panel, new Vector2(panelWidth, panelHeight), Vector2.zero);
        RectTransform titlePlate = _titleText.transform.parent as RectTransform;
        Place(titlePlate, new Vector2(titleWidth, titleHeight), new Vector2(0f, panelHeight * 0.5f));
        Place(_titleText.rectTransform, titlePlate.rect.size, Vector2.zero);
        ConfigureText(_titleText, titleHeight, true);

        float totalRowsHeight = rowCount * rowHeight + Mathf.Max(0, rowCount - 1) * rowGap;
        float startY = totalRowsHeight * 0.5f - rowHeight * 0.5f - titleHeight * 0.2f;
        for (int i = 0; i < rowCount; i++)
        {
            RectTransform row = _rows[i];
            Place(row, new Vector2(rowWidth, rowHeight), new Vector2(0f, startY - i * (rowHeight + rowGap)));
            LayoutRow(row, rowHeight);
        }
    }

    private void LayoutRow(RectTransform row, float rowHeight)
    {
        Slider slider = row.GetComponentInChildren<Slider>(true);
        bool sliderRow = slider != null;
        TMP_Text[] labels = row.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text label in labels)
        {
            if (label.GetComponentInParent<Slider>() != null)
            {
                continue;
            }

            if (label.name == "DropdownArrow")
            {
                Place(label.rectTransform, new Vector2(rowHeight * 0.38f, rowHeight), new Vector2(row.rect.width * 0.38f, 0f));
                ConfigureText(label, rowHeight, false);
                continue;
            }

            if (label == _languageValue)
            {
                float valueWidth = row.rect.width * 0.32f;
                Place(label.rectTransform, new Vector2(valueWidth, rowHeight), new Vector2(row.rect.width * 0.15f, 0f));
                ConfigureText(label, rowHeight, false);
                continue;
            }

            if (label == _languageLabel)
            {
                float labelWidth = row.rect.width * 0.31f;
                Place(label.rectTransform, new Vector2(labelWidth, rowHeight), new Vector2((-row.rect.width * 0.5f) + 28f + labelWidth * 0.5f, 0f));
                ConfigureText(label, rowHeight, false);
                continue;
            }

            if (sliderRow)
            {
                float labelWidth = row.rect.width * 0.31f;
                Place(label.rectTransform, new Vector2(labelWidth, rowHeight), new Vector2((-row.rect.width * 0.5f) + 28f + labelWidth * 0.5f, 0f));
                ConfigureText(label, rowHeight, false);
            }
            else
            {
                float labelWidth = row.rect.width - 56f;
                Place(label.rectTransform, new Vector2(labelWidth, rowHeight), new Vector2((-row.rect.width * 0.5f) + 28f + labelWidth * 0.5f, 0f));
                ConfigureText(label, rowHeight, false);
            }
        }

        if (sliderRow)
        {
            RectTransform sliderRect = slider.transform as RectTransform;
            Place(sliderRect, new Vector2(row.rect.width * 0.36f, rowHeight * 0.48f), new Vector2(row.rect.width * 0.17f, 0f));

            StretchSliderArea(slider.transform.Find("Track") as RectTransform, Mathf.Clamp(rowHeight * 0.16f, 8f, 18f));
            RectTransform fillArea = slider.transform.Find("FillArea") as RectTransform;
            StretchSliderArea(fillArea, Mathf.Clamp(rowHeight * 0.16f, 8f, 18f));
            StretchSliderArea(slider.transform.Find("HandleSlideArea") as RectTransform, rowHeight * 0.58f);
            ConfigureSliderHandle(slider.handleRect, rowHeight * 0.52f);
        }

        if (_languageDropdownPanel != null && row.name == "LanguageRow")
        {
            LayoutLanguageDropdownPanel(row, rowHeight);
        }
    }

    private void LayoutLanguageDropdownPanel(RectTransform row, float rowHeight)
    {
        if (_languageDropdownPanel == null)
        {
            return;
        }

        Vector3[] corners = new Vector3[4];
        row.GetWorldCorners(corners);
        Vector3 rowBottomCenterWorld = (corners[0] + corners[3]) * 0.5f;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _menuRoot,
            RectTransformUtility.WorldToScreenPoint(null, rowBottomCenterWorld),
            null,
            out Vector2 rowBottomCenter);

        Vector2 panelSize = new Vector2(row.rect.width * 0.52f, rowHeight * 2.72f);
        Place(_languageDropdownPanel, panelSize, new Vector2(rowBottomCenter.x + row.rect.width * 0.15f, rowBottomCenter.y - panelSize.y * 0.5f - 6f));
        _languageDropdownPanel.SetAsLastSibling();
        for (int i = 0; i < _languageDropdownPanel.childCount; i++)
        {
            RectTransform option = _languageDropdownPanel.GetChild(i) as RectTransform;
            if (option == null)
            {
                continue;
            }

            float optionHeight = panelSize.y / Mathf.Max(1, _languageDropdownPanel.childCount);
                Place(option, new Vector2(panelSize.x * 0.94f, optionHeight * 0.86f), new Vector2(0f, panelSize.y * 0.5f - optionHeight * (i + 0.5f)));
                TMP_Text optionLabel = option.GetComponentInChildren<TMP_Text>(true);
                if (optionLabel != null)
                {
                float labelWidth = option.rect.width - 36f;
                Place(optionLabel.rectTransform, new Vector2(labelWidth, option.rect.height), new Vector2((-option.rect.width * 0.5f) + 18f + labelWidth * 0.5f, 0f));
                ConfigureText(optionLabel, rowHeight, false);
                }
        }
    }

    private void ContinueGame()
    {
        if (_reader != null)
        {
            _reader.ClosePauseMenu();
        }
    }

    private void GoToMainMenu()
    {
        if (_reader != null)
        {
            _reader.SaveGameAndGoToMainMenu();
        }
    }

    private void ApplyValues()
    {
        float sound = GetSoundVolume();
        float music = GetMusicVolume();
        _soundSlider?.SetValueWithoutNotify(sound);
        _musicSlider?.SetValueWithoutNotify(music);
        ApplyAudioVolumes(sound, music);
        UpdateLocalizedLabels();
    }

    private void OnSoundChanged(float value)
    {
        PlayerPrefs.SetFloat(SoundVolumeKey, value);
        ApplyAudioVolumes(value, GetMusicVolume());
    }

    private void OnMusicChanged(float value)
    {
        PlayerPrefs.SetFloat(MusicVolumeKey, value);
        ApplyAudioVolumes(GetSoundVolume(), value);
    }

    private bool HandleOutsidePointerClose()
    {
        if (_panel == null || _menuRoot == null || !_menuRoot.gameObject.activeInHierarchy)
        {
            return false;
        }

        if (!TryGetPointerDownPosition(out Vector2 pointerPosition))
        {
            return false;
        }

        if (IsPointerOverRect(_panel, pointerPosition) ||
            IsPointerOverRect(_languageDropdownPanel, pointerPosition))
        {
            return false;
        }

        if (_mainMenuMode)
        {
            CloseMainMenuSettings();
        }
        else if (_reader != null)
        {
            _reader.ClosePauseMenu();
        }

        _draggedSlider = null;
        return true;
    }

    private void HandleSliderPointerInput()
    {
        bool pressedThisFrame = TryGetPointerDownPosition(out Vector2 pointerPosition);
        bool isPressed = TryGetPressedPointerPosition(out pointerPosition);

        if (!isPressed)
        {
            _draggedSlider = null;
            return;
        }

        if (pressedThisFrame)
        {
            _draggedSlider = GetSliderUnderPointer(pointerPosition);
        }

        if (_draggedSlider != null)
        {
            SetSliderValueFromPointer(_draggedSlider, pointerPosition);
        }
    }

    private static bool TryGetPointerDownPosition(out Vector2 pointerPosition)
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pointerPosition = Mouse.current.position.ReadValue();
            return true;
        }

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pointerPosition = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }

        pointerPosition = Vector2.zero;
        return false;
    }

    private static bool TryGetPressedPointerPosition(out Vector2 pointerPosition)
    {
        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            pointerPosition = Mouse.current.position.ReadValue();
            return true;
        }

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            pointerPosition = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }

        pointerPosition = Vector2.zero;
        return false;
    }

    private Slider GetSliderUnderPointer(Vector2 pointerPosition)
    {
        if (IsPointerOverSlider(_soundSlider, pointerPosition))
        {
            return _soundSlider;
        }

        if (IsPointerOverSlider(_musicSlider, pointerPosition))
        {
            return _musicSlider;
        }

        return null;
    }

    private bool IsPointerOverSlider(Slider slider, Vector2 pointerPosition)
    {
        if (slider == null || !slider.gameObject.activeInHierarchy || !slider.interactable)
        {
            return false;
        }

        RectTransform rect = slider.transform as RectTransform;
        return IsPointerOverRect(rect, pointerPosition);
    }

    private void SetSliderValueFromPointer(Slider slider, Vector2 pointerPosition)
    {
        RectTransform rect = slider.transform as RectTransform;
        if (rect == null || rect.rect.width <= 0f)
        {
            return;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, pointerPosition, GetEventCamera(rect), out Vector2 localPoint))
        {
            return;
        }

        float normalized = Mathf.Clamp01((localPoint.x - rect.rect.xMin) / rect.rect.width);
        slider.value = Mathf.Lerp(slider.minValue, slider.maxValue, normalized);
    }

    private static Camera GetEventCamera(RectTransform rect)
    {
        Canvas canvas = rect != null ? rect.GetComponentInParent<Canvas>() : null;
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            return null;
        }

        return canvas.worldCamera;
    }

    private static bool IsPointerOverRect(RectTransform rect, Vector2 pointerPosition)
    {
        return rect != null &&
               rect.gameObject.activeInHierarchy &&
               RectTransformUtility.RectangleContainsScreenPoint(rect, pointerPosition, GetEventCamera(rect));
    }

    public static void RegisterMusicSource(AudioSource source)
    {
        if (source == null)
        {
            return;
        }

        MusicSourceIds.Add(source.GetInstanceID());
        source.volume = Mathf.Clamp01(GetMusicVolume());
    }

    public static AudioSource PlaySoundClip(AudioClip clip, Vector3 position)
    {
        if (clip == null)
        {
            return null;
        }

        GameObject soundObject = new GameObject(SoundSourceMarker);
        soundObject.transform.position = position;
        AudioSource source = soundObject.AddComponent<AudioSource>();
        SoundSourceIds.Add(source.GetInstanceID());
        source.clip = clip;
        source.spatialBlend = 0f;
        source.volume = Mathf.Clamp01(GetSoundVolume());
        source.Play();
        Destroy(soundObject, clip.length + 0.1f);
        return source;
    }

    public static float GetSoundVolume()
    {
        return PlayerPrefs.GetFloat(SoundVolumeKey, 0.78f);
    }

    public static float GetMusicVolume()
    {
        return PlayerPrefs.GetFloat(MusicVolumeKey, 0.34f);
    }

    private static void ApplyAudioVolumes(float soundVolume, float musicVolume)
    {
        AudioSource[] sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (AudioSource source in sources)
        {
            if (source == null)
            {
                continue;
            }

            if (IsMusicSource(source))
            {
                source.volume = musicVolume;
            }
            else if (IsSoundSource(source))
            {
                source.volume = soundVolume;
            }
        }
    }

    private static bool IsSoundSource(AudioSource source)
    {
        if (source == null)
        {
            return false;
        }

        if (SoundSourceIds.Contains(source.GetInstanceID()))
        {
            return true;
        }

        string objectName = source.gameObject != null ? source.gameObject.name : string.Empty;
        return objectName.Contains(SoundSourceMarker);
    }

    private static bool IsMusicSource(AudioSource source)
    {
        if (source == null)
        {
            return false;
        }

        if (MusicSourceIds.Contains(source.GetInstanceID()) || source.loop)
        {
            return true;
        }

        string sourceName = source.name != null ? source.name.ToLowerInvariant() : string.Empty;
        string objectName = source.gameObject != null ? source.gameObject.name.ToLowerInvariant() : string.Empty;
        string clipName = source.clip != null ? source.clip.name.ToLowerInvariant() : string.Empty;
        string combined = sourceName + " " + objectName + " " + clipName;

        if (source.playOnAwake && source.GetComponent<Camera>() != null)
        {
            return true;
        }

        return combined.Contains("music")
            || combined.Contains("bgm")
            || combined.Contains("theme")
            || combined.Contains("ost")
            || combined.Contains("background")
            || combined.Contains("ambient");
    }

    private void ToggleLanguageDropdown()
    {
        if (_languageDropdownPanel != null)
        {
            _languageDropdownPanel.gameObject.SetActive(!_languageDropdownPanel.gameObject.activeSelf);
            _languageDropdownPanel.SetAsLastSibling();
            Apply();
        }
    }

    private void SelectLanguage(string language)
    {
        GameLocalization.SetLanguage(language);
        if (_languageDropdownPanel != null)
        {
            _languageDropdownPanel.gameObject.SetActive(false);
        }

        UpdateLocalizedLabels();
    }

    private void HandleLanguageChanged()
    {
        UpdateLocalizedLabels();
        Apply();
    }

    private void UpdateLocalizedLabels()
    {
        SetLabelText(_titleText, _mainMenuMode ? TextSettings : TextPause);
        SetLabelText(_continueLabel, TextContinue);
        SetLabelText(_soundLabel, TextSound);
        SetLabelText(_musicLabel, TextMusic);
        SetLabelText(_languageLabel, TextLanguage);
        SetLabelText(_mainMenuLabel, TextMainMenu);
        if (_russianOptionLabel != null)
        {
            _russianOptionLabel.text = TextRussian;
        }

        if (_englishOptionLabel != null)
        {
            _englishOptionLabel.text = "English";
        }

        if (_germanOptionLabel != null)
        {
            _germanOptionLabel.text = "Deutsch";
        }

        if (_languageValue != null)
        {
            _languageValue.text = GameLocalization.IsGerman
                ? "Deutsch"
                : GameLocalization.IsEnglish ? "English" : TextRussian;
        }
    }

    private void ConfigureMainMenuSettingsButton()
    {
        if (!_mainMenuMode || _root == null)
        {
            return;
        }

        Button button = _mainMenuSettingsButton != null
            ? _mainMenuSettingsButton
            : FindDescendant(_root, "Setting")?.GetComponent<Button>() ??
              FindDescendant(_root, "Settings")?.GetComponent<Button>() ??
              FindDescendant(_root, "Setings")?.GetComponent<Button>();

        if (button == null)
        {
            return;
        }

        if (_mainMenuSettingsButton == button)
        {
            return;
        }

        _mainMenuSettingsButton = button;
        _mainMenuSettingsButton.onClick.AddListener(OpenMainMenuSettings);
    }

    private void OpenMainMenuSettings()
    {
        EnsureBuilt();
        ApplyValues();
        if (_menuRoot != null)
        {
            _menuRoot.gameObject.SetActive(true);
            _menuRoot.SetAsLastSibling();
        }

        Apply();
    }

    private void CloseMainMenuSettings()
    {
        if (_languageDropdownPanel != null)
        {
            _languageDropdownPanel.gameObject.SetActive(false);
        }

        if (_menuRoot != null)
        {
            _menuRoot.gameObject.SetActive(false);
        }

        _draggedSlider = null;
    }

    private static void SetLabelText(TMP_Text label, string key)
    {
        if (label != null)
        {
            label.text = GameLocalization.T(key);
        }
    }

    private void HideLegacyPauseChildren()
    {
        if (_root == null || _menuRoot == null)
        {
            return;
        }

        for (int i = 0; i < _root.childCount; i++)
        {
            Transform child = _root.GetChild(i);
            if (child != _menuRoot)
            {
                child.gameObject.SetActive(false);
            }
        }

        _menuRoot.gameObject.SetActive(true);
        _menuRoot.SetAsLastSibling();
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.color = color;
        image.preserveAspect = false;
        image.sprite = GetRoundedSprite();
        image.type = Image.Type.Sliced;
        return image;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj.GetComponent<RectTransform>();
    }

    private static TMP_Text CreateLabel(string text, Transform parent, TextAlignmentOptions alignment, bool title)
    {
        GameObject obj = new GameObject(text, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI label = obj.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.color = Color.white;
        label.alignment = alignment;
        label.enableAutoSizing = true;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.font = title ? ResolveTitleFont(label.font) : ResolveLabelFont(label.font);
        return label;
    }

    private static void StretchToParent(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.localScale = Vector3.one;
    }

    private static void Place(RectTransform rect, Vector2 size, Vector2 position)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        rect.localScale = Vector3.one;
    }

    private static void StretchSliderArea(RectTransform rect, float height)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, height);
        rect.localScale = Vector3.one;
    }

    private static void ConfigureSliderFill(RectTransform rect)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    private static void ConfigureSliderHandle(RectTransform handle, float size)
    {
        if (handle == null)
        {
            return;
        }

        handle.pivot = new Vector2(0.5f, 0.5f);
        handle.sizeDelta = new Vector2(size, size);
        handle.localScale = Vector3.one;
        TMP_Text handleText = handle.GetComponent<TMP_Text>();
        if (handleText != null)
        {
            handleText.raycastTarget = true;
        }
    }

    private static void ConfigureSliderHandleImage(Image handle)
    {
        if (handle == null)
        {
            return;
        }

        Sprite star = GetSliderHandleSprite();
        if (star != null)
        {
            handle.sprite = star;
        }

        handle.type = Image.Type.Simple;
        handle.preserveAspect = true;
        handle.color = Color.white;
    }

    private static Sprite GetSliderHandleSprite()
    {
        if (_sliderHandleSprite != null)
        {
            return _sliderHandleSprite;
        }

        _sliderHandleSprite = GameResourceLoader.LoadSprite(SliderHandleSpritePath);
        return _sliderHandleSprite;
    }

    private static void ConfigureSliderHandleText(TMP_Text handleText, float rowHeight)
    {
        if (handleText == null)
        {
            return;
        }

        handleText.enableAutoSizing = false;
        handleText.fontSize = Mathf.Clamp(rowHeight * 0.46f, 18f, 34f);
        handleText.alignment = TextAlignmentOptions.Center;
        handleText.textWrappingMode = TextWrappingModes.NoWrap;
        handleText.overflowMode = TextOverflowModes.Overflow;
        handleText.margin = Vector4.zero;
        handleText.raycastTarget = true;
    }

    private static void ConfigureText(TMP_Text label, float height, bool title)
    {
        if (label == null)
        {
            return;
        }

        label.enableAutoSizing = true;
        label.fontSizeMin = title ? 20f : 10f;
        label.fontSizeMax = Mathf.Max(label.fontSizeMin, height * (title ? 0.72f : 0.42f));
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.margin = Vector4.zero;
    }

    private static Sprite GetRoundedSprite()
    {
        if (_roundedSprite != null)
        {
            return _roundedSprite;
        }

        const int size = 64;
        const int radius = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "GeneratedRoundedPauseUISprite",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Color clear = new Color(1f, 1f, 1f, 0f);
        Color white = Color.white;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool inside = IsInsideRoundedRect(x, y, size, radius);
                texture.SetPixel(x, y, inside ? white : clear);
            }
        }

        texture.Apply();
        _roundedSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        return _roundedSprite;
    }

    private static bool IsInsideRoundedRect(int x, int y, int size, int radius)
    {
        int max = size - 1;
        int cx = x < radius ? radius : x > max - radius ? max - radius : x;
        int cy = y < radius ? radius : y > max - radius ? max - radius : y;
        int dx = x - cx;
        int dy = y - cy;
        return dx * dx + dy * dy <= radius * radius;
    }

    private Vector2 GetRootSize()
    {
        if (_root == null)
        {
            _root = transform as RectTransform;
        }

        if (_root == null)
        {
            return Vector2.zero;
        }

        Vector2 size = _root.rect.size;
        if (size.x <= 1f || size.y <= 1f)
        {
            return new Vector2(Mathf.Max(1f, Screen.width), Mathf.Max(1f, Screen.height));
        }

        return size;
    }

    private static TMP_FontAsset ResolveTitleFont(TMP_FontAsset fallback)
    {
        if (_titleFont != null)
        {
            return _titleFont;
        }

        Font sourceFont = GameResourceLoader.LoadFont("Fonts & Materials/Comorant/CormorantSC-Regular");
        if (sourceFont != null)
        {
            _titleFont = TMP_FontAsset.CreateFontAsset(sourceFont);
            _titleFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        }

        return _titleFont != null ? _titleFont : fallback;
    }

    private static TMP_FontAsset ResolveLabelFont(TMP_FontAsset fallback)
    {
        if (_labelFont != null)
        {
            return _labelFont;
        }

        _labelFont = GameResourceLoader.LoadTmpFont("Fonts & Materials/Comorant/Montserrat-Regular SDF");
        return _labelFont != null ? _labelFont : fallback;
    }

    private static RectTransform FindDescendant(RectTransform root, string name)
    {
        if (root == null)
        {
            return null;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            RectTransform child = root.GetChild(i) as RectTransform;
            if (child == null)
            {
                continue;
            }

            if (child.name == name)
            {
                return child;
            }

            RectTransform nested = FindDescendant(child, name);
            if (nested != null)
            {
                return nested;
            }
        }

        return null;
    }
}
