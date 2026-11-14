using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Подключает новую обложку главного меню к существующим действиям сцены и её настройкам.
/// </summary>
public static class MainMenuPresentationInstaller
{
    public static void Install(Canvas canvas, RectTransform safeAreaRoot)
    {
        if (canvas == null || safeAreaRoot == null || canvas.gameObject.scene.name != SceneNames.MainMenu) return;
        CinematicMainMenu existing = canvas.GetComponentInChildren<CinematicMainMenu>(true);
        if (existing != null)
        {
            existing.transform.SetAsLastSibling();
            existing.RefreshSaveState();
            return;
        }

        StartGame start = canvas.GetComponentInChildren<StartGame>(true);
        LoadGame load = canvas.GetComponentInChildren<LoadGame>(true);
        Exit exit = canvas.GetComponentInChildren<Exit>(true);
        if (start == null || load == null || exit == null) return;

        ResponsiveSettingsMenuLayout settings = safeAreaRoot.GetComponent<ResponsiveSettingsMenuLayout>();
        if (settings == null) settings = safeAreaRoot.gameObject.AddComponent<ResponsiveSettingsMenuLayout>();
        settings.InitializeMainMenu();

        foreach (MainMenuLocalizedButtonSprites localizer in Object.FindObjectsByType<MainMenuLocalizedButtonSprites>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (localizer.gameObject.scene == canvas.gameObject.scene) localizer.enabled = false;
        }

        // Keep action owners and settings alive; retire only their old visual/input components.
        foreach (Transform node in canvas.GetComponentsInChildren<Transform>(true))
        {
            if (node.name != "Start" && node.name != "Load" && node.name != "Setting" &&
                node.name != "Exit" && node.name != "Background" && node.name != "BLACKSUKA") continue;
            foreach (Animator animator in node.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            foreach (Graphic graphic in node.GetComponentsInChildren<Graphic>(true)) graphic.enabled = false;
            foreach (Selectable selectable in node.GetComponentsInChildren<Selectable>(true)) selectable.enabled = false;
        }

        CinematicMainMenu menu = null;
        menu = CinematicMainMenu.Create(canvas.transform,
            () => { start.LoadNewGame(); menu.RefreshModalState(); },
            () => { load.LoadSavedGame(); menu.RefreshModalState(); },
            () => { load.OpenSavedGames(); menu.RefreshModalState(); },
            () => { settings.ShowMainMenuSettings(); menu.RefreshModalState(); }, exit.QuitGame);
        menu.SetModalSource(() => settings.IsMainMenuSettingsOpen || load.IsSavedGamesOpen || start.IsSlotPickerOpen ||
            start.IsLoading || load.IsLoading);
    }
}
