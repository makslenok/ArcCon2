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
    private bool _settingsSelected;
    private Rect _availableArea;
    private RectTransform _panelOutline;
    private RectTransform _tabsRoot;
    private RectTransform _gameContent;
    private RectTransform _statGrid;
    private RectTransform _actionsRoot;
    private RectTransform _settingsReadingButton;
    private RectTransform _mainMenuCloseButton;
    private RectTransform _continueButton;
    private RectTransform _saveButton;
    private RectTransform _loadButton;
    private RectTransform _mainMenuButton;
    private TMP_Text _gameTabLabel;
    private TMP_Text _settingsTabLabel;
    private TMP_Text _statsHeading;
    private TMP_Text _saveLabel;
    private TMP_Text _loadLabel;
    private TMP_Text _settingsReadingLabel;
    private TMP_Text _mainMenuCloseLabel;
    private readonly RectTransform[] _statCards = new RectTransform[4];
    private readonly TMP_Text[] _statNames = new TMP_Text[4];
    private readonly TMP_Text[] _statValues = new TMP_Text[4];
    private readonly TMP_Text[] _statHints = new TMP_Text[4];
    private readonly RectTransform[] _tools = new RectTransform[4];
    private readonly TMP_Text[] _toolLabels = new TMP_Text[4];
    private readonly TMP_Text[] _toolHints = new TMP_Text[4];

    private static readonly Color Gold = new Color(0.94f, 0.77f, 0.46f, 1f);
    private static readonly Color MutedText = new Color(0.7f, 0.69f, 0.82f, 1f);
    private static readonly Color Surface = new Color(0.105f, 0.10f, 0.21f, 0.98f);
    private static readonly Color Violet = new Color(0.30f, 0.16f, 0.44f, 1f);

    public bool IsGameTabSelected => !_settingsSelected;
    public bool IsMainMenuSettingsOpen => _mainMenuMode && _menuRoot != null && _menuRoot.gameObject.activeInHierarchy;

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
        if (_mainMenuMode && _menuRoot != null && _menuRoot.gameObject.activeInHierarchy &&
            Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseMainMenuSettings();
            return;
        }

        if (HandleOutsidePointerClose())
        {
            return;
        }

        HandleSliderPointerInput();
    }

    private void EnsureBuilt()
    {
        if (_root == null) _root = transform as RectTransform;
        if (_root == null || _menuRoot != null) return;

        GameObject menuObject = new GameObject(UnifiedRootName, typeof(RectTransform), typeof(Image));
        _menuRoot = menuObject.GetComponent<RectTransform>();
        _menuRoot.SetParent(_root, false);
        StretchToParent(_menuRoot);
        Image blocker = menuObject.GetComponent<Image>();
        blocker.color = new Color(0.025f, 0.018f, 0.05f, 0.65f);
        blocker.raycastTarget = true;

        _panelOutline = CreateImage("PanelOutline", _menuRoot, new Color(0.54f, 0.39f, 0.24f, 0.88f)).rectTransform;
        _panelOutline.GetComponent<Image>().raycastTarget = false;
        _panel = CreateImage("PausePanel", _menuRoot, new Color(0.068f, 0.05f, 0.13f, 0.985f)).rectTransform;
        Image titlePlate = CreateImage("PauseTitlePlate", _menuRoot, new Color(0.13f, 0.075f, 0.23f, 1f));
        titlePlate.raycastTarget = false;
        _titleText = CreateLabel(_mainMenuMode ? TextSettings : TextPause, titlePlate.rectTransform, TextAlignmentOptions.Center, true);
        _titleText.color = Gold;

        _rows = new RectTransform[3];
        _rows[0] = CreateSliderRow("SoundRow", TextSound, out _soundSlider, OnSoundChanged, out _soundLabel);
        _rows[1] = CreateSliderRow("MusicRow", TextMusic, out _musicSlider, OnMusicChanged, out _musicLabel);
        _rows[2] = CreateLanguageRow();
        if (_mainMenuMode)
        {
            _mainMenuCloseButton = CreateButtonRow("SettingsCloseButton", "", CloseMainMenuSettings, out _mainMenuCloseLabel);
        }
        else
        {
            BuildGameContent();
            _tabsRoot = CreateRect("PauseTabs", _menuRoot);
            CreateTab("GameTabButton", _tabsRoot, ShowGameTab, out _gameTabLabel);
            CreateTab("SettingsTabButton", _tabsRoot, ShowSettingsTab, out _settingsTabLabel);
            _settingsReadingButton = CreateButtonRow("SettingsReadingButton", "", () => _reader.OpenReadingSettingsFromPause(), out _settingsReadingLabel);
        }
        UpdateLocalizedLabels();
        ApplySelectedTab();
    }

    private void BuildGameContent()
    {
        _gameContent = CreateRect("GameContent", _menuRoot);
        _statGrid = CreateRect("StatCards", _gameContent);
        _statsHeading = CreateLabel("", _gameContent, TextAlignmentOptions.MidlineLeft, false);
        _statsHeading.name = "StatsHeading";
        _statsHeading.color = MutedText;
        Color[] accents =
        {
            new Color(0.81f, 0.58f, 0.78f, 1f), new Color(0.49f, 0.70f, 0.83f, 1f),
            new Color(0.89f, 0.57f, 0.45f, 1f), Gold
        };
        for (int i = 0; i < 4; i++)
        {
            _statCards[i] = CreateImage("StatCard" + i, _statGrid, Surface).rectTransform;
            _statCards[i].GetComponent<Image>().raycastTarget = false;
            RectTransform accent = CreateImage("Accent", _statCards[i], accents[i]).rectTransform;
            accent.GetComponent<Image>().raycastTarget = false;
            _statNames[i] = CreateLabel("", _statCards[i], TextAlignmentOptions.MidlineLeft, false);
            _statNames[i].name = "StatName" + i;
            _statValues[i] = CreateLabel("0", _statCards[i], TextAlignmentOptions.Center, false);
            _statValues[i].name = "StatValue" + i;
            _statValues[i].color = accents[i];
            _statValues[i].fontStyle = FontStyles.Bold;
            _statHints[i] = CreateLabel("", _statCards[i], TextAlignmentOptions.MidlineLeft, false);
            _statHints[i].name = "StatHint" + i;
            _statHints[i].color = MutedText;
        }

        _actionsRoot = CreateRect("GameActions", _gameContent);
        _continueButton = CreateButtonRow("ContinueRow", TextContinue, ContinueGame, out _continueLabel);
        _continueButton.SetParent(_actionsRoot, false);
        _continueButton.GetComponent<Image>().color = Violet;
        _continueLabel.color = Gold;
        _continueLabel.fontStyle = FontStyles.Bold;
        UnityEngine.Events.UnityAction[] actions =
        {
            () => _reader.OpenJournalFromPause(), () => _reader.OpenHistoryFromPause(),
            () => { _reader.ToggleAutoReadingFromPause(); RefreshGameState(); }, () => _reader.OpenReadingSettingsFromPause()
        };
        string[] names = { "JournalButton", "HistoryButton", "AutoButton", "ReadingButton" };
        for (int i = 0; i < 4; i++)
        {
            _tools[i] = CreateButtonRow(names[i], "", actions[i], out _toolLabels[i]);
            _tools[i].SetParent(_actionsRoot, false);
            _toolHints[i] = CreateLabel("", _tools[i], TextAlignmentOptions.MidlineLeft, false);
            _toolHints[i].name = "ActionHint";
            _toolHints[i].color = MutedText;
        }
        _saveButton = CreateButtonRow("SaveButton", "", () => _reader.OpenSaveMenu(), out _saveLabel);
        _loadButton = CreateButtonRow("LoadButton", "", () => _reader.OpenLoadMenu(), out _loadLabel);
        _mainMenuButton = CreateButtonRow("MainMenuRow", TextMainMenu, GoToMainMenu, out _mainMenuLabel);
        _saveButton.SetParent(_actionsRoot, false);
        _loadButton.SetParent(_actionsRoot, false);
        _mainMenuButton.SetParent(_actionsRoot, false);
        _mainMenuButton.GetComponent<Image>().color = new Color(0.12f, 0.085f, 0.18f, 1f);
        RefreshGameState();
    }

    private void CreateTab(string name, Transform parent, UnityEngine.Events.UnityAction action, out TMP_Text label)
    {
        RectTransform tab = CreateImage(name, parent, Surface).rectTransform;
        Button button = tab.gameObject.AddComponent<Button>();
        button.targetGraphic = tab.GetComponent<Image>();
        button.onClick.AddListener(action);
        StyleButton(button);
        label = CreateLabel("", tab, TextAlignmentOptions.Center, false);
        RectTransform indicator = CreateImage("ActiveIndicator", tab, Gold).rectTransform;
        indicator.GetComponent<Image>().raycastTarget = false;
    }

    public void ShowGameTab()
    {
        _settingsSelected = false;
        ApplySelectedTab();
        RefreshGameState();
        Apply();
    }

    public void ShowSettingsTab()
    {
        _settingsSelected = true;
        ApplySelectedTab();
        Apply();
    }

    private void ApplySelectedTab()
    {
        if (_gameContent != null) _gameContent.gameObject.SetActive(!_settingsSelected);
        if (_rows != null)
            foreach (RectTransform row in _rows) if (row != null) row.gameObject.SetActive(_mainMenuMode || _settingsSelected);
        if (_settingsReadingButton != null) _settingsReadingButton.gameObject.SetActive(_settingsSelected);
        if (_languageDropdownPanel != null) _languageDropdownPanel.gameObject.SetActive(false);
        if (_gameTabLabel != null) StyleTab(_gameTabLabel, !_settingsSelected);
        if (_settingsTabLabel != null) StyleTab(_settingsTabLabel, _settingsSelected);
        _draggedSlider = null;
    }

    private static void StyleTab(TMP_Text label, bool selected)
    {
        label.color = selected ? Gold : MutedText;
        label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
        label.transform.parent.GetComponent<Image>().color = selected ? Violet : Surface;
        label.transform.parent.Find("ActiveIndicator").gameObject.SetActive(selected);
    }

    public void RefreshGameState()
    {
        if (_reader == null || _mainMenuMode) return;
        int[] values = _reader.GetPauseStatValues();
        for (int i = 0; i < 4; i++)
            if (_statValues[i] != null) _statValues[i].text = values != null && values.Length > i ? values[i].ToString() : "0";
        if (_toolLabels[2] != null)
        {
            _toolLabels[2].text = _reader.AutoReadingEnabled
                ? L("Авто: вкл", "Auto: on", "Auto: an") : L("Авто: выкл", "Auto: off", "Auto: aus");
            _toolLabels[2].color = _reader.AutoReadingEnabled ? Gold : Color.white;
        }
    }

    private static string L(string ru, string en, string de) => GameOverlayUI.Localize(ru, en, de);

    private static void StyleButton(Button button)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.1f, 1.15f, 1f);
        colors.pressedColor = new Color(0.77f, 0.68f, 0.9f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.1f;
        button.colors = colors;
    }
    private RectTransform CreateButtonRow(string name, string label, UnityEngine.Events.UnityAction action, out TMP_Text labelText)
    {
        Image image = CreateImage(name, _menuRoot, Surface);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        StyleButton(button);
        labelText = CreateLabel(label, image.rectTransform, TextAlignmentOptions.MidlineLeft, false);
        return image.rectTransform;
    }

    private RectTransform CreateSliderRow(string name, string label, out Slider slider, UnityEngine.Events.UnityAction<float> action, out TMP_Text labelText)
    {
        Image image = CreateImage(name, _menuRoot, Surface);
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
        Image fill = CreateImage("Fill", fillArea, new Color(0.84f, 0.66f, 0.40f, 0.95f));
        RectTransform handleArea = CreateRect("HandleSlideArea", sliderRect);
        Image handle = CreateImage("Handle", handleArea, Gold);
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
        Image image = CreateImage("LanguageRow", _menuRoot, Surface);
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
        if (_menuRoot == null || !_menuRoot.gameObject.activeInHierarchy) return;
        _availableArea = GetAvailableArea();
        float unit = Mathf.Max(0.5f, Mathf.Min(_availableArea.width, _availableArea.height) / 720f);
        bool wide = !_mainMenuMode && _availableArea.width >= _availableArea.height * 0.96f;
        float panelWidth = Mathf.Min(_availableArea.width * 0.94f, (wide ? 1180f : 640f) * unit);
        float panelHeight = Mathf.Min(_availableArea.height * 0.92f, (_mainMenuMode ? 520f : wide ? 650f : 980f) * unit);
        Vector2 center = _availableArea.center;
        float padding = 20f * unit;
        float titleHeight = 62f * unit;
        float tabHeight = 52f * unit;
        float gap = 14f * unit;
        float bodyWidth = panelWidth - padding * 2f;

        Place(_panelOutline, new Vector2(panelWidth + 4f * unit, panelHeight + 4f * unit), center);
        Place(_panel, new Vector2(panelWidth, panelHeight), center);
        RectTransform plate = _titleText.transform.parent as RectTransform;
        Place(plate, new Vector2(bodyWidth, titleHeight), center + new Vector2(0f, panelHeight * 0.5f - padding - titleHeight * 0.5f));
        StretchToParent(_titleText.rectTransform);
        ConfigureMenuText(_titleText, 42f * unit, 28f * unit, false);
        _titleText.font = ResolveTitleFont(_titleText.font);

        float bodyTop = panelHeight * 0.5f - padding - titleHeight - gap;
        float bodyBottom = -panelHeight * 0.5f + padding;
        if (_tabsRoot != null)
        {
            Place(_tabsRoot, new Vector2(bodyWidth, tabHeight), center + new Vector2(0f, bodyTop - tabHeight * 0.5f));
            LayoutTab(_gameTabLabel, bodyWidth, tabHeight, unit, true);
            LayoutTab(_settingsTabLabel, bodyWidth, tabHeight, unit, false);
            bodyTop -= tabHeight + gap;
        }
        float bodyHeight = Mathf.Max(1f, bodyTop - bodyBottom);
        Vector2 bodyCenter = center + new Vector2(0f, (bodyTop + bodyBottom) * 0.5f);
        if (_gameContent != null)
        {
            Place(_gameContent, new Vector2(bodyWidth, bodyHeight), bodyCenter);
            LayoutGameContent(bodyWidth, bodyHeight, unit, wide);
        }
        LayoutSettings(bodyWidth, bodyHeight, bodyCenter, unit);
        if (_mainMenuCloseButton != null)
        {
            float closeHeight = 58f * unit;
            Place(_mainMenuCloseButton, new Vector2(bodyWidth, closeHeight), center + new Vector2(0f, bodyBottom + closeHeight * 0.5f));
            LayoutActionLabel(_mainMenuCloseLabel, closeHeight, unit, false);
        }
    }

    private Rect GetAvailableArea()
    {
        Rect area = _menuRoot.rect;
        Canvas canvas = _menuRoot.GetComponentInParent<Canvas>();
        RectTransform canvasRect = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
        if (canvasRect == null) return area;
        Rect safe = Screen.safeArea;
        float screenWidth = Mathf.Max(1, Screen.width);
        float screenHeight = Mathf.Max(1, Screen.height);
        Rect canvasArea = canvasRect.rect;
        Vector3 safeMin = canvasRect.TransformPoint(new Vector2(
            canvasArea.xMin + canvasArea.width * (safe.xMin / screenWidth),
            canvasArea.yMin + canvasArea.height * (safe.yMin / screenHeight)));
        Vector3 safeMax = canvasRect.TransformPoint(new Vector2(
            canvasArea.xMin + canvasArea.width * (safe.xMax / screenWidth),
            canvasArea.yMin + canvasArea.height * (safe.yMax / screenHeight)));
        Vector3 min = _menuRoot.InverseTransformPoint(safeMin);
        Vector3 max = _menuRoot.InverseTransformPoint(safeMax);
        float left = Mathf.Max(area.xMin, Mathf.Min(min.x, max.x));
        float right = Mathf.Min(area.xMax, Mathf.Max(min.x, max.x));
        float bottom = Mathf.Max(area.yMin, Mathf.Min(min.y, max.y));
        float top = Mathf.Min(area.yMax, Mathf.Max(min.y, max.y));
        if (right > left + 1f && top > bottom + 1f) area = Rect.MinMaxRect(left, bottom, right, top);
        return area;
    }
    private void LayoutTab(TMP_Text label, float width, float height, float unit, bool left)
    {
        float halfWidth = (width - 10f * unit) * 0.5f;
        RectTransform rect = label.transform.parent as RectTransform;
        Place(rect, new Vector2(halfWidth, height), new Vector2((left ? -1f : 1f) * (width - halfWidth) * 0.5f, 0f));
        StretchToParent(label.rectTransform);
        ConfigureMenuText(label, 28f * unit, 20f * unit, false);
        RectTransform indicator = rect.Find("ActiveIndicator") as RectTransform;
        Place(indicator, new Vector2(halfWidth * 0.55f, 3f * unit), new Vector2(0f, -height * 0.5f + 5f * unit));
    }

    private void LayoutGameContent(float width, float height, float unit, bool wide)
    {
        float textGrowth = Mathf.Max(1f, ReadingPreferences.TextScale);
        float gap = 12f;
        float statHeight = 118f * textGrowth;
        float toolHeight = 78f * textGrowth;
        float actionHeight = 62f * textGrowth;
        float headingHeight = 28f * textGrowth;
        float actionsHeight = actionHeight * 3f + toolHeight * 2f + gap * 4f;
        float statsHeight = statHeight * 2f + gap;
        float desiredHeight = wide ? Mathf.Max(actionsHeight, statsHeight + headingHeight + gap) :
            headingHeight + gap + statsHeight + 18f + actionsHeight;
        float fitUnit = Mathf.Min(unit, height / desiredHeight);
        gap *= fitUnit;
        statHeight *= fitUnit;
        toolHeight *= fitUnit;
        actionHeight *= fitUnit;
        headingHeight *= fitUnit;
        actionsHeight = actionHeight * 3f + toolHeight * 2f + gap * 4f;
        statsHeight = statHeight * 2f + gap;

        float actionsWidth = wide ? width * 0.52f : width;
        float statsWidth = wide ? width * 0.44f : width;
        Vector2 statsPosition;
        Vector2 actionsPosition;
        Vector2 headingPosition;
        if (wide)
        {
            float statsX = -width * 0.5f + statsWidth * 0.5f;
            float actionsX = width * 0.5f - actionsWidth * 0.5f;
            statsPosition = new Vector2(statsX, -headingHeight * 0.5f - gap * 0.5f);
            headingPosition = new Vector2(statsX, statsHeight * 0.5f + gap * 0.5f);
            actionsPosition = new Vector2(actionsX, 0f);
        }
        else
        {
            float total = headingHeight + gap + statsHeight + 18f * fitUnit + actionsHeight;
            float top = total * 0.5f;
            headingPosition = new Vector2(0f, top - headingHeight * 0.5f);
            statsPosition = new Vector2(0f, top - headingHeight - gap - statsHeight * 0.5f);
            actionsPosition = new Vector2(0f, -total * 0.5f + actionsHeight * 0.5f);
        }
        Place(_statsHeading.rectTransform, new Vector2(statsWidth, headingHeight), headingPosition);
        ConfigureMenuText(_statsHeading, 22f * fitUnit, 17f * fitUnit, false);
        Place(_statGrid, new Vector2(statsWidth, statsHeight), statsPosition);
        LayoutStatCards(statsWidth, statHeight, gap, fitUnit);
        Place(_actionsRoot, new Vector2(actionsWidth, actionsHeight), actionsPosition);

        float y = actionsHeight * 0.5f;
        Place(_continueButton, new Vector2(actionsWidth, actionHeight), new Vector2(0f, y - actionHeight * 0.5f));
        LayoutActionLabel(_continueLabel, actionHeight, fitUnit, true);
        y -= actionHeight + gap;
        float halfWidth = (actionsWidth - gap) * 0.5f;
        for (int i = 0; i < 4; i++)
        {
            int row = i / 2;
            float x = (i % 2 == 0 ? -1f : 1f) * (halfWidth + gap) * 0.5f;
            Place(_tools[i], new Vector2(halfWidth, toolHeight), new Vector2(x, y - row * (toolHeight + gap) - toolHeight * 0.5f));
            Place(_toolLabels[i].rectTransform, new Vector2(halfWidth - 28f * fitUnit, toolHeight * 0.42f), new Vector2(0f, toolHeight * 0.18f));
            ConfigureMenuText(_toolLabels[i], 27f * fitUnit, 20f * fitUnit, true);
            Place(_toolHints[i].rectTransform, new Vector2(halfWidth - 28f * fitUnit, toolHeight * 0.44f), new Vector2(0f, -toolHeight * 0.23f));
            ConfigureMenuText(_toolHints[i], 16.5f * fitUnit, 13f * fitUnit, true);
        }
        y -= toolHeight * 2f + gap * 2f;
        Place(_saveButton, new Vector2(halfWidth, actionHeight), new Vector2(-(halfWidth + gap) * 0.5f, y - actionHeight * 0.5f));
        Place(_loadButton, new Vector2(halfWidth, actionHeight), new Vector2((halfWidth + gap) * 0.5f, y - actionHeight * 0.5f));
        LayoutActionLabel(_saveLabel, actionHeight, fitUnit, false);
        LayoutActionLabel(_loadLabel, actionHeight, fitUnit, false);
        y -= actionHeight + gap;
        Place(_mainMenuButton, new Vector2(actionsWidth, actionHeight), new Vector2(0f, y - actionHeight * 0.5f));
        LayoutActionLabel(_mainMenuLabel, actionHeight, fitUnit, false);
    }

    private void LayoutStatCards(float width, float height, float gap, float unit)
    {
        float cardWidth = (width - gap) * 0.5f;
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0 ? -1f : 1f) * (cardWidth + gap) * 0.5f;
            float y = (i / 2 == 0 ? 1f : -1f) * (height + gap) * 0.5f;
            Place(_statCards[i], new Vector2(cardWidth, height), new Vector2(x, y));
            RectTransform accent = _statCards[i].Find("Accent") as RectTransform;
            Place(accent, new Vector2(3f * unit, height * 0.65f), new Vector2(-cardWidth * 0.5f + 8f * unit, 0f));
            float titleWidth = cardWidth * 0.7f - 24f * unit;
            Place(_statNames[i].rectTransform, new Vector2(titleWidth, height * 0.35f), new Vector2(-cardWidth * 0.5f + 19f * unit + titleWidth * 0.5f, height * 0.23f));
            ConfigureMenuText(_statNames[i], 25f * unit, 17f * unit, true);
            Place(_statValues[i].rectTransform, new Vector2(cardWidth * 0.27f, height * 0.65f), new Vector2(cardWidth * 0.32f, height * 0.12f));
            ConfigureMenuText(_statValues[i], 48f * unit, 30f * unit, false);
            Place(_statHints[i].rectTransform, new Vector2(cardWidth - 38f * unit, height * 0.36f), new Vector2(0f, -height * 0.27f));
            ConfigureMenuText(_statHints[i], 17f * unit, 13f * unit, true);
        }
    }

    private void LayoutSettings(float width, float height, Vector2 center, float unit)
    {
        int count = _mainMenuMode ? 3 : 4;
        float gap = 14f * unit;
        float rowHeight = 84f * unit * Mathf.Max(1f, ReadingPreferences.TextScale);
        float closeSpace = _mainMenuMode ? 76f * unit : 0f;
        rowHeight = Mathf.Min(rowHeight, (height - closeSpace - gap * (count - 1)) / count);
        float rowWidth = Mathf.Min(width, 730f * unit);
        float total = rowHeight * count + gap * (count - 1);
        float top = total * 0.5f + (_mainMenuMode ? closeSpace * 0.5f : 0f);
        for (int i = 0; i < 3; i++)
        {
            Place(_rows[i], new Vector2(rowWidth, rowHeight), center + new Vector2(0f, top - i * (rowHeight + gap) - rowHeight * 0.5f));
            LayoutRow(_rows[i], rowHeight);
        }
        if (_settingsReadingButton != null)
        {
            Place(_settingsReadingButton, new Vector2(rowWidth, rowHeight), center + new Vector2(0f, top - 3f * (rowHeight + gap) - rowHeight * 0.5f));
            LayoutActionLabel(_settingsReadingLabel, rowHeight, unit, false);
        }
    }

    private static void LayoutActionLabel(TMP_Text label, float height, float unit, bool primary)
    {
        StretchToParent(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(18f * unit, 6f * unit);
        label.rectTransform.offsetMax = new Vector2(-18f * unit, -6f * unit);
        label.alignment = TextAlignmentOptions.Center;
        ConfigureMenuText(label, (primary ? 30f : 27f) * unit, 19f * unit, true);
    }

    private static void ConfigureMenuText(TMP_Text label, float size, float minimum, bool wrap)
    {
        if (label == null) return;
        label.enableAutoSizing = true;
        label.fontSizeMin = minimum;
        label.fontSizeMax = Mathf.Max(minimum, size * ReadingPreferences.TextScale);
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.margin = Vector4.zero;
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

        Vector3 rowBottomWorld = row.TransformPoint(new Vector2(0f, row.rect.yMin));
        Vector3 rowBottomLocal = _menuRoot.InverseTransformPoint(rowBottomWorld);
        Vector2 rowBottomCenter = new Vector2(rowBottomLocal.x, rowBottomLocal.y);
        Vector2 panelSize = new Vector2(row.rect.width * 0.52f, rowHeight * 2.72f);
        float dropdownY = rowBottomCenter.y - panelSize.y * 0.5f - 6f;
        if (dropdownY - panelSize.y * 0.5f < _availableArea.yMin + 12f)
            dropdownY = rowBottomCenter.y + rowHeight + panelSize.y * 0.5f + 6f;
        dropdownY = Mathf.Clamp(dropdownY, _availableArea.yMin + panelSize.y * 0.5f + 8f, _availableArea.yMax - panelSize.y * 0.5f - 8f);
        Place(_languageDropdownPanel, panelSize, new Vector2(rowBottomCenter.x + row.rect.width * 0.15f, dropdownY));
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
        if (_russianOptionLabel != null) _russianOptionLabel.text = TextRussian;
        if (_englishOptionLabel != null) _englishOptionLabel.text = "English";
        if (_germanOptionLabel != null) _germanOptionLabel.text = "Deutsch";
        if (_languageValue != null)
            _languageValue.text = GameLocalization.IsGerman ? "Deutsch" : GameLocalization.IsEnglish ? "English" : TextRussian;
        if (_mainMenuCloseLabel != null) _mainMenuCloseLabel.text = L("Закрыть", "Close", "Schließen");
        if (_gameTabLabel != null) _gameTabLabel.text = L("Игра", "Game", "Spiel");
        if (_settingsTabLabel != null) _settingsTabLabel.text = L("Настройки", "Settings", "Einstellungen");
        if (_statsHeading != null) _statsHeading.text = L("Характер Марка", "Mark's approach", "Marks Vorgehen");
        if (_saveLabel != null) _saveLabel.text = L("Сохранить", "Save", "Speichern");
        if (_loadLabel != null) _loadLabel.text = L("Загрузить", "Load", "Laden");
        if (_settingsReadingLabel != null) _settingsReadingLabel.text = L("Настройки чтения", "Reading settings", "Leseeinstellungen");
        string[] names =
        {
            L("Эмпатия", "Empathy", "Empathie"), L("Рациональность", "Rationality", "Rationalität"),
            L("Агрессия", "Aggression", "Aggression"), L("Звёзды", "Stars", "Sterne")
        };
        string[] hints =
        {
            L("Понимать людей", "Understand people", "Menschen verstehen"),
            L("Проверять факты", "Verify the facts", "Fakten überprüfen"),
            L("Напор и решимость", "Drive and resolve", "Entschlossen handeln"),
            L("Благосклонность арканов", "Favor of the arcana", "Gunst der Arkana")
        };
        string[] toolNames = { L("Журнал", "Journal", "Journal"), L("История", "History", "Verlauf"), "", L("Чтение", "Reading", "Lesen") };
        string[] toolHints =
        {
            L("Цель и улики", "Leads and objectives", "Ziele und Hinweise"),
            L("Прочитанные реплики", "Read dialogue", "Gelesene Dialoge"),
            L("Пауза на каждом выборе", "Waits at each choice", "Wartet bei jeder Auswahl"),
            L("Скорость и размер", "Speed and text size", "Tempo und Textgröße")
        };
        for (int i = 0; i < 4; i++)
        {
            if (_statNames[i] != null) _statNames[i].text = names[i];
            if (_statHints[i] != null) _statHints[i].text = hints[i];
            if (_toolLabels[i] != null && i != 2) _toolLabels[i].text = toolNames[i];
            if (_toolHints[i] != null) _toolHints[i].text = toolHints[i];
        }
        RefreshGameState();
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

    public void ShowMainMenuSettings()
    {
        if (!_mainMenuMode) return;
        transform.SetAsLastSibling();
        OpenMainMenuSettings();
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
        if (_mainMenuCloseButton != null)
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(_mainMenuCloseButton.gameObject);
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
        label.color = new Color(0.93f, 0.92f, 0.97f, 1f);
        label.raycastTarget = false;
        label.richText = false;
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
        label.fontSizeMax = Mathf.Max(label.fontSizeMin, height * (title ? 0.72f : 0.37f) * ReadingPreferences.TextScale);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.margin = Vector4.zero;
    }

    public static Sprite GetPanelBackgroundSprite() => GetRoundedSprite();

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
