using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Управляет мини-игрой сопоставления арканов и предметов, включая выбор карт, таймер и возврат в сюжет.
/// </summary>
public class ArcanaSyncMiniGameController : MonoBehaviour
{
    [Header("Flow")]
    [SerializeField] private string fallbackStorySceneName = SceneNames.Game;
    [SerializeField] private bool autoReturnToStoryOnWin = true;
    [SerializeField] private float autoReturnDelayOnWin = 1.2f;

    [Header("Round interface")]
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private Button hintButton;
    [SerializeField] private Button timerModeButton;
    [SerializeField] private Button inspectButton;
    [SerializeField] private Button pauseButton;

    [Header("Pause")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button returnButton;

    [Header("Card inspection")]
    [SerializeField] private GameObject cardInspectPanel;
    [SerializeField] private Image cardInspectImage;
    [SerializeField] private TMP_Text cardInspectTitleText;
    [SerializeField] private TMP_Text cardInspectDescriptionText;
    [SerializeField] private Button cardInspectCloseButton;

    [Header("Result")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button resultContinueButton;

    [Header("Timer and selection")]
    [SerializeField, Min(1f)] private float roundDurationSeconds = 70f;
    [SerializeField] private bool useTimer = true;
    [SerializeField] private Color matchedCardTint = new Color(0.52f, 0.52f, 0.60f);
    [SerializeField] private Color selectedCardColor = new Color(0.42f, 0.29f, 0.15f);

    [Header("Cards")]
    [SerializeField] private List<CardSlot> cardSlots = new List<CardSlot>(3);

    [Header("Objects")]
    [SerializeField] private List<ScanObjectSlot> scanObjects = new List<ScanObjectSlot>(3);

    [Serializable]
    private class CardSlot
    {
        public string cardId = string.Empty;
        public string displayName = string.Empty;
        [TextArea] public string description = string.Empty;
        public Button button = null;
        public Image icon = null;
        public TMP_Text label = null;
        public GameObject matchedBadge;
        [NonSerialized] public Color idleColor;
    }

    [Serializable]
    private class ScanObjectSlot
    {
        public string objectId = string.Empty;
        public Button button = null;
        public GameObject marker;
    }

    private readonly Dictionary<string, string> _fixedMatchByCard = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        { "FOOL", "Obj_Robot" },
        { "HERMIT", "Obj_Notes" },
        { "CHARIOT", "Obj_OldPhone" }
    };

    private readonly HashSet<string> _matchedCards = new HashSet<string>(StringComparer.Ordinal);

    private CardSlot _selectedCard;
    private bool _roundActive;
    private float _timeLeftSeconds;
    private Coroutine _autoReturnCoroutine;
    private bool _timerExpired;
    private readonly Dictionary<string, int> _mistakesByCard = new Dictionary<string, int>(StringComparer.Ordinal);
    private bool _timerEnabledThisRound;
    private bool _hasFocus = true;
    private bool _applicationPaused;
    private bool _returningToStory;
    private string _currentHint = string.Empty;

    private void Awake()
    {
        if (!ValidateSetup())
        {
            Debug.LogError("HidenTaro requires the scene interface, three cards and three matching objects.", this);
            enabled = false;
            return;
        }

        foreach (CardSlot card in cardSlots) card.idleColor = card.button.image.color;
        BindButtons();
    }

    private void OnEnable()
    {
        GameLocalization.LanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        GameLocalization.LanguageChanged -= HandleLanguageChanged;
        StopAutoReturnCoroutine();
    }

    private void Start()
    {
        StartNewRound();
    }

    private void HandleLanguageChanged()
    {
        GameLocalization.ApplyToScene();
        RefreshSelectionVisual();
        UpdateProgress();
        RefreshAssistance();
        if (cardInspectPanel.activeSelf && _selectedCard != null)
        {
            ShowInspect(_selectedCard);
        }
    }

    public void StartNewRound()
    {
        if (_returningToStory) return;
        StopAutoReturnCoroutine();
        _matchedCards.Clear();
        _mistakesByCard.Clear();
        _selectedCard = null;
        _timerExpired = false;
        _timeLeftSeconds = Mathf.Max(1f, roundDurationSeconds);
        _timerEnabledThisRound = useTimer && ReadingPreferences.TimedMiniGames;
        _roundActive = true;

        cardInspectPanel.SetActive(false);
        pausePanel.SetActive(false);
        resultPanel.SetActive(false);
        foreach (ScanObjectSlot obj in scanObjects)
        {
            obj.button.gameObject.SetActive(true);
        }

        UpdateProgress();
        RefreshSelectionVisual();
        SetHint("Выберите карту, затем объект.");
    }

    private void Update()
    {
        if (_returningToStory) return;
        if (_roundActive && MiniGameAssistUi.IsEscapePressed())
        {
            if (cardInspectPanel.activeSelf) HideInspect();
            else TogglePause();
        }
        if (_roundActive && !pausePanel.activeSelf && !cardInspectPanel.activeSelf && MiniGameAssistUi.IsHintPressed())
        {
            RequestHint();
        }
        if (!_roundActive || !_timerEnabledThisRound || !_hasFocus || _applicationPaused ||
            pausePanel.activeSelf || cardInspectPanel.activeSelf)
        {
            return;
        }

        _timeLeftSeconds = Mathf.Max(0f, _timeLeftSeconds - Time.deltaTime);
        UpdateTimerVisual();

        if (_timeLeftSeconds <= 0f)
        {
            _timerEnabledThisRound = false;
            _timerExpired = true;
            SetHint(MiniGameAssistUi.Localized(
                "Время вышло. Собранные пары сохранены — продолжайте без таймера.",
                "Time is up. Your pairs are kept — continue without a timer.",
                "Die Zeit ist abgelaufen. Deine Paare bleiben erhalten — spiele ohne Zeitlimit weiter."));
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        _hasFocus = hasFocus;
    }

    private void OnApplicationPause(bool paused)
    {
        _applicationPaused = paused;
    }

    public void ToggleTimerMode()
    {
        if (!_roundActive || !useTimer || cardInspectPanel.activeSelf)
        {
            return;
        }
        SetTimerEnabled(!_timerEnabledThisRound);
    }

    private void SetTimerEnabled(bool enabled)
    {
        _timerEnabledThisRound = enabled && useTimer;
        ReadingPreferences.TimedMiniGames = _timerEnabledThisRound;
        if (_timerEnabledThisRound && _timerExpired)
        {
            _timeLeftSeconds = Mathf.Max(1f, roundDurationSeconds);
            _timerExpired = false;
        }
        RefreshAssistance();
    }

    public void RequestHint()
    {
        if (!_roundActive || pausePanel.activeSelf || cardInspectPanel.activeSelf)
        {
            return;
        }
        if (_selectedCard == null)
        {
            SetHint(MiniGameAssistUi.Localized(
                "Выберите карту, прочитайте её описание и найдите подходящий предмет.",
                "Select a card, read its description and find the matching object.",
                "Wähle eine Karte, lies ihre Beschreibung und finde den passenden Gegenstand."));
            return;
        }
        _mistakesByCard.TryGetValue(_selectedCard.cardId, out int level);
        _mistakesByCard[_selectedCard.cardId] = level + 1;
        SetHint(GetCardHint(_selectedCard, level + 1));
    }

    private string GetCardHint(CardSlot card, int level)
    {
        if (level < 2 && !string.IsNullOrWhiteSpace(card.description))
        {
            return GameLocalization.T(card.description);
        }
        switch (card.cardId)
        {
            case "FOOL":
                return MiniGameAssistUi.Localized("Шут: ищите игрушку на полу.", "The Fool: look for the toy on the floor.", "Der Narr: suche das Spielzeug auf dem Boden.");
            case "HERMIT":
                return MiniGameAssistUi.Localized("Отшельник: выберите тетрадь с записями.", "The Hermit: choose the notebook.", "Der Eremit: wähle das Notizbuch.");
            case "CHARIOT":
                return MiniGameAssistUi.Localized("Колесница: выберите старый телефон на столе.", "The Chariot: choose the old phone on the desk.", "Der Wagen: wähle das alte Telefon auf dem Tisch.");
            default:
                return GameLocalization.T(card.description);
        }
    }

    public void ReturnToStory()
    {
        if (_returningToStory) return;
        _returningToStory = true;
        PrepareForSceneExit();
        GameSaveSystem.PrepareStoryReturn();
        string sceneName = GameSaveSystem.GetSavedSceneName(fallbackStorySceneName);
        SceneTransitionFader.LoadScene(sceneName);
    }

    private void PrepareForSceneExit()
    {
        _roundActive = false;
        StopAutoReturnCoroutine();
    }

    private void TogglePause()
    {
        if (!_roundActive || cardInspectPanel.activeSelf) return;
        pausePanel.SetActive(!pausePanel.activeSelf);
    }

    private void BindButtons()
    {
        hintButton.onClick.AddListener(RequestHint);
        timerModeButton.onClick.AddListener(ToggleTimerMode);
        inspectButton.onClick.AddListener(() => ShowInspect(_selectedCard));
        pauseButton.onClick.AddListener(TogglePause);
        resumeButton.onClick.AddListener(TogglePause);
        restartButton.onClick.AddListener(StartNewRound);
        returnButton.onClick.AddListener(ReturnToStory);
        resultContinueButton.onClick.AddListener(ReturnToStory);
        cardInspectCloseButton.onClick.AddListener(HideInspect);

        for (int i = 0; i < cardSlots.Count; i++)
        {
            int index = i;
            if (cardSlots[i] != null && cardSlots[i].button != null)
            {
                cardSlots[i].button.onClick.AddListener(() => OnCardClicked(index));
            }
        }

        for (int i = 0; i < scanObjects.Count; i++)
        {
            int index = i;
            if (scanObjects[i] != null && scanObjects[i].button != null)
            {
                scanObjects[i].button.onClick.AddListener(() => OnObjectClicked(index));
            }
        }
    }

    private bool ValidateSetup()
    {
        if (hintText == null || progressText == null || timerText == null || hintButton == null ||
            timerModeButton == null || inspectButton == null || pauseButton == null || pausePanel == null ||
            resumeButton == null || restartButton == null || returnButton == null || resultPanel == null ||
            resultText == null || resultContinueButton == null || cardInspectPanel == null ||
            cardInspectImage == null || cardInspectTitleText == null || cardInspectDescriptionText == null ||
            cardInspectCloseButton == null)
        {
            return false;
        }

        if (cardSlots == null || cardSlots.Count != 3 || scanObjects == null || scanObjects.Count != 3)
        {
            return false;
        }

        var cardIds = new HashSet<string>(StringComparer.Ordinal);
        var objectIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < 3; i++)
        {
            CardSlot card = cardSlots[i];
            ScanObjectSlot obj = scanObjects[i];
            if (card == null || card.button == null || card.button.image == null || card.icon == null || card.label == null ||
                card.matchedBadge == null || string.IsNullOrWhiteSpace(card.cardId))
            {
                return false;
            }
            if (obj == null || obj.button == null || obj.marker == null || string.IsNullOrWhiteSpace(obj.objectId))
            {
                return false;
            }
            if (!cardIds.Add(card.cardId) || !objectIds.Add(obj.objectId) || !_fixedMatchByCard.ContainsKey(card.cardId))
            {
                return false;
            }
        }
        foreach (string cardId in cardIds)
        {
            if (!objectIds.Contains(_fixedMatchByCard[cardId]))
            {
                return false;
            }
        }
        return true;
    }

    private void OnCardClicked(int index)
    {
        if (!_roundActive || pausePanel.activeSelf || cardInspectPanel.activeSelf || index < 0 || index >= cardSlots.Count)
        {
            return;
        }

        CardSlot slot = cardSlots[index];
        if (slot == null || _matchedCards.Contains(slot.cardId))
        {
            return;
        }

        _selectedCard = slot;
        RefreshSelectionVisual();
        SetHint(GameLocalization.Format("Выбрана карта: {0}. Теперь выберите объект.", GameLocalization.T(slot.displayName)));

        ShowInspect(slot);
    }

    private void OnObjectClicked(int index)
    {
        if (!_roundActive || pausePanel.activeSelf || cardInspectPanel.activeSelf || index < 0 || index >= scanObjects.Count)
        {
            return;
        }
        if (_selectedCard == null)
        {
            SetHint(MiniGameAssistUi.Localized("Сначала выберите одну из карт.", "Choose a card first.", "Wähle zuerst eine Karte."));
            return;
        }

        ScanObjectSlot obj = scanObjects[index];
        if (obj == null || !obj.button.gameObject.activeSelf)
        {
            return;
        }

        if (!_fixedMatchByCard.TryGetValue(_selectedCard.cardId, out string targetObjectId))
        {
            SetHint("Для карты не задана привязка.");
            return;
        }

        bool isCorrect = string.Equals(targetObjectId, obj.objectId, StringComparison.Ordinal);
        if (!isCorrect)
        {
            _mistakesByCard.TryGetValue(_selectedCard.cardId, out int mistakes);
            _mistakesByCard[_selectedCard.cardId] = mistakes + 1;
            SetHint(MiniGameAssistUi.Localized("Пока не совпало. ", "No match yet. ", "Noch kein Treffer. ") + GetCardHint(_selectedCard, mistakes + 1));
            return;
        }

        CardSlot matchedCard = _selectedCard;
        _matchedCards.Add(matchedCard.cardId);
        obj.button.gameObject.SetActive(false);
        _selectedCard = null;
        RefreshSelectionVisual();
        UpdateProgress();

        if (_matchedCards.Count >= 3)
        {
            FinishRound();
        }
        else
        {
            SetHint("Верно. Выберите следующую карту.");
        }
    }

    private void RefreshSelectionVisual()
    {
        foreach (CardSlot card in cardSlots)
        {
            bool matched = _matchedCards.Contains(card.cardId);
            bool selected = _selectedCard == card;
            card.button.image.color = selected ? selectedCardColor : card.idleColor;
            card.button.interactable = _roundActive && !matched;
            card.icon.color = matched ? matchedCardTint : Color.white;
            card.label.text = GameLocalization.T(card.displayName);
            card.matchedBadge.SetActive(matched);
        }

        foreach (ScanObjectSlot obj in scanObjects)
        {
            bool canMatch = _roundActive && _selectedCard != null;
            obj.marker.SetActive(canMatch);
            obj.button.interactable = canMatch;
        }

        inspectButton.interactable = _roundActive && _selectedCard != null;
    }

    private void ShowInspect(CardSlot card)
    {
        if (card == null || !_roundActive || pausePanel.activeSelf) return;
        cardInspectTitleText.text = GameLocalization.T(card.displayName);
        cardInspectDescriptionText.text = GameLocalization.T(card.description);
        cardInspectImage.sprite = card.icon.sprite;
        cardInspectPanel.SetActive(true);
    }

    private void HideInspect()
    {
        cardInspectPanel.SetActive(false);
    }

    private void UpdateProgress()
    {
        progressText.text = MiniGameAssistUi.Localized("Пары", "Pairs", "Paare") + $"  {_matchedCards.Count}/3";
    }

    private void SetHint(string value)
    {
        _currentHint = value;
        RefreshAssistance();
    }

    private void RefreshAssistance()
    {
        hintText.text = GameLocalization.T(_currentHint);
        MiniGameAssistUi.SetAction(timerModeButton, _timerEnabledThisRound
            ? MiniGameAssistUi.Localized("Без таймера", "No timer", "Ohne Zeitlimit")
            : MiniGameAssistUi.Localized("Включить таймер", "Enable timer", "Timer aktivieren"), _roundActive && useTimer);
        UpdateTimerVisual();
    }

    private void UpdateTimerVisual()
    {
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, _timeLeftSeconds));
        timerText.text = _timerEnabledThisRound ? $"{seconds / 60:00}:{seconds % 60:00}" : "—";
    }

    private void FinishRound()
    {
        _roundActive = false;
        _selectedCard = null;
        HideInspect();
        RefreshSelectionVisual();
        SetHint("Все 3 пары собраны.");
        resultText.text = GameLocalization.T("Все 3 пары собраны.");
        resultPanel.SetActive(true);
        if (autoReturnToStoryOnWin)
        {
            _autoReturnCoroutine = StartCoroutine(AutoReturnToStoryCoroutine());
        }
    }

    private void StopAutoReturnCoroutine()
    {
        if (_autoReturnCoroutine == null) return;
        StopCoroutine(_autoReturnCoroutine);
        _autoReturnCoroutine = null;
    }

    private IEnumerator AutoReturnToStoryCoroutine()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, autoReturnDelayOnWin));
        _autoReturnCoroutine = null;
        ReturnToStory();
    }
}

/// <summary>
/// Small runtime help panel for legacy scenes whose hint fields were never wired.
/// Uses the scene's existing font and canvas; no prefabs or resource assets are required.
/// </summary>
internal sealed class MiniGameAssistUi
{
    private readonly GameObject _root;
    private readonly TMP_Text _message;
    private readonly List<Button> _actions = new List<Button>();
    private readonly TMP_FontAsset _font;
    private Rect _lastSafeArea;
    private Vector2 _lastScreenSize;
    private float _lastTextScale = -1f;

    private MiniGameAssistUi(GameObject root, TMP_Text message, TMP_FontAsset font)
    {
        _root = root;
        _message = message;
        _font = font;
    }

    public static MiniGameAssistUi Create(MonoBehaviour owner, TMP_Text template = null)
    {
        Canvas canvas = owner.GetComponentInParent<Canvas>();
        if (canvas == null && template != null)
        {
            canvas = template.GetComponentInParent<Canvas>();
        }
        if (canvas == null)
        {
            foreach (Canvas candidate in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (candidate != null && candidate.gameObject.scene == owner.gameObject.scene &&
                    candidate.isRootCanvas && candidate.renderMode != RenderMode.WorldSpace)
                {
                    canvas = candidate;
                    break;
                }
            }
        }
        if (canvas == null)
        {
            return null;
        }
        if (template == null)
        {
            template = canvas.GetComponentInChildren<TMP_Text>(true);
        }
        TMP_FontAsset font = template != null ? template.font : TMP_Settings.defaultFontAsset;
        GameObject root = new GameObject("MiniGameHelp", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        root.transform.SetParent(canvas.transform, false);
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.025f, 0.855f);
        rect.anchorMax = new Vector2(0.975f, 0.99f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image background = root.GetComponent<Image>();
        background.color = new Color(0.045f, 0.035f, 0.075f, 0.94f);
        background.raycastTarget = false;

        TMP_Text message = CreateText(rect, "Instructions", font);
        RectTransform messageRect = message.rectTransform;
        messageRect.anchorMin = new Vector2(0.025f, 0.42f);
        messageRect.anchorMax = new Vector2(0.975f, 0.96f);
        messageRect.offsetMin = Vector2.zero;
        messageRect.offsetMax = Vector2.zero;
        message.alignment = TextAlignmentOptions.Center;
        var panel = new MiniGameAssistUi(root, message, font);
        panel.RefreshLayout();
        return panel;
    }

    public Button AddAction(UnityEngine.Events.UnityAction action)
    {
        GameObject buttonRoot = new GameObject("HelpAction", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonRoot.transform.SetParent(_root.transform, false);
        Image background = buttonRoot.GetComponent<Image>();
        background.color = new Color(0.19f, 0.14f, 0.27f, 1f);
        Button button = buttonRoot.GetComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(action);
        TMP_Text label = CreateText(buttonRoot.GetComponent<RectTransform>(), "Label", _font);
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(8f, 0f);
        label.rectTransform.offsetMax = new Vector2(-8f, 0f);
        _actions.Add(button);
        for (int i = 0; i < _actions.Count; i++)
        {
            RectTransform rect = _actions[i].transform as RectTransform;
            float width = 0.95f / _actions.Count;
            rect.anchorMin = new Vector2(0.025f + i * width + 0.005f, 0.055f);
            rect.anchorMax = new Vector2(0.025f + (i + 1) * width - 0.005f, 0.38f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        _lastTextScale = -1f;
        RefreshLayout();
        return button;
    }

    public void RefreshLayout()
    {
        if (_root == null || Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }
        Rect safeArea = Screen.safeArea;
        Vector2 screenSize = new Vector2(Screen.width, Screen.height);
        float textScale = ReadingPreferences.TextScale;
        if (_lastSafeArea == safeArea && _lastScreenSize == screenSize && Mathf.Approximately(_lastTextScale, textScale))
        {
            return;
        }
        _lastSafeArea = safeArea;
        _lastScreenSize = screenSize;
        _lastTextScale = textScale;
        float left = safeArea.xMin / screenSize.x;
        float bottom = safeArea.yMin / screenSize.y;
        float width = safeArea.width / screenSize.x;
        float height = safeArea.height / screenSize.y;
        float panelHeight = Mathf.Clamp(0.135f * textScale, 0.115f, 0.185f);
        RectTransform rect = _root.transform as RectTransform;
        rect.anchorMin = new Vector2(left + width * 0.025f, bottom + height * (0.99f - panelHeight));
        rect.anchorMax = new Vector2(left + width * 0.975f, bottom + height * 0.99f);
        foreach (TMP_Text text in _root.GetComponentsInChildren<TMP_Text>(true))
        {
            text.fontSizeMin = 14f * textScale;
            text.fontSizeMax = 32f * textScale;
        }
    }

    private static TMP_Text CreateText(RectTransform parent, string name, TMP_FontAsset font)
    {
        GameObject textRoot = new GameObject(name, typeof(RectTransform));
        textRoot.transform.SetParent(parent, false);
        TMP_Text text = textRoot.AddComponent<TextMeshProUGUI>();
        if (font != null)
        {
            text.font = font;
        }
        text.enableAutoSizing = true;
        text.fontSizeMin = 14f;
        text.fontSizeMax = 32f;
        text.color = new Color(0.98f, 0.92f, 0.79f, 1f);
        text.raycastTarget = false;
        return text;
    }

    public void SetMessage(string message)
    {
        if (_message != null)
        {
            _message.text = message;
        }
    }

    public void BringToFront()
    {
        if (_root != null)
        {
            _root.transform.SetAsLastSibling();
        }
    }

    public void Destroy()
    {
        if (_root != null)
        {
            UnityEngine.Object.Destroy(_root);
        }
    }

    public static void SetAction(Button button, string label, bool interactable = true)
    {
        if (button == null)
        {
            return;
        }
        button.interactable = interactable;
        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            text.text = label;
        }
    }

    public static string Localized(string russian, string english, string german)
    {
        return GameLocalization.IsEnglish ? english : GameLocalization.IsGerman ? german : russian;
    }

    public static int ReadDigit()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard == null)
        {
            return -1;
        }
        for (int i = 0; i < 10; i++)
        {
            if (keyboard[DigitKeys[i]].wasPressedThisFrame || keyboard[NumpadKeys[i]].wasPressedThisFrame)
            {
                return i;
            }
        }
#else
        for (int i = 0; i < 10; i++)
        {
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0 + i)) || Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0 + i)))
            {
                return i;
            }
        }
#endif
        return -1;
    }

#if ENABLE_INPUT_SYSTEM
    private static readonly UnityEngine.InputSystem.Key[] DigitKeys =
    {
        UnityEngine.InputSystem.Key.Digit0, UnityEngine.InputSystem.Key.Digit1, UnityEngine.InputSystem.Key.Digit2,
        UnityEngine.InputSystem.Key.Digit3, UnityEngine.InputSystem.Key.Digit4, UnityEngine.InputSystem.Key.Digit5,
        UnityEngine.InputSystem.Key.Digit6, UnityEngine.InputSystem.Key.Digit7, UnityEngine.InputSystem.Key.Digit8,
        UnityEngine.InputSystem.Key.Digit9
    };
    private static readonly UnityEngine.InputSystem.Key[] NumpadKeys =
    {
        UnityEngine.InputSystem.Key.Numpad0, UnityEngine.InputSystem.Key.Numpad1, UnityEngine.InputSystem.Key.Numpad2,
        UnityEngine.InputSystem.Key.Numpad3, UnityEngine.InputSystem.Key.Numpad4, UnityEngine.InputSystem.Key.Numpad5,
        UnityEngine.InputSystem.Key.Numpad6, UnityEngine.InputSystem.Key.Numpad7, UnityEngine.InputSystem.Key.Numpad8,
        UnityEngine.InputSystem.Key.Numpad9
    };
    public static bool IsEscapePressed() => UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true;
    public static bool IsHintPressed() => UnityEngine.InputSystem.Keyboard.current?.hKey.wasPressedThisFrame == true;
    public static bool IsBackspacePressed() => UnityEngine.InputSystem.Keyboard.current?.backspaceKey.wasPressedThisFrame == true;
    public static bool IsClearPressed() => UnityEngine.InputSystem.Keyboard.current?.deleteKey.wasPressedThisFrame == true;
    public static bool IsSubmitPressed() => UnityEngine.InputSystem.Keyboard.current?.enterKey.wasPressedThisFrame == true || UnityEngine.InputSystem.Keyboard.current?.numpadEnterKey.wasPressedThisFrame == true;
#else
    public static bool IsEscapePressed() => Input.GetKeyDown(KeyCode.Escape);
    public static bool IsHintPressed() => Input.GetKeyDown(KeyCode.H);
    public static bool IsBackspacePressed() => Input.GetKeyDown(KeyCode.Backspace);
    public static bool IsClearPressed() => Input.GetKeyDown(KeyCode.Delete);
    public static bool IsSubmitPressed() => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
}
