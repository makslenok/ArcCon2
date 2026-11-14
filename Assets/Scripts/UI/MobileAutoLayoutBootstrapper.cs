using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Автоматически подготавливает Canvas сцен к мобильной верстке, safe area и адаптивному масштабированию.
/// </summary>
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
        GameLocalization.ApplyToScene();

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
                if (IsHidenTaroScene())
                {
                    ConfigureHidenTaroCanvas(canvas);
                }
                else
                {
                    EnsureSafeAreaRoot(canvas);
                }
            }
        }
    }

    private static void ConfigureHidenTaroCanvas(Canvas canvas)
    {
        RectTransform canvasRect = canvas.transform as RectTransform;
        if (canvasRect == null)
        {
            return;
        }

        HidenTaroResponsiveLayout layout = canvasRect.GetComponent<HidenTaroResponsiveLayout>();
        if (layout == null)
        {
            layout = canvasRect.gameObject.AddComponent<HidenTaroResponsiveLayout>();
        }

        layout.Apply();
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

        bool isHidenTaro = IsHidenTaroScene();
        SafeAreaFitter safeAreaFitter = safeAreaRoot.GetComponent<SafeAreaFitter>();
        if (isHidenTaro)
        {
            if (safeAreaFitter != null)
            {
                safeAreaFitter.enabled = false;
            }

            StretchToParent(safeAreaRoot);
        }
        else
        {
            if (safeAreaFitter == null)
            {
                safeAreaFitter = safeAreaRoot.gameObject.AddComponent<SafeAreaFitter>();
            }

            safeAreaFitter.enabled = true;
            safeAreaFitter.Apply();
        }

        ConfigureFullBleedChildren(canvasRect);
        MoveSafeAreaChildren(canvasRect, safeAreaRoot);

        if (!isHidenTaro)
        {
            UniversalResponsiveUILayout responsiveLayout = safeAreaRoot.GetComponent<UniversalResponsiveUILayout>();
            if (responsiveLayout == null)
            {
                responsiveLayout = safeAreaRoot.gameObject.AddComponent<UniversalResponsiveUILayout>();
            }

            responsiveLayout.Apply();
        }

        if (HasSettingsButton(safeAreaRoot) && HasMainMenuButtons(safeAreaRoot))
        {
            CinematicMainMenu presentation = canvasRect.GetComponentInChildren<CinematicMainMenu>(true);
            if (presentation != null)
            {
                presentation.ApplyLayout();
                return;
            }

            ResponsiveSettingsMenuLayout settingsLayout = safeAreaRoot.GetComponent<ResponsiveSettingsMenuLayout>();
            if (settingsLayout == null)
            {
                settingsLayout = safeAreaRoot.gameObject.AddComponent<ResponsiveSettingsMenuLayout>();
            }

            settingsLayout.InitializeMainMenu();
            MainMenuPresentationInstaller.Install(canvas, settingsLayout);
        }

        GameLocalization.ApplyToScene();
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
        StretchToParent(rootRect);
        rootRect.SetAsLastSibling();
        return rootRect;
    }

    private static void StretchToParent(RectTransform rect)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.localScale = Vector3.one;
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
        if (IsHidenTaroScene())
        {
            return false;
        }

        if (child.GetComponent("FullBleedUI") != null)
        {
            return true;
        }

        string objectName = child.name.ToLowerInvariant();
        RectTransform rect = child as RectTransform;
        if (rect != null && LooksLikePhoneSizedRect(rect) && IsPhoneUiContext(child))
        {
            return false;
        }

        if (objectName.Contains("background") ||
            objectName.Contains("backdrop") ||
            objectName.Contains("fullbleed") ||
            objectName == "bg")
        {
            return true;
        }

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

    private static bool LooksLikePhoneSizedRect(RectTransform rect)
    {
        Vector2 size = rect.rect.size;
        if (size.x <= 1f || size.y <= 1f)
        {
            size = rect.sizeDelta;
        }

        if (size.x <= 1f || size.y <= 1f)
        {
            return false;
        }

        float shortSide = Mathf.Min(size.x, size.y);
        float longSide = Mathf.Max(size.x, size.y);
        float aspect = longSide / shortSide;
        return shortSide >= 140f && shortSide <= 380f &&
               longSide >= 300f && longSide <= 760f &&
               aspect >= 1.6f && aspect <= 2.5f;
    }

    private static bool IsPhoneUiContext(Transform child)
    {
        Transform parent = child.parent;
        if (parent == null)
        {
            return false;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform sibling = parent.GetChild(i);
            if (sibling == child)
            {
                continue;
            }

            string siblingName = sibling.name.ToLowerInvariant();
            if (siblingName == "screen" ||
                siblingName == "inputcode" ||
                siblingName == "homescreen" ||
                siblingName == "tarotscreen" ||
                siblingName == "camerascanscreen" ||
                siblingName == "successscreen" ||
                siblingName == "errorscreen")
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsHidenTaroScene()
    {
        return SceneManager.GetActiveScene().name == SceneNames.HidenTaro;
    }

    private static bool HasSettingsButton(RectTransform root)
    {
        return FindDescendant(root, "Setting") != null ||
               FindDescendant(root, "Settings") != null ||
               FindDescendant(root, "Setings") != null;
    }

    private static bool HasMainMenuButtons(RectTransform root)
    {
        return FindDescendant(root, "Start") != null &&
               FindDescendant(root, "Load") != null &&
               FindDescendant(root, "Exit") != null;
    }

    private static RectTransform FindDescendant(RectTransform root, string name)
    {
        if (root == null)
        {
            return null;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            RectTransform child = root.GetChild(i) as RectTransform;
            if (child == null)
            {
                continue;
            }

            if (child.name == name)
            {
                return child;
            }

            RectTransform nested = FindDescendant(child, name);
            if (nested != null)
            {
                return nested;
            }
        }

        return null;
    }
}
