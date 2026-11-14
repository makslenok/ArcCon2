using UnityEngine;

/// <summary>
/// Централизует ключи и операции сохранения игрового прогресса через PlayerPrefs.
/// </summary>
public static class GameSaveSystem
{
    public const int SaveSlotCount = 5;
    public const int DefaultSlot = 1;
    public const string ActiveSaveSlotKey = "active_save_slot";

    public const string SaveExistsKey = "save_exists";
    public const string SaveStoryStateKey = "save_story_state_json";
    public const string SaveSceneNameKey = "save_scene_name";
    public const string SaveCharacterKey = "save_character_name";
    public const string SaveDisplayedCharacterKey = "save_displayed_character_name";
    public const string SaveCharacterDimmedKey = "save_character_dimmed";
    public const string SaveBackgroundKey = "save_background_name";
    public const string SaveDialogueTextKey = "save_dialogue_text";
    public const string MiniGameLaunchBackgroundKey = "minigame_launch_background";
    public const string PhoneButtonVisibleKey = "phone_button_visible";
    public const string PhoneReturnLabelKey = "phone_return_label";
    public const string LoadFromSaveFlagKey = "load_from_save";
    public const string ContinueLabelKey = "ContinueLabel";
    public const string StorySuspendedKey = "story_suspended";
    public const string DialogueHistoryKey = "dialogue_history";
    public const string ObjectiveKey = "investigation_objective";

    private static readonly string[] ClueIds =
    {
        "journal_clue_1", "strange_phone", "alice_link", "missing_father", "ivan_help", "tower_warning"
    };

    public const string EmpathyKey = "stat_empathy";
    public const string RationalityKey = "stat_rationality";
    public const string AggressionKey = "stat_aggression";
    public const string StarFavorKey = "stat_star_favor";

    public const string CalculatorMiniGameSolvedKey = "minigame_calculator_clue_solved";
    public const string CalculatorMiniGameRewardGivenKey = "minigame_calculator_clue_solved_reward_given";
    public const string JournalClue1UnlockedKey = "journal_unlocked_journal_clue_1";
    public const string JournalClue1EntryKey = "journal_entry_journal_clue_1";

    public static int GetActiveSaveSlot()
    {
        int slot = PlayerPrefs.GetInt(ActiveSaveSlotKey, DefaultSlot);
        return Mathf.Clamp(slot, 1, SaveSlotCount);
    }

    public static void SetActiveSaveSlot(int slot)
    {
        int clamped = Mathf.Clamp(slot, 1, SaveSlotCount);
        PlayerPrefs.SetInt(ActiveSaveSlotKey, clamped);
        PlayerPrefs.Save();
    }

    public static bool HasSave(int? slot = null)
    {
        return PlayerPrefs.GetInt(GetSlotKey(SaveExistsKey, slot), 0) == 1;
    }

    public static bool HasAnySave()
    {
        for (int slot = 1; slot <= SaveSlotCount; slot++)
        {
            if (HasSave(slot))
            {
                return true;
            }
        }

        return false;
    }

    public static int FindFirstSavedSlot()
    {
        for (int slot = 1; slot <= SaveSlotCount; slot++)
        {
            if (HasSave(slot))
            {
                return slot;
            }
        }

        return DefaultSlot;
    }

    public static int FindEmptySlot()
    {
        for (int slot = 1; slot <= SaveSlotCount; slot++)
            if (!HasSave(slot)) return slot;
        return 0;
    }

    public static void SaveStoryState(string storyStateJson, string sceneName, int? slot = null)
    {
        if (string.IsNullOrEmpty(storyStateJson) || string.IsNullOrEmpty(sceneName))
        {
            return;
        }

        PlayerPrefs.SetString(GetSlotKey(SaveStoryStateKey, slot), storyStateJson);
        PlayerPrefs.SetString(GetSlotKey(SaveSceneNameKey, slot), sceneName);
        PlayerPrefs.SetInt(GetSlotKey(SaveExistsKey, slot), 1);
        PlayerPrefs.Save();
    }

    public static string GetSavedSceneName(string fallbackScene = "Game", int? slot = null)
    {
        return PlayerPrefs.GetString(GetSlotKey(SaveSceneNameKey, slot), fallbackScene);
    }

    public static bool TryGetSavedStoryState(out string storyStateJson, int? slot = null)
    {
        storyStateJson = PlayerPrefs.GetString(GetSlotKey(SaveStoryStateKey, slot), string.Empty);
        return !string.IsNullOrEmpty(storyStateJson);
    }

    public static void SetContinueLabel(string label)
    {
        if (string.IsNullOrWhiteSpace(label))
        {
            PlayerPrefs.DeleteKey(ContinueLabelKey);
        }
        else
        {
            PlayerPrefs.SetString(ContinueLabelKey, label.Trim());
        }

        PlayerPrefs.Save();
    }

    public static bool TryConsumeContinueLabel(out string label)
    {
        label = PlayerPrefs.GetString(ContinueLabelKey, string.Empty);
        if (string.IsNullOrWhiteSpace(label))
        {
            label = string.Empty;
            return false;
        }

        PlayerPrefs.DeleteKey(ContinueLabelKey);
        PlayerPrefs.Save();
        return true;
    }

    public static void MarkLoadFromSave()
    {
        PlayerPrefs.SetInt(LoadFromSaveFlagKey, 1);
        PlayerPrefs.Save();
    }

    public static bool ConsumeLoadFromSaveFlag()
    {
        bool shouldLoad = PlayerPrefs.GetInt(LoadFromSaveFlagKey, 0) == 1;
        if (shouldLoad)
        {
            PlayerPrefs.SetInt(LoadFromSaveFlagKey, 0);
            PlayerPrefs.Save();
        }

        return shouldLoad;
    }

    public static void ClearLoadFromSaveFlag()
    {
        PlayerPrefs.SetInt(LoadFromSaveFlagKey, 0);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Возвращает мини-игру к стабильному снимку Ink, сохраняя переменные истории.
    /// </summary>
    public static bool PrepareStoryReturn(bool useContinueLabel = false)
    {
        if (GetScopedInt(StorySuspendedKey) != 1 || !HasSave())
        {
            return false;
        }

        if (!useContinueLabel)
        {
            SetContinueLabel(null);
        }

        SetScopedInt(StorySuspendedKey, 0, saveImmediately: false);
        MarkLoadFromSave();
        return true;
    }

    /// <summary>
    /// Копирует текущие улики и прогресс при сохранении прохождения в другой слот.
    /// </summary>
    public static void CopyProgress(int sourceSlot, int targetSlot)
    {
        if (sourceSlot == targetSlot) return;
        string[] intKeys = { CalculatorMiniGameSolvedKey, CalculatorMiniGameRewardGivenKey, StorySuspendedKey, SaveCharacterDimmedKey };
        foreach (string key in intKeys)
            SetScopedInt(key, GetScopedInt(key, slot: sourceSlot), targetSlot, false);
        string[] stringKeys = { DialogueHistoryKey, ObjectiveKey, MiniGameLaunchBackgroundKey, SaveDisplayedCharacterKey };
        foreach (string key in stringKeys)
            SetScopedString(key, GetScopedString(key, slot: sourceSlot), targetSlot, false);
        foreach (string id in ClueIds)
        {
            SetScopedInt("journal_unlocked_" + id, GetScopedInt("journal_unlocked_" + id, slot: sourceSlot), targetSlot, false);
            SetScopedString("journal_entry_" + id, GetScopedString("journal_entry_" + id, slot: sourceSlot), targetSlot, false);
        }
        Flush();
    }

    public static int GetScopedInt(string key, int fallback = 0, int? slot = null)
    {
        return PlayerPrefs.GetInt(GetSlotKey(key, slot), fallback);
    }

    public static void SetScopedInt(string key, int value, int? slot = null, bool saveImmediately = true)
    {
        PlayerPrefs.SetInt(GetSlotKey(key, slot), value);
        if (saveImmediately)
        {
            PlayerPrefs.Save();
        }
    }

    public static string GetScopedString(string key, string fallback = "", int? slot = null)
    {
        return PlayerPrefs.GetString(GetSlotKey(key, slot), fallback);
    }

    public static void SetScopedString(string key, string value, int? slot = null, bool saveImmediately = true)
    {
        PlayerPrefs.SetString(GetSlotKey(key, slot), value ?? string.Empty);
        if (saveImmediately)
        {
            PlayerPrefs.Save();
        }
    }

    public static void SaveStats(int empathy, int rationality, int aggression, int starFavor, int? slot = null)
    {
        PlayerPrefs.SetInt(GetSlotKey(EmpathyKey, slot), empathy);
        PlayerPrefs.SetInt(GetSlotKey(RationalityKey, slot), rationality);
        PlayerPrefs.SetInt(GetSlotKey(AggressionKey, slot), aggression);
        PlayerPrefs.SetInt(GetSlotKey(StarFavorKey, slot), starFavor);
        PlayerPrefs.Save();
    }

    public static void LoadStats(out int empathy, out int rationality, out int aggression, out int starFavor, int fallbackEmpathy = 0, int fallbackRationality = 0, int fallbackAggression = 0, int fallbackStarFavor = 0, int? slot = null)
    {
        empathy = PlayerPrefs.GetInt(GetSlotKey(EmpathyKey, slot), fallbackEmpathy);
        rationality = PlayerPrefs.GetInt(GetSlotKey(RationalityKey, slot), fallbackRationality);
        aggression = PlayerPrefs.GetInt(GetSlotKey(AggressionKey, slot), fallbackAggression);
        starFavor = PlayerPrefs.GetInt(GetSlotKey(StarFavorKey, slot), fallbackStarFavor);
    }

    public static void SaveVisualState(string characterName, string backgroundName, int? slot = null,
        string displayedCharacterName = null, bool characterDimmed = false)
    {
        PlayerPrefs.SetString(GetSlotKey(SaveCharacterKey, slot), string.IsNullOrWhiteSpace(characterName) ? "None" : characterName);
        PlayerPrefs.SetString(GetSlotKey(SaveBackgroundKey, slot), backgroundName ?? string.Empty);
        PlayerPrefs.SetString(GetSlotKey(SaveDisplayedCharacterKey, slot), displayedCharacterName ?? characterName ?? "None");
        PlayerPrefs.SetInt(GetSlotKey(SaveCharacterDimmedKey, slot), characterDimmed ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void LoadVisualState(out string characterName, out string backgroundName, int? slot = null)
    {
        characterName = PlayerPrefs.GetString(GetSlotKey(SaveCharacterKey, slot), "None");
        backgroundName = PlayerPrefs.GetString(GetSlotKey(SaveBackgroundKey, slot), string.Empty);
    }

    public static void LoadCharacterPresentation(out string displayedCharacterName, out bool dimmed, int? slot = null)
    {
        string legacyCharacter = GetScopedString(SaveCharacterKey, "None", slot);
        displayedCharacterName = GetScopedString(SaveDisplayedCharacterKey, legacyCharacter, slot);
        dimmed = GetScopedInt(SaveCharacterDimmedKey, slot: slot) == 1;
    }

    public static void SavePhoneState(bool buttonVisible, string returnLabel, int? slot = null)
    {
        PlayerPrefs.SetInt(GetSlotKey(PhoneButtonVisibleKey, slot), buttonVisible ? 1 : 0);
        PlayerPrefs.SetString(GetSlotKey(PhoneReturnLabelKey, slot), returnLabel ?? string.Empty);
        PlayerPrefs.Save();
    }

    public static void LoadPhoneState(out bool buttonVisible, out string returnLabel, bool defaultVisible, string defaultReturnLabel, int? slot = null)
    {
        buttonVisible = PlayerPrefs.GetInt(GetSlotKey(PhoneButtonVisibleKey, slot), defaultVisible ? 1 : 0) == 1;
        returnLabel = PlayerPrefs.GetString(GetSlotKey(PhoneReturnLabelKey, slot), defaultReturnLabel);
    }

    public static void SaveDialogueText(string text, int? slot = null)
    {
        SetScopedString(SaveDialogueTextKey, text ?? string.Empty, slot);
    }

    public static string GetSavedDialogueText(int? slot = null)
    {
        return GetScopedString(SaveDialogueTextKey, string.Empty, slot);
    }

    public static void Flush()
    {
        PlayerPrefs.Save();
    }

    public static void ResetForNewGame(bool clearSavedGame = true)
    {
        int slot = GetActiveSaveSlot();
        PlayerPrefs.DeleteKey(ContinueLabelKey);
        PlayerPrefs.DeleteKey(LoadFromSaveFlagKey);

        PlayerPrefs.DeleteKey(EmpathyKey);
        PlayerPrefs.DeleteKey(RationalityKey);
        PlayerPrefs.DeleteKey(AggressionKey);
        PlayerPrefs.DeleteKey(StarFavorKey);
        DeleteScopedStats(slot);

        // Reset bonus mini-game and first clue progress for a clean new run.
        PlayerPrefs.DeleteKey(CalculatorMiniGameSolvedKey);
        PlayerPrefs.DeleteKey(CalculatorMiniGameRewardGivenKey);
        PlayerPrefs.DeleteKey(JournalClue1UnlockedKey);
        PlayerPrefs.DeleteKey(JournalClue1EntryKey);
        DeleteScopedCalculatorProgress(slot);
        DeleteScopedInvestigationProgress(slot);

        if (clearSavedGame)
        {
            DeleteSavedSlot(slot);
        }

        PlayerPrefs.Save();
    }

    public static void DeleteSavedGame()
    {
        for (int slot = 1; slot <= SaveSlotCount; slot++)
        {
            DeleteSavedSlot(slot);
        }

        PlayerPrefs.DeleteKey(CalculatorMiniGameSolvedKey);
        PlayerPrefs.DeleteKey(CalculatorMiniGameRewardGivenKey);
        PlayerPrefs.DeleteKey(JournalClue1UnlockedKey);
        PlayerPrefs.DeleteKey(JournalClue1EntryKey);
        PlayerPrefs.DeleteKey(ActiveSaveSlotKey);
        PlayerPrefs.Save();
    }

    public static void DeleteSavedSlot(int slot)
    {
        string[] keys = { SaveExistsKey, SaveStoryStateKey, SaveSceneNameKey, SaveCharacterKey, SaveDisplayedCharacterKey, SaveCharacterDimmedKey,
            SaveBackgroundKey, SaveDialogueTextKey, MiniGameLaunchBackgroundKey, PhoneButtonVisibleKey, PhoneReturnLabelKey };
        foreach (string key in keys) PlayerPrefs.DeleteKey(GetSlotKey(key, slot));
        DeleteScopedStats(slot);
        DeleteScopedCalculatorProgress(slot);
        DeleteScopedInvestigationProgress(slot);
        PlayerPrefs.Save();
    }

    private static void DeleteScopedStats(int slot)
    {
        PlayerPrefs.DeleteKey(GetSlotKey(EmpathyKey, slot));
        PlayerPrefs.DeleteKey(GetSlotKey(RationalityKey, slot));
        PlayerPrefs.DeleteKey(GetSlotKey(AggressionKey, slot));
        PlayerPrefs.DeleteKey(GetSlotKey(StarFavorKey, slot));
    }

    private static void DeleteScopedCalculatorProgress(int slot)
    {
        PlayerPrefs.DeleteKey(GetSlotKey(CalculatorMiniGameSolvedKey, slot));
        PlayerPrefs.DeleteKey(GetSlotKey(CalculatorMiniGameRewardGivenKey, slot));
        PlayerPrefs.DeleteKey(GetSlotKey(JournalClue1UnlockedKey, slot));
        PlayerPrefs.DeleteKey(GetSlotKey(JournalClue1EntryKey, slot));
    }

    private static void DeleteScopedInvestigationProgress(int slot)
    {
        PlayerPrefs.DeleteKey(GetSlotKey(StorySuspendedKey, slot));
        PlayerPrefs.DeleteKey(GetSlotKey(DialogueHistoryKey, slot));
        PlayerPrefs.DeleteKey(GetSlotKey(ObjectiveKey, slot));
        foreach (string id in ClueIds)
        {
            PlayerPrefs.DeleteKey(GetSlotKey("journal_unlocked_" + id, slot));
            PlayerPrefs.DeleteKey(GetSlotKey("journal_entry_" + id, slot));
        }
    }

    public static string GetScopedKey(string baseKey, int? slot = null)
    {
        return GetSlotKey(baseKey, slot);
    }

    private static string GetSlotKey(string baseKey, int? slot = null)
    {
        int resolvedSlot = Mathf.Clamp(slot ?? GetActiveSaveSlot(), 1, SaveSlotCount);
        return $"{baseKey}_slot_{resolvedSlot}";
    }
}
