using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Продолжает последнее прохождение или загружает выбранный слот из главного меню.
/// </summary>
public class LoadGame : MonoBehaviour
{
    [SerializeField] private string fallbackSceneName = SceneNames.Game;
    private GameOverlayUI _slotPicker;
    private bool _isLoading;

    public bool IsSavedGamesOpen => _slotPicker != null;
    public bool IsLoading => _isLoading;

    public void LoadSavedGame()
    {
        if (_isLoading || !GameSaveSystem.HasAnySave())
        {
            Debug.Log("No saved game found.");
            return;
        }

        int active = GameSaveSystem.GetActiveSaveSlot();
        int slot = GameSaveSystem.HasSave(active) ? active : GameSaveSystem.FindFirstSavedSlot();
        LoadSlot(slot);
    }

    public void OpenSavedGames()
    {
        if (_isLoading || _slotPicker != null || !GameSaveSystem.HasAnySave()) return;
        _slotPicker = GameOverlayUI.CreatePanel(transform, "MainMenuLoadSlots",
            GameOverlayUI.Localize("Ваши истории", "Your stories", "Deine Geschichten"), CloseSavedGames);
        _slotPicker.AddParagraph(GameOverlayUI.Localize("Выберите прохождение, чтобы вернуться к нему.",
            "Choose the story you want to return to.", "Wähle die Geschichte, zu der du zurückkehren möchtest."));

        int active = GameSaveSystem.GetActiveSaveSlot();
        for (int index = 0; index < GameSaveSystem.SaveSlotCount; index++)
        {
            int slot = index == 0 ? active : index >= active ? index + 1 : index;
            if (!GameSaveSystem.HasSave(slot)) continue;
            string title = GameOverlayUI.Localize("Слот ", "Slot ", "Speicherplatz ") + slot;
            if (slot == active) title += GameOverlayUI.Localize(" · Последняя история", " · Latest story", " · Letzte Geschichte");
            string preview = GameSaveSystem.GetSavedDialogueText(slot);
            if (string.IsNullOrWhiteSpace(preview))
                preview = GameOverlayUI.Localize("Глава I · Голос из прошлого", "Chapter I · A voice from the past", "Kapitel I · Eine Stimme aus der Vergangenheit");
            else preview = GameLocalization.T(preview).Replace('\n', ' ').Trim();
            if (preview.Length > 150) preview = preview.Substring(0, 147).TrimEnd() + "…";
            _slotPicker.AddCard(title, preview);
            int selected = slot;
            var button = _slotPicker.AddButton(GameOverlayUI.Localize("Загрузить ", "Load ", "Laden: ") + slot,
                () => LoadSlot(selected));
            button.name = "LoadSaveSlot" + slot;
        }

        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(
            _slotPicker.transform.Find("SafeArea/ReadingColumn/Header/Close").gameObject);
    }

    public void CloseSavedGames()
    {
        if (_slotPicker != null) _slotPicker.Dispose();
        _slotPicker = null;
    }

    private void LoadSlot(int slot)
    {
        if (_isLoading || !GameSaveSystem.HasSave(slot)) return;
        _isLoading = true;
        CloseSavedGames();
        GameSaveSystem.SetActiveSaveSlot(slot);
        GameSaveSystem.SetContinueLabel(null);
        string sceneName = GameSaveSystem.GetSavedSceneName(fallbackSceneName, slot);
        GameSaveSystem.MarkLoadFromSave();
        SceneTransitionFader.LoadScene(sceneName);
    }

    private void Update()
    {
        if (_slotPicker == null) return;
#if ENABLE_INPUT_SYSTEM
        bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        bool escape = Input.GetKeyDown(KeyCode.Escape);
#endif
        if (escape) CloseSavedGames();
    }

    private void OnDestroy() => CloseSavedGames();
}
