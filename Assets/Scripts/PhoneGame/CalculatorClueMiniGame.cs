using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Управляет бонусной мини-игрой с калькулятором, наградой и записью найденной улики.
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

    [Header("Receipt UI")]
    [SerializeField] private GameObject receiptPanel;
    [SerializeField] private TMP_Text receiptText;
    [SerializeField] private TMP_Text receiptStatusText;

    [Header("Reward / Journal")]
    [SerializeField] private int starFavorReward = 5;
    [SerializeField] private string journalClueId = "journal_clue_1";
    [SerializeField] private string journalClueText =
        "Виктор С. — телефон для связи. Спросите у Аркадия.";

    [Header("Return")]
    [SerializeField] private string returnSceneName = "Game";
    [SerializeField] private bool autoReturnAfterSolve = true;
    [SerializeField] private float autoReturnDelay = 2f;

    private const string JournalCluePrefixKey = "journal_entry_";
    private const string JournalClueUnlockedPrefixKey = "journal_unlocked_";

    private string _enteredCode = string.Empty;
    private bool _isSolved;
    private Coroutine _autoReturnCoroutine;
    private bool _rewardGrantedThisRun;
    private bool _clueUnlockedThisRun;

    private void Start()
    {
        GameLocalization.LanguageChanged += HandleLanguageChanged;
        GameLocalization.ApplyToScene();
        // Puzzle UI restarts fresh each time scene is opened.
        _isSolved = false;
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

        if (receiptPanel != null)
        {
            receiptPanel.SetActive(false);
        }

        if (_isSolved)
        {
            SetText(statusText, "Код уже разгадан. Можно посмотреть улику.");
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
        if (_isSolved || _enteredCode.Length >= maxCodeLength)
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
        if (_isSolved)
        {
            return;
        }

        _enteredCode = string.Empty;
        RefreshCalculatorDisplay();
        SetText(statusText, string.Empty);
    }

    public void OnBackspacePressed()
    {
        if (_isSolved || _enteredCode.Length == 0)
        {
            return;
        }

        _enteredCode = _enteredCode.Substring(0, _enteredCode.Length - 1);
        RefreshCalculatorDisplay();
    }

    public void SubmitCode()
    {
        if (_isSolved)
        {
            ShowReceipt();
            return;
        }

        if (_enteredCode == correctCode)
        {
            OnSolved();
            return;
        }

        _enteredCode = string.Empty;
        RefreshCalculatorDisplay();
        SetText(statusText, "Неверный код. Попробуйте ещё раз.");
    }

    public void ShowReceipt()
    {
        // Ensure result panel is shown as a separate screen without overlap.
        if (calculatorUiRoot != null)
        {
            calculatorUiRoot.SetActive(false);
        }

        if (calculatorHotspot != null)
        {
            calculatorHotspot.SetActive(false);
        }

        if (receiptPanel != null)
        {
            receiptPanel.SetActive(true);
        }

        SetText(
            receiptText,
            "Старый чек.\n" +
            "На обороте карандашом:\n" +
            "«Виктор С. — телефон для связи.\n" +
            "Спросите у Аркадия»"
        );

        string resultStatus = BuildResultStatusText();
        SetText(receiptStatusText, resultStatus);
        SetText(sceneHintText, resultStatus);
        SetText(statusText, resultStatus);
    }

    public void ReturnToStory()
    {
        string targetScene = GameSaveSystem.GetSavedSceneName(returnSceneName);
        SceneTransitionFader.LoadScene(targetScene);
    }

    private void OnSolved()
    {
        _isSolved = true;
        PlayerPrefs.SetInt(GetScopedKey(GameSaveSystem.CalculatorMiniGameSolvedKey), 1);
        _rewardGrantedThisRun = AddStarFavorRewardOnce();
        _clueUnlockedThisRun = UnlockJournalClueOnce();
        PlayerPrefs.Save();

        SetText(calculatorDisplayText, "1508");
        ShowReceipt();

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
        if (calculatorUiRoot != null)
        {
            calculatorUiRoot.SetActive(false);
        }

        if (receiptPanel != null)
        {
            receiptPanel.SetActive(false);
        }

        if (calculatorHotspot != null)
        {
            calculatorHotspot.SetActive(true);
        }

        SetText(sceneHintText, "Нажмите на калькулятор на фоне.");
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
    }

    private static string GetScopedKey(string baseKey)
    {
        return GameSaveSystem.GetScopedKey(baseKey);
    }

    private string BuildResultStatusText()
    {
        if (_clueUnlockedThisRun && _rewardGrantedThisRun)
        {
            return "Первая улика добавлена в журнал. Благосклонность звёзд +5.";
        }

        if (_clueUnlockedThisRun && !_rewardGrantedThisRun)
        {
            return "Первая улика добавлена в журнал. Награда за звёзды уже была получена ранее.";
        }

        if (!_clueUnlockedThisRun && _rewardGrantedThisRun)
        {
            return "Улика уже была в журнале. Благосклонность звёзд +5.";
        }

        return "Улика уже была добавлена в журнал ранее. Благосклонность звёзд уже начислялась.";
    }

    private IEnumerator AutoReturnCoroutine()
    {
        yield return new WaitForSeconds(Mathf.Max(0f, autoReturnDelay));
        ReturnToStory();
    }
}
