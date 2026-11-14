using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Создаёт читаемые панели с прокруткой для журнала и настроек чтения.</summary>
public sealed class GameOverlayUI : MonoBehaviour
{
    public RectTransform Content { get; private set; }
    public ScrollRect Scroll { get; private set; }
    public float UnitScale { get; private set; } = 1.5f;

    private RectTransform _safeArea;
    private RectTransform _column;
    private RectTransform _header;
    private RectTransform _scrollRect;
    private TMP_Text _title;
    private TMP_Text _closeLabel;
    private TMP_FontAsset _font;
    private Vector2 _lastSize;
    private float _lastTextScale = -1f;
    private Action _onClose;
    private readonly List<TMP_Text> _labels = new List<TMP_Text>();
    private readonly List<float> _fontSizes = new List<float>();
    private readonly List<VerticalLayoutGroup> _cardLayouts = new List<VerticalLayoutGroup>();
    private readonly List<LayoutElement> _buttonLayouts = new List<LayoutElement>();
    private VerticalLayoutGroup _contentLayout;

    public static string Localize(string ru, string en, string de)
    {
        return GameLocalization.IsEnglish ? en : GameLocalization.IsGerman ? de : ru;
    }

    public static GameOverlayUI CreatePanel(Transform parent, string name, string title, Action onClose)
    {
        GameObject root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        if (parent != null && parent.gameObject.scene.IsValid())
        {
            SceneManager.MoveGameObjectToScene(root, parent.gameObject.scene);
        }

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 12000;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        GameOverlayUI panel = root.AddComponent<GameOverlayUI>();
        panel._onClose = onClose;
        if (parent != null)
        {
            ScriptReader reader = parent.GetComponentInParent<ScriptReader>();
            if (reader != null && reader.dialogueBox != null) panel._font = reader.dialogueBox.font;
            Transform fontRoot = parent;
            Canvas sourceCanvas = parent.GetComponentInParent<Canvas>();
            if (sourceCanvas != null) fontRoot = sourceCanvas.transform;
            if (panel._font == null)
            {
                foreach (TMP_Text label in fontRoot.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (label != null && label.font != null)
                    {
                        panel._font = label.font;
                        break;
                    }
                }
            }
        }
        panel.Build(title);
        return panel;
    }

    private void Build(string title)
    {
        RectTransform dimmer = CreateRect("Backdrop", transform, new Color(0.015f, 0.022f, 0.045f, 1f), true);
        Stretch(dimmer);
        _safeArea = CreateRect("SafeArea", transform);
        Stretch(_safeArea);
        _safeArea.gameObject.AddComponent<SafeAreaFitter>();
        _column = CreateRect("ReadingColumn", _safeArea);
        _column.anchorMin = new Vector2(0.5f, 0f);
        _column.anchorMax = new Vector2(0.5f, 1f);

        _header = CreateRect("Header", _column);
        _header.anchorMin = new Vector2(0f, 1f);
        _header.anchorMax = Vector2.one;
        _header.pivot = new Vector2(0.5f, 1f);

        _title = CreateLabel("Title", _header, title, 36f, true);
        _title.color = new Color(0.94f, 0.77f, 0.46f, 1f);
        _title.enableAutoSizing = true;
        _title.textWrappingMode = TextWrappingModes.NoWrap;
        _title.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform titleRect = _title.rectTransform;
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;

        RectTransform closeRect = CreateRect("Close", _header, new Color(0.23f, 0.13f, 0.36f, 1f), true);
        closeRect.anchorMin = new Vector2(1f, 0f);
        closeRect.anchorMax = Vector2.one;
        closeRect.pivot = new Vector2(1f, 0.5f);
        Button close = closeRect.gameObject.AddComponent<Button>();
        close.targetGraphic = closeRect.GetComponent<Image>();
        close.onClick.AddListener(RequestClose);
        _closeLabel = CreateLabel("Label", closeRect, Localize("Закрыть", "Close", "Schließen"), 24f, false);
        Stretch(_closeLabel.rectTransform);
        _closeLabel.alignment = TextAlignmentOptions.Center;
        _closeLabel.enableAutoSizing = true;
        _closeLabel.fontSizeMin = 18f;

        _scrollRect = CreateRect("Scroll", _column);
        Stretch(_scrollRect);
        Scroll = _scrollRect.gameObject.AddComponent<ScrollRect>();
        Scroll.horizontal = false;
        Scroll.vertical = true;
        Scroll.movementType = ScrollRect.MovementType.Clamped;
        Scroll.inertia = true;
        Scroll.decelerationRate = 0.12f;
        Scroll.scrollSensitivity = 52f;

        RectTransform viewport = CreateRect("Viewport", _scrollRect, new Color(0f, 0f, 0f, 0f), true);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        Scroll.viewport = viewport;
        Content = CreateRect("Content", viewport);
        Content.anchorMin = new Vector2(0f, 1f);
        Content.anchorMax = Vector2.one;
        Content.pivot = new Vector2(0.5f, 1f);
        Content.sizeDelta = Vector2.zero;
        _contentLayout = Content.gameObject.AddComponent<VerticalLayoutGroup>();
        _contentLayout.childAlignment = TextAnchor.UpperLeft;
        _contentLayout.childControlWidth = true;
        _contentLayout.childControlHeight = true;
        _contentLayout.childForceExpandWidth = true;
        _contentLayout.childForceExpandHeight = false;
        ContentSizeFitter fitter = Content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        Scroll.content = Content;
        GameLocalization.LanguageChanged += HandleLanguageChanged;
        Canvas.ForceUpdateCanvases();
        ApplyLayout();
    }

    public void SetTitle(string title)
    {
        if (_title != null) _title.text = title;
    }

    public TMP_Text AddParagraph(string text, bool heading = false)
    {
        return CreateLabel(heading ? "Heading" : "Paragraph", Content, text, heading ? 32f : 28f, heading);
    }

    public RectTransform AddCard(string title, string body)
    {
        RectTransform card = CreateRect("Entry", Content, new Color(0.105f, 0.10f, 0.21f, 1f), true);
        VerticalLayoutGroup layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        _cardLayouts.Add(layout);
        CreateLabel("Title", card, title, 31f, true).color = new Color(0.95f, 0.82f, 0.51f, 1f);
        CreateLabel("Body", card, body, 28f, false);
        StyleCard(layout);
        return card;
    }

    public Button AddButton(string text, Action action)
    {
        RectTransform rect = CreateRect("Action", Content, new Color(0.30f, 0.16f, 0.44f, 1f), true);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        if (action != null) button.onClick.AddListener(() => action());
        LayoutElement layout = rect.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = layout.preferredHeight = 70f * UnitScale * Mathf.Max(1f, ReadingPreferences.TextScale);
        _buttonLayouts.Add(layout);
        TMP_Text label = CreateLabel("Label", rect, text, 28f, false);
        Stretch(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(16f * UnitScale, 8f * UnitScale);
        label.rectTransform.offsetMax = -label.rectTransform.offsetMin;
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 18f * UnitScale;
        return button;
    }

    public void ClearContent()
    {
        if (Content == null) return;
        for (int i = Content.childCount - 1; i >= 0; i--)
        {
            GameObject child = Content.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
        _cardLayouts.Clear();
        _buttonLayouts.Clear();
        for (int i = _labels.Count - 1; i >= 0; i--)
        {
            if (_labels[i] == null || _labels[i].transform.IsChildOf(Content))
            {
                _labels.RemoveAt(i);
                _fontSizes.RemoveAt(i);
            }
        }
    }

    public void Dispose()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void RequestClose()
    {
        if (_onClose != null) _onClose();
        else Dispose();
    }

    private void Update()
    {
        if (_safeArea == null) return;
        if (_lastSize != _safeArea.rect.size || !Mathf.Approximately(_lastTextScale, ReadingPreferences.TextScale))
        {
            ApplyLayout();
        }
    }

    private void ApplyLayout()
    {
        _lastSize = _safeArea.rect.size;
        _lastTextScale = ReadingPreferences.TextScale;
        UnitScale = Mathf.Max(0.5f, Mathf.Min(_lastSize.x, _lastSize.y) / 720f);
        float columnWidth = Mathf.Min(_lastSize.x * 0.92f, 1100f * UnitScale);
        _column.sizeDelta = new Vector2(columnWidth, 0f);
        _column.anchoredPosition = Vector2.zero;
        float headerHeight = 80f * UnitScale * Mathf.Max(1f, _lastTextScale);
        _header.sizeDelta = new Vector2(0f, headerHeight);
        _header.anchoredPosition = new Vector2(0f, -16f * UnitScale);
        _title.rectTransform.offsetMin = Vector2.zero;
        _title.rectTransform.offsetMax = new Vector2(-155f * UnitScale, 0f);
        RectTransform close = _closeLabel.transform.parent as RectTransform;
        close.sizeDelta = new Vector2(144f * UnitScale, 0f);
        close.anchoredPosition = Vector2.zero;
        _scrollRect.offsetMin = new Vector2(0f, 20f * UnitScale);
        _scrollRect.offsetMax = new Vector2(0f, -(headerHeight + 34f * UnitScale));
        Scroll.scrollSensitivity = 52f * UnitScale;
        _contentLayout.spacing = 18f * UnitScale;
        _contentLayout.padding = new RectOffset(0, 0, 0, Mathf.RoundToInt(24f * UnitScale));
        for (int i = 0; i < _labels.Count; i++)
        {
            if (_labels[i] == null) continue;
            _labels[i].fontSize = _fontSizes[i] * UnitScale * _lastTextScale;
            _labels[i].fontSizeMax = _labels[i].fontSize;
        }
        foreach (VerticalLayoutGroup layout in _cardLayouts) if (layout != null) StyleCard(layout);
        _title.fontSizeMin = 20f * UnitScale;
        _closeLabel.fontSizeMin = 18f * UnitScale;
        foreach (LayoutElement layout in _buttonLayouts)
        {
            if (layout != null) layout.minHeight = layout.preferredHeight = 70f * UnitScale * Mathf.Max(1f, _lastTextScale);
        }
        LayoutRebuilder.MarkLayoutForRebuild(Content);
    }

    private void StyleCard(VerticalLayoutGroup layout)
    {
        int padding = Mathf.RoundToInt(20f * UnitScale);
        layout.padding = new RectOffset(padding, padding, padding, padding);
        layout.spacing = 10f * UnitScale;
    }

    private TMP_Text CreateLabel(string name, Transform parent, string text, float baseSize, bool bold)
    {
        GameObject labelObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(parent, false);
        TMP_Text label = labelObject.GetComponent<TMP_Text>();
        if (_font != null) label.font = _font;
        label.text = text;
        label.richText = false;
        label.color = new Color(0.91f, 0.93f, 0.97f, 1f);
        label.fontSize = baseSize * UnitScale * ReadingPreferences.TextScale;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.alignment = TextAlignmentOptions.TopLeft;
        label.raycastTarget = false;
        label.overflowMode = TextOverflowModes.Overflow;
        _labels.Add(label);
        _fontSizes.Add(baseSize);
        return label;
    }

    private static RectTransform CreateRect(string name, Transform parent, Color? color = null, bool raycast = false)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        if (color.HasValue)
        {
            Image image = obj.AddComponent<Image>();
            image.color = color.Value;
            if (name != "Backdrop" && color.Value.a > 0.01f)
            {
                image.sprite = ResponsiveSettingsMenuLayout.GetPanelBackgroundSprite();
                image.type = Image.Type.Sliced;
            }
            image.raycastTarget = raycast;
        }
        return obj.GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void HandleLanguageChanged()
    {
        if (_closeLabel != null) _closeLabel.text = Localize("Закрыть", "Close", "Schließen");
    }

    private void OnDestroy()
    {
        GameLocalization.LanguageChanged -= HandleLanguageChanged;
    }
}
