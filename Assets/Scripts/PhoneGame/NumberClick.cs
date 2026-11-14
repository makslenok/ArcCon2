using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Передает нажатую цифру старому экранному менеджеру и проигрывает визуальный эффект кнопки.
/// </summary>
public class NumberClick : MonoBehaviour
{
    public GameObject ScreenManager;
    public int Number;

    [Header("Press Effect")]
    [SerializeField] private float pressDuration = 0.08f;
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite pressedSprite;
    [SerializeField] private bool useColorFallbackIfNoSprites = true;
    [SerializeField, Range(0.2f, 1f)] private float darkenMultiplierFallback = 0.65f;

    private ScreenManager _screenManager;
    private Graphic _graphic;
    private Image _image;
    private SpriteRenderer _spriteRenderer;
    private Color _baseColor;
    private Sprite _initialImageSprite;
    private Sprite _initialRendererSprite;
    private Coroutine _pressEffectCoroutine;

    private void Awake()
    {
        if (ScreenManager != null)
        {
            _screenManager = ScreenManager.GetComponent<ScreenManager>();
        }

        _graphic = GetComponent<Graphic>();
        if (_graphic != null)
        {
            _image = _graphic as Image;
            _baseColor = _graphic.color;
            if (_image != null)
            {
                _initialImageSprite = _image.sprite;
            }
        }
        else
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_spriteRenderer != null)
            {
                _baseColor = _spriteRenderer.color;
                _initialRendererSprite = _spriteRenderer.sprite;
            }
        }

        ResolveDefaultSprites();
        ApplyIdleVisual();
    }

    public void ClickOnNumber()
    {
        PlayPressEffect();

        if (_screenManager == null && ScreenManager != null)
        {
            _screenManager = ScreenManager.GetComponent<ScreenManager>();
        }

        if (_screenManager != null)
        {
            _screenManager.GetNumberOnClick(Number);
        }
        else
        {
            Debug.LogWarning($"NumberClick on {name}: ScreenManager is not assigned.");
        }
    }

    private void PlayPressEffect()
    {
        if (!isActiveAndEnabled || !gameObject.activeInHierarchy || (_graphic == null && _spriteRenderer == null))
        {
            return;
        }

        if (_pressEffectCoroutine != null)
        {
            StopCoroutine(_pressEffectCoroutine);
            ResetVisual();
        }

        _pressEffectCoroutine = StartCoroutine(PressEffectCoroutine());
    }

    private IEnumerator PressEffectCoroutine()
    {
        bool appliedSprite = ApplyPressedSprite();
        if (!appliedSprite && useColorFallbackIfNoSprites)
        {
            Color darkened = new Color(
                _baseColor.r * darkenMultiplierFallback,
                _baseColor.g * darkenMultiplierFallback,
                _baseColor.b * darkenMultiplierFallback,
                _baseColor.a
            );
            SetVisualColor(darkened);
        }

        yield return new WaitForSeconds(pressDuration);

        ResetVisual();
        _pressEffectCoroutine = null;
    }

    private void SetVisualColor(Color color)
    {
        if (_graphic != null)
        {
            _graphic.color = color;
        }
        else if (_spriteRenderer != null)
        {
            _spriteRenderer.color = color;
        }
    }

    private void ResetVisual()
    {
        ApplyIdleVisual();
    }

    private void ApplyIdleVisual()
    {
        if (_image != null)
        {
            _image.sprite = idleSprite;
            _image.color = _baseColor;
            return;
        }

        if (_spriteRenderer != null)
        {
            _spriteRenderer.sprite = idleSprite;
            _spriteRenderer.color = _baseColor;
            return;
        }

        SetVisualColor(_baseColor);
    }

    private bool ApplyPressedSprite()
    {
        if (pressedSprite == null)
        {
            return false;
        }

        if (_image != null)
        {
            _image.sprite = pressedSprite;
            _image.color = _baseColor;
            return true;
        }

        if (_spriteRenderer != null)
        {
            _spriteRenderer.sprite = pressedSprite;
            _spriteRenderer.color = _baseColor;
            return true;
        }

        return false;
    }

    private void ResolveDefaultSprites()
    {
        if (idleSprite == null)
        {
            if (_image != null)
            {
                idleSprite = _initialImageSprite;
            }
            else if (_spriteRenderer != null)
            {
                idleSprite = _initialRendererSprite;
            }
        }

        // If no separate pressed sprite is set, keep using idle and fallback color effect.
        if (pressedSprite == null)
        {
            pressedSprite = idleSprite;
        }
    }

    private void OnDisable()
    {
        if (_pressEffectCoroutine != null)
        {
            StopCoroutine(_pressEffectCoroutine);
            _pressEffectCoroutine = null;
        }

        ResetVisual();
    }
}
