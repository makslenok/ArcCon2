using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Управляет новой мини-игрой телефонного пароля и переходом обратно в сюжет после успеха.
/// </summary>
public class PhonePasswordMiniGameController : MonoBehaviour
{
    [Header("Screens")]
    [SerializeField] private GameObject phoneMainScreen;
    [SerializeField] private GameObject passwordInputScreen;
    [SerializeField] private GameObject successScreen;
    [SerializeField] private GameObject wrongCodeScreen;

    [Header("Code Setup")]
    [SerializeField] private string correctCode = "555555";
    [SerializeField] private int requiredCodeLength = 6;

    [Header("Progress Dots")]
    [SerializeField] private GameObject[] codeProgressStates = new GameObject[7];
    [SerializeField] private Image codeProgressImage;
    [SerializeField] private Sprite[] codeProgressSprites = new Sprite[7];

    [Header("Button Press Visual")]
    [SerializeField] private float pressedStateDuration = 0.1f;

    [Header("Return To Story")]
    [SerializeField] private string fallbackReturnScene = SceneNames.Game;
    [SerializeField] private bool tapAnywhereToContinueAfterSuccess = true;

    private string _enteredCode = string.Empty;
    private bool _solved;
    private bool _waitingForFinalTap;
    private bool _returningToStory;
    private float _successReadyAt;
    private int _wrongAttempts;
    private int _hintLevel;
    private MiniGameAssistUi _assistUi;
    private Button _hintButton;
    private Button _primaryActionButton;
    private Button _clearButton;

    private enum State
    {
        MainScreen,
        Input,
        Wrong,
        Success
    }

    private State _state;

    private void Start()
    {
        ValidateCodeSetup();
        GameLocalization.ApplyToScene();
        _assistUi = MiniGameAssistUi.Create(this);
        if (_assistUi != null)
        {
            _hintButton = _assistUi.AddAction(RequestHint);
            _primaryActionButton = _assistUi.AddAction(OnPrimaryAction);
            _clearButton = _assistUi.AddAction(OnClearPressed);
        }
        _enteredCode = string.Empty;
        _solved = false;
        _waitingForFinalTap = false;
        SwitchState(State.MainScreen);
        RefreshProgressVisual();
    }

    private void OnEnable()
    {
        GameLocalization.LanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        GameLocalization.LanguageChanged -= HandleLanguageChanged;
    }

    private void OnDestroy()
    {
        _assistUi?.Destroy();
    }

    private void HandleLanguageChanged()
    {
        GameLocalization.ApplyToScene();
        RefreshAssistance();
    }

    private void ValidateCodeSetup()
    {
        if (string.IsNullOrWhiteSpace(correctCode) || correctCode.Length > 12)
        {
            correctCode = "555555";
        }
        foreach (char character in correctCode)
        {
            if (character < '0' || character > '9')
            {
                correctCode = "555555";
                break;
            }
        }
        requiredCodeLength = correctCode.Length;
    }

    private void Update()
    {
        _assistUi?.RefreshLayout();
        if (_returningToStory)
        {
            return;
        }
        if (MiniGameAssistUi.IsHintPressed()) RequestHint();
        int digit = MiniGameAssistUi.ReadDigit();
        if (digit >= 0)
        {
            if (_state == State.MainScreen) OnTapPhoneMainScreen();
            if (_state == State.Wrong) OnTapWrongCodeScreen();
            OnDigitPressed(digit);
        }
        if (MiniGameAssistUi.IsBackspacePressed()) OnBackspacePressed();
        if (MiniGameAssistUi.IsClearPressed()) OnClearPressed();
        if (MiniGameAssistUi.IsEscapePressed()) OnBackToPhoneMainPressed();
        if (_state == State.Wrong && MiniGameAssistUi.IsSubmitPressed()) OnTapWrongCodeScreen();
        if (_state == State.MainScreen && MiniGameAssistUi.IsSubmitPressed()) OnTapPhoneMainScreen();
        if (_state == State.Success && _solved && _waitingForFinalTap && Time.unscaledTime >= _successReadyAt)
        {
            if ((tapAnywhereToContinueAfterSuccess && IsPrimaryTapThisFrame()) || MiniGameAssistUi.IsSubmitPressed())
            {
                ReturnToStory();
            }
        }
    }

    public void OnTapPhoneMainScreen()
    {
        if (_state != State.MainScreen)
        {
            return;
        }

        _enteredCode = string.Empty;
        RefreshProgressVisual();
        SwitchState(State.Input);
    }

    public void OnDigitPressed(int digit)
    {
        if (_state != State.Input)
        {
            return;
        }

        if (digit < 0 || digit > 9)
        {
            return;
        }

        if (_enteredCode.Length >= requiredCodeLength)
        {
            return;
        }

        _enteredCode += digit.ToString();
        RefreshProgressVisual();

        if (_enteredCode.Length >= requiredCodeLength)
        {
            ValidateCode();
        }
    }

    public void OnDigitPressedWithVisual(int digit, Image targetImage, Sprite pressedSprite, Sprite normalSprite)
    {
        OnDigitPressed(digit);

        if (targetImage == null)
        {
            return;
        }

        StartCoroutine(PlayButtonPressVisual(targetImage, pressedSprite, normalSprite));
    }

    public void OnBackspacePressed()
    {
        if (_state != State.Input || _enteredCode.Length == 0)
        {
            return;
        }

        _enteredCode = _enteredCode.Substring(0, _enteredCode.Length - 1);
        RefreshProgressVisual();
    }

    public void OnClearPressed()
    {
        if (_state != State.Input)
        {
            return;
        }

        _enteredCode = string.Empty;
        RefreshProgressVisual();
    }

    public void OnBackToPhoneMainPressed()
    {
        if (_state != State.Input)
        {
            return;
        }

        _enteredCode = string.Empty;
        RefreshProgressVisual();
        SwitchState(State.MainScreen);
    }

    public void OnTapWrongCodeScreen()
    {
        if (_state != State.Wrong)
        {
            return;
        }

        _enteredCode = string.Empty;
        RefreshProgressVisual();
        SwitchState(State.Input);
    }

    public void OnTapSuccessScreen()
    {
        if (_state != State.Success || !_solved || Time.unscaledTime < _successReadyAt)
        {
            return;
        }

        ReturnToStory();
    }

    public void ReturnToStory()
    {
        if (_returningToStory || (_state == State.Success && Time.unscaledTime < _successReadyAt))
        {
            return;
        }
        _returningToStory = true;
        GameSaveSystem.PrepareStoryReturn();
        string sceneName = GameSaveSystem.GetSavedSceneName(fallbackReturnScene);
        SceneTransitionFader.LoadScene(sceneName);
    }

    private void ValidateCode()
    {
        if (_enteredCode == correctCode)
        {
            _solved = true;
            _waitingForFinalTap = true;
            _successReadyAt = Time.unscaledTime + 0.35f;
            SwitchState(State.Success);
            return;
        }

        _wrongAttempts++;
        _hintLevel = Mathf.Max(_hintLevel, Mathf.Clamp(_wrongAttempts - 1, 0, 3));
        SwitchState(wrongCodeScreen != null ? State.Wrong : State.Input);
        _enteredCode = string.Empty;
        RefreshProgressVisual();
    }

    private void SwitchState(State state)
    {
        _state = state;

        if (phoneMainScreen != null)
        {
            phoneMainScreen.SetActive(state == State.MainScreen);
        }

        if (passwordInputScreen != null)
        {
            passwordInputScreen.SetActive(state == State.Input);
        }

        if (wrongCodeScreen != null)
        {
            wrongCodeScreen.SetActive(state == State.Wrong);
        }

        if (successScreen != null)
        {
            successScreen.SetActive(state == State.Success);
        }
        RefreshAssistance();
    }

    private void RefreshProgressVisual()
    {
        int maxDigits = Mathf.Max(1, requiredCodeLength);
        int filled = Mathf.Clamp(_enteredCode.Length, 0, maxDigits);

        if (codeProgressStates != null && codeProgressStates.Length > 0)
        {
            for (int i = 0; i < codeProgressStates.Length; i++)
            {
                if (codeProgressStates[i] != null)
                {
                    codeProgressStates[i].SetActive(i == filled);
                }
            }
        }

        if (codeProgressImage != null && codeProgressSprites != null && codeProgressSprites.Length > 0)
        {
            int spriteIndex = Mathf.Clamp(filled, 0, codeProgressSprites.Length - 1);
            Sprite nextSprite = codeProgressSprites[spriteIndex];
            if (nextSprite != null)
            {
                codeProgressImage.sprite = nextSprite;
            }
        }
        RefreshAssistance();
    }

    public void RequestHint()
    {
        if (_solved)
        {
            return;
        }
        _hintLevel = Mathf.Min(3, _hintLevel + 1);
        RefreshAssistance();
    }

    private void OnPrimaryAction()
    {
        switch (_state)
        {
            case State.MainScreen: OnTapPhoneMainScreen(); break;
            case State.Input: OnBackspacePressed(); break;
            case State.Wrong: OnTapWrongCodeScreen(); break;
            case State.Success: OnTapSuccessScreen(); break;
        }
    }

    private string GetCodeHint()
    {
        if (_hintLevel >= 3)
        {
            return MiniGameAssistUi.Localized("Подсказка: ", "Hint: ", "Hinweis: ") + correctCode;
        }
        if (_hintLevel >= 2)
        {
            return MiniGameAssistUi.Localized("Первая цифра кода: ", "First code digit: ", "Die erste Ziffer: ") + correctCode[0];
        }
        if (_hintLevel == 1)
        {
            bool repeated = true;
            foreach (char digit in correctCode)
            {
                if (digit != correctCode[0]) repeated = false;
            }
            if (repeated)
            {
                return MiniGameAssistUi.Localized("Одна и та же цифра повторяется во всём коде.", "The same digit repeats throughout the code.", "Im ganzen Code wiederholt sich dieselbe Ziffer.");
            }
            return MiniGameAssistUi.Localized("Код проверяется после последней цифры. Подсказки можно открыть ещё раз.", "The code is checked after the last digit. Ask for another hint if needed.", "Nach der letzten Ziffer wird der Code geprüft. Du kannst weitere Hinweise öffnen.");
        }
        return string.Empty;
    }

    private void RefreshAssistance()
    {
        if (_assistUi == null)
        {
            return;
        }
        string message;
        string primaryLabel;
        switch (_state)
        {
            case State.MainScreen:
                message = MiniGameAssistUi.Localized("Нажмите на телефон, чтобы ввести пароль. Есть подсказки и неограниченные попытки.", "Tap the phone to enter the code. Hints and unlimited retries are available.", "Tippe auf das Telefon, um den Code einzugeben. Hinweise und unbegrenzte Versuche sind verfügbar.");
                primaryLabel = MiniGameAssistUi.Localized("Ввести код", "Enter code", "Code eingeben");
                break;
            case State.Wrong:
                message = MiniGameAssistUi.Localized("Код не подошёл. Нажмите «Ещё раз» — прогресс сюжета сохранён.", "The code did not match. Tap Try again — your story progress is safe.", "Der Code stimmt nicht. Tippe auf Erneut — dein Storyfortschritt bleibt erhalten.");
                primaryLabel = MiniGameAssistUi.Localized("Ещё раз", "Try again", "Erneut");
                break;
            case State.Success:
                message = MiniGameAssistUi.Localized("Телефон разблокирован. Нажмите «Продолжить» или Enter.", "Phone unlocked. Tap Continue or press Enter.", "Telefon entsperrt. Tippe auf Weiter oder drücke Enter.");
                primaryLabel = MiniGameAssistUi.Localized("Продолжить", "Continue", "Weiter");
                break;
            default:
                message = MiniGameAssistUi.Localized("Введите пароль кнопками или клавиатурой. ", "Use the buttons or keyboard to enter the code. ", "Gib den Code über die Tasten oder Tastatur ein. ") + $"{_enteredCode.Length}/{requiredCodeLength}";
                primaryLabel = MiniGameAssistUi.Localized("Удалить цифру", "Delete digit", "Ziffer löschen");
                break;
        }
        if (_hintLevel > 0 && !_solved)
        {
            message = GetCodeHint() + (_state == State.Input ? $" · {_enteredCode.Length}/{requiredCodeLength}" : string.Empty);
        }
        _assistUi.SetMessage(message);
        MiniGameAssistUi.SetAction(_hintButton, MiniGameAssistUi.Localized("Подсказка", "Hint", "Hinweis"), !_solved);
        MiniGameAssistUi.SetAction(_primaryActionButton, primaryLabel, _state != State.Input || _enteredCode.Length > 0);
        MiniGameAssistUi.SetAction(_clearButton, MiniGameAssistUi.Localized("Очистить", "Clear", "Löschen"), _state == State.Input && _enteredCode.Length > 0);
        _assistUi.BringToFront();
    }

    private IEnumerator PlayButtonPressVisual(Image targetImage, Sprite pressedSprite, Sprite normalSprite)
    {
        Sprite startSprite = targetImage.sprite;

        if (pressedSprite != null)
        {
            targetImage.sprite = pressedSprite;
        }

        yield return new WaitForSecondsRealtime(Mathf.Max(0.02f, pressedStateDuration));

        if (targetImage == null)
        {
            yield break;
        }

        if (normalSprite != null)
        {
            targetImage.sprite = normalSprite;
        }
        else
        {
            targetImage.sprite = startSprite;
        }
    }

    private bool IsPrimaryTapThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Touchscreen.current != null &&
            UnityEngine.InputSystem.Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            return true;
        }

        if (UnityEngine.InputSystem.Mouse.current != null &&
            UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
        {
            return true;
        }

        return false;
#else
        if (Input.GetMouseButtonDown(0))
        {
            return true;
        }

        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            return true;
        }

        return false;
#endif
    }
}
