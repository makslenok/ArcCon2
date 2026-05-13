using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
/// <summary>
/// Строит и обновляет адаптивное меню настроек, включая громкость и язык.
/// </summary>
public class ResponsiveSettingsMenuLayout : MonoBehaviour
{
    public const string SoundVolumeKey = "settings_sound_volume";
    public const string MusicVolumeKey = "settings_music_volume";
    private const string LanguageKey = "settings_language";

    private const string TextPause = "\u041f\u0430\u0443\u0437\u0430";
    private const string TextSettings = "\u041d\u0430\u0441\u0442\u0440\u043e\u0439\u043a\u0438";
    private const string TextReturnToGame = "\u0412\u0435\u0440\u043d\u0443\u0442\u044c\u0441\u044f \u0432 \u0438\u0433\u0440\u0443";
    private const string TextBack = "\u041d\u0430\u0437\u0430\u0434";
    private const string TextSound = "\u0417\u0432\u0443\u043a";
    private const string TextMusic = "\u041c\u0443\u0437\u044b\u043a\u0430";
    private const string TextLanguage = "\u042f\u0437\u044b\u043a";
    private const string TextRussian = "\u0420\u0443\u0441\u0441\u043a\u0438\u0439";
    private const string TextMainMenu = "\u0413\u043b\u0430\u0432\u043d\u043e\u0435 \u043c\u0435\u043d\u044e";
    private const string SliderHandleText = "*";
    private const string RowDecorationText = "*";

    private RectTransform _root;
    private RectTransform _settingsRoot;
    private RectTransform _panel;
    private RectTransform _titlePlate;
    private TMP_Text _titleText;
    private RectTransform[] _rows;
    private TMP_Text _languageValue;
    private Slider _soundSlider;
    private Slider _musicSlider;
    private ScriptReader _reader;
    private Button _settingsButton;
    private static TMP_FontAsset _titleFont;
    private static TMP_FontAsset _labelFont;
    private static readonly HashSet<int> MusicSourceIds = new HashSet<int>();

    public void Initialize(ScriptReader reader)
    {
        _reader = reader;
        if (_root == null)
        {
            _root = transform as RectTransform;
        }

        EnsureBuilt();
        ApplyMenuModeText();
        BindSettingsButton();
        ApplyValues();
        Apply();
        GameLocalization.ApplyToScene();
    }

    private void OnEnable()
    {
        GameLocalization.LanguageChanged += HandleLanguageChanged;
        Apply();
    }

    private void OnDisable()
    {
        GameLocalization.LanguageChanged -= HandleLanguageChanged;
    }

    private void LateUpdate()
    {
        Apply();
    }

    public void Open()
    {
        EnsureBuilt();
        SetBasePauseVisible(false);
        _settingsRoot.gameObject.SetActive(true);
        _settingsRoot.SetAsLastSibling();
        ApplyValues();
        Apply();
    }

    private void CloseToPause()
    {
        if (_settingsRoot != null)
        {
            _settingsRoot.gameObject.SetActive(false);
        }

        SetBasePauseVisible(true);
        GetComponent<ResponsivePauseMenuLayout>()?.Apply();
    }

    private void ReturnToGame()
    {
        CloseToPause();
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
            return;
        }

        CloseToPause();
    }

    private void BindSettingsButton()
    {
        Button button = FindButton("Setings") ?? FindButton("Settings") ?? FindButton("Setting");
        if (button == null || button == _settingsButton)
        {
            return;
        }

        _settingsButton = button;
        _settingsButton.onClick.RemoveAllListeners();
        _settingsButton.onClick.AddListener(Open);
    }

    private void EnsureBuilt()
    {
        if (_root == null)
        {
            _root = transform as RectTransform;
        }

        if (_root == null || _settingsRoot != null)
        {
            return;
        }

        GameObject rootObject = new GameObject("SettingsMenuRoot", typeof(RectTransform), typeof(CanvasGroup));
        _settingsRoot = rootObject.GetComponent<RectTransform>();
        _settingsRoot.SetParent(_root, false);
        _settingsRoot.anchorMin = Vector2.zero;
        _settingsRoot.anchorMax = Vector2.one;
        _settingsRoot.offsetMin = Vector2.zero;
        _settingsRoot.offsetMax = Vector2.zero;
        _settingsRoot.gameObject.SetActive(false);

        _panel = CreateImage("SettingsPanel", _settingsRoot, new Color(0.42f, 0.06f, 0.55f, 0.91f)).rectTransform;
        _titlePlate = CreateImage("SettingsTitlePlate", _settingsRoot, new Color(0.05f, 0.06f, 0.34f, 0.96f)).rectTransform;
        _titleText = CreateLabel(TextPause, _titlePlate, TextAlignmentOptions.Center, true);

        _rows = new RectTransform[5];
        _rows[0] = CreateButtonRow("ReturnRow", TextReturnToGame, ReturnToGame);
        _rows[1] = CreateSliderRow("SoundRow", TextSound, out _soundSlider, OnSoundChanged);
        _rows[2] = CreateSliderRow("MusicRow", TextMusic, out _musicSlider, OnMusicChanged);
        _rows[3] = CreateLanguageRow();
        _rows[4] = CreateButtonRow("MainMenuRow", TextMainMenu, GoToMainMenu);
    }

    private void ApplyMenuModeText()
    {
        if (_titleText != null)
        {
            _titleText.text = GameLocalization.T(_reader != null ? TextPause : TextSettings);
        }

        TMP_Text returnLabel = _rows != null && _rows.Length > 0 && _rows[0] != null
            ? _rows[0].GetComponentInChildren<TMP_Text>(true)
            : null;
        if (returnLabel != null)
        {
            returnLabel.text = GameLocalization.T(_reader != null ? TextReturnToGame : TextBack);
        }
    }

    private RectTransform CreateButtonRow(string name, string label, UnityEngine.Events.UnityAction action)
    {
        Image image = CreateImage(name, _settingsRoot, new Color(0.05f, 0.06f, 0.34f, 0.88f));
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        CreateLabel(label, image.rectTransform, TextAlignmentOptions.MidlineLeft, false);
        CreateDecoration(image.rectTransform);
        return image.rectTransform;
    }

    private RectTransform CreateSliderRow(string name, string label, out Slider slider, UnityEngine.Events.UnityAction<float> action)
    {
        Image image = CreateImage(name, _settingsRoot, new Color(0.05f, 0.06f, 0.34f, 0.88f));
        CreateLabel(label, image.rectTransform, TextAlignmentOptions.MidlineLeft, false);
        CreateDecoration(image.rectTransform);

        GameObject sliderObject = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.SetParent(image.rectTransform, false);

        Image track = CreateImage("Track", sliderRect, new Color(0.72f, 0.67f, 1f, 0.95f));
        RectTransform fillArea = CreateRect("FillArea", sliderRect);
        Image fill = CreateImage("Fill", fillArea, new Color(0.88f, 0.54f, 1f, 0.92f));
        RectTransform handleArea = CreateRect("HandleSlideArea", sliderRect);
        TMP_Text handle = CreateLabel(SliderHandleText, handleArea, TextAlignmentOptions.Center, false);
        handle.color = new Color(0.78f, 0.38f, 0.88f, 1f);

        slider = sliderObject.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.direction = Slider.Direction.LeftToRight;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.onValueChanged.AddListener(action);
        return image.rectTransform;
    }

    private RectTransform CreateLanguageRow()
    {
        Image image = CreateImage("LanguageRow", _settingsRoot, new Color(0.05f, 0.06f, 0.34f, 0.88f));
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(ToggleLanguage);
        CreateLabel(TextLanguage, image.rectTransform, TextAlignmentOptions.MidlineLeft, false);
        TMP_Text arrow = CreateLabel("v", image.rectTransform, TextAlignmentOptions.Center, false);
        arrow.name = "LanguageArrow";
        _languageValue = CreateLabel(TextRussian, image.rectTransform, TextAlignmentOptions.MidlineLeft, false);
        CreateDecoration(image.rectTransform);
        return image.rectTransform;
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.color = color;
        image.preserveAspect = false;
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

    private static void CreateDecoration(RectTransform parent)
    {
        TMP_Text icon = CreateLabel(RowDecorationText, parent, TextAlignmentOptions.Center, false);
        icon.name = "RowDecoration";
        icon.color = new Color(1f, 1f, 1f, 0.82f);
    }

    public void Apply()
    {
        if (_settingsRoot == null || !_settingsRoot.gameObject.activeSelf)
        {
            return;
        }

        Vector2 size = GetRootSize();
        float panelWidth = Mathf.Clamp(size.x * 0.78f, 300f, 900f);
        float panelHeight = Mathf.Clamp(size.y * 0.58f, 420f, 760f);
        float rowWidth = panelWidth * 0.86f;
        float rowHeight = Mathf.Clamp(panelHeight * 0.12f, 54f, 92f);
        float rowGap = Mathf.Clamp(panelHeight * 0.026f, 12f, 24f);
        float titleWidth = panelWidth * 0.38f;
        float titleHeight = Mathf.Clamp(panelHeight * 0.13f, 58f, 92f);

        Place(_panel, new Vector2(panelWidth, panelHeight), Vector2.zero);
        Place(_titlePlate, new Vector2(titleWidth, titleHeight), new Vector2(0f, panelHeight * 0.5f));
        PlaceText(_titleText.rectTransform, Vector2.zero, _titlePlate.rect.size, 0f, 0f);
        ConfigureText(_titleText, titleHeight, true);

        float totalRowsHeight = (_rows.Length * rowHeight) + ((_rows.Length - 1) * rowGap);
        float startY = (totalRowsHeight * 0.5f) - (rowHeight * 0.5f) - (titleHeight * 0.12f);
        for (int i = 0; i < _rows.Length; i++)
        {
            RectTransform row = _rows[i];
            Place(row, new Vector2(rowWidth, rowHeight), new Vector2(0f, startY - i * (rowHeight + rowGap)));
            LayoutRow(row, rowHeight, i);
        }
    }

    private void LayoutRow(RectTransform row, float rowHeight, int index)
    {
        TMP_Text[] labels = row.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text label in labels)
        {
            if (label.GetComponentInParent<Slider>() != null)
            {
                continue;
            }

            RectTransform rect = label.rectTransform;
            if (label.name == "RowDecoration")
            {
                PlaceText(rect, new Vector2(row.rect.width * 0.42f, 0f), new Vector2(rowHeight * 0.55f, rowHeight * 0.55f), 0f, 0f);
                ConfigureText(label, rowHeight, false);
                continue;
            }

            if (label.name == "LanguageArrow")
            {
                PlaceText(rect, new Vector2(row.rect.width * -0.08f, 0f), new Vector2(rowHeight * 0.45f, rowHeight), 0f, 0f);
                ConfigureText(label, rowHeight, false);
                continue;
            }

            if (label == _languageValue)
            {
                PlaceText(rect, new Vector2(row.rect.width * 0.13f, 0f), new Vector2(row.rect.width * 0.34f, rowHeight), 0f, 0f);
                ConfigureText(label, rowHeight, false);
                continue;
            }

            float labelWidth = index == 1 || index == 2 ? row.rect.width * 0.28f : row.rect.width * 0.72f;
            PlaceText(rect, new Vector2((-row.rect.width * 0.5f) + 34f + (labelWidth * 0.5f), 0f), new Vector2(labelWidth, rowHeight), 0f, 0f);
            ConfigureText(label, rowHeight, false);
        }

        Slider slider = row.GetComponentInChildren<Slider>(true);
        if (slider != null)
        {
            RectTransform sliderRect = slider.transform as RectTransform;
            PlaceText(sliderRect, new Vector2(row.rect.width * 0.16f, 0f), new Vector2(row.rect.width * 0.42f, rowHeight * 0.5f), 0f, 0f);

            RectTransform track = slider.transform.Find("Track") as RectTransform;
            RectTransform fillArea = slider.transform.Find("FillArea") as RectTransform;
            RectTransform fill = fillArea != null ? fillArea.Find("Fill") as RectTransform : slider.transform.Find("Fill") as RectTransform;
            RectTransform handleArea = slider.transform.Find("HandleSlideArea") as RectTransform;
            RectTransform handle = slider.handleRect;
            StretchSliderArea(track, 4f);
            StretchSliderArea(fillArea, rowHeight * 0.5f);
            StretchSliderArea(handleArea, rowHeight * 0.72f);
            StretchSliderFill(fill);
            ConfigureSliderHandle(handle, rowHeight * 0.72f);
            ConfigureSliderHandleText(handle.GetComponent<TMP_Text>(), rowHeight);
        }
    }

    private void ApplyValues()
    {
        float sound = GetSoundVolume();
        float music = GetMusicVolume();
        if (_soundSlider != null)
        {
            _soundSlider.SetValueWithoutNotify(sound);
        }

        if (_musicSlider != null)
        {
            _musicSlider.SetValueWithoutNotify(music);
        }

        ApplyAudioVolumes(sound, music);
        UpdateLanguageLabel();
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

    private static void ApplyAudioVolumes(float soundVolume, float musicVolume)
    {
        AudioSource[] sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (AudioSource source in sources)
        {
            if (source == null)
            {
                continue;
            }

            source.volume = IsMusicSource(source) ? musicVolume : soundVolume;
        }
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
        return combined.Contains("music")
            || combined.Contains("bgm")
            || combined.Contains("theme")
            || combined.Contains("ost")
            || combined.Contains("background")
            || combined.Contains("ambient");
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

    private static void StretchSliderFill(RectTransform rect)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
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

    public static float GetSoundVolume()
    {
        return PlayerPrefs.GetFloat(SoundVolumeKey, 0.78f);
    }

    public static float GetMusicVolume()
    {
        return PlayerPrefs.GetFloat(MusicVolumeKey, 0.34f);
    }

    private void ToggleLanguage()
    {
        string current = GameLocalization.CurrentLanguage;
        GameLocalization.SetLanguage(current == GameLocalization.Russian ? GameLocalization.English : GameLocalization.Russian);
        UpdateLanguageLabel();
        ApplyMenuModeText();
        GameLocalization.ApplyToScene();
    }

    private void HandleLanguageChanged()
    {
        ApplyMenuModeText();
        UpdateLanguageLabel();
        Apply();
    }

    private void UpdateLanguageLabel()
    {
        if (_languageValue == null)
        {
            return;
        }

        _languageValue.text = GameLocalization.IsEnglish ? "English" : TextRussian;
    }

    private void SetBasePauseVisible(bool visible)
    {
        for (int i = 0; i < _root.childCount; i++)
        {
            Transform child = _root.GetChild(i);
            if (_settingsRoot != null && child == _settingsRoot)
            {
                continue;
            }

            child.gameObject.SetActive(visible);
        }
    }

    private Button FindButton(string name)
    {
        RectTransform rect = FindDescendant(_root, name);
        return rect != null ? rect.GetComponent<Button>() : null;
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

    private static void PlaceText(RectTransform rect, Vector2 position, Vector2 size, float left, float right)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(Mathf.Max(1f, size.x - left - right), Mathf.Max(1f, size.y));
        rect.localScale = Vector3.one;
    }

    private static void ConfigureText(TMP_Text label, float height, bool title)
    {
        if (label == null)
        {
            return;
        }

        label.enableAutoSizing = true;
        label.fontSizeMin = title ? 22f : 16f;
        label.fontSizeMax = Mathf.Max(label.fontSizeMin, height * (title ? 0.68f : 0.48f));
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.margin = Vector4.zero;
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

        Font sourceFont = Resources.Load<Font>("Fonts & Materials/Comorant/CormorantSC-Regular");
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

        _labelFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Comorant/Montserrat-Regular SDF");
        return _labelFont != null ? _labelFont : fallback;
    }
}
