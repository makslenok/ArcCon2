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
    [SerializeField] private bool autoStartOnAwake = true;
    [SerializeField] private bool autoReturnToStoryOnWin = true;
    [SerializeField] private float autoReturnDelayOnWin = 1.2f;

    [Header("UI")]
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button startButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button returnButton;

    [Header("End Overlay")]
    [SerializeField] private Vector2 endOverlaySize = new Vector2(760f, 220f);
    [SerializeField] private float endOverlayFadeDuration = 0.45f;
    [SerializeField] private float endOverlayHoldDuration = 1.1f;
    [SerializeField] private Color endOverlayBackdropColor = new Color(0.18f, 0.04f, 0.28f, 0.72f);
    [SerializeField] private Color successTextColor = new Color(0.95f, 0.74f, 0.34f, 1f);
    [SerializeField] private Color failureTextColor = new Color(0.78f, 0.78f, 0.84f, 1f);

    [Header("Card Inspect")]
    [SerializeField] private bool showCardInspectOnSelect = true;
    [SerializeField] private GameObject cardInspectPanel;
    [SerializeField] private Image cardInspectImage;
    [SerializeField] private TMP_Text cardInspectTitleText;
    [SerializeField] private TMP_Text cardInspectDescriptionText;
    [SerializeField] private Button cardInspectCloseButton;

    [Header("Match Animation")]
    [SerializeField] private RectTransform matchAnimationLayer;
    [SerializeField] private Image matchAnimationImagePrefab;
    [SerializeField] private float matchFlyDuration = 0.35f;
    [SerializeField] private AnimationCurve matchFlyCurve = null;
    [SerializeField] private Color matchedCardTint = new Color(0.28f, 0.28f, 0.32f, 1f);

    [Header("Timer")]
    [SerializeField] private float roundDurationSeconds = 45f;
    [SerializeField] private bool useTimer = true;
    [SerializeField] private bool pauseTimerWhileInspecting = true;
    [SerializeField] private Image timerSecondTensImage;
    [SerializeField] private Image timerSecondOnesImage;
    [SerializeField] private List<Sprite> timerDigitSprites = new List<Sprite>(10);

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
    }

    [Serializable]
    private class ScanObjectSlot
    {
        public string objectId = string.Empty;
        public Button button = null;
        public Image icon = null;
        public TMP_Text label = null;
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
    private Coroutine _endOverlayCoroutine;
    private CanvasGroup _endOverlayGroup;
    private Image _endOverlayImage;
    private TMP_Text _endOverlayText;
    private GameObject _inspectCardCaptionRoot;
    private TMP_Text _inspectCardCaptionText;
    private MiniGameAssistUi _assistUi;
    private Button _hintButton;
    private Button _timerModeButton;
    private readonly Dictionary<string, int> _mistakesByCard = new Dictionary<string, int>(StringComparer.Ordinal);
    private bool _timerEnabledThisRound;
    private bool _hasFocus = true;
    private bool _applicationPaused;
    private bool _returningToStory;
    private string _currentHint = string.Empty;

    private void Awake()
    {
        if (matchFlyCurve == null || matchFlyCurve.length == 0)
        {
            matchFlyCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        }

        BindButtons();
        HideInspect();
    }

    private void OnEnable()
    {
        GameLocalization.LanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        GameLocalization.LanguageChanged -= HandleLanguageChanged;
        StopEndOverlayCoroutine();
        StopAutoReturnCoroutine();
    }

    private void OnDestroy()
    {
        StopEndOverlayCoroutine();
        StopAutoReturnCoroutine();
        _assistUi?.Destroy();
    }

    private void Start()
    {
        GameLocalization.ApplyToScene();
        _assistUi = MiniGameAssistUi.Create(this, hintText != null ? hintText : cardInspectDescriptionText);
        if (_assistUi != null)
        {
            _hintButton = _assistUi.AddAction(RequestHint);
            _timerModeButton = _assistUi.AddAction(ToggleTimerMode);
        }
        if (autoStartOnAwake)
        {
            StartNewRound();
        }
        else
        {
            SetHint("Нажмите «Старт».");
            SetProgress("0/3");
            SetResult(string.Empty);
        }
    }

    private void HandleLanguageChanged()
    {
        GameLocalization.ApplyToScene();
        if (_roundActive)
        {
            if (_selectedCard != null)
            {
                _mistakesByCard.TryGetValue(_selectedCard.cardId, out int level);
                _currentHint = level > 0 ? GetCardHint(_selectedCard, level) : "Выберите карту, затем объект.";
            }
            else
            {
                _currentHint = "Выберите карту, затем объект.";
            }
        }
        if (_selectedCard != null && cardInspectPanel != null && cardInspectPanel.activeSelf)
        {
            ShowInspect(_selectedCard);
        }
        RefreshAssistance();
    }

    public void StartNewRound()
    {
        if (_returningToStory) return;
        StopAutoReturnCoroutine();
        StopEndOverlayCoroutine();

        _matchedCards.Clear();
        _mistakesByCard.Clear();
        _selectedCard = null;
        HideInspect();
        _timeLeftSeconds = Mathf.Max(1f, roundDurationSeconds);
        _timerEnabledThisRound = useTimer && ReadingPreferences.TimedMiniGames;
        _roundActive = ValidateSetup();
        ResetCardAndObjectVisuals();

        if (!_roundActive)
        {
            SetResult("Ошибка");
            SetHint("Проверьте настройку: 3 карты и 3 объекта.");
            return;
        }

        for (int i = 0; i < cardSlots.Count; i++)
        {
            CardSlot slot = cardSlots[i];
            if (slot != null && slot.label != null)
            {
                slot.label.text = GameLocalization.T(string.IsNullOrWhiteSpace(slot.displayName) ? slot.cardId : slot.displayName);
            }
        }

        for (int i = 0; i < scanObjects.Count; i++)
        {
            ScanObjectSlot slot = scanObjects[i];
            if (slot != null && slot.label != null)
            {
                slot.label.text = string.Empty;
                slot.label.gameObject.SetActive(false);
            }
        }

        SetResult(string.Empty);
        HideEndOverlay();
        SetProgress("0/3");
        SetHint("Выберите карту, затем объект.");
        UpdateTimerVisual();
        RefreshSelectionVisual();
        RefreshAssistance();
    }

    private void Update()
    {
        if (_returningToStory) return;
        _assistUi?.RefreshLayout();
        if (MiniGameAssistUi.IsEscapePressed())
        {
            HideInspect();
        }
        if (_roundActive && MiniGameAssistUi.IsHintPressed())
        {
            RequestHint();
        }
        if (_roundActive && _timerEnabledThisRound != (useTimer && ReadingPreferences.TimedMiniGames))
        {
            SetTimerEnabled(ReadingPreferences.TimedMiniGames);
        }
        if (!_roundActive || !_timerEnabledThisRound || !_hasFocus || _applicationPaused ||
            (pauseTimerWhileInspecting && cardInspectPanel != null && cardInspectPanel.activeInHierarchy))
        {
            return;
        }

        _timeLeftSeconds = Mathf.Max(0f, _timeLeftSeconds - Time.deltaTime);
        UpdateTimerVisual();

        if (_timeLeftSeconds <= 0f)
        {
            SetTimerEnabled(false);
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
        if (!_roundActive || !useTimer)
        {
            return;
        }
        SetTimerEnabled(!_timerEnabledThisRound);
    }

    private void SetTimerEnabled(bool enabled)
    {
        _timerEnabledThisRound = enabled && useTimer;
        ReadingPreferences.TimedMiniGames = _timerEnabledThisRound;
        if (_timerEnabledThisRound && _timeLeftSeconds <= 0f)
        {
            _timeLeftSeconds = Mathf.Max(1f, roundDurationSeconds);
        }
        UpdateTimerVisual();
        RefreshAssistance();
    }

    public void RequestHint()
    {
        if (!_roundActive)
        {
            return;
        }
        if (_selectedCard == null)
        {
            SetHint(MiniGameAssistUi.Localized(
                "Нажмите карту и прочитайте её описание. Затем закройте карту и выберите предмет в комнате.",
                "Select a card and read its description. Then close it and choose an object in the room.",
                "Wähle eine Karte und lies ihre Beschreibung. Schließe sie danach und wähle einen Gegenstand im Zimmer."));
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
        HideInspect();
        HideEndOverlay();
        SetResult(string.Empty);
    }

    private void BindButtons()
    {
        if (startButton != null)
        {
            startButton.onClick.RemoveAllListeners();
            startButton.onClick.AddListener(StartNewRound);
        }

        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(StartNewRound);
        }

        if (returnButton != null)
        {
            returnButton.onClick.RemoveAllListeners();
            returnButton.onClick.AddListener(ReturnToStory);
        }

        if (cardInspectCloseButton != null)
        {
            cardInspectCloseButton.onClick.RemoveAllListeners();
            cardInspectCloseButton.onClick.AddListener(HideInspect);
        }

        for (int i = 0; i < cardSlots.Count; i++)
        {
            int index = i;
            if (cardSlots[i] != null && cardSlots[i].button != null)
            {
                cardSlots[i].button.onClick.RemoveAllListeners();
                cardSlots[i].button.onClick.AddListener(() => OnCardClicked(index));
            }
        }

        for (int i = 0; i < scanObjects.Count; i++)
        {
            int index = i;
            if (scanObjects[i] != null && scanObjects[i].button != null)
            {
                scanObjects[i].button.onClick.RemoveAllListeners();
                scanObjects[i].button.onClick.AddListener(() => OnObjectClicked(index));
            }
        }
    }

    private bool ValidateSetup()
    {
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
            if (card == null || card.button == null || string.IsNullOrWhiteSpace(card.cardId))
            {
                return false;
            }
            if (obj == null || obj.button == null || string.IsNullOrWhiteSpace(obj.objectId))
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
        if (!_roundActive || index < 0 || index >= cardSlots.Count)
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

        if (showCardInspectOnSelect)
        {
            ShowInspect(slot);
        }
    }

    private void OnObjectClicked(int index)
    {
        if (!_roundActive || index < 0 || index >= scanObjects.Count)
        {
            return;
        }
        if (_selectedCard == null)
        {
            SetHint(MiniGameAssistUi.Localized("Сначала выберите одну из карт.", "Choose a card first.", "Wähle zuerst eine Karte."));
            return;
        }

        ScanObjectSlot obj = scanObjects[index];
        if (obj == null)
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
        HideInspect();
        StartCoroutine(HandleCorrectMatchCoroutine(matchedCard, obj));
        _matchedCards.Add(matchedCard.cardId);
        HideMatchedObject(obj);
        SetCardMatchedVisual(matchedCard, true);
        _selectedCard = null;
        RefreshSelectionVisual();
        UpdateProgress();

        if (_matchedCards.Count >= 3)
        {
            FinishRound(true);
        }
        else
        {
            SetHint("Верно. Выберите следующую карту.");
        }
    }

    private IEnumerator HandleCorrectMatchCoroutine(CardSlot card, ScanObjectSlot obj)
    {
        if (card == null || obj == null)
        {
            yield break;
        }

        Image sourceImage = obj.icon != null ? obj.icon : obj.button.image;
        Image cardImage = card.icon != null ? card.icon : card.button.image;
        if (sourceImage == null || cardImage == null)
        {
            yield break;
        }

        RectTransform layer = matchAnimationLayer;
        if (layer == null)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                layer = canvas.transform as RectTransform;
            }
        }

        if (layer == null || matchAnimationImagePrefab == null)
        {
            yield break;
        }

        Image flyImage = Instantiate(matchAnimationImagePrefab, layer);
        flyImage.gameObject.SetActive(true);
        flyImage.sprite = sourceImage.sprite;
        flyImage.SetNativeSize();

        RectTransform flyRect = flyImage.rectTransform;
        flyRect.anchorMin = new Vector2(0.5f, 0.5f);
        flyRect.anchorMax = new Vector2(0.5f, 0.5f);
        flyRect.pivot = new Vector2(0.5f, 0.5f);
        flyRect.localScale = Vector3.one;

        Vector2 start = WorldToAnchoredPosition(layer, sourceImage.rectTransform.position);
        Vector2 end = WorldToAnchoredPosition(layer, cardImage.rectTransform.position);
        flyRect.anchoredPosition = start;

        float duration = Mathf.Max(0.05f, matchFlyDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = matchFlyCurve.Evaluate(t);
            flyRect.anchoredPosition = Vector2.LerpUnclamped(start, end, eased);
            yield return null;
        }

        flyRect.anchoredPosition = end;

        Destroy(flyImage.gameObject);
    }

    private static Vector2 WorldToAnchoredPosition(RectTransform parent, Vector3 world)
    {
        Canvas canvas = parent.GetComponentInParent<Canvas>();
        Camera uiCamera = null;
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = canvas.worldCamera;
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent,
            RectTransformUtility.WorldToScreenPoint(uiCamera, world),
            uiCamera,
            out Vector2 localPoint
        );

        return localPoint;
    }

    private void RefreshSelectionVisual()
    {
        for (int i = 0; i < cardSlots.Count; i++)
        {
            CardSlot slot = cardSlots[i];
            if (slot == null || slot.button == null)
            {
                continue;
            }

            ColorBlock cb = slot.button.colors;
            bool selected = _selectedCard == slot;
            bool matched = _matchedCards.Contains(slot.cardId);
            Color normal = matched ? matchedCardTint : Color.white;
            cb.normalColor = selected ? new Color(0.85f, 0.95f, 1f, 1f) : normal;
            cb.disabledColor = matchedCardTint;
            slot.button.colors = cb;
            slot.button.interactable = !matched;

            if (slot.icon != null)
            {
                slot.icon.color = matched ? matchedCardTint : Color.white;
            }
        }
    }

    private void ShowInspect(CardSlot card)
    {
        if (cardInspectPanel == null || card == null)
        {
            return;
        }

        if (cardInspectTitleText != null)
        {
            cardInspectTitleText.text = GameLocalization.T(card.displayName);
        }

        if (cardInspectDescriptionText != null)
        {
            cardInspectDescriptionText.text = GameLocalization.T(card.description);
        }

        if (cardInspectImage != null)
        {
            Sprite s = card.icon != null ? card.icon.sprite : null;
            cardInspectImage.sprite = s;
            cardInspectImage.enabled = s != null;
            UpdateInspectCardCaption(card.displayName);
        }

        cardInspectPanel.SetActive(true);
        RefreshAssistance();
    }

    private void UpdateInspectCardCaption(string displayName)
    {
        if (cardInspectImage == null)
        {
            return;
        }

        EnsureInspectCardCaption();
        if (_inspectCardCaptionText == null)
        {
            return;
        }

        if (_inspectCardCaptionRoot != null)
        {
            _inspectCardCaptionRoot.SetActive(false);
        }

        _inspectCardCaptionText.text = string.Empty;
    }

    private void EnsureInspectCardCaption()
    {
        if (_inspectCardCaptionText != null || cardInspectImage == null)
        {
            return;
        }

        GameObject caption = new GameObject("LocalizedCardCaption", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = caption.GetComponent<RectTransform>();
        rect.SetParent(cardInspectImage.rectTransform, false);
        rect.anchorMin = new Vector2(0.18f, 0.02f);
        rect.anchorMax = new Vector2(0.82f, 0.14f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;

        Image backdrop = caption.GetComponent<Image>();
        backdrop.color = new Color(0.93f, 0.82f, 0.67f, 0.96f);

        GameObject labelObject = new GameObject("Label", typeof(RectTransform));
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.SetParent(rect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        labelRect.localScale = Vector3.one;

        _inspectCardCaptionText = labelObject.AddComponent<TextMeshProUGUI>();
        _inspectCardCaptionText.alignment = TextAlignmentOptions.Center;
        _inspectCardCaptionText.enableAutoSizing = true;
        _inspectCardCaptionText.fontSizeMin = 10f;
        _inspectCardCaptionText.fontSizeMax = 24f;
        _inspectCardCaptionText.color = new Color(0.18f, 0.1f, 0.09f, 1f);
        _inspectCardCaptionText.raycastTarget = false;
        if (cardInspectTitleText != null)
        {
            _inspectCardCaptionText.font = cardInspectTitleText.font;
            _inspectCardCaptionText.fontSharedMaterial = cardInspectTitleText.fontSharedMaterial;
        }

        _inspectCardCaptionRoot = caption;
        _inspectCardCaptionRoot.SetActive(false);
    }

    private void HideInspect()
    {
        if (cardInspectPanel != null)
        {
            cardInspectPanel.SetActive(false);
        }
        RefreshAssistance();
    }

    private void UpdateProgress()
    {
        SetProgress($"{_matchedCards.Count}/3");
    }

    private void SetHint(string value)
    {
        _currentHint = value;
        if (hintText != null)
        {
            hintText.text = GameLocalization.T(value);
        }
        RefreshAssistance();
    }

    private void RefreshAssistance()
    {
        if (_assistUi == null)
        {
            return;
        }
        bool inspecting = cardInspectPanel != null && cardInspectPanel.activeInHierarchy;
        string status = MiniGameAssistUi.Localized("Пары", "Pairs", "Paare") + $": {_matchedCards.Count}/3";
        if (_roundActive)
        {
            status += _timerEnabledThisRound
                ? MiniGameAssistUi.Localized(inspecting && pauseTimerWhileInspecting ? " · Таймер на паузе" : " · Таймер включён", inspecting && pauseTimerWhileInspecting ? " · Timer paused" : " · Timer on", inspecting && pauseTimerWhileInspecting ? " · Timer pausiert" : " · Timer aktiv")
                : MiniGameAssistUi.Localized(" · Без таймера", " · No timer", " · Ohne Zeitlimit");
        }
        _assistUi.SetMessage(status + "\n" + GameLocalization.T(_currentHint));
        MiniGameAssistUi.SetAction(_hintButton, MiniGameAssistUi.Localized("Подсказка", "Hint", "Hinweis"), _roundActive);
        MiniGameAssistUi.SetAction(_timerModeButton, _timerEnabledThisRound
            ? MiniGameAssistUi.Localized("Без таймера", "No timer", "Ohne Zeitlimit")
            : MiniGameAssistUi.Localized("Включить таймер", "Enable timer", "Timer aktivieren"), _roundActive && useTimer);
    }

    private void SetProgress(string value)
    {
        if (progressText != null)
        {
            progressText.text = value;
        }
    }

    private void SetResult(string value)
    {
        if (resultText != null)
        {
            resultText.text = GameLocalization.T(value);
        }
    }

    private void UpdateTimerVisual()
    {
        if (timerSecondTensImage != null)
        {
            timerSecondTensImage.enabled = _timerEnabledThisRound;
        }
        if (timerSecondOnesImage != null)
        {
            timerSecondOnesImage.enabled = _timerEnabledThisRound;
        }
        if (!_timerEnabledThisRound)
        {
            return;
        }

        int total = Mathf.CeilToInt(Mathf.Max(0f, _timeLeftSeconds));
        int seconds = Mathf.Clamp(total, 0, 99);
        int sTens = (seconds / 10) % 10;
        int sOnes = seconds % 10;

        SetDigitSprite(timerSecondTensImage, sTens);
        SetDigitSprite(timerSecondOnesImage, sOnes);
    }

    private void SetDigitSprite(Image target, int digit)
    {
        if (target == null || timerDigitSprites == null || timerDigitSprites.Count < 10)
        {
            return;
        }

        if (digit < 0 || digit > 9)
        {
            return;
        }

        Sprite sprite = timerDigitSprites[digit];
        if (sprite != null)
        {
            target.sprite = sprite;
            target.enabled = true;
        }
    }

    private void HideMatchedObject(ScanObjectSlot obj)
    {
        if (obj == null)
        {
            return;
        }

        if (obj.button != null)
        {
            obj.button.gameObject.SetActive(false);
        }
        else if (obj.icon != null)
        {
            obj.icon.gameObject.SetActive(false);
        }
    }

    private void SetCardMatchedVisual(CardSlot card, bool matched)
    {
        if (card == null)
        {
            return;
        }

        if (card.button != null)
        {
            card.button.interactable = !matched;
        }

        if (card.icon != null)
        {
            card.icon.color = matched ? matchedCardTint : Color.white;
        }
    }

    private void ResetCardAndObjectVisuals()
    {
        for (int i = 0; i < cardSlots.Count; i++)
        {
            SetCardMatchedVisual(cardSlots[i], false);
        }

        for (int i = 0; i < scanObjects.Count; i++)
        {
            ScanObjectSlot obj = scanObjects[i];
            if (obj == null)
            {
                continue;
            }

            if (obj.button != null)
            {
                obj.button.gameObject.SetActive(true);
            }
            else if (obj.icon != null)
            {
                obj.icon.gameObject.SetActive(true);
            }

            if (obj.label != null)
            {
                obj.label.text = string.Empty;
                obj.label.gameObject.SetActive(false);
            }
        }
    }

    private void FinishRound(bool success)
    {
        if (!_roundActive && _endOverlayCoroutine != null)
        {
            return;
        }

        _roundActive = false;
        _selectedCard = null;
        HideInspect();
        RefreshSelectionVisual();
        SetResult(string.Empty);
        SetHint(success ? "Все 3 пары собраны." : "Время вышло.");

        if (_autoReturnCoroutine != null)
        {
            StopAutoReturnCoroutine();
        }
        if (_endOverlayCoroutine != null)
        {
            StopEndOverlayCoroutine();
        }

        _endOverlayCoroutine = StartCoroutine(EndOverlayCoroutine(success));
    }

    private IEnumerator EndOverlayCoroutine(bool success)
    {
        EnsureEndOverlay();
        CanvasGroup overlayGroup = _endOverlayGroup;
        bool hasOverlay = overlayGroup != null;

        if (_endOverlayText != null)
        {
            _endOverlayText.text = GameLocalization.T(success ? "Успех" : "Провал");
            _endOverlayText.color = success ? successTextColor : failureTextColor;
        }

        if (_endOverlayImage != null)
        {
            _endOverlayImage.color = endOverlayBackdropColor;
        }

        if (overlayGroup != null)
        {
            overlayGroup.gameObject.SetActive(true);
            overlayGroup.alpha = 0f;
            overlayGroup.blocksRaycasts = true;

            float duration = Mathf.Max(0.01f, endOverlayFadeDuration);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (overlayGroup == null)
                {
                    _endOverlayCoroutine = null;
                    yield break;
                }

                elapsed += Time.unscaledDeltaTime;
                overlayGroup.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }

            if (overlayGroup == null)
            {
                _endOverlayCoroutine = null;
                yield break;
            }

            overlayGroup.alpha = 1f;
        }

        yield return new WaitForSeconds(Mathf.Max(0f, endOverlayHoldDuration));
        if (this == null || (hasOverlay && overlayGroup == null))
        {
            _endOverlayCoroutine = null;
            yield break;
        }

        _endOverlayCoroutine = null;
        if (success ? autoReturnToStoryOnWin : true)
        {
            ReturnToStory();
        }
    }

    private void EnsureEndOverlay()
    {
        if (_endOverlayGroup != null)
        {
            return;
        }

        Canvas canvas = ResolveOverlayCanvas();
        RectTransform parent = canvas != null ? canvas.transform as RectTransform : transform as RectTransform;
        if (parent == null)
        {
            return;
        }

        GameObject overlay = new GameObject("EndOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        RectTransform rect = overlay.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = endOverlaySize;
        rect.localScale = Vector3.one;
        rect.SetAsLastSibling();

        _endOverlayImage = overlay.GetComponent<Image>();
        _endOverlayImage.color = endOverlayBackdropColor;
        _endOverlayImage.type = Image.Type.Sliced;

        _endOverlayGroup = overlay.GetComponent<CanvasGroup>();
        _endOverlayGroup.alpha = 0f;
        _endOverlayGroup.blocksRaycasts = true;

        GameObject labelObject = new GameObject("Label", typeof(RectTransform));
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.SetParent(rect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        _endOverlayText = labelObject.AddComponent<TextMeshProUGUI>();
        _endOverlayText.alignment = TextAlignmentOptions.Center;
        _endOverlayText.enableAutoSizing = true;
        _endOverlayText.fontSizeMin = 42f;
        _endOverlayText.fontSizeMax = 96f;
        _endOverlayText.raycastTarget = false;
        if (resultText != null)
        {
            _endOverlayText.font = resultText.font;
            _endOverlayText.fontSharedMaterial = resultText.fontSharedMaterial;
        }

        overlay.SetActive(false);
    }

    private Canvas ResolveOverlayCanvas()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null && resultText != null)
        {
            canvas = resultText.GetComponentInParent<Canvas>();
        }
        if (canvas != null)
        {
            return canvas;
        }

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i] != null && canvases[i].gameObject.scene == gameObject.scene &&
                canvases[i].isRootCanvas && canvases[i].renderMode != RenderMode.WorldSpace)
            {
                return canvases[i];
            }
        }

        return null;
    }

    private void HideEndOverlay()
    {
        if (_endOverlayGroup == null)
        {
            return;
        }

        _endOverlayGroup.alpha = 0f;
        _endOverlayGroup.blocksRaycasts = false;
        _endOverlayGroup.gameObject.SetActive(false);
    }

    private void StopEndOverlayCoroutine()
    {
        if (_endOverlayCoroutine == null)
        {
            return;
        }

        StopCoroutine(_endOverlayCoroutine);
        _endOverlayCoroutine = null;
    }

    private void StopAutoReturnCoroutine()
    {
        if (_autoReturnCoroutine == null)
        {
            return;
        }

        StopCoroutine(_autoReturnCoroutine);
        _autoReturnCoroutine = null;
    }

    private IEnumerator AutoReturnToStoryCoroutine()
    {
        yield return new WaitForSeconds(Mathf.Max(0f, autoReturnDelayOnWin));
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
