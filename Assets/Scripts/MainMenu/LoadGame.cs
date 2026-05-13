using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Загружает первый доступный слот сохранения из главного меню.
/// </summary>
public class LoadGame : MonoBehaviour
{
    [SerializeField] private string fallbackSceneName = "Game";

    public void LoadSavedGame()
    {
        if (!GameSaveSystem.HasAnySave())
        {
            Debug.Log("No saved game found.");
            return;
        }

        int slot = GameSaveSystem.FindFirstSavedSlot();
        GameSaveSystem.SetActiveSaveSlot(slot);
        string sceneName = GameSaveSystem.GetSavedSceneName(fallbackSceneName, slot);
        GameSaveSystem.MarkLoadFromSave();
        SceneManager.LoadScene(sceneName);
    }
}
