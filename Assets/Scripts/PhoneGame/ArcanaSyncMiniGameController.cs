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
    [SerializeField] private bool keepMatchedObjectOnCard = true;
    [SerializeField] private float matchedObjectScale = 0.42f;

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
    private readonly List<Image> _cardMarkers = new List<Image>();

    private CardSlot _selectedCard;
    private bool _roundActive;
    private float _timeLeftSeconds;
    private Coroutine _autoReturnCoroutine;

    private void Awake()
    {
        if (matchFlyCurve == null || matchFlyCurve.length == 0)
        {
            matchFlyCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        }

        BindButtons();
        HideInspect();
    }

    private void Start()
    {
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

    public void StartNewRound()
    {
        if (_autoReturnCoroutine != null)
        {
            StopCoroutine(_autoReturnCoroutine);
            _autoReturnCoroutine = null;
        }

        _matchedCards.Clear();
        _selectedCard = null;
        _timeLeftSeconds = Mathf.Max(1f, roundDurationSeconds);
        _roundActive = ValidateSetup();
        ClearCardMarkers();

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
                slot.label.text = string.IsNullOrWhiteSpace(slot.displayName) ? slot.cardId : slot.displayName;
            }
        }

        for (int i = 0; i < scanObjects.Count; i++)
        {
            ScanObjectSlot slot = scanObjects[i];
            if (slot != null && slot.label != null)
            {
                slot.label.text = slot.objectId;
            }
        }

        SetResult(string.Empty);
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
            _roundActive = false;
            _selectedCard = null;
            RefreshSelectionVisual();
            SetResult("Провал");
            SetHint("Время вышло.");
        }
    }

    public void ReturnToStory()
    {
        string sceneName = GameSaveSystem.GetSavedSceneName(fallbackStorySceneName);
        SceneTransitionFader.LoadScene(sceneName);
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
        SetHint($"Выбрана карта: {slot.displayName}. Теперь выберите объект.");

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

        StartCoroutine(HandleCorrectMatchCoroutine(_selectedCard, obj));
        _matchedCards.Add(_selectedCard.cardId);
        _selectedCard = null;
        RefreshSelectionVisual();
        UpdateProgress();

        if (_matchedCards.Count >= 3)
        {
            _roundActive = false;
            SetResult("Успех");
            SetHint("Все 3 пары собраны.");
            if (autoReturnToStoryOnWin)
            {
                if (_autoReturnCoroutine != null)
                {
                    StopCoroutine(_autoReturnCoroutine);
                }
                _autoReturnCoroutine = StartCoroutine(AutoReturnToStoryCoroutine());
            }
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

        if (keepMatchedObjectOnCard)
        {
            Image marker = Instantiate(matchAnimationImagePrefab, cardImage.transform);
            marker.gameObject.SetActive(true);
            marker.sprite = sourceImage.sprite;
            marker.raycastTarget = false;
            RectTransform markerRect = marker.rectTransform;
            markerRect.anchorMin = new Vector2(0.5f, 0.5f);
            markerRect.anchorMax = new Vector2(0.5f, 0.5f);
            markerRect.pivot = new Vector2(0.5f, 0.5f);
            markerRect.anchoredPosition = Vector2.zero;
            markerRect.localScale = Vector3.one * Mathf.Max(0.05f, matchedObjectScale);
            _cardMarkers.Add(marker);
        }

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
            cb.normalColor = selected ? new Color(0.85f, 0.95f, 1f, 1f) : Color.white;
            slot.button.colors = cb;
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
            cardInspectTitleText.text = card.displayName;
        }

        if (cardInspectDescriptionText != null)
        {
            cardInspectDescriptionText.text = card.description;
        }

        if (cardInspectImage != null)
        {
            Sprite s = card.icon != null ? card.icon.sprite : null;
            cardInspectImage.sprite = s;
            cardInspectImage.enabled = s != null;
        }

        cardInspectPanel.SetActive(true);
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
            hintText.text = value;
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
            resultText.text = value;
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

    private void ClearCardMarkers()
    {
        for (int i = 0; i < _cardMarkers.Count; i++)
        {
            if (_cardMarkers[i] != null)
            {
                Destroy(_cardMarkers[i].gameObject);
            }
        }

        _cardMarkers.Clear();
    }

    private IEnumerator AutoReturnToStoryCoroutine()
    {
        yield return new WaitForSeconds(Mathf.Max(0f, autoReturnDelayOnWin));
        _autoReturnCoroutine = null;
        ReturnToStory();
    }
}
