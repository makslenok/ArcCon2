using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasScaler))]
/// <summary>
/// Настраивает CanvasScaler под телефонные, планшетные и альбомные разрешения.
/// </summary>
public class ResponsiveCanvasScaler : MonoBehaviour
{
    [SerializeField] private Vector2 portraitReferenceResolution = new Vector2(1080f, 1920f);
    [SerializeField] private Vector2 landscapeReferenceResolution = new Vector2(1920f, 1080f);
    [SerializeField] private bool useTabletReferenceResolution = true;
    [SerializeField] private Vector2 tabletPortraitReferenceResolution = new Vector2(1600f, 2560f);
    [SerializeField] private Vector2 tabletLandscapeReferenceResolution = new Vector2(2560f, 1600f);
    [SerializeField] private float tabletMinDiagonalInches = 7f;
    [SerializeField] private int tabletFallbackMinShortSidePixels = 1200;
    [SerializeField] private bool switchReferenceByOrientation = true;
    [SerializeField, Range(0f, 1f)] private float narrowScreenMatch = 0f;
    [SerializeField, Range(0f, 1f)] private float wideScreenMatch = 1f;
    [SerializeField, Range(0f, 1f)] private float tabletNarrowScreenMatch = 0.25f;
    [SerializeField, Range(0f, 1f)] private float tabletWideScreenMatch = 0.75f;
    [SerializeField] private Vector2 aspectBlendRange = new Vector2(0.48f, 0.8f);
    [SerializeField] private float referencePixelsPerUnit = 100f;

    private CanvasScaler _canvasScaler;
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
        Vector2Int currentSize = new Vector2Int(Screen.width, Screen.height);
        if (currentSize == _lastScreenSize)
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
        if (_canvasScaler == null)
        {
            _canvasScaler = GetComponent<CanvasScaler>();
        }

        if (_canvasScaler == null)
        {
            return;
        }

        int width = Mathf.Max(1, Screen.width);
        int height = Mathf.Max(1, Screen.height);
        bool isLandscape = width > height;
        float aspect = width / (float)height;
        bool isTablet = useTabletReferenceResolution && IsTabletScreen(width, height);

        _lastScreenSize = new Vector2Int(width, height);

        _canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        _canvasScaler.referenceResolution = ResolveReferenceResolution(isTablet, isLandscape);
        _canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        _canvasScaler.matchWidthOrHeight = CalculateMatch(
            aspect,
            isTablet ? tabletNarrowScreenMatch : narrowScreenMatch,
            isTablet ? tabletWideScreenMatch : wideScreenMatch);
        _canvasScaler.referencePixelsPerUnit = referencePixelsPerUnit;
    }

    private Vector2 ResolveReferenceResolution(bool isTablet, bool isLandscape)
    {
        if (!switchReferenceByOrientation)
        {
            return isTablet ? tabletPortraitReferenceResolution : portraitReferenceResolution;
        }

        if (isTablet)
        {
            return isLandscape ? tabletLandscapeReferenceResolution : tabletPortraitReferenceResolution;
        }

        return isLandscape ? landscapeReferenceResolution : portraitReferenceResolution;
    }

    private bool IsTabletScreen(int width, int height)
    {
        float dpi = Screen.dpi;
        if (dpi > 0f)
        {
            float diagonalPixels = Mathf.Sqrt((width * width) + (height * height));
            float diagonalInches = diagonalPixels / dpi;
            return diagonalInches >= tabletMinDiagonalInches;
        }

        int shortSide = Mathf.Min(width, height);
        return shortSide >= tabletFallbackMinShortSidePixels;
    }

    private float CalculateMatch(float aspect, float minMatch, float maxMatch)
    {
        float minAspect = Mathf.Min(aspectBlendRange.x, aspectBlendRange.y);
        float maxAspect = Mathf.Max(aspectBlendRange.x, aspectBlendRange.y);

        if (Mathf.Approximately(minAspect, maxAspect))
        {
            return minMatch;
        }

        float t = Mathf.InverseLerp(minAspect, maxAspect, aspect);
        return Mathf.Lerp(minMatch, maxMatch, t);
    }
}
