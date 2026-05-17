using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public sealed class ResourceSpriteAnimator : MonoBehaviour
{
    [SerializeField] private string resourcePath;
    [SerializeField] private bool useWholeTexture;
    [SerializeField] private float framesPerSecond = 12f;
    [SerializeField] private bool playOnEnable = true;
    [SerializeField] private bool loop = true;
    [SerializeField] private bool buildWholeGifLayer = true;
    [SerializeField] private float twinkleSpeed = 2.4f;
    [SerializeField] private float twinkleMinAlpha = 0.45f;

    private Image _image;
    private Sprite[] _frames;
    private readonly List<Image> _sparkleImages = new List<Image>();
    private int _frameIndex;
    private float _timer;
    private bool _isPlaying;

    private void Awake()
    {
        _image = GetComponent<Image>();
        if (_image != null)
        {
            _image.raycastTarget = false;
        }

        LoadFrames();
    }

    private void OnEnable()
    {
        if (playOnEnable)
        {
            Play();
        }
    }

    private void Update()
    {
        if (buildWholeGifLayer && _sparkleImages.Count > 0)
        {
            AnimateWholeGifLayer();
            return;
        }

        if (useWholeTexture || !_isPlaying || _image == null || _frames == null || _frames.Length <= 1)
        {
            return;
        }

        float frameDuration = 1f / Mathf.Max(1f, framesPerSecond);
        _timer += Time.deltaTime;

        while (_timer >= frameDuration)
        {
            _timer -= frameDuration;
            _frameIndex++;

            if (_frameIndex >= _frames.Length)
            {
                if (!loop)
                {
                    _frameIndex = _frames.Length - 1;
                    _isPlaying = false;
                    break;
                }

                _frameIndex = 0;
            }

            _image.sprite = _frames[_frameIndex];
        }
    }

    public void Play()
    {
        if (_frames == null || _frames.Length == 0)
        {
            LoadFrames();
        }

        if (_frames == null || _frames.Length == 0 || _image == null)
        {
            return;
        }

        if (buildWholeGifLayer)
        {
            BuildWholeGifLayer();
            return;
        }

        _frameIndex = 0;
        _timer = 0f;
        _isPlaying = true;
        _image.sprite = _frames[_frameIndex];
    }

    private void LoadFrames()
    {
        if (string.IsNullOrWhiteSpace(resourcePath))
        {
            return;
        }

        _frames = GameResourceLoader.LoadAll<Sprite>(resourcePath);
        if (_frames == null || _frames.Length == 0)
        {
            return;
        }

        Array.Sort(_frames, CompareSpriteNames);

        if (useWholeTexture && _image != null)
        {
            _image.sprite = _frames[0];
            _image.preserveAspect = true;
        }
    }

    private void BuildWholeGifLayer()
    {
        if (_image != null)
        {
            _image.enabled = false;
            _image.raycastTarget = false;
        }

        foreach (Image sparkleImage in _sparkleImages)
        {
            if (sparkleImage != null)
            {
                Destroy(sparkleImage.gameObject);
            }
        }

        _sparkleImages.Clear();

        RectTransform rootRect = transform as RectTransform;
        if (rootRect == null || _frames == null || _frames.Length == 0)
        {
            return;
        }

        Rect bounds = GetSpriteBounds(_frames);
        foreach (Sprite frame in _frames)
        {
            if (frame == null)
            {
                continue;
            }

            GameObject sparkleObject = new GameObject(frame.name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            sparkleObject.transform.SetParent(transform, false);

            RectTransform sparkleRect = sparkleObject.transform as RectTransform;
            Image sparkleImage = sparkleObject.GetComponent<Image>();
            sparkleImage.sprite = frame;
            sparkleImage.preserveAspect = true;
            sparkleImage.raycastTarget = false;

            Rect spriteRect = frame.rect;
            float normalizedX = (spriteRect.x - bounds.xMin) / bounds.width;
            float normalizedY = (spriteRect.y - bounds.yMin) / bounds.height;
            float normalizedWidth = spriteRect.width / bounds.width;
            float normalizedHeight = spriteRect.height / bounds.height;

            sparkleRect.anchorMin = Vector2.zero;
            sparkleRect.anchorMax = Vector2.zero;
            sparkleRect.pivot = Vector2.zero;
            sparkleRect.anchoredPosition = new Vector2(
                normalizedX * rootRect.rect.width,
                normalizedY * rootRect.rect.height);
            sparkleRect.sizeDelta = new Vector2(
                normalizedWidth * rootRect.rect.width,
                normalizedHeight * rootRect.rect.height);

            _sparkleImages.Add(sparkleImage);
        }
    }

    private void AnimateWholeGifLayer()
    {
        for (int i = 0; i < _sparkleImages.Count; i++)
        {
            Image sparkleImage = _sparkleImages[i];
            if (sparkleImage == null)
            {
                continue;
            }

            float phase = Time.time * twinkleSpeed + i * 0.73f;
            float amount = Mathf.Lerp(twinkleMinAlpha, 1f, (Mathf.Sin(phase) + 1f) * 0.5f);
            Color color = sparkleImage.color;
            color.a = amount;
            sparkleImage.color = color;
            sparkleImage.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.88f, 1.08f, amount);
        }
    }

    private static Rect GetSpriteBounds(Sprite[] sprites)
    {
        float minX = float.MaxValue;
        float minY = float.MaxValue;
        float maxX = float.MinValue;
        float maxY = float.MinValue;

        foreach (Sprite sprite in sprites)
        {
            if (sprite == null)
            {
                continue;
            }

            Rect rect = sprite.rect;
            minX = Mathf.Min(minX, rect.xMin);
            minY = Mathf.Min(minY, rect.yMin);
            maxX = Mathf.Max(maxX, rect.xMax);
            maxY = Mathf.Max(maxY, rect.yMax);
        }

        if (minX == float.MaxValue)
        {
            return new Rect(0f, 0f, 1f, 1f);
        }

        return Rect.MinMaxRect(minX, minY, maxX, maxY);
    }

    private static int CompareSpriteNames(Sprite left, Sprite right)
    {
        int leftIndex = GetTrailingNumber(left != null ? left.name : string.Empty);
        int rightIndex = GetTrailingNumber(right != null ? right.name : string.Empty);
        return leftIndex.CompareTo(rightIndex);
    }

    private static int GetTrailingNumber(string value)
    {
        int end = value.Length - 1;
        while (end >= 0 && char.IsDigit(value[end]))
        {
            end--;
        }

        if (end == value.Length - 1)
        {
            return 0;
        }

        string number = value.Substring(end + 1);
        return int.TryParse(number, out int result) ? result : 0;
    }
}
