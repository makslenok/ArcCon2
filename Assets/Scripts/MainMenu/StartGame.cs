using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Запускает новую игру и при необходимости очищает прежнее сохранение.
/// </summary>
public class StartGame : MonoBehaviour
{
    [SerializeField] private bool clearSaveOnNewGame = true;
    [SerializeField] private string storySceneName = SceneNames.Game;
    [SerializeField] private float fadeOutDuration = 0.22f;

    private bool _isLoading;
    private GameOverlayUI _slotPicker;

    public bool IsSlotPickerOpen => _slotPicker != null;
    public bool IsLoading => _isLoading;

    public void LoadNewGame()
    {
        StartNewGame(storySceneName);
    }

    public void LoadSceneByIndex(int sceneIndex)
    {
        StartNewGame(storySceneName);
    }

    public void LoadSceneByName(string sceneName)
    {
        StartNewGame(sceneName);
    }

    private void StartNewGame(string sceneName)
    {
        if (_isLoading)
        {
            return;
        }

        int emptySlot = GameSaveSystem.FindEmptySlot();
        if (emptySlot == 0)
        {
            ShowSlotPicker(sceneName);
            return;
        }
        BeginNewGame(sceneName, emptySlot);
    }

    private void BeginNewGame(string sceneName, int slot)
    {
        if (_isLoading) return;
        _isLoading = true;
        CloseSlotPicker();
        GameSaveSystem.SetActiveSaveSlot(slot);
        GameSaveSystem.ResetForNewGame(clearSaveOnNewGame || GameSaveSystem.HasSave(slot));
        StoryRuntimeFlags.ResetChapterIntro();
        StoryRuntimeFlags.RequestForceStartupFade();
        SceneTransitionFader.LoadScene(SceneNames.NormalizeStoryFallback(sceneName), fadeOutDuration, fadeOutDuration);
    }

    private void ShowSlotPicker(string sceneName)
    {
        if (_slotPicker != null) return;
        _slotPicker = GameOverlayUI.CreatePanel(transform, "NewGameSlotPicker",
            GameOverlayUI.Localize("Новая игра", "New game", "Neues Spiel"), CloseSlotPicker);
        _slotPicker.AddParagraph(GameOverlayUI.Localize("Все слоты заняты. Выберите прохождение, которое хотите заменить новой игрой, или закройте это окно.",
            "All slots are used. Choose the playthrough to replace with a new game, or close this panel.",
            "Alle Speicherplätze sind belegt. Wähle den Spielstand, den du ersetzen möchtest, oder schließe dieses Fenster."));
        for (int i = 1; i <= GameSaveSystem.SaveSlotCount; i++)
        {
            int slot = i;
            _slotPicker.AddButton(GameOverlayUI.Localize("Заменить слот ", "Replace slot ", "Speicherplatz ersetzen: ") + slot,
                () => BeginNewGame(sceneName, slot));
        }

        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(
            _slotPicker.transform.Find("SafeArea/ReadingColumn/Header/Close").gameObject);
    }

    private void CloseSlotPicker()
    {
        if (_slotPicker != null) _slotPicker.Dispose();
        _slotPicker = null;
    }

    private void OnDestroy() => CloseSlotPicker();

    private void Update()
    {
        if (_slotPicker == null) return;
#if ENABLE_INPUT_SYSTEM
        bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        bool escape = Input.GetKeyDown(KeyCode.Escape);
#endif
        if (escape) CloseSlotPicker();
    }
}
