using UnityEngine;
using UnityEngine.SceneManagement;

public class StartGame : MonoBehaviour
{
    [SerializeField] private bool clearSaveOnNewGame = true;

    public void LoadSceneByIndex(int sceneIndex)
    {
        GameSaveSystem.ResetForNewGame(clearSaveOnNewGame);
        SceneManager.LoadScene(sceneIndex);
    }
}
