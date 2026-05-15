using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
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
    [SerializeField] private string fallbackReturnScene = "Game";
    [SerializeField] private bool tapAnywhereToContinueAfterSuccess = true;

    private string _enteredCode = string.Empty;
    private bool _solved;
    private bool _waitingForFinalTap;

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
        _enteredCode = string.Empty;
        _solved = false;
        _waitingForFinalTap = false;
        SwitchState(State.MainScreen);
        RefreshProgressVisual();
    }

    private void Update()
    {
        if (_state == State.Success && _solved && _waitingForFinalTap && tapAnywhereToContinueAfterSuccess)
        {
            if (IsPrimaryTapThisFrame())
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
        if (_state != State.Success || !_solved)
        {
            return;
        }

        ReturnToStory();
    }

    public void ReturnToStory()
    {
        string sceneName = GameSaveSystem.GetSavedSceneName(fallbackReturnScene);
        SceneTransitionFader.LoadScene(sceneName);
    }

    private void ValidateCode()
    {
        if (_enteredCode == correctCode)
        {
            _solved = true;
            _waitingForFinalTap = true;
            SwitchState(State.Success);
            return;
        }

        SwitchState(State.Wrong);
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
