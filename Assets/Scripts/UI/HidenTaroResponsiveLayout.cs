using UnityEngine;
using UnityEngine.UI;
using TMPro;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class HidenTaroResponsiveLayout : MonoBehaviour
{
    private const string BackdropName = "HidenTaroBackdrop";

    [SerializeField] private Vector2 referenceResolution = new Vector2(1080f, 1920f);
    [SerializeField] private Vector2 cardsPanelPosition = new Vector2(-3.3428f, 178f);
    [SerializeField, Range(0.5f, 1f)] private float cardsPanelScale = 0.82f;
    [SerializeField] private Vector2 timerPosition = new Vector2(-120f, 1097f);
    [SerializeField] private Vector2 timerSize = new Vector2(333.8589f, 100f);
    [SerializeField] private Vector2 timerDigitSize = new Vector2(50f, 50f);
    [SerializeField] private Vector2 timerDigitOffset = new Vector2(0f, -9f);
    [SerializeField] private float timerDigitGap = 6f;
    [SerializeField] private Vector2 inspectPanelSize = new Vector2(470f, 900f);
    [SerializeField] private Vector2 inspectCardSize = new Vector2(320f, 615f);
    [SerializeField] private Vector2 inspectDescriptionSize = new Vector2(390f, 120f);
    [SerializeField] private Vector2 inspectCloseSize = new Vector2(240f, 64f);
    [SerializeField] private Color inspectBackdropColor = new Color(0.28f, 0.05f, 0.43f, 0.78f);
    [SerializeField] private Color inspectCloseColor = new Color(0.17f, 0.04f, 0.27f, 1f);
    [SerializeField] private Color inspectCloseTextColor = new Color(0.95f, 0.74f, 0.34f, 1f);

    private RectTransform _root;
    private RectTransform _backdrop;
    private Vector2 _lastRootSize;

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
        Vector2 rootSize = GetRootSize();
        if (rootSize == _lastRootSize)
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
        if (_root == null)
        {
            _root = transform as RectTransform;
        }

        if (_root == null)
        {
            return;
        }

        _lastRootSize = GetRootSize();

        UnwrapRuntimeContainers();
        EnsureBackdrop();
        RestoreLayerOrder();
        PinCoreElements();
    }

    private void UnwrapRuntimeContainers()
    {
        RectTransform safeAreaRoot = FindDirectChild("SafeAreaRoot");
        if (safeAreaRoot != null)
        {
            MoveChildrenToRoot(safeAreaRoot);
            safeAreaRoot.gameObject.SetActive(false);
        }

        RectTransform stage = FindDirectChild("HidenTaroStage");
        if (stage != null)
        {
            MoveChildrenToRoot(stage);
            stage.gameObject.SetActive(false);
        }
    }

    private void MoveChildrenToRoot(RectTransform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            parent.GetChild(i).SetParent(_root, false);
        }
    }

    private void EnsureBackdrop()
    {
        if (_backdrop == null)
        {
            _backdrop = FindDirectChild(BackdropName);
        }

        if (_backdrop == null)
        {
            GameObject backdropObject = new GameObject(BackdropName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            _backdrop = backdropObject.GetComponent<RectTransform>();
            _backdrop.SetParent(_root, false);
        }

        Image image = _backdrop.GetComponent<Image>();
        if (image != null)
        {
            image.color = Color.black;
            image.raycastTarget = false;
        }

        Stretch(_backdrop);
        _backdrop.SetAsFirstSibling();
    }

    private void RestoreLayerOrder()
    {
        RectTransform background = FindDirectChild("Background");
        if (background != null)
        {
            background.SetSiblingIndex(1);
        }

        FindDirectChild("ObjectPanel")?.SetAsLastSibling();
        FindDirectChild("CardsPanel")?.SetAsLastSibling();
        FindDirectChild("GameObject")?.SetAsLastSibling();
        FindDirectChild("ControlPanel")?.SetAsLastSibling();
        FindDirectChild("AnimationLAyer")?.SetAsLastSibling();
        FindDirectChild("CardInspectPanel")?.SetAsLastSibling();
    }

    private void PinCoreElements()
    {
        RectTransform background = FindDirectChild("Background");
        if (background != null)
        {
            Stretch(background);
            Image backgroundImage = background.GetComponent<Image>();
            if (backgroundImage != null)
            {
                backgroundImage.preserveAspect = false;
            }
        }

        RectTransform cardsPanel = FindDirectChild("CardsPanel");
        if (cardsPanel != null)
        {
            PinBottomCardsPanel(cardsPanel);
        }

        RectTransform timer = FindDirectChild("GameObject");
        if (timer != null && HasChild(timer, "Ten") && HasChild(timer, "One"))
        {
            PinTimer(timer);
        }

        RectTransform objectPanel = FindDirectChild("ObjectPanel");
        if (objectPanel != null)
        {
            objectPanel.anchorMin = new Vector2(0.5f, 0.5f);
            objectPanel.anchorMax = new Vector2(0.5f, 0.5f);
            objectPanel.pivot = new Vector2(0.5f, 0.5f);
            objectPanel.anchoredPosition = new Vector2(-20.190094f, 108.426025f);
            objectPanel.sizeDelta = new Vector2(1057.5635f, 1824.928f);
            objectPanel.localScale = Vector3.one;
        }

        RectTransform inspectPanel = FindDirectChild("CardInspectPanel");
        if (inspectPanel != null)
        {
            PinCardInspectPanel(inspectPanel);
        }
    }

    private void PinBottomCardsPanel(RectTransform cardsPanel)
    {
        cardsPanel.anchorMin = new Vector2(0.5f, 0f);
        cardsPanel.anchorMax = new Vector2(0.5f, 0f);
        cardsPanel.pivot = new Vector2(0.5f, 0.4f);
        cardsPanel.anchoredPosition = cardsPanelPosition;
        cardsPanel.sizeDelta = new Vector2(1144.4287f, 412.3855f);
        cardsPanel.localScale = Vector3.one * Mathf.Clamp(cardsPanelScale, 0.5f, 1f);
    }

    private void PinTimer(RectTransform timer)
    {
        timer.anchorMin = new Vector2(0.5f, 0.5f);
        timer.anchorMax = new Vector2(0.5f, 0.5f);
        timer.pivot = new Vector2(0f, 1.6f);
        timer.anchoredPosition = timerPosition;
        timer.sizeDelta = timerSize;
        timer.localScale = Vector3.one;

        PinTimerDigit(timer, "Ten", -((timerDigitSize.x + timerDigitGap) * 0.5f));
        PinTimerDigit(timer, "One", (timerDigitSize.x + timerDigitGap) * 0.5f);
    }

    private void PinTimerDigit(RectTransform timer, string childName, float x)
    {
        RectTransform digit = timer.Find(childName) as RectTransform;
        if (digit == null)
        {
            return;
        }

        digit.anchorMin = new Vector2(0.5f, 0.5f);
        digit.anchorMax = new Vector2(0.5f, 0.5f);
        digit.pivot = new Vector2(0.5f, 0.5f);
        digit.anchoredPosition = new Vector2(x, 0f) + timerDigitOffset;
        digit.sizeDelta = timerDigitSize;
        digit.localScale = Vector3.one;

        Image image = digit.GetComponent<Image>();
        if (image != null)
        {
            image.preserveAspect = true;
        }
    }

    private void PinCardInspectPanel(RectTransform panel)
    {
        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = new Vector2(0f, 10f);
        panel.sizeDelta = inspectPanelSize;
        panel.localScale = Vector3.one;

        Image backdrop = panel.GetComponent<Image>();
        if (backdrop != null)
        {
            backdrop.type = Image.Type.Sliced;
            backdrop.color = inspectBackdropColor;
            backdrop.raycastTarget = true;
        }

        RectTransform image = panel.Find("CardImage") as RectTransform;
        if (image != null)
        {
            image.anchorMin = new Vector2(0.5f, 1f);
            image.anchorMax = new Vector2(0.5f, 1f);
            image.pivot = new Vector2(0.5f, 1f);
            image.anchoredPosition = new Vector2(0f, -44f);
            image.sizeDelta = inspectCardSize;
            image.localScale = Vector3.one;

            Image cardImage = image.GetComponent<Image>();
            if (cardImage != null)
            {
                cardImage.preserveAspect = true;
            }
        }

        RectTransform title = panel.Find("CardTitle") as RectTransform;
        if (title != null)
        {
            title.anchorMin = new Vector2(0.5f, 1f);
            title.anchorMax = new Vector2(0.5f, 1f);
            title.pivot = new Vector2(0.5f, 0.5f);
            title.anchoredPosition = new Vector2(0f, -22f);
            title.sizeDelta = new Vector2(390f, 44f);
            title.localScale = Vector3.one;
        }

        RectTransform description = panel.Find("CardDescription") as RectTransform;
        if (description != null)
        {
            description.anchorMin = new Vector2(0.5f, 0f);
            description.anchorMax = new Vector2(0.5f, 0f);
            description.pivot = new Vector2(0.5f, 0f);
            description.anchoredPosition = new Vector2(0f, 156f);
            description.sizeDelta = inspectDescriptionSize;
            description.localScale = Vector3.one;
        }

        RectTransform close = panel.Find("CardClose") as RectTransform;
        if (close != null)
        {
            close.anchorMin = new Vector2(0.5f, 0f);
            close.anchorMax = new Vector2(0.5f, 0f);
            close.pivot = new Vector2(0.5f, 0f);
            close.anchoredPosition = new Vector2(0f, 18f);
            close.sizeDelta = inspectCloseSize;
            close.localScale = Vector3.one;

            Image closeImage = close.GetComponent<Image>();
            if (closeImage != null)
            {
                closeImage.type = Image.Type.Sliced;
                closeImage.color = inspectCloseColor;
            }

            TMP_Text closeText = close.GetComponentInChildren<TMP_Text>(true);
            if (closeText != null)
            {
                closeText.text = GameLocalization.T("Искать");
                closeText.color = inspectCloseTextColor;
                closeText.alignment = TextAlignmentOptions.Center;
                closeText.enableAutoSizing = true;
                closeText.fontSizeMin = 18f;
                closeText.fontSizeMax = 28f;
            }
        }
    }

    private RectTransform FindDirectChild(string name)
    {
        if (_root == null)
        {
            return null;
        }

        Transform child = _root.Find(name);
        return child as RectTransform;
    }

    private static bool HasChild(RectTransform parent, string name)
    {
        return parent != null && parent.Find(name) != null;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.localScale = Vector3.one;
    }

    private Vector2 GetRootSize()
    {
        if (_root == null)
        {
            return Vector2.zero;
        }

        Vector2 size = _root.rect.size;
        if (size.x <= 1f || size.y <= 1f)
        {
            size = referenceResolution;
        }

        return size;
    }
}
