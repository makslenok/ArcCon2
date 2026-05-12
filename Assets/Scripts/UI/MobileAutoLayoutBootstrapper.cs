using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;

public static class MobileAutoLayoutBootstrapper
{
    private const string SafeAreaRootName = "SafeAreaRoot";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        ConfigureCurrentSceneCanvases();
        SceneManager.sceneLoaded += (_, _) => ConfigureCurrentSceneCanvases();
    }

    private static void ConfigureCurrentSceneCanvases()
    {
        CanvasScaler[] scalers = Object.FindObjectsByType<CanvasScaler>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        foreach (CanvasScaler scaler in scalers)
        {
            if (scaler == null)
            {
                continue;
            }

            AutoCanvasMatch legacyScaler = scaler.GetComponent<AutoCanvasMatch>();
            if (legacyScaler != null)
            {
                legacyScaler.enabled = false;
            }

            ResponsiveCanvasScaler responsiveScaler = scaler.GetComponent<ResponsiveCanvasScaler>();
            if (responsiveScaler == null)
            {
                responsiveScaler = scaler.gameObject.AddComponent<ResponsiveCanvasScaler>();
            }

            responsiveScaler.Apply();

            Canvas canvas = scaler.GetComponent<Canvas>();
            if (canvas != null && canvas.renderMode != RenderMode.WorldSpace)
            {
                EnsureSafeAreaRoot(canvas);
            }
        }
    }

    private static void EnsureSafeAreaRoot(Canvas canvas)
    {
        RectTransform canvasRect = canvas.transform as RectTransform;
        if (canvasRect == null)
        {
            return;
        }

        RectTransform safeAreaRoot = FindSafeAreaRoot(canvasRect);
        if (safeAreaRoot == null)
        {
            safeAreaRoot = CreateSafeAreaRoot(canvasRect);
        }

        SafeAreaFitter safeAreaFitter = safeAreaRoot.GetComponent<SafeAreaFitter>();
        if (safeAreaFitter == null)
        {
            safeAreaFitter = safeAreaRoot.gameObject.AddComponent<SafeAreaFitter>();
        }

        safeAreaFitter.Apply();
        ConfigureFullBleedChildren(canvasRect);
        MoveSafeAreaChildren(canvasRect, safeAreaRoot);

        UniversalResponsiveUILayout responsiveLayout = safeAreaRoot.GetComponent<UniversalResponsiveUILayout>();
        if (responsiveLayout == null)
        {
            responsiveLayout = safeAreaRoot.gameObject.AddComponent<UniversalResponsiveUILayout>();
        }

        responsiveLayout.Apply();
    }

    private static void ConfigureFullBleedChildren(RectTransform canvasRect)
    {
        for (int i = 0; i < canvasRect.childCount; i++)
        {
            Transform child = canvasRect.GetChild(i);
            if (!ShouldRemainFullBleed(child))
            {
                continue;
            }

            RectTransform rect = child as RectTransform;
            if (rect == null)
            {
                continue;
            }

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localScale = Vector3.one;

            AspectFillImage aspectFill = child.GetComponent<AspectFillImage>();
            if (aspectFill == null)
            {
                aspectFill = child.gameObject.AddComponent<AspectFillImage>();
            }

            aspectFill.Apply();
        }
    }

    private static RectTransform FindSafeAreaRoot(RectTransform canvasRect)
    {
        Transform existing = canvasRect.Find(SafeAreaRootName);
        return existing as RectTransform;
    }

    private static RectTransform CreateSafeAreaRoot(RectTransform canvasRect)
    {
        GameObject root = new GameObject(SafeAreaRootName, typeof(RectTransform));
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.SetParent(canvasRect, false);
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        rootRect.SetAsLastSibling();
        return rootRect;
    }

    private static void MoveSafeAreaChildren(RectTransform canvasRect, RectTransform safeAreaRoot)
    {
        List<Transform> childrenToMove = new List<Transform>();

        for (int i = 0; i < canvasRect.childCount; i++)
        {
            Transform child = canvasRect.GetChild(i);
            if (child == safeAreaRoot || ShouldRemainFullBleed(child))
            {
                continue;
            }

            childrenToMove.Add(child);
        }

        foreach (Transform child in childrenToMove)
        {
            child.SetParent(safeAreaRoot, false);
        }

        safeAreaRoot.SetAsLastSibling();
    }

    private static bool ShouldRemainFullBleed(Transform child)
    {
        if (child.GetComponent("FullBleedUI") != null)
        {
            return true;
        }

        string objectName = child.name.ToLowerInvariant();
        if (objectName.Contains("background") ||
            objectName.Contains("backdrop") ||
            objectName.Contains("fullbleed") ||
            objectName == "bg")
        {
            return true;
        }

        RectTransform rect = child as RectTransform;
        if (rect == null)
        {
            return false;
        }

        bool stretchesToCanvas =
            rect.anchorMin == Vector2.zero &&
            rect.anchorMax == Vector2.one &&
            Mathf.Approximately(rect.offsetMin.x, 0f) &&
            Mathf.Approximately(rect.offsetMin.y, 0f) &&
            Mathf.Approximately(rect.offsetMax.x, 0f) &&
            Mathf.Approximately(rect.offsetMax.y, 0f);

        bool plainImage = child.GetComponent<Image>() != null &&
                          child.GetComponent<Selectable>() == null &&
                          child.GetComponentInChildren<Selectable>(true) == null;

        return stretchesToCanvas && plainImage;
    }
}
