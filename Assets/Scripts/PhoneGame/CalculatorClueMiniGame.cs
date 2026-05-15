using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Управляет бонусной мини-игрой с калькулятором, чековой уликой и наградой к статистике.
/// </summary>
public class CalculatorClueMiniGame : MonoBehaviour
{
    [Header("Scene View")]
    [SerializeField] private Image sceneBackgroundImage;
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

    [Header("Receipt UI")]
    [SerializeField] private GameObject receiptPanel;
    [SerializeField] private TMP_Text receiptText;
    [SerializeField] private TMP_Text receiptStatusText;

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
    [SerializeField] private string returnSceneName = "Game";
    [SerializeField] private bool autoReturnAfterSolve = false;
    [SerializeField] private float autoReturnDelay = 2f;

    private const string JournalCluePrefixKey = "journal_entry_";
    private const string JournalClueUnlockedPrefixKey = "journal_unlocked_";

    private string _enteredCode = string.Empty;
    private bool _isSolved;
    private int _wrongAttempts;
    private bool _isFailedOut;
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

    private void Start()
    {
        GameLocalization.LanguageChanged += HandleLanguageChanged;
        GameLocalization.ApplyToScene();

        _isSolved = false;
        CacheInitialLayout();
        PrepareSolvedBanner();
        PrepareReceiptClickTarget();
        LoadStoryBackground();
        EnterSceneMode();
    }

    private void OnDestroy()
    {
        GameLocalization.LanguageChanged -= HandleLanguageChanged;
    }

    public void OnCalculatorClicked()
    {
        if (calculatorUiRoot != null)
        {
            calculatorUiRoot.SetActive(true);
        }

        if (_calculatorUiRect != null)
        {
            _calculatorUiRect.anchoredPosition = _calculatorUiStartPosition;
        }

        if (receiptPanel != null)
        {
            receiptPanel.SetActive(false);
        }

        SetSolvedBannerVisible(false);

        if (_isSolved)
        {
            SetText(statusText, "Код уже разгадан. Нажмите на чек, чтобы продолжить.");
            SetText(calculatorDisplayText, "DONE");
            return;
        }

        _enteredCode = string.Empty;
        RefreshCalculatorDisplay();
        SetText(statusText, "Введите день и месяц основания лавки.");
    }

    public void CloseCalculatorUi()
    {
        if (calculatorUiRoot != null)
        {
            calculatorUiRoot.SetActive(false);
        }
    }

    public void OnDigitPressed(int digit)
    {
        if (_isSolved || _isFailedOut || _enteredCode.Length >= maxCodeLength)
        {
            return;
        }

        _enteredCode += Mathf.Clamp(digit, 0, 9).ToString();
        RefreshCalculatorDisplay();

        if (_enteredCode.Length == maxCodeLength)
        {
            SubmitCode();
        }
    }

    public void OnClearPressed()
    {
        if (_isSolved || _isFailedOut)
        {
            return;
        }

        _enteredCode = string.Empty;
        RefreshCalculatorDisplay();
        SetText(statusText, string.Empty);
    }

    public void OnBackspacePressed()
    {
        if (_isSolved || _isFailedOut || _enteredCode.Length == 0)
        {
            return;
        }

        _enteredCode = _enteredCode.Substring(0, _enteredCode.Length - 1);
        RefreshCalculatorDisplay();
    }

    public void SubmitCode()
    {
        if (_isFailedOut)
        {
            return;
        }

        if (_isSolved)
        {
            ShowReceipt();
            ShowSolvedBanner();
            SlideCalculatorDown();
            return;
        }

        if (_enteredCode == correctCode)
        {
            OnSolved();
            return;
        }

        if (_enteredCode.Length < maxCodeLength)
        {
            SetText(statusText, "Введите полный код.");
            return;
        }

        _enteredCode = string.Empty;
        RefreshCalculatorDisplay();
        _wrongAttempts++;

        if (_wrongAttempts >= Mathf.Max(1, maxWrongAttempts))
        {
            FailOutWithoutReward();
            return;
        }

        SetText(statusText, "Неверный код. Попробуйте ещё раз.");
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
        SetText(receiptText, string.Empty);
        SetText(receiptStatusText, string.Empty);
        SetText(sceneHintText, string.Empty);
        SetText(statusText, string.Empty);
    }

    public void ReturnToStory()
    {
        string targetScene = GameSaveSystem.GetSavedSceneName(returnSceneName);
        SceneTransitionFader.LoadScene(targetScene);
    }

    private void OnSolved()
    {
        if (_isFailedOut)
        {
            return;
        }

        _isSolved = true;
        PlayerPrefs.SetInt(GetScopedKey(GameSaveSystem.CalculatorMiniGameSolvedKey), 1);
        _rewardGrantedThisRun = AddStarFavorRewardOnce();
        _clueUnlockedThisRun = UnlockJournalClueOnce();
        PlayerPrefs.Save();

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

    private void FailOutWithoutReward()
    {
        _isFailedOut = true;
        _enteredCode = string.Empty;
        RefreshCalculatorDisplay();
        SetText(statusText, string.Empty);
        PlayerPrefs.SetString(GameSaveSystem.ContinueLabelKey, "scene2_room");
        PlayerPrefs.SetInt(GameSaveSystem.LoadFromSaveFlagKey, 0);
        PlayerPrefs.Save();
        ReturnToStory();
    }

    private bool AddStarFavorRewardOnce()
    {
        if (PlayerPrefs.GetInt(GetScopedKey(GameSaveSystem.CalculatorMiniGameRewardGivenKey), 0) == 1)
        {
            return false;
        }

        string starFavorKey = GetScopedKey(GameSaveSystem.StarFavorKey);
        int currentStarFavor = PlayerPrefs.GetInt(starFavorKey, 0);
        PlayerPrefs.SetInt(starFavorKey, currentStarFavor + starFavorReward);
        PlayerPrefs.SetInt(GetScopedKey(GameSaveSystem.CalculatorMiniGameRewardGivenKey), 1);
        return true;
    }

    private bool UnlockJournalClueOnce()
    {
        string unlockedKey = GetScopedKey(JournalClueUnlockedPrefixKey + journalClueId);
        if (PlayerPrefs.GetInt(unlockedKey, 0) == 1)
        {
            return false;
        }

        PlayerPrefs.SetInt(unlockedKey, 1);
        PlayerPrefs.SetString(GetScopedKey(JournalCluePrefixKey + journalClueId), journalClueText);
        return true;
    }

    private void LoadStoryBackground()
    {
        if (sceneBackgroundImage == null)
        {
            return;
        }

        string backgroundName = PlayerPrefs.GetString(GetScopedKey(GameSaveSystem.MiniGameLaunchBackgroundKey), string.Empty);
        if (string.IsNullOrWhiteSpace(backgroundName))
        {
            backgroundName = PlayerPrefs.GetString(GetScopedKey(GameSaveSystem.SaveBackgroundKey), fallbackBackgroundName);
        }

        Sprite bg = Resources.Load<Sprite>("Background/" + backgroundName);

        if (bg == null && !string.IsNullOrEmpty(fallbackBackgroundName))
        {
            bg = Resources.Load<Sprite>("Background/" + fallbackBackgroundName);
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

        if (calculatorUiRoot != null)
        {
            calculatorUiRoot.SetActive(false);
        }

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

        calculatorDisplayText.text = string.IsNullOrEmpty(_enteredCode) ? "----" : _enteredCode;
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
    }

    private static string GetScopedKey(string baseKey)
    {
        return GameSaveSystem.GetScopedKey(baseKey);
    }

    private IEnumerator AutoReturnCoroutine()
    {
        yield return new WaitForSeconds(Mathf.Max(0f, autoReturnDelay));
        ReturnToStory();
    }

    private void CacheInitialLayout()
    {
        _calculatorUiRect = calculatorUiRoot != null ? calculatorUiRoot.transform as RectTransform : null;
        if (_calculatorUiRect != null)
        {
            _calculatorUiStartPosition = _calculatorUiRect.anchoredPosition;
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

        int calculatorIndex = calculatorUiRoot.transform.GetSiblingIndex();
        receiptPanel.transform.SetSiblingIndex(calculatorIndex);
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
        yield return new WaitForSeconds(Mathf.Max(0f, solvedBannerHoldDuration));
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
            elapsed += Time.deltaTime;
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
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = 1f - Mathf.Pow(1f - t, 3f);
            _calculatorUiRect.anchoredPosition = Vector2.LerpUnclamped(startPosition, targetPosition, t);
            yield return null;
        }

        _calculatorUiRect.anchoredPosition = targetPosition;
        _revealCoroutine = null;
    }
}
