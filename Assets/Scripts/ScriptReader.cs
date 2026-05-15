using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Ink.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Управляет проигрыванием Ink-сценария, диалоговым интерфейсом, выборами, сохранениями и переходами между сценами истории.
/// </summary>
public class ScriptReader : MonoBehaviour
{
    private const string ForceStartupFadeKey = "force_startup_fade_once";
    private const string ChapterIntroShownKey = "chapter_intro_shown_1";
    [SerializeField] private TextAsset _InkJsonFile;
    private Story _StoryScript;

    public TMP_Text dialogueBox;
    public TMP_Text nameTag;
    public Image character;
    [Header("Character Video (Optional)")]
    [SerializeField] private RawImage characterVideoImage;
    [SerializeField] private VideoPlayer characterVideoPlayer;
    [SerializeField] private string characterVideoResourcesFolder = "CharacterVideo";
    [SerializeField] private bool loopCharacterVideo = true;
    [SerializeField] private bool muteCharacterVideo = true;
    public Image background;
    [Header("Background Video (Optional)")]
    [SerializeField] private RawImage backgroundVideoImage;
    [SerializeField] private VideoPlayer backgroundVideoPlayer;
    [SerializeField] private string backgroundVideoResourcesFolder = "BackgroundVideo";
    [SerializeField] private bool loopBackgroundVideo = true;
    [SerializeField] private bool muteBackgroundVideo = true;

    [Header("Background Transition")]
    [SerializeField] private bool useBackgroundFadeTransition = true;
    [SerializeField] private float backgroundFadeOutDuration = 0.2f;
    [SerializeField] private float backgroundFadeInDuration = 0.28f;
    [SerializeField] private Color backgroundFadeColor = Color.black;
    [SerializeField] private Image backgroundFadeOverlay;
    [SerializeField] private bool showStartupLoadingScreen = true;
    [SerializeField] private float startupLoadingHoldDuration = 0.8f;

    [Header("Main Menu Intro Sequence")]
    [SerializeField] private bool useMainMenuIntroSequence = true;
    [SerializeField] private GameObject introVideoRoot;
    [SerializeField] private GameObject introSecondTapOverlay;
    [SerializeField] private float introShowDelay = 0.1f;
    [SerializeField] private float introExitFadeOutDuration = 0.22f;
    [SerializeField] private bool hideGameplayUiDuringIntro = true;
    [SerializeField] private bool forceBlackCameraBackdropDuringIntro = true;

    [Header("Dialogue UI Split")]
    [SerializeField] private GameObject dialogueTextBoxRoot;
    [SerializeField] private GameObject nameBoxRoot;
    [SerializeField] private bool hideNameBoxForNarration = true;
    [SerializeField] private bool stickNameBoxToDialogueTextBox = true;
    [SerializeField] private bool keepNameBoxXPosition = true;

    [Header("Character Presentation")]
    [SerializeField] private bool alternateCharacterSide = true;
    [SerializeField] private bool flipCharacterOnMirroredSide = true;
    [SerializeField] private float characterFadeDuration = 0.22f;

    public Button choiceButton1;
    public Button choiceButton2;
    public Button choiceButton3;
    public TMP_Text choiceText1;
    public TMP_Text choiceText2;
    public TMP_Text choiceText3;
    public GameObject choicePanel;

    [Header("Optional UI")]
    public TMP_Text statsText;

    [Header("Dialogue Window Auto Size")]
    [SerializeField] private bool autoResizeDialogueWindow = true;
    [SerializeField] private RectTransform dialogueWindowRect;
    [SerializeField] private float dialogueWindowMinHeight = 180f;
    [SerializeField] private float dialogueWindowMaxHeight = 520f;
    [SerializeField] private float dialogueWindowVerticalPadding = 80f;
    [SerializeField] private bool smoothDialogueWindowResize = true;
    [SerializeField] private float dialogueWindowResizeDuration = 0.18f;
    [SerializeField] private bool bindChoicePanelToDialogueBottom = true;
    [SerializeField] private RectTransform choicePanelRect;
    [SerializeField] private float choicePanelBottomSpacing = 16f;

    [Header("Phone Button")]
    [SerializeField] private Button openPhoneButton;
    [SerializeField] private string phoneSceneName = "PhoneInterface";
    [SerializeField] private bool hidePhoneButtonOnStart = true;
    [SerializeField] private string defaultPhoneReturnLabel = "after_phonegame";

    [Header("Pause Menu")]
    [SerializeField] private GameObject pauseMenuRoot;
    [SerializeField] private Button pauseOpenButton;
    [SerializeField] private bool hidePhoneButtonWhilePaused = true;
    [SerializeField] private bool setTimeScaleOnPause = true;

    [Header("Save/Load Slots Menu")]
    [SerializeField] private GameObject saveLoadMenuRoot;
    [SerializeField] private TMP_Text saveLoadMenuTitleText;
    [SerializeField] private TMP_Text saveLoadMenuHintText;
    [SerializeField] private Button[] saveLoadSlotButtons = new Button[5];
    [SerializeField] private TMP_Text[] saveLoadSlotTexts = new TMP_Text[5];

    [Header("Story Stats")]
    [SerializeField] private int startingEmpathy = 0;
    [SerializeField] private int startingRationality = 0;
    [SerializeField] private int startingAggression = 0;
    [SerializeField] private int startingStarFavor = 0;
    [SerializeField] private int minStatValue = -10;
    [SerializeField] private int maxStatValue = 10;

    private Coroutine _currentTypingCoroutine;
    private bool _isShowingChoices;
    private bool _isTyping;
    private string _currentTypingText = string.Empty;
    private Coroutine _dialogueResizeCoroutine;
    private Coroutine _backgroundFadeCoroutine;
    private ResponsiveStoryUILayout _responsiveStoryLayout;
    private bool _isPaused;
    private bool _isBackgroundTransitionRunning;
    private float _backgroundTransitionStartedRealtime;
    private bool _isIntroSequenceRunning;
    private bool _introAwaitingFirstTap;
    private bool _introAwaitingSecondTap;
    private bool _backgroundWasActiveBeforeIntro;
    private bool _backgroundVideoWasActiveBeforeIntro;
    private bool _characterWasActiveBeforeIntro;
    private bool _dialogueRootWasActiveBeforeIntro;
    private bool _nameRootWasActiveBeforeIntro;
    private bool _choicePanelWasActiveBeforeIntro;
    private bool _phoneButtonWasActiveBeforeIntro;
    private bool _pauseButtonWasActiveBeforeIntro;
    private bool _statsWasActiveBeforeIntro;
    private bool _dialogueTextBoxWasActive;
    private bool _nameBoxWasActive;
    private bool _choicePanelWasActive;
    private bool _phoneButtonWasActive;
    private bool _inkHadRuntimeError;
    private bool _useMirroredCharacterSide;
    private int _visibleCharacterAppearCount;
    private Coroutine _characterFadeCoroutine;
    private SaveLoadMenuMode _saveLoadMenuMode = SaveLoadMenuMode.None;

    private int _empathy;
    private int _rationality;
    private int _aggression;
    private int _starFavor;
    private string _currentCharacterName = "None";
    private string _currentBackgroundName = string.Empty;
    private string _phoneReturnLabel = "after_phonegame";

    private enum StoryStat
    {
        Empathy,
        Rationality,
        Aggression,
        StarFavor
    }

    private enum SaveLoadMenuMode
    {
        None,
        Save,
        Load
    }

    public bool UseMirroredCharacterSide => _useMirroredCharacterSide;
    public bool FlipCharacterOnMirroredSide => flipCharacterOnMirroredSide;

    private void Awake()
    {
        if (!ShouldRunStartupIntro())
        {
            DestroyIntroVideoAfterShow();
        }

        if (forceBlackCameraBackdropDuringIntro)
        {
            ForceBlackCameraBackdrop();
        }

        if (!ShouldPrepareStartupBlackOverlay())
        {
            return;
        }

        EnsureBackgroundFadeOverlay();
        SetOverlayAlpha(1f);
        SetBackgroundTransitionRunning(true);
    }

    private void Start()
    {
        GameLocalization.LanguageChanged += HandleLanguageChanged;
        GameLocalization.ApplyToScene();

        bool forceStartupFade = PlayerPrefs.GetInt(ForceStartupFadeKey, 0) == 1;
        if (forceStartupFade)
        {
            PlayerPrefs.DeleteKey(ForceStartupFadeKey);
            PlayerPrefs.Save();
        }

        bool shouldShowStartupFade = showStartupLoadingScreen || forceStartupFade;
        bool shouldRunMainMenuIntro = ShouldRunStartupIntro(forceStartupFade);
        float startupHold = startupLoadingHoldDuration;
        if (forceStartupFade && startupHold <= 0f)
        {
            startupHold = 0.8f;
        }

        EnsureBackgroundFadeOverlay();
        SetOverlayAlpha(shouldShowStartupFade ? 1f : 0f);
        SetBackgroundTransitionRunning(shouldShowStartupFade);
        _phoneReturnLabel = defaultPhoneReturnLabel;
        SetupPhoneButton();
        SetupPauseMenu();
        SetupSaveLoadMenu();
        InitializeDialogueRoots();
        SetupResponsiveStoryLayout();

        LoadStats();
        HideAllChoices();
        LoadStory();
        UpdateStatsUI();

        if (shouldShowStartupFade)
        {
            if (shouldRunMainMenuIntro)
            {
                StartCoroutine(MainMenuIntroSequenceCoroutine(startupHold));
            }
            else
            {
                StartCoroutine(StartupLoadingCoroutine(startupHold));
            }
        }
        else
        {
            SetBackgroundTransitionRunning(false);
        }
    }

    private bool ShouldPrepareStartupBlackOverlay()
    {
        if (showStartupLoadingScreen)
        {
            return true;
        }

        return PlayerPrefs.GetInt(ForceStartupFadeKey, 0) == 1;
    }

    private bool ShouldRunStartupIntro()
    {
        return ShouldRunStartupIntro(PlayerPrefs.GetInt(ForceStartupFadeKey, 0) == 1);
    }

    private bool ShouldRunStartupIntro(bool forceStartupFade)
    {
        return forceStartupFade &&
               useMainMenuIntroSequence &&
               PlayerPrefs.GetInt(ChapterIntroShownKey, 0) == 0;
    }

    private void OnDestroy()
    {
        GameLocalization.LanguageChanged -= HandleLanguageChanged;
    }

    private void Update()
    {
        if (_isIntroSequenceRunning)
        {
            LayoutIntroToSafeArea();
            TryAdvanceIntroByTap();
            return;
        }

        if (_isPaused)
        {
            return;
        }

        bool continueInput = IsContinuePressedThisFrame();

        if (continueInput)
        {
            if (_isTyping)
            {
                SkipTyping();
            }
            else if (!_isShowingChoices)
            {
                DisplayNextLine();
            }
        }

        if (_isShowingChoices)
        {
            if (IsDigitPressedThisFrame(1))
            {
                MakeChoice(0);
            }
            else if (IsDigitPressedThisFrame(2))
            {
                MakeChoice(1);
            }
            else if (IsDigitPressedThisFrame(3))
            {
                MakeChoice(2);
            }
        }
    }

    private void LateUpdate()
    {
        if (_isPaused)
        {
            HideGameplayUiForPause();
        }
    }

    private bool IsPointerOverUI()
    {
        Vector2 pointerPosition = GetPointerScreenPosition();

        if (IsPointerOverButton(pauseOpenButton, pointerPosition) ||
            IsPointerOverButton(openPhoneButton, pointerPosition))
        {
            return true;
        }

        if (_isShowingChoices &&
            (IsPointerOverButton(choiceButton1, pointerPosition) ||
             IsPointerOverButton(choiceButton2, pointerPosition) ||
             IsPointerOverButton(choiceButton3, pointerPosition)))
        {
            return true;
        }

        if (IsPointerOverActiveRoot(pauseMenuRoot, pointerPosition) ||
            IsPointerOverActiveRoot(saveLoadMenuRoot, pointerPosition))
        {
            return true;
        }

        return false;
    }

    private bool IsPointerOverButton(Button button, Vector2 pointerPosition)
    {
        if (button == null || !button.IsActive() || !button.IsInteractable())
        {
            return false;
        }

        return IsPointerOverRect(button.transform as RectTransform, pointerPosition);
    }

    private bool IsPointerOverActiveRoot(GameObject root, Vector2 pointerPosition)
    {
        if (root == null || !root.activeInHierarchy)
        {
            return false;
        }

        return IsPointerOverRect(root.transform as RectTransform, pointerPosition);
    }

    private bool IsPointerOverRect(RectTransform rect, Vector2 pointerPosition)
    {
        if (rect == null)
        {
            return false;
        }

        Canvas canvas = rect.GetComponentInParent<Canvas>();
        Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        return RectTransformUtility.RectangleContainsScreenPoint(rect, pointerPosition, eventCamera);
    }

    private void SetBackgroundTransitionRunning(bool running)
    {
        _isBackgroundTransitionRunning = running;
        if (running)
        {
            _backgroundTransitionStartedRealtime = Time.realtimeSinceStartup;
        }
    }

    private void RefreshBackgroundTransitionGuard()
    {
        if (!_isBackgroundTransitionRunning)
        {
            return;
        }

        if (backgroundFadeOverlay != null && backgroundFadeOverlay.color.a <= 0.01f)
        {
            SetBackgroundTransitionRunning(false);
            return;
        }

        if (Time.realtimeSinceStartup - _backgroundTransitionStartedRealtime > 8f)
        {
            SetBackgroundTransitionRunning(false);
        }
    }

    private Vector2 GetPointerScreenPosition()
    {
#if ENABLE_INPUT_SYSTEM
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            return Touchscreen.current.primaryTouch.position.ReadValue();
        }

        if (Mouse.current != null)
        {
            return Mouse.current.position.ReadValue();
        }

        return Vector2.zero;
#else
        if (Input.touchCount > 0)
        {
            return Input.GetTouch(0).position;
        }

        return Input.mousePosition;
#endif
    }

    private bool IsContinuePressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        bool continueInput = false;

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            continueInput = true;
        }

        if (!continueInput && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            continueInput = !IsPointerOverUI();
        }

        if (!continueInput && Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            continueInput = !IsPointerOverUI();
        }

        return continueInput;
#else
        bool continueInput = Input.GetKeyDown(KeyCode.Space);
        if (Input.GetMouseButtonDown(0) && !IsPointerOverUI())
        {
            continueInput = true;
        }

        return continueInput;
#endif
    }

    private bool IsDigitPressedThisFrame(int digit)
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current == null)
        {
            return false;
        }

        return digit switch
        {
            1 => Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame,
            2 => Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame,
            3 => Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame,
            _ => false
        };
#else
        return digit switch
        {
            1 => Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1),
            2 => Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2),
            3 => Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3),
            _ => false
        };
#endif
    }

    private void LoadStory()
    {
        _StoryScript = new Story(_InkJsonFile.text);
        _StoryScript.onError += HandleInkError;
        _inkHadRuntimeError = false;
        _StoryScript.BindExternalFunction<string>("Character", ChangeCharacter);
        _StoryScript.BindExternalFunction<string>("Sound", PlaySound);
        _StoryScript.BindExternalFunction<string>("StartMiniGame", StartMiniGameFromDialogue);
        _StoryScript.BindExternalFunction<string>("Background", ChangeBackground);
        _StoryScript.BindExternalFunction<string>("PhoneButton", HandlePhoneButtonCommandFromInk);
        _StoryScript.BindExternalFunction<string>("PhoneReturnLabel", SetPhoneReturnLabelFromInk);
        _StoryScript.BindExternalFunction<string, int>("AddStat", AddStatFromInk);
        _StoryScript.BindExternalFunction<string, int>("SetStat", SetStatFromInk);
        _StoryScript.BindExternalFunction<string>("GetStat", GetStatFromInk);

        if (TryLoadFromSave())
        {
            RestorePhoneButtonState();
            RestoreVisualStateFromSave();
            if (_StoryScript.currentChoices.Count > 0)
            {
                ShowChoices();
            }
            else if (!RestoreDialogueTextFromSave())
            {
                DisplayNextLine();
            }
            return;
        }

        string continueLabel = PlayerPrefs.GetString(GameSaveSystem.ContinueLabelKey, string.Empty);
        if (!string.IsNullOrEmpty(continueLabel))
        {
            // Returning from phone flow may use ContinueLabel without loading full story state.
            // Restore last saved visuals first so background/character don't disappear.
            RestoreVisualStateFromSave();
            continueLabel = NormalizeContinueLabel(continueLabel);
            _StoryScript.ChoosePathString(continueLabel);
            PlayerPrefs.DeleteKey(GameSaveSystem.ContinueLabelKey);
        }

        if (hidePhoneButtonOnStart)
        {
            SetPhoneButtonVisible(false);
        }

        DisplayNextLine();
    }

    private void HandleInkError(string message, Ink.ErrorType type)
    {
        if (type == Ink.ErrorType.Warning)
        {
            Debug.LogWarning($"Ink warning: {message}");
            return;
        }

        _inkHadRuntimeError = true;
        Debug.LogError($"Ink runtime error: {message}");
    }

    private string NormalizeContinueLabel(string continueLabel)
    {
        if (string.IsNullOrWhiteSpace(continueLabel))
        {
            return continueLabel;
        }

        string normalized = continueLabel.Trim();
        if (normalized.Equals("after_calculatorminigame", StringComparison.OrdinalIgnoreCase))
        {
            return "scene2_room";
        }

        return normalized;
    }

    private void HideAllChoices()
    {
        choiceButton1.gameObject.SetActive(false);
        choiceButton2.gameObject.SetActive(false);
        choiceButton3.gameObject.SetActive(false);
        choicePanel.SetActive(false);
        _isShowingChoices = false;
        RefreshDialogueWindowSize();
        UpdateChoicePanelPosition();
    }

    public void ChangeCharacter(string charName)
    {
        _currentCharacterName = string.IsNullOrEmpty(charName) ? "None" : charName;
        SaveVisualState();

        if (charName == "None" || charName == "NoneHero" || charName == "Hidden")
        {
            StopCharacterFade();
            StopCharacterVideo();
            character.gameObject.SetActive(false);
            if (characterVideoImage != null)
            {
                characterVideoImage.gameObject.SetActive(false);
            }
            nameTag.text = string.Empty;
            UpdateNameBoxVisibility(false);
            return;
        }

        _useMirroredCharacterSide = alternateCharacterSide && (_visibleCharacterAppearCount % 2 == 1);
        _visibleCharacterAppearCount++;

        Sprite characterSprite = Resources.Load<Sprite>(charName + "/" + charName + "Height");
        VideoClip characterVideo = LoadCharacterVideoClip(charName);

        if (characterVideo != null && characterVideoPlayer != null && characterVideoImage != null)
        {
            character.gameObject.SetActive(false);
            characterVideoImage.gameObject.SetActive(true);
            characterVideoImage.texture = null;

            characterVideoPlayer.playOnAwake = false;
            characterVideoPlayer.isLooping = loopCharacterVideo;
            characterVideoPlayer.renderMode = VideoRenderMode.APIOnly;
            characterVideoPlayer.audioOutputMode = muteCharacterVideo ? VideoAudioOutputMode.None : VideoAudioOutputMode.Direct;
            characterVideoPlayer.clip = characterVideo;
            characterVideoPlayer.Prepare();
            StartCoroutine(ApplyPreparedCharacterVideoCoroutine());
        }
        else
        {
            StopCharacterVideo();
            character.gameObject.SetActive(true);
            character.sprite = characterSprite;
        }

        _responsiveStoryLayout?.Apply();
        nameTag.text = GameLocalization.CharacterName(charName);
        UpdateNameBoxVisibility(true);
        PlayCharacterAppearEffect();
    }

    private void PlayCharacterAppearEffect()
    {
        StopCharacterFade();

        if (character == null || characterFadeDuration <= 0f)
        {
            SetCharacterPresentationAlpha(1f);
            return;
        }

        SetCharacterPresentationAlpha(0f);
        _characterFadeCoroutine = StartCoroutine(CharacterFadeCoroutine());
    }

    private IEnumerator CharacterFadeCoroutine()
    {
        float elapsed = 0f;
        while (elapsed < characterFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / characterFadeDuration);
            SetCharacterPresentationAlpha(Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        SetCharacterPresentationAlpha(1f);
        _characterFadeCoroutine = null;
    }

    private void StopCharacterFade()
    {
        if (_characterFadeCoroutine == null)
        {
            return;
        }

        StopCoroutine(_characterFadeCoroutine);
        _characterFadeCoroutine = null;
    }

    private void SetCharacterPresentationAlpha(float alpha)
    {
        if (character != null)
        {
            Color color = character.color;
            color.a = alpha;
            character.color = color;
        }

        if (characterVideoImage != null)
        {
            Color videoColor = characterVideoImage.color;
            videoColor.a = alpha;
            characterVideoImage.color = videoColor;
        }

        CanvasGroup nameGroup = EnsureNameBoxCanvasGroup();
        if (nameGroup != null)
        {
            nameGroup.alpha = alpha;
        }
    }

    private CanvasGroup EnsureNameBoxCanvasGroup()
    {
        if (nameBoxRoot == null)
        {
            return null;
        }

        CanvasGroup group = nameBoxRoot.GetComponent<CanvasGroup>();
        if (group == null)
        {
            group = nameBoxRoot.AddComponent<CanvasGroup>();
        }

        return group;
    }

    public void ChangeBackground(string backgroundName)
    {
        _currentBackgroundName = backgroundName ?? string.Empty;
        SaveVisualState();

        Sprite nextBackgroundSprite = Resources.Load<Sprite>("Background/" + backgroundName);
        VideoClip nextBackgroundVideo = LoadBackgroundVideoClip(backgroundName);
        if (nextBackgroundSprite == null && nextBackgroundVideo == null)
        {
            return;
        }

        if (!useBackgroundFadeTransition)
        {
            if (_backgroundFadeCoroutine != null)
            {
                StopCoroutine(_backgroundFadeCoroutine);
                _backgroundFadeCoroutine = null;
            }

            StartCoroutine(ApplyBackgroundContentWithoutFade(nextBackgroundSprite, nextBackgroundVideo));
            return;
        }

        if (_backgroundFadeCoroutine != null)
        {
            StopCoroutine(_backgroundFadeCoroutine);
            _backgroundFadeCoroutine = null;
            SetBackgroundTransitionRunning(false);
        }

        _backgroundFadeCoroutine = StartCoroutine(ChangeBackgroundWithFadeCoroutine(nextBackgroundSprite, nextBackgroundVideo));
    }

    private IEnumerator ChangeBackgroundWithFadeCoroutine(Sprite nextBackgroundSprite, VideoClip nextBackgroundVideo)
    {
        SetBackgroundTransitionRunning(true);
        EnsureBackgroundFadeOverlay();

        bool hasExistingBackground = (background != null && background.sprite != null) ||
                                     (backgroundVideoImage != null && backgroundVideoImage.gameObject.activeSelf);

        if (hasExistingBackground)
        {
            yield return FadeOverlayTo(1f, GetEffectiveFadeDuration(backgroundFadeOutDuration, 0.18f));
        }
        else
        {
            SetOverlayAlpha(1f);
        }

        yield return ApplyBackgroundContent(nextBackgroundSprite, nextBackgroundVideo);

        yield return FadeOverlayTo(0f, GetEffectiveFadeDuration(backgroundFadeInDuration, 0.22f));
        _backgroundFadeCoroutine = null;
        SetBackgroundTransitionRunning(false);
    }

    private IEnumerator ApplyBackgroundContentWithoutFade(Sprite nextBackgroundSprite, VideoClip nextBackgroundVideo)
    {
        SetBackgroundTransitionRunning(true);
        yield return ApplyBackgroundContent(nextBackgroundSprite, nextBackgroundVideo);
        SetBackgroundTransitionRunning(false);
    }

    private IEnumerator ApplyBackgroundContent(Sprite nextBackgroundSprite, VideoClip nextBackgroundVideo)
    {
        if (nextBackgroundVideo != null && backgroundVideoPlayer != null && backgroundVideoImage != null)
        {
            if (background != null)
            {
                background.gameObject.SetActive(false);
            }

            backgroundVideoImage.gameObject.SetActive(true);
            backgroundVideoImage.texture = null;

            backgroundVideoPlayer.playOnAwake = false;
            backgroundVideoPlayer.isLooping = loopBackgroundVideo;
            backgroundVideoPlayer.renderMode = VideoRenderMode.APIOnly;
            backgroundVideoPlayer.audioOutputMode = muteBackgroundVideo ? VideoAudioOutputMode.None : VideoAudioOutputMode.Direct;
            backgroundVideoPlayer.clip = nextBackgroundVideo;
            backgroundVideoPlayer.Prepare();

            float timeout = 1.5f;
            float elapsed = 0f;
            while (!backgroundVideoPlayer.isPrepared && elapsed < timeout)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (backgroundVideoPlayer.isPrepared)
            {
                backgroundVideoImage.texture = backgroundVideoPlayer.texture;
            }

            backgroundVideoPlayer.Play();
            yield break;
        }

        StopBackgroundVideo();

        if (background != null && nextBackgroundSprite != null)
        {
            background.sprite = nextBackgroundSprite;
            background.gameObject.SetActive(true);
        }
    }

    private VideoClip LoadBackgroundVideoClip(string backgroundName)
    {
        if (string.IsNullOrWhiteSpace(backgroundName))
        {
            return null;
        }

        string folder = string.IsNullOrWhiteSpace(backgroundVideoResourcesFolder)
            ? "BackgroundVideo"
            : backgroundVideoResourcesFolder.Trim().Trim('/');

        return Resources.Load<VideoClip>($"{folder}/{backgroundName}");
    }

    private void StopBackgroundVideo()
    {
        if (backgroundVideoPlayer != null)
        {
            if (backgroundVideoPlayer.isPlaying)
            {
                backgroundVideoPlayer.Stop();
            }

            backgroundVideoPlayer.clip = null;
        }

        if (backgroundVideoImage != null)
        {
            backgroundVideoImage.texture = null;
            backgroundVideoImage.gameObject.SetActive(false);
        }
    }

    private IEnumerator StartupLoadingCoroutine(float holdDuration)
    {
        float hold = Mathf.Max(0f, holdDuration);
        if (hold > 0f)
        {
            yield return new WaitForSecondsRealtime(hold);
        }

        yield return FadeOverlayTo(0f, GetEffectiveFadeDuration(backgroundFadeInDuration, 0.22f));
        SetBackgroundTransitionRunning(false);
    }

    private IEnumerator MainMenuIntroSequenceCoroutine(float startupHold)
    {
        SetBackgroundTransitionRunning(true);
        _isIntroSequenceRunning = true;
        _introAwaitingFirstTap = false;
        _introAwaitingSecondTap = false;
        PlayerPrefs.SetInt(ChapterIntroShownKey, 1);
        PlayerPrefs.Save();
        SetGameplayUiVisibleForIntro(false);

        if (introVideoRoot != null)
        {
            VideoPlayer introVideoPlayer = introVideoRoot.GetComponent<VideoPlayer>();
            if (introVideoPlayer != null && introVideoPlayer.isPlaying)
            {
                introVideoPlayer.Stop();
            }

            introVideoRoot.SetActive(false);
        }

        if (introSecondTapOverlay != null)
        {
            introSecondTapOverlay.SetActive(false);
        }

        float hold = Mathf.Max(0f, startupHold);
        if (hold > 0f)
        {
            yield return new WaitForSecondsRealtime(hold);
        }

        if (introVideoRoot != null)
        {
            introVideoRoot.SetActive(true);
            LayoutIntroToSafeArea();
            yield return null;
            LayoutIntroToSafeArea();
        }

        // Reveal the video by fading from black after it is already visible behind the overlay.
        yield return FadeOverlayTo(0f, Mathf.Max(0f, backgroundFadeInDuration));

        if (introShowDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(introShowDelay);
        }

        _introAwaitingFirstTap = true;
        SetBackgroundTransitionRunning(false);
    }

    private void TryAdvanceIntroByTap()
    {
        if (!IsContinuePressedThisFrame())
        {
            return;
        }

        if (_introAwaitingFirstTap)
        {
            _introAwaitingFirstTap = false;
            _introAwaitingSecondTap = true;
            if (introSecondTapOverlay != null)
            {
                introSecondTapOverlay.SetActive(true);
                LayoutIntroToSafeArea();
            }
            return;
        }

        if (_introAwaitingSecondTap)
        {
            _introAwaitingSecondTap = false;
            StartCoroutine(FinishIntroAndStartGameCoroutine());
        }
    }

    private IEnumerator FinishIntroAndStartGameCoroutine()
    {
        SetBackgroundTransitionRunning(true);

        yield return FadeOverlayTo(1f, GetEffectiveFadeDuration(introExitFadeOutDuration, 0.2f));

        if (introSecondTapOverlay != null)
        {
            introSecondTapOverlay.SetActive(false);
        }

        DestroyIntroVideoAfterShow();

        // Restore gameplay visuals while still fully black to avoid one-frame flashes.
        SetGameplayUiVisibleForIntro(true);
        yield return null;

        yield return FadeOverlayTo(0f, GetEffectiveFadeDuration(backgroundFadeInDuration, 0.22f));

        _isIntroSequenceRunning = false;
        SetBackgroundTransitionRunning(false);
    }

    private void DestroyIntroVideoAfterShow()
    {
        Texture introTexture = null;

        if (introVideoRoot != null)
        {
            RawImage introRawImage = introVideoRoot.GetComponent<RawImage>();
            if (introRawImage != null)
            {
                introTexture = introRawImage.texture;
                introRawImage.texture = null;
            }

            VideoPlayer introVideoPlayer = introVideoRoot.GetComponent<VideoPlayer>();
            if (introVideoPlayer != null)
            {
                if (introVideoPlayer.isPlaying)
                {
                    introVideoPlayer.Stop();
                }

                introVideoPlayer.clip = null;
                introVideoPlayer.targetTexture = null;
            }
        }

        if (backgroundVideoImage != null && introTexture != null && backgroundVideoImage.texture == introTexture)
        {
            backgroundVideoImage.texture = null;
            backgroundVideoImage.gameObject.SetActive(false);
            _backgroundVideoWasActiveBeforeIntro = false;
        }

        if (introVideoRoot != null)
        {
            introVideoRoot.SetActive(false);
            Destroy(introVideoRoot);
            introVideoRoot = null;
            introSecondTapOverlay = null;
            return;
        }

        if (introSecondTapOverlay != null)
        {
            introSecondTapOverlay.SetActive(false);
            Destroy(introSecondTapOverlay);
            introSecondTapOverlay = null;
        }
    }

    private void LayoutIntroToSafeArea()
    {
        GameObject target = introVideoRoot != null ? introVideoRoot : introSecondTapOverlay;
        if (target == null)
        {
            return;
        }

        RectTransform rect = target.transform as RectTransform;
        RectTransform parent = rect != null ? rect.parent as RectTransform : null;
        Canvas canvas = rect != null ? rect.GetComponentInParent<Canvas>() : null;
        RectTransform canvasRect = canvas != null ? canvas.transform as RectTransform : null;
        if (rect == null || parent == null || canvasRect == null)
        {
            return;
        }

        float aspect = GetIntroAspect(target);
        Vector2 safeSize = GetSafeAreaCanvasSize(canvasRect);
        if (safeSize.x <= 1f || safeSize.y <= 1f)
        {
            safeSize = canvasRect.rect.size;
        }

        float height = safeSize.y;
        float width = height * aspect;
        if (width > safeSize.x)
        {
            width = safeSize.x;
            height = width / aspect;
        }

        Camera eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, Screen.safeArea.center, eventCamera, out Vector2 localCenter))
        {
            localCenter = Vector2.zero;
        }

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = localCenter;
        rect.sizeDelta = new Vector2(width, height);
        rect.localScale = Vector3.one;
        ApplyIntroGraphicAspect(target);

        if (introSecondTapOverlay != null && introSecondTapOverlay != target)
        {
            RectTransform overlayRect = introSecondTapOverlay.transform as RectTransform;
            if (overlayRect != null)
            {
                overlayRect.anchorMin = Vector2.zero;
                overlayRect.anchorMax = Vector2.one;
                overlayRect.offsetMin = Vector2.zero;
                overlayRect.offsetMax = Vector2.zero;
                overlayRect.pivot = new Vector2(0.5f, 0.5f);
                overlayRect.localScale = Vector3.one;
            }

            ApplyIntroGraphicAspect(introSecondTapOverlay);
        }
    }

    private float GetIntroAspect(GameObject target)
    {
        if (introSecondTapOverlay != null)
        {
            Image overlayImage = introSecondTapOverlay.GetComponent<Image>();
            if (overlayImage != null && overlayImage.sprite != null && overlayImage.sprite.rect.height > 0f)
            {
                return overlayImage.sprite.rect.width / overlayImage.sprite.rect.height;
            }
        }

        VideoPlayer videoPlayer = target != null ? target.GetComponent<VideoPlayer>() : null;
        if (videoPlayer != null && videoPlayer.clip != null && videoPlayer.clip.height > 0)
        {
            return Mathf.Max(0.01f, (float)videoPlayer.clip.width / videoPlayer.clip.height);
        }

        RawImage rawImage = target != null ? target.GetComponent<RawImage>() : null;
        if (rawImage != null && rawImage.texture != null && rawImage.texture.height > 0)
        {
            return Mathf.Max(0.01f, (float)rawImage.texture.width / rawImage.texture.height);
        }

        Image image = target != null ? target.GetComponent<Image>() : null;
        if (image != null && image.sprite != null && image.sprite.rect.height > 0f)
        {
            return image.sprite.rect.width / image.sprite.rect.height;
        }

        RectTransform rect = target != null ? target.transform as RectTransform : null;
        if (rect != null && rect.rect.height > 0f)
        {
            return Mathf.Max(0.01f, rect.rect.width / rect.rect.height);
        }

        return 826f / 1710f;
    }

    private static void ApplyIntroGraphicAspect(GameObject target)
    {
        if (target == null)
        {
            return;
        }

        Image image = target.GetComponent<Image>();
        if (image != null)
        {
            image.preserveAspect = true;
        }

        RawImage rawImage = target.GetComponent<RawImage>();
        if (rawImage != null)
        {
            rawImage.uvRect = new Rect(0f, 0f, 1f, 1f);
        }
    }

    private static Vector2 GetSafeAreaCanvasSize(RectTransform canvasRect)
    {
        int screenWidth = Mathf.Max(1, Screen.width);
        int screenHeight = Mathf.Max(1, Screen.height);
        Rect safeArea = Screen.safeArea;
        Vector2 canvasSize = canvasRect.rect.size;
        return new Vector2(
            safeArea.width / screenWidth * canvasSize.x,
            safeArea.height / screenHeight * canvasSize.y);
    }

    private void SetGameplayUiVisibleForIntro(bool visible)
    {
        if (!hideGameplayUiDuringIntro)
        {
            return;
        }

        if (!visible)
        {
            _backgroundWasActiveBeforeIntro = background != null && background.gameObject.activeSelf;
            _backgroundVideoWasActiveBeforeIntro = backgroundVideoImage != null && backgroundVideoImage.gameObject.activeSelf;
            _characterWasActiveBeforeIntro = character != null && character.gameObject.activeSelf;
            _dialogueRootWasActiveBeforeIntro = dialogueTextBoxRoot != null && dialogueTextBoxRoot.activeSelf;
            _nameRootWasActiveBeforeIntro = nameBoxRoot != null && nameBoxRoot.activeSelf;
            _choicePanelWasActiveBeforeIntro = choicePanel != null && choicePanel.activeSelf;
            _phoneButtonWasActiveBeforeIntro = openPhoneButton != null && openPhoneButton.gameObject.activeSelf;
            _pauseButtonWasActiveBeforeIntro = pauseOpenButton != null && pauseOpenButton.gameObject.activeSelf;
            _statsWasActiveBeforeIntro = statsText != null && statsText.gameObject.activeSelf;
        }

        if (background != null)
        {
            background.gameObject.SetActive(visible ? _backgroundWasActiveBeforeIntro : false);
        }

        if (backgroundVideoImage != null)
        {
            backgroundVideoImage.gameObject.SetActive(visible ? _backgroundVideoWasActiveBeforeIntro : false);
        }

        if (character != null)
        {
            character.gameObject.SetActive(visible ? _characterWasActiveBeforeIntro : false);
        }

        if (dialogueTextBoxRoot != null)
        {
            dialogueTextBoxRoot.SetActive(visible ? _dialogueRootWasActiveBeforeIntro : false);
        }

        if (nameBoxRoot != null)
        {
            nameBoxRoot.SetActive(visible ? _nameRootWasActiveBeforeIntro : false);
        }

        if (choicePanel != null)
        {
            choicePanel.SetActive(visible ? _choicePanelWasActiveBeforeIntro : false);
        }

        if (openPhoneButton != null)
        {
            openPhoneButton.gameObject.SetActive(visible ? _phoneButtonWasActiveBeforeIntro : false);
        }

        if (pauseOpenButton != null)
        {
            pauseOpenButton.gameObject.SetActive(visible ? _pauseButtonWasActiveBeforeIntro : false);
        }

        if (statsText != null)
        {
            statsText.gameObject.SetActive(visible ? _statsWasActiveBeforeIntro : false);
        }
    }

    private void ForceBlackCameraBackdrop()
    {
        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < cameras.Length; i++)
        {
            Camera cam = cameras[i];
            if (cam == null)
            {
                continue;
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
        }
    }

    private void EnsureBackgroundFadeOverlay()
    {
        if (backgroundFadeOverlay != null)
        {
            backgroundFadeOverlay.transform.SetAsLastSibling();
            return;
        }

        RectTransform parent = null;
        if (background != null && background.rectTransform != null)
        {
            parent = background.rectTransform.parent as RectTransform;
        }

        if (parent == null)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                parent = canvas.transform as RectTransform;
            }
        }

        if (parent == null)
        {
            return;
        }

        GameObject overlayObject = new GameObject("BackgroundFadeOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        overlayObject.transform.SetParent(parent, false);

        RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        overlayRect.SetAsLastSibling();

        backgroundFadeOverlay = overlayObject.GetComponent<Image>();
        backgroundFadeOverlay.raycastTarget = false;
        backgroundFadeOverlay.color = new Color(backgroundFadeColor.r, backgroundFadeColor.g, backgroundFadeColor.b, 0f);
        backgroundFadeOverlay.transform.SetAsLastSibling();
    }

    private IEnumerator FadeOverlayTo(float targetAlpha, float duration)
    {
        EnsureBackgroundFadeOverlay();
        if (backgroundFadeOverlay == null)
        {
            yield break;
        }

        Color startColor = backgroundFadeOverlay.color;
        float startAlpha = startColor.a;

        if (duration <= 0f)
        {
            SetOverlayAlpha(targetAlpha);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
            SetOverlayAlpha(alpha);
            yield return null;
        }

        SetOverlayAlpha(targetAlpha);
    }

    private void SetOverlayAlpha(float alpha)
    {
        if (backgroundFadeOverlay == null)
        {
            return;
        }

        backgroundFadeOverlay.transform.SetAsLastSibling();
        Color color = backgroundFadeColor;
        color.a = Mathf.Clamp01(alpha);
        backgroundFadeOverlay.color = color;
    }

    private float GetEffectiveFadeDuration(float configured, float fallbackIfZero)
    {
        if (configured > 0.001f)
        {
            return configured;
        }

        return fallbackIfZero;
    }

    private VideoClip LoadCharacterVideoClip(string charName)
    {
        if (string.IsNullOrWhiteSpace(charName))
        {
            return null;
        }

        string folder = string.IsNullOrWhiteSpace(characterVideoResourcesFolder)
            ? "CharacterVideo"
            : characterVideoResourcesFolder.Trim().Trim('/');

        return Resources.Load<VideoClip>($"{folder}/{charName}");
    }

    private void StopCharacterVideo()
    {
        if (characterVideoPlayer != null)
        {
            if (characterVideoPlayer.isPlaying)
            {
                characterVideoPlayer.Stop();
            }

            characterVideoPlayer.clip = null;
        }

        if (characterVideoImage != null)
        {
            characterVideoImage.texture = null;
            characterVideoImage.gameObject.SetActive(false);
        }
    }

    private IEnumerator ApplyPreparedCharacterVideoCoroutine()
    {
        if (characterVideoPlayer == null || characterVideoImage == null)
        {
            yield break;
        }

        float timeout = 1.5f;
        float elapsed = 0f;
        while (!characterVideoPlayer.isPrepared && elapsed < timeout)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (characterVideoPlayer == null || characterVideoImage == null)
        {
            yield break;
        }

        if (characterVideoPlayer.isPrepared)
        {
            characterVideoImage.texture = characterVideoPlayer.texture;
        }

        characterVideoPlayer.Play();
    }

    public void DisplayNextLine()
    {
        if (_isTyping)
        {
            SkipTyping();
            return;
        }

        if (_isShowingChoices)
        {
            return;
        }

        if (_StoryScript == null || _inkHadRuntimeError)
        {
            FinishStorySafely();
            return;
        }

        while (_StoryScript.canContinue)
        {
            string text;
            try
            {
                text = _StoryScript.Continue();
            }
            catch (StoryException exception)
            {
                Debug.LogError($"Ink runtime exception: {exception.Message}");
                _inkHadRuntimeError = true;
                FinishStorySafely();
                return;
            }

            if (_inkHadRuntimeError)
            {
                FinishStorySafely();
                return;
            }

            text = text?.Trim();
            ProcessCurrentTags();

            if (!string.IsNullOrEmpty(text))
            {
                StartTyping(text);
                return;
            }

            if (_StoryScript.currentChoices.Count > 0)
            {
                ShowChoices();
                return;
            }
        }

        if (_StoryScript.currentChoices.Count > 0)
        {
            ShowChoices();
            return;
        }

        FinishStorySafely();
    }

    private void FinishStorySafely()
    {
        HideAllChoices();
        EnsureNormalTimeScale();
        SceneTransitionFader.LoadScene(0);
    }

    private void ProcessCurrentTags()
    {
        List<string> tags = _StoryScript.currentTags;
        if (tags == null || tags.Count == 0)
        {
            return;
        }

        foreach (string tag in tags)
        {
            ProcessTagCommand(tag);
        }
    }

    private void StartTyping(string text)
    {
        text = GameLocalization.T(text);
        _currentTypingText = text;
        _currentTypingCoroutine = StartCoroutine(TypeTextCoroutine(text));
    }

    private void SkipTyping()
    {
        if (_currentTypingCoroutine != null)
        {
            StopCoroutine(_currentTypingCoroutine);
            _currentTypingCoroutine = null;
        }

        dialogueBox.text = _currentTypingText;
        RefreshDialogueWindowSize(_currentTypingText);
        _isTyping = false;
    }

    private void ShowChoices()
    {
        _isShowingChoices = true;
        RefreshDialogueWindowSize();

        choiceButton1.gameObject.SetActive(false);
        choiceButton2.gameObject.SetActive(false);
        choiceButton3.gameObject.SetActive(false);

        for (int i = 0; i < _StoryScript.currentChoices.Count && i < 3; i++)
        {
            string cleanedText = GameLocalization.T(CleanChoiceText(_StoryScript.currentChoices[i].text));
            switch (i)
            {
                case 0:
                    choiceText1.text = cleanedText;
                    choiceButton1.gameObject.SetActive(true);
                    SetupButtonListener(choiceButton1, 0);
                    break;
                case 1:
                    choiceText2.text = cleanedText;
                    choiceButton2.gameObject.SetActive(true);
                    SetupButtonListener(choiceButton2, 1);
                    break;
                case 2:
                    choiceText3.text = cleanedText;
                    choiceButton3.gameObject.SetActive(true);
                    SetupButtonListener(choiceButton3, 2);
                    break;
            }
        }

        if (_isPaused)
        {
            HideGameplayUiForPause();
            return;
        }

        choicePanel.SetActive(true);
        UpdateChoicePanelPosition();
    }

    private void HideGameplayUiForPause()
    {
        if (dialogueTextBoxRoot != null && dialogueTextBoxRoot.activeSelf)
        {
            dialogueTextBoxRoot.SetActive(false);
        }

        if (nameBoxRoot != null && nameBoxRoot.activeSelf)
        {
            nameBoxRoot.SetActive(false);
        }

        if (choicePanel != null && choicePanel.activeSelf)
        {
            choicePanel.SetActive(false);
        }

        if (hidePhoneButtonWhilePaused && openPhoneButton != null && openPhoneButton.gameObject.activeSelf)
        {
            openPhoneButton.gameObject.SetActive(false);
        }
    }

    private void SetupButtonListener(Button button, int index)
    {
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() =>
        {
            if (_isShowingChoices)
            {
                MakeChoice(index);
            }
        });
    }

    private string CleanChoiceText(string text)
    {
        text = text.Trim('"', '«', '»');
        text = Regex.Replace(text, @"\([^)]+[+-]\d+[^)]*\)", string.Empty).Trim();
        return text;
    }

    private void MakeChoice(int choiceIndex)
    {
        if (!_isShowingChoices)
        {
            return;
        }

        if (choiceIndex < 0 || choiceIndex >= _StoryScript.currentChoices.Count)
        {
            return;
        }

        ApplyChoiceEffectsFromText(_StoryScript.currentChoices[choiceIndex].text);
        _StoryScript.ChooseChoiceIndex(choiceIndex);
        HideAllChoices();
        dialogueBox.text = string.Empty;
        RefreshDialogueWindowSize(string.Empty);
        DisplayNextLine();
    }

    private IEnumerator TypeTextCoroutine(string text)
    {
        _isTyping = true;
        dialogueBox.text = string.Empty;
        RefreshDialogueWindowSize(string.Empty, true);

        foreach (char letter in text)
        {
            dialogueBox.text += letter;
            RefreshDialogueWindowSize(dialogueBox.text, true);
            yield return new WaitForSeconds(0.05f);
        }

        _isTyping = false;
        _currentTypingCoroutine = null;
    }

    public void StartMiniGameFromDialogue(string sceneName)
    {
        SaveCurrentGameState();
        SaveStats();
        string launchBackground = GetCurrentBackgroundName();
        if (!string.IsNullOrEmpty(launchBackground))
        {
            PlayerPrefs.SetString(GameSaveSystem.GetScopedKey(GameSaveSystem.MiniGameLaunchBackgroundKey), launchBackground);
        }

        // Calculator flow returns through a dedicated label to avoid restoring Ink call stack mid-call.
        if (sceneName.Equals("CalculatorMiniGame", StringComparison.OrdinalIgnoreCase))
        {
            PlayerPrefs.SetString(GameSaveSystem.ContinueLabelKey, "scene2_room");
            PlayerPrefs.SetInt(GameSaveSystem.LoadFromSaveFlagKey, 0);
            PlayerPrefs.Save();
        }
        else
        {
            PlayerPrefs.SetString(GameSaveSystem.ContinueLabelKey, "after_" + sceneName.ToLowerInvariant());
            PlayerPrefs.Save();
        }

        EnsureNormalTimeScale();
        SceneTransitionFader.LoadScene(sceneName);
    }

    private string GetCurrentBackgroundName()
    {
        if (!string.IsNullOrWhiteSpace(_currentBackgroundName))
        {
            return _currentBackgroundName;
        }

        if (background != null && background.sprite != null)
        {
            return background.sprite.name;
        }

        return string.Empty;
    }

    public void PlaySound(string soundName)
    {
        AudioClip sound = Resources.Load<AudioClip>("Sounds/" + soundName);
        if (sound != null)
        {
            Vector3 position = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            ResponsiveSettingsMenuLayout.PlaySoundClip(sound, position);
        }
    }

    public void SaveGame()
    {
        SaveCurrentGameState();
    }

    public void OpenSaveMenu()
    {
        if (!_isPaused)
        {
            OpenPauseMenu();
        }

        _saveLoadMenuMode = SaveLoadMenuMode.Save;
        if (pauseMenuRoot != null)
        {
            pauseMenuRoot.SetActive(false);
        }

        if (saveLoadMenuRoot != null)
        {
            saveLoadMenuRoot.SetActive(true);
        }

        RefreshSaveLoadMenuVisual();
    }

    public void OpenLoadMenu()
    {
        if (!_isPaused)
        {
            OpenPauseMenu();
        }

        _saveLoadMenuMode = SaveLoadMenuMode.Load;
        if (pauseMenuRoot != null)
        {
            pauseMenuRoot.SetActive(false);
        }

        if (saveLoadMenuRoot != null)
        {
            saveLoadMenuRoot.SetActive(true);
        }

        RefreshSaveLoadMenuVisual();
    }

    public void CloseSaveLoadMenu()
    {
        if (saveLoadMenuRoot != null)
        {
            saveLoadMenuRoot.SetActive(false);
        }

        _saveLoadMenuMode = SaveLoadMenuMode.None;
        if (_isPaused && pauseMenuRoot != null)
        {
            pauseMenuRoot.SetActive(true);
        }
    }

    public void SaveGameAndGoToMainMenu()
    {
        SaveCurrentGameState();
        EnsureNormalTimeScale();
        SceneTransitionFader.LoadScene(0);
    }

    public void OpenPhoneScreenFromButton()
    {
        SaveCurrentGameState();
        SaveStats();

        string labelToSave = string.IsNullOrEmpty(_phoneReturnLabel)
            ? defaultPhoneReturnLabel
            : _phoneReturnLabel;

        PlayerPrefs.SetString(GameSaveSystem.ContinueLabelKey, labelToSave);
        PlayerPrefs.Save();
        EnsureNormalTimeScale();
        SceneTransitionFader.LoadScene(phoneSceneName);
    }

    private void ProcessTagCommand(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
        {
            return;
        }

        string[] parts = tag.Split(':');
        if (parts.Length == 2 && parts[0].Equals("phone_button", StringComparison.OrdinalIgnoreCase))
        {
            ApplyPhoneButtonCommand(parts[1]);
            return;
        }

        if (parts.Length == 2 && parts[0].Equals("phone_return", StringComparison.OrdinalIgnoreCase))
        {
            SetPhoneReturnLabel(parts[1]);
            return;
        }

        if (parts.Length != 3 || !parts[0].Equals("stat", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (!int.TryParse(parts[2], out int delta))
        {
            return;
        }

        ModifyStat(parts[1], delta);
    }

    private void ApplyChoiceEffectsFromText(string choiceText)
    {
        if (string.IsNullOrWhiteSpace(choiceText))
        {
            return;
        }

        MatchCollection bracketMatches = Regex.Matches(choiceText, @"\(([^)]*)\)");
        foreach (Match bracketMatch in bracketMatches)
        {
            string[] tokens = bracketMatch.Groups[1].Value.Split(',', ';');
            foreach (string rawToken in tokens)
            {
                Match effectMatch = Regex.Match(rawToken.Trim(), @"^([+-]?\d+)\s+(.+)$");
                if (!effectMatch.Success)
                {
                    continue;
                }

                if (!int.TryParse(effectMatch.Groups[1].Value, out int delta))
                {
                    continue;
                }

                string statName = effectMatch.Groups[2].Value.Trim();
                ModifyStat(statName, delta);
            }
        }
    }

    private void AddStatFromInk(string statName, int delta)
    {
        ModifyStat(statName, delta);
    }

    private void SetStatFromInk(string statName, int value)
    {
        if (!TryParseStat(statName, out StoryStat stat))
        {
            Debug.LogWarning($"Unknown stat: {statName}");
            return;
        }

        SetStat(stat, value);
    }

    private object GetStatFromInk(string statName)
    {
        if (!TryParseStat(statName, out StoryStat stat))
        {
            Debug.LogWarning($"Unknown stat: {statName}");
            return 0;
        }

        return GetStat(stat);
    }

    private void ModifyStat(string statName, int delta)
    {
        if (!TryParseStat(statName, out StoryStat stat))
        {
            Debug.LogWarning($"Unknown stat: {statName}");
            return;
        }

        int before = GetStat(stat);
        int after = Mathf.Clamp(before + delta, minStatValue, maxStatValue);
        SetStat(stat, after);
        Debug.Log($"{GetStatDisplayName(stat)}: {before} -> {after}");
    }

    private bool TryParseStat(string rawName, out StoryStat stat)
    {
        stat = StoryStat.Empathy;
        if (string.IsNullOrWhiteSpace(rawName))
        {
            return false;
        }

        string normalized = rawName.Trim().ToLowerInvariant();
        normalized = normalized.Replace('ё', 'е');
        normalized = normalized.Replace(" ", string.Empty);
        normalized = normalized.Replace("_", string.Empty);
        normalized = normalized.Replace("-", string.Empty);

        switch (normalized)
        {
            case "empathy":
            case "эмпатия":
                stat = StoryStat.Empathy;
                return true;
            case "rationality":
            case "рациональность":
                stat = StoryStat.Rationality;
                return true;
            case "aggression":
            case "агрессия":
            case "агресия":
                stat = StoryStat.Aggression;
                return true;
            case "starfavor":
            case "starluck":
            case "благосклонностьзвезд":
            case "благосклонностьзвезды":
                stat = StoryStat.StarFavor;
                return true;
            default:
                return false;
        }
    }

    private int GetStat(StoryStat stat)
    {
        return stat switch
        {
            StoryStat.Empathy => _empathy,
            StoryStat.Rationality => _rationality,
            StoryStat.Aggression => _aggression,
            StoryStat.StarFavor => _starFavor,
            _ => 0
        };
    }

    private void SetStat(StoryStat stat, int value)
    {
        int clamped = Mathf.Clamp(value, minStatValue, maxStatValue);
        switch (stat)
        {
            case StoryStat.Empathy:
                _empathy = clamped;
                break;
            case StoryStat.Rationality:
                _rationality = clamped;
                break;
            case StoryStat.Aggression:
                _aggression = clamped;
                break;
            case StoryStat.StarFavor:
                _starFavor = clamped;
                break;
        }

        UpdateStatsUI();
        SaveStats();
    }

    private string GetStatDisplayName(StoryStat stat)
    {
        return stat switch
        {
            StoryStat.Empathy => GameLocalization.T("Эмпатия"),
            StoryStat.Rationality => GameLocalization.T("Рациональность"),
            StoryStat.Aggression => GameLocalization.T("Агрессия"),
            StoryStat.StarFavor => GameLocalization.T("Благосклонность звёзд"),
            _ => stat.ToString()
        };
    }

    private void LoadStats()
    {
        _empathy = PlayerPrefs.GetInt(GameSaveSystem.GetScopedKey(GameSaveSystem.EmpathyKey), startingEmpathy);
        _rationality = PlayerPrefs.GetInt(GameSaveSystem.GetScopedKey(GameSaveSystem.RationalityKey), startingRationality);
        _aggression = PlayerPrefs.GetInt(GameSaveSystem.GetScopedKey(GameSaveSystem.AggressionKey), startingAggression);
        _starFavor = PlayerPrefs.GetInt(GameSaveSystem.GetScopedKey(GameSaveSystem.StarFavorKey), startingStarFavor);
    }

    private void SaveStats()
    {
        PlayerPrefs.SetInt(GameSaveSystem.GetScopedKey(GameSaveSystem.EmpathyKey), _empathy);
        PlayerPrefs.SetInt(GameSaveSystem.GetScopedKey(GameSaveSystem.RationalityKey), _rationality);
        PlayerPrefs.SetInt(GameSaveSystem.GetScopedKey(GameSaveSystem.AggressionKey), _aggression);
        PlayerPrefs.SetInt(GameSaveSystem.GetScopedKey(GameSaveSystem.StarFavorKey), _starFavor);
        PlayerPrefs.Save();
    }

    private bool TryLoadFromSave()
    {
        if (!GameSaveSystem.ConsumeLoadFromSaveFlag())
        {
            return false;
        }

        if (!GameSaveSystem.TryGetSavedStoryState(out string storyStateJson))
        {
            return false;
        }

        _StoryScript.state.LoadJson(storyStateJson);
        return true;
    }

    private void SaveCurrentGameState()
    {
        if (_StoryScript == null)
        {
            return;
        }

        SaveStats();
        SaveVisualState();
        SavePhoneButtonState();
        SaveDialogueState();
        GameSaveSystem.SaveStoryState(_StoryScript.state.ToJson(), SceneManager.GetActiveScene().name);
    }

    private void SaveVisualState()
    {
        PlayerPrefs.SetString(GameSaveSystem.GetScopedKey(GameSaveSystem.SaveCharacterKey), _currentCharacterName ?? "None");
        PlayerPrefs.SetString(GameSaveSystem.GetScopedKey(GameSaveSystem.SaveBackgroundKey), _currentBackgroundName ?? string.Empty);
        PlayerPrefs.Save();
    }

    private void RestoreVisualStateFromSave()
    {
        string savedBackground = PlayerPrefs.GetString(GameSaveSystem.GetScopedKey(GameSaveSystem.SaveBackgroundKey), string.Empty);
        if (!string.IsNullOrEmpty(savedBackground))
        {
            ChangeBackground(savedBackground);
        }

        string savedCharacter = PlayerPrefs.GetString(GameSaveSystem.GetScopedKey(GameSaveSystem.SaveCharacterKey), "None");
        ChangeCharacter(savedCharacter);
    }

    private void SetupPhoneButton()
    {
        if (openPhoneButton == null)
        {
            return;
        }

        openPhoneButton.onClick.RemoveListener(OpenPhoneScreenFromButton);
        openPhoneButton.onClick.AddListener(OpenPhoneScreenFromButton);
    }

    private void SetupPauseMenu()
    {
        ConfigureOverlayRoot(pauseMenuRoot);
        ResponsivePauseMenuLayout pauseLayout = pauseMenuRoot != null
            ? pauseMenuRoot.GetComponent<ResponsivePauseMenuLayout>()
            : null;
        if (pauseMenuRoot != null && pauseLayout == null)
        {
            pauseLayout = pauseMenuRoot.AddComponent<ResponsivePauseMenuLayout>();
        }

        ResponsiveSettingsMenuLayout settingsLayout = pauseMenuRoot != null
            ? pauseMenuRoot.GetComponent<ResponsiveSettingsMenuLayout>()
            : null;
        if (pauseMenuRoot != null && settingsLayout == null)
        {
            settingsLayout = pauseMenuRoot.AddComponent<ResponsiveSettingsMenuLayout>();
        }

        settingsLayout?.Initialize(this);

        if (pauseMenuRoot != null)
        {
            pauseMenuRoot.SetActive(false);
        }

        if (pauseOpenButton != null)
        {
            GameObject pauseButtonRoot = pauseOpenButton.transform.parent != null
                ? pauseOpenButton.transform.parent.gameObject
                : null;
            ConfigureOverlayRoot(pauseButtonRoot);
            DisableNonButtonRaycasts(pauseButtonRoot);

            SafeAreaCornerAnchor pauseAnchor = pauseOpenButton.GetComponent<SafeAreaCornerAnchor>();
            if (pauseAnchor == null)
            {
                pauseAnchor = pauseOpenButton.gameObject.AddComponent<SafeAreaCornerAnchor>();
            }

            pauseAnchor.Apply();
            pauseOpenButton.onClick.RemoveListener(OpenPauseMenu);
            pauseOpenButton.onClick.AddListener(OpenPauseMenu);
        }
    }

    private void SetupSaveLoadMenu()
    {
        ConfigureOverlayRoot(saveLoadMenuRoot);

        if (saveLoadMenuRoot != null)
        {
            saveLoadMenuRoot.SetActive(false);
        }

        for (int i = 0; i < saveLoadSlotButtons.Length; i++)
        {
            if (saveLoadSlotButtons[i] == null)
            {
                continue;
            }

            int slotIndex = i + 1;
            saveLoadSlotButtons[i].onClick.RemoveAllListeners();
            saveLoadSlotButtons[i].onClick.AddListener(() => OnSaveLoadSlotClicked(slotIndex));
        }

        RefreshSaveLoadMenuVisual();
    }

    private void SetupResponsiveStoryLayout()
    {
        _responsiveStoryLayout = GetComponent<ResponsiveStoryUILayout>();
        if (_responsiveStoryLayout == null)
        {
            _responsiveStoryLayout = gameObject.AddComponent<ResponsiveStoryUILayout>();
        }

        _responsiveStoryLayout.Apply();
    }

    private void ConfigureOverlayRoot(GameObject root)
    {
        if (root == null)
        {
            return;
        }

        RectTransform rect = root.transform as RectTransform;
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    private void DisableNonButtonRaycasts(GameObject root)
    {
        if (root == null)
        {
            return;
        }

        Graphic[] graphics = root.GetComponentsInChildren<Graphic>(true);
        foreach (Graphic graphic in graphics)
        {
            if (graphic == null || graphic.GetComponent<Button>() != null)
            {
                continue;
            }

            graphic.raycastTarget = false;
        }
    }

    private void HandlePhoneButtonCommandFromInk(string command)
    {
        ApplyPhoneButtonCommand(command);
    }

    private void SetPhoneReturnLabelFromInk(string label)
    {
        SetPhoneReturnLabel(label);
    }

    private void ApplyPhoneButtonCommand(string command)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return;
        }

        string normalized = command.Trim().ToLowerInvariant();
        switch (normalized)
        {
            case "show":
            case "on":
            case "1":
                SetPhoneButtonVisible(true);
                break;
            case "hide":
            case "off":
            case "0":
                SetPhoneButtonVisible(false);
                break;
            default:
                if (normalized.StartsWith("label="))
                {
                    SetPhoneReturnLabel(command.Substring("label=".Length).Trim());
                }
                break;
        }
    }

    private void SetPhoneButtonVisible(bool visible)
    {
        if (openPhoneButton == null)
        {
            return;
        }

        openPhoneButton.gameObject.SetActive(visible);
        SavePhoneButtonState();
    }

    private void SetPhoneReturnLabel(string label)
    {
        if (string.IsNullOrWhiteSpace(label))
        {
            return;
        }

        _phoneReturnLabel = label.Trim();
        SavePhoneButtonState();
    }

    private void SavePhoneButtonState()
    {
        int isVisible = (openPhoneButton != null && openPhoneButton.gameObject.activeSelf) ? 1 : 0;
        PlayerPrefs.SetInt(GameSaveSystem.GetScopedKey(GameSaveSystem.PhoneButtonVisibleKey), isVisible);
        PlayerPrefs.SetString(GameSaveSystem.GetScopedKey(GameSaveSystem.PhoneReturnLabelKey), _phoneReturnLabel ?? defaultPhoneReturnLabel);
        PlayerPrefs.Save();
    }

    private void RestorePhoneButtonState()
    {
        _phoneReturnLabel = PlayerPrefs.GetString(GameSaveSystem.GetScopedKey(GameSaveSystem.PhoneReturnLabelKey), defaultPhoneReturnLabel);

        bool defaultVisible = !hidePhoneButtonOnStart;
        bool isVisible = PlayerPrefs.GetInt(GameSaveSystem.GetScopedKey(GameSaveSystem.PhoneButtonVisibleKey), defaultVisible ? 1 : 0) == 1;

        if (openPhoneButton != null)
        {
            openPhoneButton.gameObject.SetActive(isVisible);
        }
    }

    private void SaveDialogueState()
    {
        string textToSave = _isTyping ? _currentTypingText : dialogueBox.text;
        PlayerPrefs.SetString(GameSaveSystem.GetScopedKey(GameSaveSystem.SaveDialogueTextKey), textToSave ?? string.Empty);
        PlayerPrefs.Save();
    }

    private bool RestoreDialogueTextFromSave()
    {
        string savedDialogueText = PlayerPrefs.GetString(GameSaveSystem.GetScopedKey(GameSaveSystem.SaveDialogueTextKey), string.Empty);
        if (string.IsNullOrWhiteSpace(savedDialogueText))
        {
            return false;
        }

        _isTyping = false;
        string localizedText = GameLocalization.T(savedDialogueText);
        _currentTypingText = localizedText;
        dialogueBox.text = localizedText;
        RefreshDialogueWindowSize(localizedText, true);
        return true;
    }

    private void RefreshDialogueWindowSize(string previewText = null, bool immediate = false)
    {
        if (!autoResizeDialogueWindow || dialogueBox == null)
        {
            UpdateNameBoxPosition();
            _responsiveStoryLayout?.Apply();
            return;
        }

        RectTransform targetRect = dialogueWindowRect;
        if (targetRect == null)
        {
            targetRect = dialogueBox.rectTransform.parent as RectTransform;
        }

        if (targetRect == null)
        {
            UpdateNameBoxPosition();
            _responsiveStoryLayout?.Apply();
            return;
        }

        Canvas.ForceUpdateCanvases();

        float textWidth = dialogueBox.rectTransform.rect.width;
        if (textWidth <= 1f)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(dialogueBox.rectTransform);
            textWidth = dialogueBox.rectTransform.rect.width;
        }

        string textToMeasure = previewText ?? dialogueBox.text;
        if (string.IsNullOrEmpty(textToMeasure))
        {
            textToMeasure = " ";
        }

        Vector2 preferred = dialogueBox.GetPreferredValues(textToMeasure, textWidth, Mathf.Infinity);
        float desiredHeight = Mathf.Clamp(
            preferred.y + dialogueWindowVerticalPadding,
            dialogueWindowMinHeight,
            dialogueWindowMaxHeight);

        if (immediate || !smoothDialogueWindowResize || dialogueWindowResizeDuration <= 0.001f)
        {
            if (_dialogueResizeCoroutine != null)
            {
                StopCoroutine(_dialogueResizeCoroutine);
                _dialogueResizeCoroutine = null;
            }

            targetRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, desiredHeight);
            UpdateChoicePanelPosition();
            UpdateNameBoxPosition();
            _responsiveStoryLayout?.Apply();
            return;
        }

        if (_dialogueResizeCoroutine != null)
        {
            StopCoroutine(_dialogueResizeCoroutine);
        }

        _dialogueResizeCoroutine = StartCoroutine(AnimateDialogueWindowHeight(targetRect, desiredHeight, dialogueWindowResizeDuration));
    }

    private IEnumerator AnimateDialogueWindowHeight(RectTransform targetRect, float desiredHeight, float duration)
    {
        float startHeight = targetRect.rect.height;
        float elapsed = 0f;

        while (elapsed < duration && targetRect != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            float newHeight = Mathf.Lerp(startHeight, desiredHeight, eased);
            targetRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, newHeight);
            UpdateChoicePanelPosition();
            UpdateNameBoxPosition();
            yield return null;
        }

        if (targetRect != null)
        {
            targetRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, desiredHeight);
            UpdateChoicePanelPosition();
            UpdateNameBoxPosition();
            _responsiveStoryLayout?.Apply();
        }

        _dialogueResizeCoroutine = null;
    }

    private void UpdateChoicePanelPosition()
    {
        if (_responsiveStoryLayout != null)
        {
            _responsiveStoryLayout.Apply();
            return;
        }

        if (!bindChoicePanelToDialogueBottom || choicePanel == null || dialogueBox == null)
        {
            return;
        }

        RectTransform sourceRect = dialogueWindowRect;
        if (sourceRect == null)
        {
            sourceRect = dialogueBox.rectTransform.parent as RectTransform;
        }

        RectTransform targetRect = choicePanelRect;
        if (targetRect == null)
        {
            targetRect = choicePanel.GetComponent<RectTransform>();
        }

        if (sourceRect == null || targetRect == null)
        {
            return;
        }

        if (!choicePanel.activeInHierarchy)
        {
            return;
        }

        RectTransform parentRect = targetRect.parent as RectTransform;
        if (parentRect == null)
        {
            return;
        }

        Vector3[] sourceCorners = new Vector3[4];
        sourceRect.GetWorldCorners(sourceCorners);
        Vector3 sourceBottomWorld = (sourceCorners[0] + sourceCorners[3]) * 0.5f;

        Canvas canvas = parentRect.GetComponentInParent<Canvas>();
        Camera uiCamera = null;
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = canvas.worldCamera;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect,
                RectTransformUtility.WorldToScreenPoint(uiCamera, sourceBottomWorld),
                uiCamera,
                out Vector2 sourceBottomLocal))
        {
            return;
        }

        float desiredTopLocalY = sourceBottomLocal.y - choicePanelBottomSpacing;
        float topOffsetFromPivot = targetRect.rect.height * (1f - targetRect.pivot.y);
        float desiredAnchoredY = desiredTopLocalY - topOffsetFromPivot;

        Vector2 anchored = targetRect.anchoredPosition;
        if (Mathf.Abs(anchored.y - desiredAnchoredY) <= 0.01f)
        {
            return;
        }

        targetRect.anchoredPosition = new Vector2(anchored.x, desiredAnchoredY);
    }

    private void UpdateStatsUI()
    {
        if (statsText == null)
        {
            return;
        }

        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"{GameLocalization.T("Эмпатия")}: {_empathy}");
        sb.AppendLine($"{GameLocalization.T("Рациональность")}: {_rationality}");
        sb.AppendLine($"{GameLocalization.T("Агрессия")}: {_aggression}");
        sb.Append($"{GameLocalization.T("Благосклонность звёзд")}: {_starFavor}");
        statsText.text = sb.ToString();
    }

    public void OpenPauseMenu()
    {
        if (_isPaused)
        {
            return;
        }

        _isPaused = true;

        if (setTimeScaleOnPause)
        {
            Time.timeScale = 0f;
        }

        _dialogueTextBoxWasActive = dialogueTextBoxRoot != null && dialogueTextBoxRoot.activeSelf;
        _nameBoxWasActive = nameBoxRoot != null && nameBoxRoot.activeSelf;
        _choicePanelWasActive = choicePanel != null && choicePanel.activeSelf;
        _phoneButtonWasActive = openPhoneButton != null && openPhoneButton.gameObject.activeSelf;

        if (dialogueTextBoxRoot != null)
        {
            dialogueTextBoxRoot.SetActive(false);
        }

        if (nameBoxRoot != null)
        {
            nameBoxRoot.SetActive(false);
        }

        if (choicePanel != null)
        {
            choicePanel.SetActive(false);
        }

        if (hidePhoneButtonWhilePaused && openPhoneButton != null)
        {
            openPhoneButton.gameObject.SetActive(false);
        }

        if (pauseMenuRoot != null)
        {
            pauseMenuRoot.SetActive(true);
            pauseMenuRoot.GetComponent<ResponsivePauseMenuLayout>()?.Apply();
        }

        if (saveLoadMenuRoot != null)
        {
            saveLoadMenuRoot.SetActive(false);
        }

        _saveLoadMenuMode = SaveLoadMenuMode.None;
    }

    public void ClosePauseMenu()
    {
        if (!_isPaused)
        {
            return;
        }

        _isPaused = false;

        if (setTimeScaleOnPause)
        {
            Time.timeScale = 1f;
        }

        if (pauseMenuRoot != null)
        {
            pauseMenuRoot.SetActive(false);
        }

        if (saveLoadMenuRoot != null)
        {
            saveLoadMenuRoot.SetActive(false);
        }

        if (dialogueTextBoxRoot != null)
        {
            dialogueTextBoxRoot.SetActive(_dialogueTextBoxWasActive);
        }

        if (nameBoxRoot != null)
        {
            nameBoxRoot.SetActive(_nameBoxWasActive);
        }

        if (choicePanel != null)
        {
            choicePanel.SetActive(_choicePanelWasActive);
        }

        if (hidePhoneButtonWhilePaused && openPhoneButton != null)
        {
            openPhoneButton.gameObject.SetActive(_phoneButtonWasActive);
        }

        _saveLoadMenuMode = SaveLoadMenuMode.None;
    }

    public void TogglePauseMenu()
    {
        if (_isPaused)
        {
            ClosePauseMenu();
        }
        else
        {
            OpenPauseMenu();
        }
    }

    private void EnsureNormalTimeScale()
    {
        if (setTimeScaleOnPause)
        {
            Time.timeScale = 1f;
        }
    }

    private void OnSaveLoadSlotClicked(int slot)
    {
        if (slot < 1 || slot > GameSaveSystem.SaveSlotCount)
        {
            return;
        }

        GameSaveSystem.SetActiveSaveSlot(slot);

        if (_saveLoadMenuMode == SaveLoadMenuMode.Save)
        {
            SaveCurrentGameState();
            SetSaveLoadHint(GameLocalization.Format("Сохранено в слот {0}.", slot));
            RefreshSaveLoadMenuVisual();
            return;
        }

        if (_saveLoadMenuMode == SaveLoadMenuMode.Load)
        {
            if (!GameSaveSystem.HasSave(slot))
            {
                SetSaveLoadHint(GameLocalization.Format("Слот {0} пуст.", slot));
                RefreshSaveLoadMenuVisual();
                return;
            }

            GameSaveSystem.MarkLoadFromSave();
            string sceneName = GameSaveSystem.GetSavedSceneName("Game", slot);
            EnsureNormalTimeScale();
            SceneTransitionFader.LoadScene(sceneName);
        }
    }

    private void RefreshSaveLoadMenuVisual()
    {
        if (saveLoadMenuTitleText != null)
        {
            saveLoadMenuTitleText.text = _saveLoadMenuMode switch
            {
                SaveLoadMenuMode.Save => GameLocalization.T("Сохранение"),
                SaveLoadMenuMode.Load => GameLocalization.T("Загрузка"),
                _ => GameLocalization.T("Слоты")
            };
        }

        for (int i = 0; i < saveLoadSlotTexts.Length; i++)
        {
            if (saveLoadSlotTexts[i] == null)
            {
                continue;
            }

            int slot = i + 1;
            bool hasSave = GameSaveSystem.HasSave(slot);
            string suffix = GameLocalization.T(hasSave ? "Занят" : "Пуст");
            saveLoadSlotTexts[i].text = GameLocalization.Format("Слот {0} — {1}", slot, suffix);
        }

        if (_saveLoadMenuMode == SaveLoadMenuMode.Save)
        {
            SetSaveLoadHint("Выберите слот для сохранения.");
        }
        else if (_saveLoadMenuMode == SaveLoadMenuMode.Load)
        {
            SetSaveLoadHint("Выберите слот для загрузки.");
        }

        ConfigureSaveLoadMenuLayout();
    }

    private void SetSaveLoadHint(string text)
    {
        if (saveLoadMenuHintText != null)
        {
            saveLoadMenuHintText.text = GameLocalization.T(text);
        }
    }

    private void HandleLanguageChanged()
    {
        if (dialogueBox != null)
        {
            _currentTypingText = GameLocalization.T(_currentTypingText);
            if (_isTyping && _currentTypingCoroutine != null)
            {
                StopCoroutine(_currentTypingCoroutine);
                _currentTypingCoroutine = null;
                _isTyping = false;
                dialogueBox.text = _currentTypingText;
            }
            else
            {
                dialogueBox.text = GameLocalization.T(dialogueBox.text);
            }

            RefreshDialogueWindowSize(dialogueBox.text, true);
        }

        if (nameTag != null)
        {
            nameTag.text = GameLocalization.CharacterName(_currentCharacterName);
        }

        UpdateStatsUI();
        RefreshSaveLoadMenuVisual();
        if (_isShowingChoices)
        {
            ShowChoices();
        }
    }

    private void ConfigureSaveLoadMenuLayout()
    {
        if (saveLoadMenuRoot == null)
        {
            return;
        }

        RectTransform rootRect = saveLoadMenuRoot.transform as RectTransform;
        if (rootRect == null)
        {
            return;
        }

        Vector2 rootSize = rootRect.rect.size;
        if (rootSize.x <= 0f || rootSize.y <= 0f)
        {
            rootSize = new Vector2(Screen.width, Screen.height);
        }

        RectTransform panelRect = FindSaveLoadPanelRect();
        RectTransform layoutParent = rootRect;
        float panelWidth = Mathf.Min(rootSize.x * 0.92f, Mathf.Clamp(rootSize.x * 0.82f, 300f, 700f));
        float panelHeight = Mathf.Min(rootSize.y * 0.78f, Mathf.Clamp(rootSize.y * 0.68f, 560f, 980f));
        float panelCenterY = 0f;
        if (panelRect != null)
        {
            ReparentForSaveLoadLayout(panelRect, rootRect);
            PlaceCenteredRect(panelRect, rootRect, new Vector2(panelWidth, panelHeight), new Vector2(0f, panelCenterY));
            panelRect.SetAsFirstSibling();
        }

        float width = panelWidth * 0.82f;
        float titleHeight = Mathf.Clamp(panelHeight * 0.062f, 34f, 58f);
        float closeHeight = Mathf.Clamp(panelHeight * 0.052f, 34f, 52f);
        float hintHeight = Mathf.Clamp(panelHeight * 0.045f, 28f, 44f);
        float gap = Mathf.Clamp(panelHeight * 0.018f, 10f, 18f);
        float topInset = Mathf.Clamp(panelHeight * 0.06f, 34f, 58f);
        float bottomInset = Mathf.Clamp(panelHeight * 0.055f, 30f, 54f);
        float panelTopY = panelCenterY + panelHeight * 0.5f;
        float panelBottomY = panelCenterY - panelHeight * 0.5f;
        float availableSlotsHeight = panelHeight - topInset - titleHeight - hintHeight - closeHeight - bottomInset - gap * 7f;
        float slotHeight = Mathf.Clamp(availableSlotsHeight / Mathf.Max(1, saveLoadSlotButtons.Length), 42f, 76f);

        if (saveLoadMenuTitleText != null)
        {
            RectTransform titleRect = saveLoadMenuTitleText.rectTransform;
            ReparentForSaveLoadLayout(titleRect, layoutParent);
            float y = panelTopY - topInset - titleHeight * 0.5f;
            PlaceCenteredRect(titleRect, layoutParent, new Vector2(width, titleHeight), new Vector2(0f, y));
            ConfigureSaveLoadText(saveLoadMenuTitleText, titleHeight, TextAlignmentOptions.Center);
            titleRect.SetAsLastSibling();
        }

        float firstSlotY = panelTopY - topInset - titleHeight - gap - slotHeight * 0.5f;
        for (int i = 0; i < saveLoadSlotButtons.Length; i++)
        {
            Button slotButton = saveLoadSlotButtons[i];
            if (slotButton == null)
            {
                continue;
            }

            RectTransform slotRect = slotButton.transform as RectTransform;
            if (slotRect == null)
            {
                continue;
            }

            ReparentForSaveLoadLayout(slotRect, layoutParent);
            float y = firstSlotY - i * (slotHeight + gap);
            PlaceCenteredRect(slotRect, layoutParent, new Vector2(width, slotHeight), new Vector2(0f, y));
            ConfigureSaveLoadButton(slotButton);
            slotRect.SetAsLastSibling();

            TMP_Text label = i < saveLoadSlotTexts.Length ? saveLoadSlotTexts[i] : null;
            ConfigureSaveLoadSlotText(label, slotRect, slotHeight);
        }

        float lastSlotY = firstSlotY - (saveLoadSlotButtons.Length - 1) * (slotHeight + gap);
        float hintY = lastSlotY - slotHeight * 0.5f - gap - hintHeight * 0.5f;
        if (saveLoadMenuHintText != null)
        {
            RectTransform hintRect = saveLoadMenuHintText.rectTransform;
            ReparentForSaveLoadLayout(hintRect, layoutParent);
            PlaceCenteredRect(hintRect, layoutParent, new Vector2(width, hintHeight), new Vector2(0f, hintY));
            ConfigureSaveLoadText(saveLoadMenuHintText, hintHeight, TextAlignmentOptions.Center);
            hintRect.SetAsLastSibling();
        }

        Button closeButton = FindSaveLoadCloseButton();
        if (closeButton != null)
        {
            RectTransform closeRect = closeButton.transform as RectTransform;
            if (closeRect != null)
            {
                ReparentForSaveLoadLayout(closeRect, layoutParent);
                float minCloseY = panelBottomY + bottomInset + closeHeight * 0.5f;
                float closeY = Mathf.Max(hintY - hintHeight * 0.5f - gap - closeHeight * 0.5f, minCloseY);
                PlaceCenteredRect(closeRect, layoutParent, new Vector2(width * 0.72f, closeHeight), new Vector2(0f, closeY));
                ConfigureSaveLoadButton(closeButton);
                closeRect.SetAsLastSibling();

                TMP_Text closeLabel = closeButton.GetComponentInChildren<TMP_Text>(true);
                ConfigureSaveLoadText(closeLabel, closeHeight, TextAlignmentOptions.Center);
            }
        }
    }

    private RectTransform FindSaveLoadPanelRect()
    {
        if (saveLoadMenuRoot == null)
        {
            return null;
        }

        RectTransform bestRect = null;
        float bestArea = 0f;
        Image[] images = saveLoadMenuRoot.GetComponentsInChildren<Image>(true);
        foreach (Image image in images)
        {
            if (image == null || image.gameObject == saveLoadMenuRoot || image.GetComponent<Button>() != null)
            {
                continue;
            }

            RectTransform rect = image.transform as RectTransform;
            if (rect == null)
            {
                continue;
            }

            Vector2 size = rect.rect.size;
            float area = Mathf.Abs(size.x * size.y);
            if (area > bestArea)
            {
                bestArea = area;
                bestRect = rect;
            }
        }

        return bestRect;
    }

    private Button FindSaveLoadCloseButton()
    {
        if (saveLoadMenuRoot == null)
        {
            return null;
        }

        Button[] buttons = saveLoadMenuRoot.GetComponentsInChildren<Button>(true);
        foreach (Button button in buttons)
        {
            bool isSlot = false;
            foreach (Button slotButton in saveLoadSlotButtons)
            {
                if (button == slotButton)
                {
                    isSlot = true;
                    break;
                }
            }

            if (!isSlot)
            {
                return button;
            }
        }

        return null;
    }

    private void ReparentForSaveLoadLayout(RectTransform rect, RectTransform parent)
    {
        if (rect == null || parent == null)
        {
            return;
        }

        if (rect.parent != parent)
        {
            rect.SetParent(parent, false);
        }
    }

    private void PlaceCenteredRect(RectTransform rect, RectTransform parent, Vector2 size, Vector2 anchoredPosition)
    {
        if (rect == null || parent == null)
        {
            return;
        }

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = anchoredPosition;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    private void ConfigureSaveLoadButton(Button button)
    {
        if (button == null)
        {
            return;
        }

        Image image = button.GetComponent<Image>();
        if (image != null)
        {
            image.preserveAspect = false;
        }
    }

    private void ConfigureSaveLoadSlotText(TMP_Text label, RectTransform slotRect, float slotHeight)
    {
        if (label == null || slotRect == null)
        {
            return;
        }

        RectTransform labelRect = label.rectTransform;
        if (labelRect.parent != slotRect)
        {
            labelRect.SetParent(slotRect, false);
        }

        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.pivot = new Vector2(0.5f, 0.5f);
        labelRect.offsetMin = new Vector2(28f, 8f);
        labelRect.offsetMax = new Vector2(-58f, -8f);
        labelRect.localScale = Vector3.one;
        labelRect.localRotation = Quaternion.identity;
        ConfigureSaveLoadText(label, slotHeight, TextAlignmentOptions.MidlineLeft);
    }

    private void ConfigureSaveLoadText(TMP_Text text, float boxHeight, TextAlignmentOptions alignment)
    {
        if (text == null)
        {
            return;
        }

        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.enableAutoSizing = true;
        text.fontSizeMin = Mathf.Clamp(boxHeight * 0.34f, 14f, 28f);
        text.fontSizeMax = Mathf.Clamp(boxHeight * 0.52f, text.fontSizeMin, 38f);
        text.margin = Vector4.zero;
    }

    private void UpdateNameBoxVisibility(bool show)
    {
        if (nameBoxRoot == null)
        {
            return;
        }

        bool shouldShow = show || !hideNameBoxForNarration;
        nameBoxRoot.SetActive(shouldShow);
    }

    private void InitializeDialogueRoots()
    {
        if (dialogueTextBoxRoot != null)
        {
            dialogueTextBoxRoot.SetActive(true);
        }

        UpdateNameBoxVisibility(false);
        UpdateNameBoxPosition();
    }

    private void UpdateNameBoxPosition()
    {
        if (_responsiveStoryLayout != null)
        {
            _responsiveStoryLayout.Apply();
            return;
        }

        if (!stickNameBoxToDialogueTextBox || nameBoxRoot == null)
        {
            return;
        }

        RectTransform nameRect = nameBoxRoot.GetComponent<RectTransform>();
        if (nameRect == null)
        {
            return;
        }

        RectTransform textRect = null;
        if (dialogueTextBoxRoot != null)
        {
            textRect = dialogueTextBoxRoot.GetComponent<RectTransform>();
        }
        else if (dialogueBox != null)
        {
            textRect = dialogueBox.rectTransform.parent as RectTransform;
        }

        if (textRect == null)
        {
            return;
        }

        RectTransform parentRect = nameRect.parent as RectTransform;
        if (parentRect == null)
        {
            return;
        }

        // Stable local calculation: align NameBox to the DialogueBox top edge.
        float textTopLocalY = textRect.anchoredPosition.y + (textRect.rect.height * (1f - textRect.pivot.y));
        float nameCenterOffsetFromPivot = nameRect.rect.height * (0.5f - nameRect.pivot.y);
        float desiredAnchoredY = textTopLocalY - nameCenterOffsetFromPivot;
        Vector2 anchored = nameRect.anchoredPosition;
        float desiredAnchoredX = keepNameBoxXPosition
            ? anchored.x
            : textRect.anchoredPosition.x;

        if (Mathf.Abs(anchored.y - desiredAnchoredY) <= 0.01f &&
            Mathf.Abs(anchored.x - desiredAnchoredX) <= 0.01f)
        {
            return;
        }

        nameRect.anchoredPosition = new Vector2(desiredAnchoredX, desiredAnchoredY);
    }

    private void OnApplicationQuit()
    {
        EnsureNormalTimeScale();
    }
}
