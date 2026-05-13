using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Запускает новую игру и при необходимости очищает прежнее сохранение.
/// </summary>
public class StartGame : MonoBehaviour
{
    [SerializeField] private bool clearSaveOnNewGame = true;

    public void LoadSceneByIndex(int sceneIndex)
    {
        GameSaveSystem.ResetForNewGame(clearSaveOnNewGame);
        SceneManager.LoadScene(sceneIndex);
    }
}
