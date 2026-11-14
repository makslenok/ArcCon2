using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
/// <summary>
/// Масштабирует UI-изображение так, чтобы оно заполняло родительскую область без пустых полей.
/// </summary>
public class AspectFillImage : MonoBehaviour
{
    private RectTransform _rectTransform;
    private Image _image;
    private Vector2 _lastParentSize;
    private Sprite _lastSprite;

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
        Vector2 parentSize = GetParentSize();
        Sprite sprite = GetSprite();
        if (parentSize == _lastParentSize && sprite == _lastSprite)
        {
            return;
        }

        Apply();
    }

    public void Apply()
    {
        if (_rectTransform == null)
        {
            _rectTransform = transform as RectTransform;
        }

        if (_image == null)
        {
            _image = GetComponent<Image>();
        }

        if (_rectTransform == null)
        {
            return;
        }

        Vector2 parentSize = GetParentSize();
        Sprite sprite = GetSprite();
        _lastParentSize = parentSize;
        _lastSprite = sprite;

        if (parentSize.x <= 1f || parentSize.y <= 1f || sprite == null || sprite.rect.height <= 0f)
        {
            return;
        }

        float parentAspect = parentSize.x / parentSize.y;
        float spriteAspect = sprite.rect.width / sprite.rect.height;

        Vector2 size = parentSize;
        if (spriteAspect > parentAspect)
        {
            size.x = parentSize.y * spriteAspect;
        }
        else
        {
            size.y = parentSize.x / spriteAspect;
        }

        _rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        _rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        _rectTransform.pivot = new Vector2(0.5f, 0.5f);
        _rectTransform.anchoredPosition = Vector2.zero;
        _rectTransform.sizeDelta = size;
        _rectTransform.localScale = Vector3.one;
    }

    private Sprite GetSprite()
    {
        if (_image == null)
        {
            _image = GetComponent<Image>();
        }

        return _image != null ? _image.sprite : null;
    }

    private Vector2 GetParentSize()
    {
        RectTransform parent = transform.parent as RectTransform;
        if (parent == null)
        {
            return new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
        }

        Vector2 size = parent.rect.size;
        if (size.x <= 1f || size.y <= 1f)
        {
            return new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
        }

        return size;
    }
}
