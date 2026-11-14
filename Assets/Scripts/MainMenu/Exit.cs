using UnityEngine;

/// <summary>
/// Обрабатывает выход из приложения из главного меню.
/// </summary>
public class Exit : MonoBehaviour
{
    public void QuitGame()
    {
        Application.Quit();
    }
}
