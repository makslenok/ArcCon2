using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class BackgroundAnchoredRect : MonoBehaviour
{
    [SerializeField] private RectTransform backgroundRect;
    [SerializeField] private Vector2 normalizedPosition = new Vector2(0.5f, 0.5f);
    [SerializeField] private Vector2 anchoredOffset;
    [SerializeField] private bool scaleWithBackgroundHeight = true;
    [SerializeField] private float referenceBackgroundHeight = 1920f;
    [SerializeField] private Vector2 referenceSize = new Vector2(270f, 406f);
    [SerializeField] private bool useReferenceEulerAngles;
    [SerializeField] private Vector3 referenceEulerAngles;
    [SerializeField] private bool useReferenceScale;
    [SerializeField] private Vector3 referenceScale = Vector3.one;

    private RectTransform _rectTransform;
    private Vector2 _lastBackgroundSize;
    private Vector2 _lastBackgroundPosition;
    private Vector2 _lastParentSize;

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
        if (!HasLayoutChanged())
        {
            return;
        }

        Apply();
    }

    private void OnRectTransformDimensionsChange()
    {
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
            _rectTransform = transform as RectTransform;
        }

        if (_rectTransform == null || backgroundRect == null)
        {
            return;
        }

        RectTransform parentRect = _rectTransform.parent as RectTransform;
        if (parentRect == null)
        {
            return;
        }

        Vector2 backgroundSize = backgroundRect.rect.size;
        if (backgroundSize.x <= 1f || backgroundSize.y <= 1f)
        {
            return;
        }

        _lastBackgroundSize = backgroundSize;
        _lastBackgroundPosition = backgroundRect.anchoredPosition;
        _lastParentSize = parentRect.rect.size;

        Vector2 clampedPosition = new Vector2(
            Mathf.Clamp01(normalizedPosition.x),
            Mathf.Clamp01(normalizedPosition.y));

        Vector2 localPosition = backgroundRect.anchoredPosition + new Vector2(
            (clampedPosition.x - backgroundRect.pivot.x) * backgroundSize.x,
            (clampedPosition.y - backgroundRect.pivot.y) * backgroundSize.y);

        _rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        _rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        _rectTransform.pivot = new Vector2(0.5f, 0.5f);
        _rectTransform.anchoredPosition = localPosition + anchoredOffset;

        if (scaleWithBackgroundHeight && referenceBackgroundHeight > 1f)
        {
            float scale = backgroundSize.y / referenceBackgroundHeight;
            _rectTransform.sizeDelta = referenceSize * scale;
        }

        if (useReferenceEulerAngles)
        {
            _rectTransform.localEulerAngles = referenceEulerAngles;
        }

        if (useReferenceScale)
        {
            _rectTransform.localScale = referenceScale;
        }
    }

    private bool HasLayoutChanged()
    {
        if (_rectTransform == null)
        {
            _rectTransform = transform as RectTransform;
        }

        RectTransform parentRect = _rectTransform != null ? _rectTransform.parent as RectTransform : null;
        if (backgroundRect == null || parentRect == null)
        {
            return false;
        }

        return backgroundRect.rect.size != _lastBackgroundSize ||
               backgroundRect.anchoredPosition != _lastBackgroundPosition ||
               parentRect.rect.size != _lastParentSize;
    }
}
