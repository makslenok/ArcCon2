using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Выполняет быстрые редакторские проверки проекта: сцены сборки, ресурсы и обязательные настройки.
/// </summary>
public static class ArcConProjectValidator
{
    private static readonly string[] RequiredScenes =
    {
        SceneNames.MainMenu,
        SceneNames.Game,
        SceneNames.PhoneInterface,
        SceneNames.PhoneGame,
        SceneNames.CalculatorMiniGame,
        SceneNames.HidenTaro
    };

    private static readonly string[] RequiredResourceFolders =
    {
        "Assets/Resources/Background",
        "Assets/Resources/BackgroundVideo",
        "Assets/Resources/CharacterVideo",
        "Assets/Resources/Sounds",
        "Assets/Resources/PhoneInterface",
        "Assets/Resources/PhoneGame"
    };

    [MenuItem("ArcCon/Проверить проект")]
    public static void ValidateProject()
    {
        List<string> errors = new List<string>();
        List<string> warnings = new List<string>();

        ValidateBuildScenes(errors);
        ValidateResourceFolders(warnings);
        ValidateOpenScene(warnings);

        foreach (string warning in warnings)
        {
            Debug.LogWarning(warning);
        }

        foreach (string error in errors)
        {
            Debug.LogError(error);
        }

        if (errors.Count == 0)
        {
            Debug.Log($"ArcCon validation passed. Предупреждений: {warnings.Count}.");
        }
        else
        {
            Debug.LogError($"ArcCon validation failed. Ошибок: {errors.Count}, предупреждений: {warnings.Count}.");
        }
    }

    private static void ValidateBuildScenes(List<string> errors)
    {
        HashSet<string> enabledSceneNames = new HashSet<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (!scene.enabled)
            {
                continue;
            }

            enabledSceneNames.Add(Path.GetFileNameWithoutExtension(scene.path));
        }

        foreach (string requiredScene in RequiredScenes)
        {
            if (!enabledSceneNames.Contains(requiredScene))
            {
                errors.Add($"Сцена '{requiredScene}' не включена в Build Settings.");
            }
        }
    }

    private static void ValidateResourceFolders(List<string> warnings)
    {
        foreach (string folder in RequiredResourceFolders)
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                warnings.Add($"Папка ресурсов отсутствует: {folder}.");
            }
        }
    }

    private static void ValidateOpenScene(List<string> warnings)
    {
        string activeScenePath = EditorSceneManager.GetActiveScene().path;
        if (string.IsNullOrEmpty(activeScenePath))
        {
            warnings.Add("Открытая сцена не сохранена на диск.");
        }
    }
}
