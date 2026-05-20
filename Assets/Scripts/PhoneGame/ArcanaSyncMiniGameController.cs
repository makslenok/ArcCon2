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
    }

    private void Start()
    {
        GameLocalization.ApplyToScene();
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
        if (_selectedCard != null && cardInspectPanel != null && cardInspectPanel.activeSelf)
        {
            ShowInspect(_selectedCard);
        }
    }

    public void StartNewRound()
    {
        StopAutoReturnCoroutine();
        StopEndOverlayCoroutine();

        _matchedCards.Clear();
        _selectedCard = null;
        _timeLeftSeconds = Mathf.Max(1f, roundDurationSeconds);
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
    }

    private void Update()
    {
        if (!_roundActive || !useTimer)
        {
            return;
        }

        _timeLeftSeconds = Mathf.Max(0f, _timeLeftSeconds - Time.deltaTime);
        UpdateTimerVisual();

        if (_timeLeftSeconds <= 0f)
        {
            FinishRound(false);
        }
    }

    public void ReturnToStory()
    {
        PrepareForSceneExit();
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
        if (cardSlots == null || cardSlots.Count < 3 || scanObjects == null || scanObjects.Count < 3)
        {
            return false;
        }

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
        if (!_roundActive || _selectedCard == null || index < 0 || index >= scanObjects.Count)
        {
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
            SetHint("Неверно. Попробуйте другой объект.");
            return;
        }

        CardSlot matchedCard = _selectedCard;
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
    }

    private void UpdateProgress()
    {
        SetProgress($"{_matchedCards.Count}/3");
    }

    private void SetHint(string value)
    {
        if (hintText != null)
        {
            hintText.text = GameLocalization.T(value);
        }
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
        if (!useTimer)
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
        if (canvas != null)
        {
            return canvas;
        }

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i] != null && canvases[i].renderMode != RenderMode.WorldSpace)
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
