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
    [SerializeField, Range(0.1f, 1f)] private float phoneCharacterMaxWidth = 0.9f;
    [SerializeField, Range(0.1f, 1f)] private float phoneCharacterMaxHeight = 0.9f;
    [SerializeField, Range(0.1f, 1f)] private float tabletCharacterMaxWidth = 0.9f;
    [SerializeField, Range(0.1f, 1f)] private float tabletCharacterMaxHeight = 0.9f;
    [SerializeField, Range(0f, 1f)] private float phoneCharacterCenterX = 0.68f;
    [SerializeField, Range(0f, 1f)] private float tabletCharacterCenterX = 0.7f;
    [SerializeField, Range(0.1f, 1f)] private float landscapeCharacterMaxWidth = 0.62f;
    [SerializeField, Range(0.1f, 1f)] private float landscapeCharacterMaxHeight = 0.9f;
    [SerializeField, Range(0f, 1f)] private float landscapeCharacterCenterX = 0.72f;
    [SerializeField, Range(-0.3f, 0.3f)] private float characterBottomOffset = -0.12f;

    private RectTransform _safeAreaRoot;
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

        RectTransform root = ResolveCanvasRoot();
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

    private RectTransform ResolveCanvasRoot()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        return canvas != null ? canvas.transform as RectTransform : ResolveLayoutRoot();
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

        RectTransform rect = useVideo ? characterVideo.rectTransform : character.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        if (character != null)
        {
            character.preserveAspect = true;
        }
        rect.SetAsFirstSibling();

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
        if (reader.UseMirroredCharacterSide)
        {
            centerRatio = 1f - centerRatio;
        }

        float maxWidth = area.x * maxWidthRatio;
        float targetHeight = area.y * maxHeightRatio * GetCharacterHeightScale(reader.CurrentCharacterName);
        float maxHeight = targetHeight;
        float bottom = area.y * characterBottomOffset;
        float centerX = area.x * (centerRatio - 0.5f);
        Vector2 size = useVideo
            ? FitRawImageSize(characterVideo, maxWidth, maxHeight)
            : FitImageSize(character.sprite, maxWidth, maxHeight);
        float halfWidth = size.x * 0.5f;
        centerX = Mathf.Clamp(centerX, (-area.x * 0.5f) + halfWidth, (area.x * 0.5f) - halfWidth);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(centerX, bottom);
        float xScale = reader.UseMirroredCharacterSide && reader.FlipCharacterOnMirroredSide ? -1f : 1f;
        rect.localScale = new Vector3(xScale, 1f, 1f);
    }

    private static Vector2 FitImageSize(Sprite sprite, float maxWidth, float maxHeight)
    {
        if (sprite == null || sprite.rect.height <= 0f)
        {
            return new Vector2(maxWidth, maxHeight);
        }

        float aspect = sprite.rect.width / sprite.rect.height;
        return FitAspectSize(aspect, maxWidth, maxHeight);
    }

    private static Vector2 FitRawImageSize(RawImage image, float maxWidth, float maxHeight)
    {
        Texture texture = image != null ? image.texture : null;
        if (texture == null || texture.height <= 0)
        {
            return new Vector2(maxWidth, maxHeight);
        }

        float aspect = texture.width / (float)texture.height;
        return FitAspectSize(aspect, maxWidth, maxHeight);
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
        return 1f;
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
