using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
/// <summary>
/// Прикрепляет UI-элемент к выбранному углу безопасной области экрана.
/// </summary>
public class SafeAreaCornerAnchor : MonoBehaviour
{
    private enum Corner
    {
        TopRight,
        TopLeft,
        BottomRight,
        BottomLeft
    }

    [SerializeField] private Corner corner = Corner.TopRight;
    [SerializeField] private Vector2 phoneMargin = new Vector2(24f, 24f);
    [SerializeField] private Vector2 tabletMargin = new Vector2(36f, 36f);
    [SerializeField] private Vector2 phoneSize = new Vector2(112f, 112f);
    [SerializeField] private Vector2 tabletSize = new Vector2(128f, 128f);
    [SerializeField] private float tabletMinDiagonalInches = 7f;
    [SerializeField] private int tabletFallbackMinShortSidePixels = 1200;

    private RectTransform _rectTransform;
    private Rect _lastSafeArea;
    private Vector2Int _lastScreenSize;

    private void Awake()
    {
        Apply();
    }

    private void OnEnable()
    {
        Apply();
    }

    private void Update()
    {
        Rect safeArea = Screen.safeArea;
        Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
        if (safeArea == _lastSafeArea && screenSize == _lastScreenSize)
        {
            return;
        }

        Apply();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        Apply();
    }
#endif

    public void Apply()
    {
        if (_rectTransform == null)
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        if (_rectTransform == null)
        {
            return;
        }

        int width = Mathf.Max(1, Screen.width);
        int height = Mathf.Max(1, Screen.height);
        bool isTablet = IsTabletScreen(width, height);
        Vector2 margin = isTablet ? tabletMargin : phoneMargin;
        Vector2 size = isTablet ? tabletSize : phoneSize;

        _lastSafeArea = Screen.safeArea;
        _lastScreenSize = new Vector2Int(width, height);

        Vector2 anchor = GetAnchor();
        _rectTransform.anchorMin = anchor;
        _rectTransform.anchorMax = anchor;
        _rectTransform.pivot = anchor;
        _rectTransform.sizeDelta = size;
        _rectTransform.anchoredPosition = GetAnchoredPosition(margin);
    }

    private Vector2 GetAnchor()
    {
        return corner switch
        {
            Corner.TopLeft => new Vector2(0f, 1f),
            Corner.BottomRight => new Vector2(1f, 0f),
            Corner.BottomLeft => Vector2.zero,
            _ => Vector2.one
        };
    }

    private Vector2 GetAnchoredPosition(Vector2 margin)
    {
        return corner switch
        {
            Corner.TopLeft => new Vector2(margin.x, -margin.y),
            Corner.BottomRight => new Vector2(-margin.x, margin.y),
            Corner.BottomLeft => margin,
            _ => new Vector2(-margin.x, -margin.y)
        };
    }

    private bool IsTabletScreen(int width, int height)
    {
        float dpi = Screen.dpi;
        if (dpi > 0f)
        {
            float diagonalPixels = Mathf.Sqrt((width * width) + (height * height));
            return diagonalPixels / dpi >= tabletMinDiagonalInches;
        }

        return Mathf.Min(width, height) >= tabletFallbackMinShortSidePixels;
    }
}
