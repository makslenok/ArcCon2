using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
/// <summary>
/// Раскладывает элементы визуальной новеллы: персонажа, диалоговое окно, имя и варианты выбора.
/// </summary>
public class ResponsiveStoryUILayout : MonoBehaviour
{
    [Header("Device")]
    [SerializeField] private float tabletMinDiagonalInches = 7f;
    [SerializeField] private int tabletFallbackMinShortSidePixels = 1200;

    [Header("Character")]
    [SerializeField, Range(0.1f, 1f)] private float phoneCharacterMaxWidth = 0.92f;
    [SerializeField, Range(0.5f, 2f)] private float phoneCharacterMaxHeight = 1.35f;
    [SerializeField, Range(0.1f, 1f)] private float tabletCharacterMaxWidth = 0.92f;
    [SerializeField, Range(0.5f, 2f)] private float tabletCharacterMaxHeight = 1.35f;
    [SerializeField, Range(0f, 1f)] private float phoneCharacterCenterX = 0.66f;
    [SerializeField, Range(0f, 1f)] private float tabletCharacterCenterX = 0.7f;
    [SerializeField, Range(0.1f, 1f)] private float landscapeCharacterMaxWidth = 0.62f;
    [SerializeField, Range(0.5f, 2f)] private float landscapeCharacterMaxHeight = 1.7f;
    [SerializeField, Range(0f, 1f)] private float landscapeCharacterCenterX = 0.72f;
    [SerializeField, Range(0.6f, 1f)] private float portraitCharacterTop = 0.91f;
    [SerializeField, Range(0.6f, 1f)] private float landscapeCharacterTop = 0.87f;

    private RectTransform _safeAreaRoot;
    private Rect _lastSafeArea;
    private Vector2Int _lastScreenSize;
    private Vector2 _lastLayoutSize;

    private void OnEnable()
    {
        Apply();
    }

    private void LateUpdate()
    {
        Rect safeArea = Screen.safeArea;
        Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
        RectTransform root = ResolveLayoutRoot();
        Vector2 layoutSize = root != null ? root.rect.size : Vector2.zero;
        if (safeArea == _lastSafeArea && screenSize == _lastScreenSize && layoutSize == _lastLayoutSize)
        {
            return;
        }

        Apply();
    }

    public void Apply()
    {
        _lastSafeArea = Screen.safeArea;
        _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

        ScriptReader reader = GetComponent<ScriptReader>();
        if (reader == null) return;
        RectTransform root = reader.character != null ? reader.character.rectTransform.parent as RectTransform : ResolveLayoutRoot();
        if (root == null)
        {
            return;
        }

        bool tablet = IsTabletScreen();
        Vector2 area = root.rect.size;
        _lastLayoutSize = area;
        if (area.x <= 0f || area.y <= 0f)
        {
            area = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
        }

        ConfigureCharacter(reader, area, tablet);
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

    private void ConfigureCharacter(ScriptReader reader, Vector2 area, bool tablet)
    {
        Image character = reader != null ? reader.character : null;
        RawImage characterVideo = reader != null ? reader.CharacterVideoImage : null;
        bool useVideo = characterVideo != null && characterVideo.gameObject.activeInHierarchy;
        bool useSprite = character != null && character.gameObject.activeInHierarchy;
        if (!useVideo && !useSprite)
        {
            return;
        }

        Graphic graphic = useVideo ? (Graphic)characterVideo : character;
        graphic.rectTransform.SetAsFirstSibling();
        float aspect = useVideo && characterVideo.texture != null
            ? characterVideo.texture.width / (float)Mathf.Max(1, characterVideo.texture.height)
            : character != null && character.sprite != null ? character.sprite.rect.width / Mathf.Max(1f, character.sprite.rect.height) : 0.32f;
        ConfigurePortrait(graphic, area, tablet, aspect, reader.DisplayedCharacterName,
            reader.UseMirroredCharacterSide, reader.FlipCharacterOnMirroredSide);
        Image outgoing = reader.OutgoingCharacterImage;
        if (outgoing != null && outgoing.gameObject.activeSelf && outgoing.sprite != null)
        {
            ConfigurePortrait(outgoing, area, tablet, outgoing.sprite.rect.width / outgoing.sprite.rect.height,
                reader.OutgoingCharacterName, reader.OutgoingCharacterMirrored, reader.FlipCharacterOnMirroredSide);
            outgoing.rectTransform.SetSiblingIndex(graphic.rectTransform.GetSiblingIndex() + 1);
        }
    }

    private void ConfigurePortrait(Graphic graphic, Vector2 area, bool tablet, float aspect,
        string characterName, bool mirrored, bool flipOnMirroredSide)
    {
        RectTransform rect = graphic.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        if (graphic is Image image)
        {
            image.preserveAspect = true;
        }

        bool landscape = area.x > area.y;
        float maxWidthRatio = landscape
            ? landscapeCharacterMaxWidth
            : tablet ? tabletCharacterMaxWidth : phoneCharacterMaxWidth;
        float maxHeightRatio = landscape
            ? landscapeCharacterMaxHeight
            : tablet ? tabletCharacterMaxHeight : phoneCharacterMaxHeight;
        float centerRatio = landscape
            ? landscapeCharacterCenterX
            : tablet ? tabletCharacterCenterX : phoneCharacterCenterX;
        if (mirrored)
        {
            centerRatio = 1f - centerRatio;
        }

        float maxWidth = area.x * maxWidthRatio;
        float targetHeight = area.y * maxHeightRatio * GetCharacterHeightScale(characterName);
        float maxHeight = targetHeight;
        float centerX = area.x * (centerRatio - 0.5f);
        Vector2 size = FitAspectSize(aspect, maxWidth, maxHeight);
        // Anchor the head, letting the lower body continue behind the dialogue panel.
        // Dialogue length never changes this framing.
        float bottom = area.y * (landscape ? landscapeCharacterTop : portraitCharacterTop) - size.y;
        float halfWidth = size.x * 0.5f;
        centerX = Mathf.Clamp(centerX, (-area.x * 0.5f) + halfWidth, (area.x * 0.5f) - halfWidth);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(centerX, bottom);
        float xScale = mirrored && flipOnMirroredSide ? -1f : 1f;
        rect.localScale = new Vector3(xScale, 1f, 1f);
    }

    private static Vector2 FitAspectSize(float aspect, float maxWidth, float maxHeight)
    {
        aspect = Mathf.Max(0.01f, aspect);
        float height = maxHeight;
        float width = height * aspect;

        if (width > maxWidth)
        {
            width = maxWidth;
            height = width / aspect;
        }

        return new Vector2(width, height);
    }

    private static float GetCharacterHeightScale(string characterName)
    {
        // Dad's imported sprite already has a closer head-to-body crop.
        return characterName == "Dad" ? 0.84f : 1f;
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
