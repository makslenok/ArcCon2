using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Подбирает параметры CanvasScaler под ориентацию экрана для старых сцен.
/// </summary>
[RequireComponent(typeof(CanvasScaler))]
public class AutoCanvasMatch : MonoBehaviour
{
    [Header("Reference Resolution")]
    [SerializeField] private Vector2 referenceResolution = new Vector2(1080f, 1920f);

    [Header("Match (0=Width, 1=Height)")]
    [SerializeField, Range(0f, 1f)] private float portraitMatch = 0.65f;
    [SerializeField, Range(0f, 1f)] private float landscapeMatch = 0.35f;

    private CanvasScaler _scaler;
    private int _lastWidth = -1;
    private int _lastHeight = -1;

    private void Awake()
    {
        EnsureScaler();
        Apply(true);
    }

    private void OnEnable()
    {
        EnsureScaler();
        Apply(true);
    }

    private void Update()
    {
        if (Screen.width != _lastWidth || Screen.height != _lastHeight)
        {
            Apply(false);
        }
    }

    private void OnRectTransformDimensionsChange()
    {
        Apply(false);
    }

    private void EnsureScaler()
    {
        if (_scaler == null)
        {
            _scaler = GetComponent<CanvasScaler>();
        }
    }

    private void Apply(bool force)
    {
        if (_scaler == null)
        {
            return;
        }

        int currentWidth = Screen.width;
        int currentHeight = Screen.height;

        if (!force && currentWidth == _lastWidth && currentHeight == _lastHeight)
        {
            return;
        }

        _lastWidth = currentWidth;
        _lastHeight = currentHeight;

        _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        _scaler.referenceResolution = referenceResolution;
        _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        bool portrait = currentHeight >= currentWidth;
        _scaler.matchWidthOrHeight = portrait ? portraitMatch : landscapeMatch;
    }
}
