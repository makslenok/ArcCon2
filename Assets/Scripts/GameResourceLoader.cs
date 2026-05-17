using UnityEngine;
using UnityEngine.Video;
using TMPro;

/// <summary>
/// Централизует загрузку ресурсов из папки Resources и скрывает строковые пути от игровой логики.
/// </summary>
public static class GameResourceLoader
{
    public const string BackgroundFolder = "Background";
    public const string BackgroundVideoFolder = "BackgroundVideo";
    public const string CharacterVideoFolder = "CharacterVideo";
    public const string SoundFolder = "Sounds";

    public static Sprite LoadCharacterSprite(string characterName)
    {
        if (string.IsNullOrWhiteSpace(characterName))
        {
            return null;
        }

        string cleanName = characterName.Trim();
        return LoadSprite($"{cleanName}/{cleanName}Height");
    }

    public static Sprite LoadBackgroundSprite(string backgroundName)
    {
        return LoadSprite(Combine(BackgroundFolder, backgroundName));
    }

    public static VideoClip LoadBackgroundVideo(string backgroundName, string folderOverride = null)
    {
        return LoadVideo(Combine(GetFolder(folderOverride, BackgroundVideoFolder), backgroundName));
    }

    public static VideoClip LoadCharacterVideo(string characterName, string folderOverride = null)
    {
        return LoadVideo(Combine(GetFolder(folderOverride, CharacterVideoFolder), characterName));
    }

    public static AudioClip LoadSound(string soundName)
    {
        return LoadAudio(Combine(SoundFolder, soundName));
    }

    public static Font LoadFont(string resourcePath)
    {
        return LoadResource<Font>(resourcePath);
    }

    public static TMP_FontAsset LoadTmpFont(string resourcePath)
    {
        return LoadResource<TMP_FontAsset>(resourcePath);
    }

    public static T[] LoadAll<T>(string resourcePath) where T : Object
    {
        if (string.IsNullOrWhiteSpace(resourcePath))
        {
            return new T[0];
        }

        string cleanPath = resourcePath.Trim().Trim('/');
        T[] assets = Resources.LoadAll<T>(cleanPath);
        if (assets == null || assets.Length == 0)
        {
            Debug.LogWarning($"Не найдены ресурсы Resources/{cleanPath} типа {typeof(T).Name}.");
        }

        return assets ?? new T[0];
    }

    public static Sprite LoadSprite(string resourcePath)
    {
        return LoadResource<Sprite>(resourcePath);
    }

    public static VideoClip LoadVideo(string resourcePath)
    {
        return LoadResource<VideoClip>(resourcePath);
    }

    public static AudioClip LoadAudio(string resourcePath)
    {
        return LoadResource<AudioClip>(resourcePath);
    }

    private static T LoadResource<T>(string resourcePath) where T : Object
    {
        if (string.IsNullOrWhiteSpace(resourcePath))
        {
            return null;
        }

        string cleanPath = resourcePath.Trim().Trim('/');
        T asset = Resources.Load<T>(cleanPath);
        if (asset == null)
        {
            Debug.LogWarning($"Не найден ресурс Resources/{cleanPath} типа {typeof(T).Name}.");
        }

        return asset;
    }

    private static string Combine(string folder, string assetName)
    {
        if (string.IsNullOrWhiteSpace(assetName))
        {
            return string.Empty;
        }

        string cleanFolder = string.IsNullOrWhiteSpace(folder) ? string.Empty : folder.Trim().Trim('/');
        string cleanAsset = assetName.Trim().Trim('/');
        return string.IsNullOrEmpty(cleanFolder) ? cleanAsset : $"{cleanFolder}/{cleanAsset}";
    }

    private static string GetFolder(string folderOverride, string fallbackFolder)
    {
        return string.IsNullOrWhiteSpace(folderOverride) ? fallbackFolder : folderOverride.Trim().Trim('/');
    }
}
