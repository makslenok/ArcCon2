using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Обрабатывает нажатие отдельной цифровой кнопки в новой мини-игре телефонного пароля.
/// </summary>
public class PhonePasswordDigitButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler, ISubmitHandler
{
    [SerializeField] private PhonePasswordMiniGameController controller;
    [SerializeField] private int digit;
    [SerializeField] private Image targetImage;
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite pressedSprite;
    private Button _button;
    private Sprite _initialSprite;

    private void Awake()
    {
        _button = GetComponent<Button>();
        if (targetImage == null) targetImage = GetComponent<Image>();
        _initialSprite = targetImage != null ? targetImage.sprite : null;
    }

    private bool CanInteract => controller != null && isActiveAndEnabled &&
        (_button == null || (_button.IsActive() && _button.IsInteractable()));

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || !CanInteract) return;
        if (targetImage != null && pressedSprite != null)
        {
            targetImage.sprite = pressedSprite;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        RestoreNormalSprite();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        RestoreNormalSprite();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && CanInteract)
        {
            controller.OnDigitPressed(digit);
        }
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (CanInteract)
        {
            controller.OnDigitPressedWithVisual(digit, targetImage, pressedSprite, normalSprite != null ? normalSprite : _initialSprite);
        }
    }

    private void OnEnable()
    {
        RestoreNormalSprite();
    }

    private void OnDisable()
    {
        RestoreNormalSprite();
    }

    private void RestoreNormalSprite()
    {
        Sprite restored = normalSprite != null ? normalSprite : _initialSprite;
        if (targetImage != null && restored != null)
        {
            targetImage.sprite = restored;
        }
    }
}
