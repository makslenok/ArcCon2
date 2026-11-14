using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Управляет экраном телефона, приложением сканирования и отображением карт Таро.
/// </summary>
public class PhoneInterfaceController : MonoBehaviour
{
    [Header("Screens")]
    [SerializeField] private GameObject homeScreen;
    [SerializeField] private GameObject tarotScreen;

    [Header("Camera Scan App")]
    [SerializeField] private GameObject cameraScanScreen;
    [SerializeField] private Image cameraBackgroundImage;
    [SerializeField] private TMP_Text cameraHintText;
    [SerializeField] private Button cameraScanButton;

    [Header("Prepared Scan Background")]
    [SerializeField] private Sprite preparedScanBackground;
    [SerializeField] private string preparedScanBackgroundResource = "PhoneInterface/ScanBackground/Конспект для скана";
    [SerializeField] private Sprite preparedScannedBackground;
    [SerializeField] private string preparedScannedBackgroundResource = "PhoneInterface/ScanBackgroundAfter";

    [Header("Prepared Scan Result")]
    [SerializeField] private string scanResultTarotName = "Отшельник";
    [TextArea(2, 6)]
    [SerializeField] private string scanResultTarotDescription = "Путь к истинному знанию лежит через одиночество.";
    [SerializeField] private Sprite scanResultTarotCardSprite;
    [SerializeField] private string scanResultTarotCardResource = "Tarot/Hermit";

    [Header("Scan Flow")]
    [SerializeField] private float scanDuration = 2.2f;
    [SerializeField] private float revealPauseDuration = 0.35f;

    [Header("Tarot UI")]
    [SerializeField] private TMP_Text tarotNameText;
    [SerializeField] private TMP_Text tarotDescriptionText;
    [SerializeField] private Image tarotCardImage;
    [SerializeField] private Sprite[] tarotCardSprites;

    [Header("Return")]
    [SerializeField] private string fallbackStorySceneName = SceneNames.Game;

    private bool _tarotOpenedFromScan;
    private bool _isScanning;
    private bool _scanCompleted;
    private GameObject _journalControls;
    private RectTransform _journalSafeArea;
    private RectTransform _journalShortcutRect;
    private Button _journalButton;
    private TMP_Text _journalButtonLabel;
    private Coroutine _scanCoroutine;
    private RectTransform _scanOverlayRoot;
    private RectTransform _scanEffectRoot;
    private RectTransform _scanLine;
    private TMP_Text _scanStatusText;
    private Image _cameraHintBackdrop;
    private Image _resultCardImage;
    private GameObject _resultCardCaptionRoot;
    private TMP_Text _resultCardCaptionText;
    private TMP_Text _resultNameText;
    private TMP_Text _resultDescriptionText;
    private TMP_Text _resultLinkText;
    private GameObject _resultPanel;
    private Button _continueButton;
    private readonly ArrayList _scanParticles = new ArrayList();
    private Coroutine _scanButtonPulseCoroutine;
    private Coroutine _hintBackdropPulseCoroutine;
    private static Sprite _generatedCircleSprite;

    private const float ScanButtonSize = 162f;

    private const string ScanStatusAnalyzing = "Анализ сигнатуры...";
    private const string ScanStatusBinding = "Построение связи...";
    private const string ScanPromptText = "Нажмите на кнопку\nчтобы сканировать объект";
    private const string ScanResultLinkText = "Связь установлена.\nОбъект привязан: Алиса С.";
    private const string RequiredScanBackgroundResource = "PhoneInterface/ScanBackground/Конспект для скана";
    private const string RequiredHermitCardResource = "Tarot/Hermit";

    private readonly TarotCardData[] _deck =
    {
        new TarotCardData("Отшельник", "Пауза, одиночество и поиск смысла. Ответы рядом, но требуют тишины."),
        new TarotCardData("Звезда", "Надежда и восстановление. Мягкий, но устойчивый прогресс."),
        new TarotCardData("Колесница", "Движение вперед и контроль курса. Важно не потерять фокус."),
        new TarotCardData("Башня", "Резкий перелом. Старое рушится, чтобы освободить место новому."),
        new TarotCardData("Верховная Жрица", "Скрытая информация. Перед действием собери недостающие детали.")
    };

    /// <summary>
    /// Хранит название и описание одной карты для приложения Таро.
    /// </summary>
    private struct TarotCardData
    {
        public readonly string Name;
        public readonly string Description;

        public TarotCardData(string name, string description)
        {
            Name = name;
            Description = description;
        }
    }

    private void Start()
    {
        GameLocalization.LanguageChanged += HandleLanguageChanged;
        GameLocalization.ApplyToScene();
        OpenCameraScanApp();
        EnsureJournalButton();
    }

    private void OnRectTransformDimensionsChange()
    {
        ApplyCameraScanAutoLayout();
    }

    private void LateUpdate()
    {
        UpdateJournalButtonLayout();
        if (cameraScanScreen != null && cameraScanScreen.activeInHierarchy)
        {
            ApplyCameraScanAutoLayout();
        }
    }

    private void OnDestroy()
    {
        GameLocalization.LanguageChanged -= HandleLanguageChanged;
        if (_journalControls != null) Destroy(_journalControls);
        InvestigationJournal.Close();
    }

    public void OpenCalculatorApp()
    {
        OpenCameraScanApp();
        EnsureJournalButton();
    }

    public void OpenTarotApp()
    {
        _tarotOpenedFromScan = false;
        ShowOnly(tarotScreen);
        PullTarotCard();
    }

    public void OpenCameraScanApp()
    {
        _scanCompleted = false;
        PrepareCameraScanScreen();
        ApplyPreparedScanBackground();
        ApplyCameraScanAutoLayout();
        StartCoroutine(ApplyCameraScanAutoLayoutNextFrame());
        SetCameraHintVisible(true);
        SetCameraHint(ScanPromptText);
        ResetScanOverlay();
        ShowOnly(cameraScanScreen);
    }

    public void PullTarotCard()
    {
        if (_deck.Length == 0)
        {
            return;
        }

        int index = Random.Range(0, _deck.Length);
        TarotCardData card = _deck[index];

        if (tarotNameText != null)
        {
            tarotNameText.text = GameLocalization.T(card.Name);
        }

        if (tarotDescriptionText != null)
        {
            tarotDescriptionText.text = GameLocalization.T(card.Description);
        }

        if (tarotCardImage != null && tarotCardSprites != null && tarotCardSprites.Length > 0)
        {
            int spriteIndex = Mathf.Clamp(index, 0, tarotCardSprites.Length - 1);
            tarotCardImage.sprite = tarotCardSprites[spriteIndex];
        }
    }

    public void ShowHome()
    {
        if (_tarotOpenedFromScan)
        {
            _tarotOpenedFromScan = false;
            ShowOnly(cameraScanScreen);
            return;
        }

        ShowOnly(homeScreen);
    }

    public void ReturnToStory()
    {
        GameSaveSystem.PrepareStoryReturn(useContinueLabel: _scanCompleted);
        InvestigationJournal.Close();
        string storyScene = GameSaveSystem.GetSavedSceneName(fallbackStorySceneName);
        SceneTransitionFader.LoadScene(storyScene);
    }

    public void OpenInvestigationJournal()
    {
        if (!_isScanning) InvestigationJournal.Open(transform);
    }

    private void EnsureJournalButton()
    {
        if (_journalControls != null) return;
        _journalControls = new GameObject("PhoneJournalShortcut", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = _journalControls.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 11000;
        CanvasScaler scaler = _journalControls.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        GameObject safe = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
        safe.transform.SetParent(_journalControls.transform, false);
        _journalSafeArea = safe.GetComponent<RectTransform>();
        _journalSafeArea.offsetMin = Vector2.zero;
        _journalSafeArea.offsetMax = Vector2.zero;
        safe.GetComponent<SafeAreaFitter>().Apply();
        GameObject buttonObject = new GameObject("Journal", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(_journalSafeArea, false);
        _journalShortcutRect = buttonObject.GetComponent<RectTransform>();
        _journalShortcutRect.anchorMin = _journalShortcutRect.anchorMax = Vector2.one;
        _journalShortcutRect.pivot = Vector2.one;
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.04f, 0.08f, 0.14f, 0.94f);
        image.raycastTarget = true;
        _journalButton = buttonObject.GetComponent<Button>();
        _journalButton.targetGraphic = image;
        _journalButton.onClick.AddListener(OpenInvestigationJournal);
        _journalButtonLabel = CreateText("Label", _journalShortcutRect, Vector2.zero, Vector2.one, 38f, TextAlignmentOptions.Center);
        _journalButtonLabel.text = GameOverlayUI.Localize("Улики", "Clues", "Hinweise");
        _journalButtonLabel.richText = false;
        _journalButtonLabel.enableAutoSizing = true;
        if (cameraHintText != null && cameraHintText.font != null) _journalButtonLabel.font = cameraHintText.font;
        Canvas.ForceUpdateCanvases();
        UpdateJournalButtonLayout();
    }

    private void UpdateJournalButtonLayout()
    {
        if (_journalSafeArea == null || _journalShortcutRect == null) return;
        float unit = Mathf.Max(0.5f, Mathf.Min(_journalSafeArea.rect.width, _journalSafeArea.rect.height) / 720f);
        _journalShortcutRect.sizeDelta = new Vector2(172f, 64f) * unit;
        _journalShortcutRect.anchoredPosition = new Vector2(-18f, -18f) * unit;
        _journalButtonLabel.fontSize = 25f * unit * ReadingPreferences.TextScale;
        _journalButtonLabel.fontSizeMin = 20f * unit;
        _journalButtonLabel.fontSizeMax = _journalButtonLabel.fontSize;
        _journalButton.interactable = !_isScanning;
    }

    public void RunPreparedScan()
    {
        if (_isScanning)
        {
            return;
        }

        if (_scanCoroutine != null)
        {
            StopCoroutine(_scanCoroutine);
        }

        SetCameraHintVisible(false);
        StopScanButtonPulse();
        _scanCoroutine = StartCoroutine(PreparedScanCoroutine());
    }

    private void ShowOnly(GameObject target)
    {
        if (homeScreen != null) homeScreen.SetActive(false);
        if (tarotScreen != null) tarotScreen.SetActive(false);
        if (cameraScanScreen != null) cameraScanScreen.SetActive(false);

        if (target != null)
        {
            target.SetActive(true);
        }
    }

    private void PrepareCameraScanScreen()
    {
        if (cameraScanScreen == null)
        {
            cameraScanScreen = CreateCameraScanRoot();
        }

        if (cameraScanScreen == null)
        {
            return;
        }

        RectMask2D viewportMask = cameraScanScreen.GetComponent<RectMask2D>();
        if (viewportMask != null)
        {
            viewportMask.enabled = false;
        }

        Image viewportImage = cameraScanScreen.GetComponent<Image>();
        if (viewportImage == null)
        {
            viewportImage = cameraScanScreen.AddComponent<Image>();
        }

        viewportImage.color = Color.black;
        viewportImage.raycastTarget = false;

        if (cameraBackgroundImage == null)
        {
            cameraBackgroundImage = CreateBackgroundImage(cameraScanScreen.transform);
        }

        if (cameraHintText == null)
        {
            cameraHintText = CreateHintText(cameraScanScreen.transform);
        }

        EnsureCameraHintBackdrop();

        if (cameraScanButton == null)
        {
            cameraScanButton = CreateScanButton(cameraScanScreen.transform);
        }

        if (cameraScanButton != null)
        {
            cameraScanButton.gameObject.SetActive(true);
            cameraScanButton.transform.SetAsLastSibling();
            ConfigureScanButtonVisual(cameraScanButton);
            StartScanButtonPulse();
            cameraScanButton.onClick.RemoveListener(RunPreparedScan);
            cameraScanButton.onClick.AddListener(RunPreparedScan);
        }

        EnsureGeneratedScanUi();
        ApplyCameraScanAutoLayout();
    }

    private IEnumerator ApplyCameraScanAutoLayoutNextFrame()
    {
        yield return null;
        ApplyCameraScanAutoLayout();
    }

    private GameObject CreateCameraScanRoot()
    {
        if (homeScreen == null || homeScreen.transform.parent == null)
        {
            return null;
        }

        GameObject scanRoot = new GameObject("ScanViewport", typeof(RectTransform));
        scanRoot.transform.SetParent(homeScreen.transform.parent, false);

        RectTransform rect = scanRoot.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        scanRoot.SetActive(false);
        return scanRoot;
    }

    private static Image CreateBackgroundImage(Transform parent)
    {
        GameObject bgObject = new GameObject("CameraBackground", typeof(RectTransform), typeof(Image));
        bgObject.transform.SetParent(parent, false);

        RectTransform bgRect = bgObject.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        Image image = bgObject.GetComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = false;
        bgObject.transform.SetAsFirstSibling();
        return image;
    }

    private static TMP_Text CreateHintText(Transform parent)
    {
        GameObject hintObject = new GameObject("CameraHintText", typeof(RectTransform));
        hintObject.transform.SetParent(parent, false);

        RectTransform hintRect = hintObject.GetComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0.11f, 0.84f);
        hintRect.anchorMax = new Vector2(0.89f, 0.89f);
        hintRect.offsetMin = Vector2.zero;
        hintRect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = hintObject.AddComponent<TextMeshProUGUI>();
        text.text = "";
        text.fontSize = 18f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.Normal;
        return text;
    }

    private static Button CreateScanButton(Transform parent)
    {
        GameObject buttonObject = new GameObject("ScanButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.1f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.1f);
        buttonRect.anchoredPosition = Vector2.zero;
        buttonRect.sizeDelta = new Vector2(ScanButtonSize, ScanButtonSize);

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(1f, 1f, 1f, 0.01f);

        Button button = buttonObject.GetComponent<Button>();
        ConfigureScanButtonVisual(button);

        return button;
    }

    private void ApplyPreparedScanBackground()
    {
        if (cameraBackgroundImage == null)
        {
            return;
        }

        Sprite bg = GameResourceLoader.LoadSprite(RequiredScanBackgroundResource);
        if (bg == null && !string.IsNullOrWhiteSpace(preparedScanBackgroundResource))
        {
            bg = GameResourceLoader.LoadSprite(preparedScanBackgroundResource);
        }

        if (bg == null)
        {
            bg = preparedScanBackground;
        }

        if (bg != null)
        {
            cameraBackgroundImage.sprite = bg;
            cameraBackgroundImage.color = Color.white;
            cameraBackgroundImage.preserveAspect = false;
            ApplyBackgroundAspectFill();
            return;
        }

        cameraBackgroundImage.color = new Color(0.08f, 0.1f, 0.12f, 1f);
    }

    private void ApplyScannedBackground()
    {
        if (cameraBackgroundImage == null)
        {
            return;
        }

        Sprite bg = GameResourceLoader.LoadSprite(RequiredScanBackgroundResource);
        if (bg == null)
        {
            bg = preparedScannedBackground;
        }

        if (bg == null && !string.IsNullOrWhiteSpace(preparedScannedBackgroundResource))
        {
            bg = GameResourceLoader.LoadSprite(preparedScannedBackgroundResource);
        }

        if (bg != null)
        {
            cameraBackgroundImage.sprite = bg;
            cameraBackgroundImage.color = Color.white;
            cameraBackgroundImage.preserveAspect = false;
            ApplyBackgroundAspectFill();
            return;
        }

        // Fallback: keep previous prepared background if second one is not set.
        ApplyPreparedScanBackground();
    }

    private void ApplyPreparedScanResult()
    {
        if (tarotNameText != null)
        {
            tarotNameText.text = GameLocalization.T(scanResultTarotName);
        }

        if (tarotDescriptionText != null)
        {
            tarotDescriptionText.text = GameLocalization.T(scanResultTarotDescription);
        }

        if (tarotCardImage != null && scanResultTarotCardSprite != null)
        {
            tarotCardImage.sprite = scanResultTarotCardSprite;
        }

        Sprite resultCard = scanResultTarotCardSprite;
        if (resultCard == null)
        {
            resultCard = GameResourceLoader.LoadSprite(RequiredHermitCardResource);
        }

        if (resultCard == null && !string.IsNullOrWhiteSpace(scanResultTarotCardResource))
        {
            resultCard = GameResourceLoader.LoadSprite(scanResultTarotCardResource);
        }

        if (_resultCardImage != null && resultCard != null)
        {
            _resultCardImage.sprite = resultCard;
            _resultCardImage.color = Color.white;
        }

        if (_resultCardCaptionText != null)
        {
            if (_resultCardCaptionRoot != null)
            {
                _resultCardCaptionRoot.SetActive(false);
            }
            _resultCardCaptionText.text = string.Empty;
        }

        if (_resultNameText != null)
        {
            _resultNameText.text = GameLocalization.T(scanResultTarotName);
        }

        if (_resultDescriptionText != null)
        {
            _resultDescriptionText.text = GameLocalization.T(scanResultTarotDescription);
        }

        if (_resultLinkText != null)
        {
            _resultLinkText.text = GameLocalization.T(ScanResultLinkText);
        }
    }

    private void SetCameraHint(string text)
    {
        if (cameraHintText != null)
        {
            cameraHintText.text = GameLocalization.T(text);
        }
    }

    private void HandleLanguageChanged()
    {
        GameLocalization.ApplyToScene();
        if (_journalButtonLabel != null)
        {
            _journalButtonLabel.text = GameOverlayUI.Localize("Улики", "Clues", "Hinweise");
        }
        if (_scanStatusText != null && _scanStatusText.gameObject.activeSelf)
        {
            _scanStatusText.text = GameLocalization.T(_isScanning ? ScanStatusAnalyzing : string.Empty);
        }

        if (_resultPanel != null && _resultPanel.activeSelf)
        {
            ApplyPreparedScanResult();
        }
    }

    private IEnumerator PreparedScanCoroutine()
    {
        _isScanning = true;
        EnsureGeneratedScanUi();
        HideResultPanel();
        SetScanEffectsVisible(true);

        yield return PlayScanButtonPressAnimation();

        if (cameraScanButton != null)
        {
            cameraScanButton.interactable = false;
            cameraScanButton.gameObject.SetActive(false);
        }

        if (_scanOverlayRoot != null)
        {
            _scanOverlayRoot.gameObject.SetActive(true);
        }

        SetCameraHint(ScanStatusAnalyzing);

        float duration = Mathf.Max(0.1f, scanDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float normalized = Mathf.Clamp01(elapsed / duration);
            UpdateScanAnimation(normalized);
            yield return null;
        }

        SetCameraHint(ScanStatusBinding);
        yield return new WaitForSeconds(Mathf.Max(0f, revealPauseDuration));

        ApplyScannedBackground();
        ApplyPreparedScanResult();
        _scanCompleted = true;
        InvestigationJournal.DiscoverClue("alice_link");
        InvestigationJournal.SetObjective("meet_alice");
        SetCameraHint("Сканирование завершено.");
        SetScanEffectsVisible(false);
        ShowResultPanel();

        _isScanning = false;
        _scanCoroutine = null;

        // The story continues only after the player presses the generated Continue button.
    }

    private void EnsureGeneratedScanUi()
    {
        if (cameraScanScreen == null || _scanOverlayRoot != null)
        {
            return;
        }

        _scanOverlayRoot = CreateRect("GeneratedScanOverlay", cameraScanScreen.transform, Vector2.zero, Vector2.one, Color.clear);
        _scanOverlayRoot.gameObject.SetActive(false);

        _scanEffectRoot = CreateRect("ScanEffectRoot", _scanOverlayRoot, Vector2.zero, Vector2.one, Color.clear);

        CreateRect("TopShade", _scanEffectRoot, new Vector2(0f, 0.78f), Vector2.one, new Color(0f, 0f, 0f, 0.35f));
        CreateRect("BottomShade", _scanEffectRoot, Vector2.zero, new Vector2(1f, 0.18f), new Color(0f, 0f, 0f, 0.45f));

        RectTransform frame = CreateRect("ViewfinderFrame", _scanEffectRoot, new Vector2(0.08f, 0.2f), new Vector2(0.92f, 0.76f), Color.clear);
        Color frameColor = new Color(0.1f, 0.95f, 0.85f, 0.85f);
        CreateAnchoredLine("TopFrameLine", frame, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 4f), frameColor);
        CreateAnchoredLine("BottomFrameLine", frame, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 4f), frameColor);
        CreateAnchoredLine("LeftFrameLine", frame, Vector2.zero, new Vector2(0f, 1f), new Vector2(4f, 0f), frameColor);
        CreateAnchoredLine("RightFrameLine", frame, new Vector2(1f, 0f), Vector2.one, new Vector2(4f, 0f), frameColor);

        _scanLine = CreateRect("ScanLine", frame, new Vector2(0.03f, 0.5f), new Vector2(0.97f, 0.5f), new Color(0.2f, 1f, 0.9f, 0.8f));
        _scanLine.sizeDelta = new Vector2(0f, 8f);

        _scanStatusText = CreateText("ScanStatus", _scanEffectRoot, new Vector2(0.04f, 0.77f), new Vector2(0.96f, 0.9f), 56f, TextAlignmentOptions.Center);
        _scanStatusText.color = new Color(0.82f, 1f, 0.96f, 0.95f);

        CreateScanParticles(frame);
        CreateResultPanel(_scanOverlayRoot);
        ApplyCameraScanAutoLayout();
    }

    private void CreateResultPanel(Transform parent)
    {
        RectTransform panel = CreateRect("ScanResultPanel", parent, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.94f), new Color(0.02f, 0.03f, 0.07f, 0.94f));
        _resultPanel = panel.gameObject;

        RectTransform cardRect = CreateRect("ResultCard", panel, new Vector2(0.25f, 0.58f), new Vector2(0.75f, 0.92f), Color.clear);
        _resultCardImage = cardRect.GetComponent<Image>();
        _resultCardImage.preserveAspect = true;
        RectTransform captionRoot = CreateRect("LocalizedCardCaption", cardRect, new Vector2(0.18f, 0.02f), new Vector2(0.82f, 0.14f), new Color(0.93f, 0.82f, 0.67f, 0.96f));
        _resultCardCaptionRoot = captionRoot.gameObject;
        _resultCardCaptionText = CreateText("Label", captionRoot, Vector2.zero, Vector2.one, 24f, TextAlignmentOptions.Center);
        _resultCardCaptionText.color = new Color(0.18f, 0.1f, 0.09f, 1f);
        _resultCardCaptionText.fontStyle = FontStyles.SmallCaps;
        _resultCardCaptionRoot.SetActive(false);

        _resultNameText = CreateText("ResultName", panel, new Vector2(0.04f, 0.48f), new Vector2(0.96f, 0.59f), 81f, TextAlignmentOptions.Center);
        _resultNameText.fontStyle = FontStyles.Bold;

        _resultDescriptionText = CreateText("ResultDescription", panel, new Vector2(0.04f, 0.32f), new Vector2(0.96f, 0.47f), 51f, TextAlignmentOptions.Center);
        _resultLinkText = CreateText("ResultLink", panel, new Vector2(0.04f, 0.17f), new Vector2(0.96f, 0.32f), 51f, TextAlignmentOptions.Center);
        _resultLinkText.color = new Color(0.95f, 0.82f, 0.45f, 1f);

        _continueButton = CreateTextButton("ContinueButton", panel, new Vector2(0.08f, 0.035f), new Vector2(0.92f, 0.16f), "Продолжить");
        _continueButton.onClick.RemoveListener(ReturnToStory);
        _continueButton.onClick.AddListener(ReturnToStory);

        HideResultPanel();
    }

    private void CreateScanParticles(Transform parent)
    {
        string[] glyphs = { "✦", "○", "△", "◇", "01", "10", "☉" };
        for (int i = 0; i < 14; i++)
        {
            TMP_Text particle = CreateText("ScanParticle", parent, new Vector2(0f, 0f), new Vector2(0f, 0f), Random.Range(16f, 26f), TextAlignmentOptions.Center);
            particle.text = glyphs[i % glyphs.Length];
            particle.color = new Color(0.4f, 1f, 0.86f, 0.35f);
            RectTransform rect = particle.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(Random.Range(0.08f, 0.92f), Random.Range(0.08f, 0.92f));
            rect.sizeDelta = new Vector2(70f, 42f);
            _scanParticles.Add(rect);
        }
    }

    private void UpdateScanAnimation(float normalized)
    {
        if (_scanLine != null)
        {
            float y = Mathf.PingPong(normalized * 2.4f, 1f);
            _scanLine.anchorMin = new Vector2(0.03f, y);
            _scanLine.anchorMax = new Vector2(0.97f, y);
        }

        if (_scanStatusText != null)
        {
            int progress = Mathf.RoundToInt(normalized * 100f);
            _scanStatusText.text = $"{GameLocalization.T(ScanStatusAnalyzing)} {progress}%";
        }

        for (int i = 0; i < _scanParticles.Count; i++)
        {
            RectTransform particle = _scanParticles[i] as RectTransform;
            if (particle == null)
            {
                continue;
            }

            float pulse = Mathf.PingPong((Time.time * 0.7f) + (i * 0.13f), 1f);
            particle.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.15f, pulse);
            particle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time + i) * 8f);
        }
    }

    private void ResetScanOverlay()
    {
        _isScanning = false;

        if (_scanCoroutine != null)
        {
            StopCoroutine(_scanCoroutine);
            _scanCoroutine = null;
        }

        if (cameraScanButton != null)
        {
            cameraScanButton.interactable = true;
            cameraScanButton.gameObject.SetActive(true);
            cameraScanButton.transform.SetAsLastSibling();
            StartScanButtonPulse();
        }

        SetCameraHintVisible(true);

        if (_scanOverlayRoot != null)
        {
            _scanOverlayRoot.gameObject.SetActive(false);
        }

        SetScanEffectsVisible(false);
        HideResultPanel();
    }

    private void ShowResultPanel()
    {
        if (_resultPanel != null)
        {
            _resultPanel.SetActive(true);
            _resultPanel.transform.SetAsLastSibling();
        }

        SetCameraHintVisible(false);

        if (_continueButton != null)
        {
            _continueButton.gameObject.SetActive(true);
        }
    }

    private void HideResultPanel()
    {
        if (_resultPanel != null)
        {
            _resultPanel.SetActive(false);
        }
    }

    private void SetScanEffectsVisible(bool visible)
    {
        if (_scanEffectRoot != null)
        {
            _scanEffectRoot.gameObject.SetActive(visible);
        }
    }

    private void SetCameraHintVisible(bool visible)
    {
        EnsureCameraHintBackdrop();

        if (cameraHintText != null)
        {
            cameraHintText.gameObject.SetActive(visible);
        }

        if (_cameraHintBackdrop != null)
        {
            _cameraHintBackdrop.gameObject.SetActive(visible);
        }

        if (visible)
        {
            StartHintBackdropPulse();
        }
        else
        {
            StopHintBackdropPulse();
        }
    }

    private void ApplyCameraScanAutoLayout()
    {
        if (cameraScanScreen != null)
        {
            cameraScanScreen.transform.SetAsLastSibling();

            RectTransform screenRect = cameraScanScreen.transform as RectTransform;
            if (screenRect != null)
            {
                screenRect.anchorMin = Vector2.zero;
                screenRect.anchorMax = Vector2.one;
                screenRect.offsetMin = new Vector2(-120f, -120f);
                screenRect.offsetMax = new Vector2(120f, 120f);
                screenRect.pivot = new Vector2(0.5f, 0.5f);
            }
        }

        ApplyBackgroundAspectFill();
        ApplyHintLayout();
        ApplyScanButtonLayout();

        if (_scanOverlayRoot != null)
        {
            _scanOverlayRoot.anchorMin = Vector2.zero;
            _scanOverlayRoot.anchorMax = Vector2.one;
            _scanOverlayRoot.offsetMin = Vector2.zero;
            _scanOverlayRoot.offsetMax = Vector2.zero;
        }
    }

    private void ApplyBackgroundAspectFill()
    {
        if (cameraBackgroundImage == null || cameraBackgroundImage.sprite == null)
        {
            return;
        }

        RectTransform bgRect = cameraBackgroundImage.rectTransform;
        bgRect.anchorMin = new Vector2(0.5f, 0.5f);
        bgRect.anchorMax = new Vector2(0.5f, 0.5f);
        bgRect.pivot = new Vector2(0.5f, 0.5f);
        bgRect.anchoredPosition = Vector2.zero;
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = new Vector2(-160f, -160f);
        bgRect.offsetMax = new Vector2(160f, 160f);
        cameraBackgroundImage.preserveAspect = false;
    }

    private void ApplyHintLayout()
    {
        if (cameraHintText == null)
        {
            return;
        }

        RectTransform hintRect = cameraHintText.rectTransform;
        hintRect.anchorMin = new Vector2(0.18f, 0.7f);
        hintRect.anchorMax = new Vector2(0.82f, 0.94f);
        hintRect.offsetMin = Vector2.zero;
        hintRect.offsetMax = Vector2.zero;
        hintRect.pivot = new Vector2(0.5f, 0.5f);

        cameraHintText.enableAutoSizing = false;
        cameraHintText.fontSize = 80f;
        cameraHintText.textWrappingMode = TextWrappingModes.Normal;
        cameraHintText.alignment = TextAlignmentOptions.Center;

        if (_cameraHintBackdrop != null)
        {
            RectTransform backdropRect = _cameraHintBackdrop.rectTransform;
            backdropRect.anchorMin = hintRect.anchorMin;
            backdropRect.anchorMax = hintRect.anchorMax;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;
            backdropRect.pivot = hintRect.pivot;
        }
    }

    private void ApplyScanButtonLayout()
    {
        if (cameraScanButton == null)
        {
            return;
        }

        RectTransform buttonRect = cameraScanButton.transform as RectTransform;
        if (buttonRect == null)
        {
            return;
        }

        buttonRect.anchorMin = new Vector2(0.5f, 0.1f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.1f);
        buttonRect.anchoredPosition = Vector2.zero;
        buttonRect.sizeDelta = new Vector2(ScanButtonSize, ScanButtonSize);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
    }

    private void EnsureCameraHintBackdrop()
    {
        if (cameraHintText == null || _cameraHintBackdrop != null)
        {
            return;
        }

        RectTransform hintRect = cameraHintText.rectTransform;
        GameObject backdropObject = new GameObject("CameraHintBackdrop", typeof(RectTransform), typeof(Image));
        backdropObject.transform.SetParent(hintRect.parent, false);
        backdropObject.transform.SetSiblingIndex(hintRect.GetSiblingIndex());

        RectTransform backdropRect = backdropObject.GetComponent<RectTransform>();
        backdropRect.anchorMin = hintRect.anchorMin;
        backdropRect.anchorMax = hintRect.anchorMax;
        backdropRect.anchoredPosition = hintRect.anchoredPosition;
        backdropRect.sizeDelta = hintRect.sizeDelta + new Vector2(24f, 10f);
        backdropRect.pivot = hintRect.pivot;

        _cameraHintBackdrop = backdropObject.GetComponent<Image>();
        _cameraHintBackdrop.color = new Color(0.44f, 0.08f, 0.72f, 0.42f);
        _cameraHintBackdrop.raycastTarget = false;
        ApplyHintLayout();
    }

    private void StartHintBackdropPulse()
    {
        if (_cameraHintBackdrop == null || !gameObject.activeInHierarchy)
        {
            return;
        }

        StopHintBackdropPulse();
        _hintBackdropPulseCoroutine = StartCoroutine(HintBackdropPulseCoroutine());
    }

    private void StopHintBackdropPulse()
    {
        if (_hintBackdropPulseCoroutine != null)
        {
            StopCoroutine(_hintBackdropPulseCoroutine);
            _hintBackdropPulseCoroutine = null;
        }

        if (_cameraHintBackdrop != null)
        {
            _cameraHintBackdrop.color = new Color(0.44f, 0.08f, 0.72f, 0.42f);
        }
    }

    private IEnumerator HintBackdropPulseCoroutine()
    {
        while (_cameraHintBackdrop != null && _cameraHintBackdrop.gameObject.activeInHierarchy)
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * 2.4f) + 1f) * 0.5f;
            Color from = new Color(0.34f, 0.05f, 0.62f, 0.36f);
            Color to = new Color(0.62f, 0.18f, 0.86f, 0.55f);
            _cameraHintBackdrop.color = Color.Lerp(from, to, pulse);
            yield return null;
        }
    }

    private void StartScanButtonPulse()
    {
        if (cameraScanButton == null || !cameraScanButton.gameObject.activeInHierarchy || _isScanning)
        {
            return;
        }

        StopScanButtonPulse();
        _scanButtonPulseCoroutine = StartCoroutine(ScanButtonPulseCoroutine(cameraScanButton.transform));
    }

    private void StopScanButtonPulse()
    {
        if (_scanButtonPulseCoroutine != null)
        {
            StopCoroutine(_scanButtonPulseCoroutine);
            _scanButtonPulseCoroutine = null;
        }

        if (cameraScanButton != null)
        {
            cameraScanButton.transform.localScale = Vector3.one;
        }
    }

    private IEnumerator ScanButtonPulseCoroutine(Transform target)
    {
        while (target != null && target.gameObject.activeInHierarchy && !_isScanning)
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * 3.2f) + 1f) * 0.5f;
            float scale = Mathf.Lerp(0.9f, 1.14f, pulse);
            target.localScale = new Vector3(scale, scale, 1f);

            Image glow = target.Find("PulseGlow")?.GetComponent<Image>();
            if (glow != null)
            {
                glow.color = Color.Lerp(
                    new Color(0.45f, 0.08f, 0.95f, 0.14f),
                    new Color(0.82f, 0.42f, 1f, 0.52f),
                    pulse);
                glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1.18f, pulse);
            }

            Image center = target.Find("InnerButton")?.GetComponent<Image>();
            if (center != null)
            {
                center.color = Color.Lerp(
                    new Color(1f, 1f, 1f, 0.88f),
                    new Color(1f, 0.95f, 1f, 1f),
                    pulse);
            }

            yield return null;
        }

        if (target != null)
        {
            target.localScale = Vector3.one;
            Image glow = target.Find("PulseGlow")?.GetComponent<Image>();
            if (glow != null)
            {
                glow.rectTransform.localScale = Vector3.one;
            }
        }
    }

    private IEnumerator PlayScanButtonPressAnimation()
    {
        if (cameraScanButton == null)
        {
            yield break;
        }

        Transform target = cameraScanButton.transform;
        float duration = 0.12f;
        float elapsed = 0f;
        while (elapsed < duration && target != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float scale = Mathf.Lerp(1f, 0.84f, Mathf.Sin(t * Mathf.PI));
            target.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        if (target != null)
        {
            target.localScale = Vector3.one;
        }
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = obj.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    private static RectTransform CreateAnchoredLine(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Color color)
    {
        RectTransform line = CreateRect(name, parent, anchorMin, anchorMax, color);
        line.sizeDelta = size;
        return line;
    }

    private static TMP_Text CreateText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, float fontSize, TextAlignmentOptions alignment)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateTextButton(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, string label)
    {
        RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, new Color(0.06f, 0.14f, 0.24f, 0.95f));
        Image image = rect.GetComponent<Image>();
        image.raycastTarget = true;

        Button button = rect.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 1f, 0.95f, 1f);
        colors.pressedColor = new Color(0.68f, 0.9f, 0.88f, 1f);
        button.colors = colors;

        TMP_Text text = CreateText("Label", rect, Vector2.zero, Vector2.one, 51f, TextAlignmentOptions.Center);
        text.text = GameLocalization.T(label);
        return button;
    }

    private static void ConfigureScanButtonVisual(Button button)
    {
        if (button == null)
        {
            return;
        }

        RectTransform rect = button.transform as RectTransform;
        if (rect != null)
        {
            rect.anchorMin = new Vector2(0.5f, 0.1f);
            rect.anchorMax = new Vector2(0.5f, 0.1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(ScanButtonSize, ScanButtonSize);
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        Image rootImage = button.GetComponent<Image>();
        if (rootImage != null)
        {
            rootImage.sprite = null;
            rootImage.color = new Color(1f, 1f, 1f, 0.01f);
            rootImage.raycastTarget = true;
        }

        RemoveGeneratedButtonChildren(button.transform);

        Image glow = CreateCircleImage("PulseGlow", button.transform, new Vector2(1.28f, 1.28f), new Color(0.55f, 0.18f, 1f, 0.26f));
        glow.raycastTarget = false;

        Image outer = CreateCircleImage("OuterRing", button.transform, Vector2.one, new Color(1f, 1f, 1f, 0.96f));
        outer.raycastTarget = false;

        Image middle = CreateCircleImage("InnerGap", button.transform, new Vector2(0.78f, 0.78f), new Color(0.02f, 0.03f, 0.05f, 0.62f));
        middle.raycastTarget = false;

        Image center = CreateCircleImage("InnerButton", button.transform, new Vector2(0.58f, 0.58f), new Color(1f, 1f, 1f, 0.95f));
        center.raycastTarget = false;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.92f, 1f, 0.98f, 1f);
        colors.pressedColor = new Color(0.78f, 0.9f, 0.88f, 1f);
        colors.disabledColor = new Color(1f, 1f, 1f, 0.35f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.transition = Selectable.Transition.ColorTint;
    }

    private static void RemoveGeneratedButtonChildren(Transform root)
    {
        string[] generatedNames = { "PulseGlow", "OuterRing", "InnerGap", "InnerButton", "Label" };
        foreach (string childName in generatedNames)
        {
            Transform child = root.Find(childName);
            if (child != null)
            {
                Destroy(child.gameObject);
            }
        }
    }

    private static Image CreateCircleImage(string name, Transform parent, Vector2 scale, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(ScanButtonSize * scale.x, ScanButtonSize * scale.y);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Image image = obj.GetComponent<Image>();
        image.sprite = GetGeneratedCircleSprite();
        image.color = color;
        image.preserveAspect = true;
        return image;
    }

    private static Sprite GetGeneratedCircleSprite()
    {
        if (_generatedCircleSprite != null)
        {
            return _generatedCircleSprite;
        }

        const int size = 96;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = (size - 2) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float alpha = Mathf.Clamp01(radius + 0.5f - distance);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        _generatedCircleSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return _generatedCircleSprite;
    }
}
