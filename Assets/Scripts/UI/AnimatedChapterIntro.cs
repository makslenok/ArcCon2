using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>A short, responsive opening built from animated light, engraved geometry, and type.</summary>
public sealed class AnimatedChapterIntro : MonoBehaviour
{
    private const float Duration = 8f;
    private static TMP_FontAsset _serifFont;
    private static TMP_FontAsset _bodyFont;
    private readonly Color _gold = new Color(0.87f, 0.72f, 0.45f, 1f);
    private RectTransform _root;
    private RectTransform _safeArea;
    private RectTransform _art;
    private RectTransform _card;
    private RectTransform _violetLight;
    private RectTransform _amberLight;
    private Image _violetImage;
    private Image _amberImage;
    private IntroEngravingGraphic _orbit;
    private IntroEngravingGraphic _tarot;
    private IntroStarFieldGraphic _stars;
    private TMP_Text _eyebrow;
    private TMP_Text _title;
    private TMP_Text _hook;
    private TMP_Text _chapterNumber;
    private TMP_Text _chapterTitle;
    private TMP_Text _skipLabel;
    private CanvasGroup _brandGroup;
    private CanvasGroup _chapterGroup;
    private CanvasGroup _skipGroup;
    private Button _skipButton;
    private RectTransform _progress;
    private RectTransform _progressFill;
    private Texture2D _lightTexture;
    private Sprite _lightSprite;
    private Vector2 _lastSize;
    private Vector2 _artPosition;
    private Vector2 _violetPosition;
    private Vector2 _amberPosition;
    private float _elapsed;
    private float _unit = 1f;
    private float _artSize;
    private bool _started;

    public bool IsComplete { get; private set; }
    public bool CanSkip => _started && _elapsed >= 0.8f && !IsComplete;

    public static AnimatedChapterIntro Create(Transform parent, TMP_FontAsset fallbackFont)
    {
        GameObject root = new GameObject("AnimatedChapterIntro", typeof(RectTransform), typeof(FullBleedUI), typeof(AnimatedChapterIntro));
        root.transform.SetParent(parent, false);
        root.transform.SetAsLastSibling();
        AnimatedChapterIntro intro = root.GetComponent<AnimatedChapterIntro>();
        intro._root = root.GetComponent<RectTransform>();
        Stretch(intro._root);
        intro.Build(fallbackFont);
        return intro;
    }

    public void Begin()
    {
        _elapsed = 0f;
        IsComplete = false;
        _started = true;
        ApplyLayout();
        Animate(0f);
    }

    public void RequestSkip()
    {
        if (CanSkip) IsComplete = true;
    }

    public void Dispose()
    {
        _started = false;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void Build(TMP_FontAsset fallbackFont)
    {
        ResolveFonts(fallbackFont);
        RectTransform backdrop = Rect("InkBackdrop", _root);
        Stretch(backdrop);
        backdrop.gameObject.AddComponent<IntroAtmosphereGraphic>().raycastTarget = true;

        CreateLightSprite();
        _violetLight = Light("VioletHaze", new Color(0.34f, 0.22f, 0.60f, 0.5f), out _violetImage);
        _amberLight = Light("AmberHaze", new Color(0.61f, 0.37f, 0.16f, 0.25f), out _amberImage);

        RectTransform starRect = Rect("DriftingStars", _root);
        Stretch(starRect);
        _stars = starRect.gameObject.AddComponent<IntroStarFieldGraphic>();
        _stars.raycastTarget = false;

        _safeArea = Rect("IntroSafeArea", _root);
        Stretch(_safeArea);
        _safeArea.gameObject.AddComponent<SafeAreaFitter>();

        _eyebrow = Label("OpeningEyebrow", _safeArea, _bodyFont, 26f, _gold);
        _eyebrow.characterSpacing = 7f;

        _art = Rect("ArcanaAssembly", _safeArea);
        _orbit = _art.gameObject.AddComponent<IntroEngravingGraphic>();
        _orbit.Style = IntroEngravingGraphic.Engraving.Orbit;
        _orbit.color = _gold;
        _orbit.raycastTarget = false;
        _card = Rect("TarotCard", _art);
        _tarot = _card.gameObject.AddComponent<IntroEngravingGraphic>();
        _tarot.Style = IntroEngravingGraphic.Engraving.Card;
        _tarot.color = _gold;
        _tarot.raycastTarget = false;

        RectTransform brand = Rect("BrandReveal", _safeArea);
        _brandGroup = brand.gameObject.AddComponent<CanvasGroup>();
        _brandGroup.blocksRaycasts = false;
        Stretch(brand);
        _title = Label("ArcConTitle", brand, _serifFont, 144f, new Color(0.96f, 0.91f, 0.80f));
        _title.text = "ArcCon";
        _title.characterSpacing = 3f;
        _hook = Label("OpeningHook", brand, _bodyFont, 38f, new Color(0.72f, 0.72f, 0.79f));
        _hook.lineSpacing = 12f;

        RectTransform chapter = Rect("ChapterReveal", _safeArea);
        Stretch(chapter);
        _chapterGroup = chapter.gameObject.AddComponent<CanvasGroup>();
        _chapterGroup.blocksRaycasts = false;
        _chapterNumber = Label("ChapterNumber", chapter, _bodyFont, 30f, _gold);
        _chapterNumber.characterSpacing = 7f;
        _chapterTitle = Label("ChapterTitle", chapter, _serifFont, 67f, new Color(0.96f, 0.91f, 0.80f));
        _chapterTitle.lineSpacing = -4f;

        RectTransform skip = Rect("SkipIntroButton", _safeArea);
        Image hitArea = skip.gameObject.AddComponent<Image>();
        hitArea.color = new Color(0.2f, 0.19f, 0.27f, 0.08f);
        _skipGroup = skip.gameObject.AddComponent<CanvasGroup>();
        _skipButton = skip.gameObject.AddComponent<Button>();
        _skipButton.targetGraphic = hitArea;
        ColorBlock buttonColors = _skipButton.colors;
        buttonColors.normalColor = Color.white;
        buttonColors.highlightedColor = new Color(1f, 0.88f, 0.62f, 1f);
        buttonColors.pressedColor = new Color(0.67f, 0.51f, 0.30f, 1f);
        _skipButton.colors = buttonColors;
        _skipButton.onClick.AddListener(RequestSkip);
        _skipLabel = Label("SkipLabel", skip, _bodyFont, 36f, new Color(0.70f, 0.67f, 0.63f));
        Stretch(_skipLabel.rectTransform);

        _progress = Rect("IntroProgress", _safeArea);
        Image progressTrack = _progress.gameObject.AddComponent<Image>();
        progressTrack.color = new Color(_gold.r, _gold.g, _gold.b, 0.12f);
        progressTrack.raycastTarget = false;
        _progressFill = Rect("Elapsed", _progress);
        Image progressFill = _progressFill.gameObject.AddComponent<Image>();
        progressFill.color = new Color(_gold.r, _gold.g, _gold.b, 0.6f);
        progressFill.raycastTarget = false;
        _progressFill.anchorMin = Vector2.zero;
        _progressFill.anchorMax = new Vector2(0f, 1f);
        _progressFill.offsetMin = _progressFill.offsetMax = Vector2.zero;

        RefreshLocalization();
        GameLocalization.LanguageChanged += RefreshLocalization;
        ApplyLayout();
        Animate(0f);
    }

    public void RefreshLocalization()
    {
        if (_eyebrow == null) return;
        _eyebrow.text = Localize("ИНТЕРАКТИВНАЯ ИСТОРИЯ", "AN INTERACTIVE STORY", "EINE INTERAKTIVE GESCHICHTE");
        _hook.text = Localize("Некоторые связи меняют всё.", "Some connections change everything.", "Manche Verbindungen verändern alles.");
        _chapterNumber.text = Localize("ГЛАВА I", "CHAPTER I", "KAPITEL I");
        _chapterTitle.text = Localize("Голос из прошлого", "A voice from the past", "Eine Stimme aus der Vergangenheit");
        _skipLabel.text = Localize("Пропустить  →", "Skip  →", "Überspringen  →");
        ApplyLayout();
    }

    public void ApplyLayout()
    {
        if (_safeArea == null) return;
        _safeArea.GetComponent<SafeAreaFitter>().Apply();
        Vector2 size = _safeArea.rect.size;
        if (size.x < 2f || size.y < 2f) size = _root.rect.size;
        if (size.x < 2f || size.y < 2f) size = new Vector2(1080f, 1920f);
        _lastSize = size;
        bool portrait = size.y > size.x * 1.1f;
        _unit = Mathf.Min(size.x, size.y) / 1080f;
        float textScale = Mathf.Clamp(ReadingPreferences.TextScale, 1f, 1.2f);
        float width = Mathf.Min(size.x - 100f * _unit, portrait ? 850f * _unit : 1100f * _unit);
        _artSize = Mathf.Min(size.x * (portrait ? 0.76f : 0.32f), size.y * (portrait ? 0.39f : 0.50f));
        _artPosition = new Vector2(0f, size.y * (portrait ? 0.145f : 0.13f));
        Place(_art, Vector2.one * _artSize, _artPosition);
        Place(_card, new Vector2(_artSize * 0.285f, _artSize * 0.455f), Vector2.zero);
        float titleY = _artPosition.y - _artSize * 0.5f - (portrait ? 85f : 69f) * _unit;
        Place(_title.rectTransform, new Vector2(width, 165f * _unit), new Vector2(0f, titleY));
        SetFontSize(_title, (portrait ? 144f : 132f) * _unit, 110f * _unit);
        Place(_hook.rectTransform, new Vector2(width, 95f * _unit), new Vector2(0f, titleY - 108f * _unit));
        SetFontSize(_hook, 38f * _unit * textScale, 32f * _unit);
        Place(_chapterNumber.rectTransform, new Vector2(width, 48f * _unit), new Vector2(0f, titleY + 56f * _unit));
        SetFontSize(_chapterNumber, 30f * _unit * textScale, 25f * _unit);
        Place(_chapterTitle.rectTransform, new Vector2(width, 180f * _unit), new Vector2(0f, titleY - 37f * _unit));
        SetFontSize(_chapterTitle, 67f * _unit * textScale, 46f * _unit);
        _chapterTitle.textWrappingMode = TextWrappingModes.Normal;
        Place(_eyebrow.rectTransform, new Vector2(width, 50f * _unit), new Vector2(0f, size.y * 0.5f - (portrait ? 112f : 66f) * _unit));
        SetFontSize(_eyebrow, 26f * _unit, 21f * _unit);
        float bottom = -size.y * 0.5f;
        Place(_skipButton.GetComponent<RectTransform>(), new Vector2(380f * _unit, 132f * _unit), new Vector2(0f, bottom + 98f * _unit));
        SetFontSize(_skipLabel, 36f * _unit * textScale, 32f * _unit);
        Place(_progress, new Vector2(170f * _unit, 1.4f * _unit), new Vector2(0f, bottom + 190f * _unit));
        Vector2 full = _root.rect.size;
        if (full.x < 2f || full.y < 2f) full = size;
        _violetPosition = new Vector2(-full.x * 0.18f, full.y * 0.13f);
        _amberPosition = new Vector2(full.x * 0.18f, -full.y * 0.13f);
        Place(_violetLight, Vector2.one * Mathf.Max(full.x, full.y) * 1.1f, _violetPosition);
        Place(_amberLight, Vector2.one * Mathf.Max(full.x, full.y) * 0.90f, _amberPosition);
        Animate(_elapsed);
    }

    private void Update()
    {
        if (_safeArea != null && _safeArea.rect.size != _lastSize) ApplyLayout();
        if (!_started || IsComplete) return;
        _elapsed = Mathf.Min(Duration, _elapsed + Time.unscaledDeltaTime);
        Animate(_elapsed);
        if (_elapsed >= Duration) IsComplete = true;
        if (!CanSkip) return;
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)) RequestSkip();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape)) RequestSkip();
#endif
    }

    // Keeping the timeline in one method also makes individual cinematic frames inspectable in the editor.
    private void Animate(float time)
    {
        if (_orbit == null) return;
        float assembly = Ease(0.20f, 2.2f, time);
        float chapter = Ease(4.65f, 5.8f, time);
        float brand = Ease(1.4f, 2.8f, time) * (1f - Ease(4.1f, 4.95f, time));
        float light = Ease(0f, 1.65f, time);
        _orbit.Reveal = assembly;
        _orbit.Phase = time;
        _orbit.SetVerticesDirty();
        _tarot.Reveal = Ease(0.75f, 2.6f, time);
        _tarot.Phase = time;
        _tarot.SetVerticesDirty();
        _art.localScale = Vector3.one * Mathf.Lerp(0.89f, 1f, assembly);
        _art.anchoredPosition = _artPosition + new Vector2(0f, Mathf.Sin(time * 0.8f) * 4f * _unit + chapter * 14f * _unit);
        _card.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-12f, -1.5f, assembly) + Mathf.Sin(time * 0.58f) * 1.5f);
        _card.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, Ease(0.65f, 2.6f, time));
        _stars.Phase = time;
        _stars.Reveal = light;
        _stars.SetVerticesDirty();
        _violetLight.anchoredPosition = _violetPosition + new Vector2(Mathf.Sin(time * 0.22f) * 65f, Mathf.Cos(time * 0.30f) * 35f) * _unit;
        _amberLight.anchoredPosition = _amberPosition + new Vector2(Mathf.Cos(time * 0.28f) * 45f, Mathf.Sin(time * 0.24f) * 60f) * _unit;
        _violetImage.color = new Color(0.34f, 0.22f, 0.60f, light * (0.53f + Mathf.Sin(time * 0.55f) * 0.035f));
        _amberImage.color = new Color(0.61f, 0.37f, 0.16f, light * 0.30f);
        _brandGroup.alpha = brand;
        _brandGroup.transform.localPosition = new Vector3(0f, -16f * _unit * (1f - Ease(1.4f, 2.8f, time)), 0f);
        _chapterGroup.alpha = chapter;
        _chapterGroup.transform.localPosition = new Vector3(0f, -14f * _unit * (1f - chapter), 0f);
        Color eyebrowColor = _gold;
        eyebrowColor.a = Ease(0.8f, 2f, time) * 0.65f;
        _eyebrow.color = eyebrowColor;
        _skipGroup.alpha = Ease(0.8f, 1.5f, time);
        _skipButton.interactable = CanSkip;
        _skipGroup.blocksRaycasts = CanSkip;
        _progressFill.anchorMax = new Vector2(Mathf.Clamp01(time / Duration), 1f);
    }

    private void CreateLightSprite()
    {
        const int size = 128;
        _lightTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        _lightTexture.name = "IntroRadialLight";
        _lightTexture.wrapMode = TextureWrapMode.Clamp;
        _lightTexture.filterMode = FilterMode.Bilinear;
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f).magnitude;
                float alpha = Mathf.Exp(-distance * distance * 4.4f) * (1f - Mathf.SmoothStep(0.68f, 1f, distance));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha) * 255f));
            }
        }
        _lightTexture.SetPixels32(pixels);
        _lightTexture.Apply(false, true);
        _lightSprite = Sprite.Create(_lightTexture, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100f);
        _lightSprite.name = "IntroRadialLight";
    }

    private RectTransform Light(string name, Color tint, out Image image)
    {
        RectTransform rect = Rect(name, _root);
        image = rect.gameObject.AddComponent<Image>();
        image.sprite = _lightSprite;
        image.color = tint;
        image.raycastTarget = false;
        return rect;
    }

    private static void ResolveFonts(TMP_FontAsset fallback)
    {
        if (_serifFont == null)
        {
            Font font = GameResourceLoader.LoadFont("Fonts & Materials/Comorant/CormorantSC-SemiBold");
            if (font != null)
            {
                _serifFont = TMP_FontAsset.CreateFontAsset(font);
                _serifFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            }
            else _serifFont = fallback;
        }
        if (_bodyFont == null) _bodyFont = GameResourceLoader.LoadTmpFont("Fonts & Materials/Comorant/Montserrat-Regular SDF");
        if (_bodyFont == null) _bodyFont = fallback;
    }

    private static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float fontSize, Color tint)
    {
        RectTransform rect = Rect(name, parent);
        TMP_Text text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = fontSize;
        text.color = tint;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }

    private static void SetFontSize(TMP_Text label, float maximum, float minimum)
    {
        label.enableAutoSizing = true;
        label.fontSizeMax = maximum;
        label.fontSizeMin = minimum;
        label.fontSize = maximum;
    }

    private static string Localize(string ru, string en, string de) => GameLocalization.IsEnglish ? en : GameLocalization.IsGerman ? de : ru;
    private static float Ease(float start, float end, float time) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));
    private static RectTransform Rect(string name, Transform parent)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        return gameObject.GetComponent<RectTransform>();
    }
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
    private static void Place(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
        rect.pivot = Vector2.one * 0.5f;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private void OnDestroy()
    {
        GameLocalization.LanguageChanged -= RefreshLocalization;
        if (_lightSprite != null) Destroy(_lightSprite);
        if (_lightTexture != null) Destroy(_lightTexture);
    }
}

[RequireComponent(typeof(CanvasRenderer))]
internal sealed class IntroAtmosphereGraphic : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        IntroMesh.Quad(mesh, new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMin, rect.yMax), new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMax, rect.yMin),
            new Color(0.025f, 0.030f, 0.064f), new Color(0.035f, 0.037f, 0.079f), new Color(0.025f, 0.029f, 0.060f), new Color(0.031f, 0.027f, 0.048f));
    }
}

[RequireComponent(typeof(CanvasRenderer))]
internal sealed class IntroStarFieldGraphic : MaskableGraphic
{
    public float Phase;
    public float Reveal;
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        float unit = Mathf.Min(rect.width, rect.height) / 1080f;
        for (int i = 0; i < 54; i++)
        {
            float seed = i * 1.618034f;
            float x = Mathf.Repeat(Mathf.Sin(seed * 8.47f) * 451.3f, 1f);
            float y = Mathf.Repeat(Mathf.Sin(seed * 3.91f + 9.2f) * 813.1f + Phase * (0.0013f + i % 3 * 0.0003f), 1f);
            Vector2 point = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, x), Mathf.Lerp(rect.yMin, rect.yMax, y));
            float shimmer = 0.18f + (Mathf.Sin(Phase * (0.65f + i % 4 * 0.2f) + seed) * 0.5f + 0.5f) * 0.40f;
            Color tint = new Color(0.80f, 0.77f, 0.71f, Reveal * shimmer);
            float radius = (i % 7 == 0 ? 2.1f : 1.15f) * unit;
            IntroMesh.Diamond(mesh, point, radius, tint);
            if (i % 13 == 0)
            {
                tint.a *= 0.25f;
                IntroMesh.Line(mesh, point - Vector2.right * 7f * unit, point + Vector2.right * 7f * unit, 0.8f * unit, tint);
                IntroMesh.Line(mesh, point - Vector2.up * 7f * unit, point + Vector2.up * 7f * unit, 0.8f * unit, tint);
            }
        }
    }
}

[RequireComponent(typeof(CanvasRenderer))]
internal sealed class IntroEngravingGraphic : MaskableGraphic
{
    public enum Engraving { Orbit, Card }
    public Engraving Style;
    public float Reveal;
    public float Phase;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (Reveal <= 0.001f) return;
        if (Style == Engraving.Orbit) DrawOrbit(mesh);
        else DrawCard(mesh);
    }

    private void DrawOrbit(VertexHelper mesh)
    {
        float size = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height);
        float line = size * 0.0014f;
        Color tint = color;
        tint.a *= Reveal * 0.34f;
        float outerPhase = Phase * 2.5f;
        for (int i = 0; i < 3; i++)
        {
            IntroMesh.Arc(mesh, Vector2.zero, size * 0.47f, i * 120f + outerPhase, 112f * Reveal, line, tint);
        }
        tint.a = color.a * Reveal * 0.16f;
        IntroMesh.Arc(mesh, Vector2.zero, size * 0.422f, 90f - Phase * 3f, 360f * Reveal, line * 0.85f, tint);
        for (int i = 0; i < 48 * Reveal; i++)
        {
            float angle = i * 7.5f + outerPhase;
            Vector2 direction = IntroMesh.Direction(angle);
            float length = i % 4 == 0 ? 0.013f : 0.005f;
            IntroMesh.Line(mesh, direction * size * 0.445f, direction * size * (0.445f + length), line, tint);
        }
        tint.a = color.a * Reveal * 0.48f;
        for (int i = 0; i < 4; i++)
        {
            float angle = 45f + i * 90f - Phase * 1.3f;
            IntroMesh.Arc(mesh, Vector2.zero, size * 0.355f, angle, 55f * Reveal, line, tint);
            Vector2 point = IntroMesh.Direction(i * 90f + Phase * 1.3f) * size * 0.355f;
            IntroMesh.Diamond(mesh, point, size * 0.0042f, tint);
        }
        tint.a = color.a * Reveal * 0.75f;
        IntroMesh.DiamondOutline(mesh, Vector2.up * size * 0.47f, size * 0.012f, line, tint);
        IntroMesh.DiamondOutline(mesh, Vector2.down * size * 0.47f, size * 0.009f, line, tint);
        tint.a = color.a * Reveal * 0.28f;
        IntroMesh.Line(mesh, Vector2.left * size * 0.56f, Vector2.left * size * 0.50f, line, tint);
        IntroMesh.Line(mesh, Vector2.right * size * 0.50f, Vector2.right * size * 0.56f, line, tint);
    }

    private void DrawCard(VertexHelper mesh)
    {
        Rect bounds = rectTransform.rect;
        float w = bounds.width;
        float h = bounds.height;
        float line = w * 0.005f;
        Color tint = color;
        tint.a *= Reveal;
        Color face = new Color(0.047f, 0.043f, 0.086f, Reveal * 0.95f);
        IntroMesh.Quad(mesh, new Vector2(-w * 0.5f, -h * 0.5f), new Vector2(-w * 0.5f, h * 0.5f), new Vector2(w * 0.5f, h * 0.5f), new Vector2(w * 0.5f, -h * 0.5f), face, face, face, face);
        DrawBorder(mesh, w, h, line, tint);
        Color faint = tint;
        faint.a *= 0.36f;
        DrawBorder(mesh, w * 0.87f, h * 0.91f, line * 0.72f, faint);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int up = -1; up <= 1; up += 2)
            {
                Vector2 corner = new Vector2(side * w * 0.37f, up * h * 0.39f);
                IntroMesh.Line(mesh, corner, corner + Vector2.left * side * w * 0.10f, line, tint);
                IntroMesh.Line(mesh, corner, corner + Vector2.down * up * h * 0.06f, line, tint);
                IntroMesh.Diamond(mesh, corner, w * 0.013f, tint);
            }
        }

        // The face is an original connecting-star emblem, with a crescent above and three linked points below.
        Vector2 moon = new Vector2(0f, h * 0.29f);
        IntroMesh.Arc(mesh, moon, w * 0.053f, 47f, 265f, line, tint);
        IntroMesh.Arc(mesh, moon + new Vector2(w * 0.031f, w * 0.009f), w * 0.055f, 98f, 158f, line * 0.8f, tint);
        Vector2 center = new Vector2(0f, h * 0.028f);
        faint.a = tint.a * 0.40f;
        IntroMesh.Arc(mesh, center, w * 0.28f, 0f, 360f, line * 0.65f, faint);
        IntroMesh.Arc(mesh, center, w * 0.32f, 42f + Phase * 2f, 96f, line * 0.65f, faint);
        IntroMesh.Arc(mesh, center, w * 0.32f, 222f + Phase * 2f, 96f, line * 0.65f, faint);
        for (int i = 0; i < 8; i++)
        {
            Vector2 tip = center + IntroMesh.Direction(90f + i * 45f) * w * (i % 2 == 0 ? 0.30f : 0.18f);
            Vector2 left = center + IntroMesh.Direction(90f + i * 45f - 21f) * w * 0.05f;
            Vector2 right = center + IntroMesh.Direction(90f + i * 45f + 21f) * w * 0.05f;
            IntroMesh.Line(mesh, left, tip, line * 0.8f, tint);
            IntroMesh.Line(mesh, tip, right, line * 0.8f, tint);
        }
        IntroMesh.Diamond(mesh, center, w * 0.025f, tint);
        Vector2 node1 = new Vector2(-w * 0.19f, -h * 0.28f);
        Vector2 node2 = new Vector2(0f, -h * 0.34f);
        Vector2 node3 = new Vector2(w * 0.19f, -h * 0.28f);
        IntroMesh.Line(mesh, node1, node2, line * 0.65f, faint);
        IntroMesh.Line(mesh, node2, node3, line * 0.65f, faint);
        IntroMesh.DiamondOutline(mesh, node1, w * 0.021f, line * 0.75f, tint);
        IntroMesh.Diamond(mesh, node2, w * 0.022f, tint);
        IntroMesh.DiamondOutline(mesh, node3, w * 0.021f, line * 0.75f, tint);
    }

    private void DrawBorder(VertexHelper mesh, float width, float height, float line, Color tint)
    {
        float bevel = width * 0.028f;
        Vector2[] corners = {
            new Vector2(-width * 0.5f + bevel, -height * 0.5f), new Vector2(width * 0.5f - bevel, -height * 0.5f),
            new Vector2(width * 0.5f, -height * 0.5f + bevel), new Vector2(width * 0.5f, height * 0.5f - bevel),
            new Vector2(width * 0.5f - bevel, height * 0.5f), new Vector2(-width * 0.5f + bevel, height * 0.5f),
            new Vector2(-width * 0.5f, height * 0.5f - bevel), new Vector2(-width * 0.5f, -height * 0.5f + bevel)
        };
        float reveal = Reveal * corners.Length;
        for (int i = 0; i < corners.Length && i < reveal; i++)
        {
            IntroMesh.Line(mesh, corners[i], Vector2.Lerp(corners[i], corners[(i + 1) % corners.Length], Mathf.Clamp01(reveal - i)), line, tint);
        }
    }
}

internal static class IntroMesh
{
    public static Vector2 Direction(float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }
    public static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
    {
        int index = mesh.currentVertCount;
        mesh.AddVert(a, ca, Vector2.zero);
        mesh.AddVert(b, cb, Vector2.zero);
        mesh.AddVert(c, cc, Vector2.zero);
        mesh.AddVert(d, cd, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }
    public static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color color)
    {
        Vector2 normal = new Vector2(-(b - a).y, (b - a).x).normalized * width * 0.5f;
        Quad(mesh, a - normal, a + normal, b + normal, b - normal, color, color, color, color);
    }
    public static void Arc(VertexHelper mesh, Vector2 center, float radius, float start, float sweep, float width, Color color)
    {
        int segments = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(sweep) / 3f));
        for (int i = 0; i < segments; i++)
        {
            float a = start + sweep * i / segments;
            float b = start + sweep * (i + 1f) / segments;
            Line(mesh, center + Direction(a) * radius, center + Direction(b) * radius, width, color);
        }
    }
    public static void Diamond(VertexHelper mesh, Vector2 center, float radius, Color color)
    {
        Quad(mesh, center + Vector2.down * radius, center + Vector2.left * radius, center + Vector2.up * radius, center + Vector2.right * radius, color, color, color, color);
    }
    public static void DiamondOutline(VertexHelper mesh, Vector2 center, float radius, float width, Color color)
    {
        Line(mesh, center + Vector2.down * radius, center + Vector2.left * radius, width, color);
        Line(mesh, center + Vector2.left * radius, center + Vector2.up * radius, width, color);
        Line(mesh, center + Vector2.up * radius, center + Vector2.right * radius, width, color);
        Line(mesh, center + Vector2.right * radius, center + Vector2.down * radius, width, color);
    }
}
