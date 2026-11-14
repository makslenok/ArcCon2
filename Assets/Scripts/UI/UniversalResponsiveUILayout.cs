using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
/// <summary>
/// Универсально нормализует базовые UI-элементы сцены под разные размеры экранов.
/// </summary>
public class UniversalResponsiveUILayout : MonoBehaviour
{
    private static readonly Dictionary<int, Vector2> BasePhoneScreenSizes = new Dictionary<int, Vector2>();
    private static readonly Dictionary<int, PhoneBaseTransform> BasePhoneTransforms = new Dictionary<int, PhoneBaseTransform>();

    private RectTransform _root;
    private Vector2 _lastRootSize;
    private Rect _lastSafeArea;

    private void Awake()
    {
        Apply();
    }

    private void OnEnable()
    {
        Apply();
    }

    private void LateUpdate()
    {
        Rect safeArea = Screen.safeArea;
        Vector2 size = GetRootSize();
        if (safeArea == _lastSafeArea && size == _lastRootSize)
        {
            return;
        }

        Apply();
    }

    public void Apply()
    {
        if (_root == null)
        {
            _root = transform as RectTransform;
        }

        if (_root == null)
        {
            return;
        }

        _lastSafeArea = Screen.safeArea;
        _lastRootSize = GetRootSize();

        NormalizeMainMenu(_root, _lastRootSize);
        NormalizePhoneScene(_root, _lastRootSize);
        NormalizeChildren(_root, _lastRootSize);
    }

    private static void NormalizePhoneScene(RectTransform root, Vector2 rootSize)
    {
        List<RectTransform> phoneRects = new List<RectTransform>();
        CollectPhoneSceneRects(root, phoneRects);
        if (phoneRects.Count == 0 || !HasPhoneSceneIndicator(phoneRects))
        {
            return;
        }

        Vector2 referenceSize = Vector2.zero;
        foreach (RectTransform rect in phoneRects)
        {
            PhoneBaseTransform baseTransform = GetBasePhoneTransform(rect);
            if (baseTransform.Size.x * baseTransform.Size.y > referenceSize.x * referenceSize.y)
            {
                referenceSize = baseTransform.Size;
            }
        }

        if (referenceSize.x <= 1f || referenceSize.y <= 1f)
        {
            referenceSize = new Vector2(310f, 665f);
        }

        float maxWidth = rootSize.x * 0.94f;
        float maxHeight = rootSize.y * 0.94f;
        float scale = Mathf.Min(maxWidth / referenceSize.x, maxHeight / referenceSize.y);
        scale = Mathf.Max(0.01f, scale);

        foreach (RectTransform rect in phoneRects)
        {
            PhoneBaseTransform baseTransform = GetBasePhoneTransform(rect);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = baseTransform.AnchoredPosition * scale;
            rect.sizeDelta = baseTransform.Size;
            rect.localScale = new Vector3(scale, scale, 1f);
        }
    }

    private static void CollectPhoneSceneRects(RectTransform parent, List<RectTransform> results)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            RectTransform child = parent.GetChild(i) as RectTransform;
            if (child == null)
            {
                continue;
            }

            if (LooksLikePhoneSceneRect(child))
            {
                results.Add(child);
            }

            CollectPhoneSceneRects(child, results);
        }
    }

    private static bool LooksLikePhoneSceneRect(RectTransform rect)
    {
        string lowerName = rect.name.ToLowerInvariant();
        if (lowerName == "safearearoot")
        {
            return false;
        }

        bool knownPhoneName =
            lowerName == "background" ||
            lowerName == "screen" ||
            lowerName == "inputcode" ||
            lowerName == "homescreen" ||
            lowerName == "tarotscreen" ||
            lowerName == "camerascanscreen" ||
            lowerName == "successscreen" ||
            lowerName == "errorscreen";

        return knownPhoneName && LooksPhoneSized(rect);
    }

    private static bool HasPhoneSceneIndicator(List<RectTransform> phoneRects)
    {
        foreach (RectTransform rect in phoneRects)
        {
            string lowerName = rect.name.ToLowerInvariant();
            if (lowerName == "screen" ||
                lowerName == "inputcode" ||
                lowerName == "homescreen" ||
                lowerName == "tarotscreen" ||
                lowerName == "camerascanscreen" ||
                lowerName == "successscreen" ||
                lowerName == "errorscreen")
            {
                return true;
            }
        }

        return false;
    }

    private static PhoneBaseTransform GetBasePhoneTransform(RectTransform rect)
    {
        int id = rect.GetInstanceID();
        if (BasePhoneTransforms.TryGetValue(id, out PhoneBaseTransform baseTransform))
        {
            return baseTransform;
        }

        Vector2 size = rect.rect.size;
        if (size.x <= 1f || size.y <= 1f)
        {
            size = rect.sizeDelta;
        }

        if (size.x <= 1f || size.y <= 1f)
        {
            size = new Vector2(310f, 665f);
        }

        baseTransform = new PhoneBaseTransform(size, rect.anchoredPosition);
        BasePhoneTransforms[id] = baseTransform;
        return baseTransform;
    }

    private static void NormalizeMainMenu(RectTransform root, Vector2 rootSize)
    {
        RectTransform start = FindDirectOrNestedChild(root, "Start");
        RectTransform load = FindDirectOrNestedChild(root, "Load");
        RectTransform exit = FindDirectOrNestedChild(root, "Exit");
        if (start == null || load == null || exit == null)
        {
            return;
        }

        RectTransform setting = FindDirectOrNestedChild(root, "Setting");
        List<RectTransform> buttons = new List<RectTransform> { start, load };
        if (setting != null)
        {
            buttons.Add(setting);
        }

        buttons.Add(exit);

        float referenceScale = Mathf.Max(0.55f, Mathf.Min(rootSize.x / 1080f, rootSize.y / 1920f));
        float buttonWidth = Mathf.Min(rootSize.x * 0.72f, 620f * referenceScale);
        float buttonHeight = Mathf.Min(rootSize.y * 0.085f, 132f * referenceScale);
        float minButtonWidth = Mathf.Min(rootSize.x * 0.82f, 300f * referenceScale);
        float minButtonHeight = 56f * referenceScale;
        buttonWidth = Mathf.Max(minButtonWidth, buttonWidth);
        buttonHeight = Mathf.Max(minButtonHeight, buttonHeight);

        float gap = Mathf.Clamp(buttonHeight * 0.34f, 14f * referenceScale, 42f * referenceScale);
        float maxStackHeight = rootSize.y * 0.72f;
        float totalHeight = (buttons.Count * buttonHeight) + ((buttons.Count - 1) * gap);
        if (totalHeight > maxStackHeight)
        {
            float scale = maxStackHeight / totalHeight;
            buttonHeight *= scale;
            gap *= scale;
            totalHeight = maxStackHeight;
        }

        float startY = (totalHeight * 0.5f) - (buttonHeight * 0.5f);

        for (int i = 0; i < buttons.Count; i++)
        {
            RectTransform button = buttons[i];
            button.anchorMin = new Vector2(0.5f, 0.5f);
            button.anchorMax = new Vector2(0.5f, 0.5f);
            button.pivot = new Vector2(0.5f, 0.5f);
            button.anchoredPosition = new Vector2(0f, startY - (i * (buttonHeight + gap)));
            button.sizeDelta = new Vector2(buttonWidth, buttonHeight);
            button.localScale = Vector3.one;

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.enableAutoSizing = true;
                label.fontSizeMin = Mathf.Max(12f, buttonHeight * 0.26f);
                label.fontSizeMax = Mathf.Max(label.fontSizeMin, buttonHeight * 0.5f);
                label.alignment = TextAlignmentOptions.Center;
            }
        }
    }

    private void NormalizeChildren(RectTransform parent, Vector2 rootSize)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            RectTransform child = parent.GetChild(i) as RectTransform;
            if (child == null)
            {
                continue;
            }

            NormalizePhoneScreen(child, rootSize);
            NormalizeFullScreenContainer(child, rootSize);
            NormalizeImage(child);
            NormalizeChildren(child, rootSize);
        }
    }

    private static void NormalizePhoneScreen(RectTransform rect, Vector2 rootSize)
    {
        if (!LooksLikePhoneScreen(rect) || LooksLikePhoneSceneRect(rect) || rootSize.x <= 1f || rootSize.y <= 1f)
        {
            return;
        }

        int id = rect.GetInstanceID();
        if (!BasePhoneScreenSizes.TryGetValue(id, out Vector2 baseSize))
        {
            baseSize = rect.rect.size;
            if (baseSize.x <= 1f || baseSize.y <= 1f)
            {
                baseSize = new Vector2(310f, 665f);
            }

            BasePhoneScreenSizes[id] = baseSize;
        }

        if (baseSize.x <= 1f || baseSize.y <= 1f)
        {
            baseSize = new Vector2(310f, 665f);
        }

        float maxWidth = rootSize.x * 0.94f;
        float maxHeight = rootSize.y * 0.94f;
        float scale = Mathf.Min(maxWidth / baseSize.x, maxHeight / baseSize.y);
        scale = Mathf.Max(0.01f, scale);

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = baseSize;
        rect.localScale = new Vector3(scale, scale, 1f);
    }

    private static bool LooksLikePhoneScreen(RectTransform rect)
    {
        string lowerName = rect.name.ToLowerInvariant();
        return lowerName == "screen" ||
               lowerName == "homescreen" ||
               lowerName == "tarotscreen" ||
               lowerName == "camerascanscreen" ||
               lowerName == "inputcode" ||
               lowerName == "successscreen" ||
               lowerName == "errorscreen";
    }

    private static bool LooksPhoneSized(RectTransform rect)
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

    private readonly struct PhoneBaseTransform
    {
        public readonly Vector2 Size;
        public readonly Vector2 AnchoredPosition;

        public PhoneBaseTransform(Vector2 size, Vector2 anchoredPosition)
        {
            Size = size;
            AnchoredPosition = anchoredPosition;
        }
    }

    private static RectTransform FindDirectOrNestedChild(RectTransform root, string childName)
    {
        for (int i = 0; i < root.childCount; i++)
        {
            RectTransform child = root.GetChild(i) as RectTransform;
            if (child == null)
            {
                continue;
            }

            if (child.name == childName)
            {
                return child;
            }

            RectTransform nested = FindDirectOrNestedChild(child, childName);
            if (nested != null)
            {
                return nested;
            }
        }

        return null;
    }

    private void NormalizeFullScreenContainer(RectTransform rect, Vector2 rootSize)
    {
        // Text can stretch within a panel while keeping its own padding.
        if (rootSize.x <= 1f || rootSize.y <= 1f || rect.GetComponent<TMP_Text>() != null)
        {
            return;
        }

        if (!LooksLikeScreenContainer(rect, rootSize))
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

    private static bool LooksLikeScreenContainer(RectTransform rect, Vector2 rootSize)
    {
        string lowerName = rect.name.ToLowerInvariant();
        bool overlayName =
            lowerName.Contains("root") ||
            lowerName.Contains("menu") ||
            lowerName.Contains("overlay");

        bool alreadyStretch =
            rect.anchorMin == Vector2.zero &&
            rect.anchorMax == Vector2.one;

        Vector2 size = rect.rect.size;
        bool nearReferenceFullscreen =
            (size.x >= 1000f && size.y >= 1000f) ||
            (size.x >= rootSize.x * 0.8f && size.y >= rootSize.y * 0.8f);

        return alreadyStretch || (overlayName && nearReferenceFullscreen);
    }

    private static void NormalizeImage(RectTransform rect)
    {
        Image image = rect.GetComponent<Image>();
        if (image == null || image.sprite == null)
        {
            return;
        }

        if (ShouldPreserveImageAspect(rect, image))
        {
            image.preserveAspect = true;
        }
    }

    private static bool ShouldPreserveImageAspect(RectTransform rect, Image image)
    {
        if (image.type != Image.Type.Simple)
        {
            return false;
        }

        if (rect.GetComponent<Selectable>() != null)
        {
            return false;
        }

        string lowerName = rect.name.ToLowerInvariant();
        if (lowerName.Contains("panel") ||
            lowerName.Contains("box") ||
            lowerName.Contains("button") ||
            lowerName.Contains("background") ||
            lowerName.Contains("backdrop"))
        {
            return false;
        }

        return true;
    }

    private Vector2 GetRootSize()
    {
        if (_root == null)
        {
            return Vector2.zero;
        }

        Vector2 size = _root.rect.size;
        if (size.x <= 1f || size.y <= 1f)
        {
            return new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
        }

        return size;
    }
}
