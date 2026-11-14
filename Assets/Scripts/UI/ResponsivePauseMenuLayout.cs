using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
/// <summary>
/// Адаптирует расположение и размеры элементов меню паузы под текущий экран.
/// </summary>
public class ResponsivePauseMenuLayout : MonoBehaviour
{
    [SerializeField] private float panelWidthRatio = 0.78f;
    [SerializeField] private float panelHeightRatio = 0.5f;
    [SerializeField] private float panelTopOffsetRatio = 0.02f;

    private RectTransform _root;
    private Vector2 _lastSize;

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
        Vector2 size = GetRootSize();
        if (size == _lastSize)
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

        Vector2 rootSize = GetRootSize();
        if (_root == null || rootSize.x <= 1f || rootSize.y <= 1f)
        {
            return;
        }

        _lastSize = rootSize;

        RectTransform panel = FindDescendant(_root, "PauseMenu");
        RectTransform buttonContainer = FindDescendant(_root, "ButtonContainer");
        RectTransform resume = FindDescendant(_root, "Resume");
        RectTransform save = FindDescendant(_root, "Save");
        RectTransform load = FindDescendant(_root, "Load");
        RectTransform settings = FindDescendant(_root, "Setings") ?? FindDescendant(_root, "Settings");
        RectTransform mainMenu = FindDescendant(_root, "BackMenu");

        List<RectTransform> buttons = new List<RectTransform>();
        AddIfFound(buttons, resume);
        AddIfFound(buttons, save);
        AddIfFound(buttons, load);
        AddIfFound(buttons, settings);
        AddIfFound(buttons, mainMenu);

        float panelWidth = Mathf.Clamp(rootSize.x * panelWidthRatio, 260f, 640f);
        float panelHeight = Mathf.Clamp(rootSize.y * panelHeightRatio, 360f, 740f);
        float panelY = rootSize.y * panelTopOffsetRatio;
        float innerWidth = panelWidth * 0.74f;
        float titleHeight = Mathf.Clamp(panelHeight * 0.12f, 42f, 74f);
        float buttonHeight = Mathf.Clamp(panelHeight * 0.13f, 52f, 86f);
        float gap = Mathf.Clamp(panelHeight * 0.055f, 16f, 32f);

        if (panel != null)
        {
            Place(panel, new Vector2(panelWidth, panelHeight), new Vector2(0f, panelY), new Vector2(0.5f, 0.5f));
            panel.SetAsFirstSibling();
        }

        TMP_Text title = FindTitleText(panel);
        if (title != null)
        {
            RectTransform titleRect = title.rectTransform;
            titleRect.SetParent(panel != null ? panel : _root, false);
            Place(titleRect, new Vector2(innerWidth, titleHeight), new Vector2(0f, (panelHeight * 0.5f) - titleHeight), new Vector2(0.5f, 0.5f));
            ConfigureLabel(title, titleHeight, true);
        }

        RectTransform container = buttonContainer != null ? buttonContainer : _root;
        if (buttonContainer != null)
        {
            buttonContainer.SetParent(panel != null ? panel : _root, false);
            buttonContainer.anchorMin = new Vector2(0.5f, 0.5f);
            buttonContainer.anchorMax = new Vector2(0.5f, 0.5f);
            buttonContainer.pivot = new Vector2(0.5f, 0.5f);
            buttonContainer.anchoredPosition = new Vector2(0f, -titleHeight * 0.35f);
            buttonContainer.sizeDelta = new Vector2(innerWidth, panelHeight - (titleHeight * 1.8f));
            buttonContainer.localScale = Vector3.one;
        }

        float totalButtonsHeight = buttons.Count * buttonHeight + Mathf.Max(0, buttons.Count - 1) * gap;
        float startY = (totalButtonsHeight * 0.5f) - (buttonHeight * 0.5f);
        for (int i = 0; i < buttons.Count; i++)
        {
            RectTransform button = buttons[i];
            button.SetParent(container, false);
            Place(button, new Vector2(innerWidth, buttonHeight), new Vector2(0f, startY - i * (buttonHeight + gap)), new Vector2(0.5f, 0.5f));
            ConfigureButton(button, buttonHeight);
        }
    }

    private static void ConfigureButton(RectTransform button, float buttonHeight)
    {
        button.localScale = Vector3.one;
        Image image = button.GetComponent<Image>();
        if (image != null)
        {
            image.preserveAspect = false;
        }

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label == null)
        {
            return;
        }

        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(24f, 4f);
        labelRect.offsetMax = new Vector2(-56f, -4f);
        labelRect.localScale = Vector3.one;
        ConfigureLabel(label, buttonHeight, false);
    }

    private static void ConfigureLabel(TMP_Text label, float height, bool title)
    {
        label.enableAutoSizing = true;
        label.fontSizeMin = title ? 18f : 14f;
        label.fontSizeMax = Mathf.Max(label.fontSizeMin, height * (title ? 0.58f : 0.44f));
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.margin = Vector4.zero;
    }

    private static TMP_Text FindTitleText(RectTransform panel)
    {
        if (panel == null)
        {
            return null;
        }

        TMP_Text[] labels = panel.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text label in labels)
        {
            string text = label.text != null ? label.text.Trim().ToLowerInvariant() : string.Empty;
            if (text.Contains("пауза"))
            {
                return label;
            }
        }

        return labels.Length > 0 ? labels[0] : null;
    }

    private static void Place(RectTransform rect, Vector2 size, Vector2 position, Vector2 pivot)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    private static void AddIfFound(List<RectTransform> list, RectTransform rect)
    {
        if (rect != null && !list.Contains(rect))
        {
            list.Add(rect);
        }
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

    private Vector2 GetRootSize()
    {
        if (_root == null)
        {
            _root = transform as RectTransform;
        }

        if (_root == null)
        {
            return Vector2.zero;
        }

        Vector2 size = _root.rect.size;
        if (size.x <= 1f || size.y <= 1f)
        {
            return new Vector2(Mathf.Max(1f, Screen.width), Mathf.Max(1f, Screen.height));
        }

        return size;
    }
}
