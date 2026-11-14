using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
/// <summary>
/// Подгоняет RectTransform под безопасную область экрана с учетом дополнительных отступов.
/// </summary>
public class SafeAreaFitter : MonoBehaviour
{
    [SerializeField] private bool applyLeft = true;
    [SerializeField] private bool applyRight = true;
    [SerializeField] private bool applyTop = true;
    [SerializeField] private bool applyBottom = true;
    [SerializeField] private Vector2 additionalMinPadding;
    [SerializeField] private Vector2 additionalMaxPadding;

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

        int width = Mathf.Max(1, Screen.width);
        int height = Mathf.Max(1, Screen.height);
        Rect safeArea = Screen.safeArea;

        _lastSafeArea = safeArea;
        _lastScreenSize = new Vector2Int(width, height);

        Vector2 anchorMin = safeArea.position;
        Vector2 anchorMax = safeArea.position + safeArea.size;

        anchorMin.x = applyLeft ? anchorMin.x / width : 0f;
        anchorMin.y = applyBottom ? anchorMin.y / height : 0f;
        anchorMax.x = applyRight ? anchorMax.x / width : 1f;
        anchorMax.y = applyTop ? anchorMax.y / height : 1f;

        _rectTransform.anchorMin = anchorMin;
        _rectTransform.anchorMax = anchorMax;
        _rectTransform.offsetMin = additionalMinPadding;
        _rectTransform.offsetMax = -additionalMaxPadding;
    }
}
