using UnityEngine.SceneManagement;

/// <summary>
/// Содержит часть ScriptReader, отвечающую только за сохранение и восстановление сюжетного состояния.
/// </summary>
public partial class ScriptReader
{
    private void LoadStats()
    {
        GameSaveSystem.LoadStats(
            out _empathy,
            out _rationality,
            out _aggression,
            out _starFavor,
            startingEmpathy,
            startingRationality,
            startingAggression,
            startingStarFavor);
    }

    private void SaveStats()
    {
        GameSaveSystem.SaveStats(_empathy, _rationality, _aggression, _starFavor);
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

        try
        {
            _StoryScript.state.LoadJson(storyStateJson);
            return true;
        }
        catch (System.Exception exception)
        {
            UnityEngine.Debug.LogError($"Не удалось восстановить сохранение Ink: {exception.Message}");
            _inkHadRuntimeError = true;
            return false;
        }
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
        SaveReadingHistory();
        GameSaveSystem.SaveStoryState(_StoryScript.state.ToJson(), SceneManager.GetActiveScene().name);
    }

    private void SaveVisualState()
    {
        GameSaveSystem.SaveVisualState(_currentCharacterName, _currentBackgroundName,
            displayedCharacterName: _displayedCharacterName, characterDimmed: _isCharacterDimmed);
    }

    private void RestoreVisualStateFromSave()
    {
        GameSaveSystem.LoadVisualState(out string savedCharacter, out string savedBackground);
        GameSaveSystem.LoadCharacterPresentation(out string displayedCharacter, out bool dimmed);
        if (!string.IsNullOrEmpty(savedBackground))
        {
            ChangeBackground(savedBackground);
        }

        RestoreCharacterPresentation(savedCharacter, displayedCharacter, dimmed);
    }

    private void SavePhoneButtonState()
    {
        bool isVisible = _isPaused && hidePhoneButtonWhilePaused
            ? _phoneButtonWasActive
            : openPhoneButton != null && openPhoneButton.gameObject.activeSelf;
        GameSaveSystem.SavePhoneState(isVisible, _phoneReturnLabel ?? defaultPhoneReturnLabel);
    }

    private void RestorePhoneButtonState()
    {
        bool defaultVisible = !hidePhoneButtonOnStart;
        GameSaveSystem.LoadPhoneState(out bool isVisible, out _phoneReturnLabel, defaultVisible, defaultPhoneReturnLabel);

        if (openPhoneButton != null)
        {
            openPhoneButton.gameObject.SetActive(isVisible);
        }
    }

    private void SaveDialogueState()
    {
        string textToSave = _isTyping ? _currentTypingText : dialogueBox.text;
        GameSaveSystem.SaveDialogueText(textToSave);
    }

    private bool RestoreDialogueTextFromSave()
    {
        string savedDialogueText = GameSaveSystem.GetSavedDialogueText();
        if (string.IsNullOrWhiteSpace(savedDialogueText))
        {
            return false;
        }

        _isTyping = false;
        string localizedText = GameLocalization.T(savedDialogueText);
        _currentTypingText = localizedText;
        dialogueBox.text = localizedText;
        dialogueBox.maxVisibleCharacters = int.MaxValue;
        ResetAutoAdvanceDelay();
        RefreshDialogueWindowSize(localizedText, true);
        return true;
    }
}
