using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Дополняет новеллу историей реплик, настройками чтения, журналом и итогом главы.
/// </summary>
public partial class ScriptReader
{
    [Serializable]
    private sealed class DialogueHistory
    {
        public List<HistoryEntry> entries = new List<HistoryEntry>();
    }

    [Serializable]
    private sealed class HistoryEntry
    {
        public string character;
        public string text;
        public bool choice;
    }

    private DialogueHistory _dialogueHistory = new DialogueHistory();
    private GameOverlayUI _readingPanel;
    private bool _returnToPauseMenu;
    private bool _autoReading;
    private float _nextAutoAdvanceAt;
    private float _originalDialogueFontSize;
    private float[] _originalChoiceFontSizes;
    private bool _isLeavingStory;
    private string _pendingMiniGameScene;
    private bool _chapterEnded;
    private int _readingOverlayClosedFrame = -1;

    private bool IsReadingOverlayOpen => _readingPanel != null || InvestigationJournal.IsOpen;
    private static string ReadingText(string ru, string en, string de) => GameOverlayUI.Localize(ru, en, de);

    private void SetupReadingTools()
    {
        InvestigationJournal.OpenStateChanged += HandleJournalStateChanged;
        string history = GameSaveSystem.GetScopedString(GameSaveSystem.DialogueHistoryKey);
        try
        {
            if (!string.IsNullOrEmpty(history)) _dialogueHistory = JsonUtility.FromJson<DialogueHistory>(history);
        }
        catch (ArgumentException) { _dialogueHistory = new DialogueHistory(); }
        if (_dialogueHistory == null || _dialogueHistory.entries == null) _dialogueHistory = new DialogueHistory();

        _originalDialogueFontSize = dialogueBox != null ? dialogueBox.fontSize : 36f;
        TMP_Text[] choices = { choiceText1, choiceText2, choiceText3 };
        _originalChoiceFontSizes = new float[choices.Length];
        for (int i = 0; i < choices.Length; i++) _originalChoiceFontSizes[i] = choices[i] != null ? choices[i].fontSize : 36f;
        ApplyReadingTextScale();

        RefreshReadingLabels();
    }

    private void UpdateReadingTools()
    {
#if ENABLE_INPUT_SYSTEM
        bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        bool escape = Input.GetKeyDown(KeyCode.Escape);
#endif
        if (escape && _readingOverlayClosedFrame != Time.frameCount)
        {
            if (InvestigationJournal.IsOpen) InvestigationJournal.Close();
            else if (_readingPanel != null && !_chapterEnded) CloseReadingPanel();
            else if (_isPaused && saveLoadMenuRoot != null && saveLoadMenuRoot.activeInHierarchy) CloseSaveLoadMenu();
            else if (!_isIntroSequenceRunning && !_isLeavingStory && !_chapterEnded) TogglePauseMenu();
            ResetAutoAdvanceDelay();
        }
        if (_isPaused || IsReadingOverlayOpen || _isIntroSequenceRunning || _isLeavingStory) ResetAutoAdvanceDelay();
    }

    private bool IsReadingOverlayBlockingInput()
    {
        return IsReadingOverlayOpen || _readingOverlayClosedFrame == Time.frameCount;
    }

    private void RememberDialogue(string rawText, bool choice = false)
    {
        if (string.IsNullOrWhiteSpace(rawText)) return;
        _dialogueHistory.entries.Add(new HistoryEntry { character = _currentCharacterName, text = rawText, choice = choice });
        if (_dialogueHistory.entries.Count > 80) _dialogueHistory.entries.RemoveAt(0);
    }

    private void SaveReadingHistory()
    {
        GameSaveSystem.SetScopedString(GameSaveSystem.DialogueHistoryKey, JsonUtility.ToJson(_dialogueHistory), saveImmediately: false);
    }

    private void ShowDialogueHistory()
    {
        if (_isLeavingStory || _isIntroSequenceRunning) return;
        CloseReadingPanel();
        InvestigationJournal.Close();
        SuspendPauseMenuForReadingOverlay();
        _readingPanel = GameOverlayUI.CreatePanel(transform, "DialogueHistory", ReadingText("История диалога", "Dialogue history", "Dialogverlauf"), CloseReadingPanel);
        if (_dialogueHistory.entries.Count == 0)
            _readingPanel.AddParagraph(ReadingText("Здесь появятся прочитанные реплики и ваши решения.", "Read dialogue and your choices will appear here.", "Hier erscheinen gelesene Dialoge und deine Entscheidungen."));
        foreach (HistoryEntry entry in _dialogueHistory.entries)
        {
            string speaker = entry.choice ? ReadingText("Ваш выбор", "Your choice", "Deine Entscheidung") :
                string.IsNullOrEmpty(entry.character) || entry.character == "None" ? ReadingText("Рассказчик", "Narrator", "Erzähler") : GameLocalization.CharacterName(entry.character);
            _readingPanel.AddCard(speaker, GameLocalization.T(entry.text));
        }
        Canvas.ForceUpdateCanvases();
        _readingPanel.Scroll.verticalNormalizedPosition = 0f;
    }

    private void OpenInvestigationJournal()
    {
        if (_isLeavingStory || _isIntroSequenceRunning) return;
        CloseReadingPanel();
        SuspendPauseMenuForReadingOverlay();
        InvestigationJournal.Open(transform);
        ResetAutoAdvanceDelay();
    }

    private void ToggleAutoReading()
    {
        if (_isLeavingStory || IsReadingOverlayOpen) return;
        _autoReading = !_autoReading;
        ResetAutoAdvanceDelay();
        RefreshReadingLabels();
    }

    private void ResetAutoAdvanceDelay()
    {
        float length = string.IsNullOrEmpty(_currentTypingText) ? 0f : _currentTypingText.Length;
        _nextAutoAdvanceAt = Time.unscaledTime + Mathf.Clamp(1.5f + length / 22f, 2f, 14f) * ReadingPreferences.AutoDelayMultiplier;
    }

    private void TryAutoAdvance()
    {
        if (_autoReading && !_isTyping && !_isShowingChoices && !_isPaused && !IsReadingOverlayOpen && !_isIntroSequenceRunning &&
            !_isLeavingStory && !_isWaitingForTransitionUi && !_isBackgroundTransitionRunning && Time.unscaledTime >= _nextAutoAdvanceAt)
            DisplayNextLine();
    }

    private void RefreshReadingLabels()
    {
        if (pauseMenuRoot != null)
            pauseMenuRoot.GetComponent<ResponsiveSettingsMenuLayout>()?.RefreshGameState();
    }

    public bool AutoReadingEnabled => _autoReading;

    public int[] GetPauseStatValues() => new[] { _empathy, _rationality, _aggression, _starFavor };

    public void OpenJournalFromPause()
    {
        if (CanUsePauseTools()) OpenInvestigationJournal();
    }

    public void OpenHistoryFromPause()
    {
        if (CanUsePauseTools()) ShowDialogueHistory();
    }

    public void OpenReadingSettingsFromPause()
    {
        if (CanUsePauseTools()) ShowReadingSettings();
    }

    public void ToggleAutoReadingFromPause()
    {
        if (CanUsePauseTools()) ToggleAutoReading();
    }

    private bool CanUsePauseTools() => _isPaused && !_isIntroSequenceRunning && !_isLeavingStory && !_chapterEnded && !IsReadingOverlayOpen;

    private void SuspendPauseMenuForReadingOverlay()
    {
        if (!_isPaused) return;
        _returnToPauseMenu = true;
        if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);
    }

    private void RestorePauseMenuAfterReadingOverlay()
    {
        if (!_returnToPauseMenu || IsReadingOverlayOpen) return;
        _returnToPauseMenu = false;
        if (!_isPaused || _isLeavingStory || _chapterEnded) return;
        if (pauseMenuRoot != null)
        {
            pauseMenuRoot.SetActive(true);
            pauseMenuRoot.GetComponent<ResponsiveSettingsMenuLayout>()?.RefreshGameState();
        }
    }

    private void ShowReadingSettings()
    {
        if (_isLeavingStory || _isIntroSequenceRunning) return;
        CloseReadingPanel();
        InvestigationJournal.Close();
        SuspendPauseMenuForReadingOverlay();
        _readingPanel = GameOverlayUI.CreatePanel(transform, "ReadingSettings", ReadingText("Настройки чтения", "Reading settings", "Leseeinstellungen"), CloseReadingPanel);
        PopulateReadingSettings();
    }

    private void PopulateReadingSettings()
    {
        _readingPanel.ClearContent();
        _readingPanel.AddParagraph(ReadingText("Нажмите на настройку, чтобы сменить значение. Настройки действуют во всех сохранениях.", "Tap a setting to change its value. Settings apply to every save.", "Tippe auf eine Einstellung, um den Wert zu ändern. Einstellungen gelten für alle Spielstände."));
        float speed = ReadingPreferences.CharactersPerSecond;
        string speedText = speed <= 0f ? ReadingText("Сразу", "Instant", "Sofort") : Mathf.RoundToInt(speed).ToString();
        _readingPanel.AddButton(ReadingText("Скорость текста: ", "Text speed: ", "Textgeschwindigkeit: ") + speedText, () =>
        {
            ReadingPreferences.CharactersPerSecond = speed <= 0 ? 20f : speed < 30 ? 40f : speed < 50 ? 65f : 0f;
            PopulateReadingSettings();
        });
        _readingPanel.AddButton(ReadingText("Размер текста: ", "Text size: ", "Textgröße: ") + Mathf.RoundToInt(ReadingPreferences.TextScale * 100f) + "%", () =>
        {
            float scale = ReadingPreferences.TextScale;
            ReadingPreferences.TextScale = scale < 1.05f ? 1.15f : scale < 1.2f ? 1.3f : 1f;
            ApplyReadingTextScale();
            PopulateReadingSettings();
        });
        _readingPanel.AddButton(ReadingText("Пауза авточтения: ", "Auto-read delay: ", "Automatische Lesepause: ") +
            ReadingPreferences.AutoDelayMultiplier.ToString("0.0") + "×", () =>
        {
            float delay = ReadingPreferences.AutoDelayMultiplier;
            ReadingPreferences.AutoDelayMultiplier = delay < 0.9f ? 1f : delay < 1.2f ? 1.5f : 0.7f;
            PopulateReadingSettings();
        });
        _readingPanel.AddButton(ReadingText("Таймер головоломок: ", "Puzzle timer: ", "Rätseltimer: ") +
            (ReadingPreferences.TimedMiniGames ? ReadingText("Вкл", "On", "An") : ReadingText("Выкл", "Off", "Aus")), () =>
        {
            ReadingPreferences.TimedMiniGames = !ReadingPreferences.TimedMiniGames;
            PopulateReadingSettings();
        });
        _readingPanel.AddParagraph(ReadingText("Авточтение ждёт вашего решения на каждом выборе. Пробел или касание раскрывает реплику; следующее — продолжает. Escape открывает паузу или закрывает панель.", "Auto-read waits for your decision at every choice. Space or a tap reveals a line; the next advances. Escape opens pause or closes a panel.", "Automatisches Lesen wartet bei jeder Auswahl. Leertaste oder Tippen zeigt die ganze Zeile, erneut geht es weiter. Escape öffnet die Pause oder schließt ein Fenster."));
    }

    private void ApplyReadingTextScale()
    {
        if (dialogueBox != null) dialogueBox.fontSize = _originalDialogueFontSize * ReadingPreferences.TextScale;
        TMP_Text[] choices = { choiceText1, choiceText2, choiceText3 };
        if (_originalChoiceFontSizes != null)
            for (int i = 0; i < choices.Length; i++)
                if (choices[i] != null) choices[i].fontSize = _originalChoiceFontSizes[i] * ReadingPreferences.TextScale;
        if (dialogueBox != null) RefreshDialogueWindowSize(_currentTypingText, true);
    }

    private void CloseReadingPanel()
    {
        if (_readingPanel != null) _readingPanel.Dispose();
        _readingPanel = null;
        _readingOverlayClosedFrame = Time.frameCount;
        RestorePauseMenuAfterReadingOverlay();
        ResetAutoAdvanceDelay();
    }

    private void HandleJournalStateChanged(bool open)
    {
        if (!open)
        {
            _readingOverlayClosedFrame = Time.frameCount;
            RestorePauseMenuAfterReadingOverlay();
        }
        ResetAutoAdvanceDelay();
    }

    private void LaunchPendingMiniGame(string continuedText)
    {
        string sceneName = _pendingMiniGameScene;
        _pendingMiniGameScene = null;
        _isLeavingStory = true;
        RememberDialogue(continuedText);
        SaveCurrentGameState();
        // A line following the external call may have been consumed by Continue; restore it on return.
        GameSaveSystem.SaveDialogueText(continuedText ?? string.Empty);
        GameSaveSystem.SetScopedString(GameSaveSystem.MiniGameLaunchBackgroundKey, GetCurrentBackgroundName(), saveImmediately: false);
        GameSaveSystem.SetScopedInt(GameSaveSystem.StorySuspendedKey, 1, saveImmediately: false);
        GameSaveSystem.SetContinueLabel(null);
        GameSaveSystem.ClearLoadFromSaveFlag();
        EnsureNormalTimeScale();
        SceneTransitionFader.LoadScene(sceneName);
    }

    private void ShowChapterEnd()
    {
        if (_chapterEnded) return;
        _chapterEnded = true;
        _returnToPauseMenu = false;
        _autoReading = false;
        CloseReadingPanel();
        InvestigationJournal.Close();
        if (!_inkHadRuntimeError) SaveCurrentGameState();
        _readingPanel = GameOverlayUI.CreatePanel(transform, "ChapterSummary",
            _inkHadRuntimeError ? ReadingText("История приостановлена", "Story paused", "Geschichte angehalten") :
            ReadingText("Глава завершена", "Chapter complete", "Kapitel abgeschlossen"), ReturnFromChapterEnd);
        if (_inkHadRuntimeError)
            _readingPanel.AddParagraph(ReadingText("Не удалось продолжить сцену. Ваш прогресс сохранён; можно вернуться в меню и загрузить прохождение.", "The scene could not continue. Progress has been saved; return to the menu to load your game.", "Die Szene konnte nicht fortgesetzt werden. Dein Fortschritt wurde gespeichert; lade das Spiel im Hauptmenü."));
        else
            _readingPanel.AddParagraph(ReadingText("Расследование продолжается. Ваши решения и найденные улики сохранены.", "The investigation continues. Your decisions and discovered clues have been saved.", "Die Ermittlungen gehen weiter. Deine Entscheidungen und gefundenen Hinweise wurden gespeichert."));
        _readingPanel.AddCard(ReadingText("Характер Марка", "Mark's approach", "Marks Vorgehen"),
            $"{GameLocalization.T("Эмпатия")}: {_empathy}\n{GameLocalization.T("Рациональность")}: {_rationality}\n{GameLocalization.T("Агрессия")}: {_aggression}\n{GameLocalization.T("Благосклонность звёзд")}: {_starFavor}");
        _readingPanel.AddParagraph(ReadingText("Откройте журнал, чтобы вспомнить следующую цель и связи между уликами.", "Open the journal to review your next objective and connections between clues.", "Öffne das Journal, um das nächste Ziel und Verbindungen zwischen Hinweisen zu sehen."));
        _readingPanel.AddButton(ReadingText("Посмотреть улики", "Review clues", "Hinweise ansehen"), () => InvestigationJournal.Open(transform));
        _readingPanel.AddButton(GameLocalization.T("Главное меню"), ReturnFromChapterEnd);
    }

    private void ReturnFromChapterEnd()
    {
        if (_isLeavingStory) return;
        _isLeavingStory = true;
        if (!_inkHadRuntimeError) SaveCurrentGameState();
        CloseReadingPanel();
        InvestigationJournal.Close();
        EnsureNormalTimeScale();
        SceneTransitionFader.LoadScene(SceneNames.MainMenu);
    }

    private void DisposeReadingTools()
    {
        InvestigationJournal.OpenStateChanged -= HandleJournalStateChanged;
        _returnToPauseMenu = false;
        CloseReadingPanel();
        InvestigationJournal.Close();
    }
}
