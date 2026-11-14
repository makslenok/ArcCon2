using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Управляет бонусной мини-игрой с калькулятором, чековой уликой и наградой к статистике.
/// </summary>
public class CalculatorClueMiniGame : MonoBehaviour
{
    private const string DefaultRussianReceiptSpritePath = "PhoneGame/Calc/\u0427\u0435\u043A \u043E\u0442 \u043A\u0430\u043B\u044C\u043A\u0443\u043B\u044F\u0442\u043E\u0440\u0430";
    private const string DefaultEnglishReceiptSpritePath = "PhoneGame/Calc/\u0427\u0435\u043A(English)";
    private const string DefaultGermanReceiptSpritePath = "PhoneGame/Calc/\u0427\u0435\u043A(Deutch)";

    [Header("Scene View")]
    [SerializeField] private Image sceneBackgroundImage;
    [SerializeField] private string calculatorSceneBackgroundPath = "PhoneGame/Calc/Фон для калькулятора";
    [SerializeField] private string fallbackBackgroundName = "MarkRoom";
    [SerializeField] private GameObject calculatorHotspot;
    [SerializeField] private TMP_Text sceneHintText;

    [Header("Calculator UI")]
    [SerializeField] private GameObject calculatorUiRoot;
    [SerializeField] private TMP_Text calculatorDisplayText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private int maxCodeLength = 4;
    [SerializeField] private string correctCode = "1508";
    [SerializeField] private int maxWrongAttempts = 4;
    [SerializeField] private string calculatorClickSoundName = "Click calc";

    [Header("Receipt UI")]
    [SerializeField] private GameObject receiptPanel;
    [SerializeField] private TMP_Text receiptText;
    [SerializeField] private TMP_Text receiptStatusText;
    [SerializeField] private string russianReceiptSpritePath = DefaultRussianReceiptSpritePath;
    [SerializeField] private string englishReceiptSpritePath = DefaultEnglishReceiptSpritePath;
    [SerializeField] private string germanReceiptSpritePath = DefaultGermanReceiptSpritePath;

    [Header("Solved Reveal")]
    [SerializeField] private string solvedBannerText = "Звёзды к вам благосклонны";
    [SerializeField] private Vector2 solvedBannerAnchoredPosition = new Vector2(0f, 545f);
    [SerializeField] private Vector2 solvedBannerSize = new Vector2(360f, 48f);
    [SerializeField] private float solvedBannerFontSize = 21f;
    [SerializeField] private float solvedBannerFadeInDuration = 0.22f;
    [SerializeField] private float solvedBannerHoldDuration = 1.25f;
    [SerializeField] private float solvedBannerFadeOutDuration = 0.38f;
    [SerializeField] private float calculatorSlideDistance = 950f;
    [SerializeField] private float calculatorSlideDuration = 0.85f;

    [Header("Reward / Journal")]
    [SerializeField] private int starFavorReward = 5;
    [SerializeField] private string journalClueId = "journal_clue_1";
    [SerializeField] private string journalClueText =
        "Виктор С. — телефон для связи. Спросите у Аркадия.";

    [Header("Return")]
    [SerializeField] private string returnSceneName = SceneNames.Game;
    [SerializeField] private bool autoReturnAfterSolve = false;
    [SerializeField] private float autoReturnDelay = 2f;

    private const string JournalCluePrefixKey = "journal_entry_";
    private const string JournalClueUnlockedPrefixKey = "journal_unlocked_";

    private string _enteredCode = string.Empty;
    private bool _isSolved;
    private int _wrongAttempts;
    private Coroutine _autoReturnCoroutine;
    private Coroutine _revealCoroutine;
    private Coroutine _bannerCoroutine;
    private bool _rewardGrantedThisRun;
    private bool _clueUnlockedThisRun;
    private RectTransform _calculatorUiRect;
    private Vector2 _calculatorUiStartPosition;
    private GameObject _solvedBannerRoot;
    private CanvasGroup _solvedBannerCanvasGroup;
    private TMP_Text _solvedBannerLabel;
    private Image _receiptPanelImage;
    private GameObject _outsideCalculatorCloseTarget;
    private AudioClip _calculatorClickClip;
    private MiniGameAssistUi _assistUi;
    private Button _hintButton;
    private Button _continueButton;
    private int _hintLevel;
    private string _statusMessage = string.Empty;
    private bool _returningToStory;

    private void Start()
    {
        GameLocalization.LanguageChanged += HandleLanguageChanged;
        GameLocalization.ApplyToScene();

        ValidateCodeSetup();
        _isSolved = GameSaveSystem.GetScopedInt(GameSaveSystem.CalculatorMiniGameSolvedKey) == 1;
        CacheInitialLayout();
        PrepareOutsideCalculatorCloseTarget();
        PrepareSolvedBanner();
        PrepareReceiptClickTarget();
        LoadStoryBackground();
        _assistUi = MiniGameAssistUi.Create(this, sceneHintText != null ? sceneHintText : calculatorDisplayText);
        if (_assistUi != null)
        {
            _hintButton = _assistUi.AddAction(RequestHint);
            _continueButton = _assistUi.AddAction(ReturnToStory);
        }
        EnterSceneMode();
        if (_isSolved)
        {
            ShowReceipt();
        }
        RefreshAssistance();
    }

    private void OnDestroy()
    {
        GameLocalization.LanguageChanged -= HandleLanguageChanged;
        _assistUi?.Destroy();
    }

    private void Update()
    {
        if (_returningToStory) return;
        _assistUi?.RefreshLayout();
        if (MiniGameAssistUi.IsHintPressed())
        {
            RequestHint();
        }
        if (calculatorUiRoot == null || !calculatorUiRoot.activeInHierarchy || _isSolved)
        {
            return;
        }
        int digit = MiniGameAssistUi.ReadDigit();
        if (digit >= 0)
        {
            OnDigitPressed(digit);
        }
        if (MiniGameAssistUi.IsBackspacePressed()) OnBackspacePressed();
        if (MiniGameAssistUi.IsClearPressed()) OnClearPressed();
        if (MiniGameAssistUi.IsSubmitPressed()) SubmitCode();
        if (MiniGameAssistUi.IsEscapePressed()) CloseCalculatorUi();
    }

    private void ValidateCodeSetup()
    {
        if (string.IsNullOrWhiteSpace(correctCode) || correctCode.Length > 12)
        {
            correctCode = "1508";
        }
        foreach (char character in correctCode)
        {
            if (character < '0' || character > '9')
            {
                correctCode = "1508";
                break;
            }
        }
        maxCodeLength = correctCode.Length;
    }

    public void OnCalculatorClicked()
    {
        if (_returningToStory) return;
        if (_isSolved)
        {
            SetCalculatorUiVisible(false);
            ShowReceipt();
            return;
        }
        SetCalculatorUiVisible(true);

        if (_calculatorUiRect != null)
        {
            _calculatorUiRect.anchoredPosition = _calculatorUiStartPosition;
        }

        if (receiptPanel != null)
        {
            receiptPanel.SetActive(false);
        }

        SetSolvedBannerVisible(false);

        RefreshCalculatorDisplay();
        SetStatus(GetHintMessage());
        RefreshAssistance();
    }

    public void CloseCalculatorUi()
    {
        SetCalculatorUiVisible(false);
        RefreshAssistance();
    }

    public void OnDigitPressed(int digit)
    {
        PlayCalculatorClick();

        if (_returningToStory || _isSolved || digit < 0 || digit > 9 || _enteredCode.Length >= maxCodeLength)
        {
            return;
        }

        _enteredCode += digit.ToString();
        RefreshCalculatorDisplay();

        if (_enteredCode.Length == maxCodeLength)
        {
            SubmitCodeInternal();
        }
    }

    public void OnClearPressed()
    {
        PlayCalculatorClick();

        if (_isSolved)
        {
            return;
        }

        _enteredCode = string.Empty;
        RefreshCalculatorDisplay();
        SetStatus(GetHintMessage());
    }

    public void OnBackspacePressed()
    {
        PlayCalculatorClick();

        if (_isSolved || _enteredCode.Length == 0)
        {
            return;
        }

        _enteredCode = _enteredCode.Substring(0, _enteredCode.Length - 1);
        RefreshCalculatorDisplay();
    }

    public void SubmitCode()
    {
        PlayCalculatorClick();
        SubmitCodeInternal();
    }

    private void SubmitCodeInternal()
    {
        if (_returningToStory) return;
        if (_isSolved)
        {
            return;
        }

        if (_enteredCode == correctCode)
        {
            OnSolved();
            return;
        }

        if (_enteredCode.Length < maxCodeLength)
        {
            SetStatus(MiniGameAssistUi.Localized("Введите все цифры кода.", "Enter all code digits.", "Gib alle Ziffern des Codes ein."));
            return;
        }

        _enteredCode = string.Empty;
        RefreshCalculatorDisplay();
        _wrongAttempts++;

        _hintLevel = Mathf.Max(_hintLevel, _wrongAttempts >= Mathf.Max(1, maxWrongAttempts) ? 3 : Mathf.Min(2, _wrongAttempts));
        SetStatus(MiniGameAssistUi.Localized("Пока не подошло. Попытки не ограничены. ", "No match yet. You can keep trying. ", "Noch nicht richtig. Du kannst weiter versuchen. ") + GetHintMessage());
    }

    public void RequestHint()
    {
        if (_isSolved)
        {
            return;
        }
        _hintLevel = Mathf.Min(3, _hintLevel + 1);
        SetStatus(GetHintMessage());
    }

    private string GetHintMessage()
    {
        if (_hintLevel >= 3)
        {
            return MiniGameAssistUi.Localized("Подсказка: введите ", "Hint: enter ", "Hinweis: gib ") + correctCode + ".";
        }
        if (_hintLevel == 2)
        {
            return MiniGameAssistUi.Localized("Посмотрите дату на табличке. Сначала день, затем месяц, без года.", "Read the plaque's date. Day first, then month, without the year.", "Lies das Datum auf dem Schild. Zuerst Tag, dann Monat, ohne Jahr.");
        }
        if (_hintLevel == 1 && correctCode.Length == 4)
        {
            return MiniGameAssistUi.Localized("Формат ДДММ: например, 3 февраля — 0302. Нужна дата основания лавки.", "Use DDMM: for example, February 3 is 0302. Find the shop's founding date.", "Format TTMM: z. B. ist der 3. Februar 0302. Gesucht ist das Gründungsdatum des Ladens.");
        }
        return GameLocalization.T("Введите день и месяц основания лавки.");
    }

    private void SetStatus(string message)
    {
        _statusMessage = message;
        SetText(statusText, message);
        RefreshAssistance();
    }

    private void RefreshAssistance()
    {
        if (_assistUi == null)
        {
            return;
        }
        bool calculatorOpen = calculatorUiRoot != null && calculatorUiRoot.activeInHierarchy;
        string message;
        if (_isSolved)
        {
            message = MiniGameAssistUi.Localized("Улика сохранена в журнале. Нажмите на чек или «Продолжить».", "Clue saved to your journal. Tap the receipt or Continue.", "Der Hinweis ist im Journal gespeichert. Tippe auf den Beleg oder Weiter.");
        }
        else if (calculatorOpen)
        {
            message = string.IsNullOrWhiteSpace(_statusMessage) ? GetHintMessage() : _statusMessage;
        }
        else
        {
            message = MiniGameAssistUi.Localized("Нажмите на калькулятор. Изучите табличку и разгадайте код — время не ограничено.", "Tap the calculator. Read the plaque and solve the code — there is no time limit.", "Tippe auf den Taschenrechner. Lies das Schild und löse den Code — ohne Zeitlimit.");
            if (_hintLevel > 0)
            {
                message = GetHintMessage();
            }
        }
        _assistUi.SetMessage(message);
        MiniGameAssistUi.SetAction(_hintButton, MiniGameAssistUi.Localized("Подсказка", "Hint", "Hinweis"), !_isSolved);
        MiniGameAssistUi.SetAction(_continueButton, _isSolved
            ? MiniGameAssistUi.Localized("Продолжить", "Continue", "Weiter")
            : MiniGameAssistUi.Localized("Вернуться в сюжет", "Return to story", "Zur Geschichte"));
        _assistUi.BringToFront();
    }

    private void PlayCalculatorClick()
    {
        if (_calculatorClickClip == null)
        {
            _calculatorClickClip = GameResourceLoader.LoadSound(calculatorClickSoundName);
        }

        if (_calculatorClickClip != null)
        {
            ResponsiveSettingsMenuLayout.PlaySoundClip(_calculatorClickClip, transform.position);
        }
    }

    public void ShowReceipt()
    {
        if (calculatorHotspot != null)
        {
            calculatorHotspot.SetActive(false);
        }

        if (receiptPanel != null)
        {
            receiptPanel.SetActive(true);
            PutReceiptBehindCalculator();
        }

        HideReceiptPlaceholders();
        ApplyReceiptLocalization();
        SetText(receiptText, string.Empty);
        SetText(receiptStatusText, string.Empty);
        SetText(sceneHintText, string.Empty);
        _statusMessage = string.Empty;
        SetText(statusText, string.Empty);
        RefreshAssistance();
    }

    public void ReturnToStory()
    {
        if (_returningToStory || (_isSolved && _revealCoroutine != null))
        {
            return;
        }
        _returningToStory = true;
        GameSaveSystem.PrepareStoryReturn();
        string targetScene = GameSaveSystem.GetSavedSceneName(returnSceneName);
        SceneTransitionFader.LoadScene(targetScene);
    }

    private void OnSolved()
    {
        _isSolved = true;
        GameSaveSystem.SetScopedInt(GameSaveSystem.CalculatorMiniGameSolvedKey, 1, saveImmediately: false);
        _rewardGrantedThisRun = AddStarFavorRewardOnce();
        _clueUnlockedThisRun = UnlockJournalClueOnce();
        GameSaveSystem.Flush();

        SetText(calculatorDisplayText, correctCode);
        ShowReceipt();
        ShowSolvedBanner();
        SlideCalculatorDown();

        if (autoReturnAfterSolve)
        {
            if (_autoReturnCoroutine != null)
            {
                StopCoroutine(_autoReturnCoroutine);
            }

            _autoReturnCoroutine = StartCoroutine(AutoReturnCoroutine());
        }
    }

    private bool AddStarFavorRewardOnce()
    {
        if (GameSaveSystem.GetScopedInt(GameSaveSystem.CalculatorMiniGameRewardGivenKey) == 1)
        {
            return false;
        }

        int currentStarFavor = GameSaveSystem.GetScopedInt(GameSaveSystem.StarFavorKey);
        GameSaveSystem.SetScopedInt(GameSaveSystem.StarFavorKey, currentStarFavor + starFavorReward, saveImmediately: false);
        GameSaveSystem.SetScopedInt(GameSaveSystem.CalculatorMiniGameRewardGivenKey, 1, saveImmediately: false);
        return true;
    }

    private bool UnlockJournalClueOnce()
    {
        if (GameSaveSystem.GetScopedInt(JournalClueUnlockedPrefixKey + journalClueId) == 1)
        {
            return false;
        }

        GameSaveSystem.SetScopedInt(JournalClueUnlockedPrefixKey + journalClueId, 1, saveImmediately: false);
        GameSaveSystem.SetScopedString(JournalCluePrefixKey + journalClueId, journalClueText, saveImmediately: false);
        return true;
    }

    private void LoadStoryBackground()
    {
        if (sceneBackgroundImage == null)
        {
            return;
        }

        Sprite bg = GameResourceLoader.LoadSprite(calculatorSceneBackgroundPath);

        if (bg == null && !string.IsNullOrEmpty(fallbackBackgroundName))
        {
            bg = GameResourceLoader.LoadBackgroundSprite(fallbackBackgroundName);
        }

        if (bg != null)
        {
            sceneBackgroundImage.sprite = bg;
        }
    }

    private void EnterSceneMode()
    {
        if (_revealCoroutine != null)
        {
            StopCoroutine(_revealCoroutine);
            _revealCoroutine = null;
        }

        SetCalculatorUiVisible(false);

        if (_calculatorUiRect != null)
        {
            _calculatorUiRect.anchoredPosition = _calculatorUiStartPosition;
        }

        if (receiptPanel != null)
        {
            receiptPanel.SetActive(false);
        }

        SetSolvedBannerVisible(false);

        if (calculatorHotspot != null)
        {
            calculatorHotspot.SetActive(true);
        }

        SetText(sceneHintText, string.Empty);
        SetText(statusText, string.Empty);
    }

    private void RefreshCalculatorDisplay()
    {
        if (calculatorDisplayText == null)
        {
            return;
        }

        calculatorDisplayText.text = _enteredCode.PadRight(maxCodeLength, '_');
    }

    private void SetText(TMP_Text target, string value)
    {
        if (target != null)
        {
            target.text = GameLocalization.T(value);
        }
    }

    private void HandleLanguageChanged()
    {
        GameLocalization.ApplyToScene();
        if (_solvedBannerLabel != null && _solvedBannerRoot != null && _solvedBannerRoot.activeSelf)
        {
            _solvedBannerLabel.text = GameLocalization.T(solvedBannerText);
        }

        ApplyReceiptLocalization();
        _statusMessage = GetHintMessage();
        SetText(statusText, _statusMessage);
        RefreshAssistance();
    }

    private IEnumerator AutoReturnCoroutine()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, autoReturnDelay));
        while (_revealCoroutine != null)
        {
            yield return null;
        }
        ReturnToStory();
    }

    private void CacheInitialLayout()
    {
        _calculatorUiRect = calculatorUiRoot != null ? calculatorUiRoot.transform as RectTransform : null;
        if (_calculatorUiRect != null)
        {
            _calculatorUiStartPosition = _calculatorUiRect.anchoredPosition;
        }

        _receiptPanelImage = receiptPanel != null ? receiptPanel.GetComponent<Image>() : null;
    }

    private void PrepareOutsideCalculatorCloseTarget()
    {
        if (_outsideCalculatorCloseTarget != null || calculatorUiRoot == null)
        {
            return;
        }

        RectTransform parentRect = calculatorUiRoot.transform.parent as RectTransform;
        if (parentRect == null)
        {
            return;
        }

        _outsideCalculatorCloseTarget = new GameObject("OutsideCalculatorCloseTarget", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        _outsideCalculatorCloseTarget.transform.SetParent(parentRect, false);

        RectTransform targetRect = _outsideCalculatorCloseTarget.transform as RectTransform;
        targetRect.anchorMin = Vector2.zero;
        targetRect.anchorMax = Vector2.one;
        targetRect.offsetMin = Vector2.zero;
        targetRect.offsetMax = Vector2.zero;
        targetRect.pivot = new Vector2(0.5f, 0.5f);

        Image targetImage = _outsideCalculatorCloseTarget.GetComponent<Image>();
        targetImage.color = new Color(1f, 1f, 1f, 0f);
        targetImage.raycastTarget = true;

        Button targetButton = _outsideCalculatorCloseTarget.GetComponent<Button>();
        targetButton.transition = Selectable.Transition.None;
        targetButton.targetGraphic = targetImage;
        targetButton.onClick.RemoveListener(CloseCalculatorUi);
        targetButton.onClick.AddListener(CloseCalculatorUi);

        _outsideCalculatorCloseTarget.transform.SetSiblingIndex(calculatorUiRoot.transform.GetSiblingIndex());
        calculatorUiRoot.transform.SetAsLastSibling();
        _outsideCalculatorCloseTarget.SetActive(false);
    }

    private void SetCalculatorUiVisible(bool visible)
    {
        if (calculatorUiRoot != null)
        {
            calculatorUiRoot.SetActive(visible);
            if (visible)
            {
                calculatorUiRoot.transform.SetAsLastSibling();
            }
        }

        if (_outsideCalculatorCloseTarget != null)
        {
            _outsideCalculatorCloseTarget.SetActive(visible);
            if (visible && calculatorUiRoot != null)
            {
                _outsideCalculatorCloseTarget.transform.SetSiblingIndex(calculatorUiRoot.transform.GetSiblingIndex());
                calculatorUiRoot.transform.SetAsLastSibling();
            }
        }
    }

    private void PrepareSolvedBanner()
    {
        if (_solvedBannerRoot != null)
        {
            return;
        }

        RectTransform canvasRect = GetComponentInParent<Canvas>()?.transform as RectTransform;
        if (canvasRect == null && sceneBackgroundImage != null)
        {
            canvasRect = sceneBackgroundImage.canvas?.transform as RectTransform;
        }

        if (canvasRect == null)
        {
            return;
        }

        _solvedBannerRoot = new GameObject("SolvedBanner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        _solvedBannerRoot.transform.SetParent(canvasRect, false);
        _solvedBannerCanvasGroup = _solvedBannerRoot.GetComponent<CanvasGroup>();

        RectTransform bannerRect = _solvedBannerRoot.transform as RectTransform;
        bannerRect.anchorMin = new Vector2(0.5f, 0.5f);
        bannerRect.anchorMax = new Vector2(0.5f, 0.5f);
        bannerRect.pivot = new Vector2(0.5f, 0.5f);
        bannerRect.anchoredPosition = solvedBannerAnchoredPosition;
        bannerRect.sizeDelta = solvedBannerSize;

        Image bannerImage = _solvedBannerRoot.GetComponent<Image>();
        bannerImage.color = new Color(0.065f, 0.045f, 0.03f, 0.92f);
        bannerImage.raycastTarget = false;

        GameObject labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(_solvedBannerRoot.transform, false);

        RectTransform labelRect = labelObject.transform as RectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(18f, 0f);
        labelRect.offsetMax = new Vector2(-18f, 0f);

        _solvedBannerLabel = labelObject.AddComponent<TextMeshProUGUI>();
        _solvedBannerLabel.alignment = TextAlignmentOptions.Center;
        _solvedBannerLabel.color = new Color(0.96f, 0.84f, 0.58f, 1f);
        _solvedBannerLabel.fontSize = solvedBannerFontSize;
        _solvedBannerLabel.textWrappingMode = TextWrappingModes.NoWrap;
        _solvedBannerLabel.raycastTarget = false;

        SetSolvedBannerVisible(false);
    }

    private void PrepareReceiptClickTarget()
    {
        if (receiptPanel == null)
        {
            return;
        }

        Button receiptButton = receiptPanel.GetComponent<Button>();
        if (receiptButton == null)
        {
            receiptButton = receiptPanel.AddComponent<Button>();
        }

        receiptButton.onClick.RemoveListener(ReturnToStory);
        receiptButton.onClick.AddListener(ReturnToStory);

        HideReceiptPlaceholders();
    }

    private void ApplyReceiptLocalization()
    {
        if (receiptPanel == null)
        {
            return;
        }

        if (_receiptPanelImage == null)
        {
            _receiptPanelImage = receiptPanel.GetComponent<Image>();
        }

        if (_receiptPanelImage == null)
        {
            return;
        }

        Sprite receiptSprite = GameResourceLoader.LoadSprite(GetReceiptSpritePath());
        if (receiptSprite != null)
        {
            _receiptPanelImage.sprite = receiptSprite;
            _receiptPanelImage.preserveAspect = true;
            _receiptPanelImage.SetAllDirty();
        }
    }

    private string GetReceiptSpritePath()
    {
        if (GameLocalization.IsEnglish)
        {
            return string.IsNullOrWhiteSpace(englishReceiptSpritePath) ? DefaultEnglishReceiptSpritePath : englishReceiptSpritePath;
        }

        if (GameLocalization.IsGerman)
        {
            return string.IsNullOrWhiteSpace(germanReceiptSpritePath) ? DefaultGermanReceiptSpritePath : germanReceiptSpritePath;
        }

        return string.IsNullOrWhiteSpace(russianReceiptSpritePath) ? DefaultRussianReceiptSpritePath : russianReceiptSpritePath;
    }

    private void HideReceiptPlaceholders()
    {
        if (receiptText != null)
        {
            receiptText.gameObject.SetActive(false);
        }

        if (receiptStatusText != null)
        {
            receiptStatusText.gameObject.SetActive(false);
        }

        if (receiptPanel == null)
        {
            return;
        }

        Button[] childButtons = receiptPanel.GetComponentsInChildren<Button>(true);
        foreach (Button childButton in childButtons)
        {
            if (childButton != null && childButton.gameObject != receiptPanel)
            {
                childButton.gameObject.SetActive(false);
            }
        }
    }

    private void PutReceiptBehindCalculator()
    {
        if (receiptPanel == null || calculatorUiRoot == null)
        {
            return;
        }

        Transform receiptTransform = receiptPanel.transform;
        Transform calculatorTransform = calculatorUiRoot.transform;
        if (receiptTransform.parent != calculatorTransform.parent)
        {
            return;
        }

        int calculatorIndex = calculatorTransform.GetSiblingIndex();
        receiptTransform.SetSiblingIndex(Mathf.Max(0, calculatorIndex - 1));
        calculatorTransform.SetAsLastSibling();
    }

    private void ShowSolvedBanner()
    {
        PrepareSolvedBanner();
        if (_solvedBannerLabel != null)
        {
            _solvedBannerLabel.text = GameLocalization.T(solvedBannerText);
        }

        if (_bannerCoroutine != null)
        {
            StopCoroutine(_bannerCoroutine);
        }

        _bannerCoroutine = StartCoroutine(SolvedBannerCoroutine());
    }

    private void SetSolvedBannerVisible(bool visible)
    {
        if (_solvedBannerRoot == null)
        {
            return;
        }

        if (!visible && _bannerCoroutine != null)
        {
            StopCoroutine(_bannerCoroutine);
            _bannerCoroutine = null;
        }

        _solvedBannerRoot.SetActive(visible);
        if (_solvedBannerCanvasGroup != null)
        {
            _solvedBannerCanvasGroup.alpha = visible ? 1f : 0f;
        }

        if (visible)
        {
            _solvedBannerRoot.transform.SetAsLastSibling();
        }
    }

    private IEnumerator SolvedBannerCoroutine()
    {
        if (_solvedBannerRoot == null)
        {
            yield break;
        }

        RectTransform bannerRect = _solvedBannerRoot.transform as RectTransform;
        _solvedBannerRoot.SetActive(true);
        _solvedBannerRoot.transform.SetAsLastSibling();

        if (_solvedBannerCanvasGroup != null)
        {
            _solvedBannerCanvasGroup.alpha = 0f;
        }

        if (bannerRect != null)
        {
            bannerRect.localScale = Vector3.one * 0.92f;
        }

        yield return AnimateSolvedBanner(0f, 1f, 0.92f, 1f, solvedBannerFadeInDuration);
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, solvedBannerHoldDuration));
        yield return AnimateSolvedBanner(1f, 0f, 1f, 0.96f, solvedBannerFadeOutDuration);

        _solvedBannerRoot.SetActive(false);
        if (bannerRect != null)
        {
            bannerRect.localScale = Vector3.one;
        }

        _bannerCoroutine = null;
    }

    private IEnumerator AnimateSolvedBanner(float fromAlpha, float toAlpha, float fromScale, float toScale, float duration)
    {
        RectTransform bannerRect = _solvedBannerRoot != null ? _solvedBannerRoot.transform as RectTransform : null;
        duration = Mathf.Max(0.01f, duration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = 1f - Mathf.Pow(1f - t, 3f);

            if (_solvedBannerCanvasGroup != null)
            {
                _solvedBannerCanvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, t);
            }

            if (bannerRect != null)
            {
                float scale = Mathf.Lerp(fromScale, toScale, t);
                bannerRect.localScale = Vector3.one * scale;
            }

            yield return null;
        }

        if (_solvedBannerCanvasGroup != null)
        {
            _solvedBannerCanvasGroup.alpha = toAlpha;
        }

        if (bannerRect != null)
        {
            bannerRect.localScale = Vector3.one * toScale;
        }
    }

    private void SlideCalculatorDown()
    {
        if (_calculatorUiRect == null)
        {
            return;
        }

        if (_revealCoroutine != null)
        {
            StopCoroutine(_revealCoroutine);
        }

        Vector2 targetPosition = _calculatorUiStartPosition + Vector2.down * calculatorSlideDistance;
        _revealCoroutine = StartCoroutine(SlideCalculatorCoroutine(targetPosition));
    }

    private IEnumerator SlideCalculatorCoroutine(Vector2 targetPosition)
    {
        Vector2 startPosition = _calculatorUiRect.anchoredPosition;
        float duration = Mathf.Max(0.01f, calculatorSlideDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = 1f - Mathf.Pow(1f - t, 3f);
            _calculatorUiRect.anchoredPosition = Vector2.LerpUnclamped(startPosition, targetPosition, t);
            yield return null;
        }

        _calculatorUiRect.anchoredPosition = targetPosition;
        _revealCoroutine = null;
    }
}
