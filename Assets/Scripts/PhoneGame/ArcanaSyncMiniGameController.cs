using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Управляет мини-игрой синхронизации арканов: генерацией последовательности, выбором карт и проверкой объектов.
/// </summary>
public class ArcanaSyncMiniGameController : MonoBehaviour
{
    [Header("Scene Flow")]
    [SerializeField] private string fallbackStorySceneName = "Game";
    [SerializeField] private bool autoStartOnAwake = true;

    [Header("Gameplay Rules")]
    [SerializeField] private int minSequenceLength = 3;
    [SerializeField] private int maxSequenceLength = 5;
    [SerializeField] private int maxMoves = 8;
    [SerializeField] private int maxGenerationRetries = 40;
    [SerializeField] private bool showSequenceHint = true;
    [SerializeField] private bool showExactObjectInHint = true;

    [Header("Non-Repeating")]
    [SerializeField] private int recentSignatureHistory = 30;
    [SerializeField] private string signatureHistoryKey = "arcana_sync_signatures";

    [Header("UI")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text movesText;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button returnButton;
    [SerializeField] private Button startButton;

    [Header("Card Inspect Overlay")]
    [SerializeField] private bool showCardInspectOnSelect = true;
    [SerializeField] private GameObject cardInspectPanel;
    [SerializeField] private Image cardInspectImage;
    [SerializeField] private TMP_Text cardInspectTitleText;
    [SerializeField] private TMP_Text cardInspectDescriptionText;
    [SerializeField] private Button cardInspectCloseButton;

    [Header("Feedback")]
    [SerializeField] private Color selectedCardColor = new Color(0.85f, 0.95f, 1f, 1f);
    [SerializeField] private Color successColor = new Color(0.65f, 1f, 0.65f, 1f);
    [SerializeField] private Color failColor = new Color(1f, 0.65f, 0.65f, 1f);
    [SerializeField] private float feedbackFlashDuration = 0.18f;
    [SerializeField] private bool shakeOnFail = true;
    [SerializeField] private float failShakeDuration = 0.12f;
    [SerializeField] private float failShakeDistance = 10f;
    [SerializeField] private bool hapticsEnabled = true;
    [SerializeField] private bool vibrateOnSuccess = true;
    [SerializeField] private bool vibrateOnFail = true;

    [Header("Cards")]
    [SerializeField] private List<CardSlot> cardSlots = new List<CardSlot>();

    [Header("Objects")]
    [SerializeField] private List<ScanObjectSlot> scanObjects = new List<ScanObjectSlot>();

    private readonly List<PuzzleStep> _targetSequence = new List<PuzzleStep>();
    private readonly List<ArcanaCardDefinition> _activeCards = new List<ArcanaCardDefinition>();

    private ArcanaCardDefinition _selectedCard;
    private int _currentStepIndex;
    private int _movesLeft;
    private bool _isRoundActive;
    private readonly Dictionary<Graphic, Coroutine> _flashCoroutines = new Dictionary<Graphic, Coroutine>();
    private readonly Dictionary<RectTransform, Coroutine> _shakeCoroutines = new Dictionary<RectTransform, Coroutine>();

    /// <summary>
    /// Описывает UI-слот карты, которую игрок может выбрать.
    /// </summary>
    [Serializable]
    private class CardSlot
    {
        public Button button = null;
        public TMP_Text label = null;
        public Image icon = null;
    }

    /// <summary>
    /// Описывает интерактивный объект сканирования на поле мини-игры.
    /// </summary>
    [Serializable]
    private class ScanObjectSlot
    {
        public string objectId = string.Empty;
        public ScanObjectType type = default;
        public Button button = null;
        public TMP_Text label = null;
        public Image icon = null;
    }

    private enum ScanObjectType
    {
        Memory,
        Logic,
        Emotion,
        Shadow,
        Tech
    }

    /// <summary>
    /// Внутреннее описание карты аркана и подходящих типов объектов.
    /// </summary>
    private class ArcanaCardDefinition
    {
        public string cardId;
        public string displayName;
        public string description;
        public ScanObjectType[] allowedTypes;
    }

    /// <summary>
    /// Один требуемый шаг последовательности: карта и объект.
    /// </summary>
    private struct PuzzleStep
    {
        public string cardId;
        public string objectId;
    }

    private void Awake()
    {
        BindButtons();
        InitializeObjectLabels();
        HideCardInspectPanel();
    }

    private void Start()
    {
        if (titleText != null)
        {
            titleText.text = "Синхронизация Арканов";
        }

        if (autoStartOnAwake)
        {
            StartNewRound();
        }
        else
        {
            SetHint("Нажмите «Старт», чтобы начать синхронизацию.");
            SetProgress("Прогресс: 0/0");
            SetMoves("Ходы: 0");
        }
    }

    public void StartNewRound()
    {
        if (!ValidateSetup())
        {
            EndRound(false, "Ошибка настройки сцены: проверьте карты и объекты.");
            return;
        }

        GenerateRound();
        _selectedCard = null;
        _currentStepIndex = 0;
        _movesLeft = maxMoves;
        _isRoundActive = true;

        SetResult(string.Empty);
        SetHint(BuildStepHintPrefix());
        UpdateProgressAndMoves();
        RefreshCardVisualSelection();
        RefreshCardLabels();
    }

    public void ReturnToStory()
    {
        string storyScene = GameSaveSystem.GetSavedSceneName(fallbackStorySceneName);
        SceneTransitionFader.LoadScene(storyScene);
    }

    private void BindButtons()
    {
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

        if (startButton != null)
        {
            startButton.onClick.RemoveAllListeners();
            startButton.onClick.AddListener(StartNewRound);
        }

        if (cardInspectCloseButton != null)
        {
            cardInspectCloseButton.onClick.RemoveAllListeners();
            cardInspectCloseButton.onClick.AddListener(HideCardInspectPanel);
        }

        for (int i = 0; i < cardSlots.Count; i++)
        {
            int capturedIndex = i;
            if (cardSlots[i] != null && cardSlots[i].button != null)
            {
                cardSlots[i].button.onClick.RemoveAllListeners();
                cardSlots[i].button.onClick.AddListener(() => SelectCard(capturedIndex));
            }
        }

        for (int i = 0; i < scanObjects.Count; i++)
        {
            int capturedIndex = i;
            if (scanObjects[i] != null && scanObjects[i].button != null)
            {
                scanObjects[i].button.onClick.RemoveAllListeners();
                scanObjects[i].button.onClick.AddListener(() => ScanObject(capturedIndex));
            }
        }
    }

    private void InitializeObjectLabels()
    {
        for (int i = 0; i < scanObjects.Count; i++)
        {
            ScanObjectSlot slot = scanObjects[i];
            if (slot == null || slot.label == null)
            {
                continue;
            }

            string fallbackId = string.IsNullOrWhiteSpace(slot.objectId) ? $"Object_{i + 1}" : slot.objectId.Trim();
            slot.label.text = fallbackId;
        }
    }

    private void SelectCard(int slotIndex)
    {
        if (!_isRoundActive || slotIndex < 0 || slotIndex >= _activeCards.Count)
        {
            return;
        }

        _selectedCard = _activeCards[slotIndex];
        SetHint($"Выбрана карта: {_selectedCard.displayName}. Теперь тапните по объекту.\n{BuildStepHintPrefix()}");
        RefreshCardVisualSelection();
        if (showCardInspectOnSelect)
        {
            ShowCardInspect(_selectedCard, slotIndex);
        }
    }

    private void ScanObject(int objectIndex)
    {
        if (!_isRoundActive || objectIndex < 0 || objectIndex >= scanObjects.Count)
        {
            return;
        }

        if (_selectedCard == null)
        {
            SetHint("Сначала выберите карту.");
            return;
        }

        ScanObjectSlot objectSlot = scanObjects[objectIndex];
        PuzzleStep currentStep = _targetSequence[_currentStepIndex];

        bool isExactMatch =
            string.Equals(_selectedCard.cardId, currentStep.cardId, StringComparison.Ordinal) &&
            string.Equals(objectSlot.objectId, currentStep.objectId, StringComparison.Ordinal);

        _movesLeft = Mathf.Max(0, _movesLeft - 1);

        if (isExactMatch)
        {
            _currentStepIndex++;
            _selectedCard = null;
            RefreshCardVisualSelection();
            TriggerHaptic(true);
            PlayObjectFlash(objectSlot, successColor);

            if (_currentStepIndex >= _targetSequence.Count)
            {
                EndRound(true, "Синхронизация завершена.");
                return;
            }

            SetHint($"Верно. {BuildStepHintPrefix()}");
            UpdateProgressAndMoves();
            return;
        }

        if (_movesLeft <= 0)
        {
            TriggerHaptic(false);
            PlayObjectFlash(objectSlot, failColor);
            TryShakeObject(objectSlot);
            EndRound(false, "Попытка провалена: ходы закончились.");
            return;
        }

        TriggerHaptic(false);
        PlayObjectFlash(objectSlot, failColor);
        TryShakeObject(objectSlot);
        SetHint($"Неверная комбинация. Попробуйте другой порядок.\n{BuildStepHintPrefix()}");
        UpdateProgressAndMoves();
    }

    private void EndRound(bool win, string message)
    {
        _isRoundActive = false;
        _selectedCard = null;
        RefreshCardVisualSelection();
        SetResult(win ? "Успех" : "Провал");
        SetHint(message);
        UpdateProgressAndMoves();
    }

    private bool ValidateSetup()
    {
        if (scanObjects == null || scanObjects.Count < 3)
        {
            return false;
        }

        if (cardSlots == null || cardSlots.Count < 3)
        {
            return false;
        }

        for (int i = 0; i < scanObjects.Count; i++)
        {
            if (scanObjects[i] == null || string.IsNullOrWhiteSpace(scanObjects[i].objectId))
            {
                return false;
            }
        }

        return true;
    }

    private void GenerateRound()
    {
        List<ArcanaCardDefinition> deck = BuildDefaultDeck();
        if (deck.Count < cardSlots.Count)
        {
            throw new InvalidOperationException("Недостаточно карт в колоде для назначенного числа слотов.");
        }

        string acceptedSignature = string.Empty;
        List<PuzzleStep> acceptedSequence = null;
        List<ArcanaCardDefinition> acceptedCards = null;

        for (int attempt = 0; attempt < maxGenerationRetries; attempt++)
        {
            List<ArcanaCardDefinition> candidateCards = PickRandomCards(deck, cardSlots.Count);
            List<PuzzleStep> candidateSequence = BuildSequence(candidateCards);
            string candidateSignature = BuildSignature(candidateCards, candidateSequence);

            if (IsSignatureRecent(candidateSignature))
            {
                continue;
            }

            acceptedCards = candidateCards;
            acceptedSequence = candidateSequence;
            acceptedSignature = candidateSignature;
            break;
        }

        if (acceptedCards == null || acceptedSequence == null)
        {
            acceptedCards = PickRandomCards(deck, cardSlots.Count);
            acceptedSequence = BuildSequence(acceptedCards);
            acceptedSignature = BuildSignature(acceptedCards, acceptedSequence);
        }

        RememberSignature(acceptedSignature);

        _activeCards.Clear();
        _activeCards.AddRange(acceptedCards);

        _targetSequence.Clear();
        _targetSequence.AddRange(acceptedSequence);
    }

    private List<ArcanaCardDefinition> BuildDefaultDeck()
    {
        return new List<ArcanaCardDefinition>
        {
            new ArcanaCardDefinition { cardId = "HERMIT", displayName = "Отшельник", description = "Тихий анализ, память и структура знаний. Лучше работает с архивами, записями и логикой.", allowedTypes = new[] { ScanObjectType.Memory, ScanObjectType.Logic } },
            new ArcanaCardDefinition { cardId = "STAR", displayName = "Звезда", description = "Интуиция и эмоциональные следы. Подходит для личных меток, чувств и восстановленных воспоминаний.", allowedTypes = new[] { ScanObjectType.Emotion, ScanObjectType.Memory } },
            new ArcanaCardDefinition { cardId = "CHARIOT", displayName = "Колесница", description = "Движение, контроль и техпроцессы. Эффективна на устройствах, схемах и системных узлах.", allowedTypes = new[] { ScanObjectType.Tech, ScanObjectType.Logic } },
            new ArcanaCardDefinition { cardId = "TOWER", displayName = "Башня", description = "Резкий слом ложной структуры. Подходит к сбойным тех-узлам и конфликтным теневым следам.", allowedTypes = new[] { ScanObjectType.Shadow, ScanObjectType.Tech } },
            new ArcanaCardDefinition { cardId = "PRIESTESS", displayName = "Жрица", description = "Скрытые смыслы и подсознание. Лучше раскрывает неочевидные и теневые источники.", allowedTypes = new[] { ScanObjectType.Shadow, ScanObjectType.Memory } },
            new ArcanaCardDefinition { cardId = "MAGICIAN", displayName = "Маг", description = "Преобразование сигнала в действие. Хорошо работает с тех- и эмоциональными интерфейсами.", allowedTypes = new[] { ScanObjectType.Tech, ScanObjectType.Emotion } }
        };
    }

    private List<ArcanaCardDefinition> PickRandomCards(List<ArcanaCardDefinition> deck, int count)
    {
        List<ArcanaCardDefinition> shuffled = new List<ArcanaCardDefinition>(deck);
        Shuffle(shuffled);
        return shuffled.GetRange(0, count);
    }

    private List<PuzzleStep> BuildSequence(List<ArcanaCardDefinition> cards)
    {
        int sequenceLength = UnityEngine.Random.Range(minSequenceLength, maxSequenceLength + 1);
        List<PuzzleStep> sequence = new List<PuzzleStep>(sequenceLength);

        List<int> cardIndices = new List<int>(cards.Count);
        for (int i = 0; i < cards.Count; i++)
        {
            cardIndices.Add(i);
        }

        for (int step = 0; step < sequenceLength; step++)
        {
            Shuffle(cardIndices);
            bool created = false;

            for (int cardPick = 0; cardPick < cardIndices.Count; cardPick++)
            {
                ArcanaCardDefinition card = cards[cardIndices[cardPick]];
                List<ScanObjectSlot> eligibleObjects = GetObjectsByAllowedTypes(card.allowedTypes);
                if (eligibleObjects.Count == 0)
                {
                    continue;
                }

                ScanObjectSlot objectSlot = eligibleObjects[UnityEngine.Random.Range(0, eligibleObjects.Count)];
                sequence.Add(new PuzzleStep
                {
                    cardId = card.cardId,
                    objectId = objectSlot.objectId
                });
                created = true;
                break;
            }

            if (!created)
            {
                ScanObjectSlot anyObject = scanObjects[UnityEngine.Random.Range(0, scanObjects.Count)];
                ArcanaCardDefinition anyCard = cards[UnityEngine.Random.Range(0, cards.Count)];
                sequence.Add(new PuzzleStep
                {
                    cardId = anyCard.cardId,
                    objectId = anyObject.objectId
                });
            }
        }

        return sequence;
    }

    private List<ScanObjectSlot> GetObjectsByAllowedTypes(ScanObjectType[] allowedTypes)
    {
        List<ScanObjectSlot> result = new List<ScanObjectSlot>();
        if (allowedTypes == null || allowedTypes.Length == 0)
        {
            return result;
        }

        for (int i = 0; i < scanObjects.Count; i++)
        {
            ScanObjectSlot slot = scanObjects[i];
            if (slot == null)
            {
                continue;
            }

            for (int t = 0; t < allowedTypes.Length; t++)
            {
                if (slot.type == allowedTypes[t])
                {
                    result.Add(slot);
                    break;
                }
            }
        }

        return result;
    }

    private string BuildSignature(List<ArcanaCardDefinition> cards, List<PuzzleStep> sequence)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("cards:");
        for (int i = 0; i < cards.Count; i++)
        {
            sb.Append(cards[i].cardId);
            sb.Append('|');
        }

        sb.Append(";seq:");
        for (int i = 0; i < sequence.Count; i++)
        {
            sb.Append(sequence[i].cardId);
            sb.Append("->");
            sb.Append(sequence[i].objectId);
            sb.Append('|');
        }

        return sb.ToString();
    }

    private bool IsSignatureRecent(string signature)
    {
        if (string.IsNullOrEmpty(signature))
        {
            return false;
        }

        string raw = PlayerPrefs.GetString(signatureHistoryKey, string.Empty);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        string[] entries = raw.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < entries.Length; i++)
        {
            if (string.Equals(entries[i], signature, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private void RememberSignature(string signature)
    {
        if (string.IsNullOrEmpty(signature))
        {
            return;
        }

        List<string> entries = new List<string>();
        string raw = PlayerPrefs.GetString(signatureHistoryKey, string.Empty);
        if (!string.IsNullOrWhiteSpace(raw))
        {
            string[] oldEntries = raw.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < oldEntries.Length; i++)
            {
                if (!string.Equals(oldEntries[i], signature, StringComparison.Ordinal))
                {
                    entries.Add(oldEntries[i]);
                }
            }
        }

        entries.Insert(0, signature);
        if (entries.Count > recentSignatureHistory)
        {
            entries.RemoveRange(recentSignatureHistory, entries.Count - recentSignatureHistory);
        }

        PlayerPrefs.SetString(signatureHistoryKey, string.Join("\n", entries));
        PlayerPrefs.Save();
    }

    private void RefreshCardLabels()
    {
        for (int i = 0; i < cardSlots.Count; i++)
        {
            CardSlot slot = cardSlots[i];
            if (slot == null || slot.label == null)
            {
                continue;
            }

            if (i < _activeCards.Count)
            {
                slot.label.text = _activeCards[i].displayName;
            }
            else
            {
                slot.label.text = "-";
            }
        }
    }

    private void RefreshCardVisualSelection()
    {
        for (int i = 0; i < cardSlots.Count; i++)
        {
            CardSlot slot = cardSlots[i];
            if (slot == null || slot.button == null)
            {
                continue;
            }

            ColorBlock cb = slot.button.colors;
            bool isSelected = i < _activeCards.Count && _selectedCard != null && _activeCards[i].cardId == _selectedCard.cardId;
            cb.normalColor = isSelected ? selectedCardColor : Color.white;
            slot.button.colors = cb;
        }
    }

    private void ShowCardInspect(ArcanaCardDefinition card, int cardSlotIndex)
    {
        if (card == null || cardInspectPanel == null)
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
            Sprite sprite = null;
            if (cardSlotIndex >= 0 && cardSlotIndex < cardSlots.Count)
            {
                CardSlot slot = cardSlots[cardSlotIndex];
                if (slot != null && slot.icon != null)
                {
                    sprite = slot.icon.sprite;
                }
            }

            cardInspectImage.sprite = sprite;
            cardInspectImage.enabled = sprite != null;
        }

        cardInspectPanel.SetActive(true);
    }

    private void HideCardInspectPanel()
    {
        if (cardInspectPanel != null)
        {
            cardInspectPanel.SetActive(false);
        }
    }

    private void PlayObjectFlash(ScanObjectSlot slot, Color flashColor)
    {
        if (slot == null || slot.button == null)
        {
            return;
        }

        Graphic targetGraphic = slot.button.image;
        if (targetGraphic == null)
        {
            targetGraphic = slot.icon;
        }

        if (targetGraphic == null)
        {
            return;
        }

        StartFlash(targetGraphic, flashColor, feedbackFlashDuration);
    }

    private void StartFlash(Graphic target, Color flashColor, float duration)
    {
        if (target == null)
        {
            return;
        }

        if (_flashCoroutines.TryGetValue(target, out Coroutine existing) && existing != null)
        {
            StopCoroutine(existing);
        }

        _flashCoroutines[target] = StartCoroutine(FlashGraphicCoroutine(target, flashColor, duration));
    }

    private System.Collections.IEnumerator FlashGraphicCoroutine(Graphic target, Color flashColor, float duration)
    {
        Color baseColor = target.color;
        target.color = flashColor;
        yield return new WaitForSeconds(duration);
        if (target != null)
        {
            target.color = baseColor;
        }
        _flashCoroutines.Remove(target);
    }

    private void TryShakeObject(ScanObjectSlot slot)
    {
        if (!shakeOnFail || slot == null || slot.button == null)
        {
            return;
        }

        RectTransform rect = slot.button.GetComponent<RectTransform>();
        if (rect == null)
        {
            return;
        }

        if (_shakeCoroutines.TryGetValue(rect, out Coroutine existing) && existing != null)
        {
            StopCoroutine(existing);
        }

        _shakeCoroutines[rect] = StartCoroutine(ShakeRectCoroutine(rect, failShakeDuration, failShakeDistance));
    }

    private System.Collections.IEnumerator ShakeRectCoroutine(RectTransform rect, float duration, float distance)
    {
        Vector2 basePos = rect.anchoredPosition;
        float elapsed = 0f;
        while (elapsed < duration && rect != null)
        {
            elapsed += Time.deltaTime;
            float normalized = Mathf.Clamp01(elapsed / duration);
            float damper = 1f - normalized;
            float offsetX = Mathf.Sin(elapsed * 80f) * distance * damper;
            rect.anchoredPosition = basePos + new Vector2(offsetX, 0f);
            yield return null;
        }

        if (rect != null)
        {
            rect.anchoredPosition = basePos;
        }
        _shakeCoroutines.Remove(rect);
    }

    private void TriggerHaptic(bool success)
    {
        if (!hapticsEnabled)
        {
            return;
        }

        if ((success && !vibrateOnSuccess) || (!success && !vibrateOnFail))
        {
            return;
        }

#if UNITY_ANDROID || UNITY_IOS
        Handheld.Vibrate();
#endif
    }

    private void UpdateProgressAndMoves()
    {
        SetProgress($"Прогресс: {_currentStepIndex}/{_targetSequence.Count}");
        SetMoves($"Ходы: {_movesLeft}");
    }

    private string BuildStepHintPrefix()
    {
        if (!showSequenceHint || _targetSequence.Count == 0 || _currentStepIndex >= _targetSequence.Count)
        {
            return $"Шаг {_currentStepIndex + 1}: выберите карту, затем объект.";
        }

        PuzzleStep step = _targetSequence[_currentStepIndex];
        string objectName = showExactObjectInHint ? GetObjectDisplayName(step.objectId) : GetObjectTypeLabel(step.objectId);

        if (showExactObjectInHint)
        {
            return $"Подсказка: следующий объект — {objectName}";
        }

        return $"Подсказка: следующий объект типа «{objectName}»";
    }

    private string GetObjectDisplayName(string objectId)
    {
        for (int i = 0; i < scanObjects.Count; i++)
        {
            ScanObjectSlot slot = scanObjects[i];
            if (slot == null)
            {
                continue;
            }

            if (string.Equals(slot.objectId, objectId, StringComparison.Ordinal))
            {
                if (slot.label != null && !string.IsNullOrWhiteSpace(slot.label.text))
                {
                    return slot.label.text.Trim();
                }

                return slot.objectId;
            }
        }

        return objectId;
    }

    private string GetObjectTypeLabel(string objectId)
    {
        for (int i = 0; i < scanObjects.Count; i++)
        {
            ScanObjectSlot slot = scanObjects[i];
            if (slot == null)
            {
                continue;
            }

            if (string.Equals(slot.objectId, objectId, StringComparison.Ordinal))
            {
                return slot.type.ToString();
            }
        }

        return "Unknown";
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
            progressText.text = GameLocalization.T(value);
        }
    }

    private void SetMoves(string value)
    {
        if (movesText != null)
        {
            movesText.text = GameLocalization.T(value);
        }
    }

    private void SetResult(string value)
    {
        if (resultText != null)
        {
            resultText.text = GameLocalization.T(value);
        }
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int swapIndex = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[swapIndex]) = (list[swapIndex], list[i]);
        }
    }
}
