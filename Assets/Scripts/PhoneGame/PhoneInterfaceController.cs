using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Управляет экраном телефона, приложением сканирования и отображением карт Таро.
/// </summary>
public class PhoneInterfaceController : MonoBehaviour
{
    [Header("Screens")]
    [SerializeField] private GameObject homeScreen;
    [SerializeField] private GameObject tarotScreen;

    [Header("Camera Scan App")]
    [SerializeField] private GameObject cameraScanScreen;
    [SerializeField] private Image cameraBackgroundImage;
    [SerializeField] private TMP_Text cameraHintText;
    [SerializeField] private Button cameraScanButton;

    [Header("Prepared Scan Background")]
    [SerializeField] private Sprite preparedScanBackground;
    [SerializeField] private string preparedScanBackgroundResource = "PhoneInterface/ScanBackground";
    [SerializeField] private Sprite preparedScannedBackground;
    [SerializeField] private string preparedScannedBackgroundResource = "PhoneInterface/ScanBackgroundAfter";

    [Header("Prepared Scan Result")]
    [SerializeField] private string scanResultTarotName = "Отшельник";
    [TextArea(2, 6)]
    [SerializeField] private string scanResultTarotDescription = "Путь к знанию и уединению. Ответы приходят, когда замедляешься.";
    [SerializeField] private Sprite scanResultTarotCardSprite;

    [Header("Scan Flow")]
    [SerializeField] private bool autoReturnToStoryAfterScan = true;
    [SerializeField] private float autoReturnDelayAfterScan = 0.35f;

    [Header("Tarot UI")]
    [SerializeField] private TMP_Text tarotNameText;
    [SerializeField] private TMP_Text tarotDescriptionText;
    [SerializeField] private Image tarotCardImage;
    [SerializeField] private Sprite[] tarotCardSprites;

    [Header("Return")]
    [SerializeField] private string fallbackStorySceneName = SceneNames.Game;

    private bool _tarotOpenedFromScan;
    private Coroutine _autoReturnCoroutine;

    private readonly TarotCardData[] _deck =
    {
        new TarotCardData("Отшельник", "Пауза, одиночество и поиск смысла. Ответы рядом, но требуют тишины."),
        new TarotCardData("Звезда", "Надежда и восстановление. Мягкий, но устойчивый прогресс."),
        new TarotCardData("Колесница", "Движение вперед и контроль курса. Важно не потерять фокус."),
        new TarotCardData("Башня", "Резкий перелом. Старое рушится, чтобы освободить место новому."),
        new TarotCardData("Верховная Жрица", "Скрытая информация. Перед действием собери недостающие детали.")
    };

    /// <summary>
    /// Хранит название и описание одной карты для приложения Таро.
    /// </summary>
    private struct TarotCardData
    {
        public readonly string Name;
        public readonly string Description;

        public TarotCardData(string name, string description)
        {
            Name = name;
            Description = description;
        }
    }

    private void Start()
    {
        GameLocalization.LanguageChanged += HandleLanguageChanged;
        GameLocalization.ApplyToScene();
        ShowHome();
    }

    private void OnDestroy()
    {
        GameLocalization.LanguageChanged -= HandleLanguageChanged;
    }

    public void OpenCalculatorApp()
    {
        OpenCameraScanApp();
    }

    public void OpenTarotApp()
    {
        _tarotOpenedFromScan = false;
        ShowOnly(tarotScreen);
        PullTarotCard();
    }

    public void OpenCameraScanApp()
    {
        PrepareCameraScanScreen();
        ApplyPreparedScanBackground();
        SetCameraHint("Нажмите кнопку «Сканировать».");
        ShowOnly(cameraScanScreen);
    }

    public void PullTarotCard()
    {
        if (_deck.Length == 0)
        {
            return;
        }

        int index = Random.Range(0, _deck.Length);
        TarotCardData card = _deck[index];

        if (tarotNameText != null)
        {
            tarotNameText.text = GameLocalization.T(card.Name);
        }

        if (tarotDescriptionText != null)
        {
            tarotDescriptionText.text = GameLocalization.T(card.Description);
        }

        if (tarotCardImage != null && tarotCardSprites != null && tarotCardSprites.Length > 0)
        {
            int spriteIndex = Mathf.Clamp(index, 0, tarotCardSprites.Length - 1);
            tarotCardImage.sprite = tarotCardSprites[spriteIndex];
        }
    }

    public void ShowHome()
    {
        if (_tarotOpenedFromScan)
        {
            _tarotOpenedFromScan = false;
            ShowOnly(cameraScanScreen);
            return;
        }

        ShowOnly(homeScreen);
    }

    public void ReturnToStory()
    {
        string storyScene = GameSaveSystem.GetSavedSceneName(fallbackStorySceneName);
        SceneTransitionFader.LoadScene(storyScene);
    }

    public void RunPreparedScan()
    {
        ApplyScannedBackground();
        ApplyPreparedScanResult();
        SetCameraHint("Сканирование завершено.");

        if (!autoReturnToStoryAfterScan)
        {
            return;
        }

        if (_autoReturnCoroutine != null)
        {
            StopCoroutine(_autoReturnCoroutine);
        }

        _autoReturnCoroutine = StartCoroutine(ReturnToStoryAfterScanCoroutine());
    }

    private void ShowOnly(GameObject target)
    {
        if (homeScreen != null) homeScreen.SetActive(false);
        if (tarotScreen != null) tarotScreen.SetActive(false);
        if (cameraScanScreen != null) cameraScanScreen.SetActive(false);

        if (target != null)
        {
            target.SetActive(true);
        }
    }

    private void PrepareCameraScanScreen()
    {
        if (cameraScanScreen == null)
        {
            cameraScanScreen = CreateCameraScanRoot();
        }

        if (cameraScanScreen == null)
        {
            return;
        }

        if (cameraBackgroundImage == null)
        {
            cameraBackgroundImage = CreateBackgroundImage(cameraScanScreen.transform);
        }

        if (cameraHintText == null)
        {
            cameraHintText = CreateHintText(cameraScanScreen.transform);
        }

        if (cameraScanButton == null)
        {
            cameraScanButton = CreateScanButton(cameraScanScreen.transform);
        }

        if (cameraScanButton != null)
        {
            cameraScanButton.onClick.RemoveListener(RunPreparedScan);
            cameraScanButton.onClick.AddListener(RunPreparedScan);
        }
    }

    private GameObject CreateCameraScanRoot()
    {
        if (homeScreen == null || homeScreen.transform.parent == null)
        {
            return null;
        }

        GameObject scanRoot = new GameObject("CameraScanScreen", typeof(RectTransform));
        scanRoot.transform.SetParent(homeScreen.transform.parent, false);

        RectTransform rect = scanRoot.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        scanRoot.SetActive(false);
        return scanRoot;
    }

    private static Image CreateBackgroundImage(Transform parent)
    {
        GameObject bgObject = new GameObject("CameraBackground", typeof(RectTransform), typeof(Image));
        bgObject.transform.SetParent(parent, false);

        RectTransform bgRect = bgObject.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        Image image = bgObject.GetComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;
        return image;
    }

    private static TMP_Text CreateHintText(Transform parent)
    {
        GameObject hintObject = new GameObject("CameraHintText", typeof(RectTransform));
        hintObject.transform.SetParent(parent, false);

        RectTransform hintRect = hintObject.GetComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0.1f, 0.8f);
        hintRect.anchorMax = new Vector2(0.9f, 0.9f);
        hintRect.offsetMin = Vector2.zero;
        hintRect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = hintObject.AddComponent<TextMeshProUGUI>();
        text.text = "";
        text.fontSize = 38f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.Normal;
        return text;
    }

    private static Button CreateScanButton(Transform parent)
    {
        GameObject buttonObject = new GameObject("ScanButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.3f, 0.08f);
        buttonRect.anchorMax = new Vector2(0.7f, 0.17f);
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(0.13f, 0.5f, 0.86f, 0.95f);

        Button button = buttonObject.GetComponent<Button>();

        GameObject labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(buttonObject.transform, false);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
        label.text = GameLocalization.T("Сканировать");
        label.fontSize = 34f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;

        return button;
    }

    private void ApplyPreparedScanBackground()
    {
        if (cameraBackgroundImage == null)
        {
            return;
        }

        Sprite bg = preparedScanBackground;
        if (bg == null && !string.IsNullOrWhiteSpace(preparedScanBackgroundResource))
        {
            bg = GameResourceLoader.LoadSprite(preparedScanBackgroundResource);
        }

        if (bg != null)
        {
            cameraBackgroundImage.sprite = bg;
            cameraBackgroundImage.color = Color.white;
            return;
        }

        cameraBackgroundImage.color = new Color(0.08f, 0.1f, 0.12f, 1f);
    }

    private void ApplyScannedBackground()
    {
        if (cameraBackgroundImage == null)
        {
            return;
        }

        Sprite bg = preparedScannedBackground;
        if (bg == null && !string.IsNullOrWhiteSpace(preparedScannedBackgroundResource))
        {
            bg = GameResourceLoader.LoadSprite(preparedScannedBackgroundResource);
        }

        if (bg != null)
        {
            cameraBackgroundImage.sprite = bg;
            cameraBackgroundImage.color = Color.white;
            return;
        }

        // Fallback: keep previous prepared background if second one is not set.
        ApplyPreparedScanBackground();
    }

    private void ApplyPreparedScanResult()
    {
        if (tarotNameText != null)
        {
            tarotNameText.text = GameLocalization.T(scanResultTarotName);
        }

        if (tarotDescriptionText != null)
        {
            tarotDescriptionText.text = GameLocalization.T(scanResultTarotDescription);
        }

        if (tarotCardImage != null && scanResultTarotCardSprite != null)
        {
            tarotCardImage.sprite = scanResultTarotCardSprite;
        }
    }

    private void SetCameraHint(string text)
    {
        if (cameraHintText != null)
        {
            cameraHintText.text = GameLocalization.T(text);
        }
    }

    private void HandleLanguageChanged()
    {
        GameLocalization.ApplyToScene();
    }

    private IEnumerator ReturnToStoryAfterScanCoroutine()
    {
        yield return new WaitForSeconds(Mathf.Max(0f, autoReturnDelayAfterScan));
        _autoReturnCoroutine = null;
        ReturnToStory();
    }
}
