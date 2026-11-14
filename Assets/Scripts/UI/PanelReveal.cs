using UnityEngine;

/// <summary>
/// Animates a scene object's opacity and scale when it becomes visible.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasGroup))]
public sealed class PanelReveal : MonoBehaviour
{
    [SerializeField] private RectTransform scaleTarget;
    [SerializeField, Min(0f)] private float duration = 0.2f;
    [SerializeField, Range(0f, 1f)] private float startOpacity;
    [SerializeField, Range(0.8f, 1.2f)] private float startScale = 0.98f;
    [SerializeField, Min(0f)] private float pulsePeriod;
    [SerializeField, Range(0f, 1f)] private float pulseMinimumOpacity = 0.65f;

    private CanvasGroup _group;
    private Vector3 _restScale;
    private float _restOpacity;
    private float _elapsed;

    private void OnEnable()
    {
        _group = GetComponent<CanvasGroup>();
        _restScale = scaleTarget != null ? scaleTarget.localScale : Vector3.one;
        _restOpacity = _group.alpha;
        _elapsed = 0f;
        Apply();
    }

    private void Update()
    {
        if (_elapsed >= duration && pulsePeriod <= 0f)
        {
            return;
        }

        _elapsed += Time.unscaledDeltaTime;
        Apply();
    }

    private void OnDisable()
    {
        if (_group != null)
        {
            _group.alpha = _restOpacity;
        }
        if (scaleTarget != null)
        {
            scaleTarget.localScale = _restScale;
        }
    }

    private void Apply()
    {
        float progress = duration > 0f ? Mathf.Clamp01(_elapsed / duration) : 1f;
        float eased = 1f - (1f - progress) * (1f - progress);
        float opacity = Mathf.Lerp(startOpacity, 1f, eased);
        if (progress >= 1f && pulsePeriod > 0f)
        {
            float phase = (_elapsed - duration) / pulsePeriod * (2f * Mathf.PI);
            opacity = Mathf.Lerp(pulseMinimumOpacity, 1f, (1f + Mathf.Cos(phase)) * 0.5f);
        }

        _group.alpha = _restOpacity * opacity;
        if (scaleTarget != null)
        {
            scaleTarget.localScale = _restScale * Mathf.Lerp(startScale, 1f, eased);
        }
    }
}
