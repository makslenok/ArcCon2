using UnityEngine;
using UnityEngine.UI;
using TMPro;

[DisallowMultipleComponent]
public class ResponsiveStoryUILayout : MonoBehaviour
{
    [Header("Device")]
    [SerializeField] private float tabletMinDiagonalInches = 7f;
    [SerializeField] private int tabletFallbackMinShortSidePixels = 1200;

    [Header("Character")]
    [SerializeField, Range(0.1f, 1f)] private float phoneCharacterMaxWidth = 0.56f;
    [SerializeField, Range(0.1f, 1f)] private float phoneCharacterMaxHeight = 0.9f;
    [SerializeField, Range(0.1f, 1f)] private float tabletCharacterMaxWidth = 0.48f;
    [SerializeField, Range(0.1f, 1f)] private float tabletCharacterMaxHeight = 0.88f;
    [SerializeField, Range(0f, 0.7f)] private float phoneCharacterRightInset = 0.24f;
    [SerializeField, Range(0f, 0.7f)] private float tabletCharacterRightInset = 0.22f;
    [SerializeField, Range(-0.3f, 0.3f)] private float characterBottomOffset = -0.12f;

    [Header("Dialogue")]
    [SerializeField] private float phoneHorizontalPadding = 76f;
    [SerializeField] private float tabletHorizontalPadding = 112f;
    [SerializeField] private float phoneDialogueMaxWidth = 930f;
    [SerializeField] private float tabletDialogueMaxWidth = 1260f;

    [Header("Name Box")]
    private const float NameBoxGap = -40f;
    private const float NameBoxScale = 1.3333334f;

    [Header("Choices")]
    [SerializeField] private float phoneChoiceGap = 2f;
    [SerializeField] private float tabletChoiceGap = 2f;
    [SerializeField] private float choiceRightEdgeOffset = -5f;
    [SerializeField] private float choiceButtonSpacing = 6f;
    [SerializeField] private float choiceTextHorizontalPadding = 36f;
    [SerializeField] private float choiceTextVerticalPadding = 10f;
    [SerializeField, Range(0f, 0.4f)] private float choiceTextRightReservedRatio = 0.15f;

    private RectTransform _safeAreaRoot;
    private RectTransform _dialogueChoiceGroup;
    private static TMP_FontAsset _choiceFontAsset;
    private static TMP_FontAsset _nameFontAsset;
    private Rect _lastSafeArea;
    private Vector2Int _lastScreenSize;

    private void OnEnable()
    {
        Apply();
    }

    private void LateUpdate()
    {
        Rect safeArea = Screen.safeArea;
        Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
        if (safeArea == _lastSafeArea && screenSize == _lastScreenSize)
        {
            return;
        }

        Apply();
    }

    public void Apply()
    {
        _lastSafeArea = Screen.safeArea;
        _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

        RectTransform root = ResolveLayoutRoot();
        if (root == null)
        {
            return;
        }

        bool tablet = IsTabletScreen();
        Vector2 area = root.rect.size;
        if (area.x <= 0f || area.y <= 0f)
        {
            area = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
        }

        ScriptReader reader = GetComponent<ScriptReader>();
        if (reader == null)
        {
            return;
        }

        ConfigureCharacter(reader.character, area, tablet);
        ConfigureDialogueChoiceGroup(reader, root, area, tablet);
    }

    private RectTransform ResolveLayoutRoot()
    {
        if (_safeAreaRoot != null)
        {
            return _safeAreaRoot;
        }

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            return null;
        }

        Transform safeArea = canvas.transform.Find("SafeAreaRoot");
        _safeAreaRoot = safeArea as RectTransform;
        return _safeAreaRoot != null ? _safeAreaRoot : canvas.transform as RectTransform;
    }

    private void ConfigureCharacter(Image character, Vector2 area, bool tablet)
    {
        if (character == null)
        {
            return;
        }

        RectTransform rect = character.rectTransform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        character.preserveAspect = true;

        float maxWidth = area.x * (tablet ? tabletCharacterMaxWidth : phoneCharacterMaxWidth);
        float maxHeight = area.y * (tablet ? tabletCharacterMaxHeight : phoneCharacterMaxHeight);
        float rightInset = area.x * (tablet ? tabletCharacterRightInset : phoneCharacterRightInset);
        float bottom = area.y * characterBottomOffset;
        Vector2 size = FitImageSize(character.sprite, maxWidth, maxHeight);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(-rightInset, bottom);
        rect.localScale = Vector3.one;
    }

    private void ConfigureDialogueChoiceGroup(ScriptReader reader, RectTransform root, Vector2 area, bool tablet)
    {
        RectTransform dialogueRoot = GetRect(reader, "dialogueTextBoxRoot");
        RectTransform nameRoot = GetRect(reader, "nameBoxRoot");
        RectTransform choiceRoot = reader.choicePanel != null
            ? reader.choicePanel.transform as RectTransform
            : null;

        if (dialogueRoot == null)
        {
            return;
        }

        RectTransform group = EnsureDialogueChoiceGroup(root, dialogueRoot, nameRoot, choiceRoot);

        float padding = tablet ? tabletHorizontalPadding : phoneHorizontalPadding;
        float maxWidth = tablet ? tabletDialogueMaxWidth : phoneDialogueMaxWidth;
        float dialogueWidth = Mathf.Min(maxWidth, Mathf.Max(1f, area.x - (padding * 2f)));
        float choiceGap = tablet ? tabletChoiceGap : phoneChoiceGap;
        choiceGap = Mathf.Min(12f, Mathf.Max(0f, choiceGap));
        float choiceWidth = dialogueWidth * 0.75f;

        bool showChoices = choiceRoot != null && reader.choicePanel.activeSelf;
        float dialogueHeight = Mathf.Max(1f, dialogueRoot.rect.height);
        float choiceHeight = showChoices ? ConfigureChoiceButtons(reader, choiceRoot, choiceWidth, tablet) : 0f;
        float groupHeight = Mathf.Max(dialogueHeight, (dialogueHeight * 0.5f) + (showChoices ? choiceGap + choiceHeight : 0f));

        group.anchorMin = new Vector2(0.5f, 0.5f);
        group.anchorMax = new Vector2(0.5f, 0.5f);
        group.pivot = new Vector2(0.5f, 0.5f);
        group.anchoredPosition = Vector2.zero;
        group.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, dialogueWidth);
        group.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, groupHeight);
        group.localScale = Vector3.one;

        dialogueRoot.anchorMin = new Vector2(0.5f, 0.5f);
        dialogueRoot.anchorMax = new Vector2(0.5f, 0.5f);
        dialogueRoot.pivot = new Vector2(0.5f, 0.5f);
        dialogueRoot.anchoredPosition = Vector2.zero;
        dialogueRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, dialogueWidth);
        dialogueRoot.localScale = Vector3.one;

        if (choiceRoot != null)
        {
            choiceRoot.anchorMin = new Vector2(0.5f, 0.5f);
            choiceRoot.anchorMax = new Vector2(0.5f, 0.5f);
            choiceRoot.pivot = new Vector2(1f, 1f);
            choiceRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, choiceWidth);
            choiceRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, choiceHeight);

            float dialogueRight = dialogueRoot.anchoredPosition.x + (dialogueRoot.rect.width * 0.5f);
            float dialogueBottom = dialogueRoot.anchoredPosition.y - (dialogueHeight * 0.5f);
            choiceRoot.anchoredPosition = new Vector2(dialogueRight + choiceRightEdgeOffset, dialogueBottom - choiceGap);
            choiceRoot.localScale = Vector3.one;
        }

        ConfigureNameBox(nameRoot, dialogueRoot);
    }

    private float ConfigureChoiceButtons(ScriptReader reader, RectTransform choiceRoot, float choiceWidth, bool tablet)
    {
        if (choiceRoot == null)
        {
            return 0f;
        }

        Button[] buttons = { reader.choiceButton1, reader.choiceButton2, reader.choiceButton3 };
        float buttonHeight = CalculateChoiceButtonHeight(buttons, choiceWidth);
        int visibleCount = 0;

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null || !button.gameObject.activeSelf)
            {
                continue;
            }

            RectTransform buttonRect = button.transform as RectTransform;
            if (buttonRect == null)
            {
                continue;
            }

            buttonRect.SetParent(choiceRoot, false);
            buttonRect.anchorMin = new Vector2(1f, 1f);
            buttonRect.anchorMax = new Vector2(1f, 1f);
            buttonRect.pivot = new Vector2(1f, 1f);
            buttonRect.anchoredPosition = new Vector2(0f, -visibleCount * (buttonHeight + choiceButtonSpacing));
            buttonRect.sizeDelta = new Vector2(choiceWidth, buttonHeight);
            buttonRect.localScale = Vector3.one;

            ConfigureChoiceButtonText(button, choiceWidth, buttonHeight);
            visibleCount++;
        }

        if (visibleCount == 0)
        {
            return 0f;
        }

        return (visibleCount * buttonHeight) + ((visibleCount - 1) * choiceButtonSpacing);
    }

    private void ConfigureChoiceButtonText(Button button, float buttonWidth, float buttonHeight)
    {
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label == null)
        {
            return;
        }

        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.pivot = new Vector2(0.5f, 0.5f);
        float rightReservedWidth = buttonWidth * choiceTextRightReservedRatio;
        labelRect.offsetMin = new Vector2(choiceTextHorizontalPadding, choiceTextVerticalPadding);
        labelRect.offsetMax = new Vector2(-rightReservedWidth, -choiceTextVerticalPadding);
        labelRect.localScale = Vector3.one;

        label.enableAutoSizing = true;
        label.fontSizeMin = Mathf.Max(12f, buttonHeight * 0.22f);
        label.fontSizeMax = Mathf.Max(label.fontSizeMin, (buttonHeight * 0.42f) - 19f);
        label.font = ResolveChoiceFontAsset(label.font);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
    }

    private static TMP_FontAsset ResolveChoiceFontAsset(TMP_FontAsset fallback)
    {
        if (_choiceFontAsset != null)
        {
            return _choiceFontAsset;
        }

        _choiceFontAsset = Resources.Load<TMP_FontAsset>("Fonts & Materials/Comorant/Montserrat-Regular SDF");
        return _choiceFontAsset != null ? _choiceFontAsset : fallback;
    }

    private static float CalculateChoiceButtonHeight(Button[] buttons, float choiceWidth)
    {
        foreach (Button button in buttons)
        {
            if (button == null)
            {
                continue;
            }

            Image image = button.targetGraphic as Image;
            if (image != null && image.sprite != null && image.sprite.rect.width > 0f)
            {
                return choiceWidth * (image.sprite.rect.height / image.sprite.rect.width);
            }

            RectTransform rect = button.transform as RectTransform;
            if (rect != null && rect.rect.height > 1f)
            {
                return rect.rect.height;
            }
        }

        return 96f;
    }

    private RectTransform EnsureDialogueChoiceGroup(
        RectTransform root,
        RectTransform dialogueRoot,
        RectTransform nameRoot,
        RectTransform choiceRoot)
    {
        if (_dialogueChoiceGroup == null)
        {
            Transform existing = root.Find("DialogueChoiceGroup");
            if (existing != null)
            {
                _dialogueChoiceGroup = existing as RectTransform;
            }
        }

        if (_dialogueChoiceGroup == null)
        {
            GameObject groupObject = new GameObject("DialogueChoiceGroup", typeof(RectTransform));
            _dialogueChoiceGroup = groupObject.GetComponent<RectTransform>();
            _dialogueChoiceGroup.SetParent(root, false);
        }

        MoveUnderGroup(dialogueRoot);
        MoveUnderGroup(nameRoot);
        MoveUnderGroup(choiceRoot);
        _dialogueChoiceGroup.SetAsLastSibling();
        return _dialogueChoiceGroup;
    }

    private void MoveUnderGroup(RectTransform child)
    {
        if (child == null || child.parent == _dialogueChoiceGroup)
        {
            return;
        }

        child.SetParent(_dialogueChoiceGroup, false);
    }

    private void ConfigureNameBox(RectTransform nameRoot, RectTransform dialogueRoot)
    {
        if (nameRoot == null || dialogueRoot == null)
        {
            return;
        }

        nameRoot.anchorMin = new Vector2(0.5f, 0.5f);
        nameRoot.anchorMax = new Vector2(0.5f, 0.5f);
        nameRoot.pivot = new Vector2(1f, 0f);
        nameRoot.localScale = Vector3.one * NameBoxScale;
        TMP_Text nameLabel = nameRoot.GetComponentInChildren<TMP_Text>(true);
        if (nameLabel != null)
        {
            nameLabel.font = ResolveNameFontAsset(nameLabel.font);
        }

        float dialogueRight = dialogueRoot.anchoredPosition.x + (dialogueRoot.rect.width * 0.5f);
        float dialogueTop = dialogueRoot.anchoredPosition.y + (dialogueRoot.rect.height * 0.5f);
        nameRoot.anchoredPosition = new Vector2(dialogueRight, dialogueTop + NameBoxGap);
    }

    private static TMP_FontAsset ResolveNameFontAsset(TMP_FontAsset fallback)
    {
        if (_nameFontAsset != null)
        {
            return _nameFontAsset;
        }

        Font sourceFont = Resources.Load<Font>("Fonts & Materials/Comorant/CormorantSC-Regular");
        if (sourceFont == null)
        {
            return fallback;
        }

        _nameFontAsset = TMP_FontAsset.CreateFontAsset(sourceFont);
        _nameFontAsset.name = "CormorantSC-Regular Runtime SDF";
        _nameFontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        return _nameFontAsset;
    }

    private static void ConfigureBottomCenter(RectTransform rect, float width, float bottomOffset)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, bottomOffset);
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        rect.localScale = Vector3.one;
    }

    private static RectTransform GetRect(ScriptReader reader, string fieldName)
    {
        System.Reflection.FieldInfo field = typeof(ScriptReader).GetField(
            fieldName,
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        GameObject value = field?.GetValue(reader) as GameObject;
        return value != null ? value.transform as RectTransform : null;
    }

    private static Vector2 FitImageSize(Sprite sprite, float maxWidth, float maxHeight)
    {
        if (sprite == null || sprite.rect.height <= 0f)
        {
            return new Vector2(maxWidth, maxHeight);
        }

        float aspect = sprite.rect.width / sprite.rect.height;
        float width = maxWidth;
        float height = width / aspect;

        if (height > maxHeight)
        {
            height = maxHeight;
            width = height * aspect;
        }

        return new Vector2(width, height);
    }

    private bool IsTabletScreen()
    {
        int width = Mathf.Max(1, Screen.width);
        int height = Mathf.Max(1, Screen.height);
        float dpi = Screen.dpi;

        if (dpi > 0f)
        {
            float diagonalPixels = Mathf.Sqrt((width * width) + (height * height));
            return diagonalPixels / dpi >= tabletMinDiagonalInches;
        }

        return Mathf.Min(width, height) >= tabletFallbackMinShortSidePixels;
    }
}
